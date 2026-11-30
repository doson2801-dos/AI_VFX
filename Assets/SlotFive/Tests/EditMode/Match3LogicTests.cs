using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Match-3 rules (Docs/SlotFive/brief_match3.md) on Match3Rules / Match3Board / Match3Battle.</summary>
    public class Match3LogicTests
    {
        private const int N = Match3Const.Size;
        private static readonly int[] Palette = { 5, 6, 1, 4 };   // heal, shield, volt, blade

        /// <summary>No run anywhere: grid[y][x] = Palette[(x + 2y) % 4] (rows cycle 4 icons, columns alternate 2).</summary>
        private static int[][] Base()
        {
            var g = Match3Rules.NewGrid();
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    g[y][x] = Palette[(x + 2 * y) % 4];
            return g;
        }

        private static Cell C(int x, int y) => new Cell(x, y);

        /// <summary>Row 0 becomes 4,4,4 (blade) after swapping (2,0) with (2,1).</summary>
        private static int[][] BladeSetup()
        {
            var g = Base();
            g[0][0] = 4; g[0][1] = 4; g[1][2] = 4;
            g[0][3] = 6;                                   // (3,0) is blade in Base: keep the run at exactly 3
            return g;
        }

        private static Match3Battle Fight(int[][] board, List<int> refills = null, BattleSetup extra = null)
        {
            var setup = extra ?? new BattleSetup();
            setup.Board = board;
            setup.Refills = refills;
            return new Match3Battle(42, Brief(), setup);
        }

        // ------------------------------------------------------------ board

        [Test]
        public void OpeningBoard_NoRun_HasMove_ActiveIconsOnly_Deterministic()
        {
            for (uint seed = 1; seed <= 40; seed++)
            {
                var a = new Match3Battle(seed, Brief()).GetGrid();
                var b = new Match3Battle(seed, Brief()).GetGrid();
                Assert.AreEqual(N, a.Length);
                Assert.IsFalse(Match3Rules.HasRun(a), $"seed {seed}");
                Assert.Greater(Match3Rules.FindMoves(a).Count, 0, $"seed {seed}");
                Assert.IsTrue(a.All(r => r.All(v => new[] { 1, 4, 5, 6, 7 }.Contains(v))));
                for (int y = 0; y < N; y++) CollectionAssert.AreEqual(a[y], b[y]);
            }
        }

        [Test]
        public void Base_HasNoRun() => Assert.IsFalse(Match3Rules.HasRun(Base()));

        [Test]
        public void FindRuns_RowColumnAndL_NoDiagonal()
        {
            var cfg = new EffectConfig(Brief());
            var g = Base();
            g[3][1] = 4; g[3][2] = 4; g[3][3] = 4;            // row run of 3 blades
            g[4][3] = 4; g[5][3] = 4;                         // column run through (3,3): L shape, 2 runs sharing a cell
            g[0][0] = 7; g[1][1] = 7; g[2][2] = 7;            // a diagonal is not a run
            var runs = Match3Rules.FindRuns(g, cfg);
            Assert.AreEqual(2, runs.Count);
            Assert.AreEqual(Dir.H, runs[0].Dir);
            Assert.AreEqual(Dir.V, runs[1].Dir);
            Assert.Contains(C(3, 3), runs[0].Cells);
            Assert.Contains(C(3, 3), runs[1].Cells);
            Assert.AreEqual(5, runs[0].Value);                // sfBBlade x1
        }

        [Test]
        public void LongRun_UsesLen4Mult_AndValueIncludesCascade()
        {
            var t = Brief();
            var cfg = new EffectConfig(t);
            var g = Base();
            for (int x = 1; x <= 4; x++) g[2][x] = 6;
            g[2][5] = 1;                                   // (5,2) is shield in Base: keep the run at exactly 4
            var run = Match3Rules.FindRuns(g, cfg, 1.5, 1).Single(r => r.Dir == Dir.H);
            Assert.AreEqual(4, run.Length);
            Assert.AreEqual(TurnTiming.JsRound(t.sfBShield * t.sfLen4Mult * 1.5), run.Value);
            Assert.AreEqual(1, run.Cascade);
        }

        [Test]
        public void InvalidSwaps_AreRejected_WithoutChangingAnything()
        {
            var b = Fight(BladeSetup());
            var before = b.GetGrid();
            var far = b.MakeMove(C(0, 0), C(2, 0));
            Assert.IsFalse(far.Accepted);
            Assert.AreEqual(MoveReject.NotAdjacent, far.Reject);
            var dud = b.MakeMove(C(5, 5), C(6, 5));
            Assert.IsFalse(dud.Accepted);
            Assert.AreEqual(MoveReject.NoMatch, dud.Reject);
            var s = b.GetState();
            Assert.AreEqual(Side.Player, s.Turn);
            Assert.AreEqual(0, s.SpinIndex);
            for (int y = 0; y < N; y++) CollectionAssert.AreEqual(before[y], b.GetGrid()[y]);
        }

        [Test]
        public void ValidSwap_ClearsFallsRefills_AndHitsTheFoe()
        {
            var t = Brief();
            var b = Fight(BladeSetup(), new List<int> { 6, 5, 6 });
            var m = b.MakeMove(C(2, 0), C(2, 1));
            Assert.IsTrue(m.Accepted);
            Assert.AreEqual(1, m.Steps.Count);
            var step = m.Steps[0];
            Assert.AreEqual(1, step.Chains.Count);
            Assert.AreEqual(4, step.Chains[0].Icon);
            CollectionAssert.AreEqual(new[] { C(0, 0), C(1, 0), C(2, 0) }, step.Cleared);
            Assert.AreEqual(0, step.Falls.Count);                       // nothing above row 0
            Assert.AreEqual(3, step.Spawns.Count);
            Assert.IsTrue(step.Spawns.All(s => s.Drop == 1));
            Assert.AreEqual(t.sfBBlade, m.Effects.Damage);
            Assert.AreEqual(t.sfFoeMaxHp - t.sfBBlade, b.GetState().Foe.Hp);
            Assert.AreEqual(Side.Foe, b.GetState().Turn);
            Assert.IsTrue(b.GetGrid().All(r => r.All(v => v >= 0)));
            CollectionAssert.AreEqual(new[] { 6, 5, 6, 6 }, m.BoardSettled[0].Take(4));
        }

        [Test]
        public void Gravity_MovesGemsDown_AndSpawnsStartAboveTheBoard()
        {
            var g = Base();
            g[4][3] = 4; g[5][3] = 4; g[6][3] = 6; g[6][2] = 4;       // column 3 gets 4,4,4 at rows 4..6 after the swap
            Assert.IsFalse(Match3Rules.HasRun(g));
            var above = new[] { g[0][3], g[1][3], g[2][3], g[3][3] };
            var b = Fight(g, new List<int> { 5, 6, 5 });
            var m = b.MakeMove(C(2, 6), C(3, 6));
            Assert.IsTrue(m.Accepted);
            var step = m.Steps[0];
            Assert.AreEqual(4, step.Falls.Count);
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(C(3, i), step.Falls.First(f => f.From.Y == i).From);
                Assert.AreEqual(C(3, i + 3), step.Falls.First(f => f.From.Y == i).To);
                Assert.AreEqual(above[i], step.Falls.First(f => f.From.Y == i).Icon);
            }
            Assert.AreEqual(3, step.Spawns.Count);
            Assert.IsTrue(step.Spawns.All(s => s.To.X == 3 && s.Drop == 3));
        }

        [Test]
        public void Cascade_SecondWaveUsesTheMultiplier()
        {
            var t = Brief();
            // After the blade run of row 0 clears, the refill 1,1,1 lines up volt in row 0 and in column 2 (wave 1).
            var b = Fight(BladeSetup(), new List<int> { 1, 1, 1, 6, 5, 6, 5, 6, 5 });
            var m = b.MakeMove(C(2, 0), C(2, 1));
            Assert.IsTrue(m.Accepted);
            Assert.GreaterOrEqual(m.Steps.Count, 2);
            var wave1 = m.Steps[1];
            Assert.AreEqual(1 + t.sfCascadeStep, wave1.Multiplier, 1e-9);
            Assert.IsTrue(wave1.Chains.Any(c => c.Icon == 1 && c.Dir == Dir.H));
            Assert.IsTrue(wave1.Chains.Any(c => c.Icon == 1 && c.Dir == Dir.V));
            int expected = TurnTiming.JsRound(t.sfBVolt * (1 + t.sfCascadeStep));
            Assert.IsTrue(wave1.Chains.Where(c => c.Icon == 1).All(c => c.Value == expected && c.Cascade == 1));
            Assert.AreEqual(m.Chains.Where(c => c.Kind == Kind.Damage).Sum(c => c.Value), m.Effects.Damage);
        }

        [Test]
        public void LuckyRun_BlastsTheNeighbouringRows_AndBlastedGemsCount()
        {
            var t = Brief();
            var g = Base();
            g[3][1] = 7; g[3][2] = 7; g[4][3] = 7;
            Assert.IsFalse(Match3Rules.HasRun(g));
            var b = Fight(g, Enumerable.Repeat(0, 0).ToList());
            var m = b.MakeMove(C(3, 3), C(3, 4));
            Assert.IsTrue(m.Accepted);
            var step = m.Steps[0];
            CollectionAssert.AreEquivalent(new[] { C(1, 2), C(2, 2), C(3, 2), C(1, 4), C(2, 4), C(3, 4) }, step.Blasted);
            Assert.AreEqual(9, step.Cleared.Count);
            var lucky = step.Chains.Single(c => !c.Blast);
            Assert.AreEqual(7, lucky.Icon);
            Assert.AreEqual(0, lucky.Value);
            var blast = step.Chains.Where(c => c.Blast).ToDictionary(c => c.Icon);
            Assert.AreEqual(TurnTiming.JsRound(t.sfBVolt * 2 / 3.0), blast[1].Value);
            Assert.AreEqual(TurnTiming.JsRound(t.sfBBlade * 1 / 3.0), blast[4].Value);
            Assert.AreEqual(TurnTiming.JsRound(t.sfBShield * 3 / 3.0), blast[6].Value);
        }

        [Test]
        public void LuckyFullLine_BlastsWholeRows()
        {
            var t = Brief();
            t.sfLuckyFullLine = 1;
            var g = Base();
            g[3][1] = 7; g[3][2] = 7; g[4][3] = 7;
            var b = new Match3Battle(42, t, new BattleSetup { Board = g });
            var step = b.MakeMove(C(3, 3), C(3, 4)).Steps[0];
            Assert.AreEqual(14, step.Blasted.Count);
        }

        [Test]
        public void Battle_HealCapsAndShieldReplacesAndBlocks()
        {
            var t = Brief();
            var g = Base();
            g[0][0] = 5; g[0][1] = 5; g[1][2] = 5;   // heal run after the swap (row 0 is 5,6,... so (1,0) must be 5 too)
            var b = Fight(g, new List<int> { 6, 4, 6 },
                new BattleSetup { Player = new FighterSetup { Hp = t.sfPlayerMaxHp - 10, Shield = 7 } });
            var m = b.MakeMove(C(2, 0), C(2, 1));
            Assert.IsTrue(m.Accepted);
            var s = b.GetState();
            Assert.AreEqual(t.sfPlayerMaxHp, s.Player.Hp);
            Assert.AreEqual(10, m.Healed);
            Assert.AreEqual(m.Effects.Shield, s.Player.Shield);          // replaced, old 7 gone
        }

        [Test]
        public void Shuffle_KeepsCounts_NoRun_HasMove()
        {
            var cfg = new GridConfig(Brief());
            var board = new Match3Board(9, cfg, Base());
            var counts = board.Grid.SelectMany(r => r).GroupBy(v => v).ToDictionary(gr => gr.Key, gr => gr.Count());
            board.Shuffle();
            var after = board.Grid.SelectMany(r => r).GroupBy(v => v).ToDictionary(gr => gr.Key, gr => gr.Count());
            CollectionAssert.AreEquivalent(counts, after);
            Assert.IsFalse(Match3Rules.HasRun(board.Grid));
            Assert.Greater(Match3Rules.FindMoves(board.Grid).Count, 0);
        }

        [Test]
        public void Foe_PicksAValidMove_WithTheBestScore()
        {
            for (uint seed = 1; seed <= 20; seed++)
            {
                var b = new Match3Battle(seed, Brief(), new BattleSetup { Turn = Side.Foe });
                var pick = b.ChooseMove();
                Assert.IsTrue(pick.HasValue);
                var g = b.GetGrid();
                Assert.IsTrue(Match3Rules.IsValidSwap(g, pick.Value.A, pick.Value.B));
                var foe = b.GetState().Foe;
                double best = Match3Rules.FindMoves(g).Max(mv => b.Score(mv.A, mv.B, foe));
                Assert.AreEqual(best, b.Score(pick.Value.A, pick.Value.B, foe), 1e-9);
            }
        }

        [Test]
        public void BotMatches_End_KeepInvariants_AndAreDeterministic()
        {
            for (uint seed = 1; seed <= 25; seed++)
            {
                var a = new Match3Battle(seed, Brief());
                var c = new Match3Battle(seed, Brief());
                int moves = 0;
                while (a.GetState().Status == BattleStatus.Playing && moves < 600)
                {
                    var pick = a.ChooseMove();
                    Assert.IsTrue(pick.HasValue, $"seed {seed} move {moves}: no move on the board");
                    var ma = a.MakeMove(pick.Value.A, pick.Value.B);
                    var mc = c.MakeMove(pick.Value.A, pick.Value.B);
                    Assert.IsTrue(ma.Accepted);
                    Assert.AreEqual(ma.Effects.Damage, mc.Effects.Damage);
                    var after = a.GetGrid();
                    Assert.IsFalse(Match3Rules.HasRun(after), $"seed {seed} move {moves}: unresolved run");
                    Assert.Greater(Match3Rules.FindMoves(after, a.GetTiers()).Count, 0, $"seed {seed} move {moves}: stuck board");
                    var s = a.GetState();
                    foreach (var f in new[] { s.Player, s.Foe })
                    {
                        Assert.That(f.Hp, Is.InRange(0, f.MaxHp));
                        Assert.GreaterOrEqual(f.Shield, 0);
                    }
                    moves++;
                }
                Assert.AreNotEqual(BattleStatus.Playing, a.GetState().Status, $"seed {seed} unfinished after {moves} moves");
                for (int y = 0; y < N; y++) CollectionAssert.AreEqual(a.GetGrid()[y], c.GetGrid()[y]);
                TestContext.Progress.WriteLine($"[Match3] seed {seed}: {moves} moves, {a.GetState().Status}");
            }
        }
    }
}
