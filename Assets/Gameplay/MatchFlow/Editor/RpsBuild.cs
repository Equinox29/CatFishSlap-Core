using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatFishSlap.Phase2.Editor
{
    public static class RpsBuild
    {
        [MenuItem("CatFishSlap/RPS/Build Multiplayer Test Player")]
        public static void BuildTestPlayer() => Build("Builds/Windows/Probes/RPS/CatFishSlapProbe.exe", true);

        [MenuItem("CatFishSlap/RPS/Build Windows Player")]
        public static void BuildWindowsPlayer() => Build("Builds/Windows/Prototypes/RPS/CatFishSlap.exe", false);

        private static void Build(string location, bool test)
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", location));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Development/RpsPrototype.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = test ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = test ? new[] { "CFS_MULTIPLAYER_TEST" } : Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("RPS build failed: " + report.summary.result);
            Debug.Log("[CFS-RPS] Built " + output + " test=" + test);
        }
    }
}
