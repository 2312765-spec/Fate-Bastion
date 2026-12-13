using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using FateBastion.Core;
using FateBastion.Heroes;
using FateBastion.Player;

namespace FateBastion.Tests.PlayMode.S7
{
    /// <summary>The aura ring lights up and the hero glows only while the hero stands inside (C-09).</summary>
    public class CommandAuraViewPlayModeTests
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private HeroStatsSettings _heroStatsSettings;
        private HeroRageSettings _heroRageSettings;
        private CommandAuraSettings _auraSettings;
        private HeroData _heroData;
        private GameObject _heroObject;
        private HeroController _hero;
        private HeroAuraGlow _glow;
        private GameObject _summoner;
        private CommandAura _aura;
        private CommandAuraView _view;
        private ParticleSystemRenderer _ringRenderer;

        [SetUp]
        public void SetUp()
        {
            _heroStatsSettings = ScriptableObject.CreateInstance<HeroStatsSettings>();
            SetField(_heroStatsSettings, "_commonDamageMultiplier", 1f);
            _heroRageSettings = ScriptableObject.CreateInstance<HeroRageSettings>();
            _auraSettings = ScriptableObject.CreateInstance<CommandAuraSettings>();
            SetField(_auraSettings, "_radius", 6f);
            SetField(_auraSettings, "_attackSpeedBonus", 0.25f);
            SetField(_auraSettings, "_checkInterval", 0.2f);

            _heroData = ScriptableObject.CreateInstance<HeroData>();
            _heroData.id = "aura_view_hero";
            _heroData.damage = 10f;
            _heroData.attacksPerSecond = 1f;
            _heroData.range = 5f;
            _heroData.rarity = Rarity.Common;

            _heroObject = new GameObject("AuraViewHero");
            _heroObject.SetActive(false);
            HeroStats stats = _heroObject.AddComponent<HeroStats>();
            SetField(stats, "_settings", _heroStatsSettings);
            _hero = _heroObject.AddComponent<HeroController>();
            SetField(_hero, "_rageSettings", _heroRageSettings);
            var link = new GameObject("AuraLink");
            link.transform.SetParent(_heroObject.transform, false);
            var effect = new GameObject("FX_AuraLinked").AddComponent<ParticleSystem>();
            effect.transform.SetParent(link.transform, false);
            _glow = link.AddComponent<HeroAuraGlow>();
            _glow.Configure(effect);
            LogAssert.Expect(LogType.Error,
                "AuraViewHero: no HeroVisual found under this hero; using the hero root as the visual anchor.");
            _heroObject.SetActive(true);
            _hero.Init(_heroData);

            _summoner = new GameObject("Summoner");
            _summoner.SetActive(false);
            _aura = _summoner.AddComponent<CommandAura>();
            SetField(_aura, "_settings", _auraSettings);
            var ring = new GameObject("FX_CommandAura");
            ring.transform.SetParent(_summoner.transform, false);
            ring.AddComponent<ParticleSystem>();
            _ringRenderer = ring.GetComponent<ParticleSystemRenderer>();
            _view = _summoner.AddComponent<CommandAuraView>();
            _view.Configure(_auraSettings, _aura, ring);
            _summoner.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_summoner);
            Object.Destroy(_heroObject);
            Object.Destroy(_heroData);
            Object.Destroy(_auraSettings);
            Object.Destroy(_heroRageSettings);
            Object.Destroy(_heroStatsSettings);
        }

        [UnityTest]
        public IEnumerator Scan_HeroEntersAndLeaves_GlowAndRingFollow()
        {
            yield return null;
            _view.Scan();
            Assert.IsTrue(_glow.IsLinked, "Tướng đứng cạnh Triệu Hồi Sư phải sáng.");
            Assert.IsTrue(_view.RingActive);
            Assert.AreEqual(1, _view.LinkedCount);
            float brightAlpha = RingTint().a;

            _heroObject.transform.position = Vector3.right * 7f;
            _view.Scan();
            Assert.IsFalse(_glow.IsLinked);
            Assert.IsFalse(_view.RingActive);
            Assert.Less(RingTint().a, brightAlpha, "Vòng phải mờ đi khi không còn tướng trong tầm.");
        }

        [UnityTest]
        public IEnumerator Update_ScansOnItsOwn_GlowWithinOneInterval()
        {
            _heroObject.transform.position = Vector3.right * 7f;
            yield return new WaitForSeconds(0.25f);
            Assert.IsFalse(_glow.IsLinked);

            _heroObject.transform.position = Vector3.right * 2f;
            yield return new WaitForSeconds(0.25f);
            Assert.IsTrue(_glow.IsLinked);
        }

        [UnityTest]
        public IEnumerator Scan_AuraDisabled_NoGlow()
        {
            yield return null;
            _aura.enabled = false;

            _view.Scan();

            Assert.IsFalse(_glow.IsLinked);
            Assert.IsFalse(_view.RingActive);
        }

        [UnityTest]
        public IEnumerator Despawn_GlowingHero_GlowCleared()
        {
            yield return null;
            _view.Scan();
            Assert.IsTrue(_glow.IsLinked);

            _heroObject.SetActive(false);

            Assert.IsFalse(_glow.IsLinked, "Tướng trả về pool không được mang glow theo.");
            _view.Scan();
            Assert.AreEqual(0, _view.LinkedCount);
        }

        private Color RingTint()
        {
            var block = new MaterialPropertyBlock();
            _ringRenderer.GetPropertyBlock(block);
            return block.GetColor(BaseColorId);
        }

        private static void SetField<T>(object instance, string name, T value)
        {
            FieldInfo field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing serialized field {name}.");
            field.SetValue(instance, value);
        }
    }
}
