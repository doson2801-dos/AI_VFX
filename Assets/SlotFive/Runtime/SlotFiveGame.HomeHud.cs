using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>
    /// Home HUD v2 + Home background B (2026-12-04, art lead approved Docs/UI/home-hud-art/mockup/B_hud_bg_mist.png,
    /// layout + 9-slice in Docs/UI/home-hud-art/notes.md). Under Stage/HomeRoot/Forest:
    /// - BgMist: full screen T_SF_BgHome_Mist, first child (under every Home block). Home only: the Equip / Upgrade /
    ///   Shop screens keep their own background, and the fight never shows it (HomeRoot is off in a fight).
    /// - HomeHud: character plate (portrait under the plate, Lv badge, name, EXP track + fill) and two wallet chips
    ///   (Gold / Diamond icon + number). Replaces Forest/HeroChip and Forest/Wallet, which stay in the scene switched
    ///   off (EnsureForestBottom / MetaUiNames still look them up by name).
    /// Made once by ApplyHomeHud (edit time via EnsureSettingsUi / Slot Five → Build Scene, or at play when missing),
    /// bound by name. Art: Resources/SlotFive/Home. View only: data come from _fhero / _meta like before.
    /// </summary>
    public sealed partial class SlotFiveGame
    {
        public const string HomeHudName = "HomeHud", HomeBgName = "BgMist";
        private static readonly Color HomeHudOutline = SlotFiveColors.Hex(0x1A0628);
        private static readonly Color HomeExpTextColor = SlotFiveColors.Hex(0xC4FFAA);
        private static readonly Color HomeGoldTextColor = SlotFiveColors.Hex(0xFFE278);
        private static readonly Color HomeDiamondTextColor = SlotFiveColors.Hex(0x96F5FF);

        private Text _hWalletGold, _hWalletDiamond;

        private static Sprite HomeArt(string n) => Resources.Load<Sprite>("SlotFive/Home/T_SF_" + n);

        /// <summary>Makes Forest/BgMist and Forest/HomeHud when missing and switches the old chip / wallet off.
        /// Returns objects made (0 when already there, so hand edits are kept).</summary>
        private int ApplyHomeHud(Transform forest)
        {
            if (forest == null || HomeArt("PlateProfile") == null) return 0;
            int made = 0;
            if (forest.Find(HomeBgName) == null)
            {
                var bg = SlotFiveUi.Box(HomeBgName, forest, SlotFiveLayout.HomeBg, Color.white, HomeArt("BgHome_Mist"));
                bg.type = Image.Type.Simple;
                bg.raycastTarget = false;
                bg.transform.SetSiblingIndex(0);
                made++;
            }
            if (forest.Find(HomeHudName) == null)
            {
                BuildHomeHud(forest);
                made++;
            }
            foreach (var old in new[] { "HeroChip", "Wallet" })
            {
                var t = forest.Find(old);
                if (t != null && t.gameObject.activeSelf) { t.gameObject.SetActive(false); made++; }
            }
            return made;
        }

        private void BuildHomeHud(Transform forest)
        {
            var hud = SlotFiveUi.Node(HomeHudName, forest);
            SlotFiveUi.Place(hud, new Rect(0, 0, SlotFiveLayout.Width, SlotFiveLayout.ForestWallet.yMax + 2));
            var chip = forest.Find("HeroChip");
            if (chip != null) hud.SetSiblingIndex(chip.GetSiblingIndex() + 1);

            // character plate: Portrait -> Plate -> ExpTrack -> ExpFill -> text -> Badge + Lv
            var portrait = SlotFiveUi.Box("Portrait", hud, SlotFiveLayout.HomeHudPortrait, Color.white, HomeArt("Portrait_KimonoB"));
            portrait.preserveAspect = true;
            Sliced(SlotFiveUi.Box("Plate", hud, SlotFiveLayout.HomeHudPlate, Color.white, HomeArt("PlateProfile")), SlotFiveLayout.HomeHudPlatePpu);
            Sliced(SlotFiveUi.Box("ExpTrack", hud, SlotFiveLayout.HomeHudExpTrack, Color.white, HomeArt("ExpTrack")), SlotFiveLayout.HomeHudBarPpu);
            Sliced(SlotFiveUi.Box("ExpFill", hud, SlotFiveLayout.HomeHudExpFill, Color.white, HomeArt("ExpFill")), SlotFiveLayout.HomeHudBarPpu);
            HudText("Name", hud, SlotFiveLayout.HomeHudName, ForestText.HeroName, 15, Color.white, TextAnchor.MiddleLeft);
            HudText("Exp", hud, SlotFiveLayout.HomeHudExpText, "", 12, HomeExpTextColor, TextAnchor.MiddleRight);
            var badge = SlotFiveUi.Box("Badge", hud, SlotFiveLayout.HomeHudBadge, Color.white, HomeArt("BadgeLevel"));
            badge.preserveAspect = true;
            HudText("Lv", badge.transform, new Rect(0, 0, SlotFiveLayout.HomeHudBadge.width, SlotFiveLayout.HomeHudBadge.height), "", 12, Color.white, TextAnchor.MiddleCenter);

            // wallet chips: chip -> number -> icon (the icon overlaps the chip's left end)
            WalletChip(hud, "WalletGold", SlotFiveLayout.HomeWalletGold, SlotFiveLayout.HomeIconGold, "Icon_Gold", HomeGoldTextColor);
            WalletChip(hud, "WalletDiamond", SlotFiveLayout.HomeWalletDiamond, SlotFiveLayout.HomeIconDiamond, "Icon_Diamond", HomeDiamondTextColor);
        }

        private void WalletChip(Transform hud, string name, Rect chipR, Rect iconR, string icon, Color textColor)
        {
            var chip = SlotFiveUi.Box(name, hud, chipR, Color.white, HomeArt("ChipWallet"));
            Sliced(chip, SlotFiveLayout.HomeWalletPpu);
            HudText("Text", chip.transform, SlotFiveLayout.HomeWalletText, "0", 17, textColor, TextAnchor.MiddleRight);
            var ic = SlotFiveUi.Box(name + "Icon", hud, iconR, Color.white, HomeArt(icon));
            ic.preserveAspect = true;
        }

        private static void Sliced(Image img, float ppuMultiplier)
        {
            img.type = Image.Type.Sliced;
            img.fillCenter = true;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
        }

        private static Text HudText(string name, Transform parent, Rect r, string text, int size, Color color, TextAnchor anchor)
        {
            var holder = SlotFiveUi.Node(name, parent);
            SlotFiveUi.Place(holder, r);
            var t = SlotFiveUi.Label("Label", holder, text, size, color, anchor);
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = HomeHudOutline;
            o.effectDistance = size >= 15 ? new Vector2(2f, -2f) : new Vector2(1.5f, -1.5f);
            return t;
        }

        /// <summary>Binds the HUD refs used by RefreshForest (Lv, EXP fill / text) to HomeHud when it is there.</summary>
        private bool BindHomeHud()
        {
            var hud = _forest != null ? _forest.Find(HomeHudName) : null;
            if (hud == null || !hud.gameObject.activeSelf) { _hWalletGold = _hWalletDiamond = null; return false; }
            _fChipLv = Need<Text>(hud, "Badge/Lv/Label");
            _fExpFill = Need<Image>(hud, "ExpFill");
            _fChipExp = Need<Text>(hud, "Exp/Label");
            _hWalletGold = Need<Text>(hud, "WalletGold/Text/Label");
            _hWalletDiamond = Need<Text>(hud, "WalletDiamond/Text/Label");
            return true;
        }

        private bool HomeHudOn => _hWalletGold != null;

        /// <summary>EXP text + fill of the HUD v2 (fill hidden at 0, at least the 9-slice ends otherwise).</summary>
        private void RefreshHomeExp(int exp, int toNext)
        {
            float ratio = Mathf.Clamp01(exp / (float)Mathf.Max(1, toNext));
            _fChipExp.text = $"{exp}/{toNext}";
            var full = SlotFiveLayout.HomeHudExpFill;
            var er = _fExpFill.rectTransform;
            er.sizeDelta = new Vector2(Mathf.Max(SlotFiveLayout.HomeHudExpFillMin, full.width * ratio), full.height);
            _fExpFill.enabled = ratio > 0f;
        }

        private void RefreshHomeWallet()
        {
            if (!HomeHudOn || _meta == null) return;
            _hWalletGold.text = MetaText.Money(_meta.Wallet.Gold);
            _hWalletDiamond.text = MetaText.Money(_meta.Wallet.Diamond);
        }

        /// <summary>Puts InlineIconText on every Text under HomeRoot (MetaText.Sym tokens become icons). Returns added.</summary>
        public int EnsureCurrencyIcons()
        {
            if (Stage == null || HomeRootT == null) return 0;
            int n = 0;
            foreach (var t in HomeRootT.GetComponentsInChildren<Text>(true))
                if (t.GetComponent<InlineIconText>() == null) { t.gameObject.AddComponent<InlineIconText>(); n++; }
            return n;
        }
    }
}
