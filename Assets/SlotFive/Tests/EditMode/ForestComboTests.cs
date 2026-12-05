using System.Linq;
using NUnit.Framework;

namespace SlotFive.Tests
{
    /// <summary>Slot Home combos (plan_2026-12-05_todo.md 3, art lead Q3 / Q4 defaults).</summary>
    public class ForestComboTests
    {
        private static ForestWalk Walk(int seed, int steps = 100000, bool combos = true)
        {
            var w = new ForestWalk(seed: seed) { BaseSeed = seed };
            w.Rules.UnlimitedSpins = true;
            w.Rules.Steps = steps;
            if (combos) w.Rules.Combo = new ForestComboRules();
            return w;
        }

        private static ForestRoll Spin(ForestWalk w)
        {
            if (w.Pending != null) w.FightEnded(true);
            return w.Roll();
        }

        [Test]
        public void Patterns_Are20_55_25_AndMonsterRateIsAbout30()
        {
            var w = Walk(11);
            int n = 20000, triple = 0, pair = 0, diff = 0, fights = 0;
            for (int i = 0; i < n; i++)
            {
                var r = Spin(w);
                if (r.Pattern == ForestPattern.Triple) triple++;
                else if (r.Pattern == ForestPattern.Pair) pair++;
                else if (r.Pattern == ForestPattern.AllDiff) diff++;
                if (!r.Calm && r.Event == ForestEvent.Monster) fights++;
            }
            Assert.AreEqual(0.20, triple / (double)n, 0.015);
            Assert.AreEqual(0.55, pair / (double)n, 0.015);
            Assert.AreEqual(0.25, diff / (double)n, 0.015);
            Assert.AreEqual(0.30, fights / (double)n, 0.015, "monster met on ~40% x 75% of the steps");
        }

        [Test]
        public void Symbols_MatchThePattern()
        {
            var w = Walk(5);
            for (int i = 0; i < 3000; i++)
            {
                var r = Spin(w);
                Assert.AreEqual(3, r.Symbols.Length);
                int same = r.Symbols.Count(s => s == r.Event);
                int distinct = r.Symbols.Distinct().Count();
                switch (r.Pattern)
                {
                    case ForestPattern.Triple: Assert.AreEqual(3, same); break;
                    case ForestPattern.Pair:
                        Assert.AreEqual(2, same); Assert.AreEqual(2, distinct);
                        Assert.AreNotEqual(r.Event, r.Odd); Assert.Contains(r.Odd, r.Symbols); break;
                    case ForestPattern.AllDiff: Assert.AreEqual(3, distinct); Assert.IsNull(w.Pending, "3 different: no fight"); break;
                    default: Assert.Fail("combos on: no Single pattern"); break;
                }
            }
        }

        [Test]
        public void LastStep_IsAlwaysThreeMonsters_TheKing()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var w = Walk(seed, steps: 12);
                ForestRoll r = default;
                for (int i = 0; i < 12; i++) r = Spin(w);
                Assert.AreEqual(ForestPattern.Triple, r.Pattern);
                Assert.IsTrue(r.Symbols.All(s => s == ForestEvent.Monster));
                Assert.AreEqual(ForestTier.King, r.Tier);
                Assert.IsNotNull(w.Pending);
            }
        }

        [Test]
        public void SameSeed_SameCombos_AndMainEventChainUnchanged()
        {
            var a = Walk(77); var b = Walk(77); var old = Walk(77, combos: false);
            for (int i = 0; i < 500; i++)
            {
                var ra = Spin(a); var rb = Spin(b); var ro = Spin(old);
                Assert.AreEqual(ra.Pattern, rb.Pattern);
                CollectionAssert.AreEqual(ra.Symbols, rb.Symbols);
                Assert.AreEqual(ro.Event, ra.Event, "main symbol keeps the old seed chain (combo stream is separate)");
                Assert.AreEqual(ForestPattern.Single, ro.Pattern);
                Assert.IsNull(ro.Symbols);
            }
        }

        [Test]
        public void Rewards_TriplePairCalm()
        {
            var w = Walk(3);
            var c = w.Rules.Combo;
            bool tExp = false, tStat = false, tChest = false, tMon = false, oddExp = false, oddChest = false, calm = false;
            for (int i = 0; i < 4000; i++)
            {
                if (w.Pending != null) w.FightEnded(true);   // win rewards first, so the deltas below are the spin's own
                int gold = w.Bag.Gold, exp = w.Bag.Exp;
                var r = w.Roll();
                int stepExp = w.Rules.ExpBase + w.Rules.ExpPerStep * r.Step;
                if (r.Calm)
                {
                    calm = true;
                    Assert.AreEqual(c.calmGoldBase + (int)System.Math.Round(c.calmGoldPerStep * r.Step), w.Bag.Gold - gold);
                    Assert.AreEqual(exp, w.Bag.Exp);
                    Assert.That(r.Stones, Is.InRange(c.calmStonesMin, c.calmStonesMax));
                    continue;
                }
                if (r.Pattern == ForestPattern.Triple)
                {
                    if (r.Event == ForestEvent.Exp) { tExp = true; Assert.AreEqual(stepExp * 2, r.Exp); }
                    if (r.Event == ForestEvent.Stat) { tStat = true; Assert.AreEqual(2, r.StatGain); }
                    if (r.Event == ForestEvent.Chest)
                    {
                        tChest = true;
                        var plain = w.ChestAt(w.Depth);
                        Assert.AreEqual(plain == ForestChest.Gold ? ForestChest.Gold : plain + 1, r.Chest);
                    }
                    if (r.Event == ForestEvent.Monster) { tMon = true; Assert.AreNotEqual(ForestTier.Normal, r.Tier, "no table: a normal monster becomes an elite"); }
                }
                if (r.Pattern == ForestPattern.Pair)
                {
                    if (r.Odd == ForestEvent.Exp) { oddExp = true; Assert.AreEqual((int)System.Math.Round(stepExp * 0.25), r.BonusExp); }
                    if (r.Odd == ForestEvent.Chest) { oddChest = true; Assert.AreEqual(c.pairOddChestGold, r.BonusGold); Assert.AreEqual(c.pairOddChestGold, w.Bag.Gold - gold); }
                    if (r.Odd == ForestEvent.Stat || r.Odd == ForestEvent.Monster) { Assert.AreEqual(0, r.BonusExp); Assert.AreEqual(0, r.BonusGold); }
                }
            }
            Assert.IsTrue(tExp && tStat && tChest && tMon && oddExp && oddChest && calm, "every combo case was met");
        }

        [Test]
        public void TripleMonster_NoEliteLeft_WinPaysMore_AndSurvivesTheSave()
        {
            var w = new ForestWalk();
            w.Rules.Combo = new ForestComboRules();
            var p = new ForestRoll { Event = ForestEvent.Monster, Tier = ForestTier.Normal, Level = 5, Step = 4, MonsterId = "n1", WinBonus = true };
            var back = ForestWalk.DecodePending(ForestWalk.EncodePending(p)).Value;
            Assert.IsTrue(back.WinBonus);
            Assert.IsFalse(ForestWalk.DecodePending("0|5|4|n1").Value.WinBonus, "old 4-field saves read as no bonus");
            w.Pending = back;
            w.FightEnded(true);
            Assert.AreEqual((int)System.Math.Round(w.Rules.ExpWinNormal * 1.5), w.Bag.Exp);
            Assert.AreEqual((int)System.Math.Round(w.Rules.GoldWinNormal * 1.5), w.Bag.Gold);
        }

        [Test]
        public void CombosOff_KeepsTheOldSlot()
        {
            var w = Walk(9, combos: false);
            for (int i = 0; i < 300; i++)
            {
                var r = Spin(w);
                Assert.AreEqual(ForestPattern.Single, r.Pattern);
                for (int k = 0; k < 3; k++) Assert.AreEqual(r.Event, r.SymbolAt(k));
            }
        }
    }
}
