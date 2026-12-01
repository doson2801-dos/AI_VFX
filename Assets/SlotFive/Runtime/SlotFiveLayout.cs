using UnityEngine;

namespace SlotFive
{
    /// <summary>
    /// Portrait layout of brief 4.9 (v4.1), in game pixels with the origin at the top left of a 540x960 stage.
    /// Rect.x/y is the top-left corner, y grows downwards.
    /// </summary>
    public static class SlotFiveLayout
    {
        public const float Width = 540;
        public const float Height = 960;

        // Layout v6 (2026-11-27, UI sheet + demo mock-up): castle background over the whole stage, reel panel
        // T_SF_ReelPanel (569 x 664, gold border + 16 empty slots) at ReelArtScale, heroes under it with VS between,
        // HP pills, bottom panel with the turn banner and the button row.
        // v6.2 (2026-11-27): the reel panel is T_SF_ReelGridSq (564 x 564, dark violet, 16 square slots drawn in)
        // with the square icons T_SF_IconSq_* (128 x 128); sample: Docs/SlotFive/art_ref/reel_grid_sq_sample.png.
        // Layout 2 (2026-11-29, approved demo Docs/UI/slotfive-bg/generated/final_layout2_a.png): smaller reel panel at
        // the top, arena background, fighters standing on the arena floor, stone bottom panel (button set A).
        /// <summary>Reel panel art (T_SF_ReelGridSq, 564 x 564).</summary>
        public static readonly Rect ReelFrame = new Rect(100, 18, 340, 340);
        /// <summary>Game px per art px of the reel panel (340 / 564).</summary>
        public const float ReelArtScale = 340f / 564f;
        // Match-3: the board reaches y 508, so the floats rise over the fighters' heads instead of above them.
        // 2026-12-01: bottom panel removed, the fighters / HUD / tags / floats / VS moved 150 px down to fill it.
        // 2026-12-01: fighters scaled x0.85 and raised 30 px (PlayerFighter / FoeFighter / floats / VS y -30); HP bars and tags unchanged.
        public static readonly Rect PlayerFloat = new Rect(28, 632, 160, 70);
        public static readonly Rect FoeFloat = new Rect(352, 632, 160, 70);
        public static readonly Rect PlayerFighter = new Rect(10, 636, 196, 180);
        public static readonly Rect FoeFighter = new Rect(334, 636, 196, 180);
        public static readonly Rect Vs = new Rect(235, 720, 70, 79);
        /// <summary>HP track (the tag pill overlaps its outer end).</summary>
        public static readonly Rect PlayerHud = new Rect(60, 868, 178, 30);
        public static readonly Rect FoeHud = new Rect(290, 868, 178, 30);
        public static readonly Rect PlayerTag = new Rect(14, 864, 64, 38);
        public static readonly Rect FoeTag = new Rect(462, 864, 64, 38);
        public static readonly Rect Panel = new Rect(0, 778, 540, 180);
        public static readonly Rect TurnBanner = new Rect(110, 802, 320, 40);
        public static readonly Rect HelpBtn = new Rect(20, 858, 72, 72);
        public static readonly Rect FastBtn = new Rect(95, 856, 76, 76);
        public static readonly Rect SpinBtn = new Rect(175, 838, 190, 104);
        public static readonly Rect NewBtn = new Rect(374, 858, 146, 72);
        public static readonly Rect Legend = new Rect(60, 64, 420, 420);   // rows are laid out for 420 px

        // Measured on T_SF_ReelGridSq (art px): square slots 132 x 132 (outline to outline), first at (12, 12), step 136.
        public const float CellWidth = 132f * ReelArtScale;     // 79.6
        public const float CellHeight = 132f * ReelArtScale;    // 79.6
        public const float PitchX = 136f * ReelArtScale;        // 82.0
        public const float PitchY = 136f * ReelArtScale;        // 82.0
        /// <summary>Top-left of cell (0, 0) relative to ReelFrame.</summary>
        public static Vector2 CellOrigin => new Vector2(12f, 12f) * ReelArtScale;
        /// <summary>Gap between the slot outline and the icon: the sample draws the 128 px icon in the 132 px slot.</summary>
        public const float IconInset = 2f * ReelArtScale;

        // Match-3 board (brief_match3, 2026-11-30): 7 x 7 over the old reel area, ending above the fighters (y 516).
        // The 4 x 4 reel panel art no longer fits; the board is drawn with plain slots until 7 x 7 art exists.
        public static readonly Rect Board = new Rect(20, 8, 500, 500);
        public const float BoardPad = 8f;
        /// <summary>Distance between two cell centres (about 69.1 px).</summary>
        public static float BoardPitch => (Board.width - 2f * BoardPad) / Match3Const.Size;
        /// <summary>
        /// Gem art size inside a cell (about 62 px). 2026-12-01: the board art (tools/slotfive_ui/make_board7.py --gem 62) draws
        /// each slot as this size + 1 px, so the icon covers its slot (thin edge only) and the gold frame stays outside.
        /// </summary>
        public static float GemSize => BoardPitch - 7f;

        /// <summary>Board cell (x, y) center: about (62.6 + 69.1x, 50.6 + 69.1y).</summary>
        public static Vector2 CellCenter(int x, int y) =>
            new Vector2(Board.x + BoardPad + BoardPitch * (x + 0.5f), Board.y + BoardPad + BoardPitch * (y + 0.5f));

        public static Rect Fighter(Side side) => side == Side.Player ? PlayerFighter : FoeFighter;
        public static Rect Float(Side side) => side == Side.Player ? PlayerFloat : FoeFloat;
        public static Rect Hud(Side side) => side == Side.Player ? PlayerHud : FoeHud;
        public static Rect Tag(Side side) => side == Side.Player ? PlayerTag : FoeTag;

        /// <summary>Cast gap from the bottom of the reel panel to the top of the fighters.</summary>
        public static float CastGapTop => ReelFrame.yMax;
        public static float CastGapBottom => PlayerFighter.y;
    }
}
