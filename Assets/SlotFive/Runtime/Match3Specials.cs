using System;
using System.Collections.Generic;
using System.Linq;

// Slot Five match-3 special gems (Docs/SlotFive/brief_match3.md sections 8 and 9): creation (Power from a straight
// run of 4, Nova from a group of 5+: a run of 5+ or an L / T / + shape), the detonation queue (Nova clears its icon, Power its 3 x 3), blast scoring grouped
// per icon, and the swap combo table. Pure C#, no randomness: the same boards always give the same waves.
namespace SlotFive
{
    /// <summary>What a gem is for the combo table (tier 1..3 in strength order).</summary>
    public enum GemType { Normal, Power, Nova }

    public static partial class Match3Rules
    {
        public static GemType TypeOf(int tier)
        {
            switch (tier)
            {
                case Match3Const.TierPower: return GemType.Power;
                case Match3Const.TierNova: return GemType.Nova;
                default: return GemType.Normal;
            }
        }

        /// <summary>Strength order for a kept cell that already holds a special: normal &lt; Power &lt; Nova.</summary>
        public static int Strength(int tier) => (int)TypeOf(tier);

        private static int Stronger(int t1, int t2) => Strength(t1) >= Strength(t2) ? t1 : t2;

        // ------------------------------------------------------------ combos (brief_match3 9.4)

        /// <summary>Builds what a combo clears; ctx holds the boards (already swapped) and the target cell.</summary>
        private delegate void ComboEffect(ComboContext ctx);

        private sealed class ComboDef
        {
            public ComboKind Kind;
            public ComboEffect Effect;
        }

        /// <summary>
        /// (type A, type B) -> effect, with A &lt;= B in GemType order. New combo = one line. Pairs missing here are
        /// not combos (Power with a normal gem needs a run; a Nova goes with anything, like a colour bomb).
        /// </summary>
        private static readonly Dictionary<(GemType, GemType), ComboDef> Combos = new Dictionary<(GemType, GemType), ComboDef>
        {
            [(GemType.Power, GemType.Power)] = Def(ComboKind.Power5, c => c.Area(c.Target, 2)),
            [(GemType.Normal, GemType.Nova)] = Def(ComboKind.NovaColor, c => c.IconOf(c.OtherIcon)),
            [(GemType.Power, GemType.Nova)] = Def(ComboKind.NovaPower, c => c.Convert(c.OtherIcon, Match3Const.TierPower)),
            [(GemType.Nova, GemType.Nova)] = Def(ComboKind.NovaNova, c => c.Area(c.Target, N)),
        };

        private static ComboDef Def(ComboKind kind, ComboEffect effect) => new ComboDef { Kind = kind, Effect = effect };

        private static (GemType, GemType) Key(GemType x, GemType y) => x <= y ? (x, y) : (y, x);

        /// <summary>Swapping a and b is a combo: two specials, or a Nova with anything (tiers before or after the swap).</summary>
        public static bool IsCombo(int[][] tiers, Cell a, Cell b) =>
            Inside(a) && Inside(b) && Combos.ContainsKey(Key(TypeOf(tiers[a.Y][a.X]), TypeOf(tiers[b.Y][b.X])));

        public static ComboKind ComboOf(int[][] tiers, Cell a, Cell b) =>
            Combos.TryGetValue(Key(TypeOf(tiers[a.Y][a.X]), TypeOf(tiers[b.Y][b.X])), out var def) ? def.Kind : ComboKind.None;

        private sealed class ComboContext
        {
            public int[][] G, T;
            public Cell Target, Other;
            /// <summary>Icon of the gem the Nova was swapped with (Nova combos); the target's icon otherwise.</summary>
            public int OtherIcon;
            public readonly HashSet<Cell> Hit = new HashSet<Cell>();
            public readonly List<Cell> Converted = new List<Cell>();
            public int ConvertTier;

            public void Add(int x, int y)
            {
                if (x >= 0 && x < N && y >= 0 && y < N) Hit.Add(new Cell(x, y));
            }

            public void Area(Cell c, int radius)
            {
                for (int y = c.Y - radius; y <= c.Y + radius; y++) for (int x = c.X - radius; x <= c.X + radius; x++) Add(x, y);
            }

            public void IconOf(int icon)
            {
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) if (G[y][x] == icon) Add(x, y);
            }

            /// <summary>Every gem of the icon becomes `tier` (they then go off through the queue) and is cleared.</summary>
            public void Convert(int icon, int tier)
            {
                ConvertTier = tier;
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        var c = new Cell(x, y);
                        if (G[y][x] != icon || c.Equals(Target) || c.Equals(Other)) continue;
                        T[y][x] = tier;
                        Converted.Add(c);
                        Hit.Add(c);
                    }
            }
        }

        /// <summary>
        /// Wave 0 of a combo swap on the swapped boards (g, tiers are not changed): both swapped gems and the combo's
        /// cells are cleared, specials it hits go off, everything is scored as blast groups. b is the target cell.
        /// </summary>
        public static Match3Step ComboWave(int[][] g, int[][] tiers, EffectConfig cfg, double mult, int wave, int powerMult,
            Cell a, Cell b)
        {
            var step = new Match3Step { Index = wave, Multiplier = mult };
            var def = Combos[Key(TypeOf(tiers[a.Y][a.X]), TypeOf(tiers[b.Y][b.X]))];
            var t = Copy(tiers);
            // Nova + X works on X's icon (X = the swapped gem that is not a Nova); Nova + Nova clears everything anyway.
            var partner = TypeOf(tiers[a.Y][a.X]) != GemType.Nova ? a : b;
            var ctx = new ComboContext { G = g, T = t, Target = b, Other = a, OtherIcon = g[partner.Y][partner.X] };
            ctx.Hit.Add(a);
            ctx.Hit.Add(b);
            def.Effect(ctx);

            var combo = new Match3Combo
            {
                Kind = def.Kind, Target = b, Other = a, Converted = Order(ctx.Converted), ConvertTier = ctx.ConvertTier,
                Icon = def.Kind == ComboKind.NovaColor || def.Kind == ComboKind.NovaPower ? ctx.OtherIcon : -1,
            };
            combo.Cells = Order(ctx.Hit);
            step.Combo = combo;

            var cleared = new HashSet<Cell>(ctx.Hit);
            var fired = new HashSet<Cell> { a, b };   // the swapped gems are used by the combo itself
            Detonate(g, t, cleared, new HashSet<Cell>(), fired, step);
            step.Cleared = Order(cleared);
            step.Chains.AddRange(BlastGroups(g, t, step.Cleared, step, cfg, mult, wave, powerMult));
            step.PowersUsed = step.Cleared.Where(c => t[c.Y][c.X] == Match3Const.TierPower).ToList();
            return step;
        }

        // ------------------------------------------------------------ runs, creation, detonation

        /// <summary>Chain.FxTier steps (display only): normal 0, Power 1, Nova 2, Nova combo 3, big combo 4.</summary>
        public const int FxPower = 1, FxNova = 2, FxNovaCombo = 3, FxBigCombo = 4;

        public static int ComboFxTier(ComboKind kind) =>
            kind == ComboKind.Power5 || kind == ComboKind.NovaNova ? FxBigCombo
            : kind == ComboKind.NovaColor || kind == ComboKind.NovaPower ? FxNovaCombo : 0;

        private static List<Cell> Order(IEnumerable<Cell> cells) => cells.OrderBy(c => c.Y).ThenBy(c => c.X).ToList();

        /// <summary>
        /// Finds and scores one cascade wave on (g, tiers) without changing them (brief_match3 3, 5, 8, 9): runs, the
        /// specials they create (Nova from runs of 5+ and L / T / + shapes, then Power from straight runs of 4), lucky
        /// blast, the detonation queue, Power multipliers. a / b: the swapped cells (wave 0 only), where a new special goes first.
        /// </summary>
        public static Match3Step ClearWave(int[][] g, int[][] tiers, EffectConfig cfg, double mult, int wave,
            bool luckyFullLine, int powerMult, Cell? a = null, Cell? b = null)
        {
            var step = new Match3Step { Index = wave, Multiplier = mult };
            var runs = FindRuns(g, cfg, mult, wave);
            if (runs.Count == 0) return step;

            // 1. L / T shapes: a row run and a column run of one icon sharing a cell; each run in one shape at most.
            var shapeOf = new Dictionary<Chain, int>();
            var shapes = new List<(Chain H, Chain V, Cell Shared)>();
            foreach (var h in runs.Where(r => r.Dir == Dir.H))
                foreach (var v in runs.Where(r => r.Dir == Dir.V))
                {
                    if (h.Icon != v.Icon || shapeOf.ContainsKey(h) || shapeOf.ContainsKey(v)) continue;
                    var shared = h.Cells.Intersect(v.Cells).ToList();
                    if (shared.Count == 0) continue;
                    shapeOf[h] = shapeOf[v] = shapes.Count;
                    shapes.Add((h, v, shared[0]));
                }

            // 2. Creation requests, strongest first. Nova: every shape (its unique cells are always 5+) on the shared cell,
            //    a straight run of 5+ on its middle. Power: a straight run of exactly 4, on its middle. The swapped cell
            //    goes first when it belongs to the group (art lead 2026-11-30: "nova có thể tạo khi ăn từ 5 viên trở lên").
            var requests = new List<(int Tier, int Icon, List<Cell> Picks)>();
            List<Cell> Picks(IEnumerable<Cell> cells, Cell fallback)
            {
                var set = cells.ToList();
                var p = new List<Cell>();
                if (a.HasValue && set.Contains(a.Value)) p.Add(a.Value);
                if (b.HasValue && set.Contains(b.Value)) p.Add(b.Value);
                p.Add(fallback);
                p.AddRange(set);
                return p;
            }
            foreach (var run in runs.Where(r => !shapeOf.ContainsKey(r))) step.MaxMatch = Math.Max(step.MaxMatch, run.Length);
            foreach (var shape in shapes)
            {
                var group = shape.H.Cells.Concat(shape.V.Cells).Distinct().ToList();   // 3 + 3 - 1 = 5 at least
                step.MaxMatch = Math.Max(step.MaxMatch, group.Count);
                if (group.Count >= 5) requests.Add((Match3Const.TierNova, shape.H.Icon, Picks(group, shape.Shared)));
            }
            foreach (var run in runs.Where(r => !shapeOf.ContainsKey(r)))
            {
                int tier = TierOfRun(run.Length);
                if (tier > 0) requests.Add((tier, run.Icon, Picks(run.Cells, run.Cells[(run.Length - 1) / 2])));
            }
            var kept = new Dictionary<Cell, int>();
            foreach (var req in requests.OrderByDescending(r => Strength(r.Tier)))   // stable: shape / run order kept
                foreach (var c in req.Picks)
                {
                    if (kept.ContainsKey(c)) continue;
                    int tier = Stronger(req.Tier, tiers[c.Y][c.X]);
                    kept[c] = tier;
                    step.Created.Add(new Created { Cell = c, Icon = req.Icon, Tier = tier });
                    break;
                }

            // 3. Cleared: run cells (minus the kept ones), the lucky blast, then whatever the specials blast.
            var cleared = new HashSet<Cell>(runs.SelectMany(r => r.Cells).Where(c => !kept.ContainsKey(c)));
            var runCells = new HashSet<Cell>(cleared);
            step.Blasted = LuckyBlast(runs, luckyFullLine).Where(c => !kept.ContainsKey(c)).ToList();
            foreach (var c in step.Blasted) cleared.Add(c);
            Detonate(g, tiers, cleared, new HashSet<Cell>(kept.Keys), new HashSet<Cell>(), step);

            // 4. Chains: runs (x powerMult with a cleared Power gem), then every blasted gem grouped per icon.
            foreach (var run in runs)
            {
                if (run.Cells.Any(c => !kept.ContainsKey(c) && tiers[c.Y][c.X] == Match3Const.TierPower))
                {
                    run.Power = true;
                    run.FxTier = FxPower;
                    if (run.Kind != Kind.None)
                        run.Value = TurnTiming.JsRound(cfg.Base[run.Icon] * cfg.LengthMult(run.Length) * mult * powerMult);
                }
                step.Chains.Add(run);
            }
            step.Cleared = Order(cleared);
            step.Chains.AddRange(BlastGroups(g, tiers, step.Cleared.Where(c => !runCells.Contains(c)).ToList(), step, cfg, mult, wave, powerMult));
            step.PowersUsed = step.Cleared.Where(c => tiers[c.Y][c.X] == Match3Const.TierPower).ToList();
            return step;
        }

        /// <summary>
        /// Detonation queue (brief_match3 9.3): every cleared Nova / Power not yet fired goes off once, in scan order then
        /// trigger order; what it clears joins `cleared` and may queue more. Kept cells are never touched.
        /// </summary>
        private static void Detonate(int[][] g, int[][] tiers, HashSet<Cell> cleared, HashSet<Cell> kept, HashSet<Cell> fired, Match3Step step)
        {
            bool Live(Cell c) => tiers[c.Y][c.X] == Match3Const.TierNova || tiers[c.Y][c.X] == Match3Const.TierPower;
            var queue = new Queue<Cell>(Order(cleared).Where(c => Live(c) && !fired.Contains(c)));
            var novaCells = new HashSet<Cell>(step.NovaBlasted);
            while (queue.Count > 0)
            {
                var src = queue.Dequeue();
                if (!fired.Add(src)) continue;
                var hit = new List<Cell>();
                bool nova = tiers[src.Y][src.X] == Match3Const.TierNova;
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        var c = new Cell(x, y);
                        bool inside = nova ? g[y][x] == g[src.Y][src.X] : Math.Abs(x - src.X) <= 1 && Math.Abs(y - src.Y) <= 1;
                        if (!inside || cleared.Contains(c) || kept.Contains(c)) continue;
                        cleared.Add(c);
                        hit.Add(c);
                        if (Live(c)) queue.Enqueue(c);
                    }
                if (nova)
                {
                    step.Novas.Add(new NovaBlast { Source = src, Icon = g[src.Y][src.X], Cells = hit });
                    foreach (var c in hit) novaCells.Add(c);
                }
                else step.PowerBlasts.Add(new PowerBlast { Source = src, Icon = g[src.Y][src.X], Cells = hit });
            }
            step.NovaBlasted = Order(novaCells);
        }

        /// <summary>
        /// Blasted gems grouped per icon (ascending): value = round(base * count / 3 * mult), x powerMult when the group
        /// holds a Power gem. Nova is set when a Nova cleared any gem of the group.
        /// </summary>
        private static IEnumerable<Chain> BlastGroups(int[][] g, int[][] tiers, List<Cell> cells, Match3Step step,
            EffectConfig cfg, double mult, int wave, int powerMult)
        {
            var nova = new HashSet<Cell>(step.NovaBlasted);
            foreach (var group in cells.GroupBy(c => g[c.Y][c.X]).OrderBy(gr => gr.Key))
            {
                if (group.Key < 0) continue;
                var groupCells = group.ToArray();
                var kind = SlotFiveConst.IconKinds[group.Key];
                bool power = groupCells.Any(c => tiers[c.Y][c.X] == Match3Const.TierPower);
                int value = kind == Kind.None ? 0 : TurnTiming.JsRound(cfg.Base[group.Key] * groupCells.Length / 3.0 * mult * (power ? powerMult : 1));
                bool fromNova = groupCells.Any(nova.Contains);
                int fx = step.Combo != null ? ComboFxTier(step.Combo.Kind) : 0;
                fx = Math.Max(fx, fromNova ? FxNova : power ? FxPower : 0);
                yield return new Chain
                {
                    Icon = group.Key, Dir = Dir.H, Length = groupCells.Length, Cells = groupCells, Kind = kind, Value = value,
                    Blast = true, Cascade = wave, Power = power, Nova = fromNova, FxTier = fx,
                };
            }
        }
    }
}
