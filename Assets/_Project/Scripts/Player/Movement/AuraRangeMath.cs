using UnityEngine;

namespace FateBastion.Player
{
    /// <summary>Command Aura reach on the ground plane (XZ), same rule as CommandAura: height is ignored.</summary>
    public static class AuraRangeMath
    {
        public static bool IsInside(Vector3 center, Vector3 point, float radius)
        {
            float dx = point.x - center.x;
            float dz = point.z - center.z;
            return dx * dx + dz * dz <= radius * radius;
        }
    }
}
