# B1 / B2 prototype: Kimono B bỏ kiếm, ghép kiếm lớp mới (idle + attack)

Kế hoạch: `Docs/Design/plan_2026-12-05_todo.md`, việc 7, đã cập nhật theo Quyết định (2) và (3): không có lớp Mũ, đầu và tóc giữ theo sheet gốc. Kiếm lấy từ `Docs/UI/gear-tier-art/assets/weapon_layer/`, pivot là điểm nắm, đặt theo `anchors/kb_sword_anchors.json`.

## Xem gì
| File | Nội dung |
|---|---|
| `proto_attack.gif` | 11 frame, đúng `duration_ms` của json. Cột từ trái sang: gốc, thân đã xoá kiếm, R0_0, R2_1, R4_2. |
| `proto_idle.gif` | 35 frame idle (thở + chớp mắt), cùng 5 cột. |
| `contact_attack.png`, `contact_idle.png` | Ô duy nhất. Hàng: gốc / thân / 3 kiếm. |
| `masks_check.png` | Mask xoá kiếm (đỏ) và lớp ngón tay (vàng) trên từng ô. |
| `layers/<anim>/body_*.png`, `fingers_*.png` | Thân đã xoá kiếm và lớp ngón tay, RGBA ô 512, để B3 dùng thử. |
| `gpt/g1_in.png` → `g1_out.png` | Lượt ChatGPT duy nhất: lưới 2×2 gồm idle f0, attack f0, f5, f6. |
| `gpt/fixed/*.png` | Ô đã ghép kết quả ChatGPT (chỉ trong vùng mask). |
| `gpt/_fork_unused/` | File do phiên fork để lại (`g2_in.*`, `attack_10.png`). Không dùng. |

Script: `tools/slotfive_ui/kb_sword_erase.py` (lệnh `masks` / `grid` / `merge` / `build`). Chỉ đọc `Assets/`, chỉ ghi vào thư mục này. Chạy lại theo thứ tự `merge g1 gpt/g1_out.png` rồi `build`.

## Cách làm
1. **Mask kiếm mỗi ô** gồm 5 phần:
   - Lưỡi tách theo màu thép, có lấp lỗ (gân sống tối), chỉ giữ phần gần kiếm chuẩn đã đặt theo neo B0. Nhờ vậy tất và dép dính vào mũi lưỡi ở idle bị loại.
   - Kiếm chuẩn đặt theo neo, để bắt mũi lưỡi mà màu thép không bắt được.
   - Tsuba.
   - Dải chuôi dọc trục.
   - Cụm vàng (tsuba, mũ chuôi) chạm tsuba hoặc chuôi.

   Mask nở thêm 5 px để ăn hết viền tối. Mask không ăn vào da thật (cụm da ≥ 60 px), nên bàn tay giữ nguyên.
2. **Chuôi nằm dưới cổ tay** (attack att_0_1, f1, f2, f3, f4, att_4_5, f6): nếu xoá cả dải chuôi làm bàn tay rời khỏi thân, script giữ lại dải cổ tay nối tay với thân. Phần đầu chuôi thòi ra nền vẫn bị xoá. Khi ghép, đoạn kiếm mới xa hơn tay được vẽ **sau thân**, nên cổ tay đè lên chuôi đúng như bản gốc.
3. **Vùng xoá chỉ có nền** (7 / 11 ô attack): đặt trong suốt, không tốn lượt ChatGPT.
4. **Vùng xoá có thân phía sau** (lưỡi đè lên hakama, tất, dép; 4 ô): ghép 4 ô vào một ảnh 2×2 trên nền chroma xanh, gửi **1 lượt ChatGPT edit** ("xoá kiếm, vẽ lại phần bị che"). Kết quả được căn về ô gốc bằng ECC affine. Lệch đo được < 0,7 px, scale 0,998–1,0. Chỉ lấy pixel **trong mask**, ngoài mask giữ nguyên từng pixel, nên mặt, tóc và tay không trôi. Sau đó:
   - Key nền xanh thành trong suốt và khử viền xanh.
   - Inpaint vết tsuba vàng ChatGPT bỏ sót.
   - Bỏ mảnh rời nhỏ hơn 300 px.
5. **Idle:** chỉ xoá kiếm ở f0. 35 frame còn lại lấy thân f0 đã xoá kiếm, uốn theo đúng nhịp thở của từng frame bằng `make_idle_breath.warp` (giá trị `breath` trong json), và chỉ thay vùng mask. Mắt chớp và mặt giữ nguyên pixel của sheet.
6. **Lớp ngón tay (B2):** từ sheet gốc, cắt da trong bán kính 24 px × scale quanh `hand_px` (đo ở B0), lấy cụm ≥ 15 px, nở 1 px để có viền tối. Lớp này đặt trên kiếm. Hàm làm việc trên bất kỳ sheet nào có `hand_px`, nên dùng được cho 6 sheet áo, mỗi bộ cắt từ chính sheet của bộ đó (Quyết định 3).
7. **Thứ tự lớp khi ghép:** đoạn kiếm sau tay (nếu chuôi nằm dưới cổ tay) → thân → kiếm → ngón tay.

## Tự soát
- **Không lộ kiếm cũ:** đạt ở cả 12 ô (idle f0 và 11 ô attack). Khi có kiếm mới, phần chuôi cũ còn trong nắm tay bị kiếm mới và ngón tay che.
- **Tay ôm chuôi:** tự nhiên ở mọi frame. Ở att_0_1, f1, f2 cổ tay đè lên chuôi đúng như bản gốc.
- **Không trôi:** ngoài mask giữ nguyên pixel. Vùng ChatGPT căn lệch < 1 px. GIF idle không giật.

## Lượt ChatGPT
- **Đã dùng: 1 lượt** (`g1`: idle f0, attack f0 (= f7), f5, f6). Không phải làm lại lượt nào.
- **Tỉ lệ frame phải sửa (prototype):** 4 / 12 ô duy nhất (33 %) cần ChatGPT, 8 / 12 chỉ xoá bằng script.
- **Ước lượng phần còn lại** (run_start, run, run_stop, skill, hit, die):
  - Có 38 ô mới (chưa tính các ô trùng với idle / attack f0 và ô R1 dùng chung).
  - Khoảng 22 ô có lưỡi đè lên thân (`body_contact` ≥ 0,3): toàn bộ run / run_start / run_stop, hit f1–f2 và các inbetween, die f1–dief_1, skill f0 / f8. Các ô này cần ChatGPT.
  - Khoảng 16 ô chỉ cần xoá bằng script: skill f1–f7 (kiếm giơ trên đầu / ngang), die dief_2–4 (kiếm rơi).
  - 22 ô / 4 ô mỗi lượt ⇒ 6 lượt, cộng khoảng 50 % làm lại ⇒ **8–10 lượt.**
- Các sheet áo Tím / Hoàng Kim (6 sheet) theo Quyết định (2) được vẽ **không kiếm** ngay từ đầu, nên không cần bước xoá này. Chỉ cần cắt ngón tay từ chính sheet đó, rồi soát tay nắm đúng neo (≤ 3 px).

## CONCERNS
- **Chân phải idle f0 / attack f0:** lưỡi cũ che dép và tất, nên phần ChatGPT vẽ lại ở mũi dép hơi mờ, quai dép không sắc bằng chân trái. Chỉ thấy rõ khi phóng to. Nếu art lead muốn sắc, sửa tay một ô này là đủ, vì idle 35 frame đều sinh từ f0.
- **Không mặc vũ khí:** trong nắm tay còn một đoạn chuôi cũ nhỏ màu nâu. Nếu muốn hiện tay không, cần thêm một lượt ChatGPT vẽ nắm tay rỗng, hoặc luôn hiện kiếm mặc định.
- **Cỡ kiếm theo `scale` của B0 (0,65–1,09):** kiếm mới đổi cỡ giữa các frame giống bản vẽ gốc. Nếu art lead muốn kiếm luôn cùng một cỡ, đặt `scale = 1`.
- **Kiếm mới khác dáng kiếm gốc:** kiếm lớp thẳng và mảnh hơn kiếm bản rộng gốc, nên ở idle nhìn gọn hơn bản cũ. Đây là chọn lựa art, không phải lỗi.
- **Phiên fork đã ghi song song** vào thư mục này (khoảng 21:44–21:49). Tất cả file hiện có đã được tạo lại từ script của phiên này, sau khi phiên fork dừng. File của fork đã chuyển sang `gpt/_fork_unused/`. `gpt/g1_out.png` lấy từ kho ảnh Codex. Đã soát: nó khớp với `g1_in.png` (căn lệch < 1 px), dùng được.
- Test tự động không kết luận được hình có đẹp không. Art lead cần xem GIF.
