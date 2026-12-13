using NUnit.Framework;
using UnityEngine;
using FateBastion.Audio;
using FateBastion.Core;

namespace FateBastion.Tests.EditMode.S11
{
    /// <summary>Lightning bounces inferred from damage events (C-09).</summary>
    public class ChainArcDetectorTests
    {
        private ChainArcDetector _detector;

        [SetUp]
        public void SetUp() => _detector = new ChainArcDetector(3.5f);

        [Test]
        public void Feed_FirstHit_NoArc()
        {
            Assert.IsFalse(Lightning(1, Vector3.zero, out _));
        }

        [Test]
        public void Feed_BounceSameFrameInRange_ArcFromPreviousHit()
        {
            Lightning(1, Vector3.zero, out _);

            Assert.IsTrue(Lightning(1, new Vector3(2f, 0f, 1f), out Vector3 from));
            Assert.AreEqual(Vector3.zero, from);
        }

        [Test]
        public void Feed_ChainOfThree_EachArcStartsAtLastHit()
        {
            Lightning(1, Vector3.zero, out _);
            Lightning(1, new Vector3(2f, 0f, 0f), out _);

            Assert.IsTrue(Lightning(1, new Vector3(4f, 0f, 0f), out Vector3 from));
            Assert.AreEqual(new Vector3(2f, 0f, 0f), from);
        }

        [Test]
        public void Feed_NextFrame_NoArc()
        {
            Lightning(1, Vector3.zero, out _);

            Assert.IsFalse(Lightning(2, Vector3.right, out _));
        }

        [Test]
        public void Feed_TooFar_NoArc()
        {
            Lightning(1, Vector3.zero, out _);

            Assert.IsFalse(Lightning(1, new Vector3(3.6f, 0f, 0f), out _));
        }

        [Test]
        public void Feed_HeightIgnored_FlyingEnemyStillLinks()
        {
            Lightning(1, Vector3.zero, out _);

            Assert.IsTrue(Lightning(1, new Vector3(3f, 2f, 0f), out _));
        }

        [Test]
        public void Feed_SameEnemyTwice_NoArc()
        {
            Lightning(1, Vector3.one, out _);

            Assert.IsFalse(Lightning(1, Vector3.one, out _));
        }

        [TestCase(Element.Fire)]
        [TestCase(Element.Ice)]
        public void Feed_OtherElement_NeverLinks(Element element)
        {
            _detector.Feed(1, DamageType.Magic, element, Vector3.zero, out _);

            Assert.IsFalse(_detector.Feed(1, DamageType.Magic, element, Vector3.right, out _));
        }

        [Test]
        public void Feed_TrueDamage_NeverLinks()
        {
            Lightning(1, Vector3.zero, out _);

            Assert.IsFalse(_detector.Feed(1, DamageType.True, Element.Lightning, Vector3.right, out _));
        }

        private bool Lightning(int frame, Vector3 point, out Vector3 from) =>
            _detector.Feed(frame, DamageType.Magic, Element.Lightning, point, out from);
    }
}
