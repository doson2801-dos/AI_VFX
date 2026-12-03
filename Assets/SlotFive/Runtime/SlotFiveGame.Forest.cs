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

        public static class ForestText
        {
            public const string Map = "Rừng Sương", Slot = "ĐI DẠO", Spin = "QUAY", Home = "VỀ NHÀ", Hero = "NHÂN VẬT";
            public const string Next = "TIẾP", Fight = "ĐÁNH", Close = "ĐÓNG", HeroName = "Kiếm Sĩ";
            public static readonly string[] Tier = { "Thường", "Tinh Anh", "Thủ Lĩnh", "Yêu Vương" };
            public static readonly string[] Meet = { "GẶP QUÁI!", "TINH ANH!", "THỦ LĨNH!", "YÊU VƯƠNG!" };
            public static readonly string[] Stat = { "Cường lực", "Thân pháp", "Thể lực" };
            public static readonly string[] Chest = { "Rương gỗ", "Rương bạc", "Rương vàng" };
            public static readonly string[] ChestTitle = { "RƯƠNG GỖ!", "RƯƠNG BẠC!", "RƯƠNG VÀNG!" };
            public static string Depth(int pct, int step, int steps) => $"Độ sâu {pct}%  ·  Bước {step} / {steps}";
            public static string Spins(int left, int max) => $"Lượt hôm nay: {left} / {max}";
        }

        [Header("Forest walk Home (2026-12-03, brief_forest_slot.md)")]
        [Tooltip("On: Home is the forest walk slot; off: the old stage card + CHƠI.")]
        public bool forestWalk = true;
        [Tooltip("Monsters by tier; empty = the map's stage monsters (normal / elite) and its boss (chief / king).")]
        public MonsterDef[] forestNormals = new MonsterDef[0], forestElites = new MonsterDef[0], forestChiefs = new MonsterDef[0];
        public MonsterDef forestKing;
        [Tooltip("Reel spin: time to the first stop and between stops (ms, real time).")]
        [Range(200f, 3000f)] public float forestSpinMs = 800f, forestStopGapMs = 260f;
        [Tooltip("Forest scroll speed while walking, texture widths per second.")]
        [Range(0f, 2f)] public float forestScroll = 0.35f;
        [Tooltip("Editor / test only: N refills today's spins, Delete resets the whole forest.")]
        public bool forestDevKeys = true;

        private ForestWalk _walk;
        private ForestHero _fhero;
        private readonly int[] _chestsOwned = new int[3];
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
        private Encounter _forestEncounter;
        private MonsterDef _forestMonster;
        private readonly Dictionary<string, Sprite> _fArt = new Dictionary<string, Sprite>();
        private static readonly string[] SymbolArt = { "T_SF_Forest_Monster", "T_SF_Forest_Exp", "T_SF_Forest_Stat", "T_SF_Chest_WoodClosed" };
        private static readonly string[] StatArt = { "T_SF_Forest_Strength", "T_SF_Forest_Agility", "T_SF_Forest_Vitality" };
        private static readonly string[] ChestClosed = { "T_SF_Chest_WoodClosed", "T_SF_Chest_SilverClosed", "T_SF_Chest_GoldClosed" };
        private static readonly string[] ChestOpen = { "T_SF_Chest_WoodOpen", "T_SF_Chest_SilverOpen", "T_SF_Chest_GoldOpen" };

        private bool ForestOn => forestWalk && _forest != null;
        private bool ForestSpinning => _fSpinStart >= 0f;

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
            if (!forestWalk || Stage == null || Stage.Find(ForestName) != null) return 0;
            BuildForest();
            _forest.gameObject.SetActive(false);
            return 1;
        }

        private void BindForest()
        {
            if (!forestWalk || !Application.isPlaying || Stage == null) return;
            EnsureForestUi();
            BindForestRefs();
            LoadForest();
            _forest.SetAsLastSibling();
            _settings.SetAsLastSibling();
            _forest.gameObject.SetActive(false);
        }

        private void BuildForest()
        {
            float W = SlotFiveLayout.Width, H = SlotFiveLayout.Height;
            var root = SlotFiveUi.Box(ForestName, Stage, new Rect(0, 0, W, H), SlotFiveColors.Bg);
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
            MakeButton("sf-forest-home", _forest, SlotFiveLayout.ForestHomeBtn, homeBtnSprite, ForestText.Home, 24);
            MakeButton("sf-forest-hero", _forest, SlotFiveLayout.ForestHeroBtn, replayBtnSprite, ForestText.Hero, 24);

            // popup (event result, monster met, home, hero sheet)
            var dim = SlotFiveUi.Box("Popup", _forest, new Rect(0, 0, W, H), new Color(0.03f, 0.01f, 0.08f, 0.62f));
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

        /// <summary>Finds the forest UI by name (Hierarchy may be hand edited) and wires the buttons.</summary>
        private void BindForestRefs()
        {
            _forest = Need<RectTransform>(Stage, ForestName);
            _fBand = Need<RectTransform>(_forest, "Band");
            _fLoop = Need<RawImage>(_fBand, "Loop");
            _fMonster = Need<Image>(_fBand, "Monster");
            _fHeroImg = Need<Image>(_fBand, "Hero");
            _fHeroAnim = _fHeroImg != null ? _fHeroImg.GetComponent<SpriteSheetAnimator>() : null;
            if (_fHeroAnim != null && _fHeroAnim.set != null) _fHeroAnim.ResetTo(_fHeroAnim.set.defaultClip);
            _fChipLv = Need<Text>(_forest, "HeroChip/Avatar/Lv/Label");
            _fExpFill = Need<Image>(_forest, "HeroChip/ExpFill");
            _fChipExp = Need<Text>(_forest, "HeroChip/Exp/Label");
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
            _fPopupTitle = Need<Text>(_fPopup, "Window/Title/Text/Label");
            _fPopupIcon = Need<Image>(_fPopup, "Window/Icon");
            _fPopupLine1 = Need<Text>(_fPopup, "Window/Line1/Label");
            _fPopupLine2 = Need<Text>(_fPopup, "Window/Line2/Label");
            _fPopupBtn = Need<Button>(_fPopup, "Window/sf-forest-popup");
            _fPopupBtnLabel = Need<Text>(_fPopup, "Window/sf-forest-popup/Label");
            _fSpinBtn.onClick.AddListener(ForestSpin);
            Need<Button>(_forest, "sf-forest-home").onClick.AddListener(ForestGoHome);
            Need<Button>(_forest, "sf-forest-hero").onClick.AddListener(ForestShowHero);
            _fPopupBtn.onClick.AddListener(() => { var a = _fPopupAction; HidePopup(); a?.Invoke(); });
            if (_fLoop.texture != null) _fLoop.texture.wrapMode = TextureWrapMode.Repeat;
            HidePopup();
            ShowReels(false);
        }

        // ------------------------------------------------------------ save / load

        private const string Pref = "SF.Forest.";

        private void LoadForest()
        {
            _walk = new ForestWalk(seed: Environment.TickCount);
            _fhero = new ForestHero { Level = Mathf.Max(1, heroLevel) };
            if (PlayerPrefs.HasKey(Pref + "step"))
            {
                _walk.Step = PlayerPrefs.GetInt(Pref + "step");
                _walk.SpinsLeft = PlayerPrefs.GetInt(Pref + "spins", _walk.Rules.SpinsPerDay);
                _walk.ChiefBeaten = PlayerPrefs.GetInt(Pref + "chief") != 0;
                _walk.Cleared = PlayerPrefs.GetInt(Pref + "cleared") != 0;
                _walk.Bag.Exp = PlayerPrefs.GetInt(Pref + "bagExp");
                for (int i = 0; i < 3; i++)
                {
                    _walk.Bag.Stats[i] = PlayerPrefs.GetInt(Pref + "bagStat" + i);
                    _walk.Bag.Chests[i] = PlayerPrefs.GetInt(Pref + "bagChest" + i);
                    _fhero.BonusStats[i] = PlayerPrefs.GetInt(Pref + "stat" + i);
                    _chestsOwned[i] = PlayerPrefs.GetInt(Pref + "chest" + i);
                }
                _fhero.Level = PlayerPrefs.GetInt(Pref + "lv", _fhero.Level);
                _fhero.Exp = PlayerPrefs.GetInt(Pref + "exp");
            }
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (PlayerPrefs.GetString(Pref + "day", "") != today)
            {
                _walk.NewDay();
                PlayerPrefs.SetString(Pref + "day", today);
            }
            heroLevel = _fhero.Level;
            SaveForest();
        }

        private void SaveForest()
        {
            if (_walk == null) return;
            PlayerPrefs.SetInt(Pref + "step", _walk.Step);
            PlayerPrefs.SetInt(Pref + "spins", _walk.SpinsLeft);
            PlayerPrefs.SetInt(Pref + "chief", _walk.ChiefBeaten ? 1 : 0);
            PlayerPrefs.SetInt(Pref + "cleared", _walk.Cleared ? 1 : 0);
            PlayerPrefs.SetInt(Pref + "bagExp", _walk.Bag.Exp);
            for (int i = 0; i < 3; i++)
            {
                PlayerPrefs.SetInt(Pref + "bagStat" + i, _walk.Bag.Stats[i]);
                PlayerPrefs.SetInt(Pref + "bagChest" + i, _walk.Bag.Chests[i]);
                PlayerPrefs.SetInt(Pref + "stat" + i, _fhero.BonusStats[i]);
                PlayerPrefs.SetInt(Pref + "chest" + i, _chestsOwned[i]);
            }
            PlayerPrefs.SetInt(Pref + "lv", _fhero.Level);
            PlayerPrefs.SetInt(Pref + "exp", _fhero.Exp);
            PlayerPrefs.Save();
        }

        /// <summary>Starts the forest over (dev key / tests): step 0, full spins, empty bag; the hero keeps its level.</summary>
        public void ResetForest()
        {
            foreach (var k in new[] { "step", "spins", "chief", "cleared", "bagExp", "bagStat0", "bagStat1", "bagStat2", "bagChest0", "bagChest1", "bagChest2" })
                PlayerPrefs.DeleteKey(Pref + k);
            _walk = new ForestWalk(seed: Environment.TickCount);
            _forestEncounter = null;
            SaveForest();
            RefreshForest();
        }

        // ------------------------------------------------------------ actions

        public void ForestSpin()
        {
            if (_walk == null || ForestSpinning || PopupOpen) return;
            if (_walk.Pending != null) { ShowMonsterPopup(); return; }
            if (_walk.Cleared) { ShowPopup("RỪNG SƯƠNG", FArt("T_SF_Chest_GoldOpen"), "Đã qua Rừng Sương!", "Yêu Vương đã bị đánh bại.", ForestText.Close, null); return; }
            if (_walk.SpinsLeft <= 0) { ShowPopup("HẾT LƯỢT", FArt("T_SF_Forest_Exp"), "Hết lượt hôm nay", "Quay lại vào ngày mai.\nVề nhà để nhận túi đi dạo.", ForestText.Close, null); return; }
            _fRoll = _walk.Roll();
            _forestMonster = null;
            SaveForest();
            _fSpinStart = Time.unscaledTime;
            _fMonster.enabled = false;
            if (_fHeroAnim != null) _fHeroAnim.Cut("run");
            ShowReels(true);
            RefreshForest();
        }

        public void ForestGoHome()
        {
            if (_walk == null || ForestSpinning || PopupOpen) return;
            var bag = _walk.Bag;
            if (bag.Empty) { ShowPopup(ForestText.Home, FArt("T_SF_Forest_Exp"), "Túi đang trống", "Đi dạo thêm để nhặt EXP, chỉ số và rương.", ForestText.Close, null); return; }
            string got = $"+{bag.Exp} EXP";
            for (int i = 0; i < 3; i++) if (bag.Stats[i] > 0) got += $"  ·  {ForestText.Stat[i]} +{bag.Stats[i]}";
            string chests = "";
            int best = -1;
            for (int i = 0; i < 3; i++)
                if (bag.Chests[i] > 0) { chests += (chests.Length > 0 ? ", " : "") + $"{ForestText.Chest[i]} x{bag.Chests[i]}"; best = i; _chestsOwned[i] += bag.Chests[i]; }
            int levels = _fhero.TakeHome(bag);
            bag.Clear();
            heroLevel = _fhero.Level;
            SaveForest();
            RefreshForest();
            string line2 = got + (chests.Length > 0 ? $"\n{chests} (trang bị: chưa làm)" : "") + (levels > 0 ? $"\nLên cấp! Lv {_fhero.Level}" : "");
            ShowPopup(ForestText.Home, best >= 0 ? FArt(ChestOpen[best]) : FArt("T_SF_Forest_Exp"), "Đã nhận túi đi dạo", line2, ForestText.Close, null);
        }

        public void ForestShowHero()
        {
            if (_walk == null || ForestSpinning || PopupOpen) return;
            string s = $"EXP {_fhero.Exp} / {_fhero.ExpToNext}\n";
            for (int i = 0; i < 3; i++) s += $"{ForestText.Stat[i]} {_fhero.StatTotal((ForestStat)i)}   ";
            s += $"\nĐiểm tự do: {_fhero.FreePoints} (chưa phân được)\nRương: gỗ {_chestsOwned[0]}, bạc {_chestsOwned[1]}, vàng {_chestsOwned[2]}";
            ShowPopup(ForestText.Hero, FArt("T_SF_Forest_Strength"), $"{ForestText.HeroName} Lv {_fhero.Level}", s, ForestText.Close, null);
        }

        private void ForestFight()
        {
            if (_walk?.Pending == null) return;
            var f = _walk.Pending.Value;
            _forestMonster = PickMonster(f.Tier, f.Step / (float)_walk.Rules.Steps);
            _forestEncounter = new Encounter(progression != null ? progression.rules : null, new HeroProfile(_fhero.Level),
                _forestMonster, f.Level, f.Tier >= ForestTier.Chief, MonsterTitle(_forestMonster, f.Tier));
            SetHome(false);
            Match.LoadEncounter(_forestEncounter);
        }

        /// <summary>Called when Home comes back after a forest fight.</summary>
        private void ForestFightEnded(bool won)
        {
            if (_walk?.Pending == null) return;
            var f = _walk.Pending.Value;
            int bagItems = _walk.Bag.ChestCount + _walk.Bag.StatCount, bagExp = _walk.Bag.Exp;
            _walk.FightEnded(won);
            _forestEncounter = null;
            SaveForest();
            RefreshForest();
            _fMonster.enabled = false;
            if (won)
                ShowPopup("THẮNG!", _forestMonster != null ? _forestMonster.portrait : null, $"+{_walk.ExpForWin(f.Tier)} EXP",
                    f.Tier >= ForestTier.Chief ? "Nhận thêm Rương vàng vào túi." : "Đã cho vào túi đi dạo.", ForestText.Next, null);
            else
            {
                int lostItems = bagItems - (_walk.Bag.ChestCount + _walk.Bag.StatCount), lostExp = bagExp - _walk.Bag.Exp;
                ShowPopup("THUA...", _forestMonster != null ? _forestMonster.portrait : null, $"Lùi về bước {_walk.Step}",
                    $"Mất {lostExp} EXP và {lostItems} món trong túi.", ForestText.Next, null);
            }
        }

        // ------------------------------------------------------------ monsters

        private MonsterDef PickMonster(ForestTier tier, float depth)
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
            if (list.Count > 0) return list[UnityEngine.Random.Range(0, list.Count)];
            if (tier == ForestTier.Chief && boss != null) return boss;
            if (normals.Count == 0) return boss;
            // normal (and elite fallback): the third of the list for this depth (edge / middle / deep forest)
            int zone = Mathf.Clamp((int)(depth * 3f), 0, 2);
            int from = normals.Count * zone / 3, to = Mathf.Max(from + 1, normals.Count * (zone + 1) / 3);
            return normals[UnityEngine.Random.Range(from, Mathf.Min(to, normals.Count))];
        }

        private static string MonsterTitle(MonsterDef m, ForestTier tier) =>
            m == null ? ForestText.Tier[(int)tier] : m.title.Length > 0 ? m.title : m.name;

        // ------------------------------------------------------------ view

        private void RefreshForest()
        {
            if (_walk == null) return;
            int pct = Mathf.RoundToInt(_walk.Depth * 100f);
            _fDepth.text = ForestText.Depth(pct, _walk.Step, _walk.Rules.Steps);
            var fill = _forest.Find("Card/BarFill").GetComponent<Image>();
            fill.fillAmount = _walk.Depth;
            var bar = SlotFiveLayout.ForestBar;
            _fHeroMark.rectTransform.anchoredPosition = new Vector2(bar.x + bar.width * _walk.Depth, -bar.center.y);
            _fSpins.text = ForestText.Spins(_walk.SpinsLeft, _walk.Rules.SpinsPerDay);
            var b = _walk.Bag;
            _fBag.text = $"Túi đi dạo:  EXP {b.Exp}  ·  Chỉ số +{b.StatCount}  ·  Rương {b.ChestCount}";
            _fChipLv.text = $"Lv{_fhero.Level}";
            _fChipExp.text = $"EXP {_fhero.Exp}/{_fhero.ExpToNext}";
            var er = _fExpFill.rectTransform;
            er.sizeDelta = new Vector2(150f * Mathf.Clamp01(_fhero.Exp / (float)_fhero.ExpToNext), er.sizeDelta.y);
            _fSpinBtn.interactable = !ForestSpinning;
        }

        private bool PopupOpen => _fPopup != null && _fPopup.gameObject.activeSelf;

        private void ShowPopup(string title, Sprite icon, string line1, string line2, string button, Action then)
        {
            _fPopupTitle.text = title;
            _fPopupIcon.sprite = icon;
            _fPopupIcon.enabled = icon != null;
            _fPopupLine1.text = line1;
            _fPopupLine2.text = line2;
            _fPopupBtnLabel.text = button;
            _fPopupAction = then;
            _fPopup.gameObject.SetActive(true);
            _fPopup.SetAsLastSibling();
        }

        private void HidePopup()
        {
            _fPopupAction = null;
            if (_fPopup != null) _fPopup.gameObject.SetActive(false);
        }

        private void ShowMonsterPopup()
        {
            var f = _walk.Pending.Value;
            if (_forestMonster == null) _forestMonster = PickMonster(f.Tier, f.Step / (float)_walk.Rules.Steps);
            ShowMonsterOnPath();
            ShowPopup(ForestText.Meet[(int)f.Tier], _forestMonster != null ? _forestMonster.portrait : null,
                MonsterTitle(_forestMonster, f.Tier), $"Lv {f.Level} · {ForestText.Tier[(int)f.Tier]}",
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
                    _forestMonster = PickMonster(r.Tier, r.Step / (float)_walk.Rules.Steps);
                    ShowMonsterPopup();
                    break;
                case ForestEvent.Exp:
                    ShowPopup("TÌM THẤY EXP!", FArt("T_SF_Forest_Exp"), $"+{r.Exp} EXP", "Đã cho vào túi đi dạo.", ForestText.Next, null);
                    break;
                case ForestEvent.Stat:
                    ShowPopup("TÌM THẤY CHỈ SỐ!", FArt(StatArt[(int)r.Stat]), $"{ForestText.Stat[(int)r.Stat]} +1", "Đã cho vào túi đi dạo.", ForestText.Next, null);
                    break;
                case ForestEvent.Chest:
                    ShowPopup(ForestText.ChestTitle[(int)r.Chest], FArt(ChestClosed[(int)r.Chest]), "Đã cho vào túi đi dạo", "Mở khi \"Về nhà\".", ForestText.Next, null);
                    break;
            }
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
            var c = new Vector2(SlotFiveLayout.ForestReelW / 2f, SlotFiveLayout.ForestReelH / 2f);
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
                _fReels[r][2].sprite = SymbolSprite((ForestEvent)(((int)shown + 1) % 4));
                _fReels[r][3].sprite = SymbolSprite((ForestEvent)(((int)shown + 2) % 4));
                LayoutReel(r, 0f, true);
            }
        }

        // ------------------------------------------------------------ tick (real time; the match is paused)

        private void TickForest()
        {
            if (!ForestOn || !HomeOpen || _walk == null) return;
            float dt = Time.unscaledDeltaTime;
            if (_fHeroAnim != null) _fHeroAnim.Tick(dt * 1000f);

            if (ForestSpinning)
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
                        _fReels[r][2].sprite = SymbolSprite((ForestEvent)UnityEngine.Random.Range(0, 4));
                        LayoutReel(r, 0f, true);
                    }
                }
                if (t >= forestSpinMs + 2 * forestStopGapMs + 250f)
                {
                    _fSpinStart = -1f;
                    for (int r = 0; r < 3; r++) _fReelOffset[r] = 0f;
                    if (_fHeroAnim != null) _fHeroAnim.Cut(_fHeroAnim.set.defaultClip);
                    RefreshForest();
                    ShowRollResult();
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

        /// <summary>Forest keys while Home is up. Returns true when handled.</summary>
        private void ForestKeys()
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                if (PopupOpen) { var a = _fPopupAction; HidePopup(); a?.Invoke(); }
                else ForestSpin();
            }
            if (!forestDevKeys || !Application.isEditor) return;
            if (Input.GetKeyDown(KeyCode.N)) { _walk.NewDay(); SaveForest(); RefreshForest(); }
            if (Input.GetKeyDown(KeyCode.Delete)) { HidePopup(); ResetForest(); }
        }
    }
}
