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
                game.gameObject.AddComponent<SlotFiveHeroSpine>().side = Side.Player;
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

        private void LateUpdate()
        {
            if (_game == null) return;
            if (_graphic == null && !Build()) return;
            if (_game.Match != _match) Hook(_game.Match);
            if (_match != null) { Step(); FireHit(); ApplyJolt(); }
            if (_shadow != null)
            {
                // The shadow stays on the ground: slides in x only, smaller / fainter while the hero is up.
                _shadow.anchoredPosition = new Vector2(_heroRt.anchoredPosition.x, _shadow.anchoredPosition.y);
                float up = jumpArcHeight > 0f ? Mathf.Clamp01(_heroRt.anchoredPosition.y / jumpArcHeight) : 0f;
                float k = Mathf.Lerp(1f, jumpShadowMin, up);
                _shadow.localScale = _shadowScale * k;
                if (_shadowGraphic != null)
                {
                    var sc = _shadowGraphic.color;
                    _shadowGraphic.color = new Color(sc.r, sc.g, sc.b, _shadowAlpha * k);
                }
            }
            MirrorFighterTint();
        }

        private void Hook(SlotFiveMatch m)
        {
            if (_match != null) { _match.SwapStarted -= OnMoveStarted; _match.MatchStarted -= OnMatchStarted; }
            _match = m;
            if (_match != null) { _match.SwapStarted += OnMoveStarted; _match.MatchStarted += OnMatchStarted; }
        }

        private void OnDestroy() => Hook(null);

        private void OnMatchStarted()
        {
            _bursts.Clear();
            if (_state != State.Idle) StartGlide(toFoe: false);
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

        private bool HasJump => _anim != null && _anim.AnimationState.Data.SkeletonData.FindAnimation(jumpAttackAnim) != null;

        /// <summary>Time from the start of the burst's (first) attack anim to its hit, ms at speed 1.</summary>
        private double HitLeadMs(bool jump) => jump
            ? jumpHitTime * 1000.0 / Mathf.Max(0.1f, jumpSpeed)
            : atkHitTime * 1000.0 / Mathf.Max(0.1f, atkSpeed);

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
                    if (_state == State.GlideIn) BeginBurstAttacks();
                    else
                    {
                        _state = State.Idle;
                        _heroRt.anchoredPosition = Vector2.zero;
                        _anim.AnimationState.SetAnimation(0, idleAnim, true);
                    }
                    break;
                }
                case State.Attack:
                case State.JumpBack:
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
                        float u = Mathf.Clamp01((JumpPoseTime(_attackEntry) - jumpMoveFrom) / Mathf.Max(0.01f, jumpMoveTo - jumpMoveFrom));
                        float e = u * u * (3f - 2f * u);
                        // Arc only when it really travels (a chained jump_atk in front stays on the ground).
                        float arc = (_to - _from).sqrMagnitude > 1f ? jumpArcHeight * 4f * e * (1f - e) : 0f;
                        _heroRt.anchoredPosition = Vector2.LerpUnclamped(_from, _to, e) + new Vector2(0f, arc);
                    }
                    else _heroRt.anchoredPosition = _to;
                    break;
            }
        }

        private void StartGlide(bool toFoe)
        {
            _state = toFoe ? State.GlideIn : State.GlideOut;
            _from = _heroRt.anchoredPosition;
            _to = toFoe ? FrontOfFoeOffset() : Vector2.zero;
            if (!toFoe)
            {
                _moveStart = _match != null ? _match.Clock : 0;
                _moveEnd = _moveStart + glideOutTime * 1000.0 / _speed;
            }
            if (toFoe) DrawOverFoe();
            _anim.AnimationState.SetAnimation(0, glideAnim, true).TimeScale = _speed;
        }

        /// <summary>
        /// jump_atk going in, real anim-speed seconds -> anim time: as is before jumpMoveFrom; jumpMoveFrom .. hit warped
        /// by u^jumpEaseIn (slow take-off and hang, fast dive, same end points); a freeze of jumpHitStop on the hit; then
        /// as is again, late by the freeze.
        /// </summary>
        public float WarpJumpTime(float r)
        {
            float a = Mathf.Max(0f, jumpMoveFrom), h = Mathf.Max(a + 0.001f, jumpHitTime);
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
            var sk = _anim.AnimationState.Data.SkeletonData;
            var atk = sk.FindAnimation(attackAnim);
            var jump = sk.FindAnimation(jumpAttackAnim);
            double glide = (glideInTime + glideOutTime) * 1000.0;
            double atkBurst = glide + atksPerBurst * (atk != null ? atk.Duration : 0.4f) * 1000.0 / Mathf.Max(0.1f, atkSpeed);
            double jumpBurst = ((jump != null ? jump.Duration : 0.8f) + jumpHitStop + Mathf.Max(0f, jumpMoveTo - jumpMoveFrom)) * 1000.0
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
        private bool ChainNextBurst(double now) =>
            _bursts.Count > 0 && (_speed >= maxCatchUpSpeed - 0.01f || _bursts.Peek().Hit - HitLeadMs(_bursts.Peek().Jump) <= now);

        /// <summary>One atk (or the jump_atk) to its end, then the next of the burst, then back home.</summary>
        private void PlayAttack()
        {
            _state = State.Attack;
            _atksLeft--;
            var entry = _anim.AnimationState.SetAnimation(0, _jump ? jumpAttackAnim : attackAnim, false);
            entry.TimeScale = _jump ? 0f : Mathf.Max(0.1f, atkSpeed) * _speed;   // jump_atk: time set by Step (warp)
            _jumpStart = _match != null ? _match.Clock : 0;
            _attackEntry = entry;
            _hitAt = (_match != null ? _match.Clock : 0) + HitLeadMs(_jump) / _speed;
            entry.Complete += _ =>
            {
                if (_state != State.Attack || _jump) return;   // jump_atk ends from Step (its time is driven)
                if (_atksLeft > 0) { PlayAttack(); return; }
                double now = _match != null ? _match.Clock : 0;
                if (ChainNextBurst(now))
                {
                    _speed = CatchUpSpeed(now);
                    TakeBurst();
                    _from = _to;                 // already in front: a chained jump_atk does not move
                    BeginBurstAttacks();
                }
                else StartGlide(toFoe: false);
            };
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
                _graphic.color = c;
                _fighter.color = new Color(c.r, c.g, c.b, 0f);
            }
        }
    }
}
