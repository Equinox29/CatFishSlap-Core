using System;
using CatFishSlap.Art;
using UnityEditor;
using UnityEngine;

namespace CatFishSlap.Editor
{
    public static class TemporaryArtworkImport
    {
        private const string Root = "Assets/Art/";

        [MenuItem("CatFishSlap/Art/Import Supplied Temporary Artwork")]
        public static void Import()
        {
            var library = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>(Root + "GameVisualLibrary.asset");
            if (library == null) throw new InvalidOperationException("Existing visual library is missing.");

            var assignments = new[]
            {
                ("rpsCards.cardBack", "RPSCards/BackOfRPSCard.png"),
                ("rpsCards.copperPaper.completeCard", "RPSCards/Copper_Paper.png"),
                ("rpsCards.copperScissors.completeCard", "RPSCards/Copper_Scissor.png"),
                ("rpsCards.ironRock.completeCard", "RPSCards/Iron_Rock.png"),
                ("rpsCards.ironPaper.completeCard", "RPSCards/Iron_Paper.png"),
                ("rpsCards.ironScissors.completeCard", "RPSCards/Iron_Scissor.png"),
                ("rpsCards.goldPaper.completeCard", "RPSCards/Gold_Paper.png"),
                ("rpsCards.goldScissors.completeCard", "RPSCards/Gold_Scissor.png"),
                ("fishCards.cardBack", "FishCards/BackOfFishCard.png"),
                ("fishCards.tilapia.completeCard", "FishCards/Normal_Tilapia.png"),
                ("fishCards.mackerel.completeCard", "FishCards/Normal_Mackerel.png"),
                ("fishCards.tuna.completeCard", "FishCards/Normal_Tuna.png"),
                ("fishCards.squid.completeCard", "FishCards/Normal_Squid.png"),
                ("fishCards.pufferfish.completeCard", "FishCards/Normal_PufferFish.png"),
                ("fishCards.goldenTilapia.completeCard", "FishCards/Special_GoldenTilapia.png"),
                ("fishCards.inkSquid.completeCard", "FishCards/Special_InkSquid.png"),
                ("fishCards.whale.completeCard", "FishCards/Special_Whale.png"),
                ("fishCards.wildSnake.completeCard", "FishCards/Special_WildSnake.png"),
                ("board.completeBoard", "Board/CatFishSlap Board.png")
            };

            var data = new SerializedObject(library);
            foreach (var assignment in assignments)
            {
                var path = Root + assignment.Item2;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing PNG: " + path);
                if (importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) throw new InvalidOperationException("Sprite import failed: " + path);
                var property = data.FindProperty(assignment.Item1);
                if (property == null) throw new InvalidOperationException("Catalog slot missing: " + assignment.Item1);
                property.objectReferenceValue = sprite;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            VisualLibrarySetup.Verify();
            Debug.Log("[CFS-ART] Imported and assigned " + assignments.Length +
                " supplied Sprites. Copper Rock and Gold Rock remain unassigned by design.");
        }
    }
}
