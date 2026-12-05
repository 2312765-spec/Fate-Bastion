using NUnit.Framework;
using UnityEngine;
using FateBastion.Core;
using FateBastion.Heroes;

namespace FateBastion.Tests.EditMode.S4
{
    /// <summary>Thương nhân: end-of-wave gold by level and its own field limit (HeroData.goldPerWave / maxPlaced).</summary>
    public class MerchantEconomyTests
    {
        private PlacementRules _rules;
        private HeroData _merchant;

        [SetUp]
        public void SetUp()
        {
            _rules = PlacementTestData.Rules();
            _merchant = ScriptableObject.CreateInstance<HeroData>();
            _merchant.rarity = Rarity.Rare;
            _merchant.goldPerWave = new[] { 40, 70, 110 };
            _merchant.maxPlaced = 3;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_rules);
            Object.DestroyImmediate(_merchant);
        }

        [TestCase(1, 40)]
        [TestCase(2, 70)]
        [TestCase(3, 110)]
        public void WaveGold_Merchant_PaysByLevel(int level, int expected)
        {
            Assert.AreEqual(expected, HeroEconomy.WaveGold(_merchant, level));
        }

        [Test]
        public void WaveGold_LevelPastLastValue_UsesLastValue()
        {
            _merchant.goldPerWave = new[] { 40 };
            Assert.AreEqual(40, HeroEconomy.WaveGold(_merchant, 3));
        }

        [Test]
        public void WaveGold_NoValuesOrBadInput_IsZero()
        {
            var archer = ScriptableObject.CreateInstance<HeroData>();
            Assert.AreEqual(0, HeroEconomy.WaveGold(archer, 2), "heroes without goldPerWave pay nothing");
            Assert.AreEqual(0, HeroEconomy.WaveGold(_merchant, 0));
            Assert.AreEqual(0, HeroEconomy.WaveGold((HeroData)null, 1));
            Object.DestroyImmediate(archer);
        }

        [Test]
        public void MaxPerHeroOf_MerchantLimit_LowersRareLimitTo3()
        {
            Assert.AreEqual(3, _rules.MaxPerHeroOf(_merchant));
            Assert.AreEqual(_rules.MaxPerHeroOf(Rarity.Rare), _rules.MaxPerHeroOf(Rarity.Rare, 0), "0 = rarity limit");
        }

        [Test]
        public void MaxPerHeroOf_HeroLimitAboveRarityLimit_KeepsRarityLimit()
        {
            Assert.AreEqual(_rules.MaxPerHeroOf(Rarity.Rare), _rules.MaxPerHeroOf(Rarity.Rare, 99));
        }

        [Test]
        public void ValidateEconomy_ThreeMerchantsPlaced_HeroLimitReached()
        {
            const int gold = 10000;
            Assert.AreEqual(PlacementError.None,
                PlacementValidator.ValidateEconomy(_rules, gold, Rarity.Rare, 2, 2, _merchant.maxPlaced));
            Assert.AreEqual(PlacementError.HeroLimitReached,
                PlacementValidator.ValidateEconomy(_rules, gold, Rarity.Rare, 3, 3, _merchant.maxPlaced));
            Assert.IsFalse(PlacementValidator.CanPlaceAnother(_rules, gold, Rarity.Rare, 3, 3, _merchant.maxPlaced));
        }
    }
}
