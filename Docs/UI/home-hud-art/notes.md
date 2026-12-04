# Home HUD art + nền màn: bản xem trước (2026-12-04)

Màn Home "Đi dạo Rừng Sương" (dọc 540×960). Đây là bản xem trước cho art lead duyệt: chưa sửa code / scene, chưa nhập vào `Assets/`.

- Ảnh gốc ChatGPT: `generated/` (giữ nguyên, không sửa)
- Asset đã cắt / làm sạch: `assets/`
- Mockup ghép lên ảnh chụp Unity `Docs/UI/slotfive-meta-tabs/shots/forest_progress_compact.png`: `mockup/`
- Script dựng lại: `tools/make_assets.py` rồi `tools/make_mockups.py`, chạy từ gốc project bằng `I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I`

## Mockup
| File | Nội dung |
|---|---|
| `mockup/A_hud_only.png` | HUD mới, nền phẳng giữ nguyên |
| `mockup/B_hud_bg_mist.png` | HUD mới + nền 1 (rừng sương mờ, ảnh ChatGPT) |
| `mockup/C_hud_bg_gradient.png` | HUD mới + nền 2 (gradient tím + vignette + bóng rừng làm mờ, dựng bằng code) |
| `mockup/compare_all.png` | Hiện tại / A / B / C đặt cạnh nhau |
| `mockup/hud_zoom2x.png` | Dải HUD phóng 2x để soát chữ |
| `mockup/assets_sheet.png` | Toàn bộ asset trên nền tối (soát mép trong suốt) |

## Danh sách asset
Toạ độ hiển thị tính theo khung tham chiếu 540×960, gốc ở góc trên trái (cùng quy ước `SlotFiveLayout`).

| Asset | Texture px | Kiểu Image | 9-slice (L,T,R,B, px texture) | PPU multiplier | Vị trí hiển thị (x,y,w,h) | Nguồn |
|---|---|---|---|---|---|---|
| `T_SF_PlateProfile.png` | 517×144 | Sliced | 150, 36, 70, 36 | 2 | (4, 6, 262, 72) | ChatGPT `plate_profile.png`; ổ avatar đã đục trong suốt |
| `T_SF_Portrait_KimonoB.png` | 256×256 | Simple, đặt **dưới** plate | không | 1 | (12, 16, 50, 50) | ChatGPT `portrait_kimonob.png`, tham chiếu frame idle `kb_idle.png`; đã cắt tròn |
| `T_SF_BadgeLevel.png` | 96×96 | Simple, đặt **trên** plate | không | 1 | (2, 50, 30, 30) | ChatGPT `badge_level.png` |
| `T_SF_ExpTrack.png` | 64×28 | Sliced | 14, 10, 14, 10 | 2 | (78, 47, 160, 13) | Dựng bằng code (viền vàng, lòng tím tối) |
| `T_SF_ExpFill.png` | 64×20 | Sliced, rộng = tỉ lệ EXP | 10, 6, 10, 6 | 2 | (81, 50, 154 × EXP/EXPmax, 7), rộng tối thiểu 10 | Dựng bằng code (xanh lá bóng) |
| `T_SF_ChipWallet.png` | 404×72 | Sliced | 60, 20, 60, 20 | 2.25 | Vàng (388, 7, 146, 32); KC (388, 44, 146, 32) | ChatGPT `chip_wallet.png` |
| `T_SF_Icon_Gold.png` | 128×128 | Simple, preserve aspect | không | 1 | (374, 4, 38, 38), đè lên đầu trái chip | ChatGPT `coin_gold.png` |
| `T_SF_Icon_Diamond.png` | 128×128 | Simple, preserve aspect | không | 1 | (374, 41, 38, 38) | ChatGPT `gem_diamond.png` |
| `T_SF_BgHome_Mist.png` / `@2x` | 540×960 / 1080×1920 | Simple, toàn màn, dưới cùng | không | 1 | (0, 0, 540, 960) | ChatGPT `bg_mist_forest.png` (gốc 941×1672) |
| `T_SF_BgHome_Gradient.png` | 540×960 | Simple, toàn màn, dưới cùng | không | 1 | (0, 0, 540, 960) | Dựng bằng code từ `T_SF_ForestLoop` |

Chữ (font mockup là Arial Bold; Unity dùng font hiện có của game):
- "Kiếm Sĩ": 15 bold trắng, căn trái tại x = 82, tâm dọc y = 36.
- "154/250": 12 bold `#C4FFAA`, căn phải tại x = 236, tâm dọc y = 37 (cùng dòng với tên, không đặt chữ trong thanh 13 px).
- "Lv5": 12 bold trắng, giữa badge.
- Số ví: 17 bold căn phải tại x = 516, giữa chip; vàng `#FFE278`, KC `#96F5FF`. Viền chữ (Outline) `#1A0628` 2 px cho mọi chữ HUD.
- Thứ tự vẽ cụm nhân vật: Portrait → PlateProfile → ExpTrack → ExpFill → chữ → BadgeLevel + chữ Lv.

Ảnh hưởng layout: dải HUD mới chiếm y 4..80 (cũ 12..60). Tag "Rừng Sương" bắt đầu y = 82 nên còn 2..6 px, vừa đủ. Thay `ForestHeroChip (12,12,215,48)` và `ForestWallet (235,12,170,48)` bằng các ô ở bảng trên; ví thành 2 chip xếp dọc ở mép phải. Ký hiệu chữ "$" / "KC" trong `MetaText.Sym` nên đổi sang icon (hoặc `<sprite>` của TMP) ở cả các tab khác cho đồng bộ (việc của ui-programmer).

## Đánh giá các vùng trống
Các vùng nền phẳng `#100120`:
1. Dải trên cùng sau HUD và hai bên khung Rừng Sương (y 0..205): lớn, khoảng 21% màn.
2. Khe khung Rừng Sương ↔ dải rừng (khoảng 20 px) và dải rừng ↔ khung slot (khoảng 17 px): nhỏ, dải rừng đã có đường viền vàng trên / dưới.
3. Quanh nút QUAY / NHẬN TÚI / dòng túi (y 747..880): khoảng 14% màn, hai góc trái phải trống hẳn.

**Khuyến nghị: CẦN nền, nhưng một nền toàn màn nhẹ, không làm khung riêng cho từng khe.**
- Vì sao cần: hơn 1/3 màn là một màu phẳng nên các khung trang trí trông như dán lên giấy đen; phần trên và dưới không ăn nhập với cảnh rừng ở giữa; các tab khác nhìn giống màn "chưa xong".
- Không cần khung gỗ / đá nối các khối: khung Rừng Sương, khung slot, nút đều đã nhiều viền vàng + đá quý; thêm khung nối sẽ rối. Hai khe nhỏ (mục 2) được nền toàn màn lấp, không cần art riêng.
- **Chọn B (rừng sương mờ)** làm phương án chính: nối chủ đề Rừng Sương lên cả màn, tán lá ở hai góc trên lót sau HUD, nấm phát sáng ở hai góc dưới lấp chỗ trống quanh QUAY. Độ sáng thấp, chữ và khung vẫn nổi.
- **C (gradient + vignette)** là phương án dự phòng: an toàn nhất, ít chi tiết, không tốn lượt ChatGPT; hợp cho các tab Trang bị / Nâng cấp / Shop nếu muốn các tab đó yên hơn Home.
- Cách đặt trong Unity: một Image toàn màn ở dưới cùng root Forest (sau mọi khối), Simple, dùng bản `@2x` cho màn lớn; màn khác tỉ lệ thì để tràn (envelope), cắt hai bên.

## Lượt gọi ChatGPT
8 lần gọi Codex, ra 7 ảnh:
1. `coin_gold.png`
2. `gem_diamond.png` (tham chiếu coin)
3. `chip_wallet.png`: bridge không tự chép; chép tay từ kho ảnh Codex, không gọi lại
4. `plate_profile.png` (tham chiếu chip + khung hiện có)
5. Chân dung lần 1: Codex báo không đọc được workspace, **không tạo ảnh**
6. `portrait_kimonob.png` (gọi lại 1 lần, đạt)
7. `badge_level.png`
8. `bg_mist_forest.png` (tham chiếu `T_SF_ForestLoop.png`)

Thanh EXP và nền C dựng bằng code, không tốn lượt.

## Điểm cần art lead xem
- Chân dung là ảnh vẽ lại theo sprite Kimono B, không phải cắt từ sprite. Giống nhân vật (tóc đỏ, đuôi tóc buộc hạt vàng, mắt hổ phách, kimono đen, hình lửa đỏ ở tay áo) nhưng nét chi tiết hơn sprite.
- Màu thanh EXP: chọn xanh lá (giống `T_SF_Hud_Exp` cũ) để khác thanh tiến độ cyan của Rừng Sương. Bản cũ trên màn là xanh dương nhạt.
- Chữ 12 px ở khung 540 là mức nhỏ nhất nên dùng; nếu cần to hơn thì nới plate lên cao 80.
- Nền B: cụm nấm sáng góc dưới trái gần nút QUAY có thể hơi hút mắt; nếu thấy rối thì giảm độ sáng góc đó.
- Mockup B/C thay nền bằng cách lọc màu `#100120` trên ảnh chụp nên mép vài khung còn viền tối mảnh; trong Unity đặt nền thật thì không bị.
- Lòng chip ví hơi trong (alpha khoảng 0.87..0.99), nền phía sau ánh nhẹ qua; nếu muốn đặc hẳn thì nâng alpha khi nhập.

## Đã lắp vào game (2026-12-04, phương án B)
- Asset: `Assets/SlotFive/Resources/SlotFive/Home/` (Sprite, không mipmap, không nén, border như bảng trên; `T_SF_BgHome_Mist.png` là bản @2x 1080×1920). Để trong Resources vì bước dựng chạy được cả lúc Play (giống `Resources/SlotFive/Forest`, `Hud`).
- Hierarchy (`SlotFive_Match3`): `Stage/HomeRoot/Forest/BgMist` (con đầu tiên, dưới mọi khối Home), `Forest/HomeHud/{Portrait, Plate, ExpTrack, ExpFill, Name, Exp, Badge/Lv, WalletGold, WalletGoldIcon, WalletDiamond, WalletDiamondIcon}`; `Forest/HeroChip`, `Forest/Wallet` cũ để tắt. Dựng bằng `ApplyHomeHud` (menu Slot Five → Build Meta UI (tabs), chạy lại không tạo trùng).
- Ký hiệu tiền ở mọi màn Home / tab / popup / toast: `MetaText.Sym` = glyph "W" giữ chỗ, màu đánh dấu alpha 0; `InlineIconText` (mesh effect trên Text legacy) tìm glyph đó và đặt Image icon lên. Không dùng TMP.
- Viền chữ: 2 px cho chữ ≥ 15, 1,5 px cho chữ 12 (2 px làm chữ 12 dày, khó đọc).
- Ảnh: `ingame/` (`compare_mockupB_vs_ingame.png`, `hud_zoom2x_vs_mockup.png`, từng tab, popup chi tiết đồ, popup NHẬN TÚI, toast).
