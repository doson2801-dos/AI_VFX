---
name: ai-anim-repo
description: "Repo AI_Anim (haunguyen99/AI_Anim) cloned at ~/Documents/AI_Anim - what it is, key docs, auto-pull hook"
metadata:
  node_type: memory
  type: project
  originSessionId: 8f50f581-b656-4d49-9783-d29fb69f406a
  modified: 2026-11-20T01:30:51.066Z
---

Repo `haunguyen99/AI_Anim` (private) cloned 2026-11-20 to `/home/duonghh/Documents/AI_Anim` (branch `main`, gh login = duonghh-star, https). Bộ công cụ làm anim game 3D/Spine 2D cùng Claude Code: Studio / Home (http://127.0.0.1:8780), Mesh/Rig/Pose/Review Lab, xuất FBX cho Unity. Repo chỉ có mã nguồn (không model/video/FBX).

Đọc trước khi làm việc trong repo: `CLAUDE.md` (luật chung, trả lời tiếng Việt, chỉ chụp màn hình khi user yêu cầu, điều khiển Studio qua `tools/studio_cmd.py`), `MAP.md` (bản đồ file, đọc trước khi tạo file mới), `.claude/skills/animation/knowledge/CORE.md` + `INDEX.md` (luật anim, chi tiết ở `details/*.md`), `docs/pipeline_v2.md` (3 quy trình A ref video / B user key blocking trên Frolvy / C chỉ lời; mỗi quy trình có cổng duyệt). Skills riêng của repo: animation, rig, spine2d, studio, project, new_clip, check_fb, push, director, frolvy_rig, ...

Lưu ý: hook/lệnh trong repo viết cho Windows (`.venv/Scripts/python.exe`); trên Linux dùng symlink từ `setup.sh` (xem `docs/harness.md`). Nhánh `master` là nhánh làm việc chứa dữ liệu, không đẩy lên GitHub; `main` chỉ mã nguồn.

Hook auto-pull: `~/.claude/hooks/ai_anim_pull.sh` (SessionStart, `git pull --ff-only`, không chặn phiên), khai báo trong `AI_Anim/.claude/settings.local.json` (đã exclude khỏi git qua `.git/info/exclude`).

**Why:** user muốn Claude nắm kiến thức repo và luôn có code mới nhất.
**How to apply:** khi làm việc trong AI_Anim, theo CLAUDE.md của repo; đừng sửa `.claude/settings.json` của repo để thêm hook cá nhân.
