# UX spec: Setting trong trận + Chơi lại + Về Home (Slot Five match-3)

- Slug: `match3-settings` · Ngày: 2026-12-03 · Người viết: phiên điều phối (không có agent `ux-designer` trong bộ đang bật, phiên chính làm thay)
- Nguồn: yêu cầu art lead "bắt đầu vẽ UI setting, reset level và quit ra màn home. UI đảm bảo style hiện tại" · ảnh hiện trạng `shots/before_idle.png` · code `Assets/SlotFive/Runtime/SlotFiveGame.cs`, `SlotFiveLayout.cs`, `SlotFiveUi.cs`
- Nguồn thiếu: `Docs/UI/interaction-patterns.md`, `Docs/UI/accessibility-requirements.md` (không có)
- Mockup: v1 `mockup/mock_sheet.png` (art lead: style không hợp, bộ nút cam gỗ là bộ cũ đã ẩn) → v2 `mockup/v2_sheet.png` → 3 bộ kit ChatGPT `generated/kit_A|B|C.png`, so sánh `mockup/kits_compare.png`.
- **Chốt (art lead 2026-12-03): khung popup lấy bản B (đá quý pha lê, hạt kim cương giữa cạnh), nút + bánh răng lấy bản C (viền vàng có cánh).** Home = panel trong cùng scene. Cắt sprite: `tools/slotfive_ui/settings_kit.py` → `Assets/SlotFive/Art/UISheet/T_SF_PopupFrame|PopupHeader|PopupStud|BtnSettings|BtnPrimary|BtnSecondary|BtnClose.png` (nửa cỡ kit, 200 px/unit, khung 9-slice 60).
- Ảnh trong game: `shots/ingame_sheet.png` (Home, HUD, popup, sau Chơi lại, về Home).

## 1. Mục đích
Trong trận người chơi cần: chơi lại đúng màn đang đánh (thua / muốn thử lại), thoát ra màn Home, và tạm dừng khi mở menu. Màn Home tối giản: thấy map + màn đang chọn, bấm CHƠI để vào trận.

## 2. Khung và tỉ lệ
Khung 540×960 dọc, gốc trên trái, y xuống (như `SlotFiveLayout`). Canvas giữ nguyên cấu hình hiện có của `SlotFiveCanvas` (letterbox).

## 3. Bố cục
| Phần tử | Rect (x, y, w, h) | Sprite / kiểu | Ghi chú |
|---|---|---|---|
| `sf-settings` (nút bánh răng) | 482, 10, 50, 50 | `T_SF_BtnSettings` | Góc trên phải, trên dải trống phía trên board (board bắt đầu y 70) |
| `Settings` (lớp phủ) | 0, 0, 540, 960 | màu tối a≈0.65 | Chặn chạm xuống board |
| `Settings/Window` | 70, 250, 400, 430 | `T_SF_PanelLegend` 9-slice 44 | |
| `Settings/Window/Title` | 140, 226, 260, 62 | `T_SF_TagPlayer` + chữ | "CÀI ĐẶT" |
| `sf-replay` | 120, 318, 300, 96 | `T_SF_A_Spin` (đỏ, nút chính) | "CHƠI LẠI" |
| `sf-home` | 130, 430, 280, 88 | `T_SF_A_New` (cam) | "VỀ HOME" |
| `sf-settings-close` | 130, 540, 280, 88 | `T_SF_A_New` | "ĐÓNG" |
| `Settings/Window/Info` | dòng y 646 | chữ 17 px | "<Tên map> · Màn 1-1" / "· Trùm" |
| `Home` (toàn màn) | 0, 0, 540, 960 | `T_SF_StageBg_B` + phủ tối nhẹ | |
| `Home/Title` | tâm (270, 170) | chữ 64 px vàng viền nâu | "SLOT FIVE" |
| `Home/Map` | 110, 250, 320, 70 | `T_SF_TagPlayer` + chữ | tên map |
| `Home/Stage` | tâm (270, 345) | chữ 20 px | "Màn 1-1 · Hero Lv 5" |
| `sf-play` | 110, 700, 320, 110 | `T_SF_A_Spin` | "CHƠI" |

## 4. Trạng thái
- Trận đang chạy: HUD như cũ + nút bánh răng.
- Popup mở: trận **dừng** (không Tick), lớp phủ tối, board không nhận chạm.
- Home: board / nhân vật / HUD ẩn sau Home (Home phủ toàn màn), trận dừng.
- Hết trận: popup vẫn mở được; CHƠI LẠI dùng được.

## 5. Tương tác và input
| Hành động | Phím | Chạm / chuột | Khi nào bị khoá | Gọi tới | Mẫu |
|---|---|---|---|---|---|
| Mở Setting | Esc | `sf-settings` | Đang ở Home | view: tạm dừng Tick | MỚI (popup modal) |
| Đóng Setting | Esc | `sf-settings-close`, chạm lớp phủ | — | view: chạy tiếp | MỚI |
| Chơi lại | R (khi popup mở) | `sf-replay` | — | `Match.LoadEncounter(...)` cùng map + `mapStage` (không map thì `LoadLevel(level)` / `NewMatch()`) | MỚI |
| Về Home | — | `sf-home` | — | view: hiện Home, dừng trận | MỚI |
| Chơi (Home) | Enter / Space | `sf-play` | — | `LoadEncounter` màn đang chọn, ẩn Home | MỚI |

Esc hiện đang đóng Chú giải: thứ tự Esc = đóng Chú giải nếu mở → đóng Setting nếu mở → mở Setting.

## 6. Phản hồi và chuyển động
Popup hiện bằng scale 0.9→1 + alpha trong 0.15 s (thời gian thực, không theo chế độ Nhanh). Nút nhấn: tint tối của `Button` mặc định như các nút cũ.

## 7. Chữ hiển thị
`CÀI ĐẶT`, `CHƠI LẠI`, `VỀ HOME`, `ĐÓNG`, `SLOT FIVE`, `CHƠI`, `Màn {map}-{n}`, `Trùm`, `Hero Lv {n}`. Gom thành hằng số trong một chỗ (`SlotFiveGame.Settings.cs`). Không chữ nướng trong ảnh. Chưa có hệ localization.

## 8. HUD
Thêm đúng 1 phần tử luôn hiện (nút bánh răng 54×58) ở dải trống trên board; không đè board / nhân vật.

## 9. Accessibility
**Mức giả định: Basic** (chưa có `accessibility-requirements.md`): chữ ≥ 16 px, vùng chạm ≥ 44 px (nhỏ nhất là bánh răng 54×58), chữ trắng ngà viền tối trên nút cam / đỏ. Accessibility: NOT ASSESSED cho tới khi có file cam kết.

## 10. Câu hỏi mở (hỏi art lead)
1. Home là panel trong cùng scene hay scene riêng.
2. Vẽ nút bánh răng bằng ChatGPT (1 ảnh) hay dùng tạm.
3. Bật / tắt nhạc, âm thanh: game **chưa có âm thanh nào**, nên chưa đưa vào popup.

## Đã cài (2026-12-03)
Toạ độ cuối ở `SlotFiveLayout` (mục Settings popup + Home); code `Runtime/SlotFiveGame.Settings.cs`. Khác spec: `startAtHome` (Inspector, mặc định bật) cho Play mở ở Home; tạm dừng = không gọi `Step`, lớp `VfxLayer` tắt khi popup / Home mở (particle vẽ đè canvas). UI dựng lúc Play nếu scene chưa có (`EnsureSettingsUi`, gọi cả từ Build Scene / Add Board UI).

## v3 asset (2026-12-03, art lead "bố cục ổn nhưng cần vẽ lại asset")
Bố cục giữ nguyên. Asset ghép từ bộ nút đang dùng trong scene (Art_Local: đá tím, góc chạm vàng, hạt hồng): khung = `T_SF_A_Panel` 9-slice, Chơi lại = `T_SF_A_New` (icon làm mới sẵn có), Về Home / bánh răng = ChatGPT sửa `A_New` / `A_Help` (2 lượt), Đóng = `A_New` bỏ icon, CHƠI = `A_Spin` vàng chữ nâu. Sprite `T_SF_Set_*`, script `tools/slotfive_ui/settings_kit_v3.py`. Chờ duyệt; Build Scene vẫn gán bộ kit B + C cho tới khi chốt.

### v3b (2026-12-03, art lead "khung phần này quá thô, xếp chữ bị lệch, bỏ tên slot five đi")
- Tấm tiêu đề `T_SF_Set_Header` làm lại từ `A_Panel` ở 0,25 (viền mảnh, 9-slice 28), trong phẳng.
- Chữ Chơi lại / Về Home canh trái cùng một x sau icon (`iconCaptionStart` = 0,36 bề rộng art).
- Home bỏ chữ SLOT FIVE (`HomeTitle` đã xoá khỏi `SlotFiveLayout`).
- Ảnh: `shots/v3b_before_after.png`. Danh sách sprite đang hiển thị trong scene: `shots/style_in_use.png` (bộ `A_*` của Art_Local không có trong danh sách: scene không dùng).

### v3g (2026-12-03, góp ý art lead trong phiên)
- "chữ ko nằm trong khung chữ, bỏ mấy cái icon đi": nguyên nhân là `preserveAspect` canh hình theo pivot góc trên-trái nên hình nút lệch khỏi chữ; nút giờ pivot giữa. Bỏ icon.
- "làm cho 3 nút này khác biệt nhau": cùng nút đá trơn, đổi màu đá: Chơi lại xanh lá `T_SF_Set_BtnGreen`, Về Home xanh dương `BtnBlue`, Đóng đỏ `BtnRed` (góc vàng, hạt hồng giữ nguyên).
- "tại sao chưa sửa board tiêu đề? phần màu sáng hơn trong board từ đâu ra?": vùng sáng = mảng giữa của `T_SF_A_Panel` bị kéo giãn; giờ đá trong viền vàng tô phẳng một màu, hạt vàng giữa cạnh bỏ phần đá sáng đi kèm. Tấm tiêu đề dựng lại từ nút đá trơn (9-slice 32).
- Ảnh: `shots/v3g_before_after.png`, `v3g_home.png`, `v3g_settings.png`.

## Bố cục đảo (2026-12-03, art lead "đổi bảng chơi xuống dưới, sân đấu lên trên")
- `SlotFiveLayout`: nhân vật y 150–330, máu / MP y 332–384, bàn chơi 500×500 y 395–895 (bỏ scale 0,88), chú giải trên bàn chơi. Đã đặt trong scene (chưa lưu).
- Nền vẽ lại cho bố cục này (ChatGPT 2 lượt: bản 1 nhân vật che hậu cảnh, bản 2 sân thu gọn, art lead duyệt bản 2): `T_SF_StageBg_Swap`, offset 0.
- Mép bàn: đã thử thêm hạt kim cương nguyên vẹn đè trên ngọc; art lead bỏ ("bỏ khối này đi, đè vào icon rồi"), sau đó "bỏ chứ k phải cắt như thế kia": xoá hẳn 4 nửa hạt trong `T_SF_Board7` (`tools/slotfive_ui/board_nostud.py`, bản gốc ở `backup/`). Ảnh: `shots/board_nostud.png`.
- Chưa làm: `AssignUiSheet` (Build Scene) vẫn gán nền `Art/UISheet/T_SF_StageBg_B`; scene đang dùng nền gán tay.

## Home v2 (2026-12-03, art lead: đường mòn vào rừng, quái hiện ở giữa, thắng thì tiến sâu)
- Bố cục: thẻ màn y 34–174 (tiêu đề map ở trên), quái đứng trên đường mòn (chân y 600) có bóng mềm + sương, tên / Lv dưới chân, nút CHƠI y 708–813. Không khung quanh quái (art lead).
- Nền: ChatGPT, bản ít chi tiết (art lead: "giảm chi tiết chứ k phải làm mờ"). Quái: 6 quái map 1 vẽ lại đơn giản rồi chỉnh theo style hero Kimono B (viền mảnh, màu trầm hơn).
- Luồng: hết trận → kết quả 1,8 s → về Home. Thắng → quái mờ, nền zoom vào điểm cuối đường (`SlotFiveLayout.HomePathVanish`) và tối dần → màn kế + quái mới tiến lại (1,6 s, CHƠI khoá lúc chạy). Thua → về Home, giữ màn. Tiến độ chưa lưu ra file; thắng trùm thì vẫn ở trùm.
- Ảnh: `shots/home_v2_walk_strip.png`, `home_v2_1-2.png`.
