using Spine.Unity;
using UnityEditor;
using UnityEngine;

namespace SlotFive.SpineHero.Editor
{
    /// <summary>
    /// Menu Slot Five → Build Hero Spine Prefab: makes Resources/HeroSpine/HeroSpineGraphic.prefab (SkeletonGraphic +
    /// SkeletonAnimation on anim_SkeletonData, PMA SkeletonGraphicDefault material) that <see cref="SlotFiveHeroSpine"/>
    /// puts on the player fighter. Re-run after replacing the export in Resources/HeroSpine (anim.json / atlas / png).
    /// </summary>
    public static class SlotFiveHeroSpineSetup
    {
        public const string Dir = "Assets/SlotFive/Spine/Resources/HeroSpine";
        public const string DataPath = Dir + "/anim_SkeletonData.asset";
        public const string PrefabPath = Dir + "/HeroSpineGraphic.prefab";
        public const string ArtDir = "Assets/SlotFive/Spine/Art";
        public const string OutlineMatPath = ArtDir + "/M_HeroOutline.mat";
        public const string OutlineSourcePath =
            "Packages/com.esotericsoftware.spine.spine-unity/Runtime/spine-unity/Materials/UI-PMATexture/SkeletonGraphicDefaultOutline.mat";
        // Art lead 2026-12-01: no outline on the hero ("bỏ viền"), a stronger foot ring instead.
        public static readonly Color PlayerRing = new Color(0.3f, 0.75f, 1f, 1f);
        public static readonly Color FoeRing = new Color(1f, 0.3f, 0.3f, 1f);
        public static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.7f);
        public const string MaterialPath =
            "Packages/com.esotericsoftware.spine.spine-unity/Runtime/spine-unity/Materials/UI-PMATexture/SkeletonGraphicDefault.mat";

        [MenuItem("Slot Five/Build Hero Spine Prefab")]
        public static void Build()
        {
            var data = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(DataPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (data == null || mat == null)
            {
                Debug.LogError("[SlotFive] hero Spine: thiếu " + (data == null ? DataPath : MaterialPath));
                return;
            }
            var go = new GameObject("HeroSpineGraphic", typeof(RectTransform));
            var c = SkeletonGraphic.AddSkeletonGraphicAnimationComponents(go, data, mat);
            c.skeletonRenderer.raycastTarget = false;
            var anim = c.skeletonAnimation;
            anim.AnimationName = "idle";
            anim.loop = true;
            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            var sk = data.GetSkeletonData(true);
            Debug.Log($"[SlotFive] hero Spine prefab: {PrefabPath} ({sk.Animations.Count} anim, cao {sk.Height:0})");
        }

        /// <summary>
        /// Art lead 2026-12-01 (hero sank into the floor): warm light outline around the skeleton, from the Spine
        /// outline material, outline width in screen px.
        /// </summary>
        public static Material OutlineMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(OutlineMatPath);
            if (mat != null) return mat;
            var src = AssetDatabase.LoadAssetAtPath<Material>(OutlineSourcePath);
            if (src == null) { Debug.LogWarning("[SlotFive] hero Spine: thiếu " + OutlineSourcePath); return null; }
            mat = new Material(src) { name = "M_HeroOutline" };
            mat.SetFloat("_UseScreenSpaceOutlineWidth", 1f);
            mat.EnableKeyword("_USE_SCREENSPACE_OUTLINE_WIDTH");
            mat.SetFloat("_OutlineWidth", 3.5f);
            mat.SetColor("_OutlineColor", new Color(1f, 0.95f, 0.8f, 0.95f));
            AssetDatabase.CreateAsset(mat, OutlineMatPath);
            return mat;
        }

        /// <summary>Team ring (stays at home) and contact shadow (follows the hero) under the fighter's feet.</summary>
        private static void AddGround(RectTransform fighter, Side side)
        {
            float w = fighter.rect.width;
            foreach (var (name, file, color, width, aspect) in new[]
            {
                (SlotFiveHeroSpine.RingName, "T_SF_HeroRing.png", side == Side.Player ? PlayerRing : FoeRing, 1.05f, 160f / 512f),
                (SlotFiveHeroSpine.ShadowName, "T_SF_HeroShadow.png", ShadowColor, 0.7f, 72f / 256f),
            })
            {
                var prev = fighter.Find(name);
                if (prev != null) Object.DestroyImmediate(prev.gameObject);
                var spr = LoadSprite(ArtDir + "/" + file);
                var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(fighter, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(w * width, w * width * aspect);
                rt.anchoredPosition = new Vector2(0f, w * 0.02f);
                var img = go.GetComponent<UnityEngine.UI.Image>();
                img.sprite = spr;
                img.color = color;
                img.raycastTarget = false;
            }
        }

        private static Sprite LoadSprite(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>2026-12-01: the merged scene is the only Slot Five scene left.</summary>
        public static readonly string[] Scenes = { "Assets/SlotFive/Scenes/SlotFive_UI_Merged.unity" };

        /// <summary>
        /// Menu Slot Five → Put Hero Spine In Scenes (art lead 2026-12-01: "để luôn ra hierarchy"): in every Slot Five
        /// scene, a HeroSpine prefab instance under PlayerFighter and FoeFighter (foe: Initial Flip X) and one
        /// <see cref="SlotFiveHeroSpine"/> per side on the game object; the old fighter picture is made transparent.
        /// Re-runnable (replaces what it placed before). Slot Five → Build Scene / Build UI Compare Scenes rebuild the
        /// scenes without them: run this menu again afterwards.
        /// </summary>
        [MenuItem("Slot Five/Put Hero Spine In Scenes")]
        public static void PutInScenes()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SlotFive] Thoát Play trước."); return; }
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) Build();
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            string active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            var log = new System.Text.StringBuilder();
            foreach (var path in Scenes)
            {
                if (!System.IO.File.Exists(path)) continue;
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
                var game = Object.FindObjectOfType<SlotFiveGame>(true);
                if (game == null) { log.AppendLine(path + ": không có SlotFiveGame"); continue; }
                var stage = game.transform.Find(SlotFiveGame.CanvasName + "/Stage");
                foreach (var old in game.GetComponents<SlotFiveHeroSpine>()) Object.DestroyImmediate(old);
                foreach (var side in new[] { Side.Player, Side.Foe })
                {
                    var fighter = stage != null ? stage.Find(side == Side.Player ? "PlayerFighter" : "FoeFighter") as RectTransform : null;
                    if (fighter == null) { log.AppendLine(path + ": thiếu fighter " + side); continue; }
                    var prev = fighter.Find(SlotFiveHeroSpine.ChildName);
                    if (prev != null) Object.DestroyImmediate(prev.gameObject);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, fighter);
                    go.name = SlotFiveHeroSpine.ChildName;
                    var graphic = go.GetComponent<SkeletonGraphic>();
                    AddGround(fighter, side);
                    go.transform.SetAsLastSibling();             // hero over its ring and shadow
                    var comp = game.gameObject.AddComponent<SlotFiveHeroSpine>();
                    comp.side = side;
                    SlotFiveHeroSpine.Fit((RectTransform)go.transform, graphic, fighter, comp.heightFill);
                    graphic.initialFlipX = side == Side.Foe;
                    graphic.Initialize(true);
                    var img = fighter.GetComponent<UnityEngine.UI.Image>();
                    if (img != null) { var c = img.color; c.a = 0f; img.color = c; }
                }
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                log.AppendLine(path + ": ok");
            }
            if (!string.IsNullOrEmpty(active)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(active);
            Debug.Log("[SlotFive] hero Spine trong scene:\n" + log);
        }
    }
}
