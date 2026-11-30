using System;
using System.Collections.Generic;

// Fighter combat stats in a match-3 battle (Docs/SlotFive/brief_match3.md 14): attack / heal / shield multipliers,
// critical hit, accuracy vs dodge, armor. Rolled once per damage chain (one projectile = one hit).
namespace SlotFive
{
    /// <summary>
    /// One side's combat numbers in a battle. Defaults (x1, 0 %) change nothing and draw no random number, so a battle
    /// without stats plays exactly as before.
    /// </summary>
    public sealed class SideCombat
    {
        /// <summary>x every chain value of this side's moves (attack / 100 for damage; heal and shield follow the hp curve).</summary>
        public double DamageMult = 1, HealMult = 1, ShieldMult = 1;
        /// <summary>Chance per hit to deal sfCritMult damage, %.</summary>
        public double CritPct;
        /// <summary>Cancels that many points of the target's dodge, %.</summary>
        public double AccuracyPct;
        /// <summary>Chance per incoming hit to take nothing, before the attacker's accuracy, %.</summary>
        public double DodgePct;
        /// <summary>Incoming damage x (1 - armor / (armor + 100)), after crit; never blocks a hit fully.</summary>
        public int Armor;

        public bool IsPlain => DamageMult == 1 && HealMult == 1 && ShieldMult == 1 && CritPct <= 0 && DodgePct <= 0 && Armor <= 0;
    }

    public static class Match3Combat
    {
        /// <summary>Rng stream of the combat rolls (board 2, AI 5 / 6).</summary>
        public const uint StreamCombat = 7;

        /// <summary>Effective dodge chance of a hit, %: max(0, dodge - accuracy) (art lead 2026-11-30).</summary>
        public static double DodgeChance(SideCombat attacker, SideCombat defender) => Math.Max(0, defender.DodgePct - attacker.AccuracyPct);

        /// <summary>Part of the damage armor removes: armor / (armor + 100) (50 → 33 %, 100 → 50 %, 300 → 75 %).</summary>
        public static double ArmorReduction(int armor) => armor <= 0 ? 0 : armor / (armor + 100.0);

        /// <summary>
        /// Applies the mover's multipliers, then, for each damage chain in order: dodge roll, crit roll, armor. Chain.Value
        /// becomes what the hit deals before the shield; Crit / Dodged flag it for the view. A roll is drawn only when its
        /// chance is above 0.
        /// </summary>
        public static void Apply(IEnumerable<Match3Step> steps, SideCombat attacker, SideCombat defender, double critMult, Rng rng)
        {
            double dodge = DodgeChance(attacker, defender);
            double armor = ArmorReduction(defender.Armor);
            foreach (var step in steps)
                foreach (var c in step.Chains)
                {
                    double m = c.Kind == Kind.Damage ? attacker.DamageMult : c.Kind == Kind.Heal ? attacker.HealMult : c.Kind == Kind.Shield ? attacker.ShieldMult : 1;
                    if (m != 1) c.Value = Math.Max(0, TurnTiming.JsRound(c.Value * m));
                    if (c.Kind != Kind.Damage || c.Value <= 0) continue;
                    if (dodge > 0 && rng.Next() * 100 < dodge) { c.Dodged = true; c.Value = 0; continue; }
                    double v = c.Value;
                    if (attacker.CritPct > 0 && rng.Next() * 100 < attacker.CritPct) { c.Crit = true; v *= critMult; }
                    if (armor > 0) v *= 1 - armor;
                    c.Value = Math.Max(1, TurnTiming.JsRound(v));
                }
        }
    }
}
