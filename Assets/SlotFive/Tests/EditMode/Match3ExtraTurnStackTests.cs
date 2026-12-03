using System;
using System.Linq;
using NUnit.Framework;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Stacking extra turns (sfExtraTurnStack 1, Docs/SlotFive/brief_match3.md 16): a qualifying move adds 1
    /// banked move, a big one adds sfExtraTurnBigGain, the bank is capped at sfExtraTurnMax, every move spends one
    /// ("Còn 1 lượt", then a combo during it gives "Còn 2 lượt").</summary>
    public class Match3ExtraTurnStackTests
    {
        private static SlotFiveTuning Stacked(int cap = 3, int bigGain = 2, int bigCascades = 5)
        {
            var t = Brief();
            t.sfExtraTurnMatchLen = 4;
            t.sfExtraTurnCascades = 3;
            t.sfExtraTurnStack = 1;
            t.sfExtraTurnMax = cap;
            t.sfExtraTurnBigGain = bigGain;
            t.sfExtraTurnBigCascades = bigCascades;
            t.sfPlayerMaxHp = t.sfFoeMaxHp = 99999;   // no match ends inside these tests
            return t;
        }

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

        [Test]
        public void MatchOfFour_BanksOneMove()
        {
            var t = Stacked();
            var f = FindMove(t, m => m.ByMatch && !m.ByBig);
            var b = new Match3Battle(f.Seed, t);
            var m = b.MakeMove(f.A, f.B);
            Assert.AreEqual(1, m.ExtraGain);
            Assert.IsTrue(m.ExtraTurn);
            Assert.AreEqual(1, m.ExtraTurnsLeft);
            var s = b.GetState();
            Assert.AreEqual(Side.Player, s.Turn);
            Assert.AreEqual(1, s.ExtraTurnsLeft);
        }

        [Test]
        public void PlainThreeMatch_PassesTheTurn()
        {
            var t = Stacked();
            var f = FindMove(t, m => m.Steps.Count == 1 && MaxMatch(m) == 3 && m.Steps[0].Combo == null);
            var b = new Match3Battle(f.Seed, t);
            var m = b.MakeMove(f.A, f.B);
            Assert.AreEqual(0, m.ExtraGain);
            Assert.IsFalse(m.ExtraTurn);
            Assert.AreEqual(0, m.ExtraTurnsLeft);
            Assert.AreEqual(Side.Foe, b.GetState().Turn);
            Assert.AreEqual(0, b.GetState().ExtraTurnsLeft);
        }

        [Test]
        public void BigMove_BanksBigGain_CappedAtMax()
        {
            var t = Stacked(cap: 3, bigGain: 2);
            var f = FindMove(t, m => m.ByBig);
            var m3 = new Match3Battle(f.Seed, t).MakeMove(f.A, f.B);
            Assert.AreEqual(2, m3.ExtraGain);
            Assert.AreEqual(2, m3.ExtraTurnsLeft);

            var capped = Stacked(cap: 1, bigGain: 2);
            var m1 = new Match3Battle(f.Seed, capped).MakeMove(f.A, f.B);
            Assert.IsTrue(m1.ByBig);
            Assert.AreEqual(1, m1.ExtraTurnsLeft, "bank is capped at sfExtraTurnMax");
        }

        [Test]
        public void Bank_SpendsOnePerMove_AndAddsGains_InBotMatches()
        {
            // Over many bot moves: left after a move == min(cap, left before - 1 (spent) + gain); 0 passes the turn.
            foreach (int cap in new[] { 1, 2, 3 })
            {
                var t = Stacked(cap: cap);
                int checkedMoves = 0, stackedUp = 0;
                for (uint seed = 1; seed <= 25; seed++)
                {
                    var b = new Match3Battle(seed, t);
                    for (int i = 0; i < 60 && b.GetState().Status == BattleStatus.Playing; i++)
                    {
                        var before = b.GetState();
                        var pick = b.ChooseMove();
                        if (!pick.HasValue) break;
                        var m = b.MakeMove(pick.Value.A, pick.Value.B);
                        Assert.IsTrue(m.Accepted);
                        int spentFrom = Math.Max(0, before.ExtraTurnsLeft - 1);
                        int expect = Math.Min(cap, spentFrom + m.ExtraGain);
                        Assert.AreEqual(expect, m.ExtraTurnsLeft, $"cap {cap} seed {seed} move {i}");
                        Assert.LessOrEqual(m.ExtraTurnsLeft, cap);
                        var after = b.GetState();
                        Assert.AreEqual(m.ExtraTurnsLeft, after.ExtraTurnsLeft);
                        Assert.AreEqual(m.ExtraTurnsLeft > 0, m.ExtraTurn);
                        Assert.AreEqual(m.ExtraTurnsLeft > 0 ? m.Side : Battle.Other(m.Side), after.Turn);
                        Assert.AreEqual(before.ExtraTurnsLeft > 0, m.WasExtraTurn);
                        if (before.ExtraTurnsLeft > 0 && m.ExtraTurnsLeft >= before.ExtraTurnsLeft) stackedUp++;
                        checkedMoves++;
                    }
                }
                Assert.Greater(checkedMoves, 500, $"cap {cap}");
                if (cap >= 2) Assert.Greater(stackedUp, 0, $"cap {cap}: a move during an extra turn should stack the bank up");
            }
        }

        [Test]
        public void TurnMax_CapsMovesPerTurn()
        {
            // sfExtraTurnTurnMax 4 (art lead 2026-12-03): no turn has more than 4 moves; "Còn N" never promises more.
            var t = Stacked(cap: 2);
            t.sfExtraTurnTurnMax = 4;
            int longest = 0, fullTurns = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                var b = new Match3Battle(seed, t);
                int inTurn = 0;
                for (int i = 0; i < 80 && b.GetState().Status == BattleStatus.Playing; i++)
                {
                    var pick = b.ChooseMove();
                    if (!pick.HasValue) break;
                    var m = b.MakeMove(pick.Value.A, pick.Value.B);
                    inTurn++;
                    Assert.LessOrEqual(inTurn, 4, $"seed {seed} move {i}");
                    Assert.LessOrEqual(m.ExtraTurnsLeft, 4 - inTurn, $"seed {seed} move {i}");
                    if (!m.ExtraTurn) { longest = Math.Max(longest, inTurn); if (inTurn == 4) fullTurns++; inTurn = 0; }
                }
            }
            Assert.AreEqual(4, longest, "some turn should reach the limit");
            Assert.Greater(fullTurns, 0);
        }

        [Test]
        public void StackOff_KeepsTheOldRule()
        {
            var t = Stacked();
            t.sfExtraTurnStack = 0;
            t.sfExtraTurnMax = 1;
            var f = FindMove(t, m => m.ByMatch);
            var b = new Match3Battle(f.Seed, t);
            var m = b.MakeMove(f.A, f.B);
            Assert.IsTrue(m.ExtraTurn);
            Assert.AreEqual(1, m.ExtraTurnsInRow);
            Assert.AreEqual(0, m.ExtraGain);
            Assert.AreEqual(0, m.ExtraTurnsLeft);
            Assert.AreEqual(0, b.GetState().ExtraTurnsLeft);
        }
    }
}
