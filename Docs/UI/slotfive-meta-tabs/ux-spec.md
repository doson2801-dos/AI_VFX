# UX spec: Thanh tab Meta (Trang bị / Home / Nâng cấp / Shop) cho Slot Five

- Slug: `slotfive-meta-tabs` · Ngày: 2026-12-03 · Người viết: ux-designer
- Giai đoạn: **WIREFRAME BASE** (khối xám, chữ, nút) + **LOGIC trước**, art đẹp sau (art lead). Mọi sprite là placeholder, chữ do code.
- Nguồn: brief `Docs/SlotFive/brief_forest_slot.md` (mục 1 chỉ số, 2 slot, 3 trang bị, 6 đã dựng) · `Docs/SlotFive/brief_match3.md` 13-14 · code `Assets/SlotFive/Runtime/SlotFiveGame.Forest.cs`, `ForestWalk.cs`, `SlotFiveProgression.cs`, `SlotFiveGame.Settings.cs`, `SlotFiveLayout.cs` · mẫu `Docs/UI/interaction-patterns.md`, `Docs/UI/match3-settings/ux-spec.md`
- Nguồn thiếu: `Docs/UI/accessibility-requirements.md` (không có) · ảnh demo / UI sheet cho 3 màn mới (không có, đây là wireframe) · không có tiền tệ nào trong brief (xem mục 11.1)
- **Sửa 2026-12-03 (art lead):** rương **tự mở** khi NHẬN TÚI (Home) và khi mua / nhận quà ở Shop; **bỏ hàng nút rương** khỏi màn Trang bị; không còn lưu rương chưa mở. Kho đầy: món dư **tự bán ra vàng** (câu hỏi 6).

---

## 0. Hiện trạng (đọc từ code, 2026-12-03)

**Tài nguyên / tiền tệ.** Chưa có tiền. Chỉ có: EXP, 3 chỉ số gốc nhặt được (`ForestHero.BonusStats[3]`), rương đếm theo bậc (`_chestsOwned[3]` trong `SlotFiveGame`, chưa mở được: popup ghi "trang bị: chưa làm"), lượt quay (`ForestWalk.SpinsLeft`, 15 / ngày). Brief cũ loại "credit, tiền thật, cửa hàng" khỏi game Slot Five gốc; brief rừng chỉ nhắc "Mua thêm lượt: chưa làm" và "đá cường hoá: làm sau".

**Chỉ số hero.** `ForestHero` { Level, Exp, BonusStats[3] }, `StatTotal(s) = 5 + (Level-1) + BonusStats`, `FreePoints = 3 x (Level-1)` (**chưa phân được, và chưa trừ đi điểm đã phân**). Điểm gốc **chưa tác động vào trận**. Vào trận: `ForestFight()` tạo `new Encounter(rules, new HeroProfile(_fhero.Level), ...)`, tức hero chỉ có level; `HeroProfile.Equipment` (kiểu `StatBonus`: hp, hpPct, mp, attack, attackPct, critPct, accuracyPct, dodgePct, armor) **đã chừa chỗ, đang để trống** và `ProgressionRules.HeroStats(t, level, bonus)` đã cộng nó vào `FighterStats` (HP gốc `sfPlayerMaxHp` 450, MP `sfMaxMp` 100, Attack 100, crit 5%, dodge 5%, armor 0, tăng 2% / level). Đường nạp bonus vào trận chỉ cần điền `HeroProfile.Equipment`; không phải dựng hệ chỉ số song song.

**Nơi lưu.** `PlayerPrefs`, tiền tố `SF.Forest.` (step, spins, chief, cleared, bagExp, bagStat0-2, bagChest0-2, stat0-2, chest0-2, lv, exp, day). Sang ngày mới (`SF.Forest.day`) gọi `ForestWalk.NewDay()`.

**Nút / màn hiện có trên Home rừng** (`Stage/Forest`): `sf-forest-spin` (QUAY), `sf-forest-home` (VỀ NHÀ = nhận túi đi dạo), `sf-forest-hero` (NHÂN VẬT = popup chỉ đọc), `sf-forest-popup`; chip hero (Lv + EXP), thẻ tiến trình, 3 cuộn, dòng lượt, dòng túi. Nút bánh răng `Settings` **không dùng được khi ở Home** (`OpenSettings` bỏ qua khi `HomeOpen`). Phím: Enter / Space = QUAY hoặc đóng popup; editor: N = thêm lượt, Delete = đi lại rừng.

**Layout.** Canvas `ScaleWithScreenSize`, tham chiếu 540x960, `Expand`; mọi toạ độ ở `SlotFiveLayout` (Rect y xuống, gốc trên trái). Vùng Home hiện dùng tới y 952 (`ForestHomeBtn` / `ForestHeroBtn` y 886..952, `ForestBag` 852..882) nên **không còn chỗ trống ở đáy**: phải dời (mục 3.2). Trong trận, bàn 500x500 chiếm y 395..895.

**Cách dựng UI.** `EnsureSettingsUi()` -> `EnsureForestUi()` dựng sẵn vào Hierarchy khi thiếu (giữ chỉnh tay), khi Play `BindForestRefs()` tìm theo tên bằng `Need<T>(parent, "path")`. Meta phải theo đúng kiểu này (luật art lead: UI nằm sẵn trong Hierarchy, bind theo tên).

---

## 1. Mục đích

Home hiện chỉ có một việc: quay slot đi dạo. Người chơi đang có EXP, điểm chỉ số, rương mà **không có chỗ dùng**. Thanh tab dưới đáy thêm vòng tăng sức mạnh quanh Home: (1) **Trang bị**: xem đồ nhận được (rương đã tự mở), mặc / tháo / bán đồ, thấy chỉ số trận; (2) **Home** (đi dạo, như cũ); (3) **Nâng cấp chỉ số**: phân điểm tự do và rèn thêm bằng vàng; (4) **Shop**: đổi vàng lấy lượt quay / rương. Tất cả cuối cùng chỉ làm một việc: đổi chỉ số hero khi vào trận match-3.

## 2. Khung và tỉ lệ

- Khung tham chiếu **540x960 dọc**, gốc trên trái, y xuống (đúng `SlotFiveLayout`).
- Tỉ lệ cần hỗ trợ: 9:16 và 9:19.5 (Canvas Scaler `ScaleWithScreenSize` + `Expand` giữ nguyên; vùng thừa là nền, **tab bar bám đáy Stage, không bám đáy màn hình**).
- Tab bar cao **80** (y 880..960). Thanh trượt vào vùng an toàn: phần dưới 16 px của thanh là đệm (tránh thanh cử chỉ), vùng chạm tab thật cao 64 (>= 44).
- Màn mở bởi tab chiếm **vùng trên (0, 0, 540, 880)**.

## 3. Bố cục

### 3.1 Thanh tab (Stage/MetaTabs)

| Phần tử | Rect (x, y, w, h) | Kiểu | Ghi chú |
|---|---|---|---|
| `MetaTabs` (nền) | 0, 880, 540, 80 | khối xám đậm | luôn sau cùng trong Stage khi hiện |
| `sf-tab-equip` | 0, 880, 135, 80 | nút, icon áo giáp + nhãn "TRANG BỊ" | tab 1 |
| `sf-tab-home` | 135, 880, 135, 80 | nút, icon **2 kiếm bắt chéo** (46 px, lớn hơn icon khác 38 px) + nhãn "HOME" | tab 2, mặc định |
| `sf-tab-upgrade` | 270, 880, 135, 80 | nút, icon mũi tên lên + nhãn "NÂNG CẤP" | tab 3 |
| `sf-tab-shop` | 405, 880, 135, 80 | nút, icon túi + nhãn "SHOP" | tab 4 |

**Đổi 2026-12-04 (art lead, khi duyệt skin `Docs/UI/meta-tabs-art/`):** 4 tab **chia đều** 540 / 4 = 135 px; bỏ ô Home rộng hơn (bản cũ 112 / 204 / 112 / 112). Home vẫn nổi bật nhờ icon lớn hơn.
| `Badge` (mỗi tab) | góc phải trên tab: (w-26, 6, 14, 14) | chấm | hiện khi có thông báo |
| `LockShade` | 0, 880, 540, 80 | khối đen 55% | bật khi bị khoá, chặn raycast |
| `Indicator` | dải 6 px phía trên tab đang chọn | khối sáng | thêm hình ngoài màu (mục 9) |

Nhãn chữ cao >= 16 px. Icon placeholder = chữ cái trong khối xám cho tới khi có art.

### 3.2 Home (rừng) sắp lại cho vừa tab bar

Chỉ dời phần đáy, phần trên giữ nguyên `SlotFiveLayout.Forest*`:

| Phần tử | Cũ | **Mới** | Ghi chú |
|---|---|---|---|
| `ForestSpinsText` | 0,750,540,28 | 0, 748, 540, 26 | |
| `ForestSpinBtn` | 155,772,230,76 | **110, 774, 200, 70** | |
| `sf-forest-home` (đổi tên hiển thị "NHẬN TÚI") | 45,886,215,66 | **320, 778, 150, 62** | cạnh nút QUAY; tránh nhầm với tab HOME |
| `sf-forest-hero` (NHÂN VẬT) | 280,886,215,66 | **bỏ** | nội dung chuyển sang tab Trang bị (mặc định, câu hỏi 3) |
| `ForestBag` | 45,852,450,30 | 45, 846, 450, 30 | y max 876 < 880 |
| `ForestGold` / `ForestDiamond` (MỚI) | | 235, 18, 140, 36 / 383, 18, 130, 36 | 2 chip ví (Vàng + Kim cương) cạnh chip hero (12,12,215,48) |

### 3.3 Wireframe: Home + tab bar

```
 0                          540
 +--------------------------------+ y0
 |[Lv3 Kiếm Sĩ EXP][$1,240][KC 35]|  chip hero + ví Vàng + Kim cương
 |  ( dải rừng cuộn, hero chạy )  | y205..505
 |  +- thẻ Rừng Sương 40% -----+  | y85..200
 |  [ 3 cuộn slot ]               | y522..747
 |        Lượt hôm nay: 12 / 15   | y748
 |   [   QUAY   ]  [ NHẬN TÚI ]   | y774..844
 |   Túi: EXP 120 · Vàng 60 · ... | y846
 +--------------------------------+ y880
 |[TRANG ][== HOME (2 kiếm) ==][NÂNG ][SHOP ]|
 | BỊ  o |      chọn       |  CẤP o|    o  |
 +--------------------------------+ y960
```

### 3.4 Màn Trang bị (`Stage/MetaEquip`, 0,0,540,880)

| Phần tử | Rect | Kiểu / ghi chú |
|---|---|---|
| `Title` | 170, 14, 200, 40 | tag "TRANG BỊ" |
| `Wallet` (dùng chung, mọi màn Meta) | 250, 14, 278, 40 | 2 chip cạnh nhau: `Wallet/Gold` (250, 14, 140, 40) "$ 1,240" và `Wallet/Diamond` (398, 14, 130, 40) "KC 35"; `Title` dịch trái nếu chồng |
| `HeroArt` | 130, 66, 280, 290 | hình hero đứng (frame mặc định của `SpriteAnimSet`), placeholder khối xám nếu thiếu |
| `Slot_Weapon` | 24, 80, 72, 72 | ô trái 1 |
| `Slot_Hat` | 24, 170, 72, 72 | ô trái 2 |
| `Slot_Armor` | 24, 260, 72, 72 | ô trái 3 |
| `Slot_Boots` | 444, 80, 72, 72 | ô phải 1 |
| `Slot_Ring` | 444, 170, 72, 72 | ô phải 2 |
| `Slot_Jade` | 444, 260, 72, 72 | ô phải 3 |
| `StatCard` | 24, 366, 492, 128 | 8 dòng 2 cột: Lv, Sinh lực, Nội lực, Tấn công, Phòng thủ, Chí mạng, Chính xác, Né tránh; chữ 16 |
| `BagHeader` | **24, 500, 492, 44** | "Túi đồ 12 / 30" + nút `sf-sell-white` "BÁN TRẮNG" (**352, 500, 164, 44**; sửa 2026-12-03 theo QA: vùng chạm >= 44). **Không còn `ChestRow`** (rương tự mở, mục 11.2) |
| `Grid` (ScrollRect dọc) | **24, 548, 492, 328** | lưới 5 cột x ô 88 + khoảng 10, ~3,3 hàng thấy được (y 548..876), cuộn tới 30 ô |
| `DetailSheet` (modal) | 20, 150, 500, 640 | xem 3.5 |

Ô trang bị rỗng: khối xám + tên ô ("Vũ khí"...). Ô có đồ: viền theo độ hiếm + chấm hiếm (1-5) + "Lv n".

```
+--------------------------------+
| [TRANG BỊ]  [$ 1,240] [KC 35]  |
| [Vũ khí]  .--------.  [Giày ]  |
| [Mũ   ]  |  HERO   |  [Nhẫn ]  |
| [Áo   ]  '--------'  [Ngọc ]   |
| +- Lv3 -------------------+    |
| | Sinh lực 470  Nội lực 104|   |
| | Tấn công 112  Phòng thủ 3|   |
| | Chí mạng 5.3% Chính xác 1|   |
| +--------------------------+   |
| Túi đồ 12/30     [BÁN TRẮNG]   |
| [##][##][##][##][##]  <-cuộn   |
| [##][##][##][##][##]           |
| [##][##][  ][  ][  ]           |
| [##][##][##][##][##]           |
| [##][  ][  ][  ][  ]  (3,5 hàng) |
+--------------------------------+
```

### 3.5 Chi tiết món (`DetailSheet`, hiện khi chạm món trong túi hoặc ô đang mặc)

Hai cột so sánh: "ĐANG MẶC" (trái) | "MÓN NÀY" (phải), bên dưới 3 nút.

| Phần tử | Rect (tương đối sheet) |
|---|---|
| `Title` (tên + hiếm: "Kiếm Lam Lv9") | 20, 16, 460, 40 |
| `ColCurrent` | 20, 70, 220, 300 |
| `ColNew` | 260, 70, 220, 300 |
| `DeltaRow` (so chỉ số trận) | 20, 380, 460, 150 |
| `sf-gear-equip` ("MẶC" / "THAY") | 20, 548, 180, 64 |
| `sf-gear-sell` ("BÁN +60") | 210, 548, 140, 64 |
| `sf-gear-close` ("ĐÓNG") | 360, 548, 120, 64 |

Cột mỗi món: dòng chính (tô khác), 0-4 dòng phụ. `DeltaRow` liệt kê chênh chỉ số **trận** (Sinh lực, Tấn công, Phòng thủ, Chí mạng, Chính xác, Né tránh, Nội lực) kèm `+n` (chữ "+" và mũi tên lên) / `-n` (mũi tên xuống), bỏ dòng bằng 0. Nếu món mở từ ô đang mặc: nút "THÁO" thay "MẶC", cột trái trống.

### 3.6 Màn Nâng cấp chỉ số (`Stage/MetaUpgrade`)

| Phần tử | Rect | Ghi chú |
|---|---|---|
| `Title` | 150, 14, 240, 40 | "NÂNG CẤP" |
| `Wallet` | 390, 14, 138, 40 | |
| `FreeCard` | 24, 64, 492, 56 | "Điểm tự do: 12" (+ gợi ý "Lên cấp được 3 điểm / cấp") |
| `Row_Strength` / `Row_Agility` / `Row_Vitality` | 24, 134 + i x 150, 492, 140 | i = 0, 1, 2 |
| trong hàng: `Icon` | 12, 12, 64, 64 | icon chỉ số (đã có `T_SF_Forest_Strength/Agility/Vitality`) |
| `Name` + tổng | 88, 10, 200, 28 | "Cường lực 21" |
| `Detail` | 88, 40, 220, 60 | "gốc 9 + tự phân 3 + rèn 2 + nhặt 7 + đồ 0" chữ 16, 2 dòng |
| `Effect` | 88, 102, 396, 28 | "mỗi điểm: +1 Tấn công, +0,05% Chí mạng" |
| `sf-stat-add-N` ("+ ĐIỂM") | 332, 12, 148, 56 | dùng điểm tự do, miễn phí |
| `sf-stat-train-N` ("RÈN 60 $") | 332, 74, 148, 56 | tốn vàng; chữ ghi giá + cấp "Cấp 3 / 20" |
| `Preview` | 24, 590, 492, 128 | cùng khối `StatCard` của Trang bị, hiện chỉ số trận hiện tại |
| `Hint` | 24, 730, 492, 60 | chú thích công thức |

```
+--------------------------------+
| [NÂNG CẤP]  [$ 1,240] [KC 35]  |
| Điểm tự do: 12                 |
| +- [icon] Cường lực 21 ------+ |
| | gốc 9+phân 3+rèn 2+nhặt 7   | |
| | +1 Tấn công, +0,05% Chí mạng| |
| |            [ + ĐIỂM ]       | |
| |            [ RÈN 60 $ 3/20 ]| |
| +----------------------------+ |
| (Thân pháp ...)  (Thể lực ...) |
| +-- chỉ số trận --------------+|
+--------------------------------+
```

### 3.7 Màn Shop (`Stage/MetaShop`)

Hàng cố định, mỗi thẻ cao 110 / 150.

| Phần tử | Rect | Ghi chú |
|---|---|---|
| `Title`, `Wallet` | như trên | "SHOP" |
| `Card_Daily` | 24, 70, 492, 100 | "Quà hằng ngày: Rương gỗ", nút `sf-shop-daily` "NHẬN" (miễn phí) |
| `Card_Spins` | 24, 184, 492, 110 | "+5 lượt quay", nút `sf-shop-spins` "100 $", dòng "Hôm nay 1 / 3" |
| `Card_ChestWood` | 24, 308, 156, 200 | nút `sf-shop-wood` "20 KC" (Kim cương), "Hôm nay 0 / 5" |
| `Card_ChestSilver` | 192, 308, 156, 200 | nút `sf-shop-silver` "60 KC", "0 / 2" |
| `Card_Gold` | 360, 308, 156, 200 | nút `sf-shop-gold` "150 KC", "0 / 1" (rương vàng **có bán**, không còn khoá) |
| `Note` | 24, 520, 492, 60 | "Hàng làm mới lúc 0 giờ. Không dùng tiền thật." |

```
+--------------------------------+
|  [SHOP]   [$ 1,240] [KC 35]    |
| +- Quà hằng ngày: Rương gỗ ---+|
| |                  [  NHẬN  ]  ||
| +- +5 lượt quay (1/3) --------+|
| |                  [  100 $ ]  ||
| +[Gỗ 20KC][Bạc 60KC][Vàng 150KC]|
+--------------------------------+
```

## 4. Trạng thái

**Tab bar**

| Trạng thái | Hiển thị |
|---|---|
| Không chọn | nền xám đậm, icon + chữ xám sáng |
| Chọn | nền sáng hơn, `Indicator` 6 px phía trên, chữ in đậm (không chỉ đổi màu) |
| Thông báo (`Badge`) | chấm tròn góc phải trên + dấu "!" bên trong |
| Bị khoá | `LockShade` đen 55%, `Button.interactable = false`, chặn raycast cả thanh |
| Ẩn | `MetaTabs` SetActive(false) khi vào trận |

Ma trận ngữ cảnh -> thanh tab:

| Ngữ cảnh | Thanh tab |
|---|---|
| Home idle, tab nào cũng được | hiện, mở |
| Cuộn slot đang quay (`ForestSpinning`) | hiện, **khoá** |
| Popup rừng đang mở (kết quả quay, gặp quái, VỀ NHÀ...) | hiện, **khoá** (popup phải xử lý xong) |
| Popup chi tiết món / popup nhận đồ `MetaReward` mở (từ Home, Shop) | hiện, **khoá** (đóng popup mới đổi tab) |
| Đang trong trận match-3 (`HomeOpen == false`), kể cả giây giữ kết quả (`resultHoldMs`) | **ẩn** hoàn toàn |
| Trận xong, về Home (`ForestFightEnded`) | hiện, **tự về tab Home**, rồi mới hiện popup THẮNG / THUA |
| Khởi động | tab Home |

**Thông báo (Badge)**
- Trang bị: có món mới chưa xem (cờ `IsNew`, gồm món vừa nhận từ rương tự mở). Chấm tắt khi mở món đó. (Không còn điều kiện "có rương chưa mở".)
- Nâng cấp: `FreePoints > 0` **hoặc** đủ vàng rèn ít nhất một chỉ số chưa max.
- Shop: còn quà hằng ngày chưa nhận.
- Home: không có chấm (lượt quay luôn hiện ở chính màn).

**Màn Trang bị:** rỗng (chưa có đồ: lưới trống + chữ "Chưa có trang bị. Nhận túi ở Home để có đồ."); đủ / thiếu ô; kho đầy 30 / 30 (không chặn gì ở màn này; món dư đã tự bán lúc nhận, xem popup `MetaReward`).
**Chi tiết món:** món mặc được / món đang mặc (nút THÁO) / ô trái trống (không so sánh, chỉ hiện món).
**Nâng cấp:** hết điểm tự do (nút "+ ĐIỂM" mờ); đủ vàng (nút sáng + giá); **thiếu vàng** (nút mờ, giá đỏ có dấu "thiếu 40"); **tối đa** (nút mờ, chữ "TỐI ĐA 20 / 20").
**Shop:** đủ / thiếu vàng; **hết hàng hôm nay** (nút mờ, "Hết lượt hôm nay"); quà đã nhận ("ĐÃ NHẬN"); kho đầy vẫn mua được rương: rương mở ngay, món dư tự bán ra vàng và báo trong popup `MetaReward`.
**Kết thúc:** không có màn kết thúc; mọi thao tác kết quả tức thì. Toast 1.2 s báo lỗi / thành công.

## 5. Tương tác và input

| Hành động | Phím | Chạm / chuột | Khi nào bị khoá | Gọi tới (API logic) | Mẫu |
|---|---|---|---|---|---|
| Chọn tab Trang bị / Home / Nâng cấp / Shop | **1 / 2 / 3 / 4** | chạm tab | thanh bị khoá (bảng mục 4) | `TabBarModel.TrySelect(tab)` | MỚI: Thanh tab |
| Tab kế / trước | **E / Q** (vòng không quay) | không (chạm tab) | như trên | `TabBarModel.TrySelect(Next/Prev)` | MỚI |
| Về Home | **Esc** (khi không có popup) | chạm tab Home | như trên | `TrySelect(Home)` | Popup modal (Esc) |
| QUAY / đóng popup rừng | Enter / Space (**chỉ khi tab Home**) | nút QUAY | đang quay, hết lượt | `ForestSpin()` có sẵn | có sẵn |
| NHẬN TÚI | **B** (tab Home) | nút | đang quay / popup | `ForestGoHome()`: vàng vào ví, điểm chỉ số vào hero, **mọi rương trong túi mở ngay** (`MetaState.OpenChestsFromBag`), hiện popup `MetaReward` | có sẵn + MỚI |
| Di chuyển con trỏ lưới | **mũi tên** | chạm ô | detail đang mở | `GearGridCursor` (UI, không giữ state game) | MỚI: lưới túi đồ |
| Mở chi tiết món | **Enter** trên ô | chạm món (túi hoặc ô mặc) | | (chỉ UI) | MỚI: bottom sheet |
| Mặc / Thay / Tháo | **M** trong sheet (hoặc Enter lần 2) | nút MẶC / THAY / THÁO | túi đầy khi THÁO | `Loadout.Equip(id)` / `Unequip(slot)` | MỚI |
| Bán món | **X** trong sheet | nút BÁN | món đang mặc (phải tháo trước) | `MetaState.Salvage(id)` | MỚI |
| Bán nhanh Trắng | **Shift+X** | nút BÁN TRẮNG | không có món Trắng | `MetaState.SalvageRarity(White)` | MỚI |
| Đóng sheet / popup nhận đồ | **Esc** (popup nhận đồ: cả **Enter / Space**) | nút ĐÓNG / chạm ngoài (sheet) | | Popup modal |
| Chọn hàng chỉ số | **Lên / Xuống** | chạm hàng | | | |
| Dùng điểm tự do | **+** (hoặc **P**) | nút + ĐIỂM | hết điểm | `StatPoints.Allocate(stat)` | MỚI: bước nâng |
| Rèn bằng vàng | **Enter** trên hàng | nút RÈN | thiếu vàng / tối đa | `StatTraining.Buy(stat)` | MỚI |
| Mua trong Shop | **mũi tên** chọn thẻ + **Enter** | nút giá | thiếu vàng / hết hàng | `Shop.Buy(itemId)` (rương mua **mở ngay** + popup `MetaReward`) | MỚI |
| Nhận quà hằng ngày | **Enter** trên thẻ quà | nút NHẬN | đã nhận | `Shop.ClaimDaily()` (rương gỗ **mở ngay** + popup `MetaReward`) | MỚI |
| Dev (editor): +1000 vàng | **G** | không | chỉ Editor (`metaDevKeys`) | `Wallet.Add` | khớp phím dev N / Delete |

UI không giữ trạng thái game: mọi nút gọi cột "Gọi tới" rồi vẽ lại từ `MetaState`. Chạm ngoài sheet = đóng (như popup settings). Mọi nút có cả phím và chạm. Phím số 1-4 không đụng phím trận (trận không có thanh tab, nhận phím riêng).

## 6. Phản hồi và chuyển động

- Đổi tab: tức thì, không trượt (wireframe); sau này fade 120 ms. Bỏ qua được (không có chuyển động dài).
- Nhận rương: popup `MetaReward` liệt kê từng món (tên + độ hiếm + chấm, "MỚI" hoặc "Kho đầy: tự bán +n $") và dòng vàng / chỉ số nhận kèm; tab Trang bị hiện chấm "!", ô lưới có nhãn "MỚI" tới khi xem. Không hiệu ứng (art sau).
- Mặc đồ: ô trang bị sáng 300 ms + `StatCard` đổi số; số tăng "+n" xanh kèm mũi tên lên, giảm đỏ kèm mũi tên xuống.
- Rèn / phân điểm: số tổng nháy 200 ms, nút đổi chữ cấp.
- Mua: nút nháy, ví đổi số, toast "Đã mua". Thiếu vàng: nút rung nhẹ 150 ms + toast "Thiếu 40 $".
- Thua trận: popup "THUA..." mô tả mất bao nhiêu vàng cùng EXP (mục 11.2).
- Tất cả chuyển động < 400 ms, bỏ qua được bằng cách thao tác tiếp; chưa có "giảm chuyển động" nên **NOT ASSESSED** cho tuỳ chọn đó.

## 7. Chữ hiển thị (gom một bảng, hằng số `MetaText` trong code; chưa có localization)

| Khoá | Nội dung |
|---|---|
| Tab.Equip / Home / Upgrade / Shop | TRANG BỊ / HOME / NÂNG CẤP / SHOP |
| Wallet | `$ {n:N0}` (placeholder icon xu) |
| Claim | NHẬN TÚI (đổi từ "VỀ NHÀ") |
| Slot.Weapon..Jade | Vũ khí, Mũ, Áo, Giày, Nhẫn, Ngọc bội |
| Gear.Name | "{Tên ô} {Độ hiếm} Lv{n}" (vd "Kiếm Lam Lv9"); tên ô: Kiếm, Mũ, Áo, Giày, Nhẫn, Ngọc bội |
| Rarity | Trắng, Lục, Lam, Tím, Cam (+ ký hiệu số chấm 1-5) |
| Stat | Sinh lực, Nội lực, Tấn công, Phòng thủ, Chí mạng, Chính xác, Né tránh, Cường lực, Thân pháp, Thể lực |
| Equip.Empty | Chưa có trang bị. Nhận túi ở Home để có đồ. |
| Equip.Full | Túi đồ đầy |
| Reward.Title / Reward.Item / Reward.Sold | ĐÃ NHẬN TÚI · QUÀ HẰNG NGÀY · ĐÃ MUA {rương} / "{Tên} {Hiếm} Lv{n} ●●● MỚI" / "Kho đầy: tự bán +{n} $" |
| Equip.Sell | BÁN +{gold} |
| Equip.SellWhite | BÁN TRẮNG |
| Equip.Buttons | MẶC, THAY, THÁO, ĐÓNG |
| Upgrade.Free | Điểm tự do: {n} |
| Upgrade.Add | + ĐIỂM |
| Upgrade.Train | RÈN {cost} $ ({lv} / {max}) |
| Upgrade.Max | TỐI ĐA {lv} / {max} |
| Upgrade.Need | Thiếu {n} $ |
| Upgrade.Effect | mỗi điểm: +1 Tấn công, +0,05% Chí mạng (Cường lực) / +0,10% Né tránh, +0,15% Chính xác (Thân pháp) / +5 Sinh lực, +0,5 Phòng thủ (Thể lực) |
| Shop.Title | SHOP |
| Shop.Daily | Quà hằng ngày: Rương gỗ · NHẬN · ĐÃ NHẬN |
| Shop.Spins | +{n} lượt quay · {price} $ · Hôm nay {x} / {max} |
| Shop.Chest | Rương gỗ / Rương bạc · {price} $ · Hôm nay {x} / {max} |
| Shop.Locked | Chỉ rơi trong rừng |
| Shop.Soldout | Hết lượt hôm nay |
| Shop.Note | Hàng làm mới lúc 0 giờ. Không dùng tiền thật. |
| Bag.Line | Túi đi dạo: EXP {n} · Vàng {n} · Chỉ số +{n} · Rương {n} |

Chữ nướng sẵn trong ảnh: không có (icon placeholder không có chữ).

## 8. HUD

**Không áp dụng** theo nghĩa HUD trận. Thanh tab là chrome của màn Meta, không hiện trong trận. Ngân sách: tab bar chiếm 80/960 (8%), 4 phần tử + 4 chấm; ví vàng 1 chip trên mỗi màn; không đè vùng chơi.

## 9. Accessibility

**Mức giả định: Basic** (không có `Docs/UI/accessibility-requirements.md`; **NOT ASSESSED** cho cam kết chính thức).
- Chữ >= 16 px ở khung 540x960 cho mọi chuỗi mới (code Forest cũ có chữ 10-13 ở đánh dấu thanh tiến trình, không thuộc phạm vi spec này).
- Tương phản chữ >= 4.5:1 trên nền khối xám; vùng chạm >= 44 px (tab 112x64 thật, nút 148x56, ô lưới 88x88).
- Trạng thái không chỉ bằng màu: tab chọn có `Indicator` + chữ đậm; độ hiếm = màu viền **và** số chấm 1-5 **và** chữ trong tên; tăng / giảm chỉ số = dấu +/- và mũi tên; khoá = `LockShade` + nút mờ; thiếu vàng = chữ "Thiếu n $".
- Mọi thao tác dùng được bằng phím lẫn chạm (bảng mục 5).
- Giảm chuyển động: **NOT ASSESSED**, chưa có hệ.
- Âm thanh UI: **NOT ASSESSED**, chưa có hệ audio event.

## 10. Câu hỏi mở (tối đa 5, kèm mặc định đã dùng trong spec)

1. **Loại tiền?** Brief không có tiền. *Mặc định:* **một loại "Vàng"**, rơi khi thắng quái (vào túi đi dạo, mất 30% khi thua như EXP) và bán đồ thừa; đá cường hoá giữ cho sau (đúng brief 3).
2. **Điểm gốc 5/5/5 có tính vào chỉ số trận không?** Brief 1 viết 21 Cường lực = +21 Tấn công (tính cả gốc), nhưng cân bằng đã đo là hero **chưa trang bị, điểm chia đều** (Tấn công 100 ở Lv1). *Mặc định:* chỉ tính **phần vượt mốc tham chiếu** `5 + (Level - 1)` mỗi chỉ số (điểm tự phân, rèn, nhặt, đồ), giữ nguyên số đo cũ; đổi sang tính cả gốc chỉ cần đặt `countBaseInCombat = true` rồi đo lại.
3. **Nút Home hiện tại.** *Mặc định:* **bỏ nút NHÂN VẬT** (đã có tab Trang bị / Nâng cấp), **đổi "VỀ NHÀ" thành "NHẬN TÚI"** để khỏi nhầm với tab HOME.
4. **Shop bán rương nào?** Bán rương Vàng sẽ làm yếu vòng cày rừng. *Mặc định:* bán Gỗ 150 $ (5 / ngày) và Bạc 500 $ (2 / ngày); Vàng chỉ rơi trong rừng; thêm 1 rương gỗ miễn phí / ngày; **+5 lượt quay** 100 / 200 / 300 $ (3 lần / ngày).
5. **Trong trận có hiện tab bar không?** *Mặc định:* **ẩn hẳn** (trận cần cả màn 540x960, bàn tới y 895); khoá (mờ) khi đang quay slot hoặc popup rừng mở.
6. **(Art lead đã chốt) Rương tự mở; kho đầy thì sao?** Rương mở ngay khi NHẬN TÚI / mua / nhận quà. *Mặc định:* món bốc ra khi kho đã 30 món **không vào kho mà tự bán** theo `Salvage` (vàng vào ví) và được ghi trong popup; không bao giờ chặn nhận túi hay mua. Phương án khác (chưa dùng): giữ rương trong túi tới khi có chỗ.

---

## 11. Hệ thống: dữ liệu, công thức, tham số

Mọi con số là **tham số tune được** trong `MetaRules` (class `[Serializable]` có `[Range]` / `[Tooltip]` như `ProgressionRules`, nằm trong một field của `SlotFiveGame`). Mặc định ghi dưới đây; cân bằng cuối do balance-tuner đo bằng `EncounterRunner`.

### 11.1 Tiền tệ: Vàng

| Tham số | Mặc định | Ý nghĩa |
|---|---:|---|
| `GoldWinNormal / Elite / Chief / King` | 20 / 60 / 150 / 400 | vàng vào **túi** khi thắng quái (cùng chỗ với `ExpWin*`) |
| (không có tham số riêng) | dùng chung `ForestRules.LossShare` (30%) | thua: mất ceil(30%) **EXP + vàng trong túi đi dạo** (`LoseShare`); vàng trong ví và Kim cương không mất |
| `ChestGold` | gỗ 15 / bạc 50 / vàng 150 | vàng cộng vào ví mỗi lần mở rương (ngoài món đồ) |
| Kim cương | nguồn: nhiệm vụ / nạp (chưa có hệ) | chỉ có API `Add(Currency.Diamond, n, source)`; dùng mua rương Shop |
| `SalvageBase[rarity]` | 10 / 25 / 60 / 150 / 400 | vàng khi bán món |
| `SalvageLevelBonus` | 5% mỗi level trên Lv1 | bán = base x (1 + 0,05 x (Lv-1)), làm tròn |
| Nhận vàng | khi NHẬN TÚI (`ForestGoHome`) | `Wallet.Gold += Bag.Gold` |

Ước lượng 1 lượt đi trọn 30 bước theo brief (~8,7 thường, 2,4 Tinh Anh, 0,9 Thủ Lĩnh, 1 Yêu Vương, thắng hết): ~174 + 144 + 135 + 400 ≈ 850 vàng, cộng bán đồ thừa. Số chỉ để cân đo.

### 11.2 Trang bị

**6 ô** và **dòng chính** (brief 3): Kiếm = Tấn công (cộng thẳng); Mũ = Sinh lực; Áo = Phòng thủ; Giày = Né tránh %; Nhẫn = Chí mạng %; Ngọc bội = Chính xác %.

**Giá trị dòng chính** = `MainBase[slot] x RarityMult[rarity] x 1,02^(Lv-1)`, làm tròn (số nguyên cho Tấn công / Sinh lực / Phòng thủ; 0,1 cho %):

| Ô | `MainBase` |
|---|---:|
| Kiếm (Tấn công) | 8 |
| Mũ (Sinh lực) | 40 |
| Áo (Phòng thủ) | 4 |
| Giày (Né tránh %) | 1,5 |
| Nhẫn (Chí mạng %) | 1,5 |
| Ngọc bội (Chính xác %) | 2,0 |

**5 độ hiếm:** Trắng, Lục, Lam, Tím, Cam; `RarityMult` 1,0 / 1,25 / 1,5 / 1,85 / 2,3; số **dòng phụ** 0 / 1 / 2 / 3 / 4 (brief 3).

**Dòng phụ:** bốc ngẫu nhiên không trùng trong 10 loại, **trừ loại trùng dòng chính của ô**. Giá trị bốc đều trong khoảng, nhân `1,02^(Lv-1)`:

| Dòng phụ | Khoảng (Lv1) | Vào chỉ số |
|---|---|---|
| Cường lực / Thân pháp / Thể lực | +1 .. +2 điểm | cộng vào điểm gốc của chỉ số đó (mục 11.4) |
| Sinh lực % | 2 .. 4 | `StatBonus.hpPct` |
| Tấn công % | 2 .. 4 | `attackPct` |
| Chí mạng | 0,8 .. 1,5 | `critPct` |
| Chính xác | 1,0 .. 2,0 | `accuracyPct` |
| Né tránh | 0,8 .. 1,5 | `dodgePct` |
| Phòng thủ | 2 .. 4 | `armor` |
| Nội lực | 5 .. 10 | `mp` |

**Level món** = level của rương, ghi lúc nhặt (không phải lúc mở): rương rơi từ ô slot = `LevelOf(Normal, độ sâu hiện tại)` (3..8); từ Thủ Lĩnh = `ChiefLv`; từ Yêu Vương = `KingLv`; rương Shop = level hero.

**Rương -> độ hiếm** (brief 3; tham số `ChestOdds[3,5]`): Gỗ 60/35/5/0/0, Bạc 0/50/40/10/0, Vàng 0/0/50/42/8. Yêu Vương rơi rương vàng có `MinRarity = Tím` (chắc chắn >= Tím, brief 2.5).

**Mở rương (tự động, không có nút):** không lưu rương chưa mở trong `MetaState`. Rương chỉ tồn tại (a) trong `ForestBag` dưới dạng `ChestEntry { Tier, Level, MinRarity }` tới lúc NHẬN TÚI; (b) tức thời khi mua / nhận quà ở Shop (level = level hero). Khi mở, theo thứ tự trong túi, mỗi rương bốc 1 món (ô đều trong 6, độ hiếm theo `ChestOdds` / `MinRarity`), `IsNew = true`. Kho tối đa `InventoryCap = 30` (không tính đồ đang mặc): **nếu đã đủ 30 thì món vừa bốc tự bán** (`Salvage`, vàng vào ví) thay vì vào kho, và popup `MetaReward` ghi "Kho đầy: tự bán +n $". Kết quả mỗi lần mở = danh sách `ChestResult { Item, AutoSoldGold }`; UI chỉ đọc danh sách này.

**Mặc / tháo:** mỗi ô 1 món; mặc món mới vào ô đã có -> món cũ về kho (đầy kho thì chặn "Túi đồ đầy"). Tháo = về kho. Không phí. Bán chỉ cho món trong kho.

**So sánh:** `DeltaRow` = `HeroStatCalc` tính 2 lần (hiện tại, và giả định mặc món này thay món cùng ô), hiển thị hiệu từng chỉ số trận.

**Bán nhanh Trắng:** bán mọi món Trắng trong kho (không đụng đồ đang mặc).

### 11.3 Chỉ số trận (cộng vào `HeroProfile.Equipment`)

Hợp từ: điểm gốc (11.4) + dòng chính + dòng phụ của đồ đang mặc. Công thức brief 1:

| Chỉ số gốc (mỗi điểm) | Cho |
|---|---|
| Cường lực | +1 Tấn công, +0,05% Chí mạng |
| Thân pháp | +0,10% Né tránh, +0,15% Chính xác |
| Thể lực | +5 Sinh lực, +0,5 Phòng thủ (cộng dồn float, **làm tròn một lần** khi ra `StatBonus.armor` int) |

Điểm tính = `max(0, StatTotal - Reference)` với `Reference = 5 + (Level-1)` khi `countBaseInCombat = false` (mặc định, câu hỏi 2). Nội lực nền = `sfMaxMp + MpPerLevel x (Level-1)`, `MpPerLevel = 2` (brief 1 Q8; MP chưa dùng trong trận). `HeroStatCalc` trả `StatBonus`, đưa vào `new HeroProfile(level, bonus)` ở `ForestFight()`; không thêm trường vào `StatBonus`.

### 11.4 Nâng cấp chỉ số

3 chỉ số gốc. `StatTotal(s) = 5 + (Level-1) + Found[s] + Allocated[s] + Trained[s] (+ điểm từ đồ)`.

- **Điểm tự do**: `FreePoints = 3 x (Level-1) - sum(Allocated)`. Dùng miễn phí, không hoàn lại (không có tẩy điểm; ghi vào câu hỏi mở nếu cần).
- **Rèn bằng vàng**: mỗi cấp +1 điểm. Giá cấp `n -> n+1`: `cost(n) = round5(TrainBase x TrainGrowth^n)`, `TrainBase = 50`, `TrainGrowth = 1,18`, `TrainCap = 20` cấp mỗi chỉ số, `PointsPerTrain = 1`. Ví dụ: n0 = 50, n5 = 115, n10 = 260, n19 = 1.160; tổng 20 cấp ≈ 7.300 / chỉ số (≈ 22.000 cho 3 chỉ số).
- Tiền: Vàng (11.1). Tối đa: `TrainCap`, lúc đó nút "TỐI ĐA".

### 11.5 Shop (cố định, giới hạn theo ngày, không xoay vòng)

| Mục | Giá | Giới hạn / ngày | Cho |
|---|---:|---:|---|
| Quà hằng ngày | 0 | 1 | 1 rương gỗ (level hero), **mở ngay** |
| +5 lượt quay | **Vàng** 100 / 200 / 300 (lần thứ 1 / 2 / 3) | 3 | `ForestWalk.SpinsLeft += 5` (có thể vượt 15) |
| Rương gỗ | **Kim cương** 20 | 5 | 1 rương gỗ level hero, **mở ngay** |
| Rương bạc | **Kim cương** 60 | 2 | 1 rương bạc level hero, **mở ngay** |
| Rương vàng | **Kim cương** 150 | 1 | 1 rương vàng level hero, **mở ngay** (không còn "không bán") |

Bộ đếm mua đặt lại cùng lúc `NewDay()` (khoá `SF.Forest.day`). Không có tiền thật.

---

## 12. Kiến trúc gợi ý

**Logic thuần (không `UnityEngine`, test EditMode), namespace `SlotFive`, thư mục `Assets/SlotFive/Runtime/`:**

| File | Lớp | Việc |
|---|---|---|
| `MetaRules.cs` | `MetaRules` | mọi tham số mục 11 |
| `MetaTabs.cs` | `MetaTab` (enum Equip, Home, Upgrade, Shop), `TabBarModel` | `Selected`, `Visible`, `Locked`, `Badges[4]`, `TrySelect`, `ForceHome`, quy tắc khoá / ẩn |
| `HeroGear.cs` | `GearSlot`, `GearRarity`, `GearStatKind`, `GearItem`, `GearFactory` | dữ liệu món, bốc từ rương (RNG gieo hạt) |
| `HeroLoadout.cs` | `GearInventory`, `HeroLoadout`, `ChestOpener` | kho, **mở rương tự động** (`OpenChest(entry) -> ChestResult`, kho đầy thì tự bán), mặc / tháo / thay, bán |
| `HeroStatCalc.cs` | `HeroStatCalc` | điểm gốc + đồ -> `StatBonus` + `FighterStats` xem trước + so sánh |
| `StatTraining.cs` | `StatTraining` | phân điểm tự do, rèn bằng vàng, giá |
| `MetaShop.cs` | `MetaShop` | hàng, giới hạn ngày, mua |
| `MetaState.cs` | `MetaState` | gom Wallet (Gold + Diamond), Inventory, Loadout, Training, Shop; **chỉ giữ món (item), không giữ rương chưa mở**; `OpenChestsFromBag(bag)` và `Shop.Buy` / `ClaimDaily` trả `ChestResult[]`; **một chỗ duy nhất** UI đọc / gọi |
| `MetaSave.cs` | `MetaSave`, `ISaveStore` | JSON có `version`, đọc / ghi qua `ISaveStore` (PlayerPrefs ở runtime, bộ nhớ ở test) |

**Chỗ phải sửa hệ có sẵn (không dựng song song):**
- `ForestWalk.cs`: `ForestRules` thêm `Gold*`; `ForestBag` thêm `Gold` và danh sách rương `ChestEntry { Tier, Level, MinRarity }` (giữ `Chests[3]` và `ChestCount` là thuộc tính tính ra từ danh sách để test cũ vẫn chạy); `LoseShare` lấy luôn vàng; `ForestHero` thêm `Allocated[3]`, `Trained[3]`, sửa `FreePoints`, `StatTotal`; `TakeHome` chuyển vàng.
- `SlotFiveGame.Forest.cs`: bỏ `_chestsOwned` và `sf-forest-hero`; `ForestGoHome()` gọi `MetaState.OpenChestsFromBag` rồi hiện popup `MetaReward`; di cư khoá cũ `SF.Forest.chest0..2` (rương chưa mở) = **mở ngay một lần lúc nạp lần đầu** (hoặc đưa vào túi, level mặc định 3 / 5 / 8); `ForestFight()` nạp `HeroProfile(level, HeroStatCalc.Bonus)`; `TickForest` / `ForestKeys` chỉ chạy khi tab Home.
- `SlotFiveLayout.cs`: thêm `Meta*` và sửa 4 rect đáy Forest (mục 3.2).

**Lưu trữ:** dùng chung save Forest: một khoá JSON **`SF.Forest.meta`** (`version`, `gold`, `trained[3]`, `alloc[3]`, `items[]`, `equipped[6]`, `nextId`, `shop{day, counts}`), **không còn `chests[]`**, cộng khoá int có sẵn của Forest; rương trong túi giữ ở `SF.Forest.bagChests` ("tier:level:min,..."). Thiếu `meta` thì dựng mới và di cư khoá cũ. Phím **Delete chỉ reset rừng** (`ResetForest()`: step, lượt, túi; không đụng `meta`). Xoá `meta` (ví, đồ, rèn, shop) là **tổ hợp phím riêng, chỉ Editor** (`metaDevKeys`), programmer ghi tên phím khi cài.

**UI (partial `SlotFiveGame.Meta*.cs`), dựng sẵn trong Hierarchy, bind theo tên** (luật art lead): `EnsureMetaUi()` gọi trong `EnsureSettingsUi()` ngay sau `EnsureForestUi()`, **chỉ tạo phần thiếu** để giữ chỉnh tay; `BindMetaRefs()` tìm bằng `Need<T>(parent, "path")`. Cây tên:

```
Stage/Forest                  (Home, có sẵn)
Stage/MetaEquip   : Title, Wallet, HeroArt, Slot_{Weapon,Hat,Armor,Boots,Ring,Jade}, StatCard,
                    BagHeader/sf-sell-white,
                    Grid/Content/Cell0..Cell29, DetailSheet/{Title,ColCurrent,ColNew,DeltaRow,sf-gear-equip,sf-gear-sell,sf-gear-close}
Stage/MetaUpgrade : Title, Wallet, FreeCard, Row_{Strength,Agility,Vitality}/{Icon,Name,Detail,Effect,sf-stat-add-N,sf-stat-train-N}, Preview, Hint
Stage/MetaShop    : Title, Wallet, Card_{Daily,Spins,ChestWood,ChestSilver,Gold}/..., sf-shop-{daily,spins,wood,silver}, Note
Stage/MetaReward  : Title, List, sf-reward-close   (popup nhận đồ dùng chung: Home NHẬN TÚI + Shop)
Stage/MetaTabs    : sf-tab-{equip,home,upgrade,shop}/{Icon,Label,Badge,Indicator}, LockShade
```

Thứ tự sibling cuối: `Forest`, `MetaEquip`, `MetaUpgrade`, `MetaShop`, `MetaReward`, `MetaTabs` (tab bar nằm trên mọi màn Meta và trên popup rừng / popup nhận đồ, nên cần `LockShade`). Cập nhật `SetHome(open)`: hiện / ẩn `MetaTabs`; về Home thì `TabBarModel.ForceHome()` rồi hiện popup kết quả.

Khung mẫu trong `Docs/UI/interaction-patterns.md`: dùng lại **Popup modal** (DetailSheet), **Màn toàn khung** (từng tab); thêm 5 mẫu **MỚI**: Thanh tab, Lưới túi đồ (ScrollRect + con trỏ phím), Bottom sheet so sánh, Hàng chỉ số có nút bước, Chip ví. Ghi vào file mẫu khi cài xong.

---

## 13. Danh sách cơ chế theo thứ tự phụ thuộc + tiêu chí nghiệm thu (EditMode, NUnit, namespace `SlotFive.Tests`)

| # | Cơ chế | Phụ thuộc | Tiêu chí nghiệm thu đo được |
|---|---|---|---|
| C1 | `TabBarModel`: chọn tab, khoá, ẩn, thông báo | | (a) khởi tạo `Selected == Home`, `Visible == true`; (b) `TrySelect(Equip)` đúng khi mở, `Selected == Equip`; (c) `Locked = true` thì `TrySelect(x)` trả false, `Selected` không đổi; (d) `Visible = false` thì trả false; (e) `ForceHome()` luôn về Home và mở khoá; (f) `Badges[i]` đặt / xoá độc lập 4 tab; (g) `Next/Prev` ở hai đầu không quay vòng. |
| C2 | Vàng trong túi rừng: rơi, mất khi thua, nhận về | | (a) `FightEnded(true)` Normal / Elite / Chief / King cộng đúng 20 / 60 / 150 / 400 vào `Bag.Gold`; (b) `LoseShare` với 100 vàng trong túi còn 70, với 1 còn 0; (c) `TakeHome` chuyển đúng vàng, `Bag.Clear()` về 0; (d) `Bag.Empty` tính cả vàng; (e) test cũ `ForestWalkTests` (9 ca) vẫn xanh. |
| C3 | Rương trong túi có level + bậc tối thiểu, di cư khoá cũ | C2 | (a) `Roll()` ra rương ở độ sâu 0,3 / 0,5 / 0,9 tạo `ChestEntry` Gỗ / Bạc / Vàng với `Level == LevelOf(Normal, depth)`; (b) thắng Thủ Lĩnh -> Vàng `Level == ChiefLv`; (c) thắng Yêu Vương -> Vàng `MinRarity == Tím`; (d) `LoseShare` bỏ rương bậc cao trước (giữ hành vi cũ); (e) `ChestCount` / `Chests[tier]` khớp danh sách; (f) di cư `chest0..2 = 2,1,0` ra 3 rương trong túi, **cả 3 mang level hero hiện tại** (không phải 3 / 3 / 5), mở ở lần NHẬN TÚI kế tiếp, khoá cũ bị xoá; (g) **`MetaState` không có trường lưu rương chưa mở** (chỉ `ForestBag.Chests`). |
| C4 | Dữ liệu trang bị + `GearFactory` | C3 | (a) giá trị chính: Kiếm Trắng Lv1 = 8, Kiếm Cam Lv1 = round(8 x 2,3) = 18, Kiếm Trắng Lv11 = round(8 x 1,02^10) = 10; (b) số dòng phụ 0 / 1 / 2 / 3 / 4 theo độ hiếm, không trùng nhau, không trùng loại dòng chính; (c) với hạt cố định 10.000 lần mở: rương Gỗ ra Trắng 60% ± 2, Bạc ra Lam 40% ± 2, Vàng ra Cam 8% ± 1; (d) `MinRarity = Tím` không bao giờ ra Trắng / Lục / Lam; (e) cùng hạt cùng kết quả; (f) mọi giá trị phụ nằm trong khoảng bảng 11.2 x 1,02^(Lv-1). |
| C5 | Kho, mặc / tháo / thay, **mở rương tự động**, bán | C4 | (a) `OpenChest(entry)` thêm đúng 1 món `IsNew`, `Level == entry.Level`, kết quả `AutoSoldGold == 0`; (b) kho 30/30: món bốc ra **không vào kho**, `AutoSoldGold == Salvage(món)`, ví cộng đúng, kho vẫn 30, không ném lỗi; (c) `OpenChestsFromBag` với 3 rương mở đủ 3 lần theo thứ tự, trả 3 `ChestResult`; kho còn 29 chỗ thì 1 món vào kho, 2 món tự bán; (d) mặc vào ô trống: kho -1, ô có món; (e) mặc vào ô có món: món cũ về kho; (f) tháo: kho +1, tháo khi kho đầy bị từ chối; (g) mặc món sai ô không xảy ra; (h) bán món trong kho cộng đúng `SalvageBase x (1+0,05(Lv-1))`; bán món đang mặc bị từ chối; (i) `SalvageRarity(White)` bán mọi món Trắng trong kho và không đụng đồ đang mặc. |
| C6 | `HeroStatCalc` + nạp vào trận | C4, C5 | (a) hero Lv1 không đồ, không phân, `countBaseInCombat = false`: `Rules.HeroStats` **bằng từng trường** với trước khi có Meta (hp 450, atk 100, crit 5, dodge 5, acc 0, armor 0); (b) +10 Allocated Cường lực: atk +10, crit +0,5; (c) +10 Thân pháp: dodge +1,0, acc +1,5; (d) +10 Thể lực: hp +50, armor +5 (**quy ước chốt:** giáp cộng dồn float từ Thể lực + đồ, làm tròn **một lần** `MidpointRounding.AwayFromZero`; 3 điểm Thể lực = 1,5 -> 2); (e) mặc Kiếm Lục: atk tăng đúng giá trị dòng chính; dòng phụ Tấn công % làm `attackPct`; (f) so sánh `Delta` = hiệu hai lần tính; (g) `countBaseInCombat = true` tính cả gốc (Lv1: +5 atk); (h) `Encounter` của hero có đồ có `HeroStats(t).attack` lớn hơn hero trần. |
| C7 | Phân điểm tự do + rèn bằng vàng | C2, C6 | (a) `FreePoints` Lv1 = 0, Lv5 = 12, trừ đúng sau mỗi `Allocate`; (b) hết điểm thì `Allocate` trả false, không đổi; (c) `cost(0..)` đúng bảng 50 / 60 / 70 / 80 / 95 / 115 ..., `cost(19) = 1160` (sai số làm tròn 5); (d) `Buy` trừ đúng vàng, `Trained +1`, `StatTotal +1`; (e) thiếu vàng trả `NotEnoughGold`, không đổi; (f) cấp 20 trả `Max`; (g) thay đổi `TrainBase` / `TrainGrowth` / `TrainCap` đổi kết quả. |
| C8 | Shop | C3, C5, C7 | (a) NHẬN quà hằng ngày: **mở ngay 1 rương gỗ**, kho +1 món (hoặc tự bán nếu đầy), lần hai trả `AlreadyClaimed`; (b) mua lượt: `SpinsLeft += 5`, giá 100 / 200 / 300, lần 4 trả `SoldOut`; (c) mua rương Gỗ / Bạc / Vàng trừ **Kim cương** 20 / 60 / 150, giới hạn 5 / 2 / 1 mỗi ngày, **mở ngay** và trả `ChestResult` (món + `Gold` 15 / 50 / 150 cộng vào ví Vàng); (d) rương Vàng **có** trong hàng, lần thứ 2 trong ngày trả `SoldOut`; mua lượt quay vẫn trừ Vàng 100 / 200 / 300; (e) thiếu Kim cương (hoặc Vàng với lượt quay) không đổi gì; (f) `NewDay()` đặt lại bộ đếm và quà; (g) rương Shop có `Level == hero.Level`; (h) kho đầy vẫn mua được, vàng = -giá + vàng tự bán. |
| C9 | Lưu / đọc `MetaSave` | C2-C8 | (a) ghi rồi đọc lại bằng `ISaveStore` bộ nhớ: Gold, Trained, Allocated, items (id, slot, hiếm, level, dòng phụ), equipped, bộ đếm Shop **bằng nhau từng trường**; (b) `version` cao hơn bản biết -> không crash, trả trạng thái mặc định + cờ cảnh báo; (c) không có `meta` + có khoá cũ -> di cư đúng (C3 f); (d) `nextId` không trùng sau đọc; (e) `ResetForest` (Delete) **không** đụng `meta`; hàm xoá meta (tổ hợp riêng, Editor) xoá hết khoá meta; (f) `diamond` ghi / đọc đúng. |
| C10 | Layout `Meta*` + dời đáy Home | | (a) `MetaTabBar == (0, 880, 540, 80)`; 4 rect tab tạo thành dải liền không chồng, tổng rộng 540, `Home.width > Equip.width`; (b) mọi `Forest*` rect có `yMax <= 880` ngoài `ForestPopup` (popup phủ cả màn); (c) mọi nút Meta (tab, nút giá, MẶC / BÁN, +ĐIỂM, RÈN) có cao >= 44 và rộng >= 44; (d) mọi rect nằm trong 540x960. |
| C11 | Dựng và bind UI trong Hierarchy | C1, C10 | (a) `EnsureMetaUi()` trên scene `SlotFive_Match3.unity` mở ở EditMode tạo đủ mọi đường dẫn tên mục 12 (kiểm bằng danh sách hằng `MetaUiNames.All`); (b) gọi lần hai trả 0 đối tượng mới (không tạo trùng, giữ chỉnh tay); (c) `BindMetaRefs()` không ném lỗi và mọi nút có onClick; (d) tab Home hiển thị mặc định, 3 màn Meta `activeSelf == false`; (e) `Stage/MetaTabs` là sibling cuối. |
| C12 | Tab chuyển màn + khoá / ẩn + phím | C1, C11 | (a) chọn tab bật đúng một màn, tắt các màn khác (kể cả `Forest`); (b) đang `ForestSpinning` hoặc popup rừng mở: `Locked == true`, chọn tab bị từ chối; (c) vào trận: `MetaTabs` ẩn; về Home: hiện và `Selected == Home` trước khi popup THẮNG / THUA mở; (d) phím 1-4 / Q / E / Esc gọi `TrySelect` đúng; Enter / Space chỉ quay slot khi tab Home. |
| C13 | Màn Trang bị (ô, lưới, sheet, so sánh) + popup `MetaReward` | C5, C6, C12 | (a) số ô lưới có hình bằng số món trong kho; (b) `DetailSheet` hiển thị đúng chênh `HeroStatCalc.Delta`; (c) nút MẶC / THAY / THÁO / BÁN gọi đúng API và vẽ lại; (d) **không có nút mở rương** (`ChestRow` không tồn tại trong cây); (e) NHẬN TÚI có rương: popup liệt kê đúng từng `ChestResult` (tên + độ hiếm; dòng "tự bán" khi kho đầy); (f) sau NHẬN TÚI chấm thông báo tab Trang bị bật vì có món `IsNew`, tắt khi mở món đó. (Kiểm bằng đọc trạng thái model của view, không đo hình.) |
| C14 | Màn Nâng cấp | C7, C12 | (a) mỗi hàng hiện đúng `Detail` (gốc + phân + rèn + nhặt + đồ) bằng `StatTotal`; (b) trạng thái nút: hết điểm, thiếu vàng, đủ, tối đa; (c) `Preview` cập nhật chỉ số trận sau mỗi thao tác; (d) chấm thông báo theo `FreePoints > 0` hoặc đủ vàng. |
| C15 | Màn Shop | C8, C12 | (a) mỗi thẻ hiện đúng giá, bộ đếm, trạng thái (đủ / thiếu vàng, hết lượt, đã nhận); (b) mua / nhận quà gọi đúng `MetaShop.Buy` / `ClaimDaily`, ví cập nhật, **popup `MetaReward` hiện món vừa mở**; (c) chấm thông báo Shop khi quà chưa nhận. |
| C16 | Cân bằng lại với đồ | C6 | balance-tuner chạy `EncounterRunner` với hero Lv5 mặc 6 món Lục và 6 món Cam (không phân điểm): báo tỉ lệ thắng từng bậc so với mục tiêu 85 / 65 / 45 / 30; kết luận cần chỉnh `MainBase` / `RarityMult` hay không. (Chỉ đo, không kết luận "vui".) |

C1, C2, C10 làm song song được; C3 sau C2; C4 -> C5 -> C6 -> C7 -> C8 theo dây; C9 gom sau C8; C11-C15 là lớp UI sau khi logic đạt.

---

## Checklist review (Phase 1c)
- [x] Đủ 10 mục template (mục 8 "Không áp dụng", có lý do); thêm mục 0, 11-13 theo yêu cầu art lead.
- [x] Phần tử trong Home hiện tại có trong bảng (3.2), phần bỏ (NHÂN VẬT) ghi rõ.
- [x] Toạ độ trong khung; vùng chạm >= 44.
- [x] Mỗi hành động có phím + chạm + khoá + API.
- [x] UI chỉ gọi logic.
- [x] Chữ gom một bảng.
- [ ] Accessibility: **Mức giả định Basic**, NOT ASSESSED cam kết.
- [ ] Review spec lượt riêng chưa chạy.

Verdict: chưa review (Phase 1c chờ lượt riêng).

---

## Quyết định 2026-12-03: 2 loại tiền (art lead, thay câu hỏi 1 "một loại Vàng")

- **Vàng** (`Currency.Gold`): nguồn = thắng quái (vào túi đi dạo, `ForestRules.GoldWin*` 20 / 60 / 150 / 400), **mở rương** (mỗi rương ngoài món đồ còn ra vàng: `MetaRules.ChestGold` gỗ 15 / bạc 50 / vàng 150, mặc định đề xuất), bán đồ / tự bán khi kho đầy, nhiệm vụ (chưa có hệ: chỉ có API `MetaWallet.Add(Currency, n, CurrencySource)`). Dùng cho: **+5 lượt quay** (100 / 200 / 300) và **rèn chỉ số**.
- **Kim cương** (`Currency.Diamond`): nguồn = nhiệm vụ hoặc nạp (cả hai chưa có, chỉ có API `Add(Currency.Diamond, n, source)`; không làm IAP). Dùng để **mở rương trong Shop** (công dụng khác thêm sau).
- Shop: rương gỗ / bạc / **vàng** bán bằng Kim cương, mua = mở ngay: gỗ 20 (5 / ngày), bạc 60 (2 / ngày), vàng 150 (1 / ngày) (`MetaRules.ShopChestPrice`, `ShopChestPerDay`, `ShopChestCurrency`). Quà rương gỗ miễn phí mỗi ngày giữ nguyên. Thay mục 3.7 / 11.5 cũ (gỗ 150 $, bạc 500 $, vàng không bán): thẻ `Card_Gold` không còn khoá "Chỉ rơi trong rừng".
- Mọi giá mang kèm loại tiền (`MetaPrice { Currency, Amount }`); rèn `MetaRules.TrainCurrency = Gold`, lượt quay `ShopSpinCurrency = Gold`.
- Thua trận: mất 30% chỉ áp cho **vàng trong túi đi dạo** (`ForestBag.Gold`); vàng trong ví và Kim cương không bao giờ mất.
- Lưu: `SF.Forest.meta` thêm `diamond`; `ChestResult.Gold` = vàng của rương (cộng `AutoSoldGold` khi kho đầy).
- Ví hiển thị (lượt UI): chip ví cần 2 dòng / 2 chip (Vàng + Kim cương); chữ `MetaText` cần thêm khoá Kim cương.
- Rương cũ trong khoá `SF.Forest.chest0..2` (Producer chốt): đưa vào túi với **level hero hiện tại** (không phải 3 / 3 / 5 như C3 f), mở ở lần NHẬN TÚI kế tiếp, khoá cũ bị xoá.

## Sửa 2026-12-03 sau nghiệm thu (QA + art lead)

- `BagHeader` / `sf-sell-white` cao 44, `Grid` 24, 548, 492, 328 (mục 3.4).
- `Upgrade.Effect` (mục 3.6): 88, 96, 238, 40, xuống dòng (rect cũ chạy dưới nút RÈN).
- Ký hiệu tiền tạm (chưa có icon): Vàng = "$" đậm vàng sẫm, Kim cương = "KC" đậm xanh cyan (thay "◆" quá nhỏ), ở ví, giá Shop / rèn, popup, toast.
- Nút Meta vô hiệu: khối xám mờ (`ColorBlock.disabledColor`) + chữ xám.
- UI Home gom vào `Stage/HomeRoot` (Forest, MetaTabs, MetaEquip, MetaUpgrade, MetaShop, MetaReward); lưu TẮT trong scene, bật khi Play mở Home, tắt trong trận. Đường dẫn mục 12 tính từ `Stage/HomeRoot`.
