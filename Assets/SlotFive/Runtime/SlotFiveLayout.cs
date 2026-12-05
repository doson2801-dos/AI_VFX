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
        // 2026-12-03 (art lead "đổi bảng chơi xuống dưới, sân đấu lên trên"): arena on top (fighters / HUD / tags / floats / VS
        // up), board 500 x 500 at the bottom (y 395..895, art lead: not too low), legend over the board. Fighters stand on the floor of
        // T_SF_StageBg_Swap (y 160..337 with stageBgOffset y 40) below its scenery, which stays fully visible (art lead: "hậu cảnh vẫn cần hiển thị đầy đủ"). Mockup: Docs/UI/match3-settings/mockup/layout_swap.png.
        public static readonly Rect PlayerFloat = new Rect(28, 126, 160, 70);
        public static readonly Rect FoeFloat = new Rect(352, 126, 160, 70);
        public static readonly Rect PlayerFighter = new Rect(10, 130, 196, 180);
        public static readonly Rect FoeFighter = new Rect(334, 130, 196, 180);
        public static readonly Rect Vs = new Rect(235, 214, 70, 79);
        /// <summary>HP track (the tag pill overlaps its outer end).</summary>
        public static readonly Rect PlayerHud = new Rect(60, 336, 178, 30);
        public static readonly Rect FoeHud = new Rect(290, 336, 178, 30);
        public static readonly Rect PlayerTag = new Rect(14, 332, 64, 38);
        public static readonly Rect FoeTag = new Rect(462, 332, 64, 38);
        public static readonly Rect Panel = new Rect(0, 778, 540, 180);
        public static readonly Rect TurnBanner = new Rect(110, 802, 320, 40);
        public static readonly Rect HelpBtn = new Rect(20, 858, 72, 72);
        public static readonly Rect FastBtn = new Rect(95, 856, 76, 76);
        public static readonly Rect SpinBtn = new Rect(175, 838, 190, 104);
        public static readonly Rect NewBtn = new Rect(374, 858, 146, 72);
        public static readonly Rect Legend = new Rect(60, 435, 420, 420);   // rows are laid out for 420 px

        // Settings popup + Home (2026-12-03, Docs/UI/match3-settings/ux-spec.md). The gear sits in the free strip above
        // the board (board starts at y 70). Window children are relative to the window's top-left.
        public static readonly Rect SettingsBtn = new Rect(482, 10, 50, 50);
        public static readonly Rect SettingsWindow = new Rect(80, 270, 380, 400);
        public static readonly Rect SettingsTitle = new Rect(60, -22, 260, 44);
        public static readonly Rect ReplayBtn = new Rect(55, 54, 270, 90);
        public static readonly Rect HomeBtn = new Rect(55, 154, 270, 90);
        public static readonly Rect SettingsCloseBtn = new Rect(112, 256, 156, 86);
        public static readonly Rect SettingsInfo = new Rect(20, 348, 340, 34);
        public static readonly Rect ForestSettingsBtn = new Rect(298, 16, 44, 44);
        public static readonly Rect SettingsLanguage = new Rect(45, 96, 290, 118);
        public static readonly Rect SettingsLanguageTitle = new Rect(0, 0, 290, 38);
        public static readonly Rect SettingsLanguageVi = new Rect(0, 47, 138, 50);
        public static readonly Rect SettingsLanguageEn = new Rect(152, 47, 138, 50);
        public static readonly Rect HomeCard = new Rect(80, 34, 380, 140);
        public static readonly Rect HomeMapTag = new Rect(60, -22, 260, 44);
        public static readonly Rect HomeStageText = new Rect(20, 30, 340, 50);
        public static readonly Rect HomeHeroText = new Rect(20, 84, 340, 34);
        /// <summary>Diamond stud on the window edges (kit_B), centred on the left / right / bottom edge.</summary>
        public static readonly Vector2 PopupStud = new Vector2(11, 20);
        /// <summary>Gold ornament on the top / bottom centre of the v3 frame (T_SF_Set_StudTop / Bottom: 87 x 45 art px at 200 px per unit).</summary>
        public static readonly Vector2 PopupEdgeStud = new Vector2(43.5f, 22.5f);
        // Home v2 (2026-12-03, art lead: forest path, stage card moved up, monster in the middle box).
        // No frame (art lead: the monster stands on the path): portrait bottom-aligned on a ground shadow, name / info under it.
        public static readonly Rect HomeMonster = new Rect(120, 360, 300, 330);
        public static readonly Rect HomeMonsterArt = new Rect(35, 25, 230, 215);       // feet at y 240 of the box (stage y 600)
        public static readonly Rect HomeMonsterShadow = new Rect(40, 218, 220, 44);
        public static readonly Rect HomeMonsterMist = new Rect(-10, 210, 320, 48);
        public static readonly Rect HomeMonsterName = new Rect(0, 268, 300, 34);
        public static readonly Rect HomeMonsterInfo = new Rect(0, 298, 300, 26);
        /// <summary>Where the forest path vanishes on the Home background (0..1 of the stage, from the top-left).</summary>
        public static readonly Vector2 HomePathVanish = new Vector2(0.5f, 0.35f);
        public static readonly Rect PlayBtn = new Rect(110, 708, 320, 105);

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
        public static readonly Rect Board = new Rect(20, 395, 500, 500);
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

        // Forest walk (2026-12-03, approved demo Docs/UI/forest-slot/mockup/layout_v2.png, halved from 1080 x 1920).
        /// <summary>Hero HUD block (bounds of Home HUD v2: plate + Lv badge; old chip was 12,12,215,48).</summary>
        public static readonly Rect ForestHeroChip = new Rect(2, 6, 264, 74);
        public static readonly Rect ForestCard = new Rect(38, 85, 464, 115);
        public static readonly Rect ForestCardTag = new Rect(127, -20, 210, 40);
        public static readonly Rect ForestDepthText = new Rect(10, 26, 444, 34);
        public static readonly Rect ForestBar = new Rect(40, 70, 384, 16);      // inside the card
        // depth bar v2 (2026-12-04): title on top, pill bar under it (inside the card)
        public static readonly Rect ForestDepthTitle = new Rect(10, 22, 444, 28);
        public static readonly Rect ForestProgBar = new Rect(36, 58, 392, 26);
        // compact card (art lead 2026-12-04): no "ĐỘ SÂU" title, only the map tag + the pill bar. Height 80 keeps the
        // 9-slice frame corners (border 77 sheet px at 200 ppu = 38.5 px each side) and the bottom stud clear of the bar;
        // y centres the card between the hero chip (bottom 60) and the forest band (top 205).
        public static readonly Rect ForestCardCompact = new Rect(38, 102, 464, 80);
        public static readonly Rect ForestProgBarCompact = new Rect(36, 28, 392, 26);
        public static readonly Rect ForestBand = new Rect(0, 205, 540, 300);    // scrolling forest
        public const float ForestBandUvTop = 0.9f;                              // texture v shown at the band top (1 = top)
        public const float ForestPathY = 230;                                   // feet line inside the band
        public const float ForestHeroHeight = 118;                              // standing height of the hero in the band
        public static readonly Rect ForestMonster = new Rect(330, 75, 170, 165); // in the band, feet on the path
        public static readonly Rect ForestSlot = new Rect(30, 522, 480, 225);
        public static readonly Rect ForestSlotTag = new Rect(150, -18, 180, 38);
        public const float ForestReelX = 38, ForestReelPitch = 142, ForestReelY = 30, ForestReelW = 120, ForestReelH = 180;
        public const float ForestSymbol = 92, ForestSymbolPitch = 104;   // 2026-12-04: fits the frame v2 windows (112 x 140)
        // Slot frame v2 (2026-12-04, Resources/SlotFive/Forest/T_SF_SlotFrame.png, 960 x 458): windows and title plate
        // measured on that art, at half size (480 x 229).
        public static readonly Rect ForestSlotV3 = new Rect(30, 520, 480, 229);
        public static readonly Rect ForestSlotPlate = new Rect(152, 16, 173, 31);
        public static Rect ForestWindow(int i) => new Rect(new[] { 115f, 240f, 364f }[i] - 57f, 56f, 114f, 138f);
        // Bottom moved up for the meta tab bar (Docs/UI/slotfive-meta-tabs/ux-spec.md 3.2); NHÂN VẬT button removed.
        public static readonly Rect ForestSpinsText = new Rect(0, 748, 540, 26);
        // 2026-12-04 (art lead: "nút quay căn giữa, nút nhận túi nhỏ lại để cạnh nút quay"): QUAY centred, NHẬN TÚI smaller on its right.
        public static readonly Rect ForestSpinBtn = new Rect(170, 774, 200, 70);
        public static readonly Rect ForestSpinBtnV2 = new Rect(110, 774, 200, 70);
        public static readonly Rect ForestBag = new Rect(45, 846, 450, 30);
        public static readonly Rect ForestHomeBtn = new Rect(384, 786, 116, 46);    // "NHẬN TÚI"
        public static readonly Rect ForestHomeBtnV2 = new Rect(320, 778, 150, 62);
        /// <summary>Wallet block (bounds of Home HUD v2: two chips + icons at the right edge; old chip was 235,12,170,48).</summary>
        public static readonly Rect ForestWallet = new Rect(374, 4, 160, 75);
        // Home HUD v2 (2026-12-04, art lead approved Docs/UI/home-hud-art/mockup/B_hud_bg_mist.png; notes.md there).
        // Draw order: Portrait, Plate, ExpTrack, ExpFill, Name / Exp text, Badge + Lv; then chip, number, icon per currency.
        public static readonly Rect HomeHudPortrait = new Rect(12, 16, 50, 50);       // under the plate (avatar hole)
        public static readonly Rect HomeHudPlate = new Rect(4, 6, 262, 72);           // T_SF_PlateProfile, sliced
        public static readonly Rect HomeHudBadge = new Rect(2, 50, 30, 30);           // over the plate
        public static readonly Rect HomeHudExpTrack = new Rect(78, 47, 160, 13);
        public static readonly Rect HomeHudExpFill = new Rect(81, 50, 154, 7);        // width = 154 x EXP ratio
        public const float HomeHudExpFillMin = 10f;                                    // 9-slice ends (2 x 10 px / 2)
        public static readonly Rect HomeHudName = new Rect(82, 26, 130, 20);          // left at 82, centre y 36
        public static readonly Rect HomeHudExpText = new Rect(156, 27, 80, 20);       // right at 236, centre y 37
        public static readonly Rect HomeWalletGold = new Rect(388, 7, 146, 32), HomeWalletDiamond = new Rect(388, 44, 146, 32);
        public static readonly Rect HomeIconGold = new Rect(374, 4, 38, 38), HomeIconDiamond = new Rect(374, 41, 38, 38);
        public static readonly Rect HomeWalletText = new Rect(30, 0, 98, 32);         // inside a chip: right at 516 on screen
        public const float HomeHudPlatePpu = 2f, HomeHudBarPpu = 2f, HomeWalletPpu = 2.25f;  // Image.pixelsPerUnitMultiplier
        public static readonly Rect HomeBg = new Rect(0, 0, 540, 960);                // T_SF_BgHome_Mist, bottom of Forest
        /// <summary>Old bottom rects, moved to the new ones by EnsureMetaUi only when still there (hand edits kept).</summary>
        public static readonly Rect ForestSpinsTextOld = new Rect(0, 750, 540, 28), ForestSpinBtnOld = new Rect(155, 772, 230, 76),
            ForestBagOld = new Rect(45, 852, 450, 30), ForestHomeBtnOld = new Rect(45, 886, 215, 66);
        public static readonly Rect ForestPopup = new Rect(80, 250, 380, 400);
        public static readonly Rect ForestPopupTag = new Rect(70, -22, 240, 44);
        public static readonly Rect ForestPopupIcon = new Rect(115, 40, 150, 150);
        public static readonly Rect ForestPopupLine1 = new Rect(10, 200, 360, 36);
        public static readonly Rect ForestPopupLine2 = new Rect(10, 238, 360, 70);
        public static readonly Rect ForestPopupBtn = new Rect(95, 312, 190, 72);
        // Story box (plan_2026-12-05_todo.md 1, art lead Q1 default): under the slot frame, over QUAY / NHẬN TÚI / bag line
        // (locked while the story is up), clear of the forest band, the reels and the tab bar (y 880). Was 41,437 (Old).
        // 2026-12-05 item 3: 16 px taller (y 758, still under the slot frame at 749) for the combo line at the bottom.
        public static readonly Rect ForestStory = new Rect(41, 758, 458, 117);
        public static readonly Rect ForestStoryOld = new Rect(41, 437, 458, 101), ForestStoryV1 = new Rect(41, 774, 458, 101);
        public static readonly Rect ForestStoryCombo = new Rect(73, 95, 372, 17);   // combo line (3 giống / cặp / yên tĩnh)
        public static readonly Rect ForestStoryRuleV1 = new Rect(61, 13, 1, 75), ForestStoryRuleV2 = new Rect(61, 13, 1, 91);
        /// <summary>Floating event icon (EXP / stat / chest) inside the forest band, over the motes (x 405, feet line 230);
        /// held until the story button is pressed (plan_2026-12-05_todo.md 2).</summary>
        public static readonly Rect ForestEventArt = new Rect(369, 118, 72, 72);
        public static readonly Rect ForestStoryIcon = new Rect(11, 22, 42, 50);
        public static Rect ForestStoryRule => ForestStoryRuleV2;
        public static readonly Rect ForestStoryText = new Rect(73, 9, 372, 43);
        public static readonly Rect ForestStoryDetail = new Rect(73, 52, 162, 22);
        public static readonly Rect ForestStoryPrimary = new Rect(330, 51, 112, 44);
        public static readonly Rect ForestStoryLater = new Rect(237, 51, 87, 44);

        // Meta tabs + 3 screens (2026-12-03, Docs/UI/slotfive-meta-tabs/ux-spec.md 3, demo/wireframe.html).
        public const float MetaTabHeight = 80, MetaTabPad = 16;                 // bottom 16 px of the bar is padding
        public static readonly Rect MetaTabBar = new Rect(0, 880, 540, 80);
        // Equip, Home, Upgrade, Shop; inside the bar. Art lead 2026-12-04 (meta-tabs-art): split evenly, 540 / 4 = 135
        // (was 112 / 204 / 112 / 112 with a wider Home tab).
        public static readonly Rect[] MetaTab =
        {
            new Rect(0, 0, 135, 80), new Rect(135, 0, 135, 80), new Rect(270, 0, 135, 80), new Rect(405, 0, 135, 80),
        };
        public static readonly Rect[] MetaTabOld =
        {
            new Rect(0, 0, 112, 80), new Rect(112, 0, 204, 80), new Rect(316, 0, 112, 80), new Rect(428, 0, 112, 80),
        };
        public static readonly Rect MetaScreen = new Rect(0, 0, 540, 880);
        public static readonly Rect MetaWallet = new Rect(376, 8, 152, 52);     // two lines: gold, diamond
        public static readonly Rect MetaToast = new Rect(70, -60, 400, 44);    // inside the tab bar, above it
        // Equip
        public static readonly Rect MetaEquipTitle = new Rect(170, 14, 200, 40);
        public static readonly Rect MetaHeroArt = new Rect(130, 66, 280, 290);
        public static readonly Rect[] MetaGearSlot =                            // Weapon, Hat, Armor, Boots, Ring, Jade
        {
            new Rect(24, 80, 72, 72), new Rect(24, 170, 72, 72), new Rect(24, 260, 72, 72),
            new Rect(444, 80, 72, 72), new Rect(444, 170, 72, 72), new Rect(444, 260, 72, 72),
        };
        public static readonly Rect MetaStatCard = new Rect(24, 366, 492, 128);
        // BÁN TRẮNG raised to 44 px (QA 2026-12-03): header 500..544, grid 548..876.
        public static readonly Rect MetaBagHeader = new Rect(24, 500, 492, 44);
        public static readonly Rect MetaSellWhite = new Rect(328, 0, 164, 44);   // inside BagHeader (352, 500 on screen)
        public static readonly Rect MetaGrid = new Rect(24, 548, 492, 328);
        /// <summary>Upgrade stone / recipe balance chip, inside BagHeader between its text and the sell button (plan item 4).</summary>
        public static readonly Rect MetaMaterials = new Rect(140, 7, 182, 30);
        public static readonly Rect MetaBagHeaderOld = new Rect(24, 504, 492, 28), MetaSellWhiteOld = new Rect(328, -2, 164, 36),
            MetaGridOld = new Rect(24, 536, 492, 340);
        public const float MetaCell = 88, MetaCellPitch = 98, MetaCellPad = 6;
        public const int MetaGridCols = 5;
        // Detail sheet v2 with the NÂNG CẤP panel (Docs/UI/gear-tier-art/mockup/equip_detail_upgrade.png, notes.md "Panel nâng cấp"):
        // sheet 64..864, columns 200 high, delta row 84, upgrade panel, button row at 716. *Old = the first sheet (moved when still there).
        public static readonly Rect MetaDetail = new Rect(20, 64, 500, 800);
        public static readonly Rect MetaDetailTitle = new Rect(20, 12, 460, 40), MetaColCurrent = new Rect(20, 60, 220, 200),
            MetaColNew = new Rect(260, 60, 220, 200), MetaDeltaRow = new Rect(20, 270, 460, 84), MetaGearEquip = new Rect(20, 716, 180, 64),
            MetaGearSell = new Rect(210, 716, 140, 64), MetaGearClose = new Rect(360, 716, 120, 64);
        public static readonly Rect MetaDetailOld = new Rect(20, 150, 500, 640);
        public static readonly Rect MetaDetailTitleOld = new Rect(20, 16, 460, 40), MetaColCurrentOld = new Rect(20, 70, 220, 300),
            MetaColNewOld = new Rect(260, 70, 220, 300), MetaDeltaRowOld = new Rect(20, 380, 460, 150), MetaGearEquipOld = new Rect(20, 548, 180, 64),
            MetaGearSellOld = new Rect(210, 548, 140, 64), MetaGearCloseOld = new Rect(360, 548, 120, 64);
        /// <summary>DetailSheet/Upgrade panel and its parts (panel space).</summary>
        public static readonly Rect MetaUpPanel = new Rect(20, 364, 460, 316);
        public static readonly Rect MetaUpTitle = new Rect(20, 8, 220, 32), MetaUpLevel = new Rect(220, 8, 220, 32), MetaUpBar = new Rect(20, 46, 420, 14),
            MetaUpPreview = new Rect(20, 66, 420, 72), MetaUpCostHead = new Rect(20, 138, 420, 24),
            MetaUpCardStone = new Rect(20, 165, 204, 56), MetaUpCardRecipe = new Rect(236, 165, 204, 56),
            MetaUpBtn = new Rect(20, 238, 208, 62), MetaUpMany = new Rect(240, 238, 200, 62), MetaUpMaxBtn = new Rect(20, 238, 420, 62),
            MetaUpMaxMsg = new Rect(20, 72, 420, 40), MetaUpMaxLine = new Rect(20, 114, 420, 34), MetaUpMaxHint = new Rect(20, 160, 420, 40);
        /// <summary>Stone / recipe chips with icons in BagHeader (Docs/UI/gear-tier-art/mockup/equip.png), BagHeader space.</summary>
        /// QA đợt D: "Inventory 19 / 30" ran under the stone chip; the header text gets 0..146 (best fit), chips move right.
        public static readonly Rect MetaChipStone = new Rect(150, 8, 80, 28), MetaChipRecipe = new Rect(236, 8, 80, 28);
        public static readonly Rect MetaChipStoneOld = new Rect(138, 8, 86, 28), MetaChipRecipeOld = new Rect(232, 8, 86, 28);
        public static readonly Rect MetaBagText = new Rect(0, 0, 146, 44), MetaBagTextOld = new Rect(0, 0, 300, 44);
        // Upgrade
        public static readonly Rect MetaUpgradeTitle = new Rect(150, 14, 220, 40);
        public static readonly Rect MetaFreeCard = new Rect(24, 64, 492, 56);
        public static Rect MetaStatRow(int i) => new Rect(24, 134 + i * 150, 492, 140);
        public static readonly Rect MetaRowIcon = new Rect(12, 12, 64, 64), MetaRowName = new Rect(88, 10, 236, 28),
            MetaRowDetail = new Rect(88, 40, 236, 60), MetaRowEffect = new Rect(88, 96, 238, 40),   // spec 88,102,396,28 ran under the buttons
            MetaRowAdd = new Rect(332, 12, 148, 56), MetaRowTrain = new Rect(332, 74, 148, 56);
        public static readonly Rect MetaPreview = new Rect(24, 590, 492, 128);
        public static readonly Rect MetaHint = new Rect(24, 730, 492, 60);
        // Shop
        public static readonly Rect MetaShopTitle = new Rect(170, 14, 200, 40);
        public static readonly Rect MetaCardDaily = new Rect(24, 70, 492, 100), MetaShopDaily = new Rect(332, 92, 148, 56);
        public static readonly Rect MetaCardSpins = new Rect(24, 184, 492, 110), MetaShopSpins = new Rect(332, 211, 148, 56);
        public static Rect MetaCardChest(int tier) => new Rect(24 + tier * 168, 308, 156, 200);
        public static Rect MetaShopChest(int tier) => new Rect(32 + tier * 168, 448, 140, 52);
        public static readonly Rect MetaShopNote = new Rect(24, 520, 492, 60), MetaShopFull = new Rect(24, 584, 492, 40);
        // Reward popup (NHẬN TÚI / shop)
        public static readonly Rect MetaRewardWindow = new Rect(50, 120, 440, 640);
        public static readonly Rect MetaRewardTitle = new Rect(70, 134, 400, 40), MetaRewardList = new Rect(70, 184, 400, 480),
            MetaRewardClose = new Rect(180, 676, 180, 60);
    }
}
