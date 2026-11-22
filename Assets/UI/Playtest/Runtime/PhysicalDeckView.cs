using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // A tabletop-looking stack made only from the already-approved card back.
    // It has no deck order, count, or gameplay authority.
    public sealed class PhysicalDeckView : MonoBehaviour
    {
        private readonly Image[] cards = new Image[5];
        private RectTransform rect, shadow, caption;
        private Text captionText;
        private float motionStarted = -100f;
        private bool shuffle;

        public int LayerCount => cards.Length;
        public int ShuffleCount { get; private set; }
        public int DrawCount { get; private set; }
        public bool IsAnimating => Time.unscaledTime - motionStarted < (shuffle ? 0.72f : 0.36f);

        public void Initialize(Sprite cardBack, string label)
        {
            rect = (RectTransform)transform;
            var shadowImage = MakeImage("DeckShadow", null, new Color(0.01f, 0.06f, 0.08f, 0.42f));
            shadow = shadowImage.rectTransform;
            for (var i = 0; i < cards.Length; i++)
            {
                var card = MakeImage("CardLayer" + i, cardBack,
                    i == cards.Length - 1 ? Color.white : new Color(0.82f, 0.91f, 0.95f));
                card.preserveAspect = true;
                var edge = card.gameObject.AddComponent<Outline>();
                edge.effectColor = i == cards.Length - 1 ?
                    new Color(0.01f, 0.07f, 0.11f, 0.75f) :
                    new Color(0.58f, 0.79f, 0.85f, 0.86f);
                edge.effectDistance = new Vector2(1.5f, -1.5f);
                cards[i] = card;
            }
            var textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(transform, false);
            caption = (RectTransform)textObject.transform;
            captionText = textObject.GetComponent<Text>();
            captionText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            captionText.fontSize = 14;
            captionText.fontStyle = FontStyle.Bold;
            captionText.alignment = TextAnchor.MiddleCenter;
            captionText.color = Color.white;
            captionText.raycastTarget = false;
            captionText.text = label;
        }

        public void PlayShuffle() { ShuffleCount++; shuffle = true; motionStarted = Time.unscaledTime; }
        public void PlayDraw() { DrawCount++; shuffle = false; motionStarted = Time.unscaledTime; }

        private Image MakeImage(string name, Sprite sprite, Color color)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(transform, false);
            var image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void LateUpdate()
        {
            if (rect == null) return;
            var width = Mathf.Max(40, rect.rect.width - 15);
            var height = Mathf.Max(60, rect.rect.height - 33);
            shadow.anchorMin = shadow.anchorMax = new Vector2(0.5f, 0.5f);
            shadow.sizeDelta = new Vector2(width + 19, 14);
            shadow.anchoredPosition = new Vector2(5, -height * 0.5f + 8);
            caption.anchorMin = new Vector2(0, 0);
            caption.anchorMax = new Vector2(1, 0);
            caption.pivot = new Vector2(0.5f, 0);
            caption.sizeDelta = new Vector2(0, 23);
            caption.anchoredPosition = Vector2.zero;

            var elapsed = Time.unscaledTime - motionStarted;
            var progress = Mathf.Clamp01(elapsed / (shuffle ? 0.72f : 0.36f));
            var wave = Mathf.Sin(progress * Mathf.PI);
            for (var i = 0; i < cards.Length; i++)
            {
                var layer = cards[i].rectTransform;
                layer.anchorMin = layer.anchorMax = new Vector2(0.5f, 0.5f);
                layer.pivot = new Vector2(0.5f, 0.5f);
                layer.sizeDelta = new Vector2(width, height);
                var depth = cards.Length - 1 - i;
                var fan = shuffle ? (i - 2) * 11f * wave : i == cards.Length - 1 ? -8f * wave : 0;
                layer.anchoredPosition = new Vector2(-3 - depth * 3.8f + fan,
                    15 - depth * 3.1f + (shuffle ? Mathf.Abs(i - 2) * 5f * wave : 8f * wave));
                layer.localRotation = Quaternion.Euler(0, 0, shuffle ? (i - 2) * 7f * wave : 0);
            }
        }
    }
}
