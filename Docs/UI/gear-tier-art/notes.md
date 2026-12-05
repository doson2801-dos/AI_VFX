# Trang bị 5 phẩm × 3 art + panel nâng cấp: bản xem trước (2026-12-05)

Kế hoạch: `Docs/Design/plan_2026-12-05_todo.md` việc 4 (icon tài nguyên), 5 (phẩm + nâng level), 6 (3 art mỗi phẩm), quyết định 2026-12-05 (vũ khí chỉ Kiếm, phẩm 5 "Hoàng Kim" màu vàng kim). Chỉ là bản xem trước: chưa sửa code / scene / `Assets/`, chưa commit.

- Ảnh gốc ChatGPT: `generated/` · asset đã cắt: `assets/` · mockup: `mockup/` · ảnh tham chiếu: `ref/`
- Dựng lại (từ gốc AI_VFX):
  `I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I Docs/UI/gear-tier-art/tools/make_gear_assets.py` rồi `.../make_gear_mockups.py`
  (mockup dùng lại helper của `Docs/UI/meta-tabs-art/tools/make_mockups.py`, toạ độ khung 540×960, xuất 2x).

## Bảng phẩm
| r | Tên | Chữ trên nền tối | Khung ô | Ngôn ngữ vật liệu |
|---|---|---|---|---|
| 0 | Trắng | `#E8E8F0` | `T_SF_Slot_R0_White` | sắt mộc, vải / gỗ / đá thô, không trang trí, không sáng |
| 1 | Lục | `#6EE07A` | `T_SF_Slot_R1_Green` | đồng thau, điểm xanh lá, hoạ tiết đơn giản (tre, lá) |
| 2 | Lam | `#6FB4FF` | `T_SF_Slot_R2_Blue` | bạc, sapphire, hoạ tiết sóng / mây / trăng, ánh xanh nhẹ ở mép |
| 3 | Tím | `#D58CFF` | `T_SF_Slot_R3_Purple` | thép tối / sơn mài, bạc + thạch anh tím, hoa văn phát sáng tím |
| 4 | Hoàng Kim | `#FFD54A` | **`T_SF_Slot_R4_Gold`** (mới, đổi màu từ `R4_Orange` bằng code) | vàng kim chạm rồng / phượng / mặt trời, hồng ngọc / ngọc trắng, hào quang + lấp lánh |

Giới hạn Lv theo phẩm: 20 / 40 / 60 / 80 / 100.

## Asset (`assets/`)
| Asset | Px | Số lượng | Ghi chú |
|---|---|---|---|
| `T_SF_Gear_Weapon_R{0..4}_{0..2}.png` | 256 | 15 | icon ô: kiếm xoay 45° (mũi lên phải) như icon cũ. Cắt từ `sword_R{r}.png` (trái → phải = art 0..2) |
| `weapon_layer/T_SF_Weapon_R{r}_{a}.png` | 56×246 | 15 | **lớp vũ khí việc 7**: mũi thẳng lên, nền trong, tỉ lệ ô 512 của sheet Kimono B (lưỡi tsuba → mũi = 148 px như kiếm gốc idle f0). Cả 15 cùng canvas, cùng pivot = điểm nắm (28, 180) px = Unity pivot (0.5, 0.2683). Tsuba ở y ≈ 152 (điểm nắm = tsuba + 28,1 px). Số liệu: `weapon_layer/weapon_layer.json` |
| `T_SF_Gear_{Hat,Armor,Boots,Ring,Jade}_R{r}_{a}.png` | 256 | 75 | cắt từ `gear_<Slot>.png` (lưới 5 cột phẩm × 3 hàng art) |
| `T_SF_Icon_Stone.png` / `_64` | 256 / 64 | 2 | Đá nâng cấp: đá xám nứt dung nham cam + mũi tên lên |
| `T_SF_Icon_Recipe.png` / `_64` | 256 / 64 | 2 | Công thức nâng cấp: cuộn giấy, phác kiếm + búa, dây đỏ, dấu sáp |
| `T_SF_Slot_R4_Gold.png` | 128 | 1 | khung ô phẩm Hoàng Kim (thay `R4_Orange`) |

Tất cả Sprite Simple, không 9-slice, không chữ nướng sẵn. Icon đặt trong ô: 74% cạnh ô (kiếm 86% vì mảnh).

Art của từng hàng (giữ cùng ý tưởng qua 5 phẩm, vật liệu tăng dần):
- Kiếm (mỗi phẩm 1 sheet nên 3 art theo chủ đề riêng của phẩm): Trắng thép trơn / thép mẻ dây thừng / gỗ cốt sắt · Lục sống xanh / hamon + tua / tre · Lam dòng nước bạc / sóng / trăng · Tím sấm / quỷ oni / anh đào đêm · Hoàng Kim rồng / phượng / mặt trời
- Mũ: 0 kabuto · 1 nón jingasa · 2 băng trán hachigane
- Áo: 0 áo võ thắt đai · 1 giáp ngực do · 2 áo haori
- Giày: 0 bốt da mũi sắt · 1 dép zori + tất tabi · 2 bốt giáp ống
- Nhẫn: 0 nhẫn đá · 1 nhẫn ấn · 2 nhẫn rồng cuộn
- Ngọc bội: 0 ngọc tròn bi · 1 cá chép · 2 hồ lô

## Cách cắt
- Kiếm: tách 3 cụm alpha theo x. Tsuba = dải hàng rộng nhất ở 55–92% chiều cao. Scale sao cho mũi → tsuba = 148 px, đặt điểm nắm (tsuba + 28,1) vào pivot chung.
- 5 ô còn lại: cụm alpha đặc (> 100) gán vào ô lưới 5×3 theo tâm, gộp bbox mỗi ô, nở 10 px (glow / lấp lánh của Hoàng Kim không làm dính ô), `fit_square` 256 lề 6%.
- `gear_Hat.png` ChatGPT trả "nền trong giả" (nền trắng alpha 150–215, vật alpha ≥ 245): script tự kéo lại alpha (218 → 0, 244 → 255).

## Mockup (`mockup/`)
| File | Nội dung |
|---|---|
| `gear_grid.png` | Sheet tổng: 6 loại × 5 phẩm × 3 art trong khung độ hiếm thật |
| `gear_slots_64.png` | 90 icon ở cỡ ô 64 (khung 540; ảnh 2x) để soát phân phẩm |
| `equip.png`, `compare_equip.png` | Màn Trang bị: ô mặc + túi đủ 5 phẩm, chip số dư Đá / Công thức cạnh "Túi đồ" |
| `equip_detail_upgrade.png`, `compare_equip_detail.png` | DetailSheet (cao 800, y 64) + panel NÂNG CẤP, so với in-game `meta-tabs-art/ingame/equip_detail.png` |
| `equip_detail_upgrade_recipe.png` | Mở từ ô đang mặc (THÁO), Nhẫn Hoàng Kim Lv10: mốc cần Công thức, thiếu |
| `upgrade_states.png` | 5 trạng thái panel: đủ · thiếu Đá · mốc thiếu Công thức · mốc đủ · TỐI ĐA, + quy tắc giá + chip số dư |
| `materials.png` | 2 icon tài nguyên ở 128 / 48 / 24 |
| `weapon_fit_idle.png` | 15 lớp vũ khí đặt theo neo idle f0 (anchor 195.3, 365.3, góc 237.5°) lên frame gốc (kiếm cũ còn bên dưới) |
| `weapon_layer_sheet.png` | 15 lớp vũ khí trên canvas chung: vạch vàng = tsuba, vòng xanh = pivot điểm nắm |

Panel nâng cấp (toạ độ khung 540, trong sheet `(20, 64, 500, 800)`): `PanelInset (40, 428, 460, 316)`: tiêu đề "NÂNG CẤP" + "Lv n / cap" · thanh Lv (vạch mốc 10 màu vàng = mốc cần Công thức; đầy + vàng khi MAX) · xem trước chỉ số chính / phụ Lv → Lv+1 · "Chi phí Lv n → n+1" 2 thẻ (Đá ×need, có x; Công thức ×1 hoặc "cần ở mốc Lv m" mờ) · nút **NÂNG CẤP** (Green, dòng 2 "Lv n+1"; tắt: "Thiếu n [icon]") và **NÂNG ×n** (Gold, nâng liên tiếp tới khi hết đủ, dòng 2 tổng tốn; tắt khi < 2 lần) · MAX: 1 nút Disabled "TỐI ĐA / Lv cap / cap" + "Đổi sang món phẩm cao hơn để lên tiếp". Hàng MẶC / THÁO · BÁN · ĐÓNG giữ, dời xuống y 780. Khối so sánh giảm còn cao 200, khối "Chênh chỉ số" cao 84. Giá theo mặc định Q6: Đá = 1 + floor(Lv/10), 1 Công thức ở mỗi mốc 10.

## Lượt gọi ChatGPT
**11 lần gọi (đợt icon), 11 ảnh, 0 lỗi / 0 làm lại:** `sword_R0..R4.png` (5, dọc 2:3, 3 kiếm mỗi phẩm; R1–R4 lấy sheet trước làm tham chiếu), `gear_Hat/Armor/Boots/Ring/Jade.png` (5, ngang 3:2, lưới 15), `materials.png` (1). Khung vàng, mockup, lớp vũ khí làm bằng code. (Lượt `sword_R1`, `sword_R2`, `sword_R4`, `gear_Armor` không tự chép về `--out`; đã chép từ kho ảnh Codex `~/.codex/generated_images`, giống cơ chế rescue của `tools/gpt_image.py`.)

## Phần chưa xong
- Đủ 90 / 90 icon + 2 icon tài nguyên. Chưa có: nút / nhãn MAX riêng (dùng nút Disabled sẵn có), badge "nâng được" trên tab / ô, bản Hoàng Kim của chấm hiếm.
- Chưa đổi ngôn ngữ / `MetaText` (Cam → Hoàng Kim), chưa nhập vào `Resources/` (việc của ui-programmer sau khi duyệt).

## CONCERNS
- Kiếm Trắng và Lục ở cỡ 64 khá giống (lưỡi thép như nhau); phân biệt chủ yếu nhờ khung + chuôi xanh. Nếu muốn rõ hơn: thêm viền xanh lục lên lưỡi R1 (1 lượt edit).
- Lưỡi kiếm mới hẹp hơn kiếm gốc (~30–48 px rộng so với ~37 px gốc tính cả tsuba, lưỡi gốc bản to hơn): ở `weapon_fit_idle.png` mép kiếm cũ lộ ra bên dưới; sau khi B1 xoá kiếm khỏi sheet thì hết. Tay chưa đè lên chuôi (cần lớp ngón tay B2).
- Hoàng Kim 1 (phượng) có tua dài: canvas lớp vũ khí cao 246 px vì món này; ảnh hưởng không đáng kể (nền trong).
- Kiếm Tím "quỷ" có nét giống chữ Hán (đã yêu cầu không đọc được); nên soát lại cho chắc không thành chữ có nghĩa.
- Màu chữ Hoàng Kim `#FFD54A` gần màu tiêu đề `#FFDE78`; tên món luôn kèm chấm ●●●●● và khung vàng nên vẫn phân biệt được.
- Mở sheet từ ô đang mặc thì cột "ĐANG MẶC" trống (giữ bố cục hiện có). Có thể gộp thành 1 cột để panel nâng cấp rộng rãi hơn — chờ ux-designer.
- Mockup dùng Arial; font in-game có thể làm "NÂNG TỐI ĐA" / "tốn 33 [đá] 1 [cuộn]" dài hơn trên nút 214.
- Các sheet được vẽ qua 11 lượt riêng: style khá đồng bộ, nhưng nhìn kỹ độ dày viền kiếm (sheet dọc) mảnh hơn icon 5 ô kia một chút.

---

# Bổ sung: nhân vật mặc Áo + cầm kiếm theo phẩm (bản xem trước, 2026-12-05)

Script: `tools/make_hero_tiers.py` (chạy sau `make_gear_assets.py`). Frame dùng: idle f0, attack f2 (`attack/3`), run pass_a (`run/2`); neo / góc / scale / lật lấy từ `kimono-b-layers/anchors/kb_sword_anchors.csv`.

| File | Nội dung |
|---|---|
| `mockup/hero_tiers.png` | 5 cột phẩm × 3 hàng idle / attack / run. Phương án (f): áo chỉ đổi màu + glow, kiếm phẩm tương ứng (art: Trắng 0, Lục 1, Lam 0, Tím 2, Hoàng Kim 0) |
| `mockup/hero_tiers_equip.png` | 5 màn Trang bị (mỗi phẩm một màn): nhân vật trên bệ, 6 ô mặc đồ cùng phẩm |
| `mockup/hero_tiers_equip_R4.png` | màn Hoàng Kim ở cỡ đầy đủ 1080×1920 |
| `mockup/hero_armor_AB.png` | So sánh Tím / Hoàng Kim: A chỉ đổi màu với B đổi kiểu (giáp vai + giáp ngực, ChatGPT edit) |
| `mockup/hero_layers/kb_<anim>_<i>_R<r>.png` | 15 frame 512 đã ghép (để xem / soát) |
| `generated/hero_armor_R3.png`, `hero_armor_R4.png` | ảnh gốc phương án B (1254², sửa từ frame A) |

Cách làm (phương án A, toàn bằng code):
- **Mask áo**: pixel có V 18..110, S < 110, alpha > 100, giữ cụm liên thông ≥ 250 px. Kết quả: lấy được áo + hakama, nhưng bỏ qua tóc (đỏ đậm, S cao), da, đai trắng, bao tay da và nét đen (V < 18).
- **Đổi màu**: map độ sáng gốc (18..75) sang dải bóng → sáng của từng phẩm, nên giữ nguyên nét đen và bóng. Trắng `#5C5862 → #EEE8D8` (ngà / xám) · Lục `#0E3422 → #68BE6E` · Lam `#0E204E → #609CEC` · Tím `#261042 → #A868E2` · Hoàng Kim `#121016 → #4A3E36` (đen) + viền vàng `#FFCE54` ở mép ngoài + glow vàng. Tím thêm viền tím nhạt + glow tím nhẹ.
- **Kiếm (BẢN TẠM trước B1/B2)**: đặt kiếm chuẩn `ref_sword_straight.png` theo neo (dài hơn 12%, nở 7 px) để làm mask. Xoá phần không phải da, vá bằng `cv2.inpaint` Telea. Đặt `weapon_layer` mới theo neo. Ngón tay (da trong bán kính 22 px quanh neo) cắt từ frame gốc, đặt lên trên kiếm.

Lượt ChatGPT phần này: **2** (`hero_armor_R3`, `hero_armor_R4`, edit 1 lần, không làm lại). **Tổng cả đợt: 13.**

## CONCERNS (phần nhân vật)
- Vá kiếm là tạm: ở idle, chỗ mũi kiếm gốc đè lên tất / hakama còn vết nhoè be nhỏ giữa hai chân. Bước B1 (ChatGPT xoá kiếm theo dải frame) mới sạch.
- Hoàng Kim kiểu A gần giống áo đen mặc định hiện tại, chỉ khác viền vàng mảnh + glow. Viền vàng bị nét đen ăn nên ở cỡ in-game gần như không thấy. Muốn Hoàng Kim nổi bật thì nên chọn B hoặc thêm hoạ tiết vẽ tay.
- Đổi màu theo mask toàn thân nên kimono và hakama cùng một màu, ngoài ra huy hiệu lửa đỏ trên tay áo vẫn giữ. Nếu muốn áo / quần hai tông thì cần tách mask theo đường đai (làm được bằng code, 0 lượt).
- Phương án B đẹp hơn rõ, nhưng mỗi phẩm × mỗi dáng phải vẽ lại cả sheet. Theo kế hoạch Q14, khoảng 22 lượt / dáng áo cho đủ ~58 dáng, và ChatGPT có thể lệch nét / tỉ lệ giữa các frame (ảnh B đã tự vẽ lại cả mặt, tóc). Chỉ đáng làm cho vài áo Hoàng Kim.
- Glow là ánh vàng / tím phủ quanh toàn bộ hình (kể cả tóc). Trong game nên làm bằng shader / sprite glow riêng, không nướng vào sheet.
- Kiếm Hoàng Kim có tua và chắn lớn nên ở idle trông to hơn kiếm gốc; scale theo `scale` của json, chưa kẹp.

---

# Bổ sung 2: 3 bộ trang bị (phương án B, áo đổi kiểu), 2026-12-05

Art lead chọn phương án B. Có 3 bộ (3 hệ phong cách), khớp với 3 art mỗi phẩm.

**File:** `mockup/hero_sets_ABC.png`: 3 bộ × 2 phẩm (Tím, Hoàng Kim), mỗi ô có kèm icon Áo / Mũ / Giày / Kiếm của bộ. Dựng lại bằng `tools/make_hero_sets.py`.
**Ảnh gốc:**
- Võ Sĩ Đạo: `generated/hero_armor_R3.png`, `hero_armor_R4.png` (lượt trước).
- Lãng Khách: `generated/hero_set_ronin_R3.png`, `hero_set_ronin_R4.png`. Ngoài ra `hero_set_ronin_R3_v2.png` là bản phụ do tôi gọi nhầm, xem dưới.
- Ẩn Ảnh: `generated/hero_set_shinobi_R3.png`, `hero_set_shinobi_R4.png`.

Tất cả đều sửa (edit) từ frame idle f0 của phương án A cùng phẩm (`mockup/hero_layers/kb_idle_0_R{3,4}.png`), nên giữ được dáng, gốc chân và kiếm.

## Định nghĩa 3 bộ
| Bộ | Hệ | Ngôn ngữ hình | Icon hiện có khớp (art index) | Kiếm đề xuất (R3 / R4) |
|---|---|---|---|---|
| **Võ Sĩ Đạo** | samurai, nặng, phòng thủ | giáp vai + giáp ngực, dây buộc, kabuto, bốt giáp ống; khối vuông, nhiều lớp | Áo 1 (giáp do) · Mũ 0 (kabuto) · Giày 2 (bốt giáp) | quỷ oni (R3_1) / rồng (R4_0) |
| **Lãng Khách** | ronin du hành, cân bằng | haori dài tay rộng mở vạt, dây haori, nón lá jingasa đeo lưng, dép zori + tabi; dáng rủ, mềm | Áo 2 (haori) · Mũ 1 (jingasa) · Giày 1 (zori) | anh đào đêm (R3_2) / phượng (R4_1) |
| **Ẩn Ảnh** | shinobi, nhẹ, nhanh | áo ngắn không tay + lưới, bao tay, khăn choàng dài bay, băng trán hachigane, quấn ống chân; dáng gọn, nét chéo | Áo 0 (áo võ: **chưa khớp**) · Mũ 2 (băng trán) · Giày 0 (bốt da: **chưa khớp**) | sấm (R3_0) / mặt trời (R4_2) |

Màu theo phẩm, dùng chung cho cả 3 bộ (như icon):
- Trắng: vải mộc, sắt xám.
- Lục: xanh lá + đồng thau.
- Lam: chàm / xanh + bạc.
- Tím: sơn mài tím than + bạc, hoa văn tím phát sáng (sấm / anh đào), glow tím nhẹ.
- Hoàng Kim: đen + vàng kim (Võ Sĩ Đạo, Ẩn Ảnh) hoặc trắng + vàng kim (Lãng Khách), điểm đỏ thẫm / hồng ngọc, glow vàng + lấp lánh.

**Đề xuất chỉnh icon (sau khi art lead chốt):**
1. Đánh lại số art cho trùng bộ (0 = Võ Sĩ Đạo, 1 = Lãng Khách, 2 = Ẩn Ảnh): chỉ đổi tên file, 0 lượt. Hiện tại art của Áo / Mũ / Giày lệch nhau như bảng trên.
2. Vẽ lại hàng Áo và Giày của Ẩn Ảnh (áo shinobi ngắn + khăn, giày tabi bốt / quấn ống) cho 5 phẩm: 2 lượt (1 sheet 5 phẩm mỗi loại).
3. Kiếm vẽ theo phẩm, không theo bộ. Gán kiếm cho bộ như cột "Kiếm đề xuất", hoặc vẽ lại 3 sheet kiếm theo bộ: 5 lượt.
4. Nhẫn / Ngọc bội không cần theo bộ.

## Ước lượng lượt để làm đủ frame áo (theo Q14 ≈ 22 lượt / dáng áo cho ~58 dáng vẽ tay)
| Phạm vi | Số dáng áo | Lượt |
|---|---|---|
| Đổi kiểu đủ 3 bộ × 5 phẩm | 15 | ≈ 330 |
| Đổi kiểu chỉ Tím + Hoàng Kim (3 bộ × 2); Trắng / Lục / Lam dùng phương án A (đổi màu, 0 lượt) | 6 | ≈ 130 |
| Mỗi bộ 1 dáng áo đổi kiểu (vẽ ở phẩm Tím); Hoàng Kim = cùng dáng, đổi màu + glow bằng code; phẩm thấp dùng A | 3 | ≈ 66 |
| Như trên nhưng chỉ vẽ lại anim hay thấy (idle + run + attack ≈ 30 dáng); hit / die / skill dùng A | 3 | ≈ 35 |

**Gợi ý giảm chi phí:**
- Phẩm thấp (Trắng / Lục / Lam) dùng A: đổi màu cùng dáng kimono gốc, 0 lượt.
- Mỗi bộ chỉ cần 1 dáng áo. Phẩm Tím và Hoàng Kim khác nhau bằng mask màu + glow + hoạ tiết code, nên cần vẽ dáng với mask tách vùng (vải / kim loại / viền).
- Vẽ theo dải 4 frame mỗi lượt (như B1), dùng idle f0 đã duyệt làm tham chiếu khoá mặt / tóc.
- Idle sinh lại bằng script từ 1 dáng (như `make_idle_breath.py`).
- Làm Võ Sĩ Đạo trước, đo tỉ lệ lỗi rồi mới chạy 2 bộ còn lại.
- Phương án dài hạn: tách áo thành lớp riêng (giáp vai, khăn, haori là sprite gắn xương / neo như kiếm). Như vậy mỗi bộ chỉ cần ~3–6 mảnh × số góc, nhưng phải đo neo vai / cổ như kiếm (nhiều code hơn, ít lượt hơn).

## Lượt ChatGPT lượt này
**6 lần gọi, ra 5 ảnh:**
- 4 ảnh như kế hoạch (`ronin_R3`, `ronin_R4`, `shinobi_R3`, `shinobi_R4`).
- `shinobi_R4` lần đầu Codex không tạo ảnh. Đã thử lại 1 lần và thành công.
- **1 lượt thừa do lỗi script của tôi**: chạy lại nhầm `ronin_R3`. Ảnh đó lưu thành `hero_set_ronin_R3_v2.png` (bản phụ, dùng được).

**Tổng cả đợt: 19 lần gọi** (icon 11 + áo B 2 + bộ 6).

## CONCERNS (3 bộ)
- ChatGPT vẽ lại cả nhân vật: mặt, tóc, tỉ lệ gần giống nhưng không trùng pixel với sheet gốc. Lãng Khách Hoàng Kim có haori xoè rộng hơn hẳn thân, vượt khung 512 khi chạy / chém. Có thể cần thu gọn.
- `shinobi_R4`: Codex báo "đã đổi vị trí kiếm và chân". Nhìn bằng mắt thì lệch ít, nhưng phải đo lại trước khi dùng làm mẫu frame. Trên ngực có hình rồng nhỏ trông giống chữ "S / $", nên vẽ lại hoặc xoá.
- Ẩn Ảnh có băng trán và Lãng Khách có nón đeo lưng, vốn là món của ô Mũ. Khi không mặc Mũ, hai thứ này phải ẩn được, nên phải là lớp riêng, không vẽ chung vào áo.
- Icon Áo / Giày của Ẩn Ảnh chưa khớp hình mặc; số art của 3 ô đang lệch nhau (xem đề xuất).
- Các ảnh B đang có glow nướng sẵn; trong game nên dùng glow bằng shader.

---

# Nhập vào game (đợt D, 2026-12-05, unity-programmer)

- Icon: `Assets/SlotFive/Resources/SlotFive/Meta/Gear/T_SF_Gear_<Slot>_R<r>_<a>.png` (90 file), `a` = **bộ** (0 Võ Sĩ Đạo, 1 Lãng Khách, 2 Ẩn Ảnh). Icon Đá / Công thức (`_64` dùng trong chữ và chip) + `T_SF_Slot_R4_Gold` ở `Resources/SlotFive/Meta/`. Import: `Editor/ForestArtImport.cs` (Sprite, không mipmap, max 256).
- Bảng ánh xạ (file trong game ← file trong `assets/`, theo "Bổ sung 2"):

| Ô | Bộ 0 Võ Sĩ Đạo | Bộ 1 Lãng Khách | Bộ 2 Ẩn Ảnh |
|---|---|---|---|
| Áo (Armor) | ← art 1 (giáp do) | ← art 2 (haori) | ← art 0 (áo võ, chưa khớp bộ) |
| Mũ (Hat) | ← art 0 (kabuto) | ← art 1 (jingasa) | ← art 2 (băng trán) |
| Giày (Boots) | ← art 2 (bốt giáp) | ← art 1 (zori) | ← art 0 (bốt da, chưa khớp bộ) |
| Kiếm R3 (Tím) | ← R3_1 (quỷ oni) | ← R3_2 (anh đào đêm) | ← R3_0 (sấm) |
| Kiếm R4 (Hoàng Kim) | ← R4_0 (rồng) | ← R4_1 (phượng) | ← R4_2 (mặt trời) |
| Kiếm R0–R2, Nhẫn, Ngọc bội | giữ số | giữ số | giữ số |

- Panel NÂNG CẤP: `MetaEquip/DetailSheet/Upgrade` (Hierarchy, `SlotFiveGame.GearTier.cs`), sheet dời lên `(20, 64, 500, 800)` theo mockup. Ảnh trong game: `ingame/` (`vi_*`, `en_*`, `states_vi.png`, `states_en.png`, `compare_detail_upgrade.png`, `compare_equip.png`).

---

# Quyết định art lead 2026-12-05: KHÔNG hào quang / glow
- Không vẽ hào quang / glow / hiệu ứng sáng quanh nhân vật cho phẩm Tím và Hoàng Kim. Áp dụng cho nhân vật mặc áo, demo idle + attack 3 bộ và mọi sheet sau.
- Prompt ChatGPT từ nay phải ghi rõ: **"no aura, no glow, no light effects around the character"**.
- Ảnh trả về vẫn có glow thì làm sạch bằng `dehalo()` trong `tools/make_hero_tiers.py`. Hàm này loang từ nền trong vào qua các pixel "mịn" (gradient nhỏ, không phải nét đen), dừng ở nét viền đen của nhân vật, rồi bỏ các cụm lấp lánh nhỏ. Không sạch thì vẽ lại.
- Đã áp: `make_hero_tiers.py` (tắt `GLOW`, kiếm đi qua `dehalo`), `make_hero_sets.py` (ảnh B qua `dehalo`), `make_set_anim.py` (frame + kiếm qua `dehalo`). Đã dựng lại `mockup/hero_tiers.png`, `hero_tiers_equip*.png`, `hero_sets_ABC.png`.
- Vẫn còn: vài mảng sáng nhỏ sát kiếm / chân ở bản Hoàng Kim của `hero_sets_ABC.png`. Kiếm R3 / R4 trong `assets/weapon_layer/` và icon gốc vẫn có ánh sáng nhẹ: lớp vũ khí cho game nên chạy `dehalo` khi xuất (chưa ghi đè asset).
- Theo "Quyết định 2026-12-05 (3)" trong plan: không có lớp mũ. Võ Sĩ Đạo / Lãng Khách không vẽ kabuto / nón, đầu giữ như sheet gốc. Ẩn Ảnh vẽ băng trán kèm trong sheet áo. Ảnh tĩnh `hero_sets_ABC.png` vẫn là bản cũ (Lãng Khách còn nón đeo lưng), nhãn đã ghi "BỎ".

# Demo động 3 bộ (`sets_anim/`): DỪNG vì trùng phiên khác
- Lúc 21:44–21:51 có **một phiên Claude khác** (scratchpad `01c42dad-…`) chạy cùng việc này, ghi vào cùng `sets_anim/generated/<bộ>_G<n>.png`. Nó còn sửa `tools/make_set_anim.py` (lớp tay: thêm lõi r 13 px) và lúc 21:51 vẫn đang gọi ChatGPT (`ronin_G1`). Hai phiên ghi đè file của nhau.
- File của **tôi**: `input/strip_G0..2.png` (2×2 ô 512, kiếm gốc xoá tạm), `generated/samurai_G0.png`, `generated/ronin_G2.png` (nếu lượt cuối chép về).
  Các lượt khác của tôi bị chặn chép vì file đã có: samurai_G1, samurai_G2 nằm trong kho Codex `01a246ac-e611…`, `01a246ad-f26a…`.
  `samurai_G1.png`, `samurai_G2.png`, `ronin_G0.png`, `ronin_G1.png` trong thư mục là **của phiên kia**.
- Tôi đã dừng chuỗi của mình, chưa chạy 3 lượt Ẩn Ảnh. Prompt Ẩn Ảnh cũ ghi "không băng trán", trái quyết định (3), nên đằng nào cũng không dùng được.
- Lượt ChatGPT của tôi cho demo động: **6 ra ảnh** (samurai G0–G2, ronin G0–G2). Thêm 2 lượt shinobi (G0, G1, prompt cũ) bị chính tôi huỷ giữa chừng, không ra ảnh, có thể vẫn tính quota. `ronin_G2.png` (21:51:50) là của tôi. Chưa dựng GIF.
- **Tổng lượt ChatGPT của tôi cả ngày: 25 ra ảnh + 2 huỷ** (icon 11 + áo B 2 + bộ tĩnh 6 + demo động 6).

# Demo động 3 bộ, phẩm Tím (`sets_anim/`): ĐÃ XONG (2026-12-05, 22:00)
Chạy lại: `I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I Docs/UI/gear-tier-art/tools/make_set_anim.py build` (prep đã chạy, khoảng 2 phút).

| File | Nội dung |
|---|---|
| `sets_anim/gif/<bộ>_idle.gif` | idle 3,2 s: thở bằng warp `make_idle_breath.warp` từ frame f0 mới vẽ (không vẽ thêm), kiếm theo neo |
| `sets_anim/gif/<bộ>_attack.gif` | attack 11 frame, đúng `duration_ms` của `kb_attack.json` (tổng 740 ms) |
| `sets_anim/gif/<bộ>_idle_attack.gif` | idle 1,6 s → attack → idle 1,6 s |
| `sets_anim/gif/sets_compare_idle_attack.gif` | kimono gốc + Võ Sĩ Đạo + Lãng Khách + Ẩn Ảnh, chạy cùng nhịp |
| `sets_anim/contact/<bộ>_attack_contact.png` | hàng trên là frame gốc, hàng dưới là frame mới + kiếm Tím |
| `sets_anim/frames/<bộ>_attack_NN.png` | 11 frame 512 đã ghép (gốc chân 236, 476) |
| `sets_anim/report.json` | mỗi frame: strip nguồn, scale + dịch chung của strip, dịch riêng của frame, sai số căn, độ lệch tay so với `hand_px` gốc |
| `sets_anim/input/strip_G0..2.png` | đầu vào 2×2 (kiếm gốc xoá TẠM bằng inpaint). Thay bằng sheet B1 sạch khi agent kia xong |
| `sets_anim/candidates/` | mọi bản strip đã có (`_me` của tôi, `_fork` của phiên kia), để so |

Bộ / kiếm: Võ Sĩ Đạo + kiếm R3_1 (oni), Lãng Khách + R3_2 (anh đào), Ẩn Ảnh + R3_0 (sấm).
Strip dùng: Võ Sĩ Đạo và Lãng Khách lấy 3 strip `_me`, mỗi bộ một tác giả để áo đồng nhất. Bản fork của Lãng Khách thiếu đai trắng và co giãn khác. Ẩn Ảnh lấy 3 strip do vòng lặp còn sót của phiên fork vẽ: prompt có băng trán, không mũ / nón, đúng QĐ (3).

Cách ghép: ChatGPT co giãn / lệch CẢ sheet, nên mỗi strip tìm một scale + dịch chung (scale 0.86–1.08, dịch ±48 px) bằng vùng không đổi (tóc / da / dép). Sau đó mỗi frame tinh ±6 px. Lớp tay đè chuôi cắt từ chính frame của bộ (da r 22 + lõi r 13 quanh neo). Glow: `dehalo(iters=3)`, chỉ bóc 3 px mép, vì bóc sâu sẽ thủng tóc.

## Số liệu
- **Lượt ChatGPT:**
  - Võ Sĩ Đạo 3, Lãng Khách 3 (của tôi).
  - Ẩn Ảnh 3 (vòng lặp sót của fork, chạy sau khi fork báo dừng).
  - Ngoài ra: 2 lượt Ẩn Ảnh tôi huỷ (prompt cũ), và 5 lượt trùng của fork cho Võ Sĩ Đạo / Lãng Khách (lưu trong `candidates/`, không dùng).
  - Theo bộ: **3 lượt / bộ / 11 frame attack (gồm f0 = idle)**.
- **Độ lệch tay** (tâm da gần neo so với `hand_px` gốc, yêu cầu ≤ 3 px):
  | Bộ | ≤ 3 px | 3–8 px | > 8 px | trung vị |
  |---|---|---|---|---|
  | Võ Sĩ Đạo | 0 | 8 | 3 | 6,5 |
  | Lãng Khách | 2 | 7 | 2 | 4,9 |
  | Ẩn Ảnh | 1 | 2 | 8 | 10,8 |
  ⇒ **30 / 33 frame không đạt ≤ 3 px**, 13 / 33 lệch > 8 px. Nhìn GIF, chuôi kiếm vẫn nằm trong nắm tay ở đa số frame vì lớp tay lấy từ frame mới, nhưng chưa đạt chuẩn để lắp game.
- **Đồng nhất:** trong cùng strip, áo / tóc / mặt khá đồng nhất. Giữa các strip có khác nhỏ ở chi tiết giáp, đai, tua, và hơi nhảy khi chuyển từ f2 sang att_2_3 hay từ att_4_5 sang f5 (khác lượt). Mặt và tóc giữ gần gốc. Ẩn Ảnh: khăn choàng đổi hình giữa các frame (không vẽ theo đường bay liên tục).
- **Ước lượng 8 anim / sheet:** 92 frame json, 66 ô duy nhất, idle sinh bằng script. Còn khoảng 60 ô, tức 15–16 lượt (dải 4). Cộng sửa lệch tay / khác chi tiết khoảng 40–50 % ⇒ **≈ 22–24 lượt / sheet**, khớp Q14.
  6 sheet (3 bộ × Tím / Hoàng Kim) ≈ **130–145 lượt**. Nếu Hoàng Kim chỉ đổi màu từ sheet Tím cùng bộ: ≈ 65–72.

## CONCERNS (demo động)
- Neo tay chưa đạt ≤ 3 px. Cần thêm bước tự sửa: dịch / warp nhỏ vùng cẳng tay + nắm tay về `hand_px`, hoặc ghi neo riêng theo bộ. Nếu vẽ lại thì phải đưa vào prompt vị trí nắm tay có đánh dấu.
- Đầu vào là sheet xoá kiếm tạm: vết nhoè quanh tay có thể làm ChatGPT vẽ nắm tay lệch. Chạy lại khi B1 sạch xong.
- Ẩn Ảnh do vòng lặp sót của phiên fork vẽ, prompt không có câu "no aura, no glow". Tôi không thấy hào quang, nhưng hoạ tiết sét trên áo vẫn sáng (đây là hoa văn vải, không phải glow quanh nhân vật).
- Strip khác lượt thì scale / vị trí khác nhau. Đã căn, nhưng còn rung 1–2 px ở chỗ chuyển strip.

# Giật trong demo 3 bộ: đo và sửa bằng script (v2, 2026-12-05)
Script: `tools/fix_set_jitter.py` (chạy khoảng 4 phút, 0 lượt ChatGPT). Kết quả nằm trong `sets_anim/`:
- `jitter_report.json`: lệch từng mốc theo từng frame, trước và sau sửa, kèm ghi chú chữ.
- `compare/<bộ>_frame_table.png`: mỗi frame một hàng: gốc | mới trước | onion trước | mới sau | onion sau | ghi chú. Đỏ = gốc, xanh = mới, trắng = trùng. Gồm 11 frame attack + 4 frame idle (f0, b03, b12, blink1_closed).
- `gif_v2/<bộ>_zoom_compare.gif`: 3 ô phóng to vùng thân (gốc | mới trước | mới sau), vạch đỏ là gốc chân y 476.
- `gif_v2/<bộ>_{idle,attack,idle_attack}.gif` và `gif_v2/sets_compare_idle_attack.gif` (gốc + 3 bộ).
- `frames_v2/`: 33 frame đã sửa, chưa gắn kiếm.

## Nguồn giật (đo + xem bằng mắt từng frame)
1. **Lệch / co giãn cả frame:** mỗi lượt ChatGPT đặt nhân vật lệch 3–17 px và co giãn khác nhau. Ẩn Ảnh strip G0 to hơn gốc khoảng 8–10 %. Khi chuyển strip (f2 → att_2_3, att_4_5 → f5) cả người nhảy.
2. **Đầu / tóc / mặt vẽ lại mỗi frame:** đầu lệch tới 8–13 px, dáng tóc và mặt khác nhau giữa các frame. Đây là nguồn rung dễ thấy nhất.
3. **Chân trôi:** dép lệch 7–23 px (Võ Sĩ Đạo), tới 37 px (Ẩn Ảnh, chân trái ở att_0_1). Độ rộng bước chân vẽ khác gốc (f4, att_2_3).
4. **Tay / dáng tay khác gốc:** f1 (attack 2) ở cả 3 bộ, tay vươn sau ngắn hơn gốc. Ẩn Ảnh f4, tay sau lệch khoảng 23 px.
5. **Áo đổi hình giữa frame:** tua / đai Võ Sĩ Đạo khác nhau giữa 3 strip; đai Lãng Khách thấp hơn gốc 11–14 px (cố định, ít giật). **Khăn choàng Ẩn Ảnh đổi dáng, độ dài, hướng bay ở mọi frame**, là nguồn giật lớn nhất còn lại của bộ này.
6. Idle: warp thở không gây giật (delta khớp gốc). Nhưng f0 lệch thì cả idle lệch theo, nên có cú nhảy ở chỗ idle ↔ attack.

## Cách sửa (script)
- Đăng ký mỗi frame mới vào frame gốc bằng similarity (dịch + scale 0,82–1,15 + xoay ±6°) tính từ **tâm đầu** (Ẩn Ảnh dùng mặt, dưới băng trán) và **trung điểm 2 dép**. Gốc chân khớp tuyệt đối.
- **Dán lại đầu / tóc / mặt bằng pixel sheet gốc** cho cả 3 bộ (theo QĐ 3). Tóc mới thò ra ngoài bóng gốc thì xoá. Ẩn Ảnh giữ băng trán vẽ mới, đè lại lên đầu gốc. Idle lấy đầu từ từng frame idle gốc, nên có cả chớp mắt.
- Kéo nắm tay về `hand_px` gốc (tối đa 10 px) và kéo từng dép về đúng chỗ (tối đa 14 px) bằng trường dịch chuyển cục bộ.
- Glow: chỉ bóc 3 px mép (`dehalo(iters=3)`).

## Số đo trước → sau
Attack, đơn vị px. "Lệch" = so với frame gốc cùng chỉ số; "giật" = |Δ frame→frame mới − Δ gốc|, ghi max / trung bình.
| Bộ | Đầu: giật max / tb | Dép trái: giật max / tb | Dép phải: giật max / tb | Tay: lệch max, số frame ≤ 3 px |
|---|---|---|---|---|
| Võ Sĩ Đạo | 10,2 / 4,6 → **0 / 0** | 20,6 / 13,0 → **4,5 / 1,0** | 20,6 / 13,2 → **3,0 / 1,1** | 20,6 → 5,8; **9 / 11** (f1 không tìm thấy tay, att_2_3 lệch 6) |
| Lãng Khách | 8,0 / 2,7 → **0 / 0** | 14,0 / 4,3 → **1,0 / 0,5** | 6,4 / 1,9 → **2,0 / 0,5** | 10,3 → 15,3; **10 / 11** (f1 lệch 15) |
| Ẩn Ảnh | 8,1 / 5,4 → **0 / 0** | 37,6 / 14,3 → **3,0 / 1,2** | 20,0 / 10,5 → **2,2 / 1,0** | → 22,8; **6 / 11** (f1, f2 không thấy tay; f4 23; f1 6; f5 4) |

Idle (35 frame): đầu và mặt 0. Dép giật 0, nhưng còn lệch tĩnh 3–6 px ở dép phải (không giật, chỉ lệch so với gốc).
Mục tiêu "Δ mốc ≈ gốc ±1 px": **đạt ở đầu / mặt (0)**. Dép đạt ở trung bình (0,5–1,2), max còn 2–4,5 px. **Tay chưa đạt** ở các frame có dáng tay khác gốc.
(Mốc "đai" không dùng để đánh giá: đai mỗi bộ vẽ chỗ khác nhau theo thiết kế.)

## Frame vẫn cần vẽ lại (CHƯA gọi, chờ art lead duyệt)
| Bộ | Frame | Lý do |
|---|---|---|
| Võ Sĩ Đạo | attack 2 `f1` | tay vươn sau ngắn, không có nắm tay ở neo |
| Võ Sĩ Đạo | attack 4 `att_2_3` | tay lệch 6 px; tua giáp khác strip trước |
| Lãng Khách | attack 2 `f1` | tay lệch 15 px (dáng tay khác) |
| Ẩn Ảnh | cả 11 frame (3 strip) | khăn choàng đổi hình mọi frame; f1 / f2 mất nắm tay; f4 tay lệch 23 px; vài mảnh băng trán thừa trên đầu ở f1 / f2 |

Cách prompt đề xuất (khoảng 6 lượt: Võ Sĩ Đạo 1–2, Lãng Khách 1, Ẩn Ảnh 3):
- **edit-target = frame GỐC đã xoá kiếm** (bản B1 sạch khi xong), 1 frame / lượt cho frame lẻ, hoặc dải 4 frame cho Ẩn Ảnh.
- **Tham chiếu:** (1) frame trước đó của chính bộ đã sửa (v2) để giữ liên tục áo; (2) ảnh thiết kế bộ.
- Câu khoá dáng: "Keep the exact silhouette, pose, arm and leg positions of the input frame; draw the clothing only inside / tightly around the input body silhouette; do not lengthen sleeves, sash or scarf beyond the input outline; head, hair and face unchanged; no aura, no glow, no light effects around the character."
- Đánh dấu nắm tay: vẽ chấm xanh nhỏ tại `hand_px` trên ảnh vào, kèm câu "the closed fist is centered on the small green dot; remove the dot".
- Ẩn Ảnh: cố định khăn bằng chữ ("short scarf, both tails hanging down behind the left shoulder, same length in every frame"). Hoặc **tách khăn thành lớp riêng** gắn neo cổ, khỏi phải vẽ khăn theo frame.

## CONCERNS
- Dán đầu gốc che hết khác biệt của tóc / mặt, đúng QĐ (3). Nhưng chỗ nối cổ / cổ áo đôi khi lệch màu 1–2 px.
- Băng trán Ẩn Ảnh được tách bằng màu, còn vài mảnh thừa nhỏ phía trên đầu ở f1 / f2.
- Kéo tay / dép bằng trường dịch chuyển có thể làm cong nhẹ cẳng tay / ống quần (bán kính 34–38 px).
- Tay chưa đạt ≤ 3 px ở các frame dáng khác: cần vẽ lại, script không sửa được.
- Đầu vào vẫn là sheet xoá kiếm tạm. Khi có B1 sạch nên chạy lại `prep` → vẽ → `build` → `fix_set_jitter.py`.

# v3: vẽ lại frame lỗi (art lead duyệt, 2026-12-06)
- **Đầu vào:** thân đã xoá kiếm của B1 (`Docs/UI/kimono-b-layers/prototype/layers/attack/body_*.png`, chỉ đọc; sạch hơn bản tạm), thêm chấm xanh lá ở `hand_px`. Script `tools/redraw_v3.py` → `sets_anim/input_v3/`.
- **Lượt ChatGPT: 7.** Gồm 6 lượt theo kế hoạch và 1 lượt sửa:
  - `redraw/samurai_attack_02.png`, `redraw/samurai_attack_04.png`, `redraw/ronin_attack_02.png`: 1 frame / lượt. Tham chiếu là frame trước đã sửa (v2) + ảnh thiết kế.
  - `candidates/shinobi_G{0,1,2}_v3.png`: 3 strip, khăn mô tả cố định (ngắn, 2 đuôi, cùng dáng mọi frame), có băng trán.
  - 1 lượt sửa `shinobi_G1_v3b_unused.png`, có thêm chấm xanh dương ở dép: kết quả **kém hơn** bản v3 nên không dùng.
  - Còn dư 1 lượt sửa, chưa dùng.
- ChatGPT phóng to khi edit frame đơn. `make_set_anim.cut` giờ tìm scale 0,60–1,10 + dịch cho frame vẽ lại và xoá chấm đánh dấu. Mọi phép đo dùng thân B1 làm gốc.
- Dựng lại: `SETS_VER=v3 python -I Docs/UI/gear-tier-art/tools/fix_set_jitter.py`. Kết quả ở `sets_anim/gif_v3/`, `compare_v3/`, `frames_v3/`, `jitter_report_v3.json`.

## Số đo attack: thô (trước script) → v2 → v3
| Bộ | Đầu: giật max / tb | Dép: giật max / tb (trái; phải) | Tay ≤ 3 px |
|---|---|---|---|
| Võ Sĩ Đạo | 9,8 / 3,9 → 0 → **0 / 0** | v2 4,5 / 1,0; 3,0 / 1,1 → **4,5 / 1,0; 3,2 / 1,2** | 9 / 11 → **10 / 10**, lệch max 1 px |
| Lãng Khách | 6,4 / 2,7 → 0 → **0 / 0** | v2 1,0 / 0,5; 2,0 / 0,5 → **2,0 / 0,8; 1,0 / 0,4** | 10 / 11 → **10 / 10**, max 1 px |
| Ẩn Ảnh | 13,6 / 4,8 → 0 → **0 / 0** | v2 3,0 / 1,2; 2,2 / 1,0 → **9,2 / 2,2; 2,2 / 0,9** | 6 / 11 → **10 / 10**, max 2 px |

(Tay đo được 10 / 11 frame: ở f4 thân B1 không có da quanh `hand_px` vì ngón tay là lớp riêng. Xem bằng mắt thì f4 cả 3 bộ đều khớp.)
Idle: đầu / mặt 0, dép giật 0, lệch tĩnh ≤ 1 px.

## Còn lỗi
- **Ẩn Ảnh att_2_3 và f3:** chân sau (bước dài) vẽ ngắn hơn gốc. Dép trái lệch 9 px ở att_2_3, dép phải ở att_2_3 và dép trái ở f3 lệch > 20 px nên không đo được. Lượt sửa có chấm dép còn tệ hơn. Đề xuất: tách ống chân / dép, dùng lại pixel chân của bản B1 gốc (quần Ẩn Ảnh chỉ khác màu), hoặc vẽ lại từng frame một với tham chiếu frame trước. Cần thêm 1–2 lượt nếu art lead đồng ý.
- **Võ Sĩ Đạo f4:** dép lệch 3–4 px (giật max 4,5).
- Mốc "đai" vẫn lệch lớn theo thiết kế (đai / tua của áo khác gốc), không phải giật vị trí.

## v3 sửa chân bằng script (0 lượt, 2026-12-06)
- Ẩn Ảnh att_2_3 và f3: chân sau (vùng dưới đai, phía trái) thay bằng pixel thân B1. Màu quần đổi theo màu quần chân trước của bản mới, viền mềm 2 px. Dép kéo về đúng chỗ 2 vòng cho mọi frame.
- Dép (lệch so gốc, px), trước → sau:
  - Võ Sĩ Đạo f4: trái 3,6 → **0**, phải 3,2 → **1**.
  - Ẩn Ảnh att_2_3: trái 9,2 → **0**, phải không đo được → không đo được.
  - Ẩn Ảnh f3: trái không đo được → **0**, phải 1,4 → **0**.
- Giật dép attack (max / tb), trước → sau:
  - Võ Sĩ Đạo: trái 4,5 / 1,0 → **1,0 / 0,3**; phải 3,2 / 1,2 → **2,0 / 0,8**.
  - Lãng Khách: không đổi (2,0 / 0,8; 1,0 / 0,4).
  - Ẩn Ảnh: trái 9,2 / 2,2 → **1,0 / 0,5**; phải 2,2 / 0,9 → **1,0 / 0,8**.
- Còn lại:
  - Ẩn Ảnh att_2_3: dép trước không đo được (hình dép mới khác gốc). Nhìn bằng mắt thì đặt đúng.
  - Chân sau ghép ở att_2_3 / f3 mang dáng ống hakama của gốc và tất trắng, không có quấn ống chân như các frame khác. Đây là khác biệt nhỏ, chỉ lộ trong 74 ms.

# v4: khớp gốc 100 % về dáng (2026-12-06)
Script: `tools/make_v4.py` (0 lượt ChatGPT). Ghép sheet bằng `tools/make_sheets_v3.py v4`.
- **Cách làm:** nền là CHÍNH thân gốc đã xoá kiếm (B1 `layers/attack`, `layers/idle`; chỉ đọc). Chỉ thay pixel **trong vùng áo của gốc** (kimono + hakama, kể cả huy hiệu tay áo) bằng hoa văn / màu của bộ. Hoa văn lấy từ frame v3, đã warp lưới mềm (optical flow trên bóng + đai, làm mịn σ 9) theo bóng gốc. Chỗ bộ mới không phủ thì tô màu theo bảng màu của bộ.
- Ngoài viền gốc chỉ cho giáp / áo nhô ra trong vùng cổ → đai: Võ Sĩ Đạo ≤ 6 px, Lãng Khách ≤ 2 px, Ẩn Ảnh ≤ 3 px.
- Đầu / tóc / mặt / tay / dép / đai trắng / bao tay = pixel gốc. Ẩn Ảnh giữ băng trán vẽ mới.
- Idle: từng ô idle của B1 (có cả nhịp thở và chớp mắt gốc) phủ áo, nên idle khớp gốc tuyệt đối.
- Không cần vẽ lại bằng ChatGPT (dùng 0 / 15 lượt ngân sách).

## Số đo (giật thân = |Δ tâm bóng cổ→gối mới − Δ gốc| mỗi bước frame, px)
| Bộ | Attack + f7→idle: max / tb, v3 → v4 | Idle 35 frame: max, v3 → v4 | IoU bóng thân thấp nhất (v4) |
|---|---|---|---|
| Võ Sĩ Đạo | 5,2 / 2,8 → **1,3 / 0,5** | 0,1 → 0,3 | 0,93 (do giáp vai nhô ra có chủ đích) |
| Lãng Khách | 10,6 / 5,0 → **1,6 / 0,6** | 0,1 → 0,2 | 0,93 |
| Ẩn Ảnh | 9,3 / 4,0 → **1,5 / 0,6** | 0,1 → 0,1 | 0,96 |
Đầu / tay / dép là pixel gốc, nên lệch 0. Đạt mục tiêu ±2 px ở mọi bước. Biểu đồ: `sets_anim/compare_v4/body_motion_chart.png`.
Chỉ số "đai giật" trong bảng v4 (tới 5–6 px) là nhiễu đo: hoa văn mới có mảng trắng / bạc lẫn vào vùng đo đai. Đai thật là pixel gốc.

## Xuất
- `sets_anim/frames_v4/`: 33 frame attack + 105 frame idle, chưa có kiếm.
- `sets_anim/gif_v4/<bộ>_{idle,attack,idle_attack}.gif` + `_slow.gif` (x0,25); `<bộ>_zoom_compare(_slow).gif` (gốc | v3 | v4); `sets_compare_idle_attack(_slow).gif`.
- `sets_anim/compare_v4/<bộ>_frame_table.png`: gốc | mới v4 | onion gốc/mới | onion gốc N vs N-1 | onion mới N vs N-1 | ghi chú. `body_motion_chart.png`.
- `sets_anim/jitter_report_v4.json`.
- `sets_anim/sheets_v4/<bộ>/`:
  - `kb_{idle,attack}.png/.json`: thân không kiếm, 1 hàng ô 512, gốc chân (236, 476). Frame giống nhau dùng chung ô: idle 10 ô cho 35 frame, attack 11 ô. Json giữ nguyên `duration_ms` và `markers` của kb_* gốc.
  - `kb_{idle,attack}_sword.png/.json`: có kiếm Tím (xem trước).
  - `kb_{idle,attack}_fingers.png`: lớp ngón tay.
  - `sheets_v4/overview.png`.
- (`sheets_v3/` là bản trước, giữ để so.)

## CONCERNS
- Vì giữ đúng dáng gốc: Lãng Khách mất phần haori xoè rộng, Ẩn Ảnh mất đuôi khăn dài và vẫn có tay áo ngắn của kimono gốc (thiết kế gốc là áo không tay), chỉ còn hoa văn / màu của bộ. Muốn có lại các phần này mà không giật: làm lớp riêng gắn neo (khăn, vạt haori).
- Đai trắng, bao tay da nâu và tất trắng là của gốc ở cả 3 bộ.
- Chỗ ghép hoa văn có lấm tấm 1 px ở mép vùng áo (chỗ bộ mới bị trong suốt, phải tô màu bù).
- Onion idle có khung chữ nhật mảnh: đó là nhiễu vẽ onion (RGB rác ở pixel trong suốt của B1), không có trong sheet.
