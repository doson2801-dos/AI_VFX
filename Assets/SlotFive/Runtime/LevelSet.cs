using UnityEngine;

namespace SlotFive
{
    /// <summary>A whole campaign: the levels in play order (easy to hard).</summary>
    [CreateAssetMenu(fileName = "LevelSet", menuName = "Slot Five/Level Set")]
    public sealed class LevelSet : ScriptableObject
    {
        public LevelDef[] levels = new LevelDef[0];
    }
}
