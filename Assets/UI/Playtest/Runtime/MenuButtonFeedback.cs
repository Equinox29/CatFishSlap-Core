using UnityEngine;
using UnityEngine.EventSystems;

namespace CatFishSlap.Phase5
{
    public sealed class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        private UnityEngine.UI.Button button;
        private UnityEngine.UI.Image image;
        private UnityEngine.UI.Outline outline;
        private Color normal;
        private Color hoverColor;
        private bool hovered;
        private bool pressed;
        private bool selected;
        private SfxDirector sfx;
        private float lastDisabledAt = -100f;

        public void Configure(Color baseColor, Color activeColor)
        {
            button = GetComponent<UnityEngine.UI.Button>();
            sfx = FindFirstObjectByType<SfxDirector>();
            image = GetComponent<UnityEngine.UI.Image>();
            normal = baseColor;
            hoverColor = activeColor;
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            outline = GetComponent<UnityEngine.UI.Outline>();
            if (outline == null) outline = gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.32f, 0.94f, 0.98f, 0.72f);
            outline.effectDistance = new Vector2(2, -2);
            outline.useGraphicAlpha = true;
            outline.enabled = false;
            image.color = normal;
        }

        public void SetSelected(bool value) => selected = value;

        private void Update()
        {
            if (button == null || image == null) return;
            var enabled = button.IsInteractable();
            var active = enabled && (hovered || selected);
            var color = enabled ? active ? hoverColor : normal : new Color(0.20f, 0.31f, 0.38f, 0.72f);
            if (pressed && enabled) color *= 0.83f;
            image.color = Color.Lerp(image.color, color, 1 - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            outline.enabled = active;
            var scale = !enabled ? 1f : pressed ? 0.965f : active ? 1.035f : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * scale,
                1 - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        }

        public void OnPointerEnter(PointerEventData _)
        {
            hovered = true;
            if (button != null && button.IsInteractable()) sfx?.Play(SfxCue.Hover);
        }
        public void OnPointerExit(PointerEventData _) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData _)
        {
            if (button == null) return;
            if (!button.IsInteractable())
            {
                if (Time.unscaledTime - lastDisabledAt >= 0.45f)
                {
                    lastDisabledAt = Time.unscaledTime;
                    sfx?.Play(SfxCue.Disabled, 0.25f);
                }
                return;
            }
            pressed = true;
            sfx?.Play(name.Contains("Back") ? SfxCue.Back : SfxCue.Click);
        }
        public void OnPointerUp(PointerEventData _) => pressed = false;
        private void OnDisable() { hovered = false; pressed = false; transform.localScale = Vector3.one; }
    }
}
