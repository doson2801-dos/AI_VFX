# VFX_LIb

Unity project – thư viện VFX.

## Harness (khung làm việc, 2026-11-04)

- **Đầu mỗi hội thoại:** đọc `CLAUDE.md` + `MAP.md`; việc VFX đọc thêm `Docs/VFX/_ArtDirection/PROGRESS.md`.
- Luật art lead: `.claude/rules/vfx-art-lead.md` (tự nạp). **Việc VFX: tra `Docs/VFX/_Anatomy/<loại>.md` (tạo hình bất biến) trước khi làm; chưa có thì research rồi lưu file mới** (2026-11-10). Quy tắc agent / phiên song song: `AGENTS.md`. Mục tiêu + tiêu chí xong: `SPEC.md`.
- Tạo / di chuyển file thì cập nhật `MAP.md`. Học được điều lâu dài thì ghi vào `contexte/<chủ-đề>.md`.
- Sở thích riêng máy: `CLAUDE.local.md` (không commit). Secret chỉ để trong `.env` (không commit).
- Git: https://github.com/doson2801-dos/AI_VFX (private, nhánh `main`). Asset Unity không có trong git; sao lưu lên Google Drive bằng `tools/backup_assets.py` (xem `contexte/asset-backup.md`, 2026-11-30).
  - **Chỉ commit kiến thức + skill + tài liệu** (art lead 2026-11-04): `CLAUDE.md`, `MAP.md`, `SPEC.md`, `AGENTS.md`, `contexte/`, `.claude/rules/`, `.claude/skills/`, mọi `Docs/**/*.md`. **Không** commit file code của Assets (`.cs`, `.shader`, `.py`…), BuildReport, asset.
  - **Hai nhánh, hai việc** (art lead 2026-11-10; mục đích: đổi máy / đổi nền tảng vẫn còn thông tin cũ): `main` = kiến thức, **có trên GitHub**; `master` = nhánh làm việc ở máy, chứa cả tài nguyên (Assets, builder…), **chỉ ở máy, không bao giờ push** (hook `pre-push` chặn). Có thay đổi skill / luật / `.md` / cấu hình dùng chung thì **commit lên git ngay**, không đợi cuối ngày.
  - Công cụ: `tools/sync_knowledge.py` (commit phạm vi kiến thức lên `master`, chép từng commit sang `main` bằng index tạm, không đổi nhánh, rồi push `main`). Chạy bởi hook `Stop` (sau mỗi lượt Claude, khi đã bật trong `.claude/settings.json`), Task Scheduler `VFX_LIb Auto Commit` lúc **17:30** (`tools/auto_commit.ps1`, phòng khi sửa ngoài Claude), hoặc tay `python -I tools/sync_knowledge.py [--dry-run]`. Log `tools/auto_commit.log`. Chi tiết + cách dựng lại ở máy mới: `contexte/git-sync.md`.
  - Phạm vi kiến thức: như trên, thêm `.gitignore`, `.mcp.json`, `.claude/settings.json`, `.claude/launch.json`, `tools/sync_knowledge.py`, `tools/auto_commit.ps1`, `Docs/VFX/_Library/*.csv` (bảng tra Library).
- **Texture cho mọi skill lấy từ `Assets/Library/`** (2026-11-04; cây chia lại 2026-11-09: `<nhóm>/<vai trò>/<nhóm>_<vai trò>_NNN`). **Chọn theo `Docs/VFX/_Library/LIBRARY.md`** (thành phần → thư mục), xem ảnh rồi chốt; nguồn ở `library_index.csv`. Slash của `/vfx-shader` dùng `Assets/Library/Slash/Main_tex(Uvmesh)/` làm texture chạy UV.

## Skill VFX_Maker (`/vfx-maker`): ĐÃ XOÁ (art lead 2026-11-26, vì đã cũ)

- Bản lưu đầy đủ (v2.3.1, gồm mix / auto_mix, references, scripts): `Docs/VFX/_ArtDirection/_archive/vfx-maker_2.3.1_2026-11-26/`.
- Review Lab chuyển ra `tools/review-lab/` (dùng chung cho `/vfx-code`, `/vfx-shader`). Build kit `VfxBuildKit` ở `Assets/VFX/_Kit/Editor/`, `ComponentKit` ở `Assets/VFX/_Components/_Kit/Editor/` (đã nằm trong Assets, builder cũ vẫn chạy).
- Luật không gian vẫn ở `.claude/rules/vfx-art-lead.md` và `.claude/skills/vfx-shader/references/direction.md`. Luật mix thành phần tự động (`auto_mix.py`, Mix Lab) đã **bỏ** (art lead 2026-11-26); công cụ nằm trong bản lưu và `Docs/VFX/_ArtDirection/tools/mix_lab/`.
- Việc "texture + particle → prefab" làm bằng `/vfx-shader` (cần shader / mesh) hoặc `/vfx-code` (bằng code); luật art lead vẫn áp dụng như cũ.
- Đọc lại các mục lịch sử nhắc `vfx-maker` trong file này như lịch sử, không phải skill còn dùng.

## Skill: vfx-code (`/vfx-code`, 2026-11-03)

VFX hoàn toàn bằng code, tổng hợp từ ~50 thư viện VFX mã nguồn mở trên GitHub (danh mục + giấy phép: `references/sources.md`). Ở `.claude\skills\vfx-code\`, version `1.2.0`.

- **Skill tách riêng** (art lead 2026-11-03; `vfx-maker` đã xoá 2026-11-26): điểm chung với skill khác chỉ là gọi **Review Lab** để review.
- Tự chứa: `lib/core.py` (Canvas, xuất sheet, `--check`) + `fxlib` (noise có chu kỳ, SDF, polar, toon, dissolve/erosion, sét, lửa) + `stylize` (minerva) + `particles` (three.quarks / Godot / Effekseer) + `fluid` (stable fluids). Builder Unity riêng: `assets/VfxCodeBuild.cs` (menu `VFX/vfx-code/Build From Json...`).
- Lệnh: `python -I D:/Game_prj/VFX_LIb/.claude/skills/vfx-code/lib/render.py <effect.py> --project . --effect <Tên> --gif --check --review` → sheet + json vào `Assets/VFX/<Tên>/Textures/`, preview + GIF + BuildReport vào `Docs/VFX/<Tên>/`, rồi dựng Review Lab.
- Luật art lead vẫn áp dụng: không gian trước (thiếu thì hỏi), không Horizontal / Vertical Billboard, khói thuỳ, vệt chém = mesh + UV, Frame over Time tuyến tính.
- 4 mẫu trong `examples/` (shockwave, spark burst, lightning loop, fluid plume), đều qua `--check`.
- **Realtime code + shader, không texture** (v1.2.0, 2026-11-09): mục 5b + `references/electric-bolt.md`. Mẫu đã duyệt: ElectricBolt (tia điện A→B), shader lưu ở `assets/shaders/` (`SH_VFX_ElectricBolt`, `SH_VFX_GlowStar`), builder `assets/ElectricBoltBuild.example.cs`.

## Skill: vfx-shader (`/vfx-shader`, tạo lại 2026-11-03)

Skill dựng prefab chính (từ 2026-11-26, sau khi `vfx-maker` bị xoá): effect cần shader / mesh **và** nhánh nhẹ particle + texture thuần. Ở `.claude/skills/vfx-shader/`, version `1.4.0`. Gọi bằng `/vfx-shader`; **worker / agent gọi được** (bỏ `disable-model-invocation`).

- **v1.4.0 (2026-11-26, art lead duyệt gợi ý 1–8):**
  - Mở đầu bằng `references/effect-index.md` (loại effect → Anatomy → reference → builder / prefab đã có).
  - `tools/unity_build.py`: build + chụp preview mọi máy (lock chung, tự build trên bản copy khi Unity đang mở, không `-nographics`).
  - `VfxBuildKit` 1.2.0: `StrictRules` + `RuleChecks` kiểm sortingOrder trùng, Horizontal / Vertical Billboard, pivot Stretched, Frame over Time thẳng (template đặt `StrictRules = true`).
  - Quy trình texture 6 bước + `check_texture_plan.py` + review `vfx-director` đưa vào skill.
  - Luật chép lặp trong skill đã bỏ; "Kỹ thuật prefab" (Scaling Mode, root Particle System, cấu trúc prefab) chuyển vào `.claude/rules/vfx-art-lead.md`.

- **Bước 2b research nhanh trên mạng** (art lead 2026-11-09, v1.3.0): trước khi chọn shader, tìm 3–5 nguồn VFX tương tự, ghi "Tham khảo" vào kế hoạch (`references/web-research.md`).
- Thứ tự: dùng lại shader có sẵn → mở rộng → viết mới (nhẹ, một pass, Built-in + URP). Định hướng không gian bắt buộc (thiếu thì hỏi), kế hoạch duyệt 1 lần, prefab dựng bằng build script, Review Lab.
- **Tornado / cột gió + học từ prefab tham chiếu** (art lead 2026-11-06, v1.2.0): tornado làm lại từng lớp từ `Stupid_Tornado_Projectile` của rpg-game (`references/tornado.md`; mẫu `Assets/VFX/WindTornado/`). Brief "học theo prefab X": copy theo GUID + render + dump + đọc mesh / texture / Shader Graph trước khi dựng (`references/study-reference.md`; công cụ `scripts/copy_closure.py`, `assets/RefRender.example.cs`). Không tự làm mesh khi họ có, không bỏ lớp chỉ vì hồng.
- **Slash chỉ làm bằng bộ Coloso** (`VFXLib/ColosoShaderAdditive|Alpha|AlphaCutOut_Optimized`, art lead 2026-11-03), theo `references/coloso.md`: texture xám, màu từ ramp / Color over Lifetime, `MaskTex` = `T_VFX_Gradient_01`, stream `Custom1XYZW`.
- Mesh nhập: `Assets/VFX/_Imported/Mesh/` (55 `SM_VFX_*`). Shader nhập: `Assets/VFX/_Imported/RpgGame/` (xem `README.md` trong đó).
- Ví dụ làm xong: `Assets/VFX/Slash360/` (vệt chém 360°, hiện chỉ còn nguyên tố Đất; bản 5 nguyên tố lưu ở `_archive/Slash360_5elements_2026-11-03/`), ghi chú `Docs/VFX/Slash360/Plan.md`; `Assets/VFX/IceSpike/` (gai đâm lên: bản Băng pha lê và bản Đất đá, cùng hiệu ứng nhưng khác mesh, bố cục, timing).
- **Có khác biệt giữa các effect / biến thể, không chỉ đổi màu** (art lead 2026-11-04): khi làm effect mới hoặc biến thể (ví dụ Băng → Đất), đổi ít nhất hai trong mesh / vị trí-bố cục / timing / lớp phụ so với bản đã có. **Nhưng đúng yêu cầu: biến thể vẫn là cùng hiệu ứng; không tự biến nó thành một effect khác.** Effect khác chỉ làm khi art lead yêu cầu.
- Bản `/vfx-shader` cũ (quad + noise) đã gộp vào vfx-maker rồi xoá 2026-11-02, bản lưu ở `Docs/VFX/_ArtDirection/_archive/vfx-shader_skill_2026-11-02/`.

## Skill: team-ui (`/team-ui`, 2026-11-27)

Điều phối đội UI Unity (uGUI) cho một màn hình / HUD / popup: bối cảnh → UX spec → review spec → visual + danh sách asset → cài đặt → review song song → polish. Chuyển thể từ `team-ui` của Claude Code Game Studios: bỏ `project.yaml`, `/ux-design`, `/ux-review`, agent engine / accessibility riêng; engine cố định Unity + uGUI, review qua ảnh chụp từ UnityMCP.
- Agent: `ux-designer` (spec, review, accessibility), `ui-programmer` (sprite, code uGUI, build / test / chụp qua MCP; **trả danh sách file trước, ghi sau khi duyệt**), `art-director` (chỉ `--team small`).
- **`image-artist`** (2026-11-29): làm / sửa ảnh UI và concept qua ChatGPT bằng skill `gpt-image` (`I:\Slot_battle\Game_AI\gpt-image-skill`, Codex CLI kèm ứng dụng ChatGPT desktop, đã đăng nhập ChatGPT; không API key; gọi qua `tools/gpt_image.py`). Ảnh vào `Docs/UI/<feature>/generated/` (không lên git). Gọi riêng được, hoặc `/team-ui` gọi khi thiếu asset. Cần ứng dụng ChatGPT desktop đã đăng nhập (đã thử 2026-11-29). Mỗi ảnh tính lượt gói ChatGPT.
- Tài liệu ở `Docs/UI/<feature>/`; mẫu ở `Docs/UI/_templates/`. Chưa có `Docs/UI/accessibility-requirements.md` thì báo cáo luôn ghi `Accessibility: NOT ASSESSED`, không báo đạt.
- Cách làm UI theo kiểu SlotFive: dựng bằng code, toạ độ ở file layout riêng, sprite gán qua menu build scene.
- `.claude/agents/` không nằm trong phạm vi `tools/sync_knowledge.py`, nên 3 agent này chỉ ở máy cho tới khi thêm vào `SCOPE_RE`.

## Skill: char-sprite (`/char-sprite`, 2026-12-02)

Sprite sheet nhân vật 2D bằng ChatGPT: concept → demo chốt dáng → sheet từng anim (luôn kèm demo, ≤ 4 frame / ảnh) → `scripts/cut_sheets.py` cắt khung 512, gốc chân, nối anim → so demo, sửa bằng edit → nhập Unity Slot Five, chụp trong game. Ảnh tham khảo nhân vật có bản quyền chỉ lấy dáng, không gửi ChatGPT. Mẫu đã làm: `Docs/UI/hero-concept/kimono_b/sprite_v3/`.

## Scene chung VFX_Showcase (2026-11-03)

Mọi VFX để chung một scene: `Assets/VFX/_Showcase/Scenes/VFX_Showcase.unity`. Khi chạy có giao diện (uGUI dựng bằng code, `Assets/VFX/_Showcase/Runtime/VfxShowcase.cs`) để đổi qua lại: danh sách theo nhóm bên trái, Prev / Replay / Next, Loop, Speed, 3 góc camera (Top-down 60°, 3/4 40°, Side 8°). Phím: ← → đổi VFX, Space phát lại, 1/2/3 camera, L loop, con lăn chuột zoom. **UI tự fit mọi tỉ lệ game view** (2026-11-13): Canvas `ScaleWithScreenSize` 1280×720 + `ScreenMatchMode.Expand` (vùng 1280×720 luôn nằm gọn, màn rộng hơn thì giãn thêm); nút co chữ thay vì ngắt dòng.
- **Môi trường thực tế** (2026-11-04): trời hoàng hôn, nắng ấm + bóng mềm, sương, nền đất, sàn đá tròn 16 m ở giữa, đá tảng và cột vỡ xung quanh; **không còn spawn hình tham chiếu `Reference_2m`** (art lead 2026-11-05); dựng bởi `Editor/VfxShowcaseEnvironment.cs` (Built-in, không asset ngoài).
- **VFX nằm sẵn trong Hierarchy** (2026-11-04): `VFX_Instances` chứa một prefab instance cho mỗi effect, xếp hàng cách nhau 16 m trên trục X. Kéo từng cái để sắp vị trí. **Danh sách khi chạy lấy từ Hierarchy**: xoá một cái thì mất khỏi danh sách, tắt (disable) thì ẩn, kéo thêm prefab vào `VFX_Instances` thì có thêm (nhóm "Scene", tên theo GameObject), đổi thứ tự thì đổi thứ tự; tên và nhóm của các effect do Build Scene tạo lưu ở component `VfxShowcaseTag`. Khi Play, UI chọn effect thì bật cái đó (camera bám theo vị trí của nó) và tắt các cái khác. **Build Scene giữ nguyên setup** (art lead 2026-11-05): mở scene có sẵn, giữ camera, môi trường, đèn, vị trí / xoay / override của từng instance và mọi thứ tự thêm; chỉ thêm effect trong `Included` chưa từng được đặt (nối cuối hàng). Effect đã xoá tay không bị thêm lại (nhớ ở `VfxShowcase.addedPrefabs`). Mỗi lần chạy tự lưu bản sao ở `Assets/VFX/_Showcase/Scenes/_Backup/` (giữ 5 bản). Dựng lại từ đầu chỉ bằng menu **VFX → Showcase → Rebuild Scene From Scratch** (có hỏi xác nhận).
- Tạo / cập nhật scene: menu **VFX → Showcase → Build Scene** (`VfxShowcaseBuild.cs`): chỉ gom các effect trong danh sách `Included` của `VfxShowcaseBuild.cs` (hiện: `VFX_Slash360_*`, `VFX_IceSpikeFan_*`, `VFX_HealCircle`, các effect điện, `VFX_FireballThrow`, `VFX_VioletThunder` (kèm Toxic / Gold), `VFX_VioletStorm`, `VFX_FireTornado`, `VFX_FireballStraight`, `VFX_FireballCharge`, `VFX_WindSlash`, `VFX_WindBurst`, `VFX_SummonCircle`, `VFX_CastCircle` (2026-11-25); các effect cũ khác chưa thử nên chưa đưa vào). Thêm effect mới thì thêm tiền tố tên prefab vào `Included`. **Thêm VFX mới thì chạy lại menu này**; build lại một VFX đã có thì không cần (instance trong scene tự cập nhật theo prefab). Thiếu prefab IceSpike thì tự build.
- **Đèn demo chỉ trong Showcase, lúc Play** (art lead 2026-11-05: "thêm vào scene showcase thôi"; không gắn vào prefab, không cần chạy menu): `Assets/VFX/_Showcase/Runtime/VfxShowcaseLights.cs` giữ bảng `Table`; khi Showcase khởi động, mỗi effect trong bảng được bật module Lights của một lớp (đèn bám theo hạt và nhịp của lớp đó, màu + đường cong cường độ theo bảng). Không sửa prefab, không lưu vào scene. Lớp đã bật Lights bằng tay trong scene thì giữ nguyên. Effect mới: thêm một dòng vào `Table`.
- Effect bay xa (projectile): đặt `focusOffset` trên `VfxShowcaseTag` (camera nhìn vào giữa đường bay) và xoay instance trong `VfxShowcaseBuild` (ví dụ FireballThrow: Y 90°, focus z 4).
- VFX mới (kể cả của `/vfx-shader`, `/vfx-code`) cần prefab tên `VFX_<Tên>.prefab` trong `Prefabs/` và một dòng trong `Included` để vào danh sách.

## Review Lab (web review, không cần mở Unity)

- Lệnh: `python -I D:/Game_prj/VFX_LIb/tools/review-lab/build_review.py --project . [--effect Tên]` → `Docs/VFX/_Review/index.html` (1 file tự chứa).
- Gồm: timeline preview, flipbook, ảnh/GIF, so sánh A/B, ghim góp ý, nút "Xuất phản hồi" để dán vào chat.
- Dùng chung cho `/vfx-code`, `/vfx-shader`. Có cấu hình `review-lab` trong `.claude/launch.json` (cổng 8776).

Trạng thái công việc VFX: đọc `Docs/VFX/_ArtDirection/PROGRESS.md` trước.
