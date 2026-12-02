# Hướng dẫn build Slot Five (match-3) trên máy mới

## Yêu cầu
- Unity **2022.3.62f3** (đúng bản này, xem `ProjectSettings/ProjectVersion.txt`).
- Git.
- Có mạng ở lần mở đầu để Unity tải package `spine-unity` / `spine-csharp` từ GitHub (ghim commit `a1f7e8d9...` trong `Packages/manifest.json` và `packages-lock.json`).
- Không cần MCP / Claude để build. Package `com.coplaydev.unity-mcp` chỉ để agent điều khiển Unity, có thể bỏ qua.

## Các bước
1. `git clone` repo rồi `git checkout unity-match3`.
2. Mở thư mục project bằng Unity Hub (Unity 2022.3.62f3). Lần đầu import lâu, chờ Package Manager tải xong Spine (thanh tiến trình góc dưới phải).
3. Mở scene `Assets/SlotFive/Scenes/SlotFive_Match3.unity`. Đây là scene duy nhất trong game, đã nằm trong Build Settings (index 0).
4. Play để chạy thử, hoặc `File > Build Settings > Build` để build.

## Cấu trúc art (đều nằm trong git, kèm `.meta`)
- `Assets/SlotFive/Art/`: UI, icon, `UISheet`, nhân vật `Characters/KimonoB` (sprite sheet + json cắt khung), `Generated`.
- `Assets/SlotFive/Art_Local/`: bộ art UI mới của máy Windows, scene đang dùng phần lớn từ đây.
- `Assets/SlotFive/Spine/`: hero Spine (skeleton, atlas, prefab) và code setup.
- `Assets/SlotFive/Resources/SlotFive/`: `PlayerSpriteAnim.asset` nạp bằng `Resources.Load`.
- `Assets/VFX/SF_Cast`, `SF_SwordRain`, `SF_VoltStrike`: prefab VFX của game (kèm scene demo từng effect).
- `Assets/Library/`: **chỉ 16 texture đang dùng** của thư viện texture VFX (khoảng 1,3 MB), đã đưa vào git bằng `git add -f` kèm `.meta`. Thư viện đầy đủ (~168 MB) không nằm trong git.

## Menu Slot Five còn dùng được
Build Scene, Rebuild UI (ghi đè chỉnh tay, có hộp thoại xác nhận), Apply Layout, Add Board UI (match-3), Build Hero Spine Prefab, Put Hero Spine In Scenes, Import Kimono B Sprite Anim, Levels/*, Progression/*.
Bản sao scene trước khi Apply Layout / Rebuild UI nằm ở `SceneBackups/SlotFive/` (gốc project, ngoài git, giữ 5 bản).

## Kiểm nhanh
- Console không có lỗi đỏ sau khi import.
- Mở scene: không có "Missing" trong Hierarchy / Inspector.
- `Window > General > Test Runner > EditMode`, assembly `SlotFive.Tests.EditMode`: 184 test, tất cả pass.
- Play 3 giây không lỗi.

## Sự cố hay gặp
- Lỗi `Spine` namespace / missing script: package Spine chưa tải. Mở `Window > Package Manager`, kiểm mạng, bấm Resolve; nếu vẫn lỗi, xoá `Library/PackageCache` rồi mở lại.
- Texture VFX tím hoặc "Missing": thiếu file trong `Assets/Library/**`. Phải lấy từ git (có `.meta`), đừng chép riêng ảnh.
- Mở project bị hỏi chọn bản Unity khác: cài đúng 2022.3.62f3.

## Ghép folder SlotFive_ArtUsed
- `I:/Slot_battle/SlotFive_ArtUsed/` và `SlotFive_ArtUsed.zip` chỉ là **bản xem / tra cứu** art (không có `.meta`). Trên máy mới, dùng repo là đủ.
- Nếu chỉ có folder ArtUsed mà không có repo: clone repo trước, rồi chép nội dung vào `Assets/` của project đã clone theo đúng cấu trúc (`Library/` -> `Assets/Library/`, `SlotFive/` -> `Assets/SlotFive/`, `VFX/` -> `Assets/VFX/`), ghi đè file cùng tên, **không xoá `.meta` có sẵn**. Cách này chỉ để cập nhật ảnh.
- Không chép riêng ảnh vào project mới: Unity gắn mọi tham chiếu (material, sprite, prefab) bằng GUID trong `.meta`. Ảnh không có `.meta` sẽ được cấp GUID mới, material và prefab mất tham chiếu (hiện tím / Missing).
