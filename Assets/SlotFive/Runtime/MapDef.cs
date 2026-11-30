using System;
using UnityEngine;

namespace SlotFive
{
    /// <summary>One fight placed on a map: a monster type at a level.</summary>
    [Serializable]
    public struct MapStage
    {
        public string title;
        public MonsterDef monster;
        [Min(1)] public int level;
    }

    /// <summary>
    /// A map (Docs/SlotFive/brief_match3.md 13): normal stages to farm equipment, and a final boss. The map is passed only
    /// by beating the boss. mapLevel = the hero level the map is made for (reports and validation use it).
    /// </summary>
    [CreateAssetMenu(fileName = "Map_01", menuName = "Slot Five/Map")]
    public sealed class MapDef : ScriptableObject
    {
        public string title = "";
        [Tooltip("Hero level this map is made for. Normal stages should sit within ±5 of it, the boss +11..+20 (Hard).")]
        [Min(1)] public int mapLevel = 1;
        public MapStage[] stages = new MapStage[0];
        public MapStage boss;
        [Tooltip("On: the boss opens only after every stage was won once.")]
        public bool bossNeedsAllStages = true;

        /// <summary>Placement problems against the rules (empty = fine): stages outside Normal, boss outside Hard.</summary>
        public System.Collections.Generic.List<string> Validate(ProgressionRules rules)
        {
            var errors = new System.Collections.Generic.List<string>();
            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i].monster == null) errors.Add($"stage {i + 1} has no monster");
                var band = rules.BandOf(stages[i].level - mapLevel);
                if (band.difficulty != Difficulty.Normal) errors.Add($"stage {i + 1} (lv {stages[i].level}) is {band.title}, not Thường, for a lv {mapLevel} hero");
            }
            if (boss.monster == null) errors.Add("no boss");
            else if (rules.BandOf(boss.level - mapLevel).difficulty != Difficulty.Hard)
                errors.Add($"boss (lv {boss.level}) is {rules.BandOf(boss.level - mapLevel).title}, not Khó (+11..+20), for a lv {mapLevel} hero");
            return errors;
        }
    }
}
