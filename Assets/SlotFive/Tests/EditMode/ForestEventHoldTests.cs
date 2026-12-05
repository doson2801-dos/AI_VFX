using NUnit.Framework;

namespace SlotFive.Tests
{
    /// <summary>Forest event art stays until the story button is pressed (plan_2026-12-05_todo.md 2, Q2 default).</summary>
    public class ForestEventHoldTests
    {
        private static ForestRoll Roll(ForestEvent e, ForestStat s = ForestStat.Strength, ForestChest c = ForestChest.Wood) =>
            new ForestRoll { Event = e, Stat = s, Chest = c };

        [Test]
        public void ExpStatChest_HoldArt_MonsterDoesNot()
        {
            var h = new ForestEventHold();
            Assert.IsTrue(h.Begin(Roll(ForestEvent.Exp), 0f, 1.4f));
            Assert.IsTrue(h.Begin(Roll(ForestEvent.Stat), 0f, 1.4f));
            Assert.IsTrue(h.Begin(Roll(ForestEvent.Chest), 0f, 1.4f));
            Assert.IsFalse(h.Begin(Roll(ForestEvent.Monster), 0f, 1.4f));
            Assert.IsFalse(h.Holding);
        }

        [Test]
        public void Art_StaysUpWhileWaiting_NoTimerReleasesIt()
        {
            var h = new ForestEventHold();
            h.Begin(Roll(ForestEvent.Exp), 10f, 1.4f);
            int replays = 0;
            for (float t = 10f; t <= 70f; t += 0.1f) if (h.ShouldReplay(t, 1.4f)) replays++;
            Assert.IsTrue(h.Holding, "one minute without a press: art still up");
            Assert.That(replays, Is.InRange(41, 43), "motes replay about every 1.4 s");
        }

        [Test]
        public void Press_ReleasesAtOnce_AndStopsReplays()
        {
            var h = new ForestEventHold();
            h.Begin(Roll(ForestEvent.Stat, ForestStat.Vitality), 0f, 1f);
            Assert.IsTrue(h.Release());
            Assert.IsFalse(h.Holding);
            Assert.IsFalse(h.ShouldReplay(5f, 1f));
            Assert.IsFalse(h.Release(), "second release (popup hidden again) is a no-op");
        }

        [Test]
        public void ReplayOff_HoldsWithoutReplay()
        {
            var h = new ForestEventHold();
            h.Begin(Roll(ForestEvent.Chest), 0f, 0f);
            Assert.IsFalse(h.ShouldReplay(100f, 0f));
            Assert.IsTrue(h.Holding);
        }

        [Test]
        public void IconName_PerEvent()
        {
            Assert.AreEqual("T_SF_Forest_Exp", ForestEventHold.IconName(Roll(ForestEvent.Exp)));
            Assert.AreEqual("T_SF_Forest_Agility", ForestEventHold.IconName(Roll(ForestEvent.Stat, ForestStat.Agility)));
            Assert.AreEqual("T_SF_Chest_GoldClosed", ForestEventHold.IconName(Roll(ForestEvent.Chest, c: ForestChest.Gold)));
            Assert.IsNull(ForestEventHold.IconName(Roll(ForestEvent.Monster)));
        }

        [Test]
        public void StoryRect_SitsOverTheButtons_ClearOfBandSlotAndTabBar()
        {
            var s = SlotFiveLayout.ForestStory;
            Assert.IsFalse(s.Overlaps(SlotFiveLayout.ForestBand), "story must not cover the forest band");
            Assert.IsFalse(s.Overlaps(SlotFiveLayout.ForestSlotV3), "story must not cover the slot frame");
            Assert.LessOrEqual(s.yMax, SlotFiveLayout.MetaTabBar.y, "story must not cover the tab bar");
            Assert.IsTrue(s.Overlaps(SlotFiveLayout.ForestSpinBtn), "story takes the QUAY place (locked while it is up)");
        }
    }
}
