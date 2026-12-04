using System;
using System.Collections.Generic;
using System.Globalization;

namespace SlotFive
{
    /// <summary>One difficulty question: the reference hero of HeroLevel against monster Def at Level.</summary>
    public struct DifficultyQuery
    {
        public MonsterDef Def;
        public string Id;
        public int Level, HeroLevel;
        public float HpScale, AttackScale;
        public bool IsBoss;
        /// <summary>Monster AI of the fight (Encounter.FoeSkill); &lt; 0 = from the level gap band.</summary>
        public float FoeSkill;
        public bool FoeSees;

        public DifficultyQuery(string id, MonsterDef def, int level, int heroLevel, float hpScale = 1f, float attackScale = 1f, bool isBoss = false)
        {
            Id = id; Def = def; Level = level; HeroLevel = heroLevel; HpScale = hpScale; AttackScale = attackScale; IsBoss = isBoss;
            FoeSkill = -1f; FoeSees = false;
        }

        public DifficultyQuery At(int level) { var q = this; q.Level = level; return q; }
    }

    /// <summary>A measured point (bot matches).</summary>
    [Serializable]
    public struct SimPoint
    {
        public float winPct, avgMoves, unfinishedPct;
        public int matches;
    }

    /// <summary>Storage of measured points (Editor: Library/SlotFive/forest_sim_cache.json; tests: memory).</summary>
    public interface ISimCacheStore
    {
        bool TryGet(string key, out SimPoint p);
        void Put(string key, SimPoint p);
    }

    public sealed class MemorySimCache : ISimCacheStore
    {
        public readonly Dictionary<string, SimPoint> Points = new Dictionary<string, SimPoint>();
        public bool TryGet(string key, out SimPoint p) => Points.TryGetValue(key, out p);
        public void Put(string key, SimPoint p) => Points[key] = p;
    }

    /// <summary>Win % of the reference hero (Docs/Design/slotfive-monster-levels.md 4.4).</summary>
    public interface IDifficultyOracle
    {
        /// <summary>Predicted win % for every level lvMin..lvMax (index 0 = lvMin), non-increasing in level.</summary>
        double[] Curve(DifficultyQuery q, int lvMin, int lvMax);
        /// <summary>Measured win % at q.Level, null when not measured.</summary>
        double? Measured(DifficultyQuery q);
    }

    /// <summary>
    /// Formula guess: logistic in the score S (MonsterDifficulty.Score). win% = 100 / (1 + exp((S - Center) / Width)).
    /// Center / Width are rough (fit by eye on the 2026-12-03 bot numbers); only used where nothing is measured.
    /// </summary>
    public sealed class FormulaOracle : IDifficultyOracle
    {
        public readonly ProgressionRules Rules;
        public readonly SlotFiveTuning Tuning;
        public readonly MetaRules Meta;
        public double Center = 0.55, Width = 0.22;

        public FormulaOracle(ProgressionRules rules, SlotFiveTuning tuning, MetaRules meta)
        {
            Rules = rules ?? new ProgressionRules(); Tuning = tuning ?? new SlotFiveTuning(); Meta = meta ?? new MetaRules();
        }

        public double WinPct(DifficultyQuery q)
        {
            var hero = MonsterDifficulty.RefHero(Meta, q.HeroLevel);
            double s = MonsterDifficulty.Score(Rules, Tuning, hero, q.Def, q.Level, q.HpScale, q.AttackScale);
            return 100.0 / (1 + Math.Exp((s - Center) / Width));
        }

        public double[] Curve(DifficultyQuery q, int lvMin, int lvMax)
        {
            var c = new double[Math.Max(0, lvMax - lvMin + 1)];
            for (int i = 0; i < c.Length; i++) c[i] = WinPct(q.At(lvMin + i));
            return c;
        }

        public double? Measured(DifficultyQuery q) => null;
    }

    /// <summary>
    /// Bot measure (EncounterRunner.Run, deterministic) with a cache. Curve: measured points made non-increasing
    /// (pool adjacent violators), gaps filled along the formula's shape; no point measured = the formula.
    /// </summary>
    public sealed class SimOracle : IDifficultyOracle
    {
        public readonly ProgressionRules Rules;
        public readonly SlotFiveTuning Tuning;
        public readonly MetaRules Meta;
        public readonly int Matches;
        public readonly uint SeedBase;
        public readonly ISimCacheStore Store;
        /// <summary>Hash of rules + tuning + meta: part of every cache key, so a tuning change measures again.</summary>
        public readonly string RulesHash;
        public readonly FormulaOracle Formula;
        /// <summary>Bot runs made by Measure (not served from the cache).</summary>
        public int Runs;
        public double RunMs;

        public SimOracle(ProgressionRules rules, SlotFiveTuning tuning, MetaRules meta, int matches, uint seedBase, ISimCacheStore store, string rulesHash)
        {
            Rules = rules ?? new ProgressionRules(); Tuning = tuning ?? new SlotFiveTuning(); Meta = meta ?? new MetaRules();
            Matches = Math.Max(1, matches); SeedBase = seedBase; Store = store ?? new MemorySimCache(); RulesHash = rulesHash ?? "";
            Formula = new FormulaOracle(Rules, Tuning, Meta);
        }

        public static string DefHash(MonsterDef d) => d == null ? "plain" : ForestLevelGenerator.Hash(string.Format(CultureInfo.InvariantCulture,
            "{0:0.###}|{1:0.###}|{2:0.##}|{3:0.##}|{4:0.##}|{5}|{6}", d.hpMult, d.attackMult, d.critPct, d.accuracyPct, d.dodgePct, d.armor, d.isBoss));

        public string Key(DifficultyQuery q) => string.Format(CultureInfo.InvariantCulture, "{0}|{1}|L{2}|H{3}|s{4:0.###}x{5:0.###}|b{6}|{7}|n{8}|seed{9}{10}",
            q.Id, DefHash(q.Def), q.Level, q.HeroLevel, q.HpScale, q.AttackScale, q.IsBoss ? 1 : 0, RulesHash, Matches, SeedBase,
            q.FoeSkill >= 0f ? string.Format(CultureInfo.InvariantCulture, "|ai{0:0.###}{1}", q.FoeSkill, q.FoeSees ? "s" : "") : "");

        public bool IsMeasured(DifficultyQuery q) => Store.TryGet(Key(q), out _);

        /// <summary>Measured point (runs the bot when not cached).</summary>
        public SimPoint Measure(DifficultyQuery q)
        {
            string key = Key(q);
            if (Store.TryGet(key, out var p)) return p;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var e = new Encounter(Rules, MonsterDifficulty.RefHero(Meta, q.HeroLevel), q.Def, q.Level, q.IsBoss, q.Id, q.HpScale, q.AttackScale)
                { FoeSkill = q.FoeSkill, FoeSeesSpecials = q.FoeSees };
            var r = EncounterRunner.Run(e, Tuning, new LevelRunOptions { Matches = Matches, SeedBase = SeedBase });
            RunMs += sw.Elapsed.TotalMilliseconds;
            Runs++;
            p = new SimPoint { winPct = (float)r.WinRatePct, avgMoves = (float)r.AvgMoves, unfinishedPct = 100f * r.Unfinished / Math.Max(1, r.Matches), matches = r.Matches };
            Store.Put(key, p);
            return p;
        }

        public double? Measured(DifficultyQuery q) => Store.TryGet(Key(q), out var p) ? p.winPct : (double?)null;

        public double[] Curve(DifficultyQuery q, int lvMin, int lvMax)
        {
            int n = Math.Max(0, lvMax - lvMin + 1);
            var raw = new double?[n];
            for (int i = 0; i < n; i++) raw[i] = Measured(q.At(lvMin + i));
            var f = Formula.Curve(q, lvMin, lvMax);
            return Smooth(raw, f);
        }

        /// <summary>Non-increasing fit of the measured points; unmeasured levels follow the formula's shape from the
        /// nearest fitted points (interpolated between two, shifted from one); nothing measured = the formula.</summary>
        public static double[] Smooth(double?[] raw, double[] formula)
        {
            int n = raw.Length;
            var idx = new List<int>();
            for (int i = 0; i < n; i++) if (raw[i].HasValue) idx.Add(i);
            var res = new double[n];
            if (idx.Count == 0) { Array.Copy(formula, res, n); return res; }
            // pool adjacent violators (non-increasing)
            var val = new List<double>(); var wt = new List<int>(); var cnt = new List<int>();
            foreach (int i in idx)
            {
                val.Add(raw[i].Value); wt.Add(1); cnt.Add(1);
                while (val.Count > 1 && val[val.Count - 2] < val[val.Count - 1])
                {
                    int a = val.Count - 2, b = val.Count - 1;
                    double v = (val[a] * wt[a] + val[b] * wt[b]) / (wt[a] + wt[b]);
                    val[a] = v; wt[a] += wt[b]; cnt[a] += cnt[b];
                    val.RemoveAt(b); wt.RemoveAt(b); cnt.RemoveAt(b);
                }
            }
            var fit = new double[idx.Count];
            int k = 0;
            for (int g = 0; g < val.Count; g++) for (int c = 0; c < cnt[g]; c++) fit[k++] = val[g];
            for (int i = 0; i < n; i++)
            {
                int j = idx.BinarySearch(i);
                if (j >= 0) { res[i] = fit[j]; continue; }
                j = ~j;     // idx[j-1] < i < idx[j]
                if (j == 0) res[i] = fit[0] + (formula[i] - formula[idx[0]]);
                else if (j >= idx.Count) res[i] = fit[idx.Count - 1] + (formula[i] - formula[idx[idx.Count - 1]]);
                else
                {
                    int a = idx[j - 1], b = idx[j];
                    double t = (i - a) / (double)(b - a);
                    res[i] = fit[j - 1] + (fit[j] - fit[j - 1]) * t;
                }
                res[i] = Math.Max(0, Math.Min(100, res[i]));
            }
            for (int i = 1; i < n; i++) if (res[i] > res[i - 1]) res[i] = res[i - 1];
            return res;
        }
    }
}
