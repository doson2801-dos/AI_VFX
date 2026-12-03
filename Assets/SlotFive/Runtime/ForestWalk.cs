using System;

namespace SlotFive
{
    /// <summary>
    /// "Đi dạo Rừng Sương" (Docs/SlotFive/brief_forest_slot.md 2): each spin is one step deeper into the forest. Pure logic,
    /// no Unity: the view (SlotFiveGame.Forest.cs) rolls, shows the event, starts the fight and reports the result back.
    /// Numbers are the brief's proposals (2.1 - 2.5) and live in <see cref="ForestRules"/>.
    /// </summary>
    public enum ForestEvent { Monster, Exp, Stat, Chest }
    public enum ForestTier { Normal, Elite, Chief, King }
    public enum ForestChest { Wood, Silver, Gold }
    public enum ForestStat { Strength, Agility, Vitality }   // Cường lực, Thân pháp, Thể lực

    public sealed class ForestRules
    {
        public int Steps = 30;
        public int SpinsPerDay = 15;
        public int WMonster = 40, WExp = 30, WStat = 20, WChest = 10;
        /// <summary>Elite share of monster events = EliteSlope x depth.</summary>
        public float EliteSlope = 0.40f;
        /// <summary>Chief share = ChiefSlope x (depth - ChiefFrom), from ChiefFrom on.</summary>
        public float ChiefSlope = 0.28f, ChiefFrom = 0.25f;
        /// <summary>From this depth, with no chief beaten yet, the next monster is a chief.</summary>
        public float ChiefPityFrom = 0.80f;
        public int NormalLvFrom = 3, NormalLvTo = 8, EliteLv = 11, ChiefLv = 16, KingLv = 25;
        public int ExpBase = 20, ExpPerStep = 2;
        public int ExpWinNormal = 30, ExpWinElite = 80, ExpWinChief = 200, ExpWinKing = 500;
        public float ChestSilverFrom = 0.40f, ChestGoldFrom = 0.80f;
        /// <summary>A lost fight loses this share of the bag (rounded up, chests first) and steps back once.</summary>
        public float LossShare = 0.30f;
        public int LossSteps = 1;
        /// <summary>Losing to the king walks back to this depth.</summary>
        public float KingLossDepth = 0.90f;
        public static int ExpToNext(int level) => 100 * Math.Max(1, level);
    }

    /// <summary>What one spin found.</summary>
    public struct ForestRoll
    {
        public ForestEvent Event;
        public ForestTier Tier;        // Monster
        public int Level;              // Monster
        public int Exp;                // Exp
        public ForestStat Stat;        // Stat
        public ForestChest Chest;      // Chest
        public int Step;               // step reached by this spin (1..Steps)
    }

    /// <summary>Loot picked up in the forest, not yet taken home.</summary>
    public sealed class ForestBag
    {
        public int Exp;
        public readonly int[] Stats = new int[3];
        public readonly int[] Chests = new int[3];
        public int StatCount => Stats[0] + Stats[1] + Stats[2];
        public int ChestCount => Chests[0] + Chests[1] + Chests[2];
        public bool Empty => Exp == 0 && StatCount == 0 && ChestCount == 0;
        public void Clear() { Exp = 0; Array.Clear(Stats, 0, 3); Array.Clear(Chests, 0, 3); }
    }

    public sealed class ForestWalk
    {
        public readonly ForestRules Rules;
        public int Step;                 // 0 .. Rules.Steps
        public int SpinsLeft;
        public bool ChiefBeaten;
        public bool Cleared;             // the king is beaten: map passed
        public readonly ForestBag Bag = new ForestBag();
        /// <summary>The fight being played (set by Roll on a monster), null when none.</summary>
        public ForestRoll? Pending;
        private Random _rng;

        public ForestWalk(ForestRules rules = null, int seed = 1)
        {
            Rules = rules ?? new ForestRules();
            SpinsLeft = Rules.SpinsPerDay;
            _rng = new Random(seed);
        }

        public float Depth => Rules.Steps <= 0 ? 0f : Step / (float)Rules.Steps;
        public bool CanSpin => SpinsLeft > 0 && Pending == null && !Cleared;

        public void NewDay() => SpinsLeft = Rules.SpinsPerDay;
        public void Reseed(int seed) => _rng = new Random(seed);

        /// <summary>Monster tier odds (elite, chief) at a depth, before the pity rule.</summary>
        public static void TierOdds(ForestRules r, float depth, out float elite, out float chief)
        {
            elite = Math.Max(0f, r.EliteSlope * depth);
            chief = depth > r.ChiefFrom ? r.ChiefSlope * (depth - r.ChiefFrom) : 0f;
            if (elite + chief > 1f) { float k = 1f / (elite + chief); elite *= k; chief *= k; }
        }

        /// <summary>One spin = one step. The last step always meets the king.</summary>
        public ForestRoll Roll()
        {
            if (!CanSpin) throw new InvalidOperationException("no spin left / a fight is pending / forest cleared");
            SpinsLeft--;
            Step = Math.Min(Rules.Steps, Step + 1);
            var roll = new ForestRoll { Step = Step };
            float d = Depth;
            if (Step >= Rules.Steps)
            {
                roll.Event = ForestEvent.Monster;
                roll.Tier = ForestTier.King;
            }
            else
            {
                int total = Rules.WMonster + Rules.WExp + Rules.WStat + Rules.WChest;
                int pick = _rng.Next(total);
                roll.Event = pick < Rules.WMonster ? ForestEvent.Monster
                    : pick < Rules.WMonster + Rules.WExp ? ForestEvent.Exp
                    : pick < Rules.WMonster + Rules.WExp + Rules.WStat ? ForestEvent.Stat : ForestEvent.Chest;
                if (roll.Event == ForestEvent.Monster)
                {
                    TierOdds(Rules, d, out float elite, out float chief);
                    double u = _rng.NextDouble();
                    roll.Tier = !ChiefBeaten && d >= Rules.ChiefPityFrom ? ForestTier.Chief
                        : u < chief ? ForestTier.Chief : u < chief + elite ? ForestTier.Elite : ForestTier.Normal;
                }
            }
            switch (roll.Event)
            {
                case ForestEvent.Monster:
                    roll.Level = LevelOf(roll.Tier, d);
                    Pending = roll;
                    break;
                case ForestEvent.Exp:
                    roll.Exp = Rules.ExpBase + Rules.ExpPerStep * Step;
                    Bag.Exp += roll.Exp;
                    break;
                case ForestEvent.Stat:
                    roll.Stat = (ForestStat)_rng.Next(3);
                    Bag.Stats[(int)roll.Stat]++;
                    break;
                case ForestEvent.Chest:
                    roll.Chest = ChestAt(d);
                    Bag.Chests[(int)roll.Chest]++;
                    break;
            }
            return roll;
        }

        public ForestChest ChestAt(float depth) =>
            depth >= Rules.ChestGoldFrom ? ForestChest.Gold : depth >= Rules.ChestSilverFrom ? ForestChest.Silver : ForestChest.Wood;

        public int LevelOf(ForestTier tier, float depth)
        {
            switch (tier)
            {
                case ForestTier.Elite: return Rules.EliteLv;
                case ForestTier.Chief: return Rules.ChiefLv;
                case ForestTier.King: return Rules.KingLv;
                default: return Rules.NormalLvFrom + (int)Math.Round((Rules.NormalLvTo - Rules.NormalLvFrom) * Math.Min(1f, depth));
            }
        }

        public int ExpForWin(ForestTier tier) =>
            tier == ForestTier.King ? Rules.ExpWinKing : tier == ForestTier.Chief ? Rules.ExpWinChief
            : tier == ForestTier.Elite ? Rules.ExpWinElite : Rules.ExpWinNormal;

        /// <summary>Result of the pending fight. Win: EXP (+ gold chest from a chief / the king) into the bag.
        /// Loss: lose LossShare of the bag and step back (the king: back to KingLossDepth).</summary>
        public void FightEnded(bool won)
        {
            if (Pending == null) return;
            var f = Pending.Value;
            Pending = null;
            if (won)
            {
                Bag.Exp += ExpForWin(f.Tier);
                if (f.Tier == ForestTier.Chief) { ChiefBeaten = true; Bag.Chests[(int)ForestChest.Gold]++; }
                if (f.Tier == ForestTier.King) { Cleared = true; Bag.Chests[(int)ForestChest.Gold]++; }
                return;
            }
            LoseShare();
            Step = f.Tier == ForestTier.King
                ? (int)Math.Round(Rules.Steps * Rules.KingLossDepth)
                : Math.Max(0, Step - Rules.LossSteps);
        }

        /// <summary>ceil(n x LossShare), rounded first so 100 x 0.3 is 30, not 31.</summary>
        private int CeilShare(int n) => (int)Math.Ceiling(Math.Round(n * (double)Rules.LossShare, 4));

        /// <summary>Takes ceil(LossShare x items) from the bag, chests first (best chest first), then stats, then EXP.</summary>
        public void LoseShare()
        {
            int items = Bag.ChestCount + Bag.StatCount;
            int take = CeilShare(items);
            for (int c = 2; c >= 0 && take > 0; c--)
                while (Bag.Chests[c] > 0 && take > 0) { Bag.Chests[c]--; take--; }
            for (int s = 0; s < 3 && take > 0; s++)
                while (Bag.Stats[s] > 0 && take > 0) { Bag.Stats[s]--; take--; }
            Bag.Exp -= CeilShare(Bag.Exp);
        }
    }

    /// <summary>The hero's long-term progress fed by the forest bag (level from EXP, base stat points).</summary>
    public sealed class ForestHero
    {
        public int Level = 1, Exp;
        public readonly int[] BonusStats = new int[3];   // found in the forest (+1 each)
        public int ExpToNext => ForestRules.ExpToNext(Level);

        /// <summary>Base stat points (brief 1: 5 each at lv 1, +1 each per level) plus the ones found.</summary>
        public int StatTotal(ForestStat s) => 5 + (Level - 1) + BonusStats[(int)s];
        /// <summary>Free points to spend (3 per level after 1); spending is not made yet.</summary>
        public int FreePoints => 3 * (Level - 1);

        /// <summary>Moves the bag into the hero. Chests stay counted by the caller (equipment is not made yet).
        /// Returns the levels gained.</summary>
        public int TakeHome(ForestBag bag)
        {
            int before = Level;
            Exp += bag.Exp;
            while (Exp >= ExpToNext) { Exp -= ExpToNext; Level++; }
            for (int i = 0; i < 3; i++) BonusStats[i] += bag.Stats[i];
            return Level - before;
        }
    }
}
