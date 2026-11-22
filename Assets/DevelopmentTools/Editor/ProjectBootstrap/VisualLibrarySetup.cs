using System;
using CatFishSlap.Art;
using UnityEditor;
using UnityEngine;

namespace CatFishSlap.Editor
{
    public static class VisualLibrarySetup
    {
        private const string ArtRoot = "Assets/Art";
        private const string LibraryPath = ArtRoot + "/GameVisualLibrary.asset";

        [MenuItem("CatFishSlap/Art/Prepare Visual Library")]
        public static void Prepare()
        {
            if (!AssetDatabase.IsValidFolder(ArtRoot))
                throw new InvalidOperationException("The existing Assets/Art folder is missing.");

            foreach (var name in new[] { "RPSCards", "FishCards", "Board", "UI", "Backgrounds", "SlapRound" })
                if (!AssetDatabase.IsValidFolder(ArtRoot + "/" + name))
                    AssetDatabase.CreateFolder(ArtRoot, name);

            var existing = AssetDatabase.LoadMainAssetAtPath(LibraryPath);
            if (existing != null && !(existing is GameVisualLibrary))
                throw new InvalidOperationException(LibraryPath + " already contains a different asset.");

            var library = existing as GameVisualLibrary;
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<GameVisualLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            AssetDatabase.SaveAssets();
            Verify();
            Selection.activeObject = library;
            EditorGUIUtility.PingObject(library);
        }

        [MenuItem("CatFishSlap/Art/Verify Visual Library")]
        public static void Verify()
        {
            var library = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>(LibraryPath);
            if (library == null)
                throw new InvalidOperationException("Visual library is missing at " + LibraryPath);

            var serialized = new SerializedObject(library);
            foreach (var path in new[]
            {
                "rpsCards.copperRock.completeCard", "rpsCards.goldScissors.accent",
                "fishCards.tilapia.completeCard", "fishCards.wildSnake.illustration",
                "board.completeBoard", "ui.gameLogo", "backgrounds.mainMenu",
                "slapRound.leftHand"
            })
                if (serialized.FindProperty(path) == null)
                    throw new InvalidOperationException("Inspector field is missing: " + path);

            var slots = 0;
            var assigned = 0;
            var property = serialized.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference ||
                    property.name == "m_Script") continue;
                slots++;
                if (property.objectReferenceValue != null) assigned++;
            }
            if (slots != 107)
                throw new InvalidOperationException("Expected 107 Sprite slots, found " + slots);

            Debug.Log("[CFS-ART] GameVisualLibrary loaded in Unity Inspector: " + LibraryPath +
                "; sprite slots=" + slots + "; assigned=" + assigned);
        }
    }
}
