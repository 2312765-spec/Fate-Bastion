using FateBastion.Core;
using UnityEngine;

namespace FateBastion.Audio
{
    /// <summary>
    /// Finds lightning bounces in the damage events (C-09). A chain hits its targets one after another in the same
    /// frame, each within the chain radius of the last (S1, ChainLightning), so two Lightning hits in one frame that
    /// close together are drawn as one arc. Plain C# so the rule is unit-tested.
    /// </summary>
    // ASSUMPTION: DamageDealtInfo has no "bounce" flag (Core is locked), so the chain is inferred. Two Lightning heroes
    // hitting enemies within the radius in the same frame get a stray arc; it is only a visual.
    public sealed class ChainArcDetector
    {
        private readonly float _maxLinkSqr;
        private int _lastFrame = -1;
        private Vector3 _lastPoint;

        public ChainArcDetector(float maxLinkDistance)
        {
            _maxLinkSqr = maxLinkDistance * maxLinkDistance;
        }

        /// <summary>
        /// Feeds one damage event; true with <paramref name="from"/> when it continues a chain that started earlier in
        /// the same frame. True damage (meteor) and other elements never link.
        /// </summary>
        public bool Feed(int frame, DamageType type, Element element, Vector3 point, out Vector3 from)
        {
            from = default;
            if (element != Element.Lightning || type == DamageType.True) return false;

            bool linked = false;
            if (frame == _lastFrame)
            {
                float dx = point.x - _lastPoint.x;
                float dz = point.z - _lastPoint.z;
                float sqr = dx * dx + dz * dz;
                // Zero distance: the same enemy hit twice (two heroes), not a bounce.
                if (sqr > 0.0001f && sqr <= _maxLinkSqr)
                {
                    from = _lastPoint;
                    linked = true;
                }
            }

            _lastFrame = frame;
            _lastPoint = point;
            return linked;
        }
    }
}
