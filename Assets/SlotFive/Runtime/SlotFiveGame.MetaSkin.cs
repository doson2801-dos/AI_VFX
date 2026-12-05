using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>
    /// Meta UI skin (2026-12-04, art lead approved Docs/UI/meta-tabs-art/mockup, notes.md there): the gray wireframe of
    /// the Equip / Upgrade / Shop screens, the tab bar, the detail sheet and the MetaReward popup gets the art of
    /// Resources/SlotFive/Meta. Layout (SlotFiveLayout.Meta*) is kept, except the art lead's change: 4 even tabs (135 px).
    /// ApplyMetaSkin runs inside EnsureMetaUi (menu Slot Five → Build Meta UI (tabs), or at play when missing), once per
    /// scene (marker: MetaTabs/Divider1), so it lives in the Hierarchy; the Refresh* code of SlotFiveGame.Meta.cs swaps
    /// sprites by state (rarity, button on / off, tab selected). View only.
    /// </summary>
    public sealed partial class SlotFiveGame
    {
        private static readonly Color MkLabel = SlotFiveColors.Hex(0xCDBAE8), MkGold = SlotFiveColors.Hex(0xFFDE78),
            MkOutline = SlotFiveColors.Hex(0x1A0628), MkOffText = SlotFiveColors.Hex(0xDED6E6), MkTabText = SlotFiveColors.Hex(0xBEACD6),
            MkDiamond = SlotFiveColors.Hex(0x96E6FF), MkTabIconOff = new Color(0.62f, 0.58f, 0.68f, 1f);
        public const string MkMissingHex = "#FF9696", MkGoldHex = "#FFDE78", MkLabelHex = "#CDBAE8", MkUpHex = "#78FF8C", MkDownHex = "#FF7878";

        // Image.pixelsPerUnitMultiplier = 1 / (display px per texture px) from notes.md
        private const float PpuPanel = 1f / 0.45f, PpuInset = 2f, PpuCursor = 1f / 0.6f, PpuTag = 1f / 0.75f, PpuTitle = 1.8f, PpuWalletChip = 3f;

        private enum BtnRole { Green, Gold, Blue, Red }
        private static readonly string[] BtnSprite = { "Btn_Green", "Btn_Gold", "Btn_Blue", "Btn_Red" };
        private static readonly string[] RaritySlot = { "Slot_R0_White", "Slot_R1_Green", "Slot_R2_Blue", "Slot_R3_Purple", "Slot_R4_Gold" };   // R4: Hoàng Kim frame (gear-tier-art, was R4_Orange)
        private static readonly string[] GearIcon = { "Gear_Weapon", "Gear_Hat", "Gear_Armor", "Gear_Boots", "Gear_Ring", "Gear_Jade" };
        private static readonly string[] TabIcon = { "TabIcon_Equip", "TabIcon_Home", "TabIcon_Upgrade", "TabIcon_Shop" };
        public const int RewardRows = 14;

        private static readonly Dictionary<string, Sprite> _mArt = new Dictionary<string, Sprite>();
        private static Sprite MArt(string n)
        {
            if (!_mArt.TryGetValue(n, out var s) || s == null) _mArt[n] = s = Resources.Load<Sprite>("SlotFive/Meta/T_SF_" + n);
            return s;
        }

        private static BtnRole RoleOf(string name)
        {
            if (name.StartsWith("sf-stat-add") || name == "sf-shop-daily") return BtnRole.Gold;
            if (name == "sf-gear-close" || name == "sf-reward-close") return BtnRole.Blue;
            if (name == "sf-gear-sell" || name == "sf-sell-white") return BtnRole.Red;
            if (name == "sf-gear-upmany") return BtnRole.Gold;         // NÂNG ×n (gear-tier-art mockup)
            return BtnRole.Green;           // MẶC / THAY, RÈN, shop prices
        }

        // ------------------------------------------------------------ helpers

        private static void Art(Image img, Sprite s, float ppu = 1f)
        {
            if (img == null) return;
            img.sprite = s;
            img.color = Color.white;
            img.type = s != null && s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = ppu;
            img.fillCenter = true;
        }

        private static void DropOutline(GameObject go)
        {
            foreach (var o in go.GetComponents<Outline>())
                if (o.GetType() == typeof(Outline)) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
        }

        private static void TextOutline(Text t, float d)
        {
            var o = t.GetComponent<Outline>() ?? t.gameObject.AddComponent<Outline>();
            o.effectColor = MkOutline;
            o.effectDistance = new Vector2(d, -d);
        }

        private static Text MkText(string name, Transform parent, Rect r, string text, int size, Color c, TextAnchor a, bool bold = true, float outline = 1.5f)
        {
            var t = SlotFiveUi.Label(name, parent, text, size, c, a, bold ? FontStyle.Bold : FontStyle.Normal);
            SlotFiveUi.Place(t.rectTransform, r);
            t.supportRichText = true;
            if (outline > 0f) TextOutline(t, outline);
            return t;
        }

        private static Transform Child(Transform t, string path) => t != null ? t.Find(path) : null;
        private static Image Img(Transform t, string path) { var c = Child(t, path); return c != null ? c.GetComponent<Image>() : null; }

        /// <summary>Sprite of a button by role and state (off = gray, also for the caption).</summary>
        private static void SkinButton(Button b, BtnRole role, bool on)
        {
            if (b == null) return;
            var img = b.GetComponent<Image>();
            var s = MArt(on ? BtnSprite[(int)role] : "Btn_Disabled");
            if (img != null && s != null)
            {
                Art(img, s, 72f / Mathf.Max(1f, b.GetComponent<RectTransform>().rect.height));
                img.preserveAspect = false;
            }
            var label = b.transform.Find("Label");
            var t = label != null ? label.GetComponent<Text>() : null;
            if (t != null) t.color = on ? Color.white : MkOffText;
        }

        // ------------------------------------------------------------ build (once)

        /// <summary>Applies the skin to the meta UI already in the scene. Returns objects changed / made (0 when done before).</summary>
        private int ApplyMetaSkin()
        {
            var tabs = HomeRootT.Find(MetaUiNames.Tabs);
            if (tabs == null || MArt("Panel") == null) return 0;
            if (tabs.Find("Divider1") != null) return RaysBehindWindow(HomeRootT.Find(MetaUiNames.Reward));   // skinned before: only the rays fix
            int n = 0;
            foreach (var s in new[] { MetaUiNames.Equip, MetaUiNames.Upgrade, MetaUiNames.Shop }) n += SkinScreen(HomeRootT.Find(s));
            n += SkinEquip(HomeRootT.Find(MetaUiNames.Equip));
            n += SkinUpgrade(HomeRootT.Find(MetaUiNames.Upgrade));
            n += SkinShop(HomeRootT.Find(MetaUiNames.Shop));
            n += SkinReward(HomeRootT.Find(MetaUiNames.Reward));
            n += SkinTabs(tabs);
            return n;
        }

        private int SkinScreen(Transform root)
        {
            if (root == null) return 0;
            Art(root.GetComponent<Image>(), MArt("BgMeta"));
            // title tag
            var title = root.Find("Title");
            Art(title.GetComponent<Image>(), HomeArt("ChipWallet"), PpuTitle);
            var tt = title.Find("Text").GetComponent<Text>();
            tt.color = MkGold; tt.fontSize = 21; tt.fontStyle = FontStyle.Bold;
            TextOutline(tt, 2f);
            // wallet: 2 chips 24 px in MetaWallet (notes: Home's 32 px chips would cover FreeCard / CardDaily)
            var w = root.Find("Wallet");
            var wi = w.GetComponent<Image>(); wi.sprite = null; wi.color = new Color(0, 0, 0, 0);
            w.Find("Text").gameObject.SetActive(false);
            var wr = SlotFiveLayout.MetaWallet;
            for (int k = 0; k < 2; k++)
            {
                string nm = k == 0 ? "Gold" : "Diamond";
                var chipR = new Rect(392 - wr.x, 8 + 28 * k - wr.y, 136, 24);
                var chip = SlotFiveUi.Box("Chip" + nm, w, chipR, Color.white, HomeArt("ChipWallet"));
                Art(chip, HomeArt("ChipWallet"), PpuWalletChip);
                MkText("Text", chip.transform, new Rect(20, 0, 104, 24), "0", 15, k == 0 ? MkGold : MkDiamond, TextAnchor.MiddleRight);
                var ic = SlotFiveUi.Box("Icon" + nm, w, new Rect(378 - wr.x, 5 + 28 * k - wr.y, 30, 30), Color.white, HomeArt(k == 0 ? "Icon_Gold" : "Icon_Diamond"));
                ic.preserveAspect = true;
            }
            // wireframe outlines go, texts turn light, buttons get their role art
            foreach (var img in root.GetComponentsInChildren<Image>(true)) DropOutline(img.gameObject);
            foreach (var t in root.GetComponentsInChildren<Text>(true))
                if (t.color == WfText || t.color == SlotFiveColors.Hex(0x555555)) t.color = Color.white;
            foreach (var b in root.GetComponentsInChildren<Button>(true))
            {
                if (!b.name.StartsWith("sf-")) continue;
                b.transition = Selectable.Transition.None;
                SkinButton(b, RoleOf(b.name), true);
                var lb = b.transform.Find("Label")?.GetComponent<Text>();
                if (lb != null) { lb.fontStyle = FontStyle.Bold; TextOutline(lb, 1.5f); }
            }
            return 1;
        }

        private void SlotArt(Transform slot, float size, bool worn)
        {
            var img = slot.GetComponent<Image>();
            Art(img, MArt("Slot_Empty"));
            var b = slot.GetComponent<Button>(); if (b != null) b.transition = Selectable.Transition.None;
            float ic = size * 0.68f;
            var icon = SlotFiveUi.Box("Icon", slot, new Rect((size - ic) / 2f, (size - ic) / 2f - (worn ? 6 : 2), ic, ic), Color.white);
            icon.preserveAspect = true;
            icon.enabled = false;
            icon.transform.SetSiblingIndex(0);
            MkText("Lv", slot, new Rect(4, size - 24, size - 10, 20), "", 13, Color.white, TextAnchor.MiddleRight);
            MkText("Dots", slot, new Rect(8, size - 24, size - 20, 20), "", 9, Color.white, TextAnchor.MiddleLeft, true, 1f);
            var label = slot.Find("Label") as RectTransform;
            if (label != null)
            {
                SlotFiveUi.Place(label, new Rect(0, size - 26, size, 22));
                var lt = label.GetComponent<Text>(); lt.fontSize = 13; lt.color = MkLabel;
                label.SetAsLastSibling();
            }
        }

        private int SkinEquip(Transform root)
        {
            if (root == null) return 0;
            // hero: first idle frame standing on the pedestal (notes: 262 px tall, feet at y 340)
            var heroBox = root.Find("HeroArt");
            var hb = heroBox.GetComponent<Image>(); hb.sprite = null; hb.color = new Color(0, 0, 0, 0);
            heroBox.Find("Text").gameObject.SetActive(false);
            var hr = SlotFiveLayout.MetaHeroArt;
            var ped = SlotFiveUi.Box("Pedestal", heroBox, new Rect(160 - hr.x, 300 - hr.y, 220, 82), Color.white, MArt("HeroPedestal"));
            ped.preserveAspect = false;
            var set = playerSpriteAnim != null ? playerSpriteAnim : Resources.Load<SpriteAnimSet>("SlotFive/PlayerSpriteAnim");
            var clip = set != null ? (set.clips.Find(c => c.name == set.defaultClip) ?? (set.clips.Count > 0 ? set.clips[0] : null)) : null;
            if (clip != null && clip.frames != null && clip.frames.Length > 0)
            {
                float size = set.frameSize * 262f / Mathf.Max(1f, set.standHeightPx);
                float x = 270f - set.originPx.x / set.frameSize * size, y = 340f - set.originPx.y / set.frameSize * size;
                var hero = SlotFiveUi.Box("Hero", heroBox, new Rect(x - hr.x, y - hr.y, size, size), Color.white, clip.frames[0]);
                hero.preserveAspect = true;
            }
            for (int s = 0; s < 6; s++) SlotArt(root.Find(MetaUiNames.Slots[s]), SlotFiveLayout.MetaGearSlot[s].width, true);
            Art(root.Find("StatCard").GetComponent<Image>(), MArt("Panel"), PpuPanel);
            foreach (Transform t in root.Find("StatCard")) { var tx = t.GetComponent<Text>(); if (tx != null) tx.color = MkLabel; }
            // grid: inset frame, cells with slot art (2 px right to centre the 88 px art in the 492 grid), cursor, MỚI tag
            var grid = root.Find("Grid");
            Art(grid.GetComponent<Image>(), MArt("PanelInset"), PpuInset);
            var content = grid.Find("Content");
            for (int i = 0; i < MetaUiNames.Cells; i++)
            {
                var cell = content.Find("Cell" + i) as RectTransform;
                cell.anchoredPosition += new Vector2(2f, 0f);
                SlotArt(cell, SlotFiveLayout.MetaCell, false);
                var nw = cell.Find("New");
                Art(nw.GetComponent<Image>(), MArt("TagNew"), PpuTag);
                SlotFiveUi.Place((RectTransform)nw, new Rect(-3, -3, 36, 18));
                var nt = nw.Find("Text").GetComponent<Text>(); nt.fontSize = 11; nt.color = Color.white;
                SlotFiveUi.Place(nt.rectTransform, new Rect(0, 0, 36, 18));
                nw.SetAsLastSibling();
            }
            Art(content.Find("Cursor").GetComponent<Image>(), MArt("SlotCursor"), PpuCursor);
            var empty = root.Find("Empty").GetComponent<Text>(); empty.color = MkLabel;
            // detail sheet: panel, inset columns with a head and an item slot, coloured delta
            var sheet = root.Find("DetailSheet");
            Art(sheet.GetComponent<Image>(), MArt("Panel"), PpuPanel);
            foreach (var c in new[] { "ColCurrent", "ColNew", "DeltaRow" })
            {
                var col = sheet.Find(c) as RectTransform;
                Art(col.GetComponent<Image>(), MArt("PanelInset"), PpuInset);
                var tx = col.Find("Text").GetComponent<Text>();
                tx.color = Color.white;
                if (c == "DeltaRow") continue;
                var w = col.rect.width; var h = col.rect.height;
                MkText("Head", col, new Rect(0, 10, w, 26), "", 18, MkGold, TextAnchor.MiddleCenter);
                var slot = SlotFiveUi.Box("Slot", col, new Rect(w / 2 - 38, 44, 76, 76), Color.white, MArt("Slot_Empty"));
                var icon = SlotFiveUi.Box("Icon", slot.transform, new Rect(12, 10, 52, 52), Color.white);
                icon.preserveAspect = true;
                MkText("Lv", slot.transform, new Rect(4, 54, 66, 18), "", 12, Color.white, TextAnchor.MiddleRight);
                SlotFiveUi.Place(tx.rectTransform, new Rect(8, 128, w - 16, h - 134));
                tx.alignment = TextAnchor.UpperCenter;
            }
            return 1;
        }

        private int SkinUpgrade(Transform root)
        {
            if (root == null) return 0;
            Art(root.Find("FreeCard").GetComponent<Image>(), MArt("Panel"), PpuPanel);
            Art(root.Find("Cursor").GetComponent<Image>(), MArt("SlotCursor"), PpuCursor);
            for (int i = 0; i < 3; i++)
            {
                var row = root.Find(MetaUiNames.Rows[i]);
                Art(row.GetComponent<Image>(), MArt("Panel"), PpuPanel);
                row.Find("Detail").GetComponent<Text>().color = MkLabel;
                row.Find("Effect").GetComponent<Text>().color = MkLabel;
                TextOutline(row.Find("Name").GetComponent<Text>(), 1.5f);
            }
            Art(root.Find("Preview").GetComponent<Image>(), MArt("Panel"), PpuPanel);
            foreach (Transform t in root.Find("Preview")) { var tx = t.GetComponent<Text>(); if (tx != null) tx.color = MkLabel; }
            root.Find("Hint").GetComponent<Text>().color = MkLabel;
            return 1;
        }

        private int SkinShop(Transform root)
        {
            if (root == null) return 0;
            Art(root.Find("Cursor").GetComponent<Image>(), MArt("SlotCursor"), PpuCursor);
            var daily = root.Find("Card_Daily") as RectTransform;
            Art(daily.GetComponent<Image>(), MArt("Panel"), PpuPanel);
            var dr = SlotFiveLayout.MetaCardDaily;
            var gift = SlotFiveUi.Box("Icon", daily, new Rect(40 - dr.x, 82 - dr.y, 76, 76), Color.white, MArt("Shop_Gift")); gift.preserveAspect = true;
            var claimed = SlotFiveUi.Box("Claimed", daily, new Rect(300 - dr.x, 84 - dr.y, 40, 40), Color.white, MArt("Shop_Claimed")); claimed.preserveAspect = true;
            claimed.gameObject.SetActive(false);
            SlotFiveUi.Place(daily.Find("Text") as RectTransform, new Rect(110, 6, 200, dr.height - 12));
            var spins = root.Find("Card_Spins") as RectTransform;
            Art(spins.GetComponent<Image>(), MArt("Panel"), PpuPanel);
            var sr = SlotFiveLayout.MetaCardSpins;
            var si = SlotFiveUi.Box("Icon", spins, new Rect(40 - sr.x, 200 - sr.y, 78, 78), Color.white, MArt("Shop_Spins")); si.preserveAspect = true;
            SlotFiveUi.Place(spins.Find("Text") as RectTransform, new Rect(110, 6, 200, sr.height - 12));
            for (int t = 0; t < 3; t++)
            {
                var card = root.Find(MetaUiNames.ChestCards[t]) as RectTransform;
                Art(card.GetComponent<Image>(), MArt("Panel"), PpuPanel);
                var icon = card.Find("Icon") as RectTransform;
                SlotFiveUi.Place(icon, new Rect(26, 38, 104, 76));
                var tx = card.Find("Text") as RectTransform;
                SlotFiveUi.Place(tx, new Rect(4, 6, card.rect.width - 8, 128));
            }
            var note = root.Find("Note").GetComponent<Text>(); note.color = MkLabel; note.fontSize = 16;
            root.Find("Full").GetComponent<Text>().color = SlotFiveColors.Hex(0xFF9696);
            return 1;
        }

        /// <summary>2026-12-04 in-game check: Rays sat above the Window, so the rays texture (alpha ~40 at its edges) showed as a
        /// hard-edged box over the panel. Moves it right behind the Window (mockup order). Returns 1 when moved.</summary>
        private static int RaysBehindWindow(Transform dim)
        {
            var rays = dim != null ? dim.Find("Rays") : null;
            var win = dim != null ? dim.Find("Window") : null;
            if (rays == null || win == null || rays.GetSiblingIndex() < win.GetSiblingIndex()) return 0;
            rays.SetSiblingIndex(win.GetSiblingIndex());
            return 1;
        }

        private int SkinReward(Transform dim)
        {
            if (dim == null) return 0;
            var win = dim.Find("Window");
            Art(win.GetComponent<Image>(), MArt("Panel"), PpuPanel);
            DropOutline(win.gameObject);
            var rays = SlotFiveUi.Box("Rays", dim, new Rect(120, 40, 300, 300), new Color(1f, 1f, 1f, 0.8f), MArt("RewardRays"));
            rays.transform.SetSiblingIndex(win.GetSiblingIndex());     // behind the window, like the mockup (only the top fan shows)
            var tag = SlotFiveUi.Box("TitleTag", dim, new Rect(110, 98, 320, 50), Color.white, HomeArt("ChipWallet"));
            Art(tag, HomeArt("ChipWallet"), PpuTitle);
            tag.transform.SetSiblingIndex(win.GetSiblingIndex() + 1);
            var title = dim.Find("Title").GetComponent<Text>();
            SlotFiveUi.Place(title.rectTransform, new Rect(110, 98, 320, 50));
            title.color = MkGold; title.fontSize = 22; TextOutline(title, 2f);
            title.transform.SetSiblingIndex(tag.transform.GetSiblingIndex() + 1);
            MkText("Head", dim, new Rect(70, 152, 400, 52), "", 17, Color.white, TextAnchor.MiddleCenter, true, 1f).horizontalOverflow = HorizontalWrapMode.Wrap;
            dim.Find("List").gameObject.SetActive(false);         // kept for older scenes; RewardText still filled
            // scrolling item list (art lead: more than ~3 items scroll)
            var items = SlotFiveUi.Box("Items", dim, new Rect(74, 210, 392, 360), Color.white, MArt("PanelInset"));
            Art(items, MArt("PanelInset"), PpuInset);
            items.raycastTarget = true;
            items.gameObject.AddComponent<RectMask2D>();
            var content = SlotFiveUi.Place(SlotFiveUi.Node("Content", items.transform), new Rect(0, 0, 392, 44 + RewardRows * 92));
            MkText("Count", content, new Rect(16, 8, 360, 30), "", 18, Color.white, TextAnchor.MiddleLeft);
            for (int i = 0; i < RewardRows; i++)
            {
                var row = SlotFiveUi.Place(SlotFiveUi.Node("Row" + i, content), new Rect(0, 44 + i * 92, 392, 92));
                var slot = SlotFiveUi.Box("Slot", row, new Rect(16, 8, 72, 72), Color.white, MArt("Slot_Empty"));
                var icon = SlotFiveUi.Box("Icon", slot.transform, new Rect(11, 8, 50, 50), Color.white); icon.preserveAspect = true;
                MkText("Lv", slot.transform, new Rect(4, 50, 62, 18), "", 12, Color.white, TextAnchor.MiddleRight);
                MkText("Dots", slot.transform, new Rect(8, 50, 50, 18), "", 8, Color.white, TextAnchor.MiddleLeft, true, 1f);
                MkText("Name", row, new Rect(100, 12, 280, 30), "", 18, Color.white, TextAnchor.MiddleLeft);
                var tg = SlotFiveUi.Box("New", row, new Rect(100, 48, 44, 22), Color.white, MArt("TagNew"));
                Art(tg, MArt("TagNew"), PpuTag);
                MkText("Text", tg.transform, new Rect(0, 0, 44, 22), "MỚI", 12, Color.white, TextAnchor.MiddleCenter, true, 1f);
                MkText("Note", row, new Rect(152, 46, 230, 26), "", 15, SlotFiveColors.Hex(0xFF9696), TextAnchor.MiddleLeft);
                row.gameObject.SetActive(false);
            }
            var scroll = items.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.viewport = items.rectTransform; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30f;
            MkText("Tail", dim, new Rect(70, 580, 400, 60), "", 16, MkLabel, TextAnchor.MiddleCenter, false, 1f).horizontalOverflow = HorizontalWrapMode.Wrap;
            dim.Find("sf-reward-close").SetAsLastSibling();
            var close = dim.Find("sf-reward-close").GetComponent<Button>();
            close.transition = Selectable.Transition.None;
            DropOutline(close.gameObject);
            SkinButton(close, BtnRole.Blue, true);
            var cl = close.transform.Find("Label").GetComponent<Text>(); cl.fontStyle = FontStyle.Bold; TextOutline(cl, 1.5f);
            return 1;
        }

        private int SkinTabs(Transform bar)
        {
            Art(bar.GetComponent<Image>(), MArt("TabBar"));
            for (int i = 0; i < 4; i++)
            {
                var tab = bar.Find(MetaUiNames.TabButtons[i]) as RectTransform;
                // art lead 2026-12-04: even tabs (only when still at the old place; hand edits kept)
                MoveIfAt(tab, SlotFiveLayout.MetaTabOld[i], SlotFiveLayout.MetaTab[i]);
                float w = tab.rect.width;
                var img = tab.GetComponent<Image>(); img.sprite = null; img.color = new Color(0, 0, 0, 0);
                DropOutline(tab.gameObject);
                tab.GetComponent<Button>().transition = Selectable.Transition.None;
                var sel = SlotFiveUi.Box("Sel", tab, new Rect(3, 1, w - 6, 66), Color.white, MArt("TabSelected"));
                sel.transform.SetSiblingIndex(0);
                var ind = tab.Find("Indicator"); if (ind != null) ind.gameObject.SetActive(false);
                var icon = tab.Find("Icon") as RectTransform;
                DropOutline(icon.gameObject);
                var mask = icon.GetComponent<RectMask2D>(); if (mask != null) { if (Application.isPlaying) Destroy(mask); else DestroyImmediate(mask); }
                foreach (Transform c in icon) c.gameObject.SetActive(false);         // Glyph / Sword placeholders
                var ii = icon.GetComponent<Image>();
                Art(ii, MArt(TabIcon[i])); ii.preserveAspect = true;
                float s = i == 1 ? 46 : 38;
                SlotFiveUi.Center(icon, new Vector2(w / 2f, 26), new Vector2(s, s));
                var lb = tab.Find("Label") as RectTransform;
                SlotFiveUi.Place(lb, new Rect(0, 44, w, 24));
                TextOutline(lb.GetComponent<Text>(), 1.5f);
                var badge = tab.Find("Badge") as RectTransform;
                Art(badge.GetComponent<Image>(), MArt("Badge"));
                SlotFiveUi.Place(badge, new Rect(w - 28, 4, 20, 20));
                var bt = badge.Find("Text"); if (bt != null) bt.gameObject.SetActive(false);
                badge.SetAsLastSibling();
            }
            for (int k = 1; k < 4; k++)
            {
                var d = SlotFiveUi.Box("Divider" + k, bar, new Rect(SlotFiveLayout.MetaTab[k].x - 2, 4, 4, 60), Color.white, MArt("TabDivider"));
                d.transform.SetSiblingIndex(1);
            }
            var toast = bar.Find("Toast");
            Art(toast.GetComponent<Image>(), MArt("PanelInset"), PpuInset);
            TextOutline(toast.Find("Text").GetComponent<Text>(), 1.5f);
            var shade = bar.Find("LockShade"); if (shade != null) shade.SetAsLastSibling();
            toast.SetAsLastSibling();
            return 1;
        }

        // ------------------------------------------------------------ refresh helpers (play)

        /// <summary>Slot / cell look for an item (null = empty, faded type icon when emptyType is set).</summary>
        private void ShowSlot(Transform slot, GearItem it, int emptyType = -1)
        {
            if (slot == null) return;
            var img = slot.GetComponent<Image>();
            if (img != null) Art(img, MArt(it != null ? RaritySlot[(int)it.Rarity] : "Slot_Empty"));
            var icon = Img(slot, "Icon");
            if (icon != null)
            {
                int type = it != null ? (int)it.Slot : emptyType;
                icon.enabled = type >= 0;
                if (type >= 0) icon.sprite = it != null ? GearIconSprite(it) : MArt(GearIcon[type]);   // real icon: slot x rarity x art set
                icon.color = it != null ? Color.white : new Color(0.55f, 0.5f, 0.62f, 0.35f);
            }
            var lv = Child(slot, "Lv")?.GetComponent<Text>();
            if (lv != null) lv.text = it != null ? $"Lv{it.Level}" : "";
            var dots = Child(slot, "Dots")?.GetComponent<Text>();
            if (dots != null) dots.text = it != null ? MetaText.Colored(it, MetaText.Dots(it.Rarity)) : "";
        }

        private void SetTabLook(int i, bool on)
        {
            string p = MetaUiNames.Tabs + "/" + MetaUiNames.TabButtons[i];
            var sel = MU(p + "/Sel");
            if (sel != null) sel.gameObject.SetActive(on);
            var icon = MU(p + "/Icon")?.GetComponent<Image>();
            if (icon != null) icon.color = on ? Color.white : MkTabIconOff;
            var lb = MT(p + "/Label");
            lb.fontStyle = on ? FontStyle.Bold : FontStyle.Normal;
            lb.color = on ? Color.white : MkTabText;
        }

        private void RefreshMetaWallets()
        {
            foreach (var s in new[] { MetaUiNames.Equip, MetaUiNames.Upgrade, MetaUiNames.Shop })
            {
                var g = HomeRootT.Find(s + "/Wallet/ChipGold/Text/Label") ?? HomeRootT.Find(s + "/Wallet/ChipGold/Text");
                var d = HomeRootT.Find(s + "/Wallet/ChipDiamond/Text/Label") ?? HomeRootT.Find(s + "/Wallet/ChipDiamond/Text");
                if (g != null) g.GetComponent<Text>().text = MetaText.Money(_meta.Wallet.Gold);
                if (d != null) d.GetComponent<Text>().text = MetaText.Money(_meta.Wallet.Diamond);
            }
        }

        /// <summary>One row per opened chest in the reward popup (rows past RewardRows are summed in the tail).</summary>
        private void FillRewardRows(string head, List<ChestResult> chests, string tail, bool forestReward)
        {
            var dim = MU(MetaUiNames.Reward);
            var headT = Child(dim, "Head")?.GetComponent<Text>();
            if (headT == null) return;            // scene without the skin: the List text is used
            headT.text = head ?? "";
            var content = dim.Find("Items/Content") as RectTransform;
            Child(content, "Count").GetComponent<Text>().text = chests.Count > 0 ? RewardChestCount(chests.Count, forestReward) : "";
            for (int i = 0; i < RewardRows; i++)
            {
                var row = content.Find("Row" + i);
                bool on = i < chests.Count;
                row.gameObject.SetActive(on);
                if (!on) continue;
                var c = chests[i];
                ShowSlot(row.Find("Slot"), c.Item);
                row.Find("Name").GetComponent<Text>().text = MetaText.Colored(c.Item, $"{RewardItemName(c.Item, forestReward)} {MetaText.Dots(c.Item.Rarity)}");
                // one tag: its pink plate (no text in the art) + its own Text in the selected language (QA đợt C: the old
                // extra "LocalizedText" overlapped "MỚI" and switched the plate off)
                var tag = row.Find("New");
                tag.gameObject.SetActive(!c.AutoSold);
                tag.GetComponent<Image>().enabled = true;
                var tagText = tag.Find("Text")?.GetComponent<Text>();
                if (tagText != null) tagText.text = MetaText.New;
                var extra = tag.Find("LocalizedText");
                if (extra != null) extra.gameObject.SetActive(false);
                var note = row.Find("Note") as RectTransform;
                var nt = note.GetComponent<Text>();
                SlotFiveUi.Place(note, c.AutoSold ? new Rect(100, 46, 280, 26) : new Rect(152, 46, 230, 26));
                nt.text = c.AutoSold ? $"<color={MkMissingHex}>{RewardAutoSold(c, forestReward)}</color>"
                    : c.Gold > 0 ? $"<color={MkLabelHex}>{RewardChestGold(c, forestReward)}</color>" : "";
            }
            content.sizeDelta = new Vector2(content.sizeDelta.x, 44 + Mathf.Min(chests.Count, RewardRows) * 92 + 8);
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, 0f);
            string t = tail ?? "";
            if (chests.Count > RewardRows) t = RewardMore(chests.Count - RewardRows, forestReward) + "\n" + t;
            Child(dim, "Tail").GetComponent<Text>().text = t;
        }
    }
}
