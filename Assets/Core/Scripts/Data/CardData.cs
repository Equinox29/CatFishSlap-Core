using UnityEngine;

namespace CatFishSlap.Cards
{
    public enum DeckType
    {
        FishCard,
        RPSCard
    }

    public enum RPSSign
    {
        None,
        Rock,
        Paper,
        Scissors
    }

    public enum MaterialTier
    {
        None = 0,
        Copper = 1,
        Iron = 2,
        Gold = 3
    }

    [CreateAssetMenu(fileName = "NewCardData", menuName = "CatFishSlap/Card Data")]
    public class CardData : ScriptableObject
    {
        [Header("Card Identity")]
        public string cardName = "New Card";
        public DeckType deckType = DeckType.FishCard;

        [Header("Fish Deck Properties")]
        [Tooltip("Weight in kg toward the 30kg Slap Round milestone.")]
        [Range(0f, 15f)] public float fishWeight = 0.0f;
        public bool hasEffect = false;

        [Header("RPS Deck Properties")]
        public RPSSign rpsSign = RPSSign.None;
        public MaterialTier materialTier = MaterialTier.None;
        [Tooltip("Fixed modifier amount. Player chooses at runtime to apply as (+) to self or (-) to enemy.")]
        [Range(0, 3)] public int modifierValue = 0;

        [Header("Visuals & Description")]
        public Sprite artwork;
        [TextArea(2, 4)] public string description;
    }
}
