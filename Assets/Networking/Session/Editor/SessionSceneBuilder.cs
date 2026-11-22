using System.Collections.Generic;
using CatFishSlap.Phase1;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace CatFishSlap.Phase1.Editor
{
    public static class SessionSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Development/NetworkingPrototype.unity";
        private static readonly Color Background = new Color(0.10f, 0.14f, 0.17f);
        private static readonly Color Panel = new Color(0.16f, 0.21f, 0.24f);
        private static readonly Color Input = new Color(0.22f, 0.28f, 0.31f);
        private static readonly Color Accent = new Color(0.12f, 0.57f, 0.48f);
        private static readonly Color Danger = new Color(1f, 0.68f, 0.53f);
        private static Font font;

        [MenuItem("CatFishSlap/Networking/Create Networking Scene")]
        public static void CreateScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.LogWarning("Phase 1 scene already exists. Existing scene was not changed.");
                return;
            }

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                Debug.LogError("Unity's built-in LegacyRuntime.ttf font was not found.");
                return;
            }

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            var managerObject = new GameObject("NetworkManager");
            var manager = managerObject.AddComponent<NetworkManager>();
            var transport = managerObject.AddComponent<UnityTransport>();
            manager.NetworkConfig.NetworkTransport = transport;
            manager.NetworkConfig.ConnectionApproval = true;
            manager.NetworkConfig.EnableSceneManagement = true;

            var stateObject = new GameObject("SessionState");
            stateObject.AddComponent<NetworkObject>();
            var state = stateObject.AddComponent<SessionState>();

            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            CreateBackground(canvasObject.transform);

            var menu = CreatePanel("MainMenu", canvasObject.transform, 450);
            CreateText("Title", menu.transform, "CatFishSlap", 36, 52);
            var address = CreateAddressInput(menu.transform);
            var hostButton = CreateButton("HostButton", menu.transform, "Host Game", Accent);
            var joinButton = CreateButton("JoinButton", menu.transform, "Join Game", Accent);
            var menuStatus = CreateText("ConnectionStatus", menu.transform, "Not connected", 19, 34);
            var menuError = CreateText("ErrorMessage", menu.transform, string.Empty, 18, 64, Danger);

            var session = CreatePanel("ConnectedSession", canvasObject.transform, 505);
            CreateText("SessionTitle", session.transform, "CatFishSlap", 34, 52);
            var identity = CreateText("PlayerIdentity", session.transform, "Player 1", 25, 36);
            var role = CreateText("Role", session.transform, "Host", 20, 32);
            var players = CreateText("ConnectedPlayers", session.transform, "Connected Players: 1/2", 21, 36);
            var counter = CreateText("TestCounter", session.transform, "Test Counter: 0", 28, 50);
            var increase = CreateButton("IncreaseCounterButton", session.transform, "Increase Counter", Accent);
            var disconnect = CreateButton("DisconnectButton", session.transform, "Disconnect", Input);
            var sessionStatus = CreateText("SessionStatus", session.transform, "Connected", 18, 32);

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem.AddComponent<InputSystemUIInputModule>();

            var view = canvasObject.AddComponent<SessionView>();
            Assign(view, new Dictionary<string, Object>
            {
                { "menuPanel", menu }, { "sessionPanel", session }, { "addressInput", address },
                { "hostButton", hostButton }, { "joinButton", joinButton },
                { "increaseButton", increase }, { "disconnectButton", disconnect },
                { "menuStatusText", menuStatus }, { "menuErrorText", menuError },
                { "identityText", identity }, { "roleText", role },
                { "playersText", players }, { "counterText", counter },
                { "sessionStatusText", sessionStatus }
            });

            var controller = new GameObject("SessionController").AddComponent<SessionController>();
            Assign(controller, new Dictionary<string, Object>
            {
                { "networkManager", manager }, { "transport", transport },
                { "sessionState", state }, { "view", view }
            });
            session.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("Could not save the Phase 1 networking scene.");
                return;
            }

            var buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            buildScenes.AddRange(EditorBuildSettings.scenes);
            EditorBuildSettings.scenes = buildScenes.ToArray();
            Debug.Log("Created Phase 1 networking scene and added it first in Build Settings.");
        }

        private static void Assign(Object target, Dictionary<string, Object> references)
        {
            var serialized = new SerializedObject(target);
            foreach (var pair in references)
            {
                serialized.FindProperty(pair.Key).objectReferenceValue = pair.Value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.GetComponent<Camera>().backgroundColor = Background;
        }

        private static void CreateBackground(Transform parent)
        {
            var background = new GameObject("Background", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            background.transform.SetParent(parent, false);
            var rect = (RectTransform)background.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = background.GetComponent<UnityEngine.UI.Image>();
            image.color = Background;
            image.raycastTarget = false;
        }

        private static GameObject CreatePanel(string name, Transform parent, float height)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.VerticalLayoutGroup));
            panel.transform.SetParent(parent, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = rect.anchorMin;
            rect.sizeDelta = new Vector2(540, height);
            rect.anchoredPosition = Vector2.zero;
            var image = panel.GetComponent<UnityEngine.UI.Image>();
            image.color = Panel;
            image.raycastTarget = false;
            var layout = panel.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(30, 30, 28, 28);
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return panel;
        }

        private static UnityEngine.UI.Text CreateText(string name, Transform parent, string value,
            int size, float height, Color? color = null)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text),
                typeof(UnityEngine.UI.LayoutElement));
            textObject.transform.SetParent(parent, false);
            var text = textObject.GetComponent<UnityEngine.UI.Text>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = color ?? Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.raycastTarget = false;
            textObject.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = height;
            return text;
        }

        private static UnityEngine.UI.Button CreateButton(string name, Transform parent,
            string label, Color color)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.LayoutElement));
            buttonObject.transform.SetParent(parent, false);
            buttonObject.GetComponent<UnityEngine.UI.Image>().color = color;
            buttonObject.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 48;
            var labelText = CreateText("Label", buttonObject.transform, label, 21, 48);
            var labelRect = (RectTransform)labelText.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return buttonObject.GetComponent<UnityEngine.UI.Button>();
        }

        private static UnityEngine.UI.InputField CreateAddressInput(Transform parent)
        {
            var inputObject = new GameObject("IPAddress", typeof(RectTransform),
                typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.InputField),
                typeof(UnityEngine.UI.LayoutElement));
            inputObject.transform.SetParent(parent, false);
            inputObject.GetComponent<UnityEngine.UI.Image>().color = Input;
            inputObject.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 48;
            var input = inputObject.GetComponent<UnityEngine.UI.InputField>();
            var value = CreateText("Text", inputObject.transform, "", 20, 48);
            var placeholder = CreateText("Placeholder", inputObject.transform, "Host IP (localhost)",
                20, 48, new Color(0.72f, 0.76f, 0.78f));
            foreach (var text in new[] { value, placeholder })
            {
                var rect = (RectTransform)text.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(16, 0);
                rect.offsetMax = new Vector2(-16, 0);
                text.alignment = TextAnchor.MiddleLeft;
            }

            input.textComponent = value;
            input.placeholder = placeholder;
            input.text = "localhost";
            return input;
        }
    }
}
