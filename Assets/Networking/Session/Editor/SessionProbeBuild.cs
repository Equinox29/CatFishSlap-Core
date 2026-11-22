using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatFishSlap.Phase1.Editor
{
    public static class SessionProbeBuild
    {
        [MenuItem("CatFishSlap/Networking/Build Multiplayer Test Player")]
        public static void BuildPlayer()
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..",
                "Builds/Windows/Probes/Networking/CatFishSlapProbe.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Development/NetworkingPrototype.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "CFS_MULTIPLAYER_TEST" }
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("Networking test build failed: " + report.summary.result);
            }

            Debug.Log("[CFS-PROBE] Test player built at " + output);
        }
    }
}
