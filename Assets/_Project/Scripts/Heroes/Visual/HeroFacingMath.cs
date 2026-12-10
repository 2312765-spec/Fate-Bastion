using FateBastion.Enemies;
using UnityEngine;

namespace FateBastion.Heroes
{
    /// <summary>Pure yaw maths for HeroFacing: angle towards a point on XZ and the nearest point on an enemy path.</summary>
    public static class HeroFacingMath
    {
        private const float MinPlanarDistanceSqr = 1e-6f;

        /// <summary>World yaw (degrees, 0 = +Z) from <paramref name="from"/> towards <paramref name="to"/> on XZ.
        /// False when both are on the same spot (no direction).</summary>
        public static bool TryYawTowards(Vector3 from, Vector3 to, out float yaw)
        {
            float dx = to.x - from.x;
            float dz = to.z - from.z;
            if (dx * dx + dz * dz < MinPlanarDistanceSqr)
            {
                yaw = 0f;
                return false;
            }

            yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
            return true;
        }

        /// <summary>Turns <paramref name="current"/> towards <paramref name="target"/> by at most maxDelta degrees,
        /// the short way round.</summary>
        public static float StepYaw(float current, float target, float maxDelta) =>
            Mathf.MoveTowardsAngle(current, target, Mathf.Max(0f, maxDelta));

        /// <summary>Closest sampled point of <paramref name="path"/> to <paramref name="from"/> on XZ, sampled every
        /// <paramref name="step"/> metres (once per placement, not per frame). False for an empty path.</summary>
        public static bool TryNearestPointOnPath(IEnemyPath path, Vector3 from, float step, out Vector3 nearest)
        {
            nearest = default;
            if (path == null || path.Length <= 0f || step <= 0f) return false;

            float best = float.MaxValue;
            int samples = Mathf.CeilToInt(path.Length / step);
            for (int i = 0; i <= samples; i++)
            {
                path.Evaluate(Mathf.Min(i * step, path.Length), out Vector3 point, out _);
                float dx = point.x - from.x;
                float dz = point.z - from.z;
                float distanceSqr = dx * dx + dz * dz;
                if (distanceSqr >= best) continue;
                best = distanceSqr;
                nearest = point;
            }

            return true;
        }
    }
}
