using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>
    /// Forest walk Home (2026-12-03, Docs/SlotFive/brief_forest_slot.md 2, layout Docs/UI/forest-slot/mockup/layout_v2.png):
    /// replaces the old "Màn 1-1 / CHƠI" Home when forestWalk is on. A 3-reel slot rolls one ForestWalk step per spin
    /// while the side-view forest scrolls and the hero runs; monsters start a match, EXP / stats / chests go into the
    /// bag, "Về nhà" takes the bag home. Built in code at play time under Stage/"Forest"; art from
    /// Resources/SlotFive/Forest (tools/slotfive_ui/forest_art.py). Progress is kept in PlayerPrefs.
    /// </summary>
    public sealed partial class SlotFiveGame
    {
        public const string ForestName = "Forest";
        /// <summary>Stage/HomeRoot: every Home-only UI (Forest, MetaTabs, MetaEquip / Upgrade / Shop, MetaReward). Saved off in
        /// the scene (art lead 2026-12-03: the gameplay scene shows only gameplay UI); on at play while Home is up, off in a fight.
        /// Full-stage rect with the same top-left origin, so children keep Stage coordinates.</summary>
        public const string HomeRootName = "HomeRoot";
        private RectTransform _homeRoot;

        private RectTransform HomeRootT
        {
            get
            {
                if (_homeRoot != null || Stage == null) return _homeRoot;
                _homeRoot = Stage.Find(HomeRootName) as RectTransform;
                if (_homeRoot == null)
                {
                    _homeRoot = SlotFiveUi.Place(SlotFiveUi.Node(HomeRootName, Stage), new Rect(0, 0, SlotFiveLayout.Width, SlotFiveLayout.Height));
                    _homeRoot.gameObject.SetActive(false);
                }
                return _homeRoot;
            }
        }

        /// <summary>Moves Home UI still lying directly under Stage (older scenes) into HomeRoot. Returns objects moved.</summary>
        private int MoveHomeIntoRoot()
        {
            int n = 0;
            foreach (var name in new[] { ForestName, MetaUiNames.Equip, MetaUiNames.Upgrade, MetaUiNames.Shop, MetaUiNames.Reward, MetaUiNames.Tabs })
            {
                var t = Stage.Find(name);
                if (t == null || t == HomeRootT) continue;
                t.SetParent(HomeRootT, false);
                n++;
            }
            return n;
        }

        public static class ForestText
        {
            public const string Map = "Rừng Sương", Slot = "ĐI DẠO", Spin = "QUAY", Home = "NHẬN TÚI";
            public const string Next = "TIẾP", HeroName = "Kiếm Sĩ";
            public static readonly string[] Tier = { "Thường", "Tinh Anh", "Thủ Lĩnh", "Yêu Vương" };
        }

        [Header("Forest walk Home (2026-12-03, brief_forest_slot.md)")]
        [Tooltip("On: Home is the forest walk slot; off: the old stage card + CHƠI.")]
        public bool forestWalk = true;
        [Tooltip("Monsters by tier; empty = the map's stage monsters (normal / elite) and its boss (chief / king).")]
        public MonsterDef[] forestNormals = new MonsterDef[0], forestElites = new MonsterDef[0], forestChiefs = new MonsterDef[0];
        public MonsterDef forestKing;
        [Tooltip("Level table of the map (Slot Five → Forest Level Generator, Docs/Design/slotfive-monster-levels.md): tier odds, " +
                 "monster and level per step, normal monster stat scale. Empty = the old rules and the monster lists above.")]
        public ForestLevelTable forestTable;
        [Tooltip("Reel spin: time to the first stop and between stops (ms, real time).")]
        [Range(200f, 3000f)] public float forestSpinMs = 800f, forestStopGapMs = 260f;
        // 2026-12-03 run v4: the planted foot slides back ~613 sheet px/s (contact x 305 -> toe-off x 168 in 210 ms),
        // x 118/306 hero scale = ~236 UI px/s; one texture width = 300 x (1140/1024) / 0.9 = 371 UI px -> 0.64.
        [Tooltip("Forest scroll speed while walking, texture widths per second (0.64: ground matches the run v4 feet).")]
        [Range(0f, 2f)] public float forestScroll = 0.64f;
        [Header("Forest event VFX (Docs/UI/forest-event-vfx/notes.md)")]
        [Tooltip("Light motes on the path when the slot rolls EXP or a stat, order Exp, Str (Cường lực), Agi (Thân pháp), Vit (Thể lực): " +
                 "Assets/SlotFive/VFX/Forest/Prefabs/VFX_SF_ForestMote_*. Monster / chest have no VFX. Empty slot = no VFX, popup at once.")]
        public GameObject[] forestMotePrefabs = new GameObject[4];
        [Tooltip("Seconds between the motes starting and the result popup (its dim would cover the motes). Tab bar / QUAY stay locked meanwhile.")]
        [Range(0f, 2f)] public float forestEventFxDelay = 0.7f;
        [Tooltip("Where the motes start, stage px (top-left origin): x on the path ahead of the hero (hero x 150), y = band top 205 + feet line 230.")]
        public Vector2 forestMoteAt = new Vector2(405f, 435f);
        [Tooltip("Seconds before a mote instance is destroyed (the longest variant lasts ~1.5 s).")]
        [Range(0.5f, 4f)] public float forestMoteLife = 1.7f;
        [Tooltip("Hold off only: when the result popup opens, the motes still alive play their fade-out this many times faster.")]
        [Range(1f, 10f)] public float forestMoteOutSpeed = 4f;
        [Tooltip("On (plan_2026-12-05_todo.md 2): the event art (motes + floating icon on the path) stays until the story button " +
                 "(Nhận / Mở rương) is pressed; off = old behaviour (motes fade when the story opens, no icon).")]
        public bool forestMoteHoldUntilConfirm = true;
        [Tooltip("While held, the (non-looping) motes are spawned again every this many seconds; 0 = once.")]
        [Range(0f, 4f)] public float forestMoteReplay = 1.4f;
        [Tooltip("Floating event icon: bob height (px) and speed (cycles per second).")]
        [Range(0f, 20f)] public float forestEventArtBob = 6f;
        [Range(0f, 3f)] public float forestEventArtBobHz = 0.8f;
        [Header("Slot combos (plan_2026-12-05_todo.md 3, art lead Q3 / Q4 defaults)")]
        [Tooltip("3 same / 2+1 / 3 different: weights and rewards (ForestCombo.cs). enabled off = the old slot.")]
        public ForestComboRules forestCombo = new ForestComboRules();
        [Tooltip("Editor / test only: N refills today's spins, Delete resets the whole forest.")]
        public bool forestDevKeys = true;
        [Header("Meta: gear, stat training, shop (Docs/UI/slotfive-meta-tabs/ux-spec.md 11)")]
        [Tooltip("Gear / chest / salvage / combat points / training / shop numbers.")]
        public MetaRules metaRules = new MetaRules();
        [Tooltip("Upgrade stones / recipes from chests and salvage (plan_2026-12-05_todo.md 4). Fights / calm / triple chest: ForestRules.")]
        public MetaMaterialRules metaMaterials = new MetaMaterialRules();
        [Tooltip("Gear level cap per rarity and level-up price in stones / recipes / gold (plan_2026-12-05_todo.md 5).")]
        public GearUpgradeRules gearUpgrade = new GearUpgradeRules();

        private ForestWalk _walk;
        private ForestHero _fhero;
        private MetaState _meta;
        /// <summary>The meta loop (wallet, gear, training, shop); null until the forest is loaded in Play.</summary>
        public MetaState Meta => _meta;
        private static readonly ISaveStore Prefs = new PrefsStore();

        /// <summary>PlayerPrefs behind the MetaSave storage seam.</summary>
        private sealed class PrefsStore : ISaveStore
        {
            public bool HasKey(string key) => PlayerPrefs.HasKey(key);
            public string GetString(string key, string fallback = "") => PlayerPrefs.GetString(key, fallback);
            public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
            public int GetInt(string key, int fallback = 0) => PlayerPrefs.GetInt(key, fallback);
            public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
            public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
        }
        private RectTransform _forest, _fPopup, _fBand;
        private RawImage _fLoop;
        private Image _fHeroImg, _fMonster, _fPopupIcon, _fExpFill, _fHeroMark;
        private SpriteSheetAnimator _fHeroAnim;
        private Text _fDepth, _fSpins, _fBag, _fChipLv, _fChipExp, _fPopupTitle, _fPopupLine1, _fPopupLine2, _fPopupBtnLabel;
        private Button _fSpinBtn, _fPopupBtn;
        private readonly List<Image>[] _fReels = { new List<Image>(), new List<Image>(), new List<Image>() };
        private readonly float[] _fReelOffset = new float[3];
        private readonly ForestEvent[] _fReelShown = new ForestEvent[3];
        private float _fSpinStart = -1f, _fScrollU, _fMonsterIn = -1f;
        private ForestRoll _fRoll;
        private Action _fPopupAction;
        private RectTransform _fPopupWindow, _fStory;
        private Image _fStoryIcon;
        private Text _fStoryText, _fStoryDetail, _fStoryButtonLabel, _fStoryCombo;
        private Button _fStoryLater;
        private Text _fStoryLaterLabel;
        private Image _fEventArt;
        private Vector2 _fEventArtBase;
        private float _fEventArtFrom;
        private readonly ForestEventHold _eventHold = new ForestEventHold();
        private readonly List<GameObject> _heldMotes = new List<GameObject>();
        public const string ForestStoryName = "Story", ForestEventArtName = "EventArt";
        private static readonly Color ForestPopupDim = new Color(0.03f, 0.01f, 0.08f, 0.62f);
        private Encounter _forestEncounter;
        private MonsterDef _forestMonster;
        private readonly Dictionary<string, Sprite> _fArt = new Dictionary<string, Sprite>();
        private readonly System.Random _forestStoryRandom = new System.Random();
        private readonly Dictionary<string, int> _lastForestStory = new Dictionary<string, int>();
        private static readonly string[] SymbolArt = { "T_SF_Forest_Monster", "T_SF_Forest_Exp", "T_SF_Forest_Stat", "T_SF_Chest_WoodClosed" };
        private static readonly string[] StatArt = ForestEventHold.StatIcons;
        private static readonly string[] ChestClosed = ForestEventHold.ChestIcons;
        private static readonly string[] ChestOpen = { "T_SF_Chest_WoodOpen", "T_SF_Chest_SilverOpen", "T_SF_Chest_GoldOpen" };

        private bool ForestOn => forestWalk && _forest != null;
        /// <summary>Reels turning, or stopped on EXP / a stat and the motes playing before the result popup (forestEventFxDelay):
        /// QUAY, NHẬN TÚI and the tab bar stay locked for both.</summary>
        private bool ForestSpinning => _fSpinStart >= 0f || _fResultAt >= 0f;
        private bool ReelsTurning => _fSpinStart >= 0f;
        /// <summary>Real time the result popup opens (motes first); -1 = none waiting.</summary>
        private float _fResultAt = -1f;
        /// <summary>For tests / QA: name of the last forest event VFX spawned (null = none yet), and whether a result popup is waiting.</summary>
        public string LastForestMote { get; private set; }
        public bool ForestResultWaiting => _fResultAt >= 0f;
        /// <summary>For tests / QA: event art held until the story button (floating icon shown, motes alive).</summary>
        public bool ForestEventArtHeld => _eventHold.Holding;
        public bool ForestEventIconShown => _fEventArt != null && _fEventArt.gameObject.activeSelf;
        public int ForestHeldMoteCount { get { int n = 0; foreach (var m in _heldMotes) if (m != null) n++; return n; } }

        /// <summary>Index in forestMotePrefabs for a roll: Exp 0, stat 1 + stat (Str, Agi, Vit); -1 for monster / chest (no VFX).</summary>
        public static int ForestMoteIndex(ForestRoll r)
        {
            if (r.Calm) return -1;
            switch (r.Event)
            {
                case ForestEvent.Exp: return 0;
                case ForestEvent.Stat: return 1 + Mathf.Clamp((int)r.Stat, 0, 2);
                default: return -1;
            }
        }

        private Sprite FArt(string name)
        {
            if (!_fArt.TryGetValue(name, out var s))
                _fArt[name] = s = Resources.Load<Sprite>("SlotFive/Forest/" + name);
            return s;
        }

        // ------------------------------------------------------------ build + bind (play time)

        /// <summary>Edit time (EnsureSettingsUi) or first play: makes Stage/Forest when it is missing, so it sits in the
        /// Hierarchy and hand edits are kept (bound by name in BindForestRefs).</summary>
        private int EnsureForestUi()
        {
            if (!forestWalk || Stage == null) return 0;
            MoveHomeIntoRoot();
            int made = 0;
            if (HomeRootT.Find(ForestVfxName) == null) { EnsureForestVfxLayer(); made = 1; }
            if (HomeRootT.Find(ForestName) != null) return made;
            BuildForest();
            _forest.gameObject.SetActive(false);
            return 1;
        }

        /// <summary>HomeRoot/ForestVfx: particle layer for the forest event motes. Stage/VfxLayer is switched off while Home is
        /// up (SetVfxPaused), so Home has its own, with the same transform as VfxLayer (stage centre origin, 24 px per metre)
        /// and hidden with HomeRoot in a fight.</summary>
        public const string ForestVfxName = "ForestVfx";
        private Transform _forestVfx;

        private Transform EnsureForestVfxLayer()
        {
            if (Stage == null) return null;
            var t = HomeRootT.Find(ForestVfxName);
            if (t == null)
            {
                t = new GameObject(ForestVfxName).transform;
                t.SetParent(Stage, false);
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
                t.SetParent(HomeRootT, true);    // keeps the VfxLayer placement in world space
            }
            t.localScale = Vector3.one * pxPerMetre / Mathf.Max(0.0001f, HomeRootT.localScale.x);
            return t;
        }

        private void BindForest()
        {
            if (!forestWalk || !Application.isPlaying || Stage == null) return;
            EnsureForestUi();
            _forestVfx = EnsureForestVfxLayer();
            BindForestRefs();
            LoadForest();
            if (_walk != null && _walk.Pending != null)
            {
                // a fight left pending (saved walk): show its monster on the stopped reels, like right after the spin
                _fRoll = _walk.Pending.Value;
                _forestMonster = ResolveMonster(_fRoll);
                for (int r = 0; r < 3; r++) _fReelShown[r] = ForestEvent.Monster;
                ShowReels(false);
            }
            _forest.SetAsLastSibling();
            HomeRootT.SetAsLastSibling();
            _settings.SetAsLastSibling();
            _forest.gameObject.SetActive(false);
            BindMeta();                         // meta tabs (SlotFiveGame.Meta.cs): Forest .. MetaTabs become the last siblings
        }

        private void BuildForest()
        {
            float W = SlotFiveLayout.Width, H = SlotFiveLayout.Height;
            var root = SlotFiveUi.Box(ForestName, HomeRootT, new Rect(0, 0, W, H), SlotFiveColors.Bg);
            root.raycastTarget = true;
            _forest = root.rectTransform;

            // forest band (scrolling loop) with the hero and the met monster
            var band = SlotFiveUi.Node("Band", _forest);
            SlotFiveUi.Place(band, SlotFiveLayout.ForestBand);
            band.gameObject.AddComponent<RectMask2D>();
            _fBand = band;
            var loopTex = Resources.Load<Texture2D>("SlotFive/Forest/T_SF_ForestLoop");
            var loop = SlotFiveUi.Node("Loop", band).gameObject.AddComponent<RawImage>();
            SlotFiveUi.Fill(loop.rectTransform);
            loop.texture = loopTex;
            loop.raycastTarget = false;
            if (loopTex != null) loopTex.wrapMode = TextureWrapMode.Repeat;
            _fLoop = loop;
            var br = SlotFiveLayout.ForestBand;
            SlotFiveUi.Box("EdgeTop", _forest, new Rect(0, br.y - 3, W, 3), new Color(0.78f, 0.59f, 0.27f));
            SlotFiveUi.Box("EdgeBottom", _forest, new Rect(0, br.yMax, W, 3), new Color(0.78f, 0.59f, 0.27f));

            _fMonster = SlotFiveUi.Box("Monster", band, SlotFiveLayout.ForestMonster, Color.white);
            _fMonster.preserveAspect = true;
            _fMonster.rectTransform.pivot = new Vector2(0.5f, 0f);
            _fMonster.enabled = false;

            _fHeroImg = SlotFiveUi.Box("Hero", band, new Rect(0, 0, 10, 10), Color.white);
            var set = playerSpriteAnim != null ? playerSpriteAnim : Resources.Load<SpriteAnimSet>("SlotFive/PlayerSpriteAnim");
            if (set != null && set.clips.Count > 0)
            {
                float size = set.frameSize * SlotFiveLayout.ForestHeroHeight / Mathf.Max(1f, set.standHeightPx);
                var rt = _fHeroImg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(set.originPx.x / set.frameSize, 1f - set.originPx.y / set.frameSize);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(150f, -SlotFiveLayout.ForestPathY);
                _fHeroAnim = _fHeroImg.gameObject.AddComponent<SpriteSheetAnimator>();
                _fHeroAnim.set = set;
                _fHeroAnim.target = _fHeroImg;
                _fHeroAnim.ResetTo(set.defaultClip);
            }
            else _fHeroImg.enabled = false;

            // hero chip (level + EXP)
            var chip = SlotFiveUi.Box("HeroChip", _forest, SlotFiveLayout.ForestHeroChip, new Color(0.16f, 0.08f, 0.28f, 0.92f), SlotFiveUi.Rounded);
            var ring = SlotFiveUi.Box("Avatar", chip.transform, new Rect(4, 4, 40, 40), new Color(1f, 0.84f, 0.47f), SlotFiveUi.Circle);
            SlotFiveUi.Box("Face", ring.transform, new Rect(3, 3, 34, 34), new Color(0.78f, 0.24f, 0.2f), SlotFiveUi.Circle);
            _fChipLv = Caption("Lv", ring.transform, new Rect(0, 0, 40, 40), "", 15, CaptionColor);
            Caption("Name", chip.transform, new Rect(52, 3, 150, 20), ForestText.HeroName, 15, CaptionColor).alignment = TextAnchor.MiddleLeft;
            SlotFiveUi.Box("ExpBg", chip.transform, new Rect(52, 27, 152, 13), new Color(0.06f, 0.03f, 0.12f), SlotFiveUi.Rounded);
            _fExpFill = SlotFiveUi.Box("ExpFill", chip.transform, new Rect(53, 28, 150, 11), new Color(0.43f, 0.78f, 1f), SlotFiveUi.Rounded);
            _fChipExp = Caption("Exp", chip.transform, new Rect(52, 25, 152, 17), "", 10, CaptionColor);

            // progress card
            var card = Frame("Card", _forest, SlotFiveLayout.ForestCard);
            Header("Tag", card, SlotFiveLayout.ForestCardTag, ForestText.Map);
            _fDepth = Caption("Depth", card, SlotFiveLayout.ForestDepthText, "", 19, new Color(0.92f, 0.86f, 1f));
            var bar = SlotFiveLayout.ForestBar;
            SlotFiveUi.Box("BarBg", card, bar, new Color(0.1f, 0.05f, 0.18f), SlotFiveUi.Rounded);
            var fill = SlotFiveUi.Box("BarFill", card, new Rect(bar.x + 2, bar.y + 2, bar.width - 4, bar.height - 4), new Color(0.35f, 0.9f, 0.78f), SlotFiveUi.Rounded);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            float[] marks = { 0.25f, 0.5f, 1f };
            Color[] markColor = { new Color(0.75f, 0.43f, 1f), new Color(1f, 0.35f, 0.35f), new Color(1f, 0.78f, 0.24f) };
            string[] markText = { ForestText.Tier[1], ForestText.Tier[2], ForestText.Tier[3] };
            for (int i = 0; i < 3; i++)
            {
                float x = bar.x + bar.width * marks[i];
                var m = SlotFiveUi.Box("Mark" + i, card, default, markColor[i], SlotFiveUi.Rounded);
                SlotFiveUi.Center(m.rectTransform, new Vector2(x, bar.center.y), new Vector2(14, 14));
                m.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
                var t = Caption("MarkText" + i, card, new Rect(x - (i == 2 ? 70 : 50), bar.yMax + 2, 100, 20), markText[i], 13, markColor[i]);
                t.alignment = TextAnchor.MiddleCenter;
            }
            _fHeroMark = SlotFiveUi.Box("HeroMark", card, default, new Color(0.78f, 0.24f, 0.2f), SlotFiveUi.Circle);
            SlotFiveUi.Center(_fHeroMark.rectTransform, new Vector2(bar.x, bar.center.y), new Vector2(22, 22));

            // slot machine
            var slot = Frame("Slot", _forest, SlotFiveLayout.ForestSlot);
            Header("Tag", slot, SlotFiveLayout.ForestSlotTag, ForestText.Slot);
            for (int r = 0; r < 3; r++)
            {
                var reelR = new Rect(SlotFiveLayout.ForestReelX + r * SlotFiveLayout.ForestReelPitch, SlotFiveLayout.ForestReelY,
                    SlotFiveLayout.ForestReelW, SlotFiveLayout.ForestReelH);
                var reelBg = SlotFiveUi.Box("Reel" + r, slot, reelR, new Color(0.08f, 0.03f, 0.15f), SlotFiveUi.Rounded);
                reelBg.gameObject.AddComponent<RectMask2D>();
                for (int k = 0; k < 4; k++)
                {
                    var sym = SlotFiveUi.Box("Sym" + k, reelBg.transform, default, Color.white);
                    sym.preserveAspect = true;
                    _fReels[r].Add(sym);
                }
                _fReelShown[r] = (ForestEvent)((r + 1) % 4);
            }
            // win line: a gold outline around the centre row (4 thin bars; the rounded sprite has no 9-slice border)
            var wl = new Rect(22, SlotFiveLayout.ForestReelY + SlotFiveLayout.ForestReelH / 2f - 58, 436, 116);
            var gold = new Color(1f, 0.86f, 0.47f, 0.95f);
            SlotFiveUi.Box("WinLineT", slot, new Rect(wl.x, wl.y, wl.width, 4), gold);
            SlotFiveUi.Box("WinLineB", slot, new Rect(wl.x, wl.yMax - 4, wl.width, 4), gold);
            SlotFiveUi.Box("WinLineL", slot, new Rect(wl.x, wl.y, 4, wl.height), gold);
            SlotFiveUi.Box("WinLineR", slot, new Rect(wl.xMax - 4, wl.y, 4, wl.height), gold);
            _fSpins = Caption("Spins", _forest, SlotFiveLayout.ForestSpinsText, "", 19, new Color(1f, 0.92f, 0.7f));
            var spin = MakeButton("sf-forest-spin", _forest, SlotFiveLayout.ForestSpinBtn, playBtnSprite, ForestText.Spin, 34);
            if (playBtnSprite != null && playCaptionDark)
            {
                spin.color = new Color(0.27f, 0.11f, 0.04f);
                spin.GetComponent<Outline>().effectColor = new Color(1f, 0.91f, 0.59f, 0.9f);
            }
            _fSpinBtn = spin.GetComponentInParent<Button>();
            var bag = SlotFiveUi.Box("Bag", _forest, SlotFiveLayout.ForestBag, new Color(0.16f, 0.08f, 0.28f, 0.92f), SlotFiveUi.Rounded);
            _fBag = Caption("Text", bag.transform, new Rect(0, 0, SlotFiveLayout.ForestBag.width, SlotFiveLayout.ForestBag.height), "", 15, new Color(1f, 0.94f, 0.82f));
            MakeButton("sf-forest-home", _forest, SlotFiveLayout.ForestHomeBtn, homeBtnSprite, ForestText.Home, 22);

            var dim = SlotFiveUi.Box("Popup", _forest, new Rect(0, 0, W, H), ForestPopupDim);
            dim.raycastTarget = true;
            _fPopup = dim.rectTransform;
            var win = Frame("Window", _fPopup, SlotFiveLayout.ForestPopup);
            Header("Title", win, SlotFiveLayout.ForestPopupTag, "");
            _fPopupTitle = win.Find("Title/Text/Label").GetComponent<Text>();
            _fPopupIcon = SlotFiveUi.Box("Icon", win, SlotFiveLayout.ForestPopupIcon, Color.white);
            _fPopupIcon.preserveAspect = true;
            _fPopupLine1 = Caption("Line1", win, SlotFiveLayout.ForestPopupLine1, "", 24, CaptionColor);
            _fPopupLine2 = Caption("Line2", win, SlotFiveLayout.ForestPopupLine2, "", 16, new Color(0.85f, 0.8f, 1f));
            _fPopupLine2.verticalOverflow = VerticalWrapMode.Overflow;
            _fPopupBtnLabel = MakeButton("sf-forest-popup", win, SlotFiveLayout.ForestPopupBtn, playBtnSprite, ForestText.Next, 28);
            if (playBtnSprite != null && playCaptionDark)
            {
                _fPopupBtnLabel.color = new Color(0.27f, 0.11f, 0.04f);
                _fPopupBtnLabel.GetComponent<Outline>().effectColor = new Color(1f, 0.91f, 0.59f, 0.9f);
            }
            _fPopupBtn = _fPopupBtnLabel.GetComponentInParent<Button>();
            HidePopup();
            ShowReels(false);
        }

        /// <summary>A new board layout for every forest fight (art lead 2026-12-04: "cùng lv thì phải xáo layout, không để cùng
        /// 1 cách sắp xếp"): the default seed (sfSeed + match index) restarts at every Play, so the first fight of a session
        /// always had the same board. Mixes the clock with the step and level.</summary>
        [Tooltip("Monster level follows the hero (art lead 2026-12-04: \"lv quái tăng dần theo cấp người chơi\"): the table is made for a reference hero level per step; every level the hero has above it is added to the met monster's level.")]
        public bool forestLevelFollowsHero = true;
        [Tooltip("No spin limit (art lead 2026-12-04: \"bỏ giới hạn 15 lần quay\").")]
        public bool forestUnlimitedSpins = true;
        [Tooltip("Respawn checkpoints, % of the walk: a lost fight goes back to the last one at or below the current step (art lead 2026-12-04: 0 and 50).")]
        public int[] forestCheckpointPcts = { 0, 50 };
        [Tooltip("EXP per level step: the next level needs this x level (art lead 2026-12-04: faster levels, was 100).")]
        [Min(1)] public int forestExpPerLevel = 50;
        [Tooltip("On: EXP from a find or a won fight goes to the hero at once (art lead 2026-12-04), not into the bag until NHẬN TÚI.")]
        public bool forestExpInstant = true;

        /// <summary>Adds (hero level - table reference hero level at that step) to the pending monster's level, never lower.</summary>
        private void ScaleToHero()
        {
            if (!forestLevelFollowsHero || _walk == null || _walk.Pending == null || forestTable == null || forestTable.settings == null || _fhero == null) return;
            var p = _walk.Pending.Value;
            int add = Mathf.Max(0, _fhero.Level - forestTable.settings.HeroLevelAt(p.Step));
            if (add == 0) return;
            p.Level += add;
            _walk.Pending = p;
            _fRoll = p;
        }

        private uint FreshBoardSeed()
        {
            var f = _walk != null && _walk.Pending != null ? _walk.Pending.Value : default(ForestRoll);
            unchecked
            {
                uint h = (uint)System.DateTime.Now.Ticks ^ ((uint)System.Environment.TickCount * 2654435761u);
                return h ^ (uint)(f.Step * 7919 + f.Level * 104729 + 1);
            }
        }

        private Transform FindForest()
        {
            if (Stage == null) return null;
            foreach (var t in Stage.GetComponentsInChildren<Transform>(true)) if (t.name == ForestName) return t;
            return null;
        }

        /// <summary>2026-12-04 (art lead): new slot frame art (Resources/SlotFive/Forest/T_SF_SlotFrame, title plate +
        /// 3 windows + win-line arrows in the art), reels moved into its windows, the old header / win line hidden;
        /// progress bar shows only the % (tier marks hidden). Edit time (EnsureSettingsUi) and play; runs once per forest.</summary>
        private int ApplyForestV3(Transform forest)
        {
            if (forest == null) return 0;
            var slot = forest.Find("Slot") as RectTransform;
            var art = Resources.Load<Sprite>("SlotFive/Forest/T_SF_SlotFrame");
            if (slot == null || art == null || slot.Find("PlateText") != null) return 0;
            var img = slot.GetComponent<Image>();
            img.sprite = art; img.type = Image.Type.Simple; img.preserveAspect = false; img.color = Color.white;
            SlotFiveUi.Place(slot, SlotFiveLayout.ForestSlotV3);
            foreach (Transform c in slot)
                if (c.name == "Tag" || c.name.StartsWith("Stud") || c.name.StartsWith("WinLine")) c.gameObject.SetActive(false);
            var plate = Caption("PlateText", slot, SlotFiveLayout.ForestSlotPlate, ForestText.Slot, 17, new Color(0.32f, 0.14f, 0.04f));
            var o = plate.GetComponent<Outline>(); if (o != null) o.effectColor = new Color(1f, 0.92f, 0.6f, 0.8f);
            for (int r = 0; r < 3; r++)
            {
                var reel = slot.Find("Reel" + r) as RectTransform;
                if (reel == null) continue;
                SlotFiveUi.Place(reel, SlotFiveLayout.ForestWindow(r));
                var bg = reel.GetComponent<Image>(); if (bg != null) bg.color = new Color(0f, 0f, 0f, 0f);
            }
            var card = forest.Find("Card");
            if (card != null)
                foreach (Transform c in card)
                    if (c.name.StartsWith("Mark")) c.gameObject.SetActive(false);
            return 1;
        }

        /// <summary>Depth bar v2 (2026-12-04, art lead "thanh tiến trình làm lại cho đẹp hơn"): the flat bar + red dot give
        /// way to the status-HUD pill look (track, glossy teal fill, % inside, glow at the tip). Runs once per forest.</summary>
        private int ApplyProgressV2(Transform forest)
        {
            var card = forest != null ? forest.Find("Card") : null;
            if (card == null || card.Find("ProgTrack") != null || HudArt("Depth") == null) return 0;
            foreach (var n in new[] { "BarBg", "BarFill", "HeroMark" }) { var t = card.Find(n); if (t != null) t.gameObject.SetActive(false); }
            var depth = card.Find("Depth") as RectTransform;
            if (depth != null) SlotFiveUi.Place(depth, SlotFiveLayout.ForestDepthTitle);
            var track = SlotFiveUi.Box("ProgTrack", card, SlotFiveLayout.ForestProgBar, Color.white, HudArt("Track"));
            track.type = Image.Type.Sliced;
            var h = SlotFiveLayout.ForestProgBar.height;
            var fill = SlotFiveUi.Box("Fill", track.transform, new Rect(3, 3, SlotFiveLayout.ForestProgBar.width - 6, h - 6), Color.white, HudArt("Depth"));
            fill.type = Image.Type.Sliced;
            var tip = SlotFiveUi.Box("Tip", track.transform, default, new Color(0.75f, 1f, 0.95f, 0.95f), HudArt("Glow"));
            var trt = tip.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0f, 1f); trt.pivot = new Vector2(0.5f, 0.5f); trt.sizeDelta = new Vector2(h * 1.9f, h * 1.9f);
            var txt = Caption("Text", track.transform, new Rect(0, 0, SlotFiveLayout.ForestProgBar.width, h), "", 15, Color.white);
            return 1;
        }

        /// <summary>Compact progress card (art lead 2026-12-04 "thu hẹp khung, bỏ chữ ĐỘ SÂU"): Card shrinks to the map tag +
        /// the pill bar (SlotFiveLayout.ForestCardCompact), the "Depth" title is switched off, the bottom stud follows the
        /// bottom edge. Runs once per forest (marker: Depth off); needs the depth bar v2.</summary>
        private int ApplyProgressCompact(Transform forest)
        {
            var card = forest != null ? forest.Find("Card") as RectTransform : null;
            var track = card != null ? card.Find("ProgTrack") as RectTransform : null;
            var depth = card != null ? card.Find("Depth") : null;
            if (track == null || depth == null || !depth.gameObject.activeSelf) return 0;
            float dh = card.rect.height - SlotFiveLayout.ForestCardCompact.height;
            SlotFiveUi.Place(card, SlotFiveLayout.ForestCardCompact);
            foreach (Transform c in card)
                if (c.name.StartsWith("StudB")) { var s = (RectTransform)c; s.anchoredPosition += new Vector2(0f, dh); }
            depth.gameObject.SetActive(false);
            SlotFiveUi.Place(track, SlotFiveLayout.ForestProgBarCompact);
            return 1;
        }

        /// <summary>Finds the forest UI by name (Hierarchy may be hand edited) and wires the buttons.</summary>
        private void BindForestRefs()
        {
            ApplyForestV3(FindForest());
            ApplyProgressV2(FindForest());
            ApplyProgressCompact(FindForest());
            ApplyHomeHud(FindForest());         // Home HUD v2 + background B (SlotFiveGame.HomeHud.cs)
            _forest = Need<RectTransform>(HomeRootT, ForestName);
            _fBand = Need<RectTransform>(_forest, "Band");
            _fLoop = Need<RawImage>(_fBand, "Loop");
            _fMonster = Need<Image>(_fBand, "Monster");
            _fHeroImg = Need<Image>(_fBand, "Hero");
            _fHeroAnim = _fHeroImg != null ? _fHeroImg.GetComponent<SpriteSheetAnimator>() : null;
            if (_fHeroAnim != null && _fHeroAnim.set != null) _fHeroAnim.ResetTo(_fHeroAnim.set.defaultClip);
            _fChipLv = Need<Text>(_forest, "HeroChip/Avatar/Lv/Label");
            _fExpFill = Need<Image>(_forest, "HeroChip/ExpFill");
            _fChipExp = Need<Text>(_forest, "HeroChip/Exp/Label");
            BindHomeHud();                      // HUD v2 refs replace the old chip ones when HomeHud is on
            _fDepth = Need<Text>(_forest, "Card/Depth/Label");
            _fHeroMark = Need<Image>(_forest, "Card/HeroMark");
            for (int r = 0; r < 3; r++)
            {
                _fReels[r].Clear();
                for (int k = 0; k < 4; k++) _fReels[r].Add(Need<Image>(_forest, $"Slot/Reel{r}/Sym{k}"));
            }
            _fSpins = Need<Text>(_forest, "Spins/Label");
            _fSpinBtn = Need<Button>(_forest, "sf-forest-spin");
            _fBag = Need<Text>(_forest, "Bag/Text/Label");
            _fPopup = Need<RectTransform>(_forest, "Popup");
            _fPopupWindow = Need<RectTransform>(_fPopup, "Window");
            _fPopupTitle = Need<Text>(_fPopup, "Window/Title/Text/Label");
            _fPopupIcon = Need<Image>(_fPopup, "Window/Icon");
            _fPopupLine1 = Need<Text>(_fPopup, "Window/Line1/Label");
            _fPopupLine2 = Need<Text>(_fPopup, "Window/Line2/Label");
            _fPopupBtn = Need<Button>(_fPopup, "Window/sf-forest-popup");
            _fPopupBtnLabel = Need<Text>(_fPopup, "Window/sf-forest-popup/Label");
            _fSpinBtn.onClick.AddListener(ForestSpin);
            Need<Button>(_forest, "sf-forest-home").onClick.AddListener(ForestGoHome);
            var homeLabel = _forest.Find("sf-forest-home/Label");
            if (homeLabel != null && homeLabel.GetComponent<Text>() != null) homeLabel.GetComponent<Text>().text = ForestText.Home;
            var heroBtn = _forest.Find("sf-forest-hero");      // removed (ux-spec 3.2: content moves to the Equip tab)
            if (heroBtn != null) heroBtn.gameObject.SetActive(false);
            _fPopupBtn.onClick.AddListener(ConfirmForestPopup);
            EnsureForestStory(_forest);         // made at edit time (EnsureSettingsUi); only an old scene gets it here
            EnsureForestEventArt(_forest);
            BindForestStory();
            if (_fLoop.texture != null) _fLoop.texture.wrapMode = TextureWrapMode.Repeat;
            HidePopup();
            ShowReels(false);
        }

        // ------------------------------------------------------------ save / load

        private const string Pref = "SF.Forest.";

        /// <summary>Walk seed: made once (then saved), every spin replays from (seed, spins rolled), so a reload or a test
        /// gets the same walk (Docs/Design/slotfive-monster-levels.md 1.6.2).</summary>
        private int _forestSeed;

        private ForestWalk NewWalk(int seed)
        {
            _forestSeed = seed;
            var w = new ForestWalk(seed: seed) { BaseSeed = seed, Spawns = forestTable };
            w.Rules.UnlimitedSpins = forestUnlimitedSpins;
            w.Rules.Combo = forestCombo;
            if (forestTable != null && forestTable.settings != null) w.Rules.Steps = forestTable.settings.steps;   // walk length = table length
            w.Rules.CheckpointPcts = forestCheckpointPcts != null && forestCheckpointPcts.Length > 0 ? forestCheckpointPcts : null;
            return w;
        }

        private void LoadForest()
        {
            int seed = PlayerPrefs.HasKey(Pref + "seed") ? PlayerPrefs.GetInt(Pref + "seed") : (Environment.TickCount & 0x7fffffff);
            _walk = NewWalk(seed);
            _fhero = new ForestHero { Level = Mathf.Max(1, heroLevel), ExpPerLevel = Mathf.Max(1, forestExpPerLevel) };
            if (PlayerPrefs.HasKey(Pref + "step"))
            {
                _walk.Spun = PlayerPrefs.GetInt(Pref + "spun");
                _walk.Pending = ForestWalk.DecodePending(PlayerPrefs.GetString(Pref + "pending", ""));
                foreach (var id in PlayerPrefs.GetString(Pref + "beaten", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) _walk.Beaten.Add(id);
                _walk.Step = PlayerPrefs.GetInt(Pref + "step");
                _walk.SpinsLeft = PlayerPrefs.GetInt(Pref + "spins", _walk.Rules.SpinsPerDay);
                _walk.ChiefBeaten = PlayerPrefs.GetInt(Pref + "chief") != 0;
                _walk.Cleared = PlayerPrefs.GetInt(Pref + "cleared") != 0;
                _walk.Bag.Exp = PlayerPrefs.GetInt(Pref + "bagExp");
                _walk.Bag.Gold = PlayerPrefs.GetInt(Pref + "bagGold");
                _walk.Bag.Stones = PlayerPrefs.GetInt(Pref + "bagStone");     // plan item 4 (missing in old saves -> 0)
                _walk.Bag.Recipes = PlayerPrefs.GetInt(Pref + "bagRecipe");
                for (int i = 0; i < 3; i++)
                {
                    _walk.Bag.Stats[i] = PlayerPrefs.GetInt(Pref + "bagStat" + i);
                    _fhero.BonusStats[i] = PlayerPrefs.GetInt(Pref + "stat" + i);
                }
                MetaSave.LoadBagChests(_walk.Bag, Prefs);
                _fhero.Level = PlayerPrefs.GetInt(Pref + "lv", _fhero.Level);
                _fhero.Exp = PlayerPrefs.GetInt(Pref + "exp");
            }
            NewMeta();
            int oldChests = 0;
            for (int i = 0; i < 3; i++) oldChests += PlayerPrefs.GetInt(Pref + "chest" + i);
            var metaLoad = MetaSave.Load(_meta, Prefs, _walk.Bag);   // old SF.Forest.chest0..2 -> bag at the hero's level
            if (metaLoad == MetaLoad.NewerVersion || metaLoad == MetaLoad.Corrupt)
                Debug.LogWarning($"[SlotFive] Meta save {metaLoad}: kept as is, meta starts empty and is not written this session.");
            if (oldChests > 0) Debug.Log($"[SlotFive] Meta: moved {oldChests} old unopened chest(s) into the bag (Lv {_fhero.Level}), opened at the next NHẬN TÚI.");
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (PlayerPrefs.GetString(Pref + "day", "") != today)
            {
                _walk.NewDay();
                PlayerPrefs.SetString(Pref + "day", today);
            }
            _meta.CheckDay(today);
            GrantExpNow();   // old saves: EXP still waiting in the bag
            heroLevel = _fhero.Level;
            SaveForest();
        }

        private void SaveForest()
        {
            if (_walk == null) return;
            PlayerPrefs.SetInt(Pref + "seed", _forestSeed);
            PlayerPrefs.SetInt(Pref + "spun", _walk.Spun);
            PlayerPrefs.SetString(Pref + "pending", ForestWalk.EncodePending(_walk.Pending));
            PlayerPrefs.SetString(Pref + "beaten", string.Join(",", _walk.Beaten));
            PlayerPrefs.SetInt(Pref + "step", _walk.Step);
            PlayerPrefs.SetInt(Pref + "spins", _walk.SpinsLeft);
            PlayerPrefs.SetInt(Pref + "chief", _walk.ChiefBeaten ? 1 : 0);
            PlayerPrefs.SetInt(Pref + "cleared", _walk.Cleared ? 1 : 0);
            PlayerPrefs.SetInt(Pref + "bagExp", _walk.Bag.Exp);
            PlayerPrefs.SetInt(Pref + "bagGold", _walk.Bag.Gold);
            PlayerPrefs.SetInt(Pref + "bagStone", _walk.Bag.Stones);
            PlayerPrefs.SetInt(Pref + "bagRecipe", _walk.Bag.Recipes);
            for (int i = 0; i < 3; i++)
            {
                PlayerPrefs.SetInt(Pref + "bagStat" + i, _walk.Bag.Stats[i]);
                PlayerPrefs.SetInt(Pref + "stat" + i, _fhero.BonusStats[i]);
            }
            MetaSave.SaveBagChests(_walk.Bag, Prefs);
            MetaSave.Save(_meta, Prefs);
            PlayerPrefs.SetInt(Pref + "lv", _fhero.Level);
            PlayerPrefs.SetInt(Pref + "exp", _fhero.Exp);
            PlayerPrefs.Save();
        }

        private void NewMeta()
        {
            _meta = new MetaState(metaRules, _fhero, Environment.TickCount, n => { if (_walk != null) _walk.SpinsLeft += n; }, metaMaterials, gearUpgrade);
        }

        /// <summary>Editor dev only (Ctrl+Shift+Delete): wipes the meta save (gold, diamonds, gear, allocated / trained points,
        /// shop counters). Kept apart from ResetForest so a forest reset never loses diamonds.</summary>
        public void ResetMeta()
        {
            MetaSave.Delete(Prefs);
            if (_fhero != null) { Array.Clear(_fhero.Allocated, 0, 3); Array.Clear(_fhero.Trained, 0, 3); }
            NewMeta();
            _meta.CheckDay(DateTime.Now.ToString("yyyy-MM-dd"));
            CloseDetailSilent();
            SaveForest();
            RefreshForest();
            RefreshMeta();
            Toast("Đã xoá dữ liệu Meta (dev)");
        }

        /// <summary>Starts the forest over (dev key Delete / tests): step 0, full spins, empty bag; the hero keeps its level and the
        /// meta (gold, diamonds, gear, training) is kept.</summary>
        public void ResetForest()
        {
            foreach (var k in new[] { "step", "spins", "chief", "cleared", "bagExp", "bagGold", "bagStone", "bagRecipe", "bagStat0", "bagStat1", "bagStat2", "spun", "pending", "beaten" })
                PlayerPrefs.DeleteKey(Pref + k);
            PlayerPrefs.DeleteKey(MetaSave.BagChestsKey);   // bag only: the meta (gold, diamonds, gear, training) is kept (2026-12-03)
            _walk = NewWalk(ForestWalk.SpinSeed(_forestSeed, -1));   // next walk: new seed derived from the old one
            _forestEncounter = null;
            _forestMonster = null;
            _fResultAt = -1f;
            ReleaseEventArt();
            SaveForest();
            RefreshForest();
        }

        // ------------------------------------------------------------ actions

        public void ForestSpin()
        {
            if (_walk == null || ForestSpinning || PopupOpen) return;
            if (_walk.Pending != null) { ShowMonsterPopup(); return; }
            if (_walk.Cleared) { ShowPopup(L("forest.map.upper"), FArt("T_SF_Chest_GoldOpen"), L("forest.cleared"), L("forest.king.defeated"), L("common.close"), null); return; }
            if (!_walk.Rules.UnlimitedSpins && _walk.SpinsLeft <= 0) { ShowPopup(L("forest.spins.none.title"), FArt("T_SF_Forest_Exp"), L("forest.spins.none"), L("forest.spins.tomorrow"), L("common.close"), null); return; }
            ReleaseEventArt();
            _fRoll = _walk.Roll();
            _forestMonster = null;
            ScaleToHero();
            // pick the monster now so the stopped reels show the one that will be met (art lead 2026-12-04)
            if (_walk.Pending != null) _forestMonster = ResolveMonster(_walk.Pending.Value);
            SaveForest();
            _fSpinStart = Time.unscaledTime;
            _fMonster.enabled = false;
            if (_fHeroAnim != null) _fHeroAnim.Cut("run");
            ShowReels(true);
            for (int r = 0; r < 3; r++) ShowReelPortrait(r, false);
            RefreshForest();
        }

        /// <summary>NHẬN TÚI: bag gold to the wallet, EXP / stats to the hero, every chest opened at once (ux-spec 5, 11.2).
        /// The MetaReward popup comes with the UI pass; for now the old forest popup shows a summary and the log lists the items.</summary>
        public void ForestGoHome()
        {
            if (_walk == null || _meta == null || ForestSpinning || PopupOpen) return;
            var bag = _walk.Bag;
            if (bag.Empty) { ShowPopup(L("forest.claim"), FArt("T_SF_Forest_Exp"), L("forest.bag.empty"), L("forest.bag.hint"), L("common.close"), null); return; }
            int best = -1;
            foreach (var c in bag.ChestList) best = Mathf.Max(best, (int)c.Tier);
            var res = _meta.ClaimBag(bag);
            LastClaim = res;
            heroLevel = _fhero.Level;
            SaveForest();
            RefreshForest();
            var log = new System.Text.StringBuilder($"[SlotFive] NHẬN TÚI: exp {res.Exp}, bag gold {res.Gold}, chests {res.Chests.Count}, total gold {res.TotalGold}");
            foreach (var c in res.Chests)
                log.Append($"\n  {c.Chest} -> #{c.Item.Id} {c.Item.Slot} {c.Item.Rarity} Lv{c.Item.Level}, chest gold {c.Gold}" + (c.AutoSold ? $", sold +{c.AutoSoldGold}" : ""));
            Debug.Log(log.ToString());
            string head = LF("forest.bag.rewards", res.Exp, res.Gold) + $" {MetaText.Sym(Currency.Gold)}";
            int stats = res.Stats[0] + res.Stats[1] + res.Stats[2];
            if (stats > 0) head += " · " + LF("forest.bag.stats", stats);
            var mats = MatLine(res.TotalStones, res.TotalRecipes);
            if (!string.IsNullOrEmpty(mats)) head += "\n" + mats;
            if (res.LevelsGained > 0) head += "\n" + LF("forest.levelup", _fhero.Level);
            if (MetaBound)
                ShowReward(L("forest.bag.claimed"), head, res.Chests, res.Chests.Count > 0 ? L("forest.bag.new") : null, forestReward: true);
            else
                ShowPopup(L("forest.claim"), best >= 0 ? FArt(ChestOpen[best]) : FArt("T_SF_Forest_Exp"), L("forest.bag.claimed"), head, L("common.close"), null);
        }

        /// <summary>Last NHẬN TÚI result (for the MetaReward popup / tests).</summary>
        public ClaimResult LastClaim { get; private set; }

        /// <summary>forestExpInstant: moves the bag EXP into the hero now (level up at once). Returns the levels gained.</summary>
        private int GrantExpNow()
        {
            if (!forestExpInstant || _walk == null || _fhero == null || _walk.Bag.Exp <= 0) return 0;
            int gained = _fhero.GainExp(_walk.Bag.Exp);
            _walk.Bag.Exp = 0;
            heroLevel = _fhero.Level;
            return gained;
        }

        private string LevelUpText(int gained, int level) => gained > 0 ? LF("forest.levelup", level) : null;

        private void ForestFight()
        {
            if (_walk?.Pending == null) return;
            var f = _walk.Pending.Value;
            if (_forestMonster == null) _forestMonster = ResolveMonster(f);      // the monster shown on the popup (spec 1.6.1)
            bool scaled = forestTable != null && !string.IsNullOrEmpty(f.MonsterId);
            _forestEncounter = new Encounter(progression != null ? progression.rules : null, _meta != null ? _meta.Profile() : new HeroProfile(_fhero.Level),
                _forestMonster, f.Level, f.Tier >= ForestTier.Chief, MonsterTitle(_forestMonster, f.Tier),
                scaled ? forestTable.HpScaleOf(f.Tier) : 1f, scaled ? forestTable.AttackScaleOf(f.Tier) : 1f);
            if (forestTable != null && forestTable.settings != null && forestTable.settings.aiByTier)
            {
                _forestEncounter.FoeSkill = forestTable.settings.AiSkillOf(f.Tier);
                _forestEncounter.FoeSeesSpecials = forestTable.settings.AiSeesOf(f.Tier);
            }
            ReleaseEventArt();
            SetHome(false);
            Match.LoadEncounter(_forestEncounter, FreshBoardSeed());
        }

        /// <summary>Called when Home comes back after a forest fight.</summary>
        private void ForestFightEnded(bool won)
        {
            if (_walk?.Pending == null) return;
            var f = _walk.Pending.Value;
            int bagItems = _walk.Bag.ChestCount + _walk.Bag.StatCount, bagExp = _walk.Bag.Exp, bagGold = _walk.Bag.Gold;
            int bagStones = _walk.Bag.Stones, bagRecipes = _walk.Bag.Recipes;
            _walk.FightEnded(won);
            int gained = won ? GrantExpNow() : 0;
            _forestEncounter = null;
            SaveForest();
            RefreshForest();
            _fMonster.enabled = false;
            if (won)
                ShowPopup(L("forest.win"), _forestMonster != null ? _forestMonster.portrait : null,
                    Join(LF("forest.win.rewards", _walk.ExpForWin(f), _walk.GoldForWin(f)), MatLine(_walk.LastWinStones, _walk.LastWinRecipes)),
                    LevelUpText(gained, _fhero.Level) ?? L(f.Tier >= ForestTier.Chief ? "forest.win.chest" : forestExpInstant ? "forest.win.exp" : "forest.win.bag"),
                    L("common.next"), null);
            else
            {
                int lostItems = bagItems - (_walk.Bag.ChestCount + _walk.Bag.StatCount), lostExp = bagExp - _walk.Bag.Exp, lostGold = bagGold - _walk.Bag.Gold;
                ShowPopup(L("forest.loss"), _forestMonster != null ? _forestMonster.portrait : null,
                    _walk.Rules.CheckpointPcts != null ? LF("forest.loss.checkpoint", Mathf.RoundToInt(_walk.Depth * 100f)) : LF("forest.loss.step", _walk.Step),
                    (lostExp > 0 ? LF("forest.loss.exp", lostExp, lostGold, lostItems) : LF("forest.loss.items", lostGold, lostItems)) +
                    (bagStones + bagRecipes > _walk.Bag.Stones + _walk.Bag.Recipes ? "\n" + LF("mat.loss", bagStones - _walk.Bag.Stones, bagRecipes - _walk.Bag.Recipes) : ""),
                    L("common.next"), null);
            }
        }

        // ------------------------------------------------------------ monsters

        /// <summary>The monster of a pending fight: the level table's id, else the old lists (seeded by walk seed + step, so the
        /// popup and the fight always agree, also after a reload).</summary>
        private MonsterDef ResolveMonster(ForestRoll f)
        {
            var def = forestTable != null ? forestTable.DefOf(f.MonsterId) : null;
            return def != null ? def : PickMonster(f.Tier, f.Step / (float)_walk.Rules.Steps, new System.Random(ForestWalk.SpinSeed(_forestSeed, 100000 + f.Step * 4 + (int)f.Tier)));
        }

        /// <summary>For tests / QA: the monster the pending fight will use (null when none).</summary>
        public MonsterDef ForestPendingMonster => _walk?.Pending != null ? (_forestMonster != null ? _forestMonster : ResolveMonster(_walk.Pending.Value)) : null;
        /// <summary>For tests / QA: the walk (step, pending, beaten ids, bag).</summary>
        public ForestWalk ForestWalkState => _walk;
        /// <summary>For tests / QA: the encounter of the forest fight being played (null outside one).</summary>
        public Encounter ForestEncounter => _forestEncounter;

        private MonsterDef PickMonster(ForestTier tier, float depth, System.Random rng)
        {
            var normals = new List<MonsterDef>(forestNormals ?? new MonsterDef[0]);
            normals.RemoveAll(m => m == null);
            if (normals.Count == 0 && map != null)
                foreach (var st in map.stages) if (st.monster != null && !normals.Contains(st.monster)) normals.Add(st.monster);
            MonsterDef boss = map != null ? map.boss.monster : null;
            MonsterDef[] pool;
            switch (tier)
            {
                case ForestTier.King: return forestKing != null ? forestKing : boss;
                case ForestTier.Chief: pool = forestChiefs; break;
                case ForestTier.Elite: pool = forestElites; break;
                default: pool = null; break;
            }
            var list = new List<MonsterDef>(pool ?? new MonsterDef[0]);
            list.RemoveAll(m => m == null);
            if (list.Count > 0) return list[rng.Next(list.Count)];
            if (tier == ForestTier.Chief && boss != null) return boss;
            if (normals.Count == 0) return boss;
            // normal (and elite fallback): the third of the list for this depth (edge / middle / deep forest)
            int zone = Mathf.Clamp((int)(depth * 3f), 0, 2);
            int from = normals.Count * zone / 3, to = Mathf.Max(from + 1, normals.Count * (zone + 1) / 3);
            return normals[rng.Next(from, Mathf.Min(to, normals.Count))];
        }

        private string MonsterTitle(MonsterDef m, ForestTier tier) =>
            m == null ? L($"forest.tier.{(int)tier}") : L("monster." + m.name, string.IsNullOrEmpty(m.title) ? m.name : m.title);

        // ------------------------------------------------------------ view

        private void RefreshForest()
        {
            if (_walk == null) return;
            int pct = Mathf.RoundToInt(_walk.Depth * 100f);
            var prog = _forest.Find("Card/ProgTrack");
            if (prog != null && prog.gameObject.activeSelf)
            {
                // depth bar v2 (2026-12-04): glossy teal pill, % inside, glow at the tip
                _fDepth.text = L("forest.depth");
                var pf = prog.Find("Fill").GetComponent<Image>();
                SetPill(pf, _walk.Depth, false);
                prog.Find("Text/Label").GetComponent<Text>().text = $"{pct}%";
                var tip = prog.Find("Tip") as RectTransform;
                var pr = ((RectTransform)prog).rect;
                tip.anchoredPosition = new Vector2(2f + (pr.width - 4f) * Mathf.Clamp01(_walk.Depth) - 2f, -pr.height / 2f);
                tip.gameObject.SetActive(_walk.Depth > 0f);
            }
            else
            {
                _fDepth.text = LF("forest.depth.value", pct);
                var fill = _forest.Find("Card/BarFill").GetComponent<Image>();
                fill.fillAmount = _walk.Depth;
                var bar = SlotFiveLayout.ForestBar;
                _fHeroMark.rectTransform.anchoredPosition = new Vector2(bar.x + bar.width * _walk.Depth, -bar.center.y);
            }
            _fSpins.text = _walk.Rules.UnlimitedSpins ? "" : LF("forest.spins", _walk.SpinsLeft, _walk.Rules.SpinsPerDay);
            var b = _walk.Bag;
            _fBag.text = LF("forest.bag", b.Exp, b.Gold, b.StatCount, b.ChestCount, b.Stones, b.Recipes);
            _fChipLv.text = $"Lv{_fhero.Level}";
            var wallet = _forest.Find("Wallet/Text");
            if (wallet != null && _meta != null) wallet.GetComponent<Text>().text = MetaText.Wallet(_meta.Wallet);
            if (HomeHudOn)
            {
                RefreshHomeExp(_fhero.Exp, _fhero.ExpToNext);
                RefreshHomeWallet();
            }
            else
            {
                _fChipExp.text = $"EXP {_fhero.Exp}/{_fhero.ExpToNext}";
                var er = _fExpFill.rectTransform;
                er.sizeDelta = new Vector2(150f * Mathf.Clamp01(_fhero.Exp / (float)_fhero.ExpToNext), er.sizeDelta.y);
            }
            _fSpinBtn.interactable = !ForestSpinning;
            if (_homeSettingsButton != null) _homeSettingsButton.interactable = !ForestSpinning;
            if (MetaBound) RefreshTabs();       // spinning locks the tab bar
        }

        private bool PopupOpen => _fPopup != null && _fPopup.gameObject.activeSelf;

        /// <summary>Edit time (EnsureSettingsUi) or an old scene at Play: makes Forest/Popup/Story when missing, so it sits in
        /// the Hierarchy (bound by name in BindForestStory, hand edits kept); a story still at the old place (over the band)
        /// moves down to SlotFiveLayout.ForestStory. Returns objects made / moved.</summary>
        private int EnsureForestStory(Transform forest)
        {
            var popup = forest != null ? forest.Find("Popup") as RectTransform : null;
            if (popup == null) return 0;
            var story = popup.Find(ForestStoryName);
            if (story == null) { BuildForestStory(popup); return 1; }
            int n = 0;
            if (MoveIfAt(story, SlotFiveLayout.ForestStoryOld, SlotFiveLayout.ForestStory) || MoveIfAt(story, SlotFiveLayout.ForestStoryV1, SlotFiveLayout.ForestStory))
            {
                // taller box (item 3): the rim's Border / Paper / Rule follow when they still have the old size
                float w = SlotFiveLayout.ForestStory.width, h0 = SlotFiveLayout.ForestStoryV1.height, h = SlotFiveLayout.ForestStory.height;
                if (story.Find("Border") is Transform b) MoveIfAt(b, new Rect(3, 3, w - 6, h0 - 6), new Rect(3, 3, w - 6, h - 6));
                if (story.Find("Paper") is Transform p) MoveIfAt(p, new Rect(4, 4, w - 8, h0 - 8), new Rect(4, 4, w - 8, h - 8));
                if (story.Find("Rule") is Transform r) MoveIfAt(r, SlotFiveLayout.ForestStoryRuleV1, SlotFiveLayout.ForestStoryRuleV2);
                n++;
            }
            if (story.Find("Combo") == null) { MakeStoryCombo(story); n++; }
            return n;
        }

        /// <summary>Bag line (plan item 4: + stones / recipes): best fit so the longer line stays in its box. Once per scene.</summary>
        private int EnsureForestBagFit(Transform forest)
        {
            var t = forest != null ? forest.Find("Bag/Text/Label") : null;
            var tx = t != null ? t.GetComponent<Text>() : null;
            if (tx == null || tx.resizeTextForBestFit) return 0;
            tx.horizontalOverflow = HorizontalWrapMode.Wrap;
            tx.verticalOverflow = VerticalWrapMode.Truncate;
            tx.resizeTextForBestFit = true;
            tx.resizeTextMinSize = 10;
            tx.resizeTextMaxSize = tx.fontSize;
            return 1;
        }

        private static void MakeStoryCombo(Transform story)
        {
            var node = SlotFiveUi.Node("Combo", story);
            SlotFiveUi.Place(node, SlotFiveLayout.ForestStoryCombo);
            var t = SlotFiveUi.Label("Label", node, "", 12, SlotFiveColors.Hex(0x8A4B12), TextAnchor.MiddleLeft, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 10;
            t.resizeTextMaxSize = 12;
        }

        private static void BuildForestStory(RectTransform popup)
        {
            var rect = SlotFiveLayout.ForestStory;
            var rim = SlotFiveUi.Box(ForestStoryName, popup, rect, SlotFiveColors.Hex(0xE9C88D), SlotFiveUi.Rounded);
            rim.pixelsPerUnitMultiplier = 1.5f;
            rim.raycastTarget = true;
            var story = rim.rectTransform;
            var border = SlotFiveUi.Box("Border", story, new Rect(3, 3, rect.width - 6, rect.height - 6),
                SlotFiveColors.Hex(0xBF915E), SlotFiveUi.Rounded);
            border.pixelsPerUnitMultiplier = 1.7f;
            var paper = SlotFiveUi.Box("Paper", story, new Rect(4, 4, rect.width - 8, rect.height - 8),
                SlotFiveColors.Hex(0xF4E4C4), SlotFiveUi.Rounded);
            paper.pixelsPerUnitMultiplier = 1.8f;
            SlotFiveUi.Box("Rule", story, SlotFiveLayout.ForestStoryRule, SlotFiveColors.Hex(0xBF915E));

            var icon = SlotFiveUi.Box("Icon", story, SlotFiveLayout.ForestStoryIcon, Color.white);
            icon.preserveAspect = true;

            var ink = SlotFiveColors.Hex(0x432842);
            var body = SlotFiveUi.Node("StoryText", story);
            SlotFiveUi.Place(body, SlotFiveLayout.ForestStoryText);
            var text = SlotFiveUi.Label("Label", body, "", 18, ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = 18;
            var detail = SlotFiveUi.Node("Detail", story);
            SlotFiveUi.Place(detail, SlotFiveLayout.ForestStoryDetail);
            SlotFiveUi.Label("Label", detail, "", 13, ink, TextAnchor.MiddleLeft, FontStyle.Normal);

            SlotFiveUi.Button("sf-forest-story-confirm", story, SlotFiveLayout.ForestStoryPrimary,
                "", 16, SlotFiveColors.Hex(0x574167), SlotFiveColors.Hex(0xFFEFD6), out _, out _);
            var later = SlotFiveUi.Button("sf-forest-story-later", story, SlotFiveLayout.ForestStoryLater,
                "", 15, Color.clear, ink, out var laterLabel, out _);
            later.targetGraphic = laterLabel;
            MakeStoryCombo(story);
            story.gameObject.SetActive(false);
        }

        /// <summary>Play: finds the story by name under Popup and wires its buttons.</summary>
        private void BindForestStory()
        {
            _fStory = Need<RectTransform>(_fPopup, ForestStoryName);
            _fStoryIcon = Need<Image>(_fStory, "Icon");
            _fStoryText = Need<Text>(_fStory, "StoryText/Label");
            _fStoryDetail = Need<Text>(_fStory, "Detail/Label");
            _fStoryButtonLabel = Need<Text>(_fStory, "sf-forest-story-confirm/Label");
            _fStoryLater = Need<Button>(_fStory, "sf-forest-story-later");
            _fStoryLaterLabel = Need<Text>(_fStory, "sf-forest-story-later/Label");
            _fStoryCombo = Need<Text>(_fStory, "Combo/Label");
            Need<Button>(_fStory, "sf-forest-story-confirm").onClick.AddListener(ConfirmForestPopup);
            _fStoryLater.onClick.AddListener(HidePopup);
            _fEventArt = Need<Image>(_fBand, ForestEventArtName);
            _fEventArtBase = _fEventArt.rectTransform.anchoredPosition;
            _fEventArt.gameObject.SetActive(false);
            _fStory.gameObject.SetActive(false);
        }

        /// <summary>Edit time / old scene: Forest/Band/EventArt, the floating event icon (inactive until an event).</summary>
        private int EnsureForestEventArt(Transform forest)
        {
            var band = forest != null ? forest.Find("Band") : null;
            if (band == null || band.Find(ForestEventArtName) != null) return 0;
            var img = SlotFiveUi.Box(ForestEventArtName, band, SlotFiveLayout.ForestEventArt, Color.white, FArt(ForestEventHold.ExpIcon));
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.gameObject.SetActive(false);
            return 1;
        }

        // ------------------------------------------------------------ event art held until the story button

        /// <summary>Reels stopped: shows the floating event icon and the motes (held until Nhận / Mở rương when
        /// forestMoteHoldUntilConfirm). Returns true when motes were spawned.</summary>
        private bool BeginEventArt()
        {
            ReleaseEventArt();
            float now = Time.unscaledTime;
            if (forestMoteHoldUntilConfirm && _eventHold.Begin(_fRoll, now, forestMoteReplay) && _fEventArt != null)
            {
                var icon = FArt(ForestEventHold.IconName(_fRoll));
                _fEventArt.sprite = icon;
                _fEventArt.gameObject.SetActive(icon != null);
                _fEventArtFrom = now;
            }
            return PlayEventMotes();
        }

        private void TickEventArt()
        {
            if (!_eventHold.Holding) return;
            float now = Time.unscaledTime;
            if (_eventHold.ShouldReplay(now, forestMoteReplay)) PlayEventMotes();
            if (_fEventArt != null && _fEventArt.gameObject.activeSelf)
            {
                float t = now - _fEventArtFrom;
                float pop = Mathf.SmoothStep(0f, 1f, t / 0.25f);
                _fEventArt.rectTransform.anchoredPosition = _fEventArtBase + new Vector2(0f, forestEventArtBob * Mathf.Sin(t * forestEventArtBobHz * 2f * Mathf.PI));
                _fEventArt.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, pop);
                _fEventArt.color = new Color(1f, 1f, 1f, pop);
            }
        }

        /// <summary>Story button pressed / popup hidden / forest reset / fight: the held art goes at once.</summary>
        private void ReleaseEventArt()
        {
            _eventHold.Release();
            foreach (var m in _heldMotes) if (m != null) Destroy(m);
            _heldMotes.Clear();
            if (_fEventArt != null)
            {
                _fEventArt.rectTransform.anchoredPosition = _fEventArtBase;
                _fEventArt.gameObject.SetActive(false);
            }
        }

        private void ShowPopup(string title, Sprite icon, string line1, string line2, string button, Action then)
        {
            _fPopupTitle.text = title;
            _fPopupIcon.sprite = icon;
            _fPopupIcon.enabled = icon != null;
            _fPopupLine1.text = line1;
            _fPopupLine2.text = line2;
            _fPopupBtnLabel.text = button;
            ShowForestPopup(false, then);
        }

        private void ShowForestStory(Sprite icon, string story, string detail, string button, Action then = null, bool allowLater = false,
            string laterLabel = null, string combo = null)
        {
            if (_fStoryCombo != null) _fStoryCombo.text = combo ?? "";
            _fStoryIcon.sprite = icon;
            _fStoryIcon.enabled = icon != null;
            _fStoryText.text = story;
            _fStoryDetail.text = detail;
            _fStoryButtonLabel.text = button;
            _fStoryLaterLabel.text = laterLabel ?? L("common.later");
            _fStoryLater.gameObject.SetActive(allowLater);
            ShowForestPopup(true, then);
        }

        private void ShowForestPopup(bool story, Action then)
        {
            _fPopupWindow.gameObject.SetActive(!story);
            _fStory.gameObject.SetActive(story);
            _fPopup.GetComponent<Image>().color = story ? Color.clear : ForestPopupDim;
            _fPopupAction = then;
            _fPopup.gameObject.SetActive(true);
            _fPopup.SetAsLastSibling();
            if (MetaBound) RefreshTabs();       // the tab bar locks while a forest popup is up
        }

        private void ConfirmForestPopup()
        {
            if (!PopupOpen) return;
            var action = _fPopupAction;
            HidePopup();
            action?.Invoke();
        }

        private void HidePopup()
        {
            _fPopupAction = null;
            ReleaseEventArt();                  // event art goes with the story (Nhận / Mở rương / close), never by a timer
            if (_fPopup != null) _fPopup.gameObject.SetActive(false);
            if (MetaBound) RefreshTabs();
        }

        private string PickForestStory(string key)
        {
            var stories = StoryLines(key);
            if (stories == null || stories.Length == 0) return "";
            if (stories.Length == 1) return stories[0];
            if (!_lastForestStory.TryGetValue(key, out int last) || last >= stories.Length) last = -1;
            int index = _forestStoryRandom.Next(stories.Length - (last >= 0 ? 1 : 0));
            if (last >= 0 && index >= last) index++;
            _lastForestStory[key] = index;
            return stories[index];
        }

        private void ShowMonsterPopup(string combo = null)
        {
            var f = _walk.Pending.Value;
            if (_forestMonster == null) _forestMonster = ResolveMonster(f);
            ShowMonsterOnPath();
            var name = _forestMonster != null ? MonsterTitle(_forestMonster, f.Tier) : L("forest.monster.unknown");
            ShowForestStory(_forestMonster != null ? _forestMonster.portrait : null,
                string.Format(PickForestStory("story.monster"), name), $"Lv {f.Level} · {L($"forest.tier.{(int)f.Tier}")}",
                L("common.fight"), ForestFight, combo: combo);
        }

        private void ShowMonsterOnPath()
        {
            _fMonster.sprite = _forestMonster != null ? _forestMonster.portrait : null;
            _fMonster.enabled = _fMonster.sprite != null;
            _fMonsterIn = Time.unscaledTime;
        }

        private void ShowRollResult()
        {
            var r = _fRoll;
            int gained = GrantExpNow();         // EXP of the find or of a 2+1 odd EXP (forestExpInstant)
            if (forestExpInstant) SaveForest();
            RefreshForest();
            string combo = ComboLine(r);
            if (gained > 0 && r.Event != ForestEvent.Exp) combo = Join(combo, LevelUpText(gained, _fhero.Level));
            if (r.Calm)
            {
                ShowForestStory(HomeArt("Icon_Gold"), PickForestStory("story.calm"), LF("combo.calm.detail", r.BonusGold, r.Stones),
                    L("forest.story.claim"), combo: combo);
                return;
            }
            switch (r.Event)
            {
                case ForestEvent.Monster:
                    if (_forestMonster == null && _walk.Pending != null) _forestMonster = ResolveMonster(_walk.Pending.Value);
                    ShowMonsterPopup(combo);
                    break;
                case ForestEvent.Exp:
                {
                    var progress = LevelUpText(gained, _fhero.Level) ?? L(forestExpInstant ? "forest.exp.added" : "forest.bag.stored");
                    ShowForestStory(FArt("T_SF_Forest_Exp"), PickForestStory("story.exp"),
                        $"+{r.Exp + r.BonusExp} EXP · {progress}", L("forest.story.claim"), combo: combo);
                    break;
                }
                case ForestEvent.Stat:
                    ShowForestStory(FArt(StatArt[(int)r.Stat]), PickForestStory($"story.stat.{(int)r.Stat}"),
                        $"+{Mathf.Max(1, r.StatGain)} {L($"forest.stat.{(int)r.Stat}")} · {L("forest.bag.stored")}", L("forest.story.claim"), combo: combo);
                    break;
                case ForestEvent.Chest:
                {
                    var chest = L($"forest.chest.{(int)r.Chest}").ToLowerInvariant();
                    ShowForestStory(FArt(ChestClosed[(int)r.Chest]),
                        string.Format(PickForestStory("story.chest"), chest),
                        L("forest.chest.later"), L("forest.chest.open"), OpenFoundChest, allowLater: true, laterLabel: L("forest.story.claim"), combo: combo);
                    break;
                }
            }
        }

        /// <summary>"+3 Đá · +1 Công thức" from the language table; null when both are 0 (plan item 4).</summary>
        private string MatLine(int stones, int recipes) =>
            Join(stones > 0 ? Plural("mat.stones.plus", stones) : null, recipes > 0 ? Plural("mat.recipes.plus", recipes) : null);

        private static string Join(string a, string b) => string.IsNullOrEmpty(a) ? b : string.IsNullOrEmpty(b) ? a : a + " · " + b;
        private static string Num(float v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Story combo line (plan_2026-12-05_todo.md 3): pattern + its bonus, from the language table; null when combos are off.</summary>
        private string ComboLine(ForestRoll r)
        {
            if (r.Symbols == null || r.Pattern == ForestPattern.Single) return null;
            if (r.Calm) return L("combo.calm");
            string sym = L($"combo.sym.{(int)r.Event}");
            var c = forestCombo;
            if (r.Pattern == ForestPattern.Triple)
            {
                string line = LF("combo.triple", sym), bonus = null;
                bool king = r.Event == ForestEvent.Monster && r.Tier == ForestTier.King;
                switch (r.Event)
                {
                    case ForestEvent.Exp: bonus = LF("combo.bonus.exp", Num(c.tripleExpMult)); break;
                    case ForestEvent.Stat: bonus = LF("combo.bonus.stat", r.StatGain); break;
                    case ForestEvent.Chest:
                        if (c.tripleChestUp && _walk != null && _walk.ChestAt(r.Step / (float)Mathf.Max(1, _walk.Rules.Steps)) < ForestChest.Gold) bonus = L("combo.bonus.chest");
                        bonus = Join(bonus, MatLine(0, r.Recipes));
                        break;
                    case ForestEvent.Monster:
                        if (r.EliteUp) bonus = L("combo.bonus.elite");
                        else if (r.WinBonus) bonus = LF("combo.bonus.win", Num(c.tripleWinMult));
                        break;
                }
                return king ? line : Join(line, bonus);
            }
            string pair = LF("combo.pair", sym);
            if (r.Odd == ForestEvent.Exp && r.BonusExp > 0) return Join(pair, LF("combo.odd.exp", r.BonusExp));
            if (r.Odd == ForestEvent.Chest && r.BonusGold > 0) return Join(pair, LF("combo.odd.chest", r.BonusGold));
            return pair;
        }

        private void OpenFoundChest()
        {
            var chests = _walk.Bag.ChestList;
            // Roll appends this chest and the popup blocks the next roll until the choice is made.
            int index = chests.Count - 1;
            if (index < 0) return;
            var entry = chests[index];
            var reward = _meta.OpenChest(entry);
            chests.RemoveAt(index);
            SaveForest();
            RefreshForest();
            ShowReward(L("forest.chest.opened"), Join(L($"forest.chest.{(int)entry.Tier}"), MatLine(reward.Stones + reward.AutoSoldStones, reward.Recipes)),
                new List<ChestResult> { reward }, null, forestReward: true);
        }

        /// <summary>Stopped on a monster: the centre symbol becomes the empty tile with the met monster's portrait
        /// (child "Portrait", made on first use); spinning / other events hide it.</summary>
        /// <summary>Edit time (EnsureSettingsUi): the "Portrait" child of each reel's centre symbol sits in the Hierarchy.</summary>
        private int EnsureReelPortraits(Transform forest)
        {
            int n = 0;
            for (int r = 0; r < 3 && forest != null; r++)
            {
                var sym = forest.Find($"Slot/Reel{r}/Sym1");
                if (sym == null || sym.Find("Portrait") != null) continue;
                MakeReelPortrait(sym).gameObject.SetActive(false);
                n++;
            }
            return n;
        }

        private static Image MakeReelPortrait(Transform sym)
        {
            var p = SlotFiveUi.Node("Portrait", sym).gameObject.AddComponent<Image>();
            p.raycastTarget = false;
            p.preserveAspect = true;
            SlotFiveUi.Fill(p.rectTransform);
            // art lead 2026-12-04 "thu nhỏ quái trong icon": wide margin inside the tile
            p.rectTransform.offsetMin = new Vector2(17f, 15f);
            p.rectTransform.offsetMax = new Vector2(-17f, -19f);
            return p;
        }

        private void ShowReelPortrait(int reel, bool on)
        {
            var sym = _fReels[reel][1];
            if (sym == null) return;
            var t = sym.transform.Find("Portrait");
            var mon = on && _forestMonster != null ? _forestMonster.portrait : null;
            if (mon == null) { if (t != null) t.gameObject.SetActive(false); return; }
            Image p;
            p = t != null ? t.GetComponent<Image>() : MakeReelPortrait(sym.transform);
            p.sprite = mon;
            p.gameObject.SetActive(true);
            sym.sprite = FArt("T_SF_Forest_MonsterTile");
        }

        private Sprite SymbolSprite(ForestEvent e, ForestRoll? r = null)
        {
            if (r.HasValue && (e != r.Value.Event || r.Value.Calm)) r = null;   // odd / calm symbols: the plain icon
            if (r.HasValue && e == ForestEvent.Chest) return FArt(ChestClosed[(int)r.Value.Chest]);
            if (r.HasValue && e == ForestEvent.Stat) return FArt(StatArt[(int)r.Value.Stat]);
            return FArt(SymbolArt[(int)e]);
        }

        /// <summary>Lays out one reel: 4 symbols, row k at offset (k - 1) x pitch around the centre, shifted by off.</summary>
        private void LayoutReel(int reel, float off, bool final)
        {
            float pitch = SlotFiveLayout.ForestSymbolPitch, size = SlotFiveLayout.ForestSymbol;
            var rr = ((RectTransform)_fReels[reel][0].transform.parent).rect;     // the reel window (frame v2) or the old reel
            var c = new Vector2(rr.width / 2f, rr.height / 2f);
            for (int k = 0; k < 4; k++)
            {
                var img = _fReels[reel][k];
                float y = c.y + (k - 1) * pitch + off;
                SlotFiveUi.Center(img.rectTransform, new Vector2(c.x, y), new Vector2(size, size));
                img.color = final && k != 1 ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            }
        }

        private void ShowReels(bool spinning)
        {
            for (int r = 0; r < 3; r++)
            {
                var shown = _fReelShown[r];
                _fReels[r][0].sprite = SymbolSprite((ForestEvent)(((int)shown + 3) % 4));
                _fReels[r][1].sprite = SymbolSprite(shown, spinning ? (ForestRoll?)null : _fRoll);
                ShowReelPortrait(r, !spinning && shown == ForestEvent.Monster);
                _fReels[r][2].sprite = SymbolSprite((ForestEvent)(((int)shown + 1) % 4));
                _fReels[r][3].sprite = SymbolSprite((ForestEvent)(((int)shown + 2) % 4));
                LayoutReel(r, 0f, true);
            }
        }

        // ------------------------------------------------------------ tick (real time; the match is paused)

        private void TickForest()
        {
            if (!ForestOn || !HomeOpen || _walk == null) return;
            if (_tabs != null && _tabs.Selected != MetaTab.Home) return;     // TickForest only on the Home tab (ux-spec 12)
            float dt = Time.unscaledDeltaTime;
            if (_fHeroAnim != null) _fHeroAnim.Tick(dt * 1000f);

            TickEventArt();
            if (_fResultAt >= 0f && Time.unscaledTime >= _fResultAt)
            {
                _fResultAt = -1f;               // motes had their moment: now the popup (it may lock again)
                if (!_eventHold.Holding) FadeOutMotes();   // held art stays until the story button (plan 2026-12-05 2)
                RefreshForest();
                ShowRollResult();
            }
            if (ReelsTurning)
            {
                float t = (Time.unscaledTime - _fSpinStart) * 1000f;
                _fScrollU += forestScroll * dt;
                for (int r = 0; r < 3; r++)
                {
                    float stopAt = forestSpinMs + r * forestStopGapMs;
                    if (t < stopAt)
                    {
                        _fReelOffset[r] += 1400f * dt;              // px / s
                        float pitch = SlotFiveLayout.ForestSymbolPitch;
                        while (_fReelOffset[r] >= pitch)
                        {
                            _fReelOffset[r] -= pitch;
                            _fReelShown[r] = (ForestEvent)(((int)_fReelShown[r] + 3) % 4);
                            for (int k = 3; k > 0; k--) _fReels[r][k].sprite = _fReels[r][k - 1].sprite;
                            _fReels[r][0].sprite = SymbolSprite((ForestEvent)UnityEngine.Random.Range(0, 4));
                        }
                        LayoutReel(r, _fReelOffset[r], false);
                    }
                    else if (_fReelOffset[r] >= 0f)
                    {
                        _fReelOffset[r] = -1f;                       // stopped: snap to the result
                        var sym = _fRoll.SymbolAt(r);              // combos: this reel's own symbol (plan 2026-12-05 3)
                        _fReelShown[r] = sym;
                        _fReels[r][0].sprite = SymbolSprite((ForestEvent)UnityEngine.Random.Range(0, 4));
                        _fReels[r][1].sprite = SymbolSprite(sym, _fRoll);
                        ShowReelPortrait(r, sym == ForestEvent.Monster && _fRoll.Event == ForestEvent.Monster && !_fRoll.Calm);
                        _fReels[r][2].sprite = SymbolSprite((ForestEvent)UnityEngine.Random.Range(0, 4));
                        LayoutReel(r, 0f, true);
                    }
                }
                if (t >= forestSpinMs + 2 * forestStopGapMs + 250f)
                {
                    _fSpinStart = -1f;
                    for (int r = 0; r < 3; r++) _fReelOffset[r] = 0f;
                    if (_fHeroAnim != null) _fHeroAnim.Cut(_fHeroAnim.set.defaultClip);
                    if (BeginEventArt() && forestEventFxDelay > 0f) _fResultAt = Time.unscaledTime + forestEventFxDelay;
                    RefreshForest();
                    if (_fResultAt < 0f) ShowRollResult();
                }
            }
            if (_fLoop != null && _fLoop.texture != null)
            {
                float bandAspect = SlotFiveLayout.ForestBand.width / SlotFiveLayout.ForestBand.height;
                float texAspect = _fLoop.texture.width / (float)_fLoop.texture.height;
                float vh = SlotFiveLayout.ForestBandUvTop;
                _fLoop.uvRect = new Rect(_fScrollU, 0f, bandAspect * vh / texAspect, vh);
            }
            if (_fMonster.enabled)
            {
                float k = _fMonsterIn < 0f ? 1f : Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - _fMonsterIn) / 0.45f);
                var mr = SlotFiveLayout.ForestMonster;
                _fMonster.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(SlotFiveLayout.Width + mr.width, mr.center.x, k), -SlotFiveLayout.ForestPathY);
            }
        }

        /// <summary>EXP / stat roll: spawns its light motes on the path ahead of the hero (VfxLayer, drawn over the forest band
        /// by sortingOrder 60..64). Real-time speed (not the match's fast mode). Returns false when nothing was spawned.</summary>
        private bool PlayEventMotes()
        {
            int i = ForestMoteIndex(_fRoll);
            if (i < 0 || forestMotePrefabs == null || i >= forestMotePrefabs.Length || forestMotePrefabs[i] == null || _forestVfx == null) return false;
            var go = Instantiate(forestMotePrefabs[i], _forestVfx, false);
            go.transform.localPosition = ToVfx(forestMoteAt);
            go.transform.localRotation = Quaternion.identity;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.simulationSpeed = 1f;
                main.useUnscaledTime = true;
            }
            Destroy(go, forestMoteLife);        // each burst ends by itself; held art spawns a new one every forestMoteReplay
            if (_eventHold.Holding) { _heldMotes.RemoveAll(m => m == null); _heldMotes.Add(go); }
            LastForestMote = forestMotePrefabs[i].name;
            return true;
        }

        /// <summary>Result popup opening: the motes still alive stop emitting and play their tail forestMoteOutSpeed x faster.</summary>
        private void FadeOutMotes()
        {
            if (_forestVfx == null) return;
            foreach (var ps in _forestVfx.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.simulationSpeed = forestMoteOutSpeed;
                ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        /// <summary>Forest keys while Home is up. Returns true when handled.</summary>
        private void ForestKeys()
        {
            if (MetaKeys()) return;             // tabs, other screens, popups of the meta (SlotFiveGame.Meta.cs)
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                if (PopupOpen) ConfirmForestPopup();
                else ForestSpin();
            }
            if (Input.GetKeyDown(KeyCode.B) && !PopupOpen) ForestGoHome();     // NHẬN TÚI (ux-spec 5)
            if (!forestDevKeys || !Application.isEditor) return;
            if (Input.GetKeyDown(KeyCode.N)) { _walk.NewDay(); SaveForest(); RefreshForest(); }
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (Input.GetKeyDown(KeyCode.Delete) && !ctrl) { HidePopup(); ResetForest(); }     // forest only; Ctrl+Shift+Delete = meta (MetaKeys)
        }
    }
}
