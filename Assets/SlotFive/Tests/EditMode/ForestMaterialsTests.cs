using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace SlotFive.Tests
{
    /// <summary>Upgrade stones / recipes (plan_2026-12-05_todo.md 4, art lead Q5 default) + QA fixes of item 3 (2026-12-05).</summary>
    public class ForestMaterialsTests
    {
        private const string TablePath = "Assets/SlotFive/Progression/Forest/LT_Map01.asset";

        private static ForestWalk Walk(int seed, int baseSeed, bool combos = true, int steps = 100000)
        {
            var w = new ForestWalk(seed: seed) { BaseSeed = baseSeed };
            w.Rules.UnlimitedSpins = true;
            w.Rules.Steps = steps;
            if (combos) w.Rules.Combo = new ForestComboRules();
            return w;
        }

        private static GearItem Item(int id, GearRarity r) =>
            new GearItem { Id = id, Slot = GearSlot.Ring, Rarity = r, Level = 1, Main = new GearLine(GearStatKind.CritPct, 1f) };

        // ------------------------------------------------------------ QA fixes (item 3)

        [Test]
        public void Pending_CarriesThePairBonus_AndTheComboThroughTheSave()
        {
            var w = Walk(4, 404);
            int found = 0;
            for (int i = 0; i < 4000 && found < 5; i++)
            {
                if (w.Pending != null) w.FightEnded(true);
                var r = w.Roll();
                if (r.Event != ForestEvent.Monster || r.Pattern != ForestPattern.Pair || r.Odd != ForestEvent.Exp) continue;
                found++;
                var p = w.Pending.Value;
                Assert.Greater(r.BonusExp, 0);
                Assert.AreEqual(r.BonusExp, p.BonusExp, "pending is the finished roll");
                CollectionAssert.AreEqual(r.Symbols, p.Symbols);
                var back = ForestWalk.DecodePending(ForestWalk.EncodePending(p)).Value;
                Assert.AreEqual(p.Pattern, back.Pattern);
                CollectionAssert.AreEqual(p.Symbols, back.Symbols);
                Assert.AreEqual(p.Odd, back.Odd);
                Assert.AreEqual(p.BonusExp, back.BonusExp);
                Assert.AreEqual(p.MonsterId, back.MonsterId);
            }
            Assert.Greater(found, 0);
            var old = ForestWalk.DecodePending("1|12|17|e1").Value;    // old 4-field save
            Assert.AreEqual(ForestPattern.Single, old.Pattern);
            Assert.IsNull(old.Symbols);
        }

        [Test]
        public void TripleMonster_DroppedToNormal_AlwaysGetsTheWinBonus()
        {
            var table = AssetDatabase.LoadAssetAtPath<ForestLevelTable>(TablePath);
            Assert.IsNotNull(table, TablePath);
            var elites = table.roster.Where(e => e.tier == ForestTier.Elite).Select(e => e.id).ToList();
            int triples = 0;
            // QA repro: seed 2, BaseSeed 202, step 73, every elite beaten; then more spins at that step
            for (int spun = 0; spun < 3000; spun++)
            {
                var w = Walk(2, 202, steps: table.settings.steps);
                w.Spawns = table;
                foreach (var id in elites) w.Beaten.Add(id);
                w.Step = 72;
                w.Spun = spun;
                var r = w.Roll();
                Assert.AreEqual(73, r.Step);
                if (r.Pattern != ForestPattern.Triple || r.Event != ForestEvent.Monster) continue;
                triples++;
                if (r.Tier == ForestTier.Normal) Assert.IsTrue(r.WinBonus && w.Pending.Value.WinBonus, $"spun {spun}: triple normal must pay x1.5");
            }
            Assert.Greater(triples, 0);
        }

        // ------------------------------------------------------------ materials: drops

        [Test]
        public void Wallet_HasStoneAndRecipe()
        {
            var wl = new MetaWallet();
            wl.Add(Currency.Stone, 7); wl.Add(Currency.Recipe, 2);
            Assert.AreEqual(7, wl.Stone); Assert.AreEqual(2, wl.Recipe);
            Assert.AreEqual(0, wl.Gold); Assert.AreEqual(0, wl.Diamond);
        }

        [Test]
        public void WonFights_GiveStones_1_3_8_20_AndRecipes()
        {
            int[] stones = { 1, 3, 8, 20 };
            for (int t = 0; t < 4; t++)
            {
                var w = new ForestWalk(seed: 5) { BaseSeed = 5 };
                w.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = (ForestTier)t, Level = 5 };
                w.FightEnded(true);
                Assert.AreEqual(stones[t], w.Bag.Stones, ((ForestTier)t).ToString());
                if (t == (int)ForestTier.Chief) Assert.AreEqual(1, w.Bag.Recipes);
                if (t == (int)ForestTier.King) Assert.AreEqual(3, w.Bag.Recipes);
                if (t == (int)ForestTier.Normal) Assert.AreEqual(0, w.Bag.Recipes);
            }
            var bonus = new ForestWalk();
            bonus.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = ForestTier.Normal, WinBonus = true };
            bonus.FightEnded(true);
            Assert.AreEqual(2, bonus.Bag.Stones, "triple normal: +1 stone");
            int got = 0, n = 4000;
            for (int s = 0; s < n; s++)
            {
                var w = new ForestWalk(seed: s) { BaseSeed = s, Spun = s % 50 };
                w.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = ForestTier.Elite, Level = 9 };
                w.FightEnded(true);
                got += w.Bag.Recipes;
            }
            Assert.AreEqual(0.10, got / (double)n, 0.02, "elite: 10 % recipe");
        }

        [Test]
        public void Calm_GivesOneOrTwoStones_TripleChest_GivesARecipe()
        {
            var w = Walk(8, 808);
            bool calm = false, chest = false;
            for (int i = 0; i < 3000; i++)
            {
                if (w.Pending != null) w.FightEnded(true);
                int st = w.Bag.Stones, rc = w.Bag.Recipes;
                var r = w.Roll();
                if (r.Calm) { calm = true; Assert.That(r.Stones, Is.InRange(1, 2)); Assert.AreEqual(r.Stones, w.Bag.Stones - st); }
                if (r.Pattern == ForestPattern.Triple && r.Event == ForestEvent.Chest) { chest = true; Assert.AreEqual(1, w.Bag.Recipes - rc); }
            }
            Assert.IsTrue(calm && chest);
        }

        [Test]
        public void Chests_GiveStones_2_5_10_AndRecipeOdds()
        {
            var s = new MetaState(new MetaRules(), new ForestHero(), 3);
            int[] want = { 2, 5, 10 };
            for (int t = 0; t < 3; t++)
            {
                int before = s.Stone;
                var res = s.OpenChest(new ChestEntry((ForestChest)t, 1));
                Assert.AreEqual(want[t], res.Stones);
                Assert.AreEqual(want[t] + res.AutoSoldStones, s.Stone - before);
            }
            float[] odds = { 0f, 0.15f, 0.5f };
            for (int t = 0; t < 3; t++)
            {
                var m = new MetaState(new MetaRules { InventoryCap = 5000 }, new ForestHero(), 10 + t);
                int n = 3000, rec = 0;
                for (int i = 0; i < n; i++) rec += m.OpenChest(new ChestEntry((ForestChest)t, 1)).Recipes;
                Assert.AreEqual(odds[t], rec / (double)n, 0.03, ((ForestChest)t).ToString());
                Assert.AreEqual(rec, m.Recipe);
            }
        }

        [Test]
        public void Salvage_GivesStones_1_2_4_8_16()
        {
            var s = new MetaState(new MetaRules(), new ForestHero(), 1);
            int[] want = { 1, 2, 4, 8, 16 };
            for (int r = 0; r < 5; r++)
            {
                s.Inventory.Add(Item(100 + r, (GearRarity)r));
                int before = s.Stone;
                Assert.AreEqual(GearOp.Ok, s.Salvage(100 + r));
                Assert.AreEqual(want[r], s.Stone - before);
            }
            s.Inventory.Add(Item(200, GearRarity.White)); s.Inventory.Add(Item(201, GearRarity.White));
            int b = s.Stone;
            s.SalvageRarity(GearRarity.White);
            Assert.AreEqual(2, s.Stone - b);
            Assert.AreEqual(2, s.LastSalvageStones);
        }

        // ------------------------------------------------------------ bag: claim / loss

        [Test]
        public void ClaimBag_MovesStonesAndRecipesToTheWallet()
        {
            var s = new MetaState(new MetaRules(), new ForestHero(), 1);
            var bag = new ForestBag { Stones = 6, Recipes = 2 };
            Assert.IsFalse(bag.Empty, "a bag with only materials is not empty");
            bag.ChestList.Add(new ChestEntry(ForestChest.Silver, 3));
            var res = s.ClaimBag(bag);
            Assert.AreEqual(6, res.Stones); Assert.AreEqual(2, res.Recipes);
            Assert.AreEqual(6 + 5 + res.Chests.Sum(c => c.AutoSoldStones), res.TotalStones);
            Assert.AreEqual(res.TotalStones, s.Stone);
            Assert.AreEqual(res.TotalRecipes, s.Recipe);
            Assert.IsTrue(bag.Empty);
        }

        [Test]
        public void Defeat_LosesStonesAndRecipes_LikeBagGold()
        {
            var w = new ForestWalk();
            w.Bag.Stones = 10; w.Bag.Recipes = 3; w.Bag.Gold = 100;
            w.Pending = new ForestRoll { Event = ForestEvent.Monster, Tier = ForestTier.Normal, Level = 3 };
            w.FightEnded(false);
            Assert.AreEqual(70, w.Bag.Gold);
            Assert.AreEqual(7, w.Bag.Stones, "ceil(30 %) of 10");
            Assert.AreEqual(2, w.Bag.Recipes, "ceil(30 %) of 3");
        }

        // ------------------------------------------------------------ save

        [Test]
        public void MetaSave_V2_KeepsStonesAndRecipes()
        {
            var s = new MetaState(new MetaRules(), new ForestHero(), 1);
            s.Add(Currency.Stone, 42, CurrencySource.Dev); s.Add(Currency.Recipe, 4, CurrencySource.Dev); s.Add(Currency.Gold, 9, CurrencySource.Dev);
            var json = MetaSave.ToJson(s);
            StringAssert.Contains("\"version\":3", json);   // v3 since plan item 5 + 6 (2026-12-05)
            var t = new MetaState(new MetaRules(), new ForestHero(), 1);
            Assert.AreEqual(MetaLoad.Loaded, MetaSave.FromJson(t, json));
            Assert.AreEqual(42, t.Stone); Assert.AreEqual(4, t.Recipe); Assert.AreEqual(9, t.Gold);
        }

        [Test]
        public void MetaSave_V1_LoadsWithZeroMaterials()
        {
            var t = new MetaState(new MetaRules(), new ForestHero(), 1);
            Assert.AreEqual(MetaLoad.Loaded, MetaSave.FromJson(t, "{\"version\":1,\"gold\":120,\"diamond\":7,\"nextId\":3}"));
            Assert.AreEqual(120, t.Gold); Assert.AreEqual(7, t.Diamond);
            Assert.AreEqual(0, t.Stone); Assert.AreEqual(0, t.Recipe);
            Assert.IsFalse(t.SaveBlocked);
        }
    }
}
