using System;

namespace SlotFive
{
    public enum TrainResult { Ok, NotEnoughGold, Max }

    /// <summary>Free point allocation and gold training of the 3 base stats (ux-spec 11.4). The counts live in
    /// ForestHero.Allocated / Trained; this class only applies the rules and the prices.</summary>
    public sealed class StatTraining
    {
        public readonly MetaRules Rules;
        private readonly ForestHero _hero;
        private readonly MetaWallet _wallet;

        public StatTraining(MetaRules rules, ForestHero hero, MetaWallet wallet)
        {
            Rules = rules ?? new MetaRules(); _hero = hero; _wallet = wallet;
        }

        public int FreePoints => _hero.FreePoints;

        /// <summary>Spends one free point on a stat (no refund). False when there is none.</summary>
        public bool Allocate(ForestStat s) => _hero.Allocate(s);

        /// <summary>Training level of a stat (0 .. TrainCap).</summary>
        public int Level(ForestStat s) => _hero.Trained[(int)s] / Math.Max(1, Rules.PointsPerTrain);
        public bool IsMax(ForestStat s) => Level(s) >= Rules.TrainCap;

        /// <summary>Gold for level n -> n+1: TrainBase x TrainGrowth^n rounded to TrainRound (n0 = 50, n5 = 115, n19 = 1160).</summary>
        public int Cost(int n)
        {
            double v = Rules.TrainBase * Math.Pow(Rules.TrainGrowth, Math.Max(0, n));
            int step = Math.Max(1, Rules.TrainRound);
            return (int)(Math.Round(v / step, MidpointRounding.AwayFromZero) * step);
        }

        /// <summary>Price of the next level (Amount -1 when maxed).</summary>
        public MetaPrice NextPrice(ForestStat s) => new MetaPrice(Rules.TrainCurrency, IsMax(s) ? -1 : Cost(Level(s)));

        public bool CanBuy(ForestStat s) => !IsMax(s) && _wallet.CanPay(NextPrice(s));

        /// <summary>Buys one level: pays, +PointsPerTrain to the stat. Nothing changes on NotEnoughGold / Max.</summary>
        public TrainResult Buy(ForestStat s)
        {
            if (IsMax(s)) return TrainResult.Max;
            if (!_wallet.TrySpend(NextPrice(s), CurrencySource.Training)) return TrainResult.NotEnoughGold;
            _hero.Trained[(int)s] += Math.Max(1, Rules.PointsPerTrain);
            return TrainResult.Ok;
        }
    }
}
