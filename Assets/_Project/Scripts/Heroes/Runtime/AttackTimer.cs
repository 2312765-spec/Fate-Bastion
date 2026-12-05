using System;

namespace FateBastion.Heroes
{
    /// <summary>Tracks one hero's scaled-time basic-attack cadence without depending on Unity objects.</summary>
    public sealed class AttackTimer
    {
        private float _elapsed;
        private bool _hasInterval;

        /// <summary>
        /// Returns true when one attack is due. The first target after <see cref="Reset"/> is attacked at once; losing
        /// and finding a target later never attacks sooner than one interval after the previous attack.
        /// </summary>
        public bool Tick(float deltaTime, float attacksPerSecond, bool canAttack)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));

            if (float.IsNaN(attacksPerSecond) || float.IsInfinity(attacksPerSecond) || attacksPerSecond <= 0f)
            {
                Reset();
                return false;
            }

            float interval = 1f / attacksPerSecond;
            if (!_hasInterval)
            {
                // First target after a reset (placed, taken from the pool): attack at once.
                _elapsed = interval;
                _hasInterval = true;
            }

            if (!canAttack)
            {
                // Losing the target must not restart the cadence: the "Head of line" target is always the one about to
                // leave the range, so a reset here made heroes attack about twice as often as attacksPerSecond.
                // The wait keeps counting, capped at one interval, so the next target is hit as soon as it is due.
                _elapsed = Math.Min(_elapsed + deltaTime, interval);
                return false;
            }

            _elapsed += deltaTime;
            if (_elapsed < interval) return false;

            _elapsed -= interval;
            return true;
        }

        public void Reset()
        {
            _elapsed = 0f;
            _hasInterval = false;
        }
    }
}
