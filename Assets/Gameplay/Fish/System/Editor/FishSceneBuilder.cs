using System;
using System.Collections.Generic;
using CatFishSlap.Phase2;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase3.Editor
{
    public static class FishSceneBuilder
    {
        private const string Source = "Assets/Scenes/Development/RpsPrototype.unity";
        private const string Destination = "Assets/Scenes/Development/FishPrototype.unity";
        private const string ConfigPath = "Assets/Gameplay/Fish/System/FishDeckConfig.asset";

        [MenuItem("CatFishSlap/Fish/Create Fish Scene")]
        public static void CreateScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination) != null)
            {
                Debug.LogWarning("Phase 3 scene already exists; leaving it unchanged.");
                return;
            }
            if (!AssetDatabase.CopyAsset(Source, Destination))
                throw new InvalidOperationException("Phase 2 source scene is missing.");

            var config = AssetDatabase.LoadAssetAtPath<FishDeckConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<FishDeckConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            var scene = EditorSceneManager.OpenScene(Destination);
            var controller = UnityEngine.Object.FindFirstObjectByType<MatchFlowController>();
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            if (controller == null || canvas == null) throw new InvalidOperationException("Phase 2 scene is incomplete.");
            var session = canvas.transform.Find("ConnectedSession");
            if (session == null) throw new InvalidOperationException("ConnectedSession was not found.");
            var controllerData = new SerializedObject(controller);
            controllerData.FindProperty("enableFish").boolValue = true;
            controllerData.FindProperty("fishConfig").objectReferenceValue = config;
            controllerData.ApplyModifiedPropertiesWithoutUndo();

            var rpsRect = (RectTransform)session;
            rpsRect.sizeDelta = new Vector2(590, 670);
            rpsRect.anchoredPosition = new Vector2(-305, 0);
            var fishPanel = new GameObject("FishPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image),
                typeof(VerticalLayoutGroup));
            fishPanel.transform.SetParent(canvas.transform, false);
            var fishRect = (RectTransform)fishPanel.transform;
            fishRect.anchorMin = fishRect.anchorMax = new Vector2(0.5f, 0.5f);
            fishRect.sizeDelta = new Vector2(590, 670);
            fishRect.anchoredPosition = new Vector2(305, 0);
            fishPanel.GetComponent<UnityEngine.UI.Image>().color = new Color(0.13f, 0.19f, 0.22f);
            var layout = fishPanel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 18, 18);
            layout.spacing = 6;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var identity = Text(fishPanel.transform, "FishIdentity", "Player 1 | Host", 19, 28);
            var p1 = Text(fishPanel.transform, "Player1Fish", "Player 1  0/30kg | HP 5/5", 17, 28);
            var p1Fill = Progress(fishPanel.transform, "Player1Progress", new Color(0.14f, 0.68f, 0.52f));
            var p2 = Text(fishPanel.transform, "Player2Fish", "Player 2  0/30kg | HP 5/5", 17, 28);
            var p2Fill = Progress(fishPanel.transform, "Player2Progress", new Color(0.91f, 0.62f, 0.25f));
            var collection = Collection(fishPanel.transform);
            var opponent = Text(fishPanel.transform, "OpponentFish", "Opponent Fish: 0 hidden", 16, 28);
            var draw = Text(fishPanel.transform, "LastFishDraw", "Last draw: --", 16, 44);
            var events = Text(fishPanel.transform, "FishEvent", "", 16, 58);
            var decision = Text(fishPanel.transform, "FishDecision", "", 17, 40);
            var buffRow = Row(fishPanel.transform, "BuffChoices", 42);
            var boost = Button(buffRow.transform, "BoostButton", "BOOST", new Color(0.13f, 0.57f, 0.47f));
            var debuff = Button(buffRow.transform, "DebuffButton", "DEBUFF", new Color(0.74f, 0.38f, 0.24f));
            var pufferRow = Row(fishPanel.transform, "PufferChoices", 42);
            var pufferSelf = Button(pufferRow.transform, "PufferSelfButton", "Give to self", new Color(0.13f, 0.57f, 0.47f));
            var pufferOpponent = Button(pufferRow.transform, "PufferOpponentButton", "Give to opponent", new Color(0.74f, 0.38f, 0.24f));

            var view = canvas.gameObject.AddComponent<FishCardView>();
            var data = new SerializedObject(view);
            Set(data, "controller", controller);
            Set(data, "sessionPanel", session.gameObject);
            Set(data, "fishPanel", fishPanel);
            Set(data, "identityText", identity);
            Set(data, "player1Text", p1);
            Set(data, "player2Text", p2);
            Set(data, "player1Fill", p1Fill);
            Set(data, "player2Fill", p2Fill);
            Set(data, "collectionText", collection);
            Set(data, "opponentText", opponent);
            Set(data, "drawText", draw);
            Set(data, "eventText", events);
            Set(data, "decisionText", decision);
            Set(data, "boostButton", boost);
            Set(data, "debuffButton", debuff);
            Set(data, "pufferSelfButton", pufferSelf);
            Set(data, "pufferOpponentButton", pufferOpponent);
            data.ApplyModifiedPropertiesWithoutUndo();
            fishPanel.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(Destination, true) };
            foreach (var existing in EditorBuildSettings.scenes)
                if (existing.path != Destination) scenes.Add(existing);
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-FISH] Created Phase 3 scene and placed it first in Build Settings.");
        }

        private static void Set(SerializedObject data, string field, UnityEngine.Object value) =>
            data.FindProperty(field).objectReferenceValue = value;

        private static Text Text(Transform parent, string name, string value, int size, float height)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            node.transform.SetParent(parent, false);
            node.GetComponent<LayoutElement>().preferredHeight = height;
            var label = node.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.text = value;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            return label;
        }

        private static Image Progress(Transform parent, string name, Color color)
        {
            var bar = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(LayoutElement));
            bar.transform.SetParent(parent, false);
            bar.GetComponent<LayoutElement>().preferredHeight = 12;
            bar.GetComponent<UnityEngine.UI.Image>().color = new Color(0.08f, 0.11f, 0.13f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            fill.transform.SetParent(bar.transform, false);
            var rect = (RectTransform)fill.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = fill.GetComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.type = UnityEngine.UI.Image.Type.Filled;
            image.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            image.fillAmount = 0;
            return image;
        }

        private static Text Collection(Transform parent)
        {
            var scroll = new GameObject("FishCollection", typeof(RectTransform), typeof(ScrollRect), typeof(LayoutElement));
            scroll.transform.SetParent(parent, false);
            scroll.GetComponent<LayoutElement>().preferredHeight = 156;
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(Mask));
            viewport.transform.SetParent(scroll.transform, false);
            Stretch(viewport.transform);
            viewport.GetComponent<UnityEngine.UI.Image>().color = new Color(0.09f, 0.14f, 0.16f);
            viewport.GetComponent<Mask>().showMaskGraphic = true;
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var rect = (RectTransform)content.transform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var text = Text(content.transform, "OwnFishList", "Your Fish (0)", 16, -1);
            text.GetComponent<LayoutElement>().preferredHeight = -1;
            text.alignment = TextAnchor.UpperLeft;
            var scrolling = scroll.GetComponent<ScrollRect>();
            scrolling.viewport = (RectTransform)viewport.transform;
            scrolling.content = rect;
            scrolling.horizontal = false;
            scrolling.vertical = true;
            scrolling.movementType = ScrollRect.MovementType.Clamped;
            return text;
        }

        private static GameObject Row(Transform parent, string name, float height)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = height;
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return row;
        }

        private static Button Button(Transform parent, string name, string value, Color color)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(Button));
            node.transform.SetParent(parent, false);
            node.GetComponent<UnityEngine.UI.Image>().color = color;
            var label = Text(node.transform, "Label", value, 16, 36);
            label.alignment = TextAnchor.MiddleCenter;
            Stretch(label.transform);
            return node.GetComponent<Button>();
        }

        private static void Stretch(Transform node)
        {
            var rect = (RectTransform)node;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
