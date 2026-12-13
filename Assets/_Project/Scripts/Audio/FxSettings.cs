using UnityEngine;

namespace FateBastion.Audio
{
    /// <summary>
    /// Pooled one-shot effects (C-09). One asset at Data/Settings/FxSettings, owned by C. Values are presentation and
    /// performance limits, tuned by feel and the Profiler (C-15), not balance numbers.
    /// </summary>
    [CreateAssetMenu(menuName = "Fate Bastion/Audio/Fx Settings", fileName = "FxSettings")]
    public class FxSettings : ScriptableObject
    {
        public FxEntry hitFire = new FxEntry(12, 0.03f);
        public FxEntry hitIce = new FxEntry(12, 0.03f);
        public FxEntry hitLightning = new FxEntry(12, 0.03f);
        public FxEntry enemyDeath = new FxEntry(12, 0f);
        public FxEntry bossDeath = new FxEntry(2, 0f);
        public FxEntry meteorExplosion = new FxEntry(2, 0f);

        [Header("Lightning chain arcs (LightningArcFx)")]
        [Tooltip("Additive line material (M_FX_Beam_Add, made by Tools > FX > 10. Add Aura Readability).")]
        public Material arcMaterial;

        [Tooltip("Bolts that can show at once; the oldest is reused past this.")]
        [Min(1)] public int arcMaxConcurrent = 12;

        // ASSUMPTION: slightly above CombatSettings.chainRadius (3 m); Audio cannot reference Combat to read it.
        [Tooltip("Two Lightning hits in one frame closer than this (XZ, metres) are drawn as a bounce.")]
        [Min(0.1f)] public float arcMaxLinkDistance = 3.5f;

        [Tooltip("Seconds a bolt stays (scaled time).")]
        [Min(0.01f)] public float arcLifetime = 0.18f;

        [Min(0.005f)] public float arcWidth = 0.12f;

        [Tooltip("Sideways zigzag in metres at the middle of the bolt.")]
        [Min(0f)] public float arcJitter = 0.25f;

        [Min(2)] public int arcSegments = 6;

        [Tooltip("Height above the enemy root, about chest height like the hit sparks.")]
        public float arcHeight = 0.8f;

        [ColorUsage(true, true)] public Color arcColor = new Color(1.6f, 1.5f, 0.7f, 1f);

        public FxEntry Get(FxKind kind)
        {
            switch (kind)
            {
                case FxKind.HitFire: return hitFire;
                case FxKind.HitIce: return hitIce;
                case FxKind.HitLightning: return hitLightning;
                case FxKind.EnemyDeath: return enemyDeath;
                case FxKind.BossDeath: return bossDeath;
                case FxKind.MeteorExplosion: return meteorExplosion;
                default: return null;
            }
        }
    }
}
