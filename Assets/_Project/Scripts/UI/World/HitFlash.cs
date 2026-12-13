using UnityEngine;

namespace FateBastion.UI.World
{
    /// <summary>
    /// Makes one enemy model glow white for a moment when it takes damage (S11), through a MaterialPropertyBlock on
    /// _EmissionColor (enemy materials need Emission enabled, black). Sits on the model root of C's enemy variants.
    /// Has no Update: HitFlashTracker ticks the flashing ones. A status tint (burn, slow) is the base colour the flash
    /// fades back to; with no tint and no flash the block is removed so the renderers go back to the SRP Batcher.
    /// </summary>
    [DisallowMultipleComponent]
    public class HitFlash : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;
        private Color _color;
        private Color _baseColor = Color.black;
        private float _duration;
        private float _remaining;

        public bool IsFlashing => _remaining > 0f;

        /// <summary>Status tint shown while not flashing; black means none.</summary>
        public Color BaseColor => _baseColor;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_renderers != null) return;
            // Load time (pooled enemies are created at prewarm), so the array is allocated once per enemy.
            _renderers = GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
            if (_renderers.Length == 0) Debug.LogWarning($"{name}: HitFlash không tìm thấy Renderer nào bên dưới.", this);
        }

        /// <summary>Starts (or restarts) the flash at full brightness.</summary>
        public void Flash(Color color, float duration)
        {
            EnsureInitialized();
            _color = color;
            _duration = duration;
            _remaining = duration;
            Apply(1f);
        }

        /// <summary>Advances the flash; false once it has ended and the block is cleared.</summary>
        public bool Tick(float deltaTime)
        {
            if (_remaining <= 0f) return false;
            _remaining -= deltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                ApplyBase();
                return false;
            }

            Apply(HitFlashMath.Intensity(_remaining, _duration));
            return true;
        }

        /// <summary>
        /// Sets the status tint (burn, slow). Shown at once unless a flash is running; the flash then fades back to it.
        /// </summary>
        public void SetBaseColor(Color color)
        {
            EnsureInitialized();
            if (_baseColor == color) return;
            _baseColor = color;
            if (!IsFlashing) ApplyBase();
        }

        /// <summary>Ends the flash and the tint at once (enemy despawned).</summary>
        public void Clear()
        {
            _remaining = 0f;
            _baseColor = Color.black;
            ClearBlock();
        }

        private void ApplyBase()
        {
            if (IsBlack(_baseColor)) ClearBlock();
            else SetEmission(_baseColor);
        }

        private void ClearBlock()
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(null);
            }
        }

        private static bool IsBlack(Color color) => color.r <= 0f && color.g <= 0f && color.b <= 0f;

        private void Apply(float intensity) => SetEmission(Color.LerpUnclamped(_baseColor, _color, intensity));

        private void SetEmission(Color color)
        {
            _block.SetColor(EmissionColorId, color);
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_block);
            }
        }
    }
}
