# Gem đặc biệt match-3 (Slot Five): Power / Nova

2026-11-30. Art lead: "match 4 sẽ đổi ui icon và mạnh hơn, match 5 sẽ đổi ui icon và nổ tất cả icon cùng loại có trong bảng".

- **Power** (từ match 4): cùng icon, viên mạnh hơn.
- **Nova** (từ match 5, nổ mọi gem cùng loại trên board): bản chói nhất.

**Art lead chọn V1 của vòng 1**: giữ nguyên icon bên trong; chỉ đổi viền, nền và hào quang.
- Power = viền vàng bóng, 4 đá ở góc cùng màu viên, nền giữ màu gốc nhưng sáng hơn, có tia sáng.
- Nova = viền pha lê cầu vồng, nền nổ tia trắng-vàng cầu vồng, icon có hào quang và sao lấp lánh.

## File (đang dùng)
`Assets/SlotFive/Art/Icons/Special/T_SF_Icon<Tier>_<Icon>.png`, Tier ∈ Power, Nova; Icon ∈ Volt, Blade, Heal, Shield, Lucky (10 file). Tên theo code `AssignSpecialIcons` trong `SlotFiveSceneBuild` (brief ban đầu ghi `T_SF_Gem<Icon>_<Tier>`, đã đổi cho khớp code).
- Mỗi file 128x128 RGBA, giống `Art/UISheet/T_SF_IconSq_*` (các icon đang gán lên board qua `AssignUiSheet`).
- Viên gem lấp ~98% khung, góc trong suốt (alpha 0). Phần trong viên đã ép alpha 255 (ảnh gốc ra ~245–252).
- Id icon: Sét 1 = Volt, Kiếm 4 = Blade, Hồi máu 5 = Heal, Khiên 6 = Shield, May mắn 7 = Lucky (giống mảng `keys` trong `SlotFiveSceneBuild`).
- Import (phiên code làm): Sprite (2D and UI), không mipmap, Max Size ≥ 128, giống `LoadSprite` của icon vuông.
- Chưa có `.meta`: Unity tạo khi refresh.

## Đã loại
- Vòng 1, hướng v2 (`blade_power_v2`: rune điện; `blade_nova_v2`: vũ trụ).
- Vòng 2, `blade_*_v3`, `blade_*_v4`: đổi cả thanh kiếm. Art lead đã xem và chọn quay lại V1.
- Ảnh so sánh: `generated/compare_blade.png` (vòng 1), `compare_blade_2.png` (vòng 2), `compare_all_v1.png` (bộ đã chọn). Thư mục `generated/` không lên git.

## Lưu ý
- Nova cả 5 loại dùng chung nền cầu vồng, nên chỉ phân biệt nhau bằng icon bên trong. Ở 65 px vẫn đọc được. Ngôi sao May mắn hơi chìm vào nền sáng; nếu thấy khó đọc trên board thì làm lại riêng Lucky Nova.

## Cách làm
- Gọi `tools/gpt_image.py generate` với `--background transparent`. Trên Linux phải đặt `GPT_IMAGE_BRIDGE=/home/sondh/Game_AI/gpt-image-skill/gpt-image/scripts/gpt_image.mjs`.
- Ảnh tham chiếu: `generated/ref_<Icon>_512.png` (icon vuông gốc phóng lên 512). Bốn icon sau Kiếm còn dùng thêm `blade_power_v1.png` / `blade_nova_v1.png` làm mẫu style.
- Hậu xử lý: cắt theo alpha > 128 (sau khi xoá alpha < 24), thu về 128x128 lấp 98%, căn giữa (`generated/fit/`), rồi ép alpha ≥ 200 thành 255.

### Prompt
Phần chung (Kiếm, ref `ref_Blade_512.png`):
"Upgraded version of the match-3 gem icon in the reference image (a sword on a blue glossy rounded-square tile). Keep the exact same cartoon mobile-game style: thick dark outlines, glossy bubble highlights, bold saturated colors, the same sword design (silver blade, gold crossguard with a blue diamond, brown grip), same front view and same composition, the rounded-square tile filling the whole canvas edge to edge. It must still read instantly as the same sword gem at a small size (64 px). Square 1:1, transparent background outside the tile, no text."

Đuôi Power:
"Tier 2 'Power' upgrade: the tile frame becomes an ornate polished gold bezel with small blue gem studs at the four corners, the blue tile background gets a brighter inner glow and faint radiating light lines behind the sword, the blade has a bright white-blue edge shine and a few sparkles. Clearly stronger and more premium than the reference, but not overloaded."

Đuôi Nova:
"Tier 3 'Nova' upgrade, the strongest version: the tile frame becomes a prismatic rainbow crystal bezel with gold trim, the tile background is a radiant white-gold starburst with rainbow light rays exploding outward from behind the sword, the sword glows white-hot with a soft aura and star sparkles around it. Dazzling and legendary, while the sword shape stays clear."

Bốn icon còn lại dùng cùng mẫu, thêm câu "matching the style of the upgraded sword gem in the second reference image".
- Màu nền và màu đá góc theo từng icon: Volt tím / violet, Heal xanh lá / emerald, Shield cam-vàng / cam, Lucky hồng-magenta / hồng.
- Mô tả icon:
  - Volt: "a cyan-white lightning bolt with purple electric cracks"
  - Heal: "a round green potion bottle with a cork, rope neck and white plus signs"
  - Shield: "a blue heater shield with a gold rim and a gold four-pointed star boss"
  - Lucky: "a big golden star with a swirling gold ring and small sparkles"

## Bom (đã huỷ, 2026-11-30)
Đã làm nháp gem Bom cho Kiếm (`generated/blade_bomb_v1.png`, `blade_bomb_v2.png`, so sánh ở `compare_blade_bomb.png`), sau đó huỷ: art lead chốt không có gem Bom riêng, Power / Nova kiêm luôn cơ chế nổ. Không có file Bom nào trong `Assets/`. Các ảnh nháp còn lại trong `generated/` vẫn giữ.
