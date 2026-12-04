using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // Decorative pond life: deep silhouettes swimming in lazy arcs (body and tail wag as separate
    // pieces), slow light caustics, rising bubbles and surface glints. Never receives input or
    // touches gameplay state.
    public sealed class PondFishShadows : MonoBehaviour
    {
        private const int FishCount = 7, CausticCount = 4, BubbleCount = 10;

        private sealed class Swimmer
        {
            public RectTransform root, body, tail;
            public Image bodyImage, tailImage;
            public Vector2 center, radius;
            public float speed, offset, length, depth, wag;
            public int direction;
        }

        private readonly Swimmer[] swimmers = new Swimmer[FishCount];
        private readonly RectTransform[] caustics = new RectTransform[CausticCount];
        private readonly Image[] causticImages = new Image[CausticCount];
        private readonly RectTransform[] bubbles = new RectTransform[BubbleCount];
        private readonly Image[] bubbleImages = new Image[BubbleCount];
        private static Sprite bodySprite, tailSprite, causticSprite, bubbleSprite;
        private RectTransform pond;

        private void Awake()
        {
            pond = (RectTransform)transform;
            if (bodySprite == null) BuildSprites();
            for (var i = 0; i < CausticCount; i++)
            {
                var node = Node("Caustic" + i, transform, causticSprite);
                causticImages[i] = node;
                caustics[i] = node.rectTransform;
            }
            // Different silhouettes: slim, plump, long, with varied depth (darker and larger = deeper).
            var lengths = new[] { 96f, 70f, 120f, 64f, 84f, 108f, 76f };
            for (var i = 0; i < FishCount; i++)
            {
                var swimmer = new Swimmer
                {
                    length = lengths[i],
                    depth = (i % 3) / 2f,
                    speed = 0.10f + 0.045f * ((i * 5) % 7),
                    offset = i * 2.31f,
                    center = new Vector2(-0.32f + 0.11f * i, -0.20f + 0.075f * ((i * 3) % 7)),
                    radius = new Vector2(0.17f + 0.02f * (i % 3), 0.04f + 0.012f * (i % 4)),
                    wag = 5.5f + i % 3
                };
                var rootNode = new GameObject("PondSwimmer" + (i + 1), typeof(RectTransform));
                rootNode.transform.SetParent(transform, false);
                swimmer.root = (RectTransform)rootNode.transform;
                swimmer.root.sizeDelta = new Vector2(swimmer.length, swimmer.length * 0.42f);
                swimmer.bodyImage = Node("Body", swimmer.root, bodySprite);
                swimmer.body = swimmer.bodyImage.rectTransform;
                swimmer.body.anchorMin = swimmer.body.anchorMax = new Vector2(0.5f, 0.5f);
                swimmer.body.sizeDelta = new Vector2(swimmer.length * 0.72f, swimmer.length * 0.34f);
                swimmer.body.anchoredPosition = new Vector2(swimmer.length * 0.12f, 0);
                swimmer.tailImage = Node("Tail", swimmer.root, tailSprite);
                swimmer.tail = swimmer.tailImage.rectTransform;
                swimmer.tail.anchorMin = swimmer.tail.anchorMax = new Vector2(0.5f, 0.5f);
                swimmer.tail.pivot = new Vector2(0.92f, 0.5f);
                swimmer.tail.sizeDelta = new Vector2(swimmer.length * 0.34f, swimmer.length * 0.30f);
                swimmer.tail.anchoredPosition = new Vector2(-swimmer.length * 0.22f, 0);
                var shade = Mathf.Lerp(0.02f, 0.10f, 1f - swimmer.depth);
                var alpha = Mathf.Lerp(0.22f, 0.42f, 1f - swimmer.depth);
                var color = new Color(0.004f + shade * 0.3f, 0.07f + shade, 0.15f + shade, alpha);
                swimmer.bodyImage.color = swimmer.tailImage.color = color;
                swimmer.direction = i % 2 == 0 ? 1 : -1;
                swimmers[i] = swimmer;
            }
            for (var i = 0; i < BubbleCount; i++)
            {
                bubbleImages[i] = Node("PondBubble" + i, transform, bubbleSprite);
                bubbles[i] = bubbleImages[i].rectTransform;
                bubbles[i].sizeDelta = Vector2.one * (6 + (i % 4) * 4);
            }
        }

        private void Update()
        {
            var size = pond.rect.size;
            var time = Time.unscaledTime;
            var reduced = PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1;
            var rate = reduced ? 0.35f : 1f;
            for (var i = 0; i < CausticCount; i++)
            {
                var phase = time * 0.05f * rate + i * 0.31f;
                caustics[i].sizeDelta = new Vector2(size.x * 0.55f, size.y * 0.42f);
                caustics[i].anchoredPosition = new Vector2(
                    (Mathf.Repeat(phase, 1.4f) - 0.7f) * size.x * 1.2f + (i - 1.5f) * size.x * 0.08f,
                    Mathf.Sin(phase * 5.1f + i) * size.y * 0.15f + (i - 1.5f) * size.y * 0.11f);
                caustics[i].localRotation = Quaternion.Euler(0, 0, 18f * Mathf.Sin(phase * 3f) - 10f);
                causticImages[i].color = new Color(0.62f, 0.93f, 1f,
                    0.045f + 0.025f * Mathf.Sin(time * 0.7f + i * 1.7f));
            }
            foreach (var swimmer in swimmers)
            {
                // Lazy figure-eight arc. Facing follows the horizontal velocity so the fish never moonwalks.
                var angle = time * swimmer.speed * rate + swimmer.offset;
                var x = Mathf.Sin(angle) * swimmer.radius.x;
                var y = Mathf.Sin(angle * 2f) * swimmer.radius.y;
                var vx = Mathf.Cos(angle);
                var face = vx >= 0 ? 1f : -1f;
                swimmer.root.anchoredPosition = new Vector2((swimmer.center.x + x) * size.x,
                    (swimmer.center.y + y) * size.y);
                var pitch = Mathf.Atan2(Mathf.Cos(angle * 2f) * swimmer.radius.y * 2f * size.y * 0.5f,
                    Mathf.Abs(vx) * swimmer.radius.x * size.x + 0.01f) * Mathf.Rad2Deg;
                swimmer.root.localScale = new Vector3(face, 1f, 1f);
                swimmer.root.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(pitch, -14f, 14f) * face);
                var wagSpeed = 4.2f + Mathf.Abs(vx) * 3.4f;
                swimmer.tail.localRotation = Quaternion.Euler(0, 0,
                    Mathf.Sin(time * wagSpeed + swimmer.offset) * swimmer.wag * 2.6f * (reduced ? 0.4f : 1f));
                swimmer.body.localRotation = Quaternion.Euler(0, 0,
                    Mathf.Sin(time * wagSpeed + swimmer.offset - 0.9f) * swimmer.wag * 0.35f);
            }
            for (var i = 0; i < BubbleCount; i++)
            {
                var life = Mathf.Repeat(time * (0.04f + (i % 4) * 0.012f) * rate + i * 0.137f, 1f);
                var baseX = (((i * 53) % 97) / 97f - 0.5f) * size.x * 0.9f;
                bubbles[i].anchoredPosition = new Vector2(baseX + Mathf.Sin(life * 9f + i) * 9f,
                    (life - 0.5f) * size.y * 0.8f);
                bubbleImages[i].color = new Color(0.8f, 0.97f, 1f, Mathf.Sin(life * Mathf.PI) * 0.34f);
            }
        }

        private static Image Node(string name, Transform parent, Sprite sprite)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(parent, false);
            var image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            return image;
        }

        private static Sprite Make(Texture2D texture)
        {
            texture.hideFlags = HideFlags.DontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static void BuildSprites()
        {
            // Fish body: soft-edged teardrop with a dorsal and a pectoral fin, 4x supersampled alpha.
            const int bw = 128, bh = 64;
            var body = new Texture2D(bw, bh, TextureFormat.RGBA32, false);
            for (var y = 0; y < bh; y++)
            for (var x = 0; x < bw; x++)
            {
                var coverage = 0f;
                for (var sy = 0; sy < 3; sy++)
                for (var sx = 0; sx < 3; sx++)
                {
                    var u = (x + (sx + 0.5f) / 3f) / bw;
                    var v = (y + (sy + 0.5f) / 3f) / bh - 0.5f;
                    var half = 0.30f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(u * 1.02f) * Mathf.PI), 0.72f) *
                        Mathf.Lerp(0.55f, 1.05f, u);
                    var inside = Mathf.Abs(v) < half;
                    var dorsal = u > 0.30f && u < 0.62f && v > 0 && v < half + 0.13f * Mathf.Sin((u - 0.30f) / 0.32f * Mathf.PI);
                    var fin = u > 0.42f && u < 0.60f && v < 0 && v > -half - 0.09f * Mathf.Sin((u - 0.42f) / 0.18f * Mathf.PI);
                    if (inside || dorsal || fin) coverage += 1f / 9f;
                }
                body.SetPixel(x, y, new Color(1, 1, 1, coverage));
            }
            bodySprite = Make(body);

            const int tw = 64, th = 64;
            var tail = new Texture2D(tw, th, TextureFormat.RGBA32, false);
            for (var y = 0; y < th; y++)
            for (var x = 0; x < tw; x++)
            {
                var coverage = 0f;
                for (var sy = 0; sy < 3; sy++)
                for (var sx = 0; sx < 3; sx++)
                {
                    var u = (x + (sx + 0.5f) / 3f) / tw;
                    var v = (y + (sy + 0.5f) / 3f) / th - 0.5f;
                    // Forked tail: narrow at the stalk (right), wide and notched at the tip (left).
                    var spread = Mathf.Lerp(0.5f, 0.03f, Mathf.Clamp01(u / 0.92f));
                    var notch = u < 0.28f ? 0.30f * (1f - u / 0.28f) : 0f;
                    var inside = u <= 0.96f && Mathf.Abs(v) < spread && Mathf.Abs(v) > notch * 0.5f - 0.001f + (u < 0.28f ? 0f : -1f);
                    if (inside) coverage += 1f / 9f;
                }
                tail.SetPixel(x, y, new Color(1, 1, 1, coverage));
            }
            tailSprite = Make(tail);

            const int cs = 128;
            var caustic = new Texture2D(cs, cs, TextureFormat.RGBA32, false);
            for (var y = 0; y < cs; y++)
            for (var x = 0; x < cs; x++)
            {
                var u = x / (float)cs;
                var v = y / (float)cs;
                // Interference of three sine ridges gives the bright net seen on shallow water floors.
                var net = Mathf.Abs(Mathf.Sin(u * 17f + Mathf.Sin(v * 9f) * 1.6f)) *
                    Mathf.Abs(Mathf.Sin(v * 15f + Mathf.Sin(u * 11f) * 1.4f));
                var line = Mathf.SmoothStep(0.55f, 0.95f, 1f - net);
                var falloff = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f);
                caustic.SetPixel(x, y, new Color(1, 1, 1, line * falloff));
            }
            causticSprite = Make(caustic);

            const int bs = 32;
            var bubble = new Texture2D(bs, bs, TextureFormat.RGBA32, false);
            for (var y = 0; y < bs; y++)
            for (var x = 0; x < bs; x++)
            {
                var d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
                var ring = Mathf.Clamp01(1f - Mathf.Abs(d - 12.5f) / 1.8f);
                var glint = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(11f, 20f)) / 3.2f);
                bubble.SetPixel(x, y, new Color(1, 1, 1, Mathf.Max(ring * 0.9f, glint)));
            }
            bubbleSprite = Make(bubble);
        }
    }
}
