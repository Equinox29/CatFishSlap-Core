using System;
using UnityEngine;

namespace CatFishSlap.Phase3
{
    public enum FishType { Tilapia, Mackerel, Tuna, Squid, Pufferfish, GoldenTilapia, InkSquid, Whale, WildSnake }
    public enum FishEffect { None, Pufferfish, GoldenGlow, InkSpray, TailSplash, FishStolen }
    public enum FishClass { Common, Special }
    public enum FishZone { Drawn, Collection }
    public enum BuffChoice { None, Boost, Debuff }

    [Serializable]
    public struct FishDefinition
    {
        public FishType Type;
        public string DisplayName;
        public FishClass Classification;
        public int BaseWeightKg;
        public FishEffect Effect;
        public int DrawWeight;

        public FishDefinition(FishType type, string name, FishClass classification, int baseWeightKg,
            FishEffect effect, int drawWeight)
        {
            Type = type;
            DisplayName = name;
            Classification = classification;
            BaseWeightKg = baseWeightKg;
            Effect = effect;
            DrawWeight = drawWeight;
        }
    }

    [CreateAssetMenu(fileName = "FishDeckConfig", menuName = "CatFishSlap/Fish Deck Configuration")]
    public sealed class FishDeckConfig : ScriptableObject
    {
        [SerializeField] private FishDefinition[] definitions = TemporaryDefaults();
        [Min(1)] public int maxHp = 3;
        [Min(1)] public int slapThresholdKg = 15;
        [Min(0)] public int inkTimePenaltySeconds = 3;

        public FishDefinition[] Definitions => (FishDefinition[])definitions.Clone();

        public static FishDefinition[] TemporaryDefaults() => new[]
        {
            new FishDefinition(FishType.Tilapia, "Tilapia", FishClass.Common, 3, FishEffect.None, 12),
            new FishDefinition(FishType.Mackerel, "Mackerel", FishClass.Common, 4, FishEffect.None, 12),
            new FishDefinition(FishType.Tuna, "Tuna", FishClass.Common, 5, FishEffect.None, 12),
            new FishDefinition(FishType.Squid, "Squid", FishClass.Common, 6, FishEffect.None, 12),
            new FishDefinition(FishType.Pufferfish, "Pufferfish", FishClass.Special, 4, FishEffect.Pufferfish, 3),
            new FishDefinition(FishType.GoldenTilapia, "Golden Tilapia", FishClass.Special, 5, FishEffect.GoldenGlow, 3),
            new FishDefinition(FishType.InkSquid, "Ink Squid", FishClass.Special, 6, FishEffect.InkSpray, 3),
            new FishDefinition(FishType.Whale, "Whale", FishClass.Special, 0, FishEffect.TailSplash, 1),
            new FishDefinition(FishType.WildSnake, "Wild Snake", FishClass.Special, 0, FishEffect.FishStolen, 1)
        };
    }
}
