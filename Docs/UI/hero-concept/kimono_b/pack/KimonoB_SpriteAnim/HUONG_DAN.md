# Kimono B: bộ sprite anim (bản chốt 2026-12-02)

Kiếm sĩ kimono B, 8 anim vẽ tay (ChatGPT), khung **512 × 512**, nền trong suốt, quay mặt sang **phải**, mọi frame cùng một gốc ở chân.
Bản gồm: attack chém chéo **v3p** (nhịp v3n-B), skill **v3c**, idle / run / hit / die / chuyển tiếp chạy **v3**.

## 1. Trong gói có gì

| Thư mục | Nội dung |
|---|---|
| `Sprites/` | `kb_<anim>.png` (một hàng frame 512 × 512) + `kb_<anim>.json` (toạ độ frame, thời lượng từng frame, lặp hay không, tư thế vào / ra, gốc chân) + `kb_chain.json` (quy tắc nối anim) |
| `Unity/Runtime/` | `SpriteAnimSet.cs` (asset chứa các clip), `SpriteSheetAnimator.cs` (phát anim trên một uGUI `Image`), `SlotFiveSpriteAnim.cs` (gắn vào nhân vật người chơi của Slot Five) |
| `Unity/Editor/` | `KimonoBSpriteImport.cs`: menu **Slot Five → Import Kimono B Sprite Anim** (cắt sprite, pivot = gốc chân, tạo `Resources/SlotFive/PlayerSpriteAnim.asset`) |
| `Unity/SlotFiveGame.cs.patch` | 5 dòng gọi thêm vào `SlotFiveGame.cs` |
| `Unity/Tests/` | Test EditMode (nối anim) + PlayMode (mở cảnh, phát đủ anim, chụp ảnh), tuỳ chọn |
| `Preview/` | GIF từng anim (đúng thời lượng) + `contact_all_frames.png` |

## 2. Các anim

| Anim | Frame | Tổng | Lặp | Vào → ra |
|---|---|---|---|---|
| idle | 5 | 1000 ms | có | N → N |
| run_start | 4 | 332 ms | không | N → R1 |
| run | 7 | 498 ms | có | R1 → R1 |
| run_stop | 4 | 374 ms | không | R1 → N |
| attack (chém chéo) | 8 | 765 ms | không | N → N |
| skill (nhảy bổ) | 10 | 1433 ms | không | N → N |
| hit | 4 | 584 ms | không | N → N |
| die | 6 | 1292 ms | không | N → (nằm, dừng ở frame cuối) |

- **N** = frame đứng (frame 0 của idle), **R1** = frame chạy (frame 0 của run). Frame cuối của anim trước trùng từng pixel với frame đầu của anim sau, nên chỉ đổi anim ở frame cuối là không giật.
- Đứng → chạy phải đi qua `run_start`; chạy → đứng qua `run_stop`. `SpriteSheetAnimator` tự chèn hai đoạn này.
- Thời lượng mỗi frame khác nhau (nhát chém 33 ms, giữ thế 100–133 ms): luôn đọc `duration_ms` trong JSON, đừng phát đều theo fps.
- **Gốc chân**: px (236, 476) tính từ góc trên trái của frame 512. Chiều cao dáng đứng ≈ 306 px.

## 3. Ghép vào Slot Five (project Unity `AI_VFX`, Unity 2022.3.62f3)

Nếu máy kia đã có code (nhánh có `Assets/SlotFive/Runtime/SpriteSheetAnimator.cs`), bỏ qua bước 2 và 3.

1. **Chép sprite**: `Sprites/*` → `Assets/SlotFive/Art/Characters/KimonoB/` (tạo thư mục nếu chưa có).
2. **Chép code**: `Unity/Runtime/*.cs` → `Assets/SlotFive/Runtime/`; `Unity/Editor/KimonoBSpriteImport.cs` → `Assets/SlotFive/Editor/`.
3. **Sửa `SlotFiveGame.cs`**: áp `Unity/SlotFiveGame.cs.patch` (`git apply Unity/SlotFiveGame.cs.patch` từ thư mục gốc project), hoặc thêm tay 5 dòng:
   - sau `BuildFighters();` → `AttachSpriteAnims();`
   - sau `BindMpBars();` → `AttachSpriteAnims();`
   - đầu `OnCastLaunched(Cast c)` → `PlayerAnimOnLaunch(c);`
   - trong `OnCastImpacted`, sau `int ti = (int)c.Target;` → `PlayerAnimOnImpact(c);`
   - đầu `RenderHud()` → `TickSpriteAnims();`
4. Mở Unity, chờ compile xong. Đóng mọi prefab đang mở ở Prefab Mode.
5. Chạy menu **Slot Five → Import Kimono B Sprite Anim**. Console báo `KimonoBSpriteImport: 8 clips -> Assets/SlotFive/Resources/SlotFive/PlayerSpriteAnim.asset`.
   - Không mở Unity: `Unity -batchmode -projectPath <project> -executeMethod SlotFive.Editor.KimonoBSpriteImport.BuildBatch -logFile import.log`
6. Bấm Play ở cảnh `Assets/SlotFive/Scenes/SlotFive.unity`: ô nhân vật người chơi giờ là kiếm sĩ kimono B đang idle.
   - Người chơi ra đòn sát thương → `attack`; đòn cấp ≥ `skillAnimMinTier` (mặc định 2, chỉnh trên component `SlotFiveGame`) → `skill`.
   - Bị trúng đòn (không né) → `hit`; thua → `die`; trận mới → `idle`.
   - Muốn quay về ảnh tĩnh cũ: xoá `Assets/SlotFive/Resources/SlotFive/PlayerSpriteAnim.asset`.
7. (Tuỳ chọn) chép `Unity/Tests/SpriteSheetAnimatorTests.cs` vào `Assets/SlotFive/Tests/EditMode/`, `SpriteAnimInGameCapture.cs` + `SlotFive.Tests.PlayMode.asmdef` vào `Assets/SlotFive/Tests/PlayMode/`, rồi chạy Test Runner. Test EditMode cần `UnityEngine.UI` trong `SlotFive.Tests.EditMode.asmdef`. Test PlayMode chụp ảnh vào thư mục ở biến môi trường `SF_CAPTURE_DIR` (mặc định `Temp/SpriteAnimCapture`).

Cảnh không bị sửa: nếu field `playerSpriteAnim` trên `SlotFiveGame` để trống, code tự lấy `Resources/SlotFive/PlayerSpriteAnim`.

## 4. Dùng ở project Unity khác

- Chép `SpriteAnimSet.cs`, `SpriteSheetAnimator.cs` (bỏ `SlotFiveSpriteAnim.cs`, đổi namespace nếu muốn).
- Nhập sprite: dùng `KimonoBSpriteImport.cs` làm mẫu (đổi `Dir`, `SetPath`, menu), hoặc tự cắt: mỗi frame là ô 512 × 512 trên một hàng, pivot = (236 / 512, 1 − 476 / 512).
- Gắn `SpriteSheetAnimator` lên GameObject có `Image`, gán `set` và `target`, gọi `Tick(dtMs)` mỗi frame (hoặc gọi trong `Update` với `Time.deltaTime * 1000`), `Play("attack")` để ra đòn. Không đổi anim giữa chừng: `Play` chờ tới frame cuối của anim đang chạy.
- Dùng SpriteRenderer thay `Image`: chỉ cần đổi chỗ gán `target.sprite` trong `SpriteSheetAnimator.Apply()`.

## 5. Lưu ý

- Nhân vật quay phải; cần quay trái thì lật bằng scale X = −1 trên GameObject, đừng lật ảnh.
- Frame 33 ms ở 60 fps hiện khoảng 2 tick; ở 30 fps có thể bị bỏ qua (chỉ là frame giữa cung chém, không ảnh hưởng tư thế chính).
- Ảnh do ChatGPT vẽ; nguồn, prompt, các vòng sửa: `Docs/UI/hero-concept/kimono_b/PIPELINE_NOTES.md` và skill `.claude/skills/char-sprite/`.
