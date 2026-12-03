using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>
    /// Slot Five → Forest Level Generator → Window (Docs/Design/slotfive-monster-levels.md 5.4): settings + roster, chart of
    /// target vs predicted / measured win % per step, the rows (level / weight editable, lock per row or step), buttons.
    /// Every button calls ForestLevelMenu, which also works without the window (MCP).
    /// </summary>
    public sealed class ForestLevelGeneratorWindow : EditorWindow
    {
        private ForestLevelTable _table;
        private SerializedObject _so;
        private Vector2 _scroll;
        private bool _showSettings = true, _showRoster;
        private static readonly Color[] TierColor = { new Color(0.4f, 0.8f, 0.5f), new Color(0.7f, 0.45f, 1f), new Color(1f, 0.4f, 0.4f), new Color(1f, 0.8f, 0.3f) };

        public static void Open()
        {
            var w = GetWindow<ForestLevelGeneratorWindow>("Forest Level Generator");
            w.minSize = new Vector2(760, 520);
        }

        private void OnGUI()
        {
            if (_table == null) _table = AssetDatabase.LoadAssetAtPath<ForestLevelTable>(ForestLevelMenu.TablePath);
            _table = (ForestLevelTable)EditorGUILayout.ObjectField("Bảng lv", _table, typeof(ForestLevelTable), false);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Tạo bảng (chưa có)") && _table == null) _table = ForestLevelMenu.LoadOrCreateTable();
                if (GUILayout.Button("Tạo MonsterDef thiếu")) Debug.Log($"[SlotFive] created {ForestLevelMenu.CreateMap01Roster()} MonsterDef");
            }
            if (_table == null) return;
            if (_so == null || _so.targetObject != _table) _so = new SerializedObject(_table);
            _so.Update();

            string path = AssetDatabase.GetAssetPath(_table);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Tạo / Tạo lại")) Debug.Log("[SlotFive] " + ForestLevelMenu.Generate(path));
                if (GUILayout.Button("Đo & hiệu chỉnh"))
                {
                    try
                    {
                        for (int i = 0; i < 400; i++)
                        {
                            string r = ForestLevelMenu.CalibrateFor(3f, path);
                            if (EditorUtility.DisplayCancelableProgressBar("Đo & hiệu chỉnh", r, (i % 50) / 50f) || r.Contains("remaining 0")) { Debug.Log("[SlotFive] " + r); break; }
                        }
                    }
                    finally { EditorUtility.ClearProgressBar(); }
                }
                if (GUILayout.Button("Đo thử thách cũ")) Debug.Log(ForestLevelMenu.MeasureOld(path));
                if (GUILayout.Button("Xuất báo cáo")) Debug.Log("[SlotFive] " + ForestLevelMenu.WriteReport(_table));
                if (GUILayout.Button("Gán vào scene")) Debug.Log("[SlotFive] " + ForestLevelMenu.AssignToScene(path));
            }
            EditorGUILayout.LabelField($"Tạo lúc {_table.generatedAt} · hash {_table.inputHash} · {_table.msPerMatch:0.0} ms/trận · {_table.warnings.Count} cảnh báo", EditorStyles.miniLabel);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            _showSettings = EditorGUILayout.Foldout(_showSettings, "Thiết lập", true);
            if (_showSettings) EditorGUILayout.PropertyField(_so.FindProperty("settings"), true);
            _showRoster = EditorGUILayout.Foldout(_showRoster, $"Roster ({_table.roster.Count})", true);
            if (_showRoster) EditorGUILayout.PropertyField(_so.FindProperty("roster"), true);
            _so.ApplyModifiedProperties();

            DrawChart();
            DrawRows();
            EditorGUILayout.EndScrollView();
        }

        /// <summary>Per tier: target (thin) and predicted (thick) win % per step; measured as dots.</summary>
        private void DrawChart()
        {
            var rect = GUILayoutUtility.GetRect(position.width - 30, 200);
            EditorGUI.DrawRect(rect, new Color(0.12f, 0.12f, 0.14f));
            var rows = _table.rows;
            if (rows.Count == 0) return;
            int n = rows.Max(r => r.step);
            Vector3 P(float step, float pct) => new Vector3(rect.x + 30 + (rect.width - 40) * (step - 1) / Mathf.Max(1, n - 1), rect.yMax - 10 - (rect.height - 20) * pct / 100f);
            Handles.color = new Color(1, 1, 1, 0.15f);
            foreach (float g in new[] { 25f, 50f, 75f, 100f })
            {
                Handles.DrawLine(P(1, g), P(n, g));
                GUI.Label(new Rect(rect.x + 2, P(1, g).y - 8, 30, 16), g.ToString("0"), EditorStyles.miniLabel);
            }
            foreach (ForestTier t in System.Enum.GetValues(typeof(ForestTier)))
            {
                var rs = rows.Where(r => r.spawns.Any(e => e.tier == t)).ToList();
                if (rs.Count == 0) continue;
                Handles.color = TierColor[(int)t] * new Color(1, 1, 1, 0.5f);
                Handles.DrawAAPolyLine(1.5f, rs.Select(r => P(r.step, r.TargetOf(t))).ToArray());
                Handles.color = TierColor[(int)t];
                Handles.DrawAAPolyLine(3f, rs.Select(r => P(r.step, Avg(r, t, false))).ToArray());
                foreach (var r in rs)
                {
                    float m = Avg(r, t, true);
                    if (m >= 0) EditorGUI.DrawRect(new Rect(P(r.step, m).x - 2, P(r.step, m).y - 2, 4, 4), TierColor[(int)t]);
                }
            }
            GUI.Label(new Rect(rect.xMax - 330, rect.y + 2, 330, 16), "mảnh = mục tiêu · đậm = dự đoán · chấm = đo  (xanh T, tím TA, đỏ TL, vàng YV)", EditorStyles.miniLabel);
        }

        private static float Avg(ForestLevelRow r, ForestTier t, bool measured)
        {
            var es = r.spawns.Where(e => e.tier == t && (!measured || e.measured >= 0)).ToList();
            if (es.Count == 0) return -1f;
            float w = es.Sum(e => e.weight);
            return w <= 0 ? -1f : es.Sum(e => e.weight * (measured ? e.measured : e.predicted)) / w;
        }

        private void DrawRows()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Bảng theo bước (sửa Lv / trọng số rồi tick khoá để \"Tạo lại\" giữ nguyên)", EditorStyles.boldLabel);
            bool changed = false;
            foreach (var r in _table.rows)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    bool l = EditorGUILayout.ToggleLeft($"Bước {r.step} ({r.depth * 100:0}%) hero {r.heroLevel} · TA {r.eliteOdds * 100:0.#}% TL {r.chiefOdds * 100:0.#}%", r.locked, EditorStyles.boldLabel);
                    if (l != r.locked) { r.locked = l; changed = true; }
                }
                foreach (var e in r.spawns)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(18);
                        var c = GUI.color;
                        GUI.color = e.outOfTolerance ? new Color(1f, 0.6f, 0.5f) : TierColor[(int)e.tier];
                        GUILayout.Label(ForestLevelGenerator.TierName(e.tier), GUILayout.Width(70));
                        GUI.color = c;
                        GUILayout.Label(e.id, GUILayout.Width(190));
                        int lv = EditorGUILayout.IntField(e.level, GUILayout.Width(40));
                        float w = EditorGUILayout.FloatField(e.weight, GUILayout.Width(40));
                        GUILayout.Label($"mục tiêu {r.TargetOf(e.tier):0.#} · dự đoán {e.predicted:0.#} · đo {(e.measured >= 0 ? e.measured.ToString("0.#") : "chưa")}", GUILayout.Width(280));
                        bool lk = GUILayout.Toggle(e.locked, "khoá");
                        if (lv != e.level || w != e.weight) { e.level = Mathf.Max(1, lv); e.weight = Mathf.Max(0f, w); e.measured = -1f; e.locked = true; changed = true; }
                        else if (lk != e.locked) { e.locked = lk; changed = true; }
                    }
                }
            }
            if (changed)
            {
                Undo.RecordObject(_table, "Edit forest level table");
                _table.Changed();
                EditorUtility.SetDirty(_table);
            }
        }
    }
}
