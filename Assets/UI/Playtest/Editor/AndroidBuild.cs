using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatFishSlap.Phase5.Editor
{
    // Headless: -batchmode -executeMethod CatFishSlap.Phase5.Editor.AndroidBuild.BuildDebugApk
    // Output: ../Builds/Android/CatFishSlap-debug.apk (kept outside the project, like the Windows build).
    public static class AndroidBuild
    {
        public const string PackageId = "com.equinox29.catfishslap";

        [MenuItem("CatFishSlap/Android/Apply Player Settings")]
        public static void ApplySettings()
        {
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, PackageId);
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.forceInternetPermission = true; // LAN multiplayer
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-APK] player settings applied: " + PackageId);
        }

        [MenuItem("CatFishSlap/Android/Build Debug APK")]
        public static void BuildDebugApk()
        {
            ApplySettings();
            var outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Android"));
            Directory.CreateDirectory(outDir);
            var apk = Path.Combine(outDir, "CatFishSlap-debug.apk");
            EditorUserBuildSettings.buildAppBundle = false;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MultiplayerGame.unity" },
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[CFS-APK] result=" + report.summary.result + " size=" + report.summary.totalSize +
                " errors=" + report.summary.totalErrors + " path=" + apk);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
