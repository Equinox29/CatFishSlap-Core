using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // Pooled cosmetic card flights. Faces are supplied only after the owning client
    // has received private data or the public RPS result has resolved.
    public sealed class CardFlightView : MonoBehaviour
    {
        private sealed class Flight
        {
            public Image image;
            public Sprite back, face;
            public Vector2 from, to;
            public float started, duration, delay;
            public Action completed;
            public bool active, fishReveal;
            public Vector2 size;
        }

        private readonly Flight[] flights = new Flight[8];
        private RectTransform root;
        public int ActiveCount { get; private set; }
        public bool Busy => ActiveCount > 0;

        public void Initialize()
        {
            root = (RectTransform)transform;
            for (var i = 0; i < flights.Length; i++)
            {
                var node = new GameObject("FlyingCard" + i, typeof(RectTransform), typeof(Image));
                node.transform.SetParent(transform, false);
                var image = node.GetComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.enabled = false;
                flights[i] = new Flight { image = image };
            }
        }

        public void Fly(Sprite back, Sprite face, Vector2 from, Vector2 to,
            Vector2 size, float delay = 0, Action completed = null, float duration = 0.47f)
        {
            Flight flight = null;
            foreach (var candidate in flights)
                if (!candidate.active) { flight = candidate; break; }
            if (flight == null)
            {
                // A burst of late packets should settle the oldest visual flight, not
                // accumulate more temporary objects or change the authoritative state.
                flight = flights[0];
                Finish(flight);
            }
            flight.fishReveal = false;
            flight.size = size;
            flight.back = back;
            flight.face = face;
            flight.from = from;
            flight.to = to;
            flight.started = Time.unscaledTime;
            flight.duration = duration;
            flight.delay = delay;
            flight.completed = completed;
            flight.active = true;
            flight.image.sprite = back != null ? back : face;
            flight.image.enabled = true;
            flight.image.rectTransform.sizeDelta = size;
            flight.image.rectTransform.anchoredPosition = from;
            flight.image.rectTransform.localScale = Vector3.one;
            ActiveCount++;
        }

        public void RevealFish(Sprite back, Sprite face, Vector2 from, Vector2 to,
            Vector2 size, float delay = 0, Action completed = null)
        {
            Fly(back, face, from, to, size, delay, completed);
            foreach (var flight in flights)
                if (flight.active && flight.face == face && flight.to == to && !flight.fishReveal)
                {
                    flight.fishReveal = true;
                    flight.duration = PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1 ? 0.55f : 1.65f;
                    break;
                }
        }

        public void CancelAll()
        {
            foreach (var flight in flights) if (flight != null && flight.active) Finish(flight);
        }

        private void Update()
        {
            if (root == null) return;
            foreach (var flight in flights)
            {
                if (flight == null || !flight.active) continue;
                var t = Mathf.Clamp01((Time.unscaledTime - flight.started - flight.delay) / flight.duration);
                if (t >= 1f) { Finish(flight); continue; }
                if (flight.fishReveal)
                {
                    var rectFish = flight.image.rectTransform;
                    var pop = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.22f));
                    var settle = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.68f) / 0.32f));
                    // Lower and smaller than before so the reveal no longer covers the phase banner and prompt.
                    var center = new Vector2(0, 22f); // clear of the Boost/Debuff buttons below and the banner above
                    rectFish.anchoredPosition = Vector2.Lerp(Vector2.Lerp(flight.from, center, pop), flight.to, settle);
                    var preview = new Vector2(84, 118);
                    rectFish.sizeDelta = Vector2.Lerp(Vector2.Lerp(flight.size * 0.5f, preview, pop), flight.size, settle);
                    rectFish.localRotation = Quaternion.identity;
                    rectFish.localScale = Vector3.one;
                    flight.image.sprite = flight.face;
                    continue;
                }
                var ease = Mathf.SmoothStep(0, 1, t);
                var p = Vector2.Lerp(flight.from, flight.to, ease);
                p.y += Mathf.Sin(Mathf.PI * t) * 35f;
                var rect = flight.image.rectTransform;
                rect.anchoredPosition = p;
                rect.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-12, 0, ease));
                var scaleX = Mathf.Max(0.08f, Mathf.Abs(Mathf.Cos(Mathf.PI * t)));
                rect.localScale = new Vector3(scaleX, 1 + Mathf.Sin(Mathf.PI * t) * 0.09f, 1);
                flight.image.sprite = t < 0.5f || flight.face == null ? flight.back : flight.face;
                if (flight.image.sprite == null) flight.image.sprite = flight.face;
            }
        }

        private void Finish(Flight flight)
        {
            flight.active = false;
            flight.image.enabled = false;
            flight.image.rectTransform.localScale = Vector3.one;
            ActiveCount = Mathf.Max(0, ActiveCount - 1);
            var callback = flight.completed;
            flight.completed = null;
            callback?.Invoke();
        }
    }
}
