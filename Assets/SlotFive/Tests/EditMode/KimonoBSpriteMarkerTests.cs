using NUnit.Framework;
using UnityEngine;

namespace SlotFive.Tests
{
    /// <summary>
    /// Kimono B sheets after the hand-drawn in-betweens (2026-12-02, tools/slotfive_ui/insert_inbetweens.py): the
    /// imported PlayerSpriteAnim keeps each clip's length, and the key frames (attack hit, skill take-off / hit) keep
    /// the start times SlotFiveHeroSpine uses (spriteAtkHitTime 0.233, spriteJumpMoveFrom 0.283,
    /// spriteJumpHitTime = spriteJumpMoveTo 0.566), so the slash frame still lands on the impact.
    /// </summary>
    public class KimonoBSpriteMarkerTests
    {
        static SpriteAnimSet.Clip Clip(string name)
        {
            var set = Resources.Load<SpriteAnimSet>("SlotFive/PlayerSpriteAnim");
            Assert.IsNotNull(set, "Resources/SlotFive/PlayerSpriteAnim missing (Slot Five > Import Kimono B Sprite Anim)");
            var c = set.Get(name);
            Assert.IsNotNull(c, name);
            return c;
        }

        static int Total(SpriteAnimSet.Clip c) { int t = 0; foreach (var d in c.durationsMs) t += d; return t; }

        static int StartOf(SpriteAnimSet.Clip c, int frame) { int t = 0; for (int i = 0; i < frame; i++) t += c.durationsMs[i]; return t; }

        [TestCase("attack", 765, "hit", 233)]
        [TestCase("skill", 1433, "takeoff", 283)]
        [TestCase("skill", 1433, "hit", 566)]
        [TestCase("hit", 584, "recover", 250)]   // SpriteHit: no restart before the recover frame
        [TestCase("die", 1292, "kneel", 250)]    // die: kneel, then the forward fall (face-down, 2026-12-02)
        [TestCase("die", 1292, "fall", 542)]
        [TestCase("die", 1292, "rest", 750)]     // the held last frame (lying face-down)
        public void KeyFrame_StartsAtTheHeroSpineTime(string clip, int totalMs, string marker, int ms)
        {
            var c = Clip(clip);
            Assert.AreEqual(totalMs, Total(c), "clip length kept");
            Assert.AreEqual(ms, c.Marker(marker, -1f), "marker");
            int f = SpriteSheetAnimator.FrameAt(c, ms);
            Assert.AreEqual(ms, StartOf(c, f), "the marker is the start of the frame shown at that time");
        }

        [TestCase("idle", 3300)]
        // run v4 (2026-12-03, Docs/UI/kimono-b-run-v4/, art lead approved): 8-pose cycle 560 ms, start 337, stop 350.
        [TestCase("run_start", 337)]
        [TestCase("run", 560)]
        [TestCase("run_stop", 350)]
        [TestCase("die", 1292)]
        public void ClipLength_Kept(string clip, int totalMs) => Assert.AreEqual(totalMs, Total(Clip(clip)));

        /// <summary>idle (2026-12-02 "gen lại các ảnh để mượt như vậy, kèm chớp mắt", tools/slotfive_ui/make_idle_breath.py):
        /// every frame warped from idle frame 0: frame 0 100 ms + two 1.6 s breaths at 100 ms steps, one blink (half 50 /
        /// closed 60 / half 50 / open 40) mid exhale of breath 2 = 35 frames, 3300 ms; the loop replays frames 1..last =
        /// 3200 ms. Frame 0 and the last frame are the same sheet cell (the exact f0 pixels, the N pose).</summary>
        [Test]
        public void Idle_BreathBlinkSheet_TimingAndSeam()
        {
            var c = Clip("idle");
            Assert.AreEqual(35, c.frames.Length);
            Assert.AreEqual(3300, Total(c));
            Assert.AreEqual(3200, Total(c) - c.durationsMs[0], "loop period = 2 breaths");
            Assert.AreEqual(100, c.durationsMs[0]);
            int blink = 0;
            foreach (var d in c.durationsMs) if (d != 100) blink += d;
            Assert.AreEqual(200, blink, "blink frames 50 + 60 + 50 + 40");
            Assert.AreEqual(2400f, c.Marker("blink", -1f), "blink starts mid exhale of breath 2");
            var f0 = c.frames[0]; var last = c.frames[c.frames.Length - 1];
            Assert.AreEqual(f0.texture, last.texture);
            Assert.AreEqual(f0.rect, last.rect, "last frame == frame 0 (loop seam / next clip)");
            Assert.AreEqual(0f, f0.rect.x); Assert.AreEqual(f0.texture.height - 512f, f0.rect.y, "frame 0 = cell 0");
            Assert.AreEqual(f0.rect, c.frames[8].rect, "mid breath (s = 0) is f0 too");
            Assert.AreEqual("N", c.enterPose); Assert.AreEqual("N", c.exitPose);
        }

        [Test]
        public void Marker_FallsBackWithoutMarkers()
        {
            var c = new SpriteAnimSet.Clip();
            Assert.AreEqual(233f, c.Marker("hit", 233f));
            c.markerNames = new[] { "hit" }; c.markerMs = new[] { 250 };
            Assert.AreEqual(250f, c.Marker("hit", 233f));
            Assert.AreEqual(9f, c.Marker("land", 9f));
        }
    }
}
