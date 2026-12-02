using NUnit.Framework;
using SlotFive.SpineHero;
using UnityEngine;

namespace SlotFive.Tests
{
    /// <summary>
    /// Hero sprite hit (2026-12-02 "chạy anim hit cho cả các tác động của nguyên tố"): every damage cast that lands on
    /// the Player (volt / sét icon 1 and the other elements too, shield-blocked too, not dodged) asks for the hit clip;
    /// at home it plays at once, away it waits for the hero to be home (the move is not cut). Idle breath locked to the
    /// idle loop.
    /// </summary>
    public class SlotFiveHeroHitTests
    {
        static Cast Damage(int icon, Side target, bool dodged = false, int absorbed = 0) =>
            new Cast { Icon = icon, Kind = Kind.Damage, Target = target, Value = 10, Dodged = dodged, Absorbed = absorbed };

        [TestCase(0)]
        [TestCase(1)]   // volt / sét
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]   // blade
        public void DamageCast_OnPlayer_WantsHit(int icon)
        {
            Assert.IsTrue(SlotFiveHeroSpine.CastWantsHit(Damage(icon, Side.Player), Side.Player));
            Assert.IsTrue(SlotFiveHeroSpine.CastWantsHit(Damage(icon, Side.Player, absorbed: 10), Side.Player), "shield-blocked still hits");
        }

        [Test]
        public void VoltCasts_AllWantHit_ExceptDodged_OrOtherSide_OrNotDamage()
        {
            for (int tier = 0; tier <= 4; tier++)
            {
                var c = Damage(1, Side.Player); c.Tier = tier; c.Crit = tier % 2 == 0;
                Assert.IsTrue(SlotFiveHeroSpine.CastWantsHit(c, Side.Player), "tier " + tier);
            }
            Assert.IsFalse(SlotFiveHeroSpine.CastWantsHit(Damage(1, Side.Player, dodged: true), Side.Player), "dodged");
            Assert.IsFalse(SlotFiveHeroSpine.CastWantsHit(Damage(1, Side.Foe), Side.Player), "lands on the foe");
            Assert.IsFalse(SlotFiveHeroSpine.CastWantsHit(new Cast { Icon = 5, Kind = Kind.Heal, Target = Side.Player }, Side.Player), "heal");
            Assert.IsFalse(SlotFiveHeroSpine.CastWantsHit(new Cast { Icon = 6, Kind = Kind.Shield, Target = Side.Player }, Side.Player), "shield");
        }

        [Test]
        public void DecideHit_AtHome_CutsNow_Away_Pends()
        {
            Assert.AreEqual(SlotFiveHeroSpine.HitAction.Cut, SlotFiveHeroSpine.DecideHit(true, "idle", 500f, 250f));
            Assert.AreEqual(SlotFiveHeroSpine.HitAction.Cut, SlotFiveHeroSpine.DecideHit(true, "hit", 300f, 250f), "hit past recover restarts");
            Assert.AreEqual(SlotFiveHeroSpine.HitAction.AlreadyHit, SlotFiveHeroSpine.DecideHit(true, "hit", 100f, 250f));
            Assert.AreEqual(SlotFiveHeroSpine.HitAction.AfterBridge, SlotFiveHeroSpine.DecideHit(true, "run_start", 50f, 250f));
            Assert.AreEqual(SlotFiveHeroSpine.HitAction.Pending, SlotFiveHeroSpine.DecideHit(false, "attack", 100f, 250f), "attack not cut");
            Assert.AreEqual(SlotFiveHeroSpine.HitAction.Pending, SlotFiveHeroSpine.DecideHit(false, "skill", 100f, 250f), "jump not cut");
            Assert.AreEqual(SlotFiveHeroSpine.HitAction.Pending, SlotFiveHeroSpine.DecideHit(false, "run", 100f, 250f), "glide not cut");
            Assert.AreEqual(SlotFiveHeroSpine.HitAction.Ignore, SlotFiveHeroSpine.DecideHit(true, "die", 100f, 250f));
        }

        [Test]
        public void IdleBreath_OneCyclePerIdleLoop_Continuous_InRange()
        {
            var set = Resources.Load<SpriteAnimSet>("SlotFive/PlayerSpriteAnim");
            Assert.IsNotNull(set);
            var idle = set.Get("idle");
            float s0 = SpriteSheetAnimator.FrameStartMs(idle, 1), end = SpriteSheetAnimator.ClipMs(idle);
            const float amp = 0.012f;
            Assert.AreEqual(SlotFiveHeroSpine.IdleBreathScale(idle, s0, amp), SlotFiveHeroSpine.IdleBreathScale(idle, end - 0.001f, amp), 1e-4f, "seam continuous");
            float lo = float.MaxValue, hi = float.MinValue;
            for (float t = s0; t < end; t += 1f)
            {
                float b = SlotFiveHeroSpine.IdleBreathScale(idle, t, amp);
                lo = Mathf.Min(lo, b); hi = Mathf.Max(hi, b);
            }
            Assert.AreEqual(0f, lo, 1e-4f);
            Assert.AreEqual(amp, hi, 1e-4f);
            Assert.AreEqual(0f, SlotFiveHeroSpine.IdleBreathScale(idle, 300f, 0f));
        }

        // idleSingleFrame (2026-12-02 "thử dùng 1 ảnh rồi scale xem"): one-image idle breath.
        [Test]
        public void IdleBreathAt_Phase0IsScale1_InAmplitude_OnePeriod()
        {
            const float Y = 0.025f, X = 0.008f, P = 1.6f;
            Assert.AreEqual(Vector3.zero, SlotFiveHeroSpine.IdleBreathAt(0f, Y, X, P, 0f), "starts at scale 1");
            float lo = 1f, hi = -1f;
            for (float t = 0; t < P * 1000f; t += 5f)
            {
                var b = SlotFiveHeroSpine.IdleBreathAt(t, Y, X, P, 2f);
                Assert.LessOrEqual(Mathf.Abs(b.y), Y + 1e-6f);
                Assert.LessOrEqual(Mathf.Abs(b.x), X + 1e-6f);
                Assert.LessOrEqual(b.x * b.y, 1e-9f, "scaleX opposite phase");
                lo = Mathf.Min(lo, b.y); hi = Mathf.Max(hi, b.y);
            }
            Assert.AreEqual(Y, hi, 1e-4f); Assert.AreEqual(-Y, lo, 1e-4f);
            Assert.AreEqual(Y, SlotFiveHeroSpine.IdleBreathAt(P * 250f, Y, X, P, 0f).y, 1e-5f, "peak at 1/4 period");
            var a = SlotFiveHeroSpine.IdleBreathAt(123f, Y, X, P, 2f);
            var c = SlotFiveHeroSpine.IdleBreathAt(123f + P * 1000f, Y, X, P, 2f);
            Assert.AreEqual(a.y, c.y, 1e-5f, "period"); Assert.AreEqual(a.z, c.z, 1e-4f);
        }

        [Test]
        public void IdleSheet_IsDefault_OneImageValuesKept()
        {
            // 2026-12-02: the breath + blink idle sheet is the default (no code breath on top); the one-image
            // mode's values stay as defaults so it can be switched back on.
            var go = new GameObject("h");
            var h = go.AddComponent<SlotFiveHeroSpine>();
            Assert.IsFalse(h.idleSingleFrame);
            Assert.AreEqual(0f, h.idleBreath);
            Assert.AreEqual(0.0125f, h.idleBreathY, 1e-6f);
            Assert.AreEqual(0.004f, h.idleBreathX, 1e-6f);
            Assert.AreEqual(1.6f, h.idleBreathPeriod, 1e-6f);
            Object.DestroyImmediate(go);
        }
    }
}
