using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // Plays CC0 PVFX Foundry sprite-sheet effects (Assets/Resources/VisualEffects/PVFX) on UI.
    // Cosmetic only: callers trigger it from already-public presentation events, and it is click-through.
    public sealed class PvfxEffectPlayer : MonoBehaviour
    {
        public const string Folder = "VisualEffects/PVFX/";
        private const int Columns = 8;
        private const int PoolSize = 6;

        [System.Serializable] public sealed class DurationInfo { public float numerator_ms; public float denominator; }
        [System.Serializable] public sealed class FrameInfo { public DurationInfo duration; }
        [System.Serializable]
        public sealed class Manifest
        {
            public int[] source_size;
            public float[] pivot;
            public FrameInfo[] frames;
        }

        private sealed class Clip
        {
            public Sprite[] frames;
            public float frameSeconds;
            public Vector2 size;
            public Vector2 pivot01;
        }

        private sealed class Slot
        {
            public Image image;
            public Clip clip;
            public float startedAt;
            public bool active;
        }

        private static readonly Dictionary<string, Clip> Clips = new Dictionary<string, Clip>();
        private readonly Slot[] slots = new Slot[PoolSize];

        public int ActiveCount
        {
            get
            {
                var count = 0;
                foreach (var slot in slots) if (slot != null && slot.active) count++;
                return count;
            }
        }

        public static int FrameCount(string effect)
        {
            var clip = Load(effect);
            return clip == null ? 0 : clip.frames.Length;
        }

        public void Initialize()
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var go = new GameObject("PvfxSlot" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var image = go.GetComponent<Image>();
                image.raycastTarget = false;
                image.enabled = false;
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                slots[i] = new Slot { image = image };
            }
        }

        // Plays one effect with its manifest pivot at anchoredPosition (stage space). Returns false if the
        // effect is missing, so a missing asset never breaks a strike.
        public bool Play(string effect, Vector2 anchoredPosition, float scale, Color? tint = null, bool mirror = false)
        {
            var clip = Load(effect);
            if (clip == null || slots[0] == null) return false;
            var reduced = PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1;
            var slot = FreeSlot();
            var rect = (RectTransform)slot.image.transform;
            var finalScale = scale * (reduced ? 0.7f : 1f);
            rect.pivot = clip.pivot01;
            rect.sizeDelta = clip.size * finalScale;
            rect.anchoredPosition = anchoredPosition;
            rect.localScale = new Vector3(mirror ? -1f : 1f, 1f, 1f);
            var color = tint ?? Color.white;
            color.a *= reduced ? 0.6f : 1f;
            slot.image.color = color;
            slot.image.sprite = clip.frames[0];
            slot.image.enabled = true;
            slot.clip = clip;
            slot.startedAt = Time.unscaledTime;
            slot.active = true;
            return true;
        }

        public void ResetEffects()
        {
            foreach (var slot in slots)
            {
                if (slot == null) continue;
                slot.active = false;
                if (slot.image != null) slot.image.enabled = false;
            }
        }

        private void Update()
        {
            foreach (var slot in slots)
            {
                if (slot == null || !slot.active) continue;
                var index = (int)((Time.unscaledTime - slot.startedAt) / slot.clip.frameSeconds);
                if (index >= slot.clip.frames.Length)
                {
                    slot.active = false;
                    slot.image.enabled = false;
                    continue;
                }
                slot.image.sprite = slot.clip.frames[index];
            }
        }

        private Slot FreeSlot()
        {
            Slot oldest = null;
            foreach (var slot in slots)
            {
                if (!slot.active) return slot;
                if (oldest == null || slot.startedAt < oldest.startedAt) oldest = slot;
            }
            return oldest;
        }

        private static Clip Load(string effect)
        {
            if (Clips.TryGetValue(effect, out var cached) && cached != null && cached.frames[0] != null) return cached;
            var texture = Resources.Load<Texture2D>(Folder + effect);
            var json = Resources.Load<TextAsset>(Folder + effect);
            if (texture == null || json == null) return null;
            var manifest = JsonUtility.FromJson<Manifest>(json.text);
            if (manifest == null || manifest.source_size == null || manifest.source_size.Length < 2 ||
                manifest.frames == null || manifest.frames.Length == 0) return null;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var width = manifest.source_size[0];
            var height = manifest.source_size[1];
            var frames = new Sprite[manifest.frames.Length];
            for (var n = 0; n < frames.Length; n++)
            {
                var column = n % Columns;
                var row = n / Columns;
                // Sheet rows read top to bottom; Unity texture rects start at the bottom.
                var rect = new Rect(column * width, texture.height - (row + 1) * height, width, height);
                frames[n] = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                frames[n].name = effect + "_" + n;
            }
            var first = manifest.frames[0].duration;
            var ms = first != null && first.denominator > 0 ? first.numerator_ms / first.denominator : 75f;
            var px = manifest.pivot != null && manifest.pivot.Length >= 2 ? manifest.pivot[0] : width * 0.5f;
            var py = manifest.pivot != null && manifest.pivot.Length >= 2 ? manifest.pivot[1] : height * 0.5f;
            var clip = new Clip
            {
                frames = frames,
                frameSeconds = Mathf.Max(0.01f, ms / 1000f),
                size = new Vector2(width, height),
                // The manifest pivot is measured from the top-left; UI pivots start at the bottom-left.
                pivot01 = new Vector2(px / width, 1f - py / height)
            };
            Clips[effect] = clip;
            return clip;
        }
    }
}
