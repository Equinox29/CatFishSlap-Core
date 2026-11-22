using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatFishSlap.Phase4.Editor
{
    public static class SlapBuild
    {
        [MenuItem("CatFishSlap/Match/Build Multiplayer Test Player")]
        public static void BuildTestPlayer() => Build("Builds/Windows/Probes/Match/CatFishSlapProbe.exe", true);

        [MenuItem("CatFishSlap/Match/Build Windows Player")]
        public static void BuildWindowsPlayer() => Build("Builds/Windows/Prototypes/Match/CatFishSlap.exe", false);

        private static void Build(string location, bool test)
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", location));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Development/SlapPrototype.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = test ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = test ? new[] { "CFS_MULTIPLAYER_TEST" } : Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Match build failed: " + report.summary.result);
            Debug.Log("[CFS-MATCH] Built " + output + " test=" + test);
        }
    }
}
