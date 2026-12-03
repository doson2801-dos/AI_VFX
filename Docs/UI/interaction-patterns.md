# Mẫu tương tác UI (Slot Five, uGUI)

Thư viện mẫu dùng lại cho `/team-ui`. Tạo 2026-12-03 khi làm `match3-settings` (trước đó chưa có file).

## Popup modal (`match3-settings`)
- Lớp phủ tối toàn khung 540×960 (`Image` raycast + `Button` không transition): chạm ra ngoài cửa sổ = đóng.
- Cửa sổ: `T_SF_PopupFrame` 9-slice + `T_SF_PopupHeader` (tiêu đề) + 3 `T_SF_PopupStud`. Cửa sổ nhận raycast để chạm trong cửa sổ không đóng.
- Mở popup: trận dừng (view không gọi `Step`), `VfxLayer` tắt (particle vẽ đè canvas), Chú giải đóng.
- Phím: Esc = đóng Chú giải nếu đang mở, nếu không thì bật / tắt popup. R trong popup = nút chính (Chơi lại).
- Nút: chính xanh lá `T_SF_BtnPrimary`, phụ xanh dương `T_SF_BtnSecondary`, đóng đỏ `T_SF_BtnClose`; chữ do code (`Label` + `Outline`), không nướng trong ảnh.
- Code: `Assets/SlotFive/Runtime/SlotFiveGame.Settings.cs` (`EnsureSettingsUi` tạo phần thiếu, `BindSettings` tìm theo tên).

## Màn toàn khung (Home)
- Panel phủ toàn Stage, đặt cuối danh sách con (trên mọi thứ); Enter / Space = nút chính (CHƠI).
- Thẻ thông tin dùng cùng khung + header của popup.

## Accessibility
Chưa có `Docs/UI/accessibility-requirements.md`: mức giả định Basic (chữ ≥ 16 px, vùng chạm ≥ 44 px). NOT ASSESSED.
