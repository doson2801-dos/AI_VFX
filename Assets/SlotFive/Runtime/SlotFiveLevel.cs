using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Level difficulty (Docs/SlotFive/brief_match3.md section 12): one LevelDef asset per level, optional overrides on top
// of the global tuning, applied when a match starts. A null level is exactly the game without levels.
namespace SlotFive
{
    /// <summary>An optional int override: used only when <see cref="use"/> is on.</summary>
    [Serializable]
    public struct IntOpt
    {
        public bool use;
        public int value;
        public IntOpt(int v) { use = true; value = v; }
        public int Or(int fallback) => use ? value : fallback;
    }

    /// <summary>An optional float override: used only when <see cref="use"/> is on.</summary>
    [Serializable]
    public struct FloatOpt
    {
        public bool use;
        public float value;
        public FloatOpt(float v) { use = true; value = v; }
        public float Or(float fallback) => use ? value : fallback;
    }

    /// <summary>
    /// A move picker with a skill: each move, with chance Skill the greedy best move (<see cref="Match3Battle.ChooseMove(bool)"/>),
    /// otherwise a uniformly random valid move. Skill 1 with specials seen is exactly ChooseMove and draws no random number.
    /// </summary>
    public sealed class Match3MoveAi
    {
        public readonly double Skill;
        public readonly bool SeesSpecials;
        private readonly Rng _rng;

        public Match3MoveAi(uint seed, uint stream, double skill, bool seesSpecials)
        {
            Skill = Math.Max(0, Math.Min(1, skill));
            SeesSpecials = seesSpecials;
            _rng = new Rng(Rng.StreamSeed(seed, stream));
        }

        public bool IsGreedy => Skill >= 1 && SeesSpecials;

        public (Cell A, Cell B)? Choose(Match3Battle b)
        {
            if (IsGreedy) return b.ChooseMove();
            if (Skill < 1 && _rng.Next() >= Skill)
            {
                var moves = Match3Rules.FindMoves(b.GetGrid(), b.GetTiers());
                if (moves.Count > 0) return moves[_rng.Int(moves.Count)];
            }
            return b.ChooseMove(SeesSpecials);
        }
    }

    /// <summary>Builds a match of a level; shared by the scene flow (SlotFiveMatch) and the difficulty runner.</summary>
    public static class SlotFiveLevels
    {
        /// <summary>Rng streams of the move pickers (board = 2).</summary>
        public const uint StreamFoeAi = 5, StreamPlayerBot = 6;

        public static SlotFiveTuning TuningOf(LevelDef level, SlotFiveTuning baseTuning) =>
            level != null ? level.ApplyTo(baseTuning) : baseTuning.Clone();

        /// <summary>Battle of the level on this seed (setup = null: the level's start board, if any).</summary>
        public static Match3Battle CreateBattle(LevelDef level, SlotFiveTuning tuning, uint seed, BattleSetup setup = null)
        {
            var b = new Match3Battle(seed, tuning, setup ?? level?.MakeSetup());
            if (level != null)
            {
                b.FoeDamageMult = level.foeDamageMult;
                b.FoeHealMult = level.foeHealMult;
                b.FoeShieldMult = level.foeShieldMult;
            }
            return b;
        }

        /// <summary>The level's foe picker, or null when the foe is today's greedy foe.</summary>
        public static Match3MoveAi FoeAi(LevelDef level, uint seed) =>
            level == null || level.FoeAiIsDefault ? null : new Match3MoveAi(seed, StreamFoeAi, level.foeSkill, level.foeSeesSpecials);
    }

    // ------------------------------------------------------------ difficulty runner

    public sealed class LevelRunOptions
    {
        /// <summary>Bot matches per level.</summary>
        public int Matches = 200;
        /// <summary>Match i plays seed SeedBase + i (a level's fixed seed is ignored so the matches differ; its start board is kept).</summary>
        public uint SeedBase = 1;
        /// <summary>Player bot skill: 1 = always the hint (greedy) move, lower mixes in random moves.</summary>
        public double PlayerSkill = 1;
        /// <summary>A match still running after this many moves is cut and counted as unfinished.</summary>
        public int MaxMoves = 600;
    }

    public sealed class LevelRunResult
    {
        public string Name;
        public int TargetWinRatePct;
        public int Matches, Wins, Losses, Unfinished;
        public double WinRatePct => Matches > 0 ? 100.0 * Wins / Matches : 0;
        /// <summary>Moves per match (both sides).</summary>
        public double AvgMoves;
        public double AvgPlayerMoves;
        public double AvgExtraTurnsPlayer, AvgExtraTurnsFoe;
        /// <summary>% of moves that gave an extra turn.</summary>
        public double ExtraTurnPct;
        /// <summary>Player hp left in % of max, over the player's wins; foe hp left in % over the player's losses.</summary>
        public double PlayerHpLeftOnWinPct, FoeHpLeftOnLossPct;
        /// <summary>Hp left at the end in % of max, over every match.</summary>
        public double AvgPlayerHpPct, AvgFoeHpPct;
        public List<string> Problems = new List<string>();
    }

    /// <summary>
    /// Plays bot matches of a level in pure logic (no scene, no Tick): the player bot vs the level's foe. Deterministic:
    /// same level, tuning and options give the same numbers.
    /// </summary>
    public static class LevelRunner
    {
        public static LevelRunResult Run(LevelDef level, SlotFiveTuning baseTuning, LevelRunOptions o = null)
        {
            o = o ?? new LevelRunOptions();
            var tuning = SlotFiveLevels.TuningOf(level, baseTuning);
            var r = new LevelRunResult
            {
                Name = level == null ? "(no level)" : !string.IsNullOrEmpty(level.title) ? level.title : level.name,
                TargetWinRatePct = level != null ? level.targetWinRatePct : -1,
                Problems = level != null ? level.Validate(baseTuning) : new List<string>(),
            };
            if (r.Problems.Count > 0) return r;

            long moves = 0, playerMoves = 0, xPlayer = 0, xFoe = 0;
            double hpWin = 0, hpLoss = 0, hpP = 0, hpF = 0;
            for (int i = 0; i < o.Matches; i++)
            {
                uint seed = unchecked(o.SeedBase + (uint)i);
                var b = SlotFiveLevels.CreateBattle(level, tuning, seed);
                var foe = SlotFiveLevels.FoeAi(level, seed);
                var player = new Match3MoveAi(seed, SlotFiveLevels.StreamPlayerBot, o.PlayerSkill, true);
                int n = 0;
                while (b.GetState().Status == BattleStatus.Playing && n < o.MaxMoves)
                {
                    var side = b.GetState().Turn;
                    var pick = side == Side.Player ? player.Choose(b) : foe != null ? foe.Choose(b) : b.ChooseMove();
                    if (!pick.HasValue) break;
                    var m = b.MakeMove(pick.Value.A, pick.Value.B);
                    if (!m.Accepted) break;
                    n++;
                    if (side == Side.Player) playerMoves++;
                    if (m.ExtraTurn) { if (side == Side.Player) xPlayer++; else xFoe++; }
                }
                moves += n;
                var s = b.GetState();
                double pp = 100.0 * s.Player.Hp / s.Player.MaxHp, fp = 100.0 * s.Foe.Hp / s.Foe.MaxHp;
                hpP += pp;
                hpF += fp;
                if (s.Status == BattleStatus.Won) { r.Wins++; hpWin += pp; }
                else if (s.Status == BattleStatus.Lost) { r.Losses++; hpLoss += fp; }
                else r.Unfinished++;
            }
            r.Matches = o.Matches;
            double m0 = Math.Max(1, o.Matches);
            r.AvgMoves = moves / m0;
            r.AvgPlayerMoves = playerMoves / m0;
            r.AvgExtraTurnsPlayer = xPlayer / m0;
            r.AvgExtraTurnsFoe = xFoe / m0;
            r.ExtraTurnPct = moves > 0 ? 100.0 * (xPlayer + xFoe) / moves : 0;
            r.PlayerHpLeftOnWinPct = r.Wins > 0 ? hpWin / r.Wins : 0;
            r.FoeHpLeftOnLossPct = r.Losses > 0 ? hpLoss / r.Losses : 0;
            r.AvgPlayerHpPct = hpP / m0;
            r.AvgFoeHpPct = hpF / m0;
            return r;
        }

        public static List<LevelRunResult> RunSet(LevelSet set, SlotFiveTuning baseTuning, LevelRunOptions o = null) =>
            (set.levels ?? new LevelDef[0]).Where(l => l != null).Select(l => Run(l, baseTuning, o)).ToList();

        private static string F(double v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

        public static string ToCsv(IList<LevelRunResult> rs)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("level,name,target_win_pct,win_pct,wins,losses,unfinished,matches,avg_moves,avg_player_moves," +
                          "extra_turns_player,extra_turns_foe,extra_turn_pct,player_hp_left_on_win_pct,foe_hp_left_on_loss_pct,problems");
            for (int i = 0; i < rs.Count; i++)
            {
                var r = rs[i];
                sb.AppendLine(string.Join(",", i + 1, "\"" + r.Name.Replace("\"", "'") + "\"", r.TargetWinRatePct, F(r.WinRatePct), r.Wins, r.Losses,
                    r.Unfinished, r.Matches, F(r.AvgMoves), F(r.AvgPlayerMoves), F(r.AvgExtraTurnsPlayer), F(r.AvgExtraTurnsFoe),
                    F(r.ExtraTurnPct), F(r.PlayerHpLeftOnWinPct), F(r.FoeHpLeftOnLossPct), "\"" + string.Join("; ", r.Problems) + "\""));
            }
            return sb.ToString();
        }

        public static string ToMarkdown(string setName, IList<LevelRunResult> rs, LevelRunOptions o)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"# Độ khó: {setName}");
            sb.AppendLine();
            sb.AppendLine($"Bot người chơi (skill {F(o.PlayerSkill)}: 1 = luôn đi nước gợi ý) đấu máy của từng level, {o.Matches} trận / level, " +
                          $"seed {o.SeedBase}..{o.SeedBase + (uint)o.Matches - 1}, cắt ở {o.MaxMoves} nước. Tạo bởi **Slot Five → Levels → Measure Difficulty**.");
            sb.AppendLine();
            sb.AppendLine("| # | Level | Mục tiêu thắng | Thắng | Nước / trận | Nước người chơi | Thêm lượt người / máy | % nước thêm lượt | Máu còn khi thắng | Máu địch còn khi thua | Chưa xong |");
            sb.AppendLine("|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
            for (int i = 0; i < rs.Count; i++)
            {
                var r = rs[i];
                if (r.Problems.Count > 0)
                {
                    sb.AppendLine($"| {i + 1} | {r.Name} | {r.TargetWinRatePct}% | LỖI: {string.Join("; ", r.Problems)} | | | | | | | |");
                    continue;
                }
                sb.AppendLine($"| {i + 1} | {r.Name} | {r.TargetWinRatePct}% | **{F(r.WinRatePct)}%** | {F(r.AvgMoves)} | {F(r.AvgPlayerMoves)} | " +
                              $"{F(r.AvgExtraTurnsPlayer)} / {F(r.AvgExtraTurnsFoe)} | {F(r.ExtraTurnPct)}% | {F(r.PlayerHpLeftOnWinPct)}% | {F(r.FoeHpLeftOnLossPct)}% | {r.Unfinished} |");
            }
            return sb.ToString();
        }
    }
}
