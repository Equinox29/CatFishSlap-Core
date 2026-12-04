using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // Full-screen feedback for Boost and Debuff. Purely cosmetic: it is started from the already
    // replicated buff decision and never reads or writes gameplay state.
    public sealed class ScreenEffects : MonoBehaviour
    {
        private const int SparkCount = 18;
        private const float BuffDuration = 1.55f;
        private float duration = BuffDuration, peak = 0.55f;
        private bool quiet;

        private RectTransform shakeTarget, canvas;
        private PvfxEffectPlayer pvfx;
        private Image vignette, wash;
        private readonly Image[] sparks = new Image[SparkCount];
        private readonly float[] sparkSeed = new float[SparkCount];
        private TextMeshProUGUI label;
        private Sprite vignetteSprite, sparkSprite;
        private float startedAt = -10f;
        private bool boost, targetIsMe;
        private Vector2 origin;
        private Color tint;
        private float shakePower;

        public bool Active => Time.unscaledTime - startedAt < duration;

        public void Initialize(RectTransform shake, PvfxEffectPlayer effects)
        {
            shakeTarget = shake;
            canvas = (RectTransform)transform;
            pvfx = effects;
            vignetteSprite = MakeVignette();
            sparkSprite = Resources.Load<Sprite>("VisualEffects/Kenney/star_02");
            vignette = Make("BuffVignette", vignetteSprite);
            Stretch(vignette.rectTransform);
            wash = Make("BuffWash", null);
            Stretch(wash.rectTransform);
            for (var i = 0; i < SparkCount; i++)
            {
                sparks[i] = Make("BuffSpark" + i, sparkSprite);
                sparks[i].rectTransform.sizeDelta = Vector2.one * (14 + i % 4 * 7);
                sparkSeed[i] = ((i * 37) % 19) / 19f;
            }
            var node = new GameObject("BuffLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            node.transform.SetParent(transform, false);
            label = node.GetComponent<TextMeshProUGUI>();
            if (DockUiStyle.Theme != null && DockUiStyle.Theme.displayFontTmp != null)
                label.font = DockUiStyle.Theme.displayFontTmp;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 54;
            label.raycastTarget = false;
            label.outlineWidth = 0.28f;
            label.outlineColor = new Color(0.02f, 0.07f, 0.12f, 0.95f);
            ((RectTransform)node.transform).sizeDelta = new Vector2(360, 90);
            Hide();
        }

        // ownPoint / rivalPoint are canvas-centred anchored positions of each side's stats.
        public void PlayBuff(bool isBoost, bool winnerIsMe, int kg, Vector2 ownPoint, Vector2 rivalPoint)
        {
            if (canvas == null) return;
            quiet = false;
            duration = BuffDuration;
            boost = isBoost;
            targetIsMe = isBoost ? winnerIsMe : !winnerIsMe;
            origin = targetIsMe ? ownPoint : rivalPoint;
            tint = isBoost ? (targetIsMe ? new Color(0.38f, 1f, 0.74f) : new Color(1f, 0.74f, 0.30f)) :
                new Color(1f, 0.26f, 0.30f);
            startedAt = Time.unscaledTime;
            var reduced = PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1;
            shakePower = reduced ? 0f : !isBoost && targetIsMe ? 16f : !isBoost ? 7f : 0f;
            peak = !isBoost && targetIsMe ? 0.85f : 0.55f;
            label.text = (isBoost ? "+" : "-") + Mathf.Max(0, kg) + " KG";
            label.color = isBoost ? new Color(0.62f, 1f, 0.82f) : new Color(1f, 0.52f, 0.46f);
            ((RectTransform)label.transform).anchoredPosition = origin;
            if (pvfx == null) return;
            if (isBoost)
            {
                pvfx.Play("level-up", origin + new Vector2(0, 30), 2.4f, tint);
                pvfx.Play("star-burst-pickup", origin, 2.0f, new Color(1f, 0.9f, 0.5f));
            }
            else if (targetIsMe)
            {
                pvfx.Play("punch-hit", origin, 3.2f, new Color(1f, 0.55f, 0.5f));
                pvfx.Play("shockwave-ring", origin, 3.0f, new Color(1f, 0.3f, 0.3f, 0.9f));
            }
            else
            {
                pvfx.Play("shockwave-ring", origin, 3.2f, new Color(1f, 0.32f, 0.36f, 0.95f));
                pvfx.Play("stun-stars", origin + new Vector2(0, 55), 2.4f);
            }
        }

        // Short edge flash (and optional shake) without sparks or text, e.g. when you take a Slap hit.
        public void Pulse(Color color, float strength, float shake)
        {
            if (canvas == null) return;
            quiet = true;
            duration = 0.62f;
            boost = false;
            targetIsMe = true;
            tint = color;
            peak = strength;
            startedAt = Time.unscaledTime;
            shakePower = PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1 ? 0f : shake;
        }

        public void Hide()
        {
            startedAt = -10f;
            if (vignette != null) vignette.enabled = false;
            if (wash != null) wash.enabled = false;
            if (label != null) label.enabled = false;
            foreach (var spark in sparks) if (spark != null) spark.enabled = false;
            if (shakeTarget != null) shakeTarget.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            if (!Active)
            {
                if (vignette != null && (vignette.enabled || label.enabled)) Hide();
                return;
            }
            var t = Mathf.Clamp01((Time.unscaledTime - startedAt) / duration);
            var pulse = Mathf.Sin(Mathf.Min(1f, t * 1.25f) * Mathf.PI);
            var strong = !boost && targetIsMe;
            vignette.enabled = true;
            vignette.color = new Color(tint.r, tint.g, tint.b, pulse * peak);
            wash.enabled = !quiet && (strong || boost);
            wash.color = new Color(tint.r, tint.g, tint.b, pulse * (strong ? 0.20f : 0.08f));
            var sign = boost ? 1f : -1f;
            for (var i = 0; i < SparkCount; i++)
            {
                var local = Mathf.Repeat(t * 1.35f + sparkSeed[i], 1f);
                var spark = sparks[i];
                spark.enabled = !quiet && t < 0.95f;
                var x = (sparkSeed[i] - 0.5f) * 300f + Mathf.Sin(local * 7f + i) * 18f;
                var y = sign * (local * 190f - 30f) + (boost ? 0f : 70f);
                spark.rectTransform.anchoredPosition = origin + new Vector2(x, y);
                spark.rectTransform.localRotation = Quaternion.Euler(0, 0, local * 240f * (i % 2 == 0 ? 1 : -1));
                spark.color = new Color(tint.r, tint.g, tint.b, Mathf.Sin(local * Mathf.PI) * (1f - t));
            }
            label.enabled = !quiet;
            var pop = Mathf.Min(1f, t / 0.18f);
            label.transform.localScale = Vector3.one * (0.6f + 0.55f * Mathf.Sin(pop * Mathf.PI * 0.5f));
            label.rectTransform.anchoredPosition = origin + new Vector2(0, 70f + t * 55f);
            label.alpha = Mathf.Clamp01((1f - t) * 3f);
            if (shakeTarget != null)
            {
                var power = shakePower * (1f - t) * (1f - t);
                shakeTarget.anchoredPosition = power <= 0.05f ? Vector2.zero : new Vector2(
                    (Mathf.PerlinNoise(Time.unscaledTime * 38f, 0.3f) - 0.5f) * 2f * power,
                    (Mathf.PerlinNoise(0.7f, Time.unscaledTime * 38f) - 0.5f) * 2f * power);
            }
        }

        private void OnDisable()
        {
            if (shakeTarget != null) shakeTarget.anchoredPosition = Vector2.zero;
        }

        private Image Make(string name, Sprite sprite)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(transform, false);
            var image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.preserveAspect = false;
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Sprite MakeVignette()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = (x - (size - 1) * 0.5f) / (size * 0.5f);
                var dy = (y - (size - 1) * 0.5f) / (size * 0.5f);
                var edge = Mathf.Clamp01((Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 0.55f +
                    Mathf.Sqrt(dx * dx + dy * dy) * 0.45f - 0.45f) / 0.55f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(edge * edge * 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
