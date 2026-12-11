using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PetHotelGrooming
{
    /// <summary>
    /// Ek click mein poora game: PetHotel > Build Full Game.
    /// Icons ko Sprite banata hai, base URP material set karta hai,
    /// MainScene banata hai (PetHotelGame component ke saath, saare assets assign),
    /// Build Settings aur Player Settings (naam, package, portrait) set karta hai.
    /// </summary>
    [InitializeOnLoad]
    public static class PetHotelBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainScene.unity";

        // Project folder mein ye files bana kar editor ko bahar se bhi chala sakte hain
        // (pethotel_build.flag, pethotel_play.flag, pethotel_stop.flag, pethotel_reset.flag, pethotel_refresh.flag).
        private static double nextPoll;

        static PetHotelBuilder()
        {
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1.0;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            if (Take("pethotel_refresh.flag")) AssetDatabase.Refresh();
            if (Take("pethotel_reset.flag")) ResetSave();
            if (Take("pethotel_build.flag") && !EditorApplication.isPlaying) BuildFullGame();
            if (Take("pethotel_stop.flag") && EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            if (Take("pethotel_play.flag") && !EditorApplication.isPlaying)
            {
                if (SceneManager.GetActiveScene().path != ScenePath && File.Exists(ScenePath))
                    EditorSceneManager.OpenScene(ScenePath);
                EditorApplication.isPlaying = true;
            }
            if (Take("pethotel_apk.flag") && !EditorApplication.isPlaying) BuildApk();
            if (Take("pethotel_import_ads.flag")) ImportAdsPackage();
            if (Take("pethotel_config_ads.flag")) ConfigureAds();
            if (Take("pethotel_ads_live.flag")) SetTestAds(false);
            if (Take("pethotel_ads_test.flag")) SetTestAds(true);
            if (Take("pethotel_icon.flag")) ApplyAppIcons();
            if (EditorApplication.isPlaying && Take("pethotel_shot.flag")) ScreenCapture.CaptureScreenshot("pethotel_shot.png");
            if (EditorApplication.isPlaying && Take("pethotel_overview.flag"))
            {
                var cam = Camera.main;
                var cc = cam.GetComponent<CameraController>();
                if (cc != null) cc.enabled = false;
                cam.farClipPlane = 500f;
                cam.transform.position = new Vector3(0f, 150f, 25f);
                cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) if (c.renderMode == RenderMode.ScreenSpaceOverlay) c.enabled = false;
            }
            if (Take("pethotel_quickapk.flag") && !EditorApplication.isPlaying) BuildQuickApk(false);
            if (Take("pethotel_quickrun.flag") && !EditorApplication.isPlaying) BuildQuickApk(true);
        }

        // ------------------------------------------------------------------
        // AdMob
        // ------------------------------------------------------------------
        // TEST App ID (Google ka official test ID) — default. Is se account safe rehta hai.
        private const string AdMobAppId = "ca-app-pub-3940256099942544~3342526615";
        // TODO: Farhan — Pet Hotel & Grooming ke liye AdMob mein NAYA app banao aur uska LIVE App ID yahan daalo.
        // Rickshaw ke AdMob IDs yahan KABHI use mat karo (alag game = alag AdMob app).
        // LIVE App ID AdManager.cs (PHG_LIVE_ADS branch) aur GoogleMobileAdsSettings mein bhi daalna hai.
        private const string AdMobLiveAppId = ""; // TODO: Pet Hotel LIVE AdMob App ID (ca-app-pub-...~...)

        [MenuItem("PetHotel/Ads/1. Import Google Mobile Ads SDK")]
        public static void ImportAdsPackage()
        {
            const string pkg = "Docs/AdMob_SDK/GoogleMobileAds-v11.7.0.unitypackage";
            if (!File.Exists(pkg)) { Debug.LogError("PetHotel: AdMob package nahi mila: " + pkg); return; }
            AssetDatabase.ImportPackage(pkg, false);
            Debug.Log("PetHotel: AdMob SDK import ho gaya. Ab 'Ads/2. Configure' chalao.");
        }

        [MenuItem("PetHotel/Ads/2. Configure (App ID + defines)")]
        public static void ConfigureAds()
        {
            // GoogleMobileAdsSettings internal class hai — reflection se App ID set karte hain
            System.Type t = null;
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                t = asm.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings");
                if (t != null) break;
            }
            if (t == null) { Debug.LogError("PetHotel: GoogleMobileAdsSettings nahi mila — pehle SDK import karo."); return; }
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var settings = (ScriptableObject)t.GetMethod("LoadInstance", flags).Invoke(null, null);
            t.GetProperty("GoogleMobileAdsAndroidAppId", flags).SetValue(settings, AdMobAppId);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            AddDefine(UnityEditor.Build.NamedBuildTarget.Android, "GOOGLE_MOBILE_ADS");
            AddDefine(UnityEditor.Build.NamedBuildTarget.Standalone, "GOOGLE_MOBILE_ADS");
            if (!HasDefine(UnityEditor.Build.NamedBuildTarget.Android, "PHG_LIVE_ADS")) SetTestAds(true);
            Debug.Log("PetHotel: AdMob configure — App ID " + AdMobAppId + ", GOOGLE_MOBILE_ADS define on.");
        }

        /// <summary>Test ads: Google ke test unit IDs (apne phone par testing ke liye — account safe).
        /// Live ads: real unit IDs (sirf Play Store release ke liye).</summary>
        [MenuItem("PetHotel/Ads/Use TEST ads (development)")]
        public static void UseTestAds() => SetTestAds(true);

        [MenuItem("PetHotel/Ads/Use LIVE ads (Play Store release)")]
        public static void UseLiveAds() => SetTestAds(false);

        private static void SetTestAds(bool test)
        {
            foreach (var target in new[] { UnityEditor.Build.NamedBuildTarget.Android, UnityEditor.Build.NamedBuildTarget.Standalone })
            {
                RemoveDefine(target, test ? "PHG_LIVE_ADS" : "PHG_TEST_ADS");
                AddDefine(target, test ? "PHG_TEST_ADS" : "PHG_LIVE_ADS");
            }
            Debug.Log("PetHotel: Ads mode = " + (test ? "TEST (Google test IDs)" : "LIVE (real IDs)"));
        }

        private static bool HasDefine(UnityEditor.Build.NamedBuildTarget target, string d)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] defs);
            return System.Array.IndexOf(defs, d) >= 0;
        }

        private static void AddDefine(UnityEditor.Build.NamedBuildTarget target, string d)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] defs);
            if (System.Array.IndexOf(defs, d) >= 0) return;
            var list = new System.Collections.Generic.List<string>(defs) { d };
            PlayerSettings.SetScriptingDefineSymbols(target, list.ToArray());
        }

        private static void RemoveDefine(UnityEditor.Build.NamedBuildTarget target, string d)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] defs);
            var list = new System.Collections.Generic.List<string>(defs);
            if (list.Remove(d)) PlayerSettings.SetScriptingDefineSymbols(target, list.ToArray());
        }

        public const string ApkPath = "Builds/PetHotelGrooming.apk";

        [MenuItem("PetHotel/Build Android APK", priority = 1)]
        public static void BuildApk()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("PetHotel: pehle Play mode band karo."); return; }
            if (!File.Exists(ScenePath)) BuildFullGame();
            ApplyPlayerSettings();

            // Default render pipeline khaali ho to URP Android build se 3D shaders (ForwardLit) hata deta hai —
            // phone par sirf UI dikhta tha. Mobile URP asset ko default banao.
            var mobileUrp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobileUrp != null && UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null)
            {
                UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = mobileUrp;
                AssetDatabase.SaveAssets();
            }

            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Sirf OpenGLES3: har Android phone par chalta hai, aur shaders aadhe compile hote hain (build tez)
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.bundleVersionCode = 1;
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory("Builds");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            Debug.Log("PetHotel: APK build shuru...");
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log("PetHotel: APK BUILD " + s.result + " — " + s.totalErrors + " errors, " +
                      (s.totalSize / (1024f * 1024f)).ToString("F1") + " MB, " + s.totalTime + " → " + Path.GetFullPath(ApkPath));
        }

        // ------------------------------------------------------------------
        // QUICK TEST APK — sirf testing ke liye (Play Store ke liye nahi)
        // Mono + ARMv7 + Development build: IL2CPP (C++ compile) wala lamba step nahi hota, isliye minutes mein banti hai.
        // Phone ke errors Unity Console mein dikhte hain. Build ke baad Final (IL2CPP/ARM64) settings wapas laga di jati hain.
        // ------------------------------------------------------------------
        private const string QuickApkPath = "Builds/PetHotelGrooming_QUICK_TEST.apk";

        [MenuItem("PetHotel/Quick Test APK (tez, sirf testing)")]
        public static void QuickApkMenu() => BuildQuickApk(false);

        [MenuItem("PetHotel/Quick Test - Build & Run on USB phone")]
        public static void QuickRunMenu() => BuildQuickApk(true);

        public static void BuildQuickApk(bool runOnDevice)
        {
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            var oldBackend = PlayerSettings.GetScriptingBackend(android);
            var oldArch = PlayerSettings.Android.targetArchitectures;
            try
            {
                PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.Mono2x);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
                EditorUserBuildSettings.buildAppBundle = false;
                Directory.CreateDirectory("Builds");

                var opts = BuildOptions.Development;
                if (runOnDevice) opts |= BuildOptions.AutoRunPlayer;
                Debug.Log("PetHotel: QUICK test APK build shuru...");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = QuickApkPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = opts,
                });
                var s = report.summary;
                Debug.Log("PetHotel: QUICK APK BUILD " + s.result + " — " + s.totalErrors + " errors, " +
                          (s.totalSize / (1024f * 1024f)).ToString("F1") + " MB, " + s.totalTime + " → " + Path.GetFullPath(QuickApkPath));
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(android, oldBackend);
                PlayerSettings.Android.targetArchitectures = oldArch;
                AssetDatabase.SaveAssets();
            }
        }

        private static bool Take(string flag)
        {
            if (!File.Exists(flag)) return false;
            File.Delete(flag);
            return true;
        }

        [MenuItem("PetHotel/Reset Save (naya game)")]
        public static void ResetSave()
        {
            PlayerPrefs.DeleteKey("PHG_Game_Save_v1");
            PlayerPrefs.Save();
            Debug.Log("PetHotel: save reset ho gaya.");
        }

        [MenuItem("PetHotel/Build Full Game", priority = 0)]
        public static void BuildFullGame()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("PetHotel: pehle Play mode band karo."); return; }

            ImportIconsAsSprites();
            Material baseMat = EnsureBaseMaterial();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.74f, 0.9f, 1f);
            cam.farClipPlane = 300f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraController>();
            camGo.transform.position = new Vector3(0f, 20f, -19f);
            camGo.transform.rotation = Quaternion.Euler(50f, 0f, 0f);

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.color = new Color(1f, 0.93f, 0.8f);
            sun.intensity = 1.25f;
            sunGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            var gameGo = new GameObject("PetHotelGame");
            var game = gameGo.AddComponent<PetHotelGame>();
            game.baseMaterial = baseMat;
            game.headFont = Load<Font>("Assets/Art/Fonts/Baloo2-ExtraBold.ttf");
            game.bodyFont = Load<Font>("Assets/Art/Fonts/Poppins-SemiBold.ttf");
            // Manager (player) + staff — Quaternius characters (CC0)
            game.receptionistPrefab = Load<GameObject>("Assets/Art/Models/Quaternius/Casual_Female.fbx");
            game.groomerPrefab = Load<GameObject>("Assets/Art/Models/Quaternius/Worker_Female.fbx");
            game.vetPrefab = Load<GameObject>("Assets/Art/Models/Quaternius/Casual_Male.fbx");
            game.staffPrefabs = LoadAll<GameObject>(
                "Assets/Art/Models/Quaternius/Casual_Female.fbx",   // 0 Ayesha — Receptionist
                "Assets/Art/Models/Quaternius/Worker_Male.fbx",     // 1 Bilal — Feeder
                "Assets/Art/Models/Quaternius/Worker_Female.fbx",   // 2 Sana — Groomer
                "Assets/Art/Models/Quaternius/Casual_Male.fbx",     // 3 Dr. Imran — Vet
                "Assets/Art/Models/Quaternius/Casual2_Female.fbx",  // 4 Jani — Cleaner
                "Assets/Art/Models/Quaternius/Casual3_Male.fbx");   // 5 Chotu — Play Attendant
            // Pet owners — baaki Quaternius characters (CC0)
            game.ownerPrefabs = LoadAll<GameObject>(
                "Assets/Art/Models/Quaternius/driver_01.fbx",
                "Assets/Art/Models/Quaternius/driver_02.fbx",
                "Assets/Art/Models/Quaternius/passenger_market.fbx",
                "Assets/Art/Models/Quaternius/passenger_student.fbx",
                "Assets/Art/Models/Quaternius/passenger_traveler.fbx",
                "Assets/Art/Models/Quaternius/passenger_eid.fbx",
                "Assets/Art/Models/Quaternius/Casual2_Male.fbx",
                "Assets/Art/Models/Quaternius/Casual3_Female.fbx",
                "Assets/Art/Models/Quaternius/Casual_Bald.fbx",
                "Assets/Art/Models/Quaternius/Chef_Male.fbx");
            // Pets — Kenney Cube Pets (CC0): dog, cat, bunny, parrot, panda, fox, penguin
            game.petPrefabs = LoadAll<GameObject>(
                "Assets/Art/Models/Kenney_CubePets/animal-dog.fbx",
                "Assets/Art/Models/Kenney_CubePets/animal-cat.fbx",
                "Assets/Art/Models/Kenney_CubePets/animal-bunny.fbx",
                "Assets/Art/Models/Kenney_CubePets/animal-parrot.fbx",
                "Assets/Art/Models/Kenney_CubePets/animal-panda.fbx",
                "Assets/Art/Models/Kenney_CubePets/animal-fox.fbx",
                "Assets/Art/Models/Kenney_CubePets/animal-penguin.fbx");
            game.treePrefabs = LoadAll<GameObject>(
                "Assets/Art/Models/Kenney_Nature/tree_oak.fbx",
                "Assets/Art/Models/Kenney_Nature/tree_default.fbx",
                "Assets/Art/Models/Kenney_Nature/tree_palm.fbx",
                "Assets/Art/Models/Kenney_Nature/tree_detailed.fbx",
                "Assets/Art/Models/Kenney_Nature/tree_tall.fbx",
                "Assets/Art/Models/Kenney_Nature/plant_bushLarge.fbx");
            game.carPrefabs = LoadAll<GameObject>(
                "Assets/Art/Models/Kenney_CarKit/taxi.fbx",
                "Assets/Art/Models/Kenney_CarKit/sedan.fbx",
                "Assets/Art/Models/Kenney_CarKit/van.fbx");
            // Hotel furniture (Kenney, CC0)
            game.tablePrefab = Load<GameObject>("Assets/Art/Models/Kenney_Furniture/table.fbx");
            game.tableRoundPrefab = Load<GameObject>("Assets/Art/Models/Kenney_Furniture/tableRound.fbx");
            game.chairPrefab = Load<GameObject>("Assets/Art/Models/Kenney_Furniture/chair.fbx");
            game.benchPrefab = Load<GameObject>("Assets/Art/Models/Kenney_Furniture/bench.fbx");

            const string hud = "Assets/Art/Icons/HUD/";
            game.coinSprite = Load<Sprite>(hud + "icon_coin.png");
            game.adSprite = Load<Sprite>(hud + "icon_watch_ad.png");
            game.boostSprite = Load<Sprite>(hud + "icon_2x_boost.png");
            game.lockSprite = Load<Sprite>(hud + "icon_lock.png");
            game.unlockIcon = Load<Sprite>(hud + "icon_unlock.png");
            game.staffIcon = Load<Sprite>(hud + "icon_driver.png");
            game.upgradeIcon = Load<Sprite>(hud + "icon_speed.png");
            game.tablesIcon = Load<Sprite>(hud + "icon_capacity.png");
            game.closeIcon = Load<Sprite>(hud + "icon_close.png");
            game.soundOnIcon = Load<Sprite>(hud + "icon_sound_on.png");
            game.soundOffIcon = Load<Sprite>(hud + "icon_sound_off.png");
            game.settingsIcon = Load<Sprite>(hud + "icon_settings.png");
            game.giftIcon = Load<Sprite>(hud + "icon_gift_cash.png");
            game.pawSprite = Load<Sprite>(hud + "icon_paw.png");
            game.boneSprite = Load<Sprite>(hud + "icon_bone.png");
            game.bowlSprite = Load<Sprite>(hud + "icon_bowl.png");
            game.heartSprite = Load<Sprite>(hud + "icon_heart.png");
            game.brushSprite = Load<Sprite>(hud + "icon_brush.png");
            game.ballSprite = Load<Sprite>(hud + "icon_ball.png");

            const string sfx = "Assets/Art/Audio/SFX/";
            game.sfxCoin = Load<AudioClip>(sfx + "sfx_coin_collect.ogg");
            game.sfxCoinsPile = Load<AudioClip>(sfx + "sfx_coins_pile.ogg");
            game.sfxBell = Load<AudioClip>(sfx + "sfx_bell.ogg");
            game.sfxCashRegister = Load<AudioClip>(sfx + "sfx_cash_register.ogg");
            game.sfxClick = Load<AudioClip>(sfx + "sfx_ui_click.ogg");
            game.sfxUnlock = Load<AudioClip>(sfx + "sfx_unlock_route.ogg");
            game.sfxUpgrade = Load<AudioClip>(sfx + "sfx_upgrade.ogg");
            game.sfxEvent = Load<AudioClip>(sfx + "sfx_event_alert.ogg");
            game.sfxServe = Load<AudioClip>(sfx + "sfx_serve.ogg");
            game.sfxThunder = Load<AudioClip>(sfx + "sfx_thunder.ogg");
            game.sfxTruckHorn = Load<AudioClip>(sfx + "sfx_truck_horn.ogg");
            game.sfxSizzle = Load<AudioClip>(sfx + "sfx_sizzle.ogg");
            game.sfxRain = Load<AudioClip>(sfx + "sfx_rain_ambience.ogg");
            game.sfxCrickets = null; // Crickets ambience: koi CC0 source nahi mila — intentionally khaali (README dekhein)
            game.sfxTraffic = Load<AudioClip>(sfx + "sfx_traffic.ogg");
            // NOTE: background music intentionally khaali hai — CC0 music loop pack mein nahi mila
            // (Kenney music jingles sirf ~1 sec ke stingers hain). Music ke liye README dekhein:
            // koi CC0 loop (Kenney / FreeMusicArchive CC0) milne par bgm_pethotel_day/night.ogg
            // yahan assign kar dein. Music ke baghair bhi game poori chalti hai (null-safe).
            game.musicDay = null;
            game.musicNight = null;

            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("PetHotel: FULL GAME READY — MainScene bana aur save hua. Play dabao!");
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = "Pet Hotel & Grooming";
            PlayerSettings.companyName = "Digital Brand Hive";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.digitalbrandhive.pethotelgrooming");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            ApplyAppIcons();
        }

        /// <summary>
        /// Android launcher icon: Unity 6 mein Android ke "platform icons" (Adaptive / Round / Legacy) set karne padte hain,
        /// sirf default icon kaafi nahi. Adaptive icon ke liye background (sabz) + foreground (logo, safe zone mein) layers banate hain.
        /// </summary>
        [MenuItem("PetHotel/Set App Icon")]
        public static void ApplyAppIcons()
        {
            const string src = "Assets/Art/Icons/Logo/app_icon.png";
            const string dir = "Assets/Art/AppIcon";
            if (!File.Exists(src)) { Debug.LogWarning("PetHotel: app_icon.png nahi mila"); return; }
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Art", "AppIcon");

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(src));
            Color bgCol = tex.GetPixelBilinear(0.12f, 0.5f); bgCol.a = 1f;

            // Legacy / round: poora logo
            File.WriteAllBytes(dir + "/icon_full.png", Resize(tex, 512, 1f, new Color(0, 0, 0, 0)).EncodeToPNG());
            // Adaptive foreground: logo 432px canvas ke beech 74% par (launcher mask safe zone)
            File.WriteAllBytes(dir + "/icon_fg.png", Resize(tex, 432, 0.74f, new Color(0, 0, 0, 0)).EncodeToPNG());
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

            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
            var android = UnityEditor.Build.NamedBuildTarget.Android;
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
                Debug.Log("PetHotel: icon kind " + kind + " -> " + icons.Length + " sizes");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.SaveAssetIfDirty(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            Debug.Log("PetHotel: Android app icons set (" + set + " sizes, adaptive + round + legacy).");
        }

        private static Texture2D Resize(Texture2D src, int size, float fill, Color clear)
        {
            var dst = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float inner = size * fill, off = (size - inner) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - off) / inner, v = (y + 0.5f - off) / inner;
                    px[y * size + x] = (u < 0f || u > 1f || v < 0f || v > 1f) ? clear : src.GetPixelBilinear(u, v);
                }
            dst.SetPixels(px); dst.Apply();
            return dst;
        }

        private static Material EnsureBaseMaterial()
        {
            const string path = "Assets/Art/Materials/PHG_Base.mat";
            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials")) AssetDatabase.CreateFolder("Assets/Art", "Materials");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetFloat("_Smoothness", 0.35f);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static void ImportIconsAsSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Icons" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti && ti.textureType != TextureImporterType.Sprite)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.alphaIsTransparency = true;
                    ti.mipmapEnabled = false;
                    ti.SaveAndReimport();
                }
            }
        }

        private static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Debug.LogWarning("PetHotel: asset nahi mila: " + path);
            return a;
        }

        private static T[] LoadAll<T>(params string[] paths) where T : Object
        {
            var list = new System.Collections.Generic.List<T>();
            foreach (var p in paths) { var a = Load<T>(p); if (a != null) list.Add(a); }
            return list.ToArray();
        }
    }
}
