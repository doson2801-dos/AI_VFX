using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Hero / monster levels, difficulty bands by level gap, maps with a final boss (Docs/SlotFive/brief_match3.md 13).
// Pure logic; the data lives in ProgressionDef / MonsterDef / MapDef assets.
namespace SlotFive
{
    /// <summary>
    /// Base stats of a fighter (art lead 2026-11-30, brief_match3 14): hp, mp, attack, crit rate, accuracy, dodge rate,
    /// armor. Heal and shield are gameplay (icons), not stats. Attack 100 = the global tuning's damage values.
    /// </summary>
    [Serializable]
    public struct FighterStats
    {
        public int maxHp;
        public int maxMp;
        [Tooltip("Damage values x attack / 100.")]
        public int attack;
        [Tooltip("Chance per hit to deal sfCritMult damage, %.")]
        public float critPct;
        [Tooltip("Cancels that many points of the target's dodge, %.")]
        public float accuracyPct;
        [Tooltip("Chance per incoming hit to take nothing, %, minus the attacker's accuracy.")]
        public float dodgePct;
        [Tooltip("Incoming damage x (1 - armor / (armor + 100)).")]
        public int armor;
        /// <summary>Heal / shield values follow the level hp curve (hidden, so heal keeps its share of max hp at any level).</summary>
        public float levelScale;

        public override string ToString() => string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "hp {0} mp {1} atk {2} crit {3:0.#}% acc {4:0.#}% dodge {5:0.#}% armor {6}", maxHp, maxMp, attack, critPct, accuracyPct, dodgePct, armor);

        /// <summary>The battle numbers of these stats.</summary>
        public void ApplyTo(SideCombat c)
        {
            c.DamageMult = attack / 100.0;
            c.HealMult = c.ShieldMult = levelScale > 0 ? levelScale : 1;
            c.CritPct = critPct;
            c.AccuracyPct = accuracyPct;
            c.DodgePct = dodgePct;
            c.Armor = armor;
        }
    }

    /// <summary>Bonus on top of the hero's level stats (equipment, later). Percent fields: 10 = +10 %; the others add.</summary>
    [Serializable]
    public struct StatBonus
    {
        public int hp;
        public float hpPct;
        public int mp;
        public int attack;
        public float attackPct;
        public float critPct;
        public float accuracyPct;
        public float dodgePct;
        public int armor;

        public static StatBonus operator +(StatBonus a, StatBonus b) => new StatBonus
        {
            hp = a.hp + b.hp, hpPct = a.hpPct + b.hpPct, mp = a.mp + b.mp, attack = a.attack + b.attack, attackPct = a.attackPct + b.attackPct,
            critPct = a.critPct + b.critPct, accuracyPct = a.accuracyPct + b.accuracyPct, dodgePct = a.dodgePct + b.dodgePct, armor = a.armor + b.armor,
        };
    }

    public enum Difficulty { Easy, Normal, Medium, Hard, VeryHard }

    /// <summary>One difficulty band: every gap (monster level - hero level) from minGap up to the next band's minGap - 1.</summary>
    [Serializable]
    public sealed class DifficultyBand
    {
        public Difficulty difficulty;
        public string title;
        [Tooltip("Smallest gap (monster level - hero level) in this band. The first band takes every lower gap too.")]
        public int minGap;
        [Tooltip("Player win rate this band aims for (bot player, hero without equipment). Only written in reports.")]
        [Range(0, 100)] public int targetWinPct;
        [Tooltip("Chance per move that the monster plays its best move; otherwise a random valid move.")]
        [Range(0, 1)] public float foeSkill = 1;
        [Tooltip("Off: the monster scores moves as if every gem were normal (ignores Power / Nova / combos).")]
        public bool foeSeesSpecials = true;

        public DifficultyBand() { }

        public DifficultyBand(Difficulty d, string title, int minGap, int target, float skill, bool sees)
        {
            difficulty = d; this.title = title; this.minGap = minGap; targetWinPct = target; foeSkill = skill; foeSeesSpecials = sees;
        }
    }

    /// <summary>
    /// The rules of progression as plain data (ProgressionDef holds one): stat growth per level and the bands.
    /// Hero and monsters use the same curve, so a fight at equal level plays the same at level 1 and level 50; the gap
    /// and the band's monster AI make the difficulty.
    /// </summary>
    [Serializable]
    public sealed class ProgressionRules
    {
        [Header("Growth per level (%, compound), same curve for hero and monsters")]
        [Tooltip("Max hp grows by this % per level (heal / shield values follow it).")]
        [Range(0, 20)] public float hpGrowthPct = 2;
        [Tooltip("Attack grows by this % per level.")]
        [Range(0, 20)] public float attackGrowthPct = 2;

        [Header("Level 1 base (hp: sfPlayerMaxHp hero / sfFoeMaxHp monsters; mp: sfMaxMp)")]
        [Min(1)] public int baseAttack = 100;
        [Range(0, 100)] public float baseCritPct = 5;
        [Range(0, 100)] public float baseAccuracyPct = 0;
        [Range(0, 100)] public float baseDodgePct = 5;
        [Min(0)] public int baseArmor = 0;
        [Tooltip("Hero attack x this (art lead 2026-12-04: \"tăng tấn công gốc của nhân vật lên gấp đôi\" -> 2). Monsters keep baseAttack.")]
        [Range(0.25f, 4f)] public float heroAttackMult = 1;
        [Tooltip("Monsters' attack at equal level relative to the hero. 1 = the same.")]
        [Range(0.25f, 3f)] public float monsterPower = 1;

        [Header("Bands by gap = monster level - hero level, ascending")]
        public List<DifficultyBand> bands = DefaultBands();

        /// <summary>Art lead 2026-11-30: within ±5 normal, below -5 easy, above +5 medium, above +10 hard, above +20 very hard.</summary>
        public static List<DifficultyBand> DefaultBands() => new List<DifficultyBand>
        {
            new DifficultyBand(Difficulty.Easy, "Dễ", int.MinValue, 95, 0.1f, false),
            new DifficultyBand(Difficulty.Normal, "Thường", -5, 85, 0.4f, false),
            new DifficultyBand(Difficulty.Medium, "Trung bình", 6, 60, 0.5f, true),
            new DifficultyBand(Difficulty.Hard, "Khó", 11, 35, 0.6f, true),
            new DifficultyBand(Difficulty.VeryHard, "Cực khó", 21, 10, 1f, true),
        };

        private static double Grow(float pct, int level) => Math.Pow(1 + pct / 100.0, Math.Max(1, level) - 1);

        /// <summary>Hero stats at a level, with an equipment bonus.</summary>
        public FighterStats HeroStats(SlotFiveTuning t, int level, StatBonus bonus = default)
        {
            double hpG = Grow(hpGrowthPct, level);
            return new FighterStats
            {
                maxHp = Math.Max(1, (int)Math.Round(t.sfPlayerMaxHp * hpG * (1 + bonus.hpPct / 100.0)) + bonus.hp),
                maxMp = Math.Max(0, t.sfMaxMp + bonus.mp),
                attack = Math.Max(1, (int)Math.Round(baseAttack * heroAttackMult * Grow(attackGrowthPct, level) * (1 + bonus.attackPct / 100.0)) + bonus.attack),
                critPct = baseCritPct + bonus.critPct,
                accuracyPct = baseAccuracyPct + bonus.accuracyPct,
                dodgePct = baseDodgePct + bonus.dodgePct,
                armor = Math.Max(0, baseArmor + bonus.armor),
                levelScale = (float)hpG,
            };
        }

        /// <summary>Monster stats at a level (monster = null: a plain monster). hpScale / attackScale: extra factor of a
        /// placement (forest level table: normal monsters, Docs/Design/slotfive-monster-levels.md), 1 = none.</summary>
        public FighterStats MonsterStats(SlotFiveTuning t, int level, MonsterDef monster = null, float hpScale = 1f, float attackScale = 1f)
        {
            double hpG = Grow(hpGrowthPct, level);
            return new FighterStats
            {
                maxHp = Math.Max(1, (int)Math.Round(t.sfFoeMaxHp * hpG * (monster != null ? monster.hpMult : 1) * hpScale)),
                maxMp = t.sfMaxMp,
                attack = Math.Max(1, (int)Math.Round(baseAttack * Grow(attackGrowthPct, level) * monsterPower * (monster != null ? monster.attackMult : 1) * attackScale)),
                critPct = baseCritPct + (monster != null ? monster.critPct : 0),
                accuracyPct = baseAccuracyPct + (monster != null ? monster.accuracyPct : 0),
                dodgePct = baseDodgePct + (monster != null ? monster.dodgePct : 0),
                armor = Math.Max(0, baseArmor + (monster != null ? monster.armor : 0)),
                levelScale = (float)hpG,
            };
        }

        public DifficultyBand BandOf(int gap)
        {
            var sorted = bands.OrderBy(b => b.minGap).ToList();
            if (sorted.Count == 0) throw new InvalidOperationException("Slot Five progression: no difficulty band");
            var band = sorted[0];
            foreach (var b in sorted) if (gap >= b.minGap) band = b;
            return band;
        }

        /// <summary>Smallest and largest gap of a band (int.MinValue / int.MaxValue at the open ends).</summary>
        public (int Min, int Max) GapRange(DifficultyBand band)
        {
            var sorted = bands.OrderBy(b => b.minGap).ToList();
            int i = sorted.IndexOf(band);
            int min = i == 0 ? int.MinValue : band.minGap;
            int max = i + 1 < sorted.Count ? sorted[i + 1].minGap - 1 : int.MaxValue;
            return (min, max);
        }
    }

    /// <summary>The player's hero: level and equipment bonus (equipment itself comes later).</summary>
    public sealed class HeroProfile
    {
        public int Level = 1;
        public StatBonus Equipment;
        public HeroProfile() { }
        public HeroProfile(int level, StatBonus equipment = default) { Level = level; Equipment = equipment; }
    }

    /// <summary>
    /// One fight: hero vs a monster at a level. Everything a match needs (hp, side multipliers, monster AI from the band),
    /// built from the progression rules; the board rules stay the global tuning's.
    /// </summary>
    public sealed class Encounter
    {
        public readonly ProgressionRules Rules;
        public readonly HeroProfile Hero;
        public readonly MonsterDef Monster;
        public readonly int MonsterLevel;
        public readonly bool IsBoss;
        public readonly string Title;
        /// <summary>Extra monster hp / attack factor of this placement (1 = none).</summary>
        public readonly float HpScale, AttackScale;

        public Encounter(ProgressionRules rules, HeroProfile hero, MonsterDef monster, int monsterLevel, bool isBoss = false, string title = null,
            float hpScale = 1f, float attackScale = 1f)
        {
            HpScale = hpScale > 0 ? hpScale : 1f;
            AttackScale = attackScale > 0 ? attackScale : 1f;
            Rules = rules ?? new ProgressionRules();
            Hero = hero ?? new HeroProfile();
            Monster = monster;
            MonsterLevel = Math.Max(1, monsterLevel);
            IsBoss = isBoss || (monster != null && monster.isBoss);
            Title = title ?? (monster != null && !string.IsNullOrEmpty(monster.title) ? monster.title : monster != null ? monster.name : "Quái");
        }

        public int Gap => MonsterLevel - Hero.Level;
        public DifficultyBand Band => Rules.BandOf(Gap);
        /// <summary>Monster AI by tier (2026-12-04, art lead "độ thông minh của quái tăng theo độ khó"): when &gt;= 0 it replaces the
        /// band's foeSkill (chance of the best move); FoeSeesSpecials is then used too.</summary>
        public float FoeSkill = -1f;
        public bool FoeSeesSpecials;
        public FighterStats HeroStats(SlotFiveTuning t) => Rules.HeroStats(t, Hero.Level, Hero.Equipment);
        public FighterStats MonsterStats(SlotFiveTuning t) => Rules.MonsterStats(t, MonsterLevel, Monster, HpScale, AttackScale);

        /// <summary>The battle on this seed; setup (tests) may force a board / turn, its hp fields are replaced by the stats.</summary>
        public Match3Battle CreateBattle(SlotFiveTuning t, uint seed, BattleSetup setup = null)
        {
            var hs = HeroStats(t);
            var ms = MonsterStats(t);
            var src = setup ?? new BattleSetup();
            var own = new BattleSetup
            {
                Turn = src.Turn, Board = src.Board, Tiers = src.Tiers, Refills = src.Refills, Grids = src.Grids,
                Player = new FighterSetup { MaxHp = hs.maxHp, MaxMp = hs.maxMp, Shield = src.Player?.Shield },
                Foe = new FighterSetup { MaxHp = ms.maxHp, MaxMp = ms.maxMp, Shield = src.Foe?.Shield },
            };
            var b = new Match3Battle(seed, t, own);
            hs.ApplyTo(b.PlayerCombat);
            ms.ApplyTo(b.FoeCombat);
            return b;
        }

        /// <summary>The monster's move picker for this band (null when the band's AI is the plain greedy foe).</summary>
        public Match3MoveAi FoeAi(uint seed)
        {
            var band = Band;
            float skill = FoeSkill >= 0f ? FoeSkill : band.foeSkill;
            bool sees = FoeSkill >= 0f ? FoeSeesSpecials : band.foeSeesSpecials;
            return skill >= 1 && sees ? null : new Match3MoveAi(seed, SlotFiveLevels.StreamFoeAi, skill, sees);
        }
    }

    /// <summary>Progress through one map: which stages were won; the map is passed only when the boss is beaten.</summary>
    public sealed class MapProgress
    {
        public readonly MapDef Map;
        private readonly HashSet<int> _won = new HashSet<int>();
        public bool BossBeaten { get; private set; }

        public MapProgress(MapDef map) { Map = map; }

        public bool StageWon(int i) => _won.Contains(i);
        public int StagesWon => _won.Count;
        public bool BossUnlocked => !Map.bossNeedsAllStages || Enumerable.Range(0, Map.stages.Length).All(_won.Contains);
        public bool Cleared => BossBeaten;

        /// <summary>Records a result; stage = -1 for the boss. Losing changes nothing (replay as often as you like).</summary>
        public void Record(int stage, bool won)
        {
            if (!won) return;
            if (stage < 0) { if (BossUnlocked) BossBeaten = true; }
            else _won.Add(stage);
        }
    }

    // ------------------------------------------------------------ measurement

    public sealed class EncounterResult
    {
        public string Name;
        public int HeroLevel, MonsterLevel;
        public int Gap => MonsterLevel - HeroLevel;
        public string Band;
        public int TargetWinPct;
        public int Matches, Wins, Losses, Unfinished;
        public double WinRatePct => Matches > 0 ? 100.0 * Wins / Matches : 0;
        public double AvgMoves, AvgPlayerHpPct, AvgFoeHpPct;
    }

    /// <summary>Bot matches of encounters in pure logic (player bot = hint / greedy moves), deterministic.</summary>
    public static class EncounterRunner
    {
        public static EncounterResult Run(Encounter e, SlotFiveTuning tuning, LevelRunOptions o = null)
        {
            o = o ?? new LevelRunOptions();
            var band = e.Band;
            var r = new EncounterResult
            {
                Name = e.Title, HeroLevel = e.Hero.Level, MonsterLevel = e.MonsterLevel, Band = band.title, TargetWinPct = band.targetWinPct,
            };
            long moves = 0;
            double hpP = 0, hpF = 0;
            for (int i = 0; i < o.Matches; i++)
            {
                uint seed = unchecked(o.SeedBase + (uint)i);
                var b = e.CreateBattle(tuning, seed);
                var foe = e.FoeAi(seed);
                var player = new Match3MoveAi(seed, SlotFiveLevels.StreamPlayerBot, o.PlayerSkill, true);
                int n = 0;
                while (b.GetState().Status == BattleStatus.Playing && n < o.MaxMoves)
                {
                    var side = b.GetState().Turn;
                    var pick = side == Side.Player ? player.Choose(b) : foe != null ? foe.Choose(b) : b.ChooseMove();
                    if (!pick.HasValue) break;
                    if (!b.MakeMove(pick.Value.A, pick.Value.B).Accepted) break;
                    n++;
                }
                moves += n;
                var s = b.GetState();
                hpP += 100.0 * s.Player.Hp / s.Player.MaxHp;
                hpF += 100.0 * s.Foe.Hp / s.Foe.MaxHp;
                if (s.Status == BattleStatus.Won) r.Wins++;
                else if (s.Status == BattleStatus.Lost) r.Losses++;
                else r.Unfinished++;
            }
            r.Matches = o.Matches;
            double m0 = Math.Max(1, o.Matches);
            r.AvgMoves = moves / m0;
            r.AvgPlayerHpPct = hpP / m0;
            r.AvgFoeHpPct = hpF / m0;
            return r;
        }

        /// <summary>Plain monster at hero level + gap for each gap: the win-rate curve of the rules.</summary>
        public static List<EncounterResult> Curve(ProgressionRules rules, SlotFiveTuning tuning, int heroLevel, IEnumerable<int> gaps, LevelRunOptions o = null) =>
            gaps.Where(g => heroLevel + g >= 1)
                .Select(g => Run(new Encounter(rules, new HeroProfile(heroLevel), null, heroLevel + g, false, $"Quái thường {g:+0;-0;0}"), tuning, o)).ToList();

        /// <summary>Every stage and the boss of a map, the hero at the map's level.</summary>
        public static List<EncounterResult> Map(ProgressionRules rules, MapDef map, SlotFiveTuning tuning, LevelRunOptions o = null)
        {
            var hero = new HeroProfile(map.mapLevel);
            var list = map.stages.Select(s => Run(new Encounter(rules, hero, s.monster, s.level, false, s.title), tuning, o)).ToList();
            if (map.boss.monster != null)
                list.Add(Run(new Encounter(rules, hero, map.boss.monster, map.boss.level, true, "TRÙM: " + (map.boss.title ?? "")), tuning, o));
            return list;
        }

        private static string F(double v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

        public static string ToCsv(IList<EncounterResult> rs)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("name,hero_level,monster_level,gap,band,target_win_pct,win_pct,wins,losses,unfinished,matches,avg_moves,player_hp_end_pct,foe_hp_end_pct");
            foreach (var r in rs)
                sb.AppendLine(string.Join(",", "\"" + r.Name.Replace("\"", "'") + "\"", r.HeroLevel, r.MonsterLevel, r.Gap, r.Band, r.TargetWinPct, F(r.WinRatePct),
                    r.Wins, r.Losses, r.Unfinished, r.Matches, F(r.AvgMoves), F(r.AvgPlayerHpPct), F(r.AvgFoeHpPct)));
            return sb.ToString();
        }

        public static string ToMarkdownTable(IList<EncounterResult> rs)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("| Trận | Lv nhân vật | Lv quái | Chênh | Bậc | Mục tiêu | Thắng | Nước / trận | Chưa xong |");
            sb.AppendLine("|---|---:|---:|---:|---|---:|---:|---:|---:|");
            foreach (var r in rs)
                sb.AppendLine($"| {r.Name} | {r.HeroLevel} | {r.MonsterLevel} | {r.Gap:+0;-0;0} | {r.Band} | {r.TargetWinPct}% | **{F(r.WinRatePct)}%** | {F(r.AvgMoves)} | {r.Unfinished} |");
            return sb.ToString();
        }

        /// <summary>Average win rate per band over the curve (each gap weighs the same).</summary>
        public static string BandSummary(ProgressionRules rules, IList<EncounterResult> curve)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("| Bậc | Chênh level | Mục tiêu | Thắng trung bình | Thấp nhất – cao nhất |");
            sb.AppendLine("|---|---|---:|---:|---|");
            foreach (var band in rules.bands.OrderBy(b => b.minGap))
            {
                var rs = curve.Where(r => rules.BandOf(r.Gap) == band).ToList();
                if (rs.Count == 0) continue;
                var range = rules.GapRange(band);
                string gaps = range.Min == int.MinValue ? $"< {range.Max + 1:+0;-0;0}" : range.Max == int.MaxValue ? $"≥ {range.Min:+0;-0;0}" : $"{range.Min:+0;-0;0} .. {range.Max:+0;-0;0}";
                sb.AppendLine($"| {band.title} | {gaps} | {band.targetWinPct}% | **{F(rs.Average(r => r.WinRatePct))}%** | {F(rs.Min(r => r.WinRatePct))}% – {F(rs.Max(r => r.WinRatePct))}% |");
            }
            return sb.ToString();
        }
    }
}
