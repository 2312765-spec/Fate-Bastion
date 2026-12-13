using System.Collections.Generic;
using FateBastion.Heroes;
using UnityEngine;

namespace FateBastion.Player
{
    /// <summary>
    /// Shows the Command Aura (C-09): the 6 m ring under the Summoner is dim while no hero stands inside and bright
    /// while one does, and every hero inside shows its <see cref="HeroAuraGlow"/>. Display only: it repeats
    /// CommandAura's range check with the same settings and never touches buffs, so it can lag the buff by one scan.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CommandAuraView : MonoBehaviour
    {
        private const int MaxHeroCount = 15; // Army cap (GDD), same bound as CommandAura.
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private CommandAuraSettings _settings;

        [Tooltip("CommandAura on the Summoner; while it is disabled the ring stays dim and no hero glows.")]
        [SerializeField] private CommandAura _aura;

        [Tooltip("FX_CommandAura under the Summoner.")]
        [SerializeField] private GameObject _ring;

        [Tooltip("Ring colour multiplier while no hero is inside.")]
        [SerializeField, ColorUsage(true, true)] private Color _idleTint = new Color(1f, 1f, 1f, 0.6f);

        [Tooltip("Ring colour multiplier while at least one hero is inside.")]
        [SerializeField, ColorUsage(true, true)] private Color _activeTint = new Color(2f, 1.8f, 1.2f, 1f);

        private readonly HeroAuraGlow[] _linked = new HeroAuraGlow[MaxHeroCount];
        private readonly HeroAuraGlow[] _next = new HeroAuraGlow[MaxHeroCount];
        // One lookup per pooled hero instance, the first time it enters the aura.
        private readonly Dictionary<HeroController, HeroAuraGlow> _glows = new Dictionary<HeroController, HeroAuraGlow>(32);
        private Renderer[] _ringRenderers;
        private MaterialPropertyBlock _block;
        private int _linkedCount;
        private float _scanTimer;
        private bool _ringActive;
        private bool _ringApplied;

        /// <summary>Heroes glowing after the last scan.</summary>
        public int LinkedCount => _linkedCount;

        /// <summary>True while the ring shows its bright tint.</summary>
        public bool RingActive => _ringActive;

        private void Awake()
        {
            if (_settings == null) Debug.LogError($"{name}: {nameof(CommandAuraView)} needs CommandAuraSettings.", this);
            if (_ring == null) Debug.LogError($"{name}: {nameof(CommandAuraView)} needs the FX_CommandAura ring.", this);
            _block = new MaterialPropertyBlock();
            _ringRenderers = _ring != null ? _ring.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
        }

        private void OnEnable()
        {
            _scanTimer = 0f;
            _ringApplied = false;
            SetRing(false);
        }

        private void OnDisable()
        {
            for (int i = 0; i < _linkedCount; i++)
            {
                if (_linked[i] != null) _linked[i].SetLinked(false);
                _linked[i] = null;
            }
            _linkedCount = 0;
        }

        /// <summary>Sets the references from code (tests and the Editor tool).</summary>
        public void Configure(CommandAuraSettings settings, CommandAura aura, GameObject ring)
        {
            _settings = settings;
            _aura = aura;
            _ring = ring;
            _ringRenderers = ring != null ? ring.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
        }

        // Scaled time like CommandAura: pause freezes it, ×2 scans twice as often.
        private void Update()
        {
            if (_settings == null) return;
            _scanTimer -= Time.deltaTime;
            if (_scanTimer > 0f) return;

            _scanTimer = _settings.CheckInterval;
            Scan();
        }

        /// <summary>Recomputes which heroes are inside; public for tests.</summary>
        public void Scan()
        {
            int nextCount = 0;
            bool anyInside = false;
            if (_settings != null && (_aura == null || _aura.isActiveAndEnabled))
            {
                Vector3 center = transform.position;
                float radius = _settings.Radius;
                for (int i = 0; i < HeroController.ActiveHeroCount; i++)
                {
                    HeroController hero = HeroController.GetActiveHero(i);
                    if (hero == null || hero.Data == null || !AuraRangeMath.IsInside(center, hero.transform.position, radius))
                        continue;

                    anyInside = true; // A hero without the glow still lights the ring.
                    HeroAuraGlow glow = GetGlow(hero);
                    if (glow != null && nextCount < MaxHeroCount) _next[nextCount++] = glow;
                }
            }

            for (int i = 0; i < _linkedCount; i++)
            {
                if (_linked[i] != null && !Contains(_next, nextCount, _linked[i])) _linked[i].SetLinked(false);
                _linked[i] = null;
            }

            for (int i = 0; i < nextCount; i++)
            {
                _next[i].SetLinked(true);
                _linked[i] = _next[i];
                _next[i] = null;
            }

            _linkedCount = nextCount;
            SetRing(anyInside);
        }

        private HeroAuraGlow GetGlow(HeroController hero)
        {
            if (_glows.TryGetValue(hero, out HeroAuraGlow glow)) return glow;
            glow = hero.GetComponentInChildren<HeroAuraGlow>(true);
            _glows.Add(hero, glow);
            return glow;
        }

        private static bool Contains(HeroAuraGlow[] items, int count, HeroAuraGlow item)
        {
            for (int i = 0; i < count; i++)
                if (ReferenceEquals(items[i], item)) return true;
            return false;
        }

        private void SetRing(bool active)
        {
            if (_ringApplied && _ringActive == active) return;
            _ringActive = active;
            _ringApplied = true;
            if (_block == null) _block = new MaterialPropertyBlock();
            _block.SetColor(BaseColorId, active ? _activeTint : _idleTint);
            for (int i = 0; i < _ringRenderers.Length; i++)
                if (_ringRenderers[i] != null) _ringRenderers[i].SetPropertyBlock(_block);
        }
    }
}
