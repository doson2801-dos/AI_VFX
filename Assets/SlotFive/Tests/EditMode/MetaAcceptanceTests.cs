using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>
    /// QA acceptance tests for the meta tabs (Docs/UI/slotfive-meta-tabs/ux-spec.md section 13, C1 - C9) plus the
    /// art lead decisions of 2026-12-03 (two currencies, prices in Diamond, chest gold, old chests at hero level),
    /// which override the older spec text. Pure logic only: MemorySaveStore, fixed seeds, no PlayerPrefs, no scene.
    /// UI criteria (C10 - C15) are checked in Play / screenshots in the final acceptance pass.
    /// </summary>
    public class MetaAcceptanceTests
    {
        private const int Seed = 20261203;

        // ============================================================ helpers

        private static MetaState NewState(int level = 1, int seed = Seed, ForestWalk walk = null)
        {
            var hero = new ForestHero { Level = level };
            return new MetaState(new MetaRules(), hero, seed, n => { if (walk != null) walk.SpinsLeft += n; });
        }

        private static GearItem AddItem(MetaState s, GearSlot slot, GearRarity rarity, int level)
        {
            var it = s.Factory.Make(slot, rarity, level);
            it.Id = s.NextId++;
            Assert.IsTrue(s.Inventory.Add(it), "fixture: inventory has room");
            return it;
        }

        /// <summary>Fills the inventory up to `count` items with plain White Lv1 filler (unique ids).</summary>
        private static void FillInventory(MetaState s, int count)
        {
            while (s.Inventory.Count < count)
                s.Inventory.Items.Add(new GearItem
                {
                    Id = s.NextId++, Slot = GearSlot.Boots, Rarity = GearRarity.White, Level = 1,
                    Main = new GearLine(GearStatKind.DodgePct, 1.5f),
                });
        }

        private static ForestWalk WalkWithPending(ForestTier tier, ForestRules rules = null)
        {
            var w = new ForestWalk(rules, Seed);
            w.Step = 10;
            w.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = tier, Step = 10 };
            return w;
        }

        private static void AssertSameStats(FighterStats expected, FighterStats actual, string because = "")
        {
            Assert.AreEqual(expected.maxHp, actual.maxHp, "maxHp " + because);
            Assert.AreEqual(expected.maxMp, actual.maxMp, "maxMp " + because);
            Assert.AreEqual(expected.attack, actual.attack, "attack " + because);
            Assert.AreEqual(expected.critPct, actual.critPct, 1e-4, "critPct " + because);
            Assert.AreEqual(expected.accuracyPct, actual.accuracyPct, 1e-4, "accuracyPct " + because);
            Assert.AreEqual(expected.dodgePct, actual.dodgePct, 1e-4, "dodgePct " + because);
            Assert.AreEqual(expected.armor, actual.armor, "armor " + because);
            Assert.AreEqual(expected.levelScale, actual.levelScale, 1e-5, "levelScale " + because);
        }

        private static void AssertSameItem(GearItem a, GearItem b)
        {
            Assert.IsNotNull(b, $"item {a.Id} missing after load");
            Assert.AreEqual(a.Id, b.Id, "id");
            Assert.AreEqual(a.Slot, b.Slot, $"slot of {a.Id}");
            Assert.AreEqual(a.Rarity, b.Rarity, $"rarity of {a.Id}");
            Assert.AreEqual(a.Level, b.Level, $"level of {a.Id}");
            Assert.AreEqual(a.Main.Kind, b.Main.Kind, $"main kind of {a.Id}");
            Assert.AreEqual(a.Main.Value, b.Main.Value, 1e-5, $"main value of {a.Id}");
            Assert.AreEqual(a.IsNew, b.IsNew, $"IsNew of {a.Id}");
            CollectionAssert.AreEqual(a.Subs.Select(l => l.Kind).ToArray(), b.Subs.Select(l => l.Kind).ToArray(), $"sub kinds of {a.Id}");
            CollectionAssert.AreEqual(a.Subs.Select(l => l.Value).ToArray(), b.Subs.Select(l => l.Value).ToArray(), $"sub values of {a.Id}");
        }

        // ============================================================ C1 TabBarModel

        [Test]
        public void C1a_Init_SelectedHome_Visible_Unlocked_NoBadge()
        {
            var m = new TabBarModel();
            Assert.AreEqual(MetaTab.Home, m.Selected);
            Assert.IsTrue(m.Visible);
            Assert.IsFalse(m.Locked);
            Assert.AreEqual(4, m.Badges.Length);
            Assert.IsFalse(m.Badges.Any(b => b));
        }

        [Test]
        public void C1b_TrySelectEquip_WhenOpen_SelectsEquip()
        {
            var m = new TabBarModel();
            Assert.IsTrue(m.TrySelect(MetaTab.Equip));
            Assert.AreEqual(MetaTab.Equip, m.Selected);
            foreach (MetaTab t in Enum.GetValues(typeof(MetaTab)))
            {
                Assert.IsTrue(m.TrySelect(t), t.ToString());
                Assert.AreEqual(t, m.Selected);
            }
        }

        [Test]
        public void C1c_Locked_TrySelectFalse_SelectionUnchanged()
        {
            var m = new TabBarModel();
            m.TrySelect(MetaTab.Upgrade);
            m.Locked = true;
            foreach (MetaTab t in Enum.GetValues(typeof(MetaTab)))
            {
                Assert.IsFalse(m.TrySelect(t), t.ToString());
                Assert.AreEqual(MetaTab.Upgrade, m.Selected);
            }
        }

        [Test]
        public void C1d_Hidden_TrySelectFalse()
        {
            var m = new TabBarModel { Visible = false };
            foreach (MetaTab t in Enum.GetValues(typeof(MetaTab)))
                Assert.IsFalse(m.TrySelect(t), t.ToString());
            Assert.AreEqual(MetaTab.Home, m.Selected);
        }

        [Test]
        public void C1e_ForceHome_AlwaysHome_AndUnlocks()
        {
            var m = new TabBarModel();
            m.TrySelect(MetaTab.Shop);
            m.Locked = true;
            m.Visible = false;
            m.ForceHome();
            Assert.AreEqual(MetaTab.Home, m.Selected);
            Assert.IsFalse(m.Locked);
            Assert.IsFalse(m.Visible, "ForceHome leaves visibility to the view (hidden in a fight)");
            m.Visible = true;
            Assert.IsTrue(m.TrySelect(MetaTab.Equip), "usable again after ForceHome");
        }

        [Test]
        public void C1f_Badges_SetAndClear_IndependentPerTab()
        {
            var m = new TabBarModel();
            var tabs = (MetaTab[])Enum.GetValues(typeof(MetaTab));
            foreach (var on in tabs)
            {
                m.SetBadge(on, true);
                foreach (var t in tabs) Assert.AreEqual(t == on, m.Badge(t), $"set {on}, read {t}");
                m.SetBadge(on, false);
                Assert.IsFalse(tabs.Any(m.Badge), $"cleared {on}");
            }
            m.SetBadge(MetaTab.Equip, true);
            m.SetBadge(MetaTab.Shop, true);
            m.SetBadge(MetaTab.Equip, false);
            Assert.IsTrue(m.Badge(MetaTab.Shop));
        }

        [Test]
        public void C1g_NextPrev_ClampAtEnds_NoWrap()
        {
            var m = new TabBarModel();
            Assert.AreEqual(MetaTab.Upgrade, m.Next);
            Assert.AreEqual(MetaTab.Equip, m.Prev);
            m.TrySelect(MetaTab.Equip);
            Assert.AreEqual(MetaTab.Equip, m.Prev, "no wrap to Shop");
            m.TrySelect(MetaTab.Shop);
            Assert.AreEqual(MetaTab.Shop, m.Next, "no wrap to Equip");
        }

        // ============================================================ C2 gold in the forest bag

        [TestCase(ForestTier.Normal, 20)]
        [TestCase(ForestTier.Elite, 60)]
        [TestCase(ForestTier.Chief, 150)]
        [TestCase(ForestTier.King, 400)]
        public void C2a_WinMonster_AddsGoldToBag_20_60_150_400(ForestTier tier, int gold)
        {
            var w = WalkWithPending(tier);
            w.Bag.Gold = 7;
            w.FightEnded(true);
            Assert.AreEqual(7 + gold, w.Bag.Gold);
        }

        [Test]
        public void C2b_LoseShare_100GoldLeaves70_1GoldLeaves0()
        {
            var w = new ForestWalk(null, Seed);
            w.Bag.Gold = 100; w.LoseShare(); Assert.AreEqual(70, w.Bag.Gold);
            w.Bag.Gold = 1; w.LoseShare(); Assert.AreEqual(0, w.Bag.Gold, "ceil(0.3) = 1");
            w.Bag.Gold = 0; w.LoseShare(); Assert.AreEqual(0, w.Bag.Gold, "never negative");
        }

        [Test]
        public void C2c_TakeHome_MovesBagGoldToWallet_ClearEmptiesGold()
        {
            var hero = new ForestHero();
            var wallet = new MetaWallet();
            wallet.Add(Currency.Gold, 40);
            var bag = new ForestBag { Gold = 230 };
            hero.TakeHome(bag, wallet);
            Assert.AreEqual(270, wallet.Gold);
            bag.Clear();
            Assert.AreEqual(0, bag.Gold);
            Assert.IsTrue(bag.Empty);

            var s = NewState();
            var bag2 = new ForestBag { Gold = 55 };
            var r = s.ClaimBag(bag2);
            Assert.AreEqual(55, r.Gold);
            Assert.AreEqual(55, s.Gold);
            Assert.AreEqual(0, bag2.Gold, "ClaimBag clears the bag");
        }

        [Test]
        public void C2d_BagEmpty_CountsGold()
        {
            var bag = new ForestBag();
            Assert.IsTrue(bag.Empty);
            bag.Gold = 1;
            Assert.IsFalse(bag.Empty);
        }

        [Test]
        public void C2e_OldForestWalkTests_StillPresent()
        {
            // The 9 old cases must still pass: they run in the same EditMode suite. Here: they were not deleted / renamed away.
            int n = typeof(ForestWalkTests).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Count(m => m.GetCustomAttributes(typeof(TestAttribute), false).Length > 0);
            Assert.GreaterOrEqual(n, 9);
        }

        // ============================================================ C3 chests in the bag

        [TestCase(8, 0.3f, ForestChest.Wood)]
        [TestCase(14, 0.5f, ForestChest.Silver)]
        [TestCase(26, 0.9f, ForestChest.Gold)]
        public void C3a_RollChest_TierByDepth_LevelIsNormalLevelOfDepth(int stepBefore, float depth, ForestChest tier)
        {
            var rules = new ForestRules { WMonster = 0, WExp = 0, WStat = 0, WChest = 1 };
            var w = new ForestWalk(rules, Seed) { Step = stepBefore };
            var roll = w.Roll();
            Assert.AreEqual(ForestEvent.Chest, roll.Event);
            Assert.AreEqual(depth, w.Depth, 1e-4);
            Assert.AreEqual(tier, roll.Chest);
            var entry = w.Bag.ChestList.Single();
            Assert.AreEqual(tier, entry.Tier);
            Assert.AreEqual(w.LevelOf(ForestTier.Normal, w.Depth), entry.Level);
            Assert.That(entry.Level, Is.InRange(rules.NormalLvFrom, rules.NormalLvTo));
            Assert.AreEqual(GearRarity.White, entry.MinRarity);
        }

        [Test]
        public void C3b_WinChief_AddsGoldChest_AtChiefLv()
        {
            var w = WalkWithPending(ForestTier.Chief);
            w.FightEnded(true);
            var e = w.Bag.ChestList.Single();
            Assert.AreEqual(ForestChest.Gold, e.Tier);
            Assert.AreEqual(w.Rules.ChiefLv, e.Level);
            Assert.AreEqual(16, e.Level);
        }

        [Test]
        public void C3c_WinKing_AddsGoldChest_MinRarityPurple()
        {
            var w = WalkWithPending(ForestTier.King);
            w.FightEnded(true);
            var e = w.Bag.ChestList.Single();
            Assert.AreEqual(ForestChest.Gold, e.Tier);
            Assert.AreEqual(w.Rules.KingLv, e.Level);
            Assert.AreEqual(GearRarity.Purple, e.MinRarity);
            Assert.IsTrue(w.Cleared);
        }

        [Test]
        public void C3d_LoseShare_DropsHighestTierFirst_LastFoundFirst()
        {
            var w = new ForestWalk(null, Seed);
            w.Bag.ChestList.Add(new ChestEntry(ForestChest.Wood, 3));     // kept (first wood)
            w.Bag.ChestList.Add(new ChestEntry(ForestChest.Gold, 8));     // lost 1st
            w.Bag.ChestList.Add(new ChestEntry(ForestChest.Silver, 5));   // lost 2nd
            w.Bag.ChestList.Add(new ChestEntry(ForestChest.Wood, 4));     // lost 3rd (last wood found)
            w.Bag.Stats[0] = 3;
            w.LoseShare();                                                // 7 items x 30% -> ceil 2.1 = 3
            Assert.AreEqual(1, w.Bag.ChestCount);
            Assert.AreEqual(new ChestEntry(ForestChest.Wood, 3), w.Bag.ChestList[0]);
            Assert.AreEqual(3, w.Bag.Stats[0], "stats only after every chest");
        }

        [Test]
        public void C3e_ChestCountAndPerTier_MatchTheList()
        {
            var bag = new ForestBag();
            bag.ChestList.Add(new ChestEntry(ForestChest.Wood, 3));
            bag.ChestList.Add(new ChestEntry(ForestChest.Gold, 16));
            bag.ChestList.Add(new ChestEntry(ForestChest.Wood, 5));
            Assert.AreEqual(3, bag.ChestCount);
            Assert.AreEqual(2, bag.Chests[(int)ForestChest.Wood]);
            Assert.AreEqual(0, bag.Chests[(int)ForestChest.Silver]);
            Assert.AreEqual(1, bag.Chests[(int)ForestChest.Gold]);
            bag.Chests[(int)ForestChest.Silver] = 2;
            Assert.AreEqual(5, bag.ChestList.Count);
            bag.Chests[(int)ForestChest.Wood] = 1;
            Assert.AreEqual(4, bag.ChestCount);
            Assert.AreEqual(bag.ChestList.Count(c => c.Tier == ForestChest.Wood), bag.Chests[0]);
        }

        /// <summary>Decision 2026-12-03 (Producer) overrides C3 f "3 / 3 / 5": old chests go to the bag at the hero's
        /// level, are opened at the next NHẬN TÚI, old keys deleted.</summary>
        [Test]
        public void C3f_OldChestKeys_2_1_0_MoveToBagAtHeroLevel_OpenedOnNextClaim()
        {
            var store = new MemorySaveStore();
            store.SetInt("SF.Forest.chest0", 2);
            store.SetInt("SF.Forest.chest1", 1);
            store.SetInt("SF.Forest.chest2", 0);
            var s = NewState(level: 12);
            var bag = new ForestBag();
            int moved = MetaSave.MigrateOldChests(store, bag, s.Hero.Level);
            Assert.AreEqual(3, moved);
            Assert.AreEqual(3, bag.ChestCount);
            Assert.AreEqual(2, bag.Chests[0]);
            Assert.AreEqual(1, bag.Chests[1]);
            Assert.IsTrue(bag.ChestList.All(c => c.Level == 12), "hero level, not 3 / 3 / 5");
            for (int t = 0; t < 3; t++) Assert.IsFalse(store.HasKey("SF.Forest.chest" + t), $"chest{t} deleted");
            Assert.AreEqual(0, s.Inventory.Count, "not opened at migration");

            var r = s.ClaimBag(bag);
            Assert.AreEqual(3, r.Chests.Count);
            Assert.IsTrue(r.Chests.All(c => c.Item.Level == 12));
            Assert.AreEqual(3, s.Inventory.Count);
            Assert.AreEqual(0, MetaSave.MigrateOldChests(store, bag, 12), "one time only");
        }

        [Test]
        public void C3g_MetaState_HasNoUnopenedChestStorage()
        {
            bool IsChestType(Type t) =>
                t == typeof(ChestEntry) || t == typeof(ForestBag) || t == typeof(ChestTally)
                || (t.IsGenericType && t.GetGenericArguments().Any(a => a == typeof(ChestEntry)))
                || (t.IsArray && t.GetElementType() == typeof(ChestEntry));
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            foreach (var type in new[] { typeof(MetaState), typeof(MetaShop), typeof(MetaWallet), typeof(GearInventory), typeof(HeroLoadout) })
            {
                foreach (var f in type.GetFields(all)) Assert.IsFalse(IsChestType(f.FieldType), $"{type.Name}.{f.Name}");
                foreach (var p in type.GetProperties(all)) Assert.IsFalse(IsChestType(p.PropertyType), $"{type.Name}.{p.Name}");
            }
            var s = NewState();
            s.OpenChest(new ChestEntry(ForestChest.Wood, 2));
            StringAssert.DoesNotContain("chest", MetaSave.ToJson(s).ToLowerInvariant(), "the meta JSON stores no chest");
        }

        // ============================================================ C4 gear data + GearFactory

        [Test]
        public void C4a_MainValues_Sword_White8_Orange18_WhiteLv11_10()
        {
            var f = new GearFactory(new MetaRules(), Seed);
            Assert.AreEqual(8f, f.MainValue(GearSlot.Weapon, GearRarity.White, 1));
            Assert.AreEqual(18f, f.MainValue(GearSlot.Weapon, GearRarity.Orange, 1));
            Assert.AreEqual(10f, f.MainValue(GearSlot.Weapon, GearRarity.White, 11));
            Assert.AreEqual(40f, f.MainValue(GearSlot.Hat, GearRarity.White, 1));
            Assert.AreEqual(4f, f.MainValue(GearSlot.Armor, GearRarity.White, 1));
            Assert.AreEqual(1.5f, f.MainValue(GearSlot.Boots, GearRarity.White, 1), 1e-5);
            Assert.AreEqual(2.8f, f.MainValue(GearSlot.Ring, GearRarity.Purple, 1), 1e-5);      // 1.5 x 1.85 = 2.775 -> 2.8
            Assert.AreEqual(4.6f, f.MainValue(GearSlot.Jade, GearRarity.Orange, 1), 1e-5);      // 2.0 x 2.3
            var made = f.Make(GearSlot.Weapon, GearRarity.Orange, 1);
            Assert.AreEqual(GearStatKind.Attack, made.Main.Kind);
            Assert.AreEqual(18f, made.Main.Value);
        }

        [Test]
        public void C4b_SubLineCount_ByRarity_Distinct_NotMainKind()
        {
            var f = new GearFactory(new MetaRules(), Seed);
            int[] expected = { 0, 1, 2, 3, 4 };
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
                foreach (GearRarity r in Enum.GetValues(typeof(GearRarity)))
                    for (int k = 0; k < 40; k++)
                    {
                        var it = f.Make(slot, r, 1 + k);
                        Assert.AreEqual(expected[(int)r], it.Subs.Count, $"{slot} {r}");
                        Assert.AreEqual(it.Subs.Count, it.Subs.Select(l => l.Kind).Distinct().Count(), "distinct");
                        Assert.IsFalse(it.Subs.Any(l => l.Kind == GearFactory.MainKind[(int)slot]), "not the main kind");
                        Assert.IsFalse(it.Subs.Any(l => l.Kind == GearStatKind.Attack || l.Kind == GearStatKind.Hp), "flat atk / hp are main only");
                    }
        }

        [Test]
        public void C4c_ChestOdds_10000Rolls_WoodWhite60_SilverBlue40_GoldOrange8()
        {
            const int n = 10000;
            var f = new GearFactory(new MetaRules(), Seed);
            int white = 0, blue = 0, orange = 0;
            var slots = new int[6];
            for (int i = 0; i < n; i++)
            {
                var it = f.Roll(ForestChest.Wood, 3);
                if (it.Rarity == GearRarity.White) white++;
                slots[(int)it.Slot]++;
            }
            for (int i = 0; i < n; i++) if (f.Roll(ForestChest.Silver, 5).Rarity == GearRarity.Blue) blue++;
            for (int i = 0; i < n; i++) if (f.Roll(ForestChest.Gold, 8).Rarity == GearRarity.Orange) orange++;
            Assert.That(white * 100.0 / n, Is.InRange(58.0, 62.0), "wood -> white 60 % +- 2");
            Assert.That(blue * 100.0 / n, Is.InRange(38.0, 42.0), "silver -> blue 40 % +- 2");
            Assert.That(orange * 100.0 / n, Is.InRange(7.0, 9.0), "gold -> orange 8 % +- 1");
            foreach (int c in slots) Assert.That(c * 100.0 / n, Is.InRange(100.0 / 6 - 2, 100.0 / 6 + 2), "slot even over 6");
        }

        [Test]
        public void C4c_ChestOdds_RarityFloorPerChest()
        {
            var f = new GearFactory(new MetaRules(), Seed);
            for (int i = 0; i < 3000; i++)
            {
                Assert.That((int)f.RollRarity(ForestChest.Wood), Is.LessThanOrEqualTo((int)GearRarity.Blue), "wood: no purple / orange");
                Assert.That((int)f.RollRarity(ForestChest.Silver), Is.InRange((int)GearRarity.Green, (int)GearRarity.Purple));
                Assert.That((int)f.RollRarity(ForestChest.Gold), Is.GreaterThanOrEqualTo((int)GearRarity.Blue));
            }
        }

        [Test]
        public void C4d_MinRarityPurple_NeverWhiteGreenBlue()
        {
            var f = new GearFactory(new MetaRules(), Seed);
            var seen = new HashSet<GearRarity>();
            for (int i = 0; i < 5000; i++)
            {
                var r = f.Roll(ForestChest.Gold, 25, GearRarity.Purple).Rarity;
                Assert.GreaterOrEqual((int)r, (int)GearRarity.Purple);
                seen.Add(r);
            }
            CollectionAssert.AreEquivalent(new[] { GearRarity.Purple, GearRarity.Orange }, seen);
        }

        [Test]
        public void C4e_SameSeed_SameItems()
        {
            var a = new GearFactory(new MetaRules(), Seed);
            var b = new GearFactory(new MetaRules(), Seed);
            for (int i = 0; i < 200; i++)
            {
                var tier = (ForestChest)(i % 3);
                var x = a.Roll(tier, 1 + i % 25);
                var y = b.Roll(tier, 1 + i % 25);
                Assert.AreEqual(x.Slot, y.Slot);
                Assert.AreEqual(x.Rarity, y.Rarity);
                Assert.AreEqual(x.Main.Value, y.Main.Value);
                CollectionAssert.AreEqual(x.Subs.Select(l => l.Kind).ToArray(), y.Subs.Select(l => l.Kind).ToArray());
                CollectionAssert.AreEqual(x.Subs.Select(l => l.Value).ToArray(), y.Subs.Select(l => l.Value).ToArray());
            }
            var s1 = NewState(seed: 99); var s2 = NewState(seed: 99);
            for (int i = 0; i < 20; i++)
            {
                var r1 = s1.OpenChest(new ChestEntry(ForestChest.Silver, 4));
                var r2 = s2.OpenChest(new ChestEntry(ForestChest.Silver, 4));
                AssertSameItem(r1.Item, r2.Item);
            }
        }

        [Test]
        public void C4f_EverySubValue_InTableRange_TimesLevelGrowth()
        {
            var rules = new MetaRules();
            var f = new GearFactory(rules, Seed);
            // Lv1 table of ux-spec 11.2, in SubPool order
            float[] min = { 1, 1, 1, 2, 2, 0.8f, 1.0f, 0.8f, 2, 5 };
            float[] max = { 2, 2, 2, 4, 4, 1.5f, 2.0f, 1.5f, 4, 10 };
            for (int i = 0; i < 3000; i++)
            {
                int lv = 1 + i % 30;
                var it = f.Roll(ForestChest.Gold, lv, GearRarity.Purple);
                double g = Math.Pow(1.02, lv - 1);
                foreach (var l in it.Subs)
                {
                    int k = Array.IndexOf(GearFactory.SubPool, l.Kind);
                    Assert.GreaterOrEqual(k, 0);
                    // whole kinds round to an integer, 0.1 kinds to one decimal: allow the rounding step
                    double step = GearFactory.IsWhole(l.Kind) ? 0.5 : 0.05;
                    Assert.That(l.Value, Is.InRange(min[k] * g - step - 1e-4, max[k] * g + step + 1e-4), $"{l.Kind} Lv{lv}");
                    f.SubRange(l.Kind, lv, out float lo, out float hi);
                    Assert.That(l.Value, Is.InRange(lo - 1e-4f, hi + 1e-4f), $"{l.Kind} Lv{lv} (factory range)");
                }
            }
        }

        // ============================================================ C5 inventory, wear, auto open, sell

        [Test]
        public void C5a_OpenChest_AddsOneNewItem_AtChestLevel_NoAutoSell()
        {
            var s = NewState();
            var r = s.OpenChest(new ChestEntry(ForestChest.Wood, 6));
            Assert.AreEqual(1, s.Inventory.Count);
            Assert.AreSame(r.Item, s.Inventory.Items[0]);
            Assert.IsTrue(r.Item.IsNew);
            Assert.AreEqual(6, r.Item.Level);
            Assert.AreEqual(0, r.AutoSoldGold);
            Assert.IsFalse(r.AutoSold);
            Assert.Greater(r.Item.Id, 0);
            Assert.IsTrue(s.HasNewItems);
        }

        [Test]
        public void C5b_FullInventory_ItemAutoSold_WalletGetsChestGoldPlusSalvage_NoThrow()
        {
            var s = NewState();
            FillInventory(s, s.Rules.InventoryCap);
            Assert.AreEqual(30, s.Inventory.Count);
            ChestResult r = null;
            Assert.DoesNotThrow(() => r = s.OpenChest(new ChestEntry(ForestChest.Silver, 9)));
            Assert.AreEqual(30, s.Inventory.Count);
            Assert.IsFalse(s.Inventory.Contains(r.Item.Id));
            Assert.AreEqual(s.SalvageValue(r.Item), r.AutoSoldGold);
            Assert.Greater(r.AutoSoldGold, 0);
            Assert.AreEqual(50, r.Gold, "silver chest gold");
            Assert.AreEqual(50 + r.AutoSoldGold, s.Gold);
        }

        [Test]
        public void C5c_OpenChestsFromBag_InOrder_29Items_OneKept_TwoAutoSold()
        {
            var s = NewState();
            FillInventory(s, 29);
            var bag = new ForestBag();
            bag.ChestList.Add(new ChestEntry(ForestChest.Wood, 3));
            bag.ChestList.Add(new ChestEntry(ForestChest.Silver, 5));
            bag.ChestList.Add(new ChestEntry(ForestChest.Gold, 8));
            var res = s.OpenChestsFromBag(bag);
            Assert.AreEqual(3, res.Count);
            CollectionAssert.AreEqual(new[] { ForestChest.Wood, ForestChest.Silver, ForestChest.Gold }, res.Select(c => c.Chest.Tier).ToArray());
            CollectionAssert.AreEqual(new[] { 3, 5, 8 }, res.Select(c => c.Item.Level).ToArray());
            Assert.IsFalse(res[0].AutoSold);
            Assert.IsTrue(res[1].AutoSold);
            Assert.IsTrue(res[2].AutoSold);
            Assert.AreEqual(30, s.Inventory.Count);
            Assert.IsTrue(s.Inventory.Contains(res[0].Item.Id));
            Assert.AreEqual(0, bag.ChestCount, "chests leave the bag");
            Assert.AreEqual(res.Sum(c => c.TotalGold), s.Gold);
            Assert.AreEqual(15 + 50 + 150 + res[1].AutoSoldGold + res[2].AutoSoldGold, s.Gold);
        }

        [Test]
        public void C5d_EquipIntoEmptySlot_InventoryMinusOne_SlotFilled()
        {
            var s = NewState();
            var a = AddItem(s, GearSlot.Armor, GearRarity.Blue, 2);
            AddItem(s, GearSlot.Ring, GearRarity.White, 1);
            Assert.AreEqual(GearOp.Ok, s.Equip(a.Id));
            Assert.AreEqual(1, s.Inventory.Count);
            Assert.AreSame(a, s.Loadout.Get(GearSlot.Armor));
            Assert.IsFalse(a.IsNew, "wearing marks it seen");
        }

        [Test]
        public void C5e_EquipIntoUsedSlot_OldItemBackToInventory()
        {
            var s = NewState();
            var a = AddItem(s, GearSlot.Weapon, GearRarity.Green, 1);
            var b = AddItem(s, GearSlot.Weapon, GearRarity.Orange, 4);
            s.Equip(a.Id);
            Assert.AreEqual(GearOp.Ok, s.Equip(b.Id));
            Assert.AreSame(b, s.Loadout.Get(GearSlot.Weapon));
            Assert.IsTrue(s.Inventory.Contains(a.Id));
            Assert.IsFalse(s.Inventory.Contains(b.Id));
            Assert.AreEqual(1, s.Inventory.Count);

            // replacing with a full inventory still works (one place is freed first): a in, b back out
            FillInventory(s, 30);
            Assert.IsTrue(s.Inventory.Full);
            Assert.AreEqual(GearOp.Ok, s.Equip(a.Id));
            Assert.AreSame(a, s.Loadout.Get(GearSlot.Weapon));
            Assert.IsTrue(s.Inventory.Contains(b.Id));
            Assert.AreEqual(30, s.Inventory.Count);
        }

        [Test]
        public void C5f_Unequip_InventoryPlusOne_RefusedWhenFull()
        {
            var s = NewState();
            var a = AddItem(s, GearSlot.Hat, GearRarity.Green, 1);
            s.Equip(a.Id);
            Assert.AreEqual(GearOp.Ok, s.Unequip(GearSlot.Hat));
            Assert.AreEqual(1, s.Inventory.Count);
            Assert.IsNull(s.Loadout.Get(GearSlot.Hat));
            Assert.AreEqual(GearOp.EmptySlot, s.Unequip(GearSlot.Hat));

            s.Equip(a.Id);
            FillInventory(s, 30);
            Assert.AreEqual(GearOp.InventoryFull, s.Unequip(GearSlot.Hat));
            Assert.AreSame(a, s.Loadout.Get(GearSlot.Hat), "still worn");
            Assert.AreEqual(30, s.Inventory.Count);
        }

        [Test]
        public void C5g_ItemOnlyGoesToItsOwnSlot()
        {
            var s = NewState();
            for (int i = 0; i < 25; i++) s.OpenChest(new ChestEntry((ForestChest)(i % 3), 3));
            foreach (var it in s.Inventory.Items.ToList()) s.Equip(it.Id);
            for (int k = 0; k < 6; k++)
            {
                var w = s.Loadout.Worn[k];
                if (w != null) Assert.AreEqual((GearSlot)k, w.Slot, $"slot {k}");
            }
            Assert.AreEqual(GearOp.NotFound, s.Equip(987654));
        }

        [Test]
        public void C5h_Salvage_BaseTimesLevelBonus_WornRefused()
        {
            var s = NewState();
            var p = new GearItem { Id = s.NextId++, Slot = GearSlot.Jade, Rarity = GearRarity.Purple, Level = 5 };
            var o = new GearItem { Id = s.NextId++, Slot = GearSlot.Ring, Rarity = GearRarity.Orange, Level = 11 };
            s.Inventory.Add(p); s.Inventory.Add(o);
            Assert.AreEqual(180, s.SalvageValue(p), "150 x (1 + 0.05 x 4)");
            Assert.AreEqual(600, s.SalvageValue(o), "400 x (1 + 0.05 x 10)");
            Assert.AreEqual(10, s.SalvageValue(new GearItem { Rarity = GearRarity.White, Level = 1 }));
            Assert.AreEqual(GearOp.Ok, s.Salvage(p.Id));
            Assert.AreEqual(180, s.Gold);
            Assert.IsFalse(s.Inventory.Contains(p.Id));
            s.Equip(o.Id);
            Assert.AreEqual(GearOp.IsWorn, s.Salvage(o.Id));
            Assert.AreEqual(180, s.Gold);
            Assert.AreSame(o, s.Loadout.Get(GearSlot.Ring));
            Assert.AreEqual(GearOp.NotFound, s.Salvage(p.Id));
        }

        [Test]
        public void C5i_SalvageWhite_SellsEveryWhiteInInventory_NotWorn()
        {
            var s = NewState();
            var wornWhite = AddItem(s, GearSlot.Weapon, GearRarity.White, 1);
            s.Equip(wornWhite.Id);
            AddItem(s, GearSlot.Hat, GearRarity.White, 1);
            AddItem(s, GearSlot.Ring, GearRarity.White, 3);                 // 10 x 1.1 = 11
            var green = AddItem(s, GearSlot.Boots, GearRarity.Green, 1);
            int got = s.SalvageRarity(GearRarity.White);
            Assert.AreEqual(10 + 11, got);
            Assert.AreEqual(21, s.Gold);
            Assert.AreEqual(1, s.Inventory.Count);
            Assert.IsTrue(s.Inventory.Contains(green.Id));
            Assert.AreSame(wornWhite, s.Loadout.Get(GearSlot.Weapon));
        }

        // ============================================================ C6 HeroStatCalc

        [Test]
        public void C6a_Lv1NoGear_CountBaseOff_EqualsPreMetaHeroFieldByField()
        {
            var t = Brief();
            var prog = new ProgressionRules();
            var s = NewState();
            Assert.IsFalse(s.Rules.countBaseInCombat);
            var now = s.Preview(prog, t);
            AssertSameStats(prog.HeroStats(t, 1), now, "vs HeroStats(t, 1)");
            Assert.AreEqual(450, now.maxHp);
            Assert.AreEqual(100, now.attack);
            Assert.AreEqual(5f, now.critPct, 1e-4);
            Assert.AreEqual(5f, now.dodgePct, 1e-4);
            Assert.AreEqual(0f, now.accuracyPct, 1e-4);
            Assert.AreEqual(0, now.armor);
            Assert.AreEqual(t.sfMaxMp, now.maxMp);
            var b = s.Bonus();
            Assert.AreEqual(default(StatBonus), b, "no bonus at all");
            // the profile fed to ForestFight gives the same encounter stats
            AssertSameStats(new Encounter(prog, new HeroProfile(1), null, 3).HeroStats(t),
                new Encounter(prog, s.Profile(), null, 3).HeroStats(t), "encounter");
        }

        [Test]
        public void C6b_Allocated10Strength_Attack10_Crit0_5()
        {
            var t = Brief(); var prog = new ProgressionRules();
            var s = NewState();
            var before = s.Preview(prog, t);
            s.Hero.Allocated[(int)ForestStat.Strength] = 10;
            var after = s.Preview(prog, t);
            Assert.AreEqual(before.attack + 10, after.attack);
            Assert.AreEqual(before.critPct + 0.5f, after.critPct, 1e-4);
            Assert.AreEqual(before.maxHp, after.maxHp);
            Assert.AreEqual(before.dodgePct, after.dodgePct, 1e-4);
        }

        [Test]
        public void C6c_Allocated10Agility_Dodge1_0_Accuracy1_5()
        {
            var t = Brief(); var prog = new ProgressionRules();
            var s = NewState();
            var before = s.Preview(prog, t);
            s.Hero.Allocated[(int)ForestStat.Agility] = 10;
            var after = s.Preview(prog, t);
            Assert.AreEqual(before.dodgePct + 1.0f, after.dodgePct, 1e-4);
            Assert.AreEqual(before.accuracyPct + 1.5f, after.accuracyPct, 1e-4);
            Assert.AreEqual(before.attack, after.attack);
        }

        /// <summary>Rounding rule (HeroStatCalc): vitality armor 0.5 / point is summed as a float with gear armor and
        /// rounded once, MidpointRounding.AwayFromZero: 3 points = 1.5 -> +2.</summary>
        [Test]
        public void C6d_Vitality_10Points_Hp50_Armor5_3Points_Armor2_RoundedOnce()
        {
            var t = Brief(); var prog = new ProgressionRules();
            var s = NewState();
            var before = s.Preview(prog, t);
            s.Hero.Allocated[(int)ForestStat.Vitality] = 10;
            var after = s.Preview(prog, t);
            Assert.AreEqual(before.maxHp + 50, after.maxHp);
            Assert.AreEqual(before.armor + 5, after.armor);

            s.Hero.Allocated[(int)ForestStat.Vitality] = 3;
            Assert.AreEqual(2, s.Bonus().armor, "1.5 -> 2 (away from zero)");
            Assert.AreEqual(15, s.Bonus().hp);

            // rounded once together with gear armor: 1.5 + 2.5 = 4 (not 2 + 3 = 5)
            var coat = new GearItem { Id = s.NextId++, Slot = GearSlot.Armor, Rarity = GearRarity.White, Level = 1, Main = new GearLine(GearStatKind.Armor, 2.5f) };
            s.Inventory.Add(coat); s.Equip(coat.Id);
            Assert.AreEqual(4, s.Bonus().armor);
        }

        [Test]
        public void C6e_GreenSword_AttackPlusMainValue_SubAttackPctToAttackPct()
        {
            var t = Brief(); var prog = new ProgressionRules();
            var s = NewState();
            float main = s.Factory.MainValue(GearSlot.Weapon, GearRarity.Green, 1);
            Assert.AreEqual(10f, main, "8 x 1.25");
            var sword = new GearItem { Id = s.NextId++, Slot = GearSlot.Weapon, Rarity = GearRarity.Green, Level = 1, Main = new GearLine(GearStatKind.Attack, main) };
            s.Inventory.Add(sword); s.Equip(sword.Id);
            Assert.AreEqual(110, s.Preview(prog, t).attack);
            Assert.AreEqual(10, s.Bonus().attack);

            sword.Subs.Add(new GearLine(GearStatKind.AttackPct, 3f));
            Assert.AreEqual(3f, s.Bonus().attackPct, 1e-4);
            Assert.AreEqual((int)Math.Round(100 * 1.03) + 10, s.Preview(prog, t).attack);
        }

        [Test]
        public void C6f_Delta_IsDifferenceOfTwoCalcs()
        {
            var t = Brief(); var prog = new ProgressionRules();
            var s = NewState(level: 5);
            var oldHat = AddItem(s, GearSlot.Hat, GearRarity.Green, 3);
            s.Equip(oldHat.Id);
            foreach (var r in new[] { GearRarity.White, GearRarity.Blue, GearRarity.Orange })
            {
                var hat = AddItem(s, GearSlot.Hat, r, 5);
                var d = s.Delta(prog, t, hat);
                var before = s.Preview(prog, t);
                var expected = StatDelta.Of(before, prog.HeroStats(t, 5, s.Calc.Bonus(s.Hero, s.Loadout.WornWith(hat))));
                Assert.AreEqual(expected.hp, d.hp, r.ToString());
                Assert.AreEqual(expected.mp, d.mp);
                Assert.AreEqual(expected.attack, d.attack);
                Assert.AreEqual(expected.armor, d.armor);
                Assert.AreEqual(expected.critPct, d.critPct, 1e-4);
                Assert.AreEqual(expected.accuracyPct, d.accuracyPct, 1e-4);
                Assert.AreEqual(expected.dodgePct, d.dodgePct, 1e-4);
                Assert.AreSame(oldHat, s.Loadout.Get(GearSlot.Hat), "compare does not change the worn set");
                // then really wear it: the delta matches what happened
                s.Equip(hat.Id);
                var after = s.Preview(prog, t);
                Assert.AreEqual(after.maxHp - before.maxHp, d.hp);
                Assert.AreEqual(after.attack - before.attack, d.attack);
                s.Equip(oldHat.Id);
            }
            var self = s.Delta(prog, t, oldHat);
            Assert.IsTrue(self.IsZero, "comparing the worn item with itself is zero");
        }

        [Test]
        public void C6g_CountBaseInCombatOn_Lv1_Plus5EachBaseStat()
        {
            var s = NewState();
            s.Rules.countBaseInCombat = true;
            var b = s.Bonus();
            Assert.AreEqual(5, b.attack);
            Assert.AreEqual(0.25f, b.critPct, 1e-4);
            Assert.AreEqual(0.5f, b.dodgePct, 1e-4);
            Assert.AreEqual(0.75f, b.accuracyPct, 1e-4);
            Assert.AreEqual(25, b.hp);
            Assert.AreEqual(3, b.armor, "2.5 -> 3 away from zero");
        }

        [Test]
        public void C6h_EncounterWithGear_HasMoreAttackThanBareHero()
        {
            var t = Brief(); var prog = new ProgressionRules();
            var s = NewState(level: 5);
            var sword = AddItem(s, GearSlot.Weapon, GearRarity.Purple, 5);
            s.Equip(sword.Id);
            var geared = new Encounter(prog, s.Profile(), null, 8);
            var bare = new Encounter(prog, new HeroProfile(5), null, 8);
            Assert.AreEqual(5, s.Profile().Level);
            Assert.Greater(geared.HeroStats(t).attack, bare.HeroStats(t).attack);
        }

        // ============================================================ C7 free points + training

        [Test]
        public void C7a_FreePoints_Lv1Zero_Lv5Twelve_MinusOnePerAllocate()
        {
            Assert.AreEqual(0, NewState(level: 1).Training.FreePoints);
            var s = NewState(level: 5);
            Assert.AreEqual(12, s.Training.FreePoints);
            int total = s.StatTotal(ForestStat.Vitality);
            for (int i = 1; i <= 4; i++)
            {
                Assert.IsTrue(s.Training.Allocate(ForestStat.Vitality));
                Assert.AreEqual(12 - i, s.Training.FreePoints);
                Assert.AreEqual(total + i, s.StatTotal(ForestStat.Vitality));
            }
            Assert.AreEqual(4, s.Hero.Allocated[(int)ForestStat.Vitality]);
        }

        [Test]
        public void C7b_NoFreePoints_AllocateFalse_NothingChanges()
        {
            var s = NewState(level: 2);
            for (int i = 0; i < 3; i++) Assert.IsTrue(s.Training.Allocate(ForestStat.Strength));
            Assert.AreEqual(0, s.Training.FreePoints);
            int total = s.StatTotal(ForestStat.Agility);
            Assert.IsFalse(s.Training.Allocate(ForestStat.Agility));
            Assert.AreEqual(total, s.StatTotal(ForestStat.Agility));
            CollectionAssert.AreEqual(new[] { 3, 0, 0 }, s.Hero.Allocated);
            Assert.IsFalse(NewState(level: 1).Training.Allocate(ForestStat.Strength));
        }

        [Test]
        public void C7c_TrainCost_Table_50_60_70_80_95_115_Cost19Is1160()
        {
            var s = NewState();
            int[] costs = { 50, 60, 70, 80, 95, 115, 135, 160, 190, 220, 260 };
            for (int n = 0; n < costs.Length; n++) Assert.AreEqual(costs[n], s.Training.Cost(n), $"cost({n})");
            Assert.AreEqual(1160, s.Training.Cost(19));
            for (int n = 0; n < 20; n++) Assert.AreEqual(0, s.Training.Cost(n) % 5, $"cost({n}) is a multiple of 5");
        }

        [Test]
        public void C7d_Buy_PaysGold_TrainedPlusOne_StatTotalPlusOne()
        {
            var s = NewState(level: 3);
            s.Add(Currency.Gold, 1000, CurrencySource.Dev);
            int total = s.StatTotal(ForestStat.Strength);
            Assert.AreEqual(TrainResult.Ok, s.Training.Buy(ForestStat.Strength));
            Assert.AreEqual(950, s.Gold);
            Assert.AreEqual(1, s.Hero.Trained[(int)ForestStat.Strength]);
            Assert.AreEqual(total + 1, s.StatTotal(ForestStat.Strength));
            Assert.AreEqual(TrainResult.Ok, s.Training.Buy(ForestStat.Strength));
            Assert.AreEqual(890, s.Gold, "2nd level costs 60");
            Assert.AreEqual(2, s.Training.Level(ForestStat.Strength));
            Assert.AreEqual(0, s.Diamond);
        }

        [Test]
        public void C7e_NotEnoughGold_NothingChanges_DiamondsDoNotPay()
        {
            var s = NewState();
            s.Add(Currency.Gold, 49, CurrencySource.Dev);
            s.Add(Currency.Diamond, 1000, CurrencySource.Purchase);
            Assert.IsFalse(s.Training.CanBuy(ForestStat.Agility));
            Assert.AreEqual(TrainResult.NotEnoughGold, s.Training.Buy(ForestStat.Agility));
            Assert.AreEqual(49, s.Gold);
            Assert.AreEqual(1000, s.Diamond);
            Assert.AreEqual(0, s.Hero.Trained[(int)ForestStat.Agility]);
            Assert.AreEqual(Currency.Gold, s.Training.NextPrice(ForestStat.Agility).Currency);
        }

        [Test]
        public void C7f_Level20_Max_NothingChanges()
        {
            var s = NewState();
            s.Add(Currency.Gold, 100000, CurrencySource.Dev);
            for (int i = 0; i < 20; i++) Assert.AreEqual(TrainResult.Ok, s.Training.Buy(ForestStat.Vitality), $"level {i}");
            int gold = s.Gold;
            Assert.IsTrue(s.Training.IsMax(ForestStat.Vitality));
            Assert.AreEqual(TrainResult.Max, s.Training.Buy(ForestStat.Vitality));
            Assert.AreEqual(gold, s.Gold);
            Assert.AreEqual(20, s.Hero.Trained[(int)ForestStat.Vitality]);
            Assert.AreEqual(-1, s.Training.NextPrice(ForestStat.Vitality).Amount);
            Assert.AreEqual(100000 - Enumerable.Range(0, 20).Sum(n => s.Training.Cost(n)), s.Gold);
        }

        [Test]
        public void C7g_TuningTrainBaseGrowthCap_ChangesResults()
        {
            var s = NewState();
            s.Rules.TrainBase = 100;
            Assert.AreEqual(100, s.Training.Cost(0));
            s.Rules.TrainGrowth = 1f;
            Assert.AreEqual(100, s.Training.Cost(10));
            s.Rules.TrainGrowth = 1.5f;
            Assert.AreEqual(225, s.Training.Cost(2));
            s.Rules.TrainCap = 2;
            s.Add(Currency.Gold, 10000, CurrencySource.Dev);
            Assert.AreEqual(TrainResult.Ok, s.Training.Buy(ForestStat.Strength));
            Assert.AreEqual(TrainResult.Ok, s.Training.Buy(ForestStat.Strength));
            Assert.AreEqual(TrainResult.Max, s.Training.Buy(ForestStat.Strength));
        }

        // ============================================================ C8 shop (prices per decision 2026-12-03)

        [Test]
        public void C8a_DailyGift_OpensWoodChestAtOnce_SecondTimeAlreadyClaimed()
        {
            var s = NewState(level: 4);
            s.CheckDay("2026-12-03");
            Assert.IsTrue(s.Shop.HasDailyGift);
            var r = s.Shop.ClaimDaily();
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(0, r.Paid.Amount, "free");
            var c = r.Chests.Single();
            Assert.AreEqual(ForestChest.Wood, c.Chest.Tier);
            Assert.AreEqual(1, s.Inventory.Count);
            Assert.IsTrue(s.Inventory.Contains(c.Item.Id));
            Assert.AreEqual(15, s.Gold, "wood chest gold");
            Assert.AreEqual(0, s.Diamond);
            Assert.IsFalse(s.Shop.HasDailyGift);
            Assert.AreEqual(ShopStatus.AlreadyClaimed, s.Shop.ClaimDaily().Status);
            Assert.AreEqual(1, s.Inventory.Count);
            Assert.AreEqual(15, s.Gold);
        }

        [Test]
        public void C8a_DailyGift_FullInventory_AutoSells()
        {
            var s = NewState();
            FillInventory(s, 30);
            var c = s.Shop.ClaimDaily().Chests.Single();
            Assert.IsTrue(c.AutoSold);
            Assert.AreEqual(30, s.Inventory.Count);
            Assert.AreEqual(15 + c.AutoSoldGold, s.Gold);
        }

        [Test]
        public void C8b_Spins_PlusFive_Gold100_200_300_FourthSoldOut()
        {
            var walk = new ForestWalk(null, Seed);
            Assert.AreEqual(15, walk.SpinsLeft);
            var s = NewState(walk: walk);
            s.Add(Currency.Gold, 600, CurrencySource.Dev);
            int[] prices = { 100, 200, 300 };
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(new MetaPrice(Currency.Gold, prices[i]), s.Shop.Price(ShopItem.Spins));
                var r = s.Shop.Buy(ShopItem.Spins);
                Assert.IsTrue(r.Ok);
                Assert.AreEqual(new MetaPrice(Currency.Gold, prices[i]), r.Paid);
                Assert.AreEqual(5, r.SpinsAdded);
                Assert.AreEqual(0, r.Chests.Count);
                Assert.AreEqual(15 + 5 * (i + 1), walk.SpinsLeft, "can go above 15");
            }
            Assert.AreEqual(0, s.Gold);
            s.Add(Currency.Gold, 1000, CurrencySource.Dev);
            Assert.AreEqual(ShopStatus.SoldOut, s.Shop.Buy(ShopItem.Spins).Status);
            Assert.AreEqual(1000, s.Gold);
            Assert.AreEqual(30, walk.SpinsLeft);
        }

        private static void BuyChestsForDiamond(ShopItem item, int price, int perDay, ForestChest tier, int chestGold)
        {
            var s = NewState(level: 7);
            s.CheckDay("2026-12-03");
            Assert.AreEqual(new MetaPrice(Currency.Diamond, price), s.Shop.Price(item));
            Assert.AreEqual(perDay, s.Shop.Limit(item));
            s.Add(Currency.Diamond, price * perDay + price, CurrencySource.Purchase);
            for (int i = 0; i < perDay; i++)
            {
                int gold = s.Gold, diamond = s.Diamond, inv = s.Inventory.Count;
                var r = s.Shop.Buy(item);
                Assert.IsTrue(r.Ok, $"buy {i + 1}");
                Assert.AreEqual(new MetaPrice(Currency.Diamond, price), r.Paid);
                Assert.AreEqual(diamond - price, s.Diamond);
                var c = r.Chests.Single();
                Assert.AreEqual(tier, c.Chest.Tier);
                Assert.AreEqual(7, c.Chest.Level);
                Assert.AreEqual(7, c.Item.Level);
                Assert.AreEqual(chestGold, c.Gold);
                Assert.AreEqual(inv + 1, s.Inventory.Count, "opened at once into the inventory");
                Assert.AreEqual(gold + chestGold, s.Gold, "only the chest's gold, no gold paid");
                Assert.AreEqual(i + 1, s.Shop.Count(item));
            }
            int left = s.Diamond;
            Assert.AreEqual(price, left);
            Assert.AreEqual(ShopStatus.SoldOut, s.Shop.Buy(item).Status);
            Assert.AreEqual(left, s.Diamond);
            Assert.AreEqual(perDay, s.Inventory.Count);
        }

        [Test]
        public void C8c_ChestWood_CostsDiamond20_LimitFivePerDay() => BuyChestsForDiamond(ShopItem.ChestWood, 20, 5, ForestChest.Wood, 15);

        [Test]
        public void C8c_ChestSilver_CostsDiamond60_LimitTwoPerDay() => BuyChestsForDiamond(ShopItem.ChestSilver, 60, 2, ForestChest.Silver, 50);

        /// <summary>Decision 2026-12-03 replaces C8 d "gold chest not sold": it is sold for Diamond, 1 a day.</summary>
        [Test]
        public void C8d_ChestGold_NowSold_CostsDiamond150_LimitOnePerDay() => BuyChestsForDiamond(ShopItem.ChestGold, 150, 1, ForestChest.Gold, 150);

        [Test]
        public void C8e_NotEnoughMoney_NothingChanges_GoldCannotBuyChests()
        {
            var s = NewState();
            s.Add(Currency.Gold, 5000, CurrencySource.Dev);
            s.Add(Currency.Diamond, 19, CurrencySource.Purchase);
            foreach (var item in new[] { ShopItem.ChestWood, ShopItem.ChestSilver, ShopItem.ChestGold })
            {
                Assert.IsFalse(s.Shop.CanBuy(item));
                var r = s.Shop.Buy(item);
                Assert.AreEqual(ShopStatus.NotEnoughMoney, r.Status, item.ToString());
                Assert.AreEqual(0, r.Chests.Count);
                Assert.AreEqual(0, s.Shop.Count(item));
            }
            Assert.AreEqual(5000, s.Gold);
            Assert.AreEqual(19, s.Diamond);
            Assert.AreEqual(0, s.Inventory.Count);

            var walk = new ForestWalk(null, Seed);
            var poor = NewState(walk: walk);
            poor.Add(Currency.Diamond, 1000, CurrencySource.Purchase);
            Assert.AreEqual(ShopStatus.NotEnoughMoney, poor.Shop.Buy(ShopItem.Spins).Status, "diamonds cannot buy spins");
            Assert.AreEqual(1000, poor.Diamond);
            Assert.AreEqual(15, walk.SpinsLeft);
            Assert.AreEqual(0, poor.Shop.Count(ShopItem.Spins));
        }

        [Test]
        public void C8f_NewDay_ResetsCountersAndGift_CheckDaySameDayKeeps()
        {
            var s = NewState();
            Assert.IsTrue(s.CheckDay("2026-12-03"));
            s.Add(Currency.Gold, 1000, CurrencySource.Dev);
            s.Add(Currency.Diamond, 1000, CurrencySource.Purchase);
            s.Shop.ClaimDaily();
            s.Shop.Buy(ShopItem.Spins);
            s.Shop.Buy(ShopItem.ChestWood);
            s.Shop.Buy(ShopItem.ChestGold);
            Assert.IsFalse(s.CheckDay("2026-12-03"), "same day: nothing resets");
            Assert.AreEqual(1, s.Shop.Count(ShopItem.Spins));
            Assert.IsTrue(s.Shop.SoldOut(ShopItem.ChestGold));
            Assert.IsFalse(s.Shop.HasDailyGift);

            Assert.IsTrue(s.CheckDay("2026-12-04"));
            foreach (ShopItem i in Enum.GetValues(typeof(ShopItem))) Assert.AreEqual(0, s.Shop.Count(i), i.ToString());
            Assert.IsTrue(s.Shop.HasDailyGift);
            Assert.AreEqual(100, s.Shop.Price(ShopItem.Spins).Amount, "spin price back to the 1st one");
            Assert.AreEqual("2026-12-04", s.Shop.Day);

            s.Shop.ClaimDaily();
            s.Shop.NewDay();
            Assert.IsTrue(s.Shop.HasDailyGift);
        }

        [Test]
        public void C8g_ShopChestLevel_IsHeroLevelAtPurchase()
        {
            var s = NewState(level: 3);
            s.Add(Currency.Diamond, 1000, CurrencySource.Purchase);
            Assert.AreEqual(3, s.Shop.ClaimDaily().Chests[0].Item.Level);
            s.Hero.Level = 9;
            Assert.AreEqual(9, s.Shop.Buy(ShopItem.ChestSilver).Chests[0].Item.Level, "reads the live hero level");
        }

        [Test]
        public void C8h_FullInventory_StillBuys_DiamondMinusPrice_GoldPlusChestGoldPlusAutoSell()
        {
            var s = NewState();
            FillInventory(s, 30);
            s.Add(Currency.Diamond, 80, CurrencySource.Purchase);
            var r = s.Shop.Buy(ShopItem.ChestSilver);
            Assert.IsTrue(r.Ok);
            var c = r.Chests.Single();
            Assert.IsTrue(c.AutoSold);
            Assert.AreEqual(s.SalvageValue(c.Item), c.AutoSoldGold);
            Assert.AreEqual(20, s.Diamond);
            Assert.AreEqual(50 + c.AutoSoldGold, s.Gold);
            Assert.AreEqual(30, s.Inventory.Count);
        }

        // ============================================================ C9 save / load

        [Test]
        public void C9a_SaveLoad_RoundTrip_EveryField()
        {
            var store = new MemorySaveStore();
            var walk = new ForestWalk(null, Seed);
            var s = NewState(level: 6, walk: walk);
            s.CheckDay("2026-12-03");
            s.Add(Currency.Gold, 777, CurrencySource.Dev);
            s.Add(Currency.Diamond, 123, CurrencySource.Purchase);
            s.Hero.Allocated[0] = 2; s.Hero.Allocated[2] = 3;
            s.Hero.Trained[1] = 4;
            for (int i = 0; i < 6; i++) s.OpenChest(new ChestEntry((ForestChest)(i % 3), 2 + i, i == 5 ? GearRarity.Purple : GearRarity.White));
            s.Shop.ClaimDaily();
            s.Shop.Buy(ShopItem.Spins);
            s.Shop.Buy(ShopItem.ChestWood);
            s.Shop.Buy(ShopItem.ChestWood);
            s.Shop.Buy(ShopItem.ChestSilver);
            var bySlot = s.Inventory.Items.GroupBy(i => i.Slot).Select(g => g.First()).Take(2).ToList();
            foreach (var it in bySlot) s.Equip(it.Id);
            s.MarkSeen(s.Inventory.Items[0].Id);
            Assert.IsTrue(s.Inventory.Items.Any(i => i.IsNew), "fixture keeps some IsNew");
            MetaSave.Save(s, store);

            var hero2 = new ForestHero { Level = 6 };
            var s2 = new MetaState(new MetaRules(), hero2, seed: 1);
            Assert.AreEqual(MetaLoad.Loaded, MetaSave.Load(s2, store, new ForestBag()));
            Assert.AreEqual(s.Gold, s2.Gold);
            Assert.AreEqual(s.Diamond, s2.Diamond);
            CollectionAssert.AreEqual(s.Hero.Trained, hero2.Trained);
            CollectionAssert.AreEqual(s.Hero.Allocated, hero2.Allocated);
            Assert.AreEqual(s.Inventory.Count, s2.Inventory.Count);
            foreach (var it in s.Inventory.Items) AssertSameItem(it, s2.Inventory.Find(it.Id));
            for (int k = 0; k < 6; k++)
            {
                var a = s.Loadout.Worn[k]; var b = s2.Loadout.Worn[k];
                if (a == null) { Assert.IsNull(b, $"slot {k} empty"); continue; }
                AssertSameItem(a, b);
            }
            CollectionAssert.AreEqual(s.Shop.Bought, s2.Shop.Bought);
            CollectionAssert.AreEqual(new[] { 1, 2, 1, 0 }, s2.Shop.Bought);
            Assert.AreEqual(s.Shop.DailyClaimed, s2.Shop.DailyClaimed);
            Assert.AreEqual("2026-12-03", s2.Shop.Day);
            Assert.AreEqual(s.NextId, s2.NextId);
            Assert.IsFalse(s2.CheckDay("2026-12-03"), "same day after load: counters kept");
            Assert.AreEqual(1, s2.Shop.Count(ShopItem.Spins));
        }

        [Test]
        public void C9b_NewerVersion_NoCrash_DefaultState_WarningFlag_NoOverwrite()
        {
            var store = new MemorySaveStore();
            const string future = "{\"version\":99,\"gold\":5000,\"diamond\":70}";
            store.SetString(MetaSave.MetaKey, future);
            var s = NewState();
            MetaLoad r = MetaLoad.Fresh;
            Assert.DoesNotThrow(() => r = MetaSave.Load(s, store, new ForestBag()));
            Assert.AreEqual(MetaLoad.NewerVersion, r);
            Assert.IsTrue(s.SaveBlocked);
            Assert.AreEqual(0, s.Gold);
            Assert.AreEqual(0, s.Diamond);
            Assert.AreEqual(0, s.Inventory.Count);
            s.Add(Currency.Gold, 1, CurrencySource.Dev);
            MetaSave.Save(s, store);
            Assert.AreEqual(future, store.GetString(MetaSave.MetaKey), "the newer save is not overwritten");
        }

        [Test]
        public void C9b_CorruptJson_NoCrash_DefaultState_WarningFlag()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;   // JsonUtility may log the parse error
            var store = new MemorySaveStore();
            store.SetString(MetaSave.MetaKey, "{not json at all");
            var s = NewState();
            MetaLoad r = MetaLoad.Fresh;
            Assert.DoesNotThrow(() => r = MetaSave.Load(s, store, new ForestBag()));
            Assert.AreEqual(MetaLoad.Corrupt, r);
            Assert.IsTrue(s.SaveBlocked);
            Assert.AreEqual(0, s.Gold);
        }

        [Test]
        public void C9c_NoMeta_OldKeys_Migrate_FreshState_ChestsInBagAtHeroLevel()
        {
            var store = new MemorySaveStore();
            store.SetInt("SF.Forest.chest0", 2);
            store.SetInt("SF.Forest.chest1", 1);
            store.SetInt("SF.Forest.chest2", 0);
            store.SetInt("SF.Forest.bagChest1", 2);          // old bag counts (default levels 3 / 5 / 8)
            var bag = new ForestBag();
            MetaSave.LoadBagChests(bag, store);
            Assert.AreEqual(2, bag.Chests[1]);
            Assert.IsTrue(bag.ChestList.All(c => c.Level == ChestTally.DefaultLevel[1]));

            var s = NewState(level: 4);
            Assert.AreEqual(MetaLoad.Fresh, MetaSave.Load(s, store, bag));
            Assert.AreEqual(0, s.Gold);
            Assert.AreEqual(5, bag.ChestCount);
            Assert.AreEqual(2, bag.ChestList.Count(c => c.Tier == ForestChest.Wood && c.Level == 4));
            Assert.AreEqual(1, bag.ChestList.Count(c => c.Tier == ForestChest.Silver && c.Level == 4));
            foreach (var k in new[] { "chest0", "chest1", "chest2", "bagChest0", "bagChest1", "bagChest2" })
                Assert.IsFalse(store.HasKey("SF.Forest." + k), k + " deleted");

            // the bag chest list survives a save / load with level and min rarity
            bag.ChestList.Add(new ChestEntry(ForestChest.Gold, 25, GearRarity.Purple));
            MetaSave.SaveBagChests(bag, store);
            var back = new ForestBag();
            MetaSave.LoadBagChests(back, store);
            CollectionAssert.AreEqual(bag.ChestList, back.ChestList);
        }

        [Test]
        public void C9d_NextId_NeverReusedAfterLoad_EvenIfSavedTooLow()
        {
            var store = new MemorySaveStore();
            var s = NewState();
            for (int i = 0; i < 5; i++) s.OpenChest(new ChestEntry(ForestChest.Wood, 1));
            int maxId = s.Inventory.Items.Max(i => i.Id);
            s.NextId = 2;                                   // tampered / stale counter
            MetaSave.Save(s, store);
            var s2 = new MetaState(new MetaRules(), new ForestHero(), 5);
            MetaSave.Load(s2, store, new ForestBag());
            Assert.Greater(s2.NextId, maxId);
            var ids = new HashSet<int>(s2.Inventory.Items.Select(i => i.Id));
            for (int i = 0; i < 5; i++)
                Assert.IsTrue(ids.Add(s2.OpenChest(new ChestEntry(ForestChest.Wood, 1)).Item.Id), "new id is unique");
        }

        [Test]
        public void C9e_ResetDelete_RemovesEveryMetaKey_KeepsOtherForestKeys()
        {
            var store = new MemorySaveStore();
            var s = NewState();
            s.Add(Currency.Gold, 10, CurrencySource.Dev);
            MetaSave.Save(s, store);
            var bag = new ForestBag();
            bag.ChestList.Add(new ChestEntry(ForestChest.Wood, 2));
            MetaSave.SaveBagChests(bag, store);
            for (int t = 0; t < 3; t++) { store.SetInt("SF.Forest.chest" + t, 1); store.SetInt("SF.Forest.bagChest" + t, 1); }
            store.SetInt("SF.Forest.lv", 7);                // forest key, not meta
            MetaSave.Delete(store);
            Assert.IsFalse(store.HasKey(MetaSave.MetaKey));
            Assert.IsFalse(store.HasKey(MetaSave.BagChestsKey));
            for (int t = 0; t < 3; t++)
            {
                Assert.IsFalse(store.HasKey("SF.Forest.chest" + t));
                Assert.IsFalse(store.HasKey("SF.Forest.bagChest" + t));
            }
            Assert.AreEqual(7, store.GetInt("SF.Forest.lv"), "hero level is not a meta key");
            var s2 = NewState();
            Assert.AreEqual(MetaLoad.Fresh, MetaSave.Load(s2, store, new ForestBag()));
            Assert.AreEqual(0, s2.Gold);
        }

        // ============================================================ decisions 2026-12-03 (two currencies)

        [Test]
        public void D1_ChestGold_Wood15_Silver50_Gold150_OnEveryOpen()
        {
            var s = NewState();
            Assert.AreEqual(15, s.OpenChest(new ChestEntry(ForestChest.Wood, 1)).Gold);
            Assert.AreEqual(50, s.OpenChest(new ChestEntry(ForestChest.Silver, 1)).Gold);
            Assert.AreEqual(150, s.OpenChest(new ChestEntry(ForestChest.Gold, 1)).Gold);
            Assert.AreEqual(215, s.Gold);
        }

        [Test]
        public void D2_Diamond_OnlyFromApi_NeverFromForestChestsSalvageShop()
        {
            var walk = new ForestWalk(null, Seed);
            var s = NewState(level: 3, walk: walk);
            walk.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = ForestTier.King };
            walk.FightEnded(true);
            walk.Bag.ChestList.Add(new ChestEntry(ForestChest.Silver, 3));
            s.ClaimBag(walk.Bag);
            s.Shop.ClaimDaily();
            s.SalvageRarity(GearRarity.White);
            s.Salvage(s.Inventory.Items[0].Id);
            s.Shop.Buy(ShopItem.Spins);
            Assert.Greater(s.Gold, 0);
            Assert.AreEqual(0, s.Diamond, "no diamond from fights, chests, salvage, shop");

            var sources = new List<CurrencySource>();
            s.Wallet.Changed += (c, n, src) => { if (c == Currency.Diamond) sources.Add(src); };
            s.Add(Currency.Diamond, 25, CurrencySource.Quest);
            s.Add(Currency.Diamond, 40, CurrencySource.Purchase);
            Assert.AreEqual(65, s.Diamond);
            CollectionAssert.AreEqual(new[] { CurrencySource.Quest, CurrencySource.Purchase }, sources);
        }

        [Test]
        public void D3_Loss_Takes30PercentOfBagExpAndGold_RoundUp_WalletAndDiamondKept()
        {
            var walk = WalkWithPending(ForestTier.Elite);
            var s = NewState(walk: walk);
            s.Add(Currency.Gold, 500, CurrencySource.Dev);
            s.Add(Currency.Diamond, 40, CurrencySource.Purchase);
            walk.Bag.Exp = 101;
            walk.Bag.Gold = 101;
            walk.FightEnded(false);
            Assert.AreEqual(70, walk.Bag.Exp, "101 - ceil(30.3)");
            Assert.AreEqual(70, walk.Bag.Gold, "101 - ceil(30.3)");
            Assert.AreEqual(500, s.Gold, "wallet gold never lost");
            Assert.AreEqual(40, s.Diamond, "diamond never lost");
            Assert.AreEqual(9, walk.Step, "steps back once");
        }

        [Test]
        public void D4_ClaimBag_OpensEveryChest_FullInventoryAutoSells_TotalGoldMatchesWallet()
        {
            var s = NewState();
            FillInventory(s, 29);
            var bag = new ForestBag { Gold = 80, Exp = 30 };
            bag.ChestList.Add(new ChestEntry(ForestChest.Wood, 3));
            bag.ChestList.Add(new ChestEntry(ForestChest.Gold, 25, GearRarity.Purple));
            var r = s.ClaimBag(bag);
            Assert.AreEqual(2, r.Chests.Count);
            Assert.IsFalse(r.Chests[0].AutoSold);
            Assert.IsTrue(r.Chests[1].AutoSold, "inventory full on the 2nd chest");
            Assert.GreaterOrEqual((int)r.Chests[1].Item.Rarity, (int)GearRarity.Purple);
            Assert.AreEqual(r.TotalGold, s.Gold);
            Assert.AreEqual(80 + 15 + 150 + r.Chests[1].AutoSoldGold, s.Gold);
            Assert.IsTrue(bag.Empty);
            Assert.AreEqual(30, s.Hero.Exp);
        }

        [Test]
        public void D5_KingChest_OpenedAlwaysPurpleOrBetter()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var walk = WalkWithPending(ForestTier.King);
                walk.FightEnded(true);
                var s = NewState(seed: seed);
                var r = s.ClaimBag(walk.Bag);
                Assert.GreaterOrEqual((int)r.Chests.Single().Item.Rarity, (int)GearRarity.Purple, $"seed {seed}");
                Assert.AreEqual(25, r.Chests[0].Item.Level);
            }
        }

        [Test]
        public void D6_Defaults_CountBaseOff_CurrenciesOfEveryPrice()
        {
            var rules = new MetaRules();
            Assert.IsFalse(rules.countBaseInCombat);
            Assert.AreEqual(Currency.Gold, rules.TrainCurrency);
            Assert.AreEqual(Currency.Gold, rules.ShopSpinCurrency);
            Assert.AreEqual(Currency.Diamond, rules.ShopChestCurrency);
            CollectionAssert.AreEqual(new[] { 15, 50, 150 }, rules.ChestGold);
            CollectionAssert.AreEqual(new[] { 20, 60, 150 }, rules.ShopChestPrice);
            CollectionAssert.AreEqual(new[] { 5, 2, 1 }, rules.ShopChestPerDay);
            CollectionAssert.AreEqual(new[] { 100, 200, 300 }, rules.ShopSpinPrices);
            Assert.AreEqual(30, rules.InventoryCap);
            var f = new ForestRules();
            CollectionAssert.AreEqual(new[] { 20, 60, 150, 400 }, new[] { f.GoldWinNormal, f.GoldWinElite, f.GoldWinChief, f.GoldWinKing });
            Assert.AreEqual(GearRarity.Purple, f.KingChestMinRarity);
            Assert.AreEqual(0.30f, f.LossShare, 1e-6);
        }
    }
}
