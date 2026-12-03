# Slot Five: ghép quái vào lv + tool tạo lv tự động theo độ khó (Map 1 "Rừng Sương")

Art lead (2026-12-03): "Ghép quái vào từng lv tương ứng, đồng thời làm tool tạo lv tự động theo độ khó của quái."

Trạng thái: **spec đề xuất, chờ art lead trả lời mục 8**. Viết bởi Game Designer (đội Unity), chưa đụng code / scene.
Nguồn đã đọc: `Docs/SlotFive/brief_forest_slot.md` (commit 53710a4), `Docs/SlotFive/monsters/map01.md`, `Docs/SlotFive/brief_match3.md` mục 13–14, `Docs/SlotFive/levels/progression.md`, `Assets/SlotFive/Runtime/ForestWalk.cs`, `SlotFiveGame.Forest.cs`, `SlotFiveProgression.cs`, `HeroStatCalc.cs`, `MetaRules.cs`, `MonsterDef.cs`, `MapDef.cs`, `Editor/SlotFiveProgressionMenu.cs`, asset `Progression/` + `Map_01.asset`.

**Giả định chính (xem câu hỏi 8.1):** "lv" = **một bước của đường rừng** (bước 1..30 của map, mỗi lượt quay = 1 bước). Mỗi lv có một **bảng gặp quái** theo bậc (Thường / Tinh Anh / Thủ Lĩnh; bước 30 là Yêu Vương), mỗi dòng là *quái + Lv quái + trọng số*. "Lv quái" (số hiện trên popup "Lv 6 · Thường") là thông số của từng dòng, do tool chọn theo độ khó riêng của con quái. Lý do: trong code map 1 chỉ còn đường đi dạo (`ForestWalk`), không còn màn 1-1..1-6 (Map_01 chỉ là nguồn dự phòng), và `ForestRoll` đã gắn sẵn bậc + Lv quái theo bước.

---

## 1. Hiện trạng

### 1.1 Quái sinh ra thế nào
1. `ForestWalk.Roll()` (thuần logic, `System.Random` có seed): mỗi lượt quay +1 bước; 40/30/20/10 ra Quái / EXP / Chỉ số / Rương. Gặp quái thì bậc theo độ sâu `p = bước / 30`: Tinh Anh `0,40 × p`, Thủ Lĩnh `0,28 × (p − 0,25)` khi p > 0,25, còn lại Thường; bảo hiểm Thủ Lĩnh từ 80% nếu chưa thắng Thủ Lĩnh nào; bước 30 luôn Yêu Vương.
2. `ForestWalk.LevelOf(tier, depth)`: **Lv chỉ theo bậc, không theo con quái**: Thường `3 + round(5 × p)` (3 → 8), Tinh Anh 11, Thủ Lĩnh 16, Yêu Vương 25 (`ForestRules.NormalLvFrom/To, EliteLv, ChiefLv, KingLv`).
3. `SlotFiveGame.PickMonster(tier, depth)` (view, `UnityEngine.Random`, **không seed**): chọn `MonsterDef` từ `forestNormals / forestElites / forestChiefs / forestKing` trên `SlotFiveGame`. **Trong scene cả 4 ô đang rỗng**, nên rơi về `Map_01`: thường = 5 quái của các màn chia 3 phần theo độ sâu; Tinh Anh = quái thường (lv 11); Thủ Lĩnh và Yêu Vương = trùm `Thần Lộc Sương`.
4. `ForestFight()` dựng `Encounter(progression.rules, _meta.Profile(), monster, f.Level, isBoss = tier ≥ Chief)` rồi `Match.LoadEncounter`. AI của quái lấy theo **bậc chênh level** `Lv quái − Lv hero` (`ProgressionRules.bands`: Dễ 0,1 / Thường 0,4 / Trung bình 0,5 / Khó 0,6 / Cực khó 1,0).

### 1.2 Chỉ số quái theo lv (`ProgressionRules.MonsterStats`)
- Máu = `sfFoeMaxHp (440) × 1,02^(L−1) × hpMult`; Tấn công = `100 × 1,02^(L−1) × monsterPower (1) × attackMult`.
- Chí mạng 5 + `critPct`, Chính xác 0 + `accuracyPct`, Né 5 + `dodgePct`, Giáp 0 + `armor` (giáp: sát thương × 100 / (100 + giáp)); **không tăng theo lv**. MP = `sfMaxMp` (100), chưa có kỹ năng dùng MP ("AI cast" chưa có code).
- Hồi máu / khiên theo `levelScale = 1,02^(L−1)` (không bị giáp giảm).
- Hero cùng đường cong: máu 450, tấn công 100 ở lv 1; cộng `HeroStatCalc.Bonus` (điểm gốc vượt mức tham chiếu `ForestHero.Reference(L) = 4 + L`, trang bị).

### 1.3 Loại quái hiện có
| Nguồn | Số | Ghi chú |
|---|---:|---|
| `Progression/Monsters/Map01/` | 6 `MonsterDef` | Nấm Sương, Đom Đóm Ma, Rùa Rêu, Sói Gai, Bọ Ngựa Lá, Thần Lộc Sương (boss). Có `portrait` = `Art/Monsters/Map01/T_SF_Mon_*.png` |
| `Progression/Monsters/` | 4 | Slime, Golem, Imp, Ogre (roster mẫu cũ, không dùng cho map 1) |
| Roster brief mục 4 | 31 | 24 Thường, 3 Tinh Anh, 3 Thủ Lĩnh, 1 Yêu Vương. **25 con mới chưa có `MonsterDef`** |

### 1.4 Art
- Trong Unity: 6 chân dung `Assets/SlotFive/Art/Monsters/Map01/T_SF_Mon_*.png` (có trong git). Ô cuộn "Quái" `Resources/SlotFive/Forest/T_SF_Forest_Monster.png` là **placeholder** (chân dung Sói Gai trên ô đỏ). Trong trận, quái vẫn là **hình địch mặc định** (chân dung chỉ hiện ở Home / popup).
- Concept 25 con mới: brief ghi **art lead duyệt hết 2026-12-03** ở `Docs/UI/monsters-map01/forest_v2/` (bản dùng `*_v2.png`; Tinh Anh `e25_soi_dau_dan_suong_v2`, `e26_ba_nam_co_thu_v3`, `e27_ung_gio_bac_v2`; Thủ Lĩnh `b28_than_loc_suong_v4`, `b29_gau_co_thu_v2`, `b30_nhen_chua_to_suong_v2`; Yêu Vương `y31_hac_moc_yeu_vuong`). **Thư mục này không có trên máy này** (Docs/UI không lên git; chỉ có `generated/` concept cũ 6 con). Tên file 24 con thường chưa ghi trong brief.
- `tools/slotfive_ui/monster_sheet.py`: chỉ ghép contact sheet so style, không sinh dữ liệu.

### 1.5 Đo cân bằng đã có
- Map 1 (2026-11-30, 100 trận, hero lv 5 không đồ): 5 quái thường 80–88%, Thần Lộc lv 17: 34% (`map01.md` mục 5). Bot sim có sẵn: `EncounterRunner.Run / Curve / Map` (tất định theo seed) và menu **Slot Five → Progression → Measure Curve and Maps**.
- **Số đã cũ**: sau đó có khiên yếu đi, cộng dồn lượt thêm (commit 53710a4), và hero có thêm điểm gốc / trang bị. Mọi `attackMult` 1,25–1,55 là **bù cho tuning chung** (quái x1 thắng 98,6%), không phải quái mạnh (`map01.md` mục 6).

### 1.6 Lỗi / lệch phát hiện khi đọc (đưa vào cơ chế M6)
1. `ForestFight()` gọi lại `PickMonster` → con quái **đánh có thể khác** con hiện trên popup (UnityEngine.Random chọn lại).
2. Quái chọn bằng `UnityEngine.Random` không seed, `ForestWalk` seed bằng `Environment.TickCount` → không tái hiện được.
3. `Pending` (trận đang chờ) không lưu PlayerPrefs: tắt game giữa popup "GẶP QUÁI" là mất trận.
4. Thủ Lĩnh dự phòng là Thần Lộc với `isBoss` nhưng ở Lv 16 (Map_01 đặt 17, đo 34% ở 17).

---

## 2. Dữ liệu quái (roster 31, Rừng Sương)

Nguyên tắc số:
- Chỉ dùng núm đã có của `MonsterDef` (hpMult, attackMult, critPct, accuracyPct, dodgePct, armor). Tăng theo lv = **đường cong chung** (máu +2%/lv, công +2%/lv, kép); chỉ số % và giáp không tăng.
- Giữ **giáp ≤ 30** (giáp + hồi máu kéo trận > 120 nước, `map01.md` mục 6). "Giáp cao" bù bằng máu thấp.
- Số mới là **điểm xuất phát**; tool (mục 5) chọn **Lv** cho từng con để khớp độ khó, nên con "mạnh" sẽ ra Lv thấp hơn, con "yếu" ra Lv cao hơn. Chỉ sửa hệ số khi một con không khớp nổi trong khoảng Lv cho phép.
- Cột **Lệch Lv** = Lv hiệu dụng − Lv thật theo công thức mục 4 (hero lv 5 tham chiếu, chưa cộng hiệu chỉnh sim). Đo bằng script nháp, chỉ để so tương đối.
- Id ổn định (lưu save / bảng): `n01..n24`, `e25..e27`, `b28..b30`, `y31` + tên không dấu.
- Kỹ năng MP: chưa có code; ghi *(tương lai)* như `map01.md`, không vào phạm vi spec này.

### 2.1 Thường: bìa rừng (vùng 0–33%)
| Id | Tên | Art | hp × | công × | Chí mạng + | Chính xác + | Né + | Giáp | Lệch Lv | Vai |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| n01_nam_suong | Nấm Sương | `T_SF_Mon_MistCap` (có) | 1,00 | 1,55 | 0 | 0 | 0 | 0 | +11,1 | quái nền (số cũ) |
| n02_dom_dom_ma | Đom Đóm Ma | `T_SF_Mon_WispFly` (có) | 0,80 | 1,35 | 0 | 0 | 25 | 0 | +9,7 | né cao (số cũ) |
| n03_tho_bong_suong | Thỏ Bông Sương | forest_v2 (chưa nhập) | 0,70 | 1,75 | 0 | 0 | 0 | 0 | +5,1 | máu thấp, công cao |
| n04_oc_sen_den | Ốc Sên Đèn | forest_v2 | 0,85 | 1,35 | 0 | 0 | 0 | 15 | +7,0 | giáp nhẹ |
| n05_chuot_hat_de | Chuột Hạt Dẻ | forest_v2 | 0,90 | 1,45 | 0 | 0 | 10 | 0 | +9,5 | né nhẹ |
| n06_ech_la_sen | Ếch Lá Sen | forest_v2 | 1,05 | 1,50 | 0 | 0 | 0 | 0 | +11,5 | quái nền 2 |
| n07_buom_phan_tim | Bướm Phấn Tím | forest_v2 | 0,80 | 1,40 | 0 | 0 | 20 | 0 | +8,8 | né |
| n08_sau_ken_ngu | Sâu Kén Ngủ | forest_v2 | 1,50 | 1,05 | 0 | 0 | 0 | 0 | +11,5 | máu cao, công thấp |

### 2.2 Thường: giữa rừng (33–66%)
| Id | Tên | Art | hp × | công × | Chí mạng + | Chính xác + | Né + | Giáp | Lệch Lv | Vai |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| n09_rua_reu | Rùa Rêu | `T_SF_Mon_MossShell` (có) | 0,75 | 1,30 | 0 | 0 | 0 | 30 | +6,0 | giáp (số cũ) |
| n10_soi_gai | Sói Gai | `T_SF_Mon_ThornWolf` (có) | 0,80 | 1,25 | 25 | 0 | 0 | 0 | +2,9 | chí mạng (số cũ) |
| n11_cu_mat_ngoc | Cú Mắt Ngọc | forest_v2 | 0,85 | 1,40 | 0 | 20 | 0 | 0 | +5,7 | chính xác |
| n12_nhim_gai_reu | Nhím Gai Rêu | forest_v2 | 0,80 | 1,25 | 10 | 0 | 0 | 15 | +4,7 | giáp + chí mạng nhẹ |
| n13_doi_suong | Dơi Sương | forest_v2 | 0,80 | 1,35 | 0 | 0 | 25 | 0 | +9,7 | né |
| n14_ran_day_leo | Rắn Dây Leo | forest_v2 | 0,80 | 1,30 | 20 | 0 | 0 | 0 | +3,3 | chí mạng |
| n15_goc_cay_biet_di | Gốc Cây Biết Đi | forest_v2 | 1,20 | 1,00 | 0 | 0 | 0 | 20 | +9,2 | máu + giáp, chậm |
| n16_cao_lua_ma | Cáo Lửa Ma | forest_v2 | 0,80 | 1,30 | 15 | 0 | 10 | 0 | +5,6 | chí mạng + né nhẹ |

### 2.3 Thường: rừng sâu (66–100%)
| Id | Tên | Art | hp × | công × | Chí mạng + | Chính xác + | Né + | Giáp | Lệch Lv | Vai |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| n17_bo_ngua_la | Bọ Ngựa Lá | `T_SF_Mon_LeafMantis` (có) | 0,85 | 1,35 | 0 | 20 | 0 | 0 | +4,8 | chính xác (số cũ) |
| n18_nhen_to_bac | Nhện Tơ Bạc | forest_v2 | 0,80 | 1,30 | 0 | 15 | 0 | 10 | +4,7 | chính xác + giáp nhẹ |
| n19_qua_bong | Quạ Bóng | forest_v2 | 0,75 | 1,30 | 15 | 0 | 15 | 0 | +5,5 | né + chí mạng |
| n20_bo_canh_cung_da | Bọ Cánh Cứng Đá | forest_v2 | 0,80 | 1,25 | 0 | 0 | 0 | 30 | +6,6 | giáp cao (trần 30) |
| n21_hoa_an_thit | Hoa Ăn Thịt | forest_v2 | 0,75 | 1,80 | 0 | 0 | 0 | 0 | +7,6 | công cao |
| n22_hon_den_long | Hồn Đèn Lồng | forest_v2 | 0,70 | 1,35 | 0 | 0 | 30 | 0 | +8,2 | né cao |
| n23_lon_rung_reu | Lợn Rừng Rêu | forest_v2 | 1,20 | 1,40 | 0 | 0 | 0 | 0 | +13,1 | máu + công |
| n24_ma_suong_ao_choang | Ma Sương Áo Choàng | forest_v2 | 0,75 | 1,30 | 0 | 10 | 15 | 0 | +5,0 | chính xác + né |

### 2.4 Tinh Anh (mục tiêu 65%), Thủ Lĩnh (45%), Yêu Vương (30%)
| Id | Tên | Bậc | Art | hp × | công × | Chí mạng + | Chính xác + | Né + | Giáp | Lệch Lv | boss |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| e25_soi_dau_dan_suong | Sói Đầu Đàn Sương | Tinh Anh | `e25_..._v2` (duyệt) | 0,85 | 1,30 | 30 | 0 | 0 | 0 | +6,0 | không |
| e26_ba_nam_co_thu | Bà Nấm Cổ Thụ | Tinh Anh | `e26_..._v3` (duyệt) | 0,80 | 1,15 | 0 | 0 | 10 | 20 | +5,3 | không |
| e27_ung_gio_bac | Ưng Gió Bạc | Tinh Anh | `e27_..._v2` (duyệt) | 0,80 | 1,30 | 15 | 15 | 0 | 0 | +4,1 | không |
| b28_than_loc_suong | Thần Lộc Sương | Thủ Lĩnh | `T_SF_Mon_Boss_MistStag` (có); concept mới `b28_..._v4` | 0,57 | 1,15 | 5 | 10 | 10 | 20 | −1,3 | có (số cũ) |
| b29_gau_co_thu | Gấu Cổ Thụ | Thủ Lĩnh | `b29_..._v2` (duyệt) | 0,80 | 1,05 | 0 | 0 | 0 | 30 | +2,2 | có |
| b30_nhen_chua_to_suong | Nhện Chúa Tơ Sương | Thủ Lĩnh | `b30_..._v2` (duyệt) | 0,60 | 1,20 | 20 | 20 | 0 | 0 | −4,6 | có |
| y31_hac_moc_yeu_vuong | Hắc Mộc Yêu Vương | Yêu Vương | `y31_...` (duyệt) | 0,60 | 1,10 | 15 | 0 | 10 | 20 | −1,3 | có |

Khoảng Lv xuất hiện (ràng buộc mặc định của tool, đề xuất; bám bảng brief 2.4):

| Bậc | Vùng | Lv cho phép | Lv brief hiện tại |
|---|---|---|---|
| Thường | theo vùng của con (bìa / giữa / sâu), chồng 5% ở mép vùng | 1 – 12 | 3 → 8 theo độ sâu |
| Tinh Anh | từ 10% độ sâu | 9 – 14 | 11 |
| Thủ Lĩnh | từ 25% độ sâu | 13 – 20 | 16 |
| Yêu Vương | chỉ bước 30 | 22 – 28 | 25 |

"Lệch Lv" cho thấy vì sao cần tool: Nấm Sương và Sói Gai cùng đo ~85% nhưng công thức cho lệch +11,1 và +2,9; mặt khác 2 con này đo ở Lv 3 và Lv 6. Nghĩa là **cùng một Lv, hai con khó rất khác nhau**, và công thức thuần lệch thực tế ±2–3 Lv (mục 4.3), nên tool phải hiệu chỉnh bằng bot.

---

## 3. Ghép quái vào lv

### 3.1 Luật ghép (giữ brief 2.3, thay phần chọn con + Lv)
- **Bậc vẫn tung như cũ** (`ForestWalk.TierOdds` + bảo hiểm + Yêu Vương bước 30). Không đổi tỉ lệ sự kiện 40/30/20/10.
- Sau khi có bậc, **bảng lv** (output của tool) cho bước hiện tại trả danh sách `(quái, Lv, trọng số)` của bậc đó; `ForestWalk` chọn theo trọng số bằng **chính RNG có seed** của nó. Lv trên popup là Lv của dòng được chọn (khác nhau giữa các con).
- Thường: chỉ quái có vùng chứa độ sâu của bước (bìa 0–33%, giữa 33–66%, sâu 66–100%; mép vùng chồng 5% để chuyển vùng mềm).
- Tinh Anh / Thủ Lĩnh: cả 3 con của bậc; **ưu tiên con chưa thắng** (brief 2.3): trọng số × 2 cho con chưa thắng trong lượt đi hiện tại (runtime, không nằm trong bảng).
- Trọng số mặc định 1 (chọn đều). Dòng có sai số độ khó > dung sai thì tool **bỏ khỏi pool** nếu bậc còn ≥ 2 dòng đạt; không thì giữ dòng gần nhất và gắn cờ cảnh báo.

### 3.2 Pool mặc định dự kiến (trước khi chạy tool)
| Bước | Độ sâu | Thường (pool) | Tinh Anh | Thủ Lĩnh |
|---|---|---|---|---|
| 1–10 | 3–33% | n01–n08 (8 con) | e25–e27 từ bước 3 | — (từ bước 8 trở đi theo tỉ lệ) |
| 11–20 | 37–67% | n09–n16 (bước 10–11 trộn thêm vùng bìa do chồng 5%) | e25–e27 | b28–b30 |
| 21–29 | 70–97% | n17–n24 | e25–e27 | b28–b30 |
| 30 | 100% | — | — | y31 (Yêu Vương) |

### 3.3 Mục tiêu tỉ lệ thắng theo lv (đường cong mặc định của tool)
| Bậc | Mục tiêu | Ghi chú |
|---|---|---|
| Thường | 90% ở bước 1 → 80% ở bước 29, tuyến tính (trung bình 85%) | bám ý brief "Lv 3 → 8 theo độ sâu": rừng sâu khó dần |
| Tinh Anh | 65% phẳng | brief Q3 |
| Thủ Lĩnh | 45% phẳng | brief Q3 |
| Yêu Vương | 30% | brief Q3 |

Hero tham chiếu: **Lv bằng `mapLevel` (5) cả rừng, chưa trang bị, điểm tự phân chia đều**, không cộng điểm nhặt trong rừng (brief mục 1). Khi hero thật lên cấp trong rừng thì trận dễ dần, đúng ý "phần thưởng của cày".

---

## 4. Chỉ số độ khó

### 4.1 Hero tham chiếu `RefHero(H)`
`ForestHero` lv H, `Allocated = (H−1, H−1, H−1)` (3 điểm/lv chia đều), không đồ, không điểm nhặt / luyện → `HeroStatCalc(MetaRules).Preview(rules, tuning, hero, worn: rỗng)`. Lv 5: máu ≈ 507, công ≈ 112, chí mạng 5,2%, né 5,4%, chính xác 0,6%, giáp 2.

### 4.2 Điểm khó công thức (tức thì, dùng để xếp hạng và đoán ban đầu)
Với bên tấn công X đánh bên thủ Y (số từ `FighterStats`):
- `trúng = 1 − clamp(né_Y − chínhxác_X, 0, 100) / 100`
- `chímạng = 1 + clamp(chímạng_X, 0, 100) / 100 × (sfCritMult − 1)`
- `giáp = 100 / (100 + giáp_Y)`
- `E(X→Y) = côngX / 100 × chímạng × trúng × giáp`

Số "nhịp" để hạ: `Tq = Máu_quái / E(hero→quái)`, `Th = Máu_hero / E(quái→hero)`.

**Điểm khó** `S(m, L, H) = ln(Tq / Th)` (0 = ngang hero; dương = quái lì / đau hơn).

**Lv hiệu dụng** `Leff(m, L) = L + (S(m, L, H) − S(quái x1, L, H)) / ln(1,02 × 1,02) + δm`
- Vì máu và công cùng tăng kép, phần trong ngoặc gần như **không phụ thuộc L**: mỗi con có một "Lệch Lv" cố định (bảng mục 2).
- `δm` = **hiệu chỉnh đo bằng bot** của con đó (mặc định 0, tool học sau mỗi lần đo, lưu trong roster).
- Đây là số art lead đọc được: "Rùa Rêu Lv 5 khó như quái thường Lv 11".

### 4.3 Vì sao phải có bot
Thử công thức trên số đo 2026-11-30 (hero lv 5): 5 quái thường cùng ~85% nhưng `Leff` trải 8,9 → 14,1; Thần Lộc `Leff` 15,7 đo 34% trong khi quái x1 ở cùng chênh đo 57%. Công thức bỏ qua: hồi máu / khiên (không bị giáp giảm), AI theo bậc chênh, viên đặc biệt. Nên:
- **Công thức** chỉ để đoán Lv khởi đầu, xếp pool và vẽ preview tức thì.
- **Bot** (`EncounterRunner.Run`, tất định theo seed) là chuẩn để nghiệm thu: tỉ lệ thắng `W(m, L, H)`.

### 4.4 Mô hình dự đoán dùng trong tool
`ŵ(m, L, H)` theo thứ tự ưu tiên:
1. Có số đo trong cache (cùng `m`, `L`, `H`, cùng hash luật + tuning + số trận + seed) → dùng số đo.
2. Không có → nội suy tuyến tính giữa hai Lv đã đo gần nhất của **cùng con** (W giảm theo L).
3. Không có điểm đo nào → đường thẳng theo `Leff − H` cho từng bậc AI: `ŵ = a_b − k_b × (Leff − H)`, `a_b`, `k_b` hồi quy từ mọi số trong cache (khởi tạo từ bảng đo 2026-11-30, ghi rõ "chưa đo").

---

## 5. Tool tạo lv tự động (Unity Editor)

Menu **Slot Five → Forest → Level Generator** (cửa sổ) và hàm tĩnh gọi được qua MCP (như `SlotFiveProgressionMenu.MeasurePart`).

### 5.1 Input (`ForestGenSettings`, lưu trong asset bảng)
| Tham số | Mặc định | Khoảng tune |
|---|---|---|
| Roster | `ForestRoster_Map01` | — |
| Số lv (bước) | `ForestRules.Steps` = 30 | 10 – 60 |
| Hero tham chiếu Lv đầu / cuối | 5 / 5 | 1 – 50 |
| Mục tiêu Thường đầu / cuối | 90 / 80 % | 50 – 99 |
| Mục tiêu Tinh Anh / Thủ Lĩnh / Yêu Vương | 65 / 45 / 30 % | 5 – 95 |
| Dung sai | ±5 điểm % | 2 – 10 |
| Khoảng Lv theo bậc | bảng mục 2.4 | 1 – 60 |
| Chồng mép vùng | 5% | 0 – 15% |
| Tối đa dòng mỗi bậc mỗi bước | 4 Thường / 3 Tinh Anh / 3 Thủ Lĩnh | 1 – 8 |
| Kiểu bậc | **Ngẫu nhiên theo độ sâu** (brief 2.3) | / Cố định |
| Thủ Lĩnh mỗi N lv (chỉ kiểu Cố định) | 0 = tắt | 0 – 15 |
| Trận bot mỗi điểm đo / nghiệm thu | 100 / 200 | 20 – 400 |
| Seed | 1 | int |

Kiểu **Cố định** (chỉ khi art lead chọn ở câu 8.2): mỗi lv đúng 1 trận định trước; Thủ Lĩnh ở lv chia hết cho N, Yêu Vương ở lv cuối, còn lại Thường / Tinh Anh theo tỉ lệ brief nhưng tung **một lần lúc tạo** bằng seed; không lặp cùng một con ở 2 lv liền nhau.

### 5.2 Thuật toán (thuần logic, tất định)
1. Với mỗi lv `s` và bậc `t`: lấy ứng viên (bậc đúng, vùng chứa độ sâu, không bị loại tay), mục tiêu `T(s,t)`, hero `H(s)`.
2. Với mỗi ứng viên `m`: chọn `L* ∈ khoảng Lv của bậc` sao cho `|ŵ(m, L, H) − T|` nhỏ nhất; hoà thì lấy L gần `Lv brief` hơn, rồi theo seed.
3. Lọc: giữ dòng có sai số ≤ dung sai; sắp theo sai số, giữ tối đa N dòng (hoà: RNG theo seed). Không dòng nào đạt → giữ dòng gần nhất, cờ `OutOfTolerance`.
4. **Dòng đã khoá** (tay hoặc lv khoá) giữ nguyên, không tính lại; ứng viên trùng con với dòng khoá bị bỏ.
5. Phần thưởng mỗi lv chép từ `ForestRules` (EXP / vàng thắng theo bậc, bậc rương theo độ sâu) để xem trong bảng; sửa tay được (khoá theo dòng). Không thêm luật thưởng mới.
6. RNG duy nhất: `System.Random(seed)` khởi tạo một lần, duyệt lv / bậc / roster theo thứ tự cố định (id). Cùng input + cùng cache → cùng output, từng byte (test).

### 5.3 Đo bằng bot (nút "Đo & hiệu chỉnh")
- Với mỗi cặp `(m, H)` xuất hiện trong bảng: đo `W` ở `L*`; nếu lệch > dung sai, đo thêm L±1, L±2 (W giảm theo L nên dừng khi bắt được khoảng chứa mục tiêu), tối đa 4 điểm / con / H. Sau đó chạy lại 5.2 với số đo (không đổi seed).
- Cập nhật `δm` = trung bình (Leff cần để công thức ra đúng số đo − Leff công thức), ghi vào roster để lần tạo sau đoán sát hơn.
- Ước lượng khối lượng: 31 con × ~3 điểm × 100 trận ≈ 9.300 trận (thêm khi đường Thường dốc: mỗi con thường cần 2–3 Lv). Việc đầu tiên của M3 là **đo ms / trận**; quá 3 phút thì chạy theo từng phần có thanh tiến trình, huỷ được, cache giữ phần đã đo.
- Cache: `Library/SlotFive/forest_sim_cache.json` (máy cục bộ, không lên git), khoá = (id quái, hash `MonsterDef`, L, H, hash `ProgressionRules` + `SlotFiveTuning` + `MetaRules`, số trận, seed gốc). Đổi tuning → khoá đổi → tự đo lại.

### 5.4 Output
- `ForestLevelTable` (ScriptableObject) `Assets/SlotFive/Progression/Forest/LT_Map01.asset`: settings, roster, `rows[]` (mỗi lv: số lv, độ sâu, Lv hero tham chiếu, mục tiêu theo bậc, `spawns[]` = {id quái, `MonsterDef`, bậc, Lv, trọng số, ŵ, W đo (hoặc −1), sai số, cờ, khoá}, phần thưởng), `king` (dòng lv cuối), `inputHash`, `generatedAt`.
- Báo cáo `Docs/SlotFive/levels/forest_<map>.md` + `.csv` (như `progression.md`): bảng mỗi lv × bậc (quái, Lv, mục tiêu, dự đoán, đo, cờ); bảng mỗi con (Lệch Lv, δm, Lv nó xuất hiện); tóm tắt mỗi bậc (trung bình có trọng số theo tỉ lệ gặp thật ở từng độ sâu so với mục tiêu); dòng cảnh báo (dòng ngoài dung sai, con không xuất hiện ở lv nào, trận trung bình > 150 nước).
- Cửa sổ: biểu đồ đường **mục tiêu vs dự đoán / đo theo lv** cho từng bậc (vẽ bằng `Handles.DrawAAPolyLine`, không thêm package), bảng dòng sửa được, nút: Tạo, Đo & hiệu chỉnh, Khoá / Mở lv, Khoá dòng, Xuất báo cáo, Gán vào scene.

### 5.5 Chỉnh tay rồi khoá
- Sửa Lv / trọng số / bỏ con ngay trong bảng; tick **Khoá** trên dòng hoặc cả lv. "Tạo lại" chỉ đụng dòng chưa khoá.
- Sửa tay mà chưa đo thì dòng hiện "chưa đo"; nút Đo chỉ đo dòng thiếu số.
- Asset lưu `inputHash`; khi tuning / roster đổi, cửa sổ và báo cáo ghi **"Cần đo lại"** (không tự sửa bảng).

### 5.6 Nối vào game
- `ForestWalk` nhận `IForestSpawnSource` (tuỳ chọn). Có nguồn: sau khi tung bậc, `Pick(step, tier, rng, beatenIds)` trả `ForestSpawn {Id, Level}`; `ForestRoll` thêm `MonsterId`; `roll.Level` = Lv của dòng. Không có nguồn (null) → hành vi cũ (`LevelOf`) để 9 test cũ vẫn đúng.
- Rương thưởng của Thủ Lĩnh / Yêu Vương lấy Lv của trận thay `Rules.ChiefLv / KingLv`.
- `SlotFiveGame`: thêm `public ForestLevelTable forestTable;` (ưu tiên hơn 4 ô `forestNormals...` cũ). `PickMonster` → tra `MonsterDef` theo `Pending.MonsterId`; `ForestFight` dùng **đúng** con của popup (sửa lỗi 1.6.1). `ForestWalk` seed lưu PlayerPrefs; `Pending` (bậc, Lv, id, bước) lưu / nạp (sửa 1.6.3).
- Gán `forestTable` vào `SlotFiveGame` trong scene qua menu build scene (đổi phải thấy trong Hierarchy / Inspector), do `unity-programmer` làm.

---

## 6. Kiến trúc code

| File | Lớp | Ghi chú |
|---|---|---|
| `Runtime/ForestRoster.cs` | `ForestRoster : ScriptableObject`, `RosterEntry {id, def, tier, zone, lvMin, lvMax, weight, excluded, deltaLv}`, `enum ForestZone {Edge, Middle, Deep, Any}` | dữ liệu |
| `Runtime/ForestLevelTable.cs` | `ForestLevelTable : ScriptableObject, IForestSpawnSource`, `ForestLevelRow`, `ForestSpawnEntry`, `ForestGenSettings` | dữ liệu + tra cứu runtime |
| `Runtime/ForestSpawn.cs` | `interface IForestSpawnSource`, `struct ForestSpawn` | thuần, không UnityEngine |
| `Runtime/MonsterDifficulty.cs` | `static RefHero(rules, meta, tuning, H)`, `Score(...)`, `LevelOffset(...)`, `EffectiveLevel(...)` | thuần (nhận `FighterStats`) |
| `Runtime/DifficultyOracle.cs` | `interface IDifficultyOracle { double WinPct(id, def, L, H); bool Measured(...) }`, `FormulaOracle`, `SimOracle` (bọc `EncounterRunner.Run`, cache trong bộ nhớ + `ISimCacheStore`) | thuần, test được |
| `Runtime/ForestLevelGenerator.cs` | `Generate(settings, roster, oracle, locked) → GenResult {rows, warnings}`, `Calibrate(...)`, `ToMarkdown / ToCsv` | thuần |
| `Runtime/ForestWalk.cs` (sửa) | thêm `Spawns`, `ForestRoll.MonsterId`, `beaten` ids | giữ API cũ |
| `Runtime/SlotFiveGame.Forest.cs` (sửa) | `forestTable`, tra theo id, lưu `Pending` + seed | view |
| `Editor/ForestLevelGeneratorWindow.cs` | cửa sổ, biểu đồ, nút | |
| `Editor/ForestLevelMenu.cs` | `Generate(path)`, `MeasurePart(...)`, `WriteReport()`, `CreateMap01Roster(overwrite:false)`, `JsonSimCacheStore` | gọi qua MCP được |
| `Tests/EditMode/ForestLevelTests.cs` | test mục 7 | dùng `FakeOracle` (bảng W cố định) |

Tham số tune: toàn bộ `ForestGenSettings` (mục 5.1) có `[Range]` / `[Min]` trong Inspector; hệ số quái trong `MonsterDef` (đã có `Range`); `ForestRules.NormalLvFrom/To...` giữ làm dự phòng.

Tạo 25 `MonsterDef` mới: `CreateMap01Roster` tạo từ bảng mục 2 vào `Progression/Monsters/Map01/`, **chỉ tạo khi thiếu** (không ghi đè số đã chỉnh), `portrait` gán khi có file sprite đã nhập (25 ảnh forest_v2 cần nhập qua `ForestArtImport` / skill char-sprite sau khi có trên máy).

---

## 7. Tiêu chí nghiệm thu (EditMode, theo thứ tự phụ thuộc)

**M1. Roster map 1**
- `ForestRoster_Map01` có đúng 31 dòng: 24 Thường (8 mỗi vùng), 3 Tinh Anh, 3 Thủ Lĩnh, 1 Yêu Vương; id duy nhất; mọi dòng có `def` khác null; Thủ Lĩnh / Yêu Vương có `isBoss`.
- 6 con cũ giữ đúng hệ số trong asset hiện tại (so từng trường).
- Báo cáo liệt kê con thiếu `portrait` (cảnh báo, không fail).

**M2. Hero tham chiếu + điểm khó**
- `RefHero(5)` = `HeroStatCalc.Preview` với điểm chia đều (so số).
- Quái x1 cùng Lv với hero không điểm: `S` = ln(440/450) ± 0,001 (chỉ khác máu gốc). `LevelOffset(quái x1) = 0`.
- `S` tăng nghiêm ngặt theo L; tăng khi tăng hp×, công×, giáp, né, chí mạng; `LevelOffset` không đổi khi L đổi (±0,05).

**M3. Oracle**
- `SimOracle.WinPct` bằng đúng `EncounterRunner.Run(...).WinRatePct` cùng seed / số trận; gọi lần 2 không chạy trận (đếm lần chạy = 0); đổi một trường tuning → khoá cache đổi.
- `FormulaOracle` giảm đơn điệu theo L; nội suy giữa 2 điểm đo nằm giữa 2 số đo.
- Ghi số ms / trận đo được vào báo cáo (không fail).

**M4. Bộ tạo bảng** (dùng `FakeOracle`)
- Cùng input + seed → bảng giống hệt (so CSV); seed khác vẫn giữ mọi ràng buộc dưới đây.
- Mỗi dòng: bậc đúng, Lv trong khoảng của bậc, quái Thường thuộc vùng của độ sâu (± chồng mép); lv cuối chỉ có Yêu Vương.
- Khi Fake có nghiệm: mọi dòng sai số ≤ dung sai; khi Fake không có nghiệm: dòng gần nhất + cờ `OutOfTolerance`, không ném lỗi.
- Dòng / lv khoá giữ nguyên qua "Tạo lại" với seed khác.
- Kiểu Cố định, N = 5: Thủ Lĩnh đúng ở lv 5, 10, …, Yêu Vương ở lv cuối, không con nào lặp ở 2 lv liền nhau.
- Mỗi con của roster (không bị loại) xuất hiện ở ít nhất 1 lv, hoặc có trong cảnh báo.

**M5. Asset bảng + báo cáo**
- Lưu / nạp `ForestLevelTable` giữ nguyên mọi dòng; `inputHash` đổi khi đổi roster / tuning / settings, không đổi khi chỉ đổi cờ khoá.
- CSV có đủ cột (lv, độ sâu, bậc, id, Lv, trọng số, mục tiêu, dự đoán, đo, sai số, cờ, khoá); Markdown có bảng tóm tắt theo bậc.

**M6. Nối vào ForestWalk / Forest view**
- `ForestWalk` không nguồn: 9 test `ForestWalkTests` cũ vẫn đạt (không sửa test).
- Có nguồn: 1.000 lượt quay seed cố định → mọi trận có `MonsterId` thuộc pool của (bước, bậc) và `Level` đúng dòng; tần suất từng con trong pool lệch ≤ 5 điểm % so với trọng số (chưa tính ưu tiên chưa thắng); con chưa thắng ở Tinh Anh / Thủ Lĩnh ra nhiều hơn.
- Cùng seed → cùng chuỗi trận. `Pending` lưu / nạp giữ nguyên id, Lv, bước.
- Con trong trận = con trên popup (test view: gọi `ShowMonsterPopup` rồi `ForestFight`, so `Encounter.Monster`).
- Rương Thủ Lĩnh mang Lv của trận.

**M7. Editor tool**
- `ForestLevelMenu.Generate(path)` chạy được không cần mở cửa sổ, tạo asset + báo cáo; gọi 2 lần ra cùng file.
- Cửa sổ: duyệt qua ảnh chụp (biểu đồ, bảng, nút khoá) — người duyệt là art lead, không có test tự động.

**M8. Nghiệm thu cân bằng** (`Category("BalanceTarget")`, chạy riêng vì lâu)
- 200 trận mỗi dòng của `LT_Map01`: mỗi dòng trong ±dung sai của mục tiêu; trung bình theo bậc (trọng số theo tỉ lệ gặp ở từng độ sâu): Thường 85 ± 3, Tinh Anh 65 ± 5, Thủ Lĩnh 45 ± 5, Yêu Vương 30 ± 5; không dòng nào có `Chưa xong` > 5% hay trung bình > 150 nước.
- Test tự động **không** kết luận trận có vui / đa dạng không: art lead chơi thử một lượt đi trọn 30 bước và đánh giá cảm giác "càng sâu càng khó", sự khác biệt giữa các con.

Thứ tự làm: M1 → M2 → M3 → M4 → M5 → M6 → M7 → M8 (M6 làm được song song sau M5).

---

## 8. Câu hỏi mở cho art lead

1. **"lv" nghĩa là gì?** Mặc định: lv = mỗi bước rừng (1..30), mỗi lv có pool quái theo bậc, Lv quái hiển thị do tool chọn theo độ khó từng con. (Khác: lv = Lv quái, tức chỉ gán quái vào các mốc Lv 3..25 của brief 2.4.)
2. **Bậc quái vẫn ngẫu nhiên theo độ sâu (brief 2.3) hay cố định?** Mặc định: giữ ngẫu nhiên + bảo hiểm Thủ Lĩnh; kiểu "Thủ Lĩnh mỗi N lv, Yêu Vương cuối" có trong tool nhưng tắt.
3. **Hai con cùng một bước có Lv hiện khác nhau** (ví dụ Thỏ Bông Lv 6, Sâu Kén Lv 3) để cùng độ khó, có được không? Mặc định: được, trong khoảng Lv của bậc (Thường 1–12, Tinh Anh 9–14, Thủ Lĩnh 13–20, Yêu Vương 22–28).
4. **Quái thường khó dần theo độ sâu (90% → 80%) hay phẳng 85%?** Mặc định: dốc 90 → 80 (trung bình 85).
5. **Hero tham chiếu**: Lv 5 cố định cả rừng hay tăng theo EXP dự kiến (5 → 7)? Mặc định: cố định Lv 5, chưa đồ, điểm chia đều (an toàn: người chơi lên cấp thấy dễ hơn).

---

## Phụ lục: ghi chú cho đội
- Số hệ số mục 2 tính bằng script nháp ngoài repo theo đúng công thức mục 4.2 (hero lv 5 **chưa cộng điểm gốc**, quái Lv 5; với `RefHero` có điểm, Lệch Lv dịch nhẹ); khi có code, `MonsterDifficulty` là nguồn sự thật.
- Số đo map 1 trong `map01.md` là trước các đổi của commit 53710a4 (khiên, lượt thêm cộng dồn): M8 sẽ đo lại hết, kể cả 6 con cũ.
- Ảnh `Docs/UI/monsters-map01/forest_v2/` cần chép sang máy này (hoặc sao lưu Drive) trước khi nhập sprite; tên file 24 con thường nên ghi vào brief mục 4.
- Theo `CLAUDE.md`, tạo file mới thì cập nhật `MAP.md` (phiên điều phối làm, agent này chỉ được ghi một file).
