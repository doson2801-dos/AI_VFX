using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>
    /// Forest level generator, callable without the window (MCP: ForestLevelMenu.Generate / CalibrateFor / AssignToScene).
    /// Docs/Design/slotfive-monster-levels.md 5 + art lead decisions 2026-12-03 (see the report Docs/SlotFive/levels/forest_Map01.md).
    /// </summary>
    public static class ForestLevelMenu
    {
        public const string TablePath = "Assets/SlotFive/Progression/Forest/LT_Map01.asset";
        public const string MonsterDir = "Assets/SlotFive/Progression/Monsters/Map01";
        public const string ArtDir = "Assets/SlotFive/Art/Monsters/Map01";
        public const string PlaceholderDir = ArtDir + "/Placeholder";
        public const string CachePath = "Library/SlotFive/forest_sim_cache.json";
        public const string ReportDir = "Docs/SlotFive/levels";

        // ------------------------------------------------------------ roster of map 1 (spec 2)

        /// <summary>Spec 2 roster: id, name, tier, zone, hp x, attack x, crit, accuracy, dodge, armor, existing asset (or null), role.</summary>
        private sealed class SpecMonster
        {
            public string Id, Name, Asset, Role; public ForestTier Tier; public ForestZone Zone;
            public float Hp, Atk, Crit, Acc, Dodge; public int Armor;
        }

        private static SpecMonster M(string id, string name, ForestTier t, ForestZone z, float hp, float atk, float crit, float acc, float dodge, int armor, string asset, string role) =>
            new SpecMonster { Id = id, Name = name, Tier = t, Zone = z, Hp = hp, Atk = atk, Crit = crit, Acc = acc, Dodge = dodge, Armor = armor, Asset = asset, Role = role };

        private const ForestTier N = ForestTier.Normal, E = ForestTier.Elite, C = ForestTier.Chief, K = ForestTier.King;
        private const ForestZone Ed = ForestZone.Edge, Mi = ForestZone.Middle, De = ForestZone.Deep, An = ForestZone.Any;

        private static readonly SpecMonster[] Spec =
        {
            M("n01_nam_suong", "Nấm Sương", N, Ed, 1.00f, 1.55f, 0, 0, 0, 0, "M_MistCap", "quái nền"),
            M("n02_dom_dom_ma", "Đom Đóm Ma", N, Ed, 0.80f, 1.35f, 0, 0, 25, 0, "M_WispFly", "né cao"),
            M("n03_tho_bong_suong", "Thỏ Bông Sương", N, Ed, 0.70f, 1.75f, 0, 0, 0, 0, null, "máu thấp, công cao"),
            M("n04_oc_sen_den", "Ốc Sên Đèn", N, Ed, 0.85f, 1.35f, 0, 0, 0, 15, null, "giáp nhẹ"),
            M("n05_chuot_hat_de", "Chuột Hạt Dẻ", N, Ed, 0.90f, 1.45f, 0, 0, 10, 0, null, "né nhẹ"),
            M("n06_ech_la_sen", "Ếch Lá Sen", N, Ed, 1.05f, 1.50f, 0, 0, 0, 0, null, "quái nền 2"),
            M("n07_buom_phan_tim", "Bướm Phấn Tím", N, Ed, 0.80f, 1.40f, 0, 0, 20, 0, null, "né"),
            M("n08_sau_ken_ngu", "Sâu Kén Ngủ", N, Ed, 1.50f, 1.05f, 0, 0, 0, 0, null, "máu cao, công thấp"),
            M("n09_rua_reu", "Rùa Rêu", N, Mi, 0.75f, 1.30f, 0, 0, 0, 30, "M_MossShell", "giáp"),
            M("n10_soi_gai", "Sói Gai", N, Mi, 0.80f, 1.25f, 25, 0, 0, 0, "M_ThornWolf", "chí mạng"),
            M("n11_cu_mat_ngoc", "Cú Mắt Ngọc", N, Mi, 0.85f, 1.40f, 0, 20, 0, 0, null, "chính xác"),
            M("n12_nhim_gai_reu", "Nhím Gai Rêu", N, Mi, 0.80f, 1.25f, 10, 0, 0, 15, null, "giáp + chí mạng nhẹ"),
            M("n13_doi_suong", "Dơi Sương", N, Mi, 0.80f, 1.35f, 0, 0, 25, 0, null, "né"),
            M("n14_ran_day_leo", "Rắn Dây Leo", N, Mi, 0.80f, 1.30f, 20, 0, 0, 0, null, "chí mạng"),
            M("n15_goc_cay_biet_di", "Gốc Cây Biết Đi", N, Mi, 1.20f, 1.00f, 0, 0, 0, 20, null, "máu + giáp, chậm"),
            M("n16_cao_lua_ma", "Cáo Lửa Ma", N, Mi, 0.80f, 1.30f, 15, 0, 10, 0, null, "chí mạng + né nhẹ"),
            M("n17_bo_ngua_la", "Bọ Ngựa Lá", N, De, 0.85f, 1.35f, 0, 20, 0, 0, "M_LeafMantis", "chính xác"),
            M("n18_nhen_to_bac", "Nhện Tơ Bạc", N, De, 0.80f, 1.30f, 0, 15, 0, 10, null, "chính xác + giáp nhẹ"),
            M("n19_qua_bong", "Quạ Bóng", N, De, 0.75f, 1.30f, 15, 0, 15, 0, null, "né + chí mạng"),
            M("n20_bo_canh_cung_da", "Bọ Cánh Cứng Đá", N, De, 0.80f, 1.25f, 0, 0, 0, 30, null, "giáp cao"),
            M("n21_hoa_an_thit", "Hoa Ăn Thịt", N, De, 0.75f, 1.80f, 0, 0, 0, 0, null, "công cao"),
            M("n22_hon_den_long", "Hồn Đèn Lồng", N, De, 0.70f, 1.35f, 0, 0, 30, 0, null, "né cao"),
            M("n23_lon_rung_reu", "Lợn Rừng Rêu", N, De, 1.20f, 1.40f, 0, 0, 0, 0, null, "máu + công"),
            M("n24_ma_suong_ao_choang", "Ma Sương Áo Choàng", N, De, 0.75f, 1.30f, 0, 10, 15, 0, null, "chính xác + né"),
            M("e25_soi_dau_dan_suong", "Sói Đầu Đàn Sương", E, An, 0.94f, 1.69f, 30, 0, 0, 0, null, "Tinh Anh"),   // 2026-12-04: was 0.85 / 1.30 (could not reach 55 %: Lv25 69 %, Lv26 49 %)
            M("e26_ba_nam_co_thu", "Bà Nấm Cổ Thụ", E, An, 0.80f, 1.15f, 0, 0, 10, 20, null, "Tinh Anh"),
            M("e27_ung_gio_bac", "Ưng Gió Bạc", E, An, 0.80f, 1.30f, 15, 15, 0, 0, null, "Tinh Anh"),
            M("b28_than_loc_suong", "Thần Lộc Sương", C, An, 0.68f, 1.55f, 5, 10, 10, 20, "M_Boss_MistStag", "Thủ Lĩnh"),   // 2026-12-04 chiefs x1.2 hp x1.35 atk (was 0.57 / 1.15)
            M("b29_gau_co_thu", "Gấu Cổ Thụ", C, An, 0.96f, 1.42f, 0, 0, 0, 30, null, "Thủ Lĩnh"),   // 2026-12-04 chiefs x1.2 hp x1.35 atk (was 0.80 / 1.05)
            M("b30_nhen_chua_to_suong", "Nhện Chúa Tơ Sương", C, An, 0.72f, 1.62f, 20, 20, 0, 0, null, "Thủ Lĩnh"),   // 2026-12-04 chiefs x1.2 hp x1.35 atk (was 0.60 / 1.20)
            M("y31_hac_moc_yeu_vuong", "Hắc Mộc Yêu Vương", K, An, 0.60f, 1.10f, 15, 0, 10, 20, null, "Yêu Vương"),
        };

        private static SpecMonster SpecOfAsset(string assetName) =>
            Spec.FirstOrDefault(s => s.Asset == assetName || "M_" + s.Id == assetName);

        /// <summary>Makes the MonsterDef of every spec 2 monster that has none yet (M_&lt;id&gt;.asset; existing assets are never
        /// changed). Portrait: real art when it exists, else the placeholder (tools/slotfive_ui/monster_placeholders.py).
        /// Returns the number created.</summary>
        public static int CreateMap01Roster()
        {
            int made = 0;
            foreach (var s in Spec)
            {
                if (s.Asset != null && AssetDatabase.LoadAssetAtPath<MonsterDef>($"{MonsterDir}/{s.Asset}.asset") != null) continue;
                string path = $"{MonsterDir}/M_{s.Id}.asset";
                var def = AssetDatabase.LoadAssetAtPath<MonsterDef>(path);
                if (def != null) { if (def.portrait == null) { def.portrait = PlaceholderOf(s.Id); EditorUtility.SetDirty(def); } continue; }
                def = ScriptableObject.CreateInstance<MonsterDef>();
                def.title = s.Name;
                def.notes = $"{s.Id}: {s.Role} (spec Docs/Design/slotfive-monster-levels.md 2; ảnh placeholder tới khi có art forest_v2).";
                def.hpMult = s.Hp; def.attackMult = s.Atk; def.critPct = s.Crit; def.accuracyPct = s.Acc; def.dodgePct = s.Dodge; def.armor = s.Armor;
                def.isBoss = s.Tier >= ForestTier.Chief;
                def.portrait = PlaceholderOf(s.Id);
                AssetDatabase.CreateAsset(def, path);
                made++;
            }
            AssetDatabase.SaveAssets();
            return made;
        }

        private static Sprite PlaceholderOf(string id) => AssetDatabase.LoadAssetAtPath<Sprite>($"{PlaceholderDir}/T_SF_MonPH_{id}.png");

        // ------------------------------------------------------------ table + roster

        public static ForestLevelTable LoadOrCreateTable(string path = TablePath)
        {
            var t = AssetDatabase.LoadAssetAtPath<ForestLevelTable>(path);
            if (t != null) return t;
            string dir = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Path.GetDirectoryName(dir).Replace('\\', '/'), Path.GetFileName(dir));
            t = ScriptableObject.CreateInstance<ForestLevelTable>();
            t.title = "Rừng Sương (Map 1)";
            AssetDatabase.CreateAsset(t, path);
            return t;
        }

        /// <summary>Adds every MonsterDef in the table's folders that is not in the roster yet (tier / zone from spec 2, else
        /// Chief when isBoss and Normal + Auto zone otherwise); keeps hand settings of existing entries.</summary>
        public static int SyncRoster(ForestLevelTable t)
        {
            int added = 0;
            var defs = AssetDatabase.FindAssets("t:MonsterDef", t.monsterFolders.Where(AssetDatabase.IsValidFolder).ToArray())
                .Select(g => AssetDatabase.LoadAssetAtPath<MonsterDef>(AssetDatabase.GUIDToAssetPath(g))).Where(d => d != null)
                .OrderBy(d => d.name, StringComparer.Ordinal).ToList();
            foreach (var d in defs)
            {
                if (t.roster.Any(r => r.def == d)) continue;
                var s = SpecOfAsset(d.name);
                string id = s != null ? s.Id : d.name;
                var e = t.roster.FirstOrDefault(r => r.id == id);
                if (e != null) { e.def = d; continue; }
                t.roster.Add(new ForestRosterEntry
                {
                    id = id, def = d, tier = s != null ? s.Tier : d.isBoss ? ForestTier.Chief : ForestTier.Normal,
                    zone = s != null ? s.Zone : ForestZone.Auto, note = s != null ? s.Role : "mới (tự thêm từ thư mục)",
                });
                added++;
            }
            t.roster = t.roster.OrderBy(r => (int)r.tier).ThenBy(r => r.id, StringComparer.Ordinal).ToList();
            t.Changed();
            EditorUtility.SetDirty(t);
            return added;
        }

        // ------------------------------------------------------------ rules, cache, oracle

        public static MetaRules LoadMeta()
        {
            var g = UnityEngine.Object.FindObjectOfType<SlotFiveGame>(true);
            return g != null && g.metaRules != null ? g.metaRules : new MetaRules();
        }

        private static SlotFiveTuning LoadTuning()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SlotFiveTuningAsset>(SlotFiveLevelsMenu.TuningPath);
            return asset != null ? asset.tuning : new SlotFiveTuning();
        }

        public static string RulesHash(ProgressionRules p, SlotFiveTuning t, MetaRules m) =>
            ForestLevelGenerator.Hash(JsonUtility.ToJson(p) + "|" + JsonUtility.ToJson(t) + "|" + JsonUtility.ToJson(m));

        [Serializable]
        private sealed class CacheFile { public List<string> keys = new List<string>(); public List<SimPoint> points = new List<SimPoint>(); }

        /// <summary>Measured points in Library/SlotFive/forest_sim_cache.json (this machine only).</summary>
        public sealed class JsonSimCacheStore : ISimCacheStore
        {
            private readonly MemorySimCache _mem = new MemorySimCache();
            private readonly string _path;
            public bool Dirty;
            public int Count => _mem.Points.Count;

            public JsonSimCacheStore(string path)
            {
                _path = path;
                if (!File.Exists(path)) return;
                try
                {
                    var f = JsonUtility.FromJson<CacheFile>(File.ReadAllText(path));
                    for (int i = 0; i < Math.Min(f.keys.Count, f.points.Count); i++) _mem.Points[f.keys[i]] = f.points[i];
                }
                catch (Exception e) { Debug.LogWarning($"[SlotFive] forest sim cache unreadable, starting empty: {e.Message}"); }
            }

            public bool TryGet(string key, out SimPoint p) => _mem.TryGet(key, out p);
            public void Put(string key, SimPoint p) { _mem.Put(key, p); Dirty = true; }

            public void Save()
            {
                if (!Dirty) return;
                var f = new CacheFile();
                foreach (var kv in _mem.Points.OrderBy(k => k.Key, StringComparer.Ordinal)) { f.keys.Add(kv.Key); f.points.Add(kv.Value); }
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(_path, JsonUtility.ToJson(f));
                Dirty = false;
            }
        }

        private static JsonSimCacheStore _store;
        private static JsonSimCacheStore Store => _store ?? (_store = new JsonSimCacheStore(CachePath));

        public static SimOracle MakeOracle(ForestGenSettings s, out ForestRules forestRules)
        {
            var prog = SlotFiveProgressionMenu.LoadRules();
            var tuning = LoadTuning();
            var meta = LoadMeta();
            forestRules = new ForestRules();
            return new SimOracle(prog, tuning, meta, s.matches, 1, Store, RulesHash(prog, tuning, meta));
        }

        // ------------------------------------------------------------ generate / calibrate

        /// <summary>Sync roster, rank, generate (locked rows kept), save the asset and write the report. Returns a summary.</summary>
        [MenuItem("Slot Five/Forest Level Generator/Generate LT_Map01 (no measure)")]
        public static void GenerateMenu() => Debug.Log(Generate());

        public static string Generate(string path = TablePath)
        {
            var t = LoadOrCreateTable(path);
            SyncRoster(t);
            var oracle = MakeOracle(t.settings, out var fr);
            var res = Build(t, oracle, fr);
            Apply(t, res, oracle);
            string md = WriteReport(t);
            return $"{path}: {t.rows.Count} steps, {t.rows.Sum(r => r.spawns.Count)} rows, {t.warnings.Count} warnings, " +
                   $"measured rows {t.rows.Sum(r => r.spawns.Count(e => e.measured >= 0))}; report {md}";
        }

        private static GenResult Build(ForestLevelTable t, SimOracle oracle, ForestRules fr)
        {
            ForestLevelGenerator.Rank(t.settings, t.roster, oracle, oracle.Rules, oracle.Tuning, oracle.Meta);
            return ForestLevelGenerator.Generate(t.settings, t.roster, oracle, fr, t.rows);
        }

        private static void Apply(ForestLevelTable t, GenResult res, SimOracle oracle)
        {
            t.rows = res.Rows;
            t.warnings = res.Warnings;
            t.inputHash = ForestLevelGenerator.InputHash(t.settings, t.roster, oracle.RulesHash);
            t.generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            if (oracle.Runs > 0) t.msPerMatch = (float)(oracle.RunMs / (oracle.Runs * (double)oracle.Matches));
            t.Changed();
            EditorUtility.SetDirty(t);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// "Đo & hiệu chỉnh" for at most `seconds` (MCP calls time out past ~60 s): generate, measure the points the table
        /// needs (each row's level and its neighbours), generate again, until nothing is left or time is up. The cache keeps
        /// every point, so calling again continues. Returns "remaining N" (0 = done; the table and report are then final).
        /// </summary>
        public static string CalibrateFor(float seconds, string path = TablePath)
        {
            var t = LoadOrCreateTable(path);
            SyncRoster(t);
            var oracle = MakeOracle(t.settings, out var fr);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int measured = 0, remaining = 0;
            for (int pass = 0; pass < 50; pass++)
            {
                var res = Build(t, oracle, fr);
                var todo = ForestLevelGenerator.PointsToMeasure(t.settings, t.roster, res, oracle);
                remaining = todo.Count;
                if (todo.Count == 0) { Apply(t, res, oracle); break; }
                foreach (var q in todo)
                {
                    if (sw.Elapsed.TotalSeconds > seconds) break;
                    oracle.Measure(q);
                    measured++;
                    remaining--;
                }
                Store.Save();
                if (sw.Elapsed.TotalSeconds > seconds) { Apply(t, Build(t, oracle, fr), oracle); break; }
            }
            Store.Save();
            if (remaining == 0) WriteReport(t);
            return $"measured {measured} points this call ({oracle.RunMs / Math.Max(1, oracle.Runs * oracle.Matches):0.0} ms/match), remaining {remaining}, cache {Store.Count}";
        }

        [MenuItem("Slot Five/Forest Level Generator/Measure + Generate LT_Map01 (long)")]
        public static void CalibrateMenu()
        {
            try
            {
                for (int i = 0; i < 200; i++)
                {
                    string r = CalibrateFor(5f);
                    if (EditorUtility.DisplayCancelableProgressBar("Forest level generator", r, i / 200f)) break;
                    if (r.Contains("remaining 0")) { Debug.Log("[SlotFive] " + r); break; }
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ------------------------------------------------------------ old challenge (before the table)

        /// <summary>Win % of the old forest at a step (hero = reference of the table settings): normals = Map_01 stage monsters
        /// of the depth's third at ForestRules.LevelOf, elite = same at EliteLv, chief = map boss at ChiefLv, king = boss at
        /// KingLv. Measured with the same bot (cached). Returns markdown lines for the report.</summary>
        public static string MeasureOld(string path = TablePath)
        {
            var t = LoadOrCreateTable(path);
            var oracle = MakeOracle(t.settings, out var fr);
            var map = AssetDatabase.LoadAssetAtPath<MapDef>("Assets/SlotFive/Progression/Maps/Map_01.asset");
            if (map == null) return "Map_01 missing";
            var normals = map.stages.Select(s => s.monster).Where(m => m != null).Distinct().ToList();
            var boss = map.boss.monster;
            var walk = new ForestWalk(fr);
            var sb = new StringBuilder();
            sb.AppendLine("| Bậc (cũ) | Quái | Lv | Thắng |");
            sb.AppendLine("|---|---|---:|---:|");
            int h = t.settings.HeroLevelAt(1);
            double Run(MonsterDef m, int lv, bool bossFlag) => oracle.Measure(new DifficultyQuery("old_" + m.name, m, lv, h, 1f, 1f, bossFlag)).winPct;
            var normalWin = new List<double>();
            foreach (float d in new[] { 0.1f, 0.5f, 0.9f })
            {
                int zone = Mathf.Clamp((int)(d * 3f), 0, 2);
                int from = normals.Count * zone / 3, to = Mathf.Max(from + 1, normals.Count * (zone + 1) / 3);
                int lv = walk.LevelOf(ForestTier.Normal, d);
                for (int i = from; i < Mathf.Min(to, normals.Count); i++)
                {
                    double w = Run(normals[i], lv, false); normalWin.Add(w);
                    sb.AppendLine($"| Thường, độ sâu {d * 100:0}% | {normals[i].title} | {lv} | {w:0.#}% |");
                }
            }
            var eliteWin = normals.Select(m => Run(m, fr.EliteLv, false)).ToList();
            for (int i = 0; i < normals.Count; i++) sb.AppendLine($"| Tinh Anh | {normals[i].title} | {fr.EliteLv} | {eliteWin[i]:0.#}% |");
            double chief = Run(boss, fr.ChiefLv, true), king = Run(boss, fr.KingLv, true);
            sb.AppendLine($"| Thủ Lĩnh | {boss.title} | {fr.ChiefLv} | {chief:0.#}% |");
            sb.AppendLine($"| Yêu Vương | {boss.title} | {fr.KingLv} | {king:0.#}% |");
            sb.AppendLine();
            sb.AppendLine($"Trung bình cũ: Thường {normalWin.Average():0.#}%, Tinh Anh {eliteWin.Average():0.#}%, Thủ Lĩnh {chief:0.#}%, Yêu Vương {king:0.#}% (hero Lv {h}, {oracle.Matches} trận / dòng).");
            Store.Save();
            string md = sb.ToString();
            SetOldTable(ReportName(path), md);
            return md;
        }

        /// <summary>"Thử thách cũ" per table report name (QA 2026-12-04: one shared static put Map01's old challenge into
        /// every other table's report and wrote forest_&lt;other&gt;_old.md).</summary>
        private static readonly Dictionary<string, string> _oldTables = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Report name of a table asset: LT_Map01.asset -> Map01.</summary>
        public static string ReportName(string assetPath) => Path.GetFileNameWithoutExtension(assetPath).Replace("LT_", "");

        /// <summary>Remembers the old challenge of one table (MeasureOld; tests). Empty / null forgets it.</summary>
        public static void SetOldTable(string name, string md)
        {
            if (string.IsNullOrEmpty(md)) _oldTables.Remove(name);
            else _oldTables[name] = md;
        }

        /// <summary>The old challenge of this table only: measured this session, else forest_&lt;name&gt;_old.md, else null.</summary>
        public static string OldTableFor(string name)
        {
            if (_oldTables.TryGetValue(name, out var md)) return md;
            string file = Path.Combine(ReportDir, $"forest_{name}_old.md");
            return File.Exists(file) ? File.ReadAllText(file) : null;
        }

        // ------------------------------------------------------------ report

        public static string WriteReport(ForestLevelTable t)
        {
            string name = ReportName(AssetDatabase.GetAssetPath(t));
            var extra = new StringBuilder();
            extra.AppendLine($"Tạo lúc {t.generatedAt}, inputHash `{t.inputHash}`, bot {t.msPerMatch:0.0} ms / trận (lần đo gần nhất).");
            extra.AppendLine();
            extra.AppendLine("Luật gặp (art lead 2026-12-03): quái Thường gặp lại được nhiều lần. Mỗi Tinh Anh / Thủ Lĩnh chỉ gặp **1 lần mỗi lượt đi rừng** " +
                             "(cả map, xoá khi reset rừng); chỉ tính \"đã gặp\" khi **thắng**, thua thì còn gặp lại. Bậc hết con thì rơi xuống bậc dưới " +
                             "(Thủ Lĩnh → Tinh Anh → Thường). Mỗi con đặc biệt nằm ở đúng 1 dải bước. Yêu Vương luôn ở bước cuối.");
            string oldTable = OldTableFor(name);       // this table's only (was one static shared by every table)
            if (!string.IsNullOrEmpty(oldTable))
            {
                extra.AppendLine();
                extra.AppendLine("### Thử thách cũ (trước bảng, đo bằng cùng bot)");
                extra.AppendLine();
                extra.Append(oldTable);
                Directory.CreateDirectory(ReportDir);
                File.WriteAllText(Path.Combine(ReportDir, $"forest_{name}_old.md"), oldTable);
            }
            string md = ForestLevelGenerator.ToMarkdown(t.title, t.settings, t.roster, t.rows, new ForestRules(), t.warnings, extra.ToString());
            Directory.CreateDirectory(ReportDir);
            string mdPath = Path.Combine(ReportDir, $"forest_{name}.md").Replace('\\', '/');
            File.WriteAllText(mdPath, md);
            File.WriteAllText(Path.Combine(ReportDir, $"forest_{name}.csv"), ForestLevelGenerator.ToCsv(t.rows));
            return mdPath;
        }

        // ------------------------------------------------------------ scene

        /// <summary>Sets SlotFiveGame.forestTable in the open scene (SlotFive_Match3) and saves the scene.</summary>
        public static string AssignToScene(string path = TablePath)
        {
            var t = AssetDatabase.LoadAssetAtPath<ForestLevelTable>(path);
            var g = UnityEngine.Object.FindObjectOfType<SlotFiveGame>(true);
            if (t == null || g == null) return "table or SlotFiveGame missing";
            Undo.RecordObject(g, "Assign forest level table");
            g.forestTable = t;
            EditorUtility.SetDirty(g);
            EditorSceneManager.MarkSceneDirty(g.gameObject.scene);
            EditorSceneManager.SaveScene(g.gameObject.scene);
            return $"{g.gameObject.scene.path}: {g.name}.forestTable = {t.name}";
        }

        [MenuItem("Slot Five/Forest Level Generator/Window")]
        public static void OpenWindow() => ForestLevelGeneratorWindow.Open();
    }

    /// <summary>Placeholder monster portraits are single sprites (tools/slotfive_ui/monster_placeholders.py).</summary>
    public sealed class MonsterPlaceholderImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ForestLevelMenu.PlaceholderDir + "/")) return;
            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
