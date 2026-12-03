using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotFive
{
    /// <summary>
    /// Forest level table of one map (Docs/Design/slotfive-monster-levels.md 5.4): generator settings, the monster roster and
    /// one row per step (tier odds + spawn pool with monster levels). Made by Slot Five → Forest Level Generator; read at
    /// play time by ForestWalk (IForestSpawnSource) through SlotFiveGame.forestTable. Hand edits: tick "locked" on a row
    /// or a spawn and "Tạo lại" keeps it.
    /// </summary>
    [CreateAssetMenu(fileName = "LT_Map", menuName = "Slot Five/Forest Level Table")]
    public sealed class ForestLevelTable : ScriptableObject, IForestSpawnSource
    {
        public string title = "";
        [Tooltip("Folders scanned for MonsterDef assets by the generator (new monsters join the roster as Normal / Chief by isBoss).")]
        public string[] monsterFolders = { "Assets/SlotFive/Progression/Monsters/Map01" };
        public ForestGenSettings settings = new ForestGenSettings();
        public List<ForestRosterEntry> roster = new List<ForestRosterEntry>();
        public List<ForestLevelRow> rows = new List<ForestLevelRow>();
        [Header("Written by the generator")]
        [Tooltip("Hash of settings + roster + rules / tuning when the rows were made; differs = measure / generate again.")]
        public string inputHash = "";
        public string generatedAt = "";
        [Tooltip("Bot speed measured on the last run, ms per match.")]
        public float msPerMatch;
        public List<string> warnings = new List<string>();

        [NonSerialized] private ForestSpawnTable _lookup;
        [NonSerialized] private Dictionary<string, MonsterDef> _defs;

        private void OnValidate() { _lookup = null; _defs = null; }
        /// <summary>Drops the cached lookups (call after rows / roster change in code).</summary>
        public void Changed() { _lookup = null; _defs = null; }

        private ForestSpawnTable Lookup => _lookup ?? (_lookup = new ForestSpawnTable(rows));

        public bool TierOdds(int step, out float elite, out float chief) => Lookup.TierOdds(step, out elite, out chief);
        public ForestSpawn? Pick(int step, ForestTier tier, System.Random rng, ICollection<string> beaten) => Lookup.Pick(step, tier, rng, beaten);
        public ForestLevelRow Row(int step) => Lookup.Row(step);

        /// <summary>MonsterDef of a roster id (null when unknown).</summary>
        public MonsterDef DefOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_defs == null)
            {
                _defs = new Dictionary<string, MonsterDef>();
                foreach (var r in roster) if (r != null && !string.IsNullOrEmpty(r.id) && r.def != null) _defs[r.id] = r.def;
            }
            return _defs.TryGetValue(id, out var d) ? d : null;
        }

        public float HpScaleOf(ForestTier t) => settings != null ? settings.HpScaleOf(t) : 1f;
        public float AttackScaleOf(ForestTier t) => settings != null ? settings.AttackScaleOf(t) : 1f;
    }
}
