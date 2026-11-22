using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CatFishSlap.DevelopmentTools.Editor
{
    public static class MigrationValidation
    {
        public static void ValidateProject()
        {
            const string playableScene = "Assets/Scenes/MultiplayerGame.unity";
            var buildScenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).ToArray();
            if (buildScenes.Length == 0 || buildScenes[0].path != playableScene)
                throw new InvalidOperationException("Multiplayer game scene is not first in Build Settings.");

            var sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
            var scenesChecked = 0;
            foreach (var guid in sceneGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var missing = scene.GetRootGameObjects().Sum(CountMissingScripts);
                Debug.Log("[CFS-MIGRATION] SCENE " + path + " missingScripts=" + missing);
                if (missing != 0) throw new InvalidOperationException("Missing scene scripts: " + path);
                scenesChecked++;
            }

            var prefabsChecked = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (CountMissingScripts(root) != 0)
                        throw new InvalidOperationException("Missing prefab scripts: " + path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                prefabsChecked++;
            }

            var assetsChecked = 0;
            foreach (var path in AssetDatabase.GetAllAssetPaths().Where(path =>
                         path.StartsWith("Assets/", StringComparison.Ordinal) && path.EndsWith(".asset", StringComparison.Ordinal)))
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                    throw new InvalidOperationException("Asset failed to load: " + path);
                assetsChecked++;
            }

            Debug.Log("[CFS-MIGRATION] PASS scenes=" + scenesChecked + " prefabs=" + prefabsChecked +
                      " assets=" + assetsChecked + " buildScene=" + buildScenes[0].path);
        }

        private static int CountMissingScripts(GameObject root)
        {
            var count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            foreach (Transform child in root.transform) count += CountMissingScripts(child.gameObject);
            return count;
        }
    }
}
