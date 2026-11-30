using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>
    /// Slot Five → Progression: win-rate curve by level gap, per-map reports, sample data (Docs/SlotFive/brief_match3.md 13).
    /// </summary>
    public static class SlotFiveProgressionMenu
    {
        public const string Dir = "Assets/SlotFive/Progression";
        public const string ProgressionPath = Dir + "/Progression.asset";
        public const string ReportDir = "Docs/SlotFive/levels";
        /// <summary>Gaps the curve is measured at (monster level - hero level).</summary>
        public static readonly int[] CurveGaps = { -10, -8, -6, -5, -3, 0, 3, 5, 6, 8, 10, 11, 13, 15, 18, 20, 21, 25, 30 };
        public const int CurveHeroLevel = 30;

        public static ProgressionRules LoadRules()
        {
            var def = AssetDatabase.LoadAssetAtPath<ProgressionDef>(ProgressionPath)
                      ?? AssetDatabase.FindAssets("t:ProgressionDef").Select(g => AssetDatabase.LoadAssetAtPath<ProgressionDef>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
            return def != null ? def.rules : new ProgressionRules();
        }

        private static SlotFiveTuning LoadTuning()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SlotFiveTuningAsset>(SlotFiveLevelsMenu.TuningPath);
            return asset != null ? asset.tuning : new SlotFiveTuning();
        }

        [MenuItem("Slot Five/Progression/Measure Curve and Maps")]
        public static void MeasureMenu() => Debug.Log(Measure(100));

        private static List<MapDef> FindMaps() =>
            AssetDatabase.FindAssets("t:MapDef").Select(g => AssetDatabase.LoadAssetAtPath<MapDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(m => m != null).OrderBy(m => m.name).ToList();

        // Partial runs (MCP calls time out past ~1000 matches): results kept between calls until WriteReport.
        private static readonly Dictionary<int, EncounterResult> PartCurve = new Dictionary<int, EncounterResult>();
        private static readonly Dictionary<string, List<EncounterResult>> PartMaps = new Dictionary<string, List<EncounterResult>>();
        private static int _partMatches;

        /// <summary>Measures curve gaps [from, from + count) and, if maps, every map; keeps them for WriteReport.</summary>
        public static string MeasurePart(int matches, int from, int count, bool maps)
        {
            if (_partMatches != matches) { PartCurve.Clear(); PartMaps.Clear(); _partMatches = matches; }
            var rules = LoadRules();
            var tuning = LoadTuning();
            var o = new LevelRunOptions { Matches = matches };
            foreach (int gap in CurveGaps.Skip(from).Take(count))
                PartCurve[gap] = EncounterRunner.Curve(rules, tuning, CurveHeroLevel, new[] { gap }, o)[0];
            if (maps) foreach (var m in FindMaps()) PartMaps[m.name] = EncounterRunner.Map(rules, m, tuning, o);
            return $"curve {PartCurve.Count}/{CurveGaps.Length}, maps {PartMaps.Count}";
        }

        /// <summary>Curve + every MapDef; writes Docs/SlotFive/levels/progression.md and the csv files. Returns the markdown.</summary>
        public static string Measure(int matches)
        {
            PartCurve.Clear(); PartMaps.Clear(); _partMatches = matches;
            var maps = FindMaps();
            try
            {
                for (int i = 0; i < CurveGaps.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Slot Five progression", $"gap {CurveGaps[i]:+0;-0;0}", (float)i / (CurveGaps.Length + 1));
                    MeasurePart(matches, i, 1, false);
                }
                EditorUtility.DisplayProgressBar("Slot Five progression", "maps", (float)CurveGaps.Length / (CurveGaps.Length + 1));
                MeasurePart(matches, 0, 0, true);
            }
            finally { EditorUtility.ClearProgressBar(); }
            return WriteReport();
        }

        /// <summary>Writes the report from the kept results (Measure or MeasurePart calls).</summary>
        public static string WriteReport()
        {
            var rules = LoadRules();
            int matches = _partMatches;
            var curve = CurveGaps.Where(PartCurve.ContainsKey).Select(g => PartCurve[g]).ToList();
            var maps = FindMaps().Where(m => PartMaps.ContainsKey(m.name)).ToList();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("# Tiến trình: level nhân vật / quái");
            sb.AppendLine();
            sb.AppendLine($"Bot người chơi luôn đi nước gợi ý, nhân vật **chưa có trang bị**, {matches} trận mỗi dòng, seed 1..{matches}. " +
                          $"Chỉ số tăng {rules.hpGrowthPct}% máu / {rules.attackGrowthPct}% tấn công mỗi level; gốc lv 1: tấn công {rules.baseAttack}, chí mạng {rules.baseCritPct}%, chính xác {rules.baseAccuracyPct}%, né {rules.baseDodgePct}%, giáp {rules.baseArmor}. " +
                          "Tạo bởi **Slot Five → Progression → Measure Curve and Maps**.");
            sb.AppendLine();
            sb.AppendLine("## Theo bậc");
            sb.AppendLine();
            sb.Append(EncounterRunner.BandSummary(rules, curve));
            sb.AppendLine();
            sb.AppendLine($"## Đường cong (quái thường, nhân vật lv {CurveHeroLevel})");
            sb.AppendLine();
            sb.Append(EncounterRunner.ToMarkdownTable(curve));
            Directory.CreateDirectory(ReportDir);
            File.WriteAllText(Path.Combine(ReportDir, "progression_curve.csv"), EncounterRunner.ToCsv(curve));
            foreach (var map in maps)
            {
                var rs = PartMaps[map.name];
                sb.AppendLine();
                sb.AppendLine($"## Map: {(string.IsNullOrEmpty(map.title) ? map.name : map.title)} (dành cho nhân vật lv {map.mapLevel})");
                sb.AppendLine();
                var warn = map.Validate(rules);
                if (warn.Count > 0) { foreach (var w in warn) sb.AppendLine($"- Cảnh báo: {w}"); sb.AppendLine(); }
                sb.Append(EncounterRunner.ToMarkdownTable(rs));
                File.WriteAllText(Path.Combine(ReportDir, $"map_{map.name}.csv"), EncounterRunner.ToCsv(rs));
            }
            string md = sb.ToString();
            File.WriteAllText(Path.Combine(ReportDir, "progression.md"), md);
            return md;
        }

        [MenuItem("Slot Five/Progression/Create Sample Data")]
        public static void CreateSampleMenu() => CreateSample(false);

        /// <summary>Progression asset, 4 monsters and Map_01 under Assets/SlotFive/Progression. Existing assets are kept unless overwrite.</summary>
        public static MapDef CreateSample(bool overwrite)
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/SlotFive", "Progression");
            if (!AssetDatabase.IsValidFolder(Dir + "/Monsters")) AssetDatabase.CreateFolder(Dir, "Monsters");
            if (!AssetDatabase.IsValidFolder(Dir + "/Maps")) AssetDatabase.CreateFolder(Dir, "Maps");
            Make<ProgressionDef>(ProgressionPath, overwrite, p => p.rules = new ProgressionRules());
            var slime = Make<MonsterDef>(Dir + "/Monsters/M_Slime.asset", overwrite, m => { m.title = "Slime"; m.notes = "Quái thường, mọi hệ số 1."; });
            var golem = Make<MonsterDef>(Dir + "/Monsters/M_Golem.asset", overwrite, m =>
            {
                m.title = "Golem đá"; m.notes = "Trâu, đánh yếu, giáp dày."; m.hpMult = 1.4f; m.attackMult = 0.8f; m.armor = 40;
            });
            var imp = Make<MonsterDef>(Dir + "/Monsters/M_Imp.asset", overwrite, m =>
            {
                m.title = "Tiểu quỷ"; m.notes = "Máu giấy, đánh đau, nhanh nhẹn."; m.hpMult = 0.7f; m.attackMult = 1.2f; m.critPct = 10; m.dodgePct = 10;
            });
            var ogre = Make<MonsterDef>(Dir + "/Monsters/M_Boss_Ogre.asset", overwrite, m =>
            {
                m.title = "Chúa Ogre"; m.notes = "Trùm map 1."; m.hpMult = 1.2f; m.attackMult = 1.1f; m.armor = 20; m.critPct = 5; m.isBoss = true;
            });
            var map = Make<MapDef>(Dir + "/Maps/Map_01.asset", overwrite, m =>
            {
                m.title = "Rừng Sương"; m.mapLevel = 5; m.bossNeedsAllStages = true;
                m.stages = new[]
                {
                    new MapStage { title = "1-1 Slime", monster = slime, level = 3 },
                    new MapStage { title = "1-2 Slime", monster = slime, level = 5 },
                    new MapStage { title = "1-3 Golem", monster = golem, level = 6 },
                    new MapStage { title = "1-4 Tiểu quỷ", monster = imp, level = 8 },
                    new MapStage { title = "1-5 Golem", monster = golem, level = 10 },
                };
                m.boss = new MapStage { title = "Chúa Ogre", monster = ogre, level = 17 };
            });
            AssetDatabase.SaveAssets();
            Selection.activeObject = map;
            return map;
        }

        private static T Make<T>(string path, bool overwrite, System.Action<T> fill) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                fill(asset);
                AssetDatabase.CreateAsset(asset, path);
            }
            else if (overwrite)
            {
                string name = asset.name;
                var fresh = ScriptableObject.CreateInstance<T>();
                fill(fresh);
                EditorUtility.CopySerialized(fresh, asset);
                Object.DestroyImmediate(fresh);
                asset.name = name;
                EditorUtility.SetDirty(asset);
            }
            return asset;
        }
    }
}
