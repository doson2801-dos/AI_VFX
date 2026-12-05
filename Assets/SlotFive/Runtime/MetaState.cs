using System;
using System.Collections.Generic;

namespace SlotFive
{
    /// <summary>What NHẬN TÚI gave (for the MetaReward popup).</summary>
    public sealed class ClaimResult
    {
        public int Exp, Gold, LevelsGained;
        /// <summary>Bag upgrade stones / recipes (chest ones are on each ChestResult).</summary>
        public int Stones, Recipes;
        public int TotalStones { get { int n = Stones; foreach (var c in Chests) n += c.Stones + c.AutoSoldStones; return n; } }
        public int TotalRecipes { get { int n = Recipes; foreach (var c in Chests) n += c.Recipes; return n; } }
        public readonly int[] Stats = new int[3];
        public readonly List<ChestResult> Chests = new List<ChestResult>();
        /// <summary>Bag gold + chest gold + auto-sold gold.</summary>
        public int TotalGold { get { int g = Gold; foreach (var c in Chests) g += c.TotalGold; return g; } }
    }

    /// <summary>
    /// The meta loop in one place (ux-spec 12): wallet (Gold / Diamond), inventory, worn gear, stat training, shop, chest
    /// opening, combat bonus. Holds items only, never an unopened chest (chests live in ForestBag.ChestList until NHẬN
    /// TÚI, or are opened at once in the shop). The UI reads and calls only this. Hero level / found stats stay on
    /// ForestHero (shared with the forest save), allocated / trained points are on ForestHero too.
    /// </summary>
    public sealed class MetaState
    {
        public readonly MetaRules Rules;
        public readonly ForestHero Hero;
        public readonly MetaWallet Wallet = new MetaWallet();
        public readonly GearInventory Inventory;
        public readonly HeroLoadout Loadout;
        public readonly GearFactory Factory;
        public readonly ChestOpener Opener;
        public readonly StatTraining Training;
        public readonly MetaShop Shop;
        public readonly HeroStatCalc Calc;
        /// <summary>Next item id (never reused, saved).</summary>
        public int NextId = 1;
        /// <summary>Set by MetaSave when the save came from a newer version: the state is default and must not be written.</summary>
        public bool SaveBlocked;

        /// <param name="addSpins">Shop spin purchase target (ForestWalk.SpinsLeft += n); null = no spins added.</param>
        /// <summary>Upgrade stone / recipe numbers of chests and salvage (plan item 4).</summary>
        public readonly MetaMaterialRules Materials;
        /// <summary>Gear level cap and level-up price (plan item 5).</summary>
        public readonly GearUpgradeRules Upgrade;

        public MetaState(MetaRules rules, ForestHero hero, int seed = 1, Action<int> addSpins = null, MetaMaterialRules materials = null,
            GearUpgradeRules upgrade = null)
        {
            Rules = rules ?? new MetaRules();
            Materials = materials ?? new MetaMaterialRules();
            Upgrade = upgrade ?? new GearUpgradeRules();
            Hero = hero ?? new ForestHero();
            Inventory = new GearInventory(Rules.InventoryCap);
            Loadout = new HeroLoadout(Inventory);
            Factory = new GearFactory(Rules, seed, Upgrade);
            Opener = new ChestOpener(Rules, Factory, Inventory, Wallet, () => NextId++, seed, Materials);
            Training = new StatTraining(Rules, Hero, Wallet);
            Shop = new MetaShop(Rules, Wallet, Opener, () => Hero.Level, addSpins);
            Calc = new HeroStatCalc(Rules);
        }

        public int Gold => Wallet.Gold;
        public int Diamond => Wallet.Diamond;
        public int Stone => Wallet.Stone;
        public int Recipe => Wallet.Recipe;

        /// <summary>Currency from a source outside the forest (quests, top-up later; dev key).</summary>
        public void Add(Currency c, int n, CurrencySource source) => Wallet.Add(c, n, source);

        // ------------------------------------------------------------ chests / bag

        public ChestResult OpenChest(ChestEntry entry) => Opener.Open(entry);

        /// <summary>Opens every chest of the bag in order and removes them from the bag.</summary>
        public List<ChestResult> OpenChestsFromBag(ForestBag bag)
        {
            var list = new List<ChestResult>();
            if (bag == null) return list;
            foreach (var c in bag.ChestList) list.Add(Opener.Open(c));
            bag.ChestList.Clear();
            return list;
        }

        /// <summary>NHẬN TÚI: bag gold into the wallet, EXP / stat points into the hero, every chest opened; bag cleared.</summary>
        public ClaimResult ClaimBag(ForestBag bag)
        {
            var r = new ClaimResult { Exp = bag.Exp, Gold = bag.Gold, Stones = bag.Stones, Recipes = bag.Recipes };
            for (int i = 0; i < 3; i++) r.Stats[i] = bag.Stats[i];
            r.Chests.AddRange(OpenChestsFromBag(bag));
            r.LevelsGained = Hero.TakeHome(bag, Wallet);
            bag.Clear();
            return r;
        }

        // ------------------------------------------------------------ gear

        public GearItem FindItem(int id)
        {
            var it = Inventory.Find(id);
            if (it != null) return it;
            foreach (var w in Loadout.Worn) if (w != null && w.Id == id) return w;
            return null;
        }

        public GearOp Equip(int id) => Loadout.Equip(id);
        public GearOp Unequip(GearSlot slot) => Loadout.Unequip(slot);

        public int SalvageValue(GearItem item) => GearFactory.SalvageValue(Rules, item);
        /// <summary>Upgrade stones for salvaging (plan item 4: 1 / 2 / 4 / 8 / 16 by rarity).</summary>
        public int SalvageStones(GearItem item) => ChestOpener.SalvageStones(Materials, item);

        /// <summary>Sells an inventory item (worn: refused, IsWorn). Gold goes to the wallet.</summary>
        public GearOp Salvage(int id)
        {
            var it = Inventory.Find(id);
            if (it == null) return Loadout.IsWorn(id) ? GearOp.IsWorn : GearOp.NotFound;
            Inventory.Remove(id);
            Wallet.Add(Currency.Gold, SalvageValue(it), CurrencySource.Salvage);
            Wallet.Add(Currency.Stone, SalvageStones(it), CurrencySource.Salvage);
            return GearOp.Ok;
        }

        /// <summary>Sells every inventory item of a rarity (worn items untouched). Returns the gold got.</summary>
        public int SalvageRarity(GearRarity r)
        {
            int gold = 0, stones = 0;
            foreach (var it in Inventory.Items.FindAll(i => i.Rarity == r)) { gold += SalvageValue(it); stones += SalvageStones(it); Inventory.Remove(it.Id); }
            Wallet.Add(Currency.Gold, gold, CurrencySource.Salvage);
            Wallet.Add(Currency.Stone, stones, CurrencySource.Salvage);
            LastSalvageStones = stones;
            return gold;
        }

        /// <summary>Stones got by the last SalvageRarity (for the toast).</summary>
        public int LastSalvageStones { get; private set; }

        public bool HasNewItems => Inventory.Items.Exists(i => i.IsNew);
        public void MarkSeen(int id) { var it = FindItem(id); if (it != null) it.IsNew = false; }

        // ------------------------------------------------------------ gear level-up (plan item 5)

        public int LevelCap(GearItem item) => item != null ? Upgrade.Cap(item.Rarity) : 1;
        public bool IsMaxLevel(GearItem item) => item != null && item.Level >= LevelCap(item);
        /// <summary>Price of the item's next level (Lv n -> n+1).</summary>
        public GearUpgradeCost UpgradeCost(GearItem item) => Upgrade.Cost(item != null ? item.Level : 1);

        /// <summary>A copy of the item at another level (clamped to its cap), for the Lv -> Lv+1 preview. The item is not changed.</summary>
        public GearItem PreviewLevel(GearItem item, int level)
        {
            if (item == null) return null;
            var c = item.Clone();
            Factory.ApplyLevel(c, Math.Max(1, Math.Min(level, LevelCap(item))));
            return c;
        }

        /// <summary>Why the next level-up of an item can or cannot be done now (Ok = can). Order: cap, stones, recipes, gold.</summary>
        public GearOp CanUpgradeItem(GearItem item)
        {
            if (item == null) return GearOp.NotFound;
            if (IsMaxLevel(item)) return GearOp.MaxLevel;
            var c = UpgradeCost(item);
            if (Wallet.Stone < c.Stone) return GearOp.NoStone;
            if (Wallet.Recipe < c.Recipe) return GearOp.NoRecipe;
            if (Wallet.Gold < c.Gold) return GearOp.NoGold;
            return GearOp.Ok;
        }

        /// <summary>One level-up of an item (bag or worn): pays stones / recipes / gold, recomputes its lines. Nothing changes
        /// unless Ok. A worn item's new lines count in the next Bonus() / Profile() (fights read them from Loadout.Worn).</summary>
        public GearOp UpgradeItem(int id)
        {
            var item = FindItem(id);
            var op = CanUpgradeItem(item);
            if (op != GearOp.Ok) return op;
            var c = UpgradeCost(item);
            Wallet.TrySpend(new MetaPrice(Currency.Stone, c.Stone), CurrencySource.Upgrade);
            Wallet.TrySpend(new MetaPrice(Currency.Recipe, c.Recipe), CurrencySource.Upgrade);
            Wallet.TrySpend(new MetaPrice(Currency.Gold, c.Gold), CurrencySource.Upgrade);
            Factory.ApplyLevel(item, item.Level + 1);
            return GearOp.Ok;
        }

        /// <summary>How many level-ups in a row the wallet pays for now (up to the cap, at most `max`), and their total price.</summary>
        public int UpgradeRun(GearItem item, out GearUpgradeCost total, int max = int.MaxValue)
        {
            total = default;
            if (item == null) return 0;
            int cap = LevelCap(item), n = 0;
            for (int lv = item.Level; lv < cap && n < max; lv++)
            {
                var next = total + Upgrade.Cost(lv);
                if (next.Stone > Wallet.Stone || next.Recipe > Wallet.Recipe || next.Gold > Wallet.Gold) break;
                total = next;
                n++;
            }
            return n;
        }

        /// <summary>NÂNG ×n: level-ups in a row while the wallet pays (at most `max`). Returns how many were done.</summary>
        public int UpgradeItemMany(int id, int max = int.MaxValue)
        {
            int n = 0;
            while (n < max && UpgradeItem(id) == GearOp.Ok) n++;
            return n;
        }

        // ------------------------------------------------------------ combat

        /// <summary>The bonus for HeroProfile.Equipment (base points + worn gear).</summary>
        public StatBonus Bonus() => Calc.Bonus(Hero, Loadout.Worn);
        public int StatTotal(ForestStat s) => HeroStatCalc.StatTotal(Hero, Loadout.Worn, s);
        public FighterStats Preview(ProgressionRules prog, SlotFiveTuning t) => Calc.Preview(prog, t, Hero, Loadout.Worn);
        public StatDelta Delta(ProgressionRules prog, SlotFiveTuning t, GearItem item) => Calc.Delta(prog, t, Hero, Loadout, item);
        /// <summary>Compare for THÁO: stats without the item worn in `slot` minus the current stats.</summary>
        public StatDelta DeltaUnequip(ProgressionRules prog, SlotFiveTuning t, GearSlot slot)
        {
            var w = (GearItem[])Loadout.Worn.Clone();
            w[(int)slot] = null;
            return StatDelta.Of(Preview(prog, t), Calc.Preview(prog, t, Hero, w));
        }
        public HeroProfile Profile() => new HeroProfile(Hero.Level, Bonus());
        /// <summary>Upgrade badge: free points left, or gold for at least one training level.</summary>
        public bool CanUpgrade => Training.FreePoints > 0 || Training.CanBuy(ForestStat.Strength) || Training.CanBuy(ForestStat.Agility) || Training.CanBuy(ForestStat.Vitality);

        // ------------------------------------------------------------ day

        /// <summary>Shop counters reset when the date changes (time seam: pass the date string).</summary>
        public bool CheckDay(string today) => Shop.CheckDay(today);
    }
}
