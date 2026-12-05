using System.Collections.Generic;
using UnityEditor;
using FateBastion.Core;
using FateBastion.Heroes;
using FateBastion.Skills;

namespace FateBastion.Editor.Import
{
    /// <summary>
    /// heroes.csv to HeroData "&lt;id&gt;" plus the passive SkillData "&lt;id&gt;_passive" (S0 mapping table).
    /// Columns id..range go to HeroData; areaRadius becomes passive.radius; buffType other than None makes the
    /// passive a Buff with buffValue and buffRadius; notes becomes passive.description (hero info panel). calc_* columns
    /// are ignored.
    /// </summary>
    public static class HeroCsvImporter
    {
        public const string PassiveSuffix = "_passive";

        public static void Import(CsvTable table, BalanceImportRequest request, BalanceImportReport report)
        {
            const string file = "heroes.csv";
            var seenIds = new List<string>(table.Rows.Count);

            foreach (CsvRow row in table.Rows)
            {
                if (!row.TryGetString("id", out string id))
                {
                    report.AddError(file, row.LineNumber, "column 'id' is missing or empty; row skipped.");
                    continue;
                }

                if (!row.TryGetString("displayName", out string displayName))
                {
                    report.AddError(file, row.LineNumber, "column 'displayName' is missing or empty; row skipped.");
                    continue;
                }

                if (!row.TryGetEnum("rarity", out Rarity rarity)
                    || !row.TryGetEnum("element", out Element element)
                    || !row.TryGetEnum("role", out Role role)
                    || !row.TryGetEnum("damageType", out DamageType damageType)
                    || !row.TryGetEnum("attackType", out AttackType attackType)
                    || !row.TryGetEnum("buffType", out BuffType buffType))
                {
                    report.AddError(file, row.LineNumber,
                        $"hero '{id}' has an unknown value in rarity/element/role/damageType/attackType/buffType; row skipped.");
                    continue;
                }

                if (!row.TryGetFloat("damage", out float damage)
                    || !row.TryGetFloat("attacksPerSecond", out float attacksPerSecond)
                    || !row.TryGetFloat("range", out float range)
                    || !row.TryGetFloat("areaRadius", out float areaRadius)
                    || !row.TryGetFloat("buffValue", out float buffValue)
                    || !row.TryGetFloat("buffRadius", out float buffRadius))
                {
                    report.AddError(file, row.LineNumber,
                        $"hero '{id}' has a number that cannot be parsed in damage/attacksPerSecond/range/areaRadius/buffValue/buffRadius; row skipped.");
                    continue;
                }

                // Optional: the skill text shown in the hero info panel (S10).
                string notes = row.TryGetString("notes", out string n) ? n.Trim() : string.Empty;

                SkillData passive = ImportPassive(request, report, id, displayName, damageType, attackType,
                    areaRadius, buffType, buffValue, buffRadius, notes);

                var hero = AssetFolderUtility.LoadOrCreate<HeroData>(request.HeroesFolder, id, out bool created);
                hero.id = id;
                hero.displayName = displayName;
                hero.rarity = rarity;
                hero.element = element;
                hero.role = role;
                hero.damageType = damageType;
                hero.attackType = attackType;
                hero.damage = damage;
                hero.attacksPerSecond = attacksPerSecond;
                hero.range = range;
                // Optional columns (Thương nhân): an empty cell or a missing column means none / rarity limit.
                hero.goldPerWave = ParseGoldPerWave(row, file, id, report);
                hero.maxPlaced = row.TryGetInt("maxPlaced", out int maxPlaced) && maxPlaced > 0 ? maxPlaced : 0;

                // The passive is created by this importer, so linking it is safe; icon, prefab and
                // ultimateSkill are assigned by hand and must never be touched here.
                hero.passiveSkill = passive;

                EditorUtility.SetDirty(hero);
                if (created)
                {
                    report.HeroesCreated++;
                }
                else
                {
                    report.HeroesUpdated++;
                }

                seenIds.Add(id);
            }

            WarnAboutOrphans(request, report, seenIds);
        }

        /// <summary>"40/70/110" → {40, 70, 110} (one value per level). Empty or "0" → no gold.</summary>
        public static int[] ParseGoldPerWave(string cell)
        {
            if (string.IsNullOrWhiteSpace(cell)) return new int[0];

            string[] parts = cell.Split('/');
            var values = new int[parts.Length];
            bool any = false;
            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i].Trim(), System.Globalization.NumberStyles.Integer,
                        System.Globalization.CultureInfo.InvariantCulture, out values[i]) || values[i] < 0)
                {
                    return null;
                }

                any |= values[i] > 0;
            }

            return any ? values : new int[0];
        }

        private static int[] ParseGoldPerWave(CsvRow row, string file, string id, BalanceImportReport report)
        {
            row.TryGetString("goldPerWave", out string cell);
            int[] values = ParseGoldPerWave(cell);
            if (values != null) return values;

            report.AddError(file, row.LineNumber, $"hero '{id}': goldPerWave '{cell}' must be whole numbers ≥ 0 split by '/' (e.g. 40/70/110); set to none.");
            return new int[0];
        }

        private static SkillData ImportPassive(BalanceImportRequest request, BalanceImportReport report,
            string heroId, string heroName, DamageType damageType, AttackType attackType,
            float areaRadius, BuffType buffType, float buffValue, float buffRadius, string notes)
        {
            string assetName = heroId + PassiveSuffix;
            var passive = AssetFolderUtility.LoadOrCreate<SkillData>(request.SkillsFolder, assetName, out bool created);

            passive.id = assetName;
            passive.displayName = heroName;
            passive.description = notes;
            passive.damageType = damageType;
            passive.aimMode = AimMode.Auto;
            passive.radius = areaRadius;
            passive.buffType = buffType;
            passive.buffValue = buffValue;
            passive.buffRadius = buffRadius;

            if (buffType != BuffType.None)
            {
                passive.kind = SkillKind.Buff;
                passive.trigger = PassiveTrigger.Aura;
            }
            else
            {
                // ASSUMPTION (Q3): the CSV has no kind column, so a non-buff passive takes its kind from
                // attackType and fires on every basic attack.
                passive.kind = KindFromAttackType(attackType);

                // trigger, nthHit and damageMultiplier are not in the CSV: they are set by hand on the asset
                // (e.g. Chiến binh Sấm: every 3rd hit ×2, GDD 6) and kept on re-import, like prefab/icon.
                // Defaults only for a new asset, or one that was a Buff before (Aura/None is wrong for a hit).
                if (created || passive.trigger == PassiveTrigger.Aura || passive.trigger == PassiveTrigger.None)
                {
                    passive.trigger = PassiveTrigger.OnEveryHit;
                    passive.nthHit = 1;
                    passive.damageMultiplier = 1f;
                }
            }

            if (passive.kind == SkillKind.Buff) passive.damageMultiplier = 1f;

            EditorUtility.SetDirty(passive);
            if (created)
            {
                report.SkillsCreated++;
            }
            else
            {
                report.SkillsUpdated++;
            }

            return passive;
        }

        private static SkillKind KindFromAttackType(AttackType attackType)
        {
            switch (attackType)
            {
                case AttackType.Melee: return SkillKind.MeleeHit;
                case AttackType.Area: return SkillKind.AreaAtPoint;
                case AttackType.Cone: return SkillKind.Cone;
                default: return SkillKind.Projectile;
            }
        }

        /// <summary>Assets present in the project but absent from the CSV are never deleted, only reported (S0).</summary>
        private static void WarnAboutOrphans(BalanceImportRequest request, BalanceImportReport report, List<string> seenIds)
        {
            foreach (string name in AssetFolderUtility.FindAssetNames<HeroData>(request.HeroesFolder))
            {
                if (!seenIds.Contains(name))
                {
                    report.AddWarning($"HeroData '{name}' exists in the project but not in heroes.csv; kept untouched.");
                }
            }

            foreach (string name in AssetFolderUtility.FindAssetNames<SkillData>(request.SkillsFolder))
            {
                if (!name.EndsWith(PassiveSuffix))
                {
                    continue;
                }

                string heroId = name.Substring(0, name.Length - PassiveSuffix.Length);
                if (!seenIds.Contains(heroId))
                {
                    report.AddWarning($"SkillData '{name}' exists in the project but its hero is not in heroes.csv; kept untouched.");
                }
            }
        }
    }
}
