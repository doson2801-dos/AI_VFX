using System;

namespace SlotFive
{
    /// <summary>
    /// Formula difficulty of a monster against the reference hero (Docs/Design/slotfive-monster-levels.md 4). Instant, used to
    /// rank monsters and to guess levels before the bot measures; the bot (SimOracle) is the source of truth.
    /// </summary>
    public static class MonsterDifficulty
    {
        /// <summary>Reference hero of a level: no gear, nothing found / trained, the 3 free points per level split evenly.</summary>
        public static ForestHero RefForestHero(int level)
        {
            var h = new ForestHero { Level = Math.Max(1, level) };
            int each = ForestHero.PointsPerLevel * (h.Level - 1) / 3;
            for (int i = 0; i < 3; i++) h.Allocated[i] = each;
            return h;
        }

        /// <summary>The reference hero as the fight sees it (HeroStatCalc bonus of the split points).</summary>
        public static HeroProfile RefHero(MetaRules meta, int level)
        {
            var h = RefForestHero(level);
            return new HeroProfile(h.Level, new HeroStatCalc(meta).Bonus(h, null));
        }

        /// <summary>Expected damage factor of one hit from a onto d: attack x crit x hit chance x armor.</summary>
        public static double Hit(FighterStats a, FighterStats d, SlotFiveTuning t)
        {
            double hit = 1 - Clamp(d.dodgePct - a.accuracyPct, 0, 100) / 100.0;
            double crit = 1 + Clamp(a.critPct, 0, 100) / 100.0 * ((t != null ? t.sfCritMult : 1.5) - 1);
            double armor = 100.0 / (100.0 + Math.Max(0, d.armor));
            return a.attack / 100.0 * crit * hit * armor;
        }

        /// <summary>S = ln(turns to kill the monster / turns to kill the hero); 0 = even, higher = harder.</summary>
        public static double Score(ProgressionRules rules, SlotFiveTuning t, HeroProfile hero, MonsterDef m, int level, float hpScale = 1f, float attackScale = 1f)
        {
            rules = rules ?? new ProgressionRules();
            var hs = rules.HeroStats(t, hero.Level, hero.Equipment);
            var ms = rules.MonsterStats(t, level, m, hpScale, attackScale);
            double tq = ms.maxHp / Math.Max(1e-6, Hit(hs, ms, t));
            double th = hs.maxHp / Math.Max(1e-6, Hit(ms, hs, t));
            return Math.Log(tq / th);
        }

        /// <summary>ln of the combined per-level growth of hp and attack (one level = this much score).</summary>
        public static double ScorePerLevel(ProgressionRules rules)
        {
            rules = rules ?? new ProgressionRules();
            return Math.Log((1 + rules.hpGrowthPct / 100.0) * (1 + rules.attackGrowthPct / 100.0));
        }

        /// <summary>"Lệch Lv": levels a plain monster would need to be as hard as m (nearly the same at any level).</summary>
        public static double LevelOffset(ProgressionRules rules, SlotFiveTuning t, HeroProfile hero, MonsterDef m, float hpScale = 1f, float attackScale = 1f)
        {
            int l = Math.Max(1, hero.Level);
            return (Score(rules, t, hero, m, l, hpScale, attackScale) - Score(rules, t, hero, null, l)) / ScorePerLevel(rules);
        }

        /// <summary>Level of a plain monster as hard as m at level L.</summary>
        public static double EffectiveLevel(ProgressionRules rules, SlotFiveTuning t, HeroProfile hero, MonsterDef m, int level, float hpScale = 1f, float attackScale = 1f) =>
            level + LevelOffset(rules, t, hero, m, hpScale, attackScale);

        private static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
