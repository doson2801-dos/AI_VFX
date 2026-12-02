using System.Collections.Generic;
using System.IO;
using UnityEditor;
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
                var metas = new List<SpriteMetaData>();
                for (int i = 0; i < j.frames.Length; i++)
                {
                    var f = j.frames[i];
                    metas.Add(new SpriteMetaData
                    {
                        name = $"kb_{name}_{i:00}",
                        rect = new Rect(f.x, texH - f.y - f.h, f.w, f.h),
                        alignment = (int)SpriteAlignment.Custom,
                        pivot = new Vector2(j.origin.x / f.w, 1f - j.origin.y / f.h),
                    });
                }
#pragma warning disable 618
                imp.spritesheet = metas.ToArray();
#pragma warning restore 618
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
                    clip.frames[i] = sprites[$"kb_{name}_{i:00}"];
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

        public static void BuildBatch()
        {
            Build();
            EditorApplication.Exit(0);
        }
    }
}
