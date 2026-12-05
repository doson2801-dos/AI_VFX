using System;
using UnityEngine;

namespace SlotFive
{
    /// <summary>Reel pattern of a forest spin (plan_2026-12-05_todo.md 3). Single = combos off (old: 3 same icons, no bonus).</summary>
    public enum ForestPattern { Single, Triple, Pair, AllDiff }

    /// <summary>
    /// Slot Home combos (plan_2026-12-05_todo.md 3, art lead Q3 / Q4 defaults): each spin shows 3 symbols. The main symbol is
    /// still drawn by the old 40/30/20/10 weights (same random stream, so the old seed chains stay); the pattern and the other
    /// symbols come from a separate stream (SpinSeed ^ Salt).
    /// - Triple (Đại cát): the event is boosted: EXP x tripleExpMult, stat +tripleStatGain, chest one tier up, a normal monster
    ///   becomes an elite (when one is left; else a normal one whose win pays x tripleWinMult).
    /// - Pair (Thường): the pair's event as before; the odd symbol adds a small bonus: EXP +pairOddExpShare of the step EXP,
    ///   chest +pairOddChestGold gold; stat / monster nothing.
    /// - AllDiff (Yên tĩnh): no event, no fight: calm gold (+ upgrade stones once item 4 exists, see calmStones*).
    /// The last step is always 3 monsters (the king). Numbers are tuned on SlotFiveGame.forestCombo (Inspector).
    /// </summary>
    [Serializable]
    public sealed class ForestComboRules
    {
        public const int Salt = 0x3C0B1E5;

        [Tooltip("Off = the old slot (3 same icons, no combo bonus).")]
        public bool enabled = true;
        [Tooltip("Pattern weights: 3 same / 2+1 / 3 different (art lead Q3 default 20 / 55 / 25).")]
        [Range(0, 100)] public int wTriple = 20, wPair = 55, wAllDiff = 25;
        [Tooltip("3 same EXP: x this.")]
        [Range(1f, 4f)] public float tripleExpMult = 2f;
        [Tooltip("3 same stat: this many points (pair: 1).")]
        [Range(1, 5)] public int tripleStatGain = 2;
        [Tooltip("3 same chest: one tier up (Wood > Silver > Gold).")]
        public bool tripleChestUp = true;
        [Tooltip("3 same monster: a normal monster becomes an elite (when one is left on the walk).")]
        public bool tripleMonsterElite = true;
        [Tooltip("3 same monster that stays normal (no elite left): EXP / gold of the win x this.")]
        [Range(1f, 3f)] public float tripleWinMult = 1.5f;
        [Tooltip("2+1, odd EXP: + this share of the step EXP (ExpBase + ExpPerStep x step).")]
        [Range(0f, 1f)] public float pairOddExpShare = 0.25f;
        [Tooltip("2+1, odd chest: + this much gold into the bag.")]
        [Range(0, 200)] public int pairOddChestGold = 10;
        [Tooltip("3 different: gold into the bag = calmGoldBase + calmGoldPerStep x step.")]
        [Range(0, 200)] public int calmGoldBase = 10;
        [Range(0f, 5f)] public float calmGoldPerStep = 0.2f;
        [Tooltip("3 different: upgrade stones drawn (min..max). TODO item 4 (plan_2026-12-05_todo.md 4): ForestRoll.Stones is " +
                 "drawn but not put in the bag yet; item 4 adds Bag.Stones += roll.Stones in ForestWalk.ApplyCalm.")]
        [Range(0, 5)] public int calmStonesMin = 1, calmStonesMax = 2;

        /// <summary>Old symbol weights (Monster, Exp, Stat, Chest) used for the odd / other symbols.</summary>
        public static int[] SymbolWeights(ForestRules r) => new[] { r.WMonster, r.WExp, r.WStat, r.WChest };

        public ForestPattern PickPattern(System.Random rng)
        {
            int t = Math.Max(0, wTriple), p = Math.Max(0, wPair), a = Math.Max(0, wAllDiff);
            int total = t + p + a;
            if (total <= 0) return ForestPattern.Pair;
            int u = rng.Next(total);
            return u < t ? ForestPattern.Triple : u < t + p ? ForestPattern.Pair : ForestPattern.AllDiff;
        }

        /// <summary>The 3 reel symbols of a pattern around the main symbol, odd / other symbols drawn by weight among the
        /// symbols not used yet, positions shuffled. odd = the lone symbol of a pair (main otherwise).</summary>
        public static ForestEvent[] Symbols(ForestPattern p, ForestEvent main, int[] weights, System.Random rng, out ForestEvent odd)
        {
            odd = main;
            switch (p)
            {
                case ForestPattern.Pair:
                {
                    odd = Draw(weights, rng, main);
                    var s = new[] { main, main, main };
                    s[rng.Next(3)] = odd;
                    return s;
                }
                case ForestPattern.AllDiff:
                {
                    var b = Draw(weights, rng, main);
                    var c = Draw(weights, rng, main, b);
                    var s = new[] { main, b, c };
                    for (int i = 2; i > 0; i--) { int j = rng.Next(i + 1); var x = s[i]; s[i] = s[j]; s[j] = x; }
                    return s;
                }
                default: return new[] { main, main, main };
            }
        }

        /// <summary>A symbol by weight, never one of `not` (weights of 0 fall back to an even pick among the rest).</summary>
        private static ForestEvent Draw(int[] w, System.Random rng, params ForestEvent[] not)
        {
            int total = 0;
            for (int i = 0; i < 4; i++) if (Array.IndexOf(not, (ForestEvent)i) < 0) total += Math.Max(0, w[i]);
            if (total <= 0)
            {
                for (int i = 0; i < 4; i++) if (Array.IndexOf(not, (ForestEvent)i) < 0) return (ForestEvent)i;
                return not[0];
            }
            int u = rng.Next(total);
            for (int i = 0; i < 4; i++)
            {
                if (Array.IndexOf(not, (ForestEvent)i) >= 0) continue;
                u -= Math.Max(0, w[i]);
                if (u < 0) return (ForestEvent)i;
            }
            return not[0];
        }
    }
}
