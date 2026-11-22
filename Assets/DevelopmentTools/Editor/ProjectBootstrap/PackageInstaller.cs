using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace CatFishSlap.Editor
{
    public static class PackageInstaller
    {
        private static readonly string[] Packages =
        {
            "com.unity.netcode.gameobjects",
            "com.unity.transport"
        };

        private static AddAndRemoveRequest request;
        private static double deadline;
        private static bool exitWhenFinished;

        [MenuItem("CatFishSlap/Networking/Install Networking Packages")]
        public static void Install()
        {
            StartInstall(false);
        }

        public static void InstallBatch()
        {
            StartInstall(true);
        }

        private static void StartInstall(bool batch)
        {
            if (request != null && !request.IsCompleted)
            {
                Debug.LogWarning("Networking package installation is already running.");
                return;
            }

            exitWhenFinished = batch;
            request = Client.AddAndRemove(Packages, new string[0]);
            deadline = EditorApplication.timeSinceStartup + 600;
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (!request.IsCompleted)
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    EditorApplication.update -= Poll;
                    Debug.LogError("Package installation timed out.");
                    Finish(2, "Networking package installation timed out.");
                }

                return;
            }

            EditorApplication.update -= Poll;
            if (request.Status == StatusCode.Success)
            {
                var installed = string.Join(", ", request.Result.Select(package => package.name + "@" + package.version));
                Debug.Log("Installed packages: " + installed);
                Finish(0, "Installed networking packages: " + installed);
            }
            else
            {
                Debug.LogError("Package installation failed: " + request.Error?.message);
                Finish(1, "Networking package installation failed. Check the Console.");
            }
        }

        private static void Finish(int code, string message)
        {
            request = null;
            if (exitWhenFinished)
            {
                EditorApplication.Exit(code);
            }
            else
            {
                EditorUtility.DisplayDialog("CatFishSlap Phase 1", message, "OK");
            }
        }
    }
}
