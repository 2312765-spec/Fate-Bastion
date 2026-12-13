using NUnit.Framework;
using UnityEngine;
using FateBastion.UI.World;

namespace FateBastion.Tests.EditMode.UI.World
{
    /// <summary>Enemy body tint by status (C-09) and how the hit flash returns to it.</summary>
    public class StatusTintTests
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Burn = new Color(0.9f, 0.3f, 0.05f, 1f);
        private static readonly Color Slow = new Color(0.1f, 0.45f, 0.9f, 1f);

        private GameObject _enemy;
        private HitFlash _flash;
        private MeshRenderer _renderer;

        [SetUp]
        public void SetUp()
        {
            _enemy = new GameObject("TintEnemy");
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(_enemy.transform);
            _renderer = body.GetComponent<MeshRenderer>();
            _flash = _enemy.AddComponent<HitFlash>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_enemy);

        [Test]
        public void Get_NoStatus_Black() => Assert.AreEqual(Color.black, StatusTintMath.Get(false, false, Burn, Slow));

        [Test]
        public void Get_BurnOnly_BurnColor() => Assert.AreEqual(Burn, StatusTintMath.Get(true, false, Burn, Slow));

        [Test]
        public void Get_SlowOnly_SlowColor() => Assert.AreEqual(Slow, StatusTintMath.Get(false, true, Burn, Slow));

        [Test]
        public void Get_BurnAndSlow_HalfwayBlend() =>
            Assert.AreEqual(Color.Lerp(Burn, Slow, 0.5f), StatusTintMath.Get(true, true, Burn, Slow));

        [Test]
        public void SetBaseColor_NotFlashing_ShowsTintAtOnce()
        {
            _flash.SetBaseColor(Burn);

            Assert.IsTrue(_renderer.HasPropertyBlock());
            AssertColor(Burn, Emission());
        }

        [Test]
        public void Flash_Ends_FadesBackToTint()
        {
            _flash.SetBaseColor(Slow);
            _flash.Flash(Color.white, 0.1f);
            AssertColor(Color.white, Emission());

            Assert.IsFalse(_flash.Tick(0.2f));

            AssertColor(Slow, Emission());
        }

        [Test]
        public void Flash_EndsWithoutTint_RemovesBlockForSrpBatcher()
        {
            _flash.Flash(Color.white, 0.1f);

            _flash.Tick(0.2f);

            Assert.IsFalse(_renderer.HasPropertyBlock());
        }

        [Test]
        public void SetBaseColor_Black_RemovesBlock()
        {
            _flash.SetBaseColor(Burn);

            _flash.SetBaseColor(Color.black);

            Assert.IsFalse(_renderer.HasPropertyBlock());
        }

        [Test]
        public void Clear_TintedEnemy_DropsTintAndBlock()
        {
            _flash.SetBaseColor(Burn);

            _flash.Clear();

            Assert.AreEqual(Color.black, _flash.BaseColor);
            Assert.IsFalse(_renderer.HasPropertyBlock());
        }

        // The block stores colours in float with a little rounding, so compare per channel.
        private static void AssertColor(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-3f, "r");
            Assert.AreEqual(expected.g, actual.g, 1e-3f, "g");
            Assert.AreEqual(expected.b, actual.b, 1e-3f, "b");
        }

        private Color Emission()
        {
            var block = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(block);
            return block.GetColor(EmissionColorId);
        }
    }
}
