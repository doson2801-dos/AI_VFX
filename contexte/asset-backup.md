# Sao lưu art asset lên Google Drive (2026-11-30)

Art lead: "có cách nào để khi tôi chuyển qua máy khác thì art asset vẫn còn không" → chọn **Google Drive**.

Git (`.gitignore`) chỉ giữ code + tài liệu. Phần còn lại (ảnh, scene, prefab, material, asset, `.meta` của asset, `ProjectSettings/`, ảnh ChatGPT trong `Docs/**/generated/`, `.claude/settings.local.json`) đóng thành một file zip bằng `tools/backup_assets.py`, rồi đưa lên Drive.

- Không đóng gói: `Library/ Temp/ Logs/ obj/` (Unity tự dựng lại), `.env` (secret, chép tay nếu cần), `CLAUDE.local.md`, `*.lock`, `mono_crash*`.
- Lần đầu (2026-11-30): 1913 file, 493 MB, zip 438 MB. Khôi phục thử ra thư mục trống: đủ 1913 file, scene trùng từng byte.

## Bản trên Drive
| Ngày | File | Code đi kèm | Link |
|---|---|---|---|
| 2026-11-30 | `AI_VFX_assets_20261130_1607_unity-match3_ae89659.zip` (438 MB) | `unity-match3` @ `ae89659` | https://drive.google.com/file/d/1BaUQ51reaJ1Dici08ldX-81kcM5wf1-Z/view |

Bản mới tải lên thì thêm một dòng ở đây.

## Sao lưu (máy đang làm)
```
python3 -I tools/backup_assets.py pack                              # chỉ tạo zip ở ~/AI_VFX_backup (giữ 3 bản)
python3 -I tools/backup_assets.py pack --upload gdrive:AI_VFX_backup  # tạo zip + đẩy lên Drive (giữ 3 bản trên Drive)
```
Tên file: `AI_VFX_assets_<ngày_giờ>_<nhánh>_<commit>.zip`; commit trong tên cho biết bản code đi kèm.

Đẩy thẳng lên Drive cần **rclone** (một lần mỗi máy, art lead tự làm vì phải đăng nhập Google):
1. `sudo apt install rclone` (Linux Mint) / Windows: `winget install Rclone.Rclone`.
2. `rclone config` → `n` (new remote) → tên `gdrive` → loại `drive` → để trống client id / secret → scope `1` (full) → đăng nhập Google trong trình duyệt → xong.
3. Thử: `rclone lsd gdrive:`.

Chưa có rclone thì vẫn được: chạy `pack` rồi kéo file zip trong `~/AI_VFX_backup/` lên drive.google.com bằng tay.

## Khôi phục (máy mới)
1. `git clone https://github.com/doson2801-dos/AI_VFX.git` rồi `git checkout <nhánh trong tên zip>` (ví dụ `unity-match3`).
2. Tải zip mới nhất từ Drive (web, hoặc `rclone copy gdrive:AI_VFX_backup/<file>.zip .`).
3. `python3 -I tools/backup_assets.py restore <file>.zip` (mặc định không ghi đè file đã có; thêm `--overwrite` để ghi đè).
4. Mở project bằng Unity 2022.3; lần đầu Unity dựng lại `Library/` (lâu).

## Lưu ý
- Zip là ảnh chụp tại một thời điểm, không có lịch sử từng file. Sao lưu sau mỗi đợt làm art lớn, hoặc cuối ngày.
- Code ở git và asset ở zip nên cùng thời điểm (commit trong tên zip); khôi phục đúng nhánh / commit đó để `.meta` khớp GUID.
