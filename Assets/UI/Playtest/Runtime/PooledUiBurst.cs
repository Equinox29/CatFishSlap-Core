using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // One reusable, click-through 2D burst. Trigger only from already visible presentation events.
    public sealed class PooledUiBurst : MonoBehaviour
    {
        private readonly Image[] dots = new Image[8];
        private Image ring;
        private Texture2D texture;
        private Sprite circle;
        private bool waterStyle;
        private float startedAt = -10f, duration;
        private Color tint;
        private float extent;
        public bool Active => Time.unscaledTime - startedAt < duration;

        public void Initialize(bool water = false)
        {
            waterStyle = water;
            texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            for (var y = 0; y < 32; y++)
                for (var x = 0; x < 32; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
                    var alpha = Mathf.Clamp01((15.5f - distance) * 1.5f);
                    texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            texture.Apply();
            circle = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
            var ringSprite = Resources.Load<Sprite>(water ? "VisualEffects/Kenney/circle_02" : "VisualEffects/Kenney/star_02");
            var dotSprite = water ? circle : Resources.Load<Sprite>("VisualEffects/Kenney/star_02");
            ring = MakeImage("EffectRing", 48, ringSprite);
            for (var i = 0; i < dots.Length; i++) dots[i] = MakeImage("EffectBubble" + i, 10 + i % 3 * 5, dotSprite);
            ResetEffect();
        }

        private Image MakeImage(string name, float size, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * size;
            var image = go.GetComponent<Image>();
            image.sprite = sprite != null ? sprite : circle;
            image.raycastTarget = false;
            return image;
        }

        public void Trigger(Color color, Vector2 position, float radius = 86f, float seconds = 0.55f)
        {
            if (ring == null) return;
            ((RectTransform)transform).anchoredPosition = position;
            tint = color;
            extent = radius;
            duration = seconds;
            startedAt = Time.unscaledTime;
            UpdateImages(0);
        }

        public void ResetEffect()
        {
            startedAt = -10f;
            if (ring != null) ring.enabled = false;
            foreach (var dot in dots) if (dot != null) dot.enabled = false;
        }

        private void Update()
        {
            if (!Active) { if (ring != null && ring.enabled) ResetEffect(); return; }
            UpdateImages(Mathf.Clamp01((Time.unscaledTime - startedAt) / duration));
        }

        private void UpdateImages(float t)
        {
            ring.enabled = true;
            ring.color = new Color(tint.r, tint.g, tint.b, (1f - t) *
                (waterStyle ? 0.82f : 0.52f));
            ring.rectTransform.sizeDelta = Vector2.one * (24f + extent * t * 1.7f);
            for (var i = 0; i < dots.Length; i++)
            {
                var dot = dots[i];
                var angle = (i + 0.16f * (i % 3)) * Mathf.PI * 2f / dots.Length;
                dot.enabled = true;
                dot.color = new Color(tint.r, tint.g, tint.b, (1f - t) * 0.78f);
                dot.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) *
                    extent * Mathf.Sqrt(t);
                dot.rectTransform.localScale = Vector3.one * (1f - 0.45f * t);
            }
        }

        private void OnDestroy()
        {
            if (circle != null) Destroy(circle);
            if (texture != null) Destroy(texture);
        }
    }
}
