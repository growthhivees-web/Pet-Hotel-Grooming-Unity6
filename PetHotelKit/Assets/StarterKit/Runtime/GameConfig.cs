namespace GameKit
{
    /// <summary>
    /// HAR NAYI GAME MEIN SIRF YE FILE BADLO.
    /// Naam, package, AdMob IDs, icon aur scene — sab ek jagah.
    /// </summary>
    public static class GameConfig
    {
        // ---- Game ki pehchaan ----
        public const string ProductName = "Pet Hotel & Grooming";
        public const string CompanyName = "Digital Brand Hive";
        public const string PackageId = "com.digitalbrandhive.pethotelgrooming";   // har game ka alag, baad mein badal nahi sakte
        public const string Version = "1.0.0";
        public const int VersionCode = 1;                                    // har Play Store upload par +1

        // ---- Files ----
        public const string MainScenePath = "Assets/Scenes/MainScene.unity";
        public const string AppIconPath = "Assets/Art/Icons/Logo/app_icon.png";  // 512x512 PNG
        public const string FinalApkPath = "Builds/Game.apk";
        public const string QuickApkPath = "Builds/Game_QUICK_TEST.apk";
        public const string AdMobPackagePath = "Docs/AdMob_SDK/GoogleMobileAds-v11.7.0.unitypackage";

        // ---- AdMob (AdMob console > Apps > Add app se milte hain) ----
        // TEST mode: IDs khali hain, is liye sirf Google ke TEST ads chalenge.
        // LIVE IDs Pet Hotel ke liye AdMob mein NAYA app bana kar dalo — doosri games wale IDs kabhi use mat karo.
        // App ID khali ho to ads configure nahi honge (khali App ID ke saath app crash karti hai).
        public const string AdMobAppId = "";             // ca-app-pub-XXXXXXXXXXXXXXXX~YYYYYYYYYY
        public const string BannerId = "";               // ca-app-pub-.../...
        public const string RewardedId = "";
        public const string InterstitialId = "";

        // ---- Privacy policy ka online link (Play Store ke liye zaroori) ----
        public const string PrivacyPolicyUrl = "";
    }
}
