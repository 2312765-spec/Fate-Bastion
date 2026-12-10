using NUnit.Framework;
using UnityEngine;
using FateBastion.Player;

namespace FateBastion.Tests.EditMode.S3
{
    /// <summary>Ultimate camera close-up timing: ease in, hold, ease out, restart.</summary>
    public class CameraCloseUpTests
    {
        private const float BlendIn = 0.4f;
        private const float Hold = 1f;
        private const float BlendOut = 0.6f;
        private const float Tolerance = 1e-3f;

        private CameraCloseUp _closeUp;

        [SetUp]
        public void SetUp() => _closeUp = new CameraCloseUp(BlendIn, Hold, BlendOut);

        [Test]
        public void Weight_BeforeStart_IsZero()
        {
            _closeUp.Tick(1f);

            Assert.IsFalse(_closeUp.IsActive);
            Assert.AreEqual(0f, _closeUp.Weight, Tolerance);
        }

        [Test]
        public void Tick_AfterBlendIn_FullWeightOnTarget()
        {
            var target = new Vector3(3f, 2.2f, -1f);
            _closeUp.Start(target);

            _closeUp.Tick(BlendIn * 0.5f);
            Assert.That(_closeUp.Weight, Is.GreaterThan(0f).And.LessThan(1f));

            _closeUp.Tick(BlendIn * 0.5f + 0.1f);
            Assert.AreEqual(1f, _closeUp.Weight, Tolerance);
            Assert.AreEqual(target, _closeUp.Target);
        }

        [Test]
        public void Tick_PastTotal_EndsAtZero()
        {
            _closeUp.Start(Vector3.zero);

            _closeUp.Tick(BlendIn + Hold + BlendOut * 0.5f);
            Assert.That(_closeUp.Weight, Is.GreaterThan(0f).And.LessThan(1f), "Easing back out.");

            _closeUp.Tick(BlendOut);
            Assert.IsFalse(_closeUp.IsActive);
            Assert.AreEqual(0f, _closeUp.Weight, Tolerance);
        }

        [Test]
        public void Tick_ZeroDelta_HoldsWeight()
        {
            // Paused game (deltaTime 0): the shot stays where it is.
            _closeUp.Start(Vector3.zero);
            _closeUp.Tick(BlendIn);
            float weight = _closeUp.Weight;

            _closeUp.Tick(0f);

            Assert.AreEqual(weight, _closeUp.Weight, Tolerance);
            Assert.IsTrue(_closeUp.IsActive);
        }

        [Test]
        public void Start_WhileHolding_KeepsFullWeightAndRestartsHold()
        {
            _closeUp.Start(Vector3.zero);
            _closeUp.Tick(BlendIn + Hold * 0.9f);

            _closeUp.Start(Vector3.one);
            _closeUp.Tick(0.01f);
            Assert.AreEqual(1f, _closeUp.Weight, Tolerance, "No jump back to the follow camera.");

            _closeUp.Tick(Hold * 0.5f);
            Assert.AreEqual(1f, _closeUp.Weight, Tolerance, "The second Ultimate gets its own hold.");
            Assert.AreEqual(Vector3.one, _closeUp.Target);
        }

        [Test]
        public void Stop_WhileActive_ResetsToZero()
        {
            _closeUp.Start(Vector3.zero);
            _closeUp.Tick(BlendIn);

            _closeUp.Stop();

            Assert.IsFalse(_closeUp.IsActive);
            Assert.AreEqual(0f, _closeUp.Weight, Tolerance);
        }
    }
}
