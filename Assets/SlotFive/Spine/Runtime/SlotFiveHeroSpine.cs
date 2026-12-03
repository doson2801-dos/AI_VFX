using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlotFive.SpineHero
{
    /// <summary>
    /// Spine main hero (art lead 2026-12-01, export I:/Slot_battle/Animation/charecter): replaces a fighter picture
    /// with the Spine skeleton. One component per side (player, and the foe too as a test, mirrored to face left).
    /// Placed in the scenes by Slot Five → Put Hero Spine In Scenes; scenes without it get it added on load.
    ///  - idle loops;
    ///  - every blade chain ("nổ") of this side's move is one burst: glide in front of the other fighter, atk
    ///    <see cref="atksPerBurst"/> times (default 2, each played to its end, no blend between them), glide back.
    ///    The first atk's hit (<see cref="atkHitTime"/>) is placed on that chain's sword impact when the hero is free;
    ///    more "nổ" while a burst runs queue more bursts (2026-12-01: "nếu nổ thêm thì lặp lại vòng lướt lên rồi chém
    ///    2 lần atk"). With SlotFiveGame.castsPerWave each wave's swords fly as soon as that wave pops;
    ///  - any chain of this side with <see cref="jumpMinIcons"/> cells or more, whatever its icon (match 5, lines of
    ///    6 / 7, L / T shapes, lucky groups; user 2026-12-01: "các lần ăn có icon 5+ đều dùng đòn nhảy") plays
    ///    <see cref="jumpAttackAnim"/> once instead of the atks (2026-12-01: "ghép nốt jump atk, chạy khi ăn được icon 5+"),
    ///    with no glide in: the hero starts it at home and moves to the foe inside the anim (frames 3 -> 15,
    ///    <see cref="jumpMoveFrom"/> / <see cref="jumpMoveTo"/>), then jumps home by playing that same part of jump_atk
    ///    backwards (Spine TrackEntry.Reverse, user 2026-12-01: "lúc nhảy về thì revert anim"); the next burst waits until
    ///    it is home. Its hit (<see cref="jumpHitTime"/>) on that chain's sword impact, a stronger jolt;
    ///  - a take-damage anim will be added later (<see cref="hitAnim"/>).
    /// The fighter Image stays in place (shake, dodge, layout) but is made transparent; its hit flash / defeated grey
    /// tint is copied onto the skeleton.
    /// Prefab: Resources/HeroSpine/HeroSpineGraphic (SkeletonGraphic + SkeletonAnimation, SkeletonGraphicDefault material).
    /// Sprite mode (2026-12-02, <see cref="spriteSet"/> set, player side: Kimono B): same movement and timing, the
    /// skeleton is hidden and an Image (HeroSprite) plays the clips: idle; glide in run_start + run, attack x2 (frame
    /// from the match clock, hit at <see cref="spriteAtkHitTime"/>); glide back = run_stop / run / run_start played
    /// backwards facing the foe; jump_atk = skill (flight frames between <see cref="spriteJumpMoveFrom"/> and
    /// <see cref="spriteJumpMoveTo"/>, back by the same frames reversed, then crouch -> stand reversed); hit on a
    /// jolt / damage impact; die on defeat; idle on a new match.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class SlotFiveHeroSpine : MonoBehaviour
    {
        public const string PrefabPath = "HeroSpine/HeroSpineGraphic";
        public const string ChildName = "HeroSpine";
        /// <summary>Contact shadow under the feet (follows the hero) and team ring at the home spot (stays).</summary>
        public const string ShadowName = "HeroShadow", RingName = "HeroRing";

        [Header("Animations")]
        public string idleAnim = "idle";
        public string glideAnim = "glide";
        public string attackAnim = "atk";
        [Tooltip("Burst of any chain with jumpMinIcons cells or more: this anim once instead of the atks.")]
        public string jumpAttackAnim = "jump_atk";
        [Tooltip("Take-damage anim, played on a hit when set (not in the export yet).")]
        public string hitAnim = "";

        [Tooltip("Fighter this skeleton replaces; the foe one is mirrored.")]
        public Side side = Side.Player;
        /// <summary>Scenes without placed components: also put the hero on the foe side (test).</summary>
        public static bool onFoeToo = true;

        [Header("Placement (fighter box units)")]
        [Tooltip("Skeleton height / fighter box height.")]
        public float heightFill = 1.0f;
        [Tooltip("Flip the skeleton horizontally so the hero faces the foe.")]
        public bool flipX = false;
        [Tooltip("Where the hero stops: distance from the foe box centre to the hero's feet, in fighter box widths " +
                 "(smaller = closer; 0.5 = hero centre on the foe box edge).")]
        public float foeDistance = 0.45f;

        [Header("Burst (one per blade chain)")]
        [Tooltip("atk played per burst, each to its end.")]
        [Min(1)] public int atksPerBurst = 2;
        [Tooltip("Time of the hit inside atk, seconds (export: body lunge peaks at 0.133 s): the first atk of a burst " +
                 "starts this long before its sword's impact.")]
        public float atkHitTime = 0.133f;
        [Tooltip("atk play speed (1 = as exported).")]
        public float atkSpeed = 1f;
        [Tooltip("Chains (any icon) with this many cells or more (Chain.Cells.Length) burst with jumpAttackAnim.")]
        [Min(1)] public int jumpMinIcons = 5;
        [Tooltip("Time of the hit inside jump_atk, seconds. Measured from anim.json: hop up 0.1-0.233 s, then the body " +
                 "dives forward 0.433 -> 0.533 s (body translate x 0 -> -285 in the mirrored root = forward, same lunge as " +
                 "atk's -297 at its 0.133 s hit) while the sword arm (target2) slams down to y -2559 at 0.533 s.")]
        public float jumpHitTime = 0.5333f;
        [Tooltip("jump_atk: anim time (s) the hero starts moving from home to the foe (user 2026-12-01: frame 3 at 30 fps).")]
        public float jumpMoveFrom = 0.1f;
        [Tooltip("jump_atk: anim time (s) the hero is in front of the foe (frame 15 at 30 fps); it stays there to the end.")]
        public float jumpMoveTo = 0.5f;
        [Tooltip("jump_atk: height of the arc added to the code move (to the foe and back), fighter box units, at the " +
                 "middle of the move: y += jumpArcHeight * 4u(1-u), u the eased progress (user 2026-12-01: \"nhảy thấp quá\").")]
        public float jumpArcHeight = 110f;
        [Tooltip("Shadow at the arc top: scale x this, alpha x this (it stays on the ground).")]
        [Range(0f, 1f)] public float jumpShadowMin = 0.55f;
        [Tooltip("jump_atk going in: time warp of the part from jumpMoveFrom to the hit (user 2026-12-01: \"khoảng thời " +
                 "gian đầu phải dài hơn, khoảng sau nhanh hơn\"). anim = a + (hit - a) * u^jumpEaseIn, u the real-time " +
                 "progress 0..1: > 1 = slow take-off / hang, fast dive. Start and hit keep their real times. 1.7 puts the " +
                 "arc top at ~63 % of that part.")]
        [Min(1f)] public float jumpEaseIn = 1.7f;
        [Tooltip("jump_atk: anim freeze on the hit frame, seconds (after the hit, so the impact time does not move).")]
        [Min(0f)] public float jumpHitStop = 0.06f;
        [Tooltip("jump_atk play speed (1 = as exported).")]
        public float jumpSpeed = 1f;
        [Tooltip("Jolt of the other side on a jump_atk hit, x the normal jolt distance / lean.")]
        public float jumpJoltScale = 1.5f;
        [Tooltip("Slide time to the foe, seconds (glide loops meanwhile); shortened when the sword lands sooner.")]
        public float glideInTime = 0.25f;
        [Tooltip("Slide time back home, seconds.")]
        public float glideOutTime = 0.3f;
        [Tooltip("Cross-fade between glide / atk / idle, seconds (never between two atk).")]
        public float mix = 0.08f;
        [Tooltip("Long combos (2026-12-01: \"anim vẫn chạy sau khi vfx đã hết\"): the bursts left are sped up, up to this, " +
                 "to end with the move's last cast; when even that is not enough the hero stays in front and chains the " +
                 "next burst's atks without gliding home and back.")]
        public float maxCatchUpSpeed = 3f;
        [Tooltip("Art lead 2026-12-03: \"combo xong, máu đã trừ nhưng anim vẫn đang chém... cảm giác ko phản hồi / lag\". " +
                 "On: once the move has finished resolving (every hit shown), no new atk starts: the extra atks of a " +
                 "burst and the bursts still queued are dropped and the hero glides home after the atk it is in; an " +
                 "extra atk of a burst is also skipped when its hit would land after that.")]
        public bool stopWhenResolved = true;
        [Tooltip("Blade chains whose impacts are closer than this (ms) share one burst: one slash covers them instead " +
                 "of queueing slashes the hero cannot reach in time. 0 = one burst per chain.")]
        [Min(0f)] public float burstMergeMs = 250f;
        [Tooltip("Steady play speed of a normal burst (glide + atk), x the export: catch-up only goes above it. Measured " +
                 "2026-12-01: catch-up was 2.2-3.0 on most moves but fell to 1.07-1.6 when the move resolved long (cascades), " +
                 "which read as \"đôi lúc chậm hơn bình thường\".")]
        [Min(1f)] public float burstMinSpeed = 2.5f;
        [Tooltip("Steady play speed of a jump_atk burst (it is longer, so a bit slower than burstMinSpeed).")]
        [Min(1f)] public float jumpMinSpeed = 2f;

        [Header("Hit jolt (2026-12-01: \"mỗi khi bị chém thì anim giật nhân vật 1 lần\")")]
        [Tooltip("At the hit frame of each atk of the other side, this character is knocked back once and leans back.")]
        public bool joltOnSlash = true;
        [Tooltip("Knock-back distance, fighter box units.")]
        public float joltDistance = 16f;
        [Tooltip("Lean back at the peak, degrees.")]
        public float joltLean = 6f;
        [Tooltip("Whole jolt length, seconds (fast out, ease back).")]
        public float joltTime = 0.22f;

        [Header("Sprite mode (Kimono B, 2026-12-02)")]
        [Tooltip("Set: this side shows these frame-by-frame clips on an Image (child HeroSprite of the fighter) instead " +
                 "of the Spine skeleton; all the movement / timing above stays. Empty: Spine.")]
        public SpriteAnimSet spriteSet;
        [Tooltip("Sprite standing height / Spine height on screen (measured from the skeleton's mesh at start).")]
        public float spriteHeightScale = 1f;
        [Tooltip("Hit time inside the sprite attack clip, s. kb_attack.json marker 'hit': the 33 ms blade-arc frame " +
                 "(233 ms; original f3, index 4 since the 2026-12-02 in-betweens, which take time from the frame before " +
                 "them so this start time stays) is where the sabre crosses; 'follow' (266 ms) is the follow-through.")]
        public float spriteAtkHitTime = 0.233f;
        [Tooltip("Hit time inside the sprite skill clip, s. kb_skill.json marker 'hit' = the dive-slash, sabre coming " +
                 "down (566 ms, 33 ms long: skipped at 60 fps unless held), so the hit is on its start and jumpHitStop " +
                 "holds it; marker 'land' (632 ms since the in-betweens: a falling-chop frame comes before it) lands.")]
        public float spriteJumpHitTime = 0.566f;
        [Tooltip("Sprite skill: clip time the hero leaves home (marker 'takeoff', 283 ms).")]
        public float spriteJumpMoveFrom = 0.283f;
        [Tooltip("Sprite skill: clip time the hero is in front of the foe (marker 'hit', the slash, 566 ms).")]
        public float spriteJumpMoveTo = 0.566f;
        [Tooltip("Sprite skill: code arc height (the take-off / apex frames already lift the body in the frame).")]
        public float spriteJumpArcHeight = 60f;
        public const string SpriteChildName = "HeroSprite";

        [Header("Sprite secondary motion (2026-12-02: \"anim sprite giật vì ít frame\")")]
        [Tooltip("Squash / stretch / lean / small offset by code on top of HeroSprite's placement, from the clip time " +
                 "(continuous, not the frame) through a spring, so the steps between the few frames read smoother. " +
                 "Off: scale / rotation / position are exactly what the movement logic sets.")]
        public bool spriteSecondaryMotion = true;
        [Tooltip("x all the amplitudes below.")]
        [Range(0f, 2f)] public float secAmount = 1f;
        [Tooltip("Spring frequency, Hz of anim time (higher = follows the pose targets faster). The spring runs at the play speed (catch-up x2-3), so the poses keep up with the sped-up frames.")]
        [Range(2f, 25f)] public float secSpringHz = 12f;
        [Tooltip("Spring damping ratio (< 1 overshoots: the 'lò xo' settle).")]
        [Range(0.2f, 1.5f)] public float secSpringDamping = 0.5f;
        [Tooltip("attack, frames 1-2 (wind-up): scaleY -= this, scaleX += 0.8 x this.")]
        public float atkWindSquash = 0.05f;
        [Tooltip("attack wind-up: lean back (deg) and step back (units).")]
        public float atkWindLean = 4f, atkWindBack = 3f;
        [Tooltip("attack, frame 3 (slash): scaleX += this, scaleY -= 0.375 x this.")]
        public float atkSlashStretch = 0.08f;
        [Tooltip("attack slash: lean forward (deg) and lunge forward (fighter box units).")]
        public float atkSlashLean = 6f, atkSlashLunge = 8f;
        [Tooltip("skill frame 1 (crouch): scaleY -= this, scaleX += 0.75 x this; also the landing squash at home.")]
        public float skillCrouchSquash = 0.08f;
        [Tooltip("skill frame 2 (take-off): scaleY += this, scaleX -= 0.5 x this (kept a bit through the apex / jump back).")]
        public float skillLaunchStretch = 0.08f;
        [Tooltip("skill frame 4 (dive slash): scaleX += this, scaleY -= 0.6 x this.")]
        public float skillDiveStretch = 0.08f;
        [Tooltip("skill dive: lean forward (deg), lunge forward (units).")]
        public float skillDiveLean = 8f, skillDiveLunge = 6f;
        [Tooltip("skill frame 5 (lands in front of the foe): scaleY -= this, scaleX += 0.6 x this, springs back.")]
        public float skillLandSquash = 0.1f;
        // 2026-12-03 run v4 (Docs/UI/kimono-b-run-v4/): the sheet draws its own ~24 px bob (low on "down", high on
        // "up"); this extra bob / squash peaked at "pass" / "contact", out of phase with it, so both are 0 now.
        [Tooltip("run: bob height (units) per step, and the squash at the foot contact (scale). 0: run v4 draws its own bob.")]
        public float runBob = 0f, runSquash = 0f;
        [Tooltip("run: lean toward the foe (deg; half, backwards, while backing off).")]
        public float runLean = 2f;
        [Tooltip("hit: kick back (units), lean back (deg), squash (scale), then spring back.")]
        public float hitKick = 5f, hitLean = 5f, hitSquash = 0.04f;
        [Tooltip("idle: breathing, scaleY goes 1 -> 1 + this -> 1 once per idle loop (locked to the idle clip time: low on " +
                 "the breathe-out frame f1, high on the breathe-in frame f3). Pivot at the feet: the feet do not move. 0 = none. " +
                 "Keep 0 with the breath + blink idle sheet (the breath is drawn in the frames; this would add it twice).")]
        [Range(0f, 0.05f)] public float idleBreath = 0f;

        [Header("Idle mode (2026-12-02): sheet = breath + blink drawn from frame 0 (tools/slotfive_ui/make_idle_breath.py)")]
        [Tooltip("Off (default): the idle sheet plays: 2 breaths of 1.6 s warped from frame 0 + one blink per 3.2 s loop " +
                 "(set idleBreath / idleBreathY / idleBreathX to 0). On: the older one-image idle: only idle frame 0 is " +
                 "shown and it breathes by scale around the feet pivot (idleBreathY / X / Period / Sway, real time); a " +
                 "requested clip starts at once. To go back to it: on + idleBreathY 0.0125, idleBreathX 0.004, period 1.6.")]
        public bool idleSingleFrame = false;
        [Tooltip("1 image idle: scaleY = 1 + this x sin (around 1, sine ease in-out at both ends).")]
        [Range(0f, 0.08f)] public float idleBreathY = 0.0125f;
        [Tooltip("1 image idle: scaleX = 1 - this x sin (opposite phase: the volume stays about the same).")]
        [Range(0f, 0.05f)] public float idleBreathX = 0.004f;
        [Tooltip("1 image idle: one breath, s.")]
        [Range(0.3f, 5f)] public float idleBreathPeriod = 1.6f;
        [Tooltip("1 image idle: lean (deg) with the breath, around the feet; 0 = none.")]
        [Range(0f, 5f)] public float idleSway = 0f;
        [Tooltip("Leaving idle (run_start / attack / hit / die ...): the breath scale eases back to 1 in this many ms " +
                 "(at once when it is already within 0.002 of 1). Back on idle the breath starts at phase 0 (scale 1).")]
        [Range(0f, 300f)] public float idleBlendMs = 80f;
        [Tooltip("A hit received while the hero is away (glide / attack / jump, not cut) is played when it is home again " +
                 "within this many ms (match clock) of the impact; later it is dropped.")]
        [Min(0f)] public float spriteHitLateMs = 400f;

        [Header("Sprite slash smear")]
        [Tooltip("A light arc (smearSprite) on the attack slash frame (diagonal) and the skill dive frame (downward chop).")]
        public bool spriteSmear = true;
        [Tooltip("T_SF_SlashArc.png: arc around the texture centre, radius 118/256, from +90 deg (faint tail) clockwise " +
                 "to -70 deg (bright head).")]
        public Sprite smearSprite;
        public Color smearColor = new Color(0.9f, 0.97f, 1f, 0.95f);
        [Tooltip("Fade in / hold / fade out, ms (match clock).")]
        public float smearIn = 20f, smearHold = 60f, smearOut = 120f;
        [Tooltip("Scale growth while fading out (1.08 = +8 %).")]
        public float smearGrow = 1.08f;
        [Tooltip("attack arc: centre (frame px from the top-left of the 512 frame), radius (frame px), rotation (deg, " +
                 "texture arc centred on +10 deg). Measured on kb_attack: blade tip f2 (61,82) -> f3 (394,440).")]
        public Vector2 smearAtkCenterPx = new Vector2(250f, 300f);
        public float smearAtkRadiusPx = 195f, smearAtkAngle = 26f;
        [Tooltip("skill arc: measured on kb_skill: blade tip f4 (474,186) -> f5 (467,403), chop from overhead.")]
        public Vector2 smearSkillCenterPx = new Vector2(300f, 300f);
        public float smearSkillRadiusPx = 175f, smearSkillAngle = 25f;
        public const string SmearChildName = "HeroSlash";
        private const float SmearTexRadius = 118f / 256f;

        private struct Pose
        {
            public float sx, sy, lean, ox, oy;   // scale deltas, lean forward deg, offset forward / up (units)
            public static Pose operator +(Pose a, Pose b) => new Pose { sx = a.sx + b.sx, sy = a.sy + b.sy, lean = a.lean + b.lean, ox = a.ox + b.ox, oy = a.oy + b.oy };
            public static Pose operator -(Pose a, Pose b) => new Pose { sx = a.sx - b.sx, sy = a.sy - b.sy, lean = a.lean - b.lean, ox = a.ox - b.ox, oy = a.oy - b.oy };
            public static Pose operator *(Pose a, float k) => new Pose { sx = a.sx * k, sy = a.sy * k, lean = a.lean * k, ox = a.ox * k, oy = a.oy * k };
            public float Mag => Mathf.Abs(sx) + Mathf.Abs(sy) + Mathf.Abs(lean) * 0.01f + Mathf.Abs(ox) * 0.01f + Mathf.Abs(oy) * 0.01f;
        }
        private Pose _sec, _secVel;
        private Vector2 _secApplied;          // offset added to HeroSprite's anchoredPosition last frame
        private string _secClip;
        private int _secFrame = -1;
        private Image _smear;
        private double _smearAt = double.MinValue;
        private bool _smearSkill;
        /// <summary>Secondary pose applied this frame (debug / tests): scale x / y (1 = none), lean (deg forward).</summary>
        public Vector3 SecondaryPose => new Vector3(1f + _sec.sx, 1f + _sec.sy, _sec.lean);
        /// <summary>Smear alpha this frame (debug / tests).</summary>
        public float SmearAlpha => _smear != null && _smear.enabled ? _smear.color.a : 0f;

        private SpriteSheetAnimator _spr;
        private Image _sprImg;
        private bool _built;
        private double _atkStart, _backStart, _lastClock = double.NaN, _joltSeen = double.MinValue;
        private Color _tint = Color.white;
        private bool UseSprite => _spr != null;
        private float AtkHit => UseSprite ? spriteAtkHitTime : atkHitTime;
        private float JumpHit => UseSprite ? spriteJumpHitTime : jumpHitTime;
        private float MoveFrom => UseSprite ? spriteJumpMoveFrom : jumpMoveFrom;
        private float MoveTo => UseSprite ? spriteJumpMoveTo : jumpMoveTo;
        private float ArcHeight => UseSprite ? spriteJumpArcHeight : jumpArcHeight;
        /// <summary>The Image showing the sprite hero (null in Spine mode).</summary>
        public Image SpriteImage => _sprImg;
        public SpriteSheetAnimator SpriteAnimator => _spr;

        private SlotFiveGame _game;
        private SlotFiveMatch _match;
        private Image _fighter;
        private RectTransform _foe;
        private SkeletonGraphic _graphic;
        private SkeletonAnimation _anim;   // spine-unity 4.3: animation is its own component next to SkeletonGraphic
        private RectTransform _heroRt;
        private RectTransform _shadow;

        private enum State { Idle, GlideIn, Attack, GlideOut, JumpBack }
        private State _state = State.Idle;
        // Offsets in the own fighter box (its local units), so the box's hit shake / dodge just carries the hero.
        private Vector2 _from, _to;
        private double _moveStart, _moveEnd;   // match clock of the current glide
        private int _atksLeft;
        private bool _jump;                   // the current burst plays jumpAttackAnim
        private float _joltScale = 1f;        // strength of the jolt received last
        private bool _jolt = true;            // the current burst jolts the other side (damage chains only)
        private Vector3 _shadowScale = Vector3.one;
        private Graphic _shadowGraphic;
        private float _shadowAlpha = 1f;
        private double _jumpStart;            // match clock the forward jump_atk started (its time is driven from it)
        private Spine.TrackEntry _attackEntry;  // current atk / jump_atk (jump_atk moves by its TrackTime)
        private float _speed = 1f;            // catch-up factor of the current burst
        private double _hitAt = double.MaxValue;   // match clock of the current atk's hit frame (jolts the other side)
        private double _joltAt = double.MinValue;  // match clock of the last jolt received
        private SlotFiveHeroSpine _other;
        private double _deadline;             // match clock when this side's last move stops resolving
        private struct Burst
        {
            public double Hit;   // match clock of the chain's sword impact
            public bool Jump;    // chain of jumpMinIcons cells or more: jump_atk
            public bool Jolt;    // damage chain: the other side jolts on the hit
            public int Cells;
        }
        /// <summary>Each burst still to play (one per blade chain), by impact.</summary>
        private readonly Queue<Burst> _bursts = new Queue<Burst>();
        private const double MinGlideMs = 60;

        /// <summary>Bursts queued by the last move of this side (debug / tests).</summary>
        public int LastBurstCount { get; private set; }
        /// <summary>Of those, bursts that play jumpAttackAnim (debug / tests).</summary>
        public int LastJumpBurstCount { get; private set; }
        /// <summary>Kinds of the bursts of the last move in play order, e.g. "jump5,atk5,atk3" (debug / tests).</summary>
        public string LastBurstKinds { get; private set; } = "";
        /// <summary>The current burst is a jump_atk one (debug / tests).</summary>
        public bool InJumpBurst => _state != State.Idle && _jump;

        // ------------------------------------------------------------ setup

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded += (s, m) => Attach();
            Attach();
        }

        private static void Attach()
        {
            foreach (var game in FindObjectsOfType<SlotFiveGame>(true))
            {
                if (game.GetComponent<SlotFiveHeroSpine>() != null) continue;
                var p = game.gameObject.AddComponent<SlotFiveHeroSpine>();
                p.side = Side.Player;
                p.spriteSet = Resources.Load<SpriteAnimSet>("SlotFive/PlayerSpriteAnim");
                if (onFoeToo) game.gameObject.AddComponent<SlotFiveHeroSpine>().side = Side.Foe;
            }
        }

        private void Awake() => _game = GetComponent<SlotFiveGame>();

        /// <summary>Feet at the bottom centre of the fighter box, skeleton height = box height x heightFill.</summary>
        public static void Fit(RectTransform hero, SkeletonGraphic graphic, RectTransform fighter, float heightFill)
        {
            hero.anchorMin = hero.anchorMax = new Vector2(0.5f, 0f);
            hero.pivot = new Vector2(0.5f, 0f);
            hero.anchoredPosition = Vector2.zero;
            graphic.raycastTarget = false;
            float skH = Mathf.Max(1f, graphic.SkeletonDataAsset.GetSkeletonData(true).Height);
            float s = fighter.rect.height * heightFill / skH;
            hero.localScale = new Vector3(s, s, 1f);
        }

        private bool Build()
        {
            var stage = transform.Find(SlotFiveGame.CanvasName + "/Stage");
            if (stage == null) return false;
            var fighterT = stage.Find(side == Side.Player ? "PlayerFighter" : "FoeFighter");
            if (fighterT == null) return false;
            _fighter = fighterT.GetComponent<Image>();
            _foe = stage.Find(side == Side.Player ? "FoeFighter" : "PlayerFighter") as RectTransform;
            // Placed in the scene by Slot Five → Put Hero Spine In Scenes: use it as authored (scale, flip in the
            // SkeletonGraphic's Initial Flip X), so edits made in the Hierarchy / Inspector are kept.
            _shadow = fighterT.Find(ShadowName) as RectTransform;
            if (_shadow != null)
            {
                _shadowScale = _shadow.localScale;
                _shadowGraphic = _shadow.GetComponent<Graphic>();
                if (_shadowGraphic != null) _shadowAlpha = _shadowGraphic.color.a;
            }
            var placed = fighterT.Find(ChildName);
            if (placed != null)
            {
                _graphic = placed.GetComponent<SkeletonGraphic>();
                _anim = placed.GetComponent<SkeletonAnimation>();
                _heroRt = (RectTransform)placed;
                if (_graphic != null) _graphic.Initialize(false);
            }
            else
            {
                var prefab = Resources.Load<GameObject>(PrefabPath);
                if (prefab == null) { Debug.LogWarning("[SlotFive] hero Spine: no Resources/" + PrefabPath); enabled = false; return false; }
                var go = Instantiate(prefab, fighterT, false);
                go.name = ChildName;
                _graphic = go.GetComponent<SkeletonGraphic>();
                _anim = go.GetComponent<SkeletonAnimation>();
                _heroRt = (RectTransform)go.transform;
                Fit(_heroRt, _graphic, (RectTransform)fighterT, heightFill);
                _graphic.Initialize(false);
                if (flipX != (side == Side.Foe)) _graphic.Skeleton.ScaleX = -_graphic.Skeleton.ScaleX;
            }
            // Sprite mode with HeroSprite already placed in the scene (2026-12-02): the skeleton stays hidden as
            // authored (inactive, never initialised), so its animation state is not touched.
            if (spriteSet != null && fighterT.Find(SpriteChildName) != null && _graphic != null) return true;
            if (_graphic == null || _anim == null)
            {
                Debug.LogWarning("[SlotFive] hero Spine: " + ChildName + " has no SkeletonGraphic / SkeletonAnimation");
                enabled = false;
                return false;
            }
            var data = _anim.AnimationState.Data;
            data.DefaultMix = mix;
            // atk / jump_atk into each other: no blend (glide / idle keep DefaultMix).
            bool hasAtk = data.SkeletonData.FindAnimation(attackAnim) != null;
            bool hasJump = data.SkeletonData.FindAnimation(jumpAttackAnim) != null;
            if (hasAtk) data.SetMix(attackAnim, attackAnim, 0f);
            if (hasJump) data.SetMix(jumpAttackAnim, jumpAttackAnim, 0f);
            if (hasAtk && hasJump) { data.SetMix(attackAnim, jumpAttackAnim, 0f); data.SetMix(jumpAttackAnim, attackAnim, 0f); }
            if (!hasJump) Debug.LogWarning("[SlotFive] hero Spine: no anim " + jumpAttackAnim + ", big chains use " + attackAnim);
            _anim.AnimationState.SetAnimation(0, idleAnim, true);
            return true;
        }

        /// <summary>
        /// Sprite mode: an Image child of the fighter (HeroSprite) takes the skeleton's place and becomes the moved
        /// rect. Pivot = the frames' foot origin, at the skeleton's origin (feet, bottom centre of the box); size so
        /// the standing pose (standHeightPx) is as tall as the skeleton's idle mesh. The skeleton is hidden. Waits
        /// until the skeleton has a mesh to measure (first frames).
        /// </summary>
        private bool BuildSprite()
        {
            var clip = spriteSet.Get(spriteSet.defaultClip);
            if (clip == null || clip.frames == null || clip.frames.Length == 0) { spriteSet = null; return true; }
            var placed = _fighter.transform.Find(SpriteChildName);
            if (placed != null && placed.GetComponent<Image>() != null)
            {
                // Placed in the scene (pivot at the feet, size, idle frame 0, smear child): used as authored, so
                // edits in the Hierarchy / Inspector are kept. Only the facing sign is set (frames face right).
                _sprImg = placed.GetComponent<Image>();
                var prt = (RectTransform)placed;
                var ps = prt.localScale;
                prt.localScale = new Vector3(Mathf.Abs(ps.x) * FacingSign(), ps.y, ps.z);
                _spr = placed.GetComponent<SpriteSheetAnimator>() ?? placed.gameObject.AddComponent<SpriteSheetAnimator>();
                _spr.set = spriteSet;
                _spr.target = _sprImg;
                _spr.ResetTo(spriteSet.defaultClip);
                var sm = prt.Find(SmearChildName);
                if (sm != null) { _smear = sm.GetComponent<Image>(); if (_smear != null) _smear.enabled = false; }
                if (_heroRt != prt) _heroRt.gameObject.SetActive(false);
                _heroRt = prt;
                return true;
            }
            // Fallback (scene without HeroSprite): built here, sized from the skeleton's mesh.
            var mesh = _graphic.GetCurrentMesh();
            if (mesh == null || mesh.vertexCount == 0) return false;
            float spineTop = mesh.bounds.max.y * _heroRt.localScale.y;   // feet (origin) -> top, fighter units
            if (spineTop < 1f) return false;
            var fighterT = _fighter.transform;
            var old = fighterT.Find(SpriteChildName);
            var go = old != null ? old.gameObject : new GameObject(SpriteChildName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(fighterT, false);
            go.transform.SetSiblingIndex(_heroRt.GetSiblingIndex() + 1);
            _sprImg = go.GetComponent<Image>();
            _sprImg.raycastTarget = false;
            _sprImg.preserveAspect = false;
            var rt = (RectTransform)go.transform;
            float size = spriteSet.frameSize * spineTop * spriteHeightScale / Mathf.Max(1f, spriteSet.standHeightPx);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(spriteSet.originPx.x / spriteSet.frameSize, 1f - spriteSet.originPx.y / spriteSet.frameSize);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = _heroRt.anchoredPosition;
            rt.localRotation = Quaternion.identity;
            rt.localScale = new Vector3(FacingSign(), 1f, 1f);   // frames face right: flip with scale x, not the art
            _spr = go.GetComponent<SpriteSheetAnimator>() ?? go.AddComponent<SpriteSheetAnimator>();
            _spr.set = spriteSet;
            _spr.target = _sprImg;
            _spr.ResetTo(spriteSet.defaultClip);
            _heroRt.gameObject.SetActive(false);
            _heroRt = rt;
            return true;
        }

        private void LateUpdate()
        {
            if (_game == null) return;
            if (_graphic == null && !Build()) return;
            if (!_built)
            {
                if (spriteSet != null && !BuildSprite()) return;
                _built = true;
            }
            if (_game.Match != _match) Hook(_game.Match);
            if (_match != null) { Step(); FireHit(); ApplyJolt(); }
            if (UseSprite) TickSprite();
            if (_shadow != null)
            {
                // The shadow stays on the ground: slides in x only, smaller / fainter while the hero is up.
                _shadow.anchoredPosition = new Vector2(_heroRt.anchoredPosition.x, _shadow.anchoredPosition.y);
                float up = ArcHeight > 0f ? Mathf.Clamp01(_heroRt.anchoredPosition.y / ArcHeight) : 0f;
                float k = Mathf.Lerp(1f, jumpShadowMin, up);
                _shadow.localScale = _shadowScale * k;
                if (_shadowGraphic != null)
                {
                    var sc = _shadowGraphic.color;
                    _shadowGraphic.color = new Color(sc.r, sc.g, sc.b, _shadowAlpha * k);
                }
            }
            if (UseSprite) { ApplySecondary(_match != null ? _sprDtMs : Time.deltaTime * 1000f); UpdateSmear(); }
            MirrorFighterTint();
        }

        private void Hook(SlotFiveMatch m)
        {
            if (_match != null)
            {
                _match.SwapStarted -= OnMoveStarted; _match.MatchStarted -= OnMatchStarted; _match.CastImpacted -= OnCastImpacted;
            }
            _match = m;
            _lastClock = double.NaN;
            if (_match != null)
            {
                _match.SwapStarted += OnMoveStarted; _match.MatchStarted += OnMatchStarted; _match.CastImpacted += OnCastImpacted;
            }
        }

        private void OnDestroy() => Hook(null);

        private void OnMatchStarted()
        {
            _bursts.Clear();
            if (UseSprite && _spr.Current == "die") _spr.ResetTo("idle");   // new match: up again
            if (_state != State.Idle) StartGlide(toFoe: false);
        }

        // ------------------------------------------------------------ sprite mode

        /// <summary>
        /// A cast on <paramref name="side"/> that must play the hit clip: every damage cast that lands on it and is not
        /// dodged, any icon (sword, volt / sét, the other elements), also when the shield takes it all.
        /// </summary>
        public static bool CastWantsHit(Cast c, Side side) =>
            c != null && c.Target == side && !c.Dodged && c.Kind == Kind.Damage;

        public enum HitAction { Cut, AfterBridge, Pending, AlreadyHit, Ignore }

        /// <summary>
        /// What a hit request does (2026-12-02 "chạy anim hit cho cả các tác động của nguyên tố"):
        /// at home on idle / a hit past its recover frame: Cut (hit at once, the impact is now); at home in the first
        /// frames of a hit: AlreadyHit (not restarted, it already shows the blow); at home still settling from a run
        /// (run_stop / run_start back): AfterBridge (Play: queued at that bridge's end, ≤ ~0.1 s); away (glide /
        /// attack / jump): Pending (the move is not cut; played when the hero is home again within
        /// spriteHitLateMs, else dropped); dead: Ignore.
        /// </summary>
        public static HitAction DecideHit(bool atHome, string current, float clipMs, float recoverMs)
        {
            if (current == "die") return HitAction.Ignore;
            if (!atHome) return HitAction.Pending;
            if (current == "hit") return clipMs < recoverMs ? HitAction.AlreadyHit : HitAction.Cut;
            if (current == "idle" || current == null) return HitAction.Cut;
            return HitAction.AfterBridge;
        }

        /// <summary>Hit requests counted (debug / tests): every CastWantsHit cast and jolt on this side.</summary>
        public int HitRequests { get; private set; }
        /// <summary>Last hit request's action (debug / tests).</summary>
        public HitAction LastHitAction { get; private set; } = HitAction.Ignore;
        private double _pendingHitAt = double.MinValue;

        /// <summary>Sprite mode: every damage cast landing on this side (not dodged; volt / elements too) plays hit.
        /// Fired by SlotFiveMatch at the cast's impact time = when the volt bolt reaches the hero (SpawnBolt scales
        /// the bolt so it strikes at ImpactMs).</summary>
        private void OnCastImpacted(Cast c, int hpDelta, int shieldDelta)
        {
            if (!UseSprite || !CastWantsHit(c, side)) return;
            SpriteHit();
        }

        private bool AtHome => _state == State.Idle && BasePos.sqrMagnitude <= 1f;

        /// <summary>Hit request (cast impact / jolt): see <see cref="DecideHit"/>.</summary>
        private void SpriteHit()
        {
            HitRequests++;
            var act = DecideHit(AtHome, _spr.Current, _spr.ClipTimeMs, SpriteMarker("hit", "recover", 250f));
            LastHitAction = act;
            switch (act)
            {
                case HitAction.Cut: _spr.speed = 1f; _spr.Cut("hit"); _pendingHitAt = double.MinValue; break;
                case HitAction.AfterBridge: _spr.Play("hit"); _pendingHitAt = double.MinValue; break;
                case HitAction.Pending: _pendingHitAt = _match != null ? _match.Clock : 0; break;
            }
        }

        /// <summary>A hit received while away: played once home if it is recent enough, else dropped.</summary>
        private void FlushPendingHit()
        {
            if (_pendingHitAt == double.MinValue || !AtHome) return;
            double now = _match != null ? _match.Clock : 0;
            bool fresh = now - _pendingHitAt <= spriteHitLateMs;
            _pendingHitAt = double.MinValue;
            if (fresh && _spr.Current != "die") { _spr.Play("hit"); LastHitAction = HitAction.AfterBridge; }
        }

        /// <summary>Advances the self-running clips (idle / run / hit / die) on the match clock; jolt -> hit; die.</summary>
        private void TickSprite()
        {
            double now = _match != null ? _match.Clock : 0;
            float dt = _match == null ? Time.deltaTime * 1000f
                : double.IsNaN(_lastClock) ? 0f : (float)System.Math.Max(0, now - _lastClock);
            _lastClock = now;
            if (_joltAt != _joltSeen) { _joltSeen = _joltAt; SpriteHit(); }
            FlushPendingHit();
            if (_match != null && _match.Phase == Phase.Ended && _match.DisplayHp(side) == 0 && _spr.Current != "die")
            {
                // From idle at once (its end frame can be 1 s away); else at the end of the clip playing (hit).
                if (_spr.Current == "idle") { _spr.speed = 1f; _spr.Cut("die"); }
                else _spr.Play("die");
            }
            string cur = _spr.Current;
            if (cur == "idle" || cur == "hit" || cur == "die") _spr.speed = 1f;
            _spr.holdClip = idleSingleFrame ? "idle" : null;
            _spr.Tick(dt);
            _sprDtMs = dt;
        }

        private float SpriteClipSec(string clip) => _spr.ClipMs(clip) / 1000f;

        /// <summary>Frame index of the sprite clip at clip time <paramref name="ms"/> (-1 without the clip).</summary>
        private int SpriteFrameAt(string clip, float ms)
        {
            var c = spriteSet != null ? spriteSet.Get(clip) : null;
            return c != null ? SpriteSheetAnimator.FrameAt(c, ms) : -1;
        }

        /// <summary>Named key-frame time (ms) of a sprite clip from kb_*.json markers, else the given original time.</summary>
        private float SpriteMarker(string clip, string marker, float fallbackMs)
        {
            var c = spriteSet != null ? spriteSet.Get(clip) : null;
            return c != null ? c.Marker(marker, fallbackMs) : fallbackMs;
        }

        private float _sprDtMs;
        /// <summary>HeroSprite's position without the secondary offset added last frame (the movement logic's own).</summary>
        private Vector2 BasePos => _heroRt.anchoredPosition - _secApplied;

        private static float Smooth01(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// <summary>
        /// Target secondary pose of the sprite shown, from its clip time (continuous): wind-up / slash for attack,
        /// crouch / take-off / dive / land for skill, bob for run, kick for hit, breath for idle.
        /// </summary>
        private Pose SecondaryTarget()
        {
            string clip = _spr.Current;
            float tau = _spr.ClipTimeMs;
            var p = new Pose();
            switch (clip)
            {
                case "attack":
                {
                    // Key times from kb_attack.json markers (fallback: the original 8-frame clip).
                    float hit = SpriteMarker("attack", "hit", 233f), rel = hit + 107f;
                    if (tau < hit)
                    {
                        float w = Smooth01((tau - 40f) / (hit - 63f));
                        p.sy = -atkWindSquash * w; p.sx = atkWindSquash * 0.8f * w;
                        p.lean = -atkWindLean * w; p.ox = -atkWindBack * w;
                    }
                    else
                    {
                        float k = tau < rel ? 1f : 1f - Smooth01((tau - rel) / 220f);
                        p.sx = atkSlashStretch * k; p.sy = -atkSlashStretch * 0.375f * k;
                        p.lean = atkSlashLean * k; p.ox = atkSlashLunge * k;
                    }
                    break;
                }
                case "skill":
                {
                    if (_state == State.JumpBack)
                    {
                        // Flying home on the flight frames backwards: a light stretch, no dive / landing poses.
                        p.sy = skillLaunchStretch * 0.5f; p.sx = -skillLaunchStretch * 0.25f;
                        break;
                    }
                    // Key times from kb_skill.json markers (fallback: the original 10-frame clip).
                    float off = SpriteMarker("skill", "takeoff", 283f), apex = SpriteMarker("skill", "apex", 383f);
                    float dive = SpriteMarker("skill", "hit", 566f), land = SpriteMarker("skill", "land", 599f);
                    if (tau < off)
                    {
                        // Crouch (also the landing at home: the crouch frames played backwards).
                        float c = Smooth01((tau - 40f) / (off - 83f));
                        p.sy = -skillCrouchSquash * c; p.sx = skillCrouchSquash * 0.75f * c;
                    }
                    else if (tau < dive)
                    {
                        float s = tau < apex ? 1f : Mathf.Lerp(1f, 0.35f, Smooth01((tau - apex) / Mathf.Max(1f, dive - apex)));
                        p.sy = skillLaunchStretch * s; p.sx = -skillLaunchStretch * 0.5f * s;
                    }
                    else if (tau < land)
                    {
                        p.sx = skillDiveStretch; p.sy = -skillDiveStretch * 0.6f;
                        p.lean = skillDiveLean; p.ox = skillDiveLunge;
                    }
                    else
                    {
                        float k = tau < land + 41f ? 1f : 1f - Smooth01((tau - land - 41f) / 200f);
                        p.sy = -skillLandSquash * k; p.sx = skillLandSquash * 0.6f * k;
                        p.lean = skillDiveLean * 0.3f * k;
                    }
                    break;
                }
                case "run":
                {
                    float T = Mathf.Max(1f, _spr.ClipMs("run"));
                    float w = -Mathf.Cos(4f * Mathf.PI * tau / T);   // two steps per loop: -1 contact, +1 up
                    p.oy = runBob * (w + 1f) * 0.5f;
                    p.sy = runSquash * w; p.sx = -runSquash * 0.7f * w;
                    p.lean = _spr.Reversed ? -runLean * 0.5f : runLean;
                    break;
                }
                case "hit":
                {
                    float k = tau < 50f ? Smooth01(tau / 50f) : 1f - Smooth01((tau - 50f) / 250f);
                    p.ox = -hitKick * k; p.lean = -hitLean * k;
                    p.sx = hitSquash * k; p.sy = -hitSquash * k;
                    break;
                }
                case "idle":
                {
                    if (!idleSingleFrame) p.sy = IdleBreathScale(_spr.set != null ? _spr.set.Get("idle") : null, tau, idleBreath);
                    break;
                }
            }
            return p * secAmount;
        }

        /// <summary>
        /// Idle breath (scaleY delta) at idle clip time <paramref name="tauMs"/>: one cosine per idle loop. The loop
        /// replays frames 1..last (frame 0 == last frame, the shared N pose, is skipped), so the phase runs over that
        /// span and wraps on the seam (continuous): lowest (0) at 1/4 of the loop (breathe-out frame f1), highest (amp) at
        /// 3/4 (breathe-in frame f3).
        /// </summary>
        public static float IdleBreathScale(SpriteAnimSet.Clip idle, float tauMs, float amp)
        {
            if (amp <= 0f || idle == null || idle.frames == null || idle.frames.Length < 2) return 0f;
            float s0 = SpriteSheetAnimator.FrameStartMs(idle, 1), T = SpriteSheetAnimator.ClipMs(idle) - s0;
            if (T <= 1f) return 0f;
            float ph = Mathf.Repeat((tauMs - s0) / T, 1f);
            return amp * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * (ph - 0.25f)));
        }

        /// <summary>
        /// After the movement logic (Step / jolt / shadow): spring the secondary pose toward its target in real
        /// (match clock) time and add it to HeroSprite: scale around the feet pivot, lean, offset. Settled at rest
        /// it is exactly zero.
        /// </summary>
        private void ApplySecondary(float dtMs)
        {
            float f = FacingSign();
            bool on = spriteSecondaryMotion && _match != null && _spr.Current != "die";
            var target = on ? SecondaryTarget() : new Pose();
            if (!on) { _sec = new Pose(); _secVel = new Pose(); }
            else
            {
                float w = 2f * Mathf.PI * Mathf.Max(0.1f, secSpringHz), z = Mathf.Max(0.05f, secSpringDamping);
                float play = _state == State.Idle ? Mathf.Max(1f, _spr.speed) : Mathf.Max(1f, _speed);
                float left = Mathf.Clamp(dtMs * play / 1000f, 0f, 0.3f);
                while (left > 1e-6f)
                {
                    float h = Mathf.Min(left, 1f / 240f);
                    left -= h;
                    var acc = (target - _sec) * (w * w) - _secVel * (2f * z * w);
                    _secVel = _secVel + acc * h;
                    _sec = _sec + _secVel * h;
                }
                if ((target - _sec).Mag < 1e-4f && _secVel.Mag < 1e-3f) { _sec = target; _secVel = new Pose(); }
            }
            var br = IdleBreathStep(Time.deltaTime * 1000f);
            _heroRt.localScale = new Vector3(f * (1f + _sec.sx) * (1f + br.x), (1f + _sec.sy) * (1f + br.y), 1f);
            if (_match == null) { _secApplied = Vector2.zero; return; }   // Step does not reset the position then
            _secApplied = new Vector2(f * _sec.ox, _sec.oy);
            _heroRt.anchoredPosition += _secApplied;
            float lean = _sec.lean + br.z;
            if (Mathf.Abs(lean) > 1e-4f)
                _heroRt.localRotation = Quaternion.Euler(0f, 0f, -f * lean) * _heroRt.localRotation;
        }

        private bool _breathOn;
        private float _breathT, _breathOut;
        private Vector3 _breathFrom, _breath;
        /// <summary>Breath applied this frame (debug / tests): x = scaleX delta, y = scaleY delta, z = sway deg.</summary>
        public Vector3 IdleBreathNow => _breath;

        /// <summary>
        /// One-image idle breath at <paramref name="tMs"/> since idle began: sine from phase 0 (scale 1), scaleY up by
        /// ampY, scaleX down by ampX (opposite phase), sway in phase with Y.
        /// </summary>
        public static Vector3 IdleBreathAt(float tMs, float ampY, float ampX, float periodS, float swayDeg)
        {
            float s = Mathf.Sin(2f * Mathf.PI * tMs / Mathf.Max(1f, periodS * 1000f));
            return new Vector3(-ampX * s, ampY * s, swayDeg * s);
        }

        /// <summary>
        /// Real-time breath of the one-image idle (Time.deltaTime, smooth each rendered frame). Starts at phase 0 when
        /// idle (held frame 0) begins; when idle ends, the last value eases out to 0 in idleBlendMs (dropped at once
        /// when it is already near 1), so the image never jumps in size.
        /// </summary>
        private Vector3 IdleBreathStep(float dtMs)
        {
            bool idleNow = idleSingleFrame && _spr != null && _spr.Held && _spr.Current == "idle";
            var v = Vector3.zero;
            if (idleNow)
            {
                if (!_breathOn) { _breathOn = true; _breathT = 0f; }
                else _breathT += dtMs;
                v = IdleBreathAt(_breathT, idleBreathY, idleBreathX, idleBreathPeriod, idleSway);
            }
            else if (_breathOn)
            {
                _breathOn = false;
                _breathFrom = _breath;
                _breathOut = Mathf.Abs(_breath.y) < 0.002f && Mathf.Abs(_breath.x) < 0.002f && Mathf.Abs(_breath.z) < 0.05f ? 0f : 1f;
            }
            if (_breathOut > 0f)
            {
                if (!idleNow) _breathOut = Mathf.Max(0f, _breathOut - dtMs / Mathf.Max(1f, idleBlendMs));
                v += _breathFrom * Smooth01(_breathOut);
                if (idleNow) _breathOut = Mathf.Max(0f, _breathOut - dtMs / Mathf.Max(1f, idleBlendMs));
            }
            _breath = v;
            return v;
        }

        /// <summary>
        /// Slash smear: starts when the attack reaches its slash frame (the one shown at spriteAtkHitTime) or the skill
        /// (going in) its dive frame (at spriteJumpHitTime),
        /// also when the frame step skips over it; child of HeroSprite so it follows / flips with the hero.
        /// </summary>
        private void UpdateSmear()
        {
            string clip = _spr.Current;
            int fr = _spr.Frame;
            bool sameClip = clip == _secClip;
            // Slash / dive frame index from the hit time (2026-12-02: in-between frames shift the indices).
            int atkF = SpriteFrameAt("attack", AtkHit * 1000f), skF = SpriteFrameAt("skill", JumpHit * 1000f);
            if (clip == "attack" && !_spr.Reversed && fr >= atkF && (!sameClip || _secFrame < atkF)) StartSmear(false);
            else if (clip == "skill" && _state == State.Attack && fr >= skF && (!sameClip || _secFrame < skF)) StartSmear(true);
            _secClip = clip;
            _secFrame = fr;
            if (_smear == null) return;
            double now = _match != null ? _match.Clock : 0;
            float t = (float)(now - _smearAt);
            float total = smearIn + smearHold + smearOut;
            if (!spriteSmear || _match == null || t < 0f || t >= total) { _smear.enabled = false; return; }
            float a = t < smearIn ? t / Mathf.Max(1f, smearIn)
                : t < smearIn + smearHold ? 1f : 1f - (t - smearIn - smearHold) / Mathf.Max(1f, smearOut);
            float grow = t < smearIn + smearHold ? 1f : Mathf.Lerp(1f, smearGrow, 1f - a);
            _smear.enabled = true;
            _smear.color = new Color(smearColor.r, smearColor.g, smearColor.b, smearColor.a * a);
            PlaceSmear(_smearSkill, grow);
        }

        private void StartSmear(bool skill)
        {
            if (!spriteSmear || smearSprite == null || _match == null) return;
            if (_smear == null)
            {
                var old = _heroRt.Find(SmearChildName);
                var go = old != null ? old.gameObject : new GameObject(SmearChildName, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_heroRt, false);
                _smear = go.GetComponent<Image>();
                _smear.raycastTarget = false;
                _smear.sprite = smearSprite;
                _smear.preserveAspect = true;
            }
            if (_smear.sprite == null) _smear.sprite = smearSprite;
            _smearSkill = skill;
            _smearAt = _match.Clock;
        }

        /// <summary>Arc centre / radius / rotation in the frame's px, to HeroSprite local units (pivot = feet).</summary>
        private void PlaceSmear(bool skill, float grow)
        {
            var rt = (RectTransform)_smear.transform;
            float unit = _heroRt.rect.width / Mathf.Max(1f, spriteSet.frameSize);
            Vector2 c = skill ? smearSkillCenterPx : smearAtkCenterPx;
            float r = skill ? smearSkillRadiusPx : smearAtkRadiusPx;
            float side = 2f * r / (2f * SmearTexRadius) * unit;   // texture side so its arc radius is r
            rt.anchorMin = rt.anchorMax = new Vector2(spriteSet.originPx.x / spriteSet.frameSize,
                                                      1f - spriteSet.originPx.y / spriteSet.frameSize);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(side, side);
            rt.anchoredPosition = new Vector2((c.x - spriteSet.originPx.x) * unit, (spriteSet.originPx.y - c.y) * unit);
            rt.localRotation = Quaternion.Euler(0f, 0f, skill ? smearSkillAngle : smearAtkAngle);
            rt.localScale = new Vector3(grow, grow, 1f);
        }

        // ------------------------------------------------------------ bursts

        /// <summary>
        /// A move starts: its casts are already scheduled. Each chain of jumpMinIcons cells or more (any icon) queues a
        /// jump burst, each smaller blade chain a normal burst, aimed at the chain's impact (match clock).
        /// </summary>
        private void OnMoveStarted(Side mover, Cell a, Cell b)
        {
            if (mover != side) return;
            var chains = _match.LastChains;
            var impacts = new List<Burst>();
            bool hasJump = HasJump;
            var big = new HashSet<int>();
            for (int i = 0; i < chains.Count; i++)
            {
                var ch = chains[i];
                int cells = ch.Cells != null ? ch.Cells.Length : 0;
                if (!hasJump || cells < jumpMinIcons) continue;
                big.Add(i);
                impacts.Add(new Burst { Hit = ChainImpact(i), Cells = cells, Jump = true, Jolt = ch.Kind == Kind.Damage });
            }
            foreach (var c in _match.LastCasts)
            {
                if (c.Icon != 4 || big.Contains(c.ChainIndex)) continue;
                int cells = c.ChainIndex >= 0 && c.ChainIndex < chains.Count && chains[c.ChainIndex].Cells != null
                    ? chains[c.ChainIndex].Cells.Length : 0;
                impacts.Add(new Burst { Hit = _match.CastBase + c.ImpactMs, Cells = cells, Jump = false, Jolt = true });
            }
            impacts.Sort((x, y) => x.Hit.CompareTo(y.Hit));
            // Normal bursts landing within burstMergeMs of the previous one share it (one slash, the earlier hit).
            if (burstMergeMs > 0f)
                for (int i = impacts.Count - 1; i > 0; i--)
                    if (!impacts[i].Jump && !impacts[i - 1].Jump && impacts[i].Hit - impacts[i - 1].Hit < burstMergeMs)
                    {
                        var keep = impacts[i - 1];
                        keep.Cells = System.Math.Max(keep.Cells, impacts[i].Cells);
                        keep.Jolt |= impacts[i].Jolt;
                        impacts[i - 1] = keep;
                        impacts.RemoveAt(i);
                    }
            // Combo with several 5+ chains (user 2026-12-01: "chỉ nhảy lần đầu, các lần sau quay về đòn thường"): only
            // the first one of the move jumps, the others stay as normal bursts (glide + atks). Reset every move.
            bool jumped = false;
            for (int i = 0; i < impacts.Count; i++)
            {
                if (!impacts[i].Jump) continue;
                if (jumped) { var nb = impacts[i]; nb.Jump = false; impacts[i] = nb; }
                jumped = true;
            }
            var kinds = new System.Text.StringBuilder();
            foreach (var burst in impacts)
            {
                _bursts.Enqueue(burst);
                kinds.Append(kinds.Length > 0 ? "," : "").Append(burst.Jump ? "jump" : "atk").Append(burst.Cells);
            }
            LastBurstKinds = kinds.ToString();
            LastBurstCount = impacts.Count;
            LastJumpBurstCount = impacts.FindAll(x => x.Jump).Count;
            if (impacts.Count > 0) _deadline = System.Math.Max(_deadline, _match.CastBase + _match.LastResolveMs);
        }

        /// <summary>
        /// Match clock a chain lands: its cast's impact; a chain without a cast (lucky group) takes the earliest impact
        /// of the casts of its wave, else near the end of resolving.
        /// </summary>
        private double ChainImpact(int index)
        {
            var chains = _match.LastChains;
            double best = double.MaxValue, wave = double.MaxValue;
            foreach (var c in _match.LastCasts)
            {
                if (c.ChainIndex == index) best = System.Math.Min(best, c.ImpactMs);
                else if (c.ChainIndex >= 0 && c.ChainIndex < chains.Count && chains[c.ChainIndex].Cascade == chains[index].Cascade)
                    wave = System.Math.Min(wave, c.ImpactMs);
            }
            if (best == double.MaxValue) best = wave;
            if (best == double.MaxValue) best = System.Math.Max(0, _match.LastResolveMs - 300);
            return _match.CastBase + best;
        }

        private bool HasJump => UseSprite ? spriteSet.Get("skill") != null
            : _anim != null && _anim.AnimationState.Data.SkeletonData.FindAnimation(jumpAttackAnim) != null;

        /// <summary>Time from the start of the burst's (first) attack anim to its hit, ms at speed 1.</summary>
        private double HitLeadMs(bool jump) => jump
            ? JumpHit * 1000.0 / Mathf.Max(0.1f, jumpSpeed)
            : AtkHit * 1000.0 / Mathf.Max(0.1f, atkSpeed);

        /// <summary>Dequeues the next burst into the current one.</summary>
        private void TakeBurst()
        {
            var b = _bursts.Dequeue();
            _jump = b.Jump;
            _jolt = b.Jolt;
        }

        /// <summary>Starts a dequeued burst's attacks (jump_atk once, or atksPerBurst atk).</summary>
        private void BeginBurstAttacks()
        {
            _atksLeft = _jump ? 1 : atksPerBurst;
            PlayAttack();
        }

        private void Step()
        {
            double now = _match.Clock;
            switch (_state)
            {
                case State.Idle:
                    _heroRt.anchoredPosition = Vector2.zero;
                    if (stopWhenResolved && _bursts.Count > 0 && now >= _deadline) _bursts.Clear();   // too late: hits shown
                    if (_bursts.Count == 0) break;
                    // Leave so the first atk's hit lands on the sword; a late burst leaves at once.
                    var next = _bursts.Peek();
                    if (next.Jump)
                    {
                        // No glide: jump_atk starts at home so its hit lands on the sword, moving inside the anim.
                        // Lead at the catch-up speed it will play at, so a sped-up jump still hits on the impact.
                        float js = CatchUpSpeed(now);
                        if (now < next.Hit - HitLeadMs(true) / js) break;
                        _speed = js;
                        TakeBurst();
                        _from = Vector2.zero;
                        _to = FrontOfFoeOffset();
                        DrawOverFoe();
                        BeginBurstAttacks();
                        if (UseSprite) StepSpriteAttack(now);
                        break;
                    }
                    // Lead and glide at the speed the burst will play at, so the first hit still lands on the sword.
                    float gs = CatchUpSpeed(now);
                    double arrive = next.Hit - HitLeadMs(next.Jump) / gs;
                    if (now < arrive - glideInTime * 1000.0 / gs) break;
                    _speed = gs;
                    TakeBurst();
                    _moveStart = now;
                    _moveEnd = now + System.Math.Max(MinGlideMs, System.Math.Min(glideInTime * 1000.0 / _speed, arrive - now));
                    StartGlide(toFoe: true);
                    break;
                case State.GlideIn:
                case State.GlideOut:
                {
                    float u = Mathf.Clamp01((float)((now - _moveStart) / System.Math.Max(1.0, _moveEnd - _moveStart)));
                    _heroRt.anchoredPosition = Vector2.LerpUnclamped(_from, _to, u * u * (3f - 2f * u));
                    if (u < 1f) break;
                    if (_state == State.GlideIn)
                    {
                        BeginBurstAttacks();
                        if (UseSprite) StepSpriteAttack(now);   // attack frame 0 on the arrival frame
                    }
                    else
                    {
                        _state = State.Idle;
                        _heroRt.anchoredPosition = Vector2.zero;
                        // Sprite: backing off ends with run_start reversed (R1 -> stand), then idle by itself.
                        if (UseSprite) { _spr.ClearQueue(); _spr.Then("run_start", reverse: true); }
                        else _anim.AnimationState.SetAnimation(0, idleAnim, true);
                    }
                    break;
                }
                case State.Attack:
                case State.JumpBack:
                    if (UseSprite) { StepSpriteAttack(now); break; }
                    if (_state == State.Attack && _jump && _attackEntry != null)
                    {
                        // Forward jump_atk: its time is set here from the match clock through the warp (TimeScale 0).
                        float r = (float)((now - _jumpStart) / 1000.0) * Mathf.Max(0.1f, jumpSpeed) * _speed;
                        float t = WarpJumpTime(r);
                        _attackEntry.TrackTime = t;
                        if (t >= _attackEntry.Animation.Duration)
                        {
                            // A normal burst due next: slash it in place first, home by glide after; else jump back.
                            if (ChainNextBurst(now) && !_bursts.Peek().Jump)
                            {
                                _speed = CatchUpSpeed(now);
                                TakeBurst();
                                _from = _to;
                                BeginBurstAttacks();
                            }
                            else StartJumpBack();
                            break;
                        }
                    }
                    if (_jump && _attackEntry != null)
                    {
                        // _from (home) -> _to (foe) between jumpMoveFrom and jumpMoveTo of the pose shown (anim seconds,
                        // TimeScale in); the reversed jump back runs the same frames from jumpMoveTo down to jumpMoveFrom.
                        PlaceJump(JumpPoseTime(_attackEntry));
                    }
                    else _heroRt.anchoredPosition = _to;
                    break;
            }
        }

        /// <summary>
        /// _from (home) -> _to (foe) between MoveFrom and MoveTo of the pose shown (anim seconds), with the arc; the
        /// jump back runs the same poses from MoveTo down to MoveFrom.
        /// </summary>
        private void PlaceJump(float poseTime)
        {
            float u = Mathf.Clamp01((poseTime - MoveFrom) / Mathf.Max(0.01f, MoveTo - MoveFrom));
            float e = u * u * (3f - 2f * u);
            // Arc only when it really travels (a chained jump_atk in front stays on the ground).
            float arc = (_to - _from).sqrMagnitude > 1f ? ArcHeight * 4f * e * (1f - e) : 0f;
            _heroRt.anchoredPosition = Vector2.LerpUnclamped(_from, _to, e) + new Vector2(0f, arc);
        }

        /// <summary>
        /// Sprite mode, Attack / JumpBack: the attack / skill frame is set from the match clock (like the Spine
        /// jump_atk's TrackTime), so the hit frame lands on the sword impact whatever the frame rate. Ends call the
        /// same burst logic as the Spine Complete callbacks.
        /// </summary>
        private void StepSpriteAttack(double now)
        {
            if (_state == State.Attack && !_jump)
            {
                float t = (float)(now - _atkStart) * Mathf.Max(0.1f, atkSpeed) * _speed;
                _heroRt.anchoredPosition = _to;
                if (t < _spr.ClipMs("attack")) { _spr.ShowAt("attack", t); return; }
                OnAttackComplete();
                if (_state == State.Attack) StepSpriteAttack(now);   // next atk starts on its frame 0 now
                return;
            }
            if (_state == State.Attack)
            {
                float r = (float)((now - _jumpStart) / 1000.0) * Mathf.Max(0.1f, jumpSpeed) * _speed;
                float t = WarpJumpTime(r);
                if (t >= SpriteClipSec("skill"))
                {
                    if (ChainNextBurst(now) && !_bursts.Peek().Jump)
                    {
                        _speed = CatchUpSpeed(now);
                        TakeBurst();
                        _from = _to;
                        BeginBurstAttacks();
                        StepSpriteAttack(now);
                    }
                    else { StartJumpBack(); StepSpriteAttack(now); }
                    return;
                }
                _spr.ShowAt("skill", t * 1000f);
                PlaceJump(t);
                return;
            }
            // JumpBack: the flight frames backwards (MoveTo -> MoveFrom) while moving home.
            float back = MoveTo - (float)((now - _backStart) / 1000.0) * Mathf.Max(0.1f, jumpSpeed) * _speed;
            if (back > MoveFrom)
            {
                _spr.ShowAt("skill", back * 1000f);
                PlaceJump(back);
                return;
            }
            _state = State.Idle;
            _heroRt.anchoredPosition = Vector2.zero;
            // Land: the frames before take-off backwards (crouch -> stand), then idle by itself.
            var skill = spriteSet.Get("skill");
            int fa = SpriteSheetAnimator.FrameAt(skill, MoveFrom * 1000f);
            _spr.speed = Mathf.Max(0.1f, jumpSpeed) * _speed;
            if (fa >= 1) _spr.Cut("skill", reverse: true, frame: skill.frames.Length - fa);
            else _spr.Cut("idle");
        }

        private void StartGlide(bool toFoe)
        {
            _state = toFoe ? State.GlideIn : State.GlideOut;
            _from = BasePos;
            _to = toFoe ? FrontOfFoeOffset() : Vector2.zero;
            if (!toFoe)
            {
                _moveStart = _match != null ? _match.Clock : 0;
                _moveEnd = _moveStart + glideOutTime * 1000.0 / _speed;
            }
            if (toFoe) DrawOverFoe();
            if (UseSprite)
            {
                // In: run_start (stand -> run) then run. Back: still facing the foe, the same run played backwards:
                // run_stop reversed (stand -> run), run reversed; at home run_start reversed (run -> stand).
                _spr.speed = _speed;
                if (toFoe) { _spr.Cut("run_start"); _spr.Then("run"); }
                else { _spr.Cut("run_stop", reverse: true); _spr.Then("run", reverse: true); }
                return;
            }
            _anim.AnimationState.SetAnimation(0, glideAnim, true).TimeScale = _speed;
        }

        /// <summary>
        /// jump_atk going in, real anim-speed seconds -> anim time: as is before jumpMoveFrom; jumpMoveFrom .. hit warped
        /// by u^jumpEaseIn (slow take-off and hang, fast dive, same end points); a freeze of jumpHitStop on the hit; then
        /// as is again, late by the freeze.
        /// </summary>
        public float WarpJumpTime(float r)
        {
            float a = Mathf.Max(0f, MoveFrom), h = Mathf.Max(a + 0.001f, JumpHit);
            if (r <= a) return r;
            if (r < h)
            {
                float u = (r - a) / (h - a);
                return a + (h - a) * Mathf.Pow(u, Mathf.Max(1f, jumpEaseIn));
            }
            if (r < h + jumpHitStop) return h;
            return r - jumpHitStop;
        }

        /// <summary>Anim time of the pose a jump_atk entry shows (reversed entries show duration - AnimationTime).</summary>
        private static float JumpPoseTime(Spine.TrackEntry e) =>
            e.Reverse ? e.Animation.Duration - e.AnimationTime : e.AnimationTime;

        /// <summary>
        /// After the jump_atk: play its jump part (jumpMoveTo -> jumpMoveFrom) backwards while moving from the foe back
        /// home, then idle. Reverse applies duration - AnimationTime, so that part is AnimationStart = D - jumpMoveTo ..
        /// AnimationEnd = D - jumpMoveFrom.
        /// </summary>
        private void StartJumpBack()
        {
            _state = State.JumpBack;
            _from = Vector2.zero;   // home; _to stays the spot in front of the foe
            if (UseSprite) { _backStart = _match != null ? _match.Clock : 0; return; }   // frames set by StepSpriteAttack
            var entry = _anim.AnimationState.SetAnimation(0, jumpAttackAnim, false);
            float d = entry.Animation.Duration;
            entry.Reverse = true;
            entry.AnimationStart = Mathf.Clamp(d - jumpMoveTo, 0f, d);
            entry.AnimationEnd = Mathf.Clamp(d - jumpMoveFrom, entry.AnimationStart, d);
            entry.AnimationLast = entry.AnimationStart;
            entry.TimeScale = Mathf.Max(0.1f, jumpSpeed) * _speed;
            _attackEntry = entry;
            entry.Complete += _ =>
            {
                if (_state != State.JumpBack) return;
                _state = State.Idle;
                _heroRt.anchoredPosition = Vector2.zero;
                _anim.AnimationState.SetAnimation(0, idleAnim, true);
            };
        }

        /// <summary>The attacker draws over the fighter it runs up to.</summary>
        private void DrawOverFoe()
        {
            if (_foe != null && _fighter.transform.GetSiblingIndex() < _foe.GetSiblingIndex())
                _fighter.transform.SetSiblingIndex(_foe.GetSiblingIndex());
        }

        /// <summary>
        /// Speed for the next burst so the bursts left (this one included) end by the deadline: the steady speed
        /// (burstMinSpeed / jumpMinSpeed) when there is time, up to maxCatchUpSpeed.
        /// </summary>
        private float CatchUpSpeed(double now)
        {
            float atkDur, jumpDur;
            if (UseSprite) { atkDur = SpriteClipSec("attack"); jumpDur = SpriteClipSec("skill"); }
            else
            {
                var sk = _anim.AnimationState.Data.SkeletonData;
                var atk = sk.FindAnimation(attackAnim);
                var jump = sk.FindAnimation(jumpAttackAnim);
                atkDur = atk != null ? atk.Duration : 0.4f;
                jumpDur = jump != null ? jump.Duration : 0.8f;
            }
            double glide = (glideInTime + glideOutTime) * 1000.0;
            double atkBurst = glide + atksPerBurst * atkDur * 1000.0 / Mathf.Max(0.1f, atkSpeed);
            double jumpBurst = (jumpDur + jumpHitStop + Mathf.Max(0f, MoveTo - MoveFrom)) * 1000.0
                               / Mathf.Max(0.1f, jumpSpeed);   // jump_atk + its jump part reversed (no glide)
            double need = 0;
            foreach (var b in _bursts) need += b.Jump ? jumpBurst : atkBurst;
            double left = _deadline - now;
            // Never below the steady speed of the burst about to play, so every burst looks the same unless behind.
            float floor = Mathf.Max(1f, _bursts.Count > 0 && _bursts.Peek().Jump ? jumpMinSpeed : burstMinSpeed);
            float max = Mathf.Max(floor, maxCatchUpSpeed);
            if (left <= 1) return max;
            return Mathf.Clamp((float)(need / left), floor, max);
        }

        /// <summary>Behind even at full catch-up speed: chain the next burst in place instead of gliding home.</summary>
        private bool ChainNextBurst(double now)
        {
            if (stopWhenResolved && now >= _deadline) _bursts.Clear();   // every hit shown: no more slashes (2026-12-03)
            return _bursts.Count > 0 && (_speed >= maxCatchUpSpeed - 0.01f || _bursts.Peek().Hit - HitLeadMs(_bursts.Peek().Jump) <= now);
        }

        /// <summary>One atk (or the jump_atk) to its end, then the next of the burst, then back home.</summary>
        private void PlayAttack()
        {
            _state = State.Attack;
            _atksLeft--;
            _jumpStart = _atkStart = _match != null ? _match.Clock : 0;
            _hitAt = (_match != null ? _match.Clock : 0) + HitLeadMs(_jump) / _speed;
            if (UseSprite) { _attackEntry = null; return; }   // frames set by StepSpriteAttack from the clock
            var entry = _anim.AnimationState.SetAnimation(0, _jump ? jumpAttackAnim : attackAnim, false);
            entry.TimeScale = _jump ? 0f : Mathf.Max(0.1f, atkSpeed) * _speed;   // jump_atk: time set by Step (warp)
            _attackEntry = entry;
            entry.Complete += _ =>
            {
                if (_state != State.Attack || _jump) return;   // jump_atk ends from Step (its time is driven)
                OnAttackComplete();
            };
        }

        /// <summary>An atk ended: the next atk of the burst, a chained burst in place, or back home.</summary>
        private void OnAttackComplete()
        {
            double now = _match != null ? _match.Clock : 0;
            if (stopWhenResolved)
            {
                // Every hit of the move is shown: no slash without damage after it (2026-12-03).
                if (now >= _deadline) { _atksLeft = 0; _bursts.Clear(); }
                else if (_atksLeft > 0 && now + HitLeadMs(_jump) / Mathf.Max(0.1f, _speed) > _deadline) _atksLeft = 0;
            }
            if (_atksLeft > 0) { PlayAttack(); return; }
            if (ChainNextBurst(now))
            {
                _speed = CatchUpSpeed(now);
                TakeBurst();
                _from = _to;                 // already in front: a chained jump_atk does not move
                BeginBurstAttacks();
            }
            else StartGlide(toFoe: false);
        }

        /// <summary>
        /// Offset of the hero feet in its own box that puts them foeDistance box widths before the other box's centre.
        /// Measured from the authored box spots (no shake), so the target does not jitter.
        /// </summary>
        private Vector2 FrontOfFoeOffset()
        {
            if (_foe == null) return Vector2.zero;
            var me = (RectTransform)_fighter.transform;
            var meC = new Vector3[4];
            var foeC = new Vector3[4];
            me.GetWorldCorners(meC);
            _foe.GetWorldCorners(foeC);
            float meCenter = (meC[0].x + meC[3].x) * 0.5f;
            float foeCenter = (foeC[0].x + foeC[3].x) * 0.5f;
            float boxW = meC[3].x - meC[0].x;
            float toward = Mathf.Sign(foeCenter - meCenter);            // +1: the other fighter is on the right
            float worldDx = foeCenter - toward * foeDistance * boxW - meCenter;
            if (worldDx * toward < 0f) worldDx = 0f;                     // never step backwards
            float unitsPerWorld = me.rect.width / Mathf.Max(1e-5f, boxW);
            return new Vector2(worldDx * unitsPerWorld, 0f);
        }

        /// <summary>At this atk's hit frame, the fighter on the other side jolts.</summary>
        private void FireHit()
        {
            if (_hitAt == double.MaxValue || _match.Clock < _hitAt) return;
            _hitAt = double.MaxValue;
            if (_other == null)
                foreach (var h in GetComponents<SlotFiveHeroSpine>()) if (h != this && h.side != side) _other = h;
            if (_other != null && _other.joltOnSlash && _jolt)
            {
                _other._joltAt = _match.Clock;
                _other._joltScale = _jump ? Mathf.Max(0f, jumpJoltScale) : 1f;
            }
        }

        /// <summary>Knock-back away from the attacker + lean back, on top of the position Step set.</summary>
        private void ApplyJolt()
        {
            float t = (float)((_match.Clock - _joltAt) / 1000.0) / Mathf.Max(0.01f, joltTime);
            if (t < 0f || t >= 1f) { _heroRt.localRotation = Quaternion.identity; return; }
            // 0 -> 1 in the first 20 %, then ease back to 0.
            float k = t < 0.2f ? Mathf.SmoothStep(0f, 1f, t / 0.2f) : Mathf.SmoothStep(1f, 0f, (t - 0.2f) / 0.8f);
            float away = -FacingSign();
            k *= _joltScale;
            _heroRt.anchoredPosition += new Vector2(away * joltDistance * k, 0f);
            _heroRt.localRotation = Quaternion.Euler(0f, 0f, -away * joltLean * k);   // top of the body goes back
        }

        /// <summary>+1 when the other fighter is on the right.</summary>
        private float FacingSign()
        {
            if (_foe == null) return side == Side.Player ? 1f : -1f;
            return Mathf.Sign(_foe.position.x - _fighter.transform.position.x);
        }

        /// <summary>The game tints the fighter Image (hit flash, defeated grey): show it on the skeleton instead.</summary>
        private void MirrorFighterTint()
        {
            if (_fighter == null) return;
            var c = _fighter.color;
            if (c.a > 0.001f)
            {
                _tint = c;
                _graphic.color = c;
                _fighter.color = new Color(c.r, c.g, c.b, 0f);
            }
            // Sprite: hit flash tint, opaque; no grey-out on defeat (the die clip shows it).
            if (UseSprite) _sprImg.color = _spr.Current == "die" ? Color.white : new Color(_tint.r, _tint.g, _tint.b, 1f);
        }
    }
}
