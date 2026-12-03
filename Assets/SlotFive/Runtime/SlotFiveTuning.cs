using System;
using UnityEngine;

namespace SlotFive
{
    /// <summary>Inspector range of one tuning key: [min, max] with a step (brief section 5, TUNING_RANGES).</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TuneAttribute : PropertyAttribute
    {
        public readonly float Min;
        public readonly float Max;
        public readonly float Step;

        public TuneAttribute(float min, float max, float step)
        {
            Min = min;
            Max = max;
            Step = step;
        }
    }

    /// <summary>
    /// Every Slot Five gameplay number (the sf* keys of the Phaser TUNING). Plain class so the pure logic and
    /// EditMode tests can use it without an asset; <see cref="SlotFiveTuningAsset"/> holds one for the game.
    /// Defaults are the values running at the start of C14 (brief 5.6).
    /// </summary>
    [Serializable]
    public sealed class SlotFiveTuning
    {
        // Icon set (brief v5 4.1.1). sfElement: 0 fire, 1 volt (Sét), 2 frost, 3 earth.
        [Tune(0, 3, 1)] public int sfElement = 1;
        [Tune(1, 60, 1)] public int sfWElement = 22;
        [Tune(1, 60, 1)] public int sfWBlade = 36;
        [Tune(1, 60, 1)] public int sfWHeal = 15;
        [Tune(1, 60, 1)] public int sfWShield = 15;
        [Tune(1, 60, 1)] public int sfWLucky = 12;
        /// <summary>Match-3 mana icon weight (brief_match3 14); 0 = no mana icon (slot version, old tunings).</summary>
        [Tune(0, 60, 1)] public int sfWMana = 0;

        // Base value of a 3-chain.
        [Tune(1, 120, 1)] public int sfBFire = 10;
        [Tune(1, 120, 1)] public int sfBVolt = 15;
        [Tune(1, 120, 1)] public int sfBFrost = 15;
        [Tune(1, 120, 1)] public int sfBEarth = 10;
        [Tune(1, 120, 1)] public int sfBBlade = 5;
        [Tune(1, 120, 1)] public int sfBHeal = 50;
        [Tune(1, 120, 1)] public int sfBShield = 20;
        [Tune(1, 6, 1)] public int sfLen4Mult = 2;
        /// <summary>MP of a 3-chain of mana (brief_match3 14).</summary>
        [Tune(1, 120, 1)] public int sfBMana = 20;
        /// <summary>Max MP of a fighter without progression stats.</summary>
        [Tune(10, 1000, 10)] public int sfMaxMp = 100;
        /// <summary>Critical hit damage, x (brief_match3 14).</summary>
        [Tune(1, 4, 0.05f)] public float sfCritMult = 1.5f;

        // Fighters and match.
        [Tune(40, 2000, 10)] public int sfPlayerMaxHp = 450;
        [Tune(40, 2000, 10)] public int sfFoeMaxHp = 440;
        [Tune(1, 999, 1)] public int sfSeed = 777;

        // Timing (display only, brief 5.3).
        [Tune(300, 1500, 50)] public int sfSpinBaseMs = 700;
        [Tune(80, 400, 10)] public int sfReelStopGapMs = 180;
        [Tune(0, 250, 10)] public int sfStopBounceMs = 120;
        [Tune(1, 5, 0.1f)] public float sfReelSpeed = 2.4f;
        [Tune(300, 2000, 100)] public int sfResolveMs = 900;
        [Tune(0, 800, 50)] public int sfBlankResolveMs = 300;
        [Tune(0, 1500, 50)] public int sfFoeDelayMs = 500;
        /// <summary>Pause before the player's free spin from a lucky chain starts by itself.</summary>
        [Tune(0, 1500, 50)] public int sfBonusDelayMs = 600;

        // Match-3 (Docs/SlotFive/brief_match3.md, 2026-11-30).
        /// <summary>Cascade wave k multiplies its chain values by 1 + sfCascadeStep * k.</summary>
        [Tune(0, 2, 0.05f)] public float sfCascadeStep = 0.5f;
        /// <summary>Lucky blast: 0 = the two neighbouring lines over the chain's span, 1 = the whole neighbouring lines.</summary>
        [Tune(0, 1, 1)] public int sfLuckyFullLine = 0;
        [Tune(80, 500, 10)] public int sfSwapMs = 180;
        [Tune(100, 800, 10)] public int sfInvalidSwapMs = 320;
        [Tune(80, 800, 10)] public int sfClearMs = 260;
        [Tune(80, 800, 10)] public int sfFallMs = 240;
        /// <summary>Special gems (brief_match3 8): a chain holding a Power gem multiplies its value by this.</summary>
        [Tune(1, 4, 1)] public int sfPowerMult = 2;
        /// <summary>Extra turn (brief_match3 11), trigger (a): a match of at least this many gems in any wave (run of 4+, L / T / + group of 5+).</summary>
        [Tune(3, 8, 1)] public int sfExtraTurnMatchLen = 4;
        /// <summary>Extra turn trigger (b): a move with at least this many cascade waves (the first included).</summary>
        [Tune(2, 8, 1)] public int sfExtraTurnCascades = 3;
        /// <summary>Most extra turns one side can take in a row (sfExtraTurnStack 0), or the most moves one side can
        /// have banked (sfExtraTurnStack 1).</summary>
        [Tune(0, 5, 1)] public int sfExtraTurnMax = 1;
        /// <summary>1 = extra turns stack (brief_match3 16, 2026-12-03, like the art lead's reference video: "Còn 1 lượt"
        /// then a combo during it gives "Còn 2 lượt"). Every qualifying move adds to a bank of moves (capped at
        /// sfExtraTurnMax), each move spends one. 0 = the old rule (at most sfExtraTurnMax extra turns in a row).</summary>
        [Tune(0, 1, 1)] public int sfExtraTurnStack = 0;
        /// <summary>Stacking only: moves a big move adds (a Nova went off or was made, a match of 5+, or
        /// sfExtraTurnBigCascades+ waves). A plain qualifying move adds 1.</summary>
        [Tune(1, 3, 1)] public int sfExtraTurnBigGain = 2;
        /// <summary>Stacking only: waves (the first included) that make a move "big".</summary>
        [Tune(3, 10, 1)] public int sfExtraTurnBigCascades = 5;
        /// <summary>Stacking only: most moves in one turn (the first included); then the turn passes and the bank is
        /// dropped. 0 = no limit. Art lead 2026-12-03: 4 (without it bot turns ran to 8-12 moves).</summary>
        [Tune(0, 10, 1)] public int sfExtraTurnTurnMax = 0;

        // Cast (brief 4.10): display only, never touches rules or the sim outcome.
        [Tune(0, 400, 10)] public int sfCastDelayMs = 150;
        [Tune(0, 300, 10)] public int sfCastStaggerMs = 120;
        [Tune(150, 800, 10)] public int sfCastFlightMs = 350;
        [Tune(0, 600, 10)] public int sfCastTailMs = 250;

        // Fast mode (brief 4.11): every timing key k becomes round(k * sfFastFactor).
        [Tune(0.1f, 1, 0.05f)] public float sfFastFactor = 0.35f;

        public SlotFiveTuning Clone() => (SlotFiveTuning)MemberwiseClone();

        /// <summary>Weight key of an icon (sfW*), or sfWElement for the match element.</summary>
        public int WeightOf(int icon)
        {
            switch (icon)
            {
                case 4: return sfWBlade;
                case 5: return sfWHeal;
                case 6: return sfWShield;
                case 7: return sfWLucky;
                case 8: return sfWMana;
                default: return icon == sfElement ? sfWElement : 0;
            }
        }

        /// <summary>Base value of a 3-chain per icon (sfB*); lucky has none.</summary>
        public int BaseOf(int icon)
        {
            switch (icon)
            {
                case 0: return sfBFire;
                case 1: return sfBVolt;
                case 2: return sfBFrost;
                case 3: return sfBEarth;
                case 4: return sfBBlade;
                case 5: return sfBHeal;
                case 6: return sfBShield;
                case 8: return sfBMana;
                default: return 0;
            }
        }
    }

    /// <summary>Measurement rules of the balance sim (brief C4, C10, 5.3), not tuning values.</summary>
    public static class SlotFiveSimRules
    {
        /// <summary>Assumed time a player takes to press spin, added once per player turn.</summary>
        public const int PlayerPressMs = 600;
        /// <summary>A simulated match still playing after this many spins is cut and counted as unfinished.</summary>
        public const int MaxTurns = 2000;
        /// <summary>COMEBACK_GAP in percentage points of hp ratio.</summary>
        public const int ComebackGapPct = 20;
    }
}
