using System;
using System.Collections.Generic;
using CatFishSlap.Phase1;
using CatFishSlap.Phase2;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase4.Editor
{
    public static class SlapSceneBuilder
    {
        private const string Source = "Assets/Scenes/Development/FishPrototype.unity";
        private const string Destination = "Assets/Scenes/Development/SlapPrototype.unity";

        [MenuItem("CatFishSlap/Match/Create Full Match Scene")]
        public static void CreateScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination) != null)
            {
                Debug.LogWarning("Phase 4 scene exists; leaving it unchanged.");
                return;
            }
            if (!AssetDatabase.CopyAsset(Source, Destination))
                throw new InvalidOperationException("Phase 3 source scene is missing.");
            var scene = EditorSceneManager.OpenScene(Destination);
            var controller = UnityEngine.Object.FindFirstObjectByType<MatchFlowController>();
            var session = UnityEngine.Object.FindFirstObjectByType<SessionController>();
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            if (controller == null || session == null || canvas == null)
                throw new InvalidOperationException("Phase 3 scene is incomplete.");
            var config = new SerializedObject(controller);
            config.FindProperty("enableSlap").boolValue = true;
            config.ApplyModifiedPropertiesWithoutUndo();

            var overlay = new GameObject("Phase4Overlay", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            overlay.transform.SetParent(canvas.transform, false);
            Stretch(overlay.transform);
            overlay.GetComponent<UnityEngine.UI.Image>().color = new Color(0.07f, 0.12f, 0.14f, 1f);
            var content = new GameObject("MatchContent", typeof(RectTransform), typeof(VerticalLayoutGroup));
            content.transform.SetParent(overlay.transform, false);
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = contentRect.anchorMax = new Vector2(0.5f, 0.5f);
            contentRect.sizeDelta = new Vector2(880, 650);
            contentRect.anchoredPosition = Vector2.zero;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 8, 8);
            layout.spacing = 7;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var heading = Text(content.transform, "Heading", "DIGITAL SLAP", 32, 42);
            var score = Text(content.transform, "Score", "Round 1 | 0 - 0", 20, 30);
            var status = Text(content.transform, "Status", "", 18, 48);
            var pattern = new GameObject("PatternControls", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            pattern.transform.SetParent(content.transform, false);
            pattern.GetComponent<LayoutElement>().preferredHeight = 165;
            var patternLayout = pattern.GetComponent<VerticalLayoutGroup>();
            patternLayout.spacing = 5;
            patternLayout.childControlWidth = true;
            patternLayout.childControlHeight = true;
            patternLayout.childForceExpandWidth = true;
            patternLayout.childForceExpandHeight = true;
            var left = new Button[3];
            var right = new Button[3];
            for (var i = 0; i < 3; i++)
            {
                var row = Row(pattern.transform, "Slap" + (i + 1), 50);
                Text(row.transform, "Index", "SLAP " + (i + 1), 17, 50);
                left[i] = Button(row.transform, "Left", "LEFT", new Color(0.12f, 0.62f, 0.49f));
                right[i] = Button(row.transform, "Right", "RIGHT", new Color(0.25f, 0.31f, 0.34f));
            }
            var preview = Text(content.transform, "PatternPreview", "Your pattern: LEFT / LEFT / LEFT", 18, 32);
            var lockButton = Button(content.transform, "LockPattern", "LOCK PATTERN", new Color(0.1f, 0.56f, 0.44f));
            lockButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 46;
            var result = Text(content.transform, "SlapResult", "", 19, 175);
            result.alignment = TextAnchor.UpperLeft;
            var actions = Row(content.transform, "Actions", 48);
            var continueButton = Button(actions.transform, "Continue", "CONTINUE", new Color(0.1f, 0.56f, 0.44f));
            var newMatchButton = Button(actions.transform, "NewMatch", "NEW MATCH", new Color(0.1f, 0.56f, 0.44f));
            var menuButton = Button(actions.transform, "ReturnToMenu", "RETURN TO MENU", new Color(0.62f, 0.31f, 0.27f));

            var view = canvas.gameObject.AddComponent<MatchStatusView>();
            var data = new SerializedObject(view);
            Set(data, "controller", controller);
            Set(data, "session", session);
            Set(data, "overlay", overlay);
            Set(data, "heading", heading);
            Set(data, "scoreText", score);
            Set(data, "statusText", status);
            Set(data, "patternText", preview);
            Set(data, "resultText", result);
            Set(data, "patternControls", pattern);
            Set(data, "lockButton", lockButton);
            Set(data, "continueButton", continueButton);
            Set(data, "newMatchButton", newMatchButton);
            Set(data, "menuButton", menuButton);
            for (var i = 0; i < 3; i++)
            {
                data.FindProperty("leftButtons").arraySize = 3;
                data.FindProperty("rightButtons").arraySize = 3;
                data.FindProperty("leftButtons").GetArrayElementAtIndex(i).objectReferenceValue = left[i];
                data.FindProperty("rightButtons").GetArrayElementAtIndex(i).objectReferenceValue = right[i];
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            overlay.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(Destination, true) };
            foreach (var existing in EditorBuildSettings.scenes)
                if (existing.path != Destination) scenes.Add(existing);
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-MATCH] Created Phase 4 scene.");
        }

        private static void Set(SerializedObject data, string field, UnityEngine.Object value) =>
            data.FindProperty(field).objectReferenceValue = value;

        private static Text Text(Transform parent, string name, string value, int size, float height)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            node.transform.SetParent(parent, false);
            node.GetComponent<LayoutElement>().preferredHeight = height;
            var text = node.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.text = value;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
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

        private static Button Button(Transform parent, string name, string title, Color color)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(Button));
            node.transform.SetParent(parent, false);
            node.GetComponent<UnityEngine.UI.Image>().color = color;
            var label = Text(node.transform, "Label", title, 17, 40);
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
