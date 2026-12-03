using System;
using System.Collections.Generic;

namespace SlotFive
{
    /// <summary>One monster met in the forest: which monster (roster id) and at which level (Docs/Design/slotfive-monster-levels.md 5.6).</summary>
    public struct ForestSpawn
    {
        public string Id;
        public int Level;
        public ForestSpawn(string id, int level) { Id = id; Level = level; }
        public override string ToString() => $"{Id} Lv{Level}";
    }

    /// <summary>
    /// Where ForestWalk takes its monsters from when a level table is set (ForestLevelTable). Pure: no Unity calls, the
    /// walk's own seeded Random is passed in so a walk replays the same from the same seed.
    /// </summary>
    public interface IForestSpawnSource
    {
        /// <summary>Elite / chief share of the monster events at a step (before the chief pity rule). False: use ForestRules.</summary>
        bool TierOdds(int step, out float elite, out float chief);

        /// <summary>Monster + level for (step, tier) drawn by weight with rng. Elites / chiefs in `beaten` are left out (art lead
        /// 2026-12-03: each is met once per walk; beaten = met). Null when nothing is left for that step and tier (the walk then
        /// drops to the tier below, see ForestWalk.Roll).</summary>
        ForestSpawn? Pick(int step, ForestTier tier, Random rng, ICollection<string> beaten);
    }

    /// <summary>One row of the spawn pool at a step: monster id, tier, level and weight.</summary>
    [Serializable]
    public sealed class ForestSpawnEntry
    {
        public string id = "";
        public ForestTier tier;
        public int level = 1;
        public float weight = 1f;
        /// <summary>Predicted win % of the reference hero (smoothed measure or formula).</summary>
        public float predicted = -1f;
        /// <summary>Measured win % at this level (bot), -1 = not measured.</summary>
        public float measured = -1f;
        /// <summary>predicted - target (points %).</summary>
        public float error;
        public bool outOfTolerance;
        /// <summary>Kept as is by "Tạo lại" (hand edit).</summary>
        public bool locked;

        public ForestSpawnEntry Clone() => (ForestSpawnEntry)MemberwiseClone();
    }

    /// <summary>One step (= one "lv" of the forest): tier odds, targets and its spawn pool.</summary>
    [Serializable]
    public sealed class ForestLevelRow
    {
        public int step;
        public float depth;
        public int heroLevel;
        public float targetNormal, targetElite, targetChief, targetKing;
        /// <summary>Elite / chief share of monster events at this step (new), and what ForestRules gave before (report).</summary>
        public float eliteOdds, chiefOdds, oldEliteOdds, oldChiefOdds;
        /// <summary>Whole step kept by "Tạo lại".</summary>
        public bool locked;
        public List<ForestSpawnEntry> spawns = new List<ForestSpawnEntry>();

        public float TargetOf(ForestTier t) =>
            t == ForestTier.King ? targetKing : t == ForestTier.Chief ? targetChief : t == ForestTier.Elite ? targetElite : targetNormal;

        public ForestLevelRow Clone()
        {
            var r = (ForestLevelRow)MemberwiseClone();
            r.spawns = new List<ForestSpawnEntry>();
            foreach (var s in spawns) r.spawns.Add(s.Clone());
            return r;
        }
    }

    /// <summary>Plain lookup over generated rows (what ForestLevelTable hands to the walk).</summary>
    public sealed class ForestSpawnTable : IForestSpawnSource
    {
        private readonly IList<ForestLevelRow> _rows;

        public ForestSpawnTable(IList<ForestLevelRow> rows) { _rows = rows ?? new List<ForestLevelRow>(); }

        public ForestLevelRow Row(int step)
        {
            foreach (var r in _rows) if (r.step == step) return r;
            return null;
        }

        public bool TierOdds(int step, out float elite, out float chief)
        {
            var r = Row(step);
            elite = r != null ? r.eliteOdds : 0f;
            chief = r != null ? r.chiefOdds : 0f;
            return r != null;
        }

        public ForestSpawn? Pick(int step, ForestTier tier, Random rng, ICollection<string> beaten)
        {
            var r = Row(step);
            if (r == null) return null;
            double total = 0;
            foreach (var s in r.spawns) if (s.tier == tier) total += WeightOf(s, beaten);
            if (total <= 0) return null;
            double u = (rng ?? new Random(step)).NextDouble() * total;
            ForestSpawnEntry last = null;
            foreach (var s in r.spawns)
            {
                if (s.tier != tier) continue;
                double w = WeightOf(s, beaten);
                if (w <= 0) continue;
                last = s;
                if (u < w) return new ForestSpawn(s.id, s.level);
                u -= w;
            }
            return last != null ? new ForestSpawn(last.id, last.level) : (ForestSpawn?)null;
        }

        /// <summary>Elite / chief: met once per walk (the king is never left out, it ends the map).</summary>
        public static bool OncePerWalk(ForestTier t) => t == ForestTier.Elite || t == ForestTier.Chief;

        private static double WeightOf(ForestSpawnEntry s, ICollection<string> beaten)
        {
            if (OncePerWalk(s.tier) && beaten != null && beaten.Contains(s.id)) return 0;
            return Math.Max(0f, s.weight);
        }
    }
}
