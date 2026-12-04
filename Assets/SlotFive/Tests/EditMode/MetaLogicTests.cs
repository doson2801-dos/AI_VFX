using System.Linq;
using NUnit.Framework;
using static SlotFive.Tests.SlotFiveFixtures;

namespace SlotFive.Tests
{
    /// <summary>Programmer tests for the meta logic (Docs/UI/slotfive-meta-tabs/ux-spec.md 11 - 12 + decisions 2026-12-03).
    /// Acceptance tests (section 13) are QA's.</summary>
    public class MetaLogicTests
    {
        private static MetaState NewState(int level = 1, int seed = 7, ForestWalk walk = null)
        {
            var hero = new ForestHero { Level = level };
            return new MetaState(new MetaRules(), hero, seed, n => { if (walk != null) walk.SpinsLeft += n; });
        }

        // ------------------------------------------------------------ wallet / currencies

        [Test]
        public void Wallet_TwoCurrencies_AddSpendAndNeverNegative()
        {
            var w = new MetaWallet();
            int events = 0;
            w.Changed += (c, n, s) => events++;
            w.Add(Currency.Gold, 100, CurrencySource.Quest);
            w.Add(Currency.Diamond, 30, CurrencySource.Purchase);
            w.Add(Currency.Gold, -5);                                   // ignored
            Assert.AreEqual(100, w.Gold);
            Assert.AreEqual(30, w.Diamond);
            Assert.IsFalse(w.TrySpend(new MetaPrice(Currency.Diamond, 31)));
            Assert.AreEqual(30, w.Diamond);
            Assert.AreEqual(1, w.Missing(new MetaPrice(Currency.Diamond, 31)));
            Assert.IsTrue(w.TrySpend(MetaPrice.Gold(60)));
            Assert.AreEqual(40, w.Gold);
            Assert.AreEqual(30, w.Diamond, "gold price does not touch diamonds");
            Assert.AreEqual(3, events);
        }

        [Test]
        public void ChestGives_ItsGold_PlusItem()
        {
            var s = NewState();
            var r = s.OpenChest(new ChestEntry(ForestChest.Silver, 4));
            Assert.AreEqual(50, r.Gold);
            Assert.AreEqual(0, r.AutoSoldGold);
            Assert.AreEqual(50, s.Gold);
            Assert.AreEqual(1, s.Inventory.Count);
            Assert.AreEqual(4, r.Item.Level);
            Assert.IsTrue(r.Item.IsNew);
            s.Rules.ChestGold[0] = 33;
            Assert.AreEqual(33, s.OpenChest(new ChestEntry(ForestChest.Wood, 1)).Gold);
        }

        [Test]
        public void FullInventory_AutoSellsTheItem_AndKeepsTheChestGold()
        {
            var s = NewState();
            for (int i = 0; i < 30; i++) s.Inventory.Add(new GearItem { Id = 1000 + i });
            var r = s.OpenChest(new ChestEntry(ForestChest.Wood, 1));
            Assert.AreEqual(30, s.Inventory.Count);
            Assert.AreEqual(GearFactory.SalvageValue(s.Rules, r.Item), r.AutoSoldGold);
            Assert.AreEqual(15 + r.AutoSoldGold, s.Gold);
        }

        // ------------------------------------------------------------ forest bag

        [Test]
        public void Bag_GoldPerTier_LossTakes30Percent_KingChestMinPurple()
        {
            var w = new ForestWalk();
            int[] gold = { 20, 60, 150, 400 };
            for (int t = 0; t < 4; t++)
            {
                w.Bag.Clear();
                w.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = (ForestTier)t };
                w.FightEnded(true);
                Assert.AreEqual(gold[t], w.Bag.Gold);
            }
            var king = w.Bag.ChestList.Single();
            Assert.AreEqual(ForestChest.Gold, king.Tier);
            Assert.AreEqual(25, king.Level);
            Assert.AreEqual(GearRarity.Purple, king.MinRarity);

            w.Bag.Clear(); w.Bag.Gold = 100; w.LoseShare(); Assert.AreEqual(70, w.Bag.Gold);
            w.Bag.Gold = 1; w.LoseShare(); Assert.AreEqual(0, w.Bag.Gold);
            w.Bag.Gold = 5; Assert.IsFalse(w.Bag.Empty);
        }

        [Test]
        public void ClaimBag_GoldToWallet_OpensChestsInOrder_ClearsBag()
        {
            var s = NewState();
            var bag = new ForestBag { Exp = 50, Gold = 120 };
            bag.ChestList.Add(new ChestEntry(ForestChest.Wood, 3));
            bag.ChestList.Add(new ChestEntry(ForestChest.Gold, 16));
            bag.Stats[2] = 1;
            var r = s.ClaimBag(bag);
            Assert.AreEqual(2, r.Chests.Count);
            Assert.AreEqual(ForestChest.Wood, r.Chests[0].Chest.Tier);
            Assert.AreEqual(16, r.Chests[1].Item.Level);
            Assert.AreEqual(120 + 15 + 150, s.Gold);
            Assert.AreEqual(r.TotalGold, s.Gold);
            Assert.IsTrue(bag.Empty);
            Assert.AreEqual(1, s.Hero.BonusStats[2]);
            Assert.AreEqual(0, s.Wallet.Diamond, "diamonds never come from the bag");
        }

        [Test]
        public void ChestTally_MatchesTheList()
        {
            var bag = new ForestBag();
            bag.Chests[1] = 2;
            bag.ChestList.Add(new ChestEntry(ForestChest.Gold, 9));
            Assert.AreEqual(3, bag.ChestCount);
            Assert.AreEqual(2, bag.Chests[1]);
            bag.Chests[1] = 0;
            Assert.AreEqual(1, bag.ChestCount);
        }

        // ------------------------------------------------------------ gear

        [Test]
        public void Gear_MainValues_SubLinesDistinct_MinRarity()
        {
            var f = new GearFactory(new MetaRules(), 3);
            Assert.AreEqual(8f, f.MainValue(GearSlot.Weapon, GearRarity.White, 1));
            Assert.AreEqual(18f, f.MainValue(GearSlot.Weapon, GearRarity.Orange, 1));
            Assert.AreEqual(10f, f.MainValue(GearSlot.Weapon, GearRarity.White, 11));
            for (int i = 0; i < 500; i++)
            {
                var it = f.Roll(ForestChest.Gold, 1 + i % 30, GearRarity.Purple);
                Assert.GreaterOrEqual((int)it.Rarity, (int)GearRarity.Purple);
                Assert.AreEqual(f.Rules.SubLines[(int)it.Rarity], it.Subs.Count);
                Assert.AreEqual(it.Subs.Count, it.Subs.Select(l => l.Kind).Distinct().Count());
                Assert.IsFalse(it.Subs.Any(l => l.Kind == it.Main.Kind));
                foreach (var l in it.Subs)
                {
                    f.SubRange(l.Kind, it.Level, out float min, out float max);
                    Assert.That(l.Value, Is.InRange(min - 1e-4f, max + 1e-4f), $"{l.Kind} Lv{it.Level}");
                }
            }
        }

        [Test]
        public void Gear_SameSeed_SameItems()
        {
            var a = new GearFactory(new MetaRules(), 42);
            var b = new GearFactory(new MetaRules(), 42);
            for (int i = 0; i < 50; i++)
            {
                var x = a.Roll(ForestChest.Silver, 5); var y = b.Roll(ForestChest.Silver, 5);
                Assert.AreEqual(x.Slot, y.Slot); Assert.AreEqual(x.Rarity, y.Rarity); Assert.AreEqual(x.Main.Value, y.Main.Value);
                CollectionAssert.AreEqual(x.Subs.Select(l => l.Value).ToArray(), y.Subs.Select(l => l.Value).ToArray());
            }
        }

        [Test]
        public void Equip_Replace_Unequip_Salvage()
        {
            var s = NewState();
            var a = s.Factory.Make(GearSlot.Ring, GearRarity.Green, 1); a.Id = s.NextId++;
            var b = s.Factory.Make(GearSlot.Ring, GearRarity.Blue, 3); b.Id = s.NextId++;
            s.Inventory.Add(a); s.Inventory.Add(b);
            Assert.AreEqual(GearOp.Ok, s.Equip(a.Id));
            Assert.AreEqual(1, s.Inventory.Count);
            Assert.AreEqual(GearOp.Ok, s.Equip(b.Id));
            Assert.AreSame(b, s.Loadout.Get(GearSlot.Ring));
            Assert.IsTrue(s.Inventory.Contains(a.Id));
            Assert.AreEqual(GearOp.IsWorn, s.Salvage(b.Id));
            Assert.AreEqual(GearOp.Ok, s.Salvage(a.Id));
            Assert.AreEqual(25, s.Gold);                                         // Green Lv1
            for (int i = 0; i < 30; i++) s.Inventory.Add(new GearItem { Id = 500 + i });
            Assert.AreEqual(GearOp.InventoryFull, s.Unequip(GearSlot.Ring));
            s.Inventory.Remove(500);
            Assert.AreEqual(GearOp.Ok, s.Unequip(GearSlot.Ring));
            Assert.AreEqual(66, GearFactory.SalvageValue(s.Rules, new GearItem { Rarity = GearRarity.Blue, Level = 3 }));   // 60 x 1.1
        }

        [Test]
        public void SalvageWhite_LeavesWornGear()
        {
            var s = NewState();
            var worn = s.Factory.Make(GearSlot.Hat, GearRarity.White, 1); worn.Id = s.NextId++;
            s.Inventory.Add(worn); s.Equip(worn.Id);
            for (int i = 0; i < 3; i++) { var w = s.Factory.Make(GearSlot.Boots, GearRarity.White, 1); w.Id = s.NextId++; s.Inventory.Add(w); }
            var g = s.Factory.Make(GearSlot.Boots, GearRarity.Green, 1); g.Id = s.NextId++; s.Inventory.Add(g);
            Assert.AreEqual(30, s.SalvageRarity(GearRarity.White));
            Assert.AreEqual(1, s.Inventory.Count);
            Assert.AreSame(worn, s.Loadout.Get(GearSlot.Hat));
        }

        // ------------------------------------------------------------ combat stats

        [Test]
        public void StatCalc_Lv1Bare_IsTheOldHero_AndPointsAddUp()
        {
            var t = Brief();
            var prog = new ProgressionRules();
            var s = NewState();
            var bare = prog.HeroStats(t, 1);
            var now = s.Preview(prog, t);
            Assert.AreEqual(bare.ToString(), now.ToString());
            s.Hero.Trained[0] = 10; s.Hero.Trained[1] = 10; s.Hero.Trained[2] = 3;
            var b = s.Bonus();
            Assert.AreEqual(10, b.attack);
            Assert.AreEqual(0.5f, b.critPct, 1e-4);
            Assert.AreEqual(1.0f, b.dodgePct, 1e-4);
            Assert.AreEqual(1.5f, b.accuracyPct, 1e-4);
            Assert.AreEqual(15, b.hp);
            Assert.AreEqual(2, b.armor, "3 x 0.5 = 1.5 rounds once, away from zero");
            s.Rules.countBaseInCombat = true;
            Assert.AreEqual(15, s.Bonus().attack, "base 5 counts too");
        }

        [Test]
        public void StatCalc_Gear_AndDeltaAndEncounter()
        {
            var t = Brief();
            var prog = new ProgressionRules();
            var s = NewState(level: 5);
            var sword = new GearItem { Id = s.NextId++, Slot = GearSlot.Weapon, Rarity = GearRarity.Green, Level = 1, Main = new GearLine(GearStatKind.Attack, 10) };
            sword.Subs.Add(new GearLine(GearStatKind.AttackPct, 3));
            s.Inventory.Add(sword);
            var d = s.Delta(prog, t, sword);
            var before = s.Preview(prog, t);
            s.Equip(sword.Id);
            var after = s.Preview(prog, t);
            Assert.AreEqual(after.attack - before.attack, d.attack);
            Assert.AreEqual(3f, s.Bonus().attackPct, 1e-4);
            Assert.AreEqual(10, s.Bonus().attack);
            Assert.AreEqual(8, s.Bonus().mp, "MpPerLevel 2 x (5-1)");
            var geared = new Encounter(prog, s.Profile(), null, 5);
            var plain = new Encounter(prog, new HeroProfile(5), null, 5);
            Assert.Greater(geared.HeroStats(t).attack, plain.HeroStats(t).attack);
        }

        // ------------------------------------------------------------ training

        [Test]
        public void FreePoints_AndTraining()
        {
            var s = NewState(level: 5);
            Assert.AreEqual(12, s.Training.FreePoints);
            Assert.IsTrue(s.Training.Allocate(ForestStat.Agility));
            Assert.AreEqual(11, s.Training.FreePoints);
            Assert.AreEqual(5 + 4 + 1, s.StatTotal(ForestStat.Agility));
            int[] costs = { 50, 60, 70, 80, 95, 115 };
            for (int n = 0; n < costs.Length; n++) Assert.AreEqual(costs[n], s.Training.Cost(n), $"n{n}");
            Assert.AreEqual(1160, s.Training.Cost(19));
            Assert.AreEqual(TrainResult.NotEnoughGold, s.Training.Buy(ForestStat.Strength));
            s.Add(Currency.Gold, 110, CurrencySource.Dev);
            Assert.AreEqual(TrainResult.Ok, s.Training.Buy(ForestStat.Strength));
            Assert.AreEqual(TrainResult.Ok, s.Training.Buy(ForestStat.Strength));
            Assert.AreEqual(0, s.Gold);
            Assert.AreEqual(2, s.Training.Level(ForestStat.Strength));
            s.Hero.Trained[2] = 20;
            Assert.AreEqual(TrainResult.Max, s.Training.Buy(ForestStat.Vitality));
            Assert.AreEqual(Currency.Gold, s.Training.NextPrice(ForestStat.Strength).Currency);
        }

        // ------------------------------------------------------------ shop

        [Test]
        public void Shop_DailyGift_SpinsForGold_ChestsForDiamond()
        {
            var walk = new ForestWalk();
            var s = NewState(level: 6, walk: walk);
            s.CheckDay("2026-12-03");
            var gift = s.Shop.ClaimDaily();
            Assert.IsTrue(gift.Ok);
            Assert.AreEqual(6, gift.Chests[0].Item.Level);
            Assert.AreEqual(ShopStatus.AlreadyClaimed, s.Shop.ClaimDaily().Status);

            s.Add(Currency.Gold, 1000, CurrencySource.Dev);
            int g = s.Gold;
            foreach (int p in new[] { 100, 200, 300 })
            {
                var r = s.Shop.Buy(ShopItem.Spins);
                Assert.AreEqual(p, r.Paid.Amount);
                Assert.AreEqual(Currency.Gold, r.Paid.Currency);
            }
            Assert.AreEqual(ShopStatus.SoldOut, s.Shop.Buy(ShopItem.Spins).Status);
            Assert.AreEqual(15 + 15, walk.SpinsLeft);
            Assert.AreEqual(g - 600, s.Gold);

            Assert.AreEqual(ShopStatus.NotEnoughMoney, s.Shop.Buy(ShopItem.ChestGold).Status, "gold coins cannot buy chests");
            s.Add(Currency.Diamond, 300, CurrencySource.Purchase);
            int gold = s.Gold;
            var gc = s.Shop.Buy(ShopItem.ChestGold);
            Assert.IsTrue(gc.Ok);
            Assert.AreEqual(new MetaPrice(Currency.Diamond, 150), gc.Paid);
            Assert.AreEqual(150, s.Diamond);
            Assert.AreEqual(gold + gc.Chests[0].TotalGold, s.Gold);
            Assert.AreEqual(ShopStatus.SoldOut, s.Shop.Buy(ShopItem.ChestGold).Status);
            Assert.AreEqual(2, s.Shop.Limit(ShopItem.ChestSilver));
            Assert.AreEqual(5, s.Shop.Limit(ShopItem.ChestWood));

            Assert.IsFalse(s.CheckDay("2026-12-03"));
            Assert.IsTrue(s.CheckDay("2026-12-04"));
            Assert.IsTrue(s.Shop.HasDailyGift);
            Assert.AreEqual(0, s.Shop.Count(ShopItem.ChestGold));
        }

        // ------------------------------------------------------------ tabs

        [Test]
        public void TabBar_SelectLockHideBadges()
        {
            var m = new TabBarModel();
            Assert.AreEqual(MetaTab.Home, m.Selected);
            Assert.IsTrue(m.TrySelect(MetaTab.Equip));
            Assert.AreEqual(MetaTab.Equip, m.Prev);
            m.Locked = true;
            Assert.IsFalse(m.TrySelect(MetaTab.Shop));
            Assert.AreEqual(MetaTab.Equip, m.Selected);
            m.ForceHome();
            Assert.AreEqual(MetaTab.Home, m.Selected);
            Assert.IsFalse(m.Locked);
            m.TrySelect(MetaTab.Shop);
            Assert.AreEqual(MetaTab.Shop, m.Next);
            m.Visible = false;
            Assert.IsFalse(m.TrySelect(MetaTab.Home));
            m.SetBadge(MetaTab.Upgrade, true);
            Assert.IsTrue(m.Badge(MetaTab.Upgrade));
            Assert.IsFalse(m.Badge(MetaTab.Shop));
        }

        // ------------------------------------------------------------ layout

        [Test]
        public void Layout_TabBarStrip_HomeBottomAboveTheBar()
        {
            Assert.AreEqual(new UnityEngine.Rect(0, 880, 540, 80), SlotFiveLayout.MetaTabBar);
            float x = 0;
            foreach (var r in SlotFiveLayout.MetaTab) { Assert.AreEqual(x, r.x, 1e-3); x = r.xMax; Assert.GreaterOrEqual(r.height, 44); }
            Assert.AreEqual(540f, x, 1e-3);
            Assert.AreEqual(SlotFiveLayout.MetaTab[0].width, SlotFiveLayout.MetaTab[1].width, 1e-3);   // even tabs (art lead 2026-12-04)
            foreach (var r in new[] { SlotFiveLayout.ForestSpinsText, SlotFiveLayout.ForestSpinBtn, SlotFiveLayout.ForestBag, SlotFiveLayout.ForestHomeBtn, SlotFiveLayout.ForestWallet })
                Assert.LessOrEqual(r.yMax, 880f, r.ToString());
            foreach (var r in new[] { SlotFiveLayout.MetaGearEquip, SlotFiveLayout.MetaGearSell, SlotFiveLayout.MetaGearClose, SlotFiveLayout.MetaRowAdd,
                         SlotFiveLayout.MetaRowTrain, SlotFiveLayout.MetaShopDaily, SlotFiveLayout.MetaShopSpins, SlotFiveLayout.MetaShopChest(2), SlotFiveLayout.MetaRewardClose, SlotFiveLayout.MetaSellWhite })
                Assert.IsTrue(r.width >= 44 && r.height >= 44, r.ToString());
        }

        // ------------------------------------------------------------ save

        [Test]
        public void Save_RoundTrip_EveryField()
        {
            var store = new MemorySaveStore();
            var s = NewState(level: 4);
            s.Add(Currency.Gold, 321, CurrencySource.Dev);
            s.Add(Currency.Diamond, 45, CurrencySource.Purchase);
            s.Hero.Allocated[1] = 2; s.Hero.Trained[0] = 3;
            for (int i = 0; i < 4; i++) s.OpenChest(new ChestEntry(ForestChest.Silver, 2 + i));
            var first = s.Inventory.Items[0];
            s.Equip(first.Id);
            s.CheckDay("2026-12-03");
            s.Shop.ClaimDaily();
            MetaSave.Save(s, store);

            var hero2 = new ForestHero { Level = 4 };
            var s2 = new MetaState(new MetaRules(), hero2, 1);
            Assert.AreEqual(MetaLoad.Loaded, MetaSave.Load(s2, store, new ForestBag()));
            Assert.AreEqual(s.Gold, s2.Gold);
            Assert.AreEqual(45, s2.Diamond);
            Assert.AreEqual(2, hero2.Allocated[1]);
            Assert.AreEqual(3, hero2.Trained[0]);
            Assert.AreEqual(s.Inventory.Count, s2.Inventory.Count);
            var w2 = s2.Loadout.Get(first.Slot);
            Assert.AreEqual(first.Id, w2.Id);
            Assert.AreEqual(first.Rarity, w2.Rarity);
            CollectionAssert.AreEqual(first.Subs.Select(l => l.Value).ToArray(), w2.Subs.Select(l => l.Value).ToArray());
            Assert.IsTrue(s2.Shop.DailyClaimed);
            Assert.AreEqual("2026-12-03", s2.Shop.Day);
            Assert.AreEqual(s.NextId, s2.NextId);
            Assert.IsFalse(s2.OpenChest(new ChestEntry(ForestChest.Wood, 1)).Item.Id < s.NextId, "new ids never reuse old ones");
        }

        [Test]
        public void Save_NewerVersion_KeepsDefaultAndBlocksWrite()
        {
            var store = new MemorySaveStore();
            store.SetString(MetaSave.MetaKey, "{\"version\":99,\"gold\":5}");
            var s = NewState();
            Assert.AreEqual(MetaLoad.NewerVersion, MetaSave.Load(s, store, new ForestBag()));
            Assert.AreEqual(0, s.Gold);
            Assert.IsTrue(s.SaveBlocked);
            MetaSave.Save(s, store);
            StringAssert.Contains("99", store.GetString(MetaSave.MetaKey));
        }

        [Test]
        public void Migration_OldChests_GoToTheBagAtHeroLevel_Once()
        {
            var store = new MemorySaveStore();
            store.SetInt("SF.Forest.chest0", 2);
            store.SetInt("SF.Forest.chest1", 1);
            store.SetInt("SF.Forest.chest2", 0);
            store.SetInt("SF.Forest.bagChest2", 1);
            var bag = new ForestBag();
            MetaSave.LoadBagChests(bag, store);
            Assert.AreEqual(1, bag.Chests[2]);
            var s = NewState(level: 7);
            MetaSave.Load(s, store, bag);
            Assert.AreEqual(4, bag.ChestCount);
            Assert.AreEqual(2, bag.ChestList.Count(c => c.Tier == ForestChest.Wood && c.Level == 7));
            Assert.AreEqual(1, bag.ChestList.Count(c => c.Tier == ForestChest.Silver && c.Level == 7));
            Assert.IsFalse(store.HasKey("SF.Forest.chest0"));
            Assert.IsFalse(store.HasKey("SF.Forest.bagChest2"));
            MetaSave.Load(s, store, bag);
            Assert.AreEqual(4, bag.ChestCount, "only once");

            MetaSave.SaveBagChests(bag, store);
            var back = new ForestBag();
            MetaSave.LoadBagChests(back, store);
            CollectionAssert.AreEqual(bag.ChestList, back.ChestList);
            MetaSave.Save(s, store);
            MetaSave.Delete(store);
            Assert.IsFalse(store.HasKey(MetaSave.MetaKey));
            Assert.IsFalse(store.HasKey(MetaSave.BagChestsKey));
        }
    }
}
