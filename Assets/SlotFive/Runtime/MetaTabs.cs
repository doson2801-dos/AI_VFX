namespace SlotFive
{
    public enum MetaTab { Equip, Home, Upgrade, Shop }

    /// <summary>
    /// Bottom tab bar state (ux-spec 4, C1): selected tab, visible (hidden in a fight), locked (reels spinning / a popup
    /// open), one badge per tab. Pure logic; the view sets Visible / Locked from the game context and draws from this.
    /// </summary>
    public sealed class TabBarModel
    {
        public const int Count = 4;
        public MetaTab Selected { get; private set; } = MetaTab.Home;
        public bool Visible = true;
        public bool Locked;
        public readonly bool[] Badges = new bool[Count];

        public bool CanSelect => Visible && !Locked;

        /// <summary>Selects a tab; false (nothing changes) when hidden or locked.</summary>
        public bool TrySelect(MetaTab tab)
        {
            if (!CanSelect) return false;
            Selected = tab;
            return true;
        }

        /// <summary>Next / previous tab, clamped at the ends (no wrap).</summary>
        public MetaTab Next => Selected == MetaTab.Shop ? MetaTab.Shop : Selected + 1;
        public MetaTab Prev => Selected == MetaTab.Equip ? MetaTab.Equip : Selected - 1;

        /// <summary>Back to Home and unlocked (fight ended, start). Visibility is left as is.</summary>
        public void ForceHome()
        {
            Locked = false;
            Selected = MetaTab.Home;
        }

        public void SetBadge(MetaTab tab, bool on) => Badges[(int)tab] = on;
        public bool Badge(MetaTab tab) => Badges[(int)tab];
    }
}
