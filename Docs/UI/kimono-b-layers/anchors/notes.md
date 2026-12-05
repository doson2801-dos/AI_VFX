# B0: điểm neo kiếm Kimono B (tự đo)

Kế hoạch: `Docs/Design/plan_2026-12-05_todo.md`, việc 7, phương án (f), bước B0. Chỉ đo kiếm (vũ khí chỉ có Kiếm, quyết định 2026-12-05). Mask áo của B0 chưa làm ở lượt này.

## File
| File | Nội dung |
|---|---|
| `tools/slotfive_ui/kb_weapon_anchor.py` | Script đo. Chỉ đọc sheet nguồn, chỉ ghi vào `--out`. Chạy khoảng 75 giây. |
| `kb_sword_anchors.json` | Theo anim → frame (đủ 92 frame của json, idle lặp ô thì lặp số liệu). Có `convention`, `reference`, `overrides`. |
| `kb_sword_anchors.csv` | Cùng số liệu, mỗi dòng một frame. |
| `kb_sword_overrides.json` | Bảng sửa tay (khoá `anim/index`). Script đọc qua `--overrides`, frame bị sửa có `source: "manual"`. |
| `check_<anim>.png` | Contact sheet mỗi ô duy nhất: mask kiếm chuẩn đã đặt lại (đỏ nhạt), trục lưỡi (xanh), trục chuôi (cam), neo nắm (vòng vàng), tay đo thật (ô tím), nhãn góc / scale / lật M / z / độ tin. |
| `check_fit_ref_sword.png` | Bản thử: trái là frame gốc, phải là ảnh kiếm chuẩn (RGBA thật) đặt theo tsuba + góc + lật + scale, phủ đỏ nhạt. 14 frame khó nhất các anim. |
| `ref_sword_straight.png` | Kiếm chuẩn cắt từ idle f0, xoay về góc 0 (mũi lên). Pivot tsuba (70, 167), pivot nắm (70, 195.1). |

Lệnh chạy lại (từ gốc AI_VFX):
```
I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I tools/slotfive_ui/kb_weapon_anchor.py --src Assets/SlotFive/Art/Characters/KimonoB --out Docs/UI/kimono-b-layers/anchors --overrides Docs/UI/kimono-b-layers/anchors/kb_sword_overrides.json
```

## Quy ước số liệu
- `anchor_px`: điểm nắm trên **kiếm cứng** (pivot sprite vũ khí), pixel trong ô 512, gốc trên-trái, y hướng xuống. Gốc chân của sheet là (236, 476), nên trong Unity vị trí local = (x − 236, 476 − y) theo pixel ô.
- `angle_deg`: quy ước Unity `localEulerAngles.z`. 0 = mũi kiếm thẳng lên, dương = xoay ngược chiều kim đồng hồ trên màn hình. Idle ≈ 237,5° (mũi chỉ xuống phải).
- `mirror`: lật kiếm chuẩn qua trục lưỡi (`localScale.x = −1` trước khi xoay). Chỉ `attack/5` (f3) là true.
- `scale`: kích thước so với kiếm ở idle f0. `length_px`: lưỡi thấy được từ tsuba tới mũi.
- `z`: `front` / `back` so với thân. `grip_occluded`: có tay / ngón đè lên chuôi. `held`: tay thật nằm cách neo tối đa 14 px.
- `tsuba_px`, `hand_px`: tâm tsuba và tâm tay đo thật trên chuôi (để kiểm, không dùng làm pivot).
- `fit_f1`, `occluded_frac`, `body_contact`, `soft_alpha`: số đo phụ để soát độ tin.

## Phương pháp
1. **Mask màu** (HSV OpenCV, alpha > 128): thép = S < 45 và V ≥ 105 (lưỡi xám trắng, không lấy viền tối); vàng = H 12..32, S ≥ 90, V ≥ 110 (tsuba, đầu chuôi, cả dép và mắt); da = H ≤ 25, S 30..170, V ≥ 150.
2. **Lưỡi** = thành phần liên thông thép (close 3×3) có điểm `dài × độ thuôn` (PCA) lớn nhất, nên đai lưng trắng và tất bị loại. **Gốc lưỡi** = đầu gần cụm vàng nhất. **Tsuba** = tâm cụm vàng đó, nếu cụm cách đầu lưỡi dưới 25 px.
3. **Kiếm chuẩn** = lưỡi và tsuba của idle f0, đưa về hệ chuẩn (tsuba ở gốc, mũi lên). Ở idle f0, tất trắng dính vào mũi lưỡi nên phần dưới-trái mép lưỡi bị cắt bằng đường `REF_EXCLUDE_LINE`. Đây là một lần sửa tay, đã ghi trong script.
4. **Khớp**: mỗi ô dò góc (bước 3°, rồi tinh 0,5°), lật (có / không), scale (0,70..1,35, tinh 0,01) và dịch ±4 px quanh tsuba. Chọn tư thế có Dice lớn nhất giữa điểm mẫu kiếm chuẩn và lưỡi đã tách.
5. **Neo nắm** = tsuba + 28,1 px × scale theo chiều chuôi. Khoảng 28,1 px đo từ tay trong idle f0 (median vị trí da dọc trục chuôi). Neo là điểm cứng trên kiếm, nên sprite vũ khí đặt theo neo + góc sẽ trùng chỗ kiếm gốc.
6. **z** đo dọc đường tâm lưỡi (đường tâm của kiếm chuẩn đã đặt lại). Mẫu nào có thép / vàng trong ô 5×5 thì thấy. Mẫu không có thép mà có alpha là bị che. Mẫu không có alpha là hết lưỡi, bỏ qua. Bị che > 12 % thì `back`. Đo theo đường tâm, không theo cả mảng lưỡi, vì bề rộng lưỡi vẽ khác nhau giữa các frame, đo mảng thì mép lưỡi rộng hơn sẽ bị tính nhầm là bị che (bản đầu dùng cách này đã sai 17 frame thành `back`).
7. **Tay / chuôi**: da trong dải ±8 px quanh trục chuôi (từ tsuba tới đầu chuôi). Có từ 12 px trở lên thì `grip_occluded`, có từ 25 px trở lên thì tính tâm tay để so với neo.
8. **Vệt mờ**: sheet này **không có frame kiếm nhoè**. Các inbetween (`att_*`, `sk_*`, `hit_*`, `die_*`) đều vẽ lại sạch, vệt chém là `spriteSmear` lúc chạy trong code. `soft_alpha` (alpha bán trong quanh lưỡi) chỉ 1–11 %, tức là khử răng cưa. Ngưỡng cờ "nhoè" để 20 %, không frame nào chạm. Nếu sau này sheet có frame smear: lưỡi sẽ thành thành phần thép rộng, khớp được ít (F1 thấp). Khi đó nên đặt `z: "hidden"` bằng override và để vệt `spriteSmear` thay kiếm, như kế hoạch đã nêu.

## Kết quả
- 92 frame json, 66 ô ảnh duy nhất. **Frame nào cũng thấy kiếm** (không có frame "không thấy kiếm").
- Độ tin cậy theo frame json: **high 81 / 92**, **medium 11 / 92**, low 0 (sau khi soát). Theo ô duy nhất: high 56, medium 10.
- **Sửa tay: 3 frame** (`die/6`, `die/7`: kiếm rơi, không cầm; `run/7`: đã soát, nâng low lên medium). **Cần vẽ tay: 0 frame.**
- Frame medium gồm: `run_start/1,4`, `run/0,5,7,8`, `run_stop/0` (cùng ô R1), `attack/1`, `die/5–7`. Ở các frame này tsuba và góc vẫn đúng khi soát bằng mắt. F1 thấp vì **lưỡi vẽ khác dáng kiếm chuẩn**: lúc chạy lưỡi thẳng và hẹp hơn, att_0_1 cong khác, lúc chết lưỡi nhỏ.
- `z`: **front cả 66 ô.** Lưỡi không lần nào bị thân che. Các frame lưỡi đi sát đầu (attack f1/f2, skill f3/sk_fix_4) đều nằm ngoài tóc. Tay luôn đè lên chuôi (`grip_occluded` true ở 89 frame cầm).
- `held` false ở `die/5–7` (kiếm rơi xuống đất). Ở các frame đó vẫn đặt được kiếm theo neo (kiếm nằm đất), không cần lớp ngón tay.
- Scale kiếm dao động **0,65–1,09** giữa các frame, do art vẽ to nhỏ khác nhau, nhất là attack f3–att_4_5, skill và die cuối.

## Độ chính xác (ước lượng)
- Góc: so góc khớp với góc dây cung (tsuba → điểm lưỡi xa nhất) đo độc lập: median 0,2°, p90 1,1°, max 3,0°. **Ước lượng ±2°.**
- Tsuba: tâm cụm vàng, sai khoảng ±2 px.
- Neo so với tay thật (89 frame cầm): median 1,3 px, p90 5,4 px, max 8,9 px. Neo là điểm cứng trên kiếm, nên lệch này là do tay vẽ trượt dọc chuôi, không phải do đo sai. Lớp ngón tay (B2) sẽ che chỗ lệch.
- Đạt yêu cầu QA "±2 px với dữ liệu" (B3): đúng với tsuba / pivot. Đặt sprite theo neo thì khớp kiếm gốc trong khoảng 2–3 px ở frame high.

## Frame khó
- **Chém (attack):** att_0_1 lưỡi giơ thẳng (7,5°), dáng cong khác kiếm chuẩn nên F1 0,78. f3 là frame duy nhất lưỡi bị lật (`mirror`), kiếm vẽ nhỏ (scale 0,65). f4 / att_4_5 scale khoảng 0,75. Không có vệt nhoè.
- **Skill:** f1–f3 kiếm ngang sang trái (105–111°), scale 0,67–0,9. sk_3_4 giơ đứng (14°), sk_fix_4 (294,5°) hai tay trên đầu, chuôi lộ hai đầu. Tất cả high.
- **Die:** f2–dief_1 đầu gối chạm đất, kiếm vẫn cầm. dief_2..4 kiếm **rơi xuống đất**, tay tách khỏi chuôi, scale 0,65–0,73, lưỡi hẹp.
- **Run:** lưỡi vẽ thẳng và hẹp hơn idle, góc ổn định khoảng 267° ± 1,5.

## Đề xuất cho B1
1. **Xoá kiếm khỏi sheet:** xoá cả lưỡi, tsuba và đoạn chuôi **lộ ra ngoài tay**. Giữ nguyên bàn tay và ngón đang nắm (ChatGPT edit dải ≤ 4 frame, so với `check_<anim>.png`). Mask vùng cần xoá lấy được từ chính script này (lưỡi tách ra + kiếm chuẩn đặt lại, nở 3 px) để image-artist / inpaint biết chính xác chỗ cần sửa. Có thể thêm cờ `--export-masks` khi làm B1.
2. **Lớp ngón tay:** cắt từ sheet gốc vùng da trong dải ±8 px quanh trục chuôi, cạnh `hand_px` (bán kính khoảng 18 px), rồi đặt lớp này trên vũ khí. Chỉ cần ở 89 frame có `held` true. Ở `die/5–7` không cần.
3. **Thứ tự lớp:** B3 chỉ cần `WeaponFront` + `Fingers`, vì không frame nào `back`. Vẫn giữ trường `z` để sau này vẽ thêm dáng.
4. **Scale mỗi frame:** nên dùng `scale` của json, có thể kẹp vào khoảng 0,8–1,0 nếu art lead muốn kiếm luôn cùng kích thước. Nếu kiếm luôn cố định 1,0, các frame attack f3–f5, skill f1/sk_1_2/sk_4_5/f7 và die cuối sẽ thấy kiếm to hơn gốc tới khoảng 50 %.
5. **Kiếm chuẩn cho icon việc 6:** vẽ mũi lên, pivot tại điểm nắm, và khoảng tsuba → điểm nắm = 28 px ở cỡ ô 512 (bằng tỉ lệ chuôi idle). `ref_sword_straight.png` chỉ dùng để kiểm: có dính bàn tay trên chuôi và vài pixel tất ở mép lưỡi. Không dùng làm art.
6. `attack/5` cần lật (`mirror`). Runtime phải hỗ trợ `localScale.x = −1`, nếu không thì chấp nhận lưỡi cong ngược ở frame 33 ms này.
