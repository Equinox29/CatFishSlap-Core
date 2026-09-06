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
        None,
        Copper,
        Silver,
        Gold
    }

    [CreateAssetMenu(fileName = "NewCardData", menuName = "CatFishSlap/Card Data")]
    public class CardData : ScriptableObject
    {
        [Header("Card Identity")]
        public string cardName = "New Card";
        public DeckType deckType = DeckType.FishCard;

        [Header("Fish Deck Properties")]
        [Tooltip("Weight in kg toward the 12kg Slap Round milestone.")]
        [Range(0f, 12f)] public float fishWeight = 0.0f;
        public bool hasEffect = false;

        [Header("RPS Deck Properties")]
        public RPSSign rpsSign = RPSSign.None;
        public MaterialTier materialTier = MaterialTier.None;
        [Tooltip("Fixed modifier amount. Player chooses at runtime to apply as (+) to self or (-) to enemy.")]
        [Range(0, 5)] public int modifierValue = 1;

        [Header("Visuals & Description")]
        public Sprite artwork;
        [TextArea(2, 4)] public string description;
    }
}