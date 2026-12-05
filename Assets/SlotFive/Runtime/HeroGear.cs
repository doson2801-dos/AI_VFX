using System;
using System.Collections.Generic;

namespace SlotFive
{
    // Hero equipment data + chest rolls (Docs/UI/slotfive-meta-tabs/ux-spec.md 11.2). Pure logic, no Unity.

    public enum GearSlot { Weapon, Hat, Armor, Boots, Ring, Jade }                // Kiếm, Mũ, Áo, Giày, Nhẫn, Ngọc bội
    /// <summary>Int values are saved: Gold keeps 4 (was Orange before 2026-12-05, plan item 5).</summary>
    public enum GearRarity { White, Green, Blue, Purple, Gold }                   // Trắng, Lục, Lam, Tím, Hoàng Kim

    /// <summary>Every stat a gear line can give. Attack / Hp (flat) are main lines only (weapon / hat); the other 10 are the
    /// sub line pool (a sub line never repeats on one item and never equals the slot's main kind).</summary>
    public enum GearStatKind
    {
        Strength, Agility, Vitality,          // + base stat points (counted like found points, spec 11.4)
        HpPct, AttackPct, CritPct, AccuracyPct, DodgePct,
        Armor, Mp,
        Attack, Hp,                           // main lines only
    }

    [Serializable]
    public struct GearLine
    {
        public GearStatKind Kind;
        public float Value;
        /// <summary>Sub lines: the rolled value at Lv1, unrounded (Value = Base x growth at the item level, rounded), so a level-up
        /// rescales it without adding rounding errors. 0 = unknown (old save, hand made): taken from Value at the first level-up.</summary>
        public float Base;
        public GearLine(GearStatKind kind, float value) { Kind = kind; Value = value; Base = 0f; }
        public GearLine(GearStatKind kind, float value, float baseValue) { Kind = kind; Value = value; Base = baseValue; }
    }

    /// <summary>One item. Id is unique per save (MetaState.NextId).</summary>
    public sealed class GearItem
    {
        public int Id;
        public GearSlot Slot;
        public GearRarity Rarity;
        public int Level = 1;
        /// <summary>Art set 0..2 (plan_2026-12-05_todo.md 6, decision (2)): 0 Võ Sĩ Đạo, 1 Lãng Khách, 2 Ẩn Ảnh. Rolled when the item
        /// drops, kept for life; picks the icon Resources/SlotFive/Meta/Gear/T_SF_Gear_&lt;Slot&gt;_R&lt;rarity&gt;_&lt;Art&gt;.</summary>
        public int Art;
        public const int ArtCount = 3;
        public GearLine Main;
        public readonly List<GearLine> Subs = new List<GearLine>();
        /// <summary>Not seen yet in the Equip screen (badge, "MỚI" tag).</summary>
        public bool IsNew;

        public int Dots => (int)Rarity + 1;

        public GearItem Clone()
        {
            var c = new GearItem { Id = Id, Slot = Slot, Rarity = Rarity, Level = Level, Art = Art, Main = Main, IsNew = IsNew };
            c.Subs.AddRange(Subs);
            return c;
        }
    }

    /// <summary>Rolls items from chests (seeded RNG: same seed, same items).</summary>
    public sealed class GearFactory
    {
        public static readonly GearStatKind[] MainKind =
            { GearStatKind.Attack, GearStatKind.Hp, GearStatKind.Armor, GearStatKind.DodgePct, GearStatKind.CritPct, GearStatKind.AccuracyPct };
        public static readonly GearStatKind[] SubPool =
        {
            GearStatKind.Strength, GearStatKind.Agility, GearStatKind.Vitality, GearStatKind.HpPct, GearStatKind.AttackPct,
            GearStatKind.CritPct, GearStatKind.AccuracyPct, GearStatKind.DodgePct, GearStatKind.Armor, GearStatKind.Mp,
        };

        /// <summary>Kinds whose value is a whole number (points, flat attack / hp / armor / mp); the rest round to 0.1.</summary>
        public static bool IsWhole(GearStatKind k) =>
            k == GearStatKind.Strength || k == GearStatKind.Agility || k == GearStatKind.Vitality || k == GearStatKind.Armor
            || k == GearStatKind.Mp || k == GearStatKind.Attack || k == GearStatKind.Hp;

        public readonly MetaRules Rules;
        /// <summary>Level caps per rarity (drops: Lv = min(drop level, cap), plan Q7).</summary>
        public readonly GearUpgradeRules Upgrade;
        private Random _rng;
        /// <summary>Own stream for the art set, so the slot / rarity / sub line rolls keep their old sequence.</summary>
        private Random _artRng;

        public GearFactory(MetaRules rules, int seed, GearUpgradeRules upgrade = null)
        {
            Rules = rules ?? new MetaRules();
            Upgrade = upgrade ?? new GearUpgradeRules();
            Reseed(seed);
        }

        public void Reseed(int seed) { _rng = new Random(seed); _artRng = new Random(seed ^ 0x5A17C3); }

        /// <summary>Level cap of a rarity (GearUpgradeRules.MaxLevel).</summary>
        public int Cap(GearRarity r) => Upgrade.Cap(r);

        public double LevelGrowth(int level) => Math.Pow(1 + Rules.GearLevelGrowth, Math.Max(1, level) - 1);

        /// <summary>Main line value: MainBase[slot] x RarityMult[rarity] x 1.02^(Lv-1), whole number or 0.1.</summary>
        public float MainValue(GearSlot slot, GearRarity rarity, int level)
        {
            double v = Rules.MainBase[(int)slot] * Rules.RarityMult[(int)rarity] * LevelGrowth(level);
            return IsWhole(MainKind[(int)slot]) ? (float)Math.Round(v, MidpointRounding.AwayFromZero) : Round1(v);
        }

        /// <summary>Main line value before rounding (UI preview: shows a level-up the rounded value hides).</summary>
        public double MainRaw(GearSlot slot, GearRarity rarity, int level) => Rules.MainBase[(int)slot] * Rules.RarityMult[(int)rarity] * LevelGrowth(level);

        /// <summary>Range of a sub line at a level (Lv1 range x 1.02^(Lv-1)).</summary>
        public void SubRange(GearStatKind kind, int level, out float min, out float max)
        {
            int i = Array.IndexOf(SubPool, kind);
            double g = LevelGrowth(level);
            min = (float)(Rules.SubMin[i] * g);
            max = (float)(Rules.SubMax[i] * g);
        }

        /// <summary>Rarity from the chest's odds row; minRarity drops the rows below and renormalises.</summary>
        public GearRarity RollRarity(ForestChest tier, GearRarity minRarity = GearRarity.White)
        {
            int row = (int)tier * 5, total = 0;
            for (int r = (int)minRarity; r < 5; r++) total += Math.Max(0, Rules.ChestOdds[row + r]);
            if (total <= 0) return minRarity;
            int pick = _rng.Next(total);
            for (int r = (int)minRarity; r < 5; r++)
            {
                pick -= Math.Max(0, Rules.ChestOdds[row + r]);
                if (pick < 0) return (GearRarity)r;
            }
            return GearRarity.Gold;
        }

        /// <summary>One item out of a chest: slot even over 6, rarity by odds, level = the chest's. Id is left 0.</summary>
        public GearItem Roll(ForestChest tier, int level, GearRarity minRarity = GearRarity.White)
        {
            var slot = (GearSlot)_rng.Next(6);
            return Make(slot, RollRarity(tier, minRarity), level);
        }

        /// <summary>An item of a given slot / rarity / level (kept under the rarity's cap) with random sub lines and art set.</summary>
        public GearItem Make(GearSlot slot, GearRarity rarity, int level)
        {
            level = Math.Max(1, Math.Min(level, Cap(rarity)));
            var item = new GearItem { Slot = slot, Rarity = rarity, Level = level, IsNew = true, Art = _artRng.Next(GearItem.ArtCount) };
            item.Main = new GearLine(MainKind[(int)slot], MainValue(slot, rarity, level));
            var pool = new List<GearStatKind>(SubPool);
            pool.Remove(MainKind[(int)slot]);
            int n = Math.Min(pool.Count, Rules.SubLines[(int)rarity]);
            for (int k = 0; k < n; k++)
            {
                int i = _rng.Next(pool.Count);
                var kind = pool[i];
                pool.RemoveAt(i);
                float v = RollSub(kind, level, out double u);
                item.Subs.Add(new GearLine(kind, v, (float)(u / LevelGrowth(level))));
            }
            return item;
        }

        private float RollSub(GearStatKind kind, int level, out double u)
        {
            SubRange(kind, level, out float min, out float max);
            u = min + (max - min) * _rng.NextDouble();
            return SubAt(kind, u, min, max);
        }

        /// <summary>A raw sub value (already x growth) rounded like a roll and kept inside [min, max] of its level.</summary>
        private static float SubAt(GearStatKind kind, double u, float min, float max)
        {
            if (IsWhole(kind))
            {
                int lo = (int)Math.Ceiling(min - 1e-6), hi = (int)Math.Floor(max + 1e-6);
                if (hi < lo) hi = lo;
                return Math.Max(lo, Math.Min(hi, (int)Math.Round(u, MidpointRounding.AwayFromZero)));
            }
            float v = Round1(u);
            return Math.Max(min, Math.Min(max, v));
        }

        /// <summary>Sub line value at a level from its Lv1 base (same rounding / range as a fresh roll at that level).</summary>
        public float SubValue(GearStatKind kind, float baseValue, int level)
        {
            SubRange(kind, level, out float min, out float max);
            return SubAt(kind, baseValue * LevelGrowth(level), min, max);
        }

        /// <summary>Sets an item's level and recomputes its main line (formula) and sub lines (Lv1 base x growth). A sub line
        /// without a base (old save) gets one from its value at the current level first.</summary>
        public void ApplyLevel(GearItem item, int level)
        {
            if (item == null) return;
            level = Math.Max(1, level);
            for (int i = 0; i < item.Subs.Count; i++)
            {
                var l = item.Subs[i];
                if (l.Base <= 0f) l.Base = (float)(l.Value / LevelGrowth(item.Level));
                l.Value = SubValue(l.Kind, l.Base, level);
                item.Subs[i] = l;
            }
            item.Level = level;
            item.Main = new GearLine(item.Main.Kind, MainValue(item.Slot, item.Rarity, level));
        }

        private static float Round1(double v) => (float)(Math.Round(v * 10, MidpointRounding.AwayFromZero) / 10.0);

        /// <summary>Gold for selling an item: SalvageBase[rarity] x (1 + SalvageLevelBonus x (Lv-1)), rounded.</summary>
        public static int SalvageValue(MetaRules rules, GearItem item) =>
            item == null ? 0 : (int)Math.Round(rules.SalvageBase[(int)item.Rarity] * (1 + rules.SalvageLevelBonus * (Math.Max(1, item.Level) - 1)),
                MidpointRounding.AwayFromZero);
    }
}
