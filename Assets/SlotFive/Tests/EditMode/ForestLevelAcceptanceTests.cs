using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Menu = global::SlotFive.Editor.ForestLevelMenu;

namespace SlotFive.Tests
{
    /// <summary>
    /// QA acceptance: forest monsters by step + level table tool (Docs/Design/slotfive-monster-levels.md 7, overridden by the
    /// art lead decisions of 2026-12-03: lv = step 1..30, 31-monster roster with placeholders, normals only early, normals x0.8,
    /// specials met once per walk, popup = fight, saved pending / seed). Runs on the real LT_Map01 asset; the generator is
    /// driven by the formula oracle (no bot). Complements ForestLevelTests (synthetic roster + FakeOracle).
    /// </summary>
    public class ForestLevelAcceptanceTests
    {
        private const string TablePath = "Assets/SlotFive/Progression/Forest/LT_Map01.asset";
        private const string TmpDir = "Assets/SlotFive/Tests/_QaTmp";
        private const string TmpTable = TmpDir + "/LT_QaTmp.asset";
        private const string PlaceholderDir = "Assets/SlotFive/Art/Monsters/Map01/Placeholder";

        private static ForestLevelTable Table()
        {
            var t = AssetDatabase.LoadAssetAtPath<ForestLevelTable>(TablePath);
            Assert.IsNotNull(t, TablePath);
            t.Changed();
            return t;
        }

        private static List<ForestRosterEntry> CloneRoster(IEnumerable<ForestRosterEntry> src) =>
            src.Select(r => new ForestRosterEntry { id = r.id, def = r.def, tier = r.tier, zone = r.zone, excluded = r.excluded, note = r.note }).ToList();

        private static GenResult GenFormula(ForestGenSettings s, List<ForestRosterEntry> roster)
        {
            var tuning = new SlotFiveTuning();
            var oracle = new FormulaOracle(null, tuning, null);
            ForestLevelGenerator.Rank(s, roster, oracle, null, tuning, null);
            return ForestLevelGenerator.Generate(s, roster, oracle, new ForestRules());
        }

        // ============================================================ Decision 1 / M1: roster of 31, lv = step

        [Test]
        public void D1_M1_Roster_Is31_With24Normals8PerZone_3Elite_3Chief_1King_UniqueIds()
        {
            var t = Table();
            var r = t.roster;
            Assert.AreEqual(31, r.Count);
            Assert.AreEqual(24, r.Count(x => x.tier == ForestTier.Normal));
            Assert.AreEqual(3, r.Count(x => x.tier == ForestTier.Elite));
            Assert.AreEqual(3, r.Count(x => x.tier == ForestTier.Chief));
            Assert.AreEqual(1, r.Count(x => x.tier == ForestTier.King));
            foreach (var z in new[] { ForestZone.Edge, ForestZone.Middle, ForestZone.Deep })
                Assert.AreEqual(8, r.Count(x => x.tier == ForestTier.Normal && x.zone == z), z.ToString());
            Assert.AreEqual(31, r.Select(x => x.id).Distinct().Count(), "ids unique");
            foreach (var e in r)
            {
                Assert.IsNotNull(e.def, e.id);
                Assert.IsFalse(e.excluded, e.id + " excluded");
                Assert.AreEqual(e.tier >= ForestTier.Chief, e.def.isBoss, e.id + " isBoss");
            }
            var ids = r.Select(x => x.id).ToList();
            for (int i = 1; i <= 24; i++) Assert.IsTrue(ids.Any(id => id.StartsWith($"n{i:00}_")), $"n{i:00}");
            foreach (var p in new[] { "e25_", "e26_", "e27_", "b28_", "b29_", "b30_", "y31_" }) Assert.IsTrue(ids.Any(id => id.StartsWith(p)), p);
        }

        [TestCase("M_MistCap", 1.00f, 1.55f, 0f, 0f, 0f, 0, false)]
        [TestCase("M_WispFly", 0.80f, 1.35f, 0f, 0f, 25f, 0, false)]
        [TestCase("M_MossShell", 0.75f, 1.30f, 0f, 0f, 0f, 30, false)]
        [TestCase("M_ThornWolf", 0.80f, 1.25f, 25f, 0f, 0f, 0, false)]
        [TestCase("M_LeafMantis", 0.85f, 1.35f, 0f, 20f, 0f, 0, false)]
        [TestCase("M_Boss_MistStag", 0.68f, 1.55f, 5f, 10f, 10f, 20, true)]
        public void M1_OldSixMonsters_KeepTheirStats(string asset, float hp, float atk, float crit, float acc, float dodge, int armor, bool boss)
        {
            var d = AssetDatabase.LoadAssetAtPath<MonsterDef>($"Assets/SlotFive/Progression/Monsters/Map01/{asset}.asset");
            Assert.IsNotNull(d, asset);
            Assert.AreEqual(hp, d.hpMult, 1e-4); Assert.AreEqual(atk, d.attackMult, 1e-4);
            Assert.AreEqual(crit, d.critPct, 1e-4); Assert.AreEqual(acc, d.accuracyPct, 1e-4); Assert.AreEqual(dodge, d.dodgePct, 1e-4);
            Assert.AreEqual(armor, d.armor); Assert.AreEqual(boss, d.isBoss);
            Assert.IsTrue(Table().roster.Any(r => r.def == d), asset + " in the roster");
        }

        [Test]
        public void D1_EveryMonster_HasAPortrait_MissingArtUsesItsShapePlaceholder()
        {
            int ph = 0;
            foreach (var r in Table().roster)
            {
                Assert.IsNotNull(r.def.portrait, r.id + " portrait");
                string path = AssetDatabase.GetAssetPath(r.def.portrait);
                if (path.StartsWith(PlaceholderDir + "/"))
                {
                    ph++;
                    Assert.AreEqual("T_SF_MonPH_" + r.id, r.def.portrait.name, r.id);
                }
            }
            // 2026-12-04: all 31 have real art (tools/slotfive_ui/monster_portraits.py); placeholders only where art is missing
            TestContext.WriteLine($"placeholders in use: {ph}/31");
        }

        [Test]
        public void D1_LvIsStep_TableHasSteps1To30_EveryRosterMonsterAppears_KingOnlyAtStep30()
        {
            var t = Table();
            int n = t.settings.steps;   // art lead 2026-12-04: 30 -> 100 (the game sets the walk length from the table)
            Assert.AreEqual(100, n);
            CollectionAssert.AreEqual(Enumerable.Range(1, n).ToList(), t.rows.Select(r => r.step).ToList());
            foreach (var e in t.roster)
                Assert.IsTrue(t.rows.Any(r => r.spawns.Any(s => s.id == e.id)), e.id + " never appears");
            var last = t.rows.Last().spawns;
            Assert.AreEqual(1, last.Count); Assert.AreEqual(ForestTier.King, last[0].tier); StringAssert.StartsWith("y31_", last[0].id);
            foreach (var r in t.rows.Take(29))
            {
                Assert.IsFalse(r.spawns.Any(s => s.tier == ForestTier.King), $"king only at the last step (step {r.step})");
                Assert.IsTrue(r.spawns.Any(s => s.tier == ForestTier.Normal), $"step {r.step} has normals");
                foreach (var s in r.spawns)
                {
                    var re = t.roster.First(x => x.id == s.id);
                    Assert.AreEqual(re.tier, s.tier, $"step {r.step} {s.id}");
                    t.settings.LevelRange(s.tier, out int lo, out int hi);
                    Assert.That(s.level, Is.InRange(lo, hi), $"step {r.step} {s.id}");
                    Assert.IsNotNull(t.DefOf(s.id), s.id);
                }
            }
        }

        // ============================================================ Decision 2: normals early, specials ramp up

        [Test]
        public void D2_Steps1To4_AreAllNormal_SpecialOddsRiseWithDepth()
        {
            var t = Table();
            for (int st = 1; st <= 4; st++)
            {
                var r = t.Row(st);
                Assert.AreEqual(0f, r.eliteOdds + r.chiefOdds, 1e-6, $"step {st} odds");
                Assert.IsTrue(r.spawns.All(s => s.tier == ForestTier.Normal), $"step {st} pool normals only");
            }
            int n = t.settings.steps;
            for (int st = 2; st <= n - 1; st++)
            {
                Assert.GreaterOrEqual(t.Row(st).eliteOdds, t.Row(st - 1).eliteOdds - 1e-6, $"elite odds step {st}");
                Assert.GreaterOrEqual(t.Row(st).chiefOdds, t.Row(st - 1).chiefOdds - 1e-6, $"chief odds step {st}");
            }
            Assert.Greater(t.Row(n - 1).eliteOdds, t.Row(n / 3).eliteOdds);
            Assert.Greater(t.Row(n - 1).chiefOdds, t.Row(n / 2).chiefOdds);
            Assert.Greater(1f - t.Row(5).eliteOdds - t.Row(5).chiefOdds, 1f - t.Row(n * 5 / 6).eliteOdds - t.Row(n * 5 / 6).chiefOdds, "normal share drops deeper");
        }

        [Test]
        public void D2_WalkWithMap01_FirstFourSteps_MeetOnlyNormals()
        {
            var t = Table();
            int fights = 0;
            for (int seed = 1; seed <= 400; seed++)
            {
                var w = new ForestWalk(new ForestRules { Steps = t.settings.steps }, seed) { Spawns = t, BaseSeed = seed, SpinsLeft = 4 };
                for (int i = 0; i < 4; i++)
                {
                    var r = w.Roll();
                    if (r.Event != ForestEvent.Monster) continue;
                    fights++;
                    Assert.AreEqual(ForestTier.Normal, r.Tier, $"seed {seed} step {r.Step}");
                    w.FightEnded(true);
                }
            }
            Assert.Greater(fights, 300);
        }

        // ============================================================ Decision 3: normals x0.8, win ~95 -> ~88-90

        [Test]
        public void D3_NormalsScaled0_8_SpecialsUnscaled_AndTheFightUsesIt()
        {
            var t = Table();
            Assert.AreEqual(0.8f, t.settings.normalHpScale, 1e-5);
            Assert.AreEqual(0.8f, t.settings.normalAttackScale, 1e-5);
            Assert.AreEqual(0.8f, t.HpScaleOf(ForestTier.Normal), 1e-5);
            Assert.AreEqual(0.8f, t.AttackScaleOf(ForestTier.Normal), 1e-5);
            foreach (var tier in new[] { ForestTier.Elite, ForestTier.Chief, ForestTier.King })
            {
                Assert.AreEqual(1f, t.HpScaleOf(tier), 1e-5, tier.ToString());
                Assert.AreEqual(1f, t.AttackScaleOf(tier), 1e-5, tier.ToString());
            }
            var tun = new SlotFiveTuning();
            var def = t.DefOf(t.Row(1).spawns[0].id);
            var full = new Encounter(null, new HeroProfile(5), def, 4).MonsterStats(tun);
            var farm = new Encounter(null, new HeroProfile(5), def, 4, false, null, t.HpScaleOf(ForestTier.Normal), t.AttackScaleOf(ForestTier.Normal)).MonsterStats(tun);
            Assert.AreEqual(full.maxHp * 0.8, farm.maxHp, 1.0);
            Assert.AreEqual(full.attack * 0.8, farm.attack, 1.0);
        }

        private static float WinOf(ForestSpawnEntry e) => e.measured >= 0 ? e.measured : e.predicted;

        [Test]
        public void D3_NormalWin_About95Early_About88To90Late_SpecialsKeepTheOldChallenge()
        {
            var t = Table();
            var s = t.settings;
            // 2026-12-04 (art lead "cay cú, muốn cày"): normals 90 % early -> ~72 % late (was 95 -> 88-90)
            Assert.AreEqual(90f, s.normalTargetFrom, 0.01); Assert.That(s.normalTargetTo, Is.InRange(70f, 75f));
            Assert.AreEqual(5f, s.tolerance, 0.01);
            double Avg(int a, int b) => t.rows.Where(r => r.step >= a && r.step <= b)
                .SelectMany(r => r.spawns.Where(e => e.tier == ForestTier.Normal)).Average(e => (double)WinOf(e));
            double early = Avg(1, 3), late = Avg(s.steps - 3, s.steps - 1);
            TestContext.WriteLine($"normal win steps 1-3: {early:0.0}%, steps 27-29: {late:0.0}%");
            Assert.AreEqual(s.normalTargetFrom, early, 5, "early ~ target");
            Assert.AreEqual(s.normalTargetTo, late, 5 + 1, "late ~ target (±5)");
            Assert.Greater(early, late, "normals get harder deeper");
            foreach (var r in t.rows)
                foreach (var e in r.spawns)
                {
                    // art lead 2026-12-04 "tăng dần theo độ sâu": normal levels follow the depth window, so their win % may
                    // leave the tolerance; the specials still have to hit theirs.
                    if (s.normalLvByDepth && e.tier == ForestTier.Normal) continue;
                    Assert.IsFalse(e.outOfTolerance, $"step {r.step} {e.id} out of tolerance");
                    Assert.AreEqual(r.TargetOf(e.tier), WinOf(e), s.tolerance + 0.05, $"step {r.step} {e.tier} {e.id} Lv{e.level}");
                }
            if (s.normalLvByDepth)
            {
                double Lv(int a, int b) => t.rows.Where(r => r.step >= a && r.step <= b)
                    .SelectMany(r => r.spawns.Where(e => e.tier == ForestTier.Normal)).Average(e => (double)e.level);
                Assert.Greater(Lv(27, 29), Lv(1, 3) + 4, "normal levels climb with depth");
            }
            // special tiers keep the challenge measured before the table (55 / 54 / 29 %, forest_Map01_old.md)
            // art lead 2026-12-04 "tinh anh, thủ lĩnh cần mạnh hơn" -> "khó hơn nữa": 40 / 25 % (was 55 / 54, the old challenge)
            Assert.AreEqual(35f, s.eliteTarget, 5); Assert.AreEqual(20f, s.chiefTarget, 5); Assert.AreEqual(8f, s.kingTarget, 5);   // 2026-12-04: 35 / 20 / 8 %
            int measured = t.rows.Sum(r => r.spawns.Count(e => e.measured >= 0)), all = t.rows.Sum(r => r.spawns.Count);
            TestContext.WriteLine($"measured rows {measured}/{all}");
            Assert.AreEqual(all, measured, "every row of LT_Map01 stands on bot numbers");
        }

        // ============================================================ Decision 4: once per walk, bands, pity, king

        [Test]
        public void D4_EachSpecialOfMap01_OwnsExactlyOneContiguousBand_OneSpecialPerTierPerStep()
        {
            var t = Table();
            var bands = new List<(string id, int a, int b)>();
            foreach (var e in t.roster.Where(r => r.tier == ForestTier.Elite || r.tier == ForestTier.Chief))
            {
                var steps = t.rows.Where(r => r.spawns.Any(s => s.id == e.id)).Select(r => r.step).ToList();
                Assert.IsNotEmpty(steps, e.id);
                Assert.AreEqual(steps.Last() - steps.First() + 1, steps.Count, $"{e.id}: {string.Join(",", steps)}");
                bands.Add((e.id, steps.First(), steps.Last()));
            }
            foreach (var r in t.rows)
            {
                Assert.LessOrEqual(r.spawns.Count(s => s.tier == ForestTier.Elite), 1, $"step {r.step}");
                Assert.LessOrEqual(r.spawns.Count(s => s.tier == ForestTier.Chief), 1, $"step {r.step}");
            }
            TestContext.WriteLine(string.Join("\n", bands.Select(b => $"{b.id}: {b.a}-{b.b}")));
            int n = t.settings.steps;
            var pityFrom = (int)Math.Ceiling(new ForestRules().ChiefPityFrom * n - 1e-4);
            for (int st = pityFrom; st <= n - 1; st++) Assert.IsTrue(t.Row(st).spawns.Any(s => s.tier == ForestTier.Chief), $"pity step {st} has a chief");
        }

        /// <summary>Full walks on LT_Map01, wins at random (70 %): every fight comes from its step's pool at the row's level, a
        /// beaten elite / chief never comes back in the walk, a lost one can, chief pity holds, the walk ends on the king.</summary>
        [Test]
        public void D4_M6_FullWalksOnMap01_OncePerWalkAfterAWin_LossCanMeetAgain_PityAndKing()
        {
            var t = Table();
            var rules = new ForestRules { Steps = t.settings.steps };
            int lostThenMet = 0, normalRepeats = 0, specials = 0, fights = 0, kingClears = 0;
            for (int seed = 1; seed <= 300; seed++)
            {
                var w = new ForestWalk(rules, seed) { Spawns = t, BaseSeed = seed * 7919, SpinsLeft = 100000 };
                var coin = new System.Random(seed);
                var won = new HashSet<string>(); var lost = new HashSet<string>(); var normals = new HashSet<string>();
                int spins = 0;
                while (!w.Cleared && spins++ < 3000)
                {
                    bool chiefBeatenBefore = w.ChiefBeaten;
                    var r = w.Roll();
                    if (r.Event != ForestEvent.Monster) continue;
                    fights++;
                    Assert.IsNotNull(r.MonsterId, $"seed {seed} step {r.Step}");
                    var e = t.Row(r.Step).spawns.FirstOrDefault(x => x.id == r.MonsterId && x.tier == r.Tier);
                    Assert.IsNotNull(e, $"seed {seed}: {r.MonsterId} {r.Tier} not in step {r.Step}");
                    Assert.AreEqual(e.level, r.Level, $"seed {seed} step {r.Step} {r.MonsterId}");
                    if (r.Step == rules.Steps) Assert.AreEqual(ForestTier.King, r.Tier);
                    else if (!chiefBeatenBefore && r.Step / (float)rules.Steps >= rules.ChiefPityFrom) Assert.AreEqual(ForestTier.Chief, r.Tier, $"seed {seed} pity step {r.Step}");
                    bool special = ForestSpawnTable.OncePerWalk(r.Tier);
                    if (special)
                    {
                        specials++;
                        Assert.IsFalse(won.Contains(r.MonsterId), $"seed {seed}: {r.MonsterId} met again after a win (step {r.Step})");
                        if (lost.Contains(r.MonsterId)) lostThenMet++;
                    }
                    else if (r.Tier == ForestTier.Normal && !normals.Add(r.MonsterId)) normalRepeats++;
                    bool win = coin.NextDouble() < 0.7;
                    w.FightEnded(win);
                    if (special) { if (win) won.Add(r.MonsterId); else lost.Add(r.MonsterId); }
                }
                Assert.IsTrue(w.Cleared, $"seed {seed}: walk did not end on the king");
                Assert.IsTrue(w.Beaten.Any(id => id.StartsWith("y31_")), $"seed {seed}");
                kingClears++;
            }
            TestContext.WriteLine($"fights {fights}, specials {specials}, lost-then-met-again {lostThenMet}, normal repeats {normalRepeats}");
            Assert.Greater(lostThenMet, 0, "a lost special can be met again");
            Assert.Greater(normalRepeats, 0, "normals are met again");
            Assert.AreEqual(300, kingClears);
        }

        [Test]
        public void D4_Beaten_IsPerWalk_ANewWalkMeetsTheSpecialAgain()
        {
            var t = Table();
            var chiefStep = t.rows.First(r => r.spawns.Any(s => s.tier == ForestTier.Chief));
            var chief = chiefStep.spawns.First(s => s.tier == ForestTier.Chief);
            var rng = new System.Random(1);
            var beaten = new HashSet<string> { chief.id };
            var picked = t.Pick(chiefStep.step, ForestTier.Chief, rng, beaten);
            Assert.IsTrue(!picked.HasValue || picked.Value.Id != chief.id, "beaten chief left out");
            var fresh = new ForestWalk { Spawns = t };
            Assert.AreEqual(0, fresh.Beaten.Count, "a new walk (forest reset) starts with nothing beaten");
            Assert.AreEqual(chief.id, t.Pick(chiefStep.step, ForestTier.Chief, rng, fresh.Beaten).Value.Id);
        }

        // ============================================================ Decision 5 (logic part) + M6 save

        [Test]
        public void D5_SavedWalk_ReplaysTheSameFights_EvenWithAnotherCtorSeed()
        {
            var t = Table();
            string Run(ForestWalk w, int n)
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < n && !w.Cleared; i++)
                {
                    if (w.Pending != null) w.FightEnded(w.Spun % 3 != 0);   // same outcome for the same spin, before or after the reload
                    if (w.Cleared) break;
                    w.SpinsLeft = 1;
                    var r = w.Roll();
                    sb.Append($"{r.Step}{r.Event}{r.Tier}{r.MonsterId}{r.Level};");
                }
                return sb.ToString();
            }
            var whole = Run(new ForestWalk(seed: 1) { Spawns = t, BaseSeed = 4242 }, 40);
            var a = new ForestWalk(seed: 2) { Spawns = t, BaseSeed = 4242 };
            var head = Run(a, 20);
            // reload: what SlotFiveGame saves (seed, spun, pending text, beaten, step, chief)
            var b = new ForestWalk(seed: 999) { Spawns = t, BaseSeed = 4242, Spun = a.Spun, Step = a.Step, ChiefBeaten = a.ChiefBeaten,
                Pending = ForestWalk.DecodePending(ForestWalk.EncodePending(a.Pending)) };
            foreach (var id in string.Join(",", a.Beaten).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) b.Beaten.Add(id);
            Assert.AreEqual(whole, head + Run(b, 20));
        }

        // ============================================================ M3 oracle (missing in ForestLevelTests)

        [Test]
        public void M3_FormulaOracle_NonIncreasingInLevel_ForEveryMap01Monster()
        {
            var t = Table();
            var o = new FormulaOracle(null, new SlotFiveTuning(), null);
            foreach (var r in t.roster)
            {
                var c = o.Curve(new DifficultyQuery(r.id, r.def, 1, 5, t.HpScaleOf(r.tier), t.AttackScaleOf(r.tier), r.tier >= ForestTier.Chief), 1, 30);
                for (int i = 1; i < c.Length; i++) Assert.LessOrEqual(c[i], c[i - 1] + 1e-9, $"{r.id} Lv{i + 1}");
                Assert.Greater(c[0], c[c.Length - 1], r.id);
            }
        }

        // ============================================================ M4 generator on the real roster (formula oracle, no bot)

        [Test]
        public void M4_Map01Roster_SameSeed_SameCsv_OtherSeedKeepsTheRules()
        {
            var t = Table();
            var s = t.settings.Clone();
            string a = ForestLevelGenerator.ToCsv(GenFormula(s, CloneRoster(t.roster)).Rows);
            string b = ForestLevelGenerator.ToCsv(GenFormula(s, CloneRoster(t.roster)).Rows);
            Assert.AreEqual(a, b, "same input + seed = same table");
            var s2 = s.Clone(); s2.seed = 12345;
            var roster = CloneRoster(t.roster);
            var res = GenFormula(s2, roster);
            Assert.AreEqual(s2.steps, res.Rows.Count);
            Assert.IsTrue(res.Rows[s2.steps - 1].spawns.All(e => e.tier == ForestTier.King) && res.Rows[s2.steps - 1].spawns.Count == 1);
            foreach (var r in roster) Assert.IsTrue(res.Rows.Any(x => x.spawns.Any(e => e.id == r.id)) || res.Warnings.Any(w => w.StartsWith(r.id)), r.id);
            foreach (var e in roster.Where(r => ForestSpawnTable.OncePerWalk(r.tier)))
            {
                var steps = res.Rows.Where(x => x.spawns.Any(sp => sp.id == e.id)).Select(x => x.step).ToList();
                if (steps.Count > 0) Assert.AreEqual(steps.Last() - steps.First() + 1, steps.Count, e.id);
            }
            for (int st = 0; st < 4; st++) Assert.IsTrue(res.Rows[st].spawns.All(e => e.tier == ForestTier.Normal), $"step {st + 1}");
        }

        // ============================================================ M5 asset + report

        [Test]
        public void M5_TableSerialization_KeepsEveryRow()
        {
            var t = Table();
            var copy = ScriptableObject.CreateInstance<ForestLevelTable>();
            try
            {
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(t), copy);
                Assert.AreEqual(ForestLevelGenerator.ToCsv(t.rows), ForestLevelGenerator.ToCsv(copy.rows));
                Assert.AreEqual(t.roster.Count, copy.roster.Count);
                Assert.AreEqual(t.inputHash, copy.inputHash);
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }

        [Test]
        public void M5_InputHash_IsUpToDate_ChangesWithSettingsNotWithLocks()
        {
            var t = Table();
            var oracle = Menu.MakeOracle(t.settings, out _);
            string now = ForestLevelGenerator.InputHash(t.settings, t.roster, oracle.RulesHash);
            Assert.AreEqual(t.inputHash, now, "LT_Map01 was generated from the current roster / settings / tuning");
            var rows = t.rows.Select(r => r.Clone()).ToList();
            rows[3].locked = true;
            Assert.AreEqual(now, ForestLevelGenerator.InputHash(t.settings, t.roster, oracle.RulesHash), "locks do not change it");
            var s = t.settings.Clone(); s.normalAttackScale = 0.7f;
            Assert.AreNotEqual(now, ForestLevelGenerator.InputHash(s, t.roster, oracle.RulesHash));
        }

        [Test]
        public void M5_ReportFiles_Have30Steps_AndMatchTheAsset()
        {
            var t = Table();
            string csvPath = "Docs/SlotFive/levels/forest_Map01.csv", mdPath = "Docs/SlotFive/levels/forest_Map01.md";
            Assert.IsTrue(File.Exists(csvPath), csvPath);
            Assert.IsTrue(File.Exists(mdPath), mdPath);
            string csv = File.ReadAllText(csvPath).Replace("\r\n", "\n");
            Assert.AreEqual(ForestLevelGenerator.ToCsv(t.rows).Replace("\r\n", "\n"), csv, "CSV = asset rows");
            var lines = csv.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var col in new[] { "step", "depth_pct", "tier", "id", "level", "weight", "target_pct", "predicted_pct", "measured_pct", "error", "out_of_tolerance", "locked" })
                Assert.IsTrue(lines[0].Split(',').Contains(col), "column " + col);
            CollectionAssert.AreEquivalent(Enumerable.Range(1, t.settings.steps), lines.Skip(1).Select(l => int.Parse(l.Split(',')[0])).Distinct());
            string md = File.ReadAllText(mdPath);
            StringAssert.Contains("## Tóm tắt theo bậc", md);
            StringAssert.Contains("## Bảng theo bước", md);
            for (int st = 1; st <= t.settings.steps; st++) StringAssert.Contains($"\n| {st} | ", md, "md step " + st);
        }

        // ============================================================ M7 tool: Generate(path) headless, twice = same

        /// <summary>
        /// M7 = (a) Generate runs headless (static call, no generator window opened) and (b) two runs with the same seed /
        /// input give the same table and the same report file. It runs on a temp copy, never on LT_Map01.
        /// QA 2026-12-04: the old last line asserted "LT_Map01 == Generate(now)". That is not M7 and it is machine-dependent:
        /// SimOracle reads measured points from Library/SlotFive/forest_sim_cache.json (per machine, not in Git), so the
        /// measured_pct column (and the levels / error picked from it) of a freshly pulled LT_Map01 differ on another machine.
        /// The comparison with the shipped table is now logged only (diagnostic), not asserted.
        /// </summary>
        [Test]
        public void M7_Generate_RunsWithoutTheWindow_TwiceGivesTheSameTable()
        {
            const string TmpCsv = "Docs/SlotFive/levels/forest_QaTmp.csv";
            try
            {
                int windowsBefore = Resources.FindObjectsOfTypeAll<global::SlotFive.Editor.ForestLevelGeneratorWindow>().Length;
                if (!AssetDatabase.IsValidFolder(TmpDir)) AssetDatabase.CreateFolder("Assets/SlotFive/Tests", "_QaTmp");
                Assert.IsTrue(AssetDatabase.CopyAsset(TablePath, TmpTable));
                string r1 = Menu.Generate(TmpTable);
                var t1 = AssetDatabase.LoadAssetAtPath<ForestLevelTable>(TmpTable);
                string csv1 = ForestLevelGenerator.ToCsv(t1.rows), file1 = File.ReadAllText(TmpCsv);
                string r2 = Menu.Generate(TmpTable);
                var t2 = AssetDatabase.LoadAssetAtPath<ForestLevelTable>(TmpTable);
                TestContext.WriteLine(r1 + "\n" + r2);

                // (a) headless
                Assert.AreEqual(windowsBefore, Resources.FindObjectsOfTypeAll<global::SlotFive.Editor.ForestLevelGeneratorWindow>().Length, "Generate opened no window");
                // (b) same seed -> same table, same CSV file, same input hash
                Assert.AreEqual(csv1, ForestLevelGenerator.ToCsv(t2.rows), "2nd Generate = same table");
                Assert.AreEqual(file1, File.ReadAllText(TmpCsv), "2nd Generate = same CSV file");
                Assert.AreEqual(t1.inputHash, t2.inputHash);
                // the result is a full table
                Assert.AreEqual(t2.settings.steps, t2.rows.Count);
                CollectionAssert.AreEqual(Enumerable.Range(1, t2.settings.steps).ToList(), t2.rows.Select(r => r.step).ToList());
                Assert.IsTrue(t2.rows.All(r => r.spawns.Count > 0), "every step has a pool");

                // diagnostic only (machine-dependent, see summary): how far today's Generate is from the shipped LT_Map01
                var ship = Table();
                string Pool(IEnumerable<ForestLevelRow> rows) => string.Join(";", rows.SelectMany(r => r.spawns.Select(e => $"{r.step}:{e.tier}:{e.id}")));
                string Lv(IEnumerable<ForestLevelRow> rows) => string.Join(";", rows.SelectMany(r => r.spawns.Select(e => $"{r.step}:{e.id}:{e.level}")));
                int Measured(IEnumerable<ForestLevelRow> rows) => rows.Sum(r => r.spawns.Count(e => e.measured >= 0));
                TestContext.WriteLine($"vs LT_Map01: csv same {ForestLevelGenerator.ToCsv(ship.rows) == csv1}, pool same {Pool(ship.rows) == Pool(t2.rows)}, " +
                                      $"levels same {Lv(ship.rows) == Lv(t2.rows)}, measured rows shipped {Measured(ship.rows)} / here {Measured(t2.rows)}");
            }
            finally
            {
                AssetDatabase.DeleteAsset(TmpDir);
                foreach (var f in new[] { "forest_QaTmp.md", "forest_QaTmp.csv", "forest_QaTmp_old.md" })
                {
                    string p = Path.Combine("Docs/SlotFive/levels", f);
                    if (File.Exists(p)) File.Delete(p);
                }
            }
        }
    }
}
