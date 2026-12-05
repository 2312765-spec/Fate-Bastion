#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FateBastion.Core;
using FateBastion.Enemies;
using FateBastion.Heroes;

namespace FateBastion.UI.World
{
    /// <summary>
    /// C-15 / skill check (Editor and Development builds only): places every HeroData the match has loaded next to the
    /// path, first one at a time (damage of its own element/type, rage, buff on a neighbour), then all together for the
    /// FPS capture, pressing the Ultimate whenever a Legendary is full. Results go to the log as "[Skill]" lines.
    /// Uses only public APIs (HeroPool.Get/Release, HeroController, CombatEvents); never in a Release build.
    /// </summary>
    public sealed class PerfHeroScenario
    {
        // Technical test timings in game seconds (scaled time, so ×2 runs them twice as fast in real time).
        public const float SoloSeconds = 5f;
        // Longer than the longest status (Burn 3 s), so the next hero's window only sees its own hits.
        public const float GapSeconds = 3.5f;
        // How far beside the path centre heroes stand: inside the shortest range (melee 2.5 m).
        public const float SideOffset = 1.8f;
        public const float BuffProbeDistance = 2f;

        private readonly HeroPool _pool;
        private readonly IEnemyPath _path;
        private readonly List<HeroData> _heroes = new List<HeroData>();
        private readonly List<HeroLevel> _placed = new List<HeroLevel>();
        private readonly Action<DamageDealtInfo> _onDamage;

        private Element _element;
        private DamageType _type;
        private int _hits;
        private long _damage;
        private int _allHits;

        public int UltimatesActivated { get; private set; }
        public int UltimateAttempts { get; private set; }
        public int Failures { get; private set; }
        public IReadOnlyList<HeroLevel> Placed => _placed;

        public PerfHeroScenario(HeroPool pool, IEnemyPath path)
        {
            _pool = pool;
            _path = path;
            _onDamage = OnDamage;

            // Every HeroData loaded with the scene (deck, catalogs). Set-up only.
            foreach (HeroData h in Resources.FindObjectsOfTypeAll<HeroData>())
                if (h != null && h.prefab != null && !_heroes.Contains(h)) _heroes.Add(h);
            _heroes.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        }

        public int HeroCount => _heroes.Count;

        /// <summary>One hero at a time: logs hits of its own element and type, rage, buff on a neighbour.</summary>
        public IEnumerator RunSolo()
        {
            Debug.Log($"[Skill] Solo check of {_heroes.Count} heroes ({SoloSeconds} s each, game time).");
            CombatEvents.OnDamageDealt += _onDamage;
            HeroData probeData = FindProbe();
            foreach (HeroData data in _heroes)
            {
                Pose spot = Spot(0.35f, 1);
                HeroLevel hero = _pool.Get(data, spot.position, spot.rotation);
                if (hero == null)
                {
                    Debug.LogError($"[Skill] {data.id}: the pool could not create the hero.");
                    Failures++;
                    continue;
                }

                HeroLevel probe = null;
                bool buffHero = data.passiveSkill != null && data.passiveSkill.kind == SkillKind.Buff;
                if (buffHero && probeData != null && probeData != data)
                    probe = _pool.Get(probeData, spot.position + spot.rotation * Vector3.right * BuffProbeDistance, spot.rotation);

                _element = data.element;
                _type = data.damageType;
                _hits = 0;
                _damage = 0;
                float maxRage = 0f;
                float t = SoloSeconds;
                while (t > 0f)
                {
                    maxRage = Mathf.Max(maxRage, hero.Controller.CurrentRage);
                    t -= Time.deltaTime;
                    yield return null;
                }

                string extra = string.Empty;
                if (data.rarity == Rarity.Legendary)
                    extra += $", rage max {maxRage:0}/{hero.Controller.MaximumRage:0}";
                if (probe != null)
                {
                    var s = probe.Controller.GetComponent<HeroStats>();
                    float aps = s.AttacksPerSecond / probeData.attacksPerSecond;
                    float dmg = s.Damage / probeData.damage;
                    extra += $", neighbour {probeData.id}: damage ×{dmg:0.00}, attack speed ×{aps:0.00}";
                    bool ok = data.passiveSkill.buffType == BuffType.Damage ? dmg > 1.001f : aps > 1.001f;
                    if (!ok) Failures++;
                    extra += ok ? " (buff OK)" : " (BUFF MISSING)";
                }

                string passive = data.passiveSkill != null
                    ? $"{data.passiveSkill.name} [{data.passiveSkill.kind}, {data.passiveSkill.trigger}]"
                    : "no passive";
                bool hit = _hits > 0;
                if (!hit) Failures++;
                Debug.Log($"[Skill] {data.id} ({data.rarity} {data.element} {data.damageType} {data.attackType}, {passive}): " +
                          $"{_hits} hits, {_damage} damage in {SoloSeconds} s{extra}{(hit ? string.Empty : " – NO DAMAGE")}");

                if (probe != null) _pool.Release(probe);
                _pool.Release(hero);
                for (float g = GapSeconds; g > 0f; g -= Time.deltaTime) yield return null;
            }

            CombatEvents.OnDamageDealt -= _onDamage;
        }

        /// <summary>Places every hero along the path for the FPS capture.</summary>
        public void PlaceAll()
        {
            for (int i = 0; i < _heroes.Count; i++)
            {
                // Spread over 25–65 % of the path, alternating sides.
                float at = 0.25f + 0.4f * i / Mathf.Max(1, _heroes.Count - 1);
                Pose spot = Spot(at, i % 2 == 0 ? 1 : -1);
                HeroLevel hero = _pool.Get(_heroes[i], spot.position, spot.rotation);
                if (hero != null) _placed.Add(hero);
            }

            Debug.Log($"[Skill] Placed {_placed.Count} heroes for the capture.");
        }

        /// <summary>Presses the Ultimate of every full Legendary (call once per frame; no allocation).</summary>
        public void TickUltimates()
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                HeroController c = _placed[i].Controller;
                if (c.Data == null || c.Data.ultimateSkill == null || c.MaximumRage <= 0f) continue;
                if (c.CurrentRage < c.MaximumRage) continue;
                UltimateAttempts++;
                if (c.TryActivateUltimate()) UltimatesActivated++;
            }
        }

        /// <summary>Counts all hero hits during the capture window.</summary>
        public void BeginCount()
        {
            _allHits = 0;
            CombatEvents.OnDamageDealt += _onDamage;
        }

        public int EndCount()
        {
            CombatEvents.OnDamageDealt -= _onDamage;
            return _allHits;
        }

        public void ReleaseAll()
        {
            CombatEvents.OnDamageDealt -= _onDamage;
            for (int i = 0; i < _placed.Count; i++) _pool.Release(_placed[i]);
            _placed.Clear();
        }

        private void OnDamage(DamageDealtInfo info)
        {
            _allHits++;
            if (info.Element != _element || info.Type != _type) return;
            _hits++;
            _damage += info.Amount;
        }

        private HeroData FindProbe()
        {
            // A plain damage dealer with no buff of its own, so the neighbour's numbers only show the buff.
            foreach (HeroData h in _heroes)
                if (h.passiveSkill == null || h.passiveSkill.kind != SkillKind.Buff)
                    if (h.rarity == Rarity.Common) return h;
            return _heroes.Count > 0 ? _heroes[0] : null;
        }

        private Pose Spot(float fraction, int side)
        {
            _path.Evaluate(_path.Length * fraction, out Vector3 p, out Vector3 forward);
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 position = p + right * (SideOffset * side);
            // Face the path; the hero turns to its target by itself.
            return new Pose(position, Quaternion.LookRotation(-right * side, Vector3.up));
        }
    }
}
#endif
