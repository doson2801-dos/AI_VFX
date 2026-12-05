using System;
using System.Collections.Generic;

namespace SlotFive
{
    // Wallet, gear inventory, worn gear, chest opening (ux-spec 11.1 - 11.2 + decision 2026-12-03 "2 loại tiền"). Pure logic.

    /// <summary>Wallet balances. Stone / Recipe: upgrade materials (plan_2026-12-05_todo.md 4), spent by gear level-up (MetaState.UpgradeItem).
    /// Append only: the int values are used by saves and prices.</summary>
    public enum Currency { Gold, Diamond, Stone, Recipe }

    /// <summary>Where currency came from / went (logs, later quests and purchases).</summary>
    public enum CurrencySource { Other, Bag, Chest, Salvage, AutoSell, Quest, Purchase, Shop, Training, Dev, Upgrade }

    /// <summary>A price with its currency.</summary>
    [Serializable]
    public struct MetaPrice
    {
        public Currency Currency;
        public int Amount;
        public MetaPrice(Currency currency, int amount) { Currency = currency; Amount = amount; }
        public static MetaPrice Gold(int amount) => new MetaPrice(Currency.Gold, amount);
        public override string ToString() => $"{Amount} {Currency}";
    }

    /// <summary>Gold and Diamond. Gold: fights (via the bag), chests, salvage, quests (later). Diamond: quests / top-up (later,
    /// only the Add API exists). Neither can go below 0.</summary>
    public sealed class MetaWallet
    {
        private readonly int[] _amounts = new int[Enum.GetValues(typeof(Currency)).Length];

        public int Gold => _amounts[(int)Currency.Gold];
        public int Diamond => _amounts[(int)Currency.Diamond];
        public int Stone => _amounts[(int)Currency.Stone];
        public int Recipe => _amounts[(int)Currency.Recipe];
        public int Get(Currency c) => _amounts[(int)c];
        /// <summary>Raised after every change: currency, delta (+ / -), source.</summary>
        public event Action<Currency, int, CurrencySource> Changed;

        /// <summary>Adds n (n &lt;= 0 does nothing).</summary>
        public void Add(Currency c, int n, CurrencySource source = CurrencySource.Other)
        {
            if (n <= 0) return;
            _amounts[(int)c] = checked(_amounts[(int)c] + n);
            Changed?.Invoke(c, n, source);
        }

        public bool CanPay(MetaPrice p) => p.Amount <= 0 || Get(p.Currency) >= p.Amount;
        /// <summary>Gold / Diamond still missing to pay (0 when it can pay).</summary>
        public int Missing(MetaPrice p) => Math.Max(0, p.Amount - Get(p.Currency));

        /// <summary>Pays when there is enough; returns false and changes nothing otherwise.</summary>
        public bool TrySpend(MetaPrice p, CurrencySource source = CurrencySource.Other)
        {
            if (!CanPay(p)) return false;
            if (p.Amount <= 0) return true;
            _amounts[(int)p.Currency] -= p.Amount;
            Changed?.Invoke(p.Currency, -p.Amount, source);
            return true;
        }

        /// <summary>Sets a balance directly (save load, tests).</summary>
        public void Set(Currency c, int n) => _amounts[(int)c] = Math.Max(0, n);
    }

    /// <summary>Items not worn, up to Cap.</summary>
    public sealed class GearInventory
    {
        public readonly List<GearItem> Items = new List<GearItem>();
        public int Cap;
        public GearInventory(int cap) { Cap = Math.Max(1, cap); }
        public int Count => Items.Count;
        public bool Full => Items.Count >= Cap;
        public GearItem Find(int id) => Items.Find(i => i.Id == id);
        public bool Contains(int id) => Find(id) != null;
        /// <summary>Adds when there is room.</summary>
        public bool Add(GearItem item)
        {
            if (item == null || Full || Contains(item.Id)) return false;
            Items.Add(item);
            return true;
        }
        public bool Remove(int id) => Items.RemoveAll(i => i.Id == id) > 0;
    }

    /// <summary>Result of a gear action. MaxLevel / NoStone / NoRecipe / NoGold: gear level-up (MetaState.UpgradeItem).</summary>
    public enum GearOp { Ok, NotFound, InventoryFull, IsWorn, EmptySlot, MaxLevel, NoStone, NoRecipe, NoGold }

    /// <summary>Worn gear, one item per slot (an item can only go to its own slot).</summary>
    public sealed class HeroLoadout
    {
        public readonly GearItem[] Worn = new GearItem[6];
        public readonly GearInventory Inventory;
        public HeroLoadout(GearInventory inventory) { Inventory = inventory; }

        public GearItem Get(GearSlot s) => Worn[(int)s];
        public bool IsWorn(int id) => Array.Exists(Worn, w => w != null && w.Id == id);
        public IEnumerable<GearItem> All() { foreach (var w in Worn) if (w != null) yield return w; }

        /// <summary>Wears an item from the inventory in its slot; the item there goes back to the inventory.</summary>
        public GearOp Equip(int id)
        {
            var item = Inventory.Find(id);
            if (item == null) return IsWorn(id) ? GearOp.IsWorn : GearOp.NotFound;
            Inventory.Remove(id);
            var old = Worn[(int)item.Slot];
            Worn[(int)item.Slot] = item;
            item.IsNew = false;
            if (old != null) Inventory.Items.Add(old);   // one place was just freed, so it always fits
            return GearOp.Ok;
        }

        /// <summary>Takes the item off to the inventory; refused when the inventory is full.</summary>
        public GearOp Unequip(GearSlot slot)
        {
            var item = Worn[(int)slot];
            if (item == null) return GearOp.EmptySlot;
            if (Inventory.Full) return GearOp.InventoryFull;
            Worn[(int)slot] = null;
            Inventory.Items.Add(item);
            return GearOp.Ok;
        }

        /// <summary>The worn set if this item replaced the one in its slot (for compare).</summary>
        public GearItem[] WornWith(GearItem item)
        {
            var w = (GearItem[])Worn.Clone();
            if (item != null) w[(int)item.Slot] = item;
            return w;
        }
    }

    /// <summary>What one opened chest gave: its item (in the inventory, or sold at once when it was full) and its gold.</summary>
    public sealed class ChestResult
    {
        public ChestEntry Chest;
        public GearItem Item;
        /// <summary>&gt; 0: the inventory was full, the item was sold for this gold (already in the wallet).</summary>
        public int AutoSoldGold;
        /// <summary>Gold the chest itself gave (MetaRules.ChestGold, already in the wallet).</summary>
        public int Gold;
        /// <summary>Upgrade stones / recipes the chest gave (MetaMaterialRules.ChestStones / ChestRecipeChance) and the stones of
        /// the auto-sold item (MetaMaterialRules.SalvageStones); already in the wallet.</summary>
        public int Stones, Recipes, AutoSoldStones;
        public bool AutoSold => AutoSoldGold > 0;
        public int TotalGold => Gold + AutoSoldGold;
    }

    /// <summary>Opens chests at once (no unopened chest is kept): one item each (new id, IsNew), plus the chest's gold.</summary>
    public sealed class ChestOpener
    {
        private readonly MetaRules _rules;
        private readonly GearFactory _factory;
        private readonly GearInventory _inventory;
        private readonly MetaWallet _wallet;
        private readonly Func<int> _nextId;
        /// <summary>Own stream for the recipe chance, so the item rolls (factory) keep their old sequence.</summary>
        private readonly Random _matRng;
        private readonly MetaMaterialRules _mats;

        public ChestOpener(MetaRules rules, GearFactory factory, GearInventory inventory, MetaWallet wallet, Func<int> nextId, int seed = 1,
            MetaMaterialRules mats = null)
        {
            _rules = rules; _factory = factory; _inventory = inventory; _wallet = wallet; _nextId = nextId;
            _matRng = new Random(seed ^ 0x2E37A1);
            _mats = mats ?? new MetaMaterialRules();
        }

        /// <summary>Upgrade stones for salvaging an item of a rarity (MetaMaterialRules.SalvageStones).</summary>
        public static int SalvageStones(MetaMaterialRules mats, GearItem item)
        {
            int r = item != null ? (int)item.Rarity : -1;
            return mats?.SalvageStones != null && r >= 0 && r < mats.SalvageStones.Length ? Math.Max(0, mats.SalvageStones[r]) : 0;
        }

        public ChestResult Open(ChestEntry entry)
        {
            var item = _factory.Roll(entry.Tier, entry.Level, entry.MinRarity);
            item.Id = _nextId();
            item.IsNew = true;
            var res = new ChestResult { Chest = entry, Item = item };
            int t = (int)entry.Tier;
            res.Gold = _rules.ChestGold != null && t < _rules.ChestGold.Length ? Math.Max(0, _rules.ChestGold[t]) : 0;
            _wallet.Add(Currency.Gold, res.Gold, CurrencySource.Chest);
            res.Stones = _mats.ChestStones != null && t < _mats.ChestStones.Length ? Math.Max(0, _mats.ChestStones[t]) : 0;
            float chance = _mats.ChestRecipeChance != null && t < _mats.ChestRecipeChance.Length ? _mats.ChestRecipeChance[t] : 0f;
            res.Recipes = chance > 0f && _matRng.NextDouble() < chance ? 1 : 0;
            _wallet.Add(Currency.Stone, res.Stones, CurrencySource.Chest);
            _wallet.Add(Currency.Recipe, res.Recipes, CurrencySource.Chest);
            if (!_inventory.Add(item))
            {
                res.AutoSoldGold = GearFactory.SalvageValue(_rules, item);
                _wallet.Add(Currency.Gold, res.AutoSoldGold, CurrencySource.AutoSell);
                res.AutoSoldStones = SalvageStones(_mats, item);
                _wallet.Add(Currency.Stone, res.AutoSoldStones, CurrencySource.AutoSell);
            }
            return res;
        }
    }
}
