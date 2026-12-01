using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>
    /// Menu Slot Five → Build UI Compare Scenes (2026-11-30): two copies of SlotFive.unity to compare the UI art from
    /// the Drive (Assets/SlotFive/Art) with this machine's older art (Assets/SlotFive/Art_Local), both with a PLAY gate
    /// (<see cref="SlotFivePlayGate"/>). Re-runnable: both scenes are made again from SlotFive.unity each time, so run
    /// Slot Five → Build Scene first. SlotFive.unity itself is not changed.
    ///  1. Import settings of every Art_Local image are copied from the image with the same relative path under Art.
    ///  2. SlotFive_UI_Drive.unity = SlotFive.unity + gate.
    ///  3. SlotFive_UI_Local.unity = same, every Sprite / Texture reference into Art/ swapped to Art_Local/ when that file
    ///     exists (Images, Sprite / Sprite[] fields of SlotFiveGame and any other component); Drive-only files are kept.
    ///  4. Both scenes go into Build Settings right after SlotFive.unity.
    /// </summary>
    public static class SlotFiveUiCompareBuild
    {
        public const string ArtRoot = SlotFiveSceneBuild.Root + "/Art/";
        public const string LocalRoot = SlotFiveSceneBuild.Root + "/Art_Local/";
        public const string DriveScene = SlotFiveSceneBuild.Root + "/Scenes/SlotFive_UI_Drive.unity";
        public const string LocalScene = SlotFiveSceneBuild.Root + "/Scenes/SlotFive_UI_Local.unity";
        public const string MergedScene = SlotFiveSceneBuild.Root + "/Scenes/SlotFive_UI_Merged.unity";

        /// <summary>
        /// Art lead 2026-11-30, merged scene: icons and the 7x7 board come from the Drive set, every other UI image from
        /// Art_Local. Path is relative to Art/.
        /// </summary>
        public static bool KeepDriveInMerged(string rel)
        {
            string file = Path.GetFileName(rel);
            return rel.StartsWith("Icons/") || file.StartsWith("T_SF_Icon") || file.StartsWith("T_SF_Board")
                || file.StartsWith("T_SF_Reel") || file == "T_SF_Cell.png";
        }

        [MenuItem("Slot Five/Build Merged Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SlotFive] Thoát Play trước."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SlotFiveSceneBuild.ScenePath) == null)
            {
                Debug.LogError("[SlotFive] Chưa có " + SlotFiveSceneBuild.ScenePath + ", chạy Slot Five → Build Scene trước.");
                return;
            }

            // Art lead 2026-12-01: only the merged scene is kept (Drive / Local scenes deleted) and it carries hand work
            // (hero Spine, ring, panel off, background, layout): rebuilding it from SlotFive.unity throws that away.
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MergedScene) != null &&
                !EditorUtility.DisplayDialog("Slot Five",
                    "Dựng lại " + MergedScene + " từ SlotFive.unity?\n\nMọi chỉnh sửa trong scene Merged (hero Spine, nền, " +
                    "layout, panel ẩn…) sẽ mất.", "Dựng lại", "Huỷ"))
                return;
            string import = MatchImportSettings();
            MakeScene(MergedScene, swapToLocal: true, out string merged, KeepDriveInMerged);
            AddToBuildSettings();
            EditorSceneManager.OpenScene(MergedScene, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[SlotFive] UI merged scene: " + MergedScene + "\n" + import + "\nMerged: " + merged);
        }

        // ------------------------------------------------------------ import settings

        /// <summary>Copies the importer of Art/&lt;rel&gt; onto Art_Local/&lt;rel&gt; for every image present in both.</summary>
        public static string MatchImportSettings()
        {
            int changed = 0, same = 0;
            var noPair = new List<string>();
            var resized = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { LocalRoot.TrimEnd('/') }))
            {
                string local = AssetDatabase.GUIDToAssetPath(guid);
                string drive = ArtRoot + local.Substring(LocalRoot.Length);
                var src = AssetImporter.GetAtPath(drive) as TextureImporter;
                var dst = AssetImporter.GetAtPath(local) as TextureImporter;
                if (dst == null) continue;
                if (src == null) { noPair.Add(local.Substring(LocalRoot.Length)); continue; }

                string before = EditorJsonUtility.ToJson(dst);
                var settings = new TextureImporterSettings();
                src.ReadTextureSettings(settings);
                // Same 9-slice in proportion when the two images do not have the same size.
                var sz = PngSize(drive);
                var dz = PngSize(local);
                if (sz.x > 0 && dz.x > 0 && sz != dz)
                {
                    var b = settings.spriteBorder;
                    float kx = dz.x / (float)sz.x, ky = dz.y / (float)sz.y;
                    settings.spriteBorder = new Vector4(Mathf.Round(b.x * kx), Mathf.Round(b.y * ky), Mathf.Round(b.z * kx), Mathf.Round(b.w * ky));
                    resized.Add($"{local.Substring(LocalRoot.Length)} ({sz.x}x{sz.y} → {dz.x}x{dz.y})");
                }
                dst.SetTextureSettings(settings);
                dst.maxTextureSize = src.maxTextureSize;
                dst.textureCompression = src.textureCompression;
                dst.crunchedCompression = src.crunchedCompression;
                dst.compressionQuality = src.compressionQuality;
                foreach (var platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
                {
                    var p = src.GetPlatformTextureSettings(platform);
                    p.name = platform;
                    dst.SetPlatformTextureSettings(p);
                }
                if (src.spriteImportMode == SpriteImportMode.Multiple && sz == dz)
                {
#pragma warning disable 618
                    dst.spritesheet = src.spritesheet;
#pragma warning restore 618
                }
                if (EditorJsonUtility.ToJson(dst) == before) { same++; continue; }
                dst.SaveAndReimport();
                changed++;
            }
            string msg = $"Import settings Art_Local: {changed} ảnh đổi, {same} ảnh đã giống.";
            if (resized.Count > 0) msg += "\n  Khác cỡ (border 9-slice co giãn theo tỉ lệ): " + string.Join(", ", resized);
            if (noPair.Count > 0) msg += "\n  Không có bản cùng tên trong Art: " + string.Join(", ", noPair);
            return msg;
        }

        private static Vector2Int PngSize(string assetPath)
        {
            try
            {
                using (var f = File.OpenRead(assetPath))
                {
                    var h = new byte[24];
                    if (f.Read(h, 0, 24) < 24 || h[1] != 'P' || h[2] != 'N' || h[3] != 'G') return Vector2Int.zero;
                    int w = (h[16] << 24) | (h[17] << 16) | (h[18] << 8) | h[19];
                    int ht = (h[20] << 24) | (h[21] << 16) | (h[22] << 8) | h[23];
                    return new Vector2Int(w, ht);
                }
            }
            catch (IOException) { return Vector2Int.zero; }
        }

        // ------------------------------------------------------------ scenes

        private static void MakeScene(string path, bool swapToLocal, out string report,
            System.Func<string, bool> keepDrive = null)
        {
            report = "";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null) AssetDatabase.DeleteAsset(path);
            if (!AssetDatabase.CopyAsset(SlotFiveSceneBuild.ScenePath, path))
            {
                Debug.LogError("[SlotFive] Không chép được scene sang " + path);
                return;
            }
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var game = Object.FindObjectOfType<SlotFiveGame>(true);
            if (game == null) { Debug.LogError("[SlotFive] " + path + ": không có SlotFiveGame."); return; }

            if (swapToLocal) report = SwapToLocal(scene, keepDrive);
            ShowFullUi(game);

            // 2026-12-01: no PLAY gate any more ("bỏ chữ play đi"), the match starts right away.
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
        }

        /// <summary>
        /// Art lead 2026-11-30: the compare scenes show the whole UI. Turns on the background, HP bars, name tags, bottom
        /// panel, its buttons and the turn banner (saved inactive in the Drive scene). The old 4x4 reel frame stays hidden:
        /// match-3 hides it on purpose; the spare reel cells, shield bars and legend are driven by the game.
        /// </summary>
        /// <summary>Bottom panel objects: its frame, turn banner and the ? / Nhanh / hint / Trận mới buttons.</summary>
        public static readonly string[] BottomPanel = { "Panel", "TurnBanner", "sf-help", "sf-fast", "sf-spin", "sf-new" };

        private static void ShowFullUi(SlotFiveGame game)
        {
            var stage = game.transform.Find(SlotFiveGame.CanvasName + "/Stage");
            if (stage == null) return;
            foreach (var name in new[] { "BackgroundClip", "PlayerHud", "PlayerTag", "FoeHud", "FoeTag" })
            {
                var t = stage.Find(name);
                if (t != null) t.gameObject.SetActive(true);
                else Debug.LogWarning("[SlotFive] compare scenes: không thấy " + name);
            }
            // Art lead 2026-12-01: no bottom panel any more ("không cần board ui bên dưới nữa"); keys still work.
            foreach (var name in BottomPanel)
            {
                var t = stage.Find(name);
                if (t != null) t.gameObject.SetActive(false);
            }
        }

        /// <summary>Points every Sprite / Texture reference into Art/ at the Art_Local/ file with the same relative path.</summary>
        private static string SwapToLocal(UnityEngine.SceneManagement.Scene scene, System.Func<string, bool> keepDrive = null)
        {
            int swapped = 0;
            var kept = new SortedSet<string>();
            var cache = new Dictionary<Object, Object>();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                var so = new SerializedObject(c);
                var p = so.GetIterator();
                bool dirty = false;
                while (p.Next(true))
                {
                    if (p.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var obj = p.objectReferenceValue;
                    if (!(obj is Sprite) && !(obj is Texture2D)) continue;
                    string path = AssetDatabase.GetAssetPath(obj);
                    if (!path.StartsWith(ArtRoot)) continue;
                    if (keepDrive != null && keepDrive(path.Substring(ArtRoot.Length))) { kept.Add(path.Substring(ArtRoot.Length)); continue; }
                    if (!cache.TryGetValue(obj, out var local))
                    {
                        local = FindLocal(obj, LocalRoot + path.Substring(ArtRoot.Length));
                        cache[obj] = local;
                    }
                    if (local == null) { kept.Add(path.Substring(ArtRoot.Length)); continue; }
                    p.objectReferenceValue = local;
                    dirty = true;
                    swapped++;
                }
                if (dirty) so.ApplyModifiedPropertiesWithoutUndo();
            }
            string msg = $"Scene Local: đổi {swapped} tham chiếu sang Art_Local.";
            if (kept.Count > 0) msg += "\n  Giữ bản Drive (Art_Local không có): " + string.Join(", ", kept);
            return msg;
        }

        private static Object FindLocal(Object driveObj, string localPath)
        {
            if (!File.Exists(localPath)) return null;
            if (driveObj is Texture2D) return AssetDatabase.LoadAssetAtPath<Texture2D>(localPath);
            Sprite first = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(localPath))
            {
                if (!(a is Sprite s)) continue;
                if (s.name == driveObj.name) return s;
                if (first == null) first = s;
            }
            return first;
        }

        private static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == DriveScene || s.path == LocalScene || s.path == MergedScene);
            scenes.Insert(0, new EditorBuildSettingsScene(MergedScene, true));   // the game's only scene (2026-12-01)
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
