# VFX_SF_SwordRain — kế hoạch v1 (art lead duyệt 2026-11-29)

Đòn Kiếm của Slot Five: mỗi ô Kiếm ăn được sinh **một thanh kiếm nhọn** bay từ chính ô đó (đúng thứ tự nổ) **đâm vào nhân vật**. Thay `VFX_SF_ProjBlade` + `VFX_SF_HitBlade` (lưỡi cung xoay + vệt chém). Builder `Assets/VFX/SF_SwordRain/Editor/SFSwordRainBuild.cs` (menu **VFX → SF_SwordRain → Build**).

**v2 (art lead 2026-11-29): "kiếm vfx thôi, dạng kiếm khí"** — bỏ thân kiếm đặc vẽ bằng script; thanh kiếm là năng lượng sáng additive hình lưỡi nhọn.

**Không gian:** dir (từ ô Kiếm xuống nhân vật) trên mặt phẳng màn hình XY · camera trực giao nhìn thẳng · neo: root = mũi kiếm, thân kéo về −X; game di chuyển và xoay root · quy mô 24 px = 1 m, kiếm khí dài ~4,6 m (~110 px), kiếm khí dài ~5,8 m, quầng rộng 2,2 m, chắn kiếm khí 3,4 m · nền ảnh lâu đài tím.
*Đã chốt:* 1 ô = 1 kiếm; thân kiếm vẽ bằng script; làm như đòn Sét. *Đề xuất (đã duyệt):* nhịp và các lớp.

**Nhịp:** thanh cách nhau 70 ms (dồn lại khi chuỗi dài), bay ~200 ms nhanh dần, đâm lệch nhau quanh thân, chạm là biến mất, thay bằng hiệu ứng va chạm; thanh cuối chạm đúng lúc trừ máu (cast impact). Chế độ Nhanh: mọi mốc nhân `timeScale`.

**Anatomy:** gần nhất `hero-projectile.md`: bay thẳng, đầu dẫn đúng chiều bay, va chạm nhẹ không thành vụ nổ. Thêm: đâm và cắm lại.

**Tham khảo (2b):** brief đã chỉ rõ cách làm ("như đòn Sét") và hình (kiếm nhọn đâm); không research web thêm. Bố cục "thân kiếm rõ khối + vệt sáng nhọn + tia lửa ngắn khi cắm" là cách làm phổ biến của mưa kiếm 2D.

**Khác bản cũ:** thân kiếm thật thay lưỡi cung xoay; bay theo số ô và đâm cắm thay một viên bay + vệt chém chéo.

## Thành phần

| ID | Prefab | Layer | Vai trò & timing | Carrier | Shader | Texture | Kết thúc |
|---|---|---|---|---|---|---|---|
| K1 | SwordProj | Blade (root) | thân kiếm khí xanh cyan, mũi nhọn bên trái, đuôi tách nhánh | Stretched, pivot 0 | stock Additive | trail_streak_003 | biến mất ngay khi chạm |
| K1b | SwordProj | Edge | sống kiếm + mũi trắng, nhọn hai đầu | Stretched | stock Additive | trail_streak_005 | mất khi kiếm chạm |
| K1c | SwordProj | Aura | quầng năng lượng xanh đậm rộng 2 m | Stretched | stock Additive | trail_streak_003 | mất khi kiếm chạm |
| K1d | SwordProj | Guard | thanh khí ngang 3,4 m gần đuôi, cho đọc ra hình kiếm | Stretched | stock Additive | trail_streak_005 | mất khi kiếm chạm |
| K5 | SwordAppear | Gather (root) + Glow + Glint | tại ô, khi ô nổ xong: vòng khí khép vào, quầng xanh, tia lóe khi lưỡi thành hình (~0,3 s) | billboard | stock Additive | ring_thin_002, glow_soft_round_013, spark_star_009 | mờ hết |
| K2 | SwordProj | Wake | vệt khí kéo sau thân | Stretched | stock Additive | trail_streak_004 | mất khi kiếm chạm |
| K3 | SwordImpact | CutA (root) + CutB | hai nhát cắt chữ X trên thân, game xoay ±60° so với đường kiếm; 0,18 s | billboard | stock Additive | Slash_Onhit_008 | mờ hết |
| K3b | SwordImpact | Shards | 6 mảnh vỡ văng ra theo vận tốc (đầu dẫn trước) | Stretched, sheet 2×4 | stock Additive | spark_shard_002 | co về 0 trong 0,22 s |
| K3c | SwordImpact | Ring | vòng sóng nhỏ 1,25 → 5 m | billboard | stock Additive | ring_thin_002 | mờ 0,18 s |
| K4 | SwordFinal | Flash | chớp vết đâm của thanh cuối, chớp Impact duy nhất | billboard | stock Additive | impact_flash_spiky_014 | 0,18 s |

## Bảng texture

| Thành phần | Thư mục Library | Ảnh chốt + dự phòng | Lý do | Đã loại (vì sao) |
|---|---|---|---|---|
| Thân và quầng (K1, K1c) | `trail/streak` | trail_streak_003; dự phòng trail_streak_004 | có hướng: mũi nhọn bên trái, đuôi tách nhánh, đọc như lưỡi khí; nền đen chỉ dùng Additive | trail_streak_001 / 010 / 011 (nón loe, không có mũi), 007 / 008 (đầu tròn) |
| Sống kiếm (K1b) | `trail/streak` | trail_streak_005; dự phòng trail_streak_006 | hình thoi mảnh nhọn hai đầu, alpha thật | trail_streak_002 (bầu tròn, không nhọn) |
| Vệt (K2) | `trail/streak` | trail_streak_004; dự phòng trail_streak_003 | vệt mềm có mũi, đuôi tách sợi; nền đen chỉ dùng Additive | trail_streak_012 (dải đặc), 013 (nét zig-zag mảnh) |
| Vết cắt (K3) | `Slash/Onhit` | Slash_Onhit_008; dự phòng Slash_Onhit_006 | vết chém ngang dày mép xé, alpha thật, đọc rõ là nhát cắt | 001 / 002 (dọc, 002 nền đen), 004 (đã có màu), 005 / 007 (mờ), 009 (hai vệt chéo cố định), 010 (mũi tên), 012 / 013 (nền đen) |
| Xuất hiện (K5) | `ring/thin`, `glow/soft_round`, `spark/star` | ring_thin_002, glow_soft_round_013, spark_star_009; dự phòng ring_thin_014, glow_soft_round_014, spark_star_016 | đã duyệt ở các effect SF khác, omni, xám | ảnh nền đen / đã có màu như ở bảng trên |
| Mảnh vỡ (K3b) | `spark/shard` | spark_shard_002; dự phòng spark_shard_001 | mảnh nhọn đầu dày ở trái, đúng luật Stretched; 6 hạt vì sheet có hướng | spark_shard_003 (nét gãy rỗng, giống đá vỡ) |
| Vòng sóng (K3c) | `ring/thin` | ring_thin_002; dự phòng ring_thin_014 | đã duyệt ở SF_VoltStrike, omni | ring_thin_004 / 007 / 008 (nền đen) |
| Chớp thanh cuối (K4) | `impact/flash_spiky` | impact_flash_spiky_014; dự phòng impact_flash_spiky_007 | đã duyệt ở SF_Cast (V4) | impact_flash_spiky_002 (nền đen), _004 (có hướng, đã tint) |

**Ngân sách (v3):** mỗi kiếm 5 Particle System bay (Blade, Edge, Aura, Wake, Guard) + 4 khi chạm (Burst, Sparks, Shards, Ring); tối đa ~8 kiếm một lượt; 11 material đang dùng, 10 texture Library.

## v3: đổi impact (art lead duyệt 2026-11-29)
Thay hai nhát cắt chữ X (K3) bằng **mảnh chém toé** theo hướng kiếm đâm, thêm **spark**. Mảnh vỡ (K3b), vòng sóng (K3c), chớp thanh cuối (K4) giữ nguyên. Không gian và nhịp bay không đổi. Bảng K3 phía trên là bản trước.

| ID | Prefab | Layer | Vai trò & timing | Carrier | Shader | Texture | Kết thúc |
|---|---|---|---|---|---|---|---|
| K3 | SwordImpact | Burst (root) | mảnh chém toé từ điểm đâm theo hướng bay, 4 khung tuyến tính, 0,26 s; game xoay theo đường kiếm | billboard, sheet 2×2, pivot lệch | stock Additive | impact_flipbook_005 | tan ở khung cuối, mờ hết |
| K3s | SwordImpact | Sparks | 14 tia nhọn bắn tròn 14–26 m/s, 0,2–0,35 s | Stretched | stock Additive | spark_streak_004 | co về 0 |

| Thành phần | Thư mục Library | Ảnh chốt + dự phòng | Lý do | Đã loại (vì sao) |
|---|---|---|---|---|
| Mảnh chém toé (K3) | `impact/flipbook` | impact_flipbook_005; dự phòng impact_flipbook_023 | art lead chọn A: có hướng, mảnh nhọn toé và rời ra qua 4 khung; dùng đơn, xoay theo đường kiếm | impact_flash_spiky_010 (khối tĩnh, gần chớp thanh cuối), Slash_Onhit_009 (vết cào, hợp chém hơn đâm), Slash_Onhit_008 (bản cũ) |
| Spark (K3s) | `spark/streak` | spark_streak_004; dự phòng spark_streak_005 | tia nhọn sắc, đầu ở mép trái đúng luật Stretched, alpha thật. Cảnh báo `chạm mép` của thư viện: đầu tia sát mép trái, cần xem trong preview | spark_streak_001 / 002 / 006 (nền đen), 003 (đầu vuông) |

## Review
- Vòng 1 (agent độc lập, 2026-11-29): không lỗi nặng. Đã sửa: vệt sau kiếm bị thân che, Anatomy và MAP thiếu. Chờ art lead: đòn Kiếm bị khiên chặn vẫn hiện thêm `VFX_SF_Block` cùng lúc với chớp của thanh cuối.
- 2026-11-29 art lead: giảm cỡ còn 1/2 trong game (`SlotFiveGame.swordScale` = 0,5; prefab giữ nguyên).
- 2026-11-29 art lead: chạm vào người thì kiếm biến mất luôn (bỏ `VFX_SF_SwordStick`), thêm impact khác: `VFX_SF_SwordImpact` (cắt chữ X, mảnh vỡ, vòng sóng).
- 2026-11-29 art lead: đường bay đổi thành nhanh đầu, chậm cuối (ease-out, `swordEaseOut` = 3; trước là p² tăng tốc).
- 2026-11-29 art lead: mọi kiếm đâm vào cùng một điểm (tâm nhân vật), bỏ các điểm lệch.
- 2026-11-29 art lead: thêm đoạn kiếm hiện ở từng ô khi match xong kèm VFX xuất hiện (`VFX_SF_SwordAppear`), rồi mới bay. Lượt có kiếm chờ thêm `swordAppearMs` = 350 ms trước khi phóng.
- 2026-11-29 art lead: đường bay chậm đầu, nhanh sau, 35/65 (hiểu là 35 % thời gian đầu chậm, đi 12 % quãng; 65 % sau đi nốt 88 %). Thay ease-out.
- 2026-11-29 art lead: impact kiếm giảm số hạt và cỡ còn 1/2 (tia lửa 14 → 7, mảnh 6 → 3; kích thước, tốc độ toả, bán kính đều chia đôi).
- 2026-11-29 art lead: impact nổ dạng tròn. Nổ chính `impact_flipbook_019` (sao toả đều, omni, sheet 2×2; thư mục `impact/flipbook`; thay `impact_flipbook_005` một chiều), vòng sóng `impact_radial_ring_007` (vòng gai, omni; thư mục `impact/radial_ring`; thay `ring_thin_002`). Dự phòng: impact_flipbook_006, impact_radial_ring_011. Đã loại: radial_ring 001 / 003 / 004 / 006 (nền đen), flipbook 014 (đã có màu).
- 2026-11-29 art lead: impact phóng to gấp đôi, đổi sang sparkle giống MatchPop: sao lớn + 7 sao toả + 3 sao vừa đều dùng `spark_star_003` (thư mục `spark/star`), vòng `ring_thin_002`. Bỏ `impact_flipbook_019`, `impact_radial_ring_007`, `spark_streak_004`, `spark_shard_002` khỏi impact; game không còn xoay impact. Dự phòng: spark_star_002. Đã loại: spark_star_005 / 013 (nền đen).
- 2026-11-29 art lead: impact kiếm bỏ sao lớn ở giữa và 7 sao nhỏ toả ra; còn vòng mảnh (gốc) + 3 sao vừa; chớp thanh cuối giữ nguyên.
- 2026-11-29: art lead tự chỉnh `VFX_SF_SwordImpact` trong Unity (giữ nguyên). Builder không còn ghi đè prefab này; xoá prefab mới dựng lại bản theo code. Bảng thành phần K3 phía trên không còn đúng với prefab. Sao lưu: `Docs/VFX/SF_SwordRain/_backup/`.
- 2026-11-29 art lead: impact kiếm to gấp đôi trong game (`SlotFiveGame.swordImpactScale` = 2; prefab không đổi).
