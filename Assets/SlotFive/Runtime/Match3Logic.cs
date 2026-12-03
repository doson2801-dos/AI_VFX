using System;
using System.Collections.Generic;
using System.Linq;

// Slot Five match-3 (Docs/SlotFive/brief_match3.md): a shared 7 x 7 board, one swap per turn, runs of 3+ in rows and
// columns, gravity + refill + cascades with a growing multiplier, lucky blast, reshuffle when no move is left, a greedy
// foe, special gems (Power from a run of 4, Nova from 5+). Everything after a chain is eaten (values, heal / shield /
// damage order, shield rules) is the slot battle's.
// Pure C#, seeded: the same seed, moves and tuning always give the same boards and results.
namespace SlotFive
{
    public static class Match3Const
    {
        public const int Size = 7;
        /// <summary>Safety cap on cascade waves of one move (never reached in practice).</summary>
        public const int MaxWaves = 60;
        /// <summary>Rng stream of the board (init 0 and spin 1 belong to the slot grid).</summary>
        public const uint StreamBoard = 2;
        /// <summary>Gem tiers (brief_match3 8, 9): normal, Power (run of exactly 4 or an L / T), Nova (run of 5+).</summary>
        public const int TierNormal = 1, TierPower = 2, TierNova = 3;
    }

    /// <summary>A cell of a run that is kept and becomes a special gem of the run's icon.</summary>
    public struct Created
    {
        public Cell Cell;
        public int Icon;
        public int Tier;
    }

    /// <summary>A Nova gem going off: it clears every other gem of its icon on the board.</summary>
    public sealed class NovaBlast
    {
        public Cell Source;
        public int Icon;
        /// <summary>Gems it cleared (not already cleared by a run, a lucky blast or an earlier blast), scan order.</summary>
        public List<Cell> Cells = new List<Cell>();
    }

    /// <summary>A Power gem going off: it clears the 3 x 3 area around it (brief_match3 8).</summary>
    public sealed class PowerBlast
    {
        public Cell Source;
        public int Icon;
        /// <summary>Gems it cleared (not already cleared), scan order.</summary>
        public List<Cell> Cells = new List<Cell>();
    }

    /// <summary>Combo of a special-gem swap (brief_match3 9.4); the order is the table's.</summary>
    public enum ComboKind { None, Power5, NovaColor, NovaPower, NovaNova }

    /// <summary>Wave 0 of a combo swap: what it was and what it cleared directly (before chain reactions).</summary>
    public sealed class Match3Combo
    {
        public ComboKind Kind;
        /// <summary>The target cell (B: where the dragged gem went) and the other swapped cell.</summary>
        public Cell Target, Other;
        /// <summary>Icon a Nova combo works on (the other gem's icon), else -1.</summary>
        public int Icon = -1;
        /// <summary>Cells the combo itself cleared, scan order (both swapped cells included).</summary>
        public List<Cell> Cells = new List<Cell>();
        /// <summary>Nova + Power: gems turned into Power before going off, scan order.</summary>
        public List<Cell> Converted = new List<Cell>();
        public int ConvertTier;
    }

    /// <summary>A gem that slides down from From to To in a cascade wave.</summary>
    public struct Fall
    {
        public Cell From, To;
        public int Icon;
        /// <summary>Specials keep their tier as they fall.</summary>
        public int Tier;
    }

    /// <summary>A new gem entering at To; it starts Drop rows above (it falls in from over the board).</summary>
    public struct Spawn
    {
        public Cell To;
        public int Icon;
        public int Drop;
    }

    /// <summary>One cascade wave: chains found, cells cleared, then the gems falling and the refill.</summary>
    public sealed class Match3Step
    {
        public int Index;
        public double Multiplier;
        /// <summary>Runs first (row runs, then column runs), then lucky-blast chains.</summary>
        public List<Chain> Chains = new List<Chain>();
        /// <summary>Cells cleared only by a lucky blast (not part of any run), scan order.</summary>
        public List<Cell> Blasted = new List<Cell>();
        /// <summary>Cells cleared only by a Nova (union of Novas[i].Cells), scan order.</summary>
        public List<Cell> NovaBlasted = new List<Cell>();
        /// <summary>Novas that went off this wave, in trigger order.</summary>
        public List<NovaBlast> Novas = new List<NovaBlast>();
        /// <summary>Power gems that went off (3 x 3) this wave, in trigger order (brief_match3 8).</summary>
        public List<PowerBlast> PowerBlasts = new List<PowerBlast>();
        /// <summary>Set on wave 0 of a combo swap (then there are no runs in that wave).</summary>
        public Match3Combo Combo;
        /// <summary>Run cells kept as new special gems (not in Cleared).</summary>
        public List<Created> Created = new List<Created>();
        /// <summary>Power gems cleared this wave (each multiplied the chains it was in), scan order.</summary>
        public List<Cell> PowersUsed = new List<Cell>();
        /// <summary>Biggest match this wave: a straight run's length, or an L / T / + group's cell count (0 on a combo wave).</summary>
        public int MaxMatch;
        /// <summary>Every cell cleared this wave, scan order.</summary>
        public List<Cell> Cleared = new List<Cell>();
        public List<Fall> Falls = new List<Fall>();
        public List<Spawn> Spawns = new List<Spawn>();
        public int[][] BoardAfter;
        public int[][] TiersAfter;
    }

    public enum MoveReject { None, Ended, NotAdjacent, NoMatch }

    public sealed class Match3Move
    {
        public bool Accepted;
        public MoveReject Reject;
        public Side Side;
        public Cell A, B;
        /// <summary>Board before the swap.</summary>
        public int[][] BoardBefore;
        /// <summary>Tiers before the swap / after the last wave / for the next turn (same moments as the boards).</summary>
        public int[][] TiersBefore, TiersSettled, TiersAfter;
        public List<Match3Step> Steps = new List<Match3Step>();
        /// <summary>Every chain of every wave, in wave order.</summary>
        public List<Chain> Chains = new List<Chain>();
        public Effects Effects;
        public int Absorbed, HpLoss, Healed;
        /// <summary>MP the mover gained (mana icon, capped at MaxMp; brief_match3 14).</summary>
        public int ManaGained;
        /// <summary>No move was left after the cascades, so the board was reshuffled.</summary>
        public bool Shuffled;
        /// <summary>The mover keeps the turn: a trigger held and under sfExtraTurnMax in a row (brief_match3 11).</summary>
        public bool ExtraTurn;
        /// <summary>Trigger (a): some wave had a match of sfExtraTurnMatchLen+ (run of 4+, or an L / T / + group of 5+).</summary>
        public bool ByMatch;
        /// <summary>Trigger (b): the move had sfExtraTurnCascades+ waves (the first included).</summary>
        public bool ByCascade;
        /// <summary>This move was itself an extra turn (the mover kept its shield).</summary>
        public bool WasExtraTurn;
        /// <summary>Extra turns in a row after this move (1..sfExtraTurnMax when ExtraTurn, else 0).</summary>
        public int ExtraTurnsInRow;
        /// <summary>Stacking extra turns: moves this move added to the bank (0, 1, or sfExtraTurnBigGain).</summary>
        public int ExtraGain;
        /// <summary>Stacking extra turns: the move was "big" (Nova, match of 5+, or sfExtraTurnBigCascades+ waves).</summary>
        public bool ByBig;
        /// <summary>Stacking extra turns: moves the mover still has after this one ("Còn N lượt"; 0 = the turn passes).</summary>
        public int ExtraTurnsLeft;
        /// <summary>Board after the last wave, before any reshuffle.</summary>
        public int[][] BoardSettled;
        /// <summary>Board the next turn starts from (after the reshuffle, if any).</summary>
        public int[][] BoardAfter;
    }

    public static partial class Match3Rules
    {
        private const int N = Match3Const.Size;

        public static bool Inside(Cell c) => c.X >= 0 && c.X < N && c.Y >= 0 && c.Y < N;

        public static bool Adjacent(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) == 1;

        public static int[][] NewGrid()
        {
            var g = new int[N][];
            for (int y = 0; y < N; y++) g[y] = new int[N];
            return g;
        }

        public static int[][] Copy(int[][] g) => g.Select(r => (int[])r.Clone()).ToArray();

        /// <summary>A board of tier 1 gems.</summary>
        public static int[][] NormalTiers()
        {
            var t = NewGrid();
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) t[y][x] = Match3Const.TierNormal;
            return t;
        }

        /// <summary>Throws unless t is 7 x 7 tiers in [1, 3]. Returns a copy (all normal for null).</summary>
        public static int[][] ValidateTiers(int[][] t)
        {
            if (t == null) return NormalTiers();
            bool ok = t.Length == N && t.All(r => r != null && r.Length == N && r.All(v => v >= Match3Const.TierNormal && v <= Match3Const.TierNova));
            if (!ok) throw new ArgumentException("Slot Five match-3: tiers must be 7 rows x 7 columns of 1..3");
            return Copy(t);
        }

        /// <summary>Tier a straight run creates: 4 = Power, 5+ = Nova, else none (0).</summary>
        public static int TierOfRun(int length) =>
            length >= 5 ? Match3Const.TierNova : length == 4 ? Match3Const.TierPower : 0;

        public static void Swap(int[][] g, Cell a, Cell b)
        {
            int t = g[a.Y][a.X];
            g[a.Y][a.X] = g[b.Y][b.X];
            g[b.Y][b.X] = t;
        }

        /// <summary>Throws unless g is 7 rows x 7 columns of icons in [0, 8). Returns a copy.</summary>
        public static int[][] Validate(int[][] g)
        {
            bool ok = g != null && g.Length == N && g.All(r => r != null && r.Length == N && r.All(v => v >= 0 && v < SlotFiveConst.IconCount));
            if (!ok) throw new ArgumentException("Slot Five match-3: board must be 7 rows x 7 columns of icons 0..7");
            return Copy(g);
        }

        private static Chain MakeRun(int icon, Dir dir, Cell[] cells, EffectConfig cfg, double mult, int wave)
        {
            var kind = SlotFiveConst.IconKinds[icon];
            int value = kind == Kind.None ? 0 : TurnTiming.JsRound(cfg.Base[icon] * cfg.LengthMult(cells.Length) * mult);
            return new Chain { Icon = icon, Dir = dir, Length = cells.Length, Cells = cells, Kind = kind, Value = value, Cascade = wave };
        }

        /// <summary>Every maximal run of 3+ equal gems: row runs (by row, then column), then column runs (by column, then row).</summary>
        public static List<Chain> FindRuns(int[][] g, EffectConfig cfg, double mult = 1, int wave = 0)
        {
            var runs = new List<Chain>();
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N;)
                {
                    int icon = g[y][x], end = x + 1;
                    while (end < N && g[y][end] == icon) end++;
                    if (icon >= 0 && end - x >= 3)
                    {
                        var cells = new Cell[end - x];
                        for (int i = 0; i < cells.Length; i++) cells[i] = new Cell(x + i, y);
                        runs.Add(MakeRun(icon, Dir.H, cells, cfg, mult, wave));
                    }
                    x = end;
                }
            for (int x = 0; x < N; x++)
                for (int y = 0; y < N;)
                {
                    int icon = g[y][x], end = y + 1;
                    while (end < N && g[end][x] == icon) end++;
                    if (icon >= 0 && end - y >= 3)
                    {
                        var cells = new Cell[end - y];
                        for (int i = 0; i < cells.Length; i++) cells[i] = new Cell(x, y + i);
                        runs.Add(MakeRun(icon, Dir.V, cells, cfg, mult, wave));
                    }
                    y = end;
                }
            return runs;
        }

        public static bool HasRun(int[][] g)
        {
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int v = g[y][x];
                    if (v < 0) continue;
                    if (x + 2 < N && g[y][x + 1] == v && g[y][x + 2] == v) return true;
                    if (y + 2 < N && g[y + 1][x] == v && g[y + 2][x] == v) return true;
                }
            return false;
        }

        /// <summary>
        /// Cells a lucky run blasts (brief_match3 5): the lines just beside it, over its span (or whole lines with
        /// fullLine). Cells already in a run are left out. Scan order.
        /// </summary>
        public static List<Cell> LuckyBlast(List<Chain> runs, bool fullLine)
        {
            var inRun = new HashSet<Cell>(runs.SelectMany(r => r.Cells));
            var hit = new HashSet<Cell>();
            foreach (var r in runs)
            {
                if (r.Icon != SlotFiveConst.LuckyIcon) continue;
                if (r.Dir == Dir.H)
                {
                    int y = r.Cells[0].Y;
                    int x0 = fullLine ? 0 : r.Cells.Min(c => c.X), x1 = fullLine ? N - 1 : r.Cells.Max(c => c.X);
                    foreach (int dy in new[] { -1, 1 })
                        for (int x = x0; x <= x1; x++) Add(new Cell(x, y + dy));
                }
                else
                {
                    int x = r.Cells[0].X;
                    int y0 = fullLine ? 0 : r.Cells.Min(c => c.Y), y1 = fullLine ? N - 1 : r.Cells.Max(c => c.Y);
                    foreach (int dx in new[] { -1, 1 })
                        for (int y = y0; y <= y1; y++) Add(new Cell(x + dx, y));
                }
            }
            return hit.OrderBy(c => c.Y).ThenBy(c => c.X).ToList();

            void Add(Cell c)
            {
                if (Inside(c) && !inRun.Contains(c)) hit.Add(c);
            }
        }

        /// <summary>
        /// Blasted gems grouped by icon (ascending): value = round(base * count / 3 * mult), x powerMult when the group
        /// holds a Power gem (tiers given).
        /// </summary>
        public static List<Chain> BlastChains(int[][] g, List<Cell> blasted, EffectConfig cfg, double mult, int wave,
            int[][] tiers = null, int powerMult = 1)
        {
            var output = new List<Chain>();
            foreach (var group in blasted.GroupBy(c => g[c.Y][c.X]).OrderBy(gr => gr.Key))
            {
                if (group.Key < 0) continue;
                output.Add(BlastChain(group.Key, group.ToArray(), cfg, mult, wave, tiers, powerMult));
            }
            return output;
        }

        private static Chain BlastChain(int icon, Cell[] cells, EffectConfig cfg, double mult, int wave, int[][] tiers, int powerMult)
        {
            var kind = SlotFiveConst.IconKinds[icon];
            bool power = tiers != null && cells.Any(c => tiers[c.Y][c.X] == Match3Const.TierPower);
            int value = kind == Kind.None ? 0 : TurnTiming.JsRound(cfg.Base[icon] * cells.Length / 3.0 * mult * (power ? powerMult : 1));
            return new Chain
            {
                Icon = icon, Dir = Dir.H, Length = cells.Length, Cells = cells, Kind = kind, Value = value,
                Blast = true, Cascade = wave, Power = power,
            };
        }

        public static bool IsValidSwap(int[][] g, Cell a, Cell b) => IsValidSwap(g, null, a, b);

        /// <summary>A swap is valid when it makes a run, or when it is a combo (tiers given, brief_match3 9.4).</summary>
        public static bool IsValidSwap(int[][] g, int[][] tiers, Cell a, Cell b)
        {
            if (!Inside(a) || !Inside(b) || !Adjacent(a, b)) return false;
            if (tiers != null && IsCombo(tiers, a, b)) return true;
            var copy = Copy(g);
            Swap(copy, a, b);
            return HasRun(copy);
        }

        public static List<(Cell A, Cell B)> FindMoves(int[][] g) => FindMoves(g, null);

        /// <summary>Every valid swap (combos included when tiers are given), scan order: right neighbour, then lower.</summary>
        public static List<(Cell A, Cell B)> FindMoves(int[][] g, int[][] tiers)
        {
            var moves = new List<(Cell, Cell)>();
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var a = new Cell(x, y);
                    if (x + 1 < N && IsValidSwap(g, tiers, a, new Cell(x + 1, y))) moves.Add((a, new Cell(x + 1, y)));
                    if (y + 1 < N && IsValidSwap(g, tiers, a, new Cell(x, y + 1))) moves.Add((a, new Cell(x, y + 1)));
                }
            return moves;
        }
    }

    /// <summary>The board and its refill stream.</summary>
    public sealed class Match3Board
    {
        private const int N = Match3Const.Size;
        private readonly Rng _rng;
        private readonly GridConfig _config;
        private readonly Queue<int> _forced = new Queue<int>();

        public int[][] Grid;
        /// <summary>Tier of each gem (brief_match3 8), same shape as Grid; 0 only for an empty cell mid-wave.</summary>
        public int[][] Tiers;

        public Match3Board(uint seed, GridConfig config, int[][] start = null, int[][] tiers = null)
        {
            _config = config;
            _rng = new Rng(Rng.StreamSeed(seed, Match3Const.StreamBoard));
            Grid = start != null ? Match3Rules.Validate(start) : Generate();
            Tiers = Match3Rules.ValidateTiers(tiers);
        }

        /// <summary>Swaps two gems with their tiers.</summary>
        public void Swap(Cell a, Cell b)
        {
            Match3Rules.Swap(Grid, a, b);
            Match3Rules.Swap(Tiers, a, b);
        }

        /// <summary>Queues icons for the next refills (tests and dev tools), used before the rng.</summary>
        public void ForceRefill(IEnumerable<int> icons)
        {
            foreach (int i in icons) _forced.Enqueue(i);
        }

        /// <summary>One weighted draw over the active icons (same table as the slot grid).</summary>
        public int Draw()
        {
            if (_forced.Count > 0) return _forced.Dequeue();
            int r = _rng.Int(_config.TotalWeight), sum = 0;
            foreach (int icon in _config.ActiveIcons)
            {
                sum += _config.Weights[icon];
                if (sum > r) return icon;
            }
            throw new InvalidOperationException("Slot Five match-3: icon draw fell through the weight table");
        }

        /// <summary>Opening board: no run, at least one move.</summary>
        public int[][] Generate()
        {
            int[][] g = null;
            for (int attempt = 0; attempt < 200; attempt++)
            {
                g = Match3Rules.NewGrid();
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        int icon = Draw();
                        for (int tries = 0; tries < 30 && MakesRun(g, x, y, icon); tries++) icon = Draw();
                        g[y][x] = icon;
                    }
                if (!Match3Rules.HasRun(g) && Match3Rules.FindMoves(g).Count > 0) return g;
            }
            return g;
        }

        private static bool MakesRun(int[][] g, int x, int y, int icon) =>
            (x >= 2 && g[y][x - 1] == icon && g[y][x - 2] == icon) || (y >= 2 && g[y - 1][x] == icon && g[y - 2][x] == icon);

        /// <summary>
        /// Clears runs wave after wave until the board is stable (brief_match3 3, 8). a / b: the swapped cells, where a
        /// special made on the first wave goes.
        /// </summary>
        public List<Match3Step> Resolve(EffectConfig cfg, double cascadeStep, bool luckyFullLine, int powerMult = 2,
            Cell? a = null, Cell? b = null, bool combo = false)
        {
            var steps = new List<Match3Step>();
            for (int k = 0; k < Match3Const.MaxWaves; k++)
            {
                double mult = 1 + cascadeStep * k;
                var step = k == 0 && combo && a.HasValue && b.HasValue
                    ? Match3Rules.ComboWave(Grid, Tiers, cfg, mult, k, powerMult, a.Value, b.Value)
                    : k == 0
                        ? Match3Rules.ClearWave(Grid, Tiers, cfg, mult, k, luckyFullLine, powerMult, a, b)
                        : Match3Rules.ClearWave(Grid, Tiers, cfg, mult, k, luckyFullLine, powerMult);
                if (step.Cleared.Count == 0) break;
                foreach (var c in step.Cleared) { Grid[c.Y][c.X] = -1; Tiers[c.Y][c.X] = 0; }
                foreach (var cr in step.Created) Tiers[cr.Cell.Y][cr.Cell.X] = cr.Tier;
                Collapse(step);
                step.BoardAfter = Match3Rules.Copy(Grid);
                step.TiersAfter = Match3Rules.Copy(Tiers);
                steps.Add(step);
            }
            return steps;
        }

        /// <summary>Gravity then refill, column by column (left to right); new gems are drawn bottom-up.</summary>
        private void Collapse(Match3Step step)
        {
            for (int x = 0; x < N; x++)
            {
                int write = N - 1;
                for (int y = N - 1; y >= 0; y--)
                {
                    int v = Grid[y][x];
                    if (v < 0) continue;
                    if (y != write)
                    {
                        step.Falls.Add(new Fall { From = new Cell(x, y), To = new Cell(x, write), Icon = v, Tier = Tiers[y][x] });
                        Grid[write][x] = v;
                        Grid[y][x] = -1;
                        Tiers[write][x] = Tiers[y][x];
                        Tiers[y][x] = 0;
                    }
                    write--;
                }
                int empties = write + 1;
                for (int y = write; y >= 0; y--)
                {
                    int icon = Draw();
                    Grid[y][x] = icon;
                    Tiers[y][x] = Match3Const.TierNormal;
                    step.Spawns.Add(new Spawn { To = new Cell(x, y), Icon = icon, Drop = empties });
                }
            }
        }

        /// <summary>
        /// Reshuffles the gems (same counts per icon, specials keep their tier) until there is no run and at least one move.
        /// </summary>
        public void Shuffle()
        {
            var gems = Grid.SelectMany(r => r).Zip(Tiers.SelectMany(r => r), (icon, tier) => (icon, tier)).ToList();
            for (int attempt = 0; attempt < 200; attempt++)
            {
                for (int i = gems.Count - 1; i > 0; i--)
                {
                    int j = _rng.Int(i + 1);
                    (gems[i], gems[j]) = (gems[j], gems[i]);
                }
                var g = Match3Rules.NewGrid();
                var t = Match3Rules.NewGrid();
                for (int i = 0; i < gems.Count; i++) { g[i / N][i % N] = gems[i].icon; t[i / N][i % N] = gems[i].tier; }
                if (!Match3Rules.HasRun(g) && Match3Rules.FindMoves(g, t).Count > 0) { Grid = g; Tiers = t; return; }
            }
            Grid = Generate();   // counts that cannot be arranged: a fresh board
            Tiers = Match3Rules.NormalTiers();
        }
    }

    /// <summary>
    /// One match-3 match. Same fighters, rules and order as <see cref="Battle"/> (brief 4.5), with a move instead of a spin.
    /// Tuning is snapshotted when the battle is created.
    /// </summary>
    public sealed class Match3Battle
    {
        public readonly uint Seed;
        public readonly int Element;
        public readonly int[] ActiveIcons;

        private readonly Match3Board _board;
        private readonly EffectConfig _effectConfig;
        private readonly double _cascadeStep;
        private readonly bool _luckyFullLine;
        private readonly int _powerMult;
        private readonly Fighter _player;
        private readonly Fighter _foe;
        private BattleStatus _status = BattleStatus.Playing;
        private Side _turn;
        private int _moves;
        private readonly int _extraTurnMatchLen;
        private readonly int _extraTurnCascades;
        private readonly int _extraTurnMax;
        private readonly bool _extraStack;
        private readonly int _extraBigGain, _extraBigCascades, _extraTurnTurnMax;
        /// <summary>Extra turns the side in _turn has taken in a row (0 when the turn just passed).</summary>
        private int _extraInRow;
        /// <summary>Stacking: moves the side in _turn still has banked, the next one included (0 on a normal turn).</summary>
        private int _extraBank;

        /// <summary>
        /// Level difficulty (brief_match3 12): every chain value of a foe move is multiplied by these (rounded, after
        /// cascade / Power multipliers). 1 = unchanged. The foe's move scoring still uses the plain values.
        /// </summary>
        public double FoeDamageMult { get => FoeCombat.DamageMult; set => FoeCombat.DamageMult = value; }
        public double FoeHealMult { get => FoeCombat.HealMult; set => FoeCombat.HealMult = value; }
        public double FoeShieldMult { get => FoeCombat.ShieldMult; set => FoeCombat.ShieldMult = value; }
        /// <summary>Same for the player's moves (hero stats by level and equipment, brief_match3 13).</summary>
        public double PlayerDamageMult { get => PlayerCombat.DamageMult; set => PlayerCombat.DamageMult = value; }
        public double PlayerHealMult { get => PlayerCombat.HealMult; set => PlayerCombat.HealMult = value; }
        public double PlayerShieldMult { get => PlayerCombat.ShieldMult; set => PlayerCombat.ShieldMult = value; }

        /// <summary>Combat stats of each side (brief_match3 14): multipliers, crit, accuracy, dodge, armor. Defaults change nothing.</summary>
        public readonly SideCombat PlayerCombat = new SideCombat(), FoeCombat = new SideCombat();
        private readonly Rng _combatRng;
        private readonly double _critMult;

        public Match3Battle(uint seed, SlotFiveTuning tuning, BattleSetup setup = null)
        {
            setup = setup ?? new BattleSetup();
            Seed = seed;
            var gridConfig = new GridConfig(tuning);
            Element = gridConfig.Element;
            ActiveIcons = (int[])gridConfig.ActiveIcons.Clone();
            _effectConfig = new EffectConfig(tuning);
            _cascadeStep = tuning.sfCascadeStep;
            _luckyFullLine = tuning.sfLuckyFullLine != 0;
            _powerMult = tuning.sfPowerMult;
            _extraTurnMatchLen = tuning.sfExtraTurnMatchLen;
            _extraTurnCascades = tuning.sfExtraTurnCascades;
            _extraTurnMax = tuning.sfExtraTurnMax;
            _extraStack = tuning.sfExtraTurnStack != 0;
            _extraBigGain = Math.Max(1, tuning.sfExtraTurnBigGain);
            _extraBigCascades = tuning.sfExtraTurnBigCascades;
            _extraTurnTurnMax = tuning.sfExtraTurnTurnMax;
            _critMult = tuning.sfCritMult;
            _combatRng = new Rng(Rng.StreamSeed(seed, Match3Combat.StreamCombat));
            _board = new Match3Board(seed, gridConfig, setup.Board, setup.Tiers);
            if (setup.Refills != null) _board.ForceRefill(setup.Refills);
            _player = MakeFighter(tuning.sfPlayerMaxHp, tuning.sfMaxMp, setup.Player, "player");
            _foe = MakeFighter(tuning.sfFoeMaxHp, tuning.sfMaxMp, setup.Foe, "foe");
            _turn = setup.Turn ?? Side.Player;
        }

        private static Fighter MakeFighter(int defaultMaxHp, int defaultMaxMp, FighterSetup over, string label)
        {
            int maxHp = over?.MaxHp ?? defaultMaxHp;
            int maxMp = Math.Max(0, over?.MaxMp ?? defaultMaxMp);
            var f = new Fighter { MaxHp = maxHp, Hp = over?.Hp ?? maxHp, Shield = over?.Shield ?? 0, MaxMp = maxMp, Mp = Math.Min(maxMp, Math.Max(0, over?.Mp ?? 0)) };
            if (f.MaxHp < 1) throw new ArgumentException($"Slot Five: {label}.maxHp must be a positive integer");
            if (f.Hp < 1 || f.Hp > f.MaxHp) throw new ArgumentException($"Slot Five: {label}.hp must be in [1, maxHp]");
            if (f.Shield < 0) throw new ArgumentException($"Slot Five: {label}.shield must be non-negative");
            return f;
        }

        public BattleState GetState() => new BattleState
        {
            Status = _status, Turn = _turn, SpinIndex = _moves,
            ExtraTurn = _extraInRow > 0, ExtraTurnsInRow = _extraInRow, ExtraTurnsLeft = _extraStack ? _extraBank : 0,
            Player = _player.Clone(), Foe = _foe.Clone(),
        };

        public int[][] GetGrid() => Match3Rules.Copy(_board.Grid);

        /// <summary>Tier of every gem (1 normal, 2 Power, 3 Nova).</summary>
        public int[][] GetTiers() => Match3Rules.Copy(_board.Tiers);

        /// <summary>Valid swap on the current board: a run, or a combo (brief_match3 9.4).</summary>
        public bool IsValidSwap(Cell a, Cell b) => Match3Rules.IsValidSwap(_board.Grid, _board.Tiers, a, b);

        /// <summary>Queues icons for the next refills (tests, dev tools).</summary>
        public void ForceRefill(IEnumerable<int> icons) => _board.ForceRefill(icons);

        /// <summary>Plays one swap for the side whose turn it is. A swap without a run is rejected and changes nothing.</summary>
        public Match3Move MakeMove(Cell a, Cell b)
        {
            var side = _turn;
            var move = new Match3Move { Side = side, A = a, B = b, BoardBefore = GetGrid(), TiersBefore = GetTiers() };
            move.TiersAfter = move.TiersBefore;
            if (_status != BattleStatus.Playing) { move.Reject = MoveReject.Ended; move.BoardAfter = GetGrid(); return move; }
            if (!Match3Rules.Inside(a) || !Match3Rules.Inside(b) || !Match3Rules.Adjacent(a, b))
            {
                move.Reject = MoveReject.NotAdjacent; move.BoardAfter = GetGrid(); return move;
            }
            if (!Match3Rules.IsValidSwap(_board.Grid, _board.Tiers, a, b)) { move.Reject = MoveReject.NoMatch; move.BoardAfter = GetGrid(); return move; }

            move.Accepted = true;
            var p = side == Side.Player ? _player : _foe;
            var q = side == Side.Player ? _foe : _player;
            // 2. The mover's old shield has already covered the other side's last attack. On an extra turn the other
            //    side has not attacked yet, so the shield stays.
            move.WasExtraTurn = _extraInRow > 0;
            if (!move.WasExtraTurn) p.Shield = 0;
            if (_extraStack && _extraBank > 0) _extraBank--;              // this move spends one banked move
            // 3. Swap and resolve every cascade wave.
            bool combo = Match3Rules.IsCombo(_board.Tiers, a, b);
            _board.Swap(a, b);
            move.Steps = _board.Resolve(_effectConfig, _cascadeStep, _luckyFullLine, _powerMult, a, b, combo);
            // 3b. Combat stats (brief_match3 14): multipliers, then dodge / crit / armor per damage chain.
            if (side == Side.Foe) Match3Combat.Apply(move.Steps, FoeCombat, PlayerCombat, _critMult, _combatRng);
            else Match3Combat.Apply(move.Steps, PlayerCombat, FoeCombat, _critMult, _combatRng);
            var fx = new Effects();
            foreach (var step in move.Steps)
                foreach (var c in step.Chains)
                {
                    move.Chains.Add(c);
                    fx.Add(c.Kind, c.Value);
                }
            move.Effects = fx;
            move.BoardSettled = GetGrid();
            move.TiersSettled = GetTiers();
            move.ByMatch = move.Steps.Any(st => st.MaxMatch >= _extraTurnMatchLen);
            move.ByCascade = move.Steps.Count >= _extraTurnCascades;
            move.ByBig = move.Steps.Count >= _extraBigCascades
                || move.Steps.Any(st => st.MaxMatch >= 5 || st.Novas.Count > 0 || st.Created.Any(c => c.Tier == Match3Const.TierNova));
            // 4. Heal, capped at maxHp.
            move.Healed = Math.Min(p.MaxHp - p.Hp, fx.Heal);
            p.Hp += move.Healed;
            // 5. New shield replaces, never stacks (an extra turn keeps the bigger one).
            p.Shield = move.WasExtraTurn ? Math.Max(p.Shield, fx.Shield) : fx.Shield;
            // 5b. Mana fills MP, capped (skills later, brief_match3 14).
            move.ManaGained = Math.Min(p.MaxMp - p.Mp, fx.Mana);
            p.Mp += move.ManaGained;
            // 6. Damage hits the other side's shield first.
            move.Absorbed = Math.Min(q.Shield, fx.Damage);
            q.Shield -= move.Absorbed;
            move.HpLoss = Math.Min(q.Hp, fx.Damage - move.Absorbed);
            q.Hp -= move.HpLoss;
            // 7. End of turn.
            _moves++;
            if (q.Hp == 0) _status = side == Side.Player ? BattleStatus.Won : BattleStatus.Lost;
            else
            {
                if (_extraStack)
                {
                    // Stacking (brief_match3 16): a match of 4+ or 3+ waves adds 1 banked move, a big move adds
                    // _extraBigGain; the bank is capped at _extraTurnMax; the mover keeps the turn while it has some.
                    if (move.ByMatch || move.ByCascade || move.ByBig)
                    {
                        move.ExtraGain = move.ByBig ? _extraBigGain : 1;
                        _extraBank = Math.Min(_extraTurnMax, _extraBank + move.ExtraGain);
                    }
                    // Most moves in one turn: this one was move _extraInRow + 1 of the turn.
                    if (_extraTurnTurnMax > 0) _extraBank = Math.Min(_extraBank, Math.Max(0, _extraTurnTurnMax - (_extraInRow + 1)));
                    if (_extraBank > 0)
                    {
                        _extraInRow++;
                        move.ExtraTurn = true;
                        move.ExtraTurnsInRow = _extraInRow;
                        move.ExtraTurnsLeft = _extraBank;
                    }
                    else
                    {
                        _extraInRow = 0;
                        _turn = Battle.Other(side);
                    }
                }
                // A match of 4+ or 3+ waves keeps the turn, at most _extraTurnMax times in a row (brief_match3 11).
                else if ((move.ByMatch || move.ByCascade) && _extraInRow < _extraTurnMax)
                {
                    _extraInRow++;
                    move.ExtraTurn = true;
                    move.ExtraTurnsInRow = _extraInRow;
                }
                else
                {
                    _extraInRow = 0;
                    _turn = Battle.Other(side);
                }
                if (Match3Rules.FindMoves(_board.Grid, _board.Tiers).Count == 0) { _board.Shuffle(); move.Shuffled = true; }
            }
            move.BoardAfter = GetGrid();
            move.TiersAfter = GetTiers();
            return move;
        }

        /// <summary>
        /// The foe's pick (brief_match3 6): best score on the first wave only (no peeking at the refill), ties to the
        /// first move in scan order.
        /// </summary>
        public (Cell A, Cell B)? ChooseMove() => ChooseMove(true);

        /// <summary>
        /// Greedy pick; seeSpecials = false scores as if every gem were normal (no combo-only swaps, no Power / Nova
        /// effects), for a weaker level foe (brief_match3 12). Falls back to the full pick when only combos are left.
        /// </summary>
        public (Cell A, Cell B)? ChooseMove(bool seeSpecials)
        {
            var mover = _turn == Side.Player ? _player : _foe;
            var tiers = seeSpecials ? _board.Tiers : Match3Rules.NormalTiers();
            var moves = Match3Rules.FindMoves(_board.Grid, tiers);
            if (moves.Count == 0 && !seeSpecials) return ChooseMove(true);
            (Cell, Cell)? best = null;
            double bestScore = double.NegativeInfinity;
            foreach (var m in moves)
            {
                double s = Score(m.A, m.B, mover, tiers);
                if (s > bestScore) { bestScore = s; best = m; }
            }
            return best;
        }

        /// <summary>
        /// First-wave score of a swap, special gems included: damage + heal (x0.3 at full hp) + shield x0.7.
        /// </summary>
        public double Score(Cell a, Cell b, Fighter mover) => Score(a, b, mover, _board.Tiers);

        private double Score(Cell a, Cell b, Fighter mover, int[][] tiers)
        {
            var g = GetGrid();
            var t = Match3Rules.Copy(tiers);
            bool combo = Match3Rules.IsCombo(t, a, b);
            Match3Rules.Swap(g, a, b);
            Match3Rules.Swap(t, a, b);
            var chains = combo
                ? Match3Rules.ComboWave(g, t, _effectConfig, 1, 0, _powerMult, a, b).Chains
                : Match3Rules.ClearWave(g, t, _effectConfig, 1, 0, _luckyFullLine, _powerMult, a, b).Chains;
            double dmg = 0, heal = 0, shield = 0;
            foreach (var c in chains)
            {
                if (c.Kind == Kind.Damage) dmg += c.Value;
                else if (c.Kind == Kind.Heal) heal += c.Value;
                else if (c.Kind == Kind.Shield) shield += c.Value;
            }
            return dmg + heal * (mover.Hp >= mover.MaxHp ? 0.3 : 1.0) + shield * 0.7;
        }
    }
}
