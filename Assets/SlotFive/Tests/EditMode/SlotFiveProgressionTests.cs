using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Hero / monster levels, bands by level gap, maps and boss (Docs/SlotFive/brief_match3.md 13).</summary>
    public class SlotFiveProgressionTests
    {
        private readonly List<Object> _made = new List<Object>();

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _made.Add(o);
            return o;
        }

        [TearDown]
        public void CleanUp()
        {
            foreach (var o in _made) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [TestCase(-30, Difficulty.Easy)]
        [TestCase(-6, Difficulty.Easy)]
        [TestCase(-5, Difficulty.Normal)]
        [TestCase(0, Difficulty.Normal)]
        [TestCase(5, Difficulty.Normal)]
        [TestCase(6, Difficulty.Medium)]
        [TestCase(10, Difficulty.Medium)]
        [TestCase(11, Difficulty.Hard)]
        [TestCase(20, Difficulty.Hard)]
        [TestCase(21, Difficulty.VeryHard)]
        [TestCase(99, Difficulty.VeryHard)]
        public void Bands_FollowTheArtLeadsGaps(int gap, Difficulty expected)
        {
            Assert.AreEqual(expected, new ProgressionRules().BandOf(gap).difficulty);
        }

        [Test]
        public void GapRange_OfEachBand()
        {
            var r = new ProgressionRules();
            Assert.AreEqual((int.MinValue, -6), r.GapRange(r.bands[0]));
            Assert.AreEqual((-5, 5), r.GapRange(r.bands[1]));
            Assert.AreEqual((6, 10), r.GapRange(r.bands[2]));
            Assert.AreEqual((11, 20), r.GapRange(r.bands[3]));
            Assert.AreEqual((21, int.MaxValue), r.GapRange(r.bands[4]));
        }

        [Test]
        public void Stats_GrowPerLevel_AndLevelOneIsTheTuning()
        {
            var r = new ProgressionRules { hpGrowthPct = 10, attackGrowthPct = 10 };
            var t = Brief();
            var h1 = r.HeroStats(t, 1);
            Assert.AreEqual(t.sfPlayerMaxHp, h1.maxHp);
            Assert.AreEqual(100, h1.attack);
            Assert.AreEqual(t.sfMaxMp, h1.maxMp);
            Assert.AreEqual(5f, h1.critPct);
            Assert.AreEqual(5f, h1.dodgePct);
            var h3 = r.HeroStats(t, 3);
            Assert.AreEqual(545, h3.maxHp);   // 450 * 1.1^2 = 544.5 (+ float error) -> 545
            Assert.AreEqual(121, h3.attack);
            Assert.AreEqual(1.21f, h3.levelScale, 1e-4);
            Assert.AreEqual(t.sfFoeMaxHp, r.MonsterStats(t, 1).maxHp);
        }

        [Test]
        public void MonsterMultipliers_AndEquipmentBonus_Apply()
        {
            var r = new ProgressionRules { hpGrowthPct = 0, attackGrowthPct = 0, monsterPower = 1.5f };
            var m = Make<MonsterDef>();
            m.hpMult = 2; m.attackMult = 0.5f; m.critPct = 10; m.accuracyPct = 7; m.dodgePct = -5; m.armor = 30;
            var ms = r.MonsterStats(Brief(), 7, m);
            Assert.AreEqual(900, ms.maxHp);
            Assert.AreEqual(75, ms.attack);
            Assert.AreEqual(15f, ms.critPct, 1e-4);
            Assert.AreEqual(7f, ms.accuracyPct, 1e-4);
            Assert.AreEqual(0f, ms.dodgePct, 1e-4);
            Assert.AreEqual(30, ms.armor);
            var hs = r.HeroStats(Brief(), 7, new StatBonus { hp = 50, hpPct = 10, attackPct = 20, mp = 30, critPct = 5, accuracyPct = 4, dodgePct = 3, armor = 60 });
            Assert.AreEqual(545, hs.maxHp);
            Assert.AreEqual(120, hs.attack);
            Assert.AreEqual(Brief().sfMaxMp + 30, hs.maxMp);
            Assert.AreEqual(10f, hs.critPct, 1e-4);
            Assert.AreEqual(4f, hs.accuracyPct, 1e-4);
            Assert.AreEqual(8f, hs.dodgePct, 1e-4);
            Assert.AreEqual(60, hs.armor);
        }

        [Test]
        public void Encounter_SetsHpAndBothSidesMultipliers()
        {
            var r = new ProgressionRules();
            var e = new Encounter(r, new HeroProfile(10), null, 22);
            Assert.AreEqual(12, e.Gap);
            Assert.AreEqual(Difficulty.Hard, e.Band.difficulty);
            var b = e.CreateBattle(Brief(), 3);
            var s = b.GetState();
            Assert.AreEqual(e.HeroStats(Brief()).maxHp, s.Player.MaxHp);
            Assert.AreEqual(e.MonsterStats(Brief()).maxHp, s.Foe.MaxHp);
            Assert.AreEqual(e.HeroStats(Brief()).attack / 100.0, b.PlayerDamageMult, 1e-6);
            Assert.AreEqual(e.MonsterStats(Brief()).attack / 100.0, b.FoeDamageMult, 1e-6);
            Assert.AreEqual(5.0, b.PlayerCombat.CritPct, 1e-6);
            Assert.AreEqual(5.0, b.FoeCombat.DodgePct, 1e-6);
            Assert.AreEqual(e.HeroStats(Brief()).maxMp, s.Player.MaxMp);
            Assert.IsNotNull(e.FoeAi(3), "hard band: monster AI 0.6");
        }

        [Test]
        public void PlayerMultiplier_ScalesOnlyThePlayersChains()
        {
            int seen = 0;
            for (uint seed = 1; seed <= 6; seed++)
            {
                var a = new Match3Battle(seed, Brief());
                var b = new Match3Battle(seed, Brief()) { PlayerDamageMult = 2, PlayerHealMult = 2, PlayerShieldMult = 2 };
                var pick = a.ChooseMove().Value;
                var ma = a.MakeMove(pick.A, pick.B);
                var mb = b.MakeMove(pick.A, pick.B);
                for (int i = 0; i < ma.Chains.Count; i++, seen++)
                    Assert.AreEqual(TurnTiming.JsRound(ma.Chains[i].Value * 2.0), mb.Chains[i].Value);
            }
            Assert.Greater(seen, 0);
        }

        [Test]
        public void EqualLevel_PlaysTheSameAtLevelOneAndFifty_WithoutGrowthRounding()
        {
            // With growth 0 every level is level 1: the fight depends only on the gap.
            var r = new ProgressionRules { hpGrowthPct = 0, attackGrowthPct = 0 };
            var o = new LevelRunOptions { Matches = 8 };
            var low = EncounterRunner.Run(new Encounter(r, new HeroProfile(1), null, 1), Brief(), o);
            var high = EncounterRunner.Run(new Encounter(r, new HeroProfile(50), null, 50), Brief(), o);
            Assert.AreEqual(low.Wins, high.Wins);
            Assert.AreEqual(low.AvgMoves, high.AvgMoves);
        }

        [Test]
        public void SlotFiveMatch_LoadEncounter_AndBackToPlain()
        {
            var m = new SlotFiveMatch(Brief());
            var plainHp = m.State.Foe.MaxHp;
            var e = new Encounter(new ProgressionRules(), new HeroProfile(5), null, 30);
            m.LoadEncounter(e);
            Assert.AreSame(e, m.Encounter);
            Assert.IsNull(m.Level);
            Assert.AreEqual(e.MonsterStats(Brief()).maxHp, m.State.Foe.MaxHp);
            m.NewMatch();
            Assert.AreEqual(e.MonsterStats(Brief()).maxHp, m.State.Foe.MaxHp, "new matches keep the encounter");
            m.LoadEncounter(null);
            Assert.AreEqual(plainHp, m.State.Foe.MaxHp);
        }

        [Test]
        public void HigherGap_IsHarder_AndRunnerIsDeterministic()
        {
            var r = new ProgressionRules();
            var o = new LevelRunOptions { Matches = 25 };
            var curve = EncounterRunner.Curve(r, Brief(), 20, new[] { -8, 25 }, o);
            Assert.Greater(curve[0].WinRatePct, curve[1].WinRatePct);
            var again = EncounterRunner.Curve(r, Brief(), 20, new[] { -8, 25 }, o);
            Assert.AreEqual(EncounterRunner.ToCsv(curve), EncounterRunner.ToCsv(again));
            StringAssert.Contains("Dễ", EncounterRunner.BandSummary(r, curve));
        }

        [Test]
        public void Map_BossNeedsAllStages_AndPassesTheMap()
        {
            var mon = Make<MonsterDef>();
            var map = Make<MapDef>();
            map.mapLevel = 5;
            map.stages = new[] { new MapStage { monster = mon, level = 5 }, new MapStage { monster = mon, level = 7 } };
            map.boss = new MapStage { monster = mon, level = 17 };
            Assert.IsEmpty(map.Validate(new ProgressionRules()));
            var p = new MapProgress(map);
            p.Record(-1, true);
            Assert.IsFalse(p.Cleared, "boss locked until every stage is won");
            p.Record(0, true);
            p.Record(1, false);
            Assert.IsFalse(p.BossUnlocked);
            p.Record(1, true);
            Assert.IsTrue(p.BossUnlocked);
            p.Record(-1, false);
            Assert.IsFalse(p.Cleared);
            p.Record(-1, true);
            Assert.IsTrue(p.Cleared);
        }

        [Test]
        public void Map_Validate_WarnsOnMisplacedFights()
        {
            var mon = Make<MonsterDef>();
            var map = Make<MapDef>();
            map.mapLevel = 5;
            map.stages = new[] { new MapStage { monster = mon, level = 12 } };   // +7 = Medium
            map.boss = new MapStage { monster = mon, level = 9 };                // +4 = Normal
            var w = map.Validate(new ProgressionRules());
            Assert.AreEqual(2, w.Count);
        }
    }
}
