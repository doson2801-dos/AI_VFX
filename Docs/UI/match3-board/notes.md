# Board 7x7 match-3 (Slot Five), art nền + ô slot

2026-11-30. Thay `T_SF_ReelBg.png` (panel 4x4) cho board 7x7 (`Docs/SlotFive/brief_match3.md`).
Style theo bộ `fantasy-slot-assets` của art lead: panel tím, viền vàng, kim cương giữa 4 cạnh, ô slot viền lavender.

**Art lead chọn A (2026-11-30)** → `Assets/SlotFive/Art/UI/T_SF_Board7.png` (= `generated/board7_A_exactgrid.png`, 1000x1000 RGBA). Không có `T_SF_BoardSlot.png`.

## Kích thước (theo `SlotFiveLayout`)
- Board = 500 x 500 game px tại (20, 8) trên stage 540x960; `BoardPad` = 8; pitch = 484/7 = **69.143**; gem = pitch − 4 = 65.1.
- Ảnh xuất 1000 x 1000 = **2 px ảnh / 1 game px**. Tâm ô (x, y) trong ảnh, gốc trên-trái, y xuống:
  `cx = (8 + 69.143·(x + 0.5))·2 = 85.14 + 138.286·x`, `cy` tương tự.
  Tâm ô theo pixel ảnh: 85.1, 223.4, 361.7, 500.0, 638.3, 776.6, 914.9 (cả hai trục).
- Ô slot vẽ 64 game px (128 px ảnh), căn giữa ô; khe giữa hai ô ≈ 5 game px. Viền vàng nằm trong ~0–12 px ảnh (0–6 game px), kim cương lấn vào ~55 px ảnh ở giữa mỗi cạnh và được vẽ **đè lên** ô.

## File trong `generated/` (không lên git)
| File | Kích thước | Là gì |
|---|---|---|
| `board_panel_plain.png` | 1254² RGB | AI: panel trơn, viền vàng + 4 kim cương |
| `board_slot_tile.png` | 1254² RGBA | AI: một ô slot rỗng, nền trong suốt (mép có hạt rác) |
| `board_slot_tile_clean.png` | 512² RGBA | ô trên, cắt sát + mask bo góc (r ≈ 16%), sạch mép |
| `board_frame_overlay.png` | 1000² RGBA | viền vàng + kim cương tách từ panel (lớp phủ trên ô) |
| `board7_A_exactgrid.png` | 1000² RGBA | **A**: panel + 49 ô ghép đúng lưới + viền phủ trên |
| `board_7x7_drawn.png` | 1254² RGB | **C**: AI vẽ sẵn 7x7 |
| `compare_variants.png` | 1600x1100 | bảng so sánh A / B / C, có gem ở kích thước game |

Script ghép (scratchpad, chép lại khi cần): ghép ô = resize panel lên 1000², cắt ô theo alpha, resize 128², dán tại tâm ô ở trên; viền = pixel vàng (hue 0.06–0.18, s > .35, v > .45) trong vành 7.5% ngoài, close 31 px, blur 1.2.

## Phương án
- **A (ghép, lưới chuẩn)**: một sprite `T_SF_Board7.png`, ô đã nằm đúng `CellCenter`. Code chỉ cần vẽ 1 ảnh.
- **B (panel + ô đơn)**: `T_SF_Board7.png` = panel trơn + viền (không ô), `T_SF_BoardSlot.png` = ô 512². Code rải 49 ô. Kim cương sẽ bị ô che nếu không có lớp viền riêng; muốn giống A thì thêm `T_SF_BoardFrame.png` (= `board_frame_overlay.png`) vẽ sau ô.
- **C (AI vẽ sẵn)**: lưới lệch, **không khớp layout**. Đo trên ảnh 1254²: mép trái ô ≈ 100, 259, 410, 560, 710, 860, 1011; mép trên ≈ 93, 256, 418, 579, 736, 897, 1059; pitch ngang ≈ 150, dọc ≈ 161 (ô không vuông), lề ≈ 95 px (≈ 38 game px, không phải 8). Dùng được chỉ khi warp lại hoặc đổi `BoardPad` / pitch riêng từng trục.

## Prompt đã dùng (`tools/gpt_image.py generate`, ChatGPT)
1. `board_panel_plain` (ref `Assets/SlotFive/Art/UI/T_SF_ReelBg.png`): "Square 1:1 game UI board panel for a fantasy match-3 puzzle, same style as the reference image: deep purple panel with a soft radial violet glow in the center, faint swirling violet light arcs and tiny sparkles near the edges, a thin glossy gold rounded-corner border hugging the very outer edge of the image (border thickness about 1.2% of the width), small gold diamond ornaments with a purple gem at the middle of each of the four sides. The panel fills the whole square edge to edge, no background outside the border, no slots, no grid lines, no icons, no text. Clean painterly mobile game art, high quality."
2. `board_slot_tile` (ref `Docs/SlotFive/art_ref/fantasy-slot-preview.png`, `--background transparent`): "A single empty square gem slot tile for a fantasy match-3 game board, same style as the slot frames in the reference image: rounded square, recessed dark indigo-purple inner well with a subtle inner shadow and faint violet glow at the bottom, thin bevelled lavender-silver rim with a soft highlight on the top edge. Front view, perfectly square, centered, filling about 96% of the canvas, empty (no icon inside), transparent background, no text. 1:1."
3. `board_7x7_drawn` (ref cả hai ảnh trên): "Square 1:1 game UI board for a fantasy match-3 puzzle, same style as the reference images: deep purple panel with a soft violet glow, thin glossy gold rounded border at the very outer edge of the image, small gold diamond ornaments with purple gems at the middle of each side. Inside, an even 7 by 7 grid of 49 identical empty rounded-square gem slots (dark indigo recessed wells with thin lavender-silver rims), perfectly aligned rows and columns with equal spacing, the grid filling the panel almost edge to edge with only a narrow margin inside the gold border. Slots are empty: no gems, no icons, no text. Front view, orthographic, high quality mobile game art."

Trên Linux, bridge nằm ở `/home/sondh/Game_AI/gpt-image-skill/...`: chạy với `GPT_IMAGE_BRIDGE=/home/sondh/Game_AI/gpt-image-skill/gpt-image/scripts/gpt_image.mjs` (mặc định trong `tools/gpt_image.py` là đường dẫn Windows).

## Cách nối vào view (việc sau, phiên code làm)
- Import: Sprite (2D and UI), Max Size 1024, không mipmap, Clamp; `T_SF_BoardSlot` có alpha.
- **A**: một `Image` phủ đúng `SlotFiveLayout.Board` (20, 8, 500, 500), sprite `T_SF_Board7`, `preserveAspect` tắt (ảnh vuông). Bỏ phần vẽ ô mờ hiện tại; gem vẫn đặt ở `CellCenter(x, y)`, cỡ `GemSize`.
- **B**: `Image` nền như A (panel trơn); 49 `Image` sprite `T_SF_BoardSlot`, cỡ 64 x 64 (≈ `BoardPitch` − 5), tâm `CellCenter(x, y)`; nếu có `T_SF_BoardFrame` thì thêm một `Image` phủ Board, vẽ **sau** ô, trước gem, `raycastTarget = false`.
- Thứ tự vẽ: nền board → ô (B) → viền (B) → gem → hiệu ứng.
