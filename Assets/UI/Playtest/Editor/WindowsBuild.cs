using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatFishSlap.Phase5.Editor
{
    public static class WindowsBuild
    {
        public static void BuildResultVisualProbe()
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..",
                "Builds/Windows/Probes/Result/CatFishSlapVisualProbe.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MultiplayerSceneBuilder.ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "CFS_MULTIPLAYER_TEST" }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Result visual probe build failed: " + report.summary.result);
            Debug.Log("[CFS-RESULT-PROBE] Built " + output + " result=" + report.summary.result);
        }

        [MenuItem("CatFishSlap/Playtest/Build Playable Windows Game")]
        public static void BuildWindowsPlayer()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MultiplayerSceneBuilder.ScenePath) == null)
                throw new InvalidOperationException("Create the multiplayer scene before building.");
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..",
                "Builds/Windows/CatFishSlap.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MultiplayerSceneBuilder.ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
                extraScriptingDefines = Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build failed: " + report.summary.result);
            Debug.Log("[CFS-PLAYTEST] Built " + output + " result=" + report.summary.result);
        }
    }
}
