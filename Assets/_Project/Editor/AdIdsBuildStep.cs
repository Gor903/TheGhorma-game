using System;
using System.IO;
using Hidden.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hidden.Editor
{
    // The IDs never enter the repo: each Android build writes them into ignored assets, or stops here.
    public sealed class AdIdsBuildStep : IPreprocessBuildWithReport
    {
        const string UnitsPath = "Assets/Resources/" + AdUnits.ResourceName + ".json";
        const string PluginSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        const string PluginSettingsType = "GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor";
        const string PluginAppId = "adMobAndroidAppId";
        const string PluginRegion = "debugGeography";
        const string PluginTestDevices = "testDeviceHashedIds";

        // Before the plugin's own steps, which start at -1 and read the app ID written here.
        public int callbackOrder => -10;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            string package = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            AdIds ids = AdIds.For(package, Environment.GetEnvironmentVariable);
            var problems = ids.Problems(package);
            if (package == ReleaseSettings.AdTestApplicationId && EditorUserBuildSettings.buildAppBundle)
                problems.Add("An ad test build is an APK, which the store does not take.");
            if (problems.Count > 0) throw new BuildFailedException("Ad IDs: " + string.Join(" ", problems));
            Write(ids);
        }

        static void Write(AdIds ids)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(UnitsPath));
            File.WriteAllText(UnitsPath, JsonUtility.ToJson(new AdUnits { money = ids.Money, item = ids.Item }));
            AssetDatabase.ImportAsset(UnitsPath, ImportAssetOptions.ForceSynchronousImport);

            // The plugin's settings class is internal, so its fields are reached through serialization.
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PluginSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance(Type.GetType(PluginSettingsType, true));
                Directory.CreateDirectory(Path.GetDirectoryName(PluginSettingsPath));
                AssetDatabase.CreateAsset(settings, PluginSettingsPath);
            }
            var fields = new SerializedObject(settings);
            Field(fields, PluginAppId).stringValue = ids.App;
            Field(fields, PluginRegion).intValue = 0;
            Field(fields, PluginTestDevices).ClearArray();
            fields.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static SerializedProperty Field(SerializedObject settings, string name) =>
            settings.FindProperty(name) ?? throw new BuildFailedException($"The ads plugin's settings have no '{name}'; the plugin changed.");
    }
}
