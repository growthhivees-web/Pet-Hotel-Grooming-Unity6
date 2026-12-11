using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace GameKit
{
    /// <summary>
    /// GameKit menu: Player settings, AdMob, app icon, Quick Test APK, Final APK.
    /// Saari settings Runtime/GameConfig.cs se aati hain.
    /// Automation (Claude ke liye): project root mein kit_*.flag file banao — Unity khule hone par khud chalta hai.
    ///   kit_setup.flag  kit_ads_import.flag  kit_ads_config.flag  kit_ads_test.flag  kit_ads_live.flag
    ///   kit_icon.flag   kit_quick.flag       kit_quickrun.flag    kit_final.flag
    /// Har build ka natija Console/Editor.log mein "GameKit: ... BUILD" line se milta hai.
    /// </summary>
    [InitializeOnLoad]
    public static class KitBuilder
    {
        private static double nextPoll;

        static KitBuilder() { EditorApplication.update += Poll; }

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlaying) return;
            if (Take("kit_setup.flag")) ApplyPlayerSettings();
            if (Take("kit_ads_import.flag")) ImportAdsPackage();
            if (Take("kit_ads_config.flag")) ConfigureAds();
            if (Take("kit_ads_test.flag")) SetTestAds(true);
            if (Take("kit_ads_live.flag")) SetTestAds(false);
            if (Take("kit_icon.flag")) ApplyAppIcon();
            if (Take("kit_quick.flag")) BuildQuickApk(false);
            if (Take("kit_quickrun.flag")) BuildQuickApk(true);
            if (Take("kit_final.flag")) BuildFinalApk();
        }

        private static bool Take(string flag)
        {
            if (!File.Exists(flag)) return false;
            File.Delete(flag);
            return true;
        }

        // ------------------------------------------------------------------
        // Player settings
        // ------------------------------------------------------------------
        [MenuItem("GameKit/1. Apply Player Settings (naam, package, icon)", priority = 1)]
        public static void ApplyPlayerSettings()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.productName = GameConfig.ProductName;
            PlayerSettings.companyName = GameConfig.CompanyName;
            PlayerSettings.bundleVersion = GameConfig.Version;
            PlayerSettings.Android.bundleVersionCode = GameConfig.VersionCode;
            PlayerSettings.SetApplicationIdentifier(android, GameConfig.PackageId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            UseFinalSettings();
            EnsureUrpDefault();
            if (File.Exists(GameConfig.AppIconPath)) ApplyAppIcon();
            if (File.Exists(GameConfig.MainScenePath))
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GameConfig.MainScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("GameKit: Player settings lag gayi — " + GameConfig.ProductName + " (" + GameConfig.PackageId + ")");
        }

        private static void UseFinalSettings()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Sirf OpenGLES3: har Android phone par chalta hai aur shaders aadhe compile hote hain (build tez)
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.buildAppBundle = false;
        }

        /// <summary>URP project mein default render pipeline khali ho to phone par sirf UI dikhta hai (3D gayab).</summary>
        private static void EnsureUrpDefault()
        {
            if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline != null) return;
            string[] guids = AssetDatabase.FindAssets("t:RenderPipelineAsset", new[] { "Assets" });
            UnityEngine.Rendering.RenderPipelineAsset pick = null;
            foreach (var g in guids)
            {
                var a = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(g));
                if (a == null) continue;
                if (pick == null || a.name.ToLower().Contains("mobile")) pick = a;
            }
            if (pick != null)
            {
                UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = pick;
                Debug.Log("GameKit: default render pipeline = " + pick.name);
            }
        }

        // ------------------------------------------------------------------
        // AdMob
        // ------------------------------------------------------------------
        [MenuItem("GameKit/Ads/1. Import Google Mobile Ads SDK")]
        public static void ImportAdsPackage()
        {
            if (!File.Exists(GameConfig.AdMobPackagePath)) { Debug.LogError("GameKit: AdMob package nahi mila: " + GameConfig.AdMobPackagePath); return; }
#pragma warning disable CS0618
            AssetDatabase.ImportPackage(GameConfig.AdMobPackagePath, false);
#pragma warning restore CS0618
            Debug.Log("GameKit: AdMob SDK import shuru. 'Missing signature' aaye to 'Import Anyway' (Google ka official package hai). Phir Ads/2. Configure.");
        }

        [MenuItem("GameKit/Ads/2. Configure (App ID + defines)")]
        public static void ConfigureAds()
        {
            if (string.IsNullOrEmpty(GameConfig.AdMobAppId))
            {
                Debug.LogError("GameKit: GameConfig.AdMobAppId khali hai — khali App ID ke saath app crash karti hai. Pehle AdMob mein app bana kar ID daalo.");
                return;
            }
            System.Type t = null;
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                t = asm.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings");
                if (t != null) break;
            }
            if (t == null) { Debug.LogError("GameKit: GoogleMobileAdsSettings nahi mila — pehle SDK import karo."); return; }
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var settings = (ScriptableObject)t.GetMethod("LoadInstance", flags).Invoke(null, null);
            t.GetProperty("GoogleMobileAdsAndroidAppId", flags).SetValue(settings, GameConfig.AdMobAppId);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            AddDefine(NamedBuildTarget.Android, "GOOGLE_MOBILE_ADS");
            AddDefine(NamedBuildTarget.Standalone, "GOOGLE_MOBILE_ADS");
            if (!HasDefine(NamedBuildTarget.Android, "KIT_LIVE_ADS")) SetTestAds(true);
            Debug.Log("GameKit: AdMob configure — App ID " + GameConfig.AdMobAppId);
        }

        [MenuItem("GameKit/Ads/Use TEST ads (development)")]
        public static void UseTestAds() => SetTestAds(true);

        [MenuItem("GameKit/Ads/Use LIVE ads (Play Store release)")]
        public static void UseLiveAds() => SetTestAds(false);

        public static void SetTestAds(bool test)
        {
            if (!test && (string.IsNullOrEmpty(GameConfig.BannerId) || string.IsNullOrEmpty(GameConfig.RewardedId) || string.IsNullOrEmpty(GameConfig.InterstitialId)))
            {
                Debug.LogError("GameKit: LIVE ads ke liye GameConfig mein Banner/Rewarded/Interstitial IDs daalo.");
                return;
            }
            foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.Standalone })
            {
                RemoveDefine(target, test ? "KIT_LIVE_ADS" : "KIT_TEST_ADS");
                AddDefine(target, test ? "KIT_TEST_ADS" : "KIT_LIVE_ADS");
            }
            Debug.Log("GameKit: Ads mode = " + (test ? "TEST (Google test IDs)" : "LIVE (real IDs)"));
        }

        private static bool HasDefine(NamedBuildTarget target, string d)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] defs);
            return System.Array.IndexOf(defs, d) >= 0;
        }

        private static void AddDefine(NamedBuildTarget target, string d)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] defs);
            if (System.Array.IndexOf(defs, d) >= 0) return;
            var list = new List<string>(defs) { d };
            PlayerSettings.SetScriptingDefineSymbols(target, list.ToArray());
        }

        private static void RemoveDefine(NamedBuildTarget target, string d)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] defs);
            var list = new List<string>(defs);
            if (list.Remove(d)) PlayerSettings.SetScriptingDefineSymbols(target, list.ToArray());
        }

        // ------------------------------------------------------------------
        // App icon (Unity 6 + minSdk 26: sirf Adaptive icon — background + foreground layer)
        // ------------------------------------------------------------------
        [MenuItem("GameKit/2. Set App Icon")]
        public static void ApplyAppIcon()
        {
            string src = GameConfig.AppIconPath;
            const string dir = "Assets/StarterKit/Generated";
            if (!File.Exists(src)) { Debug.LogWarning("GameKit: icon nahi mila: " + src); return; }
            Directory.CreateDirectory(dir);

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(src));
            Color bgCol = tex.GetPixelBilinear(0.12f, 0.5f); bgCol.a = 1f;

            File.WriteAllBytes(dir + "/icon_full.png", Resize(tex, 512, 1f).EncodeToPNG());
            File.WriteAllBytes(dir + "/icon_fg.png", Resize(tex, 432, 0.74f).EncodeToPNG());
            var bg = new Texture2D(432, 432, TextureFormat.RGBA32, false);
            var px = new Color[432 * 432];
            for (int i = 0; i < px.Length; i++) px[i] = bgCol;
            bg.SetPixels(px); bg.Apply();
            File.WriteAllBytes(dir + "/icon_bg.png", bg.EncodeToPNG());
            AssetDatabase.Refresh();

            foreach (var n in new[] { "icon_full", "icon_fg", "icon_bg" })
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(dir + "/" + n + ".png");
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
            var full = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/icon_full.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/icon_fg.png");
            var bgt = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/icon_bg.png");

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
            var android = NamedBuildTarget.Android;
            int set = 0;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(android))
            {
                var icons = PlayerSettings.GetPlatformIcons(android, kind);
                bool adaptive = kind.ToString().Contains("Adaptive");
                foreach (var ic in icons)
                {
                    if (adaptive && ic.maxLayerCount >= 2) ic.SetTextures(bgt, fg);
                    else ic.SetTexture(full);
                    set++;
                }
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("GameKit: app icon set (" + set + " sizes).");
        }

        private static Texture2D Resize(Texture2D src, int size, float fill)
        {
            var dst = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inner = size * fill, off = (size - inner) * 0.5f;
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - off) / inner, v = (y + 0.5f - off) / inner;
                    px[y * size + x] = (u < 0f || u > 1f || v < 0f || v > 1f) ? clear : src.GetPixelBilinear(u, v);
                }
            dst.SetPixels(px); dst.Apply();
            return dst;
        }

        // ------------------------------------------------------------------
        // Builds
        // ------------------------------------------------------------------
        [MenuItem("GameKit/Build/Quick Test APK (tez, sirf testing)", priority = 20)]
        public static void QuickMenu() => BuildQuickApk(false);

        [MenuItem("GameKit/Build/Quick Test - Build & Run on USB phone", priority = 21)]
        public static void QuickRunMenu() => BuildQuickApk(true);

        [MenuItem("GameKit/Build/FINAL APK (Play Store, IL2CPP ARM64)", priority = 22)]
        public static void FinalMenu() => BuildFinalApk();

        /// <summary>Mono + ARMv7 + Development: C++ compile nahi hota, minutes mein banti hai. Settings baad mein wapas.</summary>
        public static void BuildQuickApk(bool runOnDevice)
        {
            var android = NamedBuildTarget.Android;
            var oldBackend = PlayerSettings.GetScriptingBackend(android);
            var oldArch = PlayerSettings.Android.targetArchitectures;
            try
            {
                EnsureUrpDefault();
                PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.Mono2x);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
                EditorUserBuildSettings.buildAppBundle = false;
                var opts = BuildOptions.Development;
                if (runOnDevice) opts |= BuildOptions.AutoRunPlayer;
                Build(GameConfig.QuickApkPath, opts, "QUICK");
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(android, oldBackend);
                PlayerSettings.Android.targetArchitectures = oldArch;
                AssetDatabase.SaveAssets();
            }
        }

        public static void BuildFinalApk()
        {
            EnsureUrpDefault();
            UseFinalSettings();
            PlayerSettings.Android.bundleVersionCode = GameConfig.VersionCode;
            Build(GameConfig.FinalApkPath, BuildOptions.None, "FINAL");
        }

        private static void Build(string path, BuildOptions opts, string label)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var scenes = new List<string>();
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
            if (scenes.Count == 0 && File.Exists(GameConfig.MainScenePath)) scenes.Add(GameConfig.MainScenePath);
            if (scenes.Count == 0) { Debug.LogError("GameKit: koi scene nahi — GameConfig.MainScenePath dekho."); return; }

            Debug.Log("GameKit: " + label + " APK build shuru...");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = opts,
            });
            var sum = report.summary;
            Debug.Log("GameKit: " + label + " APK BUILD " + sum.result + " — " + sum.totalErrors + " errors, " +
                      (sum.totalSize / (1024f * 1024f)).ToString("F1") + " MB, " + sum.totalTime + " → " + Path.GetFullPath(path));
        }
    }
}
