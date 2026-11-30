using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// One Slot Five level (Docs/SlotFive/brief_match3.md 12). Runner, AI and IntOpt / FloatOpt: SlotFiveLevel.cs.
namespace SlotFive
{
    /// <summary>
    /// One level: the overrides of a match against the foe bot. Every field left off (or at 1 for the foe multipliers,
    /// 1 / on for the foe AI) keeps the global tuning, so an empty LevelDef plays like no level.
    /// </summary>
    [CreateAssetMenu(fileName = "L00_Level", menuName = "Slot Five/Level")]
    public sealed class LevelDef : ScriptableObject
    {
        [Tooltip("Name shown in reports.")]
        public string title = "";
        [Tooltip("Player win rate this level aims for, % (only written in the difficulty report next to the measured one).")]
        [Range(0, 100)] public int targetWinRatePct = 50;
        [TextArea(2, 5)] public string notes = "";

        [Header("Fighters")]
        [Tooltip("sfPlayerMaxHp. Player starts at full hp.")]
        public IntOpt playerMaxHp;
        [Tooltip("sfFoeMaxHp. Foe starts at full hp.")]
        public IntOpt foeMaxHp;

        [Header("Foe values (x every chain value of a foe move)")]
        [Range(0.25f, 3f)] public float foeDamageMult = 1;
        [Range(0.25f, 3f)] public float foeHealMult = 1;
        [Range(0.25f, 3f)] public float foeShieldMult = 1;

        [Header("Foe AI")]
        [Tooltip("Chance per move that the foe plays its best (greedy) move; otherwise a random valid move. 1 = today's foe.")]
        [Range(0, 1)] public float foeSkill = 1;
        [Tooltip("Off: the foe scores moves as if every gem were normal (ignores Power / Nova and swap combos).")]
        public bool foeSeesSpecials = true;

        [Header("Icon spawn weights (sfW*, 0 = icon never spawns; keep 3+ icons above 0)")]
        [Tooltip("The element icon (Volt, icon 1).")]
        public IntOpt wElement;
        public IntOpt wBlade;
        public IntOpt wHeal;
        public IntOpt wShield;
        public IntOpt wLucky;
        [Tooltip("Mana icon (fills MP). 0 = no mana icon.")]
        public IntOpt wMana;

        [Header("Board rules")]
        public FloatOpt cascadeStep;
        public IntOpt powerMult;
        public IntOpt extraTurnMatchLen;
        public IntOpt extraTurnCascades;
        public IntOpt extraTurnMax;

        [Header("Start")]
        [Tooltip("Fixed seed: every play of this level starts on the same board and refills. Off = a new seed per match.")]
        public IntOpt seed;
        [Tooltip("Optional opening board: 7 rows of 7 letters, V volt, B blade, H heal, S shield, L lucky, M mana (or digits 1 4 5 6 7 8). " +
                 "Must have no run and at least one move. Empty = generated.")]
        public string[] startBoard = new string[0];

        // ------------------------------------------------------------ apply

        /// <summary>Copy of baseTuning with this level's overrides.</summary>
        public SlotFiveTuning ApplyTo(SlotFiveTuning baseTuning)
        {
            var t = baseTuning.Clone();
            t.sfPlayerMaxHp = playerMaxHp.Or(t.sfPlayerMaxHp);
            t.sfFoeMaxHp = foeMaxHp.Or(t.sfFoeMaxHp);
            t.sfWElement = wElement.Or(t.sfWElement);
            t.sfWBlade = wBlade.Or(t.sfWBlade);
            t.sfWHeal = wHeal.Or(t.sfWHeal);
            t.sfWShield = wShield.Or(t.sfWShield);
            t.sfWLucky = wLucky.Or(t.sfWLucky);
            t.sfWMana = wMana.Or(t.sfWMana);
            t.sfCascadeStep = cascadeStep.Or(t.sfCascadeStep);
            t.sfPowerMult = powerMult.Or(t.sfPowerMult);
            t.sfExtraTurnMatchLen = extraTurnMatchLen.Or(t.sfExtraTurnMatchLen);
            t.sfExtraTurnCascades = extraTurnCascades.Or(t.sfExtraTurnCascades);
            t.sfExtraTurnMax = extraTurnMax.Or(t.sfExtraTurnMax);
            return t;
        }

        public uint? FixedSeed => seed.use ? unchecked((uint)seed.value) : (uint?)null;

        public bool HasStartBoard => startBoard != null && startBoard.Any(r => !string.IsNullOrWhiteSpace(r));

        /// <summary>Setup of a match of this level (opening board), or null when there is nothing to set.</summary>
        public BattleSetup MakeSetup() => HasStartBoard ? new BattleSetup { Board = ParseBoard(startBoard) } : null;

        /// <summary>True when the foe plays exactly like the game without levels.</summary>
        public bool FoeAiIsDefault => foeSkill >= 1 && foeSeesSpecials;

        /// <summary>Problems that would break or distort a match; empty = fine.</summary>
        public List<string> Validate(SlotFiveTuning baseTuning)
        {
            var errors = new List<string>();
            var t = ApplyTo(baseTuning);
            var grid = new GridConfig(t);
            int live = grid.ActiveIcons.Count(i => grid.Weights[i] > 0);
            if (live < 3) errors.Add($"only {live} icon(s) can spawn; keep at least 3 weights above 0");
            if (t.sfPlayerMaxHp < 1 || t.sfFoeMaxHp < 1) errors.Add("max hp must be at least 1");
            if (HasStartBoard)
            {
                try
                {
                    var g = ParseBoard(startBoard);
                    if (g.Any(r => r.Any(v => !grid.ActiveIcons.Contains(v)))) errors.Add("start board uses an icon outside the match's icons");
                    if (Match3Rules.HasRun(g)) errors.Add("start board already has a run");
                    if (Match3Rules.FindMoves(g).Count == 0) errors.Add("start board has no valid move");
                }
                catch (ArgumentException e) { errors.Add(e.Message); }
            }
            return errors;
        }

        /// <summary>7 rows of 7 chars: V/1 volt, B/4 blade, H/5 heal, S/6 shield, L/7 lucky (spaces ignored).</summary>
        public static int[][] ParseBoard(string[] rows)
        {
            var lines = (rows ?? new string[0]).Select(r => (r ?? "").Replace(" ", "")).Where(r => r.Length > 0).ToArray();
            if (lines.Length != Match3Const.Size || lines.Any(r => r.Length != Match3Const.Size))
                throw new ArgumentException("Slot Five level: start board must be 7 rows of 7 letters");
            return lines.Select(r => r.Select(IconOf).ToArray()).ToArray();
        }

        private static int IconOf(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'V': case '1': return 1;
                case 'B': case '4': return 4;
                case 'H': case '5': return 5;
                case 'S': case '6': return 6;
                case 'L': case '7': return 7;
                case 'M': case '8': return 8;
                case '0': return 0;
                case '2': return 2;
                case '3': return 3;
                default: throw new ArgumentException($"Slot Five level: unknown start board letter '{c}' (use V B H S L)");
            }
        }
    }
}
