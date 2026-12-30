using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TrashEmpire.Editor
{
    internal static class RuStoreBuild
    {
        [Serializable] sealed class Units { public string rewarded = "", interstitial = ""; }

        [MenuItem("Tools/Trash Empire/RuStore/Development APK")]
        static void Development() => Build(true);

        [MenuItem("Tools/Trash Empire/RuStore/Signed APK (Demo Ads)")]
        static void SignedDemo() => Build(false, true);

        [MenuItem("Tools/Trash Empire/RuStore/Signed APK (Release)")]
        static void Release() => Build(false);

        static void Build(bool development, bool demoAds = false)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch to Android first.");
            var target = NamedBuildTarget.Android;
            var flags = PlayerSettings.GetScriptingDefineSymbols(target).Split(';');
            if (!flags.Contains("RUSTORE") || flags.Contains("ADS_TEST"))
                throw new BuildFailedException("Select RUSTORE and disable ADS_TEST.");
            if (!development && (!PlayerSettings.Android.useCustomKeystore ||
                string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName)))
                throw new BuildFailedException("Configure release signing in Publishing Settings.");
            if (demoAds && !flags.Contains("ADS_YANDEX_MOBILE"))
                throw new BuildFailedException("Enable ADS_YANDEX_MOBILE for the signed demo.");
            if (flags.Contains("ADS_YANDEX_MOBILE")) {
                var asset = Resources.Load<TextAsset>("MobileAdUnits");
                var units = asset ? JsonUtility.FromJson<Units>(asset.text) : null;
                if (units == null || string.IsNullOrWhiteSpace(units.rewarded) ||
                    string.IsNullOrWhiteSpace(units.interstitial))
                    throw new BuildFailedException("Set both ad units in Resources/MobileAdUnits.json.");
                if (demoAds && (units.rewarded != "demo-rewarded-yandex" || units.interstitial != "demo-interstitial-yandex"))
                    throw new BuildFailedException("Signed APK (Demo Ads) requires both Yandex demo IDs.");
                if (!development && !demoAds && (!units.rewarded.StartsWith("R-M-") || !units.interstitial.StartsWith("R-M-")))
                    throw new BuildFailedException("Release requires real ad units. For testing use Signed APK (Demo Ads).");
            }
            if (flags.Contains("PAY_RUSTORE")) {
                var settings = AssetDatabase.FindAssets("t:PayClientSettings")
                    .Select(id => AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(id)))
                    .FirstOrDefault();
                if (!settings) throw new BuildFailedException("Configure Window/RuStoreSDK/Settings/PayClient.");
                var pay = new SerializedObject(settings);
                foreach (var field in new[] { "consoleApplicationId", "deeplinkScheme" })
                    if (string.IsNullOrWhiteSpace(pay.FindProperty(field)?.stringValue))
                        throw new BuildFailedException("Missing RuStore setting " + field);
            }
            var aa = AddressableAssetSettingsDefaultObject.Settings;
            if (!aa) throw new BuildFailedException("Addressables settings missing.");
            var mode = aa.BuildAddressablesWithPlayerBuild;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            string dir = "Builds/RuStore";
            Directory.CreateDirectory(dir);
            string suffix = development ? "dev" : demoAds ? "signed-demo-ads" : "release";
            string path = $"{dir}/trash-empire-{PlayerSettings.Android.bundleVersionCode}-{suffix}-{DateTime.Now:yyyyMMdd-HHmmss}.apk";
            try {
                aa.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                using var city = new CityMeshSections();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    target = BuildTarget.Android,
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => city.Prepare(s.path)).ToArray(),
                    locationPathName = path,
                    extraScriptingDefines = demoAds ? new[] { "TRASH_FRAME_STATS" } : Array.Empty<string>(),
                    options = development ? BuildOptions.Development : BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded || !File.Exists(path))
                    throw new BuildFailedException("RuStore APK build failed.");
                Debug.Log("Built " + path);
            } finally {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
                EditorUserBuildSettings.buildAppBundle = bundle;
                aa.BuildAddressablesWithPlayerBuild = mode;
            }
        }
    }
}
