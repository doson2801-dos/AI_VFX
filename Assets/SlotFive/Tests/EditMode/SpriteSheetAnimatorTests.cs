using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SlotFive.Tests
{
    public class SpriteSheetAnimatorTests
    {
        static Sprite S(string n) { var t = new Texture2D(2, 2); var s = Sprite.Create(t, new Rect(0, 0, 2, 2), Vector2.zero); s.name = n; return s; }

        static SpriteAnimSet MakeSet(out Sprite N, out Sprite R1)
        {
            N = S("N"); R1 = S("R1");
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
                C("die", false, "N", "end", N, S("d1"), S("d2")),
            };
            return set;
        }

        static (SpriteSheetAnimator, UnityEngine.UI.Image) Make(SpriteAnimSet set)
        {
            var go = new GameObject("a", typeof(RectTransform));
            var img = go.AddComponent<UnityEngine.UI.Image>();
            var a = go.AddComponent<SpriteSheetAnimator>(); a.set = set; a.target = img; a.ResetTo("idle");
            return (a, img);
        }

        static List<string> Run(SpriteSheetAnimator a, UnityEngine.UI.Image img, int steps)
        {
            var seen = new List<string>();
            for (int i = 0; i < steps; i++) { a.Tick(100); seen.Add(a.Current + ":" + img.sprite.name); }
            return seen;
        }

        [Test]
        public void Attack_WaitsForTheIdleBoundary_ThenReturnsToIdle_NoPop()
        {
            var set = MakeSet(out _, out _); var (a, img) = Make(set);
            a.Tick(100);                       // idle frame 1
            a.Play("attack");
            var seen = Run(a, img, 8);
            // idle i2, N (idle end == attack start), attack a1, a2, N (attack end == idle start), idle i1 ...
            CollectionAssert.AreEqual(new[] { "idle:i2", "idle:N", "attack:a1", "attack:a2", "attack:N", "idle:i1", "idle:i2", "idle:N" }, seen);
        }

        [Test]
        public void Run_GoesThroughRunStart_AndBackThroughRunStop()
        {
            var set = MakeSet(out _, out _); var (a, img) = Make(set);
            a.Play("run");
            var seen = Run(a, img, 6);
            CollectionAssert.AreEqual(new[] { "idle:i1", "idle:i2", "idle:N", "run_start:rs1", "run_start:R1", "run:r1" }, seen);
            a.Play("idle");
            seen = Run(a, img, 6);
            CollectionAssert.AreEqual(new[] { "run:r2", "run:R1", "run_stop:re1", "run_stop:N", "idle:i1", "idle:i2" }, seen);
        }

        [Test]
        public void Die_IsSticky_AndHoldsItsLastFrame()
        {
            var set = MakeSet(out _, out _); var (a, img) = Make(set);
            a.Play("die");
            var seen = Run(a, img, 8);
            Assert.AreEqual("die:d2", seen[seen.Count - 1]);
            a.Play("attack");
            Run(a, img, 4);
            Assert.AreEqual("die", a.Current);
        }
    }
}
