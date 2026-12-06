using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using FateBastion.Combat;
using FateBastion.Core;
using FateBastion.Enemies;

namespace FateBastion.Skills
{
    /// <summary>Executes a hero's basic attacks and active skills, and owns its prewarmed projectile pool (S6).</summary>
    [DisallowMultipleComponent]
    public sealed class SkillRunner : MonoBehaviour
    {
        // Technical scan interval matching the five checks per second used by Command Aura.
        private const float BuffRefreshInterval = 0.2f;
        // Keep field hit tracking bounded by the maximum number of simultaneous Line/Zone fields.
        private const int MaxActiveFields = 2;
        // Matches EnemySettings.MaxActiveEnemies for the current project balance.
        private const int MaxEnemiesPerField = 100;
        // A hero can overlap its passive and Ultimate VFX; copies are created during HeroPool.Prewarm.
        private const int SkillVfxPrewarmCount = 4;
        private const int MaxActiveSkillVfx = SkillVfxPrewarmCount * 2;
        // Keeps a thrown-field effect from collapsing when the aim point is at the hero's feet (scale z = 0).
        private const float MinThrowDistance = 0.5f;

        private struct ActiveSkillVfx
        {
            public SkillData Skill;
            public ParticleSystem Instance;
            public float Remaining;
            public bool Timed;
        }

        private static readonly ISkillExecutor[] SkillExecutors =
        {
            new MeleeHitExecutor(),
            new ProjectileExecutor(),
            new AreaAtPointExecutor(),
            new ConeExecutor(),
            new LineExecutor(),
            new ZoneExecutor(),
            new BuffExecutor()
        };

        [SerializeField] private Projectile _projectilePrefab;
        [SerializeField, Min(1)] private int _projectilePrewarmCount = 8;

        // Lightning chain scratch, shared by every runner: chains resolve one at a time on the main thread, so one set
        // of buffers sized for the enemy cap (+1 slot for the first target) avoids per-hero arrays and per-hit garbage.
        private static readonly EnemyController[] ChainEnemies = new EnemyController[MaxEnemiesPerField + 1];
        private static readonly Vector3[] ChainPositions = new Vector3[MaxEnemiesPerField + 1];
        private static readonly bool[] ChainAlive = new bool[MaxEnemiesPerField + 1];
        private static int[] _chainResults = new int[2];

        private readonly List<Projectile> _ownedProjectiles = new List<Projectile>();
        private readonly Dictionary<SkillData, ObjectPool<ParticleSystem>> _skillVfxPools =
            new Dictionary<SkillData, ObjectPool<ParticleSystem>>();
        private readonly ActiveSkillVfx[] _activeSkillVfx = new ActiveSkillVfx[MaxActiveSkillVfx];
        private readonly SkillData[] _fieldSkills = new SkillData[MaxActiveFields];
        private readonly Vector3[] _fieldOrigins = new Vector3[MaxActiveFields];
        private readonly Vector3[] _fieldDirections = new Vector3[MaxActiveFields];
        private readonly float[] _fieldRemaining = new float[MaxActiveFields];
        private readonly float[] _fieldStatusRefreshRemaining = new float[MaxActiveFields];
        private readonly EnemyController[][] _fieldHits =
        {
            new EnemyController[MaxEnemiesPerField],
            new EnemyController[MaxEnemiesPerField]
        };
        private readonly uint[][] _fieldHitGenerations =
        {
            new uint[MaxEnemiesPerField],
            new uint[MaxEnemiesPerField]
        };
        private Projectile[] _activeProjectiles;
        private ISkillContext _context;
        private ObjectPool<Projectile> _projectiles;
        private int _activeProjectileCount;
        private int _activeSkillVfxCount;
        private int _basicAttackCount;
        private float _cooldownRemaining;
        private float _abilityCooldownRemaining;
        private SkillData _pendingSkill;
        private EnemyController _pendingTarget;
        private Vector3 _pendingPoint;
        private Vector3 _pendingOrigin;
        private float _pendingRemaining;
        private float _pendingMultiplier;
        private bool _pendingBasicAttack;
        private bool _pendingVfxPlayed;
        private float _buffRefreshTimer;
        private bool _hasAppliedBuffs;
        private bool _reportedMissingProjectile;
        private bool _reportedPoolExhaustion;
        private bool _reportedInvalidSkill;
        private bool _reportedSkillVfxPoolExhaustion;

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            TickCooldown(deltaTime);
            TickPendingCast(deltaTime);
            TickActiveFields(deltaTime);
            TickSkillVfx(deltaTime);
            TickPassiveBuff(deltaTime);
        }

        private void Awake()
        {
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                if (!(components[i] is ISkillContext context)) continue;
                _context = context;
                break;
            }

            if (_context == null)
            {
                Debug.LogError("SkillRunner requires a component implementing ISkillContext on the same GameObject.", this);
                enabled = false;
                return;
            }

            InitializeProjectilePool();
        }

        /// <summary>Advances passive cooldowns with scaled gameplay time.</summary>
        public void TickCooldown(float scaledDeltaTime)
        {
            if (_cooldownRemaining > 0f)
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - scaledDeltaTime);
            if (_abilityCooldownRemaining > 0f)
                _abilityCooldownRemaining = Mathf.Max(0f, _abilityCooldownRemaining - scaledDeltaTime);
        }

        /// <summary>Creates pooled skill presentation while the owning hero is being prewarmed.</summary>
        public void PrewarmVfx(SkillData passiveSkill, SkillData ultimateSkill)
        {
            PrewarmVfx(passiveSkill);
            if (!ReferenceEquals(passiveSkill, ultimateSkill)) PrewarmVfx(ultimateSkill);
        }

        /// <summary>Returns whether the next basic attack can be executed without growing the projectile pool.</summary>
        public bool CanExecuteBasicAttack()
        {
            if (_context == null || !_context.IsActive) return false;
            if (_pendingSkill != null) return false;
            if (_context.AttackType != AttackType.Projectile) return true;

            if (_projectiles == null)
            {
                if (!_reportedMissingProjectile)
                {
                    Debug.LogError("Projectile attacks require a Projectile prefab assigned to SkillRunner.", this);
                    _reportedMissingProjectile = true;
                }
                return false;
            }

            if (_projectiles.CountInactive > 0) return true;
            if (!_reportedPoolExhaustion)
            {
                Debug.LogWarning("SkillRunner projectile pool is exhausted; attack delayed until a projectile returns.", this);
                _reportedPoolExhaustion = true;
            }
            return false;
        }

        /// <summary>Executes one valid basic attack; on-hit passives fire once, not once per target hit.</summary>
        public bool ExecuteBasicAttack(EnemyController target)
        {
            if (_context == null || !_context.IsActive || target == null || !target.IsAlive || target.Data == null)
                return false;
            SkillKind attackKind = KindFromAttackType(_context.AttackType);
            if (!IsSupportedAttackKind(attackKind))
            {
                ReportInvalidSkill("The basic attack kind is not supported by this SkillRunner.");
                return false;
            }
            if (attackKind == SkillKind.MeleeHit && target.IsFlying) return false;
            if (!CanExecuteBasicAttack()) return false;

            SkillData passive = _context.PassiveSkill;
            SkillData triggeredSkill = GetTriggeredSkill(passive);
            if (triggeredSkill != null && !IsValidSkill(triggeredSkill)) return false;
            if (triggeredSkill != null && triggeredSkill.kind != SkillKind.Buff
                && !MatchesAttackType(triggeredSkill.kind, _context.AttackType))
            {
                ReportInvalidSkill("Passive SkillData kind does not match the hero's basic attack type.");
                triggeredSkill = null;
            }
            else if (triggeredSkill != null && triggeredSkill.kind != SkillKind.Buff)
            {
                attackKind = triggeredSkill.kind;
            }
            float multiplier = triggeredSkill != null ? triggeredSkill.damageMultiplier : 1f;
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier < 0f)
            {
                ReportInvalidSkill("Passive SkillData has an invalid damageMultiplier.");
                return false;
            }

            if (triggeredSkill != null && triggeredSkill.castDelay > 0f)
            {
                _cooldownRemaining = triggeredSkill.cooldown;
                _pendingSkill = triggeredSkill;
                _pendingTarget = target;
                _pendingPoint = target.transform.position;
                _pendingOrigin = _context.Position;
                _pendingRemaining = triggeredSkill.castDelay;
                _pendingMultiplier = multiplier;
                _pendingBasicAttack = true;
                return true;
            }

            bool executed = ExecuteBasicAttackNow(attackKind, target, target.transform.position, _context.Position,
                passive, triggeredSkill, multiplier);
            if (executed && triggeredSkill != null)
                _cooldownRemaining = triggeredSkill.cooldown;
            return executed;
        }

        /// <summary>Attempts to cast one active skill at an automatically selected dense enemy point.</summary>
        public bool TryCastAuto(SkillData skill)
        {
            if (skill == null || _context == null || !_context.IsActive || _context.EnemyManager == null
                || skill.kind == SkillKind.Buff)
                return false;
            if (!IsValidSkill(skill)) return false;
            if (!TryFindDensePoint(skill, out Vector3 aimPoint)) return false;
            return TryCast(skill, aimPoint);
        }

        /// <summary>Attempts to cast one active skill at a specified world point.</summary>
        public bool TryCast(SkillData skill, Vector3 aimPoint)
        {
            if (skill == null || _context == null || !_context.IsActive || skill.kind == SkillKind.Buff) return false;
            if (_pendingSkill != null || _abilityCooldownRemaining > 0f) return false;
            if (!IsValidSkill(skill)) return false;
            if (_context.EnemyManager == null)
            {
                ReportInvalidSkill("Active skills require an EnemyManager assigned to HeroController.");
                return false;
            }
            Vector3 offsetFromHero = aimPoint - _context.Position;
            offsetFromHero.y = 0f;
            if (offsetFromHero.sqrMagnitude > _context.Range * _context.Range) return false;
            if (skill.kind == SkillKind.Line && offsetFromHero.sqrMagnitude <= 1e-6f) return false;

            EnemyController target = FindTargetForSkill(aimPoint);
            if ((skill.kind == SkillKind.MeleeHit || skill.kind == SkillKind.Projectile) && target == null)
                return false;
            if (skill.kind == SkillKind.Projectile && !CanLaunchProjectile()) return false;
            if ((skill.kind == SkillKind.Line || skill.kind == SkillKind.Zone) && skill.duration > 0f
                && FindAvailableField() < 0)
                return false;

            if (skill.castDelay > 0f)
            {
                _abilityCooldownRemaining = skill.cooldown;
                _pendingSkill = skill;
                _pendingTarget = target;
                _pendingPoint = aimPoint;
                _pendingOrigin = _context.Position;
                _pendingRemaining = skill.castDelay;
                _pendingMultiplier = skill.damageMultiplier;
                _pendingBasicAttack = false;
                // The effect shows the wind-up (Long Vuong's thrown fireball flies during castDelay), so it starts now.
                PlaySkillVfx(skill, aimPoint, _context.Position);
                _pendingVfxPlayed = true;
                return true;
            }

            if (!ExecuteSkillNow(skill, target, aimPoint, _context.Position)) return false;
            _abilityCooldownRemaining = skill.cooldown;
            return true;
        }

        /// <summary>Clears trigger/cooldown state and returns in-flight projectiles to the pool.</summary>
        public void ResetState()
        {
            _basicAttackCount = 0;
            _cooldownRemaining = 0f;
            _abilityCooldownRemaining = 0f;
            _pendingSkill = null;
            _pendingTarget = null;
            _pendingPoint = default;
            _pendingOrigin = default;
            _pendingRemaining = 0f;
            _pendingBasicAttack = false;
            _pendingVfxPlayed = false;
            _buffRefreshTimer = 0f;
            ClearActiveFields();
            ClearActiveSkillVfx();
            RemoveBuffFromAllHeroes();

            for (int i = _activeProjectileCount - 1; i >= 0; i--)
            {
                Projectile projectile = _activeProjectiles[i];
                projectile.ResetState();
                projectile.gameObject.SetActive(false);
                _projectiles.Release(projectile);
                _activeProjectiles[i] = null;
            }
            _activeProjectileCount = 0;
            _reportedPoolExhaustion = false;
        }

        private SkillData GetTriggeredSkill(SkillData passive)
        {
            _basicAttackCount++;
            if (passive == null || passive.kind == SkillKind.Buff || _cooldownRemaining > 0f) return null;
            if (float.IsNaN(passive.cooldown) || float.IsInfinity(passive.cooldown) || passive.cooldown < 0f)
            {
                ReportInvalidSkill("Passive SkillData has an invalid cooldown.");
                return null;
            }

            bool trigger;
            switch (passive.trigger)
            {
                case PassiveTrigger.OnEveryHit:
                    trigger = true;
                    break;
                case PassiveTrigger.OnNthHit:
                    if (passive.nthHit < 1)
                    {
                        ReportInvalidSkill("Passive SkillData has nthHit less than one.");
                        return null;
                    }
                    trigger = _basicAttackCount % passive.nthHit == 0;
                    break;
                default:
                    trigger = false;
                    break;
            }

            if (!trigger) return null;
            return passive;
        }

        private bool ExecuteBasicAttackNow(SkillKind attackKind, EnemyController target, Vector3 aimPoint, Vector3 origin,
            SkillData shape, SkillData triggeredSkill, float multiplier)
        {
            ISkillExecutor executor = GetExecutor(attackKind);
            if (executor == null || !executor.SupportsBasicAttack)
            {
                ReportInvalidSkill("The basic attack kind is not supported by this SkillRunner.");
                return false;
            }

            bool executed = executor.ExecuteBasic(this, target, aimPoint, origin, shape, triggeredSkill, multiplier);
            if (executed && triggeredSkill != null)
                PlaySkillVfx(triggeredSkill, aimPoint, origin);
            return executed;
        }

        private void TickPendingCast(float deltaTime)
        {
            if (_pendingSkill == null) return;
            _pendingRemaining -= deltaTime;
            if (_pendingRemaining > 0f) return;

            SkillData skill = _pendingSkill;
            EnemyController target = _pendingTarget;
            Vector3 point = _pendingPoint;
            Vector3 origin = _pendingOrigin;
            float multiplier = _pendingMultiplier;
            bool basicAttack = _pendingBasicAttack;
            _pendingSkill = null;
            _pendingTarget = null;
            _pendingPoint = default;
            _pendingOrigin = default;
            _pendingRemaining = 0f;
            _pendingBasicAttack = false;

            if (basicAttack)
            {
                SkillKind kind = KindFromAttackType(_context.AttackType);
                if (skill != null) kind = skill.kind;
                ExecuteBasicAttackNow(kind, target, point, origin, _context.PassiveSkill, skill, multiplier);
            }
            else
            {
                ExecuteSkillNow(skill, target, point, origin);
            }
        }

        private void TickActiveFields(float deltaTime)
        {
            EnemyManager enemyManager = _context != null ? _context.EnemyManager : null;
            if (enemyManager == null) return;

            IReadOnlyList<EnemyController> enemies = enemyManager.ActiveEnemies;
            for (int fieldIndex = 0; fieldIndex < MaxActiveFields; fieldIndex++)
            {
                SkillData skill = _fieldSkills[fieldIndex];
                if (skill == null) continue;

                float statusRefreshInterval = GetStatusRefreshInterval(skill);
                bool refreshStatus = false;
                if (statusRefreshInterval > 0f)
                {
                    _fieldStatusRefreshRemaining[fieldIndex] -= deltaTime;
                    if (_fieldStatusRefreshRemaining[fieldIndex] <= 0f)
                    {
                        _fieldStatusRefreshRemaining[fieldIndex] = statusRefreshInterval;
                        refreshStatus = true;
                    }
                }

                PruneFieldHits(fieldIndex);
                for (int i = 0; i < enemies.Count; i++)
                {
                    EnemyController enemy = enemies[i];
                    if (enemy == null || !enemy.IsAlive || enemy.Data == null)
                        continue;
                    if (!IsInsideField(skill, _fieldOrigins[fieldIndex], _fieldDirections[fieldIndex], enemy.transform.position))
                        continue;

                    if (HasFieldHit(fieldIndex, enemy))
                    {
                        if (refreshStatus) RefreshFieldStatus(enemy, skill);
                    }
                    else
                    {
                        RememberFieldHit(fieldIndex, enemy);
                        ApplyHit(enemy, skill.damageMultiplier, skill, true);
                    }
                }

                _fieldRemaining[fieldIndex] -= deltaTime;
                if (_fieldRemaining[fieldIndex] <= 0f) ClearField(fieldIndex);
            }
        }

        private void TickPassiveBuff(float deltaTime)
        {
            _buffRefreshTimer -= deltaTime;
            if (_buffRefreshTimer > 0f) return;
            _buffRefreshTimer = BuffRefreshInterval;

            SkillData skill = _context != null ? _context.PassiveSkill : null;
            if (_context == null || !_context.IsActive || skill == null || skill.kind != SkillKind.Buff)
            {
                RemoveBuffFromAllHeroes();
                return;
            }
            if (skill.buffType == BuffType.None || skill.buffRadius < 0f
                || float.IsNaN(skill.buffRadius) || float.IsInfinity(skill.buffRadius)
                || skill.buffValue < 0f || float.IsNaN(skill.buffValue) || float.IsInfinity(skill.buffValue))
            {
                ReportInvalidSkill("Buff SkillData needs a valid buffType, buffRadius, and buffValue.");
                RemoveBuffFromAllHeroes();
                return;
            }

            float radiusSquared = skill.buffRadius * skill.buffRadius;
            Vector3 sourcePosition = _context.Position;
            for (int i = 0; i < _context.ActiveHeroCount; i++)
            {
                ISkillContext hero = _context.GetActiveHero(i);
                if (hero == null || !hero.IsActive) continue;

                Vector3 offset = hero.Position - sourcePosition;
                offset.y = 0f;
                if (offset.sqrMagnitude <= radiusSquared)
                {
                    hero.SetBuff(this, skill, skill.buffType, skill.buffValue);
                    _hasAppliedBuffs = true;
                }
                else
                    hero.RemoveBuff(this);
            }
        }

        private void RemoveBuffFromAllHeroes()
        {
            if (_context == null || !_hasAppliedBuffs) return;
            for (int i = 0; i < _context.ActiveHeroCount; i++)
                _context.GetActiveHero(i)?.RemoveBuff(this);
            _hasAppliedBuffs = false;
        }

        private bool ExecuteSkillNow(SkillData skill, EnemyController target, Vector3 aimPoint, Vector3 origin)
        {
            bool vfxPlayed = _pendingVfxPlayed;
            _pendingVfxPlayed = false;
            ISkillExecutor executor = GetExecutor(skill.kind);
            if (executor == null || !executor.ExecuteActive(this, skill, target, aimPoint, origin)) return false;
            if (!vfxPlayed) PlaySkillVfx(skill, aimPoint, origin);
            return true;
        }

        /// <summary>
        /// Zone + GroundPoint is a field thrown onto the aim point (Long Vuong's Ultimate); Zone + Auto stays around the
        /// hero (Nguoi Tuyet's snow field).
        /// </summary>
        private static bool IsZoneAtAimPoint(SkillData skill) =>
            skill.kind == SkillKind.Zone && skill.aimMode == AimMode.GroundPoint;

        private bool StartField(SkillData skill, Vector3 aimPoint, Vector3 origin)
        {
            int fieldIndex = skill.duration > 0f ? FindAvailableField() : -1;
            Vector3 direction = aimPoint - origin;
            direction.y = 0f;
            if (skill.kind == SkillKind.Line && direction.sqrMagnitude <= 1e-6f) return false;
            if (direction.sqrMagnitude > 1e-6f) direction.Normalize();

            if (skill.duration <= 0f)
            {
                IReadOnlyList<EnemyController> enemies = _context.EnemyManager.ActiveEnemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    EnemyController enemy = enemies[i];
                    if (enemy == null || !enemy.IsAlive || enemy.Data == null) continue;
                    if (IsInsideField(skill, origin, direction, enemy.transform.position))
                        ApplyHit(enemy, skill.damageMultiplier, skill, true);
                }
                return true;
            }

            if (fieldIndex < 0) return false;
            ClearField(fieldIndex);
            _fieldSkills[fieldIndex] = skill;
            _fieldOrigins[fieldIndex] = origin;
            _fieldDirections[fieldIndex] = direction;
            _fieldRemaining[fieldIndex] = skill.duration;
            _fieldStatusRefreshRemaining[fieldIndex] = GetStatusRefreshInterval(skill);
            return true;
        }

        private bool IsInsideField(SkillData skill, Vector3 origin, Vector3 direction, Vector3 point)
        {
            Vector3 offset = point - origin;
            offset.y = 0f;
            if (skill.kind == SkillKind.Zone)
                return offset.sqrMagnitude <= skill.radius * skill.radius;

            float along = Vector3.Dot(offset, direction);
            if (along < 0f || along > skill.length) return false;
            float lateralSquared = offset.sqrMagnitude - along * along;
            float halfWidth = Mathf.Max(0f, skill.width * 0.5f);
            return lateralSquared <= halfWidth * halfWidth;
        }

        private bool ApplyConeHit(Vector3 aimPoint, Vector3 origin, SkillData shape, SkillData skill, float multiplier)
        {
            if (_context == null || _context.EnemyManager == null || shape == null || shape.kind != SkillKind.Cone)
            {
                ReportInvalidSkill("Cone requires an EnemyManager and configured SkillData.");
                return false;
            }

            Vector3 forward = aimPoint - origin;
            forward.y = 0f;
            if (forward.sqrMagnitude <= 1e-6f) return false;
            forward.Normalize();

            float range = Mathf.Max(0f, _context.Range);
            if (range <= 0f) return false;
            IReadOnlyList<EnemyController> enemies = _context.EnemyManager.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive || enemy.Data == null) continue;
                Vector3 offset = enemy.transform.position - origin;
                offset.y = 0f;
                float along = Vector3.Dot(offset, forward);
                if (along < 0f || along > range) continue;
                float halfWidth = Mathf.Max(0f, shape.radius) * (along / range);
                float lateralSquared = offset.sqrMagnitude - along * along;
                if (lateralSquared <= halfWidth * halfWidth)
                    ApplyHit(enemy, multiplier, skill, true);
            }
            return true;
        }

        private bool TryFindDensePoint(SkillData skill, out Vector3 point)
        {
            point = default;
            EnemyManager enemyManager = _context != null ? _context.EnemyManager : null;
            if (enemyManager == null) return false;

            IReadOnlyList<EnemyController> enemies = enemyManager.ActiveEnemies;
            if (skill.kind == SkillKind.Zone && !IsZoneAtAimPoint(skill))
            {
                point = _context.Position;
                float radiusSquared = skill.radius * skill.radius;
                for (int i = 0; i < enemies.Count; i++)
                {
                    EnemyController enemy = enemies[i];
                    if (enemy == null || !enemy.IsAlive || enemy.Data == null) continue;
                    Vector3 offset = enemy.transform.position - point;
                    offset.y = 0f;
                    if (offset.sqrMagnitude <= radiusSquared) return true;
                }
                return false;
            }

            float maxRange = _context.Range;
            float maxRangeSquared = maxRange * maxRange;
            float clusterRadius = skill.kind == SkillKind.Line ? Mathf.Max(skill.width, skill.radius) : skill.radius;
            float clusterRadiusSquared = clusterRadius * clusterRadius;
            int bestCount = 0;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController candidate = enemies[i];
                if (candidate == null || !candidate.IsAlive || candidate.Data == null) continue;
                Vector3 fromHero = candidate.transform.position - _context.Position;
                fromHero.y = 0f;
                if (fromHero.sqrMagnitude > maxRangeSquared) continue;

                int count = 0;
                for (int j = 0; j < enemies.Count; j++)
                {
                    EnemyController other = enemies[j];
                    if (other == null || !other.IsAlive || other.Data == null) continue;
                    Vector3 offset = other.transform.position - candidate.transform.position;
                    offset.y = 0f;
                    if (offset.sqrMagnitude <= clusterRadiusSquared) count++;
                }

                if (count < bestCount || (count == bestCount && fromHero.sqrMagnitude >= bestDistance)) continue;
                bestCount = count;
                bestDistance = fromHero.sqrMagnitude;
                point = candidate.transform.position;
            }
            return bestCount > 0;
        }

        private EnemyController FindTargetForSkill(Vector3 point)
        {
            if (_context == null || _context.EnemyManager == null) return null;
            IReadOnlyList<EnemyController> enemies = _context.EnemyManager.ActiveEnemies;
            float rangeSquared = _context.Range * _context.Range;
            EnemyController best = null;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive || enemy.Data == null) continue;
                Vector3 fromHero = enemy.transform.position - _context.Position;
                fromHero.y = 0f;
                if (fromHero.sqrMagnitude > rangeSquared) continue;
                Vector3 toPoint = enemy.transform.position - point;
                toPoint.y = 0f;
                if (toPoint.sqrMagnitude >= bestDistance) continue;
                bestDistance = toPoint.sqrMagnitude;
                best = enemy;
            }
            return best;
        }

        private bool IsValidSkill(SkillData skill)
        {
            if (float.IsNaN(skill.damageMultiplier) || float.IsInfinity(skill.damageMultiplier) || skill.damageMultiplier < 0f
                || float.IsNaN(skill.cooldown) || float.IsInfinity(skill.cooldown) || skill.cooldown < 0f
                || float.IsNaN(skill.castDelay) || float.IsInfinity(skill.castDelay) || skill.castDelay < 0f
                || float.IsNaN(skill.duration) || float.IsInfinity(skill.duration) || skill.duration < 0f
                || float.IsNaN(skill.radius) || float.IsInfinity(skill.radius)
                || float.IsNaN(skill.length) || float.IsInfinity(skill.length)
                || float.IsNaN(skill.width) || float.IsInfinity(skill.width))
            {
                ReportInvalidSkill("SkillData has invalid damage, shape, timing, or cooldown values.");
                return false;
            }

            if ((skill.kind == SkillKind.Line && (skill.length <= 0f || skill.width <= 0f))
                || (skill.kind == SkillKind.Zone && skill.radius <= 0f)
                || ((skill.kind == SkillKind.AreaAtPoint || skill.kind == SkillKind.Cone) && skill.radius < 0f)
                || (skill.kind == SkillKind.Projectile
                    && (skill.projectileSpeed <= 0f || float.IsNaN(skill.projectileSpeed) || float.IsInfinity(skill.projectileSpeed))))
            {
                ReportInvalidSkill($"SkillData for {skill.kind} has invalid shape dimensions.");
                return false;
            }
            return true;
        }

        private bool HasFieldHit(int fieldIndex, EnemyController enemy)
        {
            for (int i = 0; i < MaxEnemiesPerField; i++)
                if (_fieldHits[fieldIndex][i] == enemy
                    && _fieldHitGenerations[fieldIndex][i] == enemy.SpawnVersion)
                    return true;
            return false;
        }

        private void RememberFieldHit(int fieldIndex, EnemyController enemy)
        {
            for (int i = 0; i < MaxEnemiesPerField; i++)
            {
                if (_fieldHits[fieldIndex][i] != enemy) continue;
                _fieldHitGenerations[fieldIndex][i] = enemy.SpawnVersion;
                return;
            }
            for (int i = 0; i < MaxEnemiesPerField; i++)
            {
                if (_fieldHits[fieldIndex][i] != null && _fieldHits[fieldIndex][i].IsAlive) continue;
                _fieldHits[fieldIndex][i] = enemy;
                _fieldHitGenerations[fieldIndex][i] = enemy.SpawnVersion;
                return;
            }
        }

        private void PruneFieldHits(int fieldIndex)
        {
            for (int i = 0; i < MaxEnemiesPerField; i++)
            {
                EnemyController enemy = _fieldHits[fieldIndex][i];
                if (enemy != null && enemy.IsAlive) continue;
                _fieldHits[fieldIndex][i] = null;
                _fieldHitGenerations[fieldIndex][i] = 0;
            }
        }

        private int FindAvailableField()
        {
            for (int i = 0; i < MaxActiveFields; i++)
                if (_fieldSkills[i] == null) return i;
            return -1;
        }

        private void ClearActiveFields()
        {
            for (int i = 0; i < MaxActiveFields; i++) ClearField(i);
        }

        private void ClearField(int index)
        {
            _fieldSkills[index] = null;
            _fieldRemaining[index] = 0f;
            _fieldStatusRefreshRemaining[index] = 0f;
            for (int i = 0; i < MaxEnemiesPerField; i++)
            {
                _fieldHits[index][i] = null;
                _fieldHitGenerations[index][i] = 0;
            }
        }

        private bool LaunchProjectile(EnemyController target, float multiplier, SkillData shape, SkillData triggeredSkill)
        {
            if (target == null) return false;
            if (!CanLaunchProjectile()) return false;
            float speed = shape != null ? shape.projectileSpeed : 0f;
            if (speed <= 0f || float.IsNaN(speed) || float.IsInfinity(speed))
            {
                ReportInvalidSkill("projectile attacks require a positive finite projectileSpeed in passive SkillData.");
                return false;
            }

            Projectile projectile = _projectiles.Get();
            _activeProjectiles[_activeProjectileCount++] = projectile;
            Transform muzzleAnchor = _context.Muzzle;
            Vector3 muzzle = muzzleAnchor != null ? muzzleAnchor.position : transform.position;
            var damage = CreateDamage(multiplier, triggeredSkill, true, muzzle);
            projectile.Launch(muzzle, target, target.transform, damage, speed);
            _reportedPoolExhaustion = false;
            return true;
        }

        private bool CanLaunchProjectile()
        {
            if (_projectiles != null && _projectiles.CountInactive > 0) return true;
            if (_projectiles == null)
            {
                if (!_reportedMissingProjectile)
                {
                    Debug.LogError("Projectile skills require a Projectile prefab assigned to SkillRunner.", this);
                    _reportedMissingProjectile = true;
                }
                return false;
            }

            if (!_reportedPoolExhaustion)
            {
                Debug.LogWarning("SkillRunner projectile pool is exhausted; cast delayed until a projectile returns.", this);
                _reportedPoolExhaustion = true;
            }
            return false;
        }

        private bool ApplyAreaHit(Vector3 center, SkillData shape, SkillData skill, float multiplier)
        {
            EnemyManager enemyManager = _context.EnemyManager;
            if (enemyManager == null)
            {
                ReportInvalidSkill("AreaAtPoint requires an EnemyManager assigned to HeroController.");
                return false;
            }
            if (shape == null || shape.kind != SkillKind.AreaAtPoint)
            {
                ReportInvalidSkill("AreaAtPoint requires matching passive SkillData with a configured radius.");
                return false;
            }

            float radius = Mathf.Max(0f, shape.radius);
            float radiusSquared = radius * radius;
            IReadOnlyList<EnemyController> enemies = enemyManager.ActiveEnemies;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive || enemy.Data == null) continue;

                Vector3 offset = enemy.transform.position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > radiusSquared) continue;

                ApplyHit(enemy, multiplier, skill, true);
            }

            return true;
        }

        private void ApplyHit(EnemyController target, float multiplier, SkillData triggeredSkill, bool canHitFlying,
            bool chain = false)
        {
            if (target == null || !target.IsAlive) return;

            var damage = CreateDamage(multiplier, triggeredSkill, canHitFlying, target.transform.position);
            target.TakeDamage(damage);
            if (chain) ApplyLightningChain(target, damage, Vector3.zero, 0f);
        }

        /// <summary>
        /// Area hits chain once, from the aimed target, and never onto enemies the blast already hit.
        /// </summary>
        private void ChainAfterArea(EnemyController target, Vector3 center, SkillData shape, SkillData skill, float multiplier)
        {
            if (target == null || _context.Element != Element.Lightning) return;
            var damage = CreateDamage(multiplier, skill, true, target.transform.position);
            ApplyLightningChain(target, damage, center, shape != null ? Mathf.Max(0f, shape.radius) : 0f);
        }

        private void HandleProjectileHit(Projectile projectile, IDamageable target)
        {
            if (target is EnemyController enemy) ApplyLightningChain(enemy, projectile.Damage, Vector3.zero, 0f);
        }

        /// <summary>
        /// Lightning (S1): after a hit, jump to up to CombatSettings.ChainTargets more enemies within ChainRadius (XZ) of
        /// the last one hit, each jump losing ChainFalloff of the damage, never hitting an enemy twice. Jumps are plain
        /// hits: no status and no further chain. Enemies inside <paramref name="excludeRadius"/> of
        /// <paramref name="excludeCenter"/> are skipped (already hit by an area blast); 0 = no exclusion.
        /// </summary>
        private void ApplyLightningChain(EnemyController first, in DamageInfo hit, Vector3 excludeCenter, float excludeRadius)
        {
            if (first == null || hit.Element != Element.Lightning) return;
            EnemyManager manager = _context.EnemyManager;
            CombatSettings settings = manager != null ? manager.CombatSettings : null;
            if (settings == null || settings.ChainTargets <= 0) return;

            IReadOnlyList<EnemyController> enemies = manager.ActiveEnemies;
            int count = Mathf.Min(enemies.Count, ChainEnemies.Length - 1);
            float excludeSquared = excludeRadius * excludeRadius;
            for (int i = 0; i < count; i++)
            {
                EnemyController enemy = enemies[i];
                bool candidate = enemy != null && enemy != first && enemy.IsAlive && enemy.Data != null;
                Vector3 position = candidate ? enemy.transform.position : Vector3.zero;
                if (candidate && excludeRadius > 0f)
                {
                    Vector3 offset = position - excludeCenter;
                    offset.y = 0f;
                    candidate = offset.sqrMagnitude > excludeSquared;
                }

                ChainEnemies[i] = enemy;
                ChainPositions[i] = position;
                ChainAlive[i] = candidate;
            }

            // The first target gets its own slot: this hit may have killed it and taken it out of the active list.
            ChainEnemies[count] = first;
            ChainPositions[count] = first.transform.position;
            ChainAlive[count] = false;

            if (_chainResults.Length < settings.ChainTargets) _chainResults = new int[settings.ChainTargets]; // Grows once.
            int found = ChainLightning.SelectTargets(count, ChainPositions, ChainAlive, count + 1,
                settings.ChainTargets, settings.ChainRadius, _chainResults);

            for (int k = 0; k < found; k++)
            {
                EnemyController target = ChainEnemies[_chainResults[k]];
                float amount = ChainLightning.BounceDamage(hit.Amount, settings.ChainFalloff, k + 1);
                // ASSUMPTION: lightning jumps onto Flying enemies even from a melee hero (it travels through the air).
                target.TakeDamage(new DamageInfo(amount, hit.Type, hit.Element, hit.Source, true, null,
                    target.transform.position));
            }

            for (int i = 0; i <= count; i++) ChainEnemies[i] = null; // Do not keep pooled enemies referenced.
        }

        private void RefreshFieldStatus(EnemyController target, SkillData skill)
        {
            if (skill.status == null || target.Status == null) return;
            target.Status.Apply(skill.status, _context.Damage * skill.damageMultiplier, skill.damageType);
        }

        private static float GetStatusRefreshInterval(SkillData skill)
        {
            if (skill.status == null) return 0f;
            float interval = skill.status.tickInterval;
            // Non-periodic statuses like slow still need refreshing while an enemy remains inside a field.
            if (interval <= 0f || float.IsNaN(interval) || float.IsInfinity(interval))
                interval = BuffRefreshInterval;

            float duration = skill.status.duration;
            return duration > 0f && !float.IsNaN(duration) && !float.IsInfinity(duration)
                ? Mathf.Min(interval, duration * 0.5f)
                : interval;
        }

        private DamageInfo CreateDamage(float multiplier, SkillData triggeredSkill, bool canHitFlying, Vector3 hitPoint)
        {
            DamageType damageType = triggeredSkill != null ? triggeredSkill.damageType : _context.DamageType;
            StatusEffectData status = triggeredSkill != null ? triggeredSkill.status : null;
            return new DamageInfo(_context.Damage * multiplier, damageType, _context.Element, gameObject,
                canHitFlying, status, hitPoint);
        }

        private void PrewarmVfx(SkillData skill)
        {
            if (skill == null || skill.vfx == null || _skillVfxPools.ContainsKey(skill)) return;

            ParticleSystem prefab = skill.vfx.GetComponent<ParticleSystem>();
            if (prefab == null)
            {
                Debug.LogError($"SkillData '{skill.id}' VFX prefab needs a root ParticleSystem.", skill);
                return;
            }

            bool looping = (skill.kind == SkillKind.Line || skill.kind == SkillKind.Zone) && skill.duration > 0f;
            if (prefab.main.loop != looping)
            {
                Debug.LogError($"SkillData '{skill.id}' VFX loop setting does not match its skill lifetime.", skill);
                return;
            }

            var pool = new ObjectPool<ParticleSystem>(
                () => CreateSkillVfx(prefab),
                null,
                ReleaseSkillVfx,
                instance => { if (instance != null) Destroy(instance.gameObject); },
                false,
                SkillVfxPrewarmCount,
                SkillVfxPrewarmCount);
            _skillVfxPools.Add(skill, pool);

            ParticleSystem[] prewarmedInstances = new ParticleSystem[SkillVfxPrewarmCount];
            for (int i = 0; i < prewarmedInstances.Length; i++)
                prewarmedInstances[i] = pool.Get();
            for (int i = 0; i < prewarmedInstances.Length; i++)
                pool.Release(prewarmedInstances[i]);
        }

        private ParticleSystem CreateSkillVfx(ParticleSystem prefab)
        {
            ParticleSystem instance = Instantiate(prefab, transform);
            instance.gameObject.SetActive(false);
            return instance;
        }

        private void PlaySkillVfx(SkillData skill, Vector3 aimPoint, Vector3 origin)
        {
            if (skill == null || skill.vfx == null) return;
            if (!_skillVfxPools.TryGetValue(skill, out ObjectPool<ParticleSystem> pool))
            {
                Debug.LogError($"SkillData '{skill.id}' VFX was not prewarmed by HeroPool.", skill);
                return;
            }
            if (pool.CountInactive == 0)
            {
                if (!_reportedSkillVfxPoolExhaustion)
                {
                    Debug.LogWarning("SkillRunner VFX pool is exhausted; the effect was skipped.", this);
                    _reportedSkillVfxPoolExhaustion = true;
                }
                return;
            }

            int slot = FindInactiveSkillVfxSlot();
            if (slot < 0)
            {
                if (!_reportedSkillVfxPoolExhaustion)
                {
                    Debug.LogWarning("SkillRunner active VFX capacity is exhausted; the effect was skipped.", this);
                    _reportedSkillVfxPoolExhaustion = true;
                }
                return;
            }

            ParticleSystem instance = pool.Get();
            instance.transform.SetParent(null, true);
            ConfigureSkillVfxTransform(skill, instance.transform, aimPoint, origin);
            instance.gameObject.SetActive(true);
            instance.Clear(true);
            instance.Play(true);

            bool timed = (skill.kind == SkillKind.Line || skill.kind == SkillKind.Zone) && skill.duration > 0f;
            _activeSkillVfx[_activeSkillVfxCount++] = new ActiveSkillVfx
            {
                Skill = skill,
                Instance = instance,
                // Started at the beginning of castDelay (see TryCast), so it lives through the delay and the field.
                Remaining = skill.duration + Mathf.Max(0f, skill.castDelay),
                Timed = timed
            };
        }

        private void TickSkillVfx(float deltaTime)
        {
            for (int i = _activeSkillVfxCount - 1; i >= 0; i--)
            {
                ActiveSkillVfx active = _activeSkillVfx[i];
                bool finished;
                if (active.Timed)
                {
                    active.Remaining -= deltaTime;
                    finished = active.Remaining <= 0f;
                    _activeSkillVfx[i] = active;
                }
                else
                {
                    finished = active.Instance == null || !active.Instance.IsAlive(true);
                }

                if (finished) ReleaseSkillVfx(i);
            }
        }

        private int FindInactiveSkillVfxSlot()
        {
            return _activeSkillVfxCount < _activeSkillVfx.Length ? _activeSkillVfxCount : -1;
        }

        private void ReleaseSkillVfx(int index)
        {
            ActiveSkillVfx active = _activeSkillVfx[index];
            int last = --_activeSkillVfxCount;
            _activeSkillVfx[index] = _activeSkillVfx[last];
            _activeSkillVfx[last] = default;
            if (active.Instance != null && _skillVfxPools.TryGetValue(active.Skill, out ObjectPool<ParticleSystem> pool))
                pool.Release(active.Instance);
        }

        private void ClearActiveSkillVfx()
        {
            for (int i = _activeSkillVfxCount - 1; i >= 0; i--)
                ReleaseSkillVfx(i);
        }

        private void ReleaseSkillVfx(ParticleSystem instance)
        {
            if (instance == null) return;
            instance.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            instance.transform.SetParent(transform, false);
            instance.gameObject.SetActive(false);
        }

        private void ConfigureSkillVfxTransform(SkillData skill, Transform target, Vector3 aimPoint, Vector3 origin)
        {
            Vector3 direction = aimPoint - origin;
            direction.y = 0f;
            Quaternion rotation = direction.sqrMagnitude > 1e-6f
                ? Quaternion.LookRotation(direction.normalized)
                : Quaternion.identity;
            Vector3 position = aimPoint;
            Vector3 scale = Vector3.one;

            switch (skill.kind)
            {
                case SkillKind.AreaAtPoint:
                    scale = Vector3.one * skill.radius;
                    break;
                case SkillKind.Zone when IsZoneAtAimPoint(skill):
                    // Prefab space: thrower at z = 0, field centre at z = 1, so only z is scaled (by the throw distance);
                    // x and y stay 1 so billboards are not squashed. The burn layers size themselves to the radius.
                    position = origin;
                    scale = new Vector3(1f, 1f, Mathf.Max(MinThrowDistance, direction.magnitude));
                    break;
                case SkillKind.Zone:
                    position = origin;
                    scale = Vector3.one * skill.radius;
                    break;
                case SkillKind.Cone:
                    position = origin;
                    scale = new Vector3(skill.radius, 1f, _context.Range);
                    break;
                case SkillKind.Line:
                    position = origin;
                    scale = new Vector3(skill.width, 1f, skill.length);
                    break;
            }

            target.SetPositionAndRotation(position, rotation);
            target.localScale = scale;
        }

        private void InitializeProjectilePool()
        {
            if (_projectilePrefab == null) return;
            if (_projectilePrewarmCount < 1)
            {
                Debug.LogError("SkillRunner projectile prewarm count must be at least one.", this);
                return;
            }

            _activeProjectiles = new Projectile[_projectilePrewarmCount];
            _projectiles = new ObjectPool<Projectile>(
                CreateProjectile,
                projectile =>
                {
                    projectile.ResetState();
                    projectile.gameObject.SetActive(false);
                },
                projectile => projectile.gameObject.SetActive(false),
                null,
                false,
                _projectilePrewarmCount,
                _projectilePrewarmCount);

            var prewarmed = new List<Projectile>(_projectilePrewarmCount);
            for (int i = 0; i < _projectilePrewarmCount; i++)
                prewarmed.Add(_projectiles.Get());
            for (int i = 0; i < prewarmed.Count; i++)
                _projectiles.Release(prewarmed[i]);
        }

        private Projectile CreateProjectile()
        {
            Projectile projectile = Instantiate(_projectilePrefab, transform);
            projectile.gameObject.SetActive(false);
            projectile.Finished += HandleProjectileFinished;
            projectile.HitTarget += HandleProjectileHit;
            _ownedProjectiles.Add(projectile);
            return projectile;
        }

        private void HandleProjectileFinished(Projectile projectile)
        {
            for (int i = 0; i < _activeProjectileCount; i++)
            {
                if (_activeProjectiles[i] != projectile) continue;

                int last = --_activeProjectileCount;
                _activeProjectiles[i] = _activeProjectiles[last];
                _activeProjectiles[last] = null;
                _projectiles.Release(projectile);
                return;
            }
        }

        private void ReportInvalidSkill(string message)
        {
            if (_reportedInvalidSkill) return;
            Debug.LogError(message, this);
            _reportedInvalidSkill = true;
        }

        private static SkillKind KindFromAttackType(AttackType attackType)
        {
            switch (attackType)
            {
                case AttackType.Melee: return SkillKind.MeleeHit;
                case AttackType.Projectile: return SkillKind.Projectile;
                case AttackType.Area: return SkillKind.AreaAtPoint;
                case AttackType.Cone: return SkillKind.Cone;
                default: return SkillKind.Buff;
            }
        }

        private static bool IsSupportedAttackKind(SkillKind kind)
        {
            ISkillExecutor executor = GetExecutor(kind);
            return executor != null && executor.SupportsBasicAttack;
        }

        private static bool MatchesAttackType(SkillKind kind, AttackType attackType)
        {
            return (kind == SkillKind.MeleeHit && attackType == AttackType.Melee)
                || (kind == SkillKind.Projectile && attackType == AttackType.Projectile)
                || (kind == SkillKind.AreaAtPoint && attackType == AttackType.Area)
                || (kind == SkillKind.Cone && attackType == AttackType.Cone);
        }

        private static ISkillExecutor GetExecutor(SkillKind kind)
        {
            int index = (int)kind;
            if (index < 0 || index >= SkillExecutors.Length) return null;
            ISkillExecutor executor = SkillExecutors[index];
            return executor.Kind == kind ? executor : null;
        }

        private interface ISkillExecutor
        {
            SkillKind Kind { get; }
            bool SupportsBasicAttack { get; }
            bool ExecuteBasic(SkillRunner runner, EnemyController target, Vector3 aimPoint, Vector3 origin,
                SkillData shape, SkillData skill, float multiplier);
            bool ExecuteActive(SkillRunner runner, SkillData skill, EnemyController target,
                Vector3 aimPoint, Vector3 origin);
        }

        private sealed class MeleeHitExecutor : ISkillExecutor
        {
            public SkillKind Kind => SkillKind.MeleeHit;
            public bool SupportsBasicAttack => true;

            public bool ExecuteBasic(SkillRunner runner, EnemyController target, Vector3 aimPoint, Vector3 origin,
                SkillData shape, SkillData skill, float multiplier)
            {
                runner.ApplyHit(target, multiplier, skill, false, true);
                return true;
            }

            public bool ExecuteActive(SkillRunner runner, SkillData skill, EnemyController target,
                Vector3 aimPoint, Vector3 origin)
            {
                if (target == null || target.IsFlying) return false;
                runner.ApplyHit(target, skill.damageMultiplier, skill, false, true);
                return true;
            }
        }

        private sealed class ProjectileExecutor : ISkillExecutor
        {
            public SkillKind Kind => SkillKind.Projectile;
            public bool SupportsBasicAttack => true;

            public bool ExecuteBasic(SkillRunner runner, EnemyController target, Vector3 aimPoint, Vector3 origin,
                SkillData shape, SkillData skill, float multiplier)
            {
                return runner.LaunchProjectile(target, multiplier, shape, skill);
            }

            public bool ExecuteActive(SkillRunner runner, SkillData skill, EnemyController target,
                Vector3 aimPoint, Vector3 origin)
            {
                return runner.LaunchProjectile(target, skill.damageMultiplier, skill, skill);
            }
        }

        private sealed class AreaAtPointExecutor : ISkillExecutor
        {
            public SkillKind Kind => SkillKind.AreaAtPoint;
            public bool SupportsBasicAttack => true;

            public bool ExecuteBasic(SkillRunner runner, EnemyController target, Vector3 aimPoint, Vector3 origin,
                SkillData shape, SkillData skill, float multiplier)
            {
                if (!runner.ApplyAreaHit(aimPoint, shape, skill, multiplier)) return false;
                runner.ChainAfterArea(target, aimPoint, shape, skill, multiplier);
                return true;
            }

            public bool ExecuteActive(SkillRunner runner, SkillData skill, EnemyController target,
                Vector3 aimPoint, Vector3 origin)
            {
                if (!runner.ApplyAreaHit(aimPoint, skill, skill, skill.damageMultiplier)) return false;
                runner.ChainAfterArea(target, aimPoint, skill, skill, skill.damageMultiplier);
                return true;
            }
        }

        private sealed class ConeExecutor : ISkillExecutor
        {
            public SkillKind Kind => SkillKind.Cone;
            public bool SupportsBasicAttack => true;

            public bool ExecuteBasic(SkillRunner runner, EnemyController target, Vector3 aimPoint, Vector3 origin,
                SkillData shape, SkillData skill, float multiplier)
            {
                return runner.ApplyConeHit(aimPoint, origin, shape, skill, multiplier);
            }

            public bool ExecuteActive(SkillRunner runner, SkillData skill, EnemyController target,
                Vector3 aimPoint, Vector3 origin)
            {
                return runner.ApplyConeHit(aimPoint, origin, skill, skill, skill.damageMultiplier);
            }
        }

        private sealed class LineExecutor : ISkillExecutor
        {
            public SkillKind Kind => SkillKind.Line;
            public bool SupportsBasicAttack => false;

            public bool ExecuteBasic(SkillRunner runner, EnemyController target, Vector3 aimPoint, Vector3 origin,
                SkillData shape, SkillData skill, float multiplier) => false;

            public bool ExecuteActive(SkillRunner runner, SkillData skill, EnemyController target,
                Vector3 aimPoint, Vector3 origin)
            {
                return runner.StartField(skill, aimPoint, origin);
            }
        }

        private sealed class ZoneExecutor : ISkillExecutor
        {
            public SkillKind Kind => SkillKind.Zone;
            public bool SupportsBasicAttack => false;

            public bool ExecuteBasic(SkillRunner runner, EnemyController target, Vector3 aimPoint, Vector3 origin,
                SkillData shape, SkillData skill, float multiplier) => false;

            public bool ExecuteActive(SkillRunner runner, SkillData skill, EnemyController target,
                Vector3 aimPoint, Vector3 origin)
            {
                return runner.StartField(skill, aimPoint, IsZoneAtAimPoint(skill) ? aimPoint : origin);
            }
        }

        private sealed class BuffExecutor : ISkillExecutor
        {
            public SkillKind Kind => SkillKind.Buff;
            public bool SupportsBasicAttack => false;

            public bool ExecuteBasic(SkillRunner runner, EnemyController target, Vector3 aimPoint, Vector3 origin,
                SkillData shape, SkillData skill, float multiplier) => false;

            public bool ExecuteActive(SkillRunner runner, SkillData skill, EnemyController target,
                Vector3 aimPoint, Vector3 origin) => false;
        }

        private void OnDestroy()
        {
            ResetState();
            for (int i = 0; i < _ownedProjectiles.Count; i++)
            {
                if (_ownedProjectiles[i] == null) continue;
                _ownedProjectiles[i].Finished -= HandleProjectileFinished;
                _ownedProjectiles[i].HitTarget -= HandleProjectileHit;
            }
        }
    }
}
