# Icon v2: bỏ chi tiết xung quanh (2026-12-03)

Art lead: "gen lại tất cả icon, kể cả icon đang có trong gameplay, vẫn giữ style chỉ là giảm bớt chi tiết 1 chút", rồi chốt: **"giữ thiết kế cũ, chỉ bỏ các chi tiết xung quanh icon thôi, ví dụ sét thì bỏ các vết nứt, mp và may mắn bỏ các vòng xung quanh"**; Khiên **bỏ ngôi sao** giữa khiên. Duyệt và thay vào game 2026-12-03.

- Bản v2 "giảm chi tiết cả biểu tượng" (`generated/base_v2.png`, `power_v2.png`, `nova_v2.png`, `cut*/`) **không dùng** (art lead muốn giữ thiết kế cũ).
- Bản dùng: `generated/base_keep.png`, `power_keep.png`, `nova_keep.png` (ChatGPT edit trên bảng icon cũ `generated/old_*_sheet.png`), cắt bằng `tools/slotfive_ui/icon_cut.py` → `keep_base/`, `keep_power/`, `keep_nova/` (512 px).
- Đã ghi đè (thu về 128 x 128, giữ nguyên file / GUID / import setting): `Assets/SlotFive/Art/UISheet/T_SF_IconSq_<Volt|Blade|Heal|Shield|Lucky|Mana>.png`, `Assets/SlotFive/Art/Icons/Special/T_SF_IconPower_*.png`, `T_SF_IconNova_*.png`. Bản cũ: `backup_old/`.
- Đã bỏ: Sét = vết nứt nền; Hồi máu = dấu cộng bay quanh + vòng sáng (giữ nhãn dấu cộng trên lọ); May mắn = vòng xoáy + tia sáng; MP = vòng quỹ đạo + bong bóng; Khiên = ngôi sao giữa. Kiếm giữ nguyên. Power / Nova giữ khung cũ.
- 4 icon chỉ số (EXP, Cường lực, Thân pháp, Thể lực) cùng cách làm: `Docs/UI/forest-slot/generated/stat_icons_keep.png`, cắt ở `keep_stat/`. Chưa vào game (chờ code màn đi dạo).
- Kiểm tra: `compare_keep.jpg` (cũ / mới từng icon), `gameplay_compare_keep.jpg` (ghép lên ảnh bàn chơi bằng `tools/slotfive_ui/icon_swap_demo.py`), ảnh chụp trong Unity `shots/ingame_icons_edit.png`.
