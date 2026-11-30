using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Level difficulty (Docs/SlotFive/brief_match3.md 12): LevelDef overrides, foe AI, runner.</summary>
    public class SlotFiveLevelTests
    {
        private readonly List<Object> _made = new List<Object>();

        private LevelDef NewLevel()
        {
            var d = ScriptableObject.CreateInstance<LevelDef>();
            _made.Add(d);
            return d;
        }

        [TearDown]
        public void CleanUp()
        {
            foreach (var o in _made) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private static string Fingerprint(Match3Battle b, Match3MoveAi foe, Match3MoveAi player = null, int cap = 300)
        {
            var sb = new System.Text.StringBuilder();
            for (int n = 0; n < cap && b.GetState().Status == BattleStatus.Playing; n++)
            {
                var side = b.GetState().Turn;
                var pick = side == Side.Player ? (player != null ? player.Choose(b) : b.ChooseMove()) : foe != null ? foe.Choose(b) : b.ChooseMove();
                var m = b.MakeMove(pick.Value.A, pick.Value.B);
                var s = b.GetState();
                sb.Append($"{side}{m.A}{m.B}:{s.Player.Hp}/{s.Player.Shield}/{s.Foe.Hp}/{s.Foe.Shield};");
            }
            return sb.ToString() + b.GetState().Status;
        }

        // ------------------------------------------------------------ null / empty level = today

        [Test]
        public void NullLevel_PlaysExactlyLikeNoLevel()
        {
            for (uint seed = 1; seed <= 5; seed++)
            {
                var plain = Fingerprint(new Match3Battle(seed, Brief()), null);
                Assert.IsNull(SlotFiveLevels.FoeAi(null, seed));
                var viaLevel = Fingerprint(SlotFiveLevels.CreateBattle(null, SlotFiveLevels.TuningOf(null, Brief()), seed), null);
                Assert.AreEqual(plain, viaLevel, $"seed {seed}");
            }
        }

        [Test]
        public void EmptyLevel_PlaysExactlyLikeNoLevel()
        {
            var empty = NewLevel();
            Assert.IsTrue(empty.FoeAiIsDefault);
            Assert.IsNull(empty.MakeSetup());
            Assert.IsNull(empty.FixedSeed);
            var o = new LevelRunOptions { Matches = 15 };
            Assert.AreEqual(LevelRunner.ToCsv(new[] { LevelRunner.Run(null, Brief(), o) }).Replace("(no level)", "x").Split('\n')[1].Split(',').Skip(3).ToArray(),
                LevelRunner.ToCsv(new[] { LevelRunner.Run(empty, Brief(), o) }).Split('\n')[1].Split(',').Skip(3).ToArray());
        }

        [Test]
        public void SlotFiveMatch_LoadLevelNull_SameMatchAsBefore()
        {
            var a = new SlotFiveMatch(Brief());
            var b = new SlotFiveMatch(Brief());
            b.LoadLevel(null);
            Assert.IsNull(b.Level);
            Assert.AreEqual(a.Seed, b.Seed);
            CollectionAssert.AreEqual(a.Grid, b.Grid);
            Assert.AreEqual(a.State.Player.MaxHp, b.State.Player.MaxHp);
            Assert.AreEqual(a.State.Foe.MaxHp, b.State.Foe.MaxHp);
        }

        // ------------------------------------------------------------ each override

        [Test]
        public void ApplyTo_OverridesOnlyTheTickedKeys()
        {
            var d = NewLevel();
            var off = d.ApplyTo(Brief());
            var brief = Brief();
            foreach (var f in typeof(SlotFiveTuning).GetFields())
                Assert.AreEqual(f.GetValue(brief), f.GetValue(off), $"{f.Name} changed by an empty level");

            d.playerMaxHp = new IntOpt(600); d.foeMaxHp = new IntOpt(300);
            d.wElement = new IntOpt(10); d.wBlade = new IntOpt(11); d.wHeal = new IntOpt(12); d.wShield = new IntOpt(13); d.wLucky = new IntOpt(0);
            d.cascadeStep = new FloatOpt(1.25f); d.powerMult = new IntOpt(3);
            d.extraTurnMatchLen = new IntOpt(5); d.extraTurnCascades = new IntOpt(4); d.extraTurnMax = new IntOpt(0);
            d.wHeal.use = false;   // a value with the tick off is ignored
            var t = d.ApplyTo(Brief());
            Assert.AreEqual(600, t.sfPlayerMaxHp); Assert.AreEqual(300, t.sfFoeMaxHp);
            Assert.AreEqual(10, t.sfWElement); Assert.AreEqual(11, t.sfWBlade); Assert.AreEqual(brief.sfWHeal, t.sfWHeal);
            Assert.AreEqual(13, t.sfWShield); Assert.AreEqual(0, t.sfWLucky);
            Assert.AreEqual(1.25f, t.sfCascadeStep); Assert.AreEqual(3, t.sfPowerMult);
            Assert.AreEqual(5, t.sfExtraTurnMatchLen); Assert.AreEqual(4, t.sfExtraTurnCascades); Assert.AreEqual(0, t.sfExtraTurnMax);
            Assert.AreEqual(450, brief.sfPlayerMaxHp, "the base tuning is not touched");
        }

        [Test]
        public void HpOverrides_ReachTheMatch()
        {
            var d = NewLevel();
            d.playerMaxHp = new IntOpt(700); d.foeMaxHp = new IntOpt(250);
            var m = new SlotFiveMatch(Brief());
            m.LoadLevel(d);
            Assert.AreEqual(700, m.State.Player.MaxHp); Assert.AreEqual(700, m.State.Player.Hp);
            Assert.AreEqual(250, m.State.Foe.MaxHp); Assert.AreEqual(250, m.DisplayHp(Side.Foe));
            Assert.AreSame(d, m.Level);
            m.NewMatch();
            Assert.AreEqual(250, m.State.Foe.MaxHp, "new matches keep the level");
        }

        [Test]
        public void ZeroWeight_IconNeverSpawns()
        {
            var d = NewLevel();
            d.wLucky = new IntOpt(0);
            var t = d.ApplyTo(Brief());
            for (uint seed = 1; seed <= 3; seed++)
            {
                var b = SlotFiveLevels.CreateBattle(d, t, seed);
                for (int n = 0; n < 40 && b.GetState().Status == BattleStatus.Playing; n++)
                {
                    Assert.IsFalse(b.GetGrid().Any(r => r.Contains(7)), "lucky on the board");
                    var p = b.ChooseMove();
                    b.MakeMove(p.Value.A, p.Value.B);
                }
            }
        }

        [Test]
        public void FoeMultipliers_ScaleOnlyTheFoesChains()
        {
            var plain = NewLevel();
            var strong = NewLevel();
            strong.foeDamageMult = 2; strong.foeHealMult = 2; strong.foeShieldMult = 2;
            int checkedChains = 0;
            for (uint seed = 1; seed <= 6; seed++)
            {
                foreach (var side in new[] { Side.Foe, Side.Player })
                {
                    var setup = new BattleSetup { Turn = side, Player = new FighterSetup { Hp = 200 }, Foe = new FighterSetup { Hp = 200 } };
                    var a = SlotFiveLevels.CreateBattle(plain, Brief(), seed, setup);
                    var b = SlotFiveLevels.CreateBattle(strong, Brief(), seed, setup);
                    var pick = a.ChooseMove().Value;
                    var ma = a.MakeMove(pick.A, pick.B);
                    var mb = b.MakeMove(pick.A, pick.B);
                    Assert.AreEqual(ma.Chains.Count, mb.Chains.Count);
                    for (int i = 0; i < ma.Chains.Count; i++)
                    {
                        int expect = side == Side.Foe && ma.Chains[i].Kind != Kind.None ? TurnTiming.JsRound(ma.Chains[i].Value * 2.0) : ma.Chains[i].Value;
                        Assert.AreEqual(expect, mb.Chains[i].Value, $"seed {seed} {side} chain {i}");
                        checkedChains++;
                    }
                }
            }
            Assert.Greater(checkedChains, 0);
        }

        [Test]
        public void FoeSkill_OneIsGreedy_ZeroIsRandomValidMoves()
        {
            var greedy = new Match3MoveAi(9, SlotFiveLevels.StreamFoeAi, 1, true);
            Assert.IsTrue(greedy.IsGreedy);
            var random = new Match3MoveAi(9, SlotFiveLevels.StreamFoeAi, 0, true);
            int differs = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var b = new Match3Battle(seed, Brief());
                Assert.AreEqual(b.ChooseMove(), greedy.Choose(b));
                var r = random.Choose(b).Value;
                Assert.IsTrue(b.IsValidSwap(r.A, r.B));
                if (!r.Equals(b.ChooseMove().Value)) differs++;
            }
            Assert.Greater(differs, 5, "skill 0 should rarely match the greedy pick");
        }

        [Test]
        public void FoeBlindToSpecials_PicksOnlyRunSwaps()
        {
            var blind = new Match3MoveAi(3, SlotFiveLevels.StreamFoeAi, 1, false);
            int specialsSeen = 0;
            for (uint seed = 1; seed <= 15; seed++)
            {
                var b = new Match3Battle(seed, Brief());
                for (int n = 0; n < 30 && b.GetState().Status == BattleStatus.Playing; n++)
                {
                    var pick = b.GetState().Turn == Side.Foe ? blind.Choose(b).Value : b.ChooseMove().Value;
                    if (b.GetState().Turn == Side.Foe)
                    {
                        if (b.GetTiers().Any(r => r.Any(t => t > 1))) specialsSeen++;
                        bool runSwap = Match3Rules.IsValidSwap(b.GetGrid(), null, pick.A, pick.B);
                        bool anyRunSwap = Match3Rules.FindMoves(b.GetGrid()).Count > 0;
                        Assert.IsTrue(runSwap || !anyRunSwap, "blind foe picked a combo-only swap");
                    }
                    b.MakeMove(pick.A, pick.B);
                }
            }
            Assert.Greater(specialsSeen, 0, "the test never had specials on the board");
        }

        [Test]
        public void SlotFiveMatch_FoeUsesTheLevelAi()
        {
            var d = NewLevel();
            d.foeSkill = 0;
            var m = new SlotFiveMatch(Brief());
            m.LoadLevel(d, 42, new BattleSetup { Turn = Side.Foe });
            var expectBattle = SlotFiveLevels.CreateBattle(d, d.ApplyTo(Brief()), 42, new BattleSetup { Turn = Side.Foe });
            var expect = SlotFiveLevels.FoeAi(d, 42).Choose(expectBattle).Value;
            for (int i = 0; i < 20000 && m.LastMove == null; i++) m.Tick(1);
            Assert.AreEqual(Side.Foe, m.LastSide);
            Assert.AreEqual(expect.A, m.LastMove.A);
            Assert.AreEqual(expect.B, m.LastMove.B);
        }

        // ------------------------------------------------------------ start: seed, board

        [Test]
        public void FixedSeed_EveryMatchStartsTheSame()
        {
            var d = NewLevel();
            d.seed = new IntOpt(1234);
            var m = new SlotFiveMatch(Brief());
            m.LoadLevel(d);
            Assert.AreEqual(1234u, m.Seed);
            var first = m.Grid;
            m.NewMatch();
            Assert.AreEqual(1234u, m.Seed);
            CollectionAssert.AreEqual(first, m.Grid);
        }

        [Test]
        public void StartBoard_LettersAndDigits()
        {
            var g = LevelDef.ParseBoard(new[] { "V4B HS6L", "1111111", "1111111", "1111111", "1111111", "1111111", "1111111" });
            CollectionAssert.AreEqual(new[] { 1, 4, 4, 5, 6, 6, 7 }, g[0]);
        }

        [Test]
        public void StartBoard_WithAMove_IsTheOpeningBoard()
        {
            var d = NewLevel();
            // Diagonal stripes have no run; (6,4) = V gives two moves at (5,3).
            d.startBoard = new[] { "VBHSVBH", "BHSVBHS", "HSVBHSV", "SVBHSVB", "VBHSVBV", "BHSVBHS", "HSVBHSV" };
            Assert.IsEmpty(d.Validate(Brief()));
            var m = new SlotFiveMatch(Brief());
            m.LoadLevel(d);
            CollectionAssert.AreEqual(LevelDef.ParseBoard(d.startBoard), m.Grid);
        }

        [Test]
        public void Validate_ReportsBrokenLevels()
        {
            var d = NewLevel();
            d.wLucky = new IntOpt(0); d.wShield = new IntOpt(0); d.wHeal = new IntOpt(0);
            Assert.IsTrue(d.Validate(Brief()).Any(e => e.Contains("icon")));
            var r = LevelRunner.Run(d, Brief(), new LevelRunOptions { Matches = 3 });
            Assert.AreEqual(0, r.Matches, "a broken level is reported, not played");
            Assert.IsNotEmpty(r.Problems);

            var e2 = NewLevel();
            e2.startBoard = new[] { "VVVSVBH", "BHSVBHS", "HSVBHSV", "SVBHSVB", "VBHSVBV", "BHSVBHS", "HSVBHSV" };
            Assert.IsTrue(e2.Validate(Brief()).Any(e => e.Contains("run")));
            e2.startBoard = new[] { "VBHSVBH", "BHSVBHS", "HSVBHSV", "SVBHSVB", "VBHSVBH", "BHSVBHS", "HSVBHSV" };
            Assert.IsTrue(e2.Validate(Brief()).Any(e => e.Contains("move")));
            e2.startBoard = new[] { "VBX" };
            Assert.IsNotEmpty(e2.Validate(Brief()));
        }

        // ------------------------------------------------------------ runner

        [Test]
        public void Runner_IsDeterministic()
        {
            var d = NewLevel();
            d.foeSkill = 0.5f; d.foeMaxHp = new IntOpt(350);
            var o = new LevelRunOptions { Matches = 12, SeedBase = 100, PlayerSkill = 0.8 };
            string a = LevelRunner.ToCsv(new[] { LevelRunner.Run(d, Brief(), o) });
            string b = LevelRunner.ToCsv(new[] { LevelRunner.Run(d, Brief(), o) });
            Assert.AreEqual(a, b);
            var r = LevelRunner.Run(d, Brief(), o);
            Assert.AreEqual(12, r.Wins + r.Losses + r.Unfinished);
            Assert.Greater(r.AvgMoves, 0);
            string other = LevelRunner.ToCsv(new[] { LevelRunner.Run(d, Brief(), new LevelRunOptions { Matches = 12, SeedBase = 500, PlayerSkill = 0.8 }) });
            Assert.AreNotEqual(a, other, "another seed range plays other matches");
            StringAssert.Contains("| 1 |", LevelRunner.ToMarkdown("T", new[] { r }, o));
        }

        [Test]
        public void Runner_EasierFoeWinsLess()
        {
            var easy = NewLevel();
            easy.foeSkill = 0; easy.foeSeesSpecials = false; easy.foeMaxHp = new IntOpt(250);
            var hard = NewLevel();
            hard.foeMaxHp = new IntOpt(700); hard.foeDamageMult = 1.5f;
            var o = new LevelRunOptions { Matches = 30 };
            Assert.Greater(LevelRunner.Run(easy, Brief(), o).WinRatePct, LevelRunner.Run(hard, Brief(), o).WinRatePct);
        }
    }
}
