using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SlotFive.Tests
{
    /// <summary>Additions used by the hero sprite mode (SlotFiveHeroSpine): speed, Cut, reversed Then, ShowAt.</summary>
    public class SpriteSheetAnimatorHeroTests
    {
        static Sprite S(string n) { var t = new Texture2D(2, 2); var s = Sprite.Create(t, new Rect(0, 0, 2, 2), Vector2.zero); s.name = n; return s; }

        static (SpriteSheetAnimator, UnityEngine.UI.Image) Make()
        {
            var N = S("N"); var R1 = S("R1");
            var set = ScriptableObject.CreateInstance<SpriteAnimSet>();
            SpriteAnimSet.Clip C(string name, bool loop, string en, string ex, params Sprite[] f)
            {
                var d = new int[f.Length]; for (int i = 0; i < d.Length; i++) d[i] = 100;
                return new SpriteAnimSet.Clip { name = name, loop = loop, enterPose = en, exitPose = ex, frames = f, durationsMs = d };
            }
            set.clips = new List<SpriteAnimSet.Clip>
            {
                C("idle", true, "N", "N", N, S("i1"), S("i2"), N),
                C("run_start", false, "N", "R1", N, S("rs1"), R1),
                C("run", true, "R1", "R1", R1, S("r1"), S("r2"), R1),
                C("run_stop", false, "R1", "N", R1, S("re1"), N),
                C("attack", false, "N", "N", N, S("a1"), S("a2"), N),
                C("hit", false, "N", "N", N, S("h1"), N),
            };
            var go = new GameObject("a", typeof(RectTransform));
            var img = go.AddComponent<UnityEngine.UI.Image>();
            var a = go.AddComponent<SpriteSheetAnimator>(); a.set = set; a.target = img; a.ResetTo("idle");
            return (a, img);
        }

        static List<string> Run(SpriteSheetAnimator a, UnityEngine.UI.Image img, int steps, float dt = 100)
        {
            var seen = new List<string>();
            for (int i = 0; i < steps; i++) { a.Tick(dt); seen.Add(a.Current + ":" + img.sprite.name); }
            return seen;
        }

        [Test]
        public void Speed_ScalesFrameTime()
        {
            var (a, img) = Make();
            a.speed = 2f;
            CollectionAssert.AreEqual(new[] { "idle:i1", "idle:i2" }, Run(a, img, 2, 50));
        }

        [Test]
        public void Cut_SwitchesAtOnce()
        {
            var (a, img) = Make();
            a.Tick(100);
            a.Cut("hit");
            Assert.AreEqual("hit:N", a.Current + ":" + img.sprite.name);
            CollectionAssert.AreEqual(new[] { "hit:h1", "hit:N", "idle:i1" }, Run(a, img, 3));
        }

        [Test]
        public void Reversed_RunBack_ChainsPoses()
        {
            var (a, img) = Make();
            a.Cut("run_stop", reverse: true);          // N -> R1 backwards
            a.Then("run", reverse: true);
            var seen = Run(a, img, 5);
            CollectionAssert.AreEqual(new[] { "run_stop:re1", "run_stop:R1", "run:r2", "run:r1", "run:R1" }, seen);
            a.ClearQueue();
            a.Then("run_start", reverse: true);        // R1 -> N backwards, then idle by itself
            seen = Run(a, img, 4);
            CollectionAssert.AreEqual(new[] { "run_start:rs1", "run_start:N", "idle:i1", "idle:i2" }, seen);
        }

        [Test]
        public void ShowAt_PicksFrameByTime_AndHolds()
        {
            var (a, img) = Make();
            a.ShowAt("attack", 250);
            Assert.AreEqual("attack:a2", a.Current + ":" + img.sprite.name);
            a.Tick(500);
            Assert.AreEqual("attack:a2", a.Current + ":" + img.sprite.name);
            Assert.AreEqual(400f, a.ClipMs("attack"));
        }
    }
}
