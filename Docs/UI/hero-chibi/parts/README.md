# Hero Slot Five: part rời để rig Spine

Hai bộ: `m/` (nam, từ `T_SF_HeroPlayer_M_CNL.png`) và `f/` (nữ, từ `T_SF_HeroPlayer_F_CNL.png`).

## Trong mỗi thư mục `m/`, `f/`
| File | Nội dung |
|---|---|
| `hero_<m|f>.json` | Skeleton Spine 4.2 (bones, slots, skin `default`, region attachment), tư thế gốc = ảnh CNL |
| `images/<part>.png` | Part dùng cho Spine (scale 1, đúng mật độ điểm ảnh của ảnh gốc). Vùng nhìn thấy trong tư thế gốc lấy điểm ảnh từ ảnh gốc, vùng bị che do ChatGPT vẽ |
| `images_gen/<part>.png` | Cùng part nhưng 100 % ảnh ChatGPT (không lấy điểm ảnh gốc), để thay nếu thích nét đồng nhất |
| `assembled.png`, `compare.png` | Ghép lại bằng `images/`; so sánh: gốc / ghép / chênh lệch (đỏ = lệch) |
| `assembled_gen.png`, `compare_gen.png` | Như trên với `images_gen/` |
| `generated/sheet_a.png` | Parts sheet gốc từ ChatGPT |
| `sheet_parts/` | Part cắt thẳng từ sheet (chưa scale) + `_index_*.png` |
| `work/` | `layout_fit.json`, `placement.json`, `joints.png` (vị trí khớp), `spine_check.png`, `contact_images.png` (xem nhanh mọi part) |

Độ khớp (ảnh ghép `images/` so với gốc): nam lệch màu trung bình 0.032, alpha IoU 0.96; nữ 0.024, IoU 0.94. JSON dựng lại khớp `assembled.png` (sai số góc ảnh < 0.02 px).

## Part (22)
`hair_back, head, hair_front, torso, belt, coat_front, coat_back, arm_upper_L, arm_lower_L, hand_L, arm_upper_R, arm_lower_R, hand_R, leg_upper_L, leg_lower_L, foot_L, leg_upper_R, leg_lower_R, foot_R, katana, saya, gourd`

`_R` = tay cầm kiếm / chân bên trái màn hình; `_L` = tay nắm đấm / chân bên phải màn hình.

## Import vào Spine (4.1 / 4.2)
1. Spine → menu → **Import Data** → chọn `hero_m.json` (hoặc `hero_f.json`), Scale 1, tạo project mới.
2. Trong tree, node **Images** trỏ tới thư mục `./images/` cạnh file JSON (nếu báo thiếu ảnh: chọn node Images, đặt đường dẫn tới `.../parts/m/images`).
3. Nếu dùng Spine 4.1 mà báo sai phiên bản: sửa `"spine": "4.2"` thành `"4.1"` trong JSON (định dạng region attachment giống nhau).

Gốc toạ độ (bone `root`) ở giữa hai bàn chân, trên mặt đất; y hướng lên.

## Bone
```
root
└─ hip (eo)
   ├─ torso ─┬─ head ─┬─ hair_back
   │         │        └─ hair_front
   │         ├─ arm_upper_R ─ arm_lower_R ─ hand_R ─ katana
   │         └─ arm_upper_L ─ arm_lower_L ─ hand_L
   ├─ leg_upper_R ─ leg_lower_R ─ foot_R
   ├─ leg_upper_L ─ leg_lower_L ─ foot_L
   ├─ coat_front, coat_back
   ├─ belt ─ gourd
   └─ saya
```
Khớp đặt tại: vai, khuỷu, cổ tay, hông, gối, cổ chân, cổ (head), eo (torso / hip). Bone tay chân hướng dọc theo chi (dùng IK được). `katana` là con của `hand_R` ở giữa nắm tay; muốn rút kiếm thì đổi parent hoặc dùng constraint.

Draw order (slot, sau → trước) nằm trong JSON; xem `work/placement.json` → `order`.

## Lưu ý khi rig
- **Vạt áo** (`coat_front`, `coat_back`): nên đổi sang mesh, thêm 2–3 bone dọc vạt (con của `hip`) và weight để vạt đung đưa / theo chân khi bước.
- **Tóc** (`hair_back` có búi + đuôi; nữ có đuôi ngựa lớn): mesh + chuỗi 2–3 bone từ gốc búi để lắc; `hair_front` mesh nhẹ để mái rung.
- **Đai** (`belt`): phần dải buông có thể mesh + 1–2 bone. **Hồ lô** (`gourd`) treo ở `belt`, xoay quanh nút treo.
- **Đùi** (`leg_upper_*`) hầu như bị vạt áo che trong tư thế gốc; vị trí đặt theo ước lượng, chỉnh lại nếu bước rộng. Phần ống quần phồng dưới vạt nằm ở đùi.
- **Tay cầm kiếm** đang co gập và chĩa về phía camera (bị rút ngắn phối cảnh); part vẽ thẳng nên khi duỗi tay ra sẽ dài hơn trong tư thế gốc.
- Lỗi nhỏ còn biết: `hand_R` dính một mẩu chuôi kiếm trong nắm tay (nữ rõ hơn); cổ `head` dính vài điểm ảnh cổ áo; `coat_front` (nam) có một mẩu tua vải; `coat_back` bị cắt theo bóng gốc ở giữa gấu (khe giữa hai chân); `katana` giữ nguyên 100 % ảnh ChatGPT (chuôi hơi khác gốc).
- `images/` trộn điểm ảnh gốc (vùng lộ) với điểm ảnh ChatGPT (vùng bị che); khi chi xoay mạnh có thể thấy vùng nét hơi khác. Dùng `images_gen/` nếu muốn đồng nhất.

## Dựng lại
Script trong `tools/hero_parts/` (chạy từ gốc project, xem docstring từng file):
`split_sheet.py` → `fit_parts.py` → `build_parts.py` → `check_spine.py`. Cấu hình: `config_<m|f>.json`, ước lượng ban đầu `layout_<m|f>_init.json`, chỉnh tay `layout_<m|f>_adjust.json`.
