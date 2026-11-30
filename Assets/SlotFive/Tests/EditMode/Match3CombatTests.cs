using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Fighter combat stats and the mana icon (Docs/SlotFive/brief_match3.md 14).</summary>
    public class Match3CombatTests
    {
        private static (Match3Move Plain, Match3Move Stat) SameMove(uint seed, System.Action<Match3Battle> setStats, Side side = Side.Player)
        {
            var setup = new BattleSetup { Turn = side, Player = new FighterSetup { MaxHp = 99999 }, Foe = new FighterSetup { MaxHp = 99999 } };
            var a = new Match3Battle(seed, Brief(), setup);
            var b = new Match3Battle(seed, Brief(), setup);
            setStats(b);
            var pick = a.ChooseMove().Value;
            return (a.MakeMove(pick.A, pick.B), b.MakeMove(pick.A, pick.B));
        }

        private static IEnumerable<(Chain Plain, Chain Stat)> DamagePairs(Match3Move a, Match3Move b) =>
            a.Chains.Zip(b.Chains, (x, y) => (x, y)).Where(p => p.x.Kind == Kind.Damage);

        [Test]
        public void Formulas()
        {
            Assert.AreEqual(0, Match3Combat.ArmorReduction(0));
            Assert.AreEqual(1 / 3.0, Match3Combat.ArmorReduction(50), 1e-9);
            Assert.AreEqual(0.5, Match3Combat.ArmorReduction(100), 1e-9);
            Assert.AreEqual(0.75, Match3Combat.ArmorReduction(300), 1e-9);
            Assert.AreEqual(15, Match3Combat.DodgeChance(new SideCombat { AccuracyPct = 10 }, new SideCombat { DodgePct = 25 }), 1e-9);
            Assert.AreEqual(0, Match3Combat.DodgeChance(new SideCombat { AccuracyPct = 40 }, new SideCombat { DodgePct = 25 }), 1e-9);
        }

        [Test]
        public void FullDodge_EveryHitMisses_HealAndShieldUntouched()
        {
            int hits = 0;
            for (uint seed = 1; seed <= 8; seed++)
            {
                var (a, b) = SameMove(seed, x => x.FoeCombat.DodgePct = 100);
                foreach (var (p, s) in DamagePairs(a, b)) { Assert.IsTrue(s.Dodged); Assert.AreEqual(0, s.Value); hits++; }
                foreach (var (p, s) in a.Chains.Zip(b.Chains, (x, y) => (x, y)).Where(q => q.x.Kind != Kind.Damage)) Assert.AreEqual(p.Value, s.Value);
                Assert.AreEqual(0, b.HpLoss + b.Absorbed);
            }
            Assert.Greater(hits, 0);
        }

        [Test]
        public void AccuracyCancelsDodge()
        {
            for (uint seed = 1; seed <= 6; seed++)
            {
                var (a, b) = SameMove(seed, x => { x.FoeCombat.DodgePct = 30; x.PlayerCombat.AccuracyPct = 30; });
                foreach (var (p, s) in DamagePairs(a, b)) { Assert.IsFalse(s.Dodged); Assert.AreEqual(p.Value, s.Value); }
            }
        }

        [Test]
        public void FullCrit_EveryHitDealsCritMult()
        {
            int hits = 0;
            for (uint seed = 1; seed <= 8; seed++)
            {
                var (a, b) = SameMove(seed, x => x.PlayerCombat.CritPct = 100);
                foreach (var (p, s) in DamagePairs(a, b)) { Assert.IsTrue(s.Crit); Assert.AreEqual(TurnTiming.JsRound(p.Value * 1.5), s.Value); hits++; }
            }
            Assert.Greater(hits, 0);
        }

        [Test]
        public void Armor100_HalvesDamage_NeverBelowOne()
        {
            for (uint seed = 1; seed <= 8; seed++)
            {
                var (a, b) = SameMove(seed, x => x.FoeCombat.Armor = 100);
                foreach (var (p, s) in DamagePairs(a, b)) Assert.AreEqual(System.Math.Max(1, TurnTiming.JsRound(p.Value * 0.5)), s.Value);
            }
            var (a2, b2) = SameMove(3, x => x.FoeCombat.Armor = 100000);
            foreach (var (p, s) in DamagePairs(a2, b2)) Assert.AreEqual(1, s.Value);
        }

        [Test]
        public void CritRate_IsRoughlyTheStat_AndRollsAreDeterministic()
        {
            int crits = 0, hits = 0;
            string first = null;
            for (int run = 0; run < 2; run++)
            {
                var sb = new System.Text.StringBuilder();
                for (uint seed = 1; seed <= 40; seed++)
                {
                    var b = new Match3Battle(seed, Brief(), new BattleSetup { Player = new FighterSetup { MaxHp = 99999 }, Foe = new FighterSetup { MaxHp = 99999 } });
                    b.PlayerCombat.CritPct = 30;
                    b.FoeCombat.CritPct = 30;
                    for (int n = 0; n < 10; n++)
                    {
                        var pick = b.ChooseMove().Value;
                        foreach (var c in b.MakeMove(pick.A, pick.B).Chains.Where(c => c.Kind == Kind.Damage))
                        {
                            sb.Append(c.Crit ? 'C' : '.');
                            if (run == 0) { hits++; if (c.Crit) crits++; }
                        }
                    }
                }
                if (run == 0) first = sb.ToString(); else Assert.AreEqual(first, sb.ToString());
            }
            Assert.AreEqual(30.0, 100.0 * crits / hits, 6.0, $"{crits}/{hits}");
        }

        [Test]
        public void ManaIcon_OnlyWithWeight_AndFillsMpUpToMax()
        {
            Assert.IsFalse(new GridConfig(Brief()).ActiveIcons.Contains(SlotFiveConst.ManaIcon));
            var t = Brief();
            t.sfWMana = 12;
            Assert.IsTrue(new GridConfig(t).ActiveIcons.Contains(SlotFiveConst.ManaIcon));

            var board = LevelDef.ParseBoard(new[] { "VBHSMMV", "HSLMVBH", "LMVBHSL", "VBHSLMV", "HSLMVBH", "LMVBHSL", "VBHSLMV" });
            var refills = Enumerable.Repeat(4, 20).ToList();
            var b = new Match3Battle(1, t, new BattleSetup { Board = board, Refills = refills });
            var m = b.MakeMove(new Cell(3, 0), new Cell(3, 1));
            Assert.IsTrue(m.Accepted);
            Assert.IsTrue(m.Chains.Any(c => c.Kind == Kind.Mana && c.Value == t.sfBMana));
            Assert.GreaterOrEqual(m.ManaGained, t.sfBMana);
            Assert.AreEqual(m.ManaGained, b.GetState().Player.Mp);
            Assert.AreEqual(t.sfMaxMp, b.GetState().Player.MaxMp);
            Assert.AreEqual(0, m.Effects.Damage - m.Chains.Where(c => c.Kind == Kind.Damage).Sum(c => c.Value));

            var capped = new Match3Battle(1, t, new BattleSetup { Board = board, Refills = refills, Player = new FighterSetup { MaxMp = 10 } });
            var mc = capped.MakeMove(new Cell(3, 0), new Cell(3, 1));
            Assert.AreEqual(10, mc.ManaGained);
            Assert.AreEqual(10, capped.GetState().Player.Mp);
        }
    }
}
