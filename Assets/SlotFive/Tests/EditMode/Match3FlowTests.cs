using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Scene flow of the match-3 version on <see cref="SlotFiveMatch"/> (no view).</summary>
    public class Match3FlowTests
    {
        private const int N = Match3Const.Size;
        private static readonly int[] Palette = { 5, 6, 1, 4 };

        private static int[][] BladeSetup()
        {
            var g = Match3Rules.NewGrid();
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) g[y][x] = Palette[(x + 2 * y) % 4];
            g[0][0] = 4; g[0][1] = 4; g[1][2] = 4; g[0][3] = 6;
            return g;
        }

        private static Cell C(int x, int y) => new Cell(x, y);

        private static SlotFiveMatch Loaded(BattleSetup setup = null)
        {
            var m = new SlotFiveMatch(Brief());
            setup = setup ?? new BattleSetup();
            setup.Board = setup.Board ?? BladeSetup();
            setup.Refills = setup.Refills ?? new List<int> { 6, 5, 6 };
            m.LoadMatch(null, setup);
            return m;
        }

        private static void Until(SlotFiveMatch m, System.Func<bool> done, int maxMs = 60000)
        {
            for (int i = 0; i < maxMs && !done(); i++) m.Tick(1);
            Assert.IsTrue(done(), "condition never reached");
        }

        [Test]
        public void Swap_Waves_Casts_ThenTheFoeMoves()
        {
            var m = Loaded();
            var t = m.Timing;
            var log = new List<string>();
            m.SwapStarted += (s, a, b) => log.Add($"swap {s} {a}{b}");
            m.WaveCleared += k => log.Add($"clear {k}");
            m.WaveFalling += k => log.Add($"fall {k}");
            m.BoardSettled += sh => log.Add("settled");
            m.ResolveStarted += () => log.Add("resolve");

            Assert.AreEqual(Phase.Idle, m.Phase);
            Assert.IsTrue(m.RequestSwap(C(2, 0), C(2, 1)));
            Assert.AreEqual(Phase.Spinning, m.Phase);
            Assert.AreEqual(1, m.LastMove.Steps.Count);
            Assert.AreEqual(t.SwapMs + t.ClearMs + t.FallMs, m.LastSpinMs);

            m.Tick(t.SwapMs - 1);
            Assert.AreEqual(0, m.WavesCleared);
            m.Tick(1);
            Assert.AreEqual(1, m.WavesCleared);
            m.Tick(t.ClearMs);
            Assert.AreEqual(1, m.WavesFallen);
            m.Tick(t.FallMs);
            Assert.AreEqual(Phase.Resolving, m.Phase);
            CollectionAssert.AreEqual(new[] { "swap Player (2,0)(2,1)", "clear 0", "fall 0", "settled", "resolve" }, log);

            Until(m, () => m.Phase == Phase.FoeWait);
            Assert.AreEqual(m.State.Foe.Hp, m.DisplayHp(Side.Foe));
            m.Tick(m.LastFoeDelayMs);
            Assert.AreEqual(Phase.Spinning, m.Phase);
            Assert.AreEqual(Side.Foe, m.LastSide);
            Assert.IsTrue(m.LastMove.Accepted);
        }

        [Test]
        public void SwapWithoutRun_Bounces_AndKeepsTheTurn()
        {
            var m = Loaded();
            Cell? ra = null;
            m.SwapRejected += (a, b) => ra = a;
            Assert.IsFalse(m.RequestSwap(C(5, 5), C(6, 5)));
            Assert.AreEqual(Reject.NoMatch, m.LastReject);
            Assert.AreEqual(C(5, 5), ra);
            Assert.AreEqual(Phase.Idle, m.Phase);
            Assert.AreEqual(Side.Player, m.State.Turn);

            Assert.IsFalse(m.RequestSwap(C(0, 0), C(2, 2)));
            Assert.AreEqual(Reject.NotAdjacent, m.LastReject);
        }

        [Test]
        public void SwapsAreRefused_WhileBusy_AndOnTheFoesTurn()
        {
            var m = Loaded();
            Assert.IsTrue(m.RequestSwap(C(2, 0), C(2, 1)));
            Assert.IsFalse(m.RequestSwap(C(0, 0), C(1, 0)));
            Assert.AreEqual(Reject.Busy, m.LastReject);
            Until(m, () => m.Phase == Phase.FoeWait);
            var hint = m.Hint();
            Assert.IsTrue(hint.HasValue);
            Assert.IsFalse(m.RequestSwap(hint.Value.A, hint.Value.B));
            Assert.AreEqual(Reject.NotYourTurn, m.LastReject);
        }

        [Test]
        public void DisplayedHp_ChangesOnlyOnImpact()
        {
            var t = Brief();
            var m = Loaded();
            int before = m.DisplayHp(Side.Foe);
            m.RequestSwap(C(2, 0), C(2, 1));
            m.Tick(m.LastSpinMs);
            Assert.AreEqual(Phase.Resolving, m.Phase);
            Assert.AreEqual(before, m.DisplayHp(Side.Foe));
            var cast = m.LastCasts.Single();
            Assert.AreEqual(Kind.Damage, cast.Kind);
            m.Tick(cast.ImpactMs - 1);
            Assert.AreEqual(before, m.DisplayHp(Side.Foe));
            m.Tick(1);
            Assert.AreEqual(before - t.sfBBlade, m.DisplayHp(Side.Foe));
        }

        [Test]
        public void Casts_OnePerEffectChain_AcrossWaves()
        {
            // Refill 1,1,1 makes a second wave of two volt runs.
            var m = Loaded(new BattleSetup { Refills = new List<int> { 1, 1, 1, 6, 5, 6, 5, 6, 5 } });
            m.RequestSwap(C(2, 0), C(2, 1));
            Assert.GreaterOrEqual(m.LastMove.Steps.Count, 2);
            Assert.AreEqual(m.LastMove.Chains.Count(c => c.Kind != Kind.None), m.LastCasts.Count);
            var t = m.Timing;
            Assert.AreEqual(t.SwapMs + m.LastMove.Steps.Count * (t.ClearMs + t.FallMs), m.LastSpinMs);
        }

        [Test]
        public void FastMode_ScalesTheBoardTimeline()
        {
            var t = Brief();
            var m = Loaded();
            m.ToggleFast();
            m.RequestSwap(C(2, 0), C(2, 1));
            int Eff(int k) => TurnTiming.JsRound(k * (double)t.sfFastFactor);
            Assert.AreEqual(Eff(t.sfSwapMs) + Eff(t.sfClearMs) + Eff(t.sfFallMs), m.LastSpinMs);
        }

        [Test]
        public void HintedPlayer_FinishesAMatch()
        {
            var m = new SlotFiveMatch(Brief());
            m.LoadMatch(7, new BattleSetup { Player = new FighterSetup { MaxHp = 60 }, Foe = new FighterSetup { MaxHp = 60 } });
            int guard = 0;
            while (m.Phase != Phase.Ended && guard++ < 200000)
            {
                if (m.Phase == Phase.Idle)
                {
                    var h = m.Hint();
                    Assert.IsTrue(h.HasValue);
                    Assert.IsTrue(m.RequestSwap(h.Value.A, h.Value.B));
                }
                m.Tick(50);
                Assert.GreaterOrEqual(m.CastsInFlight, 0);
            }
            Assert.AreEqual(Phase.Ended, m.Phase);
            Assert.AreEqual(0, m.CastsInFlight);
            var s = m.State;
            Assert.AreEqual(1, (s.Player.Hp == 0 ? 1 : 0) + (s.Foe.Hp == 0 ? 1 : 0));
        }
    }
}
