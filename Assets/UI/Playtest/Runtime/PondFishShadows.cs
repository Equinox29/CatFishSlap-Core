using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // Lightweight decorative silhouettes. They never receive input or touch gameplay state.
    public sealed class PondFishShadows : MonoBehaviour
    {
        private readonly RectTransform[] fish = new RectTransform[6];
        private readonly float[] speed = { 0.25f, 0.34f, 0.18f, 0.42f, 0.29f, 0.22f };
        private readonly Vector2[] origins = {
            new Vector2(-0.23f, 0.18f), new Vector2(0.12f, 0.22f),
            new Vector2(-0.07f, 0.05f), new Vector2(0.24f, -0.12f),
            new Vector2(-0.18f, -0.22f), new Vector2(0.06f, -0.27f)
        };
        private static Sprite silhouette;
        private RectTransform pond;

        private void Awake()
        {
            pond = (RectTransform)transform;
            if (silhouette == null) silhouette = CreateSilhouette();
            for (var i = 0; i < fish.Length; i++)
            {
                var node = new GameObject("SwimmingFish" + (i + 1), typeof(RectTransform), typeof(Image));
                node.transform.SetParent(transform, false);
                var image = node.GetComponent<Image>();
                image.sprite = silhouette;
                image.color = new Color(0.005f, 0.10f, 0.20f, 0.37f + 0.03f * (i % 3));
                image.raycastTarget = false;
                fish[i] = (RectTransform)node.transform;
                fish[i].sizeDelta = new Vector2(70 + 9 * (i % 3), 32 + 4 * (i % 3));
            }
        }

        private void Update()
        {
            var size = pond.rect.size;
            var time = Time.unscaledTime;
            for (var i = 0; i < fish.Length; i++)
            {
                var phase = time * speed[i] + i * 1.1f;
                var drift = Mathf.Sin(phase) * size.x * 0.055f;
                var bob = Mathf.Sin(phase * 1.7f) * 7;
                fish[i].anchoredPosition = new Vector2(origins[i].x * size.x + drift,
                    origins[i].y * size.y + bob);
                fish[i].localScale = new Vector3(Mathf.Cos(phase) < 0 ? -1 : 1, 1, 1);
                fish[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(phase * 1.3f) * 5);
            }
        }

        private static Sprite CreateSilhouette()
        {
            const int width = 96, height = 44;
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var dx = (x - 53f) / 32f;
                var dy = (y - 22f) / 16f;
                var body = dx * dx + dy * dy < 1f;
                var tail = x >= 3 && x < 27 && Mathf.Abs(y - 22) < (27 - x) * 0.62f;
                var fin = x > 40 && x < 65 && y > 33 && y < 41 - Mathf.Abs(x - 52) * 0.35f;
                if (body || tail || fin) pixels[y * width + x] = new Color32(255, 255, 255, 255);
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "Procedural Pond Fish Shadow";
            texture.hideFlags = HideFlags.DontSave;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
