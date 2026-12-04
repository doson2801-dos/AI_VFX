using System;
using System.Collections.Generic;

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
        /// <summary>No spin limit (art lead 2026-12-04 "bỏ giới hạn 15 lần quay, quay thoải mái"); the game turns it on.</summary>
        public bool UnlimitedSpins;
        /// <summary>Respawn checkpoints in % of the walk (art lead 2026-12-04: "chết thì reset tiến trình về mốc hồi sinh, tạm 0 và
        /// 50%"). Set: a lost fight (king too) goes back to the last checkpoint at or below the step; null = the old step-back.</summary>
        public int[] CheckpointPcts;
        /// <summary>Step of the last checkpoint at or below `step` (0 when none).</summary>
        public int CheckpointAtOrBelow(int step)
        {
            int best = 0;
            if (CheckpointPcts == null) return 0;
            foreach (int pct in CheckpointPcts)
            {
                int cs = (int)Math.Floor(Steps * pct / 100.0);
                if (cs <= step && cs > best) best = cs;
            }
            return best;
        }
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
        /// <summary>Gold into the bag for a won fight (ux-spec 11.1); lost like EXP (LossShare) on a defeat.</summary>
        public int GoldWinNormal = 20, GoldWinElite = 60, GoldWinChief = 150, GoldWinKing = 400;
        /// <summary>Lowest rarity of the king's gold chest (brief 2.5: always Purple or better).</summary>
        public GearRarity KingChestMinRarity = GearRarity.Purple;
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
        /// <summary>Monster roster id from the level table (IForestSpawnSource); null without a table.</summary>
        public string MonsterId;       // Monster
    }

    /// <summary>A chest in the bag, waiting for NHẬN TÚI (opened then, ux-spec 11.2). Level = where it was found.</summary>
    public struct ChestEntry
    {
        public ForestChest Tier;
        public int Level;
        public GearRarity MinRarity;
        public ChestEntry(ForestChest tier, int level, GearRarity minRarity = GearRarity.White) { Tier = tier; Level = level; MinRarity = minRarity; }
        public override string ToString() => $"{Tier} Lv{Level}" + (MinRarity > GearRarity.White ? $" >={MinRarity}" : "");
    }

    /// <summary>Per-tier chest counts read from / written to the bag's chest list (kept so older code and tests using
    /// Bag.Chests[tier] still work). Setting a count adds entries at DefaultLevel[tier] or removes the last ones.</summary>
    public sealed class ChestTally
    {
        /// <summary>Level given to chests added by count only (old saves / tests): wood 3, silver 5, gold 8.</summary>
        public static readonly int[] DefaultLevel = { 3, 5, 8 };
        private readonly List<ChestEntry> _list;
        internal ChestTally(List<ChestEntry> list) { _list = list; }
        public int Length => 3;
        public int this[int tier]
        {
            get { int n = 0; foreach (var c in _list) if ((int)c.Tier == tier) n++; return n; }
            set
            {
                int have = this[tier];
                for (; have < value; have++) _list.Add(new ChestEntry((ForestChest)tier, DefaultLevel[tier]));
                for (int i = _list.Count - 1; i >= 0 && have > value; i--)
                    if ((int)_list[i].Tier == tier) { _list.RemoveAt(i); have--; }
            }
        }
    }

    /// <summary>Loot picked up in the forest, not yet taken home.</summary>
    public sealed class ForestBag
    {
        public int Exp;
        public int Gold;
        public readonly int[] Stats = new int[3];
        /// <summary>Chests in the order they were found (opened in this order).</summary>
        public readonly List<ChestEntry> ChestList = new List<ChestEntry>();
        public readonly ChestTally Chests;
        public ForestBag() { Chests = new ChestTally(ChestList); }
        public int StatCount => Stats[0] + Stats[1] + Stats[2];
        public int ChestCount => ChestList.Count;
        public bool Empty => Exp == 0 && Gold == 0 && StatCount == 0 && ChestCount == 0;
        public void Clear() { Exp = 0; Gold = 0; Array.Clear(Stats, 0, 3); ChestList.Clear(); }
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
        /// <summary>Level table (Docs/Design/slotfive-monster-levels.md 5.6); null = the old rules (LevelOf, TierOdds).</summary>
        public IForestSpawnSource Spawns;
        /// <summary>Monster ids beaten on this walk (whole map, cleared by a forest reset). An elite / chief in here is not met
        /// again; a lost fight does not count, that monster can come back (art lead 2026-12-03).</summary>
        public readonly HashSet<string> Beaten = new HashSet<string>();
        /// <summary>Set: every spin draws from its own Random(SpinSeed(BaseSeed, Spun)), so a saved walk replays the same
        /// after a reload. Null (default): one Random for the whole walk (old behaviour).</summary>
        public int? BaseSeed;
        /// <summary>Spins rolled on this walk (saved with BaseSeed).</summary>
        public int Spun;
        private Random _rng;

        public ForestWalk(ForestRules rules = null, int seed = 1)
        {
            Rules = rules ?? new ForestRules();
            SpinsLeft = Rules.SpinsPerDay;
            _rng = new Random(seed);
        }

        public float Depth => Rules.Steps <= 0 ? 0f : Step / (float)Rules.Steps;
        public bool CanSpin => (Rules.UnlimitedSpins || SpinsLeft > 0) && Pending == null && !Cleared;

        public void NewDay() => SpinsLeft = Rules.SpinsPerDay;
        public void Reseed(int seed) => _rng = new Random(seed);

        /// <summary>Seed of spin number `spin` of a walk seeded `baseSeed` (stable integer hash).</summary>
        public static int SpinSeed(int baseSeed, int spin)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)baseSeed) * 16777619u;
                h = (h ^ (uint)spin) * 16777619u;
                h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12;
                return (int)(h & 0x7fffffff);
            }
        }

        /// <summary>Elite / chief odds at a step: the level table's when it has the step, else ForestRules'.</summary>
        public void OddsAt(int step, out float elite, out float chief)
        {
            if (Spawns != null && Spawns.TierOdds(step, out elite, out chief)) return;
            TierOdds(Rules, Rules.Steps <= 0 ? 0f : step / (float)Rules.Steps, out elite, out chief);
        }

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
            if (!Rules.UnlimitedSpins) SpinsLeft--;
            if (BaseSeed.HasValue) _rng = new Random(SpinSeed(BaseSeed.Value, Spun));
            Spun++;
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
                    OddsAt(Step, out float elite, out float chief);
                    double u = _rng.NextDouble();
                    roll.Tier = !ChiefBeaten && d >= Rules.ChiefPityFrom ? ForestTier.Chief
                        : u < chief ? ForestTier.Chief : u < chief + elite ? ForestTier.Elite : ForestTier.Normal;
                }
            }
            switch (roll.Event)
            {
                case ForestEvent.Monster:
                    roll.Level = LevelOf(roll.Tier, d);
                    if (Spawns != null)
                    {
                        // elites / chiefs already beaten on this walk are not met again: an empty tier drops to the
                        // tier below (chief -> elite -> normal); the king never drops (art lead 2026-12-03)
                        var tier = roll.Tier;
                        var sp = Spawns.Pick(Step, tier, _rng, Beaten);
                        while (!sp.HasValue && (tier == ForestTier.Chief || tier == ForestTier.Elite))
                        {
                            tier = tier - 1;
                            sp = Spawns.Pick(Step, tier, _rng, Beaten);
                        }
                        if (sp.HasValue)
                        {
                            roll.Tier = tier;
                            roll.MonsterId = sp.Value.Id;
                            roll.Level = sp.Value.Level;
                        }
                    }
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
                    Bag.ChestList.Add(new ChestEntry(roll.Chest, LevelOf(ForestTier.Normal, d)));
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

        public int GoldForWin(ForestTier tier) =>
            tier == ForestTier.King ? Rules.GoldWinKing : tier == ForestTier.Chief ? Rules.GoldWinChief
            : tier == ForestTier.Elite ? Rules.GoldWinElite : Rules.GoldWinNormal;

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
                Bag.Gold += GoldForWin(f.Tier);
                if (!string.IsNullOrEmpty(f.MonsterId)) Beaten.Add(f.MonsterId);
                // with a level table the chest carries the fight's level (spec 5.6); without, the old fixed levels
                bool tableLv = !string.IsNullOrEmpty(f.MonsterId) && f.Level > 0;
                if (f.Tier == ForestTier.Chief) { ChiefBeaten = true; Bag.ChestList.Add(new ChestEntry(ForestChest.Gold, tableLv ? f.Level : Rules.ChiefLv)); }
                if (f.Tier == ForestTier.King)
                {
                    Cleared = true;
                    Bag.ChestList.Add(new ChestEntry(ForestChest.Gold, tableLv ? f.Level : Rules.KingLv, Rules.KingChestMinRarity));
                }
                return;
            }
            LoseShare();
            if (Rules.CheckpointPcts != null) { Step = Rules.CheckpointAtOrBelow(Step); return; }
            Step = f.Tier == ForestTier.King
                ? (int)Math.Round(Rules.Steps * Rules.KingLossDepth)
                : Math.Max(0, Step - Rules.LossSteps);
        }

        /// <summary>Pending fight as text for the save ("tier|level|step|id"), "" when none.</summary>
        public static string EncodePending(ForestRoll? p) =>
            p == null ? "" : $"{(int)p.Value.Tier}|{p.Value.Level}|{p.Value.Step}|{p.Value.MonsterId ?? ""}";

        /// <summary>Reads EncodePending text; null when empty or broken.</summary>
        public static ForestRoll? DecodePending(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var a = s.Split('|');
            if (a.Length < 3 || !int.TryParse(a[0], out int tier) || !int.TryParse(a[1], out int lv) || !int.TryParse(a[2], out int step)) return null;
            if (tier < 0 || tier > (int)ForestTier.King) return null;
            string id = a.Length > 3 && a[3].Length > 0 ? a[3] : null;
            return new ForestRoll { Event = ForestEvent.Monster, Tier = (ForestTier)tier, Level = lv, Step = step, MonsterId = id };
        }

        /// <summary>ceil(n x LossShare), rounded first so 100 x 0.3 is 30, not 31.</summary>
        private int CeilShare(int n) => (int)Math.Ceiling(Math.Round(n * (double)Rules.LossShare, 4));

        /// <summary>Takes ceil(LossShare x items) from the bag, chests first (best chest first, the last found of a tier
        /// first), then stats; then ceil(LossShare) of the EXP and of the bag gold (wallet gold / diamonds are never lost).</summary>
        public void LoseShare()
        {
            int items = Bag.ChestCount + Bag.StatCount;
            int take = CeilShare(items);
            for (int c = 2; c >= 0 && take > 0; c--)
                for (int i = Bag.ChestList.Count - 1; i >= 0 && take > 0; i--)
                    if ((int)Bag.ChestList[i].Tier == c) { Bag.ChestList.RemoveAt(i); take--; }
            for (int s = 0; s < 3 && take > 0; s++)
                while (Bag.Stats[s] > 0 && take > 0) { Bag.Stats[s]--; take--; }
            Bag.Exp -= CeilShare(Bag.Exp);
            Bag.Gold -= CeilShare(Bag.Gold);
        }
    }

    /// <summary>The hero's long-term progress fed by the forest bag (level from EXP, base stat points).</summary>
    public sealed class ForestHero
    {
        /// <summary>Free points per level above 1 (brief 1).</summary>
        public const int PointsPerLevel = 3;
        public int Level = 1, Exp;
        public readonly int[] BonusStats = new int[3];   // found in the forest (+1 each)
        public readonly int[] Allocated = new int[3];    // free points spent (ux-spec 11.4)
        public readonly int[] Trained = new int[3];      // points bought with gold (StatTraining)
        /// <summary>EXP per level step: next level needs ExpPerLevel x level (100 by default; the game uses 50 since 2026-12-04,
        /// art lead "lv người chơi tăng quá chậm").</summary>
        public int ExpPerLevel = 100;
        public int ExpToNext => ExpPerLevel * Math.Max(1, Level);

        /// <summary>Base points every stat has at a level: 5 + (Level-1). Also the combat reference (ux-spec 11.3).</summary>
        public static int Reference(int level) => 5 + (Math.Max(1, level) - 1);

        /// <summary>Base stat points (5 each at lv 1, +1 each per level) + found + allocated + trained (gear: HeroStatCalc).</summary>
        public int StatTotal(ForestStat s) => Reference(Level) + BonusStats[(int)s] + Allocated[(int)s] + Trained[(int)s];
        /// <summary>Free points left: 3 x (Level-1) - spent.</summary>
        public int FreePoints => Math.Max(0, PointsPerLevel * (Level - 1) - (Allocated[0] + Allocated[1] + Allocated[2]));

        /// <summary>Spends one free point on a stat; false (nothing changes) when none is left.</summary>
        public bool Allocate(ForestStat s)
        {
            if (FreePoints <= 0) return false;
            Allocated[(int)s]++;
            return true;
        }

        /// <summary>Moves EXP and stat points of the bag into the hero (chests and gold: see the overload / MetaState.ClaimBag).
        /// Returns the levels gained.</summary>
        public int TakeHome(ForestBag bag)
        {
            int gained = GainExp(bag.Exp);
            for (int i = 0; i < 3; i++) BonusStats[i] += bag.Stats[i];
            return gained;
        }

        /// <summary>Adds EXP straight to the hero (art lead 2026-12-04: EXP from a find or a win counts at once, not at
        /// NHẬN TÚI). Returns the levels gained.</summary>
        public int GainExp(int exp)
        {
            int before = Level;
            Exp += Math.Max(0, exp);
            while (Exp >= ExpToNext) { Exp -= ExpToNext; Level++; }
            return Level - before;
        }

        /// <summary>TakeHome plus the bag gold into the wallet.</summary>
        public int TakeHome(ForestBag bag, MetaWallet wallet)
        {
            wallet?.Add(Currency.Gold, bag.Gold, CurrencySource.Bag);
            return TakeHome(bag);
        }
    }
}
