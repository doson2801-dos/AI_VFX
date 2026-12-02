# Slot Five: lắp bố cục 2 (người dùng chốt 2026-11-29, chờ duyệt danh sách file)

**Trạng thái: đã lắp 2026-11-29.** Máy Linux (2026-11-30): art gốc không có trên git nên bộ `UISheet` được **tạo lại bằng ChatGPT** (9 ảnh + 1 lượt sửa nút, `generated/regen_*.png`), cắt bằng `tools/slotfive_ui/regen.py`; ảnh chụp `shots/layout2_regen_idle.png`. Art lead yêu cầu "2D hơn": bộ đang dùng là `generated/flat2d/` (sửa từ bộ đầu: viền đậm, màu phẳng, cel 2 tông, bỏ bóng / vát nổi; manifest `jobs_flat2d.json`), ảnh `shots/layout2_flat2d_idle.png`, `layout2_flat2d_legend.png`. Đã thử và bỏ: bản vẽ tay mực + màu nước (`generated/handdrawn/`). **Art lead chọn (2026-11-30): nền 1 (rừng chia hai bờ bằng suối) + UI 1 (gỗ + sắt), style anime super-deformed**; sân đấu phải chia rõ hai bên, không dùng sân vòng tròn. Sau đó art lead gửi ảnh thiết kế nhân vật (`generated/ref_style_artlead_2026-11-30.png`): **lấy style nét vẽ / đổ bóng theo ảnh đó nhưng GIỮ MÀU của bản SD** (bản lấy cả bảng màu nhạt `generated/asia/` bị loại vì icon khó nhìn); nền phải ít chi tiết, hai nhân vật đứng hẳn trên sân. Bộ đang dùng: `generated/asia2/` (manifest `jobs_asia2.json`; nhân vật từ `generated/asia/`: kiếm sĩ theo thiết kế của art lead, pháp sư cùng style), ảnh `shots/layout2_style_idle.png`. Bản SD trước: `generated/sd/`, `shots/layout2_sd_idle.png`. Các bản thử: `generated/variants/`, `shots/variants/`. `regen.py` cắt nền về 9:16 vì stage kéo nền vừa khung 540x960. Chờ art lead duyệt; khi chép được art gốc từ máy Windows thì ghi đè bộ này. Ảnh chụp Play: `shots/layout2_idle.png`. Khác kế hoạch: nút canh theo tâm; bỏ chỉnh tay `BackgroundClip` (+218 px, dành cho nền cũ); toạ độ trong test đã cập nhật.

Ảnh đích: `generated/layout2_arena_bottom.png`. Nền: `generated/bg_b_arena_bottom.png`.

## Toạ độ mới (khung 540x960, x, y, w, h)
| Phần | Hiện tại | Mới |
|---|---|---|
| Bảng quay | 60, 64, 420, 420 | 100, 18, 340, 340 |
| Nhân vật bạn / địch | 14 / 358, 546, 168x151 | 10 / 334, 516, 196x180 |
| Số nổi bạn / địch | 18 / 362, 536 | 18 / 362, 446, 160x70 |
| Thanh máu bạn / địch | 58 / 306, 708 | 60 / 290, 718, 178x30 |
| Tag BẠN / ĐỊCH | 12 / 462, 704 | 14 / 462, 714, 64x38 |
| Panel dưới | 0, 744, 540x216 | 0, 784, 540x176 |
| Banner lượt | 110, 760, 320x43 | 120, 800, 300x40 |
| Nút ? | 22, 838, 56x60 | 19, 863, 62x66 (tăng so với demo để đủ 44 px chạm) |
| Nút Nhanh | 86, 837 | 84, 863, 76x66 |
| Nút QUAY | 166, 814, 206x108 | 174, 846, 190x99 |
| Nút Trận mới | 384, 835 | 378, 861, 144x71 |
| Chú giải | trùng bảng quay | giữ 60, 64, 420x420 (nội dung dựng theo cỡ này) |
| VS | hiện | ẩn (demo không có) |

Khoảng cast từ đáy bảng (358) tới đỉnh nhân vật (516) là 158 px, đạt mức ≥ 15% màn của brief. Thứ tự "nhân vật dưới lưới" không đổi.

## File sẽ tạo hoặc sửa
| File | Việc |
|---|---|
| `Assets/SlotFive/Art/UISheet/T_SF_StageBg_B.png` (mới) | Nhập nền B, giữ nguyên nền cũ |
| `Assets/SlotFive/Art/UISheet/T_SF_HeroPlayer_Clean.png`, `T_SF_HeroFoe_Clean.png` (mới) | Bản bỏ ô mờ quanh hero, giữ sprite gốc |
| `Assets/SlotFive/Runtime/SlotFiveLayout.cs` | Toạ độ theo bảng trên |
| `Assets/SlotFive/Editor/SlotFiveSceneBuild.cs` | Gán nền và hero mới; thêm menu **Slot Five → Apply Layout**: chỉ đổi vị trí, cỡ, sprite của object theo tên, sao lưu scene trước, không xoá chỉnh tay khác |
| `Assets/SlotFive/Scenes/SlotFive_Match3.unity` | Cập nhật qua menu trên |
| `Assets/SlotFive/Tests/EditMode/SlotFiveMatchTests.cs` | Toạ độ tâm ô ghi cứng |
| `Docs/SlotFive/brief.md` mục 4.9, `MAP.md` | Ghi layout và file mới |

## Bộ nút A, đá cổ khảm vàng (người dùng chọn 2026-11-29)
Ảnh đích: `generated/final_layout2_a.png`, trạng thái: `generated/final_a_states.png`. Phần này thay toạ độ panel và nút ở bảng trên: panel 0, 778, 540x180; banner tâm y 822 (không dùng khung banner); nút tâm y 894, QUAY tâm y 890 cỡ 190x104, `?` 72x72, Nhanh 76x76, Trận mới 146x72.

| File | Việc |
|---|---|
| `Assets/SlotFive/Art/UISheet/T_SF_A_{Panel,Spin,Help,Fast,New}.png` (mới) | Nhập từ `generated/ui_a_panel_9slice.png` và `ui_btn_a_stone_*.png`; giữ sprite cũ |
| `Assets/SlotFive/Runtime/SlotFiveGame.cs` | `SkinButton` đang xoá chữ vì art cũ có chữ sẵn; nút mới không chữ nên phải giữ Text, chỉnh cỡ, màu và vị trí chữ |

Trạng thái khoá, Nhanh bật, Trận mới làm nổi dùng tint đang có trong code. Tint vàng của Trận mới ra màu nâu, chưa nổi rõ; cần thử lại khi chạy. Thanh máu, tag, khung bảng và chú giải chưa đổi style.

## Rủi ro cần biết
- **Phiên khác đang sửa** (2026-11-29 20:00): `SlotFiveGame.cs`, `SlotFiveSceneBuild.cs`, `SlotFiveMatch.cs` có thay đổi chưa commit (VFX kiếm `Assets/VFX/SF_SwordRain/`). Hai file đầu nằm trong kế hoạch này. Chờ việc đó xong và commit rồi mới lắp.
- Chỉnh tay trong Hierarchy ở các object bị dời (vị trí, cỡ) sẽ bị ghi đè; bản sao lưu ở `SceneBackups/SlotFive/` (gốc project, ngoài Assets).
- Ô nhỏ đi còn 81% nên hiệu ứng nổ ô và tia nối ô có thể to quá; cần xem khi chạy, chỉnh `matchPopScale` nếu cần.
- Unity đang mở và phiên này không nối được UnityMCP: sau khi ghi, cần bạn bấm **Slot Five → Apply Layout**, hoặc kiểm trên bản sao bằng `tools/unity_build.py`.
