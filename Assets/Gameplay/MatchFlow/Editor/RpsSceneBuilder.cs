using System.Collections.Generic;
using CatFishSlap.Phase2;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase2.Editor
{
    public static class RpsSceneBuilder
    {
        private const string Source = "Assets/Scenes/Development/NetworkingPrototype.unity";
        private const string Destination = "Assets/Scenes/Development/RpsPrototype.unity";

        [MenuItem("CatFishSlap/RPS/Create RPS Scene")]
        public static void CreateScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination) != null)
            {
                Debug.LogWarning("Phase 2 scene already exists; leaving it unchanged.");
                return;
            }
            if (!AssetDatabase.CopyAsset(Source, Destination))
            {
                throw new System.InvalidOperationException("Phase 1 source scene is missing.");
            }

            var scene = EditorSceneManager.OpenScene(Destination);
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var session = canvas.transform.Find("ConnectedSession");
            var layout = session.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 6;
            layout.padding = new RectOffset(22, 22, 20, 20);
            ((RectTransform)session).sizeDelta = new Vector2(650, 670);
            session.Find("TestCounter").gameObject.SetActive(false);
            session.Find("IncreaseCounterButton").gameObject.SetActive(false);
            session.Find("Role").gameObject.SetActive(false);
            var controllerObject = new GameObject("RpsController", typeof(NetworkObject), typeof(MatchFlowController));
            var controller = controllerObject.GetComponent<MatchFlowController>();
            var phase = CreateText(session, "RpsPhase", "Phase: WaitingForPlayers", 18, 28);
            var turn = CreateText(session, "RpsTurn", "RPS Turn: 0", 18, 28);
            var status = CreateText(session, "RpsStatus", "Waiting for opponent", 18, 34);
            var cards = new GameObject("RpsCards", typeof(RectTransform), typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            cards.transform.SetParent(session, false);
            cards.GetComponent<LayoutElement>().preferredHeight = 94;
            var row = cards.GetComponent<HorizontalLayoutGroup>();
            row.spacing = 8;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            var buttons = new Button[3];
            for (var i = 0; i < 3; i++) buttons[i] = CreateButton(cards.transform, "Card" + (i + 1), "", new Color(0.12f, 0.57f, 0.48f), 94);
            var result = CreateText(session, "RpsResult", "", 17, 104);
            var next = CreateButton(session, "ContinueButton", "Continue", new Color(0.12f, 0.57f, 0.48f), 45);
            next.gameObject.SetActive(false);
            result.gameObject.SetActive(false);
            session.Find("DisconnectButton").SetAsLastSibling();
            var view = canvas.gameObject.AddComponent<RpsView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("controller").objectReferenceValue = controller;
            serialized.FindProperty("sessionPanel").objectReferenceValue = session.gameObject;
            serialized.FindProperty("phaseText").objectReferenceValue = phase;
            serialized.FindProperty("turnText").objectReferenceValue = turn;
            serialized.FindProperty("statusText").objectReferenceValue = status;
            serialized.FindProperty("resultText").objectReferenceValue = result;
            serialized.FindProperty("continueButton").objectReferenceValue = next;
            var array = serialized.FindProperty("cardButtons");
            array.arraySize = 3;
            for (var i = 0; i < 3; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(Destination, true) };
            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path != Destination) scenes.Add(existing);
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[CFS-RPS] Created Phase 2 scene and placed it first in Build Settings.");
        }

        private static Text CreateText(Transform parent, string name, string value, int fontSize, float height)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<LayoutElement>().preferredHeight = height;
            var label = obj.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.text = value;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        private static Button CreateButton(Transform parent, string name, string value, Color color, float height)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<Image>().color = color;
            obj.GetComponent<LayoutElement>().preferredHeight = height;
            var label = CreateText(obj.transform, "Label", value, 18, height);
            var rect = (RectTransform)label.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return obj.GetComponent<Button>();
        }
    }
}
