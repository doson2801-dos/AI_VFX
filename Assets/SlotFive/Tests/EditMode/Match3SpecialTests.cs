using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Special gems (Docs/SlotFive/brief_match3.md section 8): Power from a run of 4, Nova from 5+.</summary>
    public class Match3SpecialTests
    {
        private const int N = Match3Const.Size;
        private const int Power = Match3Const.TierPower, Nova = Match3Const.TierNova;
        private static readonly int[] Palette = { 5, 6, 1, 4, 7 };   // heal, shield, volt, blade, lucky

        /// <summary>No run anywhere: grid[y][x] = Palette[(x + 2y) % 5] (5 distinct icons along rows and columns).</summary>
        private static int[][] Base()
        {
            var g = Match3Rules.NewGrid();
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    g[y][x] = Palette[(x + 2 * y) % 5];
            return g;
        }

        private static Cell C(int x, int y) => new Cell(x, y);

        /// <summary>Row 3 is 6 1 1 7 1 ...: swapping (3,3) with (3,2) (a volt) makes a volt run of 4 at x 1..4.</summary>
        private static int[][] Run4()
        {
            var g = Base();
            g[3][2] = 1; g[3][4] = 1;
            return g;
        }

        /// <summary>Same swap, volt run of 5 at x 1..5.</summary>
        private static int[][] Run5()
        {
            var g = Run4();
            g[3][5] = 1; g[3][6] = 4;
            return g;
        }

        /// <summary>Same swap, volt run of 3 at x 1..3.</summary>
        private static int[][] Run3()
        {
            var g = Base();
            g[3][2] = 1;
            return g;
        }

        /// <summary>Swapping (4,3) with (5,3) makes a lucky run at x 2..4 of row 3 (blasting rows 2 and 4 over x 2..4).</summary>
        private static int[][] LuckyRun()
        {
            var g = Base();
            g[3][2] = 7; g[3][5] = 7;
            return g;
        }

        private static int[][] Tiers(params (Cell c, int tier)[] specials)
        {
            var t = Match3Rules.NormalTiers();
            foreach (var s in specials) t[s.c.Y][s.c.X] = s.tier;
            return t;
        }

        private static Match3Battle Fight(int[][] board, int[][] tiers = null, SlotFiveTuning t = null) =>
            new Match3Battle(42, t ?? Brief(), new BattleSetup { Board = board, Tiers = tiers });

        private static List<Cell> CellsOf(int[][] g, int icon)
        {
            var list = new List<Cell>();
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) if (g[y][x] == icon) list.Add(C(x, y));
            return list;
        }

        [Test]
        public void TestBoards_HaveNoRunBeforeTheSwap()
        {
            foreach (var g in new[] { Base(), Run3(), Run4(), Run5(), LuckyRun() }) Assert.IsFalse(Match3Rules.HasRun(g));
        }

        [Test]
        public void RunOf4_MakesAPowerGem_OnTheSwappedCell()
        {
            var t = Brief();
            var b = Fight(Run4());
            var m = b.MakeMove(C(3, 3), C(3, 2));
            Assert.IsTrue(m.Accepted);
            var step = m.Steps[0];
            var run = step.Chains.Single();
            Assert.AreEqual(4, run.Length);
            Assert.AreEqual(TurnTiming.JsRound(t.sfBVolt * t.sfLen4Mult * 1.0), run.Value);   // full value, kept cell included
            Assert.AreEqual(1, step.Created.Count);
            Assert.AreEqual(C(3, 3), step.Created[0].Cell);
            Assert.AreEqual(1, step.Created[0].Icon);
            Assert.AreEqual(Power, step.Created[0].Tier);
            CollectionAssert.DoesNotContain(step.Cleared, C(3, 3));
            Assert.AreEqual(3, step.Cleared.Count);
            Assert.AreEqual(Power, step.TiersAfter[3][3]);
            Assert.AreEqual(1, step.BoardAfter[3][3]);
        }

        [Test]
        public void RunOf5_MakesANovaGem_OnTheSwappedCell()
        {
            var b = Fight(Run5());
            var step = b.MakeMove(C(3, 3), C(3, 2)).Steps[0];
            Assert.AreEqual(5, step.Chains.Single().Length);
            Assert.AreEqual(C(3, 3), step.Created.Single().Cell);
            Assert.AreEqual(Nova, step.Created.Single().Tier);
            Assert.AreEqual(Nova, step.TiersAfter[3][3]);
            Assert.AreEqual(0, step.Novas.Count);                        // a new Nova does not go off
        }

        [Test]
        public void SwappedCell_IsUsed_WhicheverSideTheMoveNamesIt()
        {
            // The same swap given the other way round: the volt arrives at (3,3), which is now cell B.
            var step = Fight(Run4()).MakeMove(C(3, 2), C(3, 3)).Steps[0];
            Assert.AreEqual(C(3, 3), step.Created.Single().Cell);
        }

        [Test]
        public void CascadeRuns_PutTheSpecialOnTheMiddleCell()
        {
            var cfg = new EffectConfig(Brief());
            // A board that already holds the run (as after a refill): no swapped cell, so the middle one.
            var g4 = Base(); g4[3][2] = 1; g4[3][3] = 1; g4[3][4] = 1;   // volt x 1..4
            var s4 = Match3Rules.ClearWave(g4, Match3Rules.NormalTiers(), cfg, 1.5, 1, false, 2);
            Assert.AreEqual(C(2, 3), s4.Created.Single().Cell);           // cells[(4 - 1) / 2]
            Assert.AreEqual(Power, s4.Created.Single().Tier);

            var g5 = Base(); g5[3][2] = 1; g5[3][3] = 1; g5[3][4] = 1; g5[3][5] = 1; g5[3][6] = 4;
            var s5 = Match3Rules.ClearWave(g5, Match3Rules.NormalTiers(), cfg, 1.5, 1, false, 2);
            Assert.AreEqual(C(3, 3), s5.Created.Single().Cell);           // cells[(5 - 1) / 2]
            Assert.AreEqual(Nova, s5.Created.Single().Tier);

            var board = new Match3Board(5, new GridConfig(Brief()), g4);
            var steps = board.Resolve(cfg, 0.5, false, 2);
            Assert.AreEqual(C(2, 3), steps[0].Created.Single().Cell);
        }

        [Test]
        public void PowerGem_MultipliesItsChain_ThenIsCleared()
        {
            var t = Brief();
            var b = Fight(Run3(), Tiers((C(1, 3), Power)));
            var m = b.MakeMove(C(3, 3), C(3, 2));
            var step = m.Steps[0];
            var run = step.Chains.Single(c => !c.Blast);
            Assert.IsTrue(run.Power);
            Assert.AreEqual(TurnTiming.JsRound(t.sfBVolt * 1 * 1.0 * t.sfPowerMult), run.Value);
            CollectionAssert.AreEqual(new[] { C(1, 3) }, step.PowersUsed);
            CollectionAssert.Contains(step.Cleared, C(1, 3));
            Assert.AreEqual(0, step.Created.Count);
            Assert.IsTrue(step.TiersAfter.All(r => r.All(v => v == Match3Const.TierNormal)));

            // sfPowerMult 3; the foe's score sees the multiplied run and the 3x3 blast.
            var t3 = Brief(); t3.sfPowerMult = 3;
            var b3 = Fight(Run3(), Tiers((C(1, 3), Power)), t3);
            double score = b3.Score(C(3, 3), C(3, 2), b3.GetState().Player);
            var s3 = b3.MakeMove(C(3, 3), C(3, 2)).Steps[0];
            Assert.AreEqual(TurnTiming.JsRound(t.sfBVolt * 3.0), s3.Chains[0].Value);
            Assert.AreEqual(s3.Chains.Where(c => c.Kind == Kind.Damage).Sum(c => c.Value)
                + s3.Chains.Where(c => c.Kind == Kind.Heal).Sum(c => c.Value) * 0.3
                + s3.Chains.Where(c => c.Kind == Kind.Shield).Sum(c => c.Value) * 0.7, score, 1e-9);
        }

        [Test]
        public void NovaGem_ClearsEveryGemOfItsIcon()
        {
            var t = Brief();
            var board = Run3();
            var b = Fight(board, Tiers((C(1, 3), Nova)));
            var swapped = Match3Rules.Copy(board);
            Match3Rules.Swap(swapped, C(3, 3), C(3, 2));
            var m = b.MakeMove(C(3, 3), C(3, 2));
            var step = m.Steps[0];
            var run = new[] { C(1, 3), C(2, 3), C(3, 3) };
            var expected = CellsOf(swapped, 1).Except(run).ToList();
            Assert.Greater(expected.Count, 3);
            Assert.AreEqual(1, step.Novas.Count);
            Assert.AreEqual(C(1, 3), step.Novas[0].Source);
            CollectionAssert.AreEqual(expected, step.Novas[0].Cells);
            CollectionAssert.AreEqual(expected, step.NovaBlasted);
            var novaChain = step.Chains.Single(c => c.Nova);
            Assert.IsTrue(novaChain.Blast);
            Assert.AreEqual(1, novaChain.Icon);
            Assert.AreEqual(TurnTiming.JsRound(t.sfBVolt * expected.Count / 3.0), novaChain.Value);
            Assert.AreEqual(t.sfBVolt + novaChain.Value, step.Chains.Where(c => c.Kind == Kind.Damage).Sum(c => c.Value));
            Assert.IsFalse(CellsOf(swapped, 1).Any(c => !step.Cleared.Contains(c)));
            // The foe's score counts the Nova too (damage only here).
            var fresh = Fight(board, Tiers((C(1, 3), Nova)));
            Assert.AreEqual(t.sfBVolt + novaChain.Value, fresh.Score(C(3, 3), C(3, 2), fresh.GetState().Player), 1e-9);
        }

        [Test]
        public void LuckyBlast_SetsOffANova_WhichChainReacts_AndPowerMultipliesItsGroup()
        {
            var t = Brief();
            var board = LuckyRun();
            var swapped = Match3Rules.Copy(board);
            Match3Rules.Swap(swapped, C(4, 3), C(5, 3));
            // (2,2) shield is in the blast; (0,3) shield is a Power gem; (6,0) shield is a second Nova.
            Assert.AreEqual(6, swapped[2][2]);
            Assert.AreEqual(6, swapped[3][0]);
            Assert.AreEqual(6, swapped[0][6]);
            var tiers = Tiers((C(2, 2), Nova), (C(0, 3), Power), (C(6, 0), Nova));
            var step = Fight(board, tiers).MakeMove(C(4, 3), C(5, 3)).Steps[0];

            CollectionAssert.Contains(step.Blasted, C(2, 2));
            Assert.AreEqual(2, step.Novas.Count);                       // the second Nova fired once, with nothing left
            Assert.AreEqual(C(2, 2), step.Novas[0].Source);
            Assert.AreEqual(C(6, 0), step.Novas[1].Source);
            Assert.AreEqual(0, step.Novas[1].Cells.Count);
            var shields = CellsOf(swapped, 6);
            Assert.IsTrue(shields.All(step.Cleared.Contains));
            // brief_match3 9.3: every blasted shield (lucky blast + Nova) is one group; it holds the Power gem.
            var group = step.Chains.Single(c => c.Blast && c.Icon == 6);
            Assert.IsTrue(group.Nova);
            Assert.IsTrue(group.Power);
            CollectionAssert.Contains(group.Cells, C(0, 3));
            CollectionAssert.Contains(group.Cells, C(2, 2));
            Assert.AreEqual(shields.Count, group.Length);
            Assert.AreEqual(TurnTiming.JsRound(t.sfBShield * group.Length / 3.0 * t.sfPowerMult), group.Value);
        }

        [Test]
        public void LuckyNova_ClearsEveryLucky_WhichDoNotSpread()
        {
            var board = LuckyRun();
            var swapped = Match3Rules.Copy(board);
            Match3Rules.Swap(swapped, C(4, 3), C(5, 3));
            var plain = Fight(board).MakeMove(C(4, 3), C(5, 3)).Steps[0];
            var step = Fight(board, Tiers((C(2, 3), Nova))).MakeMove(C(4, 3), C(5, 3)).Steps[0];
            CollectionAssert.AreEqual(plain.Blasted, step.Blasted);       // only the lucky run blasts
            var luckies = CellsOf(swapped, 7);
            Assert.IsTrue(luckies.All(step.Cleared.Contains));
            var novaChain = step.Chains.Single(c => c.Nova);
            Assert.AreEqual(7, novaChain.Icon);
            Assert.AreEqual(0, novaChain.Value);
            Assert.AreEqual(plain.Cleared.Count + novaChain.Cells.Length, step.Cleared.Count);
        }

        [Test]
        public void Specials_FallWithTheirTier_RefillsAreNormal()
        {
            // (2,1) is a Power lucky above the cleared (2,3): it falls one row.
            var step = Fight(Run4(), Tiers((C(2, 1), Power))).MakeMove(C(3, 3), C(3, 2)).Steps[0];
            var fall = step.Falls.Single(f => f.From.Equals(C(2, 1)));
            Assert.AreEqual(C(2, 2), fall.To);
            Assert.AreEqual(Power, fall.Tier);
            Assert.AreEqual(Power, step.TiersAfter[2][2]);
            foreach (var sp in step.Spawns) Assert.AreEqual(Match3Const.TierNormal, step.TiersAfter[sp.To.Y][sp.To.X]);
        }

        [Test]
        public void Shuffle_KeepsEverySpecial()
        {
            var tiers = Tiers((C(0, 0), Power), (C(3, 3), Nova), (C(6, 6), Power));
            var board = new Match3Board(9, new GridConfig(Brief()), Base(), tiers);
            List<(int, int)> Pairs() => Enumerable.Range(0, N * N).Select(i => (board.Grid[i / N][i % N], board.Tiers[i / N][i % N])).OrderBy(p => p).ToList();
            var before = Pairs();
            board.Shuffle();
            CollectionAssert.AreEqual(before, Pairs());
            Assert.IsFalse(Match3Rules.HasRun(board.Grid));
        }

        [Test]
        public void BotMatches_WithSpecials_AreDeterministic()
        {
            int created = 0, novas = 0;
            for (uint seed = 1; seed <= 25; seed++)
            {
                var a = new Match3Battle(seed, Brief());
                var c = new Match3Battle(seed, Brief());
                int moves = 0;
                while (a.GetState().Status == BattleStatus.Playing && moves < 600)
                {
                    var pick = a.ChooseMove();
                    Assert.IsTrue(pick.HasValue);
                    Assert.AreEqual(pick, c.ChooseMove());
                    var ma = a.MakeMove(pick.Value.A, pick.Value.B);
                    var mc = c.MakeMove(pick.Value.A, pick.Value.B);
                    Assert.IsTrue(ma.Accepted);
                    Assert.AreEqual(ma.Effects.Damage, mc.Effects.Damage);
                    Assert.AreEqual(ma.Effects.Heal, mc.Effects.Heal);
                    Assert.AreEqual(ma.Effects.Shield, mc.Effects.Shield);
                    created += ma.Steps.Sum(s => s.Created.Count);
                    novas += ma.Steps.Sum(s => s.Novas.Count);
                    var tiers = a.GetTiers();
                    Assert.IsTrue(tiers.All(r => r.All(v => v >= 1 && v <= 3)), $"seed {seed} move {moves}: bad tier");
                    Assert.IsFalse(Match3Rules.HasRun(a.GetGrid()));
                    for (int y = 0; y < N; y++) CollectionAssert.AreEqual(tiers[y], c.GetTiers()[y]);
                    moves++;
                }
                Assert.AreNotEqual(BattleStatus.Playing, a.GetState().Status, $"seed {seed} unfinished after {moves} moves");
                for (int y = 0; y < N; y++) CollectionAssert.AreEqual(a.GetGrid()[y], c.GetGrid()[y]);
            }
            TestContext.Progress.WriteLine($"[Match3] 25 bot matches: {created} specials made, {novas} novas went off");
            Assert.Greater(created, 0);
        }
    }
}
