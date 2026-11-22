using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace CatFishSlap.Phase2.Tests
{
    public sealed class RpsRulesTests
    {
        private sealed class ConstantRandom : Random
        {
            public override int Next(int maxValue) => 0;
        }

        private static RpsCard Card(int id, RpsSymbol symbol, RpsMaterial material) => new RpsCard(id, symbol, material);

        [TestCase(RpsSymbol.Rock, RpsSymbol.Scissors)]
        [TestCase(RpsSymbol.Paper, RpsSymbol.Rock)]
        [TestCase(RpsSymbol.Scissors, RpsSymbol.Paper)]
        public void StandardSymbolWins(RpsSymbol winner, RpsSymbol loser)
        {
            Assert.That(RpsRules.Compare(Card(1, winner, RpsMaterial.Copper), Card(2, loser, RpsMaterial.Gold)), Is.EqualTo(1));
            Assert.That(RpsRules.Compare(Card(2, loser, RpsMaterial.Gold), Card(1, winner, RpsMaterial.Copper)), Is.EqualTo(-1));
        }

        [TestCase(RpsMaterial.Gold, RpsMaterial.Iron)]
        [TestCase(RpsMaterial.Gold, RpsMaterial.Copper)]
        [TestCase(RpsMaterial.Iron, RpsMaterial.Copper)]
        public void SameSymbolUsesMaterial(RpsMaterial winner, RpsMaterial loser)
        {
            Assert.That(RpsRules.Compare(Card(1, RpsSymbol.Rock, winner), Card(2, RpsSymbol.Rock, loser)), Is.EqualTo(1));
        }

        [Test]
        public void ExactTieHasNoWinnerOrModifier()
        {
            var result = RpsRules.Resolve(17, Card(1, RpsSymbol.Scissors, RpsMaterial.Iron),
                Card(2, RpsSymbol.Scissors, RpsMaterial.Iron));
            Assert.That(result.Resolved, Is.True);
            Assert.That(result.TurnId, Is.EqualTo(17));
            Assert.That(result.Winner, Is.Zero);
            Assert.That(result.ModifierMagnitudeKg, Is.Zero);
        }

        [TestCase(RpsMaterial.Gold, 1)]
        [TestCase(RpsMaterial.Iron, 2)]
        [TestCase(RpsMaterial.Copper, 3)]
        public void WinningMaterialDeterminesModifier(RpsMaterial material, int magnitude)
        {
            var result = RpsRules.Resolve(1, Card(1, RpsSymbol.Paper, material),
                Card(2, RpsSymbol.Rock, RpsMaterial.Gold));
            Assert.That(result.Winner, Is.EqualTo(1));
            Assert.That(result.WinningMaterial, Is.EqualTo(material));
            Assert.That(result.ModifierMagnitudeKg, Is.EqualTo(magnitude));
        }

        [Test]
        public void StartingHandContainsOneOfEachSymbolAndUniqueIds()
        {
            var nextId = 1;
            var hand = RpsRules.StartingHand(new Random(7), ref nextId);
            Assert.That(hand.Select(x => x.Symbol), Is.EquivalentTo(new[] { RpsSymbol.Rock, RpsSymbol.Paper, RpsSymbol.Scissors }));
            Assert.That(hand.Select(x => x.Id).Distinct().Count(), Is.EqualTo(3));
            Assert.That(hand.All(x => x.Material >= RpsMaterial.Copper && x.Material <= RpsMaterial.Gold), Is.True);
        }

        [Test]
        public void DrawCanReachEveryCombinationAndNeverReusesId()
        {
            var nextId = 1;
            var random = new Random(13);
            var cards = new RpsCard[1000];
            for (var i = 0; i < cards.Length; i++) cards[i] = RpsRules.Draw(random, ref nextId);
            Assert.That(cards.Select(x => ((int)x.Symbol, (int)x.Material)).Distinct().Count(), Is.EqualTo(9));
            Assert.That(cards.Select(x => x.Id).Distinct().Count(), Is.EqualTo(1000));
        }

        [Test]
        public void DuplicateCombinationsRemainDistinctCards()
        {
            var nextId = 8;
            var random = new ConstantRandom();
            var a = RpsRules.Draw(random, ref nextId);
            var b = RpsRules.Draw(random, ref nextId);
            Assert.That(a.Id, Is.Not.EqualTo(b.Id));
            Assert.That(a.Symbol, Is.EqualTo(b.Symbol));
            Assert.That(a.Material, Is.EqualTo(b.Material));
            Assert.That(RpsRules.Compare(a, b), Is.Zero);
        }

        [Test]
        public void ActiveRpsRulesDoNotReferenceLegacyCardDataOrSilver()
        {
            Assert.That(Enum.GetNames(typeof(RpsMaterial)), Is.EquivalentTo(new[] { "Copper", "Iron", "Gold" }));
            Assert.That(typeof(MatchFlowController).Assembly.GetReferencedAssemblies()
                .Any(assembly => assembly.Name == "Assembly-CSharp"), Is.False);
        }

        [Test]
        public void LegacyAuthoringAssetMatchesCurrentMaterialAndModifier()
        {
            var asset = AssetDatabase.LoadMainAssetAtPath("Assets/Data/ScriptableObjects/Cards/RPS_CopperRock.asset");
            Assert.That(asset, Is.Not.Null);
            var data = new SerializedObject(asset);
            Assert.That(data.FindProperty("materialTier").intValue, Is.EqualTo(1));
            Assert.That(data.FindProperty("modifierValue").intValue, Is.EqualTo(RpsRules.Modifier(RpsMaterial.Copper)));
            var materialType = asset.GetType().GetField("materialTier").FieldType;
            Assert.That(Enum.GetNames(materialType), Is.EquivalentTo(new[] { "None", "Copper", "Iron", "Gold" }));
        }

        [Test]
        public void LegacyFishWeightInspectorUsesFifteenKgLimit()
        {
            var asset = AssetDatabase.LoadMainAssetAtPath("Assets/Data/ScriptableObjects/Cards/Fish_Pufferfish.asset");
            Assert.That(asset, Is.Not.Null);
            var weight = asset.GetType().GetField("fishWeight");
            var range = (UnityEngine.RangeAttribute)Attribute.GetCustomAttribute(weight, typeof(UnityEngine.RangeAttribute));
            Assert.That(range, Is.Not.Null);
            Assert.That(range.max, Is.EqualTo(15f));
        }

        [Test]
        public void PublicRpsStateIsServerWriteOnly()
        {
            var gameObject = new GameObject("RpsPermissionsTest", typeof(NetworkObject), typeof(MatchFlowController));
            try
            {
                var controller = gameObject.GetComponent<MatchFlowController>();
                foreach (var name in new[] { "phase", "turnId", "turnNumber", "hostLocked", "clientLocked", "result" })
                {
                    var field = typeof(MatchFlowController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                    Assert.That(field, Is.Not.Null, name);
                    var variable = field.GetValue(controller) as NetworkVariableBase;
                    Assert.That(variable, Is.Not.Null, name);
                    Assert.That(variable.WritePerm, Is.EqualTo(NetworkVariableWritePermission.Server), name);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }
    }
}
