using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // Painted three-quarter dealer cat for the RPS board: two sprites (idle, deal) plus the held deck.
    // Replaces the front-facing cutout rig on the board only; the Slap round keeps its own rig.
    public sealed class DealerSticker : MonoBehaviour
    {
        private Image cat, deck;
        private RectTransform deckRect, catRect;
        private Sprite idle, deal;
        private float poseUntil, shuffleUntil;
        private const float Size = 520f;

        public RectTransform HeldDeck => deckRect;

        public static DealerSticker Create(RectTransform parent, Sprite idleSprite, Sprite dealSprite, Sprite deckBack)
        {
            var go = new GameObject("DealerSticker", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var sticker = go.AddComponent<DealerSticker>();
            sticker.idle = idleSprite;
            sticker.deal = dealSprite != null ? dealSprite : idleSprite;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;

            var catGo = new GameObject("Cat", typeof(RectTransform), typeof(Image));
            catGo.transform.SetParent(rect, false);
            sticker.catRect = (RectTransform)catGo.transform;
            sticker.catRect.anchorMin = sticker.catRect.anchorMax = new Vector2(0.5f, 0f);
            sticker.catRect.pivot = new Vector2(0.5f, 0f);
            sticker.catRect.sizeDelta = new Vector2(Size, Size);
            sticker.catRect.anchoredPosition = Vector2.zero;
            sticker.cat = catGo.GetComponent<Image>();
            sticker.cat.sprite = idleSprite;
            sticker.cat.raycastTarget = false;
            sticker.cat.preserveAspect = true;

            var deckGo = new GameObject("HeldDeck", typeof(RectTransform), typeof(Image));
            deckGo.transform.SetParent(rect, false);
            sticker.deckRect = (RectTransform)deckGo.transform;
            sticker.deckRect.anchorMin = sticker.deckRect.anchorMax = new Vector2(0.5f, 0f);
            sticker.deckRect.sizeDelta = new Vector2(70, 98);
            sticker.deckRect.anchoredPosition = new Vector2(-70, 80);
            sticker.deck = deckGo.GetComponent<Image>();
            sticker.deck.sprite = deckBack;
            sticker.deck.raycastTarget = false;
            return sticker;
        }

        public void Shuffle() { shuffleUntil = Time.unscaledTime + 0.9f; }
        public void Deal() { poseUntil = Time.unscaledTime + 0.45f; }

        private void Update()
        {
            var now = Time.unscaledTime;
            var dealing = now < poseUntil;
            cat.sprite = dealing ? deal : idle;
            // Gentle breathing keeps the dealer alive without moving the planted feet.
            var breathe = 1f + 0.012f * Mathf.Sin(now * 1.6f);
            catRect.localScale = new Vector3(1f, breathe, 1f);
            var wiggle = now < shuffleUntil ? Mathf.Sin(now * 38f) * 4f : 0f;
            deckRect.localRotation = Quaternion.Euler(0, 0, wiggle);
            deckRect.anchoredPosition = new Vector2(-70 + (dealing ? -14f : 0f), 80 + (dealing ? 10f : 0f));
        }
    }
}
