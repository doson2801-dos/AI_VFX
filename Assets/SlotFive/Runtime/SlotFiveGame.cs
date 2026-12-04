using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>
    /// Slot Five scene view: builds a portrait 540x960 uGUI stage in code (letterboxed on any aspect), feeds keys and
    /// buttons into <see cref="SlotFiveMatch"/>, and draws reels, highlights, casts, floats and HUD from its state.
    /// Placeholder shapes only; flipbook / prefab VFX come later through /vfx-shader or /vfx-code.
    /// </summary>
    public sealed partial class SlotFiveGame : MonoBehaviour
    {
        public SlotFiveTuningAsset tuningAsset;
        [Tooltip("Level played (Docs/SlotFive/brief_match3.md 12); empty = the global tuning as is.")]
        public LevelDef level;
        [Header("Hero vs monster (brief_match3 13; used when Map is set, instead of Level)")]
        public ProgressionDef progression;
        public MapDef map;
        [Tooltip("Stage of the map to play: 0..stages-1, or -1 = the boss.")]
        public int mapStage;
        [Min(1)] public int heroLevel = 1;

        [Tooltip("Icon art per icon index (fire, volt, frost, earth, blade, heal, shield, lucky); empty = coloured placeholder tile.")]
        public Sprite[] iconSprites = new Sprite[SlotFiveConst.IconCount];
        [Tooltip("Match-3 Power gem art per icon index (run of 4, brief_match3 8); empty = normal icon + pulsing frame.")]
        public Sprite[] powerIcons = new Sprite[SlotFiveConst.IconCount];
        [Tooltip("Match-3 Nova gem art per icon index (run of 5+); empty = normal icon + spinning rainbow ring.")]
        public Sprite[] novaIcons = new Sprite[SlotFiveConst.IconCount];
        [Tooltip("Keep the code frame / ring behind special gems even when their art is set.")]
        public bool specialAuraWithArt = false;
        [Tooltip("Grid background with the 16 slots (drawn under the cells).")]
        public Sprite reelBgSprite;
        [Tooltip("Optional overlay drawn over the reel panel (unused since layout v5.3: the border is in reelBgSprite).")]
        public Sprite reelFrameSprite;

        [Tooltip("Slot art drawn behind the icon in every cell (scrolls with it while spinning).")]
        public Sprite cellSprite;
        [Tooltip("Match-3 board art (T_SF_Board7, 49 slots drawn at SlotFiveLayout.CellCenter, gold frame); empty = dark panel + plain slots.")]
        public Sprite boardSprite;

        [Header("UI sheet art (layout v6); empty = placeholder shapes")]
        public Sprite stageBgSprite;
        public Sprite panelSprite;
        public Sprite bannerSprite;
        public Sprite legendSprite;
        [Tooltip("Hero art: player, foe.")]
        public Sprite[] fighterSprites = new Sprite[2];
        public Sprite vsSprite;
        [Tooltip("HP pill track, bar, low-HP bar and shield bar.")]
        public Sprite hpTrackSprite, hpBarSprite, hpBarLowSprite, shieldBarSprite;
        [Tooltip("Name tags: player (BẠN), foe (ĐỊCH).")]
        public Sprite[] tagSprites = new Sprite[2];
        [Tooltip("Buttons with their caption drawn in the art.")]
        public Sprite helpBtnSprite, fastBtnSprite, spinBtnSprite, newBtnSprite;
        [Tooltip("Asset copies of the procedural rounded box / disc (written by Slot Five → Build Scene).")]
        public Sprite roundedSprite, circleSprite;

        [Tooltip("Bật: hình nút đã có chữ nướng sẵn (UI sheet cũ). Tắt: hình nút không chữ, giữ Text của code đè lên.")]
        public bool buttonArtHasCaption = true;

        [Header("Background (chỉnh được cả lúc đang Play)")]
        [Tooltip("Dịch ảnh nền, đơn vị px của khung 540x960 (x sang phải, y lên trên).")]
        public Vector2 stageBgOffset = Vector2.zero;
        [Tooltip("Phóng ảnh nền quanh tâm khung. 1 = vừa khung 540x960.")]
        [Range(0.5f, 3f)] public float stageBgScale = 1f;
        [Tooltip("Nhân màu ảnh nền: trắng = giữ nguyên, xám = tối hơn, alpha thấp = mờ dần về màu Bg.")]
        public Color stageBgTint = Color.white;
        [Tooltip("Cắt phần ảnh nền tràn ra ngoài khung 540x960 (tắt để nền phủ cả vùng letterbox).")]
        public bool stageBgClip = true;

        [Header("Cast VFX (brief 4.12); empty slots fall back to placeholder shapes")]
        [Tooltip("Projectile prefab per icon index (fire, volt, frost, earth, blade, heal, shield, lucky).")]
        public GameObject[] projectilePrefabs = new GameObject[SlotFiveConst.IconCount];
        [Tooltip("Hit prefab per icon index.")]
        public GameObject[] hitPrefabs = new GameObject[SlotFiveConst.IconCount];
        public GameObject blockPrefab;
        public GameObject chainFlashPrefab;
        [Tooltip("Puzzle-style pop on every matched cell (replaces chainFlashPrefab when set).")]
        public GameObject matchPopPrefab;
        [Tooltip("Runtime size multiplier of the match pop (the art-lead edited prefab is not touched).")]
        [Range(0.5f, 2.5f)] public float matchPopScale = 1.4f;
        [Tooltip("Độ sáng của match pop: số lần vẽ chồng additive (2.4 = 2 bản đủ + 1 bản 40%). Material của prefab là " +
                 "Mobile Additive nên tăng alpha không sáng thêm được.")]
        [Range(0.5f, 4f)] public float matchPopIntensity = 2.4f;
        [Tooltip("Kéo dài match pop: 1 = đúng timing prefab, 2 = chậm và tồn tại lâu gấp đôi (vẫn tăng tốc theo chế độ Nhanh).")]
        [Range(0.5f, 4f)] public float matchPopDuration = 1.5f;
        [Tooltip("Nhịp nổ: khoảng cách (ms) giữa hai ô, chạy từ hàng dưới lên, trong hàng từ trái qua phải. 0 = nổ cùng lúc. "
                 + "Chuỗi dài được dồn để cả lượt nổ không quá 500 ms.")]
        [Range(0f, 300f)] public float matchPopStaggerMs = 90f;
        [Tooltip("Đòn đánh vào nhân vật chờ thêm chừng này (ms) sau khi ô cuối cùng nổ rồi mới phóng (tăng tốc theo chế độ Nhanh).")]
        [Range(0f, 2000f)] public float castAfterPopMs = 200f;
        [Tooltip("Art lead 2026-12-01 (\"nổ lần nào bay lần đó\"): each wave's casts fly as soon as that wave has popped, " +
                 "during the cascade, instead of all of them after the board settles.")]
        public bool castsPerWave = true;
        [Tooltip("Volt (Sét) cast: bolt from the chain to the target fighter, replaces the volt projectile and hit. " +
                 "Root at the chain, bolt on local +X; children At* go to the fighter, AtFeet* to its feet.")]
        public GameObject voltStrikePrefab;
        [Tooltip("Blade (Kiếm) cast: one sword per matched icon flies from it and stabs the fighter; replaces the blade "
                 + "projectile and hit. Proj = flying sword (tip at the root, +X), Impact = cut + shards where it hits, Final = last sword's flash.")]
        public GameObject swordProjPrefab;
        public GameObject swordImpactPrefab, swordFinalPrefab;
        [Tooltip("Hiệu ứng tại ô khi kiếm khí hiện ra.")]
        public GameObject swordAppearPrefab;
        [Tooltip("Thời gian (ms) kiếm hiện ở ô trước khi đòn phóng; các ô hiện lần lượt theo thứ tự nổ.")]
        [Range(0f, 1500f)] public float swordAppearMs = 350f;
        [Tooltip("Kiếm (và hiệu ứng xuất hiện) to gấp mấy lần lúc đứng ở ô; thu về Sword Scale khi phóng.")]
        [Range(1f, 3f)] public float swordAppearScale = 1.7f;
        [Tooltip("Gap between two swords and flight time of one sword (ms, scaled by fast mode; squeezed to fit the cast).")]
        public float swordGapMs = 70f, swordFlightMs = 200f;
        [Tooltip("Cỡ kiếm khí (bay, va chạm, chớp): 1 = cỡ của prefab.")]
        [Range(0.1f, 2f)] public float swordScale = 0.5f;
        [Tooltip("Cỡ riêng của impact kiếm, nhân thêm trên Sword Scale (prefab art lead không bị sửa).")]
        [Range(0.25f, 6f)] public float swordImpactScale = 2f;
        [Tooltip("Đường bay: phần thời gian đầu đi chậm (0.35 = 35 % đầu chậm, 65 % sau lao nhanh).")]
        [Range(0.05f, 0.9f)] public float swordSlowTime = 0.35f;
        [Tooltip("Quãng đường đi được trong đoạn chậm đó (càng nhỏ thì đầu càng chậm, sau càng gắt).")]
        [Range(0.02f, 0.5f)] public float swordSlowDistance = 0.12f;
        [Tooltip("Bolt length (m) and the prefab time (s) at which it reaches the fighter, as authored by SFVoltStrikeBuild.")]
        public float voltStrikeLength = 16f, voltStrikeHitTime = 0.33f;
        [Tooltip("Bolt from one cell to the next of a volt (Sét) chain; root at A, B on local +X.")]
        public GameObject voltLinkPrefab;
        [Tooltip("Length (m) and width (m) the volt link prefab is authored for.")]
        public float voltLinkLength = 4.25f, voltLinkWidth = 1.3f;
        /// <summary>Game px per VFX metre (48 px = 2 m).</summary>
        public float pxPerMetre = 24f;

        public SlotFiveMatch Match { get; private set; }
        public RectTransform Stage { get; private set; }

        private SlotFiveTuning _fallbackTuning;
        private Camera _camera;
        private readonly System.Random _decor = new System.Random(12345); // decoration only, never the logic RNG

        // view
        private Text _banner;
        private readonly CellView[,] _cells = new CellView[SlotFiveConst.Cols, 5];
        private readonly float[] _reelOffset = new float[SlotFiveConst.Cols];
        private readonly RectMask2D[] _reelMasks = new RectMask2D[SlotFiveConst.Cols];
        private readonly double[] _reelStoppedAt = new double[SlotFiveConst.Cols];
        private readonly Image[] _fighters = new Image[2];
        private readonly Image[] _hpFill = new Image[2];
        private readonly Image[] _shieldFill = new Image[2];
        private readonly Text[] _hpText = new Text[2];
        private readonly float[] _shake = new float[2];
        private readonly float[] _shakeAmpHit = { 1f, 1f };    // hit shake / flash scale of the last impact (hitFx)
        private readonly float[] _flashHit = { 1f, 1f };
        private Image _spinImg, _newImg, _fastImg;
        private Text _fastLabel, _newLabel, _spinLabel;
        private RectTransform _legend;
        private RectTransform _fxLayer;
        private readonly List<Image> _projectiles = new List<Image>();
        private readonly List<Fx> _fx = new List<Fx>();
        private readonly List<FloatText> _floats = new List<FloatText>();
        private Transform _vfxLayer;
        private readonly Dictionary<Cast, GameObject> _liveProjectiles = new Dictionary<Cast, GameObject>();
        private bool _highlightOn;
        private readonly List<(double At, Cell Cell, int Icon, float Intensity)> _pendingPops = new List<(double, Cell, int, float)>();   // intensity 0 = matchPopIntensity
        private readonly HashSet<Cell> _highlight = new HashSet<Cell>();

        // ------------------------------------------------------------ match-3 board view (brief_match3)
        private RectTransform _boardRoot;
        private readonly Gem[,] _gemAt = new Gem[Match3Const.Size, Match3Const.Size];
        private readonly List<Gem> _gems = new List<Gem>();
        private readonly List<Gem> _freeGems = new List<Gem>();
        private Cell? _pressCell, _selected;
        private Vector2 _pressPx;
        private bool _pressUsed;
        private double _inputLockUntil = double.NegativeInfinity;
        private (Cell A, Cell B)? _hint;
        private double _hintUntil = double.NegativeInfinity;

        private sealed class Gem
        {
            public RectTransform Root;
            public Image Glow, Bg, Flash;
            public Text Glyph;
            public int Icon = -1;
            public Vector2 From, To;                  // board px (top-left origin, y down)
            public double MoveStart, MoveEnd;
            public int Ease;                          // 0 smooth, 1 fall (accelerating), 2 go and come back
            public double ClearStart = double.NegativeInfinity, ClearEnd = double.NegativeInfinity;
            public double PopStart = double.NegativeInfinity;
            public bool Clearing;
            public Image Aura;                        // special gem placeholder: Power frame / Nova ring
            public int Tier = 1;
            public int PendingTier;                   // becomes Tier at AppearStart (special made by this wave)
            public double AppearStart = double.NegativeInfinity;
            public bool LightPop;                     // cleared by a wide blast: softer white flash
        }

        private sealed class CellView
        {
            public RectTransform Root;
            public Image Slot;                        // cell art behind the card (null without cellSprite)
            public Image Bg;
            public Image Glow;
            public Text Glyph;
            public Image Flash;                       // white copy of the card, for the match flash
            public double PopStart = double.NegativeInfinity;
            public int Icon = -1;
        }

        private sealed class Fx
        {
            public Image Img;
            public double Start;
            public double Duration;
            public float From, To;
            /// <summary>Beam: length in px (From / To is then its width), else 0 for a square.</summary>
            public float Length;
            public float Alpha = 0.9f;
        }

        private sealed class FloatText
        {
            public Text Text;
            public Side Side;
            public double Start;
            public double Duration;
            public float X;
            public Vector2? At;                       // board float: rises from this stage px, outside the side stacks
            public bool Punch;                        // crit / dodge: pops in big, then settles
        }

        private float TimeScale => (float)Match.LastTimeScale;

        // ------------------------------------------------------------ lifecycle

        private void Awake()
        {
            var tuning = tuningAsset != null ? tuningAsset.tuning : (_fallbackTuning = new SlotFiveTuning());
            Match = new SlotFiveMatch(tuning);
            if (level != null) Match.LoadLevel(level);
            if (map != null) Match.LoadEncounter(SelectedEncounter());   // same path as Chơi lại (SlotFiveGame.Settings.cs)
            // Nothing flies at a fighter until the match pops have played.
            // The pops already played wave by wave on the board; only the sword qi forming in the cells holds the casts.
            Match.CastHoldMs = chains =>
            {
                bool blades = false;
                foreach (var c in chains) if (c.Icon == 4 && swordProjPrefab != null) blades = true;
                return Mathf.RoundToInt(castAfterPopMs + (blades ? swordAppearMs : 0f));
            };
            SlotFiveUi.UseAssets(roundedSprite, circleSprite);
            // Layout v7: the UI lives in the scene (built by Slot Five → Build Scene, editable in the Hierarchy).
            // Only a scene without it (old scene, test) builds it here.
            if (transform.Find(CanvasName) == null) BuildHierarchy();
            else SetupCamera();
            Bind();
            Match.MatchStarted += OnMatchStarted;
            Match.SwapStarted += OnSwapStarted;
            Match.SwapRejected += OnSwapRejected;
            Match.WaveCleared += OnWaveCleared;
            Match.WaveFalling += OnWaveFalling;
            Match.BoardSettled += OnBoardSettled;
            Match.ResolveStarted += OnResolveStarted;
            Match.CastLaunched += OnCastLaunched;
            Match.CastImpacted += OnCastImpacted;
            Match.LegendChanged += () => _legend.gameObject.SetActive(Match.LegendOpen);
            OnMatchStarted();
        }

        private float _dtMs;
        private Image _stageBg;
        private RectMask2D _stageBgClip;

        /// <summary>Applies the Background inspector values (called every frame so sliders work in Play).</summary>
        private void ApplyBackground()
        {
            if (_stageBg == null) return;
            var rt = _stageBg.rectTransform;
            rt.sizeDelta = new Vector2(SlotFiveLayout.Width, SlotFiveLayout.Height) * Mathf.Max(0.01f, stageBgScale);
            rt.anchoredPosition = stageBgOffset;
            _stageBg.color = stageBgTint;
            if (_stageBgClip != null) _stageBgClip.enabled = stageBgClip;
        }

#if UNITY_EDITOR
        /// <summary>Edit mode: the Background sliders move the saved Background object right away.</summary>
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null) return;
                var bg = transform.Find(CanvasName + "/Stage/BackgroundClip/Background");
                if (bg == null) return;
                _stageBg = bg.GetComponent<Image>();
                _stageBgClip = bg.parent.GetComponent<RectMask2D>();
                ApplyBackground();
            };
        }
#endif

        private void Update()
        {
            ApplyBackground();
            if (HandleSettingsKeys()) return;   // popup / Home up: the match is frozen
            HandleKeys();
            HandlePointer();
            if (Match != null) Match.CastsPerWave = castsPerWave;
            Step(Time.deltaTime * 1000f);
        }

        /// <summary>Advances the match and the view by dtMs. Update calls it each frame; tools and tests can too.</summary>
        public void Step(float dtMs)
        {
            _dtMs = dtMs;
            Match.Tick(dtMs);
            Render();
        }

        // ------------------------------------------------------------ input (brief 3)

        private void HandleKeys()
        {
            // GetKeyDown fires once per press, so held keys and OS auto-repeat never repeat a command.
            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            if (Input.GetKeyDown(KeyCode.Space) || enter)
            {
                if (enter && Match.Phase == Phase.Ended) Match.NewMatch();
                else ShowHint();
            }
            if (Input.GetKeyDown(KeyCode.R)) Match.NewMatch();
            if (Input.GetKeyDown(KeyCode.F)) Match.ToggleFast();
            if (Input.GetKeyDown(KeyCode.H) || Input.inputString.Contains("?")) Match.ToggleLegend();
        }

        // ------------------------------------------------------------ build

        public const string CanvasName = "SlotFiveCanvas";
        /// <summary>Caption of the sf-spin button, which shows a hint in match-3.</summary>
        public const string HintCaption = "GỢI Ý";

        private void SetupCamera()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera));
                camGo.tag = "MainCamera";
                _camera = camGo.GetComponent<Camera>();
            }
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = SlotFiveColors.Letterbox;
            _camera.orthographic = true;
            var canvas = transform.Find(CanvasName);
            if (canvas != null) canvas.GetComponent<Canvas>().worldCamera = _camera;
        }

        /// <summary>
        /// Creates the whole UI as GameObjects under this object (no match needed, so the editor can call it).
        /// Button listeners and references are wired by <see cref="Bind"/>, which finds everything by name.
        /// </summary>
        public void BuildHierarchy()
        {
            SlotFiveUi.UseAssets(roundedSprite, circleSprite);
            _camera = Camera.main;
            if (_camera == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera));
                camGo.tag = "MainCamera";
                _camera = camGo.GetComponent<Camera>();
            }
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = SlotFiveColors.Letterbox;
            _camera.orthographic = true;

            var canvasGo = new GameObject(CanvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            // Phaser Scale.FIT: the whole 540x960 stage always fits, the rest is letterbox.
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(SlotFiveLayout.Width, SlotFiveLayout.Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));

            var stageImg = SlotFiveUi.Node("Stage", canvasGo.transform).gameObject.AddComponent<Image>();
            Stage = stageImg.rectTransform;
            Stage.anchorMin = Stage.anchorMax = Stage.pivot = new Vector2(0.5f, 0.5f);
            Stage.sizeDelta = new Vector2(SlotFiveLayout.Width, SlotFiveLayout.Height);
            stageImg.color = SlotFiveColors.Bg;
            stageImg.raycastTarget = false;
            if (stageBgSprite != null)
            {
                // Background art on its own child so offset / scale / tint never move the rest of the stage.
                var clip = SlotFiveUi.Node("BackgroundClip", Stage);
                SlotFiveUi.Fill(clip);
                _stageBgClip = clip.gameObject.AddComponent<RectMask2D>();
                _stageBg = SlotFiveUi.Node("Background", clip).gameObject.AddComponent<Image>();
                _stageBg.sprite = stageBgSprite;
                _stageBg.raycastTarget = false;
                _stageBg.rectTransform.anchorMin = _stageBg.rectTransform.anchorMax = _stageBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                ApplyBackground();
            }

            BuildReels();
            BuildFighters();
            BuildPanel();

            // turn banner (on top of the bottom panel since layout v5.2)
            var bannerBox = SlotFiveUi.Box("TurnBanner", Stage, SlotFiveLayout.TurnBanner, SlotFiveColors.Frame, SlotFiveUi.Rounded);
            Skin(bannerBox, bannerSprite);
            _banner = SlotFiveUi.Label("Text", bannerBox.transform, "", 24, SlotFiveColors.Text);
            if (bannerSprite != null) AddOutline(_banner, 1.2f);

            BuildLegend();

            _fxLayer = SlotFiveUi.Node("Fx", Stage);
            SlotFiveUi.Fill(_fxLayer);

            // Particle VFX in metres: origin at the stage centre, y up, drawn over the canvas by sortingOrder.
            _vfxLayer = new GameObject("VfxLayer").transform;
            _vfxLayer.SetParent(Stage, false);
            _vfxLayer.localScale = Vector3.one * pxPerMetre;

            PreviewHierarchy();
            ApplyLayout();
        }

        /// <summary>Edit-time look of the saved UI: icons in the cells, full HP bars, idle banner (play overwrites it all).</summary>
        private void PreviewHierarchy()
        {
            var icons = new List<int>();
            for (int i = 0; i < SlotFiveConst.IconCount; i++) if (IconSprite(i) != null) icons.Add(i);
            if (icons.Count == 0) icons.Add(0);
            for (int x = 0; x < SlotFiveConst.Cols; x++)
            {
                _cells[x, 0].Root.gameObject.SetActive(false);
                for (int j = 0; j < 5; j++)
                {
                    var v = _cells[x, j];
                    SlotFiveUi.Place(v.Root, new Rect(0, (j - 1) * SlotFiveLayout.PitchY, SlotFiveLayout.CellWidth, SlotFiveLayout.CellHeight));
                    SetCell(v, icons[(x * 3 + j) % icons.Count]);
                    v.Glow.color = new Color(1, 1, 1, 0);
                    v.Flash.color = new Color(1, 1, 1, 0);
                }
            }
            foreach (var side in new[] { Side.Player, Side.Foe })
            {
                int i = (int)side;
                var hud = (RectTransform)_hpFill[i].transform.parent;
                if (hpBarSprite != null)
                {
                    var inner = new Rect(4, 4, hud.rect.width - 8, hud.rect.height - 8);
                    SetBar(_hpFill[i], hpBarSprite, inner, 1f, side);
                    SetBar(_shieldFill[i], shieldBarSprite != null ? shieldBarSprite : hpBarSprite, new Rect(inner.x, inner.yMax - 6, inner.width, 6), 0f, side);
                }
                _shieldFill[i].gameObject.SetActive(false);
                _hpText[i].text = "450/450";
            }
            _banner.text = "Lượt của bạn";
        }

        private void BuildReels()
        {
            var frame = SlotFiveUi.Box("ReelFrame", Stage, SlotFiveLayout.ReelFrame, SlotFiveColors.Frame, SlotFiveUi.Rounded);
            if (reelBgSprite != null)
            {
                frame.sprite = reelBgSprite;
                frame.type = Image.Type.Simple;
                frame.color = Color.white;
            }
            float stepX = SlotFiveLayout.PitchX;
            float colH = (SlotFiveConst.Rows - 1) * SlotFiveLayout.PitchY + SlotFiveLayout.CellHeight;
            var origin = SlotFiveLayout.CellOrigin;
            for (int x = 0; x < SlotFiveConst.Cols; x++)
            {
                var col = SlotFiveUi.Node($"Reel{x}", frame.transform);
                SlotFiveUi.Place(col, new Rect(origin.x + stepX * x, origin.y, SlotFiveLayout.CellWidth, colH));
                _reelMasks[x] = col.gameObject.AddComponent<RectMask2D>();
                for (int j = 0; j < 5; j++)
                {
                    var v = new CellView();
                    v.Root = SlotFiveUi.Node($"Cell{j}", col);
                    if (cellSprite != null)
                    {
                        v.Slot = SlotFiveUi.Box("Slot", v.Root, new Rect(0, 0, 0, 0), Color.white, cellSprite);
                        v.Slot.type = Image.Type.Simple;
                        SlotFiveUi.Fill(v.Slot.rectTransform);
                    }
                    v.Glow = SlotFiveUi.Box("Glow", v.Root, new Rect(0, 0, 0, 0), Color.white, SlotFiveUi.Rounded);
                    v.Glow.rectTransform.pivot = new Vector2(0.5f, 0.5f);   // scales (punch) around the card centre
                    SlotFiveUi.Fill(v.Glow.rectTransform);
                    v.Bg = SlotFiveUi.Box("Tile", v.Root, new Rect(0, 0, 0, 0), Color.white, SlotFiveUi.Rounded);
                    SlotFiveUi.Fill(v.Bg.rectTransform);
                    v.Bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);   // preserveAspect centres the card art on the pivot
                    v.Bg.rectTransform.offsetMin = new Vector2(Inset, Inset);
                    v.Bg.rectTransform.offsetMax = new Vector2(-Inset, -Inset);
                    v.Glyph = SlotFiveUi.Label("Glyph", v.Bg.transform, "", 22, Color.black);
                    v.Flash = SlotFiveUi.Box("Flash", v.Bg.transform, new Rect(0, 0, 0, 0), new Color(1, 1, 1, 0), SlotFiveUi.Rounded);
                    SlotFiveUi.Fill(v.Flash.rectTransform);
                    _cells[x, j] = v;
                }
            }
            if (reelFrameSprite != null)
            {
                // Gold frame over the grid edge; the cells' highlight and the particle VFX still draw above it.
                var gold = SlotFiveUi.Box("GridFrame", Stage, SlotFiveLayout.ReelFrame, Color.white, reelFrameSprite);
                gold.type = Image.Type.Simple;
            }
        }

        private void BuildFighters()
        {
            foreach (var side in new[] { Side.Player, Side.Foe })
            {
                int i = (int)side;
                var r = SlotFiveLayout.Fighter(side);
                var f = SlotFiveUi.Box(side == Side.Player ? "PlayerFighter" : "FoeFighter", Stage, r,
                    side == Side.Player ? SlotFiveColors.Player : SlotFiveColors.Foe, SlotFiveUi.Rounded);
                var heroArt = FighterSprite(side);
                if (heroArt != null)
                {
                    Skin(f, heroArt);
                    f.preserveAspect = true;
                }
                else SlotFiveUi.Label("Name", f.transform, side == Side.Player ? "BẠN" : "ĐỊCH", 17, SlotFiveColors.Text);
                _fighters[i] = f;

                var hud = SlotFiveUi.Box(side == Side.Player ? "PlayerHud" : "FoeHud", Stage, SlotFiveLayout.Hud(side),
                    SlotFiveColors.Hex(0x0B0E18), SlotFiveUi.Rounded);
                Skin(hud, hpTrackSprite);
                _hpFill[i] = SlotFiveUi.Box("Hp", hud.transform, new Rect(0, 0, 0, 0), SlotFiveColors.Hp, SlotFiveUi.Rounded);
                Skin(_hpFill[i], hpBarSprite);
                _shieldFill[i] = SlotFiveUi.Box("Shield", hud.transform, new Rect(0, 0, 0, 0), SlotFiveColors.ShieldBar, SlotFiveUi.Rounded);
                Skin(_shieldFill[i], shieldBarSprite);
                _hpText[i] = SlotFiveUi.Label("Text", hud.transform, "", 20, SlotFiveColors.Text);
                AddOutline(_hpText[i], 1.5f);

                var tagArt = tagSprites != null && tagSprites.Length > i ? tagSprites[i] : null;
                if (tagArt != null)
                {
                    var tag = SlotFiveUi.Box(side == Side.Player ? "PlayerTag" : "FoeTag", Stage, SlotFiveLayout.Tag(side), Color.white, tagArt);
                    Skin(tag, tagArt);
                    AddOutline(SlotFiveUi.Label("Text", tag.transform, side == Side.Player ? "BẠN" : "ĐỊCH", 19, SlotFiveColors.Text), 1.2f);
                }
            }

            if (vsSprite != null)
            {
                var vs = SlotFiveUi.Box("Vs", Stage, SlotFiveLayout.Vs, Color.white, vsSprite);
                vs.type = Image.Type.Simple;
                vs.preserveAspect = true;
            }
        }

        /// <summary>Card inset inside a cell (layout v6.2: the icon nearly fills the square slot).</summary>
        private static float Inset => SlotFiveLayout.IconInset;

        [Tooltip("Foe fighter shows the encounter monster's portrait (MonsterDef.portrait, 2026-12-04); off or no portrait = fighterSprites[1].")]
        public bool foeUsesMonsterPortrait = true;

        /// <summary>Foe art for the current fight: the monster's portrait when it has one (feet on the bottom edge of the
        /// fighter box, aspect kept), else the default foe art.</summary>
        private void ApplyFoeArt(Image foe)
        {
            var mon = Match != null && Match.Encounter != null ? Match.Encounter.Monster : null;
            bool portrait = foeUsesMonsterPortrait && mon != null && mon.portrait != null;
            var art = FoeArtImage(foe);
            if (portrait)
            {
                if (art.sprite != mon.portrait || !_foeSpineOff) PlaceFoeArt(foe, art, mon.portrait);
                art.gameObject.SetActive(true);
                foe.enabled = false;                       // the fighter box stays (shake / dodge move it), the child draws
            }
            else
            {
                art.gameObject.SetActive(false);
                foe.enabled = true;
                if (FighterSprite(Side.Foe) != null && foe.sprite != FighterSprite(Side.Foe)) foe.sprite = FighterSprite(Side.Foe);
            }
            // first frame always syncs (the edit preview may have left the Spine child off)
            if (!_foeSpineSynced || _foeSpineOff != portrait) { SetFoeSpine(foe, !portrait); _foeSpineOff = portrait; _foeSpineSynced = true; }
        }

        [Tooltip("Monster portrait in fights: feet this many px below the bottom of the foe box (+ = lower, art lead 2026-12-04 \"hạ thấp vị trí quái\").")]
        public float foeArtDrop = 14f;

        /// <summary>Child "MonsterArt" under the foe box: the portrait fitted to the box with its feet on the box bottom
        /// (preserveAspect alone centres it, so wide monsters floated above the ground).</summary>
        private static Image FoeArtImage(Image foe)
        {
            var t = foe.transform.Find("MonsterArt");
            if (t != null) return t.GetComponent<Image>();
            var img = SlotFiveUi.Node("MonsterArt", foe.transform).gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.transform.SetAsLastSibling();
            img.gameObject.SetActive(false);
            return img;
        }

        private void PlaceFoeArt(Image foe, Image art, Sprite s)
        {
            art.sprite = s;
            var box = foe.rectTransform.rect.size;
            float aspect = s.rect.width / Mathf.Max(1f, s.rect.height);
            float w = Mathf.Min(box.x, box.y * aspect), h = w / aspect;
            var rt = art.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(0f, -foeArtDrop);
        }

        /// <summary>Edit time (EnsureSettingsUi): the foe's MonsterArt child sits in the Hierarchy (inactive until a
        /// monster with a portrait is fought).</summary>
        public int EnsureFoeArt()
        {
            if (Stage == null) return 0;
            var foe = Stage.Find("FoeFighter");
            if (foe == null || foe.Find("MonsterArt") != null) return 0;
            FoeArtImage(foe.GetComponent<Image>());
            return 1;
        }

        /// <summary>Hit flash / defeat tint of the foe box, copied onto the portrait child.</summary>
        private void MirrorFoeArtTint(Image foe)
        {
            if (!_foeSpineOff) return;
            var t = foe.transform.Find("MonsterArt");
            if (t != null) { var c = foe.color; t.GetComponent<Image>().color = new Color(c.r, c.g, c.b, Mathf.Max(0.85f, c.a)); }
        }

        private bool _foeSpineOff, _foeSpineSynced;
        private Behaviour _foeSpine;

        /// <summary>The foe is normally the Spine hero (SlotFiveHeroSpine side Foe, in another assembly, found by type
        /// name): it hides the fighter Image and draws the skeleton. A monster portrait turns it off and shows the Image.</summary>
        private void SetFoeSpine(Image foe, bool on)
        {
            if (_foeSpine == null)
                foreach (var b in FindObjectsOfType<MonoBehaviour>(true))
                {
                    if (b.GetType().Name != "SlotFiveHeroSpine") continue;
                    var f = b.GetType().GetField("side");
                    if (f != null && (Side)f.GetValue(b) == Side.Foe) { _foeSpine = b; break; }
                }
            if (_foeSpine != null) _foeSpine.enabled = on;
            var skel = foe.transform.Find("HeroSpine");
            if (skel != null) skel.gameObject.SetActive(on);
            if (!on) foe.color = Color.white;
        }

        private Sprite FighterSprite(Side side) =>
            fighterSprites != null && fighterSprites.Length > (int)side ? fighterSprites[(int)side] : null;

        /// <summary>Puts UI sheet art on a placeholder box: white tint, 9-sliced when the sprite has a border.</summary>
        private static void Skin(Image img, Sprite art)
        {
            if (art == null) return;
            img.sprite = art;
            img.color = Color.white;
            bool sliced = art.border != Vector4.zero;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            if (sliced)
            {
                // Shrink the caps so top + bottom border always fit the rect height.
                var size = img.rectTransform.sizeDelta;
                float need = Mathf.Max((art.border.y + art.border.w) / Mathf.Max(1f, size.y),
                                       (art.border.x + art.border.z) / Mathf.Max(1f, size.x));
                img.pixelsPerUnitMultiplier = Mathf.Max(1f, need * 1.05f);
            }
        }

        private static void AddOutline(Text t, float d)
        {
            var outline = t.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0, 0.12f, 0.9f);
            outline.effectDistance = new Vector2(d, -d);
        }

        /// <summary>Hides the code label when the button art already carries its caption.</summary>
        private void SkinButton(Image img, Text label, Sprite art)
        {
            if (art == null) return;
            img.sprite = art;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
            if (label != null && buttonArtHasCaption) label.text = "";
        }

        private void BuildPanel()
        {
            var panel = SlotFiveUi.Box("Panel", Stage, SlotFiveLayout.Panel, SlotFiveColors.PanelBg);
            Skin(panel, panelSprite);
            // Listeners are added in Bind (the buttons are saved in the scene, the match only exists in play).
            SlotFiveUi.Button("sf-help", Stage, SlotFiveLayout.HelpBtn, "?", 34, SlotFiveColors.Button, SlotFiveColors.Text, out var helpLabel, out var helpImg);
            SkinButton(helpImg, helpLabel, helpBtnSprite);
            SlotFiveUi.Button("sf-fast", Stage, SlotFiveLayout.FastBtn, "Nhanh", 17, SlotFiveColors.Button, SlotFiveColors.Text, out _fastLabel, out _fastImg);
            SkinButton(_fastImg, _fastLabel, fastBtnSprite);
            SlotFiveUi.Button("sf-spin", Stage, SlotFiveLayout.SpinBtn, HintCaption, 36, SlotFiveColors.Spin, SlotFiveColors.SpinText, out var spinLabel, out _spinImg);
            // Oval spin button.
            _spinImg.sprite = SlotFiveUi.Circle;
            _spinImg.type = Image.Type.Simple;
            SkinButton(_spinImg, spinLabel, spinBtnSprite);
            SlotFiveUi.Button("sf-new", Stage, SlotFiveLayout.NewBtn, "Trận mới", 18, SlotFiveColors.Button, SlotFiveColors.Text, out _newLabel, out _newImg);
            SkinButton(_newImg, _newLabel, newBtnSprite);
        }

        private void BuildLegend()
        {
            var bg = SlotFiveUi.Box("Legend", Stage, SlotFiveLayout.Legend, SlotFiveColors.Hex(0x0E1222), SlotFiveUi.Rounded);
            bg.raycastTarget = true;
            Skin(bg, legendSprite);
            _legend = bg.rectTransform;
            var title = SlotFiveUi.Label("Title", _legend, "Chú giải", 26, SlotFiveColors.Text, TextAnchor.UpperLeft);
            title.rectTransform.offsetMin = new Vector2(20, 0);
            title.rectTransform.offsetMax = new Vector2(0, -20);
            SlotFiveUi.Button("sf-help-close", _legend, new Rect(SlotFiveLayout.Legend.width - 64, 0, 64, 64), "X", 28,
                SlotFiveColors.Button, SlotFiveColors.Text, out _, out _);
            _legend.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ apply layout (scene UI ← SlotFiveLayout)

        private static readonly Color ButtonCaption = new Color(1f, 0.97f, 0.88f);
        private static readonly Color SpinCaption = new Color(0.27f, 0.11f, 0.04f);

        /// <summary>
        /// Moves / resizes / re-skins the named UI objects to SlotFiveLayout and the assigned art. Other objects and other
        /// properties are left alone, so it can run on a saved, hand-edited scene (menu Slot Five → Apply Layout).
        /// </summary>
        public void ApplyLayout()
        {
            Stage = (RectTransform)transform.Find(CanvasName + "/Stage");
            var background = Stage.Find("BackgroundClip/Background");
            if (background != null && stageBgSprite != null)
            {
                _stageBg = background.GetComponent<Image>();
                _stageBgClip = background.parent.GetComponent<RectMask2D>();
                _stageBg.sprite = stageBgSprite;
                SlotFiveUi.Fill((RectTransform)background.parent);   // a hand offset made for the old art
                stageBgOffset = Vector2.zero;
                stageBgScale = 1f;
                ApplyBackground();
            }

            var frame = Place("ReelFrame", SlotFiveLayout.ReelFrame);
            var icons = new List<int>();
            for (int i = 0; i < SlotFiveConst.IconCount; i++) if (IconSprite(i) != null) icons.Add(i);
            if (icons.Count == 0) icons.Add(0);
            var origin = SlotFiveLayout.CellOrigin;
            float colH = (SlotFiveConst.Rows - 1) * SlotFiveLayout.PitchY + SlotFiveLayout.CellHeight;
            for (int x = 0; x < SlotFiveConst.Cols; x++)
            {
                var col = Need<RectTransform>(frame, $"Reel{x}");
                SlotFiveUi.Place(col, new Rect(origin.x + SlotFiveLayout.PitchX * x, origin.y, SlotFiveLayout.CellWidth, colH));
                for (int j = 0; j < 5; j++)
                {
                    var root = Need<RectTransform>(col, $"Cell{j}");
                    SlotFiveUi.Place(root, new Rect(0, (j - 1) * SlotFiveLayout.PitchY, SlotFiveLayout.CellWidth, SlotFiveLayout.CellHeight));
                    var v = new CellView
                    {
                        Root = root,
                        Glow = Need<Image>(root, "Glow"),
                        Bg = Need<Image>(root, "Tile"),
                        Glyph = Need<Text>(root, "Tile/Glyph"),
                        Flash = Need<Image>(root, "Tile/Flash"),
                        Icon = -1,
                    };
                    v.Bg.rectTransform.offsetMin = new Vector2(Inset, Inset);
                    v.Bg.rectTransform.offsetMax = new Vector2(-Inset, -Inset);
                    SetCell(v, icons[(x * 3 + j) % icons.Count]);
                    v.Glow.color = new Color(1, 1, 1, 0);
                    v.Flash.color = new Color(1, 1, 1, 0);
                }
            }

            foreach (var side in new[] { Side.Player, Side.Foe })
            {
                var fighter = Place(FighterName(side), SlotFiveLayout.Fighter(side)).GetComponent<Image>();
                if (FighterSprite(side) != null) fighter.sprite = FighterSprite(side);

                var hud = Place(HudName(side), SlotFiveLayout.Hud(side));
                Skin(hud.GetComponent<Image>(), hpTrackSprite);
                var inner = new Rect(4, 4, SlotFiveLayout.Hud(side).width - 8, SlotFiveLayout.Hud(side).height - 8);
                SlotFiveUi.Place(Need<RectTransform>(hud, "Hp"), inner);
                SlotFiveUi.Place(Need<RectTransform>(hud, "Shield"), new Rect(inner.x, inner.yMax - 6, inner.width, 6));
                PlaceMpBar(hud);

                if (Stage.Find(side == Side.Player ? "PlayerTag" : "FoeTag") != null)
                    Place(side == Side.Player ? "PlayerTag" : "FoeTag", SlotFiveLayout.Tag(side));
            }

            var vs = Stage.Find("Vs");
            if (vs != null) vs.gameObject.SetActive(vsSprite != null);

            var panel = Place("Panel", SlotFiveLayout.Panel).GetComponent<Image>();
            if (panelSprite != null) Skin(panel, panelSprite);

            var banner = Place("TurnBanner", SlotFiveLayout.TurnBanner);
            banner.GetComponent<Image>().enabled = bannerSprite != null;
            var bannerText = Need<Text>(banner, "Text");
            if (bannerText.GetComponent<Outline>() == null) AddOutline(bannerText, 1.2f);

            ApplyButton("sf-help", SlotFiveLayout.HelpBtn, helpBtnSprite, null, 34, Vector2.zero, ButtonCaption);
            ApplyButton("sf-fast", SlotFiveLayout.FastBtn, fastBtnSprite, "Nhanh", 14, new Vector2(0f, -17f), ButtonCaption);
            ApplyButton("sf-spin", SlotFiveLayout.SpinBtn, spinBtnSprite, HintCaption, 34, Vector2.zero, SpinCaption);
            ApplyButton("sf-new", SlotFiveLayout.NewBtn, newBtnSprite, "Trận mới", 16, new Vector2(20f, 0f), ButtonCaption);
        }

        private RectTransform Place(string path, Rect r) => SlotFiveUi.Place(Need<RectTransform>(Stage, path), r);

        private void ApplyButton(string name, Rect r, Sprite art, string caption, int size, Vector2 offset, Color color)
        {
            var img = Need<Image>(Stage, name);
            // Centre pivot: preserveAspect then centres the art in the tap box, under the caption.
            SlotFiveUi.Center(img.rectTransform, r.center, r.size);
            var label = Need<Text>(img.transform, "Label");
            SkinButton(img, label, art);
            if (art == null || buttonArtHasCaption) return;
            label.text = caption ?? "";   // "?" and the arrows are part of the art
            label.fontSize = size;
            label.color = color;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = offset;
            var outline = label.GetComponent<Outline>();
            if (outline == null) outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = name == "sf-spin" ? new Color(1f, 0.91f, 0.59f, 0.9f) : new Color(0.18f, 0.07f, 0.2f, 0.95f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        // ------------------------------------------------------------ bind (scene UI → fields)

        private readonly RectTransform[] _hud = new RectTransform[2];
        private readonly Vector2[] _fighterBase = new Vector2[2];

        private static T Need<T>(Transform parent, string path) where T : Component
        {
            var t = parent != null ? parent.Find(path) : null;
            var c = t != null ? t.GetComponent<T>() : null;
            if (c == null)
                Debug.LogError($"[SlotFive] UI thiếu '{path}' ({typeof(T).Name}) dưới '{(parent != null ? parent.name : "?")}'. " +
                               "Đổi tên lại cho đúng hoặc chạy menu Slot Five → Rebuild UI.");
            return c;
        }

        private static string FighterName(Side side) => side == Side.Player ? "PlayerFighter" : "FoeFighter";
        private static string HudName(Side side) => side == Side.Player ? "PlayerHud" : "FoeHud";

        /// <summary>Finds the scene UI by name and wires references and button listeners. Positions stay as authored.</summary>
        private void Bind()
        {
            var canvas = transform.Find(CanvasName);
            Stage = Need<RectTransform>(canvas, "Stage");

            var bg = Stage.Find("BackgroundClip/Background");
            _stageBg = bg != null ? bg.GetComponent<Image>() : null;
            _stageBgClip = bg != null ? bg.parent.GetComponent<RectMask2D>() : null;

            // Match-3: the 4 x 4 reel panel is hidden (also inactive in the saved scene); the 7 x 7 board lives in the
            // scene (Build Scene → EnsureBoard) and is only completed here if something is missing.
            var frame = Stage.Find("ReelFrame");
            if (frame != null) frame.gameObject.SetActive(false);
            var gold = Stage.Find("GridFrame");
            if (gold != null) gold.gameObject.SetActive(false);
            BuildBoard();

            foreach (var side in new[] { Side.Player, Side.Foe })
            {
                int i = (int)side;
                _fighters[i] = Need<Image>(Stage, FighterName(side));
                _fighterBase[i] = _fighters[i].rectTransform.anchoredPosition;
                _hud[i] = Need<RectTransform>(Stage, HudName(side));
                _hpFill[i] = Need<Image>(_hud[i], "Hp");
                _shieldFill[i] = Need<Image>(_hud[i], "Shield");
                _hpText[i] = Need<Text>(_hud[i], "Text");
            }
            BindMpBars();
            BindStatusHud();

            _banner = Need<Text>(Stage, "TurnBanner/Text");

            Need<Button>(Stage, "sf-help").onClick.AddListener(() => Match.ToggleLegend());
            Need<Button>(Stage, "sf-fast").onClick.AddListener(() => Match.ToggleFast());
            Need<Button>(Stage, "sf-spin").onClick.AddListener(ShowHint);   // match-3: the spin button shows a hint
            Need<Button>(Stage, "sf-new").onClick.AddListener(() => Match.NewMatch());
            _fastImg = Need<Image>(Stage, "sf-fast");
            _fastLabel = Need<Text>(Stage, "sf-fast/Label");
            _spinImg = Need<Image>(Stage, "sf-spin");
            _spinLabel = Need<Text>(Stage, "sf-spin/Label");
            if (!buttonArtHasCaption) _spinLabel.text = HintCaption;          // match-3: the scene label still says QUAY
            _newImg = Need<Image>(Stage, "sf-new");
            _newLabel = Need<Text>(Stage, "sf-new/Label");

            _legend = Need<RectTransform>(Stage, "Legend");
            Need<Button>(_legend, "sf-help-close").onClick.AddListener(() => Match.CloseLegend());
            _legend.gameObject.SetActive(false);

            _fxLayer = Need<RectTransform>(Stage, "Fx");
            _vfxLayer = Stage.Find("VfxLayer");
            if (_vfxLayer == null)
            {
                _vfxLayer = new GameObject("VfxLayer").transform;
                _vfxLayer.SetParent(Stage, false);
            }
            _vfxLayer.localScale = Vector3.one * pxPerMetre;

            BindSettings();
            ApplyBackground();
        }

        // ------------------------------------------------------------ positions from the scene UI

        /// <summary>World rect of rt in stage px (top-left origin, y down), so moved / scaled UI still lines up.</summary>
        private Rect StageRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Vector2 a = Stage.InverseTransformPoint(c[0]), b = Stage.InverseTransformPoint(c[2]);
            var s = Stage.rect;
            return Rect.MinMaxRect(a.x - s.xMin, s.yMax - b.y, b.x - s.xMin, s.yMax - a.y);
        }

        /// <summary>
        /// Rest centre of grid cell (x, y), from its reel column in the scene. Not from the cell itself: when the last
        /// reel stops, resolving starts before Render() has moved that column's cells back from their scroll offset.
        /// </summary>
        /// <summary>Stage px of the centre of cell (x, y), from the board as placed in the scene.</summary>
        private Vector2 CellCenterPx(int x, int y) => GemLayerRect.position + BoardPx(x, y) * BoardScale;

        /// <summary>Fighter rect at rest (without the hit shake).</summary>
        private Rect FighterPx(Side side)
        {
            var r = StageRect(_fighters[(int)side].rectTransform);
            var shake = _fighters[(int)side].rectTransform.anchoredPosition - _fighterBase[(int)side];
            r.x -= shake.x;
            r.y += shake.y;   // dodge hop (anchored y is up, stage y is down)
            return r;
        }

        private Vector2 CastFrom(Cast c)
        {
            var chains = Match.LastChains;
            if (c.ChainIndex < 0 || c.ChainIndex >= chains.Count) return c.From;
            var cells = chains[c.ChainIndex].Cells;
            var sum = Vector2.zero;
            foreach (var cell in cells) sum += CellCenterPx(cell.X, cell.Y);
            return sum / Mathf.Max(1, cells.Length);
        }

        private Vector2 CastTo(Cast c) => FighterPx(c.Target).center;

        /// <summary>Float text box of a side, kept at the same place relative to its fighter as in the layout.</summary>
        private Rect FloatBox(Side side)
        {
            var box = SlotFiveLayout.Float(side);
            var moved = FighterPx(side).position - SlotFiveLayout.Fighter(side).position;
            box.position += moved;
            return box;
        }

        private void FillLegend()
        {
            for (int i = _legend.childCount - 1; i >= 0; i--)
                if (_legend.GetChild(i).name.StartsWith("Row")) Destroy(_legend.GetChild(i).gameObject);
            var t = Match.MatchTuning;
            // Rows and note must stay inside the gold frame of the legend art (about 28 px in from each side).
            float y = 70;
            foreach (int icon in Match.ActiveIcons)
            {
                var row = SlotFiveUi.Node($"Row{icon}", _legend);
                SlotFiveUi.Place(row, new Rect(30, y, _legend.rect.width - 60, 58));
                var art = IconSprite(icon);
                var tile = SlotFiveUi.Box("Tile", row, new Rect(0, 4, 52, 52), CellColor(icon), art != null ? art : SlotFiveUi.Rounded);
                tile.preserveAspect = art != null;
                if (art == null) SlotFiveUi.Label("Glyph", tile.transform, SlotFiveColors.Glyph[icon], 13, SlotFiveColors.GlyphColor(icon));
                var kind = SlotFiveConst.IconKinds[icon];
                string what = kind == Kind.Damage ? $"sát thương {t.BaseOf(icon)}"
                    : kind == Kind.Heal ? $"hồi máu {t.BaseOf(icon)}"
                    : kind == Kind.Shield ? $"khiên {t.BaseOf(icon)}"
                    : kind == Kind.Mana ? $"năng lượng {t.BaseOf(icon)} MP (cho kỹ năng)" : "nổ lan 2 hàng / cột kề bên";
                var text = SlotFiveUi.Label("Text", row, $"{SlotFiveConst.IconNames[icon]}: {what}", 20, SlotFiveColors.Text, TextAnchor.MiddleLeft, FontStyle.Normal);
                text.rectTransform.offsetMin = new Vector2(66, 0);
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                y += 60;
            }
            var note = SlotFiveUi.Node("RowNote", _legend);
            SlotFiveUi.Place(note, new Rect(30, y + 2, _legend.rect.width - 60, 24));
            SlotFiveUi.Label("Text", note, $"3 viên: x1, 4+ viên: x{t.sfLen4Mult}, mỗi đợt nổ dây chuyền +{t.sfCascadeStep:0.##}", 17, SlotFiveColors.Muted, TextAnchor.MiddleLeft, FontStyle.Normal);
        }

        // ------------------------------------------------------------ events

        private void OnMatchStarted()
        {
            LayoutBoard(Match.Grid, Match.Tiers);
            _selected = null;
            _hint = null;
            _pressCell = null;
            _inputLockUntil = double.NegativeInfinity;
            _highlightOn = false;
            _highlight.Clear();
            _pendingPops.Clear();
            ClearSwords();
            foreach (var f in _fx) Destroy(f.Img.gameObject);
            _fx.Clear();
            foreach (var f in _floats) Destroy(f.Text.gameObject);
            _floats.Clear();
            foreach (var p in _liveProjectiles.Values) if (p != null) Destroy(p);
            _liveProjectiles.Clear();
            if (_vfxLayer != null) for (int i = _vfxLayer.childCount - 1; i >= 0; i--) Destroy(_vfxLayer.GetChild(i).gameObject);
            FillLegend();
        }

        /// <summary>" (1/2)" when more than one extra turn in a row is allowed; nothing when the cap is 1.</summary>
        private string ExtraCount(int inRow) =>
            Match.MatchTuning.sfExtraTurnMax > 1 ? $" ({inRow}/{Match.MatchTuning.sfExtraTurnMax})" : "";

        private void OnResolveStarted()
        {
            if (!Match.CastsPerWave) foreach (var cast in Match.LastCasts) if (IsSwordRain(cast)) SpawnSwords(cast);
            var mv = Match.LastMove;
            if (mv != null && mv.ExtraTurn)
            {
                // Big chain: the mover keeps the turn (brief_match3 11). Centred over the board, replaces the wave float.
                var b = BoardRect;
                string who = mv.Side == Side.Player ? "Thêm lượt!" : "Đối thủ thêm lượt!";
                // Why: "Ăn 4+" (a match of 4+), "Liên hoàn xN" (3+ waves), or both.
                string why = mv.ByMatch && mv.ByCascade ? $"Ăn 4+ · Liên hoàn x{mv.Steps.Count}"
                    : mv.ByMatch ? "Ăn 4+" : mv.ByCascade ? $"Liên hoàn x{mv.Steps.Count}" : "";
                if (Match.MatchTuning.sfExtraTurnStack != 0)
                {
                    // Stacking (brief_match3 16): big "Còn N lượt" in the middle of the board, the reason under it.
                    string gain = mv.ExtraGain > 1 ? $"Combo lớn +{mv.ExtraGain}" : mv.ExtraGain == 1 ? "+1" : "";
                    string head = mv.Side == Side.Player ? $"Còn {mv.ExtraTurnsLeft} lượt" : $"Đối thủ còn {mv.ExtraTurnsLeft} lượt";
                    string sub = why.Length > 0 && gain.Length > 0 ? $"{why} · {gain}" : why + gain;
                    SpawnBoardFloat(new Vector2(b.center.x, b.center.y), sub.Length > 0 ? $"{head}  ({sub})" : head,
                        new Color(0.45f, 1f, 0.55f), 38);
                    return;
                }
                SpawnBoardFloat(new Vector2(b.center.x, b.center.y), $"{who} {why}{ExtraCount(mv.ExtraTurnsInRow)}",
                    new Color(0.45f, 1f, 0.55f), 34);
            }
        }

        private float PopStepMs(int cells) => cells > 1 ? Mathf.Min(matchPopStaggerMs, 500f / (cells - 1)) : 0f;

        /// <summary>Starts the pops whose turn has come (see the order in OnResolveStarted).</summary>
        private void FirePops(double now)
        {
            // Chain flash fallback lasts at most eff(castDelay + castFlight).
            double flash = Match.Timing.CastDelayMs + Match.Timing.CastFlightMs;
            for (int k = 0; k < _pendingPops.Count; k++)
            {
                if (_pendingPops[k].At > now) continue;
                var cell = _pendingPops[k].Cell;
                int icon = _pendingPops[k].Icon;
                float intensity = _pendingPops[k].Intensity > 0f ? _pendingPops[k].Intensity : matchPopIntensity;
                _pendingPops.RemoveAt(k--);
                var c = SlotFiveColors.Icon[icon];
                var at = CellCenterPx(cell.X, cell.Y);
                // Volt cells glow softer so the blue-white bolts keep their contrast on top.
                float glowAlpha = icon == 1 && voltLinkPrefab != null ? 0.4f : 0.7f;
                if (matchPopPrefab != null) SpawnMatchPop(at, SlotFiveColors.Accent[icon], intensity);
                else if (chainFlashPrefab != null) SpawnVfx(chainFlashPrefab, at, 0f, flash / 1000.0 + 0.1, new Color(c.r, c.g, c.b, glowAlpha));
                else SpawnFx(SlotFiveUi.Rounded, at, 96, 120, new Color(c.r, c.g, c.b, 0.85f), flash);
            }
        }

        private void OnCastImpacted(Cast c, int hpDelta, int shieldDelta)
        {
            double tail = Mathf.Max(1, Match.Timing.CastTailMs);
            var color = SlotFiveColors.Icon[c.Icon];
            // The projectile is destroyed exactly when its hit starts.
            if (_liveProjectiles.TryGetValue(c, out var proj)) { if (proj != null) Destroy(proj); _liveProjectiles.Remove(c); }
            var to = CastTo(c);
            var tier = HitTier(c.Tier);
            var hit = hitPrefabs != null && c.Icon < hitPrefabs.Length ? hitPrefabs[c.Icon] : null;
            var tierColors = CastColors(c.Icon, c.Tier);
            if (IsDodge(c)) SpawnWhiff(c, to, tail);                      // miss: no impact on the empty spot
            else if (IsStrike(c) || IsSwordRain(c)) { }   // these carry their own impact (one impact flash)
            else if (hit != null)
            {
                var hitGo = SpawnVfx(hit, to, 0f, tail / 1000.0 + 0.1, null);
                ScaleInstance(hitGo, tier.impactScale * CritImpact(c));
                RecolorInstance(hitGo, tierColors);
            }
            else SpawnFx(SlotFiveUi.Circle, to, 40 * tier.impactScale, 104 * tier.impactScale, tierColors?.Glow ?? color, tail);
            if (IsCrit(c)) SpawnCritBurst(to, tail);
            if (c.Kind == Kind.Damage)
            {
                if (c.Absorbed > 0)
                {
                    if (blockPrefab != null) SpawnVfx(blockPrefab, to, 0f, tail / 1000.0 + 0.1, null);
                    else SpawnFx(SlotFiveUi.Rounded, to, 70, 96, SlotFiveColors.ShieldBar, tail);
                }
                int ti = (int)c.Target;
                if (!c.Dodged)
                {
                    // A stronger hit right after a weaker one keeps the stronger shake / flash; crits shake harder.
                    float amp = tier.shakeScale * (IsCrit(c) ? critShakeScale : 1f);
                    if (_shake[ti] <= 0.05f || amp >= _shakeAmpHit[ti]) { _shakeAmpHit[ti] = amp; _flashHit[ti] = tier.flashScale * (IsCrit(c) ? critFlashScale : 1f); }
                    _shake[ti] = 1;
                }
                SpawnHitFloat(c, hpDelta, tier.floatScale);
                if (c.Absorbed > 0) SpawnFloat(c.Target, $"Chặn {c.Absorbed}", SlotFiveColors.ShieldBar, tier.floatScale);
                if (!c.Dodged && hpDelta == 0 && c.Absorbed == 0) SpawnFloat(c.Target, "0", SlotFiveColors.Muted, tier.floatScale);
            }
            else if (c.Kind == Kind.Heal) SpawnFloat(c.Target, $"+{hpDelta}", SlotFiveColors.Hp, tier.floatScale);
            else if (c.Kind == Kind.Mana)
            {
                SpawnFloat(c.Target, $"+{c.Value} MP", SlotFiveColors.Accent[SlotFiveConst.ManaIcon], tier.floatScale);
                _mpFlash[(int)c.Target] = 1f;
            }
            else SpawnFloat(c.Target, $"Khiên +{shieldDelta}", SlotFiveColors.ShieldBar, tier.floatScale);
        }

        private bool IsStrike(Cast c) => c.Icon == 1 && voltStrikePrefab != null;

        // ------------------------------------------------------------ sword rain (Docs/VFX/SF_SwordRain/Plan.md)

        private bool IsSwordRain(Cast c) => c.Icon == 4 && swordProjPrefab != null;

        private sealed class Sword
        {
            public GameObject Go;
            public Vector2 From, To;
            public double Appear, Start, End;
            public bool Shown;
            public Transform Wake;
            public float Angle;
            public bool Final;
            public float Trail = 1f, Impact = 1f;   // hitFx of its cast (x critImpactScale on a crit)
            public bool Dodged;                      // the target steps away: no impact
            public (Color Core, Color Glow)? Colors; // castColors of its cast's tier (null = prefab colours)
        }

        private readonly List<Sword> _swords = new List<Sword>();
        /// <summary>One sword per icon of the chain, in pop order; the last one lands exactly on the cast impact.</summary>
        private void SpawnSwords(Cast c)
        {
            var chains = Match.LastChains;
            if (c.ChainIndex < 0 || c.ChainIndex >= chains.Count) return;
            var cells = new List<Cell>(chains[c.ChainIndex].Cells);
            cells.Sort(PopOrder);
            int n = cells.Count;
            float flight = c.ImpactMs - c.LaunchMs;                                   // already scaled
            float gap = n > 1 ? Mathf.Min(swordGapMs * TimeScale, flight * 0.45f / (n - 1)) : 0f;
            float fly = Mathf.Max(1f, Mathf.Min(swordFlightMs * TimeScale, flight - (n - 1) * gap));
            var centre = CastTo(c);
            for (int i = 0; i < n; i++)
            {
                bool last = i == n - 1;
                var s = new Sword
                {
                    From = CellCenterPx(cells[i].X, cells[i].Y),
                    To = centre,                                             // every sword stabs the same spot
                    End = Match.CastBase + c.ImpactMs - (n - 1 - i) * gap,
                    Final = last,
                    Trail = HitTier(c.Tier).trailScale,
                    Impact = HitTier(c.Tier).impactScale * CritImpact(c),
                    Dodged = IsDodge(c),
                    Colors = CastColors(c.Icon, c.Tier),
                };
                s.Start = s.End - fly;
                // Called when resolving starts: the sword forms in its cell before the cast launches.
                float appear = swordAppearMs * TimeScale;
                s.Appear = Match.CastBase + c.LaunchMs - appear + (n > 1 ? i * Mathf.Min(70f * TimeScale, appear * 0.5f / (n - 1)) : 0f);
                var d = s.To - s.From;
                s.Angle = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
                s.Go = SpawnVfx(swordProjPrefab, s.From, s.Angle, -1, null);
                RecolorInstance(s.Go, s.Colors);
                s.Go.transform.localScale = Vector3.one * swordScale * s.Trail;  // particles use Scaling Mode Hierarchy
                s.Wake = s.Go.transform.Find("Wake");
                s.Go.SetActive(false);
                _swords.Add(s);
            }
        }

        private void RenderSwords(double now)
        {
            for (int i = _swords.Count - 1; i >= 0; i--)
            {
                var s = _swords[i];
                if (now < s.Appear) continue;
                if (s.Go != null && !s.Shown)
                {
                    s.Shown = true;
                    s.Go.SetActive(true);
                    if (s.Wake != null) s.Wake.gameObject.SetActive(false);          // no wake while it hangs in the cell
                    if (swordAppearPrefab != null)
                    {
                        var appear = SpawnVfx(swordAppearPrefab, s.From, 0f, 0.4, null);
                        appear.transform.localScale = Vector3.one * (swordScale * swordAppearScale * s.Trail);
                        RecolorInstance(appear, s.Colors);
                    }
                }
                float p = (float)((now - s.Start) / System.Math.Max(1.0, s.End - s.Start));
                if (p < 1f && s.Go != null)
                {
                    // Forms in 140 ms (centred on the cell), then flies tip first from there.
                    float grow = Mathf.SmoothStep(0.15f, 1f, (float)((now - s.Appear) / (140f * Mathf.Max(0.01f, TimeScale))));
                    // Big while it hangs in the cell, back to swordScale over the first third of the flight.
                    float size = grow * Mathf.Lerp(swordAppearScale, 1f, Mathf.Clamp01(p * 3f));
                    s.Go.transform.localScale = Vector3.one * (swordScale * size * s.Trail);
                    if (p < 0f)
                    {
                        var dir = (s.To - s.From).normalized;
                        s.Go.transform.localPosition = ToVfx(s.From + dir * (SwordHalfPx * size));
                        continue;
                    }
                    if (s.Wake != null && !s.Wake.gameObject.activeSelf) s.Wake.gameObject.SetActive(true);
                    float eased = SwordCurve(p);                                           // slow out of the cell, then a fast stab
                    var start = s.From + (s.To - s.From).normalized * (SwordHalfPx * swordAppearScale);
                    s.Go.transform.localPosition = ToVfx(Vector2.Lerp(start, s.To, eased));
                    continue;
                }
                if (s.Go != null) Destroy(s.Go);
                if (swordImpactPrefab != null && !s.Dodged) SpawnSwordImpact(s);     // the sword itself is gone now
                if (s.Final && swordFinalPrefab != null && !s.Dodged)
                {
                    var final = SpawnVfx(swordFinalPrefab, s.To, 0f, 0.25, null);
                    final.transform.localScale = Vector3.one * swordScale * s.Impact;
                    RecolorInstance(final, s.Colors);
                }
                _swords.RemoveAt(i);
            }
        }

        /// <summary>Half the sword qi's length on screen (its root is the tip, authored 5.8 m long).</summary>
        private float SwordHalfPx => 2.9f * swordScale * pxPerMetre;

        /// <summary>Impact where a sword hits: the shard burst (prefab root) is turned to spray on along the sword's path.</summary>
        private void SpawnSwordImpact(Sword s)
        {
            var go = SpawnVfx(swordImpactPrefab, s.To, 0f, 0.6, null);
            go.transform.localScale = Vector3.one * (swordScale * swordImpactScale * s.Impact);
            RecolorInstance(go, s.Colors);
            // Layers set to Scaling Mode Local ignore the root's scale: give them the extra factor on their size.
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                if (ps.main.scalingMode != ParticleSystemScalingMode.Hierarchy)
                {
                    var main = ps.main;
                    main.startSizeMultiplier *= swordImpactScale * s.Impact;
                }
        }

        /// <summary>Flight progress: eases off slowly until swordSlowTime, then rushes the rest of the way at constant speed.</summary>
        private float SwordCurve(float p)
        {
            float a = Mathf.Clamp(swordSlowTime, 0.01f, 0.99f), d = Mathf.Clamp01(swordSlowDistance);
            if (p < a) return d * (p / a) * (p / a);
            return d + (1f - d) * (p - a) / (1f - a);
        }

        private void ClearSwords()
        {
            foreach (var s in _swords) if (s.Go != null) Destroy(s.Go);
            _swords.Clear();
        }

        /// <summary>Match pop order: bottom row first, left to right within a row.</summary>
        private static int PopOrder(Cell a, Cell b) => a.Y != b.Y ? b.Y.CompareTo(a.Y) : a.X.CompareTo(b.X);

        /// <summary>Centre of the cell of the cast's chain that pops last (the chain centre if the chain is unknown).</summary>
        private Vector2 LastPoppedPx(Cast c)
        {
            var chains = Match.LastChains;
            if (c.ChainIndex < 0 || c.ChainIndex >= chains.Count) return CastFrom(c);
            var cells = chains[c.ChainIndex].Cells;
            var last = cells[0];
            foreach (var cell in cells) if (PopOrder(cell, last) > 0) last = cell;
            return CellCenterPx(last.X, last.Y);
        }

        /// <summary>
        /// Volt strike: spawned at launch on the chain, aimed and stretched to the fighter, played at a speed that lands the
        /// bolt (prefab time voltStrikeHitTime) right on the cast impact.
        /// </summary>
        private void SpawnStrike(Cast c)
        {
            // Display only: a Nova-tier cast fires several thinner bolts (hitFx.boltCount), its value is applied once.
            var tier = HitTier(c.Tier);
            int n = Mathf.Max(1, tier.boltCount);
            // Art lead: "điểm đến của các tia sét về cùng 1 chỗ trên nhân vật, còn điểm bắt đầu rải random ở các icon trên
            // bàn chơi". Bolt 0 leaves the chain; the others leave random board cells (view-only rng, never the battle's),
            // not on the chain and not next to another start, so they fan out.
            var starts = new List<Vector2> { LastPoppedPx(c) };
            foreach (var cell in RandomStartCells(c, n - 1)) starts.Add(CellCenterPx(cell.X, cell.Y));
            for (int k = 0; k < n; k++) SpawnBolt(c, k, n, tier, starts[k]);
        }

        /// <summary>
        /// `count` distinct board cells for extra bolts / swords (view-only rng, never the battle's): not on the cast's
        /// chain and not next to each other, so they fan out.
        /// </summary>
        private List<Cell> RandomStartCells(Cast c, int count)
        {
            var used = new List<Cell>();
            var chains = Match.LastChains;
            if (c.ChainIndex >= 0 && c.ChainIndex < chains.Count) used.AddRange(chains[c.ChainIndex].Cells);
            var picked = new List<Cell>();
            for (int k = 0; k < count; k++)
            {
                Cell? pick = null;
                for (int attempt = 0; attempt < 60 && !pick.HasValue; attempt++)
                {
                    var cand = new Cell(_decor.Next(Size), _decor.Next(Size));
                    if (used.Contains(cand)) continue;
                    bool near = false;
                    foreach (var p in picked) if (Mathf.Abs(p.X - cand.X) <= 1 && Mathf.Abs(p.Y - cand.Y) <= 1) near = true;
                    if (!near || attempt > 40) pick = cand;   // a crowded board may have to accept a neighbour
                }
                var cell = pick ?? new Cell(_decor.Next(Size), _decor.Next(Size));
                picked.Add(cell);
                used.Add(cell);
            }
            return picked;
        }

        /// <summary>
        /// Bolt k of n from `from` (stage px) to the cast's hit point: the first one carries the impact layers (At*) and
        /// the lingering arcs; the others use their own particle seed and a mirrored zigzag, and come boltStaggerMs apart.
        /// </summary>
        private void SpawnBolt(Cast c, int k, int n, HitFxTier tier, Vector2 from)
        {
            var baseTo = CastTo(c);
            var to = baseTo;                                                  // every bolt hits the same point
            var d = to - from;
            float angle = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
            float ratio = d.magnitude / pxPerMetre / Mathf.Max(0.01f, voltStrikeLength);

            var go = Instantiate(voltStrikePrefab, _vfxLayer, false);
            go.transform.localPosition = ToVfx(from);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            if (k % 2 == 1) go.transform.localScale = new Vector3(1f, -1f, 1f);   // mirrored zigzag

            double flightSec = (c.ImpactMs - c.LaunchMs) / 1000.0 - 0.02 * TimeScale;
            float speed = voltStrikeHitTime / Mathf.Max(0.05f, (float)flightSec);
            float delay = k * tier.boltStaggerMs * TimeScale / 1000f;                   // real seconds
            var block = new MaterialPropertyBlock();
            var feet = FighterPx(c.Target);
            var feetPx = new Vector2(feet.center.x, feet.yMax - feet.height * 0.08f);
            bool lingers = k == 0 && !HasLaterStrike(c);   // one lingering arc per attack, not one per chain / bolt
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                bool at = ps.name.StartsWith("At");
                if ((!lingers && ps.name.StartsWith("AtLinger")) || (k > 0 && at) || (at && IsDodge(c))) { ps.gameObject.SetActive(false); continue; }
                var main = ps.main;
                main.simulationSpeed = speed;
                if (delay > 0f) main.startDelay = main.startDelay.constant + delay * speed;   // in simulation seconds
                ps.useAutoRandomSeed = false;
                ps.randomSeed = (uint)(1013 + 7919 * k + ps.name.Length * 31);                       // own path per bolt
                var r = ps.GetComponent<ParticleSystemRenderer>();
                // Instance only: bolt layers by boltScale, the At* ends bigger (impactScale).
                float grow = at ? tier.impactScale * CritImpact(c) : tier.boltScale;
                main.startSizeMultiplier *= grow;
                if (r.renderMode == ParticleSystemRenderMode.Stretch)
                {
                    r.lengthScale *= ratio / grow;   // stretched length = size x lengthScale: keep the bolt reaching the fighter
                    r.GetPropertyBlock(block);
                    block.SetFloat("_Aspect", r.lengthScale);
                    r.SetPropertyBlock(block);
                }
                // The lingering arcs hug the body: the rect centre is at the hips because the art includes the ground ring.
                if (ps.name.StartsWith("AtLinger")) ps.transform.position = _vfxLayer.TransformPoint(ToVfx(new Vector2(baseTo.x, feet.y + feet.height * 0.43f)));
                else if (ps.name.StartsWith("AtFeet")) ps.transform.position = _vfxLayer.TransformPoint(ToVfx(feetPx));
                else if (at) ps.transform.position = _vfxLayer.TransformPoint(ToVfx(baseTo));
            }
            RecolorInstance(go, CastColors(c.Icon, c.Tier));   // after _Aspect: the block keeps it
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true)) { if (!ps.gameObject.activeSelf) continue; ps.Clear(true); ps.Play(true); }
            Destroy(go, 2.5f / Mathf.Max(0.01f, speed) + delay + 0.05f);   // longest layer (AtLinger) ends at ~2.45 s
        }

        /// <summary>True when the same attack still has a later bolt on this target.</summary>
        private bool HasLaterStrike(Cast c)
        {
            foreach (var other in Match.LastCasts)
                if (IsStrike(other) && other.Target == c.Target && other.LaunchMs > c.LaunchMs) return true;
            return false;
        }

        private void OnCastLaunched(Cast c)
        {
            ScheduleDodge(c);
            if (IsStrike(c)) { SpawnStrike(c); return; }
            if (IsSwordRain(c)) return;   // its swords were placed in their cells when resolving started
            var prefab = projectilePrefabs != null && c.Icon < projectilePrefabs.Length ? projectilePrefabs[c.Icon] : null;
            if (prefab == null) return;
            // Prefabs fly along local +X: turn the root toward the target (stage y is up, game y is down).
            var from = CastFrom(c);
            var d = CastTo(c) - from;
            float angle = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
            var proj = SpawnVfx(prefab, from, angle, -1, null);
            ScaleInstance(proj, HitTier(c.Tier).trailScale);
            RecolorInstance(proj, CastColors(c.Icon, c.Tier));
            _liveProjectiles[c] = proj;
        }

        /// <summary>
        /// Tints every layer of the (art-lead edited) match pop with the icon's dominant colour; only the root flash keeps
        /// a little white so its core still reads hot. Runtime only: the prefab itself is never modified.
        /// </summary>
        private static void TintPop(GameObject go, Color icon, float strength)
        {
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                float white = ps.transform == go.transform ? 0.45f : ps.name == "Burst" ? 0.3f : 0.15f;
                var main = ps.main;
                var col = Color.Lerp(icon, Color.white, white);
                col.a = Mathf.Clamp01(main.startColor.color.a * 1.25f) * strength;   // authored alpha, boosted
                main.startColor = col;
            }
        }

        /// <summary>
        /// The pop stacked matchPopIntensity times (identical seeds, so the copies overlap and add up) and played
        /// matchPopDuration times slower. Runtime only: the art-lead edited prefab is never modified.
        /// </summary>
        private void SpawnMatchPop(Vector2 at, Color tint, float intensity)
        {
            float stretch = Mathf.Max(0.1f, matchPopDuration);
            for (float left = intensity; left > 0.05f; left -= 1f)
            {
                // Longest layer of the prefab lives up to 1 s (Burst); destroy after it at the stretched speed.
                var pop = SpawnVfx(matchPopPrefab, at, 0f, 1.0 * stretch, null);
                pop.transform.localScale = Vector3.one * matchPopScale;   // particles use Scaling Mode Hierarchy
                TintPop(pop, tint, Mathf.Min(1f, left));
                var systems = pop.GetComponentsInChildren<ParticleSystem>(true);
                foreach (var ps in systems)
                {
                    var main = ps.main;
                    main.simulationSpeed /= stretch;
                }
                var root = pop.GetComponent<ParticleSystem>();
                if (root == null) continue;
                root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                foreach (var ps in systems) { ps.useAutoRandomSeed = false; ps.randomSeed = (uint)(ps.name.GetHashCode() & 0x7fffffff); }
                root.Play(true);
            }
        }

        /// <summary>Card punch (brief "puzzle" pop): 1 -> 1.18 ease-out in 80 ms, then settles back with a small undershoot by 220 ms.</summary>
        private static float PunchScale(float ms)
        {
            if (ms < 0f || ms >= 220f) return 1f;
            if (ms < 80f) { float t = ms / 80f; return 1f + 0.18f * (1f - (1f - t) * (1f - t)); }
            float u = (ms - 80f) / 140f;
            return 1f + 0.18f * Mathf.Cos(u * Mathf.PI * 1.5f) * (1f - u);
        }

        private void SpawnVoltLink(Cell a, Cell b, float delaySeconds, int tier = 0)
        {
            // Nova up: several thinner links (hitFx.linkCount) instead of one thick one, each with its own path.
            var t = HitTier(tier);
            int n = Mathf.Max(1, t.linkCount);
            for (int k = 0; k < n; k++)
                SpawnVoltLinkBolt(a, b, delaySeconds + k * t.boltStaggerMs * 0.5f * TimeScale / 1000f, tier, k, n);
        }

        private void SpawnVoltLinkBolt(Cell a, Cell b, float delaySeconds, int tier, int k, int n)
        {
            float trail = HitTier(tier).boltScale;   // Power / Nova links are thicker and recoloured (castColors)
            var pa = CellCenterPx(a.X, a.Y);
            var pb = CellCenterPx(b.X, b.Y);
            if (n > 1)
            {
                var dir0 = (pb - pa).normalized;
                var off = new Vector2(-dir0.y, dir0.x) * (k - (n - 1) * 0.5f) * 10f;  // side by side, 10 px apart
                pa += off;
                pb += off;
            }
            var d = pb - pa;
            float metres = d.magnitude / pxPerMetre;
            float angle = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
            var go = SpawnVfx(voltLinkPrefab, pa, angle, delaySeconds + 0.5, null);
            if (k % 2 == 1) go.transform.localScale = new Vector3(1f, -1f, 1f);   // mirrored zigzag
            float aspect = metres / Mathf.Max(0.01f, voltLinkWidth) / trail;
            var block = new MaterialPropertyBlock();
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.startDelay = main.startDelay.constant + delaySeconds;
                main.startSizeMultiplier *= trail;
                ps.useAutoRandomSeed = false;
                ps.randomSeed = (uint)(4099 + 6271 * k + ps.name.Length * 17);
                var r = ps.GetComponent<ParticleSystemRenderer>();
                if (r.renderMode == ParticleSystemRenderMode.Stretch)
                {
                    // Diagonal neighbours are farther apart: stretch the bolt and keep its zigzag proportions.
                    r.lengthScale = aspect;
                    r.GetPropertyBlock(block);
                    block.SetFloat("_Aspect", aspect);
                    r.SetPropertyBlock(block);
                }
                else if (ps.transform != go.transform)
                {
                    ps.transform.localPosition = new Vector3(metres, 0f, 0f);   // the tip star sits on B
                }
            }
            RecolorInstance(go, CastColors(1, tier));
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true)) { ps.Clear(true); ps.Play(true); }
        }

        /// <summary>Game px (top-left origin, y down) to VFX-layer metres (stage centre origin, y up).</summary>
        private Vector3 ToVfx(Vector2 gamePx) =>
            new Vector3((gamePx.x - SlotFiveLayout.Width / 2) / pxPerMetre, (SlotFiveLayout.Height / 2 - gamePx.y) / pxPerMetre, 0f);

        /// <summary>Instantiates a particle prefab on the VFX layer, scaled to the turn's speed. lifeSeconds &lt; 0 keeps it.</summary>
        private GameObject SpawnVfx(GameObject prefab, Vector2 atGamePx, float angleDeg, double lifeSeconds, Color? tint)
        {
            var go = Instantiate(prefab, _vfxLayer, false);
            go.transform.localPosition = ToVfx(atGamePx);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            float speed = 1f / Mathf.Max(0.01f, TimeScale);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.simulationSpeed = speed;
            }
            if (tint.HasValue)
            {
                var root = go.GetComponent<ParticleSystem>();
                if (root != null) { var main = root.main; main.startColor = tint.Value; }
            }
            if (lifeSeconds >= 0) Destroy(go, (float)(lifeSeconds * TimeScale) + 0.05f);
            return go;
        }

        private void SpawnFx(Sprite sprite, Vector2 at, float from, float to, Color color, double durationMs, double? startMs = null)
        {
            var img = SlotFiveUi.Node("Fx", _fxLayer).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            SlotFiveUi.Center(img.rectTransform, at, new Vector2(from, from));
            _fx.Add(new Fx { Img = img, Start = startMs ?? Match.Clock, Duration = durationMs, From = from, To = to, Alpha = Mathf.Min(0.95f, color.a) });
        }

        private void SpawnFloat(Side side, string text, Color color, float scale = 1f, bool punch = false)
        {
            var box = FloatBox(side);
            int size = Mathf.RoundToInt(24 * scale);
            var t = SlotFiveUi.Label("Float", _fxLayer, text, size, color);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0, 1);
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(box.width, size + 6);
            // Bigger tier numbers stay on one line (they would wrap out of the one-line box).
            t.horizontalOverflow = scale > 1f ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0, 0, 0, 0.9f);
            // Wide numbers (crits) stay on the stage instead of running off its edge.
            float half = Mathf.Min(t.preferredWidth * (punch ? 1.2f : 1f) / 2f + 8f, SlotFiveLayout.Width / 2f);   // punch floats settle at 1.2x
            _floats.Add(new FloatText
            {
                Text = t, Side = side, Start = Match.Clock, Duration = (punch ? 1000 : 800) * TimeScale,
                X = Mathf.Clamp(box.center.x, half, SlotFiveLayout.Width - half), Punch = punch,
            });
        }

        /// <summary>A float over the board (cascade multiplier, reshuffle): one line, rises 40 px from a stage px.</summary>
        private void SpawnBoardFloat(Vector2 at, string text, Color color, int size)
        {
            // One board float at a time: the next wave's multiplier replaces the previous one.
            for (int i = _floats.Count - 1; i >= 0; i--)
                if (_floats[i].At.HasValue) { Destroy(_floats[i].Text.gameObject); _floats.RemoveAt(i); }
            var t = SlotFiveUi.Label("Float", _fxLayer, text, size, color);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0, 1);
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(BoardRect.width - 40f, size + 8f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0, 0, 0, 0.9f);
            o.effectDistance = new Vector2(2f, -2f);
            // Kept inside the board so it never covers the fighters.
            var b = BoardRect;
            float half = t.preferredWidth / 2f + 6f;
            at.x = Mathf.Clamp(at.x, b.xMin + half, b.xMax - half);
            at.y = Mathf.Clamp(at.y, b.yMin + 60f, b.yMax - size);
            _floats.Add(new FloatText { Text = t, Start = Match.Clock, Duration = 900 * TimeScale, X = at.x, At = at });
        }

        // ------------------------------------------------------------ render

        private void Render()
        {
            var m = Match;
            var s = m.State;
            double now = m.Clock;

            // banner
            string banner;
            switch (m.Phase)
            {
                case Phase.Ended: banner = s.Status == BattleStatus.Won ? "Bạn thắng!" : "Bạn thua!"; break;
                case Phase.FoeWait:
                    banner = s.ExtraTurnsLeft > 0 ? $"Đối thủ còn {s.ExtraTurnsLeft} lượt..."
                        : s.ExtraTurn ? $"Đối thủ được thêm lượt{ExtraCount(s.ExtraTurnsInRow)}..." : "Đối thủ đang nghĩ...";
                    break;
                default:
                    int waves = m.LastMove != null ? m.LastMove.Steps.Count : 0;
                    // Same number as the board float: the multiplier of the last wave cleared.
                    string combo = m.Phase == Phase.Spinning && m.WavesCleared > 1 && m.WavesCleared <= waves
                        ? $"  Dây chuyền x{m.LastMove.Steps[m.WavesCleared - 1].Multiplier:0.##}!" : "";
                    banner = m.Phase == Phase.Idle
                        ? (s.ExtraTurnsLeft > 0 ? $"Còn {s.ExtraTurnsLeft} lượt: đổi chỗ 2 viên"
                            : s.ExtraTurn ? $"Thêm lượt{ExtraCount(s.ExtraTurnsInRow)}: đổi chỗ 2 viên" : "Lượt của bạn: đổi chỗ 2 viên")
                        : (m.LastSide == Side.Foe ? "Lượt đối thủ" : "Bạn ra đòn") + combo;
                    break;
            }
            _banner.text = banner;
            _banner.color = m.Phase == Phase.Ended ? SlotFiveColors.Spin : SlotFiveColors.Text;

            FirePops(now);
            RenderSwords(now);
            RenderBoard(now);
            RenderCasts();
            RenderHud();
            RenderFx(now);

            bool canSpin = m.Phase == Phase.Idle && s.Turn == Side.Player && s.Status == BattleStatus.Playing;
            if (spinBtnSprite != null) _spinImg.color = canSpin ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.6f);
            else _spinImg.color = canSpin ? SlotFiveColors.Spin : new Color(SlotFiveColors.Spin.r, SlotFiveColors.Spin.g, SlotFiveColors.Spin.b, 0.35f);
            if (!buttonArtHasCaption) _spinLabel.color = canSpin ? SpinCaption : new Color(SpinCaption.r, SpinCaption.g, SpinCaption.b, 0.55f);
            if (newBtnSprite != null) _newImg.color = m.Phase == Phase.Ended ? new Color(1f, 0.85f, 0.35f) : Color.white;
            else _newImg.color = m.Phase == Phase.Ended ? SlotFiveColors.Spin : SlotFiveColors.Button;
            _newLabel.color = m.Phase == Phase.Ended ? SlotFiveColors.SpinText : SlotFiveColors.Text;
            if (fastBtnSprite != null) _fastImg.color = m.FastMode ? new Color(0.45f, 1f, 0.85f) : Color.white;
            else _fastImg.color = m.FastMode ? SlotFiveColors.FastOn : SlotFiveColors.Button;
            _fastLabel.color = m.FastMode ? SlotFiveColors.SpinText : SlotFiveColors.Text;
            if (!buttonArtHasCaption)
            {
                // Text sits on dark stone in every state, so it stays light; Trận mới turns gold when the match ends.
                _fastLabel.color = ButtonCaption;
                _newLabel.color = m.Phase == Phase.Ended ? SlotFiveColors.Spin : ButtonCaption;
            }
        }

        private void RenderCasts()
        {
            var m = Match;
            int n = 0;
            if (m.Phase == Phase.Resolving || (m.CastsPerWave && m.Phase == Phase.Spinning))
            {
                foreach (var c in m.LastCasts)
                {
                    if (!c.Launched || c.Impacted || IsStrike(c) || IsSwordRain(c)) continue;
                    float p = Mathf.Clamp01((float)((m.CastElapsed - c.LaunchMs) / Mathf.Max(1, c.ImpactMs - c.LaunchMs)));
                    var at = Vector2.Lerp(CastFrom(c), CastTo(c), p);
                    if (_liveProjectiles.TryGetValue(c, out var vfx) && vfx != null)
                    {
                        vfx.transform.localPosition = ToVfx(at);
                        continue;
                    }
                    var img = Projectile(n++);
                    img.color = CastColors(c.Icon, c.Tier)?.Glow ?? SlotFiveColors.Icon[c.Icon];
                    SlotFiveUi.Center(img.rectTransform, at, Vector2.one * (40f * HitTier(c.Tier).trailScale));
                    img.gameObject.SetActive(true);
                }
            }
            for (int i = n; i < _projectiles.Count; i++) _projectiles[i].gameObject.SetActive(false);
        }

        private Image Projectile(int i)
        {
            while (_projectiles.Count <= i)
            {
                var img = SlotFiveUi.Node("Projectile", _fxLayer).gameObject.AddComponent<Image>();
                img.sprite = SlotFiveUi.Circle;
                img.raycastTarget = false;
                var glow = SlotFiveUi.Node("Core", img.transform).gameObject.AddComponent<Image>();
                glow.sprite = SlotFiveUi.Circle;
                glow.color = new Color(1, 1, 1, 0.85f);
                glow.raycastTarget = false;
                SlotFiveUi.Fill(glow.rectTransform);
                glow.rectTransform.offsetMin = new Vector2(11, 11);
                glow.rectTransform.offsetMax = new Vector2(-11, -11);
                _projectiles.Add(img);
            }
            return _projectiles[i];
        }

        private void RenderHud()
        {
            RenderStatusHud();
            var s = Match.State;
            foreach (var side in new[] { Side.Player, Side.Foe })
            {
                int i = (int)side;
                int max = side == Side.Player ? s.Player.MaxHp : s.Foe.MaxHp;
                int hp = Match.DisplayHp(side), sh = Match.DisplayShield(side);
                float w = _hud[i].rect.width, hh = _hud[i].rect.height;
                float hpRatio = Mathf.Clamp01((float)hp / Mathf.Max(1, max));
                float shRatio = Mathf.Clamp01((float)sh / Mathf.Max(1, max));
                bool low = hp * 4 <= max;
                if (hpBarSprite != null)
                {
                    // Art bars: full inner rect of the track, cut by fillAmount (player drains to the left, foe to the right).
                    var inner = new Rect(4, 4, w - 8, hh - 8);
                    SetBar(_hpFill[i], low && hpBarLowSprite != null ? hpBarLowSprite : hpBarSprite, inner, hpRatio, side);
                    SetBar(_shieldFill[i], shieldBarSprite != null ? shieldBarSprite : hpBarSprite,
                        new Rect(inner.x, inner.yMax - 6, inner.width, 6), shRatio, side);
                }
                else
                {
                    var hpRt = _hpFill[i].rectTransform;
                    SlotFiveUi.Place(hpRt, new Rect(0, 0, w * hpRatio, hh));
                    _hpFill[i].color = low ? SlotFiveColors.HpLow : SlotFiveColors.Hp;
                    SlotFiveUi.Place(_shieldFill[i].rectTransform, new Rect(0, hh - 8, w * shRatio, 8));
                }
                _hpFill[i].gameObject.SetActive(hp > 0);
                _shieldFill[i].gameObject.SetActive(sh > 0);
                _hpText[i].text = sh > 0 ? $"{hp}/{max} <size=17>khiên {sh}</size>" : $"{hp}/{max}";

                // hit shake on the fighter
                _shake[i] = Mathf.Max(0, _shake[i] - _dtMs / Mathf.Max(1, 220 * TimeScale));
                float dx = _shake[i] > 0 ? Mathf.Sin(_shake[i] * 40) * 6 * _shake[i] * _shakeAmpHit[i] : 0;
                float hitFlash = Mathf.Clamp01(_shake[i] * _flashHit[i]);
                _fighters[i].rectTransform.anchoredPosition = _fighterBase[i] + new Vector2(dx, 0f) + DodgeOffset(side);   // authored spot + shake + dodge step
                RenderMp(side);
                if (side == Side.Foe) ApplyFoeArt(_fighters[i]);
                if (FighterSprite(side) != null)
                {
                    // Hero art: red flash on hit, greyed out when defeated.
                    _fighters[i].color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.45f), hitFlash);
                    if (Match.Phase == Phase.Ended && hp == 0) _fighters[i].color = new Color(0.35f, 0.35f, 0.4f, 0.85f);
                }
                else
                {
                    var baseColor = side == Side.Player ? SlotFiveColors.Player : SlotFiveColors.Foe;
                    _fighters[i].color = Color.Lerp(baseColor, Color.white, hitFlash * 0.6f);
                    if (Match.Phase == Phase.Ended && hp == 0) _fighters[i].color = Color.Lerp(baseColor, Color.black, 0.6f);
                }
                if (side == Side.Foe) MirrorFoeArtTint(_fighters[i]);
            }
        }

        private static void SetBar(Image img, Sprite art, Rect r, float ratio, Side side)
        {
            if (img.sprite != art) img.sprite = art;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = side == Side.Player ? (int)Image.OriginHorizontal.Left : (int)Image.OriginHorizontal.Right;
            img.fillAmount = ratio;
            img.color = Color.white;
            SlotFiveUi.Place(img.rectTransform, r);
        }

        private void RenderFx(double now)
        {
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                var f = _fx[i];
                float p = (float)((now - f.Start) / f.Duration);
                if (p >= 1) { Destroy(f.Img.gameObject); _fx.RemoveAt(i); continue; }
                bool waiting = p < 0f;                                  // delayed fx: hidden until its start
                p = Mathf.Max(0f, p);
                float size = Mathf.Lerp(f.From, f.To, Mathf.Sqrt(p));
                f.Img.rectTransform.sizeDelta = f.Length > 0f ? new Vector2(f.Length, size) : new Vector2(size, size);
                var c = f.Img.color;
                c.a = waiting ? 0f : (1 - p) * f.Alpha;
                f.Img.color = c;
            }
            // Newest first: each float rises from the bottom to the top of its *Float box; an older float of the
            // same side is pushed up to stay one line above the newer one, clamped inside the box.
            float[] ceiling = { float.MaxValue, float.MaxValue };
            float[] below = { 24f, 24f };                       // font size of the float under the ceiling
            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var f = _floats[i];
                float p = (float)((now - f.Start) / Mathf.Max(1, (float)f.Duration));
                if (p >= 1) { Destroy(f.Text.gameObject); _floats.RemoveAt(i); continue; }
                if (f.At.HasValue)
                {
                    f.Text.rectTransform.anchoredPosition = new Vector2(f.At.Value.x, -(f.At.Value.y - 40f * Mathf.Sqrt(p)));
                    f.Text.rectTransform.localScale = Vector3.one * (p < 0.15f ? Mathf.Lerp(0.6f, 1.1f, p / 0.15f) : Mathf.Lerp(1.1f, 1f, Mathf.Min(1f, (p - 0.15f) / 0.2f)));
                    var bc = f.Text.color;
                    bc.a = p < 0.7f ? 1 : 1 - (p - 0.7f) / 0.3f;
                    f.Text.color = bc;
                    continue;
                }
                var box = FloatBox(f.Side);
                float y = Mathf.Lerp(box.yMax - 15, box.y + 15, p);
                // One line above the newer float: about half of each one's height (crit numbers are taller).
                float h = f.Text.fontSize * (f.Punch ? 1.2f : 1f);
                float gap = Mathf.Max(26f, (below[(int)f.Side] + h) * 0.5f + 4f);
                y = Mathf.Max(box.y + 15, Mathf.Min(y, ceiling[(int)f.Side] - gap));
                ceiling[(int)f.Side] = y;
                below[(int)f.Side] = h;
                f.Text.rectTransform.anchoredPosition = new Vector2(f.X, -y);
                if (f.Punch) f.Text.rectTransform.localScale = Vector3.one * FloatPunch(p);
                var c = f.Text.color;
                c.a = p < 0.7f ? 1 : 1 - (p - 0.7f) / 0.3f;
                f.Text.color = c;
            }
        }

        // ------------------------------------------------------------ match-3 board (brief_match3)

        private const int Size = Match3Const.Size;

        // Board geometry read from the scene (Bind): the art lead may move / resize Board and the gems in the Hierarchy.
        private Vector2 _cell0 = new Vector2(SlotFiveLayout.BoardPad + SlotFiveLayout.BoardPitch * 0.5f, SlotFiveLayout.BoardPad + SlotFiveLayout.BoardPitch * 0.5f);
        private Vector2 _pitch = Vector2.one * SlotFiveLayout.BoardPitch;

        /// <summary>Board px (top-left of the board, y down) of the centre of cell (x, y); y may be above the board.</summary>
        private Vector2 BoardPx(float x, float y) => _cell0 + new Vector2(_pitch.x * x, _pitch.y * y);

        /// <summary>The board panel in stage px (top-left origin, y down), as placed in the scene.</summary>
        private Rect BoardRect => _boardRoot != null ? StageRect(_boardRoot) : SlotFiveLayout.Board;

        private RectTransform _gemLayer;

        /// <summary>The gem layer in stage px: BoardPx is measured from its top-left corner.</summary>
        private Rect GemLayerRect => _gemLayer != null ? StageRect(_gemLayer) : SlotFiveLayout.Board;

        /// <summary>Stage px per board px (1 unless the board is scaled in the scene).</summary>
        private float BoardScale => _gemLayer != null ? GemLayerRect.width / Mathf.Max(1f, _gemLayer.rect.width) : 1f;

        public const string BoardName = "Board", GemLayerName = "Gems";
        public static string GemName(int x, int y) => $"Gem_{x}_{y}";

        /// <summary>
        /// Match-3 board UI under the stage (brief_match3; art lead 2026-11-30: "đưa ui mới ra hiarachy luôn"): panel
        /// "Board" (T_SF_Board7), layer "Gems" (RectMask2D) and 49 gems "Gem_x_y", each with Glow, Aura (special gem
        /// placeholder), Icon (+ Glyph, Flash). Creates only what is missing, so objects edited in the Hierarchy are kept.
        /// Called by Slot Five → Build Scene (saved in the scene) and by Bind at runtime. Returns the objects created.
        /// </summary>
        public int EnsureBoard()
        {
            int made = 0;
            if (Stage == null) Stage = transform.Find(CanvasName + "/Stage") as RectTransform;
            var panelT = Stage.Find(BoardName);
            Image panel;
            if (panelT == null)
            {
                panel = boardSprite != null
                    ? SlotFiveUi.Box(BoardName, Stage, SlotFiveLayout.Board, Color.white, boardSprite)
                    : SlotFiveUi.Box(BoardName, Stage, SlotFiveLayout.Board, new Color(0.08f, 0.04f, 0.16f, 0.9f), SlotFiveUi.Rounded);
                if (boardSprite != null) { panel.type = Image.Type.Simple; panel.preserveAspect = false; }
                // Behind the fighters' floats and the fx layers: right after the (hidden) reel frame.
                var frame = Stage.Find("ReelFrame");
                if (frame != null) panel.transform.SetSiblingIndex(frame.GetSiblingIndex() + 1);
                made++;
                // The board art has the 49 slots drawn in; plain slots only without it.
                float slot = SlotFiveLayout.BoardPitch - 2f;
                for (int y = 0; y < Size && boardSprite == null; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        var c = BoardPx(x, y);
                        var img = SlotFiveUi.Box($"Slot_{x}_{y}", panel.transform, new Rect(c.x - slot / 2f, c.y - slot / 2f, slot, slot),
                            cellSprite != null ? Color.white : new Color(1f, 1f, 1f, (x + y) % 2 == 0 ? 0.07f : 0.04f),
                            cellSprite != null ? cellSprite : SlotFiveUi.Rounded);
                        if (cellSprite != null) img.type = Image.Type.Simple;
                    }
            }
            else panel = panelT.GetComponent<Image>();

            // Gems live in a clipped layer so new ones fall in from above the board.
            var layer = panel.transform.Find(GemLayerName) as RectTransform;
            if (layer == null)
            {
                layer = SlotFiveUi.Node(GemLayerName, panel.transform);
                SlotFiveUi.Fill(layer);
                made++;
            }
            if (layer.GetComponent<RectMask2D>() == null) layer.gameObject.AddComponent<RectMask2D>();

            var preview = new[] { 5, 6, 1, 4, 7 };   // editor look only: the match lays out its own board on Play
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var root = layer.Find(GemName(x, y)) as RectTransform;
                    if (root == null)
                    {
                        root = SlotFiveUi.Node(GemName(x, y), layer);
                        SlotFiveUi.Center(root, BoardPx(x, y), Vector2.one * SlotFiveLayout.GemSize);
                        made++;
                    }
                    root.sizeDelta = Vector2.one * SlotFiveLayout.GemSize;   // gems saved in the scene follow a GemSize change
                    if (root.Find("Glow") == null)
                    {
                        var glow = Part("Glow", root, SlotFiveUi.Rounded, new Color(1, 1, 1, 0), 5f);
                        glow.transform.SetSiblingIndex(0);
                        made++;
                    }
                    if (root.Find("Aura") == null)
                    {
                        var aura = Part("Aura", root, SlotFiveUi.Rounded, new Color(1, 1, 1, 0), 6f);
                        aura.transform.SetSiblingIndex(root.Find("Glow").GetSiblingIndex() + 1);
                        made++;
                    }
                    var iconT = root.Find("Icon");
                    if (iconT == null)
                    {
                        int icon = preview[(x + 2 * y) % preview.Length];
                        var art = IconSprite(icon);
                        var tile = Part("Icon", root, art != null ? art : SlotFiveUi.Rounded, CellColor(icon), 0f);
                        tile.preserveAspect = art != null;
                        iconT = tile.transform;
                        made++;
                    }
                    if (iconT.Find("Glyph") == null)
                    {
                        var glyph = SlotFiveUi.Label("Glyph", iconT, "", 14, Color.black);
                        SlotFiveUi.Fill(glyph.rectTransform);
                        made++;
                    }
                    if (iconT.Find("Flash") == null)
                    {
                        Part("Flash", iconT, SlotFiveUi.Rounded, new Color(1, 1, 1, 0), 0f);
                        made++;
                    }
                }
            return made;

            Image Part(string name, Transform parent, Sprite sprite, Color color, float outset)
            {
                var img = SlotFiveUi.Box(name, parent, new Rect(0, 0, 0, 0), color, sprite);
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);   // scales / spins in place
                SlotFiveUi.Fill(img.rectTransform);
                img.rectTransform.offsetMin = Vector2.one * -outset;
                img.rectTransform.offsetMax = Vector2.one * outset;
                return img;
            }
        }

        /// <summary>Finds the scene board (making whatever is missing) and reads its geometry; nothing is rebuilt.</summary>
        private void BuildBoard()
        {
            EnsureBoard();
            _boardRoot = (RectTransform)Stage.Find(BoardName);
            var layer = _gemLayer = (RectTransform)_boardRoot.Find(GemLayerName);
            // Cell grid from the authored gems: centre of Gem_0_0 and the step to Gem_6_6 (layer px, top-left, y down).
            Vector2 Px(Transform t)
            {
                var rt = (RectTransform)t;
                var local = (Vector2)layer.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
                return new Vector2(local.x - layer.rect.xMin, layer.rect.yMax - local.y);
            }
            var a = Px(layer.Find(GemName(0, 0)));
            var b = Px(layer.Find(GemName(Size - 1, Size - 1)));
            _cell0 = a;
            _pitch = (b - a) / (Size - 1);
            if (Mathf.Abs(_pitch.x) < 1f || Mathf.Abs(_pitch.y) < 1f) _pitch = Vector2.one * SlotFiveLayout.BoardPitch;   // gems stacked by hand
            _gems.Clear();
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var root = (RectTransform)layer.Find(GemName(x, y));
                    // Gems move by their centre in board px (top-left anchor); size, parts and colours stay as authored.
                    var size = root.rect.size;
                    root.anchorMin = root.anchorMax = new Vector2(0, 1);
                    root.pivot = new Vector2(0.5f, 0.5f);
                    root.sizeDelta = size;
                    var icon = root.Find("Icon");
                    var g = new Gem
                    {
                        Root = root,
                        Glow = root.Find("Glow").GetComponent<Image>(),
                        Aura = root.Find("Aura").GetComponent<Image>(),
                        Bg = icon.GetComponent<Image>(),
                        Glyph = icon.Find("Glyph").GetComponent<Text>(),
                        Flash = icon.Find("Flash").GetComponent<Image>(),
                    };
                    g.Aura.raycastTarget = false;
                    _gems.Add(g);
                }
        }

        private void SetGem(Gem g, int icon, int tier)
        {
            if (g.Icon == icon && g.Tier == tier) return;
            g.Icon = icon;
            g.Tier = tier;
            g.PendingTier = 0;
            var art = GemSprite(icon, tier);
            // Placeholder look of a special (brief_match3 8): Power = rounded frame, Nova = rainbow ring (spun in RenderBoard).
            bool nova = tier == Match3Const.TierNova;
            g.Aura.sprite = nova ? RainbowRing : SlotFiveUi.Rounded;
            g.Aura.type = nova ? Image.Type.Simple : Image.Type.Sliced;
            // Nova: hollow ring over the icon's rim (the icon art is opaque, a ring behind it barely shows).
            if (nova) g.Aura.transform.SetAsLastSibling();                   // Root children: Glow, Icon, Aura
            else g.Aura.transform.SetSiblingIndex(g.Glow.transform.GetSiblingIndex() + 1);   // Glow, Aura, Icon
            g.Bg.sprite = art != null ? art : SlotFiveUi.Rounded;
            g.Bg.type = art != null ? Image.Type.Simple : Image.Type.Sliced;
            g.Bg.preserveAspect = art != null;
            g.Bg.color = CellColor(icon);
            g.Flash.sprite = g.Bg.sprite;
            g.Flash.type = g.Bg.type;
            g.Flash.preserveAspect = g.Bg.preserveAspect;
            g.Glyph.text = art != null ? "" : SlotFiveColors.Glyph[icon];
            g.Glyph.color = SlotFiveColors.GlyphColor(icon);
        }

        private void Place(Gem g, Vector2 boardPx)
        {
            g.From = g.To = boardPx;
            g.MoveStart = g.MoveEnd = double.NegativeInfinity;
        }

        private void MoveGem(Gem g, Vector2 to, double ms, int ease)
        {
            g.From = CurrentPos(g, Match.Clock);
            g.To = to;
            g.MoveStart = Match.Clock;
            g.MoveEnd = Match.Clock + System.Math.Max(1.0, ms);
            g.Ease = ease;
        }

        private static Vector2 CurrentPos(Gem g, double now)
        {
            if (now >= g.MoveEnd || g.MoveEnd <= g.MoveStart) return g.Ease == 2 ? g.From : g.To;
            float p = Mathf.Clamp01((float)((now - g.MoveStart) / (g.MoveEnd - g.MoveStart)));
            switch (g.Ease)
            {
                case 1: return Vector2.LerpUnclamped(g.From, g.To, p * p);                         // falls faster and faster
                case 2: return Vector2.Lerp(g.From, g.To, Mathf.Sin(p * Mathf.PI) * 0.35f);        // nudges a third of the way and back (both stay visible)
                default: return Vector2.Lerp(g.From, g.To, Mathf.SmoothStep(0f, 1f, p));
            }
        }

        /// <summary>Puts every gem on its cell for a board (match start, reshuffle, resync).</summary>
        private void LayoutBoard(int[][] grid, int[][] tiers)
        {
            _freeGems.Clear();
            int i = 0;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var g = _gems[i++];
                    g.Clearing = false;
                    g.ClearStart = g.ClearEnd = double.NegativeInfinity;
                    g.Root.gameObject.SetActive(true);
                    g.AppearStart = double.NegativeInfinity;
                    g.PendingTier = 0;
                    g.LightPop = false;
                    SetGem(g, grid[y][x], tiers[y][x]);
                    Place(g, BoardPx(x, y));
                    _gemAt[x, y] = g;
                }
        }

        private void OnSwapStarted(Side side, Cell a, Cell b)
        {
            _selected = null;
            _hint = null;
            _highlight.Clear();
            _pendingPops.Clear();
            var ga = _gemAt[a.X, a.Y];
            var gb = _gemAt[b.X, b.Y];
            MoveGem(ga, BoardPx(b.X, b.Y), Match.Timing.SwapMs, 0);
            MoveGem(gb, BoardPx(a.X, a.Y), Match.Timing.SwapMs, 0);
            _gemAt[a.X, a.Y] = gb;
            _gemAt[b.X, b.Y] = ga;
            // Casts per wave: the swords are scheduled now (they appear in their cells when their wave pops).
            if (Match.CastsPerWave) foreach (var cast in Match.LastCasts) if (IsSwordRain(cast)) SpawnSwords(cast);
        }

        /// <summary>A swap without a run: both gems nudge toward each other and come back; input waits for it.</summary>
        private void OnSwapRejected(Cell a, Cell b)
        {
            var ga = _gemAt[a.X, a.Y];
            var gb = _gemAt[b.X, b.Y];
            double ms = Match.Timing.InvalidSwapMs;
            Place(ga, BoardPx(a.X, a.Y));
            Place(gb, BoardPx(b.X, b.Y));
            MoveGem(ga, BoardPx(b.X, b.Y), ms, 2);
            ga.From = BoardPx(a.X, a.Y);
            MoveGem(gb, BoardPx(a.X, a.Y), ms, 2);
            gb.From = BoardPx(b.X, b.Y);
            _inputLockUntil = Match.Clock + ms;
            _selected = null;
        }

        /// <summary>Wave k: every cleared gem pops (bottom row first, left to right), volt runs link their cells.</summary>
        private void OnWaveCleared(int k)
        {
            var step = Match.LastMove.Steps[k];
            var special = SpecialCleared(step);
            var order = step.Cleared.FindAll(c => !special.Contains(c));
            order.Sort(PopOrder);
            double clear = Match.ClearMsOf(k);
            // Unscaled pop gap, squeezed so the wave's pops start in the first 40 % of the clear time.
            float gap = order.Count > 1 ? Mathf.Min(matchPopStaggerMs * TimeScale, (float)clear * 0.4f / (order.Count - 1)) : 0f;
            var rank = new Dictionary<Cell, int>();
            for (int i = 0; i < order.Count; i++)
            {
                var cell = order[i];
                rank[cell] = i;
                var g = _gemAt[cell.X, cell.Y];
                _gemAt[cell.X, cell.Y] = null;
                if (g == null) continue;
                double at = Match.Clock + i * gap;
                g.Clearing = true;
                g.PopStart = at;
                g.ClearStart = at;
                g.ClearEnd = Match.Clock + clear;
                _freeGems.Add(g);
                _pendingPops.Add((at, cell, g.Icon, 0f));
            }
            if (voltLinkPrefab != null)
                foreach (var chain in step.Chains)
                    if (chain.Icon == 1 && !chain.Blast)
                        for (int i = 0; i + 1 < chain.Cells.Length; i++)
                            SpawnVoltLink(chain.Cells[i], chain.Cells[i + 1],
                                Mathf.Max(Rank(chain.Cells[i]), Rank(chain.Cells[i + 1])) * gap / 1000f, chain.FxTier);
            int Rank(Cell c) => rank.TryGetValue(c, out int r) ? r : 0;   // a kept (special) cell has no pop
            OnSpecials(step, order, gap);
            // A combo wave has no run cells: place the float over the combo's target instead.
            var anchor = order.Count > 0 ? order : step.Combo != null ? new List<Cell> { step.Combo.Target } : order;
            if (anchor.Count > 0 && (k > 0 || _specialText != null))
            {
                // Just above the cleared cells (below them near the top edge) so the pops do not wash it out.
                float sumX = 0f, top = float.MaxValue, bottom = float.MinValue;
                foreach (var cell in anchor)
                {
                    var cc = CellCenterPx(cell.X, cell.Y);
                    sumX += cc.x; top = Mathf.Min(top, cc.y); bottom = Mathf.Max(bottom, cc.y);
                }
                float pitch = _pitch.y * BoardScale;
                float y = top - pitch * 0.75f >= BoardRect.y + 60f ? top - pitch * 0.75f : bottom + pitch * 0.9f;
                // "Combo +N" = waves so far (the first included), the count the extra-turn rule uses (brief_match3 11).
                string text = k > 0 ? $"Combo +{k + 1}  ·  Dây chuyền x{step.Multiplier:0.##}" : null;
                if (_specialText != null) text = text == null ? _specialText : _specialText + "  ·  " + text;
                SpawnBoardFloat(new Vector2(sumX / anchor.Count, y), text, new Color(1f, 0.85f, 0.3f), 28);
            }
        }

        private string _specialText;

        /// <summary>Cells a Nova, Power blast or combo cleared (they pop in their own sweep, not with the runs).</summary>
        private static HashSet<Cell> SpecialCleared(Match3Step step)
        {
            var set = new HashSet<Cell>(step.NovaBlasted);
            foreach (var b in step.PowerBlasts) foreach (var c in b.Cells) set.Add(c);
            if (step.Combo != null) foreach (var c in step.Cleared) set.Add(c);
            return set;
        }

        /// <summary>
        /// Special gems of wave k (brief_match3 8, 9.4): a combo first (5x5 burst / wipe / Nova turning gems into
        /// specials), then each Nova and Power 3x3 sweeps out from its gem, starting when that gem pops; every cleared gem
        /// gets its MatchPop. Power gems flash gold; new specials pop up in place. Sets the board float text.
        /// </summary>
        private void OnSpecials(Match3Step step, List<Cell> order, float gap)
        {
            double now = Match.Clock, clear = Match.ClearMsOf(step.Index);
            double runsDone = now + System.Math.Max(order.Count - 1, 0) * gap + clear * 0.08;
            double latest = now + clear * 0.8;
            var popAt = new Dictionary<Cell, double>();
            foreach (var c in order) popAt[c] = now;   // run pops: roughly now (they keep their own stagger)
            float pitch = _pitch.x * BoardScale;

            void Sweep(Cell src, IEnumerable<Cell> cells, double start, double span, float popIntensity)
            {
                var list = new List<Cell>(cells);
                if (list.Count == 0) return;
                float far = 0.01f;
                foreach (var c in list) far = Mathf.Max(far, Vector2.Distance(new Vector2(src.X, src.Y), new Vector2(c.X, c.Y)));
                foreach (var c in list)
                {
                    if (popAt.ContainsKey(c)) continue;
                    double at = System.Math.Min(latest, start + span * Vector2.Distance(new Vector2(src.X, src.Y), new Vector2(c.X, c.Y)) / far);
                    popAt[c] = at;
                    var g = _gemAt[c.X, c.Y];
                    _gemAt[c.X, c.Y] = null;
                    if (g == null) continue;
                    g.Clearing = true;
                    g.LightPop = true;
                    g.PopStart = at;
                    g.ClearStart = at;
                    g.ClearEnd = now + clear;
                    _freeGems.Add(g);
                    _pendingPops.Add((at, c, g.Icon, popIntensity));   // per FX tier (specialFx)
                }
            }

            string comboText = null;
            var combo = step.Combo;
            if (combo != null)
            {
                var target = CellCenterPx(combo.Target.X, combo.Target.Y);
                double start = now + clear * 0.05, span = clear * 0.3;
                int tierIndex = SpecialFxTier.NovaCombo;
                switch (combo.Kind)
                {
                    case ComboKind.Power5:
                        // Colour of the gem that landed on the target (it came from the other swapped cell).
                        tierIndex = SpecialFxTier.Power5;
                        SpecialBlastFx(target, Match.LastMove.BoardBefore[combo.Other.Y][combo.Other.X], tierIndex, now, null);
                        comboText = "Bom 5x5";
                        break;
                    case ComboKind.NovaNova:
                        tierIndex = SpecialFxTier.NovaNova;
                        SpecialBlastFx(target, -1, tierIndex, now, null, rainbow: true);
                        span = clear * 0.55;
                        comboText = "Xoá toàn bàn";
                        break;
                    case ComboKind.NovaColor:
                        tierIndex = SpecialFxTier.NovaCombo;
                        SpecialBlastFx(target, combo.Icon, tierIndex, now, combo.Cells.FindAll(c => !c.Equals(combo.Target)).ConvertAll(c => CellCenterPx(c.X, c.Y)));
                        comboText = "Nổ toàn bàn";
                        break;
                    case ComboKind.NovaPower:
                    {
                        // The icon's gems turn into Power first (staggered from the target), then each blasts 3 x 3.
                        double turn = now + clear * 0.05, turnSpan = clear * 0.2;
                        float far = 0.01f;
                        foreach (var c in combo.Converted) far = Mathf.Max(far, Vector2.Distance(new Vector2(combo.Target.X, combo.Target.Y), new Vector2(c.X, c.Y)));
                        foreach (var c in combo.Converted)
                        {
                            var g = _gemAt[c.X, c.Y];
                            if (g == null) continue;
                            g.PendingTier = combo.ConvertTier;
                            g.AppearStart = turn + turnSpan * Vector2.Distance(new Vector2(combo.Target.X, combo.Target.Y), new Vector2(c.X, c.Y)) / far;
                        }
                        tierIndex = SpecialFxTier.NovaCombo;
                        SpecialBlastFx(target, combo.Icon, tierIndex, now, combo.Converted.ConvertAll(c => CellCenterPx(c.X, c.Y)));
                        start = now + clear * 0.45;
                        span = clear * 0.15;
                        comboText = "Nova + Sức mạnh!";
                        break;
                    }
                }
                Sweep(combo.Target, combo.Cells, start, span, FxTier(tierIndex).popIntensity);
            }

            // Novas and Power blasts (trigger order): each starts when its own gem pops.
            var blasts = step.PowerBlasts;
            int ni = 0, bi = 0;
            while (ni < step.Novas.Count || bi < blasts.Count)
            {
                bool nova = bi >= blasts.Count || (ni < step.Novas.Count && FirstPop(step.Novas[ni].Source) <= FirstPop(blasts[bi].Source));
                var src = nova ? step.Novas[ni].Source : blasts[bi].Source;
                int icon = nova ? step.Novas[ni].Icon : blasts[bi].Icon;
                var cells = nova ? step.Novas[ni++].Cells : blasts[bi++].Cells;
                double start = popAt.TryGetValue(src, out double t0) ? System.Math.Max(t0 + clear * 0.06, runsDone) : runsDone;
                start = System.Math.Min(start, latest - clear * 0.1);
                var at = CellCenterPx(src.X, src.Y);
                if (nova)
                {
                    // Beams to every gem of its icon, in that icon's colour (brief_match3 9.4).
                    SpecialBlastFx(at, icon, SpecialFxTier.Nova, start, cells.ConvertAll(c => CellCenterPx(c.X, c.Y)));
                    Sweep(src, cells, start, clear * 0.3, FxTier(SpecialFxTier.Nova).popIntensity);
                }
                else
                {
                    SpecialBlastFx(at, icon, SpecialFxTier.Power, start, null);   // 3x3 shockwave in the icon's colour
                    Sweep(src, cells, start, clear * 0.12, FxTier(SpecialFxTier.Power).popIntensity);
                }
            }

            foreach (var c in step.PowersUsed)
                SpawnFx(SlotFiveUi.Rounded, CellCenterPx(c.X, c.Y), SlotFiveLayout.GemSize, SlotFiveLayout.GemSize * 1.9f,
                    new Color(1f, 0.85f, 0.3f, 0.8f), clear * 0.5, popAt.TryGetValue(c, out double pt) ? pt : now);
            foreach (var cr in step.Created)
            {
                var g = _gemAt[cr.Cell.X, cr.Cell.Y];
                if (g == null) continue;
                double at = now + System.Math.Max(order.Count - 1, 0) * gap * 0.5 + clear * 0.15;
                g.PendingTier = cr.Tier;
                g.AppearStart = at;
                _pendingPops.Add((at, cr.Cell, cr.Icon, 0f));
            }

            double FirstPop(Cell c) => popAt.TryGetValue(c, out double v) ? v : double.MaxValue;

            var parts = new List<string>();
            if (comboText != null) parts.Add(comboText);
            else if (step.Novas.Exists(n => n.Cells.Count > 0)) parts.Add("Nổ toàn bàn");
            if (combo == null && step.PowerBlasts.Exists(b => b.Cells.Count > 0)) parts.Add("Nổ 3x3");
            if (combo == null && step.Chains.Exists(c => c.Power)) parts.Add($"Sức mạnh x{Match.MatchTuning.sfPowerMult}");
            if (step.Created.Exists(c => c.Tier == Match3Const.TierNova)) parts.Add("Viên Nova!");
            else if (step.Created.Count > 0) parts.Add("Viên Sức mạnh!");
            _specialText = parts.Count > 0 ? string.Join("  ·  ", parts) : null;
        }

        /// <summary>Wave k: gems above fall into the holes, new gems drop in from above the board.</summary>
        private void OnWaveFalling(int k)
        {
            var step = Match.LastMove.Steps[k];
            double ms = Match.Timing.FallMs;
            foreach (var f in step.Falls)
            {
                var g = _gemAt[f.From.X, f.From.Y];
                _gemAt[f.From.X, f.From.Y] = null;
                if (g == null) continue;
                MoveGem(g, BoardPx(f.To.X, f.To.Y), ms, 1);
                _gemAt[f.To.X, f.To.Y] = g;
            }
            foreach (var sp in step.Spawns)
            {
                Gem g;
                if (_freeGems.Count > 0) { g = _freeGems[_freeGems.Count - 1]; _freeGems.RemoveAt(_freeGems.Count - 1); }
                else g = _gems[0];
                g.Clearing = false;
                g.ClearStart = g.ClearEnd = double.NegativeInfinity;
                g.PopStart = double.NegativeInfinity;
                g.PendingTier = 0;
                g.LightPop = false;
                g.AppearStart = double.NegativeInfinity;
                SetGem(g, sp.Icon, Match3Const.TierNormal);
                Place(g, BoardPx(sp.To.X, sp.To.Y - sp.Drop));
                MoveGem(g, BoardPx(sp.To.X, sp.To.Y), ms, 1);
                _gemAt[sp.To.X, sp.To.Y] = g;
            }
        }

        /// <summary>The board is still: resync with the logic (and show a reshuffle).</summary>
        private void OnBoardSettled(bool shuffled)
        {
            var grid = Match.Grid;
            var tiers = Match.Tiers;
            bool off = false;
            for (int y = 0; y < Size && !off; y++)
                for (int x = 0; x < Size; x++)
                {
                    var g = _gemAt[x, y];
                    if (g == null || g.Icon != grid[y][x] || (g.PendingTier > 0 ? g.PendingTier : g.Tier) != tiers[y][x]) { off = true; break; }
                }
            if (!off && !shuffled) return;
            LayoutBoard(grid, tiers);
            if (shuffled)
            {
                foreach (var g in _gems) g.PopStart = Match.Clock;
                SpawnBoardFloat(BoardRect.center, "Hết nước đi: xáo bàn", Color.white, 28);
            }
        }

        // ------------------------------------------------------------ board input

        /// <summary>Stage px (top-left origin, y down) of a screen point.</summary>
        private Vector2 StagePx(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Stage, screen, _camera != null ? _camera : Camera.main, out var local);
            return new Vector2(local.x - Stage.rect.xMin, Stage.rect.yMax - local.y);
        }

        private Cell? CellAt(Vector2 stagePx)
        {
            var local = (stagePx - GemLayerRect.position) / BoardScale - _cell0;
            int x = Mathf.RoundToInt(local.x / _pitch.x), y = Mathf.RoundToInt(local.y / _pitch.y);
            return x >= 0 && x < Size && y >= 0 && y < Size ? new Cell(x, y) : (Cell?)null;
        }

        private bool CanInput =>
            Match.Phase == Phase.Idle && Match.State.Turn == Side.Player && Match.State.Status == BattleStatus.Playing
            && Match.Clock >= _inputLockUntil && !Match.LegendOpen;

        /// <summary>Drag a gem toward a neighbour (22 px is enough), or tap one gem then a neighbour.</summary>
        private void HandlePointer()
        {
            if (_boardRoot == null) return;
            if (Input.GetMouseButtonDown(0))
            {
                _pressPx = StagePx(Input.mousePosition);
                _pressCell = CellAt(_pressPx);
                _pressUsed = false;
            }
            if (Input.GetMouseButton(0) && _pressCell.HasValue && !_pressUsed)
            {
                var d = StagePx(Input.mousePosition) - _pressPx;
                if (d.magnitude >= 22f)
                {
                    _pressUsed = true;
                    var c = _pressCell.Value;
                    var to = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Cell(c.X + (d.x > 0 ? 1 : -1), c.Y) : new Cell(c.X, c.Y + (d.y > 0 ? 1 : -1));
                    TrySwap(c, to);
                }
            }
            if (Input.GetMouseButtonUp(0) && _pressCell.HasValue)
            {
                if (!_pressUsed) Tap(_pressCell.Value);
                _pressCell = null;
            }
        }

        private void Tap(Cell c)
        {
            if (!CanInput) return;
            if (!_selected.HasValue) { _selected = c; return; }
            var s = _selected.Value;
            if (s.Equals(c)) { _selected = null; return; }
            if (Match3Rules.Adjacent(s, c)) TrySwap(s, c);
            else _selected = c;
        }

        private void TrySwap(Cell a, Cell b)
        {
            if (!CanInput || !Match3Rules.Inside(b)) return;
            _selected = null;
            Match.RequestSwap(a, b);
        }

        /// <summary>Space / the spin button: highlight one valid move for a moment.</summary>
        private void ShowHint()
        {
            if (!CanInput) return;
            _hint = Match.Hint();
            _hintUntil = Match.Clock + 1500;
        }

        /// <summary>Positions, clear animation (punch, flash, shrink), selection and hint glow of every gem.</summary>
        private void RenderBoard(double now)
        {
            ApplyShake(now);
            foreach (var g in _gems)
            {
                var pos = CurrentPos(g, now);
                g.Root.anchoredPosition = new Vector2(pos.x, -pos.y);
                float scale = 1f, flashA = 0f;
                float popMs = (float)((now - g.PopStart) / Mathf.Max(0.01f, TimeScale));
                if (popMs >= 0f && popMs < 220f) scale = PunchScale(popMs);
                if (popMs >= 0f && popMs < 150f) flashA = (g.LightPop ? 0.4f : 0.85f) * (1f - popMs / 150f);
                if (g.Clearing)
                {
                    double span = System.Math.Max(1.0, g.ClearEnd - g.ClearStart);
                    float p = Mathf.Clamp01((float)((now - g.ClearStart) / span));
                    // Punch first, then shrink away in the last 60 % of the clear.
                    scale *= p < 0.4f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (p - 0.4f) / 0.6f);
                    flashA = Mathf.Max(flashA, now >= g.ClearStart ? (g.LightPop ? 0.2f : 0.5f) * (1f - p) : 0f);
                }
                if (g.PendingTier > 0 && now >= g.AppearStart) SetGem(g, g.Icon, g.PendingTier);
                float appearMs = (float)((now - g.AppearStart) / Mathf.Max(0.01f, TimeScale));
                if (appearMs >= 0f && appearMs < 360f) scale *= AppearScale(appearMs);
                if (appearMs >= 0f && appearMs < 200f) flashA = Mathf.Max(flashA, 0.9f * (1f - appearMs / 200f));
                g.Root.gameObject.SetActive(!(g.Clearing && now >= g.ClearEnd));
                g.Bg.rectTransform.localScale = new Vector3(scale, scale, 1f);
                g.Glow.rectTransform.localScale = g.Bg.rectTransform.localScale;
                RenderAura(g, now, scale);
                g.Flash.color = new Color(1f, 1f, 1f, flashA);
                g.Glow.color = new Color(1f, 1f, 1f, 0f);
            }
            if (_selected.HasValue && _gemAt[_selected.Value.X, _selected.Value.Y] != null)
                _gemAt[_selected.Value.X, _selected.Value.Y].Glow.color = Color.white;
            if (_hint.HasValue && now < _hintUntil && Match.Phase == Phase.Idle)
            {
                float pulse = 0.45f + 0.45f * Mathf.Sin((float)now / 120f);
                var gold = new Color(1f, 0.85f, 0.3f, pulse);
                foreach (var c in new[] { _hint.Value.A, _hint.Value.B })
                {
                    var hg = _gemAt[c.X, c.Y];
                    if (hg == null) continue;
                    hg.Glow.color = gold;
                    hg.Bg.rectTransform.localScale = Vector3.one * (1f + 0.08f * pulse);   // the two hinted gems breathe
                }
            }
        }

        /// <summary>A special gem appearing: grows from 60 % past 125 % and settles (360 ms unscaled).</summary>
        private static float AppearScale(float ms)
        {
            if (ms < 140f) return Mathf.Lerp(0.6f, 1.25f, Mathf.SmoothStep(0f, 1f, ms / 140f));
            float u = (ms - 140f) / 220f;
            return 1f + 0.25f * Mathf.Cos(u * Mathf.PI * 0.5f) * (1f - u);
        }

        /// <summary>Placeholder look of specials: Power pulses a bright gold frame, Nova spins a rainbow ring.</summary>
        private void RenderAura(Gem g, double now, float scale)
        {
            bool hasArt = GemSprite(g.Icon, g.Tier) != IconSprite(g.Icon);
            float t = (float)now;
            if (g.Tier <= Match3Const.TierNormal || (hasArt && !specialAuraWithArt))
            {
                g.Aura.color = new Color(1f, 1f, 1f, 0f);
                // Special art drawn: only a subtle breath so it still reads as alive (Power 2.5 %, Nova 4 %, slower).
                if (g.Tier > Match3Const.TierNormal)
                {
                    bool nova = g.Tier == Match3Const.TierNova;
                    float breath = 0.5f + 0.5f * Mathf.Sin(t / (nova ? 260f : 200f));
                    g.Bg.rectTransform.localScale *= 1f + (nova ? 0.04f : 0.025f) * breath;
                }
                return;
            }
            if (g.Tier == Match3Const.TierNova)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t / 160f);
                g.Aura.color = new Color(1f, 1f, 1f, 0.75f + 0.25f * pulse);
                g.Aura.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -t * 0.18f);
                g.Aura.rectTransform.localScale = Vector3.one * scale * (1f + 0.06f * pulse);
            }
            else
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t / 110f);
                g.Aura.color = Color.Lerp(new Color(1f, 0.75f, 0.2f, 0.55f), new Color(1f, 1f, 0.85f, 1f), pulse);
                g.Aura.rectTransform.localRotation = Quaternion.identity;
                g.Aura.rectTransform.localScale = Vector3.one * scale * (1f + 0.05f * pulse);
            }
        }

        private static Sprite _rainbowRing, _rainbowWave;

        /// <summary>Code-drawn hollow ring whose hue goes round once (Nova placeholder over the icon rim; spun, reads as a swirl).</summary>
        private static Sprite RainbowRing => _rainbowRing != null ? _rainbowRing : (_rainbowRing = MakeRing(0f, 0.74f));

        /// <summary>Thin hollow rainbow ring for the Nova shockwave.</summary>
        private static Sprite RainbowWave => _rainbowWave != null ? _rainbowWave : (_rainbowWave = MakeRing(0f, 0.86f));

        private static Sprite MakeRing(float coreAlpha, float inner, float saturation = 0.85f)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SF_RainbowRing" };
            var px = new Color32[size * size];
            float mid = (inner + 1f) / 2f, half = (1f - inner) / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float hue = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 1f) % 1f;
                    float band = Mathf.Clamp01(1f - Mathf.Abs(r - mid) / half);
                    float core = Mathf.Clamp01(1f - r / mid) * coreAlpha;
                    var c = Color.Lerp(Color.white, Color.HSVToRGB(hue, saturation, 1f), band);
                    float a = Mathf.Max(band * band * (3f - 2f * band), core);
                    if (r > 1f) a = 0f;
                    px[y * size + x] = new Color(c.r, c.g, c.b, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Art of a gem: the Power / Nova sprite of its icon when set, else the normal icon art.</summary>
        private Sprite GemSprite(int icon, int tier)
        {
            var set = tier == Match3Const.TierNova ? novaIcons : tier == Match3Const.TierPower ? powerIcons : null;
            var art = set != null && icon >= 0 && icon < set.Length ? set[icon] : null;
            return art != null ? art : IconSprite(icon);
        }

        // ------------------------------------------------------------ helpers

        private int RandomActive()
        {
            var a = Match.ActiveIcons;
            return a[_decor.Next(a.Length)];
        }

        private Sprite IconSprite(int icon) =>
            iconSprites != null && icon >= 0 && icon < iconSprites.Length ? iconSprites[icon] : null;

        /// <summary>Base tint of a cell: white over icon art, the icon colour on a placeholder tile.</summary>
        private Color CellColor(int icon) => IconSprite(icon) != null ? Color.white : SlotFiveColors.Icon[icon];

        private void SetCell(CellView v, int icon)
        {
            if (v.Icon == icon) return;
            v.Icon = icon;
            var art = IconSprite(icon);
            v.Bg.sprite = art != null ? art : SlotFiveUi.Rounded;
            v.Bg.type = art != null ? Image.Type.Simple : Image.Type.Sliced;
            v.Bg.preserveAspect = art != null;
            v.Bg.color = CellColor(icon);
            v.Flash.sprite = v.Bg.sprite;
            v.Flash.type = v.Bg.type;
            v.Flash.preserveAspect = v.Bg.preserveAspect;
            // The highlight frame hugs the card art (portrait) instead of the whole square cell.
            if (art != null)
            {
                // Card drawn inside the cell minus the inset, keeping its aspect; the frame sits 3 px outside it.
                float boxW = SlotFiveLayout.CellWidth - 2f * Inset, boxH = SlotFiveLayout.CellHeight - 2f * Inset;
                float aspect = art.rect.width / Mathf.Max(1f, art.rect.height);
                float w = Mathf.Min(boxW, boxH * aspect), h = w / Mathf.Max(0.01f, aspect);
                float sideX = Mathf.Max(0f, (SlotFiveLayout.CellWidth - w) / 2f - 3f);
                float sideY = Mathf.Max(0f, (SlotFiveLayout.CellHeight - h) / 2f - 3f);
                v.Glow.rectTransform.offsetMin = new Vector2(sideX, sideY);
                v.Glow.rectTransform.offsetMax = new Vector2(-sideX, -sideY);
            }
            else
            {
                v.Glow.rectTransform.offsetMin = Vector2.zero;
                v.Glow.rectTransform.offsetMax = Vector2.zero;
            }
            v.Glyph.text = art != null ? "" : SlotFiveColors.Glyph[icon];
            v.Glyph.color = SlotFiveColors.GlyphColor(icon);
        }

        private void OnDestroy()
        {
            if (Match == null) return;
            Match.MatchStarted -= OnMatchStarted;
            Match.SwapStarted -= OnSwapStarted;
            Match.SwapRejected -= OnSwapRejected;
            Match.WaveCleared -= OnWaveCleared;
            Match.WaveFalling -= OnWaveFalling;
            Match.BoardSettled -= OnBoardSettled;
            Match.ResolveStarted -= OnResolveStarted;
            Match.CastLaunched -= OnCastLaunched;
            Match.CastImpacted -= OnCastImpacted;
        }
    }
}
