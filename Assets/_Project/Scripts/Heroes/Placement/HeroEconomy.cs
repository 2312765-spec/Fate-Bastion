using System;
using System.Collections.Generic;
using FateBastion.Core;

namespace FateBastion.Heroes
{
    /// <summary>
    /// In-match prices (S4): place, upgrade and sell, plus the end-of-wave gold of heroes such as the Thương nhân.
    /// Pure so the numbers are unit-tested; every result is rounded down, e.g. an Epic at level 2 cost 350 + 262 = 612
    /// and sells for 306.
    /// </summary>
    public static class HeroEconomy
    {
        // Guards floor() against float noise such as 199.99998 for 200.
        private const double FloorEpsilon = 1e-4;

        public static int PlaceCost(PlacementRules rules, Rarity rarity) => rules.PlaceCostOf(rarity);

        /// <summary>True when a hero at <paramref name="currentLevel"/> can still be upgraded.</summary>
        public static bool CanUpgrade(HeroLevelTable table, int currentLevel) => currentLevel >= 1 && currentLevel < table.MaxLevel;

        /// <summary>Price to go from <paramref name="currentLevel"/> to the next one: floor(place cost × % of the next level).</summary>
        public static int UpgradeCost(PlacementRules rules, HeroLevelTable table, Rarity rarity, int currentLevel)
        {
            if (!CanUpgrade(table, currentLevel))
            {
                throw new ArgumentOutOfRangeException(nameof(currentLevel), currentLevel, "Hero is already at max level.");
            }

            return FloorTimes(rules.PlaceCostOf(rarity), table.StepOf(currentLevel + 1).costPercent);
        }

        /// <summary>Total gold put into a hero placed and upgraded up to <paramref name="level"/>.</summary>
        public static int GoldSpentAt(PlacementRules rules, HeroLevelTable table, Rarity rarity, int level)
        {
            int spent = rules.PlaceCostOf(rarity);
            for (int current = 1; current < level; current++)
            {
                spent += UpgradeCost(rules, table, rarity, current);
            }

            return spent;
        }

        /// <summary>Sell refund: floor(goldSpent × refund rate).</summary>
        public static int SellRefund(PlacementRules rules, int goldSpent) => FloorTimes(goldSpent, rules.RefundRate);

        /// <summary>
        /// End-of-wave gold of one hero at <paramref name="level"/> (HeroData.goldPerWave, index level − 1). A level past
        /// the last value uses the last one; no values or level &lt; 1 → 0.
        /// </summary>
        public static int WaveGold(HeroData hero, int level)
        {
            if (hero == null || level < 1) return 0;
            int[] values = hero.goldPerWave;
            if (values == null || values.Length == 0) return 0;
            return Math.Max(0, values[Math.Min(level, values.Length) - 1]);
        }

        /// <summary>Sum of <see cref="WaveGold(HeroData,int)"/> over the heroes on the field (HeroPool.Active).</summary>
        public static int WaveGold(IReadOnlyList<HeroLevel> heroes)
        {
            if (heroes == null) return 0;
            int total = 0;
            for (int i = 0; i < heroes.Count; i++)
            {
                HeroLevel hero = heroes[i];
                if (hero != null && hero.IsPlaced) total += WaveGold(hero.Data, hero.Level);
            }

            return total;
        }

        private static int FloorTimes(int value, float factor) => (int)Math.Floor(value * (double)factor + FloorEpsilon);
    }
}
