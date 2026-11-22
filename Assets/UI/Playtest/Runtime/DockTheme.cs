using UnityEngine;
namespace CatFishSlap.Phase5
{
    [CreateAssetMenu(menuName = "CatFishSlap/Dock UI Theme")]
    public sealed class DockTheme : ScriptableObject
    {
        public Sprite menuFrame, phaseBanner, hudPanel, portraitFrame;
        public Sprite woodButton, actionButton, directionTile;
        public Sprite healthHeart, weightGauge, metalCardFrame, dangerButton;
        public Font displayFont;
        public TMPro.TMP_FontAsset displayFontTmp;
    }
}
