using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using FateBastion.Editor.Import;
using FateBastion.Heroes;
using FateBastion.Player;

namespace FateBastion.Editor.UI
{
    // C-09 part 2: effects played by A's code (SkillData.vfx, status, meteor fall), B's HeroPool (level 3) and the
    // buff icons above a hero's head. Each prefab is built to a unit size; the caller scales it (see the issue to A).
    public static partial class FxPrefabBuilder
    {
        public const string AreaFireName = "FX_Skill_Area_Fire";
        public const string AreaIceName = "FX_Skill_Area_Ice";
        public const string AreaLightningName = "FX_Skill_Area_Lightning";
        public const string ConeFireName = "FX_Skill_Cone_Fire";
        public const string MeteorFallName = "FX_Meteor_Fall";
        public const string DragonLineName = "FX_Ult_DragonLine";
        public const string FrostZoneName = "FX_Skill_FrostZone";
        public const string StatusBurnName = "FX_Status_Burn";
        public const string StatusSlowName = "FX_Status_Slow";
        public const string HeroLevel3Name = "FX_Hero_Level3";
        public const string BuffDamageName = "FX_Buff_Damage";
        public const string BuffAttackSpeedName = "FX_Buff_AttackSpeed";
        public const string BuffIconsObjectName = "BuffIcons";

        /// <summary>One-shot effects A plays from SkillData.vfx (AreaAtPoint, Cone) and MeteorAimIndicator (fall).</summary>
        public static readonly string[] SkillOneShotNames =
        {
            AreaFireName, AreaIceName, AreaLightningName, ConeFireName, MeteorFallName
        };

        /// <summary>Looping effects: Line/Zone fields and statuses (A), level 3 (B), buff icons (C).</summary>
        public static readonly string[] SkillLoopNames =
        {
            DragonLineName, FrostZoneName, StatusBurnName, StatusSlowName, HeroLevel3Name, BuffDamageName, BuffAttackSpeedName
        };

        /// <summary>Built along +Z from the pivot, 1 m long: the caller scales Z by length (Line) or range (Cone).</summary>
        public static readonly string[] ForwardNames = { ConeFireName, DragonLineName };

        // Meteor falls from this height (×radius once scaled) and lands exactly when MeteorAbility explodes (0.8 s).
        public const float MeteorFallHeight = 5f;
        public const float MeteorFallSeconds = 0.8f;
        public const string MeteorRockMeshName = "FX_MeteorRock";
        public const string MeteorRockMaterialName = "M_FX_MeteorRock";
        private const string ParticleLitShader = "Universal Render Pipeline/Particles/Lit";
        private const float BuffIconHeight = 0.3f;
        private const float BuffIconSpacing = 0.45f;

        [MenuItem("Tools/FX/5. Assign Meteor Fall FX to Player")]
        public static void AssignMeteorFallFromMenu() => AssignMeteorFallFx(PlayerPrefabPath, PrefabFolder);

        /// <summary>
        /// Sets MeteorAimIndicator._fallFxPrefab in the Player prefab to FX_Meteor_Fall (C-09). Leaves a prefab already
        /// chosen by hand untouched; false when the prefab or the indicator is missing.
        /// </summary>
        public static bool AssignMeteorFallFx(string playerPrefabPath, string prefabFolder)
        {
            var fall = AssetDatabase.LoadAssetAtPath<GameObject>(GetPrefabPath(prefabFolder, MeteorFallName));
            if (fall == null)
            {
                Debug.LogError($"[FX] {MeteorFallName} not found; run 'Create FX Prefabs' first.");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(playerPrefabPath);
            try
            {
                var indicator = root.GetComponentInChildren<MeteorAimIndicator>(true);
                if (indicator == null)
                {
                    Debug.LogError($"[FX] {playerPrefabPath} has no MeteorAimIndicator; run Tools > Meteor Aim > 2. Wire Player Prefab.");
                    return false;
                }

                var so = new SerializedObject(indicator);
                SerializedProperty field = so.FindProperty("_fallFxPrefab");
                if (field.objectReferenceValue != null)
                {
                    Debug.Log($"[FX] Fall FX already set to '{field.objectReferenceValue.name}'; not changed.");
                    return true;
                }

                field.objectReferenceValue = fall;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, playerPrefabPath);
                Debug.Log($"[FX] {MeteorFallName} assigned to MeteorAimIndicator in {playerPrefabPath}.");
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("Tools/FX/Add Buff Indicator To Selected Hero Prefab")]
        public static void AddBuffIndicatorFromMenu()
        {
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab"))
            {
                Debug.LogError("[FX] Select a hero prefab (or Variant) in the Project window first.");
                return;
            }

            AddBuffIndicator(path, PrefabFolder);
        }

        /// <summary>
        /// Adds BuffIcons (HeroBuffIndicator + both icon prefabs, hidden) under HeroVisual.Overhead of the hero prefab
        /// at <paramref name="heroPrefabPath"/>. False when the prefab has no Overhead or already has the icons.
        /// </summary>
        public static bool AddBuffIndicator(string heroPrefabPath, string prefabFolder)
        {
            var damage = AssetDatabase.LoadAssetAtPath<GameObject>(GetPrefabPath(prefabFolder, BuffDamageName));
            var attackSpeed = AssetDatabase.LoadAssetAtPath<GameObject>(GetPrefabPath(prefabFolder, BuffAttackSpeedName));
            if (damage == null || attackSpeed == null)
            {
                Debug.LogError($"[FX] {BuffDamageName} / {BuffAttackSpeedName} not found; run 'Create FX Prefabs' first.");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(heroPrefabPath);
            try
            {
                var visual = root.GetComponentInChildren<HeroVisual>(true);
                if (visual == null || visual.Overhead == null)
                {
                    Debug.LogError($"[FX] {heroPrefabPath} has no HeroVisual with Overhead; run Tools > Validate Hero Prefabs.");
                    return false;
                }

                if (visual.Overhead.Find(BuffIconsObjectName) != null)
                {
                    Debug.Log($"[FX] {heroPrefabPath} already has {BuffIconsObjectName}; not changed.");
                    return false;
                }

                var icons = new GameObject(BuffIconsObjectName);
                icons.transform.SetParent(visual.Overhead, false);
                icons.transform.localPosition = new Vector3(0f, BuffIconHeight, 0f);
                var damageIcon = (GameObject)PrefabUtility.InstantiatePrefab(damage, icons.transform);
                var attackSpeedIcon = (GameObject)PrefabUtility.InstantiatePrefab(attackSpeed, icons.transform);
                damageIcon.SetActive(false);
                attackSpeedIcon.SetActive(false);
                icons.AddComponent<HeroBuffIndicator>().Configure(damageIcon, attackSpeedIcon, BuffIconSpacing);

                PrefabUtility.SaveAsPrefabAsset(root, heroPrefabPath);
                Debug.Log($"[FX] Buff icons added above '{visual.Overhead.name}' in {heroPrefabPath}.");
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static int BuildSkillFx(string folder, MaterialCache materials)
        {
            int created = 0;
            created += BuildAreas(folder, materials);
            created += BuildConeAndLine(folder, materials);
            created += BuildZoneAndStatuses(folder, materials);
            created += BuildMeteorFall(folder, materials);
            created += BuildLevel3AndBuffs(folder, materials);
            return created;
        }

        // AreaAtPoint: built for a 1 m radius on the ground; A scales by SkillData.radius.
        // Areas are built for a 1 m radius; SkillRunner scales them by SkillData.radius. The bright parts use Glow
        // (flame_03 alone is a faint wisp), sized about twice what should show: Glow is bright on its middle ~45%.
        private static int BuildAreas(string folder, MaterialCache materials)
        {
            int created = 0;
            created += SaveLayers(folder, AreaFireName, materials, new[]
            {
                new Layer
                {
                    Name = AreaFireName, Texture = FxTexture.Glow, Additive = true, Shape = ShapeKind.DiscUp,
                    ShapeRadius = 0.6f, Speed = new Vector2(0.3f, 0.8f), Velocity = new Vector3(0f, 1f, 0f),
                    Lifetime = new Vector2(0.45f, 0.7f), Size = new Vector2(0.9f, 1.4f), Color = new Color(1f, 0.45f, 0.1f),
                    Burst = 20, Curve = SizeCurve.Shrink, MaxParticles = 24
                },
                new Layer
                {
                    Name = "Tongues", Texture = FxTexture.Flame, Additive = true, Shape = ShapeKind.DiscUp,
                    ShapeRadius = 0.7f, Velocity = new Vector3(0f, 1.6f, 0f), Lifetime = new Vector2(0.4f, 0.65f),
                    Size = new Vector2(1f, 1.5f), Color = new Color(1f, 0.75f, 0.35f), Burst = 16, Curve = SizeCurve.Shrink,
                    MaxParticles = 20
                },
                new Layer
                {
                    Name = "Sparks", Texture = FxTexture.Spark, Additive = true, Render = RenderKind.Stretched,
                    ShapeRadius = 0.3f, Speed = new Vector2(3f, 6f), Lifetime = new Vector2(0.3f, 0.55f),
                    Size = new Vector2(0.12f, 0.2f), Color = new Color(1f, 0.8f, 0.3f), Burst = 16, Gravity = 0.8f,
                    Curve = SizeCurve.Shrink, MaxParticles = 20, Offset = new Vector3(0f, 0.3f, 0f)
                },
                new Layer
                {
                    Name = "Smoke", Texture = FxTexture.Smoke, Shape = ShapeKind.DiscUp, ShapeRadius = 0.7f,
                    Velocity = new Vector3(0f, 0.7f, 0f), Lifetime = new Vector2(0.9f, 1.3f), Size = new Vector2(0.9f, 1.4f),
                    Color = new Color(0.25f, 0.22f, 0.2f, 0.7f), Burst = 10, Curve = SizeCurve.Grow, MaxParticles = 12
                },
                Flash("Flash", new Color(1f, 0.75f, 0.4f), 3f, 0.25f, new Vector3(0f, 0.4f, 0f)),
                Shockwave("Shockwave", new Color(1f, 0.55f, 0.2f, 1f), 2.4f, 0.4f)
            });

            created += SaveLayers(folder, AreaIceName, materials, new[]
            {
                new Layer
                {
                    Name = AreaIceName, Texture = FxTexture.Star, Additive = true, Shape = ShapeKind.DiscUp,
                    ShapeRadius = 0.8f, Speed = new Vector2(0.5f, 1.4f), Velocity = new Vector3(0f, 1.8f, 0f), Gravity = 1.2f,
                    Lifetime = new Vector2(0.5f, 0.85f), Size = new Vector2(0.4f, 0.7f), Color = new Color(0.75f, 0.95f, 1f),
                    Burst = 20, Curve = SizeCurve.Shrink, MaxParticles = 24
                },
                new Layer
                {
                    Name = "Frost", Texture = FxTexture.Glow, Additive = true, Render = RenderKind.Flat,
                    Lifetime = new Vector2(0.8f, 0.8f), Size = new Vector2(2.6f, 2.6f), Color = new Color(0.5f, 0.85f, 1f, 0.9f),
                    Burst = 1, Curve = SizeCurve.Grow, MaxParticles = 1, Offset = new Vector3(0f, GroundLift, 0f)
                },
                new Layer
                {
                    Name = "Mist", Texture = FxTexture.Glow, Additive = true, Shape = ShapeKind.DiscUp, ShapeRadius = 0.7f,
                    Velocity = new Vector3(0f, 0.5f, 0f), Lifetime = new Vector2(0.6f, 0.9f), Size = new Vector2(0.8f, 1.2f),
                    Color = new Color(0.6f, 0.9f, 1f, 0.7f), Burst = 12, Curve = SizeCurve.Grow, MaxParticles = 14,
                    Offset = new Vector3(0f, 0.2f, 0f)
                },
                Flash("Flash", new Color(0.7f, 0.9f, 1f), 2.6f, 0.25f, new Vector3(0f, 0.4f, 0f)),
                Shockwave("Shockwave", new Color(0.6f, 0.9f, 1f, 1f), 2.4f, 0.4f)
            });

            created += SaveLayers(folder, AreaLightningName, materials, new[]
            {
                new Layer
                {
                    Name = AreaLightningName, Texture = FxTexture.Spark, Additive = true, Render = RenderKind.Stretched,
                    ShapeRadius = 0.3f, Speed = new Vector2(5f, 9f), Lifetime = new Vector2(0.15f, 0.3f),
                    Size = new Vector2(0.2f, 0.3f), Color = new Color(0.85f, 0.85f, 1f), Burst = 24,
                    Curve = SizeCurve.Shrink, MaxParticles = 28, Offset = new Vector3(0f, 0.5f, 0f)
                },
                // Bolt from the sky: a stretched glow falling fast onto the centre, with a white core.
                new Layer
                {
                    Name = "Bolt", Texture = FxTexture.Glow, Additive = true, Render = RenderKind.Stretched,
                    Velocity = new Vector3(0f, -25f, 0f), Lifetime = new Vector2(0.16f, 0.16f), Size = new Vector2(1.4f, 1.4f),
                    Color = new Color(0.75f, 0.7f, 1f), Burst = 1, MaxParticles = 1, Offset = new Vector3(0f, 4f, 0f)
                },
                new Layer
                {
                    Name = "BoltCore", Texture = FxTexture.Glow, Additive = true, Render = RenderKind.Stretched,
                    Velocity = new Vector3(0f, -25f, 0f), Lifetime = new Vector2(0.16f, 0.16f), Size = new Vector2(0.6f, 0.6f),
                    Color = Color.white, Burst = 1, MaxParticles = 1, Offset = new Vector3(0f, 4f, 0f)
                },
                new Layer
                {
                    Name = "Glow", Texture = FxTexture.Glow, Additive = true, Render = RenderKind.Flat,
                    Lifetime = new Vector2(0.45f, 0.45f), Size = new Vector2(2.4f, 2.4f), Color = new Color(0.7f, 0.65f, 1f, 0.9f),
                    Burst = 1, Curve = SizeCurve.Shrink, MaxParticles = 1, Offset = new Vector3(0f, GroundLift, 0f)
                },
                Flash("Flash", new Color(0.85f, 0.8f, 1f), 3f, 0.2f, new Vector3(0f, 0.4f, 0f)),
                Shockwave("Shockwave", new Color(0.75f, 0.7f, 1f, 1f), 2.4f, 0.35f)
            });

            return created;
        }

        // Cone and Line start at the hero (pivot) and run along +Z for 1 m; A scales X by width and Z by length/range.
        private static int BuildConeAndLine(string folder, MaterialCache materials)
        {
            int created = 0;
            var muzzleHeight = new Vector3(0f, 0.6f, 0f);

            // 1 m along +Z with 1 m half-width at the end: a 45 degree cone; particles stop before z = 1. Glow core
            // carries the brightness, flame tongues the shape (flame_03 alone was a faint wisp).
            created += SaveLayers(folder, ConeFireName, materials, new[]
            {
                new Layer
                {
                    Name = ConeFireName, Texture = FxTexture.Glow, Additive = true, Shape = ShapeKind.ConeForward,
                    ShapeAngle = 35f, ShapeRadius = 0.05f, Duration = 0.35f, Rate = 90f, Speed = new Vector2(1.7f, 2f),
                    Lifetime = new Vector2(0.45f, 0.5f), Size = new Vector2(0.3f, 0.6f), Color = new Color(1f, 0.45f, 0.1f),
                    Curve = SizeCurve.Grow, MaxParticles = 40, Offset = muzzleHeight
                },
                new Layer
                {
                    Name = "Tongues", Texture = FxTexture.Flame, Additive = true, Shape = ShapeKind.ConeForward,
                    ShapeAngle = 40f, ShapeRadius = 0.05f, Duration = 0.35f, Rate = 70f, Speed = new Vector2(1.6f, 1.9f),
                    Lifetime = new Vector2(0.45f, 0.5f), Size = new Vector2(0.35f, 0.7f), Color = new Color(1f, 0.75f, 0.35f),
                    Curve = SizeCurve.Grow, MaxParticles = 30, Offset = muzzleHeight
                },
                new Layer
                {
                    Name = "Embers", Texture = FxTexture.Spark, Additive = true, Render = RenderKind.Stretched,
                    Shape = ShapeKind.ConeForward, ShapeAngle = 45f, ShapeRadius = 0.05f, Speed = new Vector2(1.5f, 2f),
                    Lifetime = new Vector2(0.3f, 0.5f), Size = new Vector2(0.1f, 0.16f), Color = new Color(1f, 0.8f, 0.3f),
                    Burst = 16, Curve = SizeCurve.Shrink, MaxParticles = 18, Offset = muzzleHeight
                }
            });

            created += BuildDragonLine(folder, materials, overwrite: false);
            return created;
        }

        private static int BuildZoneAndStatuses(string folder, MaterialCache materials)
        {
            int created = 0;
            var ground = new Vector3(0f, GroundLift, 0f);

            // Zone: 1 m radius around the hero; A scales by SkillData.radius and turns it off after duration.
            created += SaveLayers(folder, FrostZoneName, materials, new[]
            {
                new Layer
                {
                    Name = FrostZoneName, Texture = FxTexture.Glow, Additive = true, Render = RenderKind.Flat, Loop = true,
                    Duration = 2f, Shape = ShapeKind.DiscUp, ShapeRadius = 0.7f, Rate = 6f, Lifetime = new Vector2(1.5f, 2f),
                    Size = new Vector2(1.2f, 1.6f), Color = new Color(0.5f, 0.85f, 1f, 0.6f), MaxParticles = 14,
                    Offset = ground
                },
                new Layer
                {
                    Name = "Ring", Texture = FxTexture.Ring, Additive = true, Render = RenderKind.Flat, Loop = true,
                    Duration = 2f, Rate = 1f, Lifetime = new Vector2(2f, 2f), Size = new Vector2(2f, 2f),
                    Color = new Color(0.6f, 0.9f, 1f, 0.9f), MaxParticles = 3, Offset = ground
                },
                new Layer
                {
                    Name = "Flakes", Texture = FxTexture.Star, Additive = true, Loop = true, Duration = 2f,
                    Shape = ShapeKind.DiscUp, ShapeRadius = 1f, Velocity = new Vector3(0f, 0.5f, 0f), Rate = 16f,
                    Lifetime = new Vector2(1f, 1.5f), Size = new Vector2(0.15f, 0.25f), Color = new Color(0.85f, 0.95f, 1f),
                    Curve = SizeCurve.Shrink, MaxParticles = 30
                },
                new Layer
                {
                    Name = "Mist", Texture = FxTexture.Glow, Additive = true, Loop = true, Duration = 2f,
                    Shape = ShapeKind.DiscUp, ShapeRadius = 0.8f, Velocity = new Vector3(0f, 0.25f, 0f), Rate = 6f,
                    Lifetime = new Vector2(1.2f, 1.8f), Size = new Vector2(0.5f, 0.8f), Color = new Color(0.6f, 0.9f, 1f, 0.35f),
                    Curve = SizeCurve.Grow, MaxParticles = 14, Offset = new Vector3(0f, 0.2f, 0f)
                }
            });

            // Statuses sit on a normal enemy (root on the ground, ~1.6 m tall); A scales them up for the boss.
            // Burn simulates in world space so the flames trail behind a walking enemy.
            created += SaveLayers(folder, StatusBurnName, materials, new[]
            {
                new Layer
                {
                    Name = StatusBurnName, Texture = FxTexture.Glow, Additive = true, Loop = true, World = true,
                    Duration = 1f, ShapeRadius = 0.25f, Velocity = new Vector3(0f, 0.9f, 0f), Rate = 14f,
                    Lifetime = new Vector2(0.35f, 0.55f), Size = new Vector2(0.5f, 0.8f), Color = new Color(1f, 0.45f, 0.1f),
                    Curve = SizeCurve.Shrink, MaxParticles = 14, Offset = new Vector3(0f, HitHeight, 0f)
                },
                new Layer
                {
                    Name = "Tongues", Texture = FxTexture.Flame, Additive = true, Loop = true, World = true, Duration = 1f,
                    ShapeRadius = 0.25f, Velocity = new Vector3(0f, 1.2f, 0f), Rate = 10f, Lifetime = new Vector2(0.35f, 0.5f),
                    Size = new Vector2(0.5f, 0.8f), Color = new Color(1f, 0.75f, 0.35f), Curve = SizeCurve.Shrink,
                    MaxParticles = 10, Offset = new Vector3(0f, HitHeight, 0f)
                },
                new Layer
                {
                    Name = "Embers", Texture = FxTexture.Spark, Additive = true, Loop = true, World = true, Duration = 1f,
                    ShapeRadius = 0.3f, Velocity = new Vector3(0f, 1.2f, 0f), Rate = 6f, Lifetime = new Vector2(0.4f, 0.6f),
                    Size = new Vector2(0.06f, 0.1f), Color = new Color(1f, 0.75f, 0.3f), Curve = SizeCurve.Shrink,
                    MaxParticles = 8, Offset = new Vector3(0f, HitHeight, 0f)
                }
            });

            created += SaveLayers(folder, StatusSlowName, materials, new[]
            {
                new Layer
                {
                    Name = StatusSlowName, Texture = FxTexture.Ring, Additive = true, Render = RenderKind.Flat, Loop = true,
                    Duration = 1.5f, Rate = 1f, Lifetime = new Vector2(1.5f, 1.5f), Size = new Vector2(1.6f, 1.6f),
                    Color = new Color(0.6f, 0.9f, 1f, 0.9f), MaxParticles = 3, Offset = ground
                },
                new Layer
                {
                    Name = "Flakes", Texture = FxTexture.Star, Additive = true, Loop = true, Duration = 1f,
                    ShapeRadius = 0.4f, Gravity = 0.15f, Rate = 8f, Lifetime = new Vector2(0.8f, 1.2f),
                    Size = new Vector2(0.15f, 0.25f), Color = new Color(0.8f, 0.95f, 1f), Curve = SizeCurve.Shrink,
                    MaxParticles = 12, Offset = new Vector3(0f, 0.9f, 0f)
                },
                new Layer
                {
                    Name = "Chill", Texture = FxTexture.Glow, Additive = true, Loop = true, Duration = 1f, Rate = 3f,
                    Lifetime = new Vector2(0.8f, 0.8f), Size = new Vector2(1.3f, 1.3f), Color = new Color(0.5f, 0.85f, 1f, 0.35f),
                    MaxParticles = 4, Offset = new Vector3(0f, HitHeight, 0f)
                }
            });

            return created;
        }

        /// <summary>The hero skill effects Tools/FX/8 rebuilds in place (overwriting keeps each prefab's GUID).</summary>
        public static readonly string[] HeroSkillFxNames =
        {
            AreaFireName, AreaIceName, AreaLightningName, ConeFireName, FrostZoneName, StatusBurnName, StatusSlowName,
            HitFireName, HitIceName, HitLightningName
        };

        [MenuItem("Tools/FX/8. Rebuild Hero Skill FX (overwrite)")]
        public static void RebuildHeroSkillFxFromMenu()
        {
            if (Shader.Find(ParticleShader) == null)
            {
                Debug.LogError("[FX] URP particle shader not found; hero skill FX not rebuilt.");
                return;
            }

            var materials = new MaterialCache(MaterialFolder, TextureFolder);
            RebuildNames.Clear();
            foreach (string name in HeroSkillFxNames) RebuildNames.Add(name);
            try
            {
                BuildAreas(PrefabFolder, materials);
                BuildConeAndLine(PrefabFolder, materials);
                BuildZoneAndStatuses(PrefabFolder, materials);
                BuildOneShots(PrefabFolder, materials);
            }
            finally
            {
                RebuildNames.Clear();
            }

            BuildDragonLine(PrefabFolder, materials, overwrite: true);
            int boosted = BoostProjectileHeads(PrefabFolder);
            AssetDatabase.SaveAssets();
            int fixedRefs = FixSkillVfxReferences();
            Debug.Log($"[FX] Hero skill FX rebuilt; {boosted} projectile(s) boosted, {fixedRefs} VFX reference(s) re-pointed.");
        }

        /// <summary>
        /// Projectiles are Variants that hero prefabs reference, so they are edited in place (not rebuilt): head and
        /// trail sizes follow ProjectileHeadSizes. Returns how many changed.
        /// </summary>
        public static int BoostProjectileHeads(string folder)
        {
            int changed = 0;
            for (int i = 0; i < ProjectileNames.Length; i++)
            {
                string path = GetPrefabPath(folder, ProjectileNames[i]);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Transform head = root.transform.Find("Head");
                    Transform trail = root.transform.Find("Trail");
                    if (head == null || trail == null) continue;
                    float size = ProjectileHeadSizes[i];
                    ParticleSystem.MainModule headMain = head.GetComponent<ParticleSystem>().main;
                    headMain.startSize = size;
                    ParticleSystem.MainModule trailMain = trail.GetComponent<ParticleSystem>().main;
                    trailMain.startSize = size * 0.7f;
                    trailMain.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.35f);
                    ParticleSystem.EmissionModule emission = trail.GetComponent<ParticleSystem>().emission;
                    emission.rateOverDistance = 30f;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changed++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return changed;
        }

        [MenuItem("Tools/FX/9. Fix SkillData VFX References")]
        public static void FixSkillVfxReferencesFromMenu() =>
            Debug.Log($"[FX] {FixSkillVfxReferences()} VFX reference(s) re-pointed to their prefab root.");

        /// <summary>
        /// SkillData.vfx / StatusEffectData.vfx must reference a prefab's root GameObject: SkillRunner and the status
        /// controller instantiate exactly that object, so a child (left behind when a rebuild renumbered the prefab)
        /// plays one layer only, e.g. just the shockwave ring. Returns how many references were fixed.
        /// </summary>
        public static int FixSkillVfxReferences()
        {
            int fixedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:SkillData t:StatusEffectData"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadMainAssetAtPath(path) as ScriptableObject;
                if (data == null) continue;
                var serialized = new SerializedObject(data);
                SerializedProperty vfx = serialized.FindProperty("vfx");
                if (vfx == null) continue;

                // A child that still exists → its root; a dangling id (the child was renumbered) → the prefab the
                // asset file still names by GUID.
                var current = vfx.objectReferenceValue as GameObject;
                GameObject root = current != null ? current.transform.root.gameObject : PrefabNamedIn(path);
                if (root == null || root == current) continue;
                vfx.objectReferenceValue = root;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                fixedCount++;
            }

            if (fixedCount > 0) AssetDatabase.SaveAssets();
            return fixedCount;
        }

        private static GameObject PrefabNamedIn(string assetPath)
        {
            Match match = Regex.Match(File.ReadAllText(assetPath), @"vfx: \{fileID: -?[1-9]\d*, guid: (\w+)");
            if (!match.Success) return null;
            return AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(match.Groups[1].Value));
        }

        [MenuItem("Tools/FX/7. Rebuild Dragon Line (overwrite)")]
        public static void RebuildDragonLineFromMenu()
        {
            if (Shader.Find(ParticleShader) == null)
            {
                Debug.LogError("[FX] URP particle shader not found; Dragon Line not rebuilt.");
                return;
            }

            BuildDragonLine(PrefabFolder, new MaterialCache(MaterialFolder, TextureFolder), overwrite: true);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FX] {DragonLineName} rebuilt in {PrefabFolder}.");
        }

        // Long Vuong's Ultimate: a Zone thrown onto the aim point (SkillData aimMode GroundPoint). SkillRunner places the
        // root at the hero, facing the aim point, scaled (1, 1, throw distance), and plays it when R starts the cast, the
        // same frame the Ultimate clip starts. Prefab space: thrower at z = 0, field centre at z = 1, y in metres.
        // Three beats follow LongVuong_Ultimate (measured from the clip: hands rise 0.3-0.6 s, held overhead at 2.6 m
        // until 1.1 s, thrown forward 1.1-1.4 s): the fireball gathers above the raised hands, is thrown at
        // DragonReleaseSeconds, lands at castDelay (blast), then the circle burns for the field's duration.
        public const string DragonUltimatePath = "Assets/_Project/Data/Skills/hero_long_vuong_ultimate.asset";
        /// <summary>Size multiplier of the fireball (charge, halo, flames, sparks, thrown ball and trail).</summary>
        public const float DragonFireballScale = 2f;
        /// <summary>Centre of the charging fireball: above the raised hands (2.6 m), lifted with the ball's size so the
        /// hands stay at its lower edge.</summary>
        public const float DragonChargeHeight = 2.6f + 0.35f * DragonFireballScale;
        /// <summary>The fireball starts to gather as the hands pass the shoulders.</summary>
        public const float DragonChargeStartSeconds = 0.35f;
        /// <summary>The throw: the hands leave the overhead pose. castDelay - this = flight time.</summary>
        public const float DragonReleaseSeconds = 1.15f;
        private const float DragonMinFlight = 0.2f;
        private const float DragonBallSize = 1.5f * DragonFireballScale;
        // Root loop length: one throw per cast. SkillRunner releases the effect after castDelay + duration.
        private const float DragonLoopSeconds = 10f;

        private static int BuildDragonLine(string folder, MaterialCache materials, bool overwrite)
        {
            string path = GetPrefabPath(folder, DragonLineName);
            if (!overwrite && Exists(path)) return 0;

            // Land time and burn radius come from the Ultimate itself, so the effect follows a balance change on rebuild.
            var ultimate = AssetDatabase.LoadAssetAtPath<FateBastion.Skills.SkillData>(DragonUltimatePath);
            float land = ultimate != null && ultimate.castDelay > 0f ? ultimate.castDelay : 1.6f;
            float radius = ultimate != null && ultimate.radius > 0f ? ultimate.radius : 4f;
            if (ultimate == null) Debug.LogWarning($"[FX] {DragonUltimatePath} not found; Dragon Line uses 1.6 s / 4 m.");
            float release = Mathf.Min(DragonReleaseSeconds, land - DragonMinFlight);
            if (release < DragonReleaseSeconds)
                Debug.LogWarning($"[FX] castDelay {land} s is too short for the throw at {DragonReleaseSeconds} s; released early.");
            float flight = land - release;
            float charge = Mathf.Max(0.1f, release - DragonChargeStartSeconds);
            float chargeStart = release - charge;

            var chargePoint = new Vector3(0f, DragonChargeHeight, 0f);
            var landing = new Vector3(0f, 0.3f, 1f);
            var velocity = (landing - chargePoint) / flight;
            var centre = new Vector3(0f, GroundLift, 1f);
            var burnScale = Vector3.one * radius;
            var root = new GameObject(DragonLineName);
            try
            {
                // The thrown fireball, born where the charged ball is at the release. Root scale is (1, 1, throw
                // distance): its local path z 0 -> 1 ends on the aim point and the billboard keeps its size.
                ConfigureLayer(root, new Layer
                {
                    Name = DragonLineName, Texture = FxTexture.Glow, Additive = true, Velocity = velocity,
                    Lifetime = new Vector2(flight, flight), Size = new Vector2(DragonBallSize, DragonBallSize),
                    Color = new Color(1f, 0.85f, 0.45f), Burst = 1, MaxParticles = 1, NoFade = true, Loop = true,
                    Offset = chargePoint, Duration = DragonLoopSeconds, StartDelay = release
                }, materials, isRoot: true);
                var fireball = root.GetComponent<ParticleSystem>();

                // Charge above the raised hands (z = 0, so the throw scale does not move it; Local scaling keeps the
                // particles round). The ball grows from a spark to full size by the release, fire licks around it and
                // sparks are drawn into it.
                var core = AddDragonLayer(root.transform, new Layer
                {
                    Name = "ChargeCore", Texture = FxTexture.Glow, Additive = true, LocalScaling = true, Loop = true,
                    Duration = DragonLoopSeconds, StartDelay = chargeStart, Burst = 1, NoFade = true,
                    Lifetime = new Vector2(charge, charge), Size = new Vector2(DragonBallSize, DragonBallSize),
                    Color = new Color(1f, 0.85f, 0.45f), Curve = SizeCurve.Grow, MaxParticles = 1, Offset = chargePoint
                }, materials, Vector3.one);
                SetGrowFromSpark(core);
                var halo = AddDragonLayer(root.transform, new Layer
                {
                    Name = "ChargeHalo", Texture = FxTexture.Glow, Additive = true, LocalScaling = true, Loop = true,
                    Duration = DragonLoopSeconds, StartDelay = chargeStart, Burst = 1, NoFade = true,
                    Lifetime = new Vector2(charge, charge), Size = new Vector2(2.8f, 2.8f) * DragonFireballScale,
                    Color = new Color(1f, 0.4f, 0.08f, 0.45f), Curve = SizeCurve.Grow, MaxParticles = 1,
                    Offset = chargePoint
                }, materials, Vector3.one);
                SetGrowFromSpark(halo);
                // Looping like every layer here (one loop per cast), but emitting only while charging: burst cycles
                // instead of a rate, so nothing is left over the hero once the ball is thrown.
                var flames = AddDragonLayer(root.transform, new Layer
                {
                    Name = "ChargeFlames", Texture = FxTexture.Flame, Additive = true, LocalScaling = true, Loop = true,
                    Duration = DragonLoopSeconds, StartDelay = chargeStart, ShapeRadius = 0.35f * DragonFireballScale,
                    Speed = new Vector2(0.4f, 0.8f) * DragonFireballScale, Lifetime = new Vector2(0.3f, 0.45f),
                    Size = new Vector2(0.55f, 0.85f) * DragonFireballScale,
                    Color = new Color(1f, 0.55f, 0.15f), Curve = SizeCurve.Shrink, MaxParticles = 20,
                    Offset = chargePoint
                }, materials, Vector3.one);
                var sparks = AddDragonLayer(root.transform, new Layer
                {
                    Name = "ChargeSparks", Texture = FxTexture.Spark, Additive = true, Render = RenderKind.Stretched,
                    LocalScaling = true, Loop = true, Duration = DragonLoopSeconds, StartDelay = chargeStart,
                    ShapeRadius = 1.5f * DragonFireballScale,
                    Speed = new Vector2(-4.5f, -3.5f) * DragonFireballScale, Lifetime = new Vector2(0.3f, 0.35f),
                    Size = new Vector2(0.05f, 0.08f) * DragonFireballScale,
                    Color = new Color(1f, 0.8f, 0.35f), MaxParticles = 20, Offset = chargePoint
                }, materials, Vector3.one);
                ParticleSystem.ShapeModule sparkShape = sparks.shape;
                sparkShape.radiusThickness = 0f; // From the sphere's surface inwards: they converge on the ball.
                EmitDuring(flames, charge, 2, 0.055f);  // ~36 a second
                EmitDuring(sparks, charge, 2, 0.045f);  // ~45 a second

                // Trail: Birth sub-emitters, world space so the flames and smoke stay behind the ball.
                var trail = AddDragonLayer(root.transform, new Layer
                {
                    Name = "FireballTrail", Texture = FxTexture.Glow, Additive = true, World = true, ShapeScaling = true,
                    Loop = true, Duration = flight, Rate = 40f, ShapeRadius = 0.15f * DragonFireballScale,
                    Lifetime = new Vector2(0.2f, 0.3f), Size = new Vector2(0.7f, 1f) * DragonFireballScale, Color = new Color(1f, 0.5f, 0.12f), Curve = SizeCurve.Shrink,
                    MaxParticles = 30
                }, materials, Vector3.one);
                var smokeTrail = AddDragonLayer(root.transform, new Layer
                {
                    Name = "SmokeTrail", Texture = FxTexture.Smoke, World = true, ShapeScaling = true, Loop = true,
                    Duration = flight, Rate = 18f, ShapeRadius = 0.2f * DragonFireballScale,
                    Lifetime = new Vector2(0.5f, 0.7f), Size = new Vector2(0.6f, 0.9f) * DragonFireballScale, Color = new Color(0.2f, 0.14f, 0.1f, 0.45f), Curve = SizeCurve.Grow,
                    MaxParticles = 30
                }, materials, Vector3.one);
                ParticleSystem.SubEmittersModule subEmitters = fireball.subEmitters;
                subEmitters.enabled = true;
                subEmitters.AddSubEmitter(trail, ParticleSystemSubEmitterType.Birth, ParticleSystemSubEmitterProperties.InheritNothing);
                subEmitters.AddSubEmitter(smokeTrail, ParticleSystemSubEmitterType.Birth, ParticleSystemSubEmitterProperties.InheritNothing);

                // Landing blast at the centre, timed to the end of the flight (one burst per cast: long loop).
                AddDragonLayer(root.transform, new Layer
                {
                    Name = "ImpactFlash", Texture = FxTexture.Glow, Additive = true, Render = RenderKind.Billboard,
                    LocalScaling = true, Loop = true, Duration = DragonLoopSeconds, StartDelay = land, Burst = 1,
                    Lifetime = new Vector2(0.35f, 0.35f), Size = new Vector2(2.5f, 2.5f),
                    Color = new Color(1f, 0.65f, 0.25f, 1f), Curve = SizeCurve.Grow, MaxParticles = 1,
                    Offset = centre + new Vector3(0f, 0.5f, 0f)
                }, materials, burnScale);
                AddDragonLayer(root.transform, new Layer
                {
                    Name = "Impact", Texture = FxTexture.Glow, Additive = true, LocalScaling = true, Loop = true,
                    Duration = DragonLoopSeconds, StartDelay = land, Burst = 30, ShapeRadius = 0.2f,
                    Speed = new Vector2(1f, 2f), Lifetime = new Vector2(0.4f, 0.7f), Size = new Vector2(0.5f, 0.9f),
                    Color = new Color(1f, 0.55f, 0.15f), Curve = SizeCurve.Shrink, MaxParticles = 30,
                    Offset = centre + new Vector3(0f, 0.3f, 0f)
                }, materials, burnScale);

                // The burning circle at the field centre (z = 1), built for radius 1 and scaled by its own transform to
                // the Ultimate's radius (Local scaling ignores the root's non-uniform throw scale). Starts on impact.
                // Max 40 particles a layer (FxPrefabBuilderTests): big particles cover the circle instead of many.
                AddDragonLayer(root.transform, new Layer
                {
                    Name = "Flames", Texture = FxTexture.Glow, Additive = true, Loop = true, LocalScaling = true,
                    Duration = 1f, StartDelay = land, Shape = ShapeKind.DiscUp, ShapeRadius = 1f,
                    Velocity = new Vector3(0f, 0.4f, 0f), Rate = 50f, Lifetime = new Vector2(0.55f, 0.8f),
                    Size = new Vector2(0.65f, 0.9f), Color = new Color(1f, 0.42f, 0.08f), Curve = SizeCurve.Pulse,
                    MaxParticles = 40, Offset = centre
                }, materials, burnScale);
                AddDragonLayer(root.transform, new Layer
                {
                    Name = "FlameTongues", Texture = FxTexture.Flame, Additive = true, Loop = true, LocalScaling = true,
                    Duration = 1f, StartDelay = land, Shape = ShapeKind.DiscUp, ShapeRadius = 0.9f,
                    Velocity = new Vector3(0f, 0.6f, 0f), Rate = 50f, Lifetime = new Vector2(0.5f, 0.75f),
                    Size = new Vector2(0.75f, 1.05f), Color = new Color(1f, 0.75f, 0.35f), Curve = SizeCurve.Pulse,
                    MaxParticles = 40, Offset = centre
                }, materials, burnScale);
                AddDragonLayer(root.transform, new Layer
                {
                    Name = "Glow", Texture = FxTexture.Glow, Additive = true, Render = RenderKind.Flat, Loop = true,
                    LocalScaling = true, Duration = 1f, StartDelay = land, Shape = ShapeKind.DiscUp, ShapeRadius = 0.6f,
                    Rate = 16f, Lifetime = new Vector2(0.9f, 1.1f), Size = new Vector2(1.5f, 2f),
                    Color = new Color(1f, 0.35f, 0.05f, 0.9f), MaxParticles = 20, Offset = centre
                }, materials, burnScale);
                AddDragonLayer(root.transform, new Layer
                {
                    Name = "Embers", Texture = FxTexture.Spark, Additive = true, Render = RenderKind.Stretched, Loop = true,
                    LocalScaling = true, Duration = 1f, StartDelay = land, Shape = ShapeKind.DiscUp, ShapeRadius = 1f,
                    Velocity = new Vector3(0f, 0.9f, 0f), Rate = 45f, Lifetime = new Vector2(0.5f, 0.85f),
                    Size = new Vector2(0.03f, 0.05f), Color = new Color(1f, 0.85f, 0.35f), Curve = SizeCurve.Shrink,
                    MaxParticles = 40, Offset = centre
                }, materials, burnScale);
                AddDragonLayer(root.transform, new Layer
                {
                    Name = "Smoke", Texture = FxTexture.Smoke, Loop = true, LocalScaling = true, Duration = 1f,
                    StartDelay = land, Shape = ShapeKind.DiscUp, ShapeRadius = 0.8f,
                    Velocity = new Vector3(0f, 0.35f, 0f), Rate = 16f, Lifetime = new Vector2(1.4f, 2f),
                    Size = new Vector2(0.75f, 1.1f), Color = new Color(0.16f, 0.12f, 0.09f, 0.55f), Curve = SizeCurve.Grow,
                    MaxParticles = 32, Offset = centre + new Vector3(0f, 1.5f, 0f)
                }, materials, burnScale);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                return 1;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // Burst cycles from the start of the loop for `seconds` (after the layer's start delay), then nothing.
        private static void EmitDuring(ParticleSystem system, float seconds, short count, float interval)
        {
            int cycles = Mathf.Max(1, Mathf.FloorToInt(seconds / interval));
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count, count, cycles, interval) });
        }

        // Size over lifetime 0.08 -> 1, eased: the charging ball starts as a spark in the hands.
        private static void SetGrowFromSpark(ParticleSystem system)
        {
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.08f, 1f, 1f));
        }

        private static ParticleSystem AddDragonLayer(Transform parent, Layer layer, MaterialCache materials, Vector3 scale)
        {
            AddLayer(parent, layer, materials);
            Transform child = parent.Find(layer.Name);
            child.localScale = scale;
            return child.GetComponent<ParticleSystem>();
        }

        [MenuItem("Tools/FX/6. Rebuild Meteor Fall (overwrite)")]
        public static void RebuildMeteorFallFromMenu() => RebuildMeteorFall(PrefabFolder, MaterialFolder, TextureFolder);

        /// <summary>
        /// Rebuilds FX_Meteor_Fall in place even if it exists. Overwriting the same path keeps the prefab GUID, so the
        /// reference in Player.prefab (MeteorAimIndicator._fallFxPrefab) stays valid. Returns 1, or 0 when URP is missing.
        /// </summary>
        public static int RebuildMeteorFall(string prefabFolder, string materialFolder, string textureFolder)
        {
            if (Shader.Find(ParticleShader) == null || Shader.Find(ParticleLitShader) == null)
            {
                Debug.LogError("[FX] URP particle shaders not found; Meteor Fall not rebuilt.");
                return 0;
            }

            int built = BuildMeteorFall(prefabFolder, new MaterialCache(materialFolder, textureFolder), overwrite: true);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FX] {MeteorFallName} rebuilt in {prefabFolder}.");
            return built;
        }

        private static int BuildMeteorFall(string folder, MaterialCache materials) =>
            BuildMeteorFall(folder, materials, overwrite: false);

        // The shadow on the ground is MeteorAimFX/ImpactMarker (already shown while falling); this is the meteor itself:
        // a tumbling rock (lit mesh particle) whose fire, glow and smoke follow it as Birth sub-emitters.
        // Built for a 1 m blast radius: scaled x4 it falls from 20 m and lands when MeteorAbility explodes.
        private static int BuildMeteorFall(string folder, MaterialCache materials, bool overwrite)
        {
            string path = GetPrefabPath(folder, MeteorFallName);
            if (!overwrite && Exists(path)) return 0;

            var start = new Vector3(0f, MeteorFallHeight, 0f);
            var fall = new Vector3(0f, -MeteorFallHeight / MeteorFallSeconds, 0f);
            var lifetime = new Vector2(MeteorFallSeconds, MeteorFallSeconds);
            var root = new GameObject(MeteorFallName);
            try
            {
                ConfigureLayer(root, new Layer
                {
                    // Texture/blend are placeholders (an existing material); MakeTumblingRock swaps in the rock mesh.
                    Name = MeteorFallName, Texture = FxTexture.Glow, Additive = true, Velocity = fall, Lifetime = lifetime,
                    Size = new Vector2(0.7f, 0.7f), Color = Color.white, Burst = 1, MaxParticles = 1, NoFade = true,
                    Offset = start
                }, materials, isRoot: true);
                var rock = root.GetComponent<ParticleSystem>();
                MakeTumblingRock(rock, materials);

                // Sub-emitters spawn at the rock while it lives; world space so the trail stays behind it.
                AddLayer(root.transform, new Layer
                {
                    Name = "FireTrail", Texture = FxTexture.Flame, Additive = true, World = true,
                    Duration = MeteorFallSeconds, Rate = 70f, ShapeRadius = 0.15f, Speed = new Vector2(0f, 0.3f),
                    Lifetime = new Vector2(0.2f, 0.35f), Size = new Vector2(0.5f, 0.9f), Color = new Color(1f, 0.55f, 0.15f),
                    Curve = SizeCurve.Shrink, MaxParticles = 40
                }, materials);
                AddLayer(root.transform, new Layer
                {
                    Name = "SmokeTrail", Texture = FxTexture.Smoke, World = true, Duration = MeteorFallSeconds, Rate = 30f,
                    ShapeRadius = 0.2f, Lifetime = new Vector2(0.5f, 0.8f), Size = new Vector2(0.5f, 0.9f),
                    Color = new Color(0.15f, 0.12f, 0.1f, 0.7f), Curve = SizeCurve.Grow, MaxParticles = 30
                }, materials);
                AddLayer(root.transform, new Layer
                {
                    Name = "Glow", Texture = FxTexture.Glow, Additive = true, World = true, Duration = MeteorFallSeconds,
                    Rate = 40f, Lifetime = new Vector2(0.08f, 0.1f), Size = new Vector2(1.6f, 1.8f),
                    Color = new Color(1f, 0.5f, 0.15f, 0.8f), MaxParticles = 6
                }, materials);

                ParticleSystem.SubEmittersModule subEmitters = rock.subEmitters;
                subEmitters.enabled = true;
                foreach (Transform child in root.transform)
                {
                    subEmitters.AddSubEmitter(child.GetComponent<ParticleSystem>(), ParticleSystemSubEmitterType.Birth,
                        ParticleSystemSubEmitterProperties.InheritNothing);
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
                return 1;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Turns the root layer into a lit rock mesh that spins on all three axes while it falls.</summary>
        private static void MakeTumblingRock(ParticleSystem rock, MaterialCache materials)
        {
            ParticleSystem.MainModule main = rock.main;
            main.startRotation3D = true;
            var anyAngle = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationX = anyAngle;
            main.startRotationY = anyAngle;
            main.startRotationZ = anyAngle;

            ParticleSystem.RotationOverLifetimeModule spin = rock.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-5f, 5f);
            spin.y = new ParticleSystem.MinMaxCurve(-5f, 5f);
            spin.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

            string meshFolder = materials.Folder.Replace("/Materials", "/Meshes");
            var renderer = rock.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = LoadOrCreateRockMesh(meshFolder);
            renderer.sharedMaterial = LoadOrCreateRockMaterial(materials.Folder);
            renderer.alignment = ParticleSystemRenderSpace.Local;
        }

        private static Mesh LoadOrCreateRockMesh(string folder)
        {
            string path = $"{folder}/{MeteorRockMeshName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                // Rewrite in place: same asset and GUID, so prefabs keep their reference, but a fixed builder takes effect.
                Mesh fresh = BuildRockMesh();
                existing.Clear();
                existing.vertices = fresh.vertices;
                existing.triangles = fresh.triangles;
                existing.normals = fresh.normals;
                existing.RecalculateBounds();
                Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetFolderUtility.EnsureFolder(folder);
            Mesh mesh = BuildRockMesh();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>
        /// Low-poly boulder about 1 m across: an icosphere subdivided once, each corner pushed in or out a little, with
        /// unshared vertices so every face is flat-shaded. Fixed seed, so a rebuild gives the same rock.
        /// </summary>
        private static Mesh BuildRockMesh()
        {
            const float radius = 0.5f;
            const float jitter = 0.18f;
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var corners = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };

            // One subdivision: each triangle becomes four, midpoints shared through the cache.
            var midpoints = new Dictionary<long, int>();
            var subdivided = new List<int>(faces.Length * 4);
            for (int i = 0; i < faces.Length; i += 3)
            {
                int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                int ab = Midpoint(corners, midpoints, a, b);
                int bc = Midpoint(corners, midpoints, b, c);
                int ca = Midpoint(corners, midpoints, c, a);
                subdivided.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }

            var random = new System.Random(20261031);
            for (int i = 0; i < corners.Count; i++)
            {
                float scale = radius * (1f + jitter * ((float)random.NextDouble() * 2f - 1f));
                corners[i] = corners[i].normalized * scale;
            }

            // The face list already winds clockwise seen from outside, which is Unity's front face: keep a, b, c.
            // (Swapping to b, a, c turned the normals inward, Unity culled the outside and the rock vanished.)
            var vertices = new Vector3[subdivided.Count];
            var triangles = new int[subdivided.Count];
            for (int i = 0; i < subdivided.Count; i += 3)
            {
                vertices[i] = corners[subdivided[i]];
                vertices[i + 1] = corners[subdivided[i + 1]];
                vertices[i + 2] = corners[subdivided[i + 2]];
                triangles[i] = i;
                triangles[i + 1] = i + 1;
                triangles[i + 2] = i + 2;
            }

            var mesh = new Mesh { name = MeteorRockMeshName, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int Midpoint(List<Vector3> corners, Dictionary<long, int> cache, int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int index)) return index;

            corners.Add((corners[a] + corners[b]) * 0.5f);
            index = corners.Count - 1;
            cache.Add(key, index);
            return index;
        }

        /// <summary>Opaque lit rock: dark brown, lit by the scene's sun, with a hot red-orange glow (emission).</summary>
        private static Material LoadOrCreateRockMaterial(string folder)
        {
            string path = $"{folder}/{MeteorRockMaterialName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var material = new Material(Shader.Find(ParticleLitShader)) { name = MeteorRockMaterialName };
            material.SetFloat("_Surface", 0f); // Opaque
            material.SetColor("_BaseColor", new Color(0.32f, 0.2f, 0.14f));
            material.SetFloat("_Smoothness", 0.1f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.55f, 0.15f, 0.03f));
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static int BuildLevel3AndBuffs(string folder, MaterialCache materials)
        {
            var gold = new Color(1f, 0.85f, 0.3f);
            int created = SaveLayers(folder, HeroLevel3Name, materials, new[]
            {
                new Layer
                {
                    Name = HeroLevel3Name, Texture = FxTexture.Glow, Additive = true, Loop = true, Duration = 2f,
                    Shape = ShapeKind.DiscUp, ShapeRadius = 0.5f, Velocity = new Vector3(0f, 1f, 0f), Rate = 8f,
                    Lifetime = new Vector2(1f, 1.4f), Size = new Vector2(0.08f, 0.14f), Color = gold,
                    Curve = SizeCurve.Shrink, MaxParticles = 14
                },
                new Layer
                {
                    Name = "Beam", Texture = FxTexture.Glow, Additive = true, Render = RenderKind.Stretched, Loop = true,
                    Duration = 2f, Shape = ShapeKind.DiscUp, ShapeRadius = 0.3f, Velocity = new Vector3(0f, 1.5f, 0f),
                    Rate = 1.5f, Lifetime = new Vector2(1f, 1f), Size = new Vector2(0.5f, 0.5f),
                    Color = new Color(1f, 0.8f, 0.3f, 0.5f), MaxParticles = 4
                },
                new Layer
                {
                    Name = "Sparkle", Texture = FxTexture.Star, Additive = true, Loop = true, Duration = 2f,
                    ShapeRadius = 0.4f, Rate = 3f, Lifetime = new Vector2(0.6f, 0.6f), Size = new Vector2(0.15f, 0.25f),
                    Color = gold, Curve = SizeCurve.Shrink, MaxParticles = 4, Offset = new Vector3(0f, 1f, 0f)
                }
            });

            created += SaveLayers(folder, BuffDamageName, materials, new[] { BuffIcon(BuffDamageName, FxTexture.IconDamage, new Color(1f, 0.3f, 0.25f)) });
            created += SaveLayers(folder, BuffAttackSpeedName, materials, new[] { BuffIcon(BuffAttackSpeedName, FxTexture.IconAttackSpeed, new Color(1f, 0.85f, 0.2f)) });
            return created;
        }

        // One upright icon that is always there: a new particle is born each 1 s cycle and lives slightly longer, so
        // there is never a frame without one (Max 2 lets the short overlap through).
        private static Layer BuffIcon(string layerName, FxTexture icon, Color color) => new Layer
        {
            Name = layerName, Texture = icon, Loop = true, Duration = 1f, Burst = 1, Lifetime = new Vector2(1.02f, 1.02f),
            Size = new Vector2(0.35f, 0.35f), Color = color, FixedRotation = true, NoFade = true, Curve = SizeCurve.Pulse,
            MaxParticles = 2
        };
    }
}
