#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VfxKit;
using Object = UnityEngine.Object;

namespace SlotFiveForestFx
{
    // Forest walk event VFX (PREVIEW, not wired into the game yet; Docs/UI/forest-event-vfx/notes.md):
    // soft light motes drifting up from the forest path in front of the hero when the slot rolls EXP or a stat.
    // Built in metres on the screen plane XY (camera looks down +Z), 24 UI px = 1 m, like SF_Cast: the game parents
    // them under its 24 px/m VfxLayer in front of the Screen Space Camera canvas and they draw over it by sortingOrder.
    // Prefab origin = the point on the path (feet line); motes rise along +Y.
    // Variants keep the same effect (rising soft motes + twinkles + ground glow + faint icon) and differ in colour,
    // motion (straight column / ember flicker / spiral drift / slow pulse), timing and counts.
    public static class ForestMoteBuild
    {
        const string Root = "Assets/SlotFive/VFX/Forest";
        const string Lib = "Assets/Library/";
        const string IconDir = "Assets/SlotFive/Resources/SlotFive/Forest/";
        const string MoteTex = Lib + "glow/soft_round/glow_soft_round_004.png";     // small hot core + wide soft halo
        const string GlowTex = Lib + "glow/soft_round/glow_soft_round_016.png";     // very soft pool
        const string StarTex = Lib + "spark/star/spark_star_003.png";               // soft 4-point twinkle
        public const string PreviewDir = "Docs/UI/forest-event-vfx/preview";
        public const float PxPerMetre = 24f;

        // sortingOrder band 60..63 (SF_Cast uses 24 and 40..43; the canvas is 0)
        const int OrderGlow = 60, OrderMote = 61, OrderGlint = 62, OrderStar = 63, OrderIcon = 64;

        public sealed class Spec
        {
            public string Name, Icon;
            public Color Core, Rim, Glow;           // mote start colours (random between Core and Rim), ground glow
            public int Motes, Stars;
            public float Life, LifeMin, Rise, RiseMin, SizeMin, SizeMax, Width;
            public float Orbital, DriftX, Noise;    // spiral, sideways wind, flicker / wobble
            public float EmitTime;                  // motes are emitted over this long
            public float GlowW, GlowH, GlowLife;
            public bool GlowPulse;
        }

        public static readonly Spec[] Specs =
        {
            // EXP: warm gold, straight calm column (reads as "gold dust")
            new Spec { Name = "Exp", Icon = "T_SF_Forest_Exp",
                Core = new Color(1f, 0.9f, 0.5f), Rim = new Color(1f, 0.68f, 0.18f), Glow = new Color(1f, 0.72f, 0.3f, 0.55f),
                Motes = 16, Stars = 4, Life = 1.25f, LifeMin = 0.95f, Rise = 6.30f, RiseMin = 4.20f, SizeMin = 0.75f, SizeMax = 1.31f, Width = 2.6f,
                Orbital = 0f, DriftX = 0f, Noise = 0.25f, EmitTime = 0.35f, GlowW = 4.2f, GlowH = 1.3f, GlowLife = 1.1f },
            // Cường lực: coral / ember orange, faster narrower rise with flicker like embers, shorter
            new Spec { Name = "Str", Icon = "T_SF_Forest_Strength",
                Core = new Color(1f, 0.78f, 0.55f), Rim = new Color(1f, 0.38f, 0.26f), Glow = new Color(1f, 0.35f, 0.22f, 0.5f),
                Motes = 20, Stars = 2, Life = 1.05f, LifeMin = 0.8f, Rise = 7.80f, RiseMin = 5.40f, SizeMin = 0.56f, SizeMax = 1.06f, Width = 1.9f,
                Orbital = 0f, DriftX = 0f, Noise = 0.9f, EmitTime = 0.28f, GlowW = 3.4f, GlowH = 1.1f, GlowLife = 0.9f },
            // Thân pháp: cyan-mint, wider spiral drift (wind), light and quick
            new Spec { Name = "Agi", Icon = "T_SF_Forest_Agility",
                Core = new Color(0.78f, 1f, 0.97f), Rim = new Color(0.3f, 0.92f, 0.95f), Glow = new Color(0.25f, 0.85f, 0.9f, 0.45f),
                Motes = 16, Stars = 5, Life = 1.25f, LifeMin = 0.95f, Rise = 5.40f, RiseMin = 3.60f, SizeMin = 0.62f, SizeMax = 1.12f, Width = 3.0f,
                Orbital = 2.4f, DriftX = 0.6f, Noise = 0.35f, EmitTime = 0.4f, GlowW = 4.6f, GlowH = 1.1f, GlowLife = 1.0f },
            // Thể lực: spring green (matches the green Vitality icon), fewer bigger motes, slow, glow pulses twice like a heartbeat
            new Spec { Name = "Vit", Icon = "T_SF_Forest_Vitality",
                Core = new Color(0.86f, 1f, 0.7f), Rim = new Color(0.42f, 0.95f, 0.45f), Glow = new Color(0.4f, 0.95f, 0.45f, 0.55f),
                Motes = 11, Stars = 3, Life = 1.5f, LifeMin = 1.2f, Rise = 4.50f, RiseMin = 3.15f, SizeMin = 0.85f, SizeMax = 1.30f, Width = 3.0f,
                Orbital = 0f, DriftX = 0f, Noise = 0.15f, EmitTime = 0.45f, GlowW = 4.6f, GlowH = 1.5f, GlowLife = 1.4f, GlowPulse = true },
        };

        public static string PrefabPath(Spec s) => Root + "/Prefabs/VFX_SF_ForestMote_" + s.Name + ".prefab";

        [MenuItem("Slot Five/VFX/Forest Mote/Build Prefabs")]
        public static void BuildAll()
        {
            VfxBuildKit.EnsureFolders(Root, "Materials", "Prefabs", "Scenes");
            // Alpha blend for motes + glow: additive on the magenta path turned gold / red into pink-white (preview v1).
            var glow = VfxBuildKit.Material(Root + "/Materials/M_SF_ForestMote_Glow.mat", VfxBlend.Alpha, Load(GlowTex));
            var mote = VfxBuildKit.Material(Root + "/Materials/M_SF_ForestMote_Mote.mat", VfxBlend.Alpha, Load(MoteTex));
            var star = VfxBuildKit.Material(Root + "/Materials/M_SF_ForestMote_Star.mat", VfxBlend.Additive, Load(StarTex));
            var glint = VfxBuildKit.Material(Root + "/Materials/M_SF_ForestMote_Glint.mat", VfxBlend.Additive, Load(MoteTex));
            var notes = new List<string>();
            foreach (var s in Specs)
            {
                var icon = VfxBuildKit.Material(Root + "/Materials/M_SF_ForestMote_Icon" + s.Name + ".mat", VfxBlend.Alpha, Load(IconDir + s.Icon + ".png"));
                var prefab = Build(s, glow, mote, glint, star, icon);
                foreach (var n in VfxBuildKit.RuleChecks(prefab)) notes.Add(s.Name + ": " + n);
            }
            AssetDatabase.SaveAssets();
            if (notes.Count > 0) throw new InvalidOperationException("ForestMote rule errors:\n" + string.Join("\n", notes));
            Debug.Log("[ForestMote] 4 prefabs built OK");
        }

        static GameObject Build(Spec s, Material glowM, Material moteM, Material glintM, Material starM, Material iconM)
        {
            var go = new GameObject("VFX_SF_ForestMote_" + s.Name);

            // 1. Motes (root): soft dots rising from a thin strip on the path, fade in, drift, fade out.
            var ps = VfxBuildKit.ParticleOn(go, moteM, s.Life, 1f, Color.white);
            var main = ps.main;
            main.duration = s.EmitTime + 0.05f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(s.LifeMin, s.Life);
            main.startSize = new ParticleSystem.MinMaxCurve(s.SizeMin, s.SizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(s.Core, s.Rim);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = s.Motes;
            Emit(ps, s.Motes, s.EmitTime);
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(s.Width, 0.5f, 0.01f);
            sh.position = new Vector3(0f, 0.35f, 0f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.25f + s.DriftX, 0.25f + s.DriftX);
            vel.y = new ParticleSystem.MinMaxCurve(s.RiseMin, s.Rise);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            if (s.Orbital > 0f)
            {
                vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalY = new ParticleSystem.MinMaxCurve(s.Orbital * 0.7f, s.Orbital);   // spiral around the column (seen as a side-to-side sway)
                vel.radial = new ParticleSystem.MinMaxCurve(0.2f, 0.2f);
            }
            vel.speedModifier = new ParticleSystem.MinMaxCurve(1f, VfxBuildKit.AnimCurve(0f, 1f, 0.5f, 0.75f, 1f, 0.35f));   // ease out: slow down as they rise
            if (s.Noise > 0f)
            {
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = s.Noise;
                noise.frequency = 0.8f;
                noise.scrollSpeed = 0.6f;
                noise.quality = ParticleSystemNoiseQuality.Low;
                noise.separateAxes = true;
                noise.strengthX = s.Noise; noise.strengthY = s.Noise * 0.3f; noise.strengthZ = 0f;
                noise.sizeAmount = s.Noise > 0.5f ? 0.35f : 0f;       // embers flicker in size
            }
            VfxBuildKit.ColorOverLifetime(ps, new[] { Color.white }, 0f, 0f, 0.14f, 1f, 0.6f, 0.85f, 1f, 0f);
            VfxBuildKit.SizeOverLifetime(ps, 0f, 0.5f, 0.2f, 1f, 1f, 0.45f);
            ps.GetComponent<ParticleSystemRenderer>().sortingOrder = OrderMote;

            // 2. Ground glow: one soft flat pool on the path where the motes come from.
            var gl = VfxBuildKit.Particle(go.transform, "Glow", glowM, s.GlowLife, 1f, s.Glow);
            var gm = gl.main;
            gm.maxParticles = 1;
            gm.startSize3D = true;
            gm.startSizeX = s.GlowW; gm.startSizeY = s.GlowH; gm.startSizeZ = 1f;
            gl.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            if (s.GlowPulse) VfxBuildKit.ColorOverLifetime(gl, new[] { Color.white }, 0f, 0f, 0.15f, 1f, 0.32f, 0.45f, 0.5f, 0.95f, 0.72f, 0.4f, 1f, 0f);
            else VfxBuildKit.ColorOverLifetime(gl, new[] { Color.white }, 0f, 0f, 0.15f, 1f, 0.55f, 0.7f, 1f, 0f);
            VfxBuildKit.SizeOverLifetime(gl, 0f, 0.6f, 0.3f, 1f, 1f, 1.1f);
            gl.GetComponent<ParticleSystemRenderer>().sortingOrder = OrderGlow;

            // 2b. Glints: small additive hot dots rising with the motes (the soft alpha motes alone looked dull on the path).
            var gt = VfxBuildKit.Particle(go.transform, "Glint", glintM, s.Life, 1f, Color.white);
            var gtm = gt.main;
            int nGlint = Mathf.Max(4, s.Motes / 2);
            gtm.duration = s.EmitTime + 0.05f;
            gtm.startLifetime = new ParticleSystem.MinMaxCurve(s.LifeMin * 0.85f, s.Life * 0.9f);
            gtm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            gtm.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(s.Core, Color.white, 0.4f), s.Core);
            gtm.maxParticles = nGlint;
            Emit(gt, nGlint, s.EmitTime);
            var gsh = gt.shape;
            gsh.enabled = true;
            gsh.shapeType = ParticleSystemShapeType.Box;
            gsh.scale = new Vector3(s.Width * 0.85f, 0.5f, 0.01f);
            gsh.position = new Vector3(0f, 0.35f, 0f);
            var gv = gt.velocityOverLifetime;
            gv.enabled = true;
            gv.space = ParticleSystemSimulationSpace.Local;
            gv.x = new ParticleSystem.MinMaxCurve(-0.3f + s.DriftX, 0.3f + s.DriftX);
            gv.y = new ParticleSystem.MinMaxCurve(s.RiseMin * 1.05f, s.Rise * 1.1f);
            gv.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            if (s.Orbital > 0f)
            {
                gv.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                gv.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                gv.orbitalY = new ParticleSystem.MinMaxCurve(s.Orbital * 0.7f, s.Orbital);
                gv.radial = new ParticleSystem.MinMaxCurve(0.2f, 0.2f);
            }
            gv.speedModifier = new ParticleSystem.MinMaxCurve(1f, VfxBuildKit.AnimCurve(0f, 1f, 0.5f, 0.75f, 1f, 0.35f));
            var gn = gt.noise;                       // flicker = the "lung linh"
            gn.enabled = true;
            gn.strength = Mathf.Max(0.3f, s.Noise);
            gn.frequency = 1.2f;
            gn.scrollSpeed = 1.5f;
            gn.quality = ParticleSystemNoiseQuality.Low;
            gn.sizeAmount = 0.6f;
            VfxBuildKit.ColorOverLifetime(gt, new[] { Color.white }, 0f, 0f, 0.12f, 1f, 0.35f, 0.55f, 0.55f, 1f, 0.8f, 0.5f, 1f, 0f);
            VfxBuildKit.SizeOverLifetime(gt, 0f, 0.6f, 0.2f, 1f, 1f, 0.4f);
            gt.GetComponent<ParticleSystemRenderer>().sortingOrder = OrderGlint;

            // 3. Twinkles: a few soft stars that blink once or twice inside the cloud.
            var st = VfxBuildKit.Particle(go.transform, "Twinkle", starM, 0.7f, 1f, s.Core);
            var sm = st.main;
            sm.duration = 0.6f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            sm.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            sm.maxParticles = s.Stars;
            var se = st.emission;
            se.SetBursts(new[] { new ParticleSystem.Burst(0.12f, (short)s.Stars, (short)s.Stars, 1, 0.01f) });
            se.rateOverTime = 0f;
            var ssh = st.shape;
            ssh.enabled = true;
            ssh.shapeType = ParticleSystemShapeType.Box;
            ssh.scale = new Vector3(s.Width * 0.9f, 3.2f, 0.01f);
            ssh.position = new Vector3(0f, 2.6f, 0f);
            var sv = st.velocityOverLifetime;
            sv.enabled = true;
            sv.space = ParticleSystemSimulationSpace.Local;
            sv.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            sv.y = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            sv.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            VfxBuildKit.ColorOverLifetime(st, new[] { Color.white }, 0f, 0f, 0.2f, 1f, 0.4f, 0.25f, 0.6f, 0.9f, 1f, 0f);
            VfxBuildKit.SizeOverLifetime(st, 0f, 0.3f, 0.2f, 1f, 0.4f, 0.55f, 0.6f, 0.95f, 1f, 0.2f);
            st.GetComponent<ParticleSystemRenderer>().sortingOrder = OrderStar;

            // 4. Faint icon in the middle of the cloud: fades in, rises a little, fades out (alpha blended, never full opacity).
            var ic = VfxBuildKit.Particle(go.transform, "Icon", iconM, 1.0f, 1.2f, new Color(1f, 1f, 1f, 0.6f));
            var im = ic.main;
            im.maxParticles = 1;
            im.startDelay = 0.1f;
            ic.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            var iv = ic.velocityOverLifetime;
            iv.enabled = true;
            iv.space = ParticleSystemSimulationSpace.Local;
            iv.x = new ParticleSystem.MinMaxCurve(1f, VfxBuildKit.AnimCurve(0f, 0f, 1f, 0f));
            iv.y = new ParticleSystem.MinMaxCurve(1f, VfxBuildKit.AnimCurve(0f, 1.6f, 1f, 0.3f));
            iv.z = new ParticleSystem.MinMaxCurve(1f, VfxBuildKit.AnimCurve(0f, 0f, 1f, 0f));
            VfxBuildKit.ColorOverLifetime(ic, new[] { Color.white }, 0f, 0f, 0.2f, 1f, 0.65f, 0.9f, 1f, 0f);
            VfxBuildKit.SizeOverLifetime(ic, 0f, 0.7f, 0.25f, 1f, 1f, 1.05f);
            ic.GetComponent<ParticleSystemRenderer>().sortingOrder = OrderIcon;

            return VfxBuildKit.SavePrefab(go, PrefabPath(s));
        }

        /// <summary>Motes come in three small bursts over emitTime (a soft swell, not one pop).</summary>
        static void Emit(ParticleSystem ps, int count, float emitTime)
        {
            int a = Mathf.CeilToInt(count * 0.4f), b = Mathf.CeilToInt(count * 0.35f), c = Mathf.Max(0, count - a - b);
            var e = ps.emission;
            e.rateOverTime = 0f;
            e.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, (short)a),
                new ParticleSystem.Burst(emitTime * 0.5f, (short)b),
                new ParticleSystem.Burst(emitTime, (short)c),
            });
        }

        static Texture2D Load(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t == null) throw new InvalidOperationException("Texture not found: " + path);
            return t;
        }

        // ------------------------------------------------------------ preview (forest band + hero, frames to PNG)

        // Band 540 x 300 UI px (SlotFiveLayout.ForestBand), feet line 230 px from the band top, hero x 150, effect x 405 (3/4).
        const float BandW = 540f, BandH = 300f, PathY = 230f, HeroX = 150f, FxX = 405f, HeroH = 118f;
        const string PreviewScene = Root + "/Scenes/ForestMote_Preview.unity";

        static Vector3 BandToWorld(float x, float y) => new Vector3((x - BandW / 2f) / PxPerMetre, (BandH / 2f - y) / PxPerMetre, 0f);

        [MenuItem("Slot Five/VFX/Forest Mote/Capture Preview Frames")]
        public static void CapturePreview()
        {
            var open = EditorSceneManager.GetActiveScene();
            if (open.isDirty) throw new InvalidOperationException("Active scene has unsaved changes; save it first: " + open.path);
            string back = open.path;
            Texture2D loopTexRef = null; TextureWrapMode wrapBack = TextureWrapMode.Clamp;
            try
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cam = new GameObject("PreviewCamera").AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = BandH / 2f / PxPerMetre;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 50f;

                // forest band: same uv crop as SlotFiveGame.Forest (bottom 90 % of the loop, width by aspect)
                var loopTex = Load(IconDir + "T_SF_ForestLoop.png");
                loopTexRef = loopTex;
                var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
                bg.name = "ForestBand";
                Object.DestroyImmediate(bg.GetComponent<Collider>());
                bg.transform.position = new Vector3(0f, 0f, 1f);
                bg.transform.localScale = new Vector3(BandW / PxPerMetre, BandH / PxPerMetre, 1f);
                var bgMat = new Material(Shader.Find("Unlit/Texture")) { mainTexture = loopTex };
                float uW = (BandW / BandH) * 0.9f / (loopTex.width / (float)loopTex.height);
                bgMat.mainTextureScale = new Vector2(uW, 0.9f);
                wrapBack = loopTex.wrapMode;
                loopTex.wrapMode = TextureWrapMode.Repeat;      // as the game does at runtime; restored below, importer untouched
                bgMat.mainTextureOffset = new Vector2(0.12f, 0f);
                bg.GetComponent<MeshRenderer>().sharedMaterial = bgMat;

                // hero: first idle frame, standing height 118 px, feet at (150, 230)
                var set = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/SlotFive/Resources/SlotFive/PlayerSpriteAnim.asset");
                Sprite heroSprite = null; float frameSize = 256, standH = 153; Vector2 origin = new Vector2(137, 218);
                if (set != null)
                {
                    var so = new SerializedObject(set);
                    frameSize = so.FindProperty("frameSize").intValue;
                    standH = so.FindProperty("standHeightPx").floatValue;
                    origin = so.FindProperty("originPx").vector2Value;
                    string def = so.FindProperty("defaultClip").stringValue;
                    var clips = so.FindProperty("clips");
                    for (int i = 0; i < clips.arraySize && heroSprite == null; i++)
                    {
                        var c = clips.GetArrayElementAtIndex(i);
                        if (c.FindPropertyRelative("name").stringValue != def) continue;
                        var fr = c.FindPropertyRelative("frames");
                        if (fr.arraySize > 0) heroSprite = fr.GetArrayElementAtIndex(0).objectReferenceValue as Sprite;
                    }
                }
                if (heroSprite != null)
                {
                    var hero = new GameObject("Hero").AddComponent<SpriteRenderer>();
                    hero.sprite = heroSprite;
                    float ppu = heroSprite.pixelsPerUnit;
                    float s = (frameSize * HeroH / standH / PxPerMetre) / (heroSprite.rect.width / ppu);
                    var feetPix = new Vector2(origin.x * heroSprite.rect.width / frameSize, (frameSize - origin.y) * heroSprite.rect.height / frameSize);
                    var off = (feetPix - heroSprite.pivot) / ppu * s;
                    hero.transform.localScale = Vector3.one * s;
                    hero.transform.position = BandToWorld(HeroX, PathY) - new Vector3(off.x, off.y, 0f) + new Vector3(0f, 0f, 0.5f);
                }

                EditorSceneManager.SaveScene(scene, PreviewScene);

                const int W = 1080, H = 600, Fps = 30; const float Dur = 1.6f;
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
                var frame = new Texture2D(W, H, TextureFormat.RGB24, false);
                cam.targetTexture = rt;
                try
                {
                    // background only (reference)
                    Grab(cam, rt, frame, Path.Combine(PreviewDir, "frames", "bg.png"));
                    foreach (var sp in Specs)
                    {
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(sp));
                        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                        inst.transform.position = BandToWorld(FxX, PathY);
                        var root = inst.GetComponent<ParticleSystem>();
                        string dir = Path.Combine(PreviewDir, "frames", sp.Name);
                        Directory.CreateDirectory(dir);
                        int n = Mathf.RoundToInt(Dur * Fps);
                        for (int i = 0; i <= n; i++)
                        {
                            float t = i / (float)Fps;
                            root.Simulate(t, true, true, true);
                            Grab(cam, rt, frame, Path.Combine(dir, $"f_{i:000}.png"));
                        }
                        Object.DestroyImmediate(inst);
                    }
                }
                finally
                {
                    RenderTexture.active = null;
                    cam.targetTexture = null;
                    rt.Release();
                    Object.DestroyImmediate(rt);
                    Object.DestroyImmediate(frame);
                }
                // keep a demo of the Exp variant in the saved preview scene
                var demo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(Specs[0])));
                demo.transform.position = BandToWorld(FxX, PathY);
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), PreviewScene);
                Debug.Log("[ForestMote] preview frames written to " + PreviewDir + "/frames");
            }
            finally
            {
                if (loopTexRef != null) loopTexRef.wrapMode = wrapBack;
                if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
            }
        }

        static void Grab(Camera cam, RenderTexture rt, Texture2D frame, string path)
        {
            cam.Render();
            RenderTexture.active = rt;
            frame.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            frame.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, frame.EncodeToPNG());
        }
    }
}
#endif
