using UnityEngine;

namespace FateBastion.Player
{
    /// <summary>
    /// Timing of the Ultimate close-up (pure logic): the camera eases onto the hero, holds while the fireball is
    /// charged and thrown, then eases back. Weight 0 = normal follow camera, 1 = full close-up.
    /// </summary>
    public class CameraCloseUp
    {
        private readonly float _blendIn;
        private readonly float _hold;
        private readonly float _blendOut;
        private float _elapsed;
        private bool _active;

        public CameraCloseUp(float blendIn, float hold, float blendOut)
        {
            _blendIn = Mathf.Max(0f, blendIn);
            _hold = Mathf.Max(0f, hold);
            _blendOut = Mathf.Max(0f, blendOut);
        }

        /// <summary>True from Start until the blend-out ends.</summary>
        public bool IsActive => _active;

        /// <summary>World point the camera looks at during the close-up.</summary>
        public Vector3 Target { get; private set; }

        /// <summary>Smoothed blend weight in [0, 1].</summary>
        public float Weight { get; private set; }

        private float Total => _blendIn + _hold + _blendOut;

        /// <summary>Starts (or restarts) a close-up on a point. A restart while active keeps the current weight.</summary>
        public void Start(Vector3 target)
        {
            Target = target;
            // Already zoomed in: skip the part of the blend-in that is already done, so the camera does not jump back.
            _elapsed = _active && _blendIn > 0f ? Mathf.Min(Weight, 1f) * _blendIn : 0f;
            _active = Total > 0f;
            Weight = _active ? Weight : 0f;
        }

        /// <summary>Ends the close-up at once (scene change, hero sold).</summary>
        public void Stop()
        {
            _active = false;
            _elapsed = 0f;
            Weight = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (!_active) return;
            _elapsed += Mathf.Max(0f, deltaTime);

            float linear;
            if (_elapsed < _blendIn) linear = _elapsed / _blendIn;
            else if (_elapsed < _blendIn + _hold) linear = 1f;
            else if (_elapsed < Total) linear = 1f - (_elapsed - _blendIn - _hold) / _blendOut;
            else
            {
                Stop();
                return;
            }

            Weight = Mathf.SmoothStep(0f, 1f, linear);
        }
    }
}
