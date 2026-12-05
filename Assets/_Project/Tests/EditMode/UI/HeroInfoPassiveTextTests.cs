using NUnit.Framework;
using UnityEngine;
using FateBastion.Core;
using FateBastion.Heroes;
using FateBastion.Skills;
using FateBastion.UI;

namespace FateBastion.Tests.EditMode.UI
{
    /// <summary>Passive / Ultimate line of the hero info panel (S10).</summary>
    public class HeroInfoPassiveTextTests
    {
        private HeroData _hero;
        private SkillData _passive;
        private SkillData _ultimate;

        [SetUp]
        public void SetUp()
        {
            _hero = ScriptableObject.CreateInstance<HeroData>();
            _passive = ScriptableObject.CreateInstance<SkillData>();
            _ultimate = ScriptableObject.CreateInstance<SkillData>();
            _hero.passiveSkill = _passive;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_hero);
            Object.DestroyImmediate(_passive);
            Object.DestroyImmediate(_ultimate);
        }

        [Test]
        public void PassiveText_Description_ShowsNoiTaiLine()
        {
            _passive.description = "  Cầu lửa nổ vùng ";
            Assert.AreEqual("<b>Nội tại:</b> Cầu lửa nổ vùng", HeroInfoPanelView.PassiveText(_hero));
        }

        [Test]
        public void PassiveText_NoDescription_IsEmpty()
        {
            Assert.AreEqual(string.Empty, HeroInfoPanelView.PassiveText(_hero));
            Assert.AreEqual(string.Empty, HeroInfoPanelView.PassiveText(null));
        }

        [Test]
        public void PassiveText_Legendary_AddsUltimateLine()
        {
            _hero.rarity = Rarity.Legendary;
            _hero.ultimateSkill = _ultimate;
            _passive.description = "Thở lửa hình nón";
            _ultimate.displayName = "Rồng Thiêng Giáng Thế";
            _ultimate.description = "Phun lửa 5 giây.";

            Assert.AreEqual("<b>Nội tại:</b> Thở lửa hình nón\n<b>Ultimate · Rồng Thiêng Giáng Thế:</b> Phun lửa 5 giây.",
                HeroInfoPanelView.PassiveText(_hero));
        }

        [Test]
        public void PassiveText_NotLegendary_IgnoresUltimate()
        {
            _hero.rarity = Rarity.Epic;
            _hero.ultimateSkill = _ultimate;
            _passive.description = "Buff";
            _ultimate.description = "x";

            Assert.AreEqual("<b>Nội tại:</b> Buff", HeroInfoPanelView.PassiveText(_hero));
        }
    }
}
