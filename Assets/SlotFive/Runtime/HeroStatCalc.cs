using System;
using System.Collections.Generic;

namespace SlotFive
{
    /// <summary>Difference of two combat stat sets (after - before), for the gear compare row.</summary>
    public struct StatDelta
    {
        public int hp, mp, attack, armor;
        public float critPct, accuracyPct, dodgePct;

        public static StatDelta Of(FighterStats before, FighterStats after) => new StatDelta
        {
            hp = after.maxHp - before.maxHp, mp = after.maxMp - before.maxMp, attack = after.attack - before.attack,
            armor = after.armor - before.armor, critPct = after.critPct - before.critPct,
            accuracyPct = after.accuracyPct - before.accuracyPct, dodgePct = after.dodgePct - before.dodgePct,
        };

        public bool IsZero => hp == 0 && mp == 0 && attack == 0 && armor == 0
            && Math.Abs(critPct) < 1e-4f && Math.Abs(accuracyPct) < 1e-4f && Math.Abs(dodgePct) < 1e-4f;
    }

    /// <summary>
    /// Base stat points + worn gear -> the StatBonus fed into HeroProfile.Equipment (ux-spec 11.3). Points counted =
    /// max(0, total - (5 + Level-1)) unless countBaseInCombat. Vitality's armor (0.5 / point) is summed with gear armor
    /// as a float and rounded once (MidpointRounding.AwayFromZero: 3 points = 1.5 -> 2).
    /// </summary>
    public sealed class HeroStatCalc
    {
        public readonly MetaRules Rules;
        public HeroStatCalc(MetaRules rules) { Rules = rules ?? new MetaRules(); }

        /// <summary>Stat points given by worn gear (sub lines Strength / Agility / Vitality).</summary>
        public static int GearPoints(IEnumerable<GearItem> worn, ForestStat s)
        {
            var kind = (GearStatKind)(int)s;     // Strength / Agility / Vitality share the order
            int n = 0;
            if (worn == null) return 0;
            foreach (var it in worn)
            {
                if (it == null) continue;
                if (it.Main.Kind == kind) n += (int)Math.Round(it.Main.Value);
                foreach (var l in it.Subs) if (l.Kind == kind) n += (int)Math.Round(l.Value);
            }
            return n;
        }

        /// <summary>Total of a base stat: hero total (base + found + allocated + trained) + gear points.</summary>
        public static int StatTotal(ForestHero hero, IEnumerable<GearItem> worn, ForestStat s) => hero.StatTotal(s) + GearPoints(worn, s);

        /// <summary>Points of a stat that count in combat.</summary>
        public int CombatPoints(ForestHero hero, IEnumerable<GearItem> worn, ForestStat s)
        {
            int total = StatTotal(hero, worn, s);
            return Rules.countBaseInCombat ? total : Math.Max(0, total - ForestHero.Reference(hero.Level));
        }

        public StatBonus Bonus(ForestHero hero, IEnumerable<GearItem> worn)
        {
            int str = CombatPoints(hero, worn, ForestStat.Strength);
            int agi = CombatPoints(hero, worn, ForestStat.Agility);
            int vit = CombatPoints(hero, worn, ForestStat.Vitality);
            double attack = str * Rules.StrAttack, hp = vit * Rules.VitHp, armor = vit * Rules.VitArmor;
            var b = new StatBonus
            {
                critPct = str * Rules.StrCritPct,
                dodgePct = agi * Rules.AgiDodgePct,
                accuracyPct = agi * Rules.AgiAccuracyPct,
                mp = Rules.MpPerLevel * (Math.Max(1, hero.Level) - 1),
            };
            if (worn != null)
                foreach (var it in worn)
                {
                    if (it == null) continue;
                    Apply(ref b, it.Main, ref attack, ref hp, ref armor);
                    foreach (var l in it.Subs) Apply(ref b, l, ref attack, ref hp, ref armor);
                }
            b.attack = (int)Math.Round(attack, MidpointRounding.AwayFromZero);
            b.hp = (int)Math.Round(hp, MidpointRounding.AwayFromZero);
            b.armor = (int)Math.Round(armor, MidpointRounding.AwayFromZero);
            return b;
        }

        private static void Apply(ref StatBonus b, GearLine l, ref double attack, ref double hp, ref double armor)
        {
            switch (l.Kind)
            {
                case GearStatKind.Attack: attack += l.Value; break;
                case GearStatKind.Hp: hp += l.Value; break;
                case GearStatKind.Armor: armor += l.Value; break;
                case GearStatKind.Mp: b.mp += (int)Math.Round(l.Value); break;
                case GearStatKind.HpPct: b.hpPct += l.Value; break;
                case GearStatKind.AttackPct: b.attackPct += l.Value; break;
                case GearStatKind.CritPct: b.critPct += l.Value; break;
                case GearStatKind.AccuracyPct: b.accuracyPct += l.Value; break;
                case GearStatKind.DodgePct: b.dodgePct += l.Value; break;
                // Strength / Agility / Vitality: counted as stat points (GearPoints)
            }
        }

        /// <summary>Combat stats the hero would have (the match's HeroStats).</summary>
        public FighterStats Preview(ProgressionRules prog, SlotFiveTuning t, ForestHero hero, IEnumerable<GearItem> worn) =>
            (prog ?? new ProgressionRules()).HeroStats(t, hero.Level, Bonus(hero, worn));

        /// <summary>Compare: stats wearing `item` in its slot minus the current stats.</summary>
        public StatDelta Delta(ProgressionRules prog, SlotFiveTuning t, ForestHero hero, HeroLoadout loadout, GearItem item) =>
            StatDelta.Of(Preview(prog, t, hero, loadout.Worn), Preview(prog, t, hero, loadout.WornWith(item)));
    }
}
