using System;
using System.Collections.Generic;

namespace SlotFive
{
    public enum ShopItem { Spins, ChestWood, ChestSilver, ChestGold }
    public enum ShopStatus { Ok, NotEnoughMoney, SoldOut, AlreadyClaimed, NotSold }

    /// <summary>Result of a purchase / the daily gift: the price paid and the chests opened at once (empty for spins).</summary>
    public sealed class ShopPurchase
    {
        public ShopStatus Status;
        public ShopItem Item;
        public MetaPrice Paid;
        public int SpinsAdded;
        public readonly List<ChestResult> Chests = new List<ChestResult>();
        public bool Ok => Status == ShopStatus.Ok;
    }

    /// <summary>
    /// Fixed shop with daily limits (ux-spec 11.5 + decisions 2026-12-03): daily free wood chest; +5 spins for Gold
    /// (100 / 200 / 300, 3 a day); Wood / Silver / Gold chests for Diamond (20 / 60 / 150, 5 / 2 / 1 a day). Chests open
    /// at once at the hero's level. Counters reset on NewDay / a new CheckDay date (time seam: the caller passes the date).
    /// </summary>
    public sealed class MetaShop
    {
        public readonly MetaRules Rules;
        public string Day = "";
        public readonly int[] Bought = new int[4];
        public bool DailyClaimed;

        private readonly MetaWallet _wallet;
        private readonly ChestOpener _opener;
        private readonly Func<int> _heroLevel;
        private readonly Action<int> _addSpins;

        public MetaShop(MetaRules rules, MetaWallet wallet, ChestOpener opener, Func<int> heroLevel, Action<int> addSpins)
        {
            Rules = rules ?? new MetaRules(); _wallet = wallet; _opener = opener; _heroLevel = heroLevel; _addSpins = addSpins;
        }

        public void NewDay() { Array.Clear(Bought, 0, Bought.Length); DailyClaimed = false; }

        /// <summary>Resets the counters when `today` differs from the stored day. True when it reset.</summary>
        public bool CheckDay(string today)
        {
            if (today == Day) return false;
            Day = today;
            NewDay();
            return true;
        }

        public static ForestChest ChestOf(ShopItem i) => (ForestChest)((int)i - 1);

        public int Limit(ShopItem i)
        {
            if (i == ShopItem.Spins) return Rules.ShopSpinPrices?.Length ?? 0;
            int t = (int)ChestOf(i);
            return Rules.ShopChestPerDay != null && t < Rules.ShopChestPerDay.Length ? Math.Max(0, Rules.ShopChestPerDay[t]) : 0;
        }

        public int Count(ShopItem i) => Bought[(int)i];
        public bool SoldOut(ShopItem i) => Count(i) >= Limit(i);
        public bool HasDailyGift => Rules.ShopDailyGift && !DailyClaimed;

        /// <summary>Price of the next one (Amount -1 when sold out / not sold).</summary>
        public MetaPrice Price(ShopItem i)
        {
            if (SoldOut(i)) return new MetaPrice(i == ShopItem.Spins ? Rules.ShopSpinCurrency : Rules.ShopChestCurrency, -1);
            if (i == ShopItem.Spins) return new MetaPrice(Rules.ShopSpinCurrency, Rules.ShopSpinPrices[Count(i)]);
            return new MetaPrice(Rules.ShopChestCurrency, Rules.ShopChestPrice[(int)ChestOf(i)]);
        }

        public bool CanBuy(ShopItem i) => !SoldOut(i) && _wallet.CanPay(Price(i));

        public ShopPurchase Buy(ShopItem i)
        {
            var r = new ShopPurchase { Item = i };
            if (Limit(i) <= 0) { r.Status = ShopStatus.NotSold; return r; }
            if (SoldOut(i)) { r.Status = ShopStatus.SoldOut; return r; }
            var price = Price(i);
            if (!_wallet.TrySpend(price, CurrencySource.Shop)) { r.Status = ShopStatus.NotEnoughMoney; return r; }
            r.Paid = price;
            Bought[(int)i]++;
            if (i == ShopItem.Spins)
            {
                r.SpinsAdded = Rules.ShopSpins;
                _addSpins?.Invoke(Rules.ShopSpins);
            }
            else r.Chests.Add(_opener.Open(new ChestEntry(ChestOf(i), HeroLevel)));
            return r;
        }

        /// <summary>The free daily wood chest, opened at once.</summary>
        public ShopPurchase ClaimDaily()
        {
            var r = new ShopPurchase { Item = ShopItem.ChestWood };
            if (!Rules.ShopDailyGift) { r.Status = ShopStatus.NotSold; return r; }
            if (DailyClaimed) { r.Status = ShopStatus.AlreadyClaimed; return r; }
            DailyClaimed = true;
            r.Chests.Add(_opener.Open(new ChestEntry(ForestChest.Wood, HeroLevel)));
            return r;
        }

        private int HeroLevel => Math.Max(1, _heroLevel?.Invoke() ?? 1);
    }
}
