using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SlotFive.Tests
{
    /// <summary>Programmer tests for gear tier / level-up / art set (plan_2026-12-05_todo.md 5 + 6, art lead defaults Q6 Q7 Q9):
    /// caps 20 / 40 / 60 / 80 / 100, stones 1 + floor(Lv / 10), 1 recipe at each 10 milestone, no gold, MetaSave v3.</summary>
    public class GearUpgradeTests
    {
        private static MetaState NewState(int seed = 7) => new MetaState(new MetaRules(), new ForestHero { Level = 5 }, seed);

        private static GearItem Add(MetaState s, GearSlot slot, GearRarity r, int level)
        {
            var it = s.Factory.Make(slot, r, level);
            it.Id = s.NextId++;
            s.Inventory.Add(it);
            return it;
        }

        private static void Give(MetaState s, int stone, int recipe)
        {
            s.Wallet.Set(Currency.Stone, stone);
            s.Wallet.Set(Currency.Recipe, recipe);
        }

        [Test]
        public void Rarity_GoldKeepsValue4()
        {
            Assert.AreEqual(4, (int)GearRarity.Gold);
            Assert.AreEqual(5, Enum.GetValues(typeof(GearRarity)).Length);
        }

        [Test]
        public void Caps_PerRarity_AndDropsClampedToCap()
        {
            var u = new GearUpgradeRules();
            CollectionAssert.AreEqual(new[] { 20, 40, 60, 80, 100 }, Enumerable.Range(0, 5).Select(r => u.Cap((GearRarity)r)).ToArray());
            var f = new GearFactory(new MetaRules(), 3);
            Assert.AreEqual(20, f.Make(GearSlot.Ring, GearRarity.White, 35).Level, "White Lv35 drop -> 20");
            Assert.AreEqual(35, f.Make(GearSlot.Ring, GearRarity.Green, 35).Level, "under the cap: kept");
            Assert.AreEqual(f.MainValue(GearSlot.Weapon, GearRarity.White, 20), f.Make(GearSlot.Weapon, GearRarity.White, 99).Main.Value);
            for (int i = 0; i < 300; i++)
            {
                var it = f.Roll(ForestChest.Wood, 1 + i % 60);
                Assert.LessOrEqual(it.Level, u.Cap(it.Rarity));
            }
        }

        [Test]
        public void Cost_StonesPerLevel_RecipeAtMilestones_NoGold()
        {
            var u = new GearUpgradeRules();
            Assert.AreEqual(1, u.Cost(1).Stone);
            Assert.AreEqual(1, u.Cost(9).Stone);
            Assert.AreEqual(2, u.Cost(10).Stone);
            Assert.AreEqual(2, u.Cost(14).Stone);
            Assert.AreEqual(3, u.Cost(20).Stone);
            Assert.AreEqual(10, u.Cost(99).Stone);
            Assert.AreEqual(0, u.Cost(9).Recipe);
            Assert.AreEqual(1, u.Cost(10).Recipe, "Lv10 -> 11");
            Assert.AreEqual(0, u.Cost(11).Recipe);
            Assert.AreEqual(1, u.Cost(20).Recipe);
            Assert.AreEqual(0, u.Cost(50).Gold);
            int stones = 0, recipes = 0;
            for (int lv = 1; lv < 100; lv++) { stones += u.Cost(lv).Stone; recipes += u.Cost(lv).Recipe; }
            Assert.AreEqual(9, recipes, "Lv1 -> 100: 9 recipes");
            Assert.AreEqual(9 * 1 + 10 * (2 + 3 + 4 + 5 + 6 + 7 + 8 + 9 + 10), stones, "Lv1 -> 100 stones");
        }

        [Test]
        public void Upgrade_Normal_PaysStones_RaisesLevelAndLines()
        {
            var s = NewState();
            var it = Add(s, GearSlot.Weapon, GearRarity.Blue, 14);
            var subsBefore = it.Subs.Select(l => l.Value).ToArray();
            Give(s, 35, 0);
            Assert.AreEqual(GearOp.Ok, s.UpgradeItem(it.Id));
            Assert.AreEqual(15, it.Level);
            Assert.AreEqual(33, s.Stone, "Lv14 -> 15 costs 2");
            Assert.AreEqual(s.Factory.MainValue(GearSlot.Weapon, GearRarity.Blue, 15), it.Main.Value);
            for (int i = 0; i < it.Subs.Count; i++) Assert.GreaterOrEqual(it.Subs[i].Value, subsBefore[i] - 1e-4f);
        }

        [Test]
        public void Upgrade_SubLines_MatchRollFormula_NoDrift()
        {
            var s = NewState();
            var it = Add(s, GearSlot.Ring, GearRarity.Gold, 1);
            var bases = it.Subs.Select(l => l.Base).ToArray();
            Give(s, 100000, 100);
            Assert.AreEqual(99, s.UpgradeItemMany(it.Id));
            Assert.AreEqual(100, it.Level);
            for (int i = 0; i < it.Subs.Count; i++)
            {
                Assert.AreEqual(bases[i], it.Subs[i].Base, "base kept");
                Assert.AreEqual(s.Factory.SubValue(it.Subs[i].Kind, bases[i], 100), it.Subs[i].Value, 1e-4f);
                s.Factory.SubRange(it.Subs[i].Kind, 100, out float lo, out float hi);
                Assert.That(it.Subs[i].Value, Is.InRange(lo - 1e-4f, hi + 1e-4f));
            }
            Assert.AreEqual(s.Factory.MainValue(GearSlot.Ring, GearRarity.Gold, 100), it.Main.Value);
        }

        [Test]
        public void Upgrade_NotEnough_ChangesNothing()
        {
            var s = NewState();
            var it = Add(s, GearSlot.Hat, GearRarity.Blue, 14);
            var main = it.Main.Value;
            Give(s, 1, 5);
            Assert.AreEqual(GearOp.NoStone, s.UpgradeItem(it.Id));
            Assert.AreEqual(14, it.Level); Assert.AreEqual(main, it.Main.Value); Assert.AreEqual(1, s.Stone); Assert.AreEqual(5, s.Recipe);

            var m = Add(s, GearSlot.Hat, GearRarity.Blue, 20);
            Give(s, 35, 0);
            Assert.AreEqual(GearOp.NoRecipe, s.UpgradeItem(m.Id), "milestone Lv20 -> 21 without a recipe");
            Assert.AreEqual(20, m.Level); Assert.AreEqual(35, s.Stone);
            Give(s, 35, 1);
            Assert.AreEqual(GearOp.Ok, s.UpgradeItem(m.Id));
            Assert.AreEqual(21, m.Level); Assert.AreEqual(32, s.Stone); Assert.AreEqual(0, s.Recipe);
            Assert.AreEqual(GearOp.NotFound, s.UpgradeItem(9999));
        }

        [Test]
        public void Upgrade_Cap_MaxLevel()
        {
            var s = NewState();
            var it = Add(s, GearSlot.Boots, GearRarity.White, 18);
            Give(s, 100, 10);
            Assert.AreEqual(2, s.UpgradeRun(it, out var total));
            Assert.AreEqual(4, total.Stone);
            Assert.AreEqual(2, s.UpgradeItemMany(it.Id));
            Assert.AreEqual(20, it.Level);
            Assert.IsTrue(s.IsMaxLevel(it));
            Assert.AreEqual(GearOp.MaxLevel, s.UpgradeItem(it.Id));
            Assert.AreEqual(96, s.Stone);
        }

        [Test]
        public void UpgradeRun_StopsWhenWalletRunsOut_MockupNumbers()
        {
            // mockup upgrade_states: Blue Lv14 / 60, 35 stones, 1 recipe -> NÂNG ×13 costs 33 stones + 1 recipe
            var s = NewState();
            var it = Add(s, GearSlot.Weapon, GearRarity.Blue, 14);
            Give(s, 35, 1);
            Assert.AreEqual(13, s.UpgradeRun(it, out var total));
            Assert.AreEqual(33, total.Stone);
            Assert.AreEqual(1, total.Recipe);
            Assert.AreEqual(13, s.UpgradeItemMany(it.Id));
            Assert.AreEqual(27, it.Level);
            Assert.AreEqual(2, s.Stone);
            Assert.AreEqual(0, s.Recipe);
        }

        [Test]
        public void Upgrade_WornItem_UpdatesCombatBonus()
        {
            var s = NewState();
            var sword = Add(s, GearSlot.Weapon, GearRarity.Purple, 1);
            Assert.AreEqual(GearOp.Ok, s.Equip(sword.Id));
            int before = s.Bonus().attack;
            Give(s, 1000, 10);
            Assert.AreEqual(39, s.UpgradeItemMany(sword.Id, 39));
            Assert.AreEqual(40, s.Loadout.Get(GearSlot.Weapon).Level);
            Assert.Greater(s.Bonus().attack, before);
            Assert.AreEqual(s.Profile().Equipment.attack, s.Bonus().attack);
        }

        [Test]
        public void Art_RolledOnDrop_EvenSpread_KeptByClone()
        {
            var f = new GearFactory(new MetaRules(), 11);
            var n = new int[3];
            const int total = 9000;
            for (int i = 0; i < total; i++) { var it = f.Roll(ForestChest.Silver, 5); Assert.That(it.Art, Is.InRange(0, 2)); n[it.Art]++; }
            foreach (var c in n) Assert.That(c * 100.0 / total, Is.InRange(100.0 / 3 - 2, 100.0 / 3 + 2), "art even ±2 %");
            var a = new GearFactory(new MetaRules(), 5).Roll(ForestChest.Gold, 9);
            var b = new GearFactory(new MetaRules(), 5).Roll(ForestChest.Gold, 9);
            Assert.AreEqual(a.Art, b.Art, "same seed, same art");
            Assert.AreEqual(a.Art, a.Clone().Art);
        }

        [Test]
        public void Art_DoesNotShiftOldRolls()
        {
            // art uses its own stream: slot / rarity / sub lines of a seed are the same as before the art field
            var f = new GearFactory(new MetaRules(), 42);
            var x = f.Roll(ForestChest.Silver, 5);
            var rng = new System.Random(42);
            var slot = (GearSlot)rng.Next(6);
            Assert.AreEqual(slot, x.Slot);
        }

        [Test]
        public void Save_V3_KeepsArtLevelBases()
        {
            var s = NewState();
            var it = Add(s, GearSlot.Armor, GearRarity.Purple, 30);
            it.Art = 2;
            var worn = Add(s, GearSlot.Weapon, GearRarity.Gold, 70);
            s.Equip(worn.Id);
            Give(s, 500, 5);
            s.UpgradeItemMany(worn.Id, 3);
            var json = MetaSave.ToJson(s);
            StringAssert.Contains("\"version\":3", json);
            var t = NewState();
            Assert.AreEqual(MetaLoad.Loaded, MetaSave.FromJson(t, json));
            var it2 = t.FindItem(it.Id); var w2 = t.Loadout.Get(GearSlot.Weapon);
            Assert.AreEqual(2, it2.Art);
            Assert.AreEqual(worn.Art, w2.Art);
            Assert.AreEqual(73, w2.Level);
            CollectionAssert.AreEqual(worn.Subs.Select(l => l.Base).ToArray(), w2.Subs.Select(l => l.Base).ToArray());
            CollectionAssert.AreEqual(worn.Subs.Select(l => l.Value).ToArray(), w2.Subs.Select(l => l.Value).ToArray());
        }

        [Test]
        public void Save_V2_OldItems_ArtFromId_LevelClampedToCap()
        {
            const string v2 = "{\"version\":2,\"gold\":10,\"stone\":3,\"recipe\":1,\"nextId\":9," +
                "\"items\":[{\"id\":5,\"slot\":4,\"rarity\":0,\"level\":25,\"mainKind\":5,\"mainValue\":2.0,\"subKinds\":[],\"subValues\":[],\"isNew\":false}," +
                "{\"id\":6,\"slot\":3,\"rarity\":2,\"level\":12,\"mainKind\":7,\"mainValue\":3.0,\"subKinds\":[0,3],\"subValues\":[2,3.5],\"isNew\":true}]," +
                "\"worn\":[],\"equipped\":[0,0,0,0,0,0]}";
            var s = NewState();
            Assert.AreEqual(MetaLoad.Loaded, MetaSave.FromJson(s, v2));
            var white = s.FindItem(5); var blue = s.FindItem(6);
            Assert.AreEqual(20, white.Level, "White Lv25 -> cap 20");
            Assert.AreEqual(s.Factory.MainValue(GearSlot.Ring, GearRarity.White, 20), white.Main.Value, "main recomputed at the cap");
            Assert.AreEqual(12, blue.Level, "under the cap: kept");
            Assert.AreEqual(3.0f, blue.Main.Value, "under the cap: values kept");
            Assert.AreEqual(MetaSave.OldArt(5), white.Art);
            Assert.AreEqual(MetaSave.OldArt(6), blue.Art);
            Assert.AreEqual(MetaSave.OldArt(5), MetaSave.OldArt(5), "deterministic");
            // an old item without bases still levels up from its value
            s.Wallet.Set(Currency.Stone, 10);
            Assert.AreEqual(GearOp.Ok, s.UpgradeItem(6));
            Assert.AreEqual(13, blue.Level);
            Assert.Greater(blue.Subs[0].Base, 0f);
            var arts = Enumerable.Range(1, 300).Select(MetaSave.OldArt).ToArray();
            for (int a = 0; a < 3; a++) Assert.Greater(arts.Count(x => x == a), 70, "old art spread");
        }
    
        [Test]
        public void InlineIcons_LoneDegenerateMarkerVertex_IsIgnored()
        {
            // QA đợt D: a stray recipe icon over "max Lv100" came from one 0 x 0 vertex in the recipe marker colour
            UIVertex V(float x, float y, Color32 c) { var v = UIVertex.simpleVert; v.position = new Vector3(x, y); v.color = c; return v; }
            var white = new Color32(255, 255, 255, 255);
            var recipe = InlineIconText.Marker[3]; var stone = InlineIconText.Marker[2];
            var verts = new List<UIVertex>
            {
                V(0, 0, white), V(5, 0, white), V(5, 5, white), V(0, 5, white),
                V(7, 3, recipe),                                                         // lone vertex
                V(8, 0, white), V(9, 0, white), V(9, 5, white), V(8, 5, white),
                V(10, 4, recipe), V(10, 4, recipe), V(10, 4, recipe), V(10, 4, recipe),  // zero-area quad
                V(20, 0, stone), V(30, 0, stone), V(30, 12, stone), V(20, 12, stone),    // real stone glyph
            };
            var found = InlineIconText.FindMarkers(verts);
            Assert.AreEqual(1, found.Count);
            Assert.AreEqual(2, found[0].kind);
            Assert.AreEqual(new Rect(20, 0, 10, 12), found[0].rect);
            StringAssert.Contains(InlineIconText.MarkerHex[2], MetaText.Sym(Currency.Stone));
            StringAssert.Contains(InlineIconText.MarkerHex[3], MetaText.Sym(Currency.Recipe));
        }
    }
}
