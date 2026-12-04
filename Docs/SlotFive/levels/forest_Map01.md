# Bảng lv rừng: Rừng Sương (Map 1)

Tạo bởi **Slot Five → Forest Level Generator** (`ForestLevelMenu.Generate`). Hero tham chiếu: chưa đồ, điểm tự do chia đều, Lv 5 → 5 theo bước. Quái thường nhân máu x0.8, công x0.8 (bậc khác x1). Bot 100 trận / điểm đo; dung sai ±5 điểm %.

Tạo lúc 2026-12-04 09:32, inputHash `a74659e2`, bot 16.3 ms / trận (lần đo gần nhất).

Luật gặp (art lead 2026-12-03): quái Thường gặp lại được nhiều lần. Mỗi Tinh Anh / Thủ Lĩnh chỉ gặp **1 lần mỗi lượt đi rừng** (cả map, xoá khi reset rừng); chỉ tính "đã gặp" khi **thắng**, thua thì còn gặp lại. Bậc hết con thì rơi xuống bậc dưới (Thủ Lĩnh → Tinh Anh → Thường). Mỗi con đặc biệt nằm ở đúng 1 dải bước. Yêu Vương luôn ở bước cuối.

### Thử thách cũ (trước bảng, đo bằng cùng bot)

| Bậc (cũ) | Quái | Lv | Thắng |
|---|---|---:|---:|
| Thường, độ sâu 10% | Nấm Sương | 4 | 79% |
| Thường, độ sâu 50% | Đom Đóm Ma | 5 | 81% |
| Thường, độ sâu 50% | Rùa Rêu | 5 | 87% |
| Thường, độ sâu 90% | Sói Gai | 7 | 87% |
| Thường, độ sâu 90% | Bọ Ngựa Lá | 7 | 83% |
| Tinh Anh | Nấm Sương | 11 | 47% |
| Tinh Anh | Đom Đóm Ma | 11 | 44% |
| Tinh Anh | Rùa Rêu | 11 | 60% |
| Tinh Anh | Sói Gai | 11 | 62% |
| Tinh Anh | Bọ Ngựa Lá | 11 | 62% |
| Thủ Lĩnh | Thần Lộc Sương | 16 | 54% |
| Yêu Vương | Thần Lộc Sương | 25 | 29% |

Trung bình cũ: Thường 83.4%, Tinh Anh 55%, Thủ Lĩnh 54%, Yêu Vương 29% (hero Lv 5, 100 trận / dòng).


## Tóm tắt theo bậc (trung bình có trọng số theo tỉ lệ gặp ở từng bước)

| Bậc | Mục tiêu | Dự đoán | Đo (dòng đã đo) | Dòng đã đo | Dòng ngoài dung sai |
|---|---:|---:|---:|---:|---:|
| Thường | 92.3% | 93.3% | 93.3% | 116/116 | 0 |
| Tinh Anh | 55% | 53.8% | 53.8% | 25/25 | 5 |
| Thủ Lĩnh | 54% | 55.4% | 55.4% | 19/19 | 0 |
| Yêu Vương | 30% | 31.4% | chưa đo | 0/1 | 0 |

## Tỉ lệ thắng theo dải bước (quái thường, trung bình theo trọng số dòng)

| Dải bước | Mục tiêu | Dự đoán | Đo |
|---|---:|---:|---:|
| 1–5 | 94.6% | 95% | 95% (20/20) |
| 6–10 | 93.5% | 93.7% | 93.7% (20/20) |
| 11–15 | 92.4% | 93.5% | 93.5% (20/20) |
| 16–20 | 91.4% | 91.7% | 91.7% (20/20) |
| 21–25 | 90.3% | 92.7% | 92.7% (20/20) |
| 26–29 | 89.3% | 92.1% | 92.1% (16/16) |

## Tỉ lệ gặp theo bước: cũ (ForestRules) → mới (bảng)

Trong các sự kiện "Quái" (40% lượt quay, không đổi). Chưa tính bảo hiểm Thủ Lĩnh (từ 80% độ sâu, khi chưa thắng Thủ Lĩnh nào, quái kế tiếp là Thủ Lĩnh; giữ nguyên).

| Bước | Độ sâu | Thường cũ → mới | Tinh Anh cũ → mới | Thủ Lĩnh cũ → mới |
|---:|---:|---|---|---|
| 1 | 3.3% | 98.7% → **100%** | 1.3% → **0%** | 0% → **0%** |
| 2 | 6.7% | 97.3% → **100%** | 2.7% → **0%** | 0% → **0%** |
| 3 | 10% | 96% → **100%** | 4% → **0%** | 0% → **0%** |
| 4 | 13.3% | 94.7% → **100%** | 5.3% → **0%** | 0% → **0%** |
| 5 | 16.7% | 93.3% → **99.9%** | 6.7% → **0.1%** | 0% → **0%** |
| 6 | 20% | 92% → **99.6%** | 8% → **0.4%** | 0% → **0%** |
| 7 | 23.3% | 90.7% → **99.1%** | 9.3% → **0.9%** | 0% → **0%** |
| 8 | 26.7% | 88.9% → **98.5%** | 10.7% → **1.5%** | 0.5% → **0%** |
| 9 | 30% | 86.6% → **97.8%** | 12% → **2.2%** | 1.4% → **0%** |
| 10 | 33.3% | 84.3% → **97%** | 13.3% → **3%** | 2.3% → **0%** |
| 11 | 36.7% | 82.1% → **96.1%** | 14.7% → **3.9%** | 3.3% → **0.1%** |
| 12 | 40% | 79.8% → **94.8%** | 16% → **4.8%** | 4.2% → **0.4%** |
| 13 | 43.3% | 77.5% → **93.4%** | 17.3% → **5.8%** | 5.1% → **0.8%** |
| 14 | 46.7% | 75.3% → **91.8%** | 18.7% → **6.8%** | 6.1% → **1.4%** |
| 15 | 50% | 73% → **90.1%** | 20% → **7.9%** | 7% → **2%** |
| 16 | 53.3% | 70.7% → **88.2%** | 21.3% → **9.1%** | 7.9% → **2.7%** |
| 17 | 56.7% | 68.5% → **86.2%** | 22.7% → **10.3%** | 8.9% → **3.5%** |
| 18 | 60% | 66.2% → **84.2%** | 24% → **11.6%** | 9.8% → **4.3%** |
| 19 | 63.3% | 63.9% → **82%** | 25.3% → **12.9%** | 10.7% → **5.2%** |
| 20 | 66.7% | 61.7% → **79.7%** | 26.7% → **14.2%** | 11.7% → **6.1%** |
| 21 | 70% | 59.4% → **77.3%** | 28% → **15.6%** | 12.6% → **7.1%** |
| 22 | 73.3% | 57.1% → **74.8%** | 29.3% → **17.1%** | 13.5% → **8.2%** |
| 23 | 76.7% | 54.9% → **72.2%** | 30.7% → **18.5%** | 14.5% → **9.2%** |
| 24 | 80% | 52.6% → **69.6%** | 32% → **20.1%** | 15.4% → **10.4%** |
| 25 | 83.3% | 50.3% → **66.8%** | 33.3% → **21.6%** | 16.3% → **11.5%** |
| 26 | 86.7% | 48.1% → **64%** | 34.7% → **23.2%** | 17.3% → **12.8%** |
| 27 | 90% | 45.8% → **61.1%** | 36% → **24.9%** | 18.2% → **14%** |
| 28 | 93.3% | 43.5% → **58.2%** | 37.3% → **26.5%** | 19.1% → **15.3%** |
| 29 | 96.7% | 41.3% → **55.1%** | 38.7% → **28.3%** | 20.1% → **16.6%** |
| 30 | 100% | Yêu Vương 100% | | |

## Bảng theo bước

Mỗi ô: `id Lv (trọng số) dự đoán / đo`. ⚠ = ngoài dung sai, 🔒 = khoá.

| Bước | Hero | Mục tiêu T / TA / TL | Thường | Tinh Anh | Thủ Lĩnh / Yêu Vương |
|---:|---:|---|---|---|---|
| 1 | 5 | 95 / 55 / 54 | n08_sau_ken_ngu Lv11 (1) 94/94<br>n04_oc_sen_den Lv7 (1) 96/96<br>n02_dom_dom_ma Lv7 (1) 96/96<br>n05_chuot_hat_de Lv7 (1) 95/95 |  |  |
| 2 | 5 | 94.8 / 55 / 54 | n08_sau_ken_ngu Lv11 (1) 94/94<br>n04_oc_sen_den Lv7 (1) 96/96<br>n02_dom_dom_ma Lv7 (1) 96/96<br>n05_chuot_hat_de Lv7 (1) 95/95 |  |  |
| 3 | 5 | 94.6 / 55 / 54 | n08_sau_ken_ngu Lv11 (1) 94/94<br>n04_oc_sen_den Lv7 (1) 96/96<br>n02_dom_dom_ma Lv7 (1) 96/96<br>n05_chuot_hat_de Lv7 (1) 95/95 |  |  |
| 4 | 5 | 94.4 / 55 / 54 | n04_oc_sen_den Lv11 (1) 93/93<br>n02_dom_dom_ma Lv7 (1) 96/96<br>n05_chuot_hat_de Lv8 (1) 94/94<br>n07_buom_phan_tim Lv7 (1) 95/95 |  |  |
| 5 | 5 | 94.1 / 55 / 54 | n02_dom_dom_ma Lv7 (1) 96/96<br>n05_chuot_hat_de Lv8 (1) 94/94<br>n07_buom_phan_tim Lv7 (1) 95/95<br>n06_ech_la_sen Lv7 (1) 94/94 | e27_ung_gio_bac Lv27 (1) 53/53 |  |
| 6 | 5 | 93.9 / 55 / 54 | n05_chuot_hat_de Lv8 (1) 94/94<br>n07_buom_phan_tim Lv7 (1) 95/95<br>n06_ech_la_sen Lv7 (1) 94/94<br>n01_nam_suong Lv6 (1) 94/94 | e27_ung_gio_bac Lv27 (1) 53/53 |  |
| 7 | 5 | 93.7 / 55 / 54 | n07_buom_phan_tim Lv7 (1) 95/95<br>n06_ech_la_sen Lv7 (1) 94/94<br>n01_nam_suong Lv6 (1) 94/94<br>n03_tho_bong_suong Lv7 (1) 93/93 | e27_ung_gio_bac Lv27 (1) 53/53 |  |
| 8 | 5 | 93.5 / 55 / 54 | n07_buom_phan_tim Lv7 (1) 95/95<br>n06_ech_la_sen Lv7 (1) 94/94<br>n01_nam_suong Lv6 (1) 94/94<br>n03_tho_bong_suong Lv7 (1) 93/93 | e27_ung_gio_bac Lv27 (1) 53/53 |  |
| 9 | 5 | 93.3 / 55 / 54 | n06_ech_la_sen Lv8 (1) 93/93<br>n01_nam_suong Lv7 (1) 93/93<br>n03_tho_bong_suong Lv7 (1) 93/93<br>n15_goc_cay_biet_di Lv11 (1) 93/93 | e27_ung_gio_bac Lv27 (1) 53/53 |  |
| 10 | 5 | 93.1 / 55 / 54 | n01_nam_suong Lv7 (1) 93/93<br>n03_tho_bong_suong Lv7 (1) 93/93<br>n15_goc_cay_biet_di Lv11 (1) 93/93<br>n09_rua_reu Lv11 (1) 94/94 | e27_ung_gio_bac Lv27 (1) 53/53 |  |
| 11 | 5 | 92.9 / 55 / 54 | n03_tho_bong_suong Lv7 (1) 93/93<br>n15_goc_cay_biet_di Lv11 (1) 93/93<br>n09_rua_reu Lv11 (1) 94/94<br>n14_ran_day_leo Lv11 (1) 93/93 | e27_ung_gio_bac Lv27 (1) 53/53 | b30_nhen_chua_to_suong Lv34 (1) 55/55 |
| 12 | 5 | 92.6 / 55 / 54 | n15_goc_cay_biet_di Lv11 (1) 93/93<br>n09_rua_reu Lv11 (1) 94/94<br>n14_ran_day_leo Lv11 (1) 93/93<br>n10_soi_gai Lv11 (1) 93/93 | e27_ung_gio_bac Lv27 (1) 53/53 | b30_nhen_chua_to_suong Lv34 (1) 55/55 |
| 13 | 5 | 92.4 / 55 / 54 | n15_goc_cay_biet_di Lv11 (1) 93/93<br>n09_rua_reu Lv11 (1) 94/94<br>n14_ran_day_leo Lv11 (1) 93/93<br>n10_soi_gai Lv11 (1) 93/93 | e27_ung_gio_bac Lv27 (1) 53/53 | b30_nhen_chua_to_suong Lv34 (1) 55/55 |
| 14 | 5 | 92.2 / 55 / 54 | n09_rua_reu Lv11 (1) 94/94<br>n14_ran_day_leo Lv11 (1) 93/93<br>n10_soi_gai Lv11 (1) 93/93<br>n13_doi_suong Lv7 (1) 96/96 | e27_ung_gio_bac Lv27 (1) 53/53 | b30_nhen_chua_to_suong Lv34 (1) 55/55 |
| 15 | 5 | 92 / 55 / 54 | n14_ran_day_leo Lv11 (1) 93/93<br>n10_soi_gai Lv11 (1) 93/93<br>n13_doi_suong Lv7 (1) 96/96<br>n11_cu_mat_ngoc Lv11 (1) 92/92 | e27_ung_gio_bac Lv27 (1) 53/53 | b30_nhen_chua_to_suong Lv34 (1) 55/55 |
| 16 | 5 | 91.8 / 55 / 54 | n10_soi_gai Lv11 (1) 93/93<br>n13_doi_suong Lv11 (1) 88/88<br>n11_cu_mat_ngoc Lv11 (1) 92/92<br>n12_nhim_gai_reu Lv12 (1) 93/93 | e27_ung_gio_bac Lv27 (1) 53/53 | b30_nhen_chua_to_suong Lv34 (1) 55/55 |
| 17 | 5 | 91.6 / 55 / 54 | n13_doi_suong Lv11 (1) 88/88<br>n11_cu_mat_ngoc Lv11 (1) 92/92<br>n12_nhim_gai_reu Lv12 (1) 93/93<br>n16_cao_lua_ma Lv11 (1) 92/92 | e27_ung_gio_bac Lv27 (1) 53/53 | b30_nhen_chua_to_suong Lv34 (1) 55/55 |
| 18 | 5 | 91.4 / 55 / 54 | n13_doi_suong Lv11 (1) 88/88<br>n11_cu_mat_ngoc Lv12 (1) 91/91<br>n12_nhim_gai_reu Lv12 (1) 93/93<br>n16_cao_lua_ma Lv11 (1) 92/92 | e27_ung_gio_bac Lv27 (1) 53/53 | b30_nhen_chua_to_suong Lv34 (1) 55/55 |
| 19 | 5 | 91.1 / 55 / 54 | n11_cu_mat_ngoc Lv12 (1) 91/91<br>n12_nhim_gai_reu Lv12 (1) 93/93<br>n16_cao_lua_ma Lv11 (1) 92/92<br>n20_bo_canh_cung_da Lv11 (1) 94/94 | e27_ung_gio_bac Lv27 (1) 53/53 | b30_nhen_chua_to_suong Lv34 (1) 55/55 |
| 20 | 5 | 90.9 / 55 / 54 | n12_nhim_gai_reu Lv12 (1) 93/93<br>n16_cao_lua_ma Lv11 (1) 92/92<br>n20_bo_canh_cung_da Lv11 (1) 94/94<br>n22_hon_den_long Lv11 (1) 89/89 | e27_ung_gio_bac Lv27 (1) 53/53 | b30_nhen_chua_to_suong Lv34 (1) 55/55 |
| 21 | 5 | 90.7 / 55 / 54 | n16_cao_lua_ma Lv11 (1) 92/92<br>n20_bo_canh_cung_da Lv11 (1) 94/94<br>n22_hon_den_long Lv11 (1) 89/89<br>n17_bo_ngua_la Lv11 (1) 94/94 | e25_soi_dau_dan_suong Lv26 (1) 49/49 ⚠ | b28_than_loc_suong Lv30 (1) 54/54 |
| 22 | 5 | 90.5 / 55 / 54 | n20_bo_canh_cung_da Lv11 (1) 94/94<br>n22_hon_den_long Lv11 (1) 89/89<br>n17_bo_ngua_la Lv11 (1) 94/94<br>n18_nhen_to_bac Lv11 (1) 94/94 | e25_soi_dau_dan_suong Lv26 (1) 49/49 ⚠ | b28_than_loc_suong Lv30 (1) 54/54 |
| 23 | 5 | 90.3 / 55 / 54 | n20_bo_canh_cung_da Lv11 (1) 94/94<br>n22_hon_den_long Lv11 (1) 89/89<br>n17_bo_ngua_la Lv11 (1) 94/94<br>n18_nhen_to_bac Lv11 (1) 94/94 | e25_soi_dau_dan_suong Lv26 (1) 49/49 ⚠ | b28_than_loc_suong Lv30 (1) 54/54 |
| 24 | 5 | 90.1 / 55 / 54 | n22_hon_den_long Lv11 (1) 89/89<br>n17_bo_ngua_la Lv11 (1) 94/94<br>n18_nhen_to_bac Lv11 (1) 94/94<br>n23_lon_rung_reu Lv11 (1) 92/92 | e25_soi_dau_dan_suong Lv26 (1) 49/49 ⚠ | b29_gau_co_thu Lv15 (1) 56/56 🔒 |
| 25 | 5 | 89.9 / 55 / 54 | n17_bo_ngua_la Lv11 (1) 94/94<br>n18_nhen_to_bac Lv11 (1) 94/94<br>n23_lon_rung_reu Lv11 (1) 92/92<br>n19_qua_bong Lv11 (1) 93/93 | e25_soi_dau_dan_suong Lv26 (1) 49/49 ⚠ | b29_gau_co_thu Lv15 (1) 56/56 🔒 |
| 26 | 5 | 89.6 / 55 / 54 | n18_nhen_to_bac Lv11 (1) 94/94<br>n23_lon_rung_reu Lv11 (1) 92/92<br>n19_qua_bong Lv11 (1) 93/93<br>n24_ma_suong_ao_choang Lv11 (1) 91/91 | e26_ba_nam_co_thu Lv25 (1) 59/59 | b29_gau_co_thu Lv15 (1) 56/56 🔒 |
| 27 | 5 | 89.4 / 55 / 54 | n23_lon_rung_reu Lv11 (1) 92/92<br>n19_qua_bong Lv11 (1) 93/93<br>n24_ma_suong_ao_choang Lv11 (1) 91/91<br>n21_hoa_an_thit Lv10 (1) 92/92 | e26_ba_nam_co_thu Lv25 (1) 59/59 | b29_gau_co_thu Lv15 (1) 56/56 🔒 |
| 28 | 5 | 89.2 / 55 / 54 | n23_lon_rung_reu Lv11 (1) 92/92<br>n19_qua_bong Lv11 (1) 93/93<br>n24_ma_suong_ao_choang Lv11 (1) 91/91<br>n21_hoa_an_thit Lv10 (1) 92/92 | e26_ba_nam_co_thu Lv25 (1) 59/59 | b29_gau_co_thu Lv15 (1) 56/56 🔒 |
| 29 | 5 | 89 / 55 / 54 | n23_lon_rung_reu Lv11 (1) 92/92<br>n19_qua_bong Lv11 (1) 93/93<br>n24_ma_suong_ao_choang Lv11 (1) 91/91<br>n21_hoa_an_thit Lv10 (1) 92/92 | e26_ba_nam_co_thu Lv25 (1) 59/59 | b29_gau_co_thu Lv15 (1) 56/56 🔒 |
| 30 | 5 | YV 30 |  |  | y31_hac_moc_yeu_vuong Lv42 (1) 31.4/– |

## Roster (độ khó từng con)

Lệch Lv = công thức (spec 4.2), so với quái x1 cùng Lv, đã nhân hệ số bậc. "Dễ" = tỉ lệ thắng dự đoán trung bình trên khoảng Lv của bậc (cao = dễ). Xuất hiện = các bước có trong bảng.

| Id | Tên | Bậc | Vùng | Tâm vùng | Lệch Lv | Dễ | Lv | Xuất hiện | Ảnh | Ghi chú |
|---|---|---|---|---:|---:|---:|---|---|---|---|
| n01_nam_suong | Nấm Sương | Thường | Edge | 27.1% | -0.2 | 93.5% | 6–7 | 6–10 | thật | quái nền |
| n02_dom_dom_ma | Đom Đóm Ma | Thường | Edge | 10.4% | -1.6 | 95.4% | 7 | 1–5 | thật | né cao |
| n03_tho_bong_suong | Thỏ Bông Sương | Thường | Edge | 31.3% | -6.0 | 92.4% | 7 | 7–11 | thật | máu thấp, công cao |
| n04_oc_sen_den | Ốc Sên Đèn | Thường | Edge | 6.3% | -4.2 | 96.3% | 7–11 | 1–4 | thật | giáp nhẹ |
| n05_chuot_hat_de | Chuột Hạt Dẻ | Thường | Edge | 14.6% | -1.6 | 95.3% | 7–8 | 1–6 | thật | né nhẹ |
| n06_ech_la_sen | Ếch Lá Sen | Thường | Edge | 22.9% | +0.3 | 94.5% | 7–8 | 5–9 | thật | quái nền 2 |
| n07_buom_phan_tim | Bướm Phấn Tím | Thường | Edge | 18.8% | -2.4 | 94.5% | 7 | 4–8 | thật | né |
| n08_sau_ken_ngu | Sâu Kén Ngủ | Thường | Edge | 2.1% | +0.3 | 98.1% | 11 | 1–3 | thật | máu cao, công thấp |
| n09_rua_reu | Rùa Rêu | Thường | Middle | 39.6% | -5.1 | 95.7% | 11 | 10–14 | thật | giáp |
| n10_soi_gai | Sói Gai | Thường | Middle | 47.9% | -8.3 | 95.6% | 11 | 12–16 | thật | chí mạng |
| n11_cu_mat_ngoc | Cú Mắt Ngọc | Thường | Middle | 56.3% | -5.4 | 94.5% | 11–12 | 15–19 | thật | chính xác |
| n12_nhim_gai_reu | Nhím Gai Rêu | Thường | Middle | 60.4% | -6.5 | 94% | 12 | 16–20 | thật | giáp + chí mạng nhẹ |
| n13_doi_suong | Dơi Sương | Thường | Middle | 52.1% | -1.6 | 95.5% | 7–11 | 14–18 | thật | né |
| n14_ran_day_leo | Rắn Dây Leo | Thường | Middle | 43.8% | -7.7 | 95.6% | 11 | 11–15 | thật | chí mạng |
| n15_goc_cay_biet_di | Gốc Cây Biết Đi | Thường | Middle | 35.4% | -1.9 | 97.3% | 11 | 9–13 | thật | máu + giáp, chậm |
| n16_cao_lua_ma | Cáo Lửa Ma | Thường | Middle | 64.6% | -5.5 | 93.7% | 11 | 17–21 | thật | chí mạng + né nhẹ |
| n17_bo_ngua_la | Bọ Ngựa Lá | Thường | Deep | 77.1% | -6.3 | 94.9% | 11 | 21–25 | thật | chính xác |
| n18_nhen_to_bac | Nhện Tơ Bạc | Thường | Deep | 81.3% | -6.3 | 94.9% | 11 | 22–26 | thật | chính xác + giáp nhẹ |
| n19_qua_bong | Quạ Bóng | Thường | Deep | 89.6% | -5.6 | 94.7% | 11 | 25–29 | thật | né + chí mạng |
| n20_bo_canh_cung_da | Bọ Cánh Cứng Đá | Thường | Deep | 68.8% | -4.6 | 96.6% | 11 | 19–23 | thật | giáp cao |
| n21_hoa_an_thit | Hoa Ăn Thịt | Thường | Deep | 97.9% | -3.6 | 92.5% | 10 | 27–29 | thật | công cao |
| n22_hon_den_long | Hồn Đèn Lồng | Thường | Deep | 72.9% | -3.1 | 95.6% | 11 | 20–24 | thật | né cao |
| n23_lon_rung_reu | Lợn Rừng Rêu | Thường | Deep | 85.4% | +1.8 | 94.8% | 11 | 24–29 | thật | máu + công |
| n24_ma_suong_ao_choang | Ma Sương Áo Choàng | Thường | Deep | 93.8% | -6.0 | 94.4% | 11 | 26–29 | thật | chính xác + né |
| e25_soi_dau_dan_suong | Sói Đầu Đàn Sương | Tinh Anh | Any |  | +6.1 | 70.5% | 26 | 21–25 | thật | Tinh Anh |
| e26_ba_nam_co_thu | Bà Nấm Cổ Thụ | Tinh Anh | Any |  | +5.3 | 69.7% | 25 | 26–29 | thật | Tinh Anh |
| e27_ung_gio_bac | Ưng Gió Bạc | Tinh Anh | Any |  | +4.3 | 74.1% | 27 | 5–20 | thật | Tinh Anh |
| b28_than_loc_suong | Thần Lộc Sương | Thủ Lĩnh | Any |  | -1.3 | 66.2% | 30 | 21–23 | thật | Thủ Lĩnh |
| b29_gau_co_thu | Gấu Cổ Thụ | Thủ Lĩnh | Any |  | +2.4 | 62.1% | 15 | 24–29 | thật | Thủ Lĩnh; khoá tay Lv15 (đo lại 250 trận seed 1001: Lv15 56%, Lv16 48.4%; 100 trận cho Lv14-15 61% do nhiễu) |
| b30_nhen_chua_to_suong | Nhện Chúa Tơ Sương | Thủ Lĩnh | Any |  | -4.4 | 71.5% | 34 | 11–20 | thật | Thủ Lĩnh |
| y31_hac_moc_yeu_vuong | Hắc Mộc Yêu Vương | Yêu Vương | Any |  | -1.2 | 39.2% | 42 | 30–30 | thật | Yêu Vương |

## Cảnh báo

- Bước 21 Tinh Anh e25_soi_dau_dan_suong Lv26: dự đoán 49% vs mục tiêu 55% (ngoài ±5)
- Bước 22 Tinh Anh e25_soi_dau_dan_suong Lv26: dự đoán 49% vs mục tiêu 55% (ngoài ±5)
- Bước 23 Tinh Anh e25_soi_dau_dan_suong Lv26: dự đoán 49% vs mục tiêu 55% (ngoài ±5)
- Bước 24 Tinh Anh e25_soi_dau_dan_suong Lv26: dự đoán 49% vs mục tiêu 55% (ngoài ±5)
- Bước 25 Tinh Anh e25_soi_dau_dan_suong Lv26: dự đoán 49% vs mục tiêu 55% (ngoài ±5)
