using System;
using System.Collections.Generic;

namespace SlotFive
{
    /// <summary>What NHẬN TÚI gave (for the MetaReward popup).</summary>
    public sealed class ClaimResult
    {
        public int Exp, Gold, LevelsGained;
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
        public MetaState(MetaRules rules, ForestHero hero, int seed = 1, Action<int> addSpins = null)
        {
            Rules = rules ?? new MetaRules();
            Hero = hero ?? new ForestHero();
            Inventory = new GearInventory(Rules.InventoryCap);
            Loadout = new HeroLoadout(Inventory);
            Factory = new GearFactory(Rules, seed);
            Opener = new ChestOpener(Rules, Factory, Inventory, Wallet, () => NextId++);
            Training = new StatTraining(Rules, Hero, Wallet);
            Shop = new MetaShop(Rules, Wallet, Opener, () => Hero.Level, addSpins);
            Calc = new HeroStatCalc(Rules);
        }

        public int Gold => Wallet.Gold;
        public int Diamond => Wallet.Diamond;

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
            var r = new ClaimResult { Exp = bag.Exp, Gold = bag.Gold };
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

        /// <summary>Sells an inventory item (worn: refused, IsWorn). Gold goes to the wallet.</summary>
        public GearOp Salvage(int id)
        {
            var it = Inventory.Find(id);
            if (it == null) return Loadout.IsWorn(id) ? GearOp.IsWorn : GearOp.NotFound;
            Inventory.Remove(id);
            Wallet.Add(Currency.Gold, SalvageValue(it), CurrencySource.Salvage);
            return GearOp.Ok;
        }

        /// <summary>Sells every inventory item of a rarity (worn items untouched). Returns the gold got.</summary>
        public int SalvageRarity(GearRarity r)
        {
            int gold = 0;
            foreach (var it in Inventory.Items.FindAll(i => i.Rarity == r)) { gold += SalvageValue(it); Inventory.Remove(it.Id); }
            Wallet.Add(Currency.Gold, gold, CurrencySource.Salvage);
            return gold;
        }

        public bool HasNewItems => Inventory.Items.Exists(i => i.IsNew);
        public void MarkSeen(int id) { var it = FindItem(id); if (it != null) it.IsNew = false; }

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
