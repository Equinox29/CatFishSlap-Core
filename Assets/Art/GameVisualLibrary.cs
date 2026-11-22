using System;
using UnityEngine;

namespace CatFishSlap.Art
{
    [Serializable]
    public sealed class CardArtwork
    {
        [Tooltip("Use this when the entire printed card is one image. Leave the layered fields empty.")]
        public Sprite completeCard;

        [Tooltip("Optional central image when assembling a card from separate layers.")]
        public Sprite illustration;
        public Sprite frame;
        public Sprite accent;
    }

    [Serializable]
    public sealed class RpsCardArtwork
    {
        public Sprite cardBack;

        [Header("Three Base Face Designs")]
        public Sprite rock;
        public Sprite paper;
        public Sprite scissors;

        [Header("Copper")]
        public CardArtwork copperRock = new CardArtwork();
        public CardArtwork copperPaper = new CardArtwork();
        public CardArtwork copperScissors = new CardArtwork();

        [Header("Iron")]
        public CardArtwork ironRock = new CardArtwork();
        public CardArtwork ironPaper = new CardArtwork();
        public CardArtwork ironScissors = new CardArtwork();

        [Header("Gold")]
        public CardArtwork goldRock = new CardArtwork();
        public CardArtwork goldPaper = new CardArtwork();
        public CardArtwork goldScissors = new CardArtwork();
    }

    [Serializable]
    public sealed class FishCardArtwork
    {
        public Sprite cardBack;

        [Header("Common Fish")]
        public CardArtwork tilapia = new CardArtwork();
        public CardArtwork mackerel = new CardArtwork();
        public CardArtwork tuna = new CardArtwork();
        public CardArtwork squid = new CardArtwork();

        [Header("Special Fish")]
        public CardArtwork pufferfish = new CardArtwork();
        public CardArtwork goldenTilapia = new CardArtwork();
        public CardArtwork inkSquid = new CardArtwork();
        public CardArtwork whale = new CardArtwork();
        public CardArtwork wildSnake = new CardArtwork();
    }

    [Serializable]
    public sealed class BoardArtwork
    {
        [Tooltip("Use this when the physical board is one complete image.")]
        public Sprite completeBoard;

        [Header("Optional Board Layers")]
        public Sprite tableSurface;
        public Sprite boardFrame;
        public Sprite playerOneArea;
        public Sprite playerTwoArea;
        public Sprite rpsDeckArea;
        public Sprite fishDeckArea;
        public Sprite weightTrack;
        public Sprite slapArea;
    }

    [Serializable]
    public sealed class UiArtwork
    {
        public Sprite gameLogo;
        public Sprite panel;
        public Sprite primaryButton;
        public Sprite secondaryButton;
        public Sprite inputField;
        public Sprite cardSlot;
        public Sprite playerPortrait;
        public Sprite botPortrait;
        public Sprite healthIcon;
        public Sprite weightIcon;
        public Sprite fishIcon;
        public Sprite connectionIcon;
    }

    [Serializable]
    public sealed class BackgroundArtwork
    {
        public Sprite mainMenu;
        public Sprite gameplay;
        public Sprite matchResult;
    }

    [Serializable]
    public sealed class SlapRoundArtwork
    {
        public Sprite background;
        [Header("Fisher Cat Battle")]
        public GameObject fisherCat1;
        public GameObject fisherCat2;
        public Sprite[] fishWeapons = new Sprite[4];
        public Sprite shield;
        public Sprite leftHand;
        public Sprite rightHand;
        public Sprite leftDirection;
        public Sprite rightDirection;
        public Sprite countdown;
        public Sprite impact;
        public Sprite roundWin;
        public Sprite roundLoss;
    }

    [CreateAssetMenu(fileName = "GameVisualLibrary", menuName = "CatFishSlap/Art/Game Visual Library")]
    public sealed class GameVisualLibrary : ScriptableObject
    {
        [Header("Cards")]
        public RpsCardArtwork rpsCards = new RpsCardArtwork();
        public FishCardArtwork fishCards = new FishCardArtwork();

        [Header("Game Screens")]
        public BoardArtwork board = new BoardArtwork();
        public UiArtwork ui = new UiArtwork();
        public BackgroundArtwork backgrounds = new BackgroundArtwork();
        public SlapRoundArtwork slapRound = new SlapRoundArtwork();
    }
}
