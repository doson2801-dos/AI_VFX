#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using VfxKit;

namespace SFCast
{
    // Slot Five sword rain (Docs/VFX/SF_SwordRain/Plan.md, art lead approved 2026-11-29): one sword per matched blade
    // icon flies from that icon and stabs the target fighter. Three prefabs on the screen plane XY, metres (24 px = 1 m),
    // all along local +X with the particle (= the sword TIP) at the root: the game moves / rotates the root.
    //   VFX_SF_SwordProj  - flying sword qi (blade, spine, aura, wake), destroyed by the game when it lands
    //   VFX_SF_SwordImpact - shard burst, sparks, shards and ring where a sword hits (the sword itself vanishes at once)
    //   VFX_SF_SwordFinal - the one impact flash, spawned with the last sword only
    public static class SFSwordRainBuild
    {
        const string Root = "Assets/VFX/SF_SwordRain";
        const string Lib = "Assets/Library/";
        // Sword qi: no solid sword, only additive light in the shape of a pointed blade (art lead 2026-11-29).
        static readonly Color Aura = new Color(0.1f, 0.35f, 1f, 0.55f);     // deep blue outer energy
        static readonly Color Body = new Color(0.3f, 0.7f, 1f, 0.95f);       // cyan blade
        static readonly Color Edge = new Color(1f, 1f, 1f, 1f);             // white spine and tip
        static readonly Color Wake = new Color(0.3f, 0.65f, 1f, 0.85f);
        static readonly Color Spark = new Color(0.75f, 0.9f, 1f, 1f);
        static readonly float[] ProjTimes = { 0.02f, 0.08f, 0.14f };
        static readonly float[] HitTimes = { 0.02f, 0.06f, 0.1f, 0.18f, 0.28f };

        [MenuItem("VFX/SF_SwordRain/Build")]
        public static void Build()
        {
            if (!VfxBuildKit.ConfirmSceneSwitch()) return;
            VfxBuildKit.StrictRules = true;
            VfxBuildKit.EnsureFolders(Root, "Materials", "Prefabs", "Scenes", "Textures");

            var arrow = Mat("Arrow", Lib + "trail/streak/trail_streak_003.png");
            var spine = Mat("Spine", Lib + "trail/streak/trail_streak_005.png");
            var tail = Mat("Tail", Lib + "trail/streak/trail_streak_004.png");

            // ---- flying sword qi
            var proj = new GameObject("VFX_SF_SwordProj");
            Stretched(proj, arrow, 6f, 1.45f, 4f, Body, 52);                                             // K1 blade
            Stretched(Layer(proj, "Edge", 0f), spine, 6f, 0.9f, 6f, Edge, 53);                          // K1b spine / tip
            Stretched(Layer(proj, "Aura", 0.2f), arrow, 6f, 2.2f, 2.6f, Aura, 51);                          // K1c aura
            Stretched(Layer(proj, "Wake", -2.4f), tail, 6f, 2.6f, 2.6f, Wake, 50);                          // K2 wake
            Guard(proj, spine, 6f, 54);                                                                // K1d cross-guard
            Finish(proj, "SwordProj", ProjTimes, t => new Vector3(-3f + 30f * t, 0f, 0f));

            // The art lead hand-edits VFX_SF_SwordImpact (2026-11-29): never overwrite it (or its materials) from code.
            // Delete the prefab to rebuild the version below.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/VFX_SF_SwordImpact.prefab") != null)
                Debug.Log("[SF_SwordRain] VFX_SF_SwordImpact kept (hand-edited by the art lead); not rebuilt");
            else
            {
                // ---- impact on the body: the sword vanishes; thin ring + 3 sparkles (art lead 2026-11-29 removed the big
                //      centre sparkle and the small spray) (K3). The ring is the root.
                var hit = new GameObject("VFX_SF_SwordImpact");
                var ring = VfxBuildKit.ParticleOn(hit, Mat("Ring", Lib + "ring/thin/ring_thin_002.png"), 0.25f, 5f, Wake);
                var rm = ring.main;
                rm.maxParticles = 1;
                ring.GetComponent<ParticleSystemRenderer>().sortingOrder = 53;
                VfxBuildKit.SizeOverLifetime(ring, 0f, 0.25f, 1f, 1f);
                VfxBuildKit.AlphaOverLifetime(ring, 0f, 1f, 1f, 0f);

                var shards = VfxBuildKit.Particle(hit.transform, "Shards", Mat("Shards", Lib + "spark/star/spark_star_003.png"), 0.35f, 2f, Body);
                VfxBuildKit.Burst(shards, 3);                         // a few sparkles near the hit
                var s = shards.shape;
                s.enabled = true;
                s.shapeType = ParticleSystemShapeType.Circle;
                s.radius = 3f;
                var sm = shards.main;
                sm.startDelay = 0.05f;
                sm.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
                shards.GetComponent<ParticleSystemRenderer>().sortingOrder = 57;
                VfxBuildKit.SizeOverLifetime(shards, 0f, 0.2f, 0.35f, 1f, 1f, 0f);
                Finish(hit, "SwordImpact", HitTimes, null);
            }

            // ---- appear: energy gathers in the icon's cell just as the sword forms (K5)
            var appear = new GameObject("VFX_SF_SwordAppear");
            var gather = VfxBuildKit.ParticleOn(appear, Mat("Gather", Lib + "ring/thin/ring_thin_002.png"), 0.26f, 8f, Edge);   // root: ring closing in
            var gm = gather.main;
            gm.maxParticles = 1;
            gather.GetComponent<ParticleSystemRenderer>().sortingOrder = 45;
            VfxBuildKit.SizeOverLifetime(gather, 0f, 1f, 1f, 0.2f);
            VfxBuildKit.AlphaOverLifetime(gather, 0f, 0f, 0.3f, 1f, 1f, 0.3f);
            var glow = VfxBuildKit.Particle(appear.transform, "Glow", Mat("Glow", Lib + "glow/soft_round/glow_soft_round_013.png"), 0.34f, 4f, Aura);
            var lm = glow.main;
            lm.maxParticles = 1;
            glow.GetComponent<ParticleSystemRenderer>().sortingOrder = 46;
            VfxBuildKit.SizeOverLifetime(glow, 0f, 0.3f, 0.45f, 1f, 1f, 0.8f);
            VfxBuildKit.AlphaOverLifetime(glow, 0f, 0f, 0.35f, 0.55f, 1f, 0f);
            var glint = VfxBuildKit.Particle(appear.transform, "Glint", Mat("Glint", Lib + "spark/star/spark_star_009.png"), 0.18f, 3.4f, Edge);
            var tm = glint.main;
            tm.maxParticles = 1;
            tm.startDelay = 0.12f;                        // a glint as the blade is complete
            glint.GetComponent<ParticleSystemRenderer>().sortingOrder = 59;
            VfxBuildKit.SizeOverLifetime(glint, 0f, 0.2f, 0.35f, 1f, 1f, 0.2f);
            Finish(appear, "SwordAppear", HitTimes, null);

            // ---- final impact flash (last sword only)
            var final = new GameObject("VFX_SF_SwordFinal");
            var flash = VfxBuildKit.ParticleOn(final, Mat("Final", Lib + "impact/flash_spiky/impact_flash_spiky_014.png"), 0.18f, 3.8f, Spark);  // K4
            var fm = flash.main;
            fm.maxParticles = 1;
            flash.GetComponent<ParticleSystemRenderer>().sortingOrder = 58;
            VfxBuildKit.SizeOverLifetime(flash, 0f, 0.3f, 0.25f, 1f, 1f, 0.75f);
            VfxBuildKit.AlphaOverLifetime(flash, 0f, 1f, 0.45f, 0.85f, 1f, 0f);
            Finish(final, "SwordFinal", HitTimes, null);

            AssetDatabase.SaveAssets();
            Debug.Log("[SF_SwordRain] Appear / Proj / Impact / Final built OK");
        }

        public static void BuildBatch() => VfxBuildKit.RunBatch(Build);

        /// <summary>
        /// One Stretched quad with its head (texture left edge) at the particle, trailing back along -X: the particle drifts
        /// with a tiny +X velocity only to orient the quad.
        /// </summary>
        static ParticleSystem Stretched(GameObject go, Material m, float life, float width, float lengthScale, Color color, int order)
        {
            var ps = VfxBuildKit.ParticleOn(go, m, life, width, color);
            var main = ps.main;
            main.maxParticles = 1;
            main.duration = life;
            main.startSpeed = 0.01f;
            main.startRotation = 0f;
            var s = ps.shape;
            s.enabled = true;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 0f;
            s.radius = 0.0001f;
            s.rotation = new Vector3(0f, 90f, 0f);        // cone +Z -> +X: flight direction
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = lengthScale;
            r.velocityScale = 0f;
            r.cameraVelocityScale = 0f;
            r.pivot = Vector3.zero;
            r.maxParticleSize = 50f;
            r.sortingOrder = order;
            return ps;
        }

        /// <summary>Short bar of energy across the blade near its rear: reads as the sword's guard.</summary>
        static ParticleSystem Guard(GameObject root, Material m, float life, int order)
        {
            const float width = 1.3f, length = 3.4f;
            var go = Layer(root, "Guard", -4.2f);
            go.transform.localPosition = new Vector3(-4.2f, length / 2f, 0f);       // head at the top, trailing down
            var ps = Stretched(go, m, life, width, length / width, Body, order);
            var s = ps.shape;
            s.rotation = new Vector3(-90f, 0f, 0f);                                  // cone +Z -> +Y
            return ps;
        }

        static GameObject Layer(GameObject root, string name, float x)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(x, 0f, 0f);
            return go;
        }

        static Texture2D Load(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t == null) throw new InvalidOperationException("Texture not found: " + path);
            return t;
        }

        /// <summary>Stock additive material; shared Library textures are only loaded, never re-imported.</summary>
        static Material Mat(string name, string texturePath) =>
            VfxBuildKit.Material(Root + "/Materials/M_SF_SwordRain_" + name + ".mat", VfxBlend.Additive, Load(texturePath));

        static void Finish(GameObject root, string name, float[] times, Func<float, Vector3> motion)
        {
            var prefab = VfxBuildKit.SavePrefab(root, Root + "/Prefabs/VFX_SF_" + name + ".prefab");
            VfxBuildKit.Finish(prefab, Root, "SF_" + name, times, new Vector3(-1f, 0f, -9f), new Vector3(-1f, 0f, 0f), motion);
        }
    }
}
#endif
