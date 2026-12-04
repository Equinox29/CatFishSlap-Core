using System;
using CatFishSlap.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5.Editor
{
    public static class SlapArtInstaller
    {
        private const string Root = "Assets/Art/SlapRound/";

        [MenuItem("CatFishSlap/Playtest/Import Fisher Cats")]
        public static void Install()
        {
            var art = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>("Assets/Art/GameVisualLibrary.asset");
            if (art == null) throw new InvalidOperationException("GameVisualLibrary.asset missing");
            var weapons = new Sprite[4];
            for (var i = 0; i < 4; i++) weapons[i] = Import(Root + "Equipment/Fish_Weapon_" + (i + 1) + ".png");
            var shield = Import(Root + "Equipment/Shield.png");
            var gameplayBackground = Import("Assets/Art/Backgrounds/InGame_BG.png");
            var slapBackground = Import(Root + "Backgrounds/Slap_Round_BG.png");
            for (var cat = 1; cat <= 2; cat++)
            {
                var folder = Root + "Characters/Cat" + cat + "/";
                var names = cat == 1 ? new[] { "Cat1_Body.png", "Cat1_Head.png", "Cat1_Tail.png", "Cat1_Arms.png" } :
                    new[] { "Cat2_Body.png", "Cat2_Head.png", "Cat2_Tails.png", "Cat2_Arm.png" };
                foreach (var name in names) Import(folder + name);
                if (cat == 1) Import(folder + "Cat1_Leg.png");
                var body = Import(folder + "Prepared/Body.png");
                var head = Import(folder + "Prepared/Head.png");
                var tail = Import(folder + "Prepared/Tail.png");
                var left = Import(folder + "Prepared/LeftArm.png");
                var right = Import(folder + "Prepared/RightArm.png");
                var leftLeg = cat == 1 ? Import(folder + "Prepared/LeftLeg.png") : null;
                var rightLeg = cat == 1 ? Import(folder + "Prepared/RightLeg.png") : null;
                var prefab = Build(cat, body, head, tail, left, right, leftLeg, rightLeg,
                    weapons[cat - 1], shield);
                if (cat == 1) art.slapRound.fisherCat1 = prefab;
                else art.slapRound.fisherCat2 = prefab;
            }
            art.slapRound.fishWeapons = weapons;
            art.slapRound.shield = shield;
            art.backgrounds.gameplay = gameplayBackground;
            art.slapRound.background = slapBackground;
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-SLAP-ART] Imported both final backgrounds and the latest Fisher Cat cutouts; rebuilt two prefabs.");
        }

        // Rebuilds both Fisher Cat prefabs from the repainted parts in Characters/CatN/Prepared_R6.
        // Same rig, same sizes and pivots; only the sprites change. The old prefabs are copied to
        // Assets/Art/SlapRound/Prefabs/Backup first, so undo is a copy back.
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.SlapArtInstaller.InstallPaintedCats
        [MenuItem("CatFishSlap/Playtest/Install R6 Painted Fisher Cats")]
        public static void InstallPaintedCats()
        {
            var art = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>("Assets/Art/GameVisualLibrary.asset");
            if (art == null) throw new InvalidOperationException("GameVisualLibrary.asset missing");
            var backup = Root + "Prefabs/Backup";
            if (!AssetDatabase.IsValidFolder(backup)) AssetDatabase.CreateFolder(Root + "Prefabs", "Backup");
            for (var cat = 1; cat <= 2; cat++)
            {
                var src = Root + "Prefabs/FisherCat" + cat + ".prefab";
                var dst = backup + "/FisherCat" + cat + "_before_R6.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(dst) == null) AssetDatabase.CopyAsset(src, dst);
            }
            var weapons = art.slapRound.fishWeapons;
            var shield = art.slapRound.shield;
            for (var cat = 1; cat <= 2; cat++)
            {
                var folder = Root + "Characters/Cat" + cat + "/Prepared_R6/";
                var body = Import(folder + "Body.png");
                var head = Import(folder + "Head.png");
                var tail = Import(folder + "Tail.png");
                var left = Import(folder + "LeftArm.png");
                var right = Import(folder + "RightArm.png");
                var leftLeg = cat == 1 ? Import(folder + "LeftLeg.png") : null;
                var rightLeg = cat == 1 ? Import(folder + "RightLeg.png") : null;
                var prefab = Build(cat, body, head, tail, left, right, leftLeg, rightLeg, weapons[cat - 1], shield);
                if (cat == 1) art.slapRound.fisherCat1 = prefab;
                else art.slapRound.fisherCat2 = prefab;
            }
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-R6] Painted Fisher Cat prefabs rebuilt.");
        }

        // Repainted fish weapons and shield (Equipment/*_R6.png). Originals stay; the library points at the new files
        // and the cat prefabs are rebuilt so they carry them.
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.SlapArtInstaller.InstallPaintedEquipment
        [MenuItem("CatFishSlap/Playtest/Install R6 Painted Equipment")]
        public static void InstallPaintedEquipment()
        {
            var art = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>("Assets/Art/GameVisualLibrary.asset");
            if (art == null) throw new InvalidOperationException("GameVisualLibrary.asset missing");
            var weapons = new Sprite[4];
            for (var i = 0; i < 4; i++) weapons[i] = Import(Root + "Equipment/Fish_Weapon_" + (i + 1) + "_R6.png");
            art.slapRound.fishWeapons = weapons;
            art.slapRound.shield = Import(Root + "Equipment/Shield_R6.png");
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            InstallPaintedCats();
            Debug.Log("[CFS-R6] Painted equipment assigned.");
        }

        private static Sprite Import(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("PNG missing: " + path);
            if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                !importer.alphaIsTransparency || importer.maxTextureSize != 2048)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Sprite import failed: " + path);
            return sprite;
        }

        private static GameObject Build(int cat, Sprite body, Sprite head, Sprite tail,
            Sprite left, Sprite right, Sprite leftLeg, Sprite rightLeg, Sprite weapon, Sprite shield)
        {
            var root = new GameObject("FisherCat" + cat, typeof(RectTransform), typeof(FisherCatAnimator));
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(260, 300);
            var motion = new GameObject("BodyMotion", typeof(RectTransform)).GetComponent<RectTransform>();
            motion.SetParent(root.transform, false);
            motion.sizeDelta = rect.sizeDelta;
            Part(motion, "TailPivot", tail, new Vector2(cat == 1 ? 71 : 73, -76),
                cat == 1 ? new Vector2(72, 128) : new Vector2(82, 132));
            if (cat == 1)
            {
                // The approved left leg source is horizontal. Rotate it so its paw points down.
                var leg = Part(motion, "LeftLegPivot", leftLeg, new Vector2(-37, -112),
                    new Vector2(81, 55));
                leg.localRotation = Quaternion.Euler(0, 0, -90);
                Part(motion, "RightLegPivot", rightLeg, new Vector2(37, -108),
                    new Vector2(55, 77));
            }
            // Cat 2's feet are baked into Body; do not duplicate them as fake limbs.
            Part(motion, "Body", body, new Vector2(0, cat == 1 ? -48 : -47),
                cat == 1 ? new Vector2(164, 154) : new Vector2(162, 174));
            var armSize = cat == 1 ? new Vector2(51, 103) : new Vector2(51, 110);
            var shoulderY = cat == 1 ? -20 : -25;
            var leftArm = Part(motion, "LeftArmPivot", left, new Vector2(-57, shoulderY), armSize);
            var rightArm = Part(motion, "RightArmPivot", right, new Vector2(57, shoulderY), armSize);
            leftArm.pivot = rightArm.pivot = new Vector2(0.5f, 0.86f);
            Part(motion, "HeadPivot", head, new Vector2(0, cat == 1 ? 56 : 61),
                cat == 1 ? new Vector2(213, 185) : new Vector2(219, 160));
            // Equipment is drawn above the head and follows the paw each frame in the animator.
            var fish = Part(motion, "WeaponGrip", weapon, Vector2.zero, new Vector2(226, 226));
            // The Fish sprites' tail is the grip, near the lower-right of each image.
            fish.pivot = new Vector2(0.88f, 0.16f);
            fish.localRotation = Quaternion.Euler(0, 0, -90);
            var guard = Part(motion, "ShieldGrip", shield, Vector2.zero, new Vector2(102, 102));
            guard.pivot = new Vector2(0.5f, 0.18f);
            guard.gameObject.SetActive(false);
            var folder = Root + "Prefabs";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Prefabs");
            var path = folder + "/FisherCat" + cat + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            if (prefab == null) throw new InvalidOperationException("Prefab save failed: " + path);
            return prefab;
        }

        private static RectTransform Part(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return rect;
        }
    }
}
