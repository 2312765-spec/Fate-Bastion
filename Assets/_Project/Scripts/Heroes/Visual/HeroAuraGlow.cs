using UnityEngine;

namespace FateBastion.Heroes
{
    /// <summary>
    /// Gold motes at a hero's feet while it stands inside the Summoner's Command Aura (C-09), so the player sees which
    /// heroes get the +25% attack speed. Driven by CommandAuraView; sits under <see cref="HeroVisual.AuraAnchor"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class HeroAuraGlow : MonoBehaviour
    {
        [Tooltip("Child FX_AuraLinked instance; plays while the hero is inside the aura.")]
        [SerializeField] private ParticleSystem _effect;

        public bool IsLinked { get; private set; }

        private void Awake()
        {
            if (_effect == null)
            {
                Debug.LogError($"{nameof(HeroAuraGlow)} on '{name}': assign the effect (Tools > FX > 10. Add Aura Readability).", this);
                return;
            }

            _effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // Pooled hero: comes back from the pool without the glow of its last match.
        private void OnDisable()
        {
            IsLinked = false;
            if (_effect != null) _effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        /// <summary>Sets the asset from code (tests and the Editor tool).</summary>
        public void Configure(ParticleSystem effect) => _effect = effect;

        /// <summary>Starts or fades out the glow; does nothing when the state is unchanged.</summary>
        public void SetLinked(bool linked)
        {
            if (IsLinked == linked) return;
            IsLinked = linked;
            if (_effect == null) return;
            // Stop emitting only, so the motes already in the air fade out instead of vanishing.
            if (linked) _effect.Play(true);
            else _effect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
