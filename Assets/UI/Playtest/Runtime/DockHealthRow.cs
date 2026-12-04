using UnityEngine;
using UnityEngine.UI;
namespace CatFishSlap.Phase5
{
    public sealed class DockHealthRow : MonoBehaviour
    {
        private readonly Image[] hearts = new Image[3];
        public void Initialize(Transform parent, Vector2 position)
        {
            transform.SetParent(parent, false);
            var row = (RectTransform)transform;
            row.anchorMin = row.anchorMax = Vector2.zero;
            row.pivot = Vector2.zero; row.anchoredPosition = position; row.sizeDelta = new Vector2(90, 24);
            for (var i=0; i<3; i++)
            {
                var node = new GameObject("Heart" + i, typeof(RectTransform), typeof(Image));
                node.transform.SetParent(row, false);
                var image = node.GetComponent<Image>();
                image.sprite = DockUiStyle.Theme.healthHeart; image.preserveAspect = true; image.raycastTarget = false;
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0, 0.5f);
                image.rectTransform.anchoredPosition = new Vector2(13 + i * 28, 0);
                image.rectTransform.sizeDelta = new Vector2(30,30); hearts[i] = image;
            }
        }
        public void SetHealth(int hp)
        {
            for(var i=0;i<hearts.Length;i++) if(hearts[i] != null)
            {
                var theme = DockUiStyle.Theme;
                var full = i < hp;
                // Empty hearts use their own sprite when the theme has one, otherwise a dimmed tint.
                if (theme != null && theme.heartEmpty != null)
                {
                    hearts[i].sprite = full ? theme.healthHeart : theme.heartEmpty;
                    hearts[i].color = Color.white;
                }
                else hearts[i].color = full ? Color.white : new Color(0.28f,0.24f,0.23f,0.7f);
            }
        }
        public static DockHealthRow Create(Transform parent, Vector2 position)
        {
            var row = new GameObject("HealthHearts", typeof(RectTransform)).AddComponent<DockHealthRow>();
            row.Initialize(parent, position); return row;
        }
    }
}
