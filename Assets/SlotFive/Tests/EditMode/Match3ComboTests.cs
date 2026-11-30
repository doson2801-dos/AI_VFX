using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Nova from groups of 5+ (L / T / ├), Power 3 x 3 blast, swap combos (Docs/SlotFive/brief_match3.md 8, 9).</summary>
    public class Match3ComboTests
    {
        private const int N = Match3Const.Size;
        private const int Power = Match3Const.TierPower, Nova = Match3Const.TierNova;
        private static readonly int[] Palette = { 5, 6, 1, 4, 7 };

        /// <summary>No run: grid[y][x] = Palette[(x + 2y) % 5]. Row 3 = 6 1 4 7 5 6 1, (3,2) is a volt.</summary>
        private static int[][] Base()
        {
            var g = Match3Rules.NewGrid();
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) g[y][x] = Palette[(x + 2 * y) % 5];
            return g;
        }

        private static int[][] With(params (int x, int y, int icon)[] cells)
        {
            var g = Base();
            foreach (var c in cells) g[c.y][c.x] = c.icon;
            return g;
        }

        /// <summary>Swap (3,3) with (3,2): volt row x 3..5 + volt column y 3..5, sharing the corner (3,3).</summary>
        private static int[][] LShape() => With((4, 3, 1), (5, 3, 1), (6, 3, 4), (3, 4, 1), (3, 5, 1));

        /// <summary>Swap (3,3) with (3,2): volt row x 2..4 + volt column y 3..5 (T, shared (3,3)).</summary>
        private static int[][] TShape() => With((1, 3, 6), (2, 3, 1), (4, 3, 1), (3, 4, 1), (3, 5, 1));

        /// <summary>Swap (3,3) with (3,2): volt row x 1..5 (5 long) + volt column y 3..5.</summary>
        private static int[][] LNova() => With((2, 3, 1), (4, 3, 1), (5, 3, 1), (6, 3, 4), (3, 4, 1), (3, 5, 1));

        /// <summary>Swap (3,3) with (3,2): volt row x 1..3.</summary>
        private static int[][] Run3() => With((2, 3, 1));

        private static int[][] Tiers(params (int x, int y, int tier)[] specials)
        {
            var t = Match3Rules.NormalTiers();
            foreach (var s in specials) t[s.y][s.x] = s.tier;
            return t;
        }

        private static Cell C(int x, int y) => new Cell(x, y);

        private static Match3Battle Fight(int[][] board, int[][] tiers = null) =>
            new Match3Battle(42, Brief(), new BattleSetup { Board = board, Tiers = tiers });

        private static List<Cell> CellsOf(int[][] g, int icon)
        {
            var list = new List<Cell>();
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) if (g[y][x] == icon) list.Add(C(x, y));
            return list;
        }

        private static List<Cell> Area(int cx, int cy, int r)
        {
            var list = new List<Cell>();
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if (x >= 0 && x < N && y >= 0 && y < N) list.Add(C(x, y));
            return list;
        }

        /// <summary>Foe score of the first wave from its chains (brief_match3 6), the player at full hp.</summary>
        private static double ScoreOf(Match3Step step) =>
            step.Chains.Where(c => c.Kind == Kind.Damage).Sum(c => c.Value)
            + step.Chains.Where(c => c.Kind == Kind.Heal).Sum(c => c.Value) * 0.3
            + step.Chains.Where(c => c.Kind == Kind.Shield).Sum(c => c.Value) * 0.7;

        [Test]
        public void TestBoards_HaveNoRunBeforeTheSwap()
        {
            foreach (var g in new[] { Base(), LShape(), TShape(), LNova(), Run3(), TeeShape() }) Assert.IsFalse(Match3Rules.HasRun(g));
        }

        // ------------------------------------------------------------ groups of 5+ -> Nova, straight 4 -> Power

        /// <summary>Swap (3,3) with (2,3): volt column y 1..5 with a volt row x 3..5 branching from its middle (├, 7 gems).</summary>
        private static int[][] TeeShape() => With((3, 1, 1), (3, 4, 1), (3, 5, 1), (4, 3, 1), (5, 3, 1), (6, 3, 4), (2, 3, 1));

        [Test]
        public void LShape_MakesANova_OnTheSwappedCorner_BothRunsCount()
        {
            var t = Brief();
            var step = Fight(LShape()).MakeMove(C(3, 3), C(3, 2)).Steps[0];
            Assert.AreEqual(2, step.Chains.Count(c => !c.Blast));
            Assert.IsTrue(step.Chains.Where(c => !c.Blast).All(c => c.Value == t.sfBVolt));
            var made = step.Created.Single();                          // one Nova for the whole group of 5
            Assert.AreEqual(C(3, 3), made.Cell);
            Assert.AreEqual(Nova, made.Tier);
            Assert.AreEqual(1, made.Icon);
            Assert.AreEqual(4, step.Cleared.Count);
            Assert.AreEqual(Nova, step.TiersAfter[5][3]);              // (3,4), (3,5) were cleared below it: it fell 2 rows
            Assert.IsTrue(step.Falls.Any(f => f.From.Equals(C(3, 3)) && f.To.Equals(C(3, 5)) && f.Tier == Nova));
        }

        [Test]
        public void TShape_MakesANova_AtTheSharedCell()
        {
            var step = Fight(TShape()).MakeMove(C(3, 2), C(3, 3)).Steps[0];   // named the other way round: B is (3,3)
            Assert.AreEqual(C(3, 3), step.Created.Single().Cell);
            Assert.AreEqual(Nova, step.Created.Single().Tier);
        }

        [Test]
        public void TeeShape_FiveAndThree_MakesOneNova()
        {
            Assert.IsFalse(Match3Rules.HasRun(TeeShape()));
            var step = Fight(TeeShape()).MakeMove(C(3, 3), C(2, 3)).Steps[0];
            var runs = step.Chains.Where(c => !c.Blast).ToList();
            Assert.AreEqual(2, runs.Count);
            Assert.AreEqual(7, runs.SelectMany(r => r.Cells).Distinct().Count());
            Assert.AreEqual(C(3, 3), step.Created.Single().Cell);
            Assert.AreEqual(Nova, step.Created.Single().Tier);
        }

        [Test]
        public void CascadeShape_PutsTheNovaOnTheSharedCell()
        {
            var cfg = new EffectConfig(Brief());
            // Already on the board (as after a refill): row x 3..5 and column y 2..5 share (3,3); no swapped cell.
            var g = With((3, 3, 1), (4, 3, 1), (5, 3, 1), (6, 3, 4), (3, 4, 1), (3, 5, 1));
            var step = Match3Rules.ClearWave(g, Match3Rules.NormalTiers(), cfg, 1.5, 1, false, 2);
            Assert.AreEqual(C(3, 3), step.Created.Single().Cell);   // one Nova for the group, not also a Power for the 4-run
            Assert.AreEqual(Nova, step.Created.Single().Tier);
        }

        [Test]
        public void ShapeWithARunOf5_MakesOneNova()
        {
            var step = Fight(LNova()).MakeMove(C(3, 3), C(3, 2)).Steps[0];
            Assert.AreEqual(Nova, step.Created.Single().Tier);
            Assert.AreEqual(C(3, 3), step.Created.Single().Cell);
        }

        [Test]
        public void GroupOf4_IsAStraightRun_AndMakesAPower_NeverANova()
        {
            // Row x 1..4 after swapping (3,3) with (3,2): 4 volts in a line (no shape can hold only 4 gems).
            var step = Fight(With((2, 3, 1), (4, 3, 1))).MakeMove(C(3, 3), C(3, 2)).Steps[0];
            Assert.AreEqual(4, step.Chains.Single(c => !c.Blast).Length);
            Assert.AreEqual(Power, step.Created.Single().Tier);
            Assert.AreEqual(C(3, 3), step.Created.Single().Cell);
        }

        // ------------------------------------------------------------ Power 3 x 3 blast

        [Test]
        public void Power_Blasts3x3_BlastedGemsGroupedPerIcon()
        {
            var t = Brief();
            var board = Run3();
            var swapped = Match3Rules.Copy(board);
            Match3Rules.Swap(swapped, C(3, 3), C(3, 2));
            var step = Fight(board, Tiers((1, 3, Power))).MakeMove(C(3, 3), C(3, 2)).Steps[0];
            var blast = step.PowerBlasts.Single();
            Assert.AreEqual(C(1, 3), blast.Source);
            var run = new[] { C(1, 3), C(2, 3), C(3, 3) };
            var expected = Area(1, 3, 1).Except(run).ToList();
            CollectionAssert.AreEquivalent(expected, blast.Cells);
            Assert.AreEqual(run.Length + expected.Count, step.Cleared.Count);
            // The run holds the Power: x sfPowerMult. The blasted groups hold none: plain blast values.
            Assert.AreEqual(t.sfBVolt * t.sfPowerMult, step.Chains.Single(c => !c.Blast).Value);
            foreach (var group in expected.GroupBy(c => swapped[c.Y][c.X]))
            {
                var chain = step.Chains.Single(c => c.Blast && c.Icon == group.Key);
                Assert.AreEqual(group.Count(), chain.Length);
                Assert.IsFalse(chain.Power);
                int baseValue = SlotFiveConst.IconKinds[group.Key] == Kind.None ? 0 : t.BaseOf(group.Key);
                Assert.AreEqual(TurnTiming.JsRound(baseValue * group.Count() / 3.0), chain.Value);
            }
        }

        [Test]
        public void Blast_ChainReacts_PowerHitsPowerAndNova_OnceEach()
        {
            var t = Brief();
            var board = Run3();
            var swapped = Match3Rules.Copy(board);
            Match3Rules.Swap(swapped, C(3, 3), C(3, 2));
            // Power (1,3) in the run; its 3x3 holds a Power at (0,4) and a Nova at (2,2) (shield).
            Assert.AreEqual(6, swapped[2][2]);
            var step = Fight(board, Tiers((1, 3, Power), (0, 4, Power), (2, 2, Nova))).MakeMove(C(3, 3), C(3, 2)).Steps[0];
            CollectionAssert.AreEqual(new[] { C(1, 3), C(0, 4) }, step.PowerBlasts.Select(b => b.Source));
            Assert.AreEqual(C(2, 2), step.Novas.Single().Source);
            Assert.IsTrue(Area(0, 4, 1).All(step.Cleared.Contains));
            Assert.IsTrue(CellsOf(swapped, 6).All(step.Cleared.Contains));
            Assert.AreEqual(step.Cleared.Count, step.Cleared.Distinct().Count());
            // The blasted Power (0,4) multiplies its own icon's group.
            var group = step.Chains.Single(c => c.Blast && c.Icon == swapped[4][0]);
            Assert.IsTrue(group.Power);
            Assert.AreEqual(TurnTiming.JsRound(t.BaseOf(group.Icon) * group.Length / 3.0 * t.sfPowerMult), group.Value);
        }

        // ------------------------------------------------------------ combos

        /// <summary>Base board, specials at (3,3) and (4,3); the swap (3,3) -> (4,3) targets (4,3).</summary>
        private static (Match3Move Move, int[][] Swapped, double Score) Combo(int tierA, int tierB, params (int x, int y, int tier)[] more)
        {
            var specials = new List<(int, int, int)> { (3, 3, tierA), (4, 3, tierB) };
            specials.AddRange(more);
            var b = Fight(Base(), Tiers(specials.ToArray()));
            double score = b.Score(C(3, 3), C(4, 3), b.GetState().Player);
            var swapped = Base();
            Match3Rules.Swap(swapped, C(3, 3), C(4, 3));
            var m = b.MakeMove(C(3, 3), C(4, 3));
            Assert.IsTrue(m.Accepted, "combo swaps are valid without a run");
            Assert.IsNotNull(m.Steps[0].Combo);
            Assert.AreEqual(score, ScoreOf(m.Steps[0]), 1e-9, "foe score includes the combo");
            return (m, swapped, score);
        }

        [Test]
        public void PowerPlusPower_5x5()
        {
            var step = Combo(Power, Power).Move.Steps[0];
            Assert.AreEqual(ComboKind.Power5, step.Combo.Kind);
            CollectionAssert.AreEquivalent(Area(4, 3, 2), step.Cleared);
            Assert.AreEqual(0, step.PowerBlasts.Count);   // the swapped Powers are used by the combo, no extra 3x3
        }

        [Test]
        public void NovaPlusNormal_ClearsEveryGemOfTheNormalIcon_AndIsAlwaysValid()
        {
            var b = Fight(Base(), Tiers((3, 3, Nova)));
            Assert.IsTrue(Match3Rules.FindMoves(b.GetGrid(), b.GetTiers()).Contains((C(3, 3), C(4, 3))));
            Assert.IsTrue(Match3Rules.FindMoves(b.GetGrid(), b.GetTiers()).Contains((C(3, 2), C(3, 3))));   // any neighbour
            var (m, swapped, _) = Combo(Nova, Match3Const.TierNormal);
            var step = m.Steps[0];
            Assert.AreEqual(ComboKind.NovaColor, step.Combo.Kind);
            Assert.AreEqual(5, step.Combo.Icon);                       // (4,3) heal went to (3,3)
            var expected = CellsOf(swapped, 5).Append(C(4, 3)).ToList();
            CollectionAssert.AreEquivalent(expected, step.Cleared);
            Assert.AreEqual(0, step.Novas.Count);
        }

        [Test]
        public void NovaPlusPower_TurnsTheIconIntoPowers_EachBlasts3x3()
        {
            var t = Brief();
            var (m, swapped, _) = Combo(Nova, Power);
            var step = m.Steps[0];
            Assert.AreEqual(ComboKind.NovaPower, step.Combo.Kind);
            var heals = CellsOf(swapped, 5);                           // the Power was a heal (4,3), now at (3,3)
            var converted = step.Combo.Converted;
            CollectionAssert.AreEquivalent(heals.Where(c => !c.Equals(C(3, 3))), converted);
            Assert.AreEqual(Power, step.Combo.ConvertTier);
            CollectionAssert.AreEquivalent(converted, step.PowerBlasts.Select(b => b.Source));   // each fires once
            foreach (var c in converted) Assert.IsTrue(Area(c.X, c.Y, 1).All(step.Cleared.Contains), $"3x3 of {c}");
            var group = step.Chains.Single(c => c.Icon == 5);
            Assert.IsTrue(group.Power);
            Assert.AreEqual(TurnTiming.JsRound(t.sfBHeal * group.Length / 3.0 * t.sfPowerMult), group.Value);
        }

        [Test]
        public void NovaPlusNova_ClearsTheWholeBoard()
        {
            var step = Combo(Nova, Nova).Move.Steps[0];
            Assert.AreEqual(ComboKind.NovaNova, step.Combo.Kind);
            Assert.AreEqual(N * N, step.Cleared.Count);
        }

        [Test]
        public void ComboBlast_SetsOffSpecialsItHits()
        {
            // 5x5 around (4,3) holds a Power at (2,1) and a Nova at (6,5) (shield).
            var (m, swapped, _) = Combo(Power, Power, (2, 1, Power), (6, 5, Nova));
            var step = m.Steps[0];
            Assert.AreEqual(C(2, 1), step.PowerBlasts.Single().Source);
            Assert.IsTrue(Area(2, 1, 1).All(step.Cleared.Contains));
            Assert.AreEqual(C(6, 5), step.Novas.Single().Source);
            Assert.AreEqual(6, swapped[5][6]);
            Assert.IsTrue(CellsOf(swapped, 6).All(step.Cleared.Contains));
        }

        [Test]
        public void NotACombo_PowerWithANormalGem_StillNeedsARun()
        {
            var g = Base();
            var tiers = Tiers((3, 3, Power));
            Assert.IsFalse(Match3Rules.IsCombo(tiers, C(3, 3), C(4, 3)));
            Assert.IsFalse(Match3Rules.IsValidSwap(g, tiers, C(3, 3), C(4, 3)));
            var b = Fight(g, tiers);
            Assert.IsFalse(b.MakeMove(C(3, 3), C(4, 3)).Accepted);
        }

        [Test]
        public void Combo_IsWave0_ThenCascadesUseTheMultiplier()
        {
            var t = Brief();
            var m = Combo(Power, Power).Move;
            Assert.AreEqual(1.0, m.Steps[0].Multiplier, 1e-9);
            for (int k = 1; k < m.Steps.Count; k++)
            {
                Assert.IsNull(m.Steps[k].Combo);
                Assert.AreEqual(1 + t.sfCascadeStep * k, m.Steps[k].Multiplier, 1e-9);
            }
            Assert.AreEqual(m.Chains.Where(c => c.Kind == Kind.Damage).Sum(c => c.Value), m.Effects.Damage);
            Assert.IsFalse(Match3Rules.HasRun(m.BoardSettled));
        }

        // ------------------------------------------------------------ FX tier (display only)

        [Test]
        public void ChainFxTier_FollowsTheSpecialThatMadeIt()
        {
            Assert.IsTrue(Fight(Run3()).MakeMove(C(3, 3), C(3, 2)).Chains.All(c => c.FxTier == 0));
            var power = Fight(Run3(), Tiers((1, 3, Power))).MakeMove(C(3, 3), C(3, 2)).Steps[0];
            Assert.AreEqual(Match3Rules.FxPower, power.Chains.Single(c => !c.Blast).FxTier);
            Assert.IsTrue(power.Chains.Where(c => c.Blast).All(c => c.FxTier == 0));   // its 3x3 groups hold no Power
            var nova = Fight(Run3(), Tiers((1, 3, Nova))).MakeMove(C(3, 3), C(3, 2)).Steps[0];
            Assert.AreEqual(Match3Rules.FxNova, nova.Chains.Single(c => c.Blast && c.Icon == 1).FxTier);
            Assert.IsTrue(Combo(Power, Power).Move.Steps[0].Chains.All(c => c.FxTier == Match3Rules.FxBigCombo));
            Assert.IsTrue(Combo(Nova, Nova).Move.Steps[0].Chains.All(c => c.FxTier == Match3Rules.FxBigCombo));
            Assert.IsTrue(Combo(Nova, Match3Const.TierNormal).Move.Steps[0].Chains.All(c => c.FxTier == Match3Rules.FxNovaCombo));
            Assert.IsTrue(Combo(Nova, Power).Move.Steps[0].Chains.All(c => c.FxTier == Match3Rules.FxNovaCombo));
        }

        [Test]
        public void CastsCarryTheirChainsFxTier_ValuesUnchanged()
        {
            var plain = new SlotFiveMatch(Brief());
            plain.LoadMatch(42, new BattleSetup { Board = Base(), Tiers = Tiers((3, 3, Power), (4, 3, Power)) });
            Assert.IsTrue(plain.RequestSwap(C(3, 3), C(4, 3)));
            var chains = plain.LastMove.Chains;
            Assert.Greater(plain.LastCasts.Count, 0);
            foreach (var cast in plain.LastCasts)
            {
                Assert.AreEqual(chains[cast.ChainIndex].FxTier, cast.Tier);
                Assert.AreEqual(chains[cast.ChainIndex].Value, cast.Value);
            }
            Assert.IsTrue(plain.LastCasts.Where(c => chains[c.ChainIndex].Cascade == 0).All(c => c.Tier == Match3Rules.FxBigCombo));
        }

        [Test]
        public void BotMatches_WithPowerBlastsAndCombos_FinishAndAreDeterministic()
        {
            int blasts = 0, combos = 0;
            for (uint seed = 1; seed <= 25; seed++)
            {
                var a = new Match3Battle(seed, Brief());
                var c = new Match3Battle(seed, Brief());
                int moves = 0;
                while (a.GetState().Status == BattleStatus.Playing && moves < 600)
                {
                    var pick = a.ChooseMove();
                    Assert.IsTrue(pick.HasValue, $"seed {seed} move {moves}: no move");
                    Assert.AreEqual(pick, c.ChooseMove());
                    var ma = a.MakeMove(pick.Value.A, pick.Value.B);
                    var mc = c.MakeMove(pick.Value.A, pick.Value.B);
                    Assert.IsTrue(ma.Accepted);
                    Assert.AreEqual(ma.Effects.Damage, mc.Effects.Damage);
                    Assert.AreEqual(ma.Effects.Heal, mc.Effects.Heal);
                    Assert.AreEqual(ma.Effects.Shield, mc.Effects.Shield);
                    blasts += ma.Steps.Sum(s => s.PowerBlasts.Count);
                    if (ma.Steps[0].Combo != null) combos++;
                    Assert.Greater(Match3Rules.FindMoves(a.GetGrid(), a.GetTiers()).Count, 0);
                    Assert.IsFalse(Match3Rules.HasRun(a.GetGrid()));
                    moves++;
                }
                Assert.AreNotEqual(BattleStatus.Playing, a.GetState().Status, $"seed {seed} unfinished after {moves} moves");
                for (int y = 0; y < N; y++)
                {
                    CollectionAssert.AreEqual(a.GetGrid()[y], c.GetGrid()[y]);
                    CollectionAssert.AreEqual(a.GetTiers()[y], c.GetTiers()[y]);
                }
            }
            TestContext.Progress.WriteLine($"[Match3] 25 bot matches: {blasts} Power blasts, {combos} combo swaps");
            Assert.Greater(blasts, 0);
        }
    }
}
