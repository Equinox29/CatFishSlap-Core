using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using CatFishSlap.Phase1;
using CatFishSlap.Art;

namespace CatFishSlap.Phase5.Editor
{
    public static class MultiplayerSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/MultiplayerGame.unity";
        private const string Source = "Assets/Scenes/Development/SlapPrototype.unity";

        [MenuItem("CatFishSlap/Playtest/Create Playable Scene")]
        public static void CreateScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                var existingScene = EditorSceneManager.OpenScene(ScenePath);
                var existingMenu = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("MainMenu");
                var changed = EnsureServerIpLabel(existingMenu);
                changed |= EnsureBotMenu(existingMenu);
                changed |= EnsureVisualLibrary(existingMenu);
                changed |= EnsureMusic(existingMenu);
                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(existingScene);
                    EditorSceneManager.SaveScene(existingScene);
                    Debug.Log("[CFS-PLAYTEST] Updated playable menu for bot matches.");
                }
                return;
            }
            if (!AssetDatabase.CopyAsset(Source, ScenePath))
                throw new InvalidOperationException("Phase 4 source scene is missing.");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            if (canvas == null) throw new InvalidOperationException("Phase 4 Canvas is missing.");
            var menu = canvas.transform.Find("MainMenu") as RectTransform;
            var session = canvas.transform.Find("ConnectedSession") as RectTransform;
            var fish = canvas.transform.Find("FishPanel") as RectTransform;
            var overlay = canvas.transform.Find("Phase4Overlay");
            var content = overlay == null ? null : overlay.Find("MatchContent") as RectTransform;
            if (menu == null || session == null || fish == null || content == null)
                throw new InvalidOperationException("Phase 4 UI hierarchy is incomplete.");

            var exit = new GameObject("ExitButton", typeof(RectTransform), typeof(Image),
                typeof(Button), typeof(LayoutElement));
            exit.transform.SetParent(menu, false);
            exit.GetComponent<Image>().color = new Color(0.38f, 0.45f, 0.48f);
            exit.GetComponent<LayoutElement>().preferredHeight = 48;
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(exit.transform, false);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 21;
            text.text = "Exit Game";
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            menu.sizeDelta = new Vector2(540, 580);
            var address = menu.Find("IPAddress").GetComponent<InputField>();
            address.placeholder.GetComponent<Text>().text = "Server IP (127.0.0.1)";
            EnsureServerIpLabel(menu);
            fish.Find("OpponentFish").GetComponent<LayoutElement>().preferredHeight = 40;
            fish.Find("LastFishDraw").GetComponent<LayoutElement>().preferredHeight = 52;

            var view = canvas.gameObject.AddComponent<PlaytestView>();
            var data = new SerializedObject(view);
            Set(data, "canvasRect", (RectTransform)canvas.transform);
            Set(data, "menuPanel", menu);
            Set(data, "sessionPanel", session);
            Set(data, "fishPanel", fish);
            Set(data, "matchContent", content);
            Set(data, "addressInput", address);
            Set(data, "exitButton", exit.GetComponent<Button>());
            data.ApplyModifiedPropertiesWithoutUndo();
            EnsureBotMenu(menu);
            EnsureVisualLibrary(menu);
            EnsureMusic(menu);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var existing in EditorBuildSettings.scenes)
                if (existing.path != ScenePath) scenes.Add(existing);
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-PLAYTEST] Created Phase 5 scene and set it first in Build Settings.");
        }

        private static void Set(SerializedObject data, string field, UnityEngine.Object value) =>
            data.FindProperty(field).objectReferenceValue = value;

        private static bool EnsureVisualLibrary(Transform menu)
        {
            var library = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>(
                "Assets/Art/GameVisualLibrary.asset");
            if (library == null) throw new InvalidOperationException("GameVisualLibrary.asset is missing.");
            var view = menu.GetComponentInParent<PlaytestView>();
            if (view == null) throw new InvalidOperationException("PlaytestView is missing.");
            var data = new SerializedObject(view);
            var property = data.FindProperty("visualLibrary");
            if (property.objectReferenceValue == library) return false;
            property.objectReferenceValue = library;
            data.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static bool EnsureMusic(Transform menu)
        {
            var view = menu.GetComponentInParent<PlaytestView>();
            if (view == null) throw new InvalidOperationException("PlaytestView is missing.");
            var data = new SerializedObject(view);
            var fields = new[] { "menuMusic", "gameplayMusic", "slapMusic" };
            var paths = new[]
            {
                "Assets/Audio/BGM/Menu_BGM.mp3",
                "Assets/Audio/BGM/InGame_BGM.mp3",
                "Assets/Audio/BGM/Slap_round_BGM.mp3"
            };
            var changed = false;
            for (var i = 0; i < fields.Length; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(paths[i]);
                if (clip == null) throw new InvalidOperationException("Music clip is missing: " + paths[i]);
                var property = data.FindProperty(fields[i]);
                if (property.objectReferenceValue == clip) continue;
                property.objectReferenceValue = clip;
                changed = true;
            }
            if (changed) data.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        private static bool EnsureBotMenu(Transform menu)
        {
            if (menu == null) throw new InvalidOperationException("MainMenu is missing.");
            var row = menu.Find("BotDifficultyRow");
            var changed = false;
            if (menu.Find("PvpHeading") == null)
            {
                var pvpHeading = new GameObject("PvpHeading", typeof(RectTransform), typeof(Text),
                    typeof(LayoutElement));
                pvpHeading.transform.SetParent(menu, false);
                pvpHeading.transform.SetSiblingIndex(menu.Find("HostButton").GetSiblingIndex());
                pvpHeading.GetComponent<LayoutElement>().preferredHeight = 24;
                var pvpText = pvpHeading.GetComponent<Text>();
                pvpText.text = "Player vs Player";
                pvpText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                pvpText.fontSize = 18;
                pvpText.color = Color.white;
                pvpText.alignment = TextAnchor.MiddleLeft;
                pvpText.raycastTarget = false;
                changed = true;
            }
            if (menu.Find("BotHeading") == null)
            {
                var heading = new GameObject("BotHeading", typeof(RectTransform), typeof(Text),
                    typeof(LayoutElement));
                heading.transform.SetParent(menu, false);
                heading.GetComponent<LayoutElement>().preferredHeight = 24;
                var headingText = heading.GetComponent<Text>();
                headingText.text = "Player vs Bot";
                headingText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                headingText.fontSize = 18;
                headingText.color = Color.white;
                headingText.alignment = TextAnchor.MiddleLeft;
                headingText.raycastTarget = false;
                changed = true;
            }

            if (row == null)
            {
                var rowObject = new GameObject("BotDifficultyRow", typeof(RectTransform),
                    typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                rowObject.transform.SetParent(menu, false);
                rowObject.GetComponent<LayoutElement>().preferredHeight = 48;
                var rowLayout = rowObject.GetComponent<HorizontalLayoutGroup>();
                rowLayout.spacing = 8;
                rowLayout.childControlWidth = true;
                rowLayout.childControlHeight = true;
                rowLayout.childForceExpandWidth = true;
                rowLayout.childForceExpandHeight = true;
                CreateBotButton(rowObject.transform, "BotEasyButton", "Easy");
                CreateBotButton(rowObject.transform, "BotNormalButton", "Normal");
                CreateBotButton(rowObject.transform, "BotHardButton", "Hard");
                row = rowObject.transform;
                changed = true;
            }

            var difficultyLayout = row.GetComponent<HorizontalLayoutGroup>();
            if (!difficultyLayout.childForceExpandHeight)
            {
                difficultyLayout.childForceExpandHeight = true;
                changed = true;
            }

            var start = menu.Find("StartBotMatchButton");
            if (start == null)
            {
                CreateBotButton(menu, "StartBotMatchButton", "Start Bot Match");
                start = menu.Find("StartBotMatchButton");
                start.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;
                start.GetComponent<Image>().color = new Color(0.12f, 0.57f, 0.48f);
                changed = true;
            }

            var layout = menu.GetComponent<VerticalLayoutGroup>();
            if (layout.spacing != 8 || layout.padding.top != 20 || layout.padding.bottom != 20)
            {
                layout.spacing = 8;
                layout.padding.top = layout.padding.bottom = 20;
                changed = true;
            }
            var heights = new[] { 44f, 22f, 18f, 40f, 42f, 42f, 24f, 42f,
                22f, 40f, 44f, 44f };
            var order = new[] { "Title", "PvpHeading", "ServerIpLabel", "IPAddress",
                "HostButton", "JoinButton", "ConnectionStatus", "ErrorMessage",
                "BotHeading", "BotDifficultyRow", "StartBotMatchButton", "ExitButton" };
            for (var i = 0; i < order.Length; i++)
            {
                var child = menu.Find(order[i]);
                if (child == null) throw new InvalidOperationException("Menu control missing: " + order[i]);
                var element = child.GetComponent<LayoutElement>();
                if (element == null) throw new InvalidOperationException("Menu layout missing: " + order[i]);
                if (!Mathf.Approximately(element.preferredHeight, heights[i]))
                {
                    element.preferredHeight = heights[i];
                    changed = true;
                }
                if (child.GetSiblingIndex() != i)
                {
                    child.SetSiblingIndex(i);
                    changed = true;
                }
            }
            var panel = (RectTransform)menu;
            if (!Mathf.Approximately(panel.sizeDelta.y, 580))
            {
                panel.sizeDelta = new Vector2(panel.sizeDelta.x, 580);
                changed = true;
            }

            var view = menu.GetComponentInParent<PlaytestView>();
            if (view == null) throw new InvalidOperationException("PlaytestView is missing.");
            var data = new SerializedObject(view);
            Set(data, "sessionController", UnityEngine.Object.FindFirstObjectByType<SessionController>());
            Set(data, "botEasyButton", row.Find("BotEasyButton").GetComponent<Button>());
            Set(data, "botNormalButton", row.Find("BotNormalButton").GetComponent<Button>());
            Set(data, "botHardButton", row.Find("BotHardButton").GetComponent<Button>());
            Set(data, "startBotMatchButton", start.GetComponent<Button>());
            data.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        private static void CreateBotButton(Transform parent, string name, string caption)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            buttonObject.GetComponent<Image>().color = new Color(0.22f, 0.39f, 0.42f);
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(buttonObject.transform, false);
            var rect = (RectTransform)label.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 18;
            text.text = caption;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
        }

        private static bool EnsureServerIpLabel(Transform menu)
        {
            if (menu.Find("ServerIpLabel") != null) return false;
            var label = new GameObject("ServerIpLabel", typeof(RectTransform), typeof(Text),
                typeof(LayoutElement));
            label.transform.SetParent(menu, false);
            label.transform.SetSiblingIndex(menu.Find("IPAddress").GetSiblingIndex());
            label.GetComponent<LayoutElement>().preferredHeight = 24;
            var text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 16;
            text.color = new Color(0.85f, 0.89f, 0.90f);
            text.alignment = TextAnchor.MiddleLeft;
            text.text = "Server IP";
            text.raycastTarget = false;
            return true;
        }
    }
}
