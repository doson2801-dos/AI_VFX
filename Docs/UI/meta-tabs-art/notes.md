# UI 3 màn Meta (Trang bị / Nâng cấp / Shop) + thanh tab + popup: bản xem trước (2026-12-04)

Thay skin cho wireframe xám, **giữ nguyên bố cục và toạ độ** trong `SlotFiveLayout` (`Meta*`) và `Docs/UI/slotfive-meta-tabs/ux-spec.md` mục 3–6. Chưa sửa code / scene / `Assets/`, chưa commit.

- Ảnh gốc ChatGPT: `generated/` · asset đã cắt / dựng: `assets/` · mockup: `mockup/`
- Dựng lại: từ gốc project chạy `I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I Docs/UI/meta-tabs-art/tools/make_assets.py` rồi `.../make_mockups.py`. Mockup vẽ lại từng khối theo toạ độ layout, ở 2x (1080×1920) như ảnh chụp in-game.

## Mockup
| File | Nội dung |
|---|---|
| `mockup/overview.png` | Home (thanh tab mới), Trang bị, Nâng cấp, Shop, popup nhận túi đặt cạnh nhau |
| `mockup/compare_equip.png`, `equip.png` | Trang bị: hiện tại / mới. Vũ khí đang mặc (Lam), 5 ô trống có icon mờ + tên, túi có đủ 5 độ hiếm, 2 món MỚI, con trỏ ở ô đầu |
| `mockup/compare_equip_detail.png`, `equip_detail.png` | Bottom sheet so sánh (MẶC / BÁN / ĐÓNG), tab bar bị khoá |
| `mockup/compare_upgrade.png`, `upgrade.png` | Nâng cấp: hàng 1 RÈN được, hàng 2 thiếu vàng, hàng 3 TỐI ĐA; toast "Thiếu 45" |
| `mockup/compare_shop.png`, `shop.png`, `shop_daily_claimed.png` | Shop: quà NHẬN / ĐÃ NHẬN, +5 lượt thiếu vàng, rương gỗ mua được (KC), rương bạc HẾT LƯỢT, rương vàng thiếu KC |
| `mockup/compare_reward.png`, `reward_popup.png` | Popup `MetaReward` trên Home: 2 món MỚI + 1 món "Kho đầy: tự bán" |
| `mockup/compare_home_tabbar.png`, `home_tabbar.png` | Home với thanh tab mới |
| `mockup/states.png` | Mọi trạng thái nút, ô đồ (trống / 5 độ hiếm / MỚI + con trỏ), thanh tab (thường / chọn + badge / khoá) |

## Asset
Tỉ lệ viền = px hiển thị (khung 540) / px texture, dùng cho `Image.pixelsPerUnitMultiplier` = 1 / tỉ lệ (vd 0.45 → PPU ×2.2). Asset dùng lại từ Home (`Resources/SlotFive/Home/`): `T_SF_ChipWallet` (tag tiêu đề + chip ví), `T_SF_Icon_Gold`, `T_SF_Icon_Diamond`.

| Asset | Px | Kiểu | 9-slice L,T,R,B | Tỉ lệ viền | Dùng cho | Nguồn |
|---|---|---|---|---|---|---|
| `T_SF_Panel` | 347×200 | Sliced | 40,40,40,40 | 0.45 | StatCard, FreeCard, 3 hàng chỉ số, Preview, 5 thẻ Shop, DetailSheet, khung popup MetaReward | ChatGPT `panel.png` |
| `T_SF_PanelInset` | 64×64 | Sliced | 16,16,16,16 | 0.5 | nền Grid túi đồ, ColCurrent / ColNew / DeltaRow, khung danh sách popup, Toast | code |
| `T_SF_Btn_Green` | 311×72 | Sliced | 44,30,44,30 | cao nút / 72 | MẶC, THAY, RÈN, giá Shop mua được | ChatGPT `button_green.png` |
| `T_SF_Btn_Gold` | 311×72 | Sliced | như trên | | + ĐIỂM, NHẬN (quà), THÁO | code: đổi màu từ Green |
| `T_SF_Btn_Blue` | 311×72 | Sliced | như trên | | ĐÓNG | code |
| `T_SF_Btn_Red` | 311×72 | Sliced | như trên | | BÁN, BÁN TRẮNG | code |
| `T_SF_Btn_Disabled` | 311×72 | Sliced | như trên | | mọi nút tắt: hết điểm, thiếu tiền, TỐI ĐA, HẾT LƯỢT, ĐÃ NHẬN, BÁN TRẮNG khi không có món Trắng | code: xám, viền xám |
| `T_SF_Slot_Empty` | 128 | Simple | — | | 6 ô trang bị trống, ô túi trống | ChatGPT `slot_neutral.png` + tô màu |
| `T_SF_Slot_R0_White` … `R4_Orange` | 128 | Simple | — | | ô có đồ theo độ hiếm Trắng / Lục / Lam / Tím / Cam | như trên |
| `T_SF_SlotCursor` | 128 | Sliced | 32,32,32,32 | 0.6 | `Cursor` lưới túi (rộng ô + 12), hàng chỉ số đang chọn | code |
| `T_SF_TagNew` | 48×24 | Sliced | 10,10,10,10 | 0.75 | nhãn "MỚI" (thay khối `New` 38×18) | code |
| `T_SF_Gear_Weapon/Hat/Armor/Boots/Ring/Jade` | 128 | Simple | — | | hình đồ tạm trong ô (68% cạnh ô) + icon mờ ở ô trống (desaturate, alpha 35%) | ChatGPT `gear_icons_sheet.png` |
| `T_SF_TabBar` | 64×80 | Sliced | 2,12,2,4 | 1 | nền `MetaTabs` (0,880,540,80), viền vàng trên | code |
| `T_SF_TabSelected` | 64×80 | Sliced | 14,14,14,10 | 1 | nền tab đang chọn (x+3, 1, w−6, 66) + dải vàng = `Indicator` | code |
| `T_SF_TabDivider` | 4×64 | Simple | — | | vạch giữa các tab (x−2, 4, 4, 60) | code |
| `T_SF_TabIcon_Equip/Home/Upgrade/Shop` | 128 | Simple | — | | icon tab: thường 38 px (Home 46 px), tâm y 26 trong tab; tab không chọn: giảm bão hoà 0.6, sáng 0.8 | ChatGPT `tab_icons_sheet.png` |
| `T_SF_Badge` | 32 | Simple | — | | `Badge` (w−28, 4, 20, 20), có sẵn dấu "!" (bỏ chữ Text "!") | code |
| `T_SF_Shop_Gift` / `T_SF_Shop_Spins` / `T_SF_Shop_Claimed` | 128 | Simple | — | | icon thẻ Quà ngày (40,82,76,76), +5 lượt (40,200,78,78), dấu đã nhận (300,84,40,40) | ChatGPT `shop_icons_sheet.png` |
| `T_SF_HeroPedestal` | 256×96 | Simple | — | | bệ dưới `HeroArt` (160,300,220,82) | code |
| `T_SF_RewardRays` | 256 | Simple | — | | hào quang sau tag popup MetaReward (120,40,300,300), alpha 0.8; có thể xoay chậm | code |
| `T_SF_BgMeta` / `@2x` | 540×960 / 1080×1920 | Simple | — | | nền chung 3 màn Meta, toàn màn, dưới cùng | code: biến thể tối của `T_SF_BgHome_Mist` |

Ảnh dùng lại không đổi: `Forest/T_SF_Forest_Strength / Agility / Vitality` (icon hàng chỉ số 64), `Forest/T_SF_Chest_Wood/Silver/GoldClosed` (thẻ rương, (x+26, 346, 104, 76)); `HeroArt` = frame đầu `kb_idle` của `SpriteAnimSet` (cao 262, chân ở y≈340).

## Toạ độ mới / thêm (ngoài bảng `SlotFiveLayout` hiện có)
- `Title` mọi màn: `T_SF_ChipWallet` Sliced (L60 T20 R60 B20, PPU ×1.8), chữ 21 bold `#FFDE78` viền `#1A0628`.
- `Wallet` (376, 8, 152, 52): 2 chip `T_SF_ChipWallet` (392, 8, 136, 24) và (392, 36, 136, 24), PPU ×3; icon 30 tại (378, 5) / (378, 33); số 15 bold căn phải x = 516, vàng `#FFDE78`, KC `#96E6FF`. (Không dùng cụm ví 2 chip cao 32 của Home vì sẽ đè FreeCard y 64 / CardDaily y 70.)
- `BagHeader`: "Túi đồ" trắng + "6 / 30" vàng, 18 bold.
- Ô lưới: art ô 88×88 lệch phải 2 px so với ô wireframe để căn giữa Grid 492; `Lv n` 13 bold góc dưới phải, chấm hiếm 9 px góc dưới trái, `MỚI` (x−3, y−3, 36, 18).
- Popup MetaReward: tag tiêu đề `T_SF_ChipWallet` (110, 98, 320, 50) đè mép trên khung; danh sách `T_SF_PanelInset` (74, 210, 392, 360), mỗi món 1 dòng cao 92: ô 72 + tên màu hiếm + `MỚI` hoặc "Kho đầy: tự bán +n".
- Mọi chữ trên nền tím: tên mục `#CDBAE8` thường, giá trị trắng bold, tiêu đề phụ `#FFDE78`, viền chữ 1–2 px `#1A0628`.

## Trạng thái
| Chỗ | Trạng thái → hiển thị |
|---|---|
| Tab | thường: nền thanh, icon giảm màu, chữ `#BEACD6` thường · chọn: `T_SF_TabSelected` + icon đủ màu + chữ trắng **bold** (không chỉ đổi màu) · badge: `T_SF_Badge` · khoá: `LockShade` đen 55% giữ nguyên |
| Nút | thường: màu theo vai trò · tắt: `T_SF_Btn_Disabled` (xám cả thân lẫn viền) + chữ `#DED6E6` + `Button.interactable=false`; dòng 2 nêu lý do: "Thiếu n" `#FF9696` kèm icon tiền / "Cấp 20 / 20" / "hôm nay" |
| + ĐIỂM | còn điểm: Gold · hết điểm: Disabled |
| RÈN | đủ vàng: Green "RÈN 50 (icon vàng)" + "Cấp n / 20" · thiếu: Disabled + "Thiếu n (icon vàng)" · tối đa: Disabled "TỐI ĐA" + "Cấp 20 / 20" |
| Shop quà | NHẬN: Gold · ĐÃ NHẬN: Disabled + `T_SF_Shop_Claimed` + icon quà mờ 55% |
| Shop giá | đủ: Green "giá (icon Vàng / KC)" · thiếu: Disabled + "Thiếu n (icon)" · hết hàng: Disabled "HẾT LƯỢT / hôm nay" + ảnh rương mờ 60% |
| Ô đồ | trống: `Slot_Empty` + icon loại mờ + tên ô · có đồ: `Slot_R*` + icon + Lv + chấm · MỚI · con trỏ `SlotCursor` |
| Bottom sheet | MẶC / THAY: Green · THÁO: Gold (thay MẶC khi mở từ ô đang mặc) · BÁN: Red · ĐÓNG: Blue; delta `▲ +n` `#78FF8C`, `▼ −n` `#FF7878` |

## Nền 3 màn: chọn biến thể tối của B (`T_SF_BgMeta`)
- **Không dùng chung B nguyên bản**: 3 màn này dày chữ và khung (lưới 30 ô, 8 dòng chỉ số, nhiều nút). Tán lá và nấm sáng của B sẽ tranh với nội dung.
- **Không dùng C (gradient phẳng)**: khi đổi tab từ Home sang sẽ thấy hẫng, như sang một game khác.
- **Biến thể B tối** (làm mờ 10 px, phủ tối 35%, vignette): vẫn giữ màu và hình rừng sương nên đổi tab liền mạch, nhưng đủ yên để chữ đọc rõ. Một ảnh dùng chung cho cả 3 màn, không tốn lượt ChatGPT.

## Cách lắp (cho ui-programmer)
1. Chép `assets/` vào `Assets/SlotFive/Resources/SlotFive/Meta/`. Kiểu Sprite (2D and UI), đặt Border theo bảng, Mesh Type Full Rect cho ảnh Sliced.
2. Trong `EnsureMetaUi` / `BuildMeta*`: thay `WBox(...Wf*)` bằng `Image` gán sprite + `type = Sliced` + `pixelsPerUnitMultiplier` theo bảng; bỏ `Outline` xám của wireframe.
3. Mỗi nút: hàm đổi sprite theo trạng thái (Green / Gold / Blue / Red ↔ Disabled) ở chỗ đang đổi chữ (vẽ lại từ `MetaState`), không dùng ColorTint mặc định (sẽ làm bẩn màu).
4. `MetaText.RarityHex` đang là màu cho nền sáng (`#6E6E6E` Trắng không đọc được trên tím). Thêm bảng màu cho nền tối: Trắng `#E8E8F0`, Lục `#6EE07A`, Lam `#6FB4FF`, Tím `#D58CFF`, Cam `#FFAA46`.
5. Icon tab: thay `Glyph` (chữ Á / ↑ / B) và 2 khối `Sword` bằng `Image` của `T_SF_TabIcon_*`.
6. Ô đồ: thêm `Image` con "Icon" (68% ô) dùng `T_SF_Gear_*` theo `GearSlot` (chỉ là hình tạm cho tới khi có art từng món).

## Lượt gọi ChatGPT
**6 lần gọi, 6 ảnh, không lỗi:** `panel.png`, `button_green.png`, `slot_neutral.png`, `tab_icons_sheet.png` (4 icon), `gear_icons_sheet.png` (6 icon), `shop_icons_sheet.png` (3 icon). Ba ảnh sheet được tách bằng code (tìm cụm alpha). Các nút màu khác, viền độ hiếm, thanh tab, badge, nhãn MỚI, con trỏ, bệ hero, hào quang và nền được dựng bằng code.

## CONCERNS
- Icon đồ chỉ là hình tạm theo loại; mọi món cùng loại sẽ trông giống nhau (độ hiếm chỉ thể hiện ở viền, chấm và màu chữ).
- Viền Trắng (bạc sáng) và Trống (xám tối) phân biệt bằng độ sáng; nên xem trên máy thật.
- Chữ "Thiếu n" 13 px màu hồng trên nút xám là mức nhỏ nhất nên dùng.
- Shop: nửa dưới màn còn trống vì giữ nguyên bố cục (chỉ thay skin). Nếu muốn lấp thì cần đổi layout.
- Popup MetaReward trong mockup có 3 dòng; nhiều món hơn thì `MetaRewardList` cần cuộn, hoặc giảm chiều cao mỗi dòng.
- Mockup dùng Arial; font in-game có thể làm chữ dài hơn (vd "ĐÃ NHẬN" trên nút 148).
