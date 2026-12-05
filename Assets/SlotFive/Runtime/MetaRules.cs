using System;
using UnityEngine;

namespace SlotFive
{
    /// <summary>
    /// Every tunable number of the meta loop (Docs/UI/slotfive-meta-tabs/ux-spec.md 11): gear, chests, salvage, stat
    /// points in combat, training, shop. Plain data held by SlotFiveGame.metaRules (like ProgressionRules); the gold a
    /// monster drops lives with the other forest numbers in ForestRules.Gold*. Arrays are indexed by the enums
    /// (GearRarity, GearSlot, GearFactory.SubPool, ForestChest x GearRarity).
    /// </summary>
    [Serializable]
    public sealed class MetaRules
    {
        [Header("Gear (spec 11.2)")]
        [Tooltip("Main line at Lv1 White per slot: Weapon attack, Hat hp, Armor armor, Boots dodge %, Ring crit %, Jade accuracy %.")]
        public float[] MainBase = { 8f, 40f, 4f, 1.5f, 1.5f, 2.0f };
        [Tooltip("Main line multiplier per rarity: White, Green, Blue, Purple, Gold.")]
        public float[] RarityMult = { 1f, 1.25f, 1.5f, 1.85f, 2.3f };
        [Tooltip("Number of sub lines per rarity.")]
        public int[] SubLines = { 0, 1, 2, 3, 4 };
        [Tooltip("Main / sub values grow by this per item level (compound): x (1 + g)^(Lv-1).")]
        [Range(0f, 0.1f)] public float GearLevelGrowth = 0.02f;
        [Tooltip("Sub line Lv1 range, min, in GearFactory.SubPool order: Strength, Agility, Vitality, Hp %, Attack %, Crit %, Accuracy %, Dodge %, Armor, Mp.")]
        public float[] SubMin = { 1f, 1f, 1f, 2f, 2f, 0.8f, 1.0f, 0.8f, 2f, 5f };
        [Tooltip("Sub line Lv1 range, max (same order as SubMin).")]
        public float[] SubMax = { 2f, 2f, 2f, 4f, 4f, 1.5f, 2.0f, 1.5f, 4f, 10f };
        [Tooltip("Chest -> rarity weights, 3 rows (Wood, Silver, Gold) x 5 rarities (White .. Gold).")]
        public int[] ChestOdds = { 60, 35, 5, 0, 0, 0, 50, 40, 10, 0, 0, 0, 50, 42, 8 };
        [Tooltip("Gold given by opening a chest, besides its item (art lead 2026-12-03): Wood, Silver, Gold chest.")]
        public int[] ChestGold = { 15, 50, 150 };
        [Tooltip("Items kept in the bag (worn items not counted). When full, a chest's item is sold at once.")]
        [Min(1)] public int InventoryCap = 30;

        [Header("Salvage (spec 11.1)")]
        [Tooltip("Gold for selling an item per rarity.")]
        public int[] SalvageBase = { 10, 25, 60, 150, 400 };
        [Tooltip("Salvage x (1 + this x (Lv-1)).")]
        [Range(0f, 0.2f)] public float SalvageLevelBonus = 0.05f;

        [Header("Base stats in combat (spec 11.3)")]
        [Tooltip("Off: only points above 5 + (Level-1) count in combat (keeps the measured balance). On: every point counts.")]
        public bool countBaseInCombat = false;
        [Tooltip("Per Strength point: attack (flat) and crit %.")]
        public float StrAttack = 1f, StrCritPct = 0.05f;
        [Tooltip("Per Agility point: dodge % and accuracy %.")]
        public float AgiDodgePct = 0.10f, AgiAccuracyPct = 0.15f;
        [Tooltip("Per Vitality point: hp (flat) and armor (summed as float, rounded once).")]
        public float VitHp = 5f, VitArmor = 0.5f;
        [Tooltip("Mp per hero level above 1 (on top of sfMaxMp).")]
        [Min(0)] public int MpPerLevel = 2;

        [Header("Training with gold (spec 11.4)")]
        [Tooltip("Cost of level n -> n+1 = round to TrainRound of TrainBase x TrainGrowth^n.")]
        [Min(1)] public int TrainBase = 50;
        [Range(1f, 2f)] public float TrainGrowth = 1.18f;
        [Min(1)] public int TrainRound = 5;
        [Tooltip("Training levels per stat.")]
        [Min(0)] public int TrainCap = 20;
        [Tooltip("Currency training is paid in.")]
        public Currency TrainCurrency = Currency.Gold;
        [Tooltip("Stat points given by one training level.")]
        [Min(1)] public int PointsPerTrain = 1;

        [Header("Shop (spec 11.5), counters reset every day")]
        [Tooltip("Currency of the spin purchase (art lead 2026-12-03: Gold).")]
        public Currency ShopSpinCurrency = Currency.Gold;
        [Tooltip("Spins added by one purchase.")]
        [Min(1)] public int ShopSpins = 5;
        [Tooltip("Price of the 1st, 2nd, 3rd spin purchase of the day (the count is the daily limit).")]
        public int[] ShopSpinPrices = { 100, 200, 300 };
        [Tooltip("Currency of the chests sold in the shop (art lead 2026-12-03: Diamond opens chests).")]
        public Currency ShopChestCurrency = Currency.Diamond;
        [Tooltip("Chest price: Wood, Silver, Gold.")]
        public int[] ShopChestPrice = { 20, 60, 150 };
        [Tooltip("Chests buyable per day: Wood, Silver, Gold (0 = not sold).")]
        public int[] ShopChestPerDay = { 5, 2, 1 };
        [Tooltip("Free daily gift: one wood chest.")]
        public bool ShopDailyGift = true;
    }

    /// <summary>Upgrade stone / recipe numbers of chests and salvage (plan_2026-12-05_todo.md 4, art lead Q5 default). Kept out
    /// of MetaRules on purpose: MetaRules is part of the forest level table's rules hash, and these numbers do not change a fight.
    /// Held by SlotFiveGame.metaMaterials (Inspector); the forest-side numbers (fights, calm, triple chest) are in ForestRules.</summary>
    [Serializable]
    public sealed class MetaMaterialRules
    {
        [Tooltip("Upgrade stones given by opening a chest: Wood, Silver, Gold.")]
        public int[] ChestStones = { 2, 5, 10 };
        [Tooltip("Chance of one upgrade recipe per chest: Wood, Silver, Gold.")]
        public float[] ChestRecipeChance = { 0f, 0.15f, 0.5f };
        [Tooltip("Upgrade stones for salvaging (selling) an item, per rarity White .. 5th.")]
        public int[] SalvageStones = { 1, 2, 4, 8, 16 };
    }

    /// <summary>Gear level cap and level-up price (plan_2026-12-05_todo.md 5, art lead Q6 / Q7 defaults). Kept out of MetaRules for
    /// the same reason as MetaMaterialRules (MetaRules is hashed into the forest level table). Held by SlotFiveGame.gearUpgrade.</summary>
    [Serializable]
    public sealed class GearUpgradeRules
    {
        [Tooltip("Level cap per rarity: White, Green, Blue, Purple, Gold. Drops: Lv = min(drop level, cap).")]
        public int[] MaxLevel = { 20, 40, 60, 80, 100 };
        [Tooltip("Stones for Lv n -> n+1 = StoneBase + floor(n / StoneStep).")]
        [Range(0, 10)] public int StoneBase = 1;
        [Tooltip("Stones for Lv n -> n+1 = StoneBase + floor(n / StoneStep).")]
        [Range(1, 50)] public int StoneStep = 10;
        [Tooltip("Every this many levels (Lv 10 -> 11, 20 -> 21 ...) the level-up also needs recipes.")]
        [Range(1, 50)] public int RecipeEvery = 10;
        [Tooltip("Recipes needed at each milestone.")]
        [Range(0, 10)] public int RecipePerMilestone = 1;
        [Tooltip("Gold for Lv n -> n+1 = GoldPerLevel x n (0 = no gold, art lead Q6 default).")]
        [Range(0, 1000)] public int GoldPerLevel = 0;

        public int Cap(GearRarity r)
        {
            int i = (int)r;
            return MaxLevel != null && i >= 0 && i < MaxLevel.Length ? Math.Max(1, MaxLevel[i]) : 1;
        }

        /// <summary>Lv n -> n+1 needs recipes (n is a multiple of RecipeEvery).</summary>
        public bool IsMilestone(int level) => level > 0 && level % Math.Max(1, RecipeEvery) == 0;

        /// <summary>Price of Lv n -> n+1 (whatever the cap).</summary>
        public GearUpgradeCost Cost(int level)
        {
            level = Math.Max(1, level);
            return new GearUpgradeCost
            {
                Stone = Math.Max(0, StoneBase + level / Math.Max(1, StoneStep)),
                Recipe = IsMilestone(level) ? Math.Max(0, RecipePerMilestone) : 0,
                Gold = Math.Max(0, GoldPerLevel * level),
            };
        }
    }

    /// <summary>Price of one gear level-up (or the sum of several).</summary>
    [Serializable]
    public struct GearUpgradeCost
    {
        public int Stone, Recipe, Gold;
        public static GearUpgradeCost operator +(GearUpgradeCost a, GearUpgradeCost b) =>
            new GearUpgradeCost { Stone = a.Stone + b.Stone, Recipe = a.Recipe + b.Recipe, Gold = a.Gold + b.Gold };
    }
}
