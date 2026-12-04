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
            public const string Map = "Rừng Sương", Slot = "ĐI DẠO", Spin = "QUAY", Home = MetaText.Claim;
            public const string Next = "TIẾP", Fight = "ĐÁNH", Close = "ĐÓNG", HeroName = "Kiếm Sĩ";
            public static readonly string[] Tier = { "Thường", "Tinh Anh", "Thủ Lĩnh", "Yêu Vương" };
            public static readonly string[] Stat = { "Cường lực", "Thân pháp", "Thể lực" };
            public static readonly string[] Chest = { "Rương gỗ", "Rương bạc", "Rương vàng" };
            public static readonly string[] MonsterStories =
            {
                "{0} bước ra khỏi màn sương, chặn đường bạn.",
                "{0} lù lù hiện ra ngay giữa lối mòn.",
                "{0} lao ra từ bụi cây, chắn ngang lối đi.",
                "{0} đã đứng đợi sau khúc ngoặt. Bạn rút kiếm."
            };
            public static readonly string[] ExpStories =
            {
                "Những đốm sáng trong sương tụ lại quanh bạn.",
                "Một dải sáng lướt qua tán cây rồi đậu trên vai bạn.",
                "Ánh sáng rơi từ kẽ lá, tan vào lòng bàn tay bạn.",
                "Bạn bước qua một khoảng rừng đầy đom đóm. Vài đốm sáng bay theo."
            };
            public static readonly string[][] StatStories =
            {
                new[]
                {
                    "Bạn chạm vào một dấu ấn bên gốc cây. Cánh tay bỗng khỏe hơn.",
                    "Hơi ấm từ một phiến đá lan vào tay. Bạn thấy chuôi kiếm nhẹ hơn.",
                    "Bạn đẩy một cành cây chắn lối và thấy tay mình khỏe hẳn.",
                    "Một luồng hơi ấm lướt qua vai. Bạn nắm kiếm chắc tay hơn."
                },
                new[]
                {
                    "Một luồng gió lướt qua màn sương. Bước chân bạn nhẹ hẳn.",
                    "Bạn lách qua những nhánh gai. Từng bước bỗng linh hoạt hơn.",
                    "Gió rừng lùa sau gót chân. Bạn bước nhẹ hơn trước.",
                    "Bạn nhảy qua một rễ cây và đáp xuống nhẹ tênh."
                },
                new[]
                {
                    "Bạn dừng lại bên một mạch suối. Sức lực dần trở về.",
                    "Một ngụm nước mát bên đường giúp bạn lấy lại sức.",
                    "Bạn nghỉ dưới tán cây. Nhịp thở chậm lại, người khỏe hẳn.",
                    "Đi qua một khoảng rừng mát rượi, bạn thấy mình bớt mệt."
                }
            };
            public static readonly string[] ChestStories =
            {
                "Bạn tìm thấy một chiếc {0} dưới lớp lá. Mở nó chứ?",
                "Một chiếc {0} nằm nép bên gốc cây. Bạn muốn mở thử không?",
                "Sau bụi dương xỉ có một chiếc {0}. Mở ra xem nhé?",
                "Bạn gạt lớp rêu và thấy một chiếc {0}. Mở nó ngay chứ?"
            };
            public const string DepthTitle = "ĐỘ SÂU";
            public static string Depth(int pct, int step, int steps) => $"Độ sâu {pct}%";   // art lead 2026-12-04: only the %
            public static string Spins(int left, int max) => $"Lượt hôm nay: {left} / {max}";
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
        [Tooltip("When the result popup opens, the motes still alive play their fade-out this many times faster (they draw over the canvas, so over the popup too).")]
        [Range(1f, 10f)] public float forestMoteOutSpeed = 4f;
        [Tooltip("Editor / test only: N refills today's spins, Delete resets the whole forest.")]
        public bool forestDevKeys = true;
        [Header("Meta: gear, stat training, shop (Docs/UI/slotfive-meta-tabs/ux-spec.md 11)")]
        [Tooltip("Gear / chest / salvage / combat points / training / shop numbers.")]
        public MetaRules metaRules = new MetaRules();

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
        private Text _fStoryText, _fStoryDetail, _fStoryButtonLabel;
        private Button _fStoryLater;
        private static readonly Color ForestPopupDim = new Color(0.03f, 0.01f, 0.08f, 0.62f);
        private static readonly Color ForestStoryDim = new Color(0.03f, 0.01f, 0.08f, 0.25f);
        private Encounter _forestEncounter;
        private MonsterDef _forestMonster;
        private readonly Dictionary<string, Sprite> _fArt = new Dictionary<string, Sprite>();
        private readonly System.Random _forestStoryRandom = new System.Random();
        private readonly Dictionary<string[], int> _lastForestStory = new Dictionary<string[], int>();
        private static readonly string[] SymbolArt = { "T_SF_Forest_Monster", "T_SF_Forest_Exp", "T_SF_Forest_Stat", "T_SF_Chest_WoodClosed" };
        private static readonly string[] StatArt = { "T_SF_Forest_Strength", "T_SF_Forest_Agility", "T_SF_Forest_Vitality" };
        private static readonly string[] ChestClosed = { "T_SF_Chest_WoodClosed", "T_SF_Chest_SilverClosed", "T_SF_Chest_GoldClosed" };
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

        /// <summary>Index in forestMotePrefabs for a roll: Exp 0, stat 1 + stat (Str, Agi, Vit); -1 for monster / chest (no VFX).</summary>
        public static int ForestMoteIndex(ForestRoll r)
        {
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
            BuildForestStory();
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
            _meta = new MetaState(metaRules, _fhero, Environment.TickCount, n => { if (_walk != null) _walk.SpinsLeft += n; });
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
            foreach (var k in new[] { "step", "spins", "chief", "cleared", "bagExp", "bagGold", "bagStat0", "bagStat1", "bagStat2", "spun", "pending", "beaten" })
                PlayerPrefs.DeleteKey(Pref + k);
            PlayerPrefs.DeleteKey(MetaSave.BagChestsKey);   // bag only: the meta (gold, diamonds, gear, training) is kept (2026-12-03)
            _walk = NewWalk(ForestWalk.SpinSeed(_forestSeed, -1));   // next walk: new seed derived from the old one
            _forestEncounter = null;
            _forestMonster = null;
            _fResultAt = -1f;
            SaveForest();
            RefreshForest();
        }

        // ------------------------------------------------------------ actions

        public void ForestSpin()
        {
            if (_walk == null || ForestSpinning || PopupOpen) return;
            if (_walk.Pending != null) { ShowMonsterPopup(); return; }
            if (_walk.Cleared) { ShowPopup("RỪNG SƯƠNG", FArt("T_SF_Chest_GoldOpen"), "Đã qua Rừng Sương!", "Yêu Vương đã bị đánh bại.", ForestText.Close, null); return; }
            if (!_walk.Rules.UnlimitedSpins && _walk.SpinsLeft <= 0) { ShowPopup("HẾT LƯỢT", FArt("T_SF_Forest_Exp"), "Hết lượt hôm nay", "Quay lại vào ngày mai.\nBấm NHẬN TÚI để nhận túi đi dạo.", ForestText.Close, null); return; }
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
            if (bag.Empty) { ShowPopup(ForestText.Home, FArt("T_SF_Forest_Exp"), "Túi đang trống", "Đi dạo thêm để nhặt EXP, vàng, chỉ số và rương.", ForestText.Close, null); return; }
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
            string head = $"EXP +{res.Exp}  ·  Vàng +{res.Gold} {MetaText.Sym(Currency.Gold)}";   // coin icon like the mockup
            int stats = res.Stats[0] + res.Stats[1] + res.Stats[2];
            if (stats > 0) head += $"  ·  Chỉ số +{stats}";
            if (res.LevelsGained > 0) head += $"\nLên cấp! Lv {_fhero.Level}";
            if (MetaBound)
                ShowReward(MetaText.RewardClaim, head, res.Chests, res.Chests.Count > 0 ? "Xem món mới ở tab Trang bị (chấm \"!\")." : null);
            else
                ShowPopup(ForestText.Home, best >= 0 ? FArt(ChestOpen[best]) : FArt("T_SF_Forest_Exp"), "Đã nhận túi đi dạo", head, ForestText.Close, null);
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

        private static string LevelUpText(int gained, int level) => gained > 0 ? $"Lên cấp! Lv {level}" : null;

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
            SetHome(false);
            Match.LoadEncounter(_forestEncounter, FreshBoardSeed());
        }

        /// <summary>Called when Home comes back after a forest fight.</summary>
        private void ForestFightEnded(bool won)
        {
            if (_walk?.Pending == null) return;
            var f = _walk.Pending.Value;
            int bagItems = _walk.Bag.ChestCount + _walk.Bag.StatCount, bagExp = _walk.Bag.Exp, bagGold = _walk.Bag.Gold;
            _walk.FightEnded(won);
            int gained = won ? GrantExpNow() : 0;
            _forestEncounter = null;
            SaveForest();
            RefreshForest();
            _fMonster.enabled = false;
            if (won)
                ShowPopup("THẮNG!", _forestMonster != null ? _forestMonster.portrait : null, $"+{_walk.ExpForWin(f.Tier)} EXP  ·  +{_walk.GoldForWin(f.Tier)} Vàng",
                    LevelUpText(gained, _fhero.Level) ?? (f.Tier >= ForestTier.Chief ? "Nhận thêm Rương vàng vào túi." : forestExpInstant ? "EXP đã cộng, vàng vào túi đi dạo." : "Đã cho vào túi đi dạo."),
                    ForestText.Next, null);
            else
            {
                int lostItems = bagItems - (_walk.Bag.ChestCount + _walk.Bag.StatCount), lostExp = bagExp - _walk.Bag.Exp, lostGold = bagGold - _walk.Bag.Gold;
                ShowPopup("THUA...", _forestMonster != null ? _forestMonster.portrait : null, _walk.Rules.CheckpointPcts != null ? $"Về mốc hồi sinh {Mathf.RoundToInt(_walk.Depth * 100f)}%" : $"Lùi về bước {_walk.Step}",
                    lostExp > 0 ? $"Mất {lostExp} EXP, {lostGold} vàng và {lostItems} món trong túi." : $"Mất {lostGold} vàng và {lostItems} món trong túi.", ForestText.Next, null);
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

        private static string MonsterTitle(MonsterDef m, ForestTier tier) =>
            m == null ? ForestText.Tier[(int)tier] : m.title.Length > 0 ? m.title : m.name;

        // ------------------------------------------------------------ view

        private void RefreshForest()
        {
            if (_walk == null) return;
            int pct = Mathf.RoundToInt(_walk.Depth * 100f);
            var prog = _forest.Find("Card/ProgTrack");
            if (prog != null && prog.gameObject.activeSelf)
            {
                // depth bar v2 (2026-12-04): glossy teal pill, % inside, glow at the tip
                _fDepth.text = ForestText.DepthTitle;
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
                _fDepth.text = ForestText.Depth(pct, _walk.Step, _walk.Rules.Steps);
                var fill = _forest.Find("Card/BarFill").GetComponent<Image>();
                fill.fillAmount = _walk.Depth;
                var bar = SlotFiveLayout.ForestBar;
                _fHeroMark.rectTransform.anchoredPosition = new Vector2(bar.x + bar.width * _walk.Depth, -bar.center.y);
            }
            _fSpins.text = _walk.Rules.UnlimitedSpins ? "" : ForestText.Spins(_walk.SpinsLeft, _walk.Rules.SpinsPerDay);
            var b = _walk.Bag;
            _fBag.text = $"Túi đi dạo: EXP {b.Exp} · Vàng {b.Gold} · Chỉ số +{b.StatCount} · Rương {b.ChestCount}";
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
            if (MetaBound) RefreshTabs();       // spinning locks the tab bar
        }

        private bool PopupOpen => _fPopup != null && _fPopup.gameObject.activeSelf;

        private void BuildForestStory()
        {
            _fStory = Frame("Story", _fPopup, SlotFiveLayout.ForestStory);
            _fStoryIcon = SlotFiveUi.Box("Icon", _fStory, SlotFiveLayout.ForestStoryIcon, Color.white);
            _fStoryIcon.preserveAspect = true;

            _fStoryText = Caption("StoryText", _fStory, SlotFiveLayout.ForestStoryText, "", 20, CaptionColor);
            _fStoryText.alignment = TextAnchor.MiddleLeft;
            _fStoryText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _fStoryText.verticalOverflow = VerticalWrapMode.Truncate;
            _fStoryText.resizeTextForBestFit = true;
            _fStoryText.resizeTextMinSize = 16;
            _fStoryText.resizeTextMaxSize = 20;
            _fStoryDetail = Caption("Detail", _fStory, SlotFiveLayout.ForestStoryDetail, "", 16, new Color(0.88f, 0.82f, 1f));
            _fStoryDetail.alignment = TextAnchor.MiddleLeft;

            _fStoryButtonLabel = MakeButton("sf-forest-story-confirm", _fStory, SlotFiveLayout.ForestStoryPrimary, playBtnSprite, ForestText.Next, 19);
            if (playBtnSprite != null && playCaptionDark)
            {
                _fStoryButtonLabel.color = new Color(0.27f, 0.11f, 0.04f);
                _fStoryButtonLabel.GetComponent<Outline>().effectColor = new Color(1f, 0.91f, 0.59f, 0.9f);
            }
            // Buttons found from the label up (inactive parents included); a missing one is logged, never stops Bind
            // (2026-12-04: an NRE here aborted BindForestRefs and Home never showed).
            var confirm = StoryButton(_fStoryButtonLabel, "sf-forest-story-confirm");
            if (confirm != null) confirm.onClick.AddListener(ConfirmForestPopup);
            var later = MakeButton("sf-forest-story-later", _fStory, SlotFiveLayout.ForestStoryLater, homeBtnSprite, "ĐỂ SAU", 18);
            _fStoryLater = StoryButton(later, "sf-forest-story-later");
            if (_fStoryLater != null) _fStoryLater.onClick.AddListener(HidePopup);
            _fStory.gameObject.SetActive(false);
        }

        private Button StoryButton(Text label, string name)
        {
            var b = label != null ? label.GetComponentInParent<Button>(true) : null;
            if (b == null && _fStory != null) { var t = _fStory.Find(name); if (t != null) b = t.GetComponent<Button>(); }
            if (b == null) Debug.LogWarning($"[SlotFive] Forest story: button '{name}' not found (label {(label != null ? label.name : "null")}).");
            return b;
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

        private void ShowForestStory(Sprite icon, string story, string detail, string button, Action then = null, bool allowLater = false)
        {
            _fStoryIcon.sprite = icon;
            _fStoryIcon.enabled = icon != null;
            _fStoryText.text = story;
            _fStoryDetail.text = detail;
            _fStoryButtonLabel.text = button;
            if (_fStoryLater != null) _fStoryLater.gameObject.SetActive(allowLater);
            ShowForestPopup(true, then);
        }

        private void ShowForestPopup(bool story, Action then)
        {
            _fPopupWindow.gameObject.SetActive(!story);
            _fStory.gameObject.SetActive(story);
            _fPopup.GetComponent<Image>().color = story ? ForestStoryDim : ForestPopupDim;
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
            if (_fPopup != null) _fPopup.gameObject.SetActive(false);
            if (MetaBound) RefreshTabs();
        }

        private string PickForestStory(string[] stories)
        {
            if (!_lastForestStory.TryGetValue(stories, out int last)) last = -1;
            int index = _forestStoryRandom.Next(stories.Length - (last >= 0 ? 1 : 0));
            if (last >= 0 && index >= last) index++;
            _lastForestStory[stories] = index;
            return stories[index];
        }

        private void ShowMonsterPopup()
        {
            var f = _walk.Pending.Value;
            if (_forestMonster == null) _forestMonster = ResolveMonster(f);
            ShowMonsterOnPath();
            var name = _forestMonster != null ? MonsterTitle(_forestMonster, f.Tier) : "Một con quái";
            ShowForestStory(_forestMonster != null ? _forestMonster.portrait : null,
                string.Format(PickForestStory(ForestText.MonsterStories), name), $"Lv {f.Level} · {ForestText.Tier[(int)f.Tier]}",
                ForestText.Fight, ForestFight);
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
            switch (r.Event)
            {
                case ForestEvent.Monster:
                    if (_forestMonster == null && _walk.Pending != null) _forestMonster = ResolveMonster(_walk.Pending.Value);
                    ShowMonsterPopup();
                    break;
                case ForestEvent.Exp:
                {
                    int gained = GrantExpNow();
                    if (forestExpInstant) { SaveForest(); RefreshForest(); }
                    var progress = LevelUpText(gained, _fhero.Level) ?? (forestExpInstant ? "Đã cộng" : "Trong túi đi dạo");
                    ShowForestStory(FArt("T_SF_Forest_Exp"), PickForestStory(ForestText.ExpStories),
                        $"+{r.Exp} EXP · {progress}", ForestText.Next);
                    break;
                }
                case ForestEvent.Stat:
                    ShowForestStory(FArt(StatArt[(int)r.Stat]), PickForestStory(ForestText.StatStories[(int)r.Stat]),
                        $"+1 {ForestText.Stat[(int)r.Stat]} · Trong túi đi dạo", ForestText.Next);
                    break;
                case ForestEvent.Chest:
                {
                    var chest = ForestText.Chest[(int)r.Chest].ToLowerInvariant();
                    ShowForestStory(FArt(ChestClosed[(int)r.Chest]),
                        string.Format(PickForestStory(ForestText.ChestStories), chest),
                        "Mở sau bằng NHẬN TÚI", "MỞ RƯƠNG", OpenFoundChest, allowLater: true);
                    break;
                }
            }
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
            ShowReward("ĐÃ MỞ RƯƠNG", ForestText.Chest[(int)entry.Tier], new List<ChestResult> { reward }, null);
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

            if (_fResultAt >= 0f && Time.unscaledTime >= _fResultAt)
            {
                _fResultAt = -1f;               // motes had their moment: now the popup (it may lock again)
                FadeOutMotes();                 // particles draw over the canvas: do not leave them on top of the popup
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
                        _fReelShown[r] = _fRoll.Event;
                        _fReels[r][0].sprite = SymbolSprite((ForestEvent)UnityEngine.Random.Range(0, 4));
                        _fReels[r][1].sprite = SymbolSprite(_fRoll.Event, _fRoll);
                        ShowReelPortrait(r, _fRoll.Event == ForestEvent.Monster);
                        _fReels[r][2].sprite = SymbolSprite((ForestEvent)UnityEngine.Random.Range(0, 4));
                        LayoutReel(r, 0f, true);
                    }
                }
                if (t >= forestSpinMs + 2 * forestStopGapMs + 250f)
                {
                    _fSpinStart = -1f;
                    for (int r = 0; r < 3; r++) _fReelOffset[r] = 0f;
                    if (_fHeroAnim != null) _fHeroAnim.Cut(_fHeroAnim.set.defaultClip);
                    if (PlayEventMotes() && forestEventFxDelay > 0f) _fResultAt = Time.unscaledTime + forestEventFxDelay;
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
            Destroy(go, forestMoteLife);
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
