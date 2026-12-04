using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SlotFive.Tests
{
    /// <summary>Forest level table + generator (Docs/Design/slotfive-monster-levels.md 7 M2-M6, art lead decisions 2026-12-03).</summary>
    public class ForestLevelTests
    {
        private readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            _made.Clear();
        }

        private MonsterDef Def(string name, float hp = 1, float atk = 1, int armor = 0, bool boss = false)
        {
            var d = ScriptableObject.CreateInstance<MonsterDef>();
            d.name = name; d.title = name; d.hpMult = hp; d.attackMult = atk; d.armor = armor; d.isBoss = boss;
            _made.Add(d);
            return d;
        }

        /// <summary>Win % = Base[id] - Slope x (L - H) - 30 x (1 - hpScale), clamped; fixed table (no bot).</summary>
        private sealed class FakeOracle : IDifficultyOracle
        {
            public readonly Dictionary<string, double> Base = new Dictionary<string, double>();
            public double Slope = 3;
            public double Win(DifficultyQuery q) =>
                Math.Max(0, Math.Min(100, Base[q.Id] - Slope * (q.Level - q.HeroLevel) + 30 * (1 - q.HpScale)));
            public double[] Curve(DifficultyQuery q, int lvMin, int lvMax) => Enumerable.Range(lvMin, lvMax - lvMin + 1).Select(l => Win(q.At(l))).ToArray();
            public double? Measured(DifficultyQuery q) => null;
        }

        private List<ForestRosterEntry> Roster(FakeOracle o)
        {
            var list = new List<ForestRosterEntry>();
            void Add(string id, ForestTier t, ForestZone z, double baseWin)
            {
                list.Add(new ForestRosterEntry { id = id, def = Def(id, boss: t >= ForestTier.Chief), tier = t, zone = z });
                o.Base[id] = baseWin;
            }
            Add("n1", ForestTier.Normal, ForestZone.Edge, 90); Add("n2", ForestTier.Normal, ForestZone.Edge, 85);
            Add("n3", ForestTier.Normal, ForestZone.Middle, 92); Add("n4", ForestTier.Normal, ForestZone.Middle, 88);
            Add("n5", ForestTier.Normal, ForestZone.Deep, 95); Add("n6", ForestTier.Normal, ForestZone.Deep, 90);
            Add("e1", ForestTier.Elite, ForestZone.Any, 80); Add("e2", ForestTier.Elite, ForestZone.Any, 75);
            Add("c1", ForestTier.Chief, ForestZone.Any, 85); Add("c2", ForestTier.Chief, ForestZone.Any, 80);
            Add("k1", ForestTier.King, ForestZone.Any, 90);
            return list;
        }

        private static ForestGenSettings Settings(int seed = 1) => new ForestGenSettings { seed = seed, normalHpScale = 1f, normalAttackScale = 1f };

        private GenResult Gen(out List<ForestRosterEntry> roster, out FakeOracle o, ForestGenSettings s = null, IList<ForestLevelRow> prev = null)
        {
            o = new FakeOracle();
            roster = Roster(o);
            s = s ?? Settings();
            ForestLevelGenerator.Rank(s, roster, o, null, new SlotFiveTuning(), null);
            return ForestLevelGenerator.Generate(s, roster, o, new ForestRules(), prev);
        }

        // ------------------------------------------------------------ M2 difficulty

        [Test]
        public void M2_RefHero_IsPointsSplitEvenly_LikeHeroStatCalc()
        {
            var meta = new MetaRules();
            var h = new ForestHero { Level = 5 };
            for (int i = 0; i < 3; i++) h.Allocated[i] = 4;
            var want = new HeroStatCalc(meta).Bonus(h, null);
            var got = MonsterDifficulty.RefHero(meta, 5);
            Assert.AreEqual(5, got.Level);
            Assert.AreEqual(want.attack, got.Equipment.attack);
            Assert.AreEqual(want.hp, got.Equipment.hp);
            Assert.AreEqual(want.armor, got.Equipment.armor);
            Assert.AreEqual(want.dodgePct, got.Equipment.dodgePct, 1e-5);
        }

        [Test]
        public void M2_Score_RisesWithLevelAndStats_OffsetOfPlainIsZero()
        {
            var t = new SlotFiveTuning();
            var hero = new HeroProfile(5);
            var plain = Def("plain");
            Assert.AreEqual(Math.Log(t.sfFoeMaxHp / (double)t.sfPlayerMaxHp), MonsterDifficulty.Score(null, t, hero, plain, 5), 0.01);
            Assert.AreEqual(0, MonsterDifficulty.LevelOffset(null, t, hero, plain), 1e-6);
            Assert.Less(MonsterDifficulty.Score(null, t, hero, plain, 4), MonsterDifficulty.Score(null, t, hero, plain, 5));
            Assert.Less(MonsterDifficulty.Score(null, t, hero, plain, 5), MonsterDifficulty.Score(null, t, hero, Def("hp", hp: 1.3f), 5));
            Assert.Less(MonsterDifficulty.Score(null, t, hero, plain, 5), MonsterDifficulty.Score(null, t, hero, Def("atk", atk: 1.3f), 5));
            Assert.Less(MonsterDifficulty.Score(null, t, hero, plain, 5), MonsterDifficulty.Score(null, t, hero, Def("arm", armor: 20), 5));
            var strong = Def("s", hp: 1.2f, atk: 1.4f);
            Assert.AreEqual(MonsterDifficulty.LevelOffset(null, t, new HeroProfile(3), strong), MonsterDifficulty.LevelOffset(null, t, new HeroProfile(20), strong), 0.3);
            Assert.Less(MonsterDifficulty.Score(null, t, hero, strong, 5, 0.7f, 0.7f), MonsterDifficulty.Score(null, t, hero, strong, 5), "normal scale makes it easier");
        }

        [Test]
        public void M2_EncounterScale_MultipliesMonsterHpAndAttack()
        {
            var t = new SlotFiveTuning();
            var m = Def("m", hp: 1.2f, atk: 1.5f);
            var plain = new Encounter(null, new HeroProfile(5), m, 6).MonsterStats(t);
            var scaled = new Encounter(null, new HeroProfile(5), m, 6, false, null, 0.5f, 0.5f).MonsterStats(t);
            Assert.AreEqual(plain.maxHp * 0.5, scaled.maxHp, 1.0);
            Assert.AreEqual(plain.attack * 0.5, scaled.attack, 1.0);
            Assert.AreEqual(plain.armor, scaled.armor);
        }

        // ------------------------------------------------------------ M3 oracle

        [Test]
        public void M3_SimOracle_MatchesEncounterRunner_AndCaches()
        {
            var t = new SlotFiveTuning();
            var meta = new MetaRules();
            var m = Def("m", hp: 0.8f, atk: 1.2f);
            var o = new SimOracle(null, t, meta, 6, 1, new MemorySimCache(), "h1");
            var q = new DifficultyQuery("m", m, 4, 5, 0.7f, 0.7f);
            var p = o.Measure(q);
            var want = EncounterRunner.Run(new Encounter(null, MonsterDifficulty.RefHero(meta, 5), m, 4, false, null, 0.7f, 0.7f), t,
                new LevelRunOptions { Matches = 6, SeedBase = 1 });
            Assert.AreEqual(want.WinRatePct, p.winPct, 1e-4);
            Assert.AreEqual(1, o.Runs);
            o.Measure(q);
            Assert.AreEqual(1, o.Runs, "second call served from the cache");
            Assert.AreEqual(p.winPct, o.Measured(q).Value, 1e-4);
            var o2 = new SimOracle(null, t, meta, 6, 1, o.Store, "h2");
            Assert.AreNotEqual(o.Key(q), o2.Key(q), "tuning hash is part of the key");
            Assert.IsNull(o2.Measured(q));
        }

        [Test]
        public void M3_Smooth_IsNonIncreasing_AndInterpolates()
        {
            var f = new double[] { 90, 88, 86, 84, 82, 80 };
            var c = SimOracle.Smooth(new double?[] { 95, null, 80, 85, null, null }, f);
            for (int i = 1; i < c.Length; i++) Assert.LessOrEqual(c[i], c[i - 1]);
            Assert.AreEqual(95, c[0], 1e-6);
            Assert.AreEqual(82.5, c[2], 1e-6, "80 then 85 pooled");
            Assert.That(c[1], Is.InRange(82.5, 95));
            var none = SimOracle.Smooth(new double?[6], f);
            CollectionAssert.AreEqual(f, none);
        }

        // ------------------------------------------------------------ M4 generator

        [Test]
        public void M4_SameInputAndSeed_SameTable()
        {
            var a = ForestLevelGenerator.ToCsv(Gen(out _, out _).Rows);
            var b = ForestLevelGenerator.ToCsv(Gen(out _, out _).Rows);
            Assert.AreEqual(a, b);
        }

        [TestCase(1)]
        [TestCase(7)]
        public void M4_Rows_KeepTierLevelZoneAndLastStepKing(int seed)
        {
            var s = Settings(seed);
            var res = Gen(out var roster, out _, s);
            Assert.AreEqual(s.steps, res.Rows.Count);
            foreach (var r in res.Rows)
            {
                if (r.step == s.steps)
                {
                    Assert.IsTrue(r.spawns.All(e => e.tier == ForestTier.King) && r.spawns.Count == 1, "last step: the king only");
                    continue;
                }
                Assert.IsTrue(r.spawns.Any(e => e.tier == ForestTier.Normal), $"step {r.step} has normals");
                foreach (var e in r.spawns)
                {
                    var re = roster.First(x => x.id == e.id);
                    Assert.AreEqual(re.tier, e.tier);
                    s.LevelRange(e.tier, out int lo, out int hi);
                    Assert.That(e.level, Is.InRange(lo, hi));
                    if (e.tier == ForestTier.Normal)
                    {
                        float z0 = (int)re.zone - 1;
                        Assert.That(r.depth, Is.InRange(z0 / 3f - s.zoneOverlap - 1e-3f, (z0 + 1) / 3f + s.zoneOverlap + 1e-3f), $"{e.id} step {r.step}");
                    }
                }
            }
        }

        [Test]
        public void M4_ReachableTargets_AreWithinTolerance_UnreachableAreFlagged()
        {
            var res = Gen(out _, out _);
            Assert.IsTrue(res.Rows.SelectMany(r => r.spawns).All(e => !e.outOfTolerance), string.Join("\n", res.Warnings));
            var s = Settings();
            s.kingTarget = 5;     // k1 at Lv 22..28 vs hero 5: 90 - 3 x 23 = 21 at best -> out of reach
            var bad = Gen(out _, out _, s);
            var king = bad.Rows.Last().spawns.Single();
            Assert.IsTrue(king.outOfTolerance);
            Assert.AreEqual(28, king.level, "nearest level kept");
        }

        [Test]
        public void M4_LockedRowsAndSteps_SurviveRegenerateWithAnotherSeed()
        {
            var first = Gen(out _, out _).Rows;
            first[2].locked = true;
            var row = first[10];
            var e = row.spawns.First(x => x.tier == ForestTier.Normal);
            e.level = 12; e.weight = 3; e.locked = true;
            var again = Gen(out _, out _, Settings(99), first).Rows;
            Assert.AreEqual(ForestLevelGenerator.ToCsv(new[] { first[2] }), ForestLevelGenerator.ToCsv(new[] { again[2] }));
            var kept = again[10].spawns.Single(x => x.id == e.id && x.tier == e.tier);
            Assert.AreEqual(12, kept.level);
            Assert.AreEqual(3, kept.weight);
        }

        [Test]
        public void M4_EverySpecial_OwnsOneContiguousBand_AndEveryMonsterAppears()
        {
            var res = Gen(out var roster, out _);
            foreach (var r in roster.Where(x => x.tier == ForestTier.Elite || x.tier == ForestTier.Chief))
            {
                var steps = res.Rows.Where(x => x.spawns.Any(e => e.id == r.id)).Select(x => x.step).ToList();
                Assert.IsNotEmpty(steps, r.id);
                Assert.AreEqual(steps.Last() - steps.First() + 1, steps.Count, $"{r.id} band is contiguous: {string.Join(",", steps)}");
            }
            foreach (var row in res.Rows)
            {
                Assert.LessOrEqual(row.spawns.Count(e => e.tier == ForestTier.Elite), 1, $"step {row.step}: one elite");
                Assert.LessOrEqual(row.spawns.Count(e => e.tier == ForestTier.Chief), 1, $"step {row.step}: one chief");
            }
            var e1 = res.Rows.Where(x => x.spawns.Any(e => e.id == "e1")).Select(x => x.step);
            var e2 = res.Rows.Where(x => x.spawns.Any(e => e.id == "e2")).Select(x => x.step);
            Assert.Less(e1.Max(), e2.Min(), "the easier elite comes first");
            Assert.IsFalse(res.Warnings.Any(w => w.Contains("không xuất hiện")), string.Join("\n", res.Warnings));
            // pity steps (>= 80 %) all belong to the last chief
            var pity = res.Rows.Where(x => x.depth >= new ForestRules().ChiefPityFrom - 1e-4f && x.step < 30).ToList();
            Assert.IsTrue(pity.All(x => x.spawns.Any(e => e.id == "c2")),
                string.Join(" ", pity.Select(x => x.step + ":" + string.Join("/", x.spawns.Where(e => e.tier == ForestTier.Chief).Select(e => e.id)))));
        }

        [Test]
        public void M4_NewTierOdds_AreBelowTheOldOnes_AndNearlyOnlyNormalsEarly()
        {
            var res = Gen(out _, out _);
            foreach (var r in res.Rows.Where(r => r.step < 30))
            {
                Assert.LessOrEqual(r.eliteOdds, r.oldEliteOdds + 1e-6, $"step {r.step} elite");
                Assert.LessOrEqual(r.chiefOdds, r.oldChiefOdds + 1e-6, $"step {r.step} chief");
            }
            Assert.AreEqual(0f, res.Rows[3].eliteOdds + res.Rows[3].chiefOdds, 1e-6, "step 4 (13 %): normals only");
            Assert.Greater(res.Rows[28].eliteOdds, res.Rows[10].eliteOdds, "more elites deeper");
        }

        // ------------------------------------------------------------ M5 report

        [Test]
        public void M5_Csv_HasColumns_Markdown_HasSummaryAndOddsTables()
        {
            var res = Gen(out var roster, out _);
            var csv = ForestLevelGenerator.ToCsv(res.Rows);
            StringAssert.StartsWith("step,depth_pct,hero_lv,tier,id,level,weight,target_pct,predicted_pct,measured_pct,error,out_of_tolerance,locked", csv);
            var md = ForestLevelGenerator.ToMarkdown("T", Settings(), roster, res.Rows, new ForestRules(), res.Warnings);
            StringAssert.Contains("## Tóm tắt theo bậc", md);
            StringAssert.Contains("cũ (ForestRules) → mới", md);
            StringAssert.Contains("## Roster", md);
            var s = Settings();
            Assert.AreNotEqual(ForestLevelGenerator.InputHash(s, roster, "a"), ForestLevelGenerator.InputHash(s, roster, "b"));
            string h = ForestLevelGenerator.InputHash(s, roster, "a");
            res.Rows[0].locked = true;
            Assert.AreEqual(h, ForestLevelGenerator.InputHash(s, roster, "a"), "locks do not change the hash");
            s.normalHpScale = 0.5f;
            Assert.AreNotEqual(h, ForestLevelGenerator.InputHash(s, roster, "a"));
        }

        // ------------------------------------------------------------ M6 walk

        private ForestSpawnTable Table(out GenResult res)
        {
            res = Gen(out _, out _);
            return new ForestSpawnTable(res.Rows);
        }

        [Test]
        public void M6_WithTable_EveryFightComesFromThePoolOfItsStep()
        {
            var table = Table(out var res);
            var w = new ForestWalk(seed: 4) { Spawns = table };
            int fights = 0;
            for (int i = 0; i < 1000; i++)
            {
                if (w.Pending != null) w.FightEnded(false);      // losses: nothing becomes "met"
                if (w.Step >= 29) w.Step = 0;
                w.SpinsLeft = 1;
                var r = w.Roll();
                if (r.Event != ForestEvent.Monster) continue;
                fights++;
                Assert.IsNotNull(r.MonsterId, $"spin {i} step {r.Step} {r.Tier}");
                var row = res.Rows.First(x => x.step == r.Step);
                var e = row.spawns.FirstOrDefault(x => x.id == r.MonsterId && x.tier == r.Tier);
                Assert.IsNotNull(e, $"{r.MonsterId} {r.Tier} not in step {r.Step}");
                Assert.AreEqual(e.level, r.Level);
            }
            Assert.Greater(fights, 300);
        }

        [Test]
        public void M6_NormalFrequency_FollowsWeights()
        {
            var row = new ForestLevelRow { step = 1 };
            row.spawns.Add(new ForestSpawnEntry { id = "a", tier = ForestTier.Normal, level = 1, weight = 1 });
            row.spawns.Add(new ForestSpawnEntry { id = "b", tier = ForestTier.Normal, level = 2, weight = 3 });
            var t = new ForestSpawnTable(new List<ForestLevelRow> { row });
            var rng = new System.Random(3);
            int b = 0;
            for (int i = 0; i < 4000; i++) if (t.Pick(1, ForestTier.Normal, rng, null).Value.Id == "b") b++;
            Assert.AreEqual(0.75, b / 4000.0, 0.05);
        }

        [Test]
        public void M6_SameSeed_SameFights_AndBaseSeedReplaysAfterReload()
        {
            var table = Table(out _);
            string Run(ForestWalk w, int spins)
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < spins; i++)
                {
                    if (w.Pending != null) w.FightEnded(true);
                    if (w.Step >= 29) w.Step = 0;
                    w.SpinsLeft = 1;
                    var r = w.Roll();
                    sb.Append(r.Event).Append(r.Tier).Append(r.MonsterId).Append(r.Level).Append(';');
                }
                return sb.ToString();
            }
            Assert.AreEqual(Run(new ForestWalk(seed: 8) { Spawns = table }, 200), Run(new ForestWalk(seed: 8) { Spawns = table }, 200));
            // BaseSeed: spin n always draws from (seed, n), so a walk saved after 50 spins continues the same
            var full = Run(new ForestWalk(seed: 0) { Spawns = table, BaseSeed = 77 }, 100);
            var a = new ForestWalk(seed: 0) { Spawns = table, BaseSeed = 77 };
            string first = Run(a, 50);
            var b = new ForestWalk(seed: 12345) { Spawns = table, BaseSeed = 77, Spun = a.Spun, Step = a.Step, Pending = a.Pending, ChiefBeaten = a.ChiefBeaten };
            foreach (var id in a.Beaten) b.Beaten.Add(id);
            Assert.AreEqual(full, first + Run(b, 50));
        }

        [Test]
        public void M6_EliteChief_MetOncePerWalk_OnlyAWinCounts_EmptyTierDropsDown()
        {
            var row = new ForestLevelRow { step = 20, eliteOdds = 0f, chiefOdds = 1f };
            row.spawns.Add(new ForestSpawnEntry { id = "n", tier = ForestTier.Normal, level = 3 });
            row.spawns.Add(new ForestSpawnEntry { id = "e", tier = ForestTier.Elite, level = 10 });
            row.spawns.Add(new ForestSpawnEntry { id = "c", tier = ForestTier.Chief, level = 15 });
            var table = new ForestSpawnTable(new List<ForestLevelRow> { row });
            var rules = new ForestRules { WMonster = 1, WExp = 0, WStat = 0, WChest = 0 };
            var w = new ForestWalk(rules, 3) { Spawns = table, ChiefBeaten = true };

            ForestRoll Spin() { w.Step = 19; w.SpinsLeft = 1; return w.Roll(); }
            var r = Spin();
            Assert.AreEqual(ForestTier.Chief, r.Tier); Assert.AreEqual("c", r.MonsterId);
            w.FightEnded(false);                                    // lost: still met again
            r = Spin();
            Assert.AreEqual("c", r.MonsterId);
            w.FightEnded(true);                                     // won: never again
            Assert.IsTrue(w.Beaten.Contains("c"));
            r = Spin();
            Assert.AreEqual(ForestTier.Elite, r.Tier, "chief tier empty -> elite"); Assert.AreEqual("e", r.MonsterId); Assert.AreEqual(10, r.Level);
            w.FightEnded(true);
            for (int i = 0; i < 20; i++)
            {
                r = Spin();
                Assert.AreEqual(ForestTier.Normal, r.Tier, "elite tier empty too -> normal");
                Assert.AreEqual("n", r.MonsterId);
                w.FightEnded(true);
            }
        }

        [Test]
        public void M6_ChiefPity_AndKing_StillWorkWithATable()
        {
            var table = Table(out var res);
            for (int seed = 1; seed < 30; seed++)
            {
                var w = new ForestWalk(seed: seed) { Step = 24, SpinsLeft = 99, Spawns = table };
                var r = w.Roll();
                while (r.Event != ForestEvent.Monster && w.Step < 29) r = w.Roll();
                if (r.Event == ForestEvent.Monster && r.Tier != ForestTier.King)
                {
                    Assert.AreEqual(ForestTier.Chief, r.Tier, $"seed {seed}: pity");
                    Assert.AreEqual("c2", r.MonsterId);
                }
            }
            var k = new ForestWalk(seed: 2) { Step = 29, Spawns = table };
            k.Beaten.Add("k1");                                      // even listed, the king is met at the last step
            var kr = k.Roll();
            Assert.AreEqual(ForestTier.King, kr.Tier);
            Assert.AreEqual("k1", kr.MonsterId);
            Assert.AreEqual(res.Rows.Last().spawns[0].level, kr.Level);
        }

        [Test]
        public void M6_ChiefChest_CarriesTheFightLevel_WithATable()
        {
            var w = new ForestWalk();
            w.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = ForestTier.Chief, Level = 18, MonsterId = "c1" };
            w.FightEnded(true);
            Assert.AreEqual(18, w.Bag.ChestList.Last().Level);
            Assert.IsTrue(w.Beaten.Contains("c1"));
        }

        [Test]
        public void M6_Pending_RoundTripsThroughTheSaveText()
        {
            var p = new ForestRoll { Event = ForestEvent.Monster, Tier = ForestTier.Elite, Level = 12, Step = 17, MonsterId = "e26_ba_nam_co_thu" };
            var back = ForestWalk.DecodePending(ForestWalk.EncodePending(p)).Value;
            Assert.AreEqual(p.Tier, back.Tier); Assert.AreEqual(p.Level, back.Level); Assert.AreEqual(p.Step, back.Step); Assert.AreEqual(p.MonsterId, back.MonsterId);
            Assert.IsNull(ForestWalk.DecodePending(""));
            Assert.IsNull(ForestWalk.DecodePending("x|y"));
            var noId = ForestWalk.DecodePending(ForestWalk.EncodePending(new ForestRoll { Tier = ForestTier.Normal, Level = 3, Step = 2 })).Value;
            Assert.IsNull(noId.MonsterId);
            Assert.AreEqual("", ForestWalk.EncodePending(null));
        }

        // QA 2026-12-04: the old challenge measured for one table must not leak into another table's report.
        [Test]
        public void OldChallenge_IsKeptPerTable()
        {
            const string a = "ZzTestOldA", b = "ZzTestOldB";
            try
            {
                Assert.AreEqual("Map01", SlotFive.Editor.ForestLevelMenu.ReportName("Assets/SlotFive/Progression/Forest/LT_Map01.asset"));
                Assert.AreEqual("X", SlotFive.Editor.ForestLevelMenu.ReportName("Assets/Foo/LT_X.asset"));
                SlotFive.Editor.ForestLevelMenu.SetOldTable(a, "| old A |");
                Assert.AreEqual("| old A |", SlotFive.Editor.ForestLevelMenu.OldTableFor(a));
                Assert.IsNull(SlotFive.Editor.ForestLevelMenu.OldTableFor(b), "table B has no old challenge of its own");
                SlotFive.Editor.ForestLevelMenu.SetOldTable(a, null);
                Assert.IsNull(SlotFive.Editor.ForestLevelMenu.OldTableFor(a));
            }
            finally
            {
                SlotFive.Editor.ForestLevelMenu.SetOldTable(a, null);
                SlotFive.Editor.ForestLevelMenu.SetOldTable(b, null);
            }
        }

        // Compact progress card (art lead 2026-12-04): map tag + bar only, fits between the hero chip and the forest band.
        [Test]
        public void ForestCardCompact_FitsTagAndBar()
        {
            var card = SlotFiveLayout.ForestCardCompact;
            var bar = SlotFiveLayout.ForestProgBarCompact;
            Assert.Less(card.height, SlotFiveLayout.ForestCard.height, "card is shorter than before");
            Assert.GreaterOrEqual(card.height, 77f, "9-slice frame: 2 x 38.5 px border");
            Assert.LessOrEqual(card.yMax, SlotFiveLayout.ForestBand.y, "above the forest band");
            Assert.GreaterOrEqual(card.y + SlotFiveLayout.ForestCardTag.y, SlotFiveLayout.ForestHeroChip.yMax, "tag below the hero chip");
            Assert.GreaterOrEqual(bar.y, SlotFiveLayout.ForestCardTag.yMax, "bar under the map tag");
            Assert.LessOrEqual(bar.yMax, card.height - 22.5f, "bar clear of the bottom stud");
            Assert.LessOrEqual(bar.xMax, card.width);
        }

        // Forest event VFX (Docs/UI/forest-event-vfx/notes.md): only EXP and stats get motes, in prefab order Exp, Str, Agi, Vit.
        [Test]
        public void ForestMoteIndex_OnlyExpAndStats()
        {
            Assert.AreEqual(0, SlotFiveGame.ForestMoteIndex(new ForestRoll { Event = ForestEvent.Exp }));
            Assert.AreEqual(1, SlotFiveGame.ForestMoteIndex(new ForestRoll { Event = ForestEvent.Stat, Stat = (ForestStat)0 }));
            Assert.AreEqual(2, SlotFiveGame.ForestMoteIndex(new ForestRoll { Event = ForestEvent.Stat, Stat = (ForestStat)1 }));
            Assert.AreEqual(3, SlotFiveGame.ForestMoteIndex(new ForestRoll { Event = ForestEvent.Stat, Stat = (ForestStat)2 }));
            Assert.AreEqual(-1, SlotFiveGame.ForestMoteIndex(new ForestRoll { Event = ForestEvent.Monster }));
            Assert.AreEqual(-1, SlotFiveGame.ForestMoteIndex(new ForestRoll { Event = ForestEvent.Chest }));
        }
    }
}
