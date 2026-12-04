using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace SlotFive
{
    /// <summary>Where a normal monster lives in the forest (spec 2: edge 0-33 %, middle 33-66 %, deep 66-100 %).
    /// Auto = placed by difficulty among every normal (new monsters); Any = everywhere.</summary>
    public enum ForestZone { Auto, Edge, Middle, Deep, Any }

    /// <summary>One monster of the map roster (Docs/Design/slotfive-monster-levels.md 2, 6).</summary>
    [Serializable]
    public sealed class ForestRosterEntry
    {
        [Tooltip("Stable id (save / table), e.g. n01_nam_suong.")]
        public string id = "";
        public MonsterDef def;
        public ForestTier tier;
        [Tooltip("Normal monsters: forest zone; within the zone the easier ones come first.")]
        public ForestZone zone = ForestZone.Auto;
        [Tooltip("Left out of the table (kept in the roster).")]
        public bool excluded;
        public string note = "";
        [Header("Written by the generator (report)")]
        [Tooltip("Formula 'Lệch Lv' vs a plain monster (reference hero, tier scale).")]
        public float levelOffset;
        [Tooltip("Mean predicted win % over the tier's level range (higher = easier).")]
        public float ease;
        [Tooltip("Normal monsters: depth (0..1) where the monster is met most.")]
        public float zoneCenter = -1f;

        public bool Active => !excluded && def != null && !string.IsNullOrEmpty(id);
    }

    /// <summary>Generator inputs (spec 5.1 + art lead decisions 2026-12-03). Every number is tunable in the table asset.</summary>
    [Serializable]
    public sealed class ForestGenSettings
    {
        [Header("Steps (one step = one lv of the forest)")]
        [Range(10, 200)] public int steps = 30;   // LT_Map01: 100 (art lead 2026-12-04 "không còn là 30, để thành 100")
        [Tooltip("Reference hero level at the first / last step (no gear, points split evenly).")]
        [Range(1, 50)] public int heroLvFrom = 5, heroLvTo = 5;

        [Header("Target win % of the reference hero")]
        [Tooltip("Normal monsters at step 1 -> last normal step, linear (art lead 2026-12-03: ~95 % early, ~88-90 % at the end).")]
        [Range(50, 99)] public float normalTargetFrom = 95f, normalTargetTo = 89f;
        [Tooltip("Elite / chief / king: same challenge as before the table (old levels measured 2026-12-03: 55 / 54 / 29 %, see report).")]
        [Range(5, 95)] public float eliteTarget = 55f, chiefTarget = 54f, kingTarget = 30f;
        [Tooltip("A row further than this from its target (points %) is out of tolerance.")]
        [Range(2, 10)] public float tolerance = 5f;

        [Header("Normal monsters: stat scale (art lead 2026-12-03: easier to farm). 1 = MonsterDef as is")]
        [Tooltip("x hp of every normal monster met in the forest (elite / chief / king: 1).")]
        [Range(0.3f, 1.5f)] public float normalHpScale = 0.8f;
        [Tooltip("x attack of every normal monster met in the forest (elite / chief / king: 1).")]
        [Range(0.3f, 1.5f)] public float normalAttackScale = 0.8f;

        [Header("Monster AI by tier (art lead 2026-12-04: \"độ thông minh của quái tăng theo độ khó\")")]
        [Tooltip("On: the monster AI comes from its tier (chance of the best move) instead of the level-gap band; the bot measures with it too.")]
        public bool aiByTier = false;   // LT_Map01 turns it on
        [Range(0f, 1f)] public float aiNormal = 0.4f, aiElite = 0.65f, aiChief = 0.85f, aiKing = 1f;
        public float AiSkillOf(ForestTier t) => !aiByTier ? -1f : t == ForestTier.King ? aiKing : t == ForestTier.Chief ? aiChief : t == ForestTier.Elite ? aiElite : aiNormal;
        /// <summary>Uses Power / Nova gems: elites and above.</summary>
        public bool AiSeesOf(ForestTier t) => t >= ForestTier.Elite;

        [Header("Normal level by depth (art lead 2026-12-04: \"tăng dần theo độ sâu\")")]
        [Tooltip("On: a normal monster's level is picked in a window around lerp(normalLvFrom, normalLvTo, depth) ± normalLvSpread " +
                 "(closest to the target inside it), so levels climb with depth instead of all landing on the best-fitting level.")]
        public bool normalLvByDepth = false;   // LT_Map01 turns it on
        [Range(1, 60)] public int normalLvFrom = 3, normalLvTo = 10;
        [Range(0, 5)] public int normalLvSpread = 1;

        /// <summary>Normal-level window at a depth (0..1), inside [lo, hi].</summary>
        public void NormalWindow(float depth, int lo, int hi, out int w0, out int w1)
        {
            int c = (int)Math.Round(normalLvFrom + (normalLvTo - normalLvFrom) * Math.Max(0f, Math.Min(1f, depth)));
            w0 = Math.Max(lo, Math.Min(hi, c - normalLvSpread));
            w1 = Math.Max(lo, Math.Min(hi, c + normalLvSpread));
        }

        [Header("Monster level range per tier")]
        [Range(1, 60)] public int normalLvMin = 1, normalLvMax = 12;
        [Range(1, 60)] public int eliteLvMin = 9, eliteLvMax = 14;
        [Range(1, 60)] public int chiefLvMin = 13, chiefLvMax = 20;
        [Range(1, 60)] public int kingLvMin = 22, kingLvMax = 28;

        [Header("Pools")]
        [Tooltip("A normal monster's zone reaches this far past its edges (depth 0..1).")]
        [Range(0f, 0.15f)] public float zoneOverlap = 0.05f;
        [Tooltip("Normal rows per step at most. Elites / chiefs: one per step, each in its own band of steps (met once per walk).")]
        [Range(1, 8)] public int maxNormal = 4;

        [Header("Tier odds (art lead 2026-12-03: nearly only normals early, more elites / chiefs deeper)")]
        [Tooltip("Elite share of monster events = eliteMax x ((depth - eliteFrom) / (1 - eliteFrom))^eliteExp from eliteFrom.")]
        [Range(0f, 1f)] public float eliteFrom = 0.15f;
        [Range(0f, 1f)] public float eliteMax = 0.30f;
        [Range(0.5f, 4f)] public float eliteExp = 1.5f;
        [Tooltip("Chief share = chiefMax x ((depth - chiefFrom) / (1 - chiefFrom))^chiefExp from chiefFrom. The chief pity of ForestRules stays.")]
        [Range(0f, 1f)] public float chiefFrom = 0.35f;
        [Range(0f, 1f)] public float chiefMax = 0.18f;
        [Range(0.5f, 4f)] public float chiefExp = 1.5f;

        [Header("Bot")]
        [Tooltip("Bot matches per measured point.")]
        [Range(20, 400)] public int matches = 100;
        [Tooltip("Tie breaks (same input + seed = same table).")]
        public int seed = 1;

        public float EliteOdds(float depth) => Ramp(depth, eliteFrom, eliteMax, eliteExp);
        public float ChiefOdds(float depth) => Ramp(depth, chiefFrom, chiefMax, chiefExp);

        private static float Ramp(float d, float from, float max, float exp)
        {
            if (d <= from || from >= 1f) return 0f;
            return max * (float)Math.Pow(Math.Min(1f, (d - from) / (1f - from)), exp);
        }

        public float HpScaleOf(ForestTier t) => t == ForestTier.Normal ? normalHpScale : 1f;
        public float AttackScaleOf(ForestTier t) => t == ForestTier.Normal ? normalAttackScale : 1f;

        public void LevelRange(ForestTier t, out int min, out int max)
        {
            switch (t)
            {
                case ForestTier.Elite: min = eliteLvMin; max = eliteLvMax; break;
                case ForestTier.Chief: min = chiefLvMin; max = chiefLvMax; break;
                case ForestTier.King: min = kingLvMin; max = kingLvMax; break;
                default: min = normalLvMin; max = normalLvMax; break;
            }
            min = Math.Max(1, min); max = Math.Max(min, max);
        }

        public int HeroLevelAt(int step) =>
            steps <= 1 ? heroLvFrom : (int)Math.Round(heroLvFrom + (heroLvTo - heroLvFrom) * (step - 1) / (double)(steps - 1));

        public float NormalTargetAt(int step) =>
            steps <= 2 ? normalTargetFrom : normalTargetFrom + (normalTargetTo - normalTargetFrom) * (step - 1) / (steps - 2f);

        public ForestGenSettings Clone() => (ForestGenSettings)MemberwiseClone();
    }

    public sealed class GenResult
    {
        public List<ForestLevelRow> Rows = new List<ForestLevelRow>();
        public List<string> Warnings = new List<string>();
        /// <summary>Every candidate row evaluated, kept or dropped (hero level, row): what the bot should check.</summary>
        public List<KeyValuePair<int, ForestSpawnEntry>> Evaluated = new List<KeyValuePair<int, ForestSpawnEntry>>();
    }

    /// <summary>
    /// Builds the forest level table (spec 5.2), pure and deterministic: same settings + roster + oracle + seed = same rows.
    /// Per step: tier odds, targets, and per tier the monsters with the level whose predicted win % is nearest the target.
    /// </summary>
    public static class ForestLevelGenerator
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Stable FNV-1a hash (hex) of a string.</summary>
        public static string Hash(string s)
        {
            unchecked
            {
                uint h = 2166136261u;
                foreach (char c in s ?? "") { h ^= c; h *= 16777619u; }
                return h.ToString("x8");
            }
        }

        /// <summary>Hash of everything that changes the generated table except locks (spec M5).</summary>
        public static string InputHash(ForestGenSettings s, IEnumerable<ForestRosterEntry> roster, string rulesHash)
        {
            var sb = new StringBuilder(JsonUtility.ToJson(s));
            foreach (var r in roster.OrderBy(r => r.id, StringComparer.Ordinal))
                sb.Append('|').Append(r.id).Append(':').Append((int)r.tier).Append(':').Append((int)r.zone).Append(':').Append(r.excluded ? 1 : 0)
                  .Append(':').Append(SimOracle.DefHash(r.def));
            sb.Append('|').Append(rulesHash);
            return Hash(sb.ToString());
        }

        public static DifficultyQuery Query(ForestGenSettings s, ForestRosterEntry r, ForestTier asTier, int heroLevel, int level) =>
            new DifficultyQuery(r.id, r.def, level, heroLevel, s.HpScaleOf(asTier), s.AttackScaleOf(asTier), asTier >= ForestTier.Chief)
                { FoeSkill = s.AiSkillOf(asTier), FoeSees = s.AiSeesOf(asTier) };

        private static float Zone0(ForestZone z) => z == ForestZone.Middle ? 1f / 3f : z == ForestZone.Deep ? 2f / 3f : 0f;

        /// <summary>Ease, offset and zone centre of every active roster entry (normals: easier first within the zone).</summary>
        public static void Rank(ForestGenSettings s, IList<ForestRosterEntry> roster, IDifficultyOracle oracle, ProgressionRules prog, SlotFiveTuning tuning, MetaRules meta)
        {
            int midH = s.HeroLevelAt((s.steps + 1) / 2);
            var heroMid = MonsterDifficulty.RefHero(meta, midH);
            foreach (var r in roster)
            {
                if (!r.Active) continue;
                s.LevelRange(r.tier, out int lo, out int hi);
                var c = oracle.Curve(Query(s, r, r.tier, midH, lo), lo, hi);
                r.ease = c.Length > 0 ? (float)c.Average() : 0f;
                r.levelOffset = (float)MonsterDifficulty.LevelOffset(prog, tuning, heroMid, r.def, s.HpScaleOf(r.tier), s.AttackScaleOf(r.tier));
                r.zoneCenter = -1f;
            }
            var normals = roster.Where(r => r.Active && r.tier == ForestTier.Normal).ToList();
            // Auto: put in a third by difficulty rank among all normals
            var byEase = normals.OrderByDescending(r => r.ease).ThenBy(r => r.id, StringComparer.Ordinal).ToList();
            var zoneOf = new Dictionary<ForestRosterEntry, ForestZone>();
            for (int i = 0; i < byEase.Count; i++)
            {
                var r = byEase[i];
                zoneOf[r] = r.zone != ForestZone.Auto ? r.zone
                    : (ForestZone)((int)ForestZone.Edge + Math.Min(2, i * 3 / Math.Max(1, byEase.Count)));
            }
            foreach (var z in new[] { ForestZone.Edge, ForestZone.Middle, ForestZone.Deep })
            {
                var inZone = byEase.Where(r => zoneOf[r] == z).ToList();
                for (int i = 0; i < inZone.Count; i++) inZone[i].zoneCenter = Zone0(z) + (i + 0.5f) / inZone.Count / 3f;
            }
            foreach (var r in byEase) if (zoneOf[r] == ForestZone.Any) r.zoneCenter = 0.5f;
        }

        /// <summary>Spec 5.2. previous: the table's current rows (locked steps / rows are kept).</summary>
        public static GenResult Generate(ForestGenSettings s, IList<ForestRosterEntry> roster, IDifficultyOracle oracle, ForestRules rules,
            IList<ForestLevelRow> previous = null)
        {
            rules = rules ?? new ForestRules();
            var res = new GenResult();
            var active = roster.Where(r => r.Active).OrderBy(r => r.id, StringComparer.Ordinal).ToList();
            var tie = new Dictionary<string, double>();
            var rng = new System.Random(s.seed);
            foreach (var r in active) tie[r.id] = rng.NextDouble();
            var curves = new Dictionary<string, double[]>();
            var used = new HashSet<string>();
            var bands = SpecialBands(s, active, rules);

            for (int step = 1; step <= s.steps; step++)
            {
                float d = step / (float)s.steps;
                var prev = previous?.FirstOrDefault(p => p.step == step);
                if (prev != null && prev.locked)
                {
                    var keep = prev.Clone();
                    res.Rows.Add(keep);
                    foreach (var e in keep.spawns) used.Add(e.tier + ":" + e.id);
                    continue;
                }
                bool last = step >= s.steps;
                var row = new ForestLevelRow
                {
                    step = step, depth = d, heroLevel = s.HeroLevelAt(step),
                    targetNormal = s.NormalTargetAt(Math.Min(step, s.steps - 1)), targetElite = s.eliteTarget, targetChief = s.chiefTarget, targetKing = s.kingTarget,
                };
                ForestWalk.TierOdds(rules, d, out row.oldEliteOdds, out row.oldChiefOdds);
                if (last) { row.oldEliteOdds = row.oldChiefOdds = 0f; }
                else
                {
                    row.eliteOdds = s.EliteOdds(d);
                    row.chiefOdds = s.ChiefOdds(d);
                    if (row.eliteOdds + row.chiefOdds > 1f) { float k = 1f / (row.eliteOdds + row.chiefOdds); row.eliteOdds *= k; row.chiefOdds *= k; }
                }
                var lockedHere = prev?.spawns.Where(e => e.locked).Select(e => e.Clone()).ToList() ?? new List<ForestSpawnEntry>();
                row.spawns.AddRange(lockedHere);
                foreach (var e in lockedHere) used.Add(e.tier + ":" + e.id);

                var tiers = new List<ForestTier>();
                if (last) tiers.Add(ForestTier.King);
                else
                {
                    tiers.Add(ForestTier.Normal);
                    if (row.eliteOdds > 0f) tiers.Add(ForestTier.Elite);
                    if (row.chiefOdds > 0f || d >= rules.ChiefPityFrom - 1e-4f) tiers.Add(ForestTier.Chief);
                }
                foreach (var t in tiers)
                {
                    if (ForestSpawnTable.OncePerWalk(t) && lockedHere.Any(e => e.tier == t)) continue;   // a locked special holds the step
                    var cands = active.Where(r => r.tier == t && !lockedHere.Any(e => e.tier == t && e.id == r.id)).ToList();
                    if (ForestSpawnTable.OncePerWalk(t)) cands = cands.Where(r => bands.TryGetValue(r.id, out var b) && b.Contains(step)).ToList();
                    if (cands.Count == 0) continue;
                    int max = t == ForestTier.Normal ? s.maxNormal : 1;
                    if (t == ForestTier.Normal)
                    {
                        // monsters whose zone (+ overlap) holds this depth, nearest zone centre first
                        var inZone = cands.Where(r => r.zone == ForestZone.Any || ZoneHolds(r, d, s.zoneOverlap)).ToList();
                        if (inZone.Count == 0) inZone = cands;
                        cands = inZone.OrderBy(r => Math.Abs(d - r.zoneCenter)).ThenBy(r => tie[r.id]).Take(Math.Max(1, max)).ToList();
                    }
                    float target = row.TargetOf(t);
                    s.LevelRange(t, out int lo, out int hi);
                    var made = new List<ForestSpawnEntry>();
                    foreach (var r in cands)
                    {
                        string ck = r.id + "|" + (int)t + "|" + row.heroLevel;
                        if (!curves.TryGetValue(ck, out var c)) curves[ck] = c = oracle.Curve(Query(s, r, t, row.heroLevel, lo), lo, hi);
                        int from = 0, to = c.Length - 1;
                        if (t == ForestTier.Normal && s.normalLvByDepth)
                        {
                            s.NormalWindow(d, lo, hi, out int w0, out int w1);
                            from = Math.Max(0, w0 - lo); to = Math.Min(c.Length - 1, w1 - lo);
                        }
                        int best = from;
                        for (int i = from + 1; i <= to; i++)
                        {
                            double a = Math.Abs(c[i] - target), b = Math.Abs(c[best] - target);
                            if (a < b - 1e-9) best = i;
                        }
                        int lv = lo + best;
                        var m = oracle.Measured(Query(s, r, t, row.heroLevel, lv));
                        float err = (float)(c[best] - target);
                        made.Add(new ForestSpawnEntry
                        {
                            id = r.id, tier = t, level = lv, weight = 1f, predicted = (float)Math.Round(c[best], 1),
                            measured = m.HasValue ? (float)Math.Round(m.Value, 1) : -1f, error = (float)Math.Round(err, 1),
                            outOfTolerance = Math.Abs(err) > s.tolerance,
                        });
                    }
                    foreach (var e in made) res.Evaluated.Add(new KeyValuePair<int, ForestSpawnEntry>(row.heroLevel, e));
                    // drop rows out of tolerance while at least 2 rows of the tier are within it (spec 3.1)
                    var ok = made.Where(e => !e.outOfTolerance).ToList();
                    var keepRows = ok.Count >= 2 ? ok : made;
                    // level by depth: normals are not dropped for their win % (every roster monster keeps its place)
                    if (t == ForestTier.Normal && s.normalLvByDepth) keepRows = made;
                    keepRows = keepRows.OrderBy(e => Math.Abs(e.error)).ThenBy(e => tie[e.id]).Take(Math.Max(1, max)).ToList();
                    if (t != ForestTier.Normal) keepRows = keepRows.OrderBy(e => e.id, StringComparer.Ordinal).ToList();
                    else keepRows = keepRows.OrderBy(e => active.First(r => r.id == e.id).zoneCenter).ToList();
                    foreach (var e in keepRows)
                    {
                        if (e.outOfTolerance) res.Warnings.Add($"Bước {step} {TierName(t)} {e.id} Lv{e.level}: dự đoán {e.predicted:0.#}% vs mục tiêu {target:0.#}% (ngoài ±{s.tolerance:0.#})");
                        used.Add(t + ":" + e.id);
                    }
                    row.spawns.AddRange(keepRows);
                }
                res.Rows.Add(row);
            }
            foreach (var r in active)
                if (!used.Contains(r.tier + ":" + r.id)) res.Warnings.Add($"{r.id} ({TierName(r.tier)}) không xuất hiện ở bước nào");
            return res;
        }

        /// <summary>
        /// Elites / chiefs are met once per walk (art lead 2026-12-03), so each one owns one band of steps: the steps where its
        /// tier can come up are cut into bands with the same chance of an encounter (sum of the tier odds), easier monsters
        /// first. Chiefs: the pity steps (from ForestRules.ChiefPityFrom) are the last chief's band, the other chiefs share the
        /// steps before it.
        /// </summary>
        public static Dictionary<string, HashSet<int>> SpecialBands(ForestGenSettings s, IList<ForestRosterEntry> active, ForestRules rules)
        {
            rules = rules ?? new ForestRules();
            var res = new Dictionary<string, HashSet<int>>();
            foreach (var t in new[] { ForestTier.Elite, ForestTier.Chief })
            {
                var mons = active.Where(r => r.Active && r.tier == t).OrderByDescending(r => r.ease).ThenBy(r => r.id, StringComparer.Ordinal).ToList();
                if (mons.Count == 0) continue;
                var steps = new List<int>(); var w = new List<double>();
                for (int step = 1; step < s.steps; step++)
                {
                    float d = step / (float)s.steps;
                    float odds = t == ForestTier.Elite ? s.EliteOdds(d) : s.ChiefOdds(d);
                    bool pity = t == ForestTier.Chief && d >= rules.ChiefPityFrom - 1e-4f;
                    if (odds <= 0f && !pity) continue;
                    steps.Add(step); w.Add(Math.Max(odds, 1e-4f));
                }
                foreach (var m in mons) res[m.id] = new HashSet<int>();
                // chiefs: the pity steps belong to the last (hardest) chief, the steps before are shared by the others
                bool IsPity(int st) => t == ForestTier.Chief && st / (float)s.steps >= rules.ChiefPityFrom - 1e-4f;
                bool pitySplit = mons.Count >= 2 && steps.Any(IsPity) && steps.Any(st => !IsPity(st));
                int shared = pitySplit ? mons.Count - 1 : mons.Count;
                double total = 0, acc = 0;
                for (int i = 0; i < steps.Count; i++) if (!(pitySplit && IsPity(steps[i]))) total += w[i];
                for (int i = 0; i < steps.Count; i++)
                {
                    if (pitySplit && IsPity(steps[i])) { res[mons[mons.Count - 1].id].Add(steps[i]); continue; }
                    double mid = (acc + w[i] / 2) / Math.Max(1e-9, total);
                    acc += w[i];
                    int k = Math.Min(shared - 1, (int)(mid * shared));
                    if (!pitySplit && IsPity(steps[i])) k = mons.Count - 1;
                    res[mons[k].id].Add(steps[i]);
                }
            }
            return res;
        }

        private static bool ZoneHolds(ForestRosterEntry r, float d, float overlap)
        {
            if (r.zoneCenter < 0f) return false;
            float z0 = (float)Math.Floor(r.zoneCenter * 3f) / 3f, z1 = z0 + 1f / 3f;
            return d >= z0 - overlap - 1e-4f && d <= z1 + overlap + 1e-4f;
        }

        /// <summary>Points the bot should measure next: for every row, its level and the levels on each side (to bracket the
        /// target), not measured yet. Empty = the table stands on measured numbers.</summary>
        public static List<DifficultyQuery> PointsToMeasure(ForestGenSettings s, IList<ForestRosterEntry> roster, GenResult res, SimOracle oracle)
        {
            var list = new List<DifficultyQuery>();
            var seen = new HashSet<string>();
            var all = res.Rows.SelectMany(r => r.spawns.Select(e => new KeyValuePair<int, ForestSpawnEntry>(r.heroLevel, e))).Concat(res.Evaluated);
            foreach (var kv in all)
                {
                    var e = kv.Value;
                    var row = new { heroLevel = kv.Key };
                    var r = roster.FirstOrDefault(x => x.id == e.id);
                    if (r == null || r.def == null) continue;
                    s.LevelRange(e.tier, out int lo, out int hi);
                    for (int lv = e.level - 1; lv <= e.level + 1; lv++)
                    {
                        if (lv < lo || lv > hi) continue;
                        var q = Query(s, r, e.tier, row.heroLevel, lv);
                        string k = oracle.Key(q);
                        if (seen.Add(k) && !oracle.IsMeasured(q)) list.Add(q);
                    }
                }
            return list;
        }

        public static string TierName(ForestTier t) => t == ForestTier.King ? "Yêu Vương" : t == ForestTier.Chief ? "Thủ Lĩnh" : t == ForestTier.Elite ? "Tinh Anh" : "Thường";

        // ------------------------------------------------------------ report

        private static string F(double v) => v.ToString("0.#", Inv);

        public static string ToCsv(IList<ForestLevelRow> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine("step,depth_pct,hero_lv,tier,id,level,weight,target_pct,predicted_pct,measured_pct,error,out_of_tolerance,locked,elite_odds_pct,chief_odds_pct,old_elite_odds_pct,old_chief_odds_pct");
            foreach (var r in rows)
                foreach (var e in r.spawns)
                    sb.AppendLine(string.Join(",", r.step, F(r.depth * 100), r.heroLevel, e.tier, e.id, e.level, F(e.weight), F(r.TargetOf(e.tier)),
                        F(e.predicted), e.measured < 0 ? "" : F(e.measured), F(e.error), e.outOfTolerance ? 1 : 0, (e.locked || r.locked) ? 1 : 0,
                        F(r.eliteOdds * 100), F(r.chiefOdds * 100), F(r.oldEliteOdds * 100), F(r.oldChiefOdds * 100)));
            return sb.ToString();
        }

        /// <summary>Share of each tier among monster events at a step (chief pity included when no chief is beaten yet).</summary>
        public static void TierShare(ForestLevelRow r, ForestRules rules, bool useNew, bool pity, out float normal, out float elite, out float chief)
        {
            elite = useNew ? r.eliteOdds : r.oldEliteOdds; chief = useNew ? r.chiefOdds : r.oldChiefOdds;
            if (pity && r.depth >= rules.ChiefPityFrom && r.depth < 1f) { elite = 0f; chief = 1f; }
            normal = Math.Max(0f, 1f - elite - chief);
        }

        /// <summary>Markdown report (spec 5.4): summary per tier, encounter odds old -> new, table per step, roster, warnings.</summary>
        public static string ToMarkdown(string title, ForestGenSettings s, IList<ForestRosterEntry> roster, IList<ForestLevelRow> rows, ForestRules rules,
            IList<string> warnings, string extra = null)
        {
            rules = rules ?? new ForestRules();
            var sb = new StringBuilder();
            sb.AppendLine($"# Bảng lv rừng: {title}");
            sb.AppendLine();
            sb.AppendLine("Tạo bởi **Slot Five → Forest Level Generator** (`ForestLevelMenu.Generate`). Hero tham chiếu: chưa đồ, điểm tự do chia đều, " +
                          $"Lv {s.heroLvFrom} → {s.heroLvTo} theo bước. Quái thường nhân máu x{F(s.normalHpScale)}, công x{F(s.normalAttackScale)} (bậc khác x1). " +
                          $"Bot {s.matches} trận / điểm đo; dung sai ±{F(s.tolerance)} điểm %.");
            sb.AppendLine();
            if (!string.IsNullOrEmpty(extra)) { sb.AppendLine(extra); sb.AppendLine(); }

            sb.AppendLine("## Tóm tắt theo bậc (trung bình có trọng số theo tỉ lệ gặp ở từng bước)");
            sb.AppendLine();
            sb.AppendLine("| Bậc | Mục tiêu | Dự đoán | Đo (dòng đã đo) | Dòng đã đo | Dòng ngoài dung sai |");
            sb.AppendLine("|---|---:|---:|---:|---:|---:|");
            foreach (ForestTier t in Enum.GetValues(typeof(ForestTier)))
            {
                double wt = 0, tg = 0, pr = 0, wm = 0, me = 0; int nm = 0, nOut = 0, n = 0;
                foreach (var r in rows)
                {
                    TierShare(r, rules, true, false, out float pn, out float pe, out float pc);
                    float share = r.step >= s.steps ? (t == ForestTier.King ? 1f : 0f) : t == ForestTier.Normal ? pn : t == ForestTier.Elite ? pe : t == ForestTier.Chief ? pc : 0f;
                    var es = r.spawns.Where(e => e.tier == t).ToList();
                    float sw = es.Sum(e => e.weight);
                    foreach (var e in es)
                    {
                        n++;
                        if (e.outOfTolerance) nOut++;
                        double w = share * (sw > 0 ? e.weight / sw : 0);
                        wt += w; tg += w * r.TargetOf(t); pr += w * e.predicted;
                        if (e.measured >= 0) { nm++; wm += w; me += w * e.measured; }
                    }
                }
                if (n == 0) continue;
                sb.AppendLine($"| {TierName(t)} | {F(wt > 0 ? tg / wt : 0)}% | {F(wt > 0 ? pr / wt : 0)}% | {(wm > 0 ? F(me / wm) + "%" : "chưa đo")} | {nm}/{n} | {nOut} |");
            }
            sb.AppendLine();

            sb.AppendLine("## Tỉ lệ thắng theo dải bước (quái thường, trung bình theo trọng số dòng)");
            sb.AppendLine();
            sb.AppendLine("| Dải bước | Mục tiêu | Dự đoán | Đo |");
            sb.AppendLine("|---|---:|---:|---:|");
            for (int a = 1; a < s.steps; a += 5)
            {
                int b = Math.Min(s.steps - 1, a + 4);
                var es = rows.Where(r => r.step >= a && r.step <= b).SelectMany(r => r.spawns.Where(e => e.tier == ForestTier.Normal).Select(e => (r, e))).ToList();
                if (es.Count == 0) continue;
                double w = es.Sum(x => x.e.weight);
                double tg = es.Sum(x => x.e.weight * x.r.targetNormal) / w, pr = es.Sum(x => x.e.weight * x.e.predicted) / w;
                var ms = es.Where(x => x.e.measured >= 0).ToList();
                string mtxt = ms.Count > 0 ? F(ms.Sum(x => x.e.weight * x.e.measured) / ms.Sum(x => x.e.weight)) + $"% ({ms.Count}/{es.Count})" : "chưa đo";
                sb.AppendLine($"| {a}–{b} | {F(tg)}% | {F(pr)}% | {mtxt} |");
            }
            sb.AppendLine();

            sb.AppendLine("## Tỉ lệ gặp theo bước: cũ (ForestRules) → mới (bảng)");
            sb.AppendLine();
            sb.AppendLine("Trong các sự kiện \"Quái\" (40% lượt quay, không đổi). Chưa tính bảo hiểm Thủ Lĩnh (từ " + F(rules.ChiefPityFrom * 100) +
                          "% độ sâu, khi chưa thắng Thủ Lĩnh nào, quái kế tiếp là Thủ Lĩnh; giữ nguyên).");
            sb.AppendLine();
            sb.AppendLine("| Bước | Độ sâu | Thường cũ → mới | Tinh Anh cũ → mới | Thủ Lĩnh cũ → mới |");
            sb.AppendLine("|---:|---:|---|---|---|");
            foreach (var r in rows)
            {
                if (r.step >= s.steps) { sb.AppendLine($"| {r.step} | {F(r.depth * 100)}% | Yêu Vương 100% | | |"); continue; }
                TierShare(r, rules, false, false, out float on, out float oe, out float oc);
                TierShare(r, rules, true, false, out float nn, out float ne, out float nc);
                sb.AppendLine($"| {r.step} | {F(r.depth * 100)}% | {F(on * 100)}% → **{F(nn * 100)}%** | {F(oe * 100)}% → **{F(ne * 100)}%** | {F(oc * 100)}% → **{F(nc * 100)}%** |");
            }
            sb.AppendLine();

            sb.AppendLine("## Bảng theo bước");
            sb.AppendLine();
            sb.AppendLine("Mỗi ô: `id Lv (trọng số) dự đoán / đo`. ⚠ = ngoài dung sai, 🔒 = khoá.");
            sb.AppendLine();
            sb.AppendLine("| Bước | Hero | Mục tiêu T / TA / TL | Thường | Tinh Anh | Thủ Lĩnh / Yêu Vương |");
            sb.AppendLine("|---:|---:|---|---|---|---|");
            foreach (var r in rows)
            {
                string Cell(ForestTier t) => string.Join("<br>", r.spawns.Where(e => e.tier == t).Select(e =>
                    $"{e.id} Lv{e.level} ({F(e.weight)}) {F(e.predicted)}/{(e.measured >= 0 ? F(e.measured) : "–")}{(e.outOfTolerance ? " ⚠" : "")}{(e.locked || r.locked ? " 🔒" : "")}"));
                string boss = r.step >= s.steps ? Cell(ForestTier.King) : Cell(ForestTier.Chief);
                string tg = r.step >= s.steps ? $"YV {F(r.targetKing)}" : $"{F(r.targetNormal)} / {F(r.targetElite)} / {F(r.targetChief)}";
                sb.AppendLine($"| {r.step} | {r.heroLevel} | {tg} | {Cell(ForestTier.Normal)} | {Cell(ForestTier.Elite)} | {boss} |");
            }
            sb.AppendLine();

            sb.AppendLine("## Roster (độ khó từng con)");
            sb.AppendLine();
            sb.AppendLine("Lệch Lv = công thức (spec 4.2), so với quái x1 cùng Lv, đã nhân hệ số bậc. \"Dễ\" = tỉ lệ thắng dự đoán trung bình trên khoảng Lv của bậc (cao = dễ). " +
                          "Xuất hiện = các bước có trong bảng.");
            sb.AppendLine();
            sb.AppendLine("| Id | Tên | Bậc | Vùng | Tâm vùng | Lệch Lv | Dễ | Lv | Xuất hiện | Ảnh | Ghi chú |");
            sb.AppendLine("|---|---|---|---|---:|---:|---:|---|---|---|---|");
            foreach (var r in roster.OrderBy(r => (int)r.tier).ThenBy(r => r.id, StringComparer.Ordinal))
            {
                var at = rows.Where(x => x.spawns.Any(e => e.id == r.id)).Select(x => x.step).ToList();
                var lvs = rows.SelectMany(x => x.spawns.Where(e => e.id == r.id).Select(e => e.level)).Distinct().OrderBy(v => v).ToList();
                string steps = at.Count == 0 ? "—" : at.Count == at.Last() - at.First() + 1 ? $"{at.First()}–{at.Last()}" : string.Join(",", at);
                string art = r.def == null ? "—" : r.def.portrait == null ? "thiếu" : r.def.portrait.name.StartsWith("T_SF_MonPH_") ? "placeholder" : "thật";
                string name = r.def != null && r.def.title.Length > 0 ? r.def.title : r.id;
                sb.AppendLine($"| {r.id} | {name} | {TierName(r.tier)} | {r.zone} | {(r.zoneCenter >= 0 ? F(r.zoneCenter * 100) + "%" : "")} | {r.levelOffset:+0.0;-0.0;0} | {F(r.ease)}% | " +
                              $"{(lvs.Count == 0 ? "—" : lvs.First() == lvs.Last() ? lvs.First().ToString() : lvs.First() + "–" + lvs.Last())} | {steps} | {art} | {(r.excluded ? "loại; " : "")}{r.note} |");
            }
            sb.AppendLine();
            sb.AppendLine("## Cảnh báo");
            sb.AppendLine();
            if (warnings == null || warnings.Count == 0) sb.AppendLine("Không có.");
            else foreach (var w in warnings) sb.AppendLine("- " + w);
            return sb.ToString();
        }
    }
}
