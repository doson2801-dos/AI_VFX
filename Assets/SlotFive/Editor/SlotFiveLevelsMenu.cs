using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>IntOpt / FloatOpt on one line: a tick (override on) then the value, greyed out while off.</summary>
    [CustomPropertyDrawer(typeof(IntOpt))]
    [CustomPropertyDrawer(typeof(FloatOpt))]
    public sealed class OptDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var use = property.FindPropertyRelative("use");
            var value = property.FindPropertyRelative("value");
            var r = EditorGUI.PrefixLabel(position, label);
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            use.boolValue = EditorGUI.Toggle(new Rect(r.x, r.y, 18, r.height), use.boolValue);
            using (new EditorGUI.DisabledScope(!use.boolValue))
                EditorGUI.PropertyField(new Rect(r.x + 20, r.y, r.width - 20, r.height), value, GUIContent.none);
            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }
    }

    /// <summary>
    /// Slot Five → Levels: measure the difficulty of level sets with bot matches (brief_match3 12) and create the sample set.
    /// </summary>
    public static class SlotFiveLevelsMenu
    {
        public const string TuningPath = "Assets/SlotFive/SlotFiveTuning.asset";
        public const string LevelsDir = "Assets/SlotFive/Levels";
        public const string SampleDir = LevelsDir + "/Sample";
        public const string ReportDir = "Docs/SlotFive/levels";

        [MenuItem("Slot Five/Levels/Measure Difficulty (selected or all Level Sets)")]
        public static void MeasureMenu()
        {
            var sets = Selection.objects.OfType<LevelSet>().ToList();
            if (sets.Count == 0)
                sets = AssetDatabase.FindAssets("t:LevelSet").Select(g => AssetDatabase.LoadAssetAtPath<LevelSet>(AssetDatabase.GUIDToAssetPath(g)))
                    .Where(s => s != null).ToList();
            if (sets.Count == 0) { Debug.LogWarning("Slot Five: no LevelSet asset found (Slot Five → Levels → Create Sample Set makes one)."); return; }
            foreach (var set in sets) Debug.Log(Measure(set, new LevelRunOptions()));
        }

        /// <summary>Runs the set and writes Docs/SlotFive/levels/&lt;set&gt;.md + .csv; returns the markdown.</summary>
        public static string Measure(LevelSet set, LevelRunOptions options)
        {
            var asset = AssetDatabase.LoadAssetAtPath<SlotFiveTuningAsset>(TuningPath);
            var tuning = asset != null ? asset.tuning : new SlotFiveTuning();
            var results = new List<LevelRunResult>();
            var levels = (set.levels ?? new LevelDef[0]).Where(l => l != null).ToList();
            try
            {
                for (int i = 0; i < levels.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Slot Five levels", $"{set.name}: {levels[i].name} ({options.Matches} matches)", (float)i / levels.Count);
                    results.Add(LevelRunner.Run(levels[i], tuning, options));
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            string md = LevelRunner.ToMarkdown(set.name, results, options);
            Directory.CreateDirectory(ReportDir);
            File.WriteAllText(Path.Combine(ReportDir, set.name + ".md"), md);
            File.WriteAllText(Path.Combine(ReportDir, set.name + ".csv"), LevelRunner.ToCsv(results));
            return md;
        }

        [MenuItem("Slot Five/Levels/Create Sample Set")]
        public static void CreateSampleSetMenu() => CreateSampleSet(false);

        /// <summary>The 5 sample levels + SampleSet under Levels/Sample. Existing assets are kept unless overwrite.</summary>
        public static LevelSet CreateSampleSet(bool overwrite)
        {
            if (!AssetDatabase.IsValidFolder(LevelsDir)) AssetDatabase.CreateFolder("Assets/SlotFive", "Levels");
            if (!AssetDatabase.IsValidFolder(SampleDir)) AssetDatabase.CreateFolder(LevelsDir, "Sample");
            var defs = new List<LevelDef>();
            foreach (var spec in SampleSpecs())
            {
                string path = $"{SampleDir}/{spec.name}.asset";
                var def = AssetDatabase.LoadAssetAtPath<LevelDef>(path);
                if (def == null) { def = ScriptableObject.CreateInstance<LevelDef>(); spec.fill(def); AssetDatabase.CreateAsset(def, path); }
                else if (overwrite) { var fresh = ScriptableObject.CreateInstance<LevelDef>(); spec.fill(fresh); EditorUtility.CopySerialized(fresh, def); Object.DestroyImmediate(fresh); def.name = spec.name; EditorUtility.SetDirty(def); }
                defs.Add(def);
            }
            string setPath = $"{SampleDir}/SampleSet.asset";
            var set = AssetDatabase.LoadAssetAtPath<LevelSet>(setPath);
            if (set == null) { set = ScriptableObject.CreateInstance<LevelSet>(); set.levels = defs.ToArray(); AssetDatabase.CreateAsset(set, setPath); }
            else if (overwrite) { set.levels = defs.ToArray(); EditorUtility.SetDirty(set); }
            AssetDatabase.SaveAssets();
            Selection.activeObject = set;
            return set;
        }

        /// <summary>Sample curve, easy to hard (numbers measured in Docs/SlotFive/levels/SampleSet.md).</summary>
        private static IEnumerable<(string name, System.Action<LevelDef> fill)> SampleSpecs()
        {
            yield return ("L01_Tap_Su", d =>
            {
                d.title = "1 Tập sự"; d.targetWinRatePct = 90;
                d.notes = "Địch yếu: máu thấp, 80% số nước là ngẫu nhiên, không thấy viên đặc biệt.";
                d.foeMaxHp = new IntOpt(300); d.foeSkill = 0.2f; d.foeSeesSpecials = false;
            });
            yield return ("L02_Linh_Gac", d =>
            {
                d.title = "2 Lính gác"; d.targetWinRatePct = 75;
                d.notes = "Địch nửa số nước ngẫu nhiên.";
                d.foeSkill = 0.5f;
            });
            yield return ("L03_Ky_Si", d =>
            {
                d.title = "3 Kỵ sĩ"; d.targetWinRatePct = 60;
                d.notes = "Địch chọn nước tốt 80%.";
                d.foeSkill = 0.8f;
            });
            yield return ("L04_Phu_Thuy", d =>
            {
                d.title = "4 Phù thuỷ"; d.targetWinRatePct = 50;
                d.notes = "Địch như mặc định (luôn chọn nước tốt nhất), không đổi gì.";
            });
            yield return ("L05_Chua_Te", d =>
            {
                d.title = "5 Chúa tể"; d.targetWinRatePct = 40;
                d.notes = "Địch tham lam, máu nhiều hơn, đòn mạnh hơn.";
                d.foeMaxHp = new IntOpt(500); d.foeDamageMult = 1.1f;
            });
        }
    }
}
