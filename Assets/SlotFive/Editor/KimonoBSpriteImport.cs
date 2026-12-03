using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>Slices the kimono swordsman B sprite sheets (Art/Characters/KimonoB/kb_*.png + kb_*.json, made by
    /// Docs/UI/hero-concept/kimono_b/scripts/sprite_cut.py) into frame-size sprites (from the JSON, 512) with the feet as pivot, and builds
    /// Resources/SlotFive/PlayerSpriteAnim.asset (SpriteAnimSet) that SlotFiveGame plays on the player fighter.</summary>
    public static class KimonoBSpriteImport
    {
        const string Dir = "Assets/SlotFive/Art/Characters/KimonoB";
        const string SetPath = "Assets/SlotFive/Resources/SlotFive/PlayerSpriteAnim.asset";
        static readonly string[] Clips = { "idle", "run_start", "run", "run_stop", "attack", "skill", "hit", "die" };

        [System.Serializable] class FrameJ { public int x, y, w, h, duration_ms; }
        [System.Serializable] class MarkerJ { public string name; public int ms; }
        [System.Serializable] class OriginJ { public float x, y; }
        [System.Serializable] class ClipJ { public bool loop; public string enter_pose, exit_pose; public OriginJ origin; public int[] frame_size; public FrameJ[] frames; public MarkerJ[] markers; }

        [MenuItem("Slot Five/Import Kimono B Sprite Anim")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            if (set == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SetPath));
                set = ScriptableObject.CreateInstance<SpriteAnimSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            set.clips.Clear();
            int frameSize = 256;
            foreach (var name in Clips)
            {
                string png = $"{Dir}/kb_{name}.png";
                var j = JsonUtility.FromJson<ClipJ>(File.ReadAllText($"{Dir}/kb_{name}.json"));
                var imp = (TextureImporter)AssetImporter.GetAtPath(png);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Multiple;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 4096;
                imp.npotScale = TextureImporterNPOTScale.None;
                var tex = new Texture2D(2, 2); tex.LoadImage(File.ReadAllBytes(png));
                int texH = tex.height; Object.DestroyImmediate(tex);
                // One sprite per distinct cell. Frames that repeat a cell (idle breath / blink holds) share its sprite:
                // two sprites with the same rect get non-deterministic IDs ("Importer generated inconsistent result"),
                // so after a fresh import on another machine the anim set pointed at missing sprites and the hero
                // flashed white (2026-12-03).
                // Sprites are written through the sprite data provider with a spriteID derived from the sprite name,
                // so the IDs stored in the .meta (and the anim set's references) are the same on every machine and
                // every reimport. The old `imp.spritesheet = ...` left new sprites with spriteID / internalID 0, Unity
                // made random ones on each import, and a fresh checkout showed white frames (2026-12-03).
                var rects = new List<SpriteRect>();
                var cellOf = new string[j.frames.Length];
                var byRect = new Dictionary<string, string>();
                for (int i = 0; i < j.frames.Length; i++)
                {
                    var f = j.frames[i];
                    string key = $"{f.x},{f.y},{f.w},{f.h}";
                    if (byRect.TryGetValue(key, out var shared)) { cellOf[i] = shared; continue; }
                    string sn = $"kb_{name}_{i:00}";
                    byRect[key] = cellOf[i] = sn;
                    rects.Add(new SpriteRect
                    {
                        name = sn,
                        spriteID = StableId(sn),
                        rect = new Rect(f.x, texH - f.y - f.h, f.w, f.h),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(j.origin.x / f.w, 1f - j.origin.y / f.h),
                    });
                }
                imp.SaveAndReimport();                       // apply the importer settings first (Multiple mode)
                var factory = new SpriteDataProviderFactories();
                factory.Init();
                var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
                dp.InitSpriteEditorDataProvider();
                dp.SetSpriteRects(rects.ToArray());
                var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
                if (names != null)
                    names.SetNameFileIdPairs(rects.ConvertAll(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
                dp.Apply();
                imp.SaveAndReimport();
                var sprites = new Dictionary<string, Sprite>();
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(png))
                    if (o is Sprite s) sprites[s.name] = s;
                var clip = new SpriteAnimSet.Clip
                {
                    name = name, loop = j.loop, enterPose = j.enter_pose, exitPose = j.exit_pose,
                    frames = new Sprite[j.frames.Length], durationsMs = new int[j.frames.Length],
                };
                var mk = j.markers ?? new MarkerJ[0];
                clip.markerNames = System.Array.ConvertAll(mk, m => m.name);
                clip.markerMs = System.Array.ConvertAll(mk, m => m.ms);
                for (int i = 0; i < j.frames.Length; i++)
                {
                    clip.frames[i] = sprites[cellOf[i]];
                    clip.durationsMs[i] = j.frames[i].duration_ms;
                }
                set.clips.Add(clip);
                set.originPx = new Vector2(j.origin.x, j.origin.y);
                if (j.frame_size != null && j.frame_size.Length > 0) frameSize = j.frame_size[0];
            }
            set.frameSize = frameSize;                      // 512 since 2026-12-02 (sharper sabre)
            set.standHeightPx = 153f * frameSize / 256f;
            set.defaultClip = "idle";
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"KimonoBSpriteImport: {set.clips.Count} clips -> {SetPath}");
        }

        /// <summary>Same GUID for the same sprite name on every machine.</summary>
        static GUID StableId(string spriteName)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
            {
                var h = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes("SlotFive.KimonoB/" + spriteName));
                return new GUID(System.BitConverter.ToString(h).Replace("-", "").ToLowerInvariant());
            }
        }

        public static void BuildBatch()
        {
            Build();
            EditorApplication.Exit(0);
        }
    }
}
