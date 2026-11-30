using System;
using System.Linq;
using NUnit.Framework;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Extra turn after a big chain: a match of 4+ or 3+ waves keeps the turn, at most sfExtraTurnMax (1) in a row (Docs/SlotFive/brief_match3.md 11).</summary>
    public class Match3ExtraTurnTests
    {
        private static SlotFiveTuning Tuned(int matchLen = 4, int cascades = 3, int max = 1)
        {
            var t = Brief();
            t.sfExtraTurnMatchLen = matchLen;
            t.sfExtraTurnCascades = cascades;
            t.sfExtraTurnMax = max;
            t.sfPlayerMaxHp = t.sfFoeMaxHp = 99999;   // no match ends inside these tests
            return t;
        }

        /// <summary>First (seed, swap) in scan order whose first-turn move passes the test.</summary>
        private static (uint Seed, Cell A, Cell B) FindMove(SlotFiveTuning t, Func<Match3Move, bool> ok)
        {
            for (uint seed = 1; seed <= 400; seed++)
            {
                var probe = new Match3Battle(seed, t);
                foreach (var m in Match3Rules.FindMoves(probe.GetGrid(), probe.GetTiers()))
                    if (ok(new Match3Battle(seed, t).MakeMove(m.A, m.B))) return (seed, m.A, m.B);
            }
            Assert.Fail("no such move in seeds 1..400");
            return default;
        }

        private static int MaxMatch(Match3Move m) => m.Steps.Max(s => s.MaxMatch);

        private static Match3Move Play(Match3Battle b)
        {
            var pick = b.ChooseMove();
            Assert.IsTrue(pick.HasValue);
            var m = b.MakeMove(pick.Value.A, pick.Value.B);
            Assert.IsTrue(m.Accepted);
            return m;
        }

        private static void AssertKeeps(Match3Battle b, Match3Move m)
        {
            Assert.IsTrue(m.ExtraTurn);
            Assert.IsFalse(m.WasExtraTurn);
            Assert.AreEqual(1, m.ExtraTurnsInRow);
            var s = b.GetState();
            Assert.AreEqual(Side.Player, s.Turn);
            Assert.IsTrue(s.ExtraTurn);
            Assert.AreEqual(1, s.ExtraTurnsInRow);
            var next = Play(b);
            Assert.AreEqual(Side.Player, next.Side);
            Assert.IsTrue(next.WasExtraTurn);
        }

        [Test]
        public void MatchOfFour_WithFewWaves_KeepsTheTurn()
        {
            var t = Tuned();
            var f = FindMove(t, m => MaxMatch(m) >= 4 && m.Steps.Count < 3);
            var b = new Match3Battle(f.Seed, t);
            var m = b.MakeMove(f.A, f.B);
            Assert.IsTrue(m.ByMatch);
            Assert.IsFalse(m.ByCascade);
            AssertKeeps(b, m);
        }

        [Test]
        public void ThreeWaves_WithOnlyThreeMatches_KeepsTheTurn()
        {
            var t = Tuned();
            var f = FindMove(t, m => m.Steps.Count >= 3 && MaxMatch(m) < 4);
            var b = new Match3Battle(f.Seed, t);
            var m = b.MakeMove(f.A, f.B);
            Assert.IsTrue(m.ByCascade);
            Assert.IsFalse(m.ByMatch);
            AssertKeeps(b, m);
        }

        [Test]
        public void PlainThreeMatch_OneOrTwoWaves_PassesTheTurn()
        {
            var t = Tuned();
            foreach (int waves in new[] { 1, 2 })
            {
                var f = FindMove(t, m => m.Steps.Count == waves && MaxMatch(m) == 3 && m.Steps[0].Combo == null);
                var b = new Match3Battle(f.Seed, t);
                var m = b.MakeMove(f.A, f.B);
                Assert.IsFalse(m.ByMatch || m.ByCascade, $"{waves} waves");
                Assert.IsFalse(m.ExtraTurn, $"{waves} waves");
                Assert.AreEqual(0, m.ExtraTurnsInRow);
                Assert.AreEqual(Side.Foe, b.GetState().Turn);
                Assert.IsFalse(b.GetState().ExtraTurn);
            }
        }

        [Test]
        public void MaxMatch_RunLengthOrShapeGroup()
        {
            // A straight run's length, an L / T group's cell count; consistent with the special it makes.
            var t = Tuned();
            int checkedSteps = 0;
            for (uint seed = 1; seed <= 30; seed++)
            {
                var b = new Match3Battle(seed, t);
                for (int i = 0; i < 20 && b.GetState().Status == BattleStatus.Playing; i++)
                    foreach (var st in Play(b).Steps)
                    {
                        if (st.Combo != null) { Assert.AreEqual(0, st.MaxMatch); continue; }
                        Assert.GreaterOrEqual(st.MaxMatch, 3);
                        if (st.MaxMatch == 3) Assert.IsEmpty(st.Created, "a wave of 3-matches makes no special");
                        checkedSteps++;
                    }
            }
            Assert.Greater(checkedSteps, 100);
        }

        [Test]
        public void SecondQualifyingMoveInARow_PassesTheTurn_ThenTheFoeGetsItToo()
        {
            // Match 3 / one wave: every move qualifies, so only the cap (default 1) decides.
            var t = Tuned(3, 1);
            Assert.AreEqual(1, new SlotFiveTuning().sfExtraTurnMax, "art lead 2026-11-30: at most 1 extra turn in a row");
            t.sfExtraTurnMax = new SlotFiveTuning().sfExtraTurnMax;
            var b = new Match3Battle(7, t);
            var m1 = Play(b);
            Assert.IsTrue(m1.ExtraTurn); Assert.AreEqual(1, m1.ExtraTurnsInRow);
            int shield1 = b.GetState().Player.Shield;
            var m2 = Play(b);
            Assert.AreEqual(Side.Player, m2.Side);
            Assert.IsTrue(m2.WasExtraTurn);
            Assert.IsFalse(m2.ExtraTurn, "cap 1: the second qualifying move passes");
            Assert.AreEqual(0, m2.ExtraTurnsInRow);
            // The foe had not attacked before m2, so the shield was kept (the bigger one wins, never stacks).
            Assert.AreEqual(Math.Max(shield1, m2.Effects.Shield), b.GetState().Player.Shield);
            Assert.AreEqual(Side.Foe, b.GetState().Turn);
            Assert.IsFalse(b.GetState().ExtraTurn);

            var f1 = Play(b);
            Assert.AreEqual(Side.Foe, f1.Side);
            Assert.IsTrue(f1.ExtraTurn, "the foe keeps the turn too, its count starts at 1");
            Assert.AreEqual(1, f1.ExtraTurnsInRow);
            Assert.AreEqual(Side.Foe, b.GetState().Turn);
            Assert.IsFalse(Play(b).ExtraTurn);
            Assert.AreEqual(Side.Player, b.GetState().Turn);
        }

        [Test]
        public void CapTwo_ThirdQualifyingMovePasses()
        {
            var b = new Match3Battle(7, Tuned(3, 1, 2));
            Assert.AreEqual(1, Play(b).ExtraTurnsInRow);
            Assert.AreEqual(2, Play(b).ExtraTurnsInRow);
            var m3 = Play(b);
            Assert.AreEqual(Side.Player, m3.Side);
            Assert.IsFalse(m3.ExtraTurn);
            Assert.AreEqual(Side.Foe, b.GetState().Turn);
        }

        [Test]
        public void CapZero_NeverKeepsTheTurn()
        {
            var b = new Match3Battle(7, Tuned(3, 1, 0));
            Assert.IsFalse(Play(b).ExtraTurn);
            Assert.AreEqual(Side.Foe, b.GetState().Turn);
        }

        [Test]
        public void Match_FoeExtraTurn_GoesBackToFoeWait_PlayerExtraTurn_BackToIdle()
        {
            var m = new SlotFiveMatch(Tuned(3, 1));
            m.LoadMatch(7, new BattleSetup());
            var pick = m.Hint().Value;
            Assert.IsTrue(m.RequestSwap(pick.A, pick.B));
            Assert.IsTrue(m.LastMove.ExtraTurn);
            for (int i = 0; i < 2000 && m.Phase != Phase.Idle; i++) m.Tick(16);
            Assert.AreEqual(Phase.Idle, m.Phase, "player's extra turn waits for the player");
            Assert.AreEqual(Side.Player, m.State.Turn);

            var f = new SlotFiveMatch(Tuned(3, 1));
            f.LoadMatch(7, new BattleSetup { Turn = Side.Foe });
            Assert.AreEqual(Phase.FoeWait, f.Phase);
            for (int i = 0; i < 2000 && f.LastMove == null; i++) f.Tick(16);
            Assert.IsTrue(f.LastMove.ExtraTurn);
            for (int i = 0; i < 2000 && f.Phase != Phase.FoeWait; i++) f.Tick(16);
            Assert.AreEqual(Phase.FoeWait, f.Phase, "foe's extra turn goes to FoeWait again");
            Assert.AreEqual(Side.Foe, f.State.Turn);
        }

        [Test]
        public void BotMatches_DefaultTuning_FinishWithinTheCap()
        {
            int moves = 0, extras = 0, byMatch = 0, byCascade = 0, both = 0, capped = 0, matches = 0;
            for (uint seed = 1; seed <= 40; seed++, matches++)
            {
                var b = new Match3Battle(seed, Brief());
                int n = 0;
                while (b.GetState().Status == BattleStatus.Playing && n++ < 600)
                {
                    var m = Play(b);
                    moves++;
                    Assert.LessOrEqual(m.ExtraTurnsInRow, 1);
                    Assert.AreEqual(m.ExtraTurn, m.ExtraTurnsInRow > 0);
                    if (m.ByMatch || m.ByCascade) { if (m.ExtraTurn) extras++; else capped++; }
                    if (m.ExtraTurn && m.ByMatch && m.ByCascade) both++;
                    else if (m.ExtraTurn && m.ByMatch) byMatch++;
                    else if (m.ExtraTurn) byCascade++;
                }
                Assert.AreNotEqual(BattleStatus.Playing, b.GetState().Status, $"seed {seed} did not finish");
            }
            TestContext.WriteLine($"extra turns: {extras} in {moves} moves over {matches} matches ({(double)extras / matches:0.00}/match, " +
                                  $"{100.0 * extras / moves:0.0}% of moves); match only {byMatch}, waves only {byCascade}, both {both}, cap stopped {capped}");
        }
    }
}
