using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>Every UI path of the meta tabs, relative to Stage/HomeRoot (the Home-only group, art lead 2026-12-03:
    /// the gameplay scene shows only gameplay UI, Home appears at play), used to build-check and bind by name.</summary>
    public static class MetaUiNames
    {
        public const string Equip = "MetaEquip", Upgrade = "MetaUpgrade", Shop = "MetaShop", Reward = "MetaReward", Tabs = "MetaTabs";
        public const string ForestWallet = "Forest/Wallet";
        public static readonly string[] TabButtons = { "sf-tab-equip", "sf-tab-home", "sf-tab-upgrade", "sf-tab-shop" };
        public static readonly string[] Slots = { "Slot_Weapon", "Slot_Hat", "Slot_Armor", "Slot_Boots", "Slot_Ring", "Slot_Jade" };
        public static readonly string[] Rows = { "Row_Strength", "Row_Agility", "Row_Vitality" };
        /// <summary>Chest cards / buttons: Wood, Silver, Gold (gold chest sold for diamonds, decision 2026-12-03).</summary>
        public static readonly string[] ChestCards = { "Card_ChestWood", "Card_ChestSilver", "Card_Gold" };
        public static readonly string[] ChestButtons = { "sf-shop-wood", "sf-shop-silver", "sf-shop-gold" };
        public const int Cells = 30;

        public static readonly string[] All = Make();

        private static string[] Make()
        {
            var l = new List<string>();
            void Screen(string s) { l.Add(s); l.Add(s + "/Title/Text"); l.Add(s + "/Wallet/Text"); }
            // tabs
            l.Add(Tabs);
            foreach (var t in TabButtons)
                foreach (var c in new[] { "", "/Icon", "/Label", "/Badge", "/Indicator" }) l.Add(Tabs + "/" + t + c);
            l.Add(Tabs + "/LockShade"); l.Add(Tabs + "/Toast"); l.Add(Tabs + "/Toast/Text");
            // equip
            string e = Equip;
            Screen(e);
            l.Add(e + "/HeroArt");
            foreach (var s in Slots) { l.Add(e + "/" + s); l.Add(e + "/" + s + "/Label"); }
            l.Add(e + "/StatCard"); for (int i = 0; i < 8; i++) l.Add(e + "/StatCard/S" + i);
            l.Add(e + "/BagHeader"); l.Add(e + "/BagHeader/Text"); l.Add(e + "/BagHeader/sf-sell-white");
            l.Add(e + "/Grid"); l.Add(e + "/Grid/Content"); l.Add(e + "/Grid/Content/Cursor");
            for (int i = 0; i < Cells; i++) { l.Add(e + "/Grid/Content/Cell" + i); l.Add(e + "/Grid/Content/Cell" + i + "/Label"); l.Add(e + "/Grid/Content/Cell" + i + "/New"); }
            l.Add(e + "/Empty");
            l.Add(e + "/DetailDim"); l.Add(e + "/DetailSheet");
            foreach (var c in new[] { "Title", "ColCurrent", "ColCurrent/Text", "ColNew", "ColNew/Text", "DeltaRow", "DeltaRow/Text", "sf-gear-equip", "sf-gear-sell", "sf-gear-close" })
                l.Add(e + "/DetailSheet/" + c);
            // gear level-up panel + stone / recipe chips (plan_2026-12-05_todo.md 5, SlotFiveGame.GearTier.cs)
            foreach (var c in new[] { "", "/Title", "/Level", "/Bar", "/Bar/Fill", "/Preview", "/CostHead", "/CardStone", "/CardRecipe", "/sf-gear-up", "/sf-gear-upmany", "/MaxBtn", "/MaxMsg" })
                l.Add(e + "/DetailSheet/Upgrade" + c);
            l.Add(e + "/BagHeader/Materials/ChipStone"); l.Add(e + "/BagHeader/Materials/ChipRecipe");
            // upgrade
            string u = Upgrade;
            Screen(u);
            l.Add(u + "/FreeCard"); l.Add(u + "/FreeCard/Text"); l.Add(u + "/Cursor");
            for (int i = 0; i < 3; i++)
                foreach (var c in new[] { "", "/Icon", "/Name", "/Detail", "/Effect", "/sf-stat-add-" + i, "/sf-stat-train-" + i })
                    l.Add(u + "/" + Rows[i] + c);
            l.Add(u + "/Preview"); for (int i = 0; i < 8; i++) l.Add(u + "/Preview/S" + i);
            l.Add(u + "/Hint");
            // shop
            string p = Shop;
            Screen(p);
            l.Add(p + "/Cursor");
            l.Add(p + "/Card_Daily"); l.Add(p + "/Card_Daily/Text"); l.Add(p + "/sf-shop-daily");
            l.Add(p + "/Card_Spins"); l.Add(p + "/Card_Spins/Text"); l.Add(p + "/sf-shop-spins");
            for (int i = 0; i < 3; i++) { l.Add(p + "/" + ChestCards[i]); l.Add(p + "/" + ChestCards[i] + "/Text"); l.Add(p + "/" + ChestButtons[i]); }
            l.Add(p + "/Note"); l.Add(p + "/Full");
            // reward popup
            l.Add(Reward); l.Add(Reward + "/Window"); l.Add(Reward + "/Title"); l.Add(Reward + "/List"); l.Add(Reward + "/sf-reward-close");
            l.Add(ForestWallet); l.Add(ForestWallet + "/Text");
            return l.ToArray();
        }
    }

    /// <summary>Every string of the meta screens (ux-spec 7). Localized 2026-12-05 (QA đợt C): each string reads its key
    /// "meta.*" from the language table (Resources/SlotFive/Language/{vi,en}.json) through Lookup, set by SlotFiveGame at Play;
    /// without it (edit time, tests) the Vietnamese text below is used.</summary>
    public static class MetaText
    {
        /// <summary>key -> text of the selected language, null when the key is missing. Play only (SlotFiveGame.Language.cs).</summary>
        public static Func<string, string> Lookup;
        public static string T(string key, string vi)
        {
            if (Lookup == null || !Application.isPlaying) return vi;
            return Lookup(key) ?? vi;
        }
        private static string[] A(string key, params string[] vi)
        {
            var r = new string[vi.Length];
            for (int i = 0; i < vi.Length; i++) r[i] = T(key + "." + i, vi[i]);
            return r;
        }

        public static string[] Tab => A("tab", "TRANG BỊ", "HOME", "NÂNG CẤP", "SHOP");
        public static readonly string[] TabIcon = { "Á", "", "↑", "B" };
        public static string Claim => T("forest.claim", "NHẬN TÚI");
        public static string[] Slot => A("meta.slot", "Vũ khí", "Mũ", "Áo", "Giày", "Nhẫn", "Ngọc bội");
        public static string[] Item => A("reward.slot", "Kiếm", "Mũ", "Áo", "Giày", "Nhẫn", "Ngọc bội");
        public static string[] Rarity => A("reward.rarity", "Trắng", "Lục", "Lam", "Tím", "Hoàng Kim");
        public static readonly string[] RarityHex = { "#6E6E6E", "#1F7A2A", "#1F5FC4", "#8230B0", "#B08A00" };
        public static readonly Color[] RarityColor =
        {
            new Color(0.74f, 0.74f, 0.74f), new Color(0.18f, 0.61f, 0.23f), new Color(0.18f, 0.47f, 0.91f),
            new Color(0.61f, 0.27f, 0.81f), new Color(1f, 0.835f, 0.29f),
        };
        public static string[] BaseStat => A("forest.stat", "Cường lực", "Thân pháp", "Thể lực");
        public static string[] Effect => A("meta.effect",
            "mỗi điểm: +1 Tấn công, +0,05% Chí mạng", "mỗi điểm: +0,10% Né tránh, +0,15% Chính xác", "mỗi điểm: +5 Sinh lực, +0,5 Phòng thủ");
        public static string EquipTitle => T("tab.0", "TRANG BỊ");
        public static string UpgradeTitle => T("tab.2", "NÂNG CẤP");
        public static string ShopTitle => T("tab.3", "SHOP");
        public static string EquipEmpty => T("meta.equip.empty", "Chưa có trang bị. Nhận túi ở Home để có đồ.");
        public static string EquipFull => T("meta.equip.full", "Túi đồ đầy");
        public static string SellWhite => T("meta.sell.white", "BÁN TRẮNG");
        public static string Wear => T("meta.wear", "MẶC");
        public static string Swap => T("meta.swap", "THAY");
        public static string TakeOff => T("meta.takeoff", "THÁO");
        public static string Close => T("common.close", "ĐÓNG");
        public static string Worn => T("meta.worn", "ĐANG MẶC");
        public static string ThisItem => T("meta.thisitem", "MÓN NÀY");
        public static string EmptySlot => T("meta.emptyslot", "(ô trống)");
        public static string RewardClaim => T("forest.bag.claimed", "ĐÃ NHẬN TÚI");
        public static string RewardDaily => T("meta.reward.daily", "QUÀ HẰNG NGÀY");
        public static string UpgradeAdd => T("meta.upgrade.add", "+ ĐIỂM");
        public static string Hint => T("meta.upgrade.hint", "Giá rèn = làm tròn 5 của 50 × 1,18^cấp (tối đa 20 cấp). Mỗi cấp +1 điểm chỉ số.");
        public static string ShopDaily => T("meta.shop.daily", "Quà hằng ngày: Rương gỗ");
        public static string ShopClaim => T("meta.shop.claim", "NHẬN");
        public static string ShopClaimed => T("meta.shop.claimed", "ĐÃ NHẬN");
        public static string ShopSoldout => T("meta.shop.soldout", "Hết lượt hôm nay");
        public static string ShopSoldoutBtn => T("meta.shop.soldout.btn", "HẾT LƯỢT");
        public static string ShopNote => T("meta.shop.note", "Hàng làm mới lúc 0 giờ. Không dùng tiền thật.");
        public static string ShopFull => T("meta.shop.full", "Kho đầy: rương vẫn mở ngay, món dư tự bán ra vàng.");
        public static string Locked => T("meta.locked", "Thanh tab đang khoá");
        public static string New => T("reward.new", "MỚI");
        public static string[] Chest => A("forest.chest", "Rương gỗ", "Rương bạc", "Rương vàng");
        public static string[] StatCard => A("meta.statcard", "Cấp", "Sinh lực", "Nội lực", "Tấn công", "Phòng thủ", "Chí mạng", "Chính xác", "Né tránh");

        /// <summary>Currency mark (2026-12-04, Docs/UI/home-hud-art/notes.md): an invisible placeholder glyph that
        /// InlineIconText (on every Text under HomeRoot, EnsureCurrencyIcons) covers with the Gold / Diamond icon art.
        /// Was bold "$" / "KC" text. Rich text; MetaText.PlainSym for logs.</summary>
        public const string GoldHex = "#C08A00", DiamondHex = "#00A3BF";
        /// <summary>Inline icon of a currency: Gold, Diamond, upgrade Stone, upgrade Recipe (InlineIconText kinds = Currency values).</summary>
        public static string Sym(Currency c) => InlineIconText.Token(Mathf.Clamp((int)c, 0, InlineIconText.Marker.Length - 1));
        public static string PlainSym(Currency c) => c == Currency.Diamond ? "KC" : c == Currency.Stone ? "Da" : c == Currency.Recipe ? "CT" : "$";
        public static string Money(int n) => n.ToString("N0", CultureInfo.InvariantCulture);
        public static string Price(MetaPrice p) => $"{Money(p.Amount)} {Sym(p.Currency)}";
        public static string Wallet(MetaWallet w) => $"{Sym(Currency.Gold)} {Money(w.Gold)}\n{Sym(Currency.Diamond)} {Money(w.Diamond)}";
        public static string Dec(float v, int digits = 1) => Math.Round(v, digits).ToString("0." + new string('#', digits), CultureInfo.InvariantCulture).Replace(".", T("meta.decimal", ","));   // vi 7,2 / en 7.2
        /// <summary>Always one decimal ("22,0"), for the level-up preview of a whole stat.</summary>
        public static string Dec1(double v) => Math.Round(v, 1).ToString("0.0", CultureInfo.InvariantCulture).Replace(".", T("meta.decimal", ","));
        public static string Dots(GearRarity r) => new string('●', (int)r + 1);
        public static string Name(GearItem it) => string.Format(T("reward.item", "{0} {1} Lv{2}"), Item[(int)it.Slot], Rarity[(int)it.Rarity], it.Level);
        /// <summary>Rarity colours for the dark meta skin (Docs/UI/meta-tabs-art/notes.md 4: #6E6E6E White was not readable on purple).</summary>
        public static readonly string[] RarityHexDark = { "#E8E8F0", "#6EE07A", "#6FB4FF", "#D58CFF", "#FFD54A" };   // 5th: Hoàng Kim (gear-tier-art notes)
        public static string Colored(GearItem it, string s) => $"<color={RarityHexDark[(int)it.Rarity]}>{s}</color>";

        public static string Kind(GearStatKind k)
        {
            switch (k)
            {
                case GearStatKind.Strength: return T("forest.stat.0", "Cường lực");
                case GearStatKind.Agility: return T("forest.stat.1", "Thân pháp");
                case GearStatKind.Vitality: return T("forest.stat.2", "Thể lực");
                case GearStatKind.HpPct: case GearStatKind.Hp: return T("meta.statcard.1", "Sinh lực");
                case GearStatKind.AttackPct: case GearStatKind.Attack: return T("meta.statcard.3", "Tấn công");
                case GearStatKind.CritPct: return T("meta.statcard.5", "Chí mạng");
                case GearStatKind.AccuracyPct: return T("meta.statcard.6", "Chính xác");
                case GearStatKind.DodgePct: return T("meta.statcard.7", "Né tránh");
                case GearStatKind.Armor: return T("meta.statcard.4", "Phòng thủ");
                default: return T("meta.statcard.2", "Nội lực");
            }
        }

        /// <summary>Value of a line without its name: "18" or "1,3%".</summary>
        public static string Val(GearLine l) => GearFactory.IsWhole(l.Kind) ? Math.Round(l.Value).ToString(CultureInfo.InvariantCulture) : Dec(l.Value) + "%";
        public static string Line(GearLine l) => GearFactory.IsWhole(l.Kind) ? $"{Kind(l.Kind)} +{Math.Round(l.Value)}" : $"{Kind(l.Kind)} +{Dec(l.Value)}%";
    }

    /// <summary>
    /// Meta tabs UI (2026-12-03, Docs/UI/slotfive-meta-tabs/ux-spec.md 3-7, 12, demo/wireframe.html): bottom tab bar
    /// (Equip / Home / Upgrade / Shop), the 3 screens and the MetaReward popup, as gray wireframe blocks + Text. Built
    /// into the Hierarchy by EnsureMetaUi (only what is missing), bound by name at play (BindMeta). The view keeps no game
    /// state: every button calls MetaState then redraws from it.
    /// </summary>
    public sealed partial class SlotFiveGame
    {
        private static readonly Color WfScreen = SlotFiveColors.Hex(0xC4C4C4), WfBlock = SlotFiveColors.Hex(0xE4E4E4),
            WfDark = SlotFiveColors.Hex(0x9A9A9A), WfText = SlotFiveColors.Hex(0x222222), WfButton = SlotFiveColors.Hex(0xF2F2F2),
            WfTab = SlotFiveColors.Hex(0x4A4A4A), WfTabOn = SlotFiveColors.Hex(0x8A8A8A), WfTabText = SlotFiveColors.Hex(0xCFCFCF),
            WfSheet = SlotFiveColors.Hex(0xD8D8D8), WfCol = SlotFiveColors.Hex(0xEEEEEE), WfGrid = SlotFiveColors.Hex(0xBDBDBD),
            WfCell = SlotFiveColors.Hex(0xDCDCDC), WfCursor = SlotFiveColors.Hex(0x222222), WfDim = new Color(0f, 0f, 0f, 0.5f);

        private TabBarModel _tabs;
        private readonly Dictionary<string, Transform> _mUi = new Dictionary<string, Transform>();
        private int _mCursor, _mRow, _mCard;
        private int _detailId = -1;
        private bool _detailWorn;
        private float _toastUntil = -1f;
        private bool _lastLocked;

        /// <summary>Tab bar state (null until bound in Play).</summary>
        public TabBarModel Tabs => _tabs;
        public bool DetailOpen => _detailId >= 0;
        public bool RewardOpen => _mUi.Count > 0 && MU(MetaUiNames.Reward).gameObject.activeSelf;
        /// <summary>Last text shown in the MetaReward popup (tests / QA).</summary>
        public string RewardText { get; private set; } = "";

        // ------------------------------------------------------------ build (edit time / first play)

        private static Image WBox(string name, Transform parent, Rect r, Color c, bool raycast = false)
        {
            var img = SlotFiveUi.Box(name, parent, r, c);
            img.raycastTarget = raycast;
            return img;
        }

        private static Text WText(string name, Transform parent, Rect r, string text, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool bold = false)
        {
            var t = SlotFiveUi.Label(name, parent, text, size, c, a, bold ? FontStyle.Bold : FontStyle.Normal);
            SlotFiveUi.Place(t.rectTransform, r);
            return t;
        }

        private static Button WButton(string name, Transform parent, Rect r, string caption, int size = 18)
        {
            var b = SlotFiveUi.Button(name, parent, r, caption, size, WfButton, WfText, out var label, out var img);
            img.sprite = null;                 // flat wireframe block, art lead swaps sprites later
            img.gameObject.AddComponent<Outline>().effectColor = SlotFiveColors.Hex(0x444444);
            label.supportRichText = true;
            label.lineSpacing = 0.9f;
            return b;
        }

        /// <summary>Selectable block (tap = select card / row) with a Text child "Text".</summary>
        private static Image WCard(string name, Transform parent, Rect r, string text, TextAnchor a = TextAnchor.MiddleLeft)
        {
            var img = WBox(name, parent, r, WfBlock, true);
            img.gameObject.AddComponent<Outline>().effectColor = SlotFiveColors.Hex(0x777777);
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            WText("Text", img.transform, new Rect(10, 6, r.width - 20, r.height - 12), text, 18, WfText, a);
            return img;
        }

        private static RectTransform WScreen(Transform stage, string name, Rect title, string titleText)
        {
            var root = WBox(name, stage, SlotFiveLayout.MetaScreen, WfScreen, true).rectTransform;
            var t = WBox("Title", root, title, WfDark);
            WText("Text", t.transform, new Rect(0, 0, title.width, title.height), titleText, 22, WfText, TextAnchor.MiddleCenter, true);
            var w = WBox("Wallet", root, SlotFiveLayout.MetaWallet, WfDark);
            WText("Text", w.transform, new Rect(8, 0, SlotFiveLayout.MetaWallet.width - 16, SlotFiveLayout.MetaWallet.height), "", 18, WfText, TextAnchor.MiddleRight, true);
            root.gameObject.SetActive(false);
            return root;
        }

        private static void WStatCard(string name, Transform parent, Rect r)
        {
            var card = WBox(name, parent, r, WfBlock);
            card.gameObject.AddComponent<Outline>().effectColor = SlotFiveColors.Hex(0x777777);
            for (int i = 0; i < 8; i++)
                WText("S" + i, card.transform, new Rect(12 + (i % 2) * 240, 4 + (i / 2) * 30, 228, 30), "", 18, WfText, TextAnchor.MiddleLeft);
        }

        /// <summary>Makes the missing meta UI under Stage and moves the Home bottom for the tab bar. Returns objects made / moved.</summary>
        private int EnsureMetaUi()
        {
            if (!forestWalk || Stage == null) return 0;
            int made = MoveHomeIntoRoot();
            var forest = HomeRootT.Find(ForestName);
            if (forest != null) made += EnsureForestBottom(forest);
            if (HomeRootT.Find(MetaUiNames.Equip) == null) { BuildMetaEquip(); made++; }
            if (HomeRootT.Find(MetaUiNames.Upgrade) == null) { BuildMetaUpgrade(); made++; }
            if (HomeRootT.Find(MetaUiNames.Shop) == null) { BuildMetaShop(); made++; }
            if (HomeRootT.Find(MetaUiNames.Reward) == null) { BuildMetaReward(); made++; }
            if (HomeRootT.Find(MetaUiNames.Tabs) == null) { BuildMetaTabs(); made++; }
            made += EnsureMetaLayoutFixes();
            made += ApplyMetaSkin();            // art skin (SlotFiveGame.MetaSkin.cs, 2026-12-04)
            made += EnsureMetaMaterials();      // upgrade stones / recipes balance (plan_2026-12-05_todo.md 4)
            made += EnsureGearTierUi();         // detail sheet v2 + NÂNG CẤP panel + stone / recipe chips (plan item 5, SlotFiveGame.GearTier.cs)
            OrderMetaSiblings();
            if (!Application.isPlaying) HomeRootT.gameObject.SetActive(false);    // saved off: Home appears at play
            return made;
        }

        /// <summary>MetaEquip/BagHeader/Materials: wireframe chip with the upgrade stone / recipe balance (text only; the
        /// icons come with the art of the upgrade screen, plan item 5). Made when missing, hand edits kept.</summary>
        public const string MetaMaterialsName = "BagHeader/Materials";

        private int EnsureMetaMaterials()
        {
            var header = HomeRootT.Find(MetaUiNames.Equip + "/BagHeader");
            if (header == null || header.Find("Materials") != null) return 0;
            var chip = SlotFiveUi.Box("Materials", header, SlotFiveLayout.MetaMaterials, new Color(0.16f, 0.08f, 0.28f, 0.92f), SlotFiveUi.Rounded);
            chip.raycastTarget = false;
            var t = SlotFiveUi.Label("Text", chip.transform, "", 14, SlotFiveColors.Hex(0xFFE7B0), TextAnchor.MiddleCenter, FontStyle.Bold);
            SlotFiveUi.Fill(t.rectTransform);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 10;
            t.resizeTextMaxSize = 14;
            return 1;
        }

        private void OrderMetaSiblings()
        {
            foreach (var n in new[] { ForestName, MetaUiNames.Equip, MetaUiNames.Upgrade, MetaUiNames.Shop, MetaUiNames.Reward, MetaUiNames.Tabs })
            {
                var t = HomeRootT.Find(n);
                if (t != null) t.SetAsLastSibling();
            }
        }

        /// <summary>Rect of a RectTransform in its parent's top-left, y-down space (any pivot, top-left anchor).</summary>
        private static Rect TopLeftRect(RectTransform rt) =>
            new Rect(rt.anchoredPosition.x - rt.pivot.x * rt.sizeDelta.x, -rt.anchoredPosition.y - (1f - rt.pivot.y) * rt.sizeDelta.y, rt.sizeDelta.x, rt.sizeDelta.y);

        private static bool MoveIfAt(Transform t, Rect old, Rect now)
        {
            var rt = t as RectTransform;
            if (rt == null) return false;
            var r = TopLeftRect(rt);
            if (Mathf.Abs(r.x - old.x) > 1f || Mathf.Abs(r.y - old.y) > 1f || Mathf.Abs(r.width - old.width) > 1f || Mathf.Abs(r.height - old.height) > 1f) return false;
            rt.sizeDelta = now.size;
            rt.anchoredPosition = new Vector2(now.x + rt.pivot.x * now.width, -(now.y + (1f - rt.pivot.y) * now.height));
            return true;
        }

        /// <summary>ux-spec 3.2: QUAY / NHẬN TÚI / lượt / túi move up (only when still at the old place), NHÂN VẬT goes, wallet chip added.</summary>
        private int EnsureForestBottom(Transform forest)
        {
            int n = 0;
            void Move(string path, Rect old, Rect now) { var t = forest.Find(path); if (t != null && MoveIfAt(t, old, now)) n++; }
            Move("Spins", SlotFiveLayout.ForestSpinsTextOld, SlotFiveLayout.ForestSpinsText);
            Move("sf-forest-spin", SlotFiveLayout.ForestSpinBtnOld, SlotFiveLayout.ForestSpinBtn);
            Move("Bag", SlotFiveLayout.ForestBagOld, SlotFiveLayout.ForestBag);
            Move("sf-forest-home", SlotFiveLayout.ForestHomeBtnOld, SlotFiveLayout.ForestHomeBtn);
            Move("sf-forest-spin", SlotFiveLayout.ForestSpinBtnV2, SlotFiveLayout.ForestSpinBtn);
            Move("sf-forest-home", SlotFiveLayout.ForestHomeBtnV2, SlotFiveLayout.ForestHomeBtn);
            var homeLabel = forest.Find("sf-forest-home/Label");
            if (homeLabel != null && homeLabel.GetComponent<Text>() != null && homeLabel.GetComponent<Text>().fontSize > 17) { homeLabel.GetComponent<Text>().fontSize = 17; n++; }
            var label = forest.Find("sf-forest-home/Label");
            if (label != null && label.GetComponent<Text>() != null && label.GetComponent<Text>().text != ForestText.Home)
            {
                var tx = label.GetComponent<Text>();
                tx.text = ForestText.Home;
                tx.fontSize = Mathf.Min(tx.fontSize, 22);
                n++;
            }
            var hero = forest.Find("sf-forest-hero");
            if (hero != null)
            {
                if (Application.isPlaying) hero.gameObject.SetActive(false);
                else DestroyImmediate(hero.gameObject);
                n++;
            }
            if (forest.Find("Wallet") == null)
            {
                var w = SlotFiveUi.Box("Wallet", forest, SlotFiveLayout.ForestWallet, new Color(0.16f, 0.08f, 0.28f, 0.92f), SlotFiveUi.Rounded);
                var tx = SlotFiveUi.Label("Text", w.transform, "", 18, new Color(1f, 0.92f, 0.6f), TextAnchor.MiddleCenter);
                tx.lineSpacing = 0.9f;
                var hc = forest.Find("HeroChip");
                if (hc != null) w.transform.SetSiblingIndex(hc.GetSiblingIndex() + 1);
                n++;
            }
            return n;
        }

        private void BuildMetaTabs()
        {
            var bar = WBox(MetaUiNames.Tabs, HomeRootT, SlotFiveLayout.MetaTabBar, SlotFiveColors.Hex(0x333333), true).rectTransform;
            for (int i = 0; i < 4; i++)
            {
                var r = SlotFiveLayout.MetaTab[i];
                var b = SlotFiveUi.Button(MetaUiNames.TabButtons[i], bar, r, MetaText.Tab[i], 16, WfTab, WfTabText, out var label, out var img);
                img.sprite = null;
                img.gameObject.AddComponent<Outline>().effectColor = SlotFiveColors.Hex(0x222222);
                SlotFiveUi.Place(label.rectTransform, new Rect(0, 40, r.width, 22));
                bool home = i == 1;
                var iconR = home ? new Rect(r.width / 2 - 28, 3, 56, 36) : new Rect(r.width / 2 - 18, 6, 36, 30);
                var icon = WBox("Icon", b.transform, iconR, SlotFiveColors.Hex(0x6C6C6C));
                icon.gameObject.AddComponent<Outline>().effectColor = SlotFiveColors.Hex(0xAAAAAA);
                if (home)
                {
                    icon.gameObject.AddComponent<RectMask2D>();
                    for (int k = 0; k < 2; k++)          // two crossed swords
                    {
                        var sw = WBox("Sword" + k, icon.transform, default, SlotFiveColors.Hex(0xEEEEEE));
                        SlotFiveUi.Center(sw.rectTransform, new Vector2(28, 18), new Vector2(5, 40));
                        sw.rectTransform.localEulerAngles = new Vector3(0, 0, k == 0 ? 45 : -45);
                    }
                }
                else WText("Glyph", icon.transform, new Rect(0, 0, iconR.width, iconR.height), MetaText.TabIcon[i], 18, SlotFiveColors.Hex(0xEEEEEE), TextAnchor.MiddleCenter, true);
                WBox("Indicator", b.transform, new Rect(0, 0, r.width, 6), Color.white);
                var badge = SlotFiveUi.Box("Badge", b.transform, new Rect(r.width - 26, 6, 16, 16), SlotFiveColors.Hex(0xE03030), SlotFiveUi.Circle);
                WText("Text", badge.transform, new Rect(0, 0, 16, 16), "!", 12, Color.white, TextAnchor.MiddleCenter, true);
                badge.gameObject.SetActive(false);
            }
            var shade = WBox("LockShade", bar, new Rect(0, 0, 540, SlotFiveLayout.MetaTabHeight), new Color(0f, 0f, 0f, 0.55f), true);
            shade.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;   // tap = "đang khoá" toast
            shade.gameObject.SetActive(false);
            var toast = WBox("Toast", bar, SlotFiveLayout.MetaToast, SlotFiveColors.Hex(0x222222));
            WText("Text", toast.transform, new Rect(0, 0, SlotFiveLayout.MetaToast.width, SlotFiveLayout.MetaToast.height), "", 18, Color.white);
            toast.gameObject.SetActive(false);
        }

        private void BuildMetaEquip()
        {
            var root = WScreen(HomeRootT, MetaUiNames.Equip, SlotFiveLayout.MetaEquipTitle, MetaText.EquipTitle);
            var hero = WBox("HeroArt", root, SlotFiveLayout.MetaHeroArt, SlotFiveColors.Hex(0xD3D3D3));
            WText("Text", hero.transform, new Rect(0, 0, SlotFiveLayout.MetaHeroArt.width, SlotFiveLayout.MetaHeroArt.height), "HeroArt\n(hero đứng)", 18, SlotFiveColors.Hex(0x555555));
            for (int s = 0; s < 6; s++) WButton(MetaUiNames.Slots[s], root, SlotFiveLayout.MetaGearSlot[s], MetaText.Slot[s], 16);
            WStatCard("StatCard", root, SlotFiveLayout.MetaStatCard);
            var header = SlotFiveUi.Place(SlotFiveUi.Node("BagHeader", root), SlotFiveLayout.MetaBagHeader);
            WText("Text", header, new Rect(0, 0, 300, SlotFiveLayout.MetaBagHeader.height), "", 18, WfText, TextAnchor.MiddleLeft, true);
            // (BagHeader / sf-sell-white / Grid of older scenes are moved by EnsureMetaLayoutFixes)
            WButton("sf-sell-white", header, SlotFiveLayout.MetaSellWhite, MetaText.SellWhite, 18);
            var grid = WBox("Grid", root, SlotFiveLayout.MetaGrid, WfGrid, true);
            grid.gameObject.AddComponent<RectMask2D>();
            float pitch = SlotFiveLayout.MetaCellPitch, pad = SlotFiveLayout.MetaCellPad, cell = SlotFiveLayout.MetaCell;
            int rows = (MetaUiNames.Cells + SlotFiveLayout.MetaGridCols - 1) / SlotFiveLayout.MetaGridCols;
            var content = SlotFiveUi.Place(SlotFiveUi.Node("Content", grid.transform), new Rect(0, 0, SlotFiveLayout.MetaGrid.width, rows * pitch + pad * 2));
            WBox("Cursor", content, new Rect(pad - 4, pad - 4, cell + 8, cell + 8), WfCursor);
            for (int i = 0; i < MetaUiNames.Cells; i++)
            {
                int c = i % SlotFiveLayout.MetaGridCols, r = i / SlotFiveLayout.MetaGridCols;
                var b = WButton("Cell" + i, content, new Rect(pad + c * pitch, pad + r * pitch, cell, cell), "", 16);
                b.GetComponent<Image>().color = WfCell;
                var nw = WBox("New", b.transform, new Rect(0, 0, 38, 18), SlotFiveColors.Hex(0x222222));
                WText("Text", nw.transform, new Rect(0, 0, 38, 18), "MỚI", 12, Color.white, TextAnchor.MiddleCenter, true);
                nw.gameObject.SetActive(false);
            }
            var scroll = grid.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = grid.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            WText("Empty", root, new Rect(40, 640, 460, 60), MetaText.EquipEmpty, 18, WfText);
            // detail sheet (modal): dim + sheet
            var dim = WBox("DetailDim", root, SlotFiveLayout.MetaScreen, WfDim, true);
            dim.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;      // tap outside = close
            dim.gameObject.SetActive(false);
            var sheet = WBox("DetailSheet", root, SlotFiveLayout.MetaDetail, WfSheet, true);
            sheet.gameObject.AddComponent<Outline>().effectColor = SlotFiveColors.Hex(0x222222);
            WText("Title", sheet.transform, SlotFiveLayout.MetaDetailTitle, "", 22, WfText, TextAnchor.MiddleCenter, true).supportRichText = true;
            foreach (var (n, r) in new[] { ("ColCurrent", SlotFiveLayout.MetaColCurrent), ("ColNew", SlotFiveLayout.MetaColNew), ("DeltaRow", SlotFiveLayout.MetaDeltaRow) })
            {
                var col = WBox(n, sheet.transform, r, WfCol);
                col.gameObject.AddComponent<Outline>().effectColor = SlotFiveColors.Hex(0x888888);
                var tx = WText("Text", col.transform, new Rect(8, 6, r.width - 16, r.height - 12), "", 18, WfText, TextAnchor.UpperLeft);
                tx.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            WButton("sf-gear-equip", sheet.transform, SlotFiveLayout.MetaGearEquip, MetaText.Wear, 20);
            WButton("sf-gear-sell", sheet.transform, SlotFiveLayout.MetaGearSell, "BÁN", 20);
            WButton("sf-gear-close", sheet.transform, SlotFiveLayout.MetaGearClose, MetaText.Close, 20);
            sheet.gameObject.SetActive(false);
        }

        private void BuildMetaUpgrade()
        {
            var root = WScreen(HomeRootT, MetaUiNames.Upgrade, SlotFiveLayout.MetaUpgradeTitle, MetaText.UpgradeTitle);
            var free = WBox("FreeCard", root, SlotFiveLayout.MetaFreeCard, WfBlock);
            free.gameObject.AddComponent<Outline>().effectColor = SlotFiveColors.Hex(0x777777);
            WText("Text", free.transform, new Rect(12, 0, SlotFiveLayout.MetaFreeCard.width - 24, SlotFiveLayout.MetaFreeCard.height), "", 20, WfText, TextAnchor.MiddleLeft, true).supportRichText = true;
            WBox("Cursor", root, SlotFiveLayout.MetaStatRow(0), WfCursor);
            string[] art = { "T_SF_Forest_Strength", "T_SF_Forest_Agility", "T_SF_Forest_Vitality" };
            for (int i = 0; i < 3; i++)
            {
                var row = WCard(MetaUiNames.Rows[i], root, SlotFiveLayout.MetaStatRow(i), "");
                DestroyImmediate(row.transform.Find("Text").gameObject);
                var icon = WBox("Icon", row.transform, SlotFiveLayout.MetaRowIcon, WfDark);
                var sp = Resources.Load<Sprite>("SlotFive/Forest/" + art[i]);
                if (sp != null) { icon.sprite = sp; icon.color = Color.white; icon.preserveAspect = true; }
                WText("Name", row.transform, SlotFiveLayout.MetaRowName, "", 20, WfText, TextAnchor.MiddleLeft, true);
                var d = WText("Detail", row.transform, SlotFiveLayout.MetaRowDetail, "", 16, WfText, TextAnchor.UpperLeft);
                d.horizontalOverflow = HorizontalWrapMode.Wrap;
                WText("Effect", row.transform, SlotFiveLayout.MetaRowEffect, MetaText.Effect[i], 16, WfText, TextAnchor.UpperLeft).horizontalOverflow = HorizontalWrapMode.Wrap;
                WButton("sf-stat-add-" + i, row.transform, SlotFiveLayout.MetaRowAdd, MetaText.UpgradeAdd, 18);
                WButton("sf-stat-train-" + i, row.transform, SlotFiveLayout.MetaRowTrain, "", 17);
            }
            WStatCard("Preview", root, SlotFiveLayout.MetaPreview);
            var hint = WText("Hint", root, SlotFiveLayout.MetaHint, MetaText.Hint, 16, WfText, TextAnchor.MiddleLeft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void BuildMetaShop()
        {
            var root = WScreen(HomeRootT, MetaUiNames.Shop, SlotFiveLayout.MetaShopTitle, MetaText.ShopTitle);
            WBox("Cursor", root, SlotFiveLayout.MetaCardDaily, WfCursor);
            WCard("Card_Daily", root, SlotFiveLayout.MetaCardDaily, MetaText.ShopDaily);
            WButton("sf-shop-daily", root, SlotFiveLayout.MetaShopDaily, MetaText.ShopClaim, 20);
            WCard("Card_Spins", root, SlotFiveLayout.MetaCardSpins, "");
            WButton("sf-shop-spins", root, SlotFiveLayout.MetaShopSpins, "", 18);
            string[] closed = { "T_SF_Chest_WoodClosed", "T_SF_Chest_SilverClosed", "T_SF_Chest_GoldClosed" };
            for (int t = 0; t < 3; t++)
            {
                var r = SlotFiveLayout.MetaCardChest(t);
                var card = WCard(MetaUiNames.ChestCards[t], root, r, "", TextAnchor.UpperCenter);
                var tx = card.transform.Find("Text") as RectTransform;
                SlotFiveUi.Place(tx, new Rect(6, 6, r.width - 12, 130));
                var icon = WBox("Icon", card.transform, new Rect(r.width / 2 - 32, 34, 64, 64), WfDark);
                var sp = Resources.Load<Sprite>("SlotFive/Forest/" + closed[t]);
                if (sp != null) { icon.sprite = sp; icon.color = Color.white; icon.preserveAspect = true; }
                WButton(MetaUiNames.ChestButtons[t], root, SlotFiveLayout.MetaShopChest(t), "", 18);
            }
            WText("Note", root, SlotFiveLayout.MetaShopNote, MetaText.ShopNote, 18, WfText, TextAnchor.MiddleLeft);
            WText("Full", root, SlotFiveLayout.MetaShopFull, MetaText.ShopFull, 16, SlotFiveColors.Hex(0xB00020), TextAnchor.MiddleLeft).gameObject.SetActive(false);
        }

        private void BuildMetaReward()
        {
            var dim = WBox(MetaUiNames.Reward, HomeRootT, SlotFiveLayout.MetaScreen, WfDim, true);
            var win = WBox("Window", dim.transform, SlotFiveLayout.MetaRewardWindow, WfSheet, true);
            win.gameObject.AddComponent<Outline>().effectColor = SlotFiveColors.Hex(0x222222);
            WText("Title", dim.transform, SlotFiveLayout.MetaRewardTitle, "", 22, WfText, TextAnchor.MiddleCenter, true);
            var list = WText("List", dim.transform, SlotFiveLayout.MetaRewardList, "", 18, WfText, TextAnchor.UpperLeft);
            list.horizontalOverflow = HorizontalWrapMode.Wrap;
            list.lineSpacing = 1.1f;
            WButton("sf-reward-close", dim.transform, SlotFiveLayout.MetaRewardClose, MetaText.Close, 22);
            dim.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ bind (play)

        private Transform MU(string path)
        {
            if (_mUi.TryGetValue(path, out var t) && t != null) return t;
            t = HomeRootT != null ? HomeRootT.Find(path) : null;      // children not listed in MetaUiNames (button labels...)
            if (t != null) _mUi[path] = t;
            else Debug.LogError($"[SlotFive] UI thiếu '{path}' dưới Stage/HomeRoot. Chạy Slot Five → Build Meta UI (tabs).");
            return t;
        }
        private Text MT(string path) => MU(path)?.GetComponent<Text>();
        private Button MB(string path) => MU(path)?.GetComponent<Button>();
        private void OnClick(string path, UnityEngine.Events.UnityAction a) { var b = MB(path); if (b != null) b.onClick.AddListener(a); }

        private static readonly Color WfTextOff = SlotFiveColors.Hex(0x8C8C8C);

        /// <summary>Enables / disables a meta button with a clear off look (QA 2026-12-03): gray block (ColorBlock
        /// disabledColor) and gray caption (rich-text colours inside the caption stay, e.g. red "Thiếu").</summary>
        private void SetOn(string path, bool on)
        {
            var b = MB(path);
            if (b == null) return;
            b.interactable = on;
            if (b.transition == Selectable.Transition.None && b.name.StartsWith("sf-"))
            {
                // skin: role art when on, gray art when off (SlotFiveGame.MetaSkin.cs)
                var role = b.name == "sf-gear-equip" && _detailWorn ? BtnRole.Gold : RoleOf(b.name);
                SkinButton(b, role, on);
                return;
            }
            var label = b.transform.Find("Label");
            var t = label != null ? label.GetComponent<Text>() : null;
            if (t != null) t.color = on ? WfText : WfTextOff;
        }

        /// <summary>Off look of a wireframe button: block goes darker gray and half transparent.</summary>
        private static void StyleOff(Button b)
        {
            var c = b.colors;
            c.disabledColor = new Color(0.62f, 0.62f, 0.62f, 0.55f);
            b.colors = c;
        }

        /// <summary>Idempotent fixes on meta UI already in the scene (QA 2026-12-03): disabled colours, BÁN TRẮNG 44 px.
        /// Returns objects moved (style changes are not counted).</summary>
        private int EnsureMetaLayoutFixes()
        {
            int n = 0;
            foreach (var root in new[] { MetaUiNames.Equip, MetaUiNames.Upgrade, MetaUiNames.Shop, MetaUiNames.Reward })
            {
                var r = HomeRootT.Find(root);
                if (r == null) continue;
                foreach (var b in r.GetComponentsInChildren<Button>(true))
                    if (b.transition == Selectable.Transition.ColorTint && b.GetComponent<Outline>() != null) StyleOff(b);
            }
            var eq = HomeRootT.Find(MetaUiNames.Equip);
            if (eq != null)
            {
                if (eq.Find("BagHeader") is Transform h && MoveIfAt(h, SlotFiveLayout.MetaBagHeaderOld, SlotFiveLayout.MetaBagHeader)) n++;
                if (eq.Find("BagHeader/Text") is Transform ht && MoveIfAt(ht, new Rect(0, 0, 300, SlotFiveLayout.MetaBagHeaderOld.height), new Rect(0, 0, 300, SlotFiveLayout.MetaBagHeader.height))) n++;
                if (eq.Find("BagHeader/sf-sell-white") is Transform sw && MoveIfAt(sw, SlotFiveLayout.MetaSellWhiteOld, SlotFiveLayout.MetaSellWhite)) n++;
                if (eq.Find("Grid") is Transform g && MoveIfAt(g, SlotFiveLayout.MetaGridOld, SlotFiveLayout.MetaGrid)) n++;
            }
            return n;
        }

        private void BindMeta()
        {
            EnsureMetaUi();
            EnsureCurrencyIcons();              // inline Gold / Diamond icons (SlotFiveGame.HomeHud.cs)
            _mUi.Clear();
            foreach (var p in MetaUiNames.All)
            {
                var t = Need<Transform>(HomeRootT, p);
                if (t != null) _mUi[p] = t;
            }
            _tabs = new TabBarModel();
            string e = MetaUiNames.Equip, u = MetaUiNames.Upgrade, s = MetaUiNames.Shop;
            for (int i = 0; i < 4; i++) { var tab = (MetaTab)i; OnClick(MetaUiNames.Tabs + "/" + MetaUiNames.TabButtons[i], () => SelectTab(tab)); }
            OnClick(MetaUiNames.Tabs + "/LockShade", () => Toast(MetaText.Locked));
            for (int i = 0; i < 6; i++) { var slot = (GearSlot)i; OnClick(e + "/" + MetaUiNames.Slots[i], () => OpenDetailWorn(slot)); }
            for (int i = 0; i < MetaUiNames.Cells; i++) { int k = i; OnClick(e + "/Grid/Content/Cell" + i, () => OpenDetailCell(k)); }
            OnClick(e + "/BagHeader/sf-sell-white", SellWhite);
            OnClick(e + "/DetailDim", CloseDetail);
            OnClick(e + "/DetailSheet/sf-gear-equip", DetailEquip);
            OnClick(e + "/DetailSheet/sf-gear-sell", DetailSell);
            OnClick(e + "/DetailSheet/sf-gear-close", CloseDetail);
            OnClick(e + "/DetailSheet/Upgrade/sf-gear-up", () => DetailUpgrade(false));
            OnClick(e + "/DetailSheet/Upgrade/sf-gear-upmany", () => DetailUpgrade(true));
            for (int i = 0; i < 3; i++)
            {
                var st = (ForestStat)i; int k = i;
                OnClick(u + "/" + MetaUiNames.Rows[i], () => { _mRow = k; RefreshMeta(); });
                OnClick(u + "/" + MetaUiNames.Rows[i] + "/sf-stat-add-" + i, () => { _mRow = k; AddPoint(st); });
                OnClick(u + "/" + MetaUiNames.Rows[i] + "/sf-stat-train-" + i, () => { _mRow = k; Train(st); });
            }
            OnClick(s + "/Card_Daily", () => { _mCard = 0; RefreshMeta(); });
            OnClick(s + "/Card_Spins", () => { _mCard = 1; RefreshMeta(); });
            OnClick(s + "/sf-shop-daily", () => { _mCard = 0; ShopAct(0); });
            OnClick(s + "/sf-shop-spins", () => { _mCard = 1; ShopAct(1); });
            for (int t = 0; t < 3; t++)
            {
                int card = 2 + t;
                OnClick(s + "/" + MetaUiNames.ChestCards[t], () => { _mCard = card; RefreshMeta(); });
                OnClick(s + "/" + MetaUiNames.ChestButtons[t], () => { _mCard = card; ShopAct(card); });
            }
            OnClick(MetaUiNames.Reward + "/sf-reward-close", CloseReward);
            OrderMetaSiblings();
            MU(MetaUiNames.Reward).gameObject.SetActive(false);
            MU(e + "/DetailDim").gameObject.SetActive(false);
            MU(e + "/DetailSheet").gameObject.SetActive(false);
            MU(MetaUiNames.Tabs + "/Toast").gameObject.SetActive(false);
            ApplyMetaLanguage();
            ApplyMetaView();
        }

        // ------------------------------------------------------------ tabs / context

        private bool MetaBound => _tabs != null && _mUi.Count > 0;

        /// <summary>Lock rule (ux-spec 4): reels spinning, a forest popup, the detail sheet or the reward popup.</summary>
        private bool MetaLockedNow => ForestSpinning || PopupOpen || DetailOpen || RewardOpen;

        /// <summary>Selects a tab (refused while locked / hidden). Public for tests.</summary>
        public bool SelectTab(MetaTab tab)
        {
            if (!MetaBound) return false;
            _tabs.Locked = MetaLockedNow;
            if (!_tabs.TrySelect(tab))
            {
                if (_tabs.Visible) Toast(MetaText.Locked);
                return false;
            }
            ApplyMetaView();
            return true;
        }

        /// <summary>Shows the screen of the selected tab (Forest = Home) or nothing in a fight, then redraws.</summary>
        private void ApplyMetaView()
        {
            if (!MetaBound) return;
            bool home = HomeOpen;
            _tabs.Visible = home;
            var sel = _tabs.Selected;
            if (_forest != null) _forest.gameObject.SetActive(home && sel == MetaTab.Home);
            MU(MetaUiNames.Equip).gameObject.SetActive(home && sel == MetaTab.Equip);
            MU(MetaUiNames.Upgrade).gameObject.SetActive(home && sel == MetaTab.Upgrade);
            MU(MetaUiNames.Shop).gameObject.SetActive(home && sel == MetaTab.Shop);
            MU(MetaUiNames.Tabs).gameObject.SetActive(home);
            if (!home)
            {
                MU(MetaUiNames.Reward).gameObject.SetActive(false);
                CloseDetailSilent();
            }
            if (home && sel == MetaTab.Home) RefreshForest();
            RefreshMeta();
        }

        /// <summary>Called by SetHome: hidden in a fight; back at Home = tab Home (before the WIN / LOSS popup).</summary>
        private void MetaOnSetHome(bool open)
        {
            if (!MetaBound) return;
            if (open) _tabs.ForceHome();
            ApplyMetaView();
        }

        /// <summary>Each frame while Home is up: lock state, toast timer.</summary>
        private void TickMeta()
        {
            if (!MetaBound || !HomeOpen) return;
            bool locked = MetaLockedNow;
            if (locked != _lastLocked) { _lastLocked = locked; RefreshTabs(); }
            if (_toastUntil >= 0f && Time.unscaledTime >= _toastUntil)
            {
                _toastUntil = -1f;
                MU(MetaUiNames.Tabs + "/Toast").gameObject.SetActive(false);
            }
        }

        private void Toast(string msg)
        {
            if (!MetaBound) return;
            var t = MU(MetaUiNames.Tabs + "/Toast");
            t.gameObject.SetActive(true);
            MT(MetaUiNames.Tabs + "/Toast/Text").text = msg;
            _toastUntil = Time.unscaledTime + 1.2f;
        }

        // ------------------------------------------------------------ redraw

        private void RefreshMeta()
        {
            if (!MetaBound || _meta == null) return;
            RefreshTabs();
            string w = MetaText.Wallet(_meta.Wallet);
            foreach (var s in new[] { MetaUiNames.Equip, MetaUiNames.Upgrade, MetaUiNames.Shop }) MT(s + "/Wallet/Text").text = w;
            var fw = MT(MetaUiNames.ForestWallet + "/Text");
            if (fw != null) fw.text = w;
            RefreshHomeWallet();                // Home HUD v2 wallet chips (SlotFiveGame.HomeHud.cs)
            RefreshMetaWallets();               // meta screens wallet chips (SlotFiveGame.MetaSkin.cs)
            switch (_tabs.Selected)
            {
                case MetaTab.Equip: RefreshEquip(); break;
                case MetaTab.Upgrade: RefreshUpgrade(); break;
                case MetaTab.Shop: RefreshShop(); break;
            }
        }

        private void RefreshTabs()
        {
            if (!MetaBound || _meta == null) return;
            _tabs.Locked = MetaLockedNow;
            _tabs.SetBadge(MetaTab.Equip, _meta.HasNewItems);
            _tabs.SetBadge(MetaTab.Home, false);
            _tabs.SetBadge(MetaTab.Upgrade, _meta.CanUpgrade);
            _tabs.SetBadge(MetaTab.Shop, _meta.Shop.HasDailyGift);
            for (int i = 0; i < 4; i++)
            {
                string p = MetaUiNames.Tabs + "/" + MetaUiNames.TabButtons[i];
                bool on = (int)_tabs.Selected == i;
                if (MU(p).Find("Sel") != null) SetTabLook(i, on);
                else
                {
                    MU(p).GetComponent<Image>().color = on ? WfTabOn : WfTab;
                    MU(p + "/Indicator").gameObject.SetActive(on);
                    var lb = MT(p + "/Label");
                    lb.fontStyle = on ? FontStyle.Bold : FontStyle.Normal;
                    lb.color = on ? Color.white : WfTabText;
                }
                MT(p + "/Label").text = L($"tab.{i}", MetaText.Tab[i]);
                MU(p + "/Badge").gameObject.SetActive(_tabs.Badges[i]);
                MB(p).interactable = !_tabs.Locked;     // LockShade shows the locked state
            }
            MU(MetaUiNames.Tabs + "/LockShade").gameObject.SetActive(_tabs.Locked);
        }

        private void FillStatCard(string path)
        {
            var f = _meta.Preview(progression != null ? progression.rules : null, Match.MatchTuning);
            string[] v =
            {
                _fhero.Level.ToString(), f.maxHp.ToString(), f.maxMp.ToString(), f.attack.ToString(), f.armor.ToString(),
                MetaText.Dec(f.critPct) + "%", MetaText.Dec(f.accuracyPct) + "%", MetaText.Dec(f.dodgePct) + "%",
            };
            for (int i = 0; i < 8; i++) MT(path + "/S" + i).text = $"{MetaText.StatCard[i]}  <b><color=#FFFFFF>{v[i]}</color></b>";
        }

        private static string GearCell(GearItem it) =>
            $"<b>{MetaText.Item[(int)it.Slot]}</b>\n{MetaText.Colored(it, MetaText.Dots(it.Rarity))}\nLv{it.Level}";

        private static void Rarity(Transform t, GearItem it)
        {
            var o = t.GetComponent<Outline>();
            if (o == null) return;
            o.effectColor = it != null ? MetaText.RarityColor[(int)it.Rarity] : SlotFiveColors.Hex(0x444444);
            o.effectDistance = it != null ? new Vector2(3f, -3f) : new Vector2(1f, -1f);
        }

        private void RefreshEquip()
        {
            string e = MetaUiNames.Equip;
            for (int s = 0; s < 6; s++)
            {
                var it = _meta.Loadout.Worn[s];
                string p = e + "/" + MetaUiNames.Slots[s];
                MT(p + "/Label").text = it != null ? "" : MetaText.Slot[s];
                ShowSlot(MU(p), it, s);
            }
            FillStatCard(e + "/StatCard");
            var inv = _meta.Inventory;
            MT(e + "/BagHeader/Text").text = LF("meta.bag.header", $"<color={MkGoldHex}>{inv.Count} / {inv.Cap}</color>");
            var mats = MU(e + "/" + MetaMaterialsName);
            if (mats != null)
            {
                mats.Find("Text").GetComponent<Text>().text = LF("mat.balance", _meta.Stone, _meta.Recipe);
                var cs = mats.Find("ChipStone/Text"); if (cs != null) cs.GetComponent<Text>().text = MetaText.Money(_meta.Stone);
                var cr = mats.Find("ChipRecipe/Text"); if (cr != null) cr.GetComponent<Text>().text = MetaText.Money(_meta.Recipe);
            }
            SetOn(e + "/BagHeader/sf-sell-white", inv.Items.Exists(i => i.Rarity == GearRarity.White));
            _mCursor = Mathf.Clamp(_mCursor, 0, Mathf.Max(0, Mathf.Min(inv.Count, MetaUiNames.Cells) - 1));
            for (int i = 0; i < MetaUiNames.Cells; i++)
            {
                string p = e + "/Grid/Content/Cell" + i;
                var it = i < inv.Count ? inv.Items[i] : null;
                MT(p + "/Label").text = "";
                ShowSlot(MU(p), it);
                MB(p).interactable = it != null;
                MU(p + "/New").gameObject.SetActive(it != null && it.IsNew);
            }
            var cur = MU(e + "/Grid/Content/Cursor") as RectTransform;
            cur.gameObject.SetActive(inv.Count > 0);
            float pitch = SlotFiveLayout.MetaCellPitch, pad = SlotFiveLayout.MetaCellPad;
            // skin cursor: cell + 12 (cells sit 2 px right of the wireframe ones)
            SlotFiveUi.Place(cur, new Rect(pad - 6 + 2 + (_mCursor % 5) * pitch, pad - 6 + (_mCursor / 5) * pitch, SlotFiveLayout.MetaCell + 12, SlotFiveLayout.MetaCell + 12));
            MU(e + "/Empty").gameObject.SetActive(inv.Count == 0);
            RefreshDetail();
        }

        private string ColText(string head, GearItem it)
        {
            // head ("ĐANG MẶC" / "MÓN NÀY") is the column's Head text in the skin (SetCol)
            if (it == null) return $"<color={MkLabelHex}>{MetaText.EmptySlot}</color>";
            var sb = new StringBuilder();
            sb.Append(MetaText.Colored(it, $"<b>{MetaText.Name(it)}</b>\n{MetaText.Dots(it.Rarity)} " + LF("up.col.cap", MetaText.Rarity[(int)it.Rarity], _meta.LevelCap(it)))).Append('\n');
            sb.Append($"<b>{MetaText.Line(it.Main)}</b>");
            // QA đợt D: sub lines in one muted run (wraps), so 4 sub lines do not shrink the column's best-fit text
            if (it.Subs.Count > 0)
            {
                var subs = new List<string>();
                foreach (var l in it.Subs) subs.Add(MetaText.Line(l));
                sb.Append('\n').Append($"<color={MkLabelHex}>{string.Join(" · ", subs)}</color>");
            }
            return sb.ToString();
        }

        /// <summary>Stat changes, two per line (the v2 sheet's delta row is 84 px high, gear-tier-art mockup).</summary>
        private static string DeltaText(StatDelta d)
        {
            var parts = new List<string>();
            void Add(string name, float v, bool pct)
            {
                if (Mathf.Abs(v) < 0.05f) return;
                string n = pct ? MetaText.Dec(Mathf.Abs(v)) + "%" : Mathf.RoundToInt(Mathf.Abs(v)).ToString();
                parts.Add(v > 0 ? $"<color={MkUpHex}>▲ +{n} {name}</color>" : $"<color={MkDownHex}>▼ -{n} {name}</color>");
            }
            var sc = MetaText.StatCard;
            Add(sc[1], d.hp, false); Add(sc[3], d.attack, false); Add(sc[4], d.armor, false);
            Add(sc[5], d.critPct, true); Add(sc[6], d.accuracyPct, true); Add(sc[7], d.dodgePct, true); Add(sc[2], d.mp, false);
            if (parts.Count == 0) return MetaText.T("meta.delta.none", "Không đổi chỉ số trận");
            var sb = new StringBuilder();
            for (int i = 0; i < parts.Count; i++) sb.Append(parts[i]).Append(i % 2 == 0 && i + 1 < parts.Count ? "      " : "\n");
            return sb.ToString();
        }

        /// <summary>The compare row of the open detail sheet (null when closed).</summary>
        public StatDelta? DetailDelta { get; private set; }

        private void RefreshDetail()
        {
            string e = MetaUiNames.Equip, d = e + "/DetailSheet";
            var it = _detailId >= 0 ? _meta.FindItem(_detailId) : null;
            if (it == null) { CloseDetailSilent(); return; }
            MU(e + "/DetailDim").gameObject.SetActive(true);
            MU(d).gameObject.SetActive(true);
            var prog = progression != null ? progression.rules : null;
            var current = _detailWorn ? null : _meta.Loadout.Get(it.Slot);
            var delta = _detailWorn ? _meta.DeltaUnequip(prog, Match.MatchTuning, it.Slot) : _meta.Delta(prog, Match.MatchTuning, it);
            DetailDelta = delta;
            MT(d + "/Title").text = MetaText.Colored(it, MetaText.Name(it) + "  " + MetaText.Dots(it.Rarity));
            SetCol(d + "/ColCurrent", MetaText.Worn, _detailWorn ? null : current, _detailWorn ? $"<color={MkLabelHex}>{L("meta.takenoff")}</color>" : ColText(MetaText.Worn, current), it.Slot);
            SetCol(d + "/ColNew", MetaText.ThisItem, it, ColText(MetaText.ThisItem, it), it.Slot);
            MT(d + "/DeltaRow/Text").text = $"<b><color={MkGoldHex}>{(_detailWorn ? L("meta.delta.takeoff") : L("meta.delta.title"))}</color></b>\n" + DeltaText(delta);
            MT(d + "/sf-gear-equip/Label").text = _detailWorn ? MetaText.TakeOff : current != null ? MetaText.Swap : MetaText.Wear;
            MT(d + "/sf-gear-sell/Label").text = LF("meta.sell.btn", _meta.SalvageValue(it)) + $" {MetaText.Sym(Currency.Gold)}";
            SetOn(d + "/sf-gear-sell", !_detailWorn);
            var eb = MB(d + "/sf-gear-equip");          // skin: THÁO is gold, MẶC / THAY green
            if (eb != null && eb.transition == Selectable.Transition.None) SkinButton(eb, _detailWorn ? BtnRole.Gold : BtnRole.Green, true);
            RefreshUpgradePanel(it);                    // NÂNG CẤP panel (SlotFiveGame.GearTier.cs)
        }

        /// <summary>Detail sheet column: Head + item slot + text (skin); the head goes into the text on a wireframe scene.</summary>
        private void SetCol(string path, string head, GearItem it, string body, GearSlot type)
        {
            var h = MU(path).Find("Head");
            if (h == null) { MT(path + "/Text").text = $"<b>{head}</b>\n" + body; return; }
            h.GetComponent<Text>().text = head;
            ShowSlot(MU(path).Find("Slot"), it, (int)type);
            MT(path + "/Text").text = body;
        }

        private void RefreshUpgrade()
        {
            string u = MetaUiNames.Upgrade;
            var tr = _meta.Training;
            MT(u + "/FreeCard/Text").text = LF("meta.free", $"<color={MkGoldHex}>{tr.FreePoints}</color>") + $"   <size=16><color={MkLabelHex}>{LF("meta.free.perlevel", ForestHero.PointsPerLevel)}</color></size>";
            for (int i = 0; i < 3; i++)
            {
                var st = (ForestStat)i;
                string p = u + "/" + MetaUiNames.Rows[i];
                int gear = HeroStatCalc.GearPoints(_meta.Loadout.Worn, st);
                MT(p + "/Name").text = $"{MetaText.BaseStat[i]} {_meta.StatTotal(st)}";
                MT(p + "/Detail").text = LF("meta.stat.detail", ForestHero.Reference(_fhero.Level), _fhero.Allocated[i], _fhero.Trained[i], _fhero.BonusStats[i], gear);
                SetOn(p + "/sf-stat-add-" + i, tr.FreePoints > 0);
                var price = tr.NextPrice(st);
                int lv = tr.Level(st), cap = _meta.Rules.TrainCap;
                string label;
                if (tr.IsMax(st)) label = L("meta.train.max") + $"\n<size=14>{LF("meta.train.level", lv, cap)}</size>";
                else if (!_meta.Wallet.CanPay(price)) label = LF("meta.train.btn", MetaText.Price(price)) + $"\n<size=14><color={MkMissingHex}>{LF("meta.missing", MetaText.Money(_meta.Wallet.Missing(price)))} {MetaText.Sym(price.Currency)}</color></size>";
                else label = LF("meta.train.btn", MetaText.Price(price)) + $"\n<size=14>{LF("meta.train.level", lv, cap)}</size>";
                MT(p + "/sf-stat-train-" + i + "/Label").text = label;
                SetOn(p + "/sf-stat-train-" + i, tr.CanBuy(st));
            }
            PlaceCursor(u + "/Cursor", u + "/" + MetaUiNames.Rows[_mRow]);
            FillStatCard(u + "/Preview");
        }

        private void PlaceCursor(string cursorPath, string targetPath)
        {
            var c = MU(cursorPath) as RectTransform;
            var t = MU(targetPath) as RectTransform;
            if (c == null || t == null) return;
            var r = TopLeftRect(t);
            SlotFiveUi.Place(c, new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8));
            c.SetSiblingIndex(Mathf.Max(0, t.GetSiblingIndex() - (c.GetSiblingIndex() < t.GetSiblingIndex() ? 1 : 0)));
        }

        private string PriceLabel(MetaPrice p, bool soldOut)
        {
            if (soldOut) return $"{MetaText.ShopSoldoutBtn}\n<size=14>{L("meta.shop.today")}</size>";
            if (!_meta.Wallet.CanPay(p))
                return $"{MetaText.Price(p)}\n<size=14><color={MkMissingHex}>{LF("meta.missing", MetaText.Money(_meta.Wallet.Missing(p)))} {MetaText.Sym(p.Currency)}</color></size>";
            return MetaText.Price(p);
        }

        private void RefreshShop()
        {
            string s = MetaUiNames.Shop;
            var shop = _meta.Shop;
            MT(s + "/sf-shop-daily/Label").text = shop.HasDailyGift ? MetaText.ShopClaim : MetaText.ShopClaimed;
            SetOn(s + "/sf-shop-daily", shop.HasDailyGift);
            var daily = MU(s + "/Card_Daily");
            if (daily.Find("Claimed") != null)
            {
                MT(s + "/Card_Daily/Text").text = $"<b><color={MkGoldHex}>{L("meta.shop.daily.title")}</color></b>\n<size=16><color={MkLabelHex}>{L("meta.shop.daily.free")}</color></size>";
                daily.Find("Claimed").gameObject.SetActive(!shop.HasDailyGift);
                daily.Find("Icon").GetComponent<Image>().color = new Color(1f, 1f, 1f, shop.HasDailyGift ? 1f : 0.55f);
            }
            bool spinOut = shop.SoldOut(ShopItem.Spins);
            MT(s + "/Card_Spins/Text").text = $"<b>{LF("meta.shop.spins", _meta.Rules.ShopSpins)}</b>\n<size=16><color={MkLabelHex}>" +
                (spinOut ? MetaText.ShopSoldout : LF("meta.shop.count", shop.Count(ShopItem.Spins), shop.Limit(ShopItem.Spins))) + "</color></size>";
            MT(s + "/sf-shop-spins/Label").text = PriceLabel(shop.Price(ShopItem.Spins), spinOut);
            SetOn(s + "/sf-shop-spins", shop.CanBuy(ShopItem.Spins));
            for (int t = 0; t < 3; t++)
            {
                var item = (ShopItem)(t + 1);
                bool out_ = shop.SoldOut(item);
                MT(s + "/" + MetaUiNames.ChestCards[t] + "/Text").text = $"<b><color={MkGoldHex}>{MetaText.Chest[t]}</color></b>\n\n\n\n\n<size=15><color={MkLabelHex}>" +
                    (out_ ? MetaText.ShopSoldout : LF("meta.shop.count", shop.Count(item), shop.Limit(item))) + "</color></size>";
                var chestIcon = MU(s + "/" + MetaUiNames.ChestCards[t] + "/Icon").GetComponent<Image>();
                chestIcon.color = new Color(1f, 1f, 1f, out_ ? 0.6f : 1f);
                MT(s + "/" + MetaUiNames.ChestButtons[t] + "/Label").text = PriceLabel(shop.Price(item), out_);
                SetOn(s + "/" + MetaUiNames.ChestButtons[t], shop.CanBuy(item));
            }
            MU(s + "/Full").gameObject.SetActive(_meta.Inventory.Full);
            string[] cards = { "Card_Daily", "Card_Spins", MetaUiNames.ChestCards[0], MetaUiNames.ChestCards[1], MetaUiNames.ChestCards[2] };
            _mCard = Mathf.Clamp(_mCard, 0, 4);
            PlaceCursor(s + "/Cursor", s + "/" + cards[_mCard]);
        }

        // ------------------------------------------------------------ actions

        private void MetaChanged()
        {
            SaveForest();
            RefreshMeta();
        }

        private void OpenDetailCell(int i)
        {
            if (_meta == null || RewardOpen || i >= _meta.Inventory.Count) return;
            _mCursor = i;
            var it = _meta.Inventory.Items[i];
            _meta.MarkSeen(it.Id);
            _detailId = it.Id;
            _detailWorn = false;
            MetaChanged();
        }

        private void OpenDetailWorn(GearSlot slot)
        {
            var it = _meta?.Loadout.Get(slot);
            if (it == null || RewardOpen) return;
            _detailId = it.Id;
            _detailWorn = true;
            RefreshMeta();
        }

        private void CloseDetailSilent()
        {
            _detailId = -1;
            DetailDelta = null;
            if (!MetaBound) return;
            MU(MetaUiNames.Equip + "/DetailDim").gameObject.SetActive(false);
            MU(MetaUiNames.Equip + "/DetailSheet").gameObject.SetActive(false);
        }

        private void CloseDetail() { CloseDetailSilent(); RefreshMeta(); }

        private void DetailEquip()
        {
            var it = _detailId >= 0 ? _meta.FindItem(_detailId) : null;
            if (it == null) return;
            var r = _detailWorn ? _meta.Unequip(it.Slot) : _meta.Equip(it.Id);
            if (r == GearOp.InventoryFull) { Toast(MetaText.EquipFull); return; }
            Toast(_detailWorn ? L("meta.toast.takenoff") : L("meta.toast.worn"));
            CloseDetailSilent();
            MetaChanged();
        }

        private void DetailSell()
        {
            if (_detailId < 0) return;
            if (_detailWorn) { Toast(L("meta.toast.takeofffirst")); return; }
            var it = _meta.FindItem(_detailId);
            int g = _meta.SalvageValue(it), st = _meta.SalvageStones(it);
            if (_meta.Salvage(_detailId) == GearOp.Ok) Toast(LF("meta.toast.sold", g) + $" {MetaText.Sym(Currency.Gold)}" + (st > 0 ? " · " + StonesPlus(st) : ""));
            CloseDetailSilent();
            MetaChanged();
        }

        private void SellWhite()
        {
            int n = _meta.Inventory.Items.FindAll(i => i.Rarity == GearRarity.White).Count;
            if (n == 0) { Toast(L("meta.toast.nowhite")); return; }
            int g = _meta.SalvageRarity(GearRarity.White);
            Toast(Plural("meta.toast.soldwhite", n, g) + $" {MetaText.Sym(Currency.Gold)}" + (_meta.LastSalvageStones > 0 ? " · " + StonesPlus(_meta.LastSalvageStones) : ""));
            MetaChanged();
        }

        private void AddPoint(ForestStat s)
        {
            if (!_meta.Training.Allocate(s)) { Toast(L("meta.toast.nopoints")); return; }
            MetaChanged();
        }

        private void Train(ForestStat s)
        {
            var price = _meta.Training.NextPrice(s);
            switch (_meta.Training.Buy(s))
            {
                case TrainResult.Max: Toast(L("meta.toast.max")); return;
                case TrainResult.NotEnoughGold: Toast(LF("meta.missing", MetaText.Money(_meta.Wallet.Missing(price))) + $" {MetaText.Sym(price.Currency)}"); return;
            }
            MetaChanged();
        }

        /// <summary>Shop card action: 0 daily gift, 1 spins, 2..4 wood / silver / gold chest.</summary>
        private void ShopAct(int card)
        {
            if (_meta == null) return;
            ShopPurchase r;
            string title;
            if (card == 0) { r = _meta.Shop.ClaimDaily(); title = MetaText.RewardDaily; }
            else
            {
                var item = (ShopItem)(card - 1);
                var price = _meta.Shop.Price(item);
                r = _meta.Shop.Buy(item);
                title = card >= 2 ? LF("meta.shop.bought", MetaText.Chest[card - 2]).ToUpperInvariant() : "";
                if (r.Status == ShopStatus.NotEnoughMoney) { Toast(LF("meta.missing", MetaText.Money(_meta.Wallet.Missing(price))) + $" {MetaText.Sym(price.Currency)}"); return; }
            }
            switch (r.Status)
            {
                case ShopStatus.SoldOut: Toast(MetaText.ShopSoldout); return;
                case ShopStatus.AlreadyClaimed: Toast(L("meta.toast.claimedtoday")); return;
                case ShopStatus.NotSold: return;
            }
            SaveForest();
            if (r.Chests.Count > 0)
            {
                // QA đợt C: the shop popup lists the upgrade stones / recipes of its chests too
                int st = 0, rc = 0;
                foreach (var c in r.Chests) { st += c.Stones + c.AutoSoldStones; rc += c.Recipes; }
                string head = card == 0 ? L("meta.shop.daily.opened") : LF("meta.shop.paid", MetaText.Price(r.Paid));
                var mats = MatLine(st, rc);
                ShowReward(title, string.IsNullOrEmpty(mats) ? head : head + "\n" + mats, r.Chests, null);
            }
            else { Toast(Plural("meta.toast.spins", r.SpinsAdded)); RefreshForest(); }
            RefreshMeta();
        }

        /// <summary>MetaReward popup: header lines, then one line per opened chest (item, rarity, MỚI / auto-sold, chest gold).</summary>
        private void ShowReward(string title, string head, List<ChestResult> chests, string tail, bool forestReward = false)
        {
            if (!MetaBound) return;
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(head)) sb.Append(head).Append('\n');
            if (chests.Count > 0) sb.Append("\n<b>").Append(RewardChestCount(chests.Count, forestReward)).Append("</b>\n");
            const int maxLines = 14;
            for (int i = 0; i < chests.Count && i < maxLines; i++)
            {
                var c = chests[i];
                sb.Append(MetaText.Colored(c.Item, $"<b>{RewardItemName(c.Item, forestReward)}</b> {MetaText.Dots(c.Item.Rarity)}"));
                sb.Append(c.AutoSold ? $" <color={MkMissingHex}>{RewardAutoSold(c, forestReward)}</color>" : $" <b>{MetaText.New}</b>");
                if (c.Gold > 0) sb.Append($"  <size=16>({RewardChestGold(c, forestReward)})</size>");
                sb.Append('\n');
            }
            if (chests.Count > maxLines) sb.Append(RewardMore(chests.Count - maxLines, forestReward)).Append('\n');
            if (!string.IsNullOrEmpty(tail)) sb.Append('\n').Append(tail);
            RewardText = sb.ToString();
            MT(MetaUiNames.Reward + "/Title").text = title;
            MT(MetaUiNames.Reward + "/List").text = RewardText;
            MT(MetaUiNames.Reward + "/sf-reward-close/Label").text = forestReward ? L("common.close") : MetaText.Close;
            FillRewardRows(head, chests, tail, forestReward);
            MU(MetaUiNames.Reward).gameObject.SetActive(true);
            RefreshTabs();
        }

        private string RewardChestCount(int count, bool localized) =>
            LF("reward.chests", count);

        private string RewardItemName(GearItem item, bool localized) =>
            LF("reward.item", L($"reward.slot.{(int)item.Slot}"), L($"reward.rarity.{(int)item.Rarity}"), item.Level);

        private string RewardAutoSold(ChestResult chest, bool localized) =>
            LF("reward.sold", chest.AutoSoldGold) + $" {MetaText.Sym(Currency.Gold)}";

        private string RewardChestGold(ChestResult chest, bool localized) =>
            L($"forest.chest.{(int)chest.Chest.Tier}") +
            $" +{chest.Gold} {MetaText.Sym(Currency.Gold)}";

        private string RewardMore(int count, bool localized) =>
            LF("reward.more", count);

        /// <summary>"+3 stones" / "+1 stone": key.one is used for 1 when the language has it (English plural).</summary>
        private string Plural(string key, int n, params object[] more)
        {
            var args = new object[more.Length + 1];
            args[0] = n;
            Array.Copy(more, 0, args, 1, more.Length);
            return string.Format(L(n == 1 && HasLangKey(key + ".one") ? key + ".one" : key), args);
        }
        private string StonesPlus(int n) => Plural("mat.stones.plus", n);

        /// <summary>Static labels of the meta screens built into the scene (titles, buttons, notes, MỚI tags): set from the language
        /// table at bind and on a language change (QA đợt C, English showed Vietnamese labels).</summary>
        private void ApplyMetaLanguage()
        {
            if (!MetaBound) return;
            void Set(string path, string text)
            {
                var t = HomeRootT.Find(path);
                var tx = t != null ? t.GetComponent<Text>() : null;
                if (tx != null) tx.text = text;
            }
            string e = MetaUiNames.Equip, u = MetaUiNames.Upgrade, sh = MetaUiNames.Shop;
            Set(e + "/Title/Text", MetaText.EquipTitle);
            Set(u + "/Title/Text", MetaText.UpgradeTitle);
            Set(sh + "/Title/Text", MetaText.ShopTitle);
            Set(e + "/BagHeader/sf-sell-white/Label", MetaText.SellWhite);
            Set(e + "/Empty", MetaText.EquipEmpty);
            Set(e + "/DetailSheet/sf-gear-close/Label", MetaText.Close);
            for (int i = 0; i < MetaUiNames.Cells; i++) Set(e + "/Grid/Content/Cell" + i + "/New/Text", MetaText.New);
            for (int i = 0; i < 3; i++)
            {
                string row = u + "/" + MetaUiNames.Rows[i];
                Set(row + "/Effect", MetaText.Effect[i]);
                Set(row + "/sf-stat-add-" + i + "/Label", MetaText.UpgradeAdd);
            }
            Set(u + "/Hint", MetaText.Hint);
            Set(sh + "/Card_Daily/Text", MetaText.ShopDaily);
            Set(sh + "/Note", MetaText.ShopNote);
            Set(sh + "/Full", MetaText.ShopFull);
            Set(MetaUiNames.Reward + "/sf-reward-close/Label", MetaText.Close);
            foreach (var path in MetaLangPaths) Set(path.Key, L(path.Value));
        }

        /// <summary>Extra skin labels (path under HomeRoot -> language key), filled after a Play dump of the skin texts.</summary>
        private static readonly Dictionary<string, string> MetaLangPaths = new Dictionary<string, string>();

        private void CloseReward()
        {
            if (!MetaBound) return;
            MU(MetaUiNames.Reward).gameObject.SetActive(false);
            RefreshMeta();
        }

        // ------------------------------------------------------------ keys (ux-spec 5)

        private static bool Down(KeyCode k) => Input.GetKeyDown(k);
        private static bool Enter => Down(KeyCode.Return) || Down(KeyCode.KeypadEnter);

        /// <summary>Meta keys while Home is up. Returns true when the forest keys must not run (key used / other tab).</summary>
        private bool MetaKeys()
        {
            if (!MetaBound) return false;
            bool editorDev = forestDevKeys && Application.isEditor;
            if (editorDev && _meta != null)
            {
                bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (Down(KeyCode.G) && !ctrl) { _meta.Add(Currency.Gold, 1000, CurrencySource.Dev); MetaChanged(); }
                if (Down(KeyCode.D) && !ctrl) { _meta.Add(Currency.Diamond, 100, CurrencySource.Dev); MetaChanged(); }
                if (ctrl && shift && Down(KeyCode.Delete)) { ResetMeta(); return true; }      // wipes gold / diamonds / gear / training
            }
            if (RewardOpen)
            {
                if (Enter || Down(KeyCode.Space) || Down(KeyCode.Escape)) CloseReward();
                return true;
            }
            if (DetailOpen)
            {
                if (Down(KeyCode.Escape)) CloseDetail();
                else if (Down(KeyCode.M) || Enter) DetailEquip();
                else if (Down(KeyCode.X)) DetailSell();
                else if (Down(KeyCode.U)) DetailUpgrade(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));   // U: +1 Lv, Shift+U: NÂNG ×n
                return true;
            }
            KeyCode[] num = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 };
            KeyCode[] pad = { KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4 };
            for (int i = 0; i < 4; i++) if (Down(num[i]) || Down(pad[i])) { SelectTab((MetaTab)i); return true; }
            if (Down(KeyCode.Q)) { if (_tabs.Prev != _tabs.Selected) SelectTab(_tabs.Prev); return true; }
            if (Down(KeyCode.E)) { if (_tabs.Next != _tabs.Selected) SelectTab(_tabs.Next); return true; }
            if (Down(KeyCode.Escape) && !PopupOpen && _tabs.Selected != MetaTab.Home) { SelectTab(MetaTab.Home); return true; }
            switch (_tabs.Selected)
            {
                case MetaTab.Home: return false;                       // Enter / Space / B / dev keys: ForestKeys
                case MetaTab.Equip:
                {
                    bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                    if (shift && Down(KeyCode.X)) SellWhite();
                    else if (Enter) OpenDetailCell(_mCursor);
                    else
                    {
                        int c = _mCursor;
                        if (Down(KeyCode.LeftArrow)) c--;
                        if (Down(KeyCode.RightArrow)) c++;
                        if (Down(KeyCode.UpArrow)) c -= SlotFiveLayout.MetaGridCols;
                        if (Down(KeyCode.DownArrow)) c += SlotFiveLayout.MetaGridCols;
                        if (c != _mCursor) { _mCursor = Mathf.Clamp(c, 0, Mathf.Max(0, _meta.Inventory.Count - 1)); ScrollToCursor(); RefreshMeta(); }
                    }
                    return true;
                }
                case MetaTab.Upgrade:
                    if (Down(KeyCode.UpArrow)) { _mRow = Mathf.Max(0, _mRow - 1); RefreshMeta(); }
                    else if (Down(KeyCode.DownArrow)) { _mRow = Mathf.Min(2, _mRow + 1); RefreshMeta(); }
                    else if (Down(KeyCode.Plus) || Down(KeyCode.Equals) || Down(KeyCode.KeypadPlus) || Down(KeyCode.P)) AddPoint((ForestStat)_mRow);
                    else if (Enter) Train((ForestStat)_mRow);
                    return true;
                case MetaTab.Shop:
                    if (Down(KeyCode.UpArrow) || Down(KeyCode.LeftArrow)) { _mCard = Mathf.Max(0, _mCard - 1); RefreshMeta(); }
                    else if (Down(KeyCode.DownArrow) || Down(KeyCode.RightArrow)) { _mCard = Mathf.Min(4, _mCard + 1); RefreshMeta(); }
                    else if (Enter) ShopAct(_mCard);
                    return true;
            }
            return true;
        }

        private void ScrollToCursor()
        {
            var grid = MU(MetaUiNames.Equip + "/Grid");
            var sr = grid != null ? grid.GetComponent<ScrollRect>() : null;
            if (sr == null) return;
            float rowTop = (_mCursor / SlotFiveLayout.MetaGridCols) * SlotFiveLayout.MetaCellPitch;
            float viewH = SlotFiveLayout.MetaGrid.height, contentH = sr.content.rect.height;
            float y = sr.content.anchoredPosition.y;
            if (rowTop < y) y = rowTop;
            else if (rowTop + SlotFiveLayout.MetaCellPitch + SlotFiveLayout.MetaCellPad > y + viewH) y = rowTop + SlotFiveLayout.MetaCellPitch + SlotFiveLayout.MetaCellPad - viewH;
            sr.content.anchoredPosition = new Vector2(sr.content.anchoredPosition.x, Mathf.Clamp(y, 0f, Mathf.Max(0f, contentH - viewH)));
        }
    }
}
