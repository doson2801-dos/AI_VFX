# Bảng lv rừng: Rừng Sương (Map 1)

Tạo bởi **Slot Five → Forest Level Generator** (`ForestLevelMenu.Generate`). Hero tham chiếu: chưa đồ, điểm tự do chia đều, Lv 1 → 14 theo bước. Quái thường nhân máu x0.8, công x0.8 (bậc khác x1). Bot 100 trận / điểm đo; dung sai ±5 điểm %.

Tạo lúc 2026-12-04 11:56, inputHash `6568230b`, bot 11.2 ms / trận (lần đo gần nhất).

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
| Thường | 81.9% | 82.7% | 82.6% | 495/495 | 15 |
| Tinh Anh | 35% | 36.4% | 36.4% | 84/84 | 0 |
| Thủ Lĩnh | 20% | 21.1% | 21.1% | 64/64 | 0 |
| Yêu Vương | 8% | 10% | 10% | 1/1 | 0 |

## Tỉ lệ thắng theo dải bước (quái thường, trung bình theo trọng số dòng)

| Dải bước | Mục tiêu | Dự đoán | Đo |
|---|---:|---:|---:|
| 1–5 | 89.6% | 88.5% | 88.4% (25/25) |
| 6–10 | 88.7% | 88.5% | 88.4% (25/25) |
| 11–15 | 87.8% | 87.4% | 87.3% (25/25) |
| 16–20 | 86.9% | 85.8% | 85.7% (25/25) |
| 21–25 | 86% | 86% | 86% (25/25) |
| 26–30 | 85% | 85.2% | 85.2% (25/25) |
| 31–35 | 84.1% | 85.2% | 85% (25/25) |
| 36–40 | 83.2% | 85.3% | 85.2% (25/25) |
| 41–45 | 82.3% | 85.5% | 85.4% (25/25) |
| 46–50 | 81.4% | 83.6% | 83.6% (25/25) |
| 51–55 | 80.4% | 83.5% | 83.5% (25/25) |
| 56–60 | 79.5% | 81.2% | 81.2% (25/25) |
| 61–65 | 78.6% | 79.9% | 79.9% (25/25) |
| 66–70 | 77.7% | 80.5% | 80.5% (25/25) |
| 71–75 | 76.8% | 78.5% | 78.5% (25/25) |
| 76–80 | 75.9% | 76.6% | 76.6% (25/25) |
| 81–85 | 74.9% | 75.1% | 75.1% (25/25) |
| 86–90 | 74% | 73.7% | 73.7% (25/25) |
| 91–95 | 73.1% | 72.3% | 72.3% (25/25) |
| 96–99 | 72.3% | 71.9% | 71.9% (20/20) |

## Tỉ lệ gặp theo bước: cũ (ForestRules) → mới (bảng)

Trong các sự kiện "Quái" (40% lượt quay, không đổi). Chưa tính bảo hiểm Thủ Lĩnh (từ 80% độ sâu, khi chưa thắng Thủ Lĩnh nào, quái kế tiếp là Thủ Lĩnh; giữ nguyên).

| Bước | Độ sâu | Thường cũ → mới | Tinh Anh cũ → mới | Thủ Lĩnh cũ → mới |
|---:|---:|---|---|---|
| 1 | 1% | 99.6% → **100%** | 0.4% → **0%** | 0% → **0%** |
| 2 | 2% | 99.2% → **100%** | 0.8% → **0%** | 0% → **0%** |
| 3 | 3% | 98.8% → **100%** | 1.2% → **0%** | 0% → **0%** |
| 4 | 4% | 98.4% → **100%** | 1.6% → **0%** | 0% → **0%** |
| 5 | 5% | 98% → **100%** | 2% → **0%** | 0% → **0%** |
| 6 | 6% | 97.6% → **100%** | 2.4% → **0%** | 0% → **0%** |
| 7 | 7% | 97.2% → **100%** | 2.8% → **0%** | 0% → **0%** |
| 8 | 8% | 96.8% → **100%** | 3.2% → **0%** | 0% → **0%** |
| 9 | 9% | 96.4% → **100%** | 3.6% → **0%** | 0% → **0%** |
| 10 | 10% | 96% → **100%** | 4% → **0%** | 0% → **0%** |
| 11 | 11% | 95.6% → **100%** | 4.4% → **0%** | 0% → **0%** |
| 12 | 12% | 95.2% → **100%** | 4.8% → **0%** | 0% → **0%** |
| 13 | 13% | 94.8% → **100%** | 5.2% → **0%** | 0% → **0%** |
| 14 | 14% | 94.4% → **100%** | 5.6% → **0%** | 0% → **0%** |
| 15 | 15% | 94% → **100%** | 6% → **0%** | 0% → **0%** |
| 16 | 16% | 93.6% → **100%** | 6.4% → **0%** | 0% → **0%** |
| 17 | 17% | 93.2% → **99.9%** | 6.8% → **0.1%** | 0% → **0%** |
| 18 | 18% | 92.8% → **99.8%** | 7.2% → **0.2%** | 0% → **0%** |
| 19 | 19% | 92.4% → **99.7%** | 7.6% → **0.3%** | 0% → **0%** |
| 20 | 20% | 92% → **99.6%** | 8% → **0.4%** | 0% → **0%** |
| 21 | 21% | 91.6% → **99.4%** | 8.4% → **0.6%** | 0% → **0%** |
| 22 | 22% | 91.2% → **99.3%** | 8.8% → **0.7%** | 0% → **0%** |
| 23 | 23% | 90.8% → **99.1%** | 9.2% → **0.9%** | 0% → **0%** |
| 24 | 24% | 90.4% → **99%** | 9.6% → **1%** | 0% → **0%** |
| 25 | 25% | 90% → **98.8%** | 10% → **1.2%** | 0% → **0%** |
| 26 | 26% | 89.3% → **98.6%** | 10.4% → **1.4%** | 0.3% → **0%** |
| 27 | 27% | 88.6% → **98.4%** | 10.8% → **1.6%** | 0.6% → **0%** |
| 28 | 28% | 88% → **98.2%** | 11.2% → **1.8%** | 0.8% → **0%** |
| 29 | 29% | 87.3% → **98%** | 11.6% → **2%** | 1.1% → **0%** |
| 30 | 30% | 86.6% → **97.8%** | 12% → **2.2%** | 1.4% → **0%** |
| 31 | 31% | 85.9% → **97.5%** | 12.4% → **2.5%** | 1.7% → **0%** |
| 32 | 32% | 85.2% → **97.3%** | 12.8% → **2.7%** | 2% → **0%** |
| 33 | 33% | 84.6% → **97.1%** | 13.2% → **2.9%** | 2.2% → **0%** |
| 34 | 34% | 83.9% → **96.8%** | 13.6% → **3.2%** | 2.5% → **0%** |
| 35 | 35% | 83.2% → **96.6%** | 14% → **3.4%** | 2.8% → **0%** |
| 36 | 36% | 82.5% → **96.3%** | 14.4% → **3.7%** | 3.1% → **0%** |
| 37 | 37% | 81.8% → **96%** | 14.8% → **4%** | 3.4% → **0.1%** |
| 38 | 38% | 81.2% → **95.6%** | 15.2% → **4.2%** | 3.6% → **0.2%** |
| 39 | 39% | 80.5% → **95.2%** | 15.6% → **4.5%** | 3.9% → **0.3%** |
| 40 | 40% | 79.8% → **94.8%** | 16% → **4.8%** | 4.2% → **0.4%** |
| 41 | 41% | 79.1% → **94.4%** | 16.4% → **5.1%** | 4.5% → **0.5%** |
| 42 | 42% | 78.4% → **94%** | 16.8% → **5.4%** | 4.8% → **0.6%** |
| 43 | 43% | 77.8% → **93.6%** | 17.2% → **5.7%** | 5% → **0.8%** |
| 44 | 44% | 77.1% → **93.1%** | 17.6% → **6%** | 5.3% → **0.9%** |
| 45 | 45% | 76.4% → **92.6%** | 18% → **6.3%** | 5.6% → **1.1%** |
| 46 | 46% | 75.7% → **92.1%** | 18.4% → **6.6%** | 5.9% → **1.3%** |
| 47 | 47% | 75% → **91.6%** | 18.8% → **6.9%** | 6.2% → **1.4%** |
| 48 | 48% | 74.4% → **91.1%** | 19.2% → **7.3%** | 6.4% → **1.6%** |
| 49 | 49% | 73.7% → **90.6%** | 19.6% → **7.6%** | 6.7% → **1.8%** |
| 50 | 50% | 73% → **90.1%** | 20% → **7.9%** | 7% → **2%** |
| 51 | 51% | 72.3% → **89.5%** | 20.4% → **8.3%** | 7.3% → **2.2%** |
| 52 | 52% | 71.6% → **89%** | 20.8% → **8.6%** | 7.6% → **2.4%** |
| 53 | 53% | 71% → **88.4%** | 21.2% → **9%** | 7.8% → **2.6%** |
| 54 | 54% | 70.3% → **87.8%** | 21.6% → **9.3%** | 8.1% → **2.8%** |
| 55 | 55% | 69.6% → **87.2%** | 22% → **9.7%** | 8.4% → **3.1%** |
| 56 | 56% | 68.9% → **86.6%** | 22.4% → **10.1%** | 8.7% → **3.3%** |
| 57 | 57% | 68.2% → **86%** | 22.8% → **10.4%** | 9% → **3.5%** |
| 58 | 58% | 67.6% → **85.4%** | 23.2% → **10.8%** | 9.2% → **3.8%** |
| 59 | 59% | 66.9% → **84.8%** | 23.6% → **11.2%** | 9.5% → **4%** |
| 60 | 60% | 66.2% → **84.2%** | 24% → **11.6%** | 9.8% → **4.3%** |
| 61 | 61% | 65.5% → **83.5%** | 24.4% → **11.9%** | 10.1% → **4.6%** |
| 62 | 62% | 64.8% → **82.8%** | 24.8% → **12.3%** | 10.4% → **4.8%** |
| 63 | 63% | 64.2% → **82.2%** | 25.2% → **12.7%** | 10.6% → **5.1%** |
| 64 | 64% | 63.5% → **81.5%** | 25.6% → **13.1%** | 10.9% → **5.4%** |
| 65 | 65% | 62.8% → **80.8%** | 26% → **13.5%** | 11.2% → **5.6%** |
| 66 | 66% | 62.1% → **80.1%** | 26.4% → **13.9%** | 11.5% → **5.9%** |
| 67 | 67% | 61.4% → **79.4%** | 26.8% → **14.4%** | 11.8% → **6.2%** |
| 68 | 68% | 60.8% → **78.7%** | 27.2% → **14.8%** | 12% → **6.5%** |
| 69 | 69% | 60.1% → **78%** | 27.6% → **15.2%** | 12.3% → **6.8%** |
| 70 | 70% | 59.4% → **77.3%** | 28% → **15.6%** | 12.6% → **7.1%** |
| 71 | 71% | 58.7% → **76.5%** | 28.4% → **16%** | 12.9% → **7.4%** |
| 72 | 72% | 58% → **75.8%** | 28.8% → **16.5%** | 13.2% → **7.7%** |
| 73 | 73% | 57.4% → **75%** | 29.2% → **16.9%** | 13.4% → **8%** |
| 74 | 74% | 56.7% → **74.3%** | 29.6% → **17.3%** | 13.7% → **8.4%** |
| 75 | 75% | 56% → **73.5%** | 30% → **17.8%** | 14% → **8.7%** |
| 76 | 76% | 55.3% → **72.7%** | 30.4% → **18.2%** | 14.3% → **9%** |
| 77 | 77% | 54.6% → **72%** | 30.8% → **18.7%** | 14.6% → **9.3%** |
| 78 | 78% | 54% → **71.2%** | 31.2% → **19.1%** | 14.8% → **9.7%** |
| 79 | 79% | 53.3% → **70.4%** | 31.6% → **19.6%** | 15.1% → **10%** |
| 80 | 80% | 52.6% → **69.6%** | 32% → **20.1%** | 15.4% → **10.4%** |
| 81 | 81% | 51.9% → **68.8%** | 32.4% → **20.5%** | 15.7% → **10.7%** |
| 82 | 82% | 51.2% → **67.9%** | 32.8% → **21%** | 16% → **11.1%** |
| 83 | 83% | 50.6% → **67.1%** | 33.2% → **21.5%** | 16.2% → **11.4%** |
| 84 | 84% | 49.9% → **66.3%** | 33.6% → **21.9%** | 16.5% → **11.8%** |
| 85 | 85% | 49.2% → **65.4%** | 34% → **22.4%** | 16.8% → **12.1%** |
| 86 | 86% | 48.5% → **64.6%** | 34.4% → **22.9%** | 17.1% → **12.5%** |
| 87 | 87% | 47.8% → **63.7%** | 34.8% → **23.4%** | 17.4% → **12.9%** |
| 88 | 88% | 47.2% → **62.9%** | 35.2% → **23.9%** | 17.6% → **13.3%** |
| 89 | 89% | 46.5% → **62%** | 35.6% → **24.4%** | 17.9% → **13.6%** |
| 90 | 90% | 45.8% → **61.1%** | 36% → **24.9%** | 18.2% → **14%** |
| 91 | 91% | 45.1% → **60.2%** | 36.4% → **25.4%** | 18.5% → **14.4%** |
| 92 | 92% | 44.4% → **59.4%** | 36.8% → **25.9%** | 18.8% → **14.8%** |
| 93 | 93% | 43.8% → **58.5%** | 37.2% → **26.4%** | 19% → **15.2%** |
| 94 | 94% | 43.1% → **57.6%** | 37.6% → **26.9%** | 19.3% → **15.6%** |
| 95 | 95% | 42.4% → **56.6%** | 38% → **27.4%** | 19.6% → **16%** |
| 96 | 96% | 41.7% → **55.7%** | 38.4% → **27.9%** | 19.9% → **16.4%** |
| 97 | 97% | 41% → **54.8%** | 38.8% → **28.4%** | 20.2% → **16.8%** |
| 98 | 98% | 40.4% → **53.9%** | 39.2% → **28.9%** | 20.4% → **17.2%** |
| 99 | 99% | 39.7% → **52.9%** | 39.6% → **29.5%** | 20.7% → **17.6%** |
| 100 | 100% | Yêu Vương 100% | | |

## Bảng theo bước

Mỗi ô: `id Lv (trọng số) dự đoán / đo`. ⚠ = ngoài dung sai, 🔒 = khoá.

| Bước | Hero | Mục tiêu T / TA / TL | Thường | Tinh Anh | Thủ Lĩnh / Yêu Vương |
|---:|---:|---|---|---|---|
| 1 | 1 | 90 / 35 / 20 | n03_tho_bong_suong Lv1 (1) 89/89<br>n08_sau_ken_ngu Lv2 (1) 91/91<br>n04_oc_sen_den Lv1 (1) 88/88<br>n02_dom_dom_ma Lv1 (1) 87/87<br>n05_chuot_hat_de Lv1 (1) 86.7/86 |  |  |
| 2 | 1 | 89.8 / 35 / 20 | n03_tho_bong_suong Lv1 (1) 89/89<br>n08_sau_ken_ngu Lv2 (1) 91/91<br>n04_oc_sen_den Lv1 (1) 88/88<br>n02_dom_dom_ma Lv1 (1) 87/87<br>n05_chuot_hat_de Lv1 (1) 86.7/86 |  |  |
| 3 | 1 | 89.6 / 35 / 20 | n03_tho_bong_suong Lv1 (1) 89/89<br>n08_sau_ken_ngu Lv2 (1) 91/91<br>n04_oc_sen_den Lv1 (1) 88/88<br>n02_dom_dom_ma Lv1 (1) 87/87<br>n05_chuot_hat_de Lv1 (1) 86.7/86 |  |  |
| 4 | 1 | 89.4 / 35 / 20 | n03_tho_bong_suong Lv1 (1) 89/89<br>n08_sau_ken_ngu Lv2 (1) 91/91<br>n04_oc_sen_den Lv1 (1) 88/88<br>n02_dom_dom_ma Lv1 (1) 87/87<br>n05_chuot_hat_de Lv1 (1) 86.7/86 |  |  |
| 5 | 2 | 89.3 / 35 / 20 | n03_tho_bong_suong Lv1 (1) 89/89<br>n08_sau_ken_ngu Lv1 (1) 92/92<br>n04_oc_sen_den Lv1 (1) 89/89<br>n02_dom_dom_ma Lv1 (1) 87/87<br>n05_chuot_hat_de Lv1 (1) 88/88 |  |  |
| 6 | 2 | 89.1 / 35 / 20 | n03_tho_bong_suong Lv1 (1) 89/89<br>n08_sau_ken_ngu Lv1 (1) 92/92<br>n04_oc_sen_den Lv1 (1) 89/89<br>n02_dom_dom_ma Lv1 (1) 87/87<br>n05_chuot_hat_de Lv1 (1) 88/88 |  |  |
| 7 | 2 | 88.9 / 35 / 20 | n03_tho_bong_suong Lv2 (1) 89/89<br>n08_sau_ken_ngu Lv4 (1) 91/91<br>n04_oc_sen_den Lv2 (1) 88/88<br>n02_dom_dom_ma Lv2 (1) 87/87<br>n05_chuot_hat_de Lv2 (1) 86.7/86 |  |  |
| 8 | 2 | 88.7 / 35 / 20 | n03_tho_bong_suong Lv2 (1) 89/89<br>n08_sau_ken_ngu Lv4 (1) 91/91<br>n04_oc_sen_den Lv2 (1) 88/88<br>n02_dom_dom_ma Lv2 (1) 87/87<br>n05_chuot_hat_de Lv2 (1) 86.7/86 |  |  |
| 9 | 2 | 88.5 / 35 / 20 | n03_tho_bong_suong Lv2 (1) 89/89<br>n08_sau_ken_ngu Lv4 (1) 91/91<br>n04_oc_sen_den Lv2 (1) 88/88<br>n02_dom_dom_ma Lv2 (1) 87/87<br>n05_chuot_hat_de Lv2 (1) 86.7/86 |  |  |
| 10 | 2 | 88.3 / 35 / 20 | n03_tho_bong_suong Lv2 (1) 89/89<br>n08_sau_ken_ngu Lv4 (1) 91/91<br>n04_oc_sen_den Lv2 (1) 88/88<br>n02_dom_dom_ma Lv2 (1) 87/87<br>n05_chuot_hat_de Lv2 (1) 86.7/86 |  |  |
| 11 | 2 | 88.2 / 35 / 20 | n03_tho_bong_suong Lv3 (1) 87/87<br>n08_sau_ken_ngu Lv5 (1) 89/89<br>n04_oc_sen_den Lv3 (1) 86.5/86<br>n02_dom_dom_ma Lv3 (1) 85.5/85<br>n05_chuot_hat_de Lv3 (1) 86.7/87 |  |  |
| 12 | 2 | 88 / 35 / 20 | n03_tho_bong_suong Lv3 (1) 87/87<br>n08_sau_ken_ngu Lv5 (1) 89/89<br>n04_oc_sen_den Lv3 (1) 86.5/86<br>n02_dom_dom_ma Lv3 (1) 85.5/85<br>n05_chuot_hat_de Lv3 (1) 86.7/87 |  |  |
| 13 | 3 | 87.8 / 35 / 20 | n08_sau_ken_ngu Lv5 (1) 91/91<br>n04_oc_sen_den Lv3 (1) 89/89<br>n02_dom_dom_ma Lv3 (1) 88/88<br>n05_chuot_hat_de Lv3 (1) 86.3/86<br>n07_buom_phan_tim Lv3 (1) 85/85 |  |  |
| 14 | 3 | 87.6 / 35 / 20 | n08_sau_ken_ngu Lv5 (1) 91/91<br>n04_oc_sen_den Lv3 (1) 89/89<br>n02_dom_dom_ma Lv3 (1) 88/88<br>n05_chuot_hat_de Lv3 (1) 86.3/86<br>n07_buom_phan_tim Lv3 (1) 85/85 |  |  |
| 15 | 3 | 87.4 / 35 / 20 | n08_sau_ken_ngu Lv5 (1) 91/91<br>n04_oc_sen_den Lv4 (1) 86/86<br>n02_dom_dom_ma Lv3 (1) 88/88<br>n05_chuot_hat_de Lv3 (1) 86.3/86<br>n07_buom_phan_tim Lv3 (1) 85/85 |  |  |
| 16 | 3 | 87.2 / 35 / 20 | n08_sau_ken_ngu Lv6 (1) 89/89<br>n04_oc_sen_den Lv4 (1) 86/86<br>n02_dom_dom_ma Lv4 (1) 85/85<br>n05_chuot_hat_de Lv4 (1) 86.3/86<br>n07_buom_phan_tim Lv4 (1) 84.3/84 | e27_ung_gio_bac Lv15 (1) 36/36 |  |
| 17 | 3 | 87.1 / 35 / 20 | n04_oc_sen_den Lv4 (1) 86/86<br>n02_dom_dom_ma Lv4 (1) 85/85<br>n05_chuot_hat_de Lv4 (1) 86.3/86<br>n07_buom_phan_tim Lv4 (1) 84.3/84<br>n01_nam_suong Lv4 (1) 87/87 | e27_ung_gio_bac Lv15 (1) 36/36 |  |
| 18 | 3 | 86.9 / 35 / 20 | n04_oc_sen_den Lv4 (1) 86/86<br>n02_dom_dom_ma Lv4 (1) 85/85<br>n05_chuot_hat_de Lv4 (1) 86.3/86<br>n07_buom_phan_tim Lv4 (1) 84.3/84<br>n01_nam_suong Lv4 (1) 87/87 | e27_ung_gio_bac Lv15 (1) 36/36 |  |
| 19 | 3 | 86.7 / 35 / 20 | n04_oc_sen_den Lv4 (1) 86/86<br>n02_dom_dom_ma Lv4 (1) 85/85<br>n05_chuot_hat_de Lv4 (1) 86.3/86<br>n07_buom_phan_tim Lv4 (1) 84.3/84<br>n01_nam_suong Lv4 (1) 87/87 | e27_ung_gio_bac Lv15 (1) 36/36 |  |
| 20 | 3 | 86.5 / 35 / 20 | n04_oc_sen_den Lv5 (1) 86/86<br>n02_dom_dom_ma Lv5 (1) 85/85<br>n05_chuot_hat_de Lv5 (1) 86.3/87<br>n07_buom_phan_tim Lv5 (1) 84.3/84<br>n01_nam_suong Lv5 (1) 86/86 | e27_ung_gio_bac Lv15 (1) 36/36 |  |
| 21 | 4 | 86.3 / 35 / 20 | n02_dom_dom_ma Lv6 (1) 86/86<br>n05_chuot_hat_de Lv7 (1) 86/86<br>n07_buom_phan_tim Lv5 (1) 85/85<br>n01_nam_suong Lv6 (1) 86/86<br>n06_ech_la_sen Lv5 (1) 87/87 | e27_ung_gio_bac Lv17 (1) 34/34 |  |
| 22 | 4 | 86.1 / 35 / 20 | n02_dom_dom_ma Lv6 (1) 86/86<br>n05_chuot_hat_de Lv7 (1) 86/86<br>n07_buom_phan_tim Lv5 (1) 85/85<br>n01_nam_suong Lv6 (1) 86/86<br>n06_ech_la_sen Lv5 (1) 87/87 | e27_ung_gio_bac Lv17 (1) 34/34 |  |
| 23 | 4 | 86 / 35 / 20 | n02_dom_dom_ma Lv6 (1) 86/86<br>n05_chuot_hat_de Lv7 (1) 86/86<br>n07_buom_phan_tim Lv5 (1) 85/85<br>n01_nam_suong Lv6 (1) 86/86<br>n06_ech_la_sen Lv5 (1) 87/87 | e27_ung_gio_bac Lv17 (1) 34/34 |  |
| 24 | 4 | 85.8 / 35 / 20 | n02_dom_dom_ma Lv6 (1) 86/86<br>n05_chuot_hat_de Lv7 (1) 86/86<br>n07_buom_phan_tim Lv6 (1) 85/85<br>n01_nam_suong Lv6 (1) 86/86<br>n06_ech_la_sen Lv6 (1) 87/87 | e27_ung_gio_bac Lv17 (1) 34/34 |  |
| 25 | 4 | 85.6 / 35 / 20 | n02_dom_dom_ma Lv6 (1) 86/86<br>n05_chuot_hat_de Lv7 (1) 86/86<br>n07_buom_phan_tim Lv6 (1) 85/85<br>n01_nam_suong Lv6 (1) 86/86<br>n06_ech_la_sen Lv6 (1) 87/87 | e27_ung_gio_bac Lv17 (1) 34/34 |  |
| 26 | 4 | 85.4 / 35 / 20 | n02_dom_dom_ma Lv8 (1) 85/85<br>n05_chuot_hat_de Lv8 (1) 85/85<br>n07_buom_phan_tim Lv6 (1) 85/85<br>n01_nam_suong Lv7 (1) 85/85<br>n06_ech_la_sen Lv7 (1) 84/84 | e27_ung_gio_bac Lv17 (1) 34/34 |  |
| 27 | 4 | 85.2 / 35 / 20 | n02_dom_dom_ma Lv8 (1) 85/85<br>n05_chuot_hat_de Lv8 (1) 85/85<br>n07_buom_phan_tim Lv6 (1) 85/85<br>n01_nam_suong Lv7 (1) 85/85<br>n06_ech_la_sen Lv7 (1) 84/84 | e27_ung_gio_bac Lv17 (1) 34/34 |  |
| 28 | 5 | 85 / 35 / 20 | n02_dom_dom_ma Lv7 (1) 86/86<br>n05_chuot_hat_de Lv8 (1) 86/86<br>n07_buom_phan_tim Lv6 (1) 85/85<br>n01_nam_suong Lv8 (1) 85/85<br>n06_ech_la_sen Lv8 (1) 84/84 | e27_ung_gio_bac Lv18 (1) 34/34 |  |
| 29 | 5 | 84.9 / 35 / 20 | n05_chuot_hat_de Lv9 (1) 85/85<br>n07_buom_phan_tim Lv7 (1) 85/85<br>n01_nam_suong Lv8 (1) 85/85<br>n06_ech_la_sen Lv8 (1) 84/84<br>n15_goc_cay_biet_di Lv9 (1) 89/89 | e27_ung_gio_bac Lv18 (1) 34/34 |  |
| 30 | 5 | 84.7 / 35 / 20 | n07_buom_phan_tim Lv8 (1) 84.5/84<br>n01_nam_suong Lv8 (1) 85/85<br>n06_ech_la_sen Lv8 (1) 84/84<br>n15_goc_cay_biet_di Lv9 (1) 89/89<br>n10_soi_gai Lv8 (1) 85.7/85 | e27_ung_gio_bac Lv18 (1) 34/34 |  |
| 31 | 5 | 84.5 / 35 / 20 | n07_buom_phan_tim Lv8 (1) 84.5/84<br>n01_nam_suong Lv8 (1) 85/85<br>n06_ech_la_sen Lv8 (1) 84/84<br>n15_goc_cay_biet_di Lv9 (1) 89/89<br>n10_soi_gai Lv8 (1) 85.7/85 | e27_ung_gio_bac Lv18 (1) 34/34 |  |
| 32 | 5 | 84.3 / 35 / 20 | n07_buom_phan_tim Lv8 (1) 84.5/84<br>n01_nam_suong Lv8 (1) 85/85<br>n06_ech_la_sen Lv8 (1) 84/84<br>n15_goc_cay_biet_di Lv9 (1) 89/89<br>n10_soi_gai Lv8 (1) 85.7/85 | e27_ung_gio_bac Lv18 (1) 34/34 |  |
| 33 | 5 | 84.1 / 35 / 20 | n07_buom_phan_tim Lv8 (1) 84.5/84<br>n01_nam_suong Lv8 (1) 85/85<br>n06_ech_la_sen Lv8 (1) 84/84<br>n15_goc_cay_biet_di Lv10 (1) 86/86<br>n10_soi_gai Lv8 (1) 85.7/85 | e27_ung_gio_bac Lv18 (1) 34/34 |  |
| 34 | 5 | 83.9 / 35 / 20 | n01_nam_suong Lv9 (1) 83/83<br>n06_ech_la_sen Lv8 (1) 84/84<br>n15_goc_cay_biet_di Lv10 (1) 86/86<br>n10_soi_gai Lv8 (1) 85.7/85<br>n14_ran_day_leo Lv8 (1) 85.7/85 | e27_ung_gio_bac Lv18 (1) 34/34 |  |
| 35 | 5 | 83.8 / 35 / 20 | n01_nam_suong Lv9 (1) 83/83<br>n06_ech_la_sen Lv8 (1) 84/84<br>n15_goc_cay_biet_di Lv10 (1) 86/86<br>n10_soi_gai Lv8 (1) 85.7/85<br>n14_ran_day_leo Lv8 (1) 85.7/85 | e27_ung_gio_bac Lv18 (1) 34/34 |  |
| 36 | 6 | 83.6 / 35 / 20 | n01_nam_suong Lv9 (1) 84/84<br>n06_ech_la_sen Lv10 (1) 83/83<br>n15_goc_cay_biet_di Lv10 (1) 90/90 ⚠<br>n10_soi_gai Lv10 (1) 85.5/85<br>n14_ran_day_leo Lv9 (1) 86/86 | e27_ung_gio_bac Lv19 (1) 36/36 | b30_nhen_chua_to_suong Lv23 (1) 19/19 |
| 37 | 6 | 83.4 / 35 / 20 | n01_nam_suong Lv10 (1) 83/83<br>n06_ech_la_sen Lv10 (1) 83/83<br>n15_goc_cay_biet_di Lv11 (1) 86/86<br>n10_soi_gai Lv10 (1) 85.5/85<br>n14_ran_day_leo Lv9 (1) 86/86 | e27_ung_gio_bac Lv19 (1) 36/36 | b30_nhen_chua_to_suong Lv23 (1) 19/19 |
| 38 | 6 | 83.2 / 35 / 20 | n06_ech_la_sen Lv10 (1) 83/83<br>n15_goc_cay_biet_di Lv11 (1) 86/86<br>n10_soi_gai Lv10 (1) 85.5/85<br>n14_ran_day_leo Lv9 (1) 86/86<br>n12_nhim_gai_reu Lv11 (1) 84/84 | e27_ung_gio_bac Lv19 (1) 36/36 | b30_nhen_chua_to_suong Lv23 (1) 19/19 |
| 39 | 6 | 83 / 35 / 20 | n15_goc_cay_biet_di Lv11 (1) 86/86<br>n10_soi_gai Lv10 (1) 85.5/85<br>n14_ran_day_leo Lv9 (1) 86/86<br>n12_nhim_gai_reu Lv11 (1) 84/84<br>n09_rua_reu Lv9 (1) 86/86 | e27_ung_gio_bac Lv19 (1) 36/36 | b30_nhen_chua_to_suong Lv23 (1) 19/19 |
| 40 | 6 | 82.8 / 35 / 20 | n15_goc_cay_biet_di Lv11 (1) 86/86<br>n10_soi_gai Lv10 (1) 85.5/85<br>n14_ran_day_leo Lv9 (1) 86/86<br>n12_nhim_gai_reu Lv11 (1) 84/84<br>n09_rua_reu Lv9 (1) 86/86 | e27_ung_gio_bac Lv19 (1) 36/36 | b30_nhen_chua_to_suong Lv23 (1) 19/19 |
| 41 | 6 | 82.7 / 35 / 20 | n15_goc_cay_biet_di Lv11 (1) 86/86<br>n10_soi_gai Lv10 (1) 85.5/85<br>n14_ran_day_leo Lv9 (1) 86/86<br>n12_nhim_gai_reu Lv11 (1) 84/84<br>n09_rua_reu Lv9 (1) 86/86 | e27_ung_gio_bac Lv19 (1) 36/36 | b30_nhen_chua_to_suong Lv23 (1) 19/19 |
| 42 | 6 | 82.5 / 35 / 20 | n15_goc_cay_biet_di Lv12 (1) 85/85<br>n10_soi_gai Lv12 (1) 85/85<br>n14_ran_day_leo Lv12 (1) 85/85<br>n12_nhim_gai_reu Lv11 (1) 84/84<br>n09_rua_reu Lv12 (1) 85/85 | e27_ung_gio_bac Lv19 (1) 36/36 | b30_nhen_chua_to_suong Lv23 (1) 19/19 |
| 43 | 7 | 82.3 / 35 / 20 | n15_goc_cay_biet_di Lv12 (1) 87/87<br>n10_soi_gai Lv11 (1) 85.5/85<br>n14_ran_day_leo Lv10 (1) 86/86<br>n12_nhim_gai_reu Lv12 (1) 84/84<br>n09_rua_reu Lv10 (1) 86/86 | e27_ung_gio_bac Lv20 (1) 36/36 | b30_nhen_chua_to_suong Lv24 (1) 19/19 |
| 44 | 7 | 82.1 / 35 / 20 | n15_goc_cay_biet_di Lv12 (1) 87/87<br>n10_soi_gai Lv11 (1) 85.5/85<br>n14_ran_day_leo Lv10 (1) 86/86<br>n12_nhim_gai_reu Lv12 (1) 84/84<br>n09_rua_reu Lv10 (1) 86/86 | e27_ung_gio_bac Lv20 (1) 36/36 | b30_nhen_chua_to_suong Lv24 (1) 19/19 |
| 45 | 7 | 81.9 / 35 / 20 | n15_goc_cay_biet_di Lv12 (1) 87/87 ⚠<br>n10_soi_gai Lv11 (1) 85.5/85<br>n14_ran_day_leo Lv10 (1) 86/86<br>n12_nhim_gai_reu Lv12 (1) 84/84<br>n09_rua_reu Lv10 (1) 86/86 | e27_ung_gio_bac Lv20 (1) 36/36 | b30_nhen_chua_to_suong Lv24 (1) 19/19 |
| 46 | 7 | 81.7 / 35 / 20 | n10_soi_gai Lv13 (1) 85/85<br>n14_ran_day_leo Lv13 (1) 85/85<br>n12_nhim_gai_reu Lv12 (1) 84/84<br>n09_rua_reu Lv13 (1) 84/84<br>n13_doi_suong Lv13 (1) 80/80 | e27_ung_gio_bac Lv20 (1) 36/36 | b30_nhen_chua_to_suong Lv24 (1) 19/19 |
| 47 | 7 | 81.6 / 35 / 20 | n10_soi_gai Lv13 (1) 85/85<br>n14_ran_day_leo Lv13 (1) 85/85<br>n12_nhim_gai_reu Lv12 (1) 84/84<br>n09_rua_reu Lv13 (1) 84/84<br>n13_doi_suong Lv13 (1) 80/80 | e27_ung_gio_bac Lv20 (1) 36/36 | b30_nhen_chua_to_suong Lv24 (1) 19/19 |
| 48 | 7 | 81.4 / 35 / 20 | n10_soi_gai Lv13 (1) 85/85<br>n14_ran_day_leo Lv13 (1) 85/85<br>n12_nhim_gai_reu Lv12 (1) 84/84<br>n09_rua_reu Lv13 (1) 84/84<br>n13_doi_suong Lv13 (1) 80/80 | e27_ung_gio_bac Lv20 (1) 36/36 | b30_nhen_chua_to_suong Lv24 (1) 19/19 |
| 49 | 7 | 81.2 / 35 / 20 | n10_soi_gai Lv13 (1) 85/85<br>n14_ran_day_leo Lv13 (1) 85/85<br>n12_nhim_gai_reu Lv12 (1) 84/84<br>n09_rua_reu Lv13 (1) 84/84<br>n13_doi_suong Lv13 (1) 80/80 | e27_ung_gio_bac Lv20 (1) 36/36 | b30_nhen_chua_to_suong Lv24 (1) 19/19 |
| 50 | 7 | 81 / 35 / 20 | n10_soi_gai Lv13 (1) 85/85<br>n14_ran_day_leo Lv13 (1) 85/85<br>n12_nhim_gai_reu Lv12 (1) 84/84<br>n09_rua_reu Lv13 (1) 84/84<br>n13_doi_suong Lv13 (1) 80/80 | e27_ung_gio_bac Lv20 (1) 36/36 | b30_nhen_chua_to_suong Lv24 (1) 19/19 |
| 51 | 8 | 80.8 / 35 / 20 | n14_ran_day_leo Lv12 (1) 86/86 ⚠<br>n12_nhim_gai_reu Lv14 (1) 84/84<br>n09_rua_reu Lv14 (1) 85/85<br>n13_doi_suong Lv14 (1) 81/81<br>n16_cao_lua_ma Lv12 (1) 84/84 | e27_ung_gio_bac Lv21 (1) 36/36 | b30_nhen_chua_to_suong Lv25 (1) 19/19 |
| 52 | 8 | 80.6 / 35 / 20 | n14_ran_day_leo Lv12 (1) 86/86 ⚠<br>n12_nhim_gai_reu Lv14 (1) 84/84<br>n09_rua_reu Lv14 (1) 85/85<br>n13_doi_suong Lv14 (1) 81/81<br>n16_cao_lua_ma Lv12 (1) 84/84 | e27_ung_gio_bac Lv21 (1) 36/36 | b30_nhen_chua_to_suong Lv25 (1) 19/19 |
| 53 | 8 | 80.4 / 35 / 20 | n14_ran_day_leo Lv12 (1) 86/86 ⚠<br>n12_nhim_gai_reu Lv14 (1) 84/84<br>n09_rua_reu Lv14 (1) 85/85<br>n13_doi_suong Lv14 (1) 81/81<br>n16_cao_lua_ma Lv12 (1) 84/84 | e27_ung_gio_bac Lv21 (1) 36/36 | b30_nhen_chua_to_suong Lv25 (1) 19/19 |
| 54 | 8 | 80.3 / 35 / 20 | n14_ran_day_leo Lv12 (1) 86/86 ⚠<br>n12_nhim_gai_reu Lv14 (1) 84/84<br>n09_rua_reu Lv14 (1) 85/85<br>n13_doi_suong Lv14 (1) 81/81<br>n16_cao_lua_ma Lv12 (1) 84/84 | e27_ung_gio_bac Lv21 (1) 36/36 | b30_nhen_chua_to_suong Lv25 (1) 19/19 |
| 55 | 8 | 80.1 / 35 / 20 | n12_nhim_gai_reu Lv14 (1) 84/84<br>n09_rua_reu Lv15 (1) 80/80<br>n13_doi_suong Lv14 (1) 81/81<br>n16_cao_lua_ma Lv15 (1) 82/82<br>n11_cu_mat_ngoc Lv15 (1) 80/80 | e27_ung_gio_bac Lv21 (1) 36/36 | b30_nhen_chua_to_suong Lv25 (1) 19/19 |
| 56 | 8 | 79.9 / 35 / 20 | n12_nhim_gai_reu Lv14 (1) 84/84<br>n09_rua_reu Lv15 (1) 80/80<br>n13_doi_suong Lv14 (1) 81/81<br>n16_cao_lua_ma Lv15 (1) 82/82<br>n11_cu_mat_ngoc Lv15 (1) 80/80 | e27_ung_gio_bac Lv21 (1) 36/36 | b30_nhen_chua_to_suong Lv25 (1) 19/19 |
| 57 | 8 | 79.7 / 35 / 20 | n12_nhim_gai_reu Lv14 (1) 84/84<br>n09_rua_reu Lv15 (1) 80/80<br>n13_doi_suong Lv14 (1) 81/81<br>n16_cao_lua_ma Lv15 (1) 82/82<br>n11_cu_mat_ngoc Lv15 (1) 80/80 | e27_ung_gio_bac Lv21 (1) 36/36 | b30_nhen_chua_to_suong Lv25 (1) 19/19 |
| 58 | 8 | 79.5 / 35 / 20 | n12_nhim_gai_reu Lv14 (1) 84/84<br>n09_rua_reu Lv15 (1) 80/80<br>n13_doi_suong Lv14 (1) 81/81<br>n16_cao_lua_ma Lv15 (1) 82/82<br>n11_cu_mat_ngoc Lv15 (1) 80/80 | e27_ung_gio_bac Lv21 (1) 36/36 | b30_nhen_chua_to_suong Lv25 (1) 19/19 |
| 59 | 9 | 79.3 / 35 / 20 | n12_nhim_gai_reu Lv15 (1) 84/84<br>n09_rua_reu Lv16 (1) 80/80<br>n13_doi_suong Lv16 (1) 78/78<br>n16_cao_lua_ma Lv16 (1) 82/82<br>n11_cu_mat_ngoc Lv16 (1) 80/80 | e27_ung_gio_bac Lv22 (1) 36/36 | b30_nhen_chua_to_suong Lv26 (1) 19/19 |
| 60 | 9 | 79.2 / 35 / 20 | n12_nhim_gai_reu Lv15 (1) 84/84<br>n09_rua_reu Lv16 (1) 80/80<br>n13_doi_suong Lv16 (1) 78/78<br>n16_cao_lua_ma Lv16 (1) 82/82<br>n11_cu_mat_ngoc Lv16 (1) 80/80 | e27_ung_gio_bac Lv22 (1) 36/36 | b30_nhen_chua_to_suong Lv26 (1) 19/19 |
| 61 | 9 | 79 / 35 / 20 | n12_nhim_gai_reu Lv15 (1) 84/84 ⚠<br>n09_rua_reu Lv16 (1) 80/80<br>n13_doi_suong Lv16 (1) 78/78<br>n16_cao_lua_ma Lv16 (1) 82/82<br>n11_cu_mat_ngoc Lv16 (1) 80/80 | e27_ung_gio_bac Lv22 (1) 36/36 | b30_nhen_chua_to_suong Lv26 (1) 19/19 |
| 62 | 9 | 78.8 / 35 / 20 | n09_rua_reu Lv16 (1) 80/80<br>n13_doi_suong Lv16 (1) 78/78<br>n16_cao_lua_ma Lv16 (1) 82/82<br>n11_cu_mat_ngoc Lv16 (1) 80/80<br>n18_nhen_to_bac Lv16 (1) 82/82 | e27_ung_gio_bac Lv22 (1) 36/36 | b30_nhen_chua_to_suong Lv26 (1) 19/19 |
| 63 | 9 | 78.6 / 35 / 20 | n13_doi_suong Lv16 (1) 78/78<br>n16_cao_lua_ma Lv16 (1) 82/82<br>n11_cu_mat_ngoc Lv16 (1) 80/80<br>n18_nhen_to_bac Lv16 (1) 82/82<br>n17_bo_ngua_la Lv16 (1) 82/82 | e27_ung_gio_bac Lv22 (1) 36/36 | b30_nhen_chua_to_suong Lv26 (1) 19/19 |
| 64 | 9 | 78.4 / 35 / 20 | n13_doi_suong Lv16 (1) 78/78<br>n16_cao_lua_ma Lv17 (1) 77/77<br>n11_cu_mat_ngoc Lv16 (1) 80/80<br>n18_nhen_to_bac Lv17 (1) 80/80<br>n17_bo_ngua_la Lv17 (1) 79/79 | e27_ung_gio_bac Lv22 (1) 36/36 | b30_nhen_chua_to_suong Lv26 (1) 19/19 |
| 65 | 9 | 78.2 / 35 / 20 | n13_doi_suong Lv16 (1) 78/78<br>n16_cao_lua_ma Lv17 (1) 77/77<br>n11_cu_mat_ngoc Lv16 (1) 80/80<br>n18_nhen_to_bac Lv17 (1) 80/80<br>n17_bo_ngua_la Lv17 (1) 79/79 | e27_ung_gio_bac Lv22 (1) 36/36 | b30_nhen_chua_to_suong Lv26 (1) 19/19 |
| 66 | 10 | 78.1 / 35 / 20 | n13_doi_suong Lv17 (1) 79/79<br>n16_cao_lua_ma Lv17 (1) 82/82<br>n11_cu_mat_ngoc Lv17 (1) 81/81<br>n18_nhen_to_bac Lv16 (1) 83/83<br>n17_bo_ngua_la Lv17 (1) 82/82 | e27_ung_gio_bac Lv23 (1) 37/37 | b30_nhen_chua_to_suong Lv27 (1) 20/20 |
| 67 | 10 | 77.9 / 35 / 20 | n16_cao_lua_ma Lv17 (1) 82/82<br>n11_cu_mat_ngoc Lv17 (1) 81/81<br>n18_nhen_to_bac Lv16 (1) 83/83 ⚠<br>n17_bo_ngua_la Lv17 (1) 82/82<br>n24_ma_suong_ao_choang Lv17 (1) 83/83 ⚠ | e27_ung_gio_bac Lv23 (1) 37/37 | b30_nhen_chua_to_suong Lv27 (1) 20/20 |
| 68 | 10 | 77.7 / 35 / 20 | n16_cao_lua_ma Lv18 (1) 78/78<br>n11_cu_mat_ngoc Lv18 (1) 77/77<br>n18_nhen_to_bac Lv18 (1) 82/82<br>n17_bo_ngua_la Lv18 (1) 80/80<br>n24_ma_suong_ao_choang Lv18 (1) 81/81 | e27_ung_gio_bac Lv23 (1) 37/37 | b30_nhen_chua_to_suong Lv27 (1) 20/20 |
| 69 | 10 | 77.5 / 35 / 20 | n16_cao_lua_ma Lv18 (1) 78/78<br>n11_cu_mat_ngoc Lv18 (1) 77/77<br>n18_nhen_to_bac Lv18 (1) 82/82<br>n17_bo_ngua_la Lv18 (1) 80/80<br>n24_ma_suong_ao_choang Lv18 (1) 81/81 | e27_ung_gio_bac Lv23 (1) 37/37 | b28_than_loc_suong Lv23 (1) 22/22 |
| 70 | 10 | 77.3 / 35 / 20 | n16_cao_lua_ma Lv18 (1) 78/78<br>n11_cu_mat_ngoc Lv18 (1) 77/77<br>n18_nhen_to_bac Lv18 (1) 82/82<br>n17_bo_ngua_la Lv18 (1) 80/80<br>n24_ma_suong_ao_choang Lv18 (1) 81/81 | e26_ba_nam_co_thu Lv20 (1) 37/37 | b28_than_loc_suong Lv23 (1) 22/22 |
| 71 | 10 | 77.1 / 35 / 20 | n11_cu_mat_ngoc Lv18 (1) 77/77<br>n18_nhen_to_bac Lv18 (1) 82/82<br>n17_bo_ngua_la Lv18 (1) 80/80<br>n24_ma_suong_ao_choang Lv18 (1) 81/81<br>n19_qua_bong Lv18 (1) 79/79 | e26_ba_nam_co_thu Lv20 (1) 37/37 | b28_than_loc_suong Lv23 (1) 22/22 |
| 72 | 10 | 77 / 35 / 20 | n18_nhen_to_bac Lv19 (1) 77/77<br>n17_bo_ngua_la Lv19 (1) 75/75<br>n24_ma_suong_ao_choang Lv19 (1) 74/74<br>n19_qua_bong Lv19 (1) 75/75<br>n20_bo_canh_cung_da Lv18 (1) 78/78 | e26_ba_nam_co_thu Lv20 (1) 37/37 | b28_than_loc_suong Lv23 (1) 22/22 |
| 73 | 10 | 76.8 / 35 / 20 | n18_nhen_to_bac Lv19 (1) 77/77<br>n17_bo_ngua_la Lv19 (1) 75/75<br>n24_ma_suong_ao_choang Lv19 (1) 74/74<br>n19_qua_bong Lv19 (1) 75/75<br>n20_bo_canh_cung_da Lv18 (1) 78/78 | e26_ba_nam_co_thu Lv20 (1) 37/37 | b28_than_loc_suong Lv23 (1) 22/22 |
| 74 | 11 | 76.6 / 35 / 20 | n18_nhen_to_bac Lv19 (1) 82/82 ⚠<br>n17_bo_ngua_la Lv19 (1) 80/80<br>n24_ma_suong_ao_choang Lv19 (1) 81/81<br>n19_qua_bong Lv19 (1) 80/80<br>n20_bo_canh_cung_da Lv19 (1) 80/80 | e26_ba_nam_co_thu Lv21 (1) 37/37 | b28_than_loc_suong Lv26 (1) 19/19 |
| 75 | 11 | 76.4 / 35 / 20 | n18_nhen_to_bac Lv19 (1) 82/82 ⚠<br>n17_bo_ngua_la Lv19 (1) 80/80<br>n24_ma_suong_ao_choang Lv19 (1) 81/81<br>n19_qua_bong Lv19 (1) 80/80<br>n20_bo_canh_cung_da Lv19 (1) 80/80 | e26_ba_nam_co_thu Lv21 (1) 37/37 | b28_than_loc_suong Lv26 (1) 19/19 |
| 76 | 11 | 76.2 / 35 / 20 | n18_nhen_to_bac Lv19 (1) 82/82 ⚠<br>n17_bo_ngua_la Lv19 (1) 80/80<br>n24_ma_suong_ao_choang Lv19 (1) 81/81<br>n19_qua_bong Lv19 (1) 80/80<br>n20_bo_canh_cung_da Lv19 (1) 80/80 | e26_ba_nam_co_thu Lv21 (1) 37/37 | b28_than_loc_suong Lv26 (1) 19/19 |
| 77 | 11 | 76 / 35 / 20 | n18_nhen_to_bac Lv20 (1) 79/79<br>n17_bo_ngua_la Lv20 (1) 75/75<br>n24_ma_suong_ao_choang Lv20 (1) 76/76<br>n19_qua_bong Lv20 (1) 76/76<br>n20_bo_canh_cung_da Lv20 (1) 73/73 | e26_ba_nam_co_thu Lv21 (1) 37/37 | b28_than_loc_suong Lv26 (1) 19/19 |
| 78 | 11 | 75.9 / 35 / 20 | n18_nhen_to_bac Lv20 (1) 79/79<br>n17_bo_ngua_la Lv20 (1) 75/75<br>n24_ma_suong_ao_choang Lv20 (1) 76/76<br>n19_qua_bong Lv20 (1) 76/76<br>n20_bo_canh_cung_da Lv20 (1) 73/73 | e26_ba_nam_co_thu Lv21 (1) 37/37 | b28_than_loc_suong Lv26 (1) 19/19 |
| 79 | 11 | 75.7 / 35 / 20 | n18_nhen_to_bac Lv20 (1) 79/79<br>n17_bo_ngua_la Lv20 (1) 75/75<br>n24_ma_suong_ao_choang Lv20 (1) 76/76<br>n19_qua_bong Lv20 (1) 76/76<br>n20_bo_canh_cung_da Lv20 (1) 73/73 | e26_ba_nam_co_thu Lv21 (1) 37/37 | b28_than_loc_suong Lv26 (1) 19/19 |
| 80 | 11 | 75.5 / 35 / 20 | n17_bo_ngua_la Lv20 (1) 75/75<br>n24_ma_suong_ao_choang Lv20 (1) 76/76<br>n19_qua_bong Lv20 (1) 76/76<br>n20_bo_canh_cung_da Lv20 (1) 73/73<br>n21_hoa_an_thit Lv18 (1) 76/76 | e26_ba_nam_co_thu Lv21 (1) 37/37 | b29_gau_co_thu Lv21 (1) 22/22 |
| 81 | 12 | 75.3 / 35 / 20 | n17_bo_ngua_la Lv21 (1) 76/76<br>n24_ma_suong_ao_choang Lv21 (1) 75/75<br>n19_qua_bong Lv21 (1) 76/76<br>n20_bo_canh_cung_da Lv21 (1) 73/73<br>n21_hoa_an_thit Lv19 (1) 75/75 | e26_ba_nam_co_thu Lv22 (1) 37/37 | b29_gau_co_thu Lv22 (1) 22/22 |
| 82 | 12 | 75.1 / 35 / 20 | n17_bo_ngua_la Lv21 (1) 76/76<br>n24_ma_suong_ao_choang Lv21 (1) 75/75<br>n19_qua_bong Lv21 (1) 76/76<br>n20_bo_canh_cung_da Lv21 (1) 73/73<br>n21_hoa_an_thit Lv19 (1) 75/75 | e26_ba_nam_co_thu Lv22 (1) 37/37 | b29_gau_co_thu Lv22 (1) 22/22 |
| 83 | 12 | 74.9 / 35 / 20 | n17_bo_ngua_la Lv21 (1) 76/76<br>n24_ma_suong_ao_choang Lv21 (1) 75/75<br>n19_qua_bong Lv21 (1) 76/76<br>n20_bo_canh_cung_da Lv21 (1) 73/73<br>n21_hoa_an_thit Lv19 (1) 75/75 | e26_ba_nam_co_thu Lv22 (1) 37/37 | b29_gau_co_thu Lv22 (1) 22/22 |
| 84 | 12 | 74.8 / 35 / 20 | n24_ma_suong_ao_choang Lv21 (1) 75/75<br>n19_qua_bong Lv21 (1) 76/76<br>n20_bo_canh_cung_da Lv21 (1) 73/73<br>n21_hoa_an_thit Lv19 (1) 75/75<br>n22_hon_den_long Lv20 (1) 78/78 | e26_ba_nam_co_thu Lv22 (1) 37/37 | b29_gau_co_thu Lv22 (1) 22/22 |
| 85 | 12 | 74.6 / 35 / 20 | n24_ma_suong_ao_choang Lv21 (1) 75/75<br>n19_qua_bong Lv21 (1) 76/76<br>n20_bo_canh_cung_da Lv21 (1) 73/73<br>n21_hoa_an_thit Lv20 (1) 74/74<br>n22_hon_den_long Lv20 (1) 78/78 | e26_ba_nam_co_thu Lv22 (1) 37/37 | b29_gau_co_thu Lv22 (1) 22/22 |
| 86 | 12 | 74.4 / 35 / 20 | n24_ma_suong_ao_choang Lv21 (1) 75/75<br>n19_qua_bong Lv21 (1) 76/76<br>n20_bo_canh_cung_da Lv21 (1) 73/73<br>n21_hoa_an_thit Lv20 (1) 74/74<br>n22_hon_den_long Lv21 (1) 71/71 | e26_ba_nam_co_thu Lv22 (1) 37/37 | b29_gau_co_thu Lv22 (1) 22/22 |
| 87 | 12 | 74.2 / 35 / 20 | n24_ma_suong_ao_choang Lv21 (1) 75/75<br>n19_qua_bong Lv21 (1) 76/76<br>n20_bo_canh_cung_da Lv21 (1) 73/73<br>n21_hoa_an_thit Lv20 (1) 74/74<br>n22_hon_den_long Lv21 (1) 71/71 | e25_soi_dau_dan_suong Lv22 (1) 37/37 | b29_gau_co_thu Lv22 (1) 22/22 |
| 88 | 12 | 74 / 35 / 20 | n19_qua_bong Lv21 (1) 76/76<br>n20_bo_canh_cung_da Lv21 (1) 73/73<br>n21_hoa_an_thit Lv20 (1) 74/74<br>n22_hon_den_long Lv21 (1) 71/71<br>n23_lon_rung_reu Lv20 (1) 71/71 | e25_soi_dau_dan_suong Lv22 (1) 37/37 | b29_gau_co_thu Lv22 (1) 22/22 |
| 89 | 13 | 73.8 / 35 / 20 | n19_qua_bong Lv22 (1) 76/76<br>n20_bo_canh_cung_da Lv22 (1) 75/75<br>n21_hoa_an_thit Lv21 (1) 74/74<br>n22_hon_den_long Lv22 (1) 73/73<br>n23_lon_rung_reu Lv21 (1) 72/72 | e25_soi_dau_dan_suong Lv23 (1) 37/37 | b29_gau_co_thu Lv23 (1) 22/22 |
| 90 | 13 | 73.7 / 35 / 20 | n19_qua_bong Lv22 (1) 76/76<br>n20_bo_canh_cung_da Lv22 (1) 75/75<br>n21_hoa_an_thit Lv21 (1) 74/74<br>n22_hon_den_long Lv22 (1) 73/73<br>n23_lon_rung_reu Lv21 (1) 72/72 | e25_soi_dau_dan_suong Lv23 (1) 37/37 | b29_gau_co_thu Lv23 (1) 22/22 |
| 91 | 13 | 73.5 / 35 / 20 | n19_qua_bong Lv23 (1) 71/71<br>n20_bo_canh_cung_da Lv22 (1) 75/75<br>n21_hoa_an_thit Lv21 (1) 74/74<br>n22_hon_den_long Lv22 (1) 73/73<br>n23_lon_rung_reu Lv21 (1) 72/72 | e25_soi_dau_dan_suong Lv23 (1) 37/37 | b29_gau_co_thu Lv23 (1) 22/22 |
| 92 | 13 | 73.3 / 35 / 20 | n19_qua_bong Lv23 (1) 71/71<br>n20_bo_canh_cung_da Lv22 (1) 75/75<br>n21_hoa_an_thit Lv21 (1) 74/74<br>n22_hon_den_long Lv22 (1) 73/73<br>n23_lon_rung_reu Lv21 (1) 72/72 | e25_soi_dau_dan_suong Lv23 (1) 37/37 | b29_gau_co_thu Lv23 (1) 22/22 |
| 93 | 13 | 73.1 / 35 / 20 | n19_qua_bong Lv23 (1) 71/71<br>n20_bo_canh_cung_da Lv22 (1) 75/75<br>n21_hoa_an_thit Lv21 (1) 74/74<br>n22_hon_den_long Lv22 (1) 73/73<br>n23_lon_rung_reu Lv21 (1) 72/72 | e25_soi_dau_dan_suong Lv23 (1) 37/37 | b29_gau_co_thu Lv23 (1) 22/22 |
| 94 | 13 | 72.9 / 35 / 20 | n19_qua_bong Lv23 (1) 71/71<br>n20_bo_canh_cung_da Lv22 (1) 75/75<br>n21_hoa_an_thit Lv22 (1) 72/72<br>n22_hon_den_long Lv22 (1) 73/73<br>n23_lon_rung_reu Lv22 (1) 65/65 ⚠ | e25_soi_dau_dan_suong Lv23 (1) 37/37 | b29_gau_co_thu Lv23 (1) 22/22 |
| 95 | 13 | 72.7 / 35 / 20 | n19_qua_bong Lv23 (1) 71/71<br>n20_bo_canh_cung_da Lv22 (1) 75/75<br>n21_hoa_an_thit Lv22 (1) 72/72<br>n22_hon_den_long Lv22 (1) 73/73<br>n23_lon_rung_reu Lv22 (1) 65/65 ⚠ | e25_soi_dau_dan_suong Lv23 (1) 37/37 | b29_gau_co_thu Lv23 (1) 22/22 |
| 96 | 13 | 72.6 / 35 / 20 | n19_qua_bong Lv23 (1) 71/71<br>n20_bo_canh_cung_da Lv22 (1) 75/75<br>n21_hoa_an_thit Lv22 (1) 72/72<br>n22_hon_den_long Lv22 (1) 73/73<br>n23_lon_rung_reu Lv22 (1) 65/65 ⚠ | e25_soi_dau_dan_suong Lv23 (1) 37/37 | b29_gau_co_thu Lv23 (1) 22/22 |
| 97 | 14 | 72.4 / 35 / 20 | n19_qua_bong Lv24 (1) 73/73<br>n20_bo_canh_cung_da Lv24 (1) 71/71<br>n21_hoa_an_thit Lv23 (1) 72/72<br>n22_hon_den_long Lv23 (1) 75/75<br>n23_lon_rung_reu Lv22 (1) 72/72 | e25_soi_dau_dan_suong Lv25 (1) 34/34 | b29_gau_co_thu Lv24 (1) 22/22 |
| 98 | 14 | 72.2 / 35 / 20 | n19_qua_bong Lv24 (1) 73/73<br>n20_bo_canh_cung_da Lv24 (1) 71/71<br>n21_hoa_an_thit Lv23 (1) 72/72<br>n22_hon_den_long Lv23 (1) 75/75<br>n23_lon_rung_reu Lv23 (1) 68/68 | e25_soi_dau_dan_suong Lv25 (1) 34/34 | b29_gau_co_thu Lv24 (1) 22/22 |
| 99 | 14 | 72 / 35 / 20 | n19_qua_bong Lv24 (1) 73/73<br>n20_bo_canh_cung_da Lv24 (1) 71/71<br>n21_hoa_an_thit Lv23 (1) 72/72<br>n22_hon_den_long Lv23 (1) 75/75<br>n23_lon_rung_reu Lv23 (1) 68/68 | e25_soi_dau_dan_suong Lv25 (1) 34/34 | b29_gau_co_thu Lv24 (1) 22/22 |
| 100 | 14 | YV 8 |  |  | y31_hac_moc_yeu_vuong Lv34 (1) 10/10 |

## Roster (độ khó từng con)

Lệch Lv = công thức (spec 4.2), so với quái x1 cùng Lv, đã nhân hệ số bậc. "Dễ" = tỉ lệ thắng dự đoán trung bình trên khoảng Lv của bậc (cao = dễ). Xuất hiện = các bước có trong bảng.

| Id | Tên | Bậc | Vùng | Tâm vùng | Lệch Lv | Dễ | Lv | Xuất hiện | Ảnh | Ghi chú |
|---|---|---|---|---:|---:|---:|---|---|---|---|
| n01_nam_suong | Nấm Sương | Thường | Edge | 27.1% | -0.1 | 33.7% | 4–10 | 17–37 | thật | quái nền |
| n02_dom_dom_ma | Đom Đóm Ma | Thường | Edge | 14.6% | -0.7 | 35.5% | 1–8 | 1–28 | thật | né cao |
| n03_tho_bong_suong | Thỏ Bông Sương | Thường | Edge | 2.1% | -2.5 | 44.3% | 1–3 | 1–12 | thật | máu thấp, công cao |
| n04_oc_sen_den | Ốc Sên Đèn | Thường | Edge | 10.4% | -1.7 | 36.3% | 1–5 | 1–20 | thật | giáp nhẹ |
| n05_chuot_hat_de | Chuột Hạt Dẻ | Thường | Edge | 18.8% | -0.7 | 35% | 1–9 | 1–29 | thật | né nhẹ |
| n06_ech_la_sen | Ếch Lá Sen | Thường | Edge | 31.3% | 0 | 33.5% | 5–10 | 21–38 | thật | quái nền 2 |
| n07_buom_phan_tim | Bướm Phấn Tím | Thường | Edge | 22.9% | -1.0 | 34.8% | 3–8 | 13–33 | thật | né |
| n08_sau_ken_ngu | Sâu Kén Ngủ | Thường | Edge | 6.3% | +0.1 | 37.7% | 1–6 | 1–16 | thật | máu cao, công thấp |
| n09_rua_reu | Rùa Rêu | Thường | Middle | 52.1% | -2.1 | 39.5% | 9–16 | 39–62 | thật | giáp |
| n10_soi_gai | Sói Gai | Thường | Middle | 39.6% | -3.4 | 40.2% | 8–13 | 30–50 | thật | chí mạng |
| n11_cu_mat_ngoc | Cú Mắt Ngọc | Thường | Middle | 64.6% | -2.2 | 37.9% | 15–18 | 55–71 | thật | chính xác |
| n12_nhim_gai_reu | Nhím Gai Rêu | Thường | Middle | 47.9% | -2.7 | 39.8% | 11–15 | 38–61 | thật | giáp + chí mạng nhẹ |
| n13_doi_suong | Dơi Sương | Thường | Middle | 56.3% | -0.7 | 39.4% | 13–17 | 46–66 | thật | né |
| n14_ran_day_leo | Rắn Dây Leo | Thường | Middle | 43.8% | -3.2 | 39.8% | 8–13 | 34–54 | thật | chí mạng |
| n15_goc_cay_biet_di | Gốc Cây Biết Đi | Thường | Middle | 35.4% | -0.9 | 42.2% | 9–12 | 29–45 | thật | máu + giáp, chậm |
| n16_cao_lua_ma | Cáo Lửa Ma | Thường | Middle | 60.4% | -2.3 | 38.9% | 12–18 | 51–70 | thật | chí mạng + né nhẹ |
| n17_bo_ngua_la | Bọ Ngựa Lá | Thường | Deep | 72.9% | -2.6 | 44.5% | 16–21 | 63–83 | thật | chính xác |
| n18_nhen_to_bac | Nhện Tơ Bạc | Thường | Deep | 68.8% | -2.6 | 44.6% | 16–20 | 62–79 | thật | chính xác + giáp nhẹ |
| n19_qua_bong | Quạ Bóng | Thường | Deep | 81.3% | -2.4 | 44% | 18–24 | 71–99 | thật | né + chí mạng |
| n20_bo_canh_cung_da | Bọ Cánh Cứng Đá | Thường | Deep | 85.4% | -1.9 | 42.8% | 18–24 | 72–99 | thật | giáp cao |
| n21_hoa_an_thit | Hoa Ăn Thịt | Thường | Deep | 89.6% | -1.5 | 41.8% | 18–23 | 80–99 | thật | công cao |
| n22_hon_den_long | Hồn Đèn Lồng | Thường | Deep | 93.8% | -1.3 | 41.4% | 20–23 | 84–99 | thật | né cao |
| n23_lon_rung_reu | Lợn Rừng Rêu | Thường | Deep | 97.9% | +0.7 | 36.2% | 20–23 | 88–99 | thật | máu + công |
| n24_ma_suong_ao_choang | Ma Sương Áo Choàng | Thường | Deep | 77.1% | -2.5 | 44.3% | 17–21 | 67–87 | thật | chính xác + né |
| e25_soi_dau_dan_suong | Sói Đầu Đàn Sương | Tinh Anh | Any |  | +6.1 | 12.4% | 22–25 | 87–99 | thật | Tinh Anh |
| e26_ba_nam_co_thu | Bà Nấm Cổ Thụ | Tinh Anh | Any |  | +2.1 | 19.2% | 20–22 | 70–86 | thật | Tinh Anh |
| e27_ung_gio_bac | Ưng Gió Bạc | Tinh Anh | Any |  | +1.7 | 40.6% | 15–23 | 16–69 | thật | Tinh Anh |
| b28_than_loc_suong | Thần Lộc Sương | Thủ Lĩnh | Any |  | +4.4 | 15.4% | 23–26 | 69–79 | thật | Thủ Lĩnh |
| b29_gau_co_thu | Gấu Cổ Thụ | Thủ Lĩnh | Any |  | +5.8 | 12.9% | 21–24 | 80–99 | thật | Thủ Lĩnh; khoá tay Lv15 (đo lại 250 trận seed 1001: Lv15 56%, Lv16 48.4%; 100 trận cho Lv14-15 61% do nhiễu) |
| b30_nhen_chua_to_suong | Nhện Chúa Tơ Sương | Thủ Lĩnh | Any |  | +3.1 | 25.8% | 23–27 | 36–68 | thật | Thủ Lĩnh |
| y31_hac_moc_yeu_vuong | Hắc Mộc Yêu Vương | Yêu Vương | Any |  | -0.5 | 21% | 34 | 100–100 | thật | Yêu Vương |

## Cảnh báo

- Bước 36 Thường n15_goc_cay_biet_di Lv10: dự đoán 90% vs mục tiêu 83.6% (ngoài ±5)
- Bước 45 Thường n15_goc_cay_biet_di Lv12: dự đoán 87% vs mục tiêu 81.9% (ngoài ±5)
- Bước 51 Thường n14_ran_day_leo Lv12: dự đoán 86% vs mục tiêu 80.8% (ngoài ±5)
- Bước 52 Thường n14_ran_day_leo Lv12: dự đoán 86% vs mục tiêu 80.6% (ngoài ±5)
- Bước 53 Thường n14_ran_day_leo Lv12: dự đoán 86% vs mục tiêu 80.4% (ngoài ±5)
- Bước 54 Thường n14_ran_day_leo Lv12: dự đoán 86% vs mục tiêu 80.3% (ngoài ±5)
- Bước 61 Thường n12_nhim_gai_reu Lv15: dự đoán 84% vs mục tiêu 79% (ngoài ±5)
- Bước 67 Thường n18_nhen_to_bac Lv16: dự đoán 83% vs mục tiêu 77.9% (ngoài ±5)
- Bước 67 Thường n24_ma_suong_ao_choang Lv17: dự đoán 83% vs mục tiêu 77.9% (ngoài ±5)
- Bước 74 Thường n18_nhen_to_bac Lv19: dự đoán 82% vs mục tiêu 76.6% (ngoài ±5)
- Bước 75 Thường n18_nhen_to_bac Lv19: dự đoán 82% vs mục tiêu 76.4% (ngoài ±5)
- Bước 76 Thường n18_nhen_to_bac Lv19: dự đoán 82% vs mục tiêu 76.2% (ngoài ±5)
- Bước 94 Thường n23_lon_rung_reu Lv22: dự đoán 65% vs mục tiêu 72.9% (ngoài ±5)
- Bước 95 Thường n23_lon_rung_reu Lv22: dự đoán 65% vs mục tiêu 72.7% (ngoài ±5)
- Bước 96 Thường n23_lon_rung_reu Lv22: dự đoán 65% vs mục tiêu 72.6% (ngoài ±5)
