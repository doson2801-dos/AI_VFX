---
name: ai-anim-vfx-knowledge
description: "VFX knowledge merged into AI_Anim repo (commit 28ed04f, 2026-11-20) - art-lead rules, vfx-maker/shader/code skills, Docs/VFX, contexte; where to read and key rules"
metadata:
  node_type: memory
  type: reference
  originSessionId: 8f50f581-b656-4d49-9783-d29fb69f406a
  modified: 2026-11-20T02:10:29.689Z
---

Commit `28ed04f` của AI_Anim thêm kiến thức VFX Unity (từ dự án VFX_LIb / AI_VFX của một art lead khác). Chỉ có tài liệu và skill, **không có Assets Unity** (texture `Assets/Library/`, build script C#, prefab đều không nằm trong repo; đường dẫn trong tài liệu là Windows `D:/Game_prj/VFX_LIb/...`). Nhánh/đồng bộ trong `contexte/git-sync.md` nói về repo `doson2801-dos/AI_VFX`, không áp dụng cho AI_Anim.

**Đọc ở đâu** (trong `~/Documents/AI_Anim`):
- `.claude/rules/vfx-art-lead.md`: luật cứng của art lead, luật này thắng mọi nguồn khác.
- `.claude/skills/vfx-maker` (texture + particle → prefab, auto mix thành phần), `vfx-shader` (VFX cần shader, dùng lại shader có sẵn trước), `vfx-code` (VFX bằng code Python/numpy → flipbook). Cả ba `disable-model-invocation`: chỉ chạy khi user gõ lệnh `/vfx-maker`, `/vfx-shader`, `/vfx-code`.
- `Docs/VFX/_Anatomy/<loại>.md` (tạo hình chuẩn + "Bất biến" từng loại effect), `Docs/VFX/SHADERS.md` (sổ shader), `Docs/VFX/_Library/LIBRARY.md` (chọn texture), `Docs/VFX/_ArtDirection/PROGRESS.md` (tiến độ, điểm bắt đầu phiên mới), `Docs/VFX/_Recipes/*.json` (recipe mix), `contexte/*.md` (bẫy Unity, công cụ Shape/Review/Mix Lab, Blender VDB).

**Luật chính cần nhớ:**
- Trước mọi VFX phải chốt không gian (air/ground/dir, mặt phẳng, camera mặc định 3/4 nhìn xuống 40°, quy mô so với người 2 m, neo, nền, timing). Thiếu thì hỏi tối đa 2 vòng. Không dùng Horizontal/Vertical Billboard (dựng đứng = Stretched Billboard; nằm đất = Billboard + Render Alignment Local/World).
- Texture lấy từ thư viện trước, xem contact sheet rồi mới chọn; sheet có hướng không spam. Slash = mesh + UV, chỉ dùng shader Coloso.
- Biến thể phải đổi ít nhất hai thứ (mesh/bố cục/timing/lớp phụ) mà vẫn giữ tạo hình cốt lõi (đọc `_Anatomy` trước, chép "Bất biến" vào kế hoạch).
- Kế hoạch duyệt một lần rồi làm; bản nháp để ở `_ArtDirection/`, chỉ đưa vào skill khi art lead nói "chốt"; xoá/đổi lớn thì lưu bản cũ vào `_archive/`. Bàn giao: `check_texture_plan.py` pass → agent khác review → art lead duyệt cuối, không tự chốt "đạt".
- Bẫy Unity: Velocity over Lifetime ba trục phải cùng kiểu curve; Flipbook dùng curve tuyến tính; fog + additive ra ô vuông; sub-emitter Death không kích khi `Simulate` bước lớn.

**Why:** user muốn Claude nắm kiến thức VFX trong repo.
**How to apply:** khi làm VFX trong AI_Anim đọc rule art lead + `_Anatomy` trước. Trong `~/Documents` (dự án rpg-game) có VFX riêng của user, xem [[rpg-game-vfx-asset-locations]]; hai bên khác nhau (đây là quy ước của art lead trong repo AI_Anim). Xem thêm [[ai-anim-repo]].
