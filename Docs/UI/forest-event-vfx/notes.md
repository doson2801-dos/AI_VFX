# VFX sự kiện Rừng Sương: đốm sáng bay lên (BẢN XEM TRƯỚC)

Trạng thái: **đã lắp vào game** (2026-12-04, art lead cho làm tiếp; xem mục "Đã lắp" cuối file). Làm theo nhánh nhẹ (B) của skill `vfx-shader`: particle + texture, shader stock. Art lead vắng nên bỏ bước duyệt kế hoạch; giả định ghi ở cuối file.

## Hiệu ứng
Khi slot "Đi dạo Rừng Sương" quay ra **EXP** hoặc **Chỉ số** (Cường lực / Thân pháp / Thể lực), một cụm đốm sáng mềm hiện trên đường rừng phía trước hero (x ≈ 405 / 540 px của dải rừng, ngang mặt đường), bay chậm lên khoảng 80–110 px rồi mờ dần. Toàn bộ kéo dài khoảng 1,3–1,5 s, không có chớp nổ. Quái và rương không có VFX, vẫn dùng art cũ.

| Lớp | sortingOrder | Texture (Library, chỉ `LoadAssetAtPath`) | Blend | Vai trò |
|---|---|---|---|---|
| Glow | 60 | `glow/soft_round/glow_soft_round_016` | Alpha | Vũng sáng dẹt trên mặt đường (Thể lực: đập 2 nhịp như tim) |
| Motes (root) | 61 | `glow/soft_round/glow_soft_round_004` | Alpha | Đốm mềm chính, ra trong 3 đợt nhỏ trong 0,3–0,45 s, bay lên và chậm dần |
| Glint | 62 | `glow/soft_round/glow_soft_round_004` | Additive | Đốm nhỏ sáng nhấp nháy theo cụm (tạo cảm giác lung linh) |
| Twinkle | 63 | `spark/star/spark_star_003` | Additive | 2–5 sao mềm chớp 1–2 lần trong cụm |
| Icon | 64 | `Resources/SlotFive/Forest/T_SF_Forest_*` | Alpha | Icon sự kiện, alpha tối đa 0,6, khoảng 29 px, nổi lên rồi mờ |

Dự phòng texture: mote `glow_soft_round_012`, `_022`; glow `_011`, `_015`; twinkle `spark_star_009`, `_019`.
Đã loại: `_001` (vòng rỗng), `_010` (có màu cam sẵn), `_013/_014/_028/_032` (đĩa đặc, mép cứng), `spark_star_006` (ngôi sao 5 cánh có màu, ra kiểu UI), `_005/_012/_018` (nền đen, không có alpha).

### Bảng màu và khác biệt giữa các biến thể
Màu lấy theo khung icon trong game (EXP cam vàng, Cường lực đỏ, Thân pháp xanh ngọc, Thể lực **xanh lá**; icon Thể lực là khiên tim nền xanh lá nên không chọn xanh dương / tím như gợi ý ban đầu, vì tím chìm vào nền).

| Biến thể | Core → Rim (start colour) | Glow | Chuyển động / timing |
|---|---|---|---|
| `Exp` | `#FFE680` → `#FFAD2E` | `#FFB84D` a0,55 | Cột thẳng, êm; 16 đốm, 4 sao, sống 0,95–1,25 s |
| `Str` (Cường lực) | `#FFC78C` → `#FF6142` | `#FF5938` a0,5 | Nhanh hơn, hẹp hơn, đốm nhỏ chập chờn như tàn lửa (noise to + size noise); 20 đốm, 2 sao, 0,8–1,05 s |
| `Agi` (Thân pháp) | `#C7FFF7` → `#4DEBF2` | `#40D9E6` a0,45 | Xoắn ốc (orbital) + gió lệch sang phải, cụm rộng; 16 đốm, 5 sao, 0,95–1,25 s |
| `Vit` (Thể lực) | `#DBFFB3` → `#6BF273` | `#66F273` a0,55 | Chậm nhất, ít đốm, đốm to; vũng sáng đập 2 nhịp; 11 đốm, 3 sao, 1,2–1,5 s |

Additive cho đốm chính đã thử ở bản v1 và bị loại: trên mặt đường hồng tím, vàng và đỏ cộng thành hồng trắng nên không phân biệt được biến thể. Bây giờ đốm chính và vũng sáng dùng alpha blend để giữ màu; chỉ lớp Glint và Twinkle dùng additive để giữ độ sáng.

## File
- Builder: `Assets/SlotFive/VFX/Forest/Editor/ForestMoteBuild.cs`, menu **Slot Five → VFX → Forest Mote → Build Prefabs** / **Capture Preview Frames**. Không sửa prefab bằng tay; sửa bảng `Specs` rồi build lại.
- Prefab: `Assets/SlotFive/VFX/Forest/Prefabs/VFX_SF_ForestMote_{Exp,Str,Agi,Vit}.prefab`; material ở `Materials/M_SF_ForestMote_*.mat`.
- Scene preview riêng: `Assets/SlotFive/VFX/Forest/Scenes/ForestMote_Preview.unity` (dải rừng + hero đứng, đúng tỉ lệ 24 px = 1 m, không đụng `SlotFive_Match3`).
- Preview: `Docs/UI/forest-event-vfx/preview/forest_mote_{Exp,Str,Agi,Vit}.gif` (540×300, 30 fps, 1,6 s), `forest_mote_contact.png` (4 biến thể × 6 thời điểm), `forest_mote_zoom.png` (vùng effect lúc 0,5 s, phóng 2×), khung gốc 1080×600 ở `preview/frames/`. Tạo lại bằng `python -I tools/slotfive_ui/forest_mote_preview.py` sau khi Capture.

## Cách hiển thị trên UI
Canvas của Slot Five là **Screen Space Camera** (`SlotFiveGame.BuildHierarchy`: `renderMode = ScreenSpaceCamera`, `planeDistance = 1`). Game đã có `_vfxLayer` (`Stage/VfxLayer`, scale 24 px/m), các particle con của nó vẽ đè lên canvas nhờ `sortingOrder` lớn hơn 0. Prefab này theo đúng cách đó: dựng bằng mét trên mặt phẳng XY, gốc ở mặt đường, bay theo +Y. Không cần camera riêng hay UI particle tự viết.

## Lắp vào game (sau khi art lead duyệt)
1. `SlotFiveGame.Forest.cs`: thêm `public GameObject[] forestMotePrefabs = new GameObject[4];` (thứ tự Exp, Str, Agi, Vit), gán trong `SlotFive_Match3` hoặc trong menu Build Scene.
2. Gọi trong `ShowRollResult()`, ở nhánh `ForestEvent.Exp` (index 0) và `ForestEvent.Stat` (index `1 + (int)r.Stat`). Không gọi cho `Monster` / `Chest`.
3. Anchor tính theo toạ độ game px (gốc trên trái của stage 540×960):
   `at = new Vector2(405f, SlotFiveLayout.ForestBand.y + SlotFiveLayout.ForestPathY)` → (405, 435), rồi `SpawnVfx(prefab, at, 0f, 1.7, null)`. `SpawnVfx` đã đổi px sang mét (`ToVfx`), đặt `simulationSpeed` theo `TimeScale` và tự Destroy.
4. **Thứ tự với popup:** `ShowRollResult()` mở popup ngay, có lớp dim phủ cả màn (alpha 0,62) và hộp popup ở y 250–650, che dải rừng. Particle có sortingOrder 60–64 sẽ vẽ **trên** popup. Nên chọn một trong hai cách: (a) đề xuất: phát VFX trước, mở popup sau khoảng 0,6–0,8 s (thêm `forestEventFxDelay` vào Inspector), hoặc (b) giữ popup ngay và hạ sortingOrder bằng cách đặt VFX dưới popup, nhưng uGUI và particle không xen nhau theo sibling được, nên (b) cần cho popup một `Canvas` con `overrideSorting` với order lớn hơn 64.
5. Không cần chạy menu Build của VFX khi lắp; prefab đã có sẵn.

## Tham số tune (bảng `Specs` trong builder)
| Tham số | Ý nghĩa | Khoảng hợp lý |
|---|---|---|
| `Motes`, `Stars` | Số đốm / sao | 8–24 / 0–6 |
| `Life`, `LifeMin` | Tuổi thọ đốm (s) | 0,8–1,6 |
| `Rise`, `RiseMin` | Tốc độ bay lên lúc đầu (m/s, 1 m = 24 px), chậm dần theo `speedModifier` 1 → 0,35 | 3–8 |
| `SizeMin`, `SizeMax` | Kích thước đốm (m) | 0,5–1,5 |
| `Width` | Bề ngang dải phát trên mặt đường (m) | 1,5–3,5 |
| `Orbital`, `DriftX` | Xoắn / gió ngang (Thân pháp) | 0–3 / −1–1 |
| `Noise` | Chập chờn; trên 0,5 thì có thêm nhấp nháy kích thước (Cường lực) | 0–1 |
| `EmitTime` | Thời gian ra 3 đợt đốm (s) | 0,2–0,5 |
| `GlowW/H`, `GlowLife`, `GlowPulse` | Vũng sáng trên đường | |
| Icon alpha 0,6, size 1,2 m, y 2,5 m | Trong `Build()`, lớp 4 | Đặt alpha 0 nếu art lead không muốn icon |

## Giả định (art lead vắng)
- Tên prefab theo luật `VFX_<Tên>` (`VFX_SF_ForestMote_*`) thay cho `FX_SF_ForestMote_*` trong yêu cầu; đặt ở `Assets/SlotFive/VFX/Forest/Prefabs/`.
- Màu Thể lực là xanh lá, không phải xanh dương / tím, để khớp icon và không chìm vào nền tím.
- Có icon mờ ở giữa cụm (alpha 0,6). Icon là ô vuông có khung nên khá cứng; bỏ được bằng cách đặt alpha 0.
- Bỏ bước research web, Anatomy riêng, `check_texture_plan.py` và review `vfx-director` vì đây là bản xem trước UI, nằm ngoài `Assets/VFX/` và không có `Docs/VFX/<Effect>/Plan.md`. Bảng texture nằm ở file này.

## Đã lắp (2026-12-04)
- Code: `SlotFiveGame.Forest.cs` — `PlayEventMotes()` khi reel dừng ở EXP / Chỉ số (`ForestMoteIndex`: Exp 0, Str 1, Agi 2, Vit 3; Quái / Rương -1, không VFX). Popup kết quả mở sau `forestEventFxDelay` (0,7 s); trong lúc chờ QUAY, NHẬN TÚI, phím Enter và thanh tab vẫn khoá (`ForestSpinning` gồm cả lúc chờ). Khi popup mở, đốm còn sống ngừng phát và chạy nốt nhanh x`forestMoteOutSpeed` (4) để không nằm đè popup lâu.
- **Layer riêng:** `Stage/VfxLayer` bị tắt khi đang ở Home (`SetVfxPaused`), nên đốm sáng nằm ở `Stage/HomeRoot/ForestVfx` (cùng transform với VfxLayer: gốc giữa stage, scale 24), tự ẩn theo HomeRoot khi vào trận. Đã lưu trong scene.
- Inspector `SlotFive` (component SlotFiveGame) trong `SlotFive_Match3`: `forestMotePrefabs` = 4 prefab, `forestEventFxDelay` 0,7, `forestMoteAt` (405, 435) = band y 205 + feet 230, `forestMoteLife` 1,7, `forestMoteOutSpeed` 4.
- Ảnh trong game: `ingame/forest_mote_ingame_contact.png` (hàng Exp, Str, Agi, Vit; cột t = 0,35 s và 0,7 s, crop dải rừng), `ingame/*_band.png`, `ingame/vit_popup_open_t070.png` (khung xấu nhất: đóng băng đúng lúc popup mở, trước khi đốm tắt nhanh).

## Chưa kiểm chứng
- Chưa xem trên máy thật / màn khác 540×960.
- Đốm tắt nhanh lúc popup mở chưa quay video để art lead xem cảm giác; nếu vẫn thấy đốm đè popup thì tăng delay (đến ~1,2 s) hoặc cho popup `Canvas` overrideSorting > 64 (cách b ở trên; sẽ phủ dim lên cả thanh tab).
