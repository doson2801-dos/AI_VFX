# Slot "Đi dạo Rừng Sương", chỉ số nhân vật, trang bị, roster 31 quái (Map 1)

Art lead (2026-12-03): "thêm concept quái cho map 1. tổng cộng 31 loại quái. 3 con Thủ Lĩnh (khó), 3 con Tinh Anh (trung bình), còn lại quái thường (dễ), 1 con Yêu Vương (cực khó). thêm 1 concept rương, icon exp, icon các loại chỉ số... chốt cơ chế chỉ số nhân vật giống game Loạn 12 Sứ Quân... thêm 1 gameplay slot nhỏ ở home, quay random gặp quái, gặp rương (mở ra trang bị), tìm thấy chỉ số, tìm thấy exp (đi dạo trong rừng)".

Art lead chọn (bảng chọn 2026-12-03):

| # | Câu | Chọn |
|---|---|---|
| 1 | 6 quái cũ | Giữ 5 quái thường; **Thần Lộc Sương làm Thủ Lĩnh** (Yêu Vương vẽ mới) |
| 2 | Gặp quái ở đâu | **Chỉ qua slot.** Mỗi lần quay = 1 bước đi sâu vào rừng; cuối rừng = 100%. Tinh Anh / Thủ Lĩnh không cố định chỗ, càng sâu càng dễ gặp (ví dụ art lead: 50% thì Thủ Lĩnh 7%, Tinh Anh 20%, thường 73%) |
| 3 | Tỉ lệ thắng mục tiêu | Thường 85, Tinh Anh 65, Thủ Lĩnh 45, Yêu Vương 30 |
| 4 | Chủ đề | Cả 31 con thuộc Rừng Sương, chibi như hiện tại |
| 5 | Mức làm | Concept tĩnh, **mỗi con một ảnh riêng** |
| 6 | Hệ số chỉ số | Claude đề xuất số |
| 7 | Phòng thủ | = giáp hiện tại (% giảm sát thương, brief_match3 14.1) |
| 8 | Nội lực | MP để tung kỹ năng, tăng theo level |
| 9 | Điểm chỉ số gốc | Lên level được điểm tự phân + tự tăng theo level |
| 10 | Chi phí quay | Miễn phí, giới hạn mỗi ngày |
| 11 | Tỉ lệ sự kiện | Quái 40 / EXP 30 / Chỉ số 20 / Rương 10 |
| 12 | Gặp quái | Vào trận ngay; **thua bị phạt** (mất thể lực / phần thưởng) |
| 13 | Kiểu slot | 3 cuộn, kết quả theo hình trùng |
| 14 | Rương | Concept rương + thiết kế hệ trang bị trên giấy (chưa làm trong game) |
| 15 | Icon | EXP + 3 chỉ số gốc (4 icon) |
| | Ghi chú | **Demo layout trước** |

Mọi con số dưới đây là **đề xuất**, chờ art lead chốt; số cân bằng sẽ đo bằng bot (`EncounterRunner`) sau khi có code.

## 1. Chỉ số nhân vật (theo Loạn 12 Sứ Quân)

10 chỉ số: **Sinh lực, Nội lực, Tấn công, Phòng thủ, Chí mạng, Chính xác, Né tránh, Cường lực, Thân pháp, Thể lực.**

- 7 chỉ số chiến đấu đã có trong code (brief_match3 14.1), chỉ đổi tên hiển thị: Sinh lực = máu, Nội lực = MP, Phòng thủ = giáp.
- 3 **chỉ số gốc** mới (Cường lực, Thân pháp, Thể lực) cộng vào chỉ số chiến đấu:

| Chỉ số gốc | Mỗi điểm cho | Đề xuất |
|---|---|---|
| Cường lực | Tấn công, Chí mạng | +1 Tấn công, +0,05% Chí mạng |
| Thân pháp | Né tránh, Chính xác | +0,10% Né tránh, +0,15% Chính xác |
| Thể lực | Sinh lực, Phòng thủ | +5 Sinh lực, +0,5 Phòng thủ |

- **Điểm gốc**: lv 1 có 5 / 5 / 5. Mỗi level tự cộng +1 mỗi loại và cho **3 điểm tự phân**. Lv 5 (map 1): 9 / 9 / 9 + 12 điểm tự do. Dồn hết 12 vào Cường lực: 21 Cường lực = +21 Tấn công (~+19% so với 108), +1% chí mạng.
- Sự kiện "Tìm thấy chỉ số" trong rừng: +1 điểm vĩnh viễn vào một chỉ số gốc ngẫu nhiên (mục 2.3).
- **Nội lực (MP)**: 100 ở lv 1, +2 mỗi level (thay vì cố định `sfMaxMp`). Kỹ năng dùng MP vẫn chưa làm.
- Quái **không có chỉ số gốc**: `MonsterDef` giữ hệ số + chỉ số chiến đấu như cũ.
- Code (khi được duyệt): `HeroProfile` thêm 3 điểm gốc + điểm đã phân; `ProgressionRules` đổi gốc ra `FighterStats`. Độ khó vẫn đo với hero **chưa có trang bị, điểm tự phân chia đều**.

## 2. Slot "Đi dạo Rừng Sương" (Home)

### 2.1 Vòng chơi
- Màn đi dạo: dải rừng **nhìn ngang** giữa màn (cuộn ngang khi quay, hero chạy tại chỗ), thẻ tiến trình phía trên, máy slot phía dưới.
- Texture loop của dải rừng (art lead: "tách cảnh rừng ... 1 texture seamless để chạy loop"): `Docs/UI/forest-slot/generated/forest_side_loop.png` (1140 x 1024, cột 148..1288 của `forest_side_v1.png`, 96 cột đầu hoà với phần nối tiếp sau cột 1288), kiểm bằng `forest_side_loop_check3x.jpg`. Script `tools/slotfive_ui/forest_loop.py`. **Art lead duyệt 2026-12-03.** Nhập Unity khi code màn đi dạo.
- Home thay màn chọn "Màn 1-1 / CHƠI" bằng màn **đi dạo**: thanh tiến trình rừng 0 → 100%, máy slot 3 cuộn, nút QUAY.
- **15 lượt quay miễn phí mỗi ngày** (đặt lại lúc 0 giờ). Hết lượt thì chờ ngày sau. (Mua thêm lượt: chưa làm.)
- **Mỗi lượt = 1 bước**. Rừng dài **30 bước** (mỗi bước +3,3%), tức khoảng 2 ngày nếu không thua.
- Tới **100%**: gặp **Yêu Vương** (cố định). Thắng = qua Map 1, mở Map 2. Thua thì lùi về 90%.
- Tiến trình rừng lưu lại giữa các ngày.

### 2.2 Cuộn và kết quả
- 4 biểu tượng: **Quái** (móng vuốt), **EXP**, **Chỉ số**, **Rương**.
- Kết quả được tung trước theo bảng (2.3); 3 cuộn dừng lần lượt trái → phải và luôn ra **3 hình trùng** = sự kiện. Cuộn 1–2 có thể "suýt trùng" một biểu tượng hiếm cho vui mắt, không ảnh hưởng kết quả.
- Biểu tượng Quái đổi viền theo bậc khi dừng: xanh (thường), tím (Tinh Anh), đỏ (Thủ Lĩnh).

### 2.3 Tỉ lệ
Sự kiện (cố định mọi độ sâu): **Quái 40%, EXP 30%, Chỉ số 20%, Rương 10%.**

Trong 40% Quái, bậc theo độ sâu `p` (0..1):
- Tinh Anh = `40% × p`
- Thủ Lĩnh = `28% × (p − 0,25)` khi p > 25%, không thì 0
- Thường = phần còn lại

| Độ sâu | Thường | Tinh Anh | Thủ Lĩnh | Trên mỗi lượt quay (Thường / Tinh Anh / Thủ Lĩnh) |
|---:|---:|---:|---:|---|
| 0% | 100% | 0% | 0% | 40 / 0 / 0 |
| 25% | 90% | 10% | 0% | 36 / 4 / 0 |
| **50%** | **73%** | **20%** | **7%** | 29,2 / 8 / 2,8 |
| 75% | 56% | 30% | 14% | 22,4 / 12 / 5,6 |
| 97% | 42% | 39% | 19% | 16,8 / 15,5 / 7,6 |

- Dòng 50% khớp đúng ví dụ của art lead.
- Một lượt đi trọn 30 bước: trung bình ~12 trận (thường ~8,7, Tinh Anh ~2,4, Thủ Lĩnh ~0,9), ~9 lần EXP, ~6 chỉ số, ~3 rương.
- **Bảo hiểm Thủ Lĩnh**: từ 80% mà chưa thắng Thủ Lĩnh nào thì lần gặp quái kế tiếp chắc chắn là Thủ Lĩnh.
- Quái thường chia theo độ sâu (mục 4): bìa rừng 0–33%, giữa rừng 33–66%, rừng sâu 66–100%; trong vùng chọn đều. Tinh Anh / Thủ Lĩnh chọn đều trong 3 con của bậc, ưu tiên con chưa thắng.

### 2.4 Level quái (map 1, `mapLevel` 5)
Level quái cố định theo map, không theo level hero, nên hero lên level trong rừng thì trận dễ dần (đó là phần thưởng của cày).

| Bậc | Level | Chênh với lv 5 | Bậc độ khó (brief_match3 13.2) | Mục tiêu |
|---|---|---|---|---:|
| Thường | 3 → 8 theo độ sâu | −2..+3 | Thường | 85% |
| Tinh Anh | 11 | +6 | Trung bình (AI 0,5) | 65% (bậc là 60%: hạ hệ số quái cho tới 65%) |
| Thủ Lĩnh | 16 | +11 | Khó (AI 0,6) | 45% (đo cũ: +11 ≈ 48%) |
| Yêu Vương | 25 | +20 | Khó | 30% (đo cũ: +20 ≈ 31%) |

### 2.5 Phần thưởng và phạt khi thua
- **EXP**: ô EXP cho `20 + 2 × bước`; thắng quái: thường 30, Tinh Anh 80, Thủ Lĩnh 200, Yêu Vương 500. Lên level cần `100 × lv` EXP. Một lượt đi trọn ~1.100 EXP ≈ 2 level ở lv 5.
- **Chỉ số**: +1 điểm gốc ngẫu nhiên (Cường lực / Thân pháp / Thể lực), hiện icon tương ứng.
- **Rương**: bậc theo độ sâu: gỗ (0–40%), bạc (40–80%), vàng (80%+). Thủ Lĩnh rơi rương vàng; Yêu Vương rơi rương vàng + 1 món chắc chắn Tím.
- **Túi đi dạo**: EXP, điểm chỉ số và rương nhặt trong rừng vào túi, chưa nhận ngay. Nút **"Về nhà"** nhận hết túi bất cứ lúc nào (tiến trình rừng vẫn giữ). Hết lượt trong ngày thì túi tự nhận.
- **Thua trận** (Q12): mất **30% túi** (làm tròn lên, mất rương trước) và **lùi 1 bước**. Không mất đồ đã nhận, không mất level. Đây là phần "đẩy vận may": càng đi lâu không về nhà thì càng nhiều thứ để mất.

## 3. Trang bị (thiết kế trên giấy, chưa làm trong game)

- **6 ô**: Vũ khí (Tấn công), Mũ (Sinh lực), Áo (Phòng thủ), Giày (Né tránh), Nhẫn (Chí mạng), Ngọc bội (Chính xác). Chỉ số trong ngoặc là **dòng chính** của ô.
- **5 độ hiếm**: Trắng, Lục, Lam, Tím, Cam; số **dòng phụ** 0 / 1 / 2 / 3 / 4. Dòng phụ chọn ngẫu nhiên (không trùng) trong: Cường lực, Thân pháp, Thể lực, Sinh lực %, Tấn công %, Chí mạng, Chính xác, Né tránh, Phòng thủ, Nội lực.
- **Level món** = level của quái / độ sâu nơi mở rương; dòng chính tăng 2% mỗi level như đường chỉ số.
- **Rương → độ hiếm**:

| Rương | Trắng | Lục | Lam | Tím | Cam |
|---|---:|---:|---:|---:|---:|
| Gỗ | 60 | 35 | 5 | 0 | 0 |
| Bạc | 0 | 50 | 40 | 10 | 0 |
| Vàng | 0 | 0 | 50 | 42 | 8 |

- Đồ thừa: phân giải ra đá cường hoá (cường hoá: làm sau).
- Code đã chừa chỗ: `StatBonus` của `HeroProfile.Equipment` (brief_match3 13.1, 14.1). Khi làm thật thì mở rộng `StatBonus` thêm 3 chỉ số gốc.

## 4. Roster 31 quái

Giữ 5 quái thường + Thần Lộc Sương (`Docs/SlotFive/monsters/map01.md`). **Vẽ mới 25 con**: 19 thường, 3 Tinh Anh, 2 Thủ Lĩnh, 1 Yêu Vương. Tên và vai trò là đề xuất, art lead sửa thoải mái. Mỗi con dạy / thử một chỉ số (như map01.md mục 2).

### 4.1 Thường (24): bìa rừng 0–33%
| # | Tên | | Điểm mạnh |
|---|---|---|---|
| 1 | Nấm Sương | cũ | không có (quái nền) |
| 2 | Đom Đóm Ma | cũ | né cao |
| 3 | Thỏ Bông Sương | mới | máu thấp, tấn công cao |
| 4 | Ốc Sên Đèn | mới | giáp nhẹ |
| 5 | Chuột Hạt Dẻ | mới | né nhẹ |
| 6 | Ếch Lá Sen | mới | không có (quái nền 2) |
| 7 | Bướm Phấn Tím | mới | né |
| 8 | Sâu Kén Ngủ | mới | máu cao, tấn công thấp |

### 4.2 Thường: giữa rừng 33–66%
| # | Tên | | Điểm mạnh |
|---|---|---|---|
| 9 | Rùa Rêu | cũ | giáp |
| 10 | Sói Gai | cũ | chí mạng |
| 11 | Cú Mắt Ngọc | mới | chính xác |
| 12 | Nhím Gai Rêu | mới | giáp + chí mạng nhẹ |
| 13 | Dơi Sương | mới | né |
| 14 | Rắn Dây Leo | mới | chí mạng |
| 15 | Gốc Cây Biết Đi | mới | máu + giáp, chậm |
| 16 | Cáo Lửa Ma | mới | chí mạng + né nhẹ |

### 4.3 Thường: rừng sâu 66–100%
| # | Tên | | Điểm mạnh |
|---|---|---|---|
| 17 | Bọ Ngựa Lá | cũ | chính xác |
| 18 | Nhện Tơ Bạc | mới | chính xác + giáp nhẹ |
| 19 | Quạ Bóng | mới | né + chí mạng |
| 20 | Bọ Cánh Cứng Đá | mới | giáp cao |
| 21 | Hoa Ăn Thịt | mới | tấn công cao |
| 22 | Hồn Đèn Lồng | mới | né cao |
| 23 | Lợn Rừng Rêu | mới | máu + tấn công |
| 24 | Ma Sương Áo Choàng | mới | chính xác + né |

### 4.4 Tinh Anh (3, mục tiêu 65%)
**Màu bậc nguy hiểm** (art lead 2026-12-03: "màu của tinh anh, thủ lĩnh cần thể hiện sự nguy hiểm hơn"): Tinh Anh, Thủ Lĩnh, Yêu Vương dùng tông **tối, bão hoà sâu** (tím than, chàm, xám đen, nâu sẫm), mắt và dấu bậc phát sáng **đỏ thẫm / cam lửa** thay cho xanh ngọc của quái thường; bóng đổ đậm hơn. Quái thường giữ tông sáng, điểm nhấn xanh ngọc.
Lớn hơn quái thường ~1,3 lần, có một chi tiết phát sáng riêng (viền tím).
| # | Tên | Điểm mạnh |
|---|---|---|
| 25 | Sói Đầu Đàn Sương | chí mạng cao (đầu đàn của Sói Gai) |
| 26 | Bà Nấm Cổ Thụ | giáp + né (nấm già nhất rừng) |
| 27 | Ưng Gió Bạc | chính xác + chí mạng |

Tinh Anh: **art lead duyệt 2026-12-03**: `e25_soi_dau_dan_suong_v2.png`, `e26_ba_nam_co_thu_v3.png` (art lead: "Nấm đang chi tiết quá" → v3 chibi đơn giản), `e27_ung_gio_bac_v2.png`. Mức chi tiết của Tinh Anh / Thủ Lĩnh / Yêu Vương **ngang chibi quái thường**, không vẽ mặt nhăn / nếp áo kiểu tả thực. **Luật ít phụ kiện áp cho mọi bậc** (art lead 2026-12-03, đợt Thủ Lĩnh: "bảo bỏ bớt phụ kiện đi mà"): bậc thể hiện bằng **màu tối + phát sáng đỏ + dáng to**, không bằng đồ đeo: không vương miện, không viền / đai / móng bọc vàng, không chuông, không trâm ngọc, không mạng nhện trang trí.

### 4.5 Thủ Lĩnh (3, mục tiêu 45%)
To hẳn (~1,6 lần), dáng uy nghi, viền đỏ / vàng.
| # | Tên | | Điểm mạnh |
|---|---|---|---|
| 28 | Thần Lộc Sương | cũ | tổng hợp: giáp + né + chính xác |
| 29 | Gấu Cổ Thụ | mới | máu + giáp rất cao |
| 30 | Nhện Chúa Tơ Sương | mới | chính xác + chí mạng |

Thủ Lĩnh: **art lead duyệt 2026-12-03**: `b28_than_loc_suong_v4.png` (bỏ phụ kiện, bỏ mây dưới chân), `b29_gau_co_thu_v2.png`, `b30_nhen_chua_to_suong_v2.png` (nhện thuần, bỏ thân người).

### 4.6 Yêu Vương (1, mục tiêu 30%)
| # | Tên | Điểm mạnh |
|---|---|---|
| 31 | Hắc Mộc Yêu Vương | cổ thụ nghìn năm hoá yêu, tim là viên ngọc sương; tổng hợp giáp + né + chí mạng. ~~Điểm nhấn vàng~~ (bỏ theo luật ít phụ kiện: bậc thể hiện bằng màu tối, phát sáng đỏ, dáng to) |

Yêu Vương: **art lead duyệt 2026-12-03**: `y31_hac_moc_yeu_vuong.png` (nhìn thẳng, tán cành nhiều; art lead duyệt nguyên bản).

## 5. Art cần làm (theo thứ tự, mỗi bước chờ art lead duyệt)

1. **Demo layout** màn đi dạo (art lead: "nhớ demo layout trước"): `Docs/UI/forest-slot/mockup/layout_v2.png` (art lead: hero đứng giữa màn thì map phải **nằm ngang**: dải nền rừng nhìn ngang `Docs/UI/forest-slot/generated/forest_side_v1.png` (ChatGPT, ghép nối hai mép), nền cuộn sang trái khi quay, hero chạy tại chỗ; v1 dùng nền đường mòn dọc `T_SF_HomePath` đã bỏ. Ghép từ asset đang dùng: khung `T_SF_Set_Frame`, tiêu đề `T_SF_Set_Header`, nút `T_SF_Set_Play / BtnBlue / BtnGreen`; ô cuộn là placeholder chờ icon). Script: `tools/slotfive_ui/forest_layout.py`.
2. Concept 25 quái mới, **mỗi con một ảnh** (~25 lượt ChatGPT), cùng style chân dung quái **đang dùng trong game** (`Assets/SlotFive/Art/Monsters/Map01/T_SF_Mon_*.png`, bản vẽ lại đơn giản theo style hero; không lấy bản concept cũ ở `Docs/UI/monsters-map01/generated/`). Gửi kèm ảnh mẫu style, không gửi ảnh nhân vật có bản quyền. Gửi duyệt theo đợt: bìa rừng → giữa → sâu → Tinh Anh → Thủ Lĩnh → Yêu Vương. **Ít phụ kiện** (art lead 2026-12-03, đợt bìa rừng: "giảm bớt phụ kiện của quái"): mỗi con chỉ giữ một món đặc trưng (vd. mũ hạt dẻ, mai lồng đèn), không nấm / lá / ngọc rải thêm, không vương miện, không vệt hạt bay. Ảnh: `Docs/UI/monsters-map01/forest_v2/` (bản dùng = `*_v2.png`). Bìa rừng, giữa rừng, rừng sâu: **art lead duyệt 2026-12-03**.
3. Concept rương: gỗ / bạc / vàng, đóng và mở. **Art lead duyệt 2026-12-03**: `Docs/UI/forest-slot/generated/chest_tiers_v1.png` (3 x 2: hàng trên đóng, hàng dưới mở).
4. 4 icon: EXP, Cường lực, Thân pháp, Thể lực (cùng style icon bàn match-3 đang dùng).
5. Sau khi duyệt hết: `MonsterDef` cho 25 con, đo cân bằng, rồi mới code slot.

## 6. Đã dựng trong game (2026-12-03, art lead: "Dựng màn đi dạo")

- `Runtime/ForestWalk.cs`: logic thuần (ForestRules / ForestWalk / ForestBag / ForestHero) theo mục 2 (30 bước, 15 lượt / ngày, 40/30/20/10, Tinh Anh = 0,4 x độ sâu, Thủ Lĩnh = 0,28 x (độ sâu - 0,25), bảo hiểm Thủ Lĩnh từ 80%, rương theo độ sâu, thua mất 30% túi + lùi 1 bước, Yêu Vương ở bước 30, thua Yêu Vương lùi về 90%). Test: `Tests/EditMode/ForestWalkTests.cs` (9 ca). EditMode 199/199.
- `Runtime/SlotFiveGame.Forest.cs`: màn đi dạo thay Home cũ khi `forestWalk` bật (tắt = Home "Màn 1-1 / CHƠI" như trước). Nằm sẵn trong Hierarchy dưới `Stage/Forest` (dựng bởi `EnsureSettingsUi`, chỉ tạo khi thiếu nên giữ chỉnh tay; khi Play bind theo tên), theo `SlotFiveLayout.Forest*` (layout_v2): thẻ tiến trình, dải rừng cuộn (RawImage lặp `T_SF_ForestLoop`), hero chạy khi quay, 3 cuộn dừng lần lượt, popup kết quả (EXP / chỉ số / rương / gặp quái → ĐÁNH → trận match-3 → THẮNG / THUA về rừng), VỀ NHÀ (nhận túi, lên cấp), NHÂN VẬT (Lv, EXP, chỉ số gốc, rương). Tiến độ lưu PlayerPrefs `SF.Forest.*`, sang ngày mới đủ 15 lượt. Phím trong Editor: N = thêm lượt, Delete = đi lại từ đầu rừng.
- Art: `Assets/SlotFive/Resources/SlotFive/Forest/` (`tools/slotfive_ui/forest_art.py`, import bởi `Editor/ForestArtImport.cs`). Ô cuộn **"Quái"** (chân dung Sói Gai trên ô đỏ) và **"Chỉ số"** (3 icon chỉ số trên ô tím) là **tạm**, chưa có art duyệt.
- Chưa làm: 25 quái mới chưa có `MonsterDef` (đang dùng 5 quái thường của Map_01; Tinh Anh = quái thường ở lv 11, Thủ Lĩnh / Yêu Vương = Thần Lộc Sương); quái trong trận vẫn là hình địch mặc định; điểm chỉ số gốc chưa tác động vào trận và chưa phân được; rương chỉ đếm (chưa có trang bị); nền gameplay rừng **đã thay vào game** 2026-12-03 (`Assets/SlotFive/Art/UI/T_SF_StageBg_Forest.png`, gán `SlotFiveGame.stageBgSprite` + `Stage/BackgroundClip/Background`; nền cũ `Art_Local/UISheet/T_SF_StageBg_Swap.png` giữ nguyên).

## 7. Chân dung quái trong game (2026-12-04, art lead: "ghép những art quái còn thiếu vào")

- 25 quái mới + Thần Lộc Sương v4 lấy từ art đã duyệt (`Docs/UI/monsters-map01/forest_v2/`, bản chọn ở mục 4) bằng `tools/slotfive_ui/monster_portraits.py` → `Assets/SlotFive/Art/Monsters/Map01/T_SF_Mon_<id>.png` (cắt sát, cạnh dài 512, import như `T_SF_Mon_MistCap`), gán `MonsterDef.portrait` cho cả 31 quái Map01 (không còn placeholder `T_SF_MonPH_*`). Thần Lộc cũ lưu ở `Docs/UI/monsters-map01/backup/`. Kiểm tra: `Docs/UI/monsters-map01/ingame_portraits_31.jpg`.
- Chân dung dùng ở popup gặp quái / thắng / thua và trên đường mòn; trong trận địch vẫn là hình mặc định.
- 2026-12-04, art lead: Gấu Cổ Thụ, Sói Đầu Đàn, Ưng Gió Bạc "nhiều chi tiết hơn các con khác" → bản v4: giữ style / mặt / dáng / màu, chỉ bớt nét hoa văn, lông, vân rườm rà (bản chibi v3 bị loại: "lệch style với các con khác"). Duyệt và thay vào game.
- Địch trong trận dùng `MonsterDef.portrait` của encounter (`SlotFiveGame.foeUsesMonsterPortrait`, mặc định bật): có chân dung thì tắt Spine phía địch (`SlotFiveHeroSpine` side Foe) và hiện Image; không có thì giữ hình cũ. Quái đứng yên, chưa có hoạt ảnh đánh.
