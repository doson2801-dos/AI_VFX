using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SlotFive.Tests
{
    /// <summary>QA acceptance for the meta UI layout (ux-spec 13, C10) and the name list of C11. Pure data: no scene is opened.
    /// Scene / Play checks (C11 - C15) are done by QA in the editor and reported in Docs/UI/slotfive-meta-tabs/qa/.</summary>
    public class MetaUiAcceptanceTests
    {
        private static readonly Rect Screen = new Rect(0, 0, 540, 960);

        private static Rect Offset(Rect r, Rect parent) => new Rect(parent.x + r.x, parent.y + r.y, r.width, r.height);

        [Test]
        public void C10a_TabBar_0_880_540_80_FourTabsContiguous_HomeWider()
        {
            Assert.AreEqual(new Rect(0, 880, 540, 80), SlotFiveLayout.MetaTabBar);
            var tabs = SlotFiveLayout.MetaTab;
            Assert.AreEqual(4, tabs.Length);
            float x = 0;
            foreach (var t in tabs)
            {
                Assert.AreEqual(x, t.x, 0.01f, "contiguous, no overlap / gap");
                Assert.AreEqual(0f, t.y);
                Assert.AreEqual(SlotFiveLayout.MetaTabBar.height, t.height);
                x = t.xMax;
            }
            Assert.AreEqual(540f, x, 0.01f, "total width 540");
            // Art lead 2026-12-04 (Docs/UI/meta-tabs-art): the 4 tabs are split evenly (was: Home wider than Equip).
            foreach (var t in tabs) Assert.AreEqual(135f, t.width, 0.01f, "even tabs 540 / 4");
        }

        [Test]
        public void C10b_ForestRects_AboveTheTabBar()
        {
            var top = new Dictionary<string, Rect>
            {
                ["HeroChip"] = SlotFiveLayout.ForestHeroChip, ["Card"] = SlotFiveLayout.ForestCard, ["Band"] = SlotFiveLayout.ForestBand,
                ["Slot"] = SlotFiveLayout.ForestSlot, ["SpinsText"] = SlotFiveLayout.ForestSpinsText, ["SpinBtn"] = SlotFiveLayout.ForestSpinBtn,
                ["Bag"] = SlotFiveLayout.ForestBag, ["HomeBtn"] = SlotFiveLayout.ForestHomeBtn, ["Wallet"] = SlotFiveLayout.ForestWallet,
            };
            foreach (var kv in top) Assert.LessOrEqual(kv.Value.yMax, 880f, kv.Key);
            Assert.IsFalse(SlotFiveLayout.ForestSpinBtn.Overlaps(SlotFiveLayout.ForestHomeBtn), "QUAY / NHẬN TÚI do not overlap");
            Assert.IsFalse(SlotFiveLayout.ForestHeroChip.Overlaps(SlotFiveLayout.ForestWallet), "hero chip / wallet chip do not overlap");
        }

        [Test]
        public void C10c_MetaButtons_AtLeast44x44()
        {
            var b = new Dictionary<string, Rect>();
            for (int i = 0; i < 4; i++) b["tab" + i] = new Rect(SlotFiveLayout.MetaTab[i].x, 0, SlotFiveLayout.MetaTab[i].width, SlotFiveLayout.MetaTabHeight - SlotFiveLayout.MetaTabPad);
            for (int i = 0; i < 6; i++) b["slot" + i] = SlotFiveLayout.MetaGearSlot[i];
            b["cell"] = new Rect(0, 0, SlotFiveLayout.MetaCell, SlotFiveLayout.MetaCell);
            b["equip"] = SlotFiveLayout.MetaGearEquip; b["sell"] = SlotFiveLayout.MetaGearSell; b["close"] = SlotFiveLayout.MetaGearClose;
            b["add"] = SlotFiveLayout.MetaRowAdd; b["train"] = SlotFiveLayout.MetaRowTrain;
            b["daily"] = SlotFiveLayout.MetaShopDaily; b["spins"] = SlotFiveLayout.MetaShopSpins;
            for (int t = 0; t < 3; t++) b["chest" + t] = SlotFiveLayout.MetaShopChest(t);
            b["rewardClose"] = SlotFiveLayout.MetaRewardClose;
            b["sellWhite"] = SlotFiveLayout.MetaSellWhite;
            Assert.IsFalse(Offset(SlotFiveLayout.MetaSellWhite, SlotFiveLayout.MetaBagHeader).Overlaps(SlotFiveLayout.MetaGrid), "BÁN TRẮNG does not cover the grid");
            foreach (var kv in b)
            {
                Assert.GreaterOrEqual(kv.Value.width, 44f, kv.Key + " width");
                Assert.GreaterOrEqual(kv.Value.height, 44f, kv.Key + " height");
            }
        }

        [Test]
        public void C10d_EveryMetaRect_Inside540x960()
        {
            var screen = SlotFiveLayout.MetaScreen;
            var all = new List<(string, Rect)>
            {
                ("bar", SlotFiveLayout.MetaTabBar), ("screen", screen), ("wallet", SlotFiveLayout.MetaWallet),
                ("toast", Offset(SlotFiveLayout.MetaToast, SlotFiveLayout.MetaTabBar)),
                ("equipTitle", SlotFiveLayout.MetaEquipTitle), ("heroArt", SlotFiveLayout.MetaHeroArt), ("statCard", SlotFiveLayout.MetaStatCard),
                ("bagHeader", SlotFiveLayout.MetaBagHeader), ("sellWhite", Offset(SlotFiveLayout.MetaSellWhite, SlotFiveLayout.MetaBagHeader)),
                ("grid", SlotFiveLayout.MetaGrid), ("detail", SlotFiveLayout.MetaDetail),
                ("upgradeTitle", SlotFiveLayout.MetaUpgradeTitle), ("free", SlotFiveLayout.MetaFreeCard), ("preview", SlotFiveLayout.MetaPreview), ("hint", SlotFiveLayout.MetaHint),
                ("shopTitle", SlotFiveLayout.MetaShopTitle), ("daily", SlotFiveLayout.MetaCardDaily), ("spins", SlotFiveLayout.MetaCardSpins),
                ("note", SlotFiveLayout.MetaShopNote), ("full", SlotFiveLayout.MetaShopFull),
                ("rewardWindow", SlotFiveLayout.MetaRewardWindow), ("rewardClose", SlotFiveLayout.MetaRewardClose),
            };
            for (int i = 0; i < 6; i++) all.Add(("slot" + i, SlotFiveLayout.MetaGearSlot[i]));
            for (int i = 0; i < 3; i++) { all.Add(("row" + i, SlotFiveLayout.MetaStatRow(i))); all.Add(("chestCard" + i, SlotFiveLayout.MetaCardChest(i))); all.Add(("chestBtn" + i, SlotFiveLayout.MetaShopChest(i))); }
            foreach (var r in new[] { SlotFiveLayout.MetaColCurrent, SlotFiveLayout.MetaColNew, SlotFiveLayout.MetaDeltaRow, SlotFiveLayout.MetaGearEquip, SlotFiveLayout.MetaGearSell, SlotFiveLayout.MetaGearClose })
                all.Add(("detailChild", Offset(r, SlotFiveLayout.MetaDetail)));
            foreach (var (name, r) in all)
            {
                Assert.GreaterOrEqual(r.xMin, Screen.xMin, name); Assert.GreaterOrEqual(r.yMin, Screen.yMin, name);
                Assert.LessOrEqual(r.xMax, Screen.xMax, name); Assert.LessOrEqual(r.yMax, Screen.yMax, name);
            }
            // screens stay above the tab bar
            foreach (var (name, r) in all.Where(a => a.Item1 != "bar" && a.Item1 != "toast"))
                Assert.LessOrEqual(r.yMax, SlotFiveLayout.MetaTabBar.y, name + " not under the tab bar");
        }

        [Test]
        public void C11a_NameList_NoDuplicates_NoChestRow_HasEveryScreen()
        {
            var all = MetaUiNames.All;
            Assert.AreEqual(all.Length, all.Distinct().Count(), "no duplicate path");
            Assert.IsFalse(all.Any(p => p.Contains("ChestRow")), "C13 d: no chest-open row");
            foreach (var s in new[] { "MetaTabs", "MetaEquip", "MetaUpgrade", "MetaShop", "MetaReward", "Forest/Wallet" }) CollectionAssert.Contains(all, s);
            foreach (var t in MetaUiNames.TabButtons) CollectionAssert.Contains(all, "MetaTabs/" + t);
            CollectionAssert.Contains(all, "MetaTabs/LockShade");
            CollectionAssert.Contains(all, "MetaEquip/DetailSheet/DeltaRow");
            for (int i = 0; i < 30; i++) CollectionAssert.Contains(all, "MetaEquip/Grid/Content/Cell" + i);
        }
    }
}
