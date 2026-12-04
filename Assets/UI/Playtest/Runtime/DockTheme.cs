using UnityEngine;
namespace CatFishSlap.Phase5
{
    [CreateAssetMenu(menuName = "CatFishSlap/Dock UI Theme")]
    public sealed class DockTheme : ScriptableObject
    {
        public Sprite menuFrame, phaseBanner, hudPanel, portraitFrame;
        public Sprite woodButton, actionButton, directionTile;
        public Sprite healthHeart, weightGauge, metalCardFrame, dangerButton;
        // V2 additions (Assets/Art/UI/V2). Any field left empty falls back to the older art.
        public Sprite heartEmpty, thresholdPanel, noticeSmall, settingsGear, settingsPanel;
        public Sprite sliderTrack, sliderFill, sliderKnob;
        // R4 hand-card parts (Assets/Art/UI/R4). When rpsCardFace and the paw sprites are set, hand and reveal
        // cards are built from them plus live text; otherwise the supplied complete-card art is used.
        public Sprite rpsCardFace, pawHalo, pawRock, pawPaper, pawScissors;
        // HUD stat icons (Assets/Art/UI/R4); when both are set the HUD shows icon + number instead of words.
        public Sprite iconTrophy, iconFish;
        public Sprite dealerIdle, dealerDeal;
        public Font displayFont;
        public TMPro.TMP_FontAsset displayFontTmp;
    }
}
