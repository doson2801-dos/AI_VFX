using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>
    /// Gear tier art + level-up UI (plan_2026-12-05_todo.md 5 + 6, art lead approved Docs/UI/gear-tier-art): real item icons per
    /// slot x rarity x art set (Resources/SlotFive/Meta/Gear), stone / recipe chips next to "Túi đồ", and the NÂNG CẤP panel in
    /// the detail sheet (mockup/equip_detail_upgrade.png, upgrade_states.png: Lv / cap, bar with the 10-level marks, stat
    /// preview Lv -> Lv+1, cost cards, NÂNG CẤP + NÂNG ×n, MAX). Built into the Hierarchy by EnsureGearTierUi (menu Slot Five →
    /// Build Meta UI (tabs); only what is missing, older sheets moved only when still at their old place). View only: every
    /// button calls MetaState.UpgradeItem / UpgradeItemMany then redraws.
    /// </summary>
    public sealed partial class SlotFiveGame
    {
        private static readonly string[] GearSlotFile = { "Weapon", "Hat", "Armor", "Boots", "Ring", "Jade" };
        private static readonly Dictionary<string, Sprite> _gearIcons = new Dictionary<string, Sprite>();
        private static readonly Color UpGreen = SlotFiveColors.Hex(0x6EE07A), UpGold = SlotFiveColors.Hex(0xFFD54A),
            UpTrack = new Color(0.10f, 0.04f, 0.16f, 1f), UpTickDim = new Color(0.55f, 0.48f, 0.30f, 0.8f);
        private const float UpBarW = 420f;

        /// <summary>Icon of an item: Meta/Gear/T_SF_Gear_&lt;Slot&gt;_R&lt;rarity&gt;_&lt;art&gt;, the old one-per-slot icon when missing.</summary>
        public static Sprite GearIconSprite(GearItem it)
        {
            if (it == null) return null;
            string key = $"T_SF_Gear_{GearSlotFile[(int)it.Slot]}_R{(int)it.Rarity}_{Mathf.Clamp(it.Art, 0, GearItem.ArtCount - 1)}";
            if (!_gearIcons.TryGetValue(key, out var s) || s == null) _gearIcons[key] = s = Resources.Load<Sprite>("SlotFive/Meta/Gear/" + key);
            return s != null ? s : MArt(GearIcon[(int)it.Slot]);
        }

        // ------------------------------------------------------------ build (edit time / first play)

        /// <summary>Detail sheet v2 + NÂNG CẤP panel + stone / recipe chips, on a skinned scene. Returns objects made / moved.</summary>
        private int EnsureGearTierUi()
        {
            var eq = HomeRootT.Find(MetaUiNames.Equip);
            if (eq == null || HomeRootT.Find(MetaUiNames.Tabs + "/Divider1") == null || MArt("Panel") == null) return 0;   // needs the meta skin
            int n = 0;
            var sheet = eq.Find("DetailSheet");
            if (sheet != null)
            {
                if (MoveIfAt(sheet, SlotFiveLayout.MetaDetailOld, SlotFiveLayout.MetaDetail)) n++;
                if (sheet.Find("Title") is Transform t && MoveIfAt(t, SlotFiveLayout.MetaDetailTitleOld, SlotFiveLayout.MetaDetailTitle)) n++;
                foreach (var (name, old, now) in new[] { ("ColCurrent", SlotFiveLayout.MetaColCurrentOld, SlotFiveLayout.MetaColCurrent),
                             ("ColNew", SlotFiveLayout.MetaColNewOld, SlotFiveLayout.MetaColNew) })
                {
                    var col = sheet.Find(name);
                    if (col == null || !MoveIfAt(col, old, now)) continue;
                    n++;
                    var tx = col.Find("Text")?.GetComponent<Text>();      // name, rarity + cap, lines under the 76 px slot
                    if (tx != null) { SlotFiveUi.Place(tx.rectTransform, new Rect(6, 122, now.width - 12, now.height - 126)); BestFit(tx, 10, 16); }
                }
                var delta = sheet.Find("DeltaRow");
                if (delta != null && MoveIfAt(delta, SlotFiveLayout.MetaDeltaRowOld, SlotFiveLayout.MetaDeltaRow))
                {
                    n++;
                    var tx = delta.Find("Text")?.GetComponent<Text>();
                    if (tx != null) { SlotFiveUi.Place(tx.rectTransform, new Rect(12, 4, SlotFiveLayout.MetaDeltaRow.width - 24, SlotFiveLayout.MetaDeltaRow.height - 8)); BestFit(tx, 10, 17); }
                }
                foreach (var (name, old, now) in new[] { ("sf-gear-equip", SlotFiveLayout.MetaGearEquipOld, SlotFiveLayout.MetaGearEquip),
                             ("sf-gear-sell", SlotFiveLayout.MetaGearSellOld, SlotFiveLayout.MetaGearSell), ("sf-gear-close", SlotFiveLayout.MetaGearCloseOld, SlotFiveLayout.MetaGearClose) })
                    if (sheet.Find(name) is Transform b && MoveIfAt(b, old, now)) n++;
                if (sheet.Find("Upgrade") == null) { BuildUpgradePanel(sheet); n++; }
            }
            n += BuildMaterialChips(eq.Find("BagHeader/Materials"));
            n += FixBagHeader(eq.Find("BagHeader"));
            return n;
        }

        /// <summary>QA đợt D: the bag text (longer in English) must not run under the stone chip. Text 0..146 with best fit, chips
        /// moved right (each only when still at its old place, hand edits kept).</summary>
        private static int FixBagHeader(Transform header)
        {
            if (header == null) return 0;
            int n = 0;
            var tx = header.Find("Text");
            if (tx != null && MoveIfAt(tx, SlotFiveLayout.MetaBagTextOld, SlotFiveLayout.MetaBagText))
            {
                n++;
                var t = tx.GetComponent<Text>();
                BestFit(t, 11, 18);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            var mats = header.Find("Materials") as RectTransform;
            if (mats == null) return n;
            var at = TopLeftRect(mats);
            Rect Local(Rect r) => new Rect(r.x - at.x, r.y - at.y, r.width, r.height);
            if (mats.Find("ChipStone") is Transform cs && MoveIfAt(cs, Local(SlotFiveLayout.MetaChipStoneOld), Local(SlotFiveLayout.MetaChipStone))) n++;
            if (mats.Find("ChipRecipe") is Transform cr && MoveIfAt(cr, Local(SlotFiveLayout.MetaChipRecipeOld), Local(SlotFiveLayout.MetaChipRecipe))) n++;
            return n;
        }

        private static void BestFit(Text t, int min, int max)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = max;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private static Button UpButton(string name, Transform parent, Rect r, BtnRole role)
        {
            var b = SlotFiveUi.Button(name, parent, r, "", 20, Color.white, Color.white, out var label, out var img);
            b.transition = Selectable.Transition.None;
            SlotFiveUi.Place(label.rectTransform, new Rect(6, 2, r.width - 12, r.height - 6));
            label.supportRichText = true;
            label.fontStyle = FontStyle.Bold;
            label.lineSpacing = 0.85f;
            TextOutline(label, 1.5f);
            SkinButton(b, role, true);
            return b;
        }

        private static void CostCard(string name, Transform parent, Rect r, Sprite icon)
        {
            var card = SlotFiveUi.Box(name, parent, r, Color.white, MArt("PanelInset"));
            Art(card, MArt("PanelInset"), PpuInset);
            var ic = SlotFiveUi.Box("Icon", card.transform, new Rect(6, 4, 48, 48), Color.white, icon);
            ic.preserveAspect = true;
            MkText("Name", card.transform, new Rect(60, 4, r.width - 64, 22), "", 15, MkLabel, TextAnchor.MiddleLeft, false, 1f);
            var v = MkText("Value", card.transform, new Rect(60, 26, r.width - 64, 26), "", 18, Color.white, TextAnchor.MiddleLeft);
            BestFit(v, 11, 18);
        }

        private void BuildUpgradePanel(Transform sheet)
        {
            var panel = SlotFiveUi.Box("Upgrade", sheet, SlotFiveLayout.MetaUpPanel, Color.white, MArt("PanelInset"));
            Art(panel, MArt("PanelInset"), PpuInset);
            panel.raycastTarget = true;
            var p = panel.transform;
            MkText("Title", p, SlotFiveLayout.MetaUpTitle, MetaText.UpgradeTitle, 21, MkGold, TextAnchor.MiddleLeft, true, 2f);
            MkText("Level", p, SlotFiveLayout.MetaUpLevel, "", 19, Color.white, TextAnchor.MiddleRight);
            // level bar: track, fill, 9 marks (a mark every 10 levels = the level-ups that need a recipe)
            var bar = SlotFiveUi.Place(SlotFiveUi.Node("Bar", p), SlotFiveLayout.MetaUpBar);
            var track = SlotFiveUi.Box("Track", bar, new Rect(0, 0, UpBarW, SlotFiveLayout.MetaUpBar.height), UpTrack, SlotFiveUi.Rounded);
            track.type = Image.Type.Sliced;
            track.gameObject.AddComponent<Outline>().effectColor = new Color(0.45f, 0.32f, 0.62f, 1f);
            var fill = SlotFiveUi.Box("Fill", bar, new Rect(0, 1, UpBarW * 0.3f, SlotFiveLayout.MetaUpBar.height - 2), UpGreen, SlotFiveUi.Rounded);
            fill.type = Image.Type.Sliced;
            for (int k = 1; k <= 9; k++)
                SlotFiveUi.Box("Tick" + k, bar, new Rect(UpBarW * k / 10f - 1f, -5, 2, SlotFiveLayout.MetaUpBar.height + 10), UpGold);
            var pv = MkText("Preview", p, SlotFiveLayout.MetaUpPreview, "", 18, Color.white, TextAnchor.UpperLeft, true, 1f);
            BestFit(pv, 10, 19);
            pv.lineSpacing = 1.05f;
            MkText("CostHead", p, SlotFiveLayout.MetaUpCostHead, "", 17, Color.white, TextAnchor.MiddleLeft);
            CostCard("CardStone", p, SlotFiveLayout.MetaUpCardStone, MArt("Icon_Stone_64"));
            CostCard("CardRecipe", p, SlotFiveLayout.MetaUpCardRecipe, MArt("Icon_Recipe_64"));
            UpButton("sf-gear-up", p, SlotFiveLayout.MetaUpBtn, BtnRole.Green);
            UpButton("sf-gear-upmany", p, SlotFiveLayout.MetaUpMany, BtnRole.Gold);
            // MAX: one gray plate (no action) + message
            var mx = SlotFiveUi.Box("MaxBtn", p, SlotFiveLayout.MetaUpMaxBtn, Color.white, MArt("Btn_Disabled"));
            Art(mx, MArt("Btn_Disabled"), 72f / SlotFiveLayout.MetaUpMaxBtn.height);
            var ml = MkText("Label", mx.transform, new Rect(6, 2, SlotFiveLayout.MetaUpMaxBtn.width - 12, SlotFiveLayout.MetaUpMaxBtn.height - 6), "", 20, MkOffText, TextAnchor.MiddleCenter);
            ml.lineSpacing = 0.85f;
            var msg = MkText("MaxMsg", p, SlotFiveLayout.MetaUpMaxMsg, "", 17, Color.white, TextAnchor.MiddleCenter, true, 1f);
            BestFit(msg, 11, 17);
            MkText("MaxLine", p, SlotFiveLayout.MetaUpMaxLine, "", 19, Color.white, TextAnchor.MiddleCenter);
            var hint = MkText("MaxHint", p, SlotFiveLayout.MetaUpMaxHint, "", 15, MkLabel, TextAnchor.MiddleCenter, false, 1f);
            BestFit(hint, 10, 15);
            foreach (var n in new[] { "MaxBtn", "MaxMsg", "MaxLine", "MaxHint" }) p.Find(n).gameObject.SetActive(false);
        }

        /// <summary>BagHeader/Materials: the text chip becomes 2 chips with the stone / recipe icon (mockup equip.png).</summary>
        private static int BuildMaterialChips(Transform mats)
        {
            if (mats == null || mats.Find("ChipStone") != null) return 0;
            var img = mats.GetComponent<Image>();
            if (img != null) { img.sprite = null; img.color = new Color(0, 0, 0, 0); }
            var t = mats.Find("Text"); if (t != null) t.gameObject.SetActive(false);
            var at = TopLeftRect((RectTransform)mats);
            foreach (var (nm, r, icon) in new[] { ("ChipStone", SlotFiveLayout.MetaChipStone, "Icon_Stone_64"), ("ChipRecipe", SlotFiveLayout.MetaChipRecipe, "Icon_Recipe_64") })
            {
                var local = new Rect(r.x - at.x, r.y - at.y, r.width, r.height);
                var chip = SlotFiveUi.Box(nm, mats, local, Color.white, HomeArt("ChipWallet"));
                Art(chip, HomeArt("ChipWallet"), PpuWalletChip);
                chip.raycastTarget = false;
                MkText("Text", chip.transform, new Rect(22, 0, r.width - 30, r.height), "0", 15, Color.white, TextAnchor.MiddleRight);
                var ic = SlotFiveUi.Box("Icon", chip.transform, new Rect(-8, -3, 32, 32), Color.white, MArt(icon));
                ic.preserveAspect = true;
                ic.raycastTarget = false;
            }
            return 1;
        }

        // ------------------------------------------------------------ refresh (play)

        private static string Up(string s) => $"<color={MkUpHex}>{s}</color>";

        /// <summary>Main line Lv -> Lv+1 (mockup: "Tấn công 18 → 19 ▲ +1"). A whole stat whose rounded value does not move this
        /// level (QA đợt D: "22 → 22") shows its real value to 1 decimal ("22,4 → 22,9 ▲ +0,5"); the formula is unchanged.</summary>
        private string PreviewMain(GearItem it, GearItem next)
        {
            var k = it.Main.Kind;
            string a = MetaText.Val(it.Main), b = MetaText.Val(next.Main), d = "";
            float diff = next.Main.Value - it.Main.Value;
            if (GearFactory.IsWhole(k) && Mathf.Abs(diff) < 0.5f)
            {
                double r0 = _meta.Factory.MainRaw(it.Slot, it.Rarity, it.Level), r1 = _meta.Factory.MainRaw(it.Slot, it.Rarity, next.Level);
                a = MetaText.Dec1(r0); b = MetaText.Dec1(r1);
                if (r1 - r0 > 0.049) d = "   " + Up("▲ +" + MetaText.Dec1(r1 - r0));
            }
            else if (diff > 0.049f) d = "   " + Up("▲ +" + (GearFactory.IsWhole(k) ? Mathf.RoundToInt(diff).ToString() : MetaText.Dec(diff) + "%"));
            return $"<size=19><color=#E6DAF6>{MetaText.Kind(k)}</color>  {a}  →  {Up(b)}{d}</size>";
        }

        /// <summary>Sub lines in one compact line: only the ones that go up this level ("▲ +0,1% Chí mạng · ..."), or a note.</summary>
        private string PreviewSubs(GearItem it, GearItem next)
        {
            if (it.Subs.Count == 0) return "";
            var parts = new List<string>();
            for (int i = 0; i < it.Subs.Count && i < next.Subs.Count; i++)
            {
                float diff = next.Subs[i].Value - it.Subs[i].Value;
                if (diff < 0.049f) continue;
                var k = it.Subs[i].Kind;
                parts.Add(Up("▲ +" + (GearFactory.IsWhole(k) ? Mathf.RoundToInt(diff).ToString() : MetaText.Dec(diff) + "%") + " " + MetaText.Kind(k)));
            }
            string body = parts.Count > 0 ? string.Join("  ·  ", parts) : L("up.subs.same");
            return $"\n<size=15><color={MkLabelHex}>{LF("up.subs", body)}</color></size>";
        }

        /// <summary>Why NÂNG ×n is off (fewer than 2 level-ups paid for): what is missing for 2 in a row.</summary>
        private string ManyMissing(GearItem it)
        {
            int lv = it.Level, cap = _meta.LevelCap(it);
            if (cap - lv < 2) return L("up.many.last");
            var c = _meta.Upgrade.Cost(lv) + _meta.Upgrade.Cost(lv + 1);
            if (_meta.Stone < c.Stone) return $"<color={MkMissingHex}>{LF("up.many.needstone", c.Stone - _meta.Stone)}</color> {MetaText.Sym(Currency.Stone)}";
            if (_meta.Recipe < c.Recipe) return $"<color={MkMissingHex}>{LF("up.many.needrecipe", c.Recipe - _meta.Recipe)}</color> {MetaText.Sym(Currency.Recipe)}";
            return $"<color={MkMissingHex}>{LF("up.many.needgold", MetaText.Money(c.Gold - _meta.Gold))}</color> {MetaText.Sym(Currency.Gold)}";
        }

        private void RefreshUpgradePanel(GearItem it)
        {
            var p = MU(MetaUiNames.Equip + "/DetailSheet/Upgrade");
            if (p == null || it == null) return;
            int lv = it.Level, cap = _meta.LevelCap(it);
            bool max = lv >= cap;
            p.Find("Title").GetComponent<Text>().text = L("up.title");
            p.Find("Level").GetComponent<Text>().text = LF("up.level", lv, cap);
            // bar
            var fill = (RectTransform)p.Find("Bar/Fill");
            float w = Mathf.Max(6f, UpBarW * Mathf.Clamp01(lv / (float)cap));
            SlotFiveUi.Place(fill, new Rect(0, 1, w, SlotFiveLayout.MetaUpBar.height - 2));
            fill.GetComponent<Image>().color = max ? UpGold : UpGreen;
            int every = Mathf.Max(1, _meta.Upgrade.RecipeEvery);
            for (int k = 1; k <= 9; k++)
            {
                var tick = (RectTransform)p.Find("Bar/Tick" + k);
                int m = k * every;
                bool on = m < cap;
                tick.gameObject.SetActive(on);
                if (!on) continue;
                SlotFiveUi.Place(tick, new Rect(UpBarW * m / cap - 1f, -5, 2, SlotFiveLayout.MetaUpBar.height + 10));
                tick.GetComponent<Image>().color = max ? new Color(0.55f, 0.42f, 0.1f, 1f) : m > lv ? UpGold : UpTickDim;
            }
            foreach (var n in new[] { "Preview", "CostHead", "CardStone", "CardRecipe", "sf-gear-up", "sf-gear-upmany" }) p.Find(n).gameObject.SetActive(!max);
            foreach (var n in new[] { "MaxBtn", "MaxMsg", "MaxLine", "MaxHint" }) p.Find(n).gameObject.SetActive(max);
            if (max)
            {
                p.Find("MaxMsg").GetComponent<Text>().text = LF("up.max.msg", MetaText.Colored(it, MetaText.Rarity[(int)it.Rarity]), cap);
                p.Find("MaxLine").GetComponent<Text>().text = $"{MetaText.Kind(it.Main.Kind)} {MetaText.Val(it.Main)}";
                p.Find("MaxHint").GetComponent<Text>().text = L(it.Rarity == GearRarity.Gold ? "up.max.hint.top" : "up.max.hint");   // top rarity: nothing higher to swap to
                p.Find("MaxBtn/Label").GetComponent<Text>().text = L("up.max") + $"\n<size=15>{LF("up.level", lv, cap)}</size>";
                return;
            }
            // preview Lv -> Lv+1
            var next = _meta.PreviewLevel(it, lv + 1);
            p.Find("Preview").GetComponent<Text>().text = PreviewMain(it, next) + PreviewSubs(it, next);
            p.Find("CostHead").GetComponent<Text>().text = LF("up.cost", lv, lv + 1);
            // cost cards
            var cost = _meta.UpgradeCost(it);
            string Have(int have, int need) => $"<color={(have >= need ? MkUpHex : MkMissingHex)}>{MetaText.Money(have)}</color>";
            var cs = p.Find("CardStone");
            cs.Find("Name").GetComponent<Text>().text = L("up.stone");
            cs.Find("Value").GetComponent<Text>().text = LF("up.need", cost.Stone, Have(_meta.Stone, cost.Stone));
            var cr = p.Find("CardRecipe");
            cr.Find("Name").GetComponent<Text>().text = L("up.recipe");
            var crv = cr.Find("Value").GetComponent<Text>();
            bool needRecipe = cost.Recipe > 0;
            cr.Find("Icon").GetComponent<Image>().color = new Color(1f, 1f, 1f, needRecipe ? 1f : 0.45f);
            if (needRecipe) crv.text = LF("up.need", cost.Recipe, Have(_meta.Recipe, cost.Recipe));
            else
            {
                int m = (lv / every + 1) * every;     // next level whose level-up needs a recipe
                crv.text = $"<size=14><color={MkLabelHex}>" + (m < cap ? LF("up.recipe.later", m) : LF("up.recipe.none", cap)) + "</color></size>";
            }
            // NÂNG CẤP (+1)
            var op = _meta.CanUpgradeItem(it);
            string upPath = MetaUiNames.Equip + "/DetailSheet/Upgrade/sf-gear-up";
            string sub;
            switch (op)
            {
                case GearOp.NoStone: sub = $"<color={MkMissingHex}>{LF("up.missing", cost.Stone - _meta.Stone)}</color> {MetaText.Sym(Currency.Stone)}"; break;
                case GearOp.NoRecipe: sub = $"<color={MkMissingHex}>{LF("up.missing", cost.Recipe - _meta.Recipe)}</color> {MetaText.Sym(Currency.Recipe)}"; break;
                case GearOp.NoGold: sub = $"<color={MkMissingHex}>{LF("up.missing", MetaText.Money(cost.Gold - _meta.Gold))}</color> {MetaText.Sym(Currency.Gold)}"; break;
                default: sub = LF("up.next", lv + 1); break;
            }
            MT(upPath + "/Label").text = L("up.btn") + $"\n<size=15>{sub}</size>";
            SetOn(upPath, op == GearOp.Ok);
            // NÂNG ×n (n >= 2)
            int runs = _meta.UpgradeRun(it, out var total);
            string manyPath = MetaUiNames.Equip + "/DetailSheet/Upgrade/sf-gear-upmany";
            if (runs >= 2)
            {
                string price = $"{total.Stone} {MetaText.Sym(Currency.Stone)}" + (total.Recipe > 0 ? $" {total.Recipe} {MetaText.Sym(Currency.Recipe)}" : "")
                    + (total.Gold > 0 ? $" {MetaText.Money(total.Gold)} {MetaText.Sym(Currency.Gold)}" : "");
                MT(manyPath + "/Label").text = LF("up.many", runs) + $"\n<size=15>{LF("up.many.cost", price)}</size>";
            }
            else MT(manyPath + "/Label").text = LF("up.many", 2) + $"\n<size=15>{ManyMissing(it)}</size>";
            SetOn(manyPath, runs >= 2);
        }

        // ------------------------------------------------------------ actions

        /// <summary>NÂNG CẤP (+1 Lv) or NÂNG ×n (every level-up the wallet pays for, at least 2). Bag or worn item; the sheet stays.</summary>
        private void DetailUpgrade(bool many)
        {
            var it = _detailId >= 0 ? _meta?.FindItem(_detailId) : null;
            if (it == null) return;
            if (many)
            {
                int n = _meta.UpgradeRun(it, out _);
                if (n < 2) { Toast(ManyMissing(it)); return; }
                _meta.UpgradeItemMany(it.Id, n);
                Toast(LF("up.toast.many", n, it.Level));
            }
            else
            {
                var cost = _meta.UpgradeCost(it);
                switch (_meta.UpgradeItem(it.Id))
                {
                    case GearOp.Ok: Toast(LF("up.toast", it.Level)); break;
                    case GearOp.MaxLevel: Toast(L("up.max")); return;
                    case GearOp.NoStone: Toast(LF("up.missing", cost.Stone - _meta.Stone) + " " + MetaText.Sym(Currency.Stone)); return;
                    case GearOp.NoRecipe: Toast(LF("up.missing", cost.Recipe - _meta.Recipe) + " " + MetaText.Sym(Currency.Recipe)); return;
                    case GearOp.NoGold: Toast(LF("up.missing", MetaText.Money(cost.Gold - _meta.Gold)) + " " + MetaText.Sym(Currency.Gold)); return;
                    default: return;
                }
            }
            MetaChanged();
        }

        // ------------------------------------------------------------ QA / dev seams

        /// <summary>Opens the detail sheet of an item by id (bag or worn). Play / QA.</summary>
        public bool OpenGearDetail(int id)
        {
            var it = _meta?.FindItem(id);
            if (it == null || !MetaBound) return false;
            _detailWorn = _meta.Loadout.IsWorn(id);
            _detailId = id;
            RefreshMeta();
            return true;
        }

        /// <summary>Same as the NÂNG CẤP / NÂNG ×n buttons. Play / QA.</summary>
        public void UpgradeOpenItem(bool many) => DetailUpgrade(many);
    }
}
