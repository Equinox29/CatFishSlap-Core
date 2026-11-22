using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatFishSlap.Phase3.Editor
{
    public static class FishBuild
    {
        [MenuItem("CatFishSlap/Fish/Build Multiplayer Test Player")]
        public static void BuildTestPlayer() => Build("Builds/Windows/Probes/Fish/CatFishSlapProbe.exe", true);

        [MenuItem("CatFishSlap/Fish/Build Windows Player")]
        public static void BuildWindowsPlayer() => Build("Builds/Windows/Prototypes/Fish/CatFishSlap.exe", false);

        private static void Build(string location, bool test)
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", location));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Development/FishPrototype.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = test ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = test ? new[] { "CFS_MULTIPLAYER_TEST" } : Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Fish build failed: " + report.summary.result);
            Debug.Log("[CFS-FISH] Built " + output + " test=" + test);
        }
    }
}
