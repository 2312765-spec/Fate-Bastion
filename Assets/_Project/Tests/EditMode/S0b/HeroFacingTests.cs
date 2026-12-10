using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using FateBastion.Editor.Heroes;
using FateBastion.Enemies;
using FateBastion.Heroes;

namespace FateBastion.Tests.EditMode.S0b
{
    /// <summary>Hero models face their target / the enemy path instead of always +Z.</summary>
    public class HeroFacingTests
    {
        private const float Tolerance = 1e-3f;

        /// <summary>Straight path along +X at z = <see cref="Z"/>, from x = 0 to x = Length.</summary>
        private sealed class StraightPath : IEnemyPath
        {
            public const float Z = 10f;
            public float Length => 100f;

            public void Evaluate(float distance, out Vector3 position, out Vector3 forward)
            {
                position = new Vector3(Mathf.Clamp(distance, 0f, Length), 0f, Z);
                forward = Vector3.right;
            }
        }

        [TestCase(0f, 5f, 0f)]
        [TestCase(5f, 0f, 90f)]
        [TestCase(0f, -5f, 180f)]
        [TestCase(-5f, 0f, -90f)]
        public void TryYawTowards_Direction_ReturnsWorldYaw(float dx, float dz, float expectedYaw)
        {
            var from = new Vector3(2f, 0f, 3f);

            Assert.IsTrue(HeroFacingMath.TryYawTowards(from, from + new Vector3(dx, 1.7f, dz), out float yaw));

            Assert.AreEqual(0f, Mathf.DeltaAngle(expectedYaw, yaw), Tolerance);
        }

        [Test]
        public void TryYawTowards_SameSpotOnXZ_ReturnsFalse()
        {
            // A flying enemy straight above: no horizontal direction, keep the current facing.
            Assert.IsFalse(HeroFacingMath.TryYawTowards(Vector3.zero, new Vector3(0f, 2f, 0f), out _));
        }

        [Test]
        public void StepYaw_LimitedDelta_TurnsTheShortWayRound()
        {
            float next = HeroFacingMath.StepYaw(170f, -170f, 5f);

            Assert.AreEqual(175f, next, Tolerance, "170 -> -170 is 20 degrees through 180, not 340 back.");
        }

        [Test]
        public void StepYaw_EnoughDelta_ReachesTarget()
        {
            Assert.AreEqual(0f, Mathf.DeltaAngle(90f, HeroFacingMath.StepYaw(0f, 90f, 500f)), Tolerance);
        }

        [Test]
        public void TryNearestPointOnPath_HeroBesideThePath_FindsTheClosestSample()
        {
            var hero = new Vector3(41f, 0f, 2f);

            Assert.IsTrue(HeroFacingMath.TryNearestPointOnPath(new StraightPath(), hero, 2f, out Vector3 nearest));

            Assert.AreEqual(StraightPath.Z, nearest.z, Tolerance);
            Assert.AreEqual(41f, nearest.x, 1f + Tolerance, "Within one sampling step.");
        }

        [Test]
        public void TryNearestPointOnPath_HeroOnTheOtherSide_FacesTheOtherWay()
        {
            // The bug: heroes on both sides of the path looked the same way.
            var path = new StraightPath();
            var below = new Vector3(30f, 0f, 4f);
            var above = new Vector3(30f, 0f, 16f);

            HeroFacingMath.TryNearestPointOnPath(path, below, 2f, out Vector3 a);
            HeroFacingMath.TryNearestPointOnPath(path, above, 2f, out Vector3 b);
            HeroFacingMath.TryYawTowards(below, a, out float yawBelow);
            HeroFacingMath.TryYawTowards(above, b, out float yawAbove);

            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, yawBelow), Tolerance);
            Assert.AreEqual(0f, Mathf.DeltaAngle(180f, yawAbove), Tolerance);
        }

        [Test]
        public void TryNearestPointOnPath_NoPath_ReturnsFalse()
        {
            Assert.IsFalse(HeroFacingMath.TryNearestPointOnPath(null, Vector3.zero, 2f, out _));
        }

        [Test]
        public void HeroVariants_EveryHeroVisual_HasHeroFacing()
        {
            int checkedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { HeroVariantBuilder.PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                HeroVisual visual = prefab.GetComponentInChildren<HeroVisual>(true);
                if (visual == null) continue;

                Assert.IsNotNull(visual.GetComponent<HeroFacing>(), $"{path}: run Tools > Heroes > Add Hero Facing.");
                checkedCount++;
            }

            Assert.Greater(checkedCount, 0);
        }
    }
}
