using System;
using NUnit.Framework;

namespace SlotFive.Tests
{
    /// <summary>Forest walk slot (Docs/SlotFive/brief_forest_slot.md 2).</summary>
    public class ForestWalkTests
    {
        [Test]
        public void TierOdds_MatchTheBriefTable()
        {
            var r = new ForestRules();
            ForestWalk.TierOdds(r, 0.5f, out float e, out float c);
            Assert.AreEqual(0.20f, e, 1e-4);   // art lead's example at 50%: elite 20, chief 7
            Assert.AreEqual(0.07f, c, 1e-4);
            ForestWalk.TierOdds(r, 0.2f, out e, out c);
            Assert.AreEqual(0f, c);
        }

        [Test]
        public void EachSpin_IsOneStep_AndUsesOneSpin()
        {
            var w = new ForestWalk(seed: 3);
            for (int i = 1; i <= 10; i++)
            {
                if (w.Pending != null) w.FightEnded(true);
                var r = w.Roll();
                Assert.AreEqual(i, r.Step);
                Assert.AreEqual(15 - i, w.SpinsLeft);
            }
        }

        [Test]
        public void NoSpinWhileAFightIsPending_OrOutOfSpins()
        {
            var w = new ForestWalk(seed: 1);
            while (w.Pending == null && w.CanSpin) w.Roll();
            if (w.Pending != null) Assert.Throws<InvalidOperationException>(() => w.Roll());
            var empty = new ForestWalk { SpinsLeft = 0 };
            Assert.IsFalse(empty.CanSpin);
        }

        [Test]
        public void LastStep_MeetsTheKing_WinClears_LossWalksBackTo90()
        {
            var w = new ForestWalk(seed: 5) { Step = 29 };
            var r = w.Roll();
            Assert.AreEqual(ForestTier.King, r.Tier);
            Assert.AreEqual(25, r.Level);
            w.FightEnded(false);
            Assert.AreEqual(27, w.Step);
            Assert.IsFalse(w.Cleared);
            w.Step = 29; w.Roll(); w.FightEnded(true);
            Assert.IsTrue(w.Cleared);
            Assert.IsFalse(w.CanSpin);
        }

        [Test]
        public void ChiefPity_From80Percent()
        {
            for (int seed = 1; seed < 40; seed++)
            {
                var w = new ForestWalk(seed: seed) { Step = 24 };   // 25th step = 83%
                w.SpinsLeft = 99;
                var r = w.Roll();
                while (r.Event != ForestEvent.Monster && w.Step < 29) r = w.Roll();
                if (r.Event == ForestEvent.Monster && r.Tier != ForestTier.King) Assert.AreEqual(ForestTier.Chief, r.Tier, $"seed {seed}");
            }
        }

        [Test]
        public void Loss_TakesChestsFirst_AndStepsBack()
        {
            var w = new ForestWalk(seed: 2);
            w.Bag.Exp = 100; w.Bag.Chests[0] = 1; w.Bag.Chests[2] = 1; w.Bag.Stats[1] = 2;
            w.Step = 10;
            w.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = ForestTier.Normal, Step = 10 };
            w.FightEnded(false);
            Assert.AreEqual(9, w.Step);
            Assert.AreEqual(0, w.Bag.Chests[2], "gold chest goes first");      // 4 items x 30% -> 2 lost
            Assert.AreEqual(0, w.Bag.Chests[0]);
            Assert.AreEqual(2, w.Bag.Stats[1]);
            Assert.AreEqual(70, w.Bag.Exp);
        }

        [Test]
        public void Win_AddsExp_ChiefAddsGoldChest()
        {
            var w = new ForestWalk();
            w.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = ForestTier.Chief };
            w.FightEnded(true);
            Assert.AreEqual(200, w.Bag.Exp);
            Assert.AreEqual(1, w.Bag.Chests[(int)ForestChest.Gold]);
            Assert.IsTrue(w.ChiefBeaten);
        }

        [Test]
        public void EventMix_IsAbout_40_30_20_10()
        {
            var w = new ForestWalk(seed: 11);
            int[] n = new int[4]; int total = 0;
            for (int i = 0; i < 20000; i++)
            {
                if (w.Pending != null) w.FightEnded(true);
                if (w.Step >= 29) w.Step = 0;
                w.SpinsLeft = 1;
                n[(int)w.Roll().Event]++; total++;
            }
            Assert.AreEqual(0.40, n[0] / (double)total, 0.02);
            Assert.AreEqual(0.30, n[1] / (double)total, 0.02);
            Assert.AreEqual(0.20, n[2] / (double)total, 0.02);
            Assert.AreEqual(0.10, n[3] / (double)total, 0.02);
        }

        [Test]
        public void Hero_LevelsUpFromBagExp()
        {
            var h = new ForestHero { Level = 5 };
            var bag = new ForestBag { Exp = 1150 };
            bag.Stats[0] = 2;
            Assert.AreEqual(2, h.TakeHome(bag));    // 500 to lv 6, 600 to lv 7, 50 left
            Assert.AreEqual(7, h.Level);
            Assert.AreEqual(50, h.Exp);
            Assert.AreEqual(5 + 6 + 2, h.StatTotal(ForestStat.Strength));
        }

        [Test]
        public void GainExp_LevelsUpAtOnce()
        {
            var h = new ForestHero { Level = 1, ExpPerLevel = 50 };
            Assert.AreEqual(0, h.GainExp(40));
            Assert.AreEqual(2, h.GainExp(130));   // 170: 50 to lv 2, 100 to lv 3, 20 left
            Assert.AreEqual(3, h.Level);
            Assert.AreEqual(20, h.Exp);
            Assert.AreEqual(0, h.GainExp(-5));
        }

        [Test]
        public void UnlimitedSpins_NeverRunOut()
        {
            var r = new ForestRules { UnlimitedSpins = true };
            var w = new ForestWalk(r, seed: 4);
            for (int i = 0; i < 40 && !w.Cleared; i++)
            {
                if (w.Pending != null) w.FightEnded(true);
                if (w.Cleared) break;
                Assert.IsTrue(w.CanSpin, $"spin {i}");
                w.Roll();
            }
            Assert.AreEqual(r.SpinsPerDay, w.SpinsLeft, "the counter is not used");
        }

        [Test]
        public void Checkpoints_0And50_LossGoesBackToTheLastOne()
        {
            var r = new ForestRules { CheckpointPcts = new[] { 0, 50 } };   // 30 steps: checkpoints at step 0 and 15
            void Lose(int step, ForestTier tier, int expect)
            {
                var w = new ForestWalk(r, seed: 1) { Step = step };
                w.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = tier, Step = step };
                w.FightEnded(false);
                Assert.AreEqual(expect, w.Step, $"lost at step {step}");
            }
            Lose(9, ForestTier.Normal, 0);      // 30 %: back to the start
            Lose(14, ForestTier.Elite, 0);
            Lose(15, ForestTier.Normal, 15);    // on the 50 % checkpoint: stays
            Lose(22, ForestTier.Chief, 15);
            Lose(30, ForestTier.King, 15);
        }
    }
}
