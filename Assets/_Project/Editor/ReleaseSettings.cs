namespace Hidden.Editor
{
    public enum ReleaseOrientation
    {
        Portrait,
        Landscape,
        Auto
    }

    // One source of truth: ReleaseTool.Apply writes these and Verify reads them back.
    public static class ReleaseSettings
    {
        // Irreversible once published.
        public const string ApplicationId = "com.gor903.theghorma";
        // A build with Google's test ads is another app, so the store cannot take it as this one.
        public const string AdTestApplicationId = ApplicationId + ".adtest";
        public const string ProductName = "The Ghorma";
        public const string AdTestProductName = "Ghorma ad test";
        public const string CompanyName = "Gor903";

        public const string VersionName = "0.1.0";

        // Unity 6000.6's AndroidSdkVersions starts at 26, so a lower value would be silently clamped.
        public const int MinSdk = 26;
        public const int TargetSdk = 36;

        public const ReleaseOrientation Orientation = ReleaseOrientation.Portrait;

        // Exactly the scenes that ship, in build order; Verify fails on any difference.
        public static readonly string[] ScenePaths =
        {
            "Assets/_Project/Scenes/Game.unity",
        };

        // Deleting this file silently restores the permissions it strips, so its absence blocks the build.
        public const string ManifestPath = "Assets/Plugins/Android/AndroidManifest.xml";

        public static readonly string[] Permissions =
        {
            "android.permission.INTERNET",
            "android.permission.ACCESS_NETWORK_STATE",
        };

        public static readonly string[] RemovedPermissions = { };

        // Everything the finished bundle asks for; all but the two above are merged in by the ads libraries.
        public static readonly string[] BundlePermissions =
        {
            "android.permission.INTERNET",
            "android.permission.ACCESS_NETWORK_STATE",
            "com.google.android.gms.permission.AD_ID",
            "android.permission.ACCESS_ADSERVICES_AD_ID",
            "android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
            "android.permission.ACCESS_ADSERVICES_TOPICS",
            "android.permission.WAKE_LOCK",
            "android.permission.FOREGROUND_SERVICE",
            ApplicationId + ".DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION",
        };

        public const string ActivityClass = "com.unity3d.player.UnityPlayerGameActivity";

        public const string IconPath = "Assets/_Project/Art/Generated/icon_1024.png";
        public const string AdaptiveForegroundPath = "Assets/_Project/Art/Generated/icon_fg.png";
        public const string AdaptiveBackgroundPath = "Assets/_Project/Art/Generated/icon_bg.png";

        public const string OutputDirectory = "Build";
        public const string BundleName = "hidden.aab";
        public const string AdTestName = "hidden-adtest.apk";

        // Signing comes from the environment; these are only the variable names.
        public const string EnvKeystore = "HIDDEN_KEYSTORE";
        public const string EnvKeystorePass = "HIDDEN_KEYSTORE_PASS";
        public const string EnvKeyAlias = "HIDDEN_KEY_ALIAS";
        public const string EnvKeyPass = "HIDDEN_KEY_PASS";

        // Moves together with Permissions, RemovedPermissions and the custom manifest.
        public const bool RequiresInternet = true;
    }
}
