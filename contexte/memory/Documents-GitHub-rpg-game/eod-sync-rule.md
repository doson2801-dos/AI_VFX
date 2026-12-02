---
name: eod-sync-rule
description: Luật cuối ngày 17:30 — lưu kiến thức đã học lên git AI_VFX và xóa screenshot Claude tạo, áp dụng mọi project
metadata:
  type: feedback
---

Mỗi ngày sau 17:30: lưu những gì đã học (memory *.md của mọi project) vào repo AI_VFX (`/home/duonghh/Documents/AI_VFX`, remote doson2801-dos/AI_VFX, chỉ kiến thức/skill/tài liệu, không code) rồi push; đồng thời xóa screenshot Claude đã tạo trong project (ảnh chưa commit trong `Assets/**/Screenshots`). Áp dụng mọi project. Có vấn đề thì hỏi lại.

**Why:** user (ngày 2026-12-02) muốn kiến thức không mất khi đổi máy và project không đầy ảnh rác (rpg-game có 401 ảnh/160 MB).

**How to apply:** tự động bằng crontab 17:25 chạy `~/.claude/scripts/eod_sync.sh` (log `~/.claude/scripts/eod_sync.log`; thử bằng `--dry-run`). Script chép memory vào `AI_VFX/contexte/memory/<project>/`, gọi `tools/sync_knowledge.py` (cron 17:30 sẵn có của repo cũng chạy), rồi xóa ảnh untracked. Nếu user nhắc cuối ngày mà cron chưa chạy thì chạy tay. Vấn đề đã biết: push AI_VFX bị 403 vì gh đăng nhập `duonghh-star` không có quyền ghi vào `doson2801-dos/AI_VFX` (lỗi từ 2026-11-30, commit vẫn ở máy, đang ahead 1). Xem [[lightning-hammer-vfx-batches]] cho ngữ cảnh VFX.
