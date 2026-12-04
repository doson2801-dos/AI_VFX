using System.Linq;
using NUnit.Framework;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Lucky chains: one free spin each, both sides, chaining, shield kept (art lead 2026-11-29).</summary>
    public class SlotFiveLuckyTests
    {
        private const int Shield = 6, Lucky = 7;

        /// <summary>Fixture B (no chain) with a row of three of each listed icon on the given rows.</summary>
        private static int[][] Rows(params (int row, int icon)[] rows)
        {
            var g = B();
            foreach (var (row, icon) in rows) for (int x = 0; x < 3; x++) g[row][x] = icon;
            return g;
        }

        private static Battle Fight(BattleSetup setup = null) => new Battle(42, Brief(), setup);

        [Test]
        public void OneLuckyChainGivesOneFreeSpinToTheSameSide()
        {
            var b = Fight();
            b.ForceNextGrid(Rows((0, Lucky)));
            b.ForceNextGrid(B());
            var first = b.Spin();
            Assert.AreEqual(1, first.BonusSpins);
            Assert.IsFalse(first.ExtraSpin);
            Assert.AreEqual(Side.Player, b.GetState().Turn);
            Assert.IsTrue(b.GetState().ExtraSpinNext);
            var free = b.Spin();
            Assert.IsTrue(free.ExtraSpin);
            Assert.AreEqual(Side.Player, free.Side);
            Assert.AreEqual(Side.Foe, b.GetState().Turn);
            Assert.IsFalse(b.GetState().ExtraSpinNext);
        }

        [Test]
        public void TwoLuckyChainsGiveTwoAndTheyChain()
        {
            var b = Fight();
            b.ForceNextGrid(Rows((0, Lucky), (2, Lucky)));
            var first = b.Spin();
            Assert.AreEqual(2, first.BonusSpins);
            Assert.AreEqual(2, b.GetState().ExtraSpins);
            b.ForceNextGrid(Rows((0, Lucky)));          // the free spin earns one more
            b.ForceNextGrid(B());
            b.ForceNextGrid(B());
            b.Spin();
            Assert.AreEqual(2, b.GetState().ExtraSpins);
            b.Spin();
            Assert.AreEqual(1, b.GetState().ExtraSpins);
            var last = b.Spin();
            Assert.IsTrue(last.ExtraSpin);
            Assert.AreEqual(Side.Foe, b.GetState().Turn);
        }

        [Test]
        public void TheFoeGetsFreeSpinsToo()
        {
            var b = Fight(new BattleSetup { Turn = Side.Foe });
            b.ForceNextGrid(Rows((0, Lucky)));
            b.Spin();
            Assert.AreEqual(Side.Foe, b.GetState().Turn);
            Assert.IsTrue(b.GetState().ExtraSpinNext);
        }

        [Test]
        public void FreeSpinKeepsTheShieldAndNeverStacksIt()
        {
            var b = Fight();
            b.ForceNextGrid(Rows((0, Lucky), (1, Shield)));
            b.ForceNextGrid(B());
            b.Spin();
            int shield = b.GetState().Player.Shield;
            Assert.Greater(shield, 0);
            b.Spin();
            Assert.AreEqual(shield, b.GetState().Player.Shield);

            b = Fight();
            b.ForceNextGrid(Rows((0, Lucky), (1, Shield)));
            b.ForceNextGrid(Rows((1, Shield)));
            b.Spin();
            b.Spin();
            Assert.AreEqual(shield, b.GetState().Player.Shield);
        }

        [Test]
        public void MatchStartsTheFreeSpinByItself()
        {
            var m = new SlotFiveMatch(Brief());
            m.LoadMatch(42, new BattleSetup { Grids = new System.Collections.Generic.List<int[][]> { Rows((0, Lucky)), B() } });
            Assert.IsTrue(m.RequestSpin());
            for (int i = 0; i < 2000 && m.Phase != Phase.BonusWait; i++) m.Tick(10);
            Assert.AreEqual(Phase.BonusWait, m.Phase);
            Assert.IsFalse(m.RequestSpin());            // it is coming by itself
            for (int i = 0; i < 200 && m.Phase == Phase.BonusWait; i++) m.Tick(10);
            Assert.AreEqual(Phase.Spinning, m.Phase);
            Assert.IsTrue(m.LastSpin.ExtraSpin);
            Assert.AreEqual(Side.Player, m.LastSide);
        }

        [Test]
        public void SimulationReportsFreeSpins()
        {
            var r = SlotFiveSim.Simulate(SlotFiveSim.SeedRange(1, 200), new SlotFiveTuning());
            TestContext.WriteLine(r.ToString());
            Assert.Greater(r.ExtraSpinRate, 0);
            Assert.AreEqual(0, r.Unfinished);
        }
    }
}
