using UnityEngine;

namespace SlotFive
{
    /// <summary>
    /// The progression rules of the game (Docs/SlotFive/brief_match3.md 13): stat growth per level for hero and monsters
    /// and the difficulty bands by level gap. One asset for the whole game.
    /// </summary>
    [CreateAssetMenu(fileName = "Progression", menuName = "Slot Five/Progression")]
    public sealed class ProgressionDef : ScriptableObject
    {
        public ProgressionRules rules = new ProgressionRules();
    }
}
