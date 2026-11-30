# Icon Năng lượng (MP) match-3 (Slot Five)

2026-11-30. Icon thứ 6 trên bàn (chỉ số 8, brief_match3 mục 14.2).

**Art lead chọn phương án C: giọt năng lượng** (giọt nước xanh ngọc phát sáng, vòng sáng xoáy quanh, bong bóng nhỏ, nền ô xanh ngọc).
- Đã loại: A (pha lê mana dọc), B (quả cầu xoáy, nền xanh đậm). Ảnh so sánh: `generated/compare_mana.png`.
- Power / Nova làm theo mẫu V1 của `match3-special` (Power: viền vàng + 4 đá xanh ngọc ở góc + nền sáng hơn; Nova: viền pha lê cầu vồng + nền nổ tia trắng-vàng). So sánh: `generated/compare_mana_tiers.png`.

## File
- `Assets/SlotFive/Art/UISheet/T_SF_IconSq_Mana.png` (từ `generated/fit/mana_c.png`)
- `Assets/SlotFive/Art/Icons/Special/T_SF_IconPower_Mana.png`, `T_SF_IconNova_Mana.png` (từ `generated/fit/mana_{power,nova}_v1.png`)
- 128x128 RGBA, lấp 98% khung, góc trong suốt, giống các icon vuông khác. Build Scene gán qua `SlotFiveSceneBuild.IconKeys` (chỉ số 8 = "Mana").
- Ảnh chụp kiểm tra (chí mạng, né, thanh MP): `generated/shot_crit_dodge_mp.png`.

## Cách làm
- `tools/gpt_image.py generate --background transparent` (Linux: `GPT_IMAGE_BRIDGE=/home/sondh/Game_AI/gpt-image-skill/gpt-image/scripts/gpt_image.mjs`), ảnh tham chiếu `match3-special/generated/ref_Blade_512.png` + `ref_Heal_512.png`.
- Prompt chung: "New match-3 gem icon 'Mana / Energy' for the same set as the reference images ... rounded-square glossy tile ... clearly different in color from the blue sword tile and the purple lightning tile ... no text". Phương án C: "a big plump energy droplet made of glowing cyan liquid with a white highlight and a small swirl of light around it, a few tiny bubbles. Tile: bright aqua / turquoise."
- Power / Nova: ref `generated/ref_Mana_512.png` + `blade_power_v1.png` / `blade_nova_v1.png`, đuôi prompt giống `match3-special/notes.md` (đổi "sword" thành "droplet", đá góc xanh ngọc).
- Hậu xử lý giống match3-special (máy này không có numpy, script chỉ dùng PIL): xoá alpha < 24, cắt theo alpha > 128, thu về 128 lấp 98%, ép alpha ≥ 200 thành 255.
