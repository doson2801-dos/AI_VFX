using UnityEngine;

namespace SlotFive
{
    /// <summary>
    /// A monster type (Docs/SlotFive/brief_match3.md 13). Its level is set where it is placed (map stage / boss); these
    /// multipliers and additions shape it against the level curve: hp / attack x1 and 0 added = a plain monster of that level.
    /// </summary>
    [CreateAssetMenu(fileName = "M_Monster", menuName = "Slot Five/Monster")]
    public sealed class MonsterDef : ScriptableObject
    {
        public string title = "";
        [TextArea(2, 4)] public string notes = "";
        [Tooltip("x max hp of the level curve (tanky > 1, fragile < 1).")]
        [Range(0.25f, 4f)] public float hpMult = 1;
        [Tooltip("x attack of the level curve.")]
        [Range(0.25f, 4f)] public float attackMult = 1;
        [Tooltip("Added to the base crit rate, %.")]
        [Range(-100, 100)] public float critPct;
        [Tooltip("Added to the base accuracy, %.")]
        [Range(-100, 100)] public float accuracyPct;
        [Tooltip("Added to the base dodge rate, %.")]
        [Range(-100, 100)] public float dodgePct;
        [Tooltip("Added to the base armor (armor 100 = takes half damage).")]
        [Min(0)] public int armor;
        [Tooltip("Boss: shown as a boss; a map is passed by beating its boss.")]
        public bool isBoss;
        [Tooltip("Portrait on the Home screen (2026-12-03, concept art of Docs/UI/monsters-map01); empty = name only.")]
        public Sprite portrait;
    }
}
