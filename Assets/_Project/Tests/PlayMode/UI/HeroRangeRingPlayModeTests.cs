using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using FateBastion.Core;
using FateBastion.Heroes;
using FateBastion.UI.World;

namespace FateBastion.Tests.PlayMode.UI
{
    /// <summary>Range ring of the selected hero (S10): follows HeroEvents and HeroStats.Range.</summary>
    public class HeroRangeRingPlayModeTests
    {
        private GameObject _hero;
        private HeroStats _stats;
        private HeroStatsSettings _settings;
        private HeroData _data;
        private HeroRangeRing _ring;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _settings = ScriptableObject.CreateInstance<HeroStatsSettings>();
            foreach (string field in new[] { "_commonDamageMultiplier", "_rareDamageMultiplier", "_epicDamageMultiplier", "_legendaryDamageMultiplier" })
                typeof(HeroStatsSettings).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_settings, 1f);
            _data = ScriptableObject.CreateInstance<HeroData>();
            _data.damage = 10f;
            _data.attacksPerSecond = 1f;
            _data.range = 5f;

            _hero = new GameObject("Hero");
            _hero.transform.position = new Vector3(3f, 0f, -2f);
            _hero.SetActive(false);
            _stats = _hero.AddComponent<HeroStats>();
            typeof(HeroStats).GetField("_settings", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_stats, _settings);
            _hero.SetActive(true);
            _stats.Initialize(_data);

            _ring = new HeroRangeRing(null, null);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            _ring.Dispose();
            Object.Destroy(_hero);
            Object.Destroy(_settings);
            Object.Destroy(_data);
        }

        private HeroEventInfo Info(GameObject hero) => new HeroEventInfo(hero, "hero_test", Rarity.Common, 1, Vector3.zero, 0);

        [Test]
        public void Selected_Hero_ShowsRingWithStatsRangeAtHero()
        {
            _ring.HandleSelected(Info(_hero));

            Assert.IsTrue(_ring.IsVisible);
            Assert.AreEqual(5f, _ring.Radius, 0.001f);
            Assert.AreEqual(_hero.transform.position, _ring.Center);
        }

        [Test]
        public void Selected_Null_HidesRing()
        {
            _ring.HandleSelected(Info(_hero));
            _ring.HandleSelected(Info(null));

            Assert.IsFalse(_ring.IsVisible);
        }

        [Test]
        public void Upgraded_SelectedHero_RingGrowsWithLevelRange()
        {
            _ring.HandleSelected(Info(_hero));
            _stats.SetLevelMultipliers(1.4f, 1.1f, 1.1f);
            _ring.HandleUpgraded(Info(_hero));

            Assert.AreEqual(5.5f, _ring.Radius, 0.001f);
        }

        [Test]
        public void Upgraded_OtherHero_KeepsRing()
        {
            var other = new GameObject("Other");
            _ring.HandleSelected(Info(_hero));
            _stats.SetLevelMultipliers(1.4f, 1.1f, 1.1f);
            _ring.HandleUpgraded(Info(other));

            Assert.AreEqual(5f, _ring.Radius, 0.001f);
            Object.Destroy(other);
        }

        [Test]
        public void Sold_SelectedHero_HidesRing()
        {
            _ring.HandleSelected(Info(_hero));
            _ring.HandleSold(Info(_hero));

            Assert.IsFalse(_ring.IsVisible);
            Assert.IsNull(_ring.Hero);
        }

        [Test]
        public void BuildCircle_PointsLieOnRadiusInXZ()
        {
            var points = new Vector3[HeroRangeRing.Segments];
            HeroRangeRing.BuildCircle(new Vector3(1f, 2f, 3f), 4f, 0.1f, points);

            foreach (Vector3 p in points)
            {
                Assert.AreEqual(2.1f, p.y, 0.0001f);
                Assert.AreEqual(4f, new Vector2(p.x - 1f, p.z - 3f).magnitude, 0.0001f);
            }
        }
    }
}
