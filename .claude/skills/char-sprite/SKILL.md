---
name: char-sprite
description: "Làm sprite sheet nhân vật 2D bằng ChatGPT cho game (mặc định khung 512, 12 fps, nền trong suốt, mọi frame cùng gốc ở chân, các anim nối khớp frame đầu / cuối) rồi nhập vào Unity Slot Five. Quy trình: concept → demo chốt dáng cầm vũ khí → sheet ChatGPT từng anim (luôn kèm demo) → tách nền, cắt, scale, canh gốc → so với demo, sửa frame lỗi bằng edit → nhập Unity, chụp trong game. Dùng khi người dùng gọi /char-sprite, hoặc muốn làm bộ anim (idle, run, attack, skill, hit, die) cho một nhân vật mới / làm lại sprite sheet nhân vật. Mẫu đã làm: kiếm sĩ kimono B (Docs/UI/hero-concept/kimono_b/)."
argument-hint: "[tên nhân vật] [ảnh concept / demo nếu có]"
metadata:
  version: "1.0.0"
---

# /char-sprite: sprite sheet nhân vật bằng ChatGPT

Trả lời art lead bằng tiếng Việt. Mỗi bước có **điểm dừng**: gửi ảnh, chờ art lead chốt rồi mới sang bước sau. Không commit trừ khi được bảo.

## Luật bắt buộc
- **Bản quyền:** chỉ thiết kế gốc. Ảnh tham khảo là nhân vật có bản quyền thì chỉ xem để lấy dáng, **không gửi lên ChatGPT**, không ghi tên nhân vật / tác phẩm trong prompt, tả dáng bằng lời; không tạo bản sao (tên, trang phục đặc trưng, vũ khí đặc trưng).
- **Lượt ChatGPT tốn gói:** gom việc độc lập vào một batch (`--concurrency` ≤ 4), đếm lượt và báo ở cuối mỗi bước. Lỗi mạng thì chạy lại 1 lần.
- Ảnh sinh ra không lên git. Không ghi đè file art lead làm tay; bản cũ cất vào thư mục `v_before_*` / `*_v1`.
- Gọi ChatGPT: `python -I tools/gpt_image.py batch --manifest <file>` (máy Linux hiện tại: `node <gpt-image-skill>/scripts/gpt_image.mjs batch …`). Edit: `mode edit`, `edit_target` + `references`.

## Thư mục
`Docs/UI/<feature>/<nhân vật>/`: `source/` (ảnh art lead, chép ngay vì /tmp có thể bị xoá), `sprite/gen/` (master, sheet ChatGPT, manifest), `sprite/` (frame đã cắt), `ingame/` (ảnh chụp), `PIPELINE_NOTES.md` (ghi lệnh, thông số, lỗi).

## Bước 1. Concept
- **Vào:** ảnh art lead, hoặc mô tả → ChatGPT `generate` (2 phương án, tham chiếu style concept có sẵn của dự án).
- **Ra:** `source/concept.png`. **Dừng:** art lead chọn / sửa.

## Bước 2. Demo chốt dáng cầm vũ khí (= master)
- **Vào:** concept + dáng tả bằng lời (tay nào cầm, vũ khí hướng nào, mũi ở đâu).
- ChatGPT hay vẽ vũ khí ngắn / sai chiều. Cách chắc: ChatGPT vẽ thân + tay, rồi dán đúng lớp vũ khí đã tách (`layers/<vũ khí>.png`, xoay đúng góc dưới nắm tay), rồi 1 lượt edit dọn nắm tay (mẫu: `references/prompts.md`, mục demo).
- Kiểm: lưỡi sắc quay đúng phía, đúng tay, đủ chi tiết, không thừa phụ kiện.
- **Ra:** `source/demo_master.png`. **Dừng:** art lead chốt. Từ đây master là bản gốc DUY NHẤT.

## Bước 3. Sprite sheet ChatGPT theo anim
- Viết `sprite/gen/prompts.json` theo `assets/prompts.example.json`: `details` (mọi chi tiết phải giữ, kể cả "NO <phụ kiện đã bỏ>"), `weapon` (vũ khí như master, tay cầm, hướng chĩa), `facing`, `stand` (dáng master), `parts`.
- **Duyệt trước khi vào game:** sheet mới / sửa ra thư mục riêng (`sprite_v3b`, `sprite_v3c`…), gửi GIF cũ cạnh mới + contact, chỉ nhập Unity khi art lead chốt.
- **Mỗi ảnh ≤ 4 frame một hàng** (ảnh trả về ~2172×724 → nhân vật cao ~600 px, đủ cho khung 512). Anim dài tách 2 ảnh (`run_a/b`, `attack_a/b`, `skill_a/b`, `die_a/b`, `trans_start/stop`). Frame đầu / cuối của anim = "EXACTLY the pose of Image 1".
- `python3 .claude/skills/char-sprite/scripts/make_jobs.py sprite/gen/prompts.json sprite/gen` → `jobs_sheets.json`, `grid.json`; chép master vào `sprite/gen/master.png`; chạy batch.
- Bộ anim mặc định (12 ảnh): idle 4, run 3+3, attack 3+3, skill 4+4, hit 4, die 3+3, run_start 4, run_stop 4.
- **Ra:** `sprite/gen/sheet_<part>.png`. Xem từng sheet (ghép dọc, thu nhỏ) trước khi cắt.

## Bước 4. Tách nền, cắt frame, scale, canh gốc
- Viết `sprite/character.json` theo `assets/character.example.json` (frame_size 512, origin [274, 436], stand_height 306, `hair_color` = màu tóc chính để đo cỡ đầu, `stand_idx` = frame dáng master trong từng ảnh).
- `uv run --no-project --with pillow --with numpy --with scipy python -I .claude/skills/char-sprite/scripts/cut_sheets.py sprite/character.json`
- Script: chia ô theo khoảng trắng, đường đất → mốc chân (rồi xoá), tách nền trắng, bỏ viền giấy / khe giấy / gai (bảo vệ lưỡi vũ khí), scale (ảnh có dáng master: chiều cao đứng → 306 px; ảnh run: bề ngang khối tóc bằng idle; die nằm: dùng scale phần trước), đặt gốc chân, khử gai viền, nối anim (N = idle 0, R1 = run 0, kiểm trùng pixel).
- **Ra:** `sprite/<clip>.png` (1 hàng frame) + `.json` (frame, duration_ms, loop, enter / exit pose, origin) + `chain.json` + `contact_all_frames.png`.

## Bước 5. So với demo, sửa frame lỗi
- Ghép master cạnh frame 0 / frame chính của mỗi anim, soi trên nền xám và nền tối ở 100 %: màu, chi tiết (danh sách `details`), cỡ đầu, độ dài và hướng vũ khí, mép (gai, viền trắng, mảng trắng), không chạm khung.
- Lỗi vài frame → **edit đúng sheet đó** (không vẽ lại cả bộ), kèm master / ảnh lớp vũ khí làm tham chiếu, prompt liệt kê thứ tự bộ phận (mẫu sửa vũ khí lắp sai, đổi tay cầm: `references/prompts.md`). Cất sheet cũ, cắt lại.
- **Dừng:** gửi contact (master + frame đầu 6 anim), GIF từng anim (đúng duration từng frame), danh sách lỗi còn lại, số lượt đã dùng.
- **Bắt buộc (art lead 2026-12-02): chưa có "chốt" của art lead thì KHÔNG sang bước 6**, kể cả khi brief / phiên khác bảo làm liền một mạch. Không chép vào `Assets/`, không chạy importer, không thay sprite đang dùng trong game.

## Bước 6. Nhập Unity, chụp trong game
- Trước khi chạy test qua MCP: kiểm `PrefabStageUtility.GetCurrentPrefabStage()` (art lead không mở prefab). Editor của project đang đóng thì chạy batch.
- Chép `sprite/<clip>.png|json` → `Assets/SlotFive/Art/Characters/<Tên>/<prefix>_<clip>.*`. Importer: chép `assets/CharSpriteImport.cs.example` → `Assets/SlotFive/Editor/<Tên>SpriteImport.cs`, đổi `Dir`, `SetPath`, tên menu, prefix (đọc `frame_size` từ JSON, pivot = origin). Asmdef Editor phải tham chiếu `Unity.2D.Sprite.Editor` (package `com.unity.2d.sprite`): importer ghi sprite qua `ISpriteEditorDataProvider` với spriteID cố định theo tên, frame trùng ô dùng chung sprite. **Không dùng `imp.spritesheet = ...`**: sprite mới bị spriteID 0, mỗi lần import Unity sinh ID khác, máy khác clone về bị frame rỗng → nhân vật nháy trắng (lỗi 2026-12-03). Runtime dùng chung: `SpriteAnimSet`, `SpriteSheetAnimator`, `SlotFiveSpriteAnim.cs` (bản sao ở `assets/`).
- `Unity -batchmode -projectPath <AI_VFX> -executeMethod SlotFive.Editor.<Tên>SpriteImport.BuildBatch`, rồi `-runTests -testPlatform EditMode` và `-testPlatform PlayMode -testFilter SpriteAnimInGameCapture` (env `SF_CAPTURE_DIR`) → ảnh trong game.
- **Ra:** `ingame/*.png|gif`. **Dừng:** art lead duyệt trong game.

## Lỗi đã gặp (tránh)
- Sheet 3×2 / 4×2 → nhân vật ~400 px, mất nét vũ khí khi cắt: giữ ≤ 4 frame một hàng.
- ChatGPT đổi tay cầm / lật vũ khí ra sau / quên phụ kiện đã bỏ giữa các sheet: ghi rõ trong mọi prompt; sửa bằng edit kèm ảnh tham chiếu.
- Khử gai bằng opening xoá nét 1 px của lưỡi; bước xoá viền giấy ăn mép sáng của lưỡi → phải bảo vệ vùng lưỡi.
- Cỡ nhân vật lệch giữa các ảnh: đo bằng chiều cao dáng đứng hoặc bề ngang khối tóc, không dùng một hằng số.
- Đường đất ChatGPT vẽ còn sót dưới thân nằm: xoá nét xám mảnh quanh hàng gốc chân.
- GIF xem nhanh phải dùng duration từng frame (GIF đều 160 ms trông như mất nhịp đánh nhanh).
- Nhịp đòn đánh: lấy đà chậm, nhát chém ~33 ms, giữ thế sau chém (`durations`).
- **Đổ người về trước = hông cao, không ngồi tấn** (art lead 2026-12-02): prompt ghi "lean forward, head and shoulders in front of the hips, weight on the front foot, hips high, not crouching, not leaning back"; "more powerful" một mình làm ChatGPT vẽ ngồi xổm, đổ người ra sau.
- **Tay duỗi thẳng + vũ khí nằm ngang = đâm, không phải chém**: chém cần cung từ cao xuống thấp, lưỡi dẫn, tay vung ngang thân; prompt ghi "diagonal downward SLASH arc, NOT a thrust / stab, blade edge leading, arm swings across" + một frame giữa cung (vũ khí ngang vai đang quét xuống).
- **Art lead vẽ hướng vũ khí lên contact** (nét màu từ tay cầm theo từng frame): gửi chính ảnh đó (nhân vật của mình) làm Image 2, prompt "the MAGENTA lines show the direction and reach of the blade, from the hand, per frame" + tả lại hướng từng frame bằng lời; kiểm bằng cách kẻ lại các nét đó lên frame mới.
- **Frame lấy đà vẽ riêng dễ lệch style**: khi sửa / vẽ một frame lẻ, luôn gửi kèm các frame kề (cắt sẵn trên nền trắng, vd `ref_f0_f2.png`) làm tham chiếu, prompt yêu cầu khớp cỡ đầu, thế chân, nét, màu với chúng. ChatGPT edit hay trả lại gần nguyên ảnh khi chỉ đổi tay cầm: đừng tốn thêm lượt, báo art lead.
- **Chỉ cần xoay vũ khí** (đổi góc, không đổi tay): không tốn lượt ChatGPT, dùng script xoay lớp vũ khí quanh nắm tay (mẫu `Docs/UI/hero-concept/kimono_b/scripts/rotate_blade.py`: tách lưỡi + kiếm cách theo màu, trắng hoá chỗ cũ kể cả viền mờ, xoay, dán lại, xoá vụn). Vẽ lại một frame lệch tay: "Redraw ONLY the MIDDLE frame completely from scratch" + gọi tay theo dấu nhìn thấy ("the arm with the flame crest, on the LEFT of the picture").
- **Đổ người mà hông kẹt lại sau là cứng; hông phải đi theo thân lên chân trước**: prompt "push hips forward under the torso, weight shifting onto front leg, fluid line from back foot through hips to shoulders, not bent at the waist with hips left behind"; đo bằng tâm đai / hông so với điểm giữa hai bàn chân.
- **Chân trước cắm, kéo chân sau theo** (cách sửa "hông cứng" art lead chốt): prompt "front foot planted in place, back foot dragged forward following the body". Khi cắt, đặt `anchor_front_foot: ["attack"]` (+ `foot_color` = màu dép, `anchor_front_foot_from: {"attack": 3}` để frame lấy đà đứng tại chỗ vẫn canh theo thân) trong `character.json` để frame canh theo bàn chân trước của dáng đứng N thay vì tâm thân; kiểm x bàn chân trước lệch ≤ 2 px.
- **Ghép ưu điểm hai bản**: edit trên bản có đúng vị trí chân, gửi bản có đúng độ đổ người làm Image 3 với câu "copy its torso lean and reach, but NOT its long back leg"; cấm ngồi phải ghi đủ "NOT squatting, NOT crouching, NOT sitting".
- **Đổ người về trước = lunge**: hạ hông bằng gối trước (đùi gần song song đất) + chân sau duỗi dài, thân thành một đường với chân sau; không phải gập eo (chân thẳng, chỉ cúi thân), cũng không phải ngồi xổm hai gối. Prompt nguyên văn ở `references/kimono_b_pipeline_notes.md` mục 18; đo độ cao hông so với đất bằng `scripts/hip_measure.py`.
- **Anim tấn công cần 2–3 frame hồi về idle**: thêm một ảnh hồi riêng (vd `skill_c`: giữ thế → đứng dậy dần → thu vũ khí → dáng master), ghép bằng `"skill_b:0-2", "skill_c:1-3"` trong `parts`, kéo dài duration frame hồi.
- **Không để ChatGPT tự thêm VFX** (bụi, đá, tia, vệt) vào sprite: mọi prompt ghi "Do NOT add any effects: no dust, no rocks, no debris, no sparks, no motion lines"; VFX làm riêng trong game.
- Vũ khí vươn xa lấn sang ô bên: tăng `window_margin` (vd 380) và dời `origin` x để mũi không chạm mép khung.

## Chi phí (kimono B, tham khảo)
Concept 2 + sửa 1; demo 3–6; sheet 12 (v3, không phải sửa); mỗi frame / sheet lỗi 1 lượt edit. Chi tiết: `references/kimono_b_pipeline_notes.md`.
