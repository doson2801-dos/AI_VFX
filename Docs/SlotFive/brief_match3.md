# Slot Five — Match-3 (bản M1, nhánh `unity-match3`, 2026-11-30)

Đổi gameplay từ slot sang **match-3 kim cương**: bỏ quay, người chơi đổi chỗ hai viên kề nhau. **Mọi cơ chế sau khi ăn icon giữ nguyên** như brief slot (`brief.md`): loại hiệu ứng của từng icon, giá trị gốc `sfB*`, hệ số chuỗi dài, thứ tự áp hồi máu → khiên → sát thương, khiên chặn trước máu, khiên mới thay khiên cũ, lịch bắn chiêu (mục 4.10), máu hiển thị chỉ đổi khi chiêu trúng, chế độ Nhanh, đối kháng luân phiên, hết máu thì thua.

Quyết định của art lead (2026-11-30): còn đối kháng; bàn 7x7; giữ 5 icon; chuỗi match-3 chuẩn (ngang, dọc); May mắn tạm thời nổ lan; nổ dây chuyền tăng hệ số chiêu; làm trên nhánh mới. Cơ chế viết theo quy ước chung của thể loại match-3, **không** lấy code, asset hay số liệu từ game thương mại nào.

## 1. Bàn
- Bàn `7 x 7`, `grid[y][x]`, `x` sang phải, `y` xuống dưới, ô `(0, 0)` góc trên trái. Mỗi ô luôn có đúng một viên.
- 5 loại viên = 5 icon của bản demo: Sét (1), Kiếm (4), Hồi máu (5), Khiên (6), May mắn (7). Tỉ lệ xuất hiện của viên mới theo trọng số `sfW*` như cũ.
- **Bàn mở đầu** không có chuỗi nào và có ít nhất một nước đi hợp lệ.
- Hai bên dùng **chung một bàn**; bàn giữ nguyên qua các lượt.

## 2. Lượt
- Bên tới lượt chọn **một nước**: đổi chỗ hai viên kề nhau theo ngang hoặc dọc.
- Nước đi chỉ hợp lệ nếu sau khi đổi có ít nhất một chuỗi. Nước không hợp lệ: hai viên trả về chỗ cũ, **không mất lượt**, ghi `lastReject = 'noMatch'`.
- Một nước hợp lệ kéo theo cả loạt nổ dây chuyền (mục 3). Tổng hiệu ứng của cả loạt áp cho trận theo đúng thứ tự cũ, rồi tới lượt bên kia (trừ khi được thêm lượt, mục 11).
- Hết lượt mà bàn không còn nước đi nào thì **xáo bàn** (giữ nguyên số viên mỗi loại; xáo tới khi không có chuỗi và có nước đi).
- Đối thủ là máy: chọn nước có điểm cao nhất ở đợt nổ đầu tiên (mục 6), cùng điểm thì lấy nước đứng trước theo thứ tự quét.

## 3. Chuỗi và nổ dây chuyền
- **Chuỗi**: 3 viên cùng loại trở lên liền nhau theo hàng ngang hoặc cột dọc (không còn chéo). Mỗi chuỗi tính riêng, kể cả khi hai chuỗi chung một ô (hình chữ L / T cho 2 chuỗi).
- Thứ tự chuỗi: mọi chuỗi ngang (theo hàng, rồi theo cột), sau đó mọi chuỗi dọc.
- **Một đợt**: tìm mọi chuỗi → xoá mọi ô thuộc chuỗi (và ô bị May mắn nổ lan) → các viên phía trên rơi xuống lấp chỗ trống → viên mới rơi từ trên vào các ô trống còn lại → tìm chuỗi lại. Lặp tới khi không còn chuỗi.
- Đợt thứ `k` (đợt đầu `k = 0`) có **hệ số dây chuyền** `1 + sfCascadeStep * k` (mặc định `sfCascadeStep = 0,5`: đợt 1 là x1, đợt 2 là x1,5, đợt 3 là x2...).

## 4. Giá trị chuỗi
- `value = round(sfB<icon> * mult(độ dài) * hệ số dây chuyền)`; `mult(3) = 1`, `mult(>= 4) = sfLen4Mult` (như cũ).
- May mắn không có hiệu ứng riêng (`value = 0`).

## 5. May mắn: nổ lan (tạm thời)
- Một chuỗi May mắn ngang nổ thêm **hàng ngay trên và hàng ngay dưới** nó; chuỗi dọc nổ thêm **cột bên trái và cột bên phải**. Mặc định chỉ trong đoạn dài bằng chuỗi (`sfLuckyFullLine = 0`); đặt `1` thì nổ cả hàng / cột.
- Viên bị nổ lan mà không thuộc chuỗi nào **vẫn tính là được ăn**: gom theo loại, mỗi loại thành một "chuỗi nổ lan" có `value = round(sfB<icon> * số viên / 3 * hệ số dây chuyền)` và bắn chiêu như chuỗi thường. Viên May mắn bị nổ lan không nổ lan tiếp.

## 6. Điểm của máy khi chọn nước
Trên bàn sau khi đổi, chỉ xét đợt nổ đầu: `sát thương + hồi máu (x0,3 nếu đang đầy máu) + khiên x0,7`.

## 7. Thông số mới
| Khoá | Mặc định | Khoảng | Ghi chú |
|---|---:|---:|---|
| `sfCascadeStep` | 0,5 | 0–2 | Hệ số tăng mỗi đợt dây chuyền |
| `sfLuckyFullLine` | 0 | 0–1 | 1 = May mắn nổ cả hàng / cột kề bên |
| `sfSwapMs` | 180 | 80–500 | Diễn hoạt đổi chỗ |
| `sfInvalidSwapMs` | 320 | 100–800 | Đổi sai: đi rồi về |
| `sfClearMs` | 260 | 80–800 | Nổ viên của một đợt |
| `sfFallMs` | 240 | 80–800 | Rơi và lấp của một đợt |
| `sfPowerMult` | 2 | 1–4 | Hệ số của chuỗi có viên Sức mạnh (mục 8) |
| `sfExtraTurnMatchLen` | 4 | 3–8 | Thêm lượt, điều kiện (a): có một lần ăn từ ngần này viên (chuỗi thẳng 4+, nhóm L / T / ├ / + 5+) (mục 11) |
| `sfExtraTurnCascades` | 3 | 2–8 | Thêm lượt, điều kiện (b): số đợt nổ tối thiểu của một nước, tính cả đợt đầu (mục 11) |
| `sfExtraTurnMax` | 1 | 0–5 | Số lượt thêm liên tiếp tối đa của một bên (mục 11; art lead hạ từ 2 xuống 1) |

Các khoá thời gian đều co theo chế độ Nhanh như cũ.

## 8. Viên đặc biệt (M2, 2026-11-30)
Yêu cầu của art lead: "match 4 sẽ đổi ui icon và mạnh hơn, match 5 sẽ đổi ui icon và nổ tất cả icon cùng loại có trong bảng".

- Mỗi viên có **icon** và **bậc**: `1` thường, `2` = **Sức mạnh** (Power), `3` = **Nova**. Độ mạnh: thường < Sức mạnh < Nova. Logic giữ bậc trong một lưới song song `tiers[y][x]` (lưới icon không đổi). Viên mới rơi vào luôn bậc 1.
- **Tạo** (art lead 2026-11-30: "nova có thể tạo khi ăn từ 5 viên trở lên, giống như hình kiểu này", kèm hình chữ T / ├):
  - **Sức mạnh**: chỉ từ một chuỗi **thẳng dài đúng 4**.
  - **Nova**: từ một nhóm ăn được **5 viên cùng icon trở lên**: chuỗi thẳng dài 5+, hoặc hình **L / T / +** (một chuỗi ngang và một chuỗi dọc cùng icon chung một ô, mỗi chuỗi dài ít nhất 3; đếm số ô khác nhau của cả nhóm, luôn từ 5 trở lên). Xem mục 9.1.
  - Một ô của nhóm **không bị xoá** mà thành viên đặc biệt: ô vừa đổi chỗ nếu nó thuộc nhóm (ô `A` trước, rồi ô `B`; chỉ ở đợt đầu); nếu không thì với hình L / T / + là **ô chung** của hai chuỗi, với chuỗi thẳng là **ô giữa** (`cells[(len - 1) / 2]`: chuỗi 4 lấy ô thứ 2, chuỗi 5 lấy ô thứ 3). Ô đã được nhóm khác chọn thì lấy ô tiếp theo của nhóm. Nova xét trước Sức mạnh.
  - Chuỗi vẫn tính **giá trị bình thường** (đủ độ dài, kể cả ô được giữ lại).
  - Nếu ô được giữ vốn đã là viên đặc biệt thì giữ bậc cao hơn, viên đó không kích hoạt.
- **Sức mạnh** (art lead 2026-11-30: Sức mạnh mang cơ chế "bom"):
  - Khi bị xoá (trong chuỗi, do nổ hoặc combo), nó **nổ vùng 3x3** quanh nó.
  - Vẫn "mạnh hơn": mọi chuỗi hoặc nhóm nổ có chứa một viên Sức mạnh bị xoá thì `value` nhân thêm `sfPowerMult` (mặc định 2), một lần cho mỗi chuỗi / nhóm dù có mấy viên: `round(sfB<icon> * mult(độ dài) * hệ số dây chuyền * sfPowerMult)`.
- **Nova**: khi viên Nova bị xoá (trong chuỗi hoặc do nổ), nó xoá thêm **mọi viên cùng icon** đang có trên bàn (trừ viên vừa được tạo trong đợt này). Ngoài ra, giống "bom màu", **đổi Nova với bất kỳ viên nào** luôn hợp lệ và xoá mọi viên cùng icon với viên kia (mục 9.3). Các viên bị nổ tính điểm theo mục 9.2.
  - Viên đặc biệt bị Nova hoặc May mắn nổ trúng cũng kích hoạt (Nova kích Nova, Sức mạnh nhân nhóm của nó). Mỗi viên chỉ kích hoạt một lần nên không lặp vô hạn.
  - Nova May mắn xoá mọi viên May mắn; các viên đó không nổ lan tiếp (chỉ chuỗi May mắn mới nổ lan).
- Viên đặc biệt giữ nguyên khi rơi và khi xáo bàn (xáo cả icon lẫn bậc). Đổi chỗ viên đặc biệt vẫn phải tạo chuỗi mới hợp lệ.
- Máy chọn nước (mục 6) tính cả hiệu ứng viên đặc biệt ở đợt đầu (tạo, Sức mạnh, Nova).
- Mọi cơ chế sau khi ăn giữ nguyên.
- Hiển thị (xem thêm 9.4): mỗi icon có ô sprite cho Sức mạnh và Nova (`powerIcons`, `novaIcons`, lấy từ `Assets/SlotFive/Art/Icons/Special/T_SF_IconPower_<Key>.png` / `T_SF_IconNova_<Key>.png`). Chưa có art thì vẽ tạm bằng code: Sức mạnh = viền sáng nhấp nháy, Nova = quầng cầu vồng xoay. Viên mới tạo nảy lên; Nova nổ lan từ viên nguồn ra mọi viên cùng loại (mỗi viên có MatchPop); chữ nổi "Sức mạnh x2" / "Nổ toàn bàn".

## 9. Nova từ nhóm 5+, Sức mạnh nổ 3x3 và combo đổi chỗ (M3, 2026-11-30)
Art lead: "phần bom tôi nghĩ là game mình đã có là power và nova rồi. giờ làm power và nova theo cơ chế của bom là được", rồi "nova có thể tạo khi ăn từ 5 viên trở lên, giống như hình kiểu này" (hình T / ├). Không có bậc Bom riêng; Sức mạnh và Nova mang cơ chế nổ.

### 9.1 Tạo viên (cập nhật theo hình T / ├ của art lead)
- **Nova** = nhóm 5 viên cùng icon trở lên: chuỗi thẳng 5+, hoặc một chuỗi ngang và một chuỗi dọc **cùng icon, chung một ô**, mỗi chuỗi dài ít nhất 3 (hình L, T, ├, +). Số viên của nhóm là số ô khác nhau (ví dụ T 3 + 3 = 5 ô, ├ dọc 5 + ngang 3 = 7 ô). Mỗi chuỗi chỉ thuộc một hình (ghép theo thứ tự chuỗi của mục 3); hai chuỗi của hình chỉ tạo **một** Nova.
- **Sức mạnh** = chỉ chuỗi thẳng dài **đúng 4** không thuộc hình nào. Nhóm 4 viên không bao giờ tạo Nova.
- Vị trí: ô vừa đổi chỗ nếu thuộc nhóm (ô `A` trước, rồi `B`; chỉ đợt đầu); nếu không thì hình L / T / + lấy **ô chung**, chuỗi thẳng lấy ô giữa.
- Thứ tự xét: Nova trước, rồi Sức mạnh. Các chuỗi vẫn tính giá trị bình thường.

### 9.2 Viên bị nổ và phản ứng dây chuyền
- **Mọi viên bị nổ** (May mắn nổ lan, Nova, Sức mạnh 3x3, combo; tức là mọi viên bị xoá mà không thuộc chuỗi) gom chung theo icon như nổ lan của May mắn: `value = round(sfB<icon> * số viên / 3 * hệ số dây chuyền)`, x`sfPowerMult` nếu nhóm có viên Sức mạnh. Thay cho "mỗi Nova một chuỗi" của bản trước.
- Viên đặc biệt bị nổ trúng tự kích hoạt (Nova xoá icon của nó, Sức mạnh nổ 3x3 và nhân nhóm của nó); mỗi viên kích hoạt một lần, xử lý bằng hàng đợi. Viên bị xoá do nổ không nổ lan May mắn.

### 9.3 Combo đổi chỗ
- Đổi chỗ **hai viên đặc biệt** luôn hợp lệ, kể cả không có chuỗi. Đổi **Nova với bất kỳ viên nào** cũng luôn hợp lệ. Các nước này tính là nước đi (gợi ý, máy chọn, kiểm tra bàn kẹt).
- Ô **đích** là ô `B` (ô viên được kéo đi vào). Hai viên đổi chỗ luôn bị xoá và không tự kích hoạt riêng (combo thay cho hiệu ứng của chúng).
- Bảng combo (`(loại A, loại B) -> hiệu ứng`, không phân biệt thứ tự):

| Hai viên | Hiệu ứng | Chữ nổi |
|---|---|---|
| Sức mạnh + Sức mạnh | Nổ vùng 5x5 quanh ô đích | Bom 5x5 |
| Nova + viên thường | Xoá mọi viên cùng icon với viên thường | Nổ toàn bàn |
| Nova + Sức mạnh | Mọi viên cùng icon với viên Sức mạnh thành Sức mạnh, rồi mỗi viên nổ 3x3 (nhóm có Sức mạnh x`sfPowerMult`) | Nova + Sức mạnh! |
| Nova + Nova | Xoá cả bàn | Xoá toàn bàn |

- Viên đặc biệt khác bị combo nổ trúng vẫn kích hoạt (9.2).
- Combo là **đợt 0** (hệ số x1, không xét chuỗi trong đợt này); sau đó rơi, lấp và dây chuyền như thường (đợt sau dùng hệ số dây chuyền).
- Máy chọn nước tính cả combo và nổ 3x3 ở đợt đầu.

### 9.4 Hiển thị
- **FX mạnh hơn theo bậc** (art lead 2026-11-30): mọi FX nổ của viên đặc biệt lấy màu chủ đạo của icon (`SlotFiveColors.Accent`, cùng bảng tint của MatchPop; Nova + Nova cầu vồng). Độ dày / độ sáng tăng theo bậc: pop thường < Sức mạnh 3x3 < Nova < combo Nova < combo 5x5 / Nova + Nova. Mỗi lần nổ: glow mềm ngoài + vòng sóng dày màu icon + vòng lõi trắng; Nova có tia (lõi + glow rộng + tâm trắng) tới từng viên cùng icon; Nova và combo có rung bàn và chớp. Thông số ở bảng `specialFx` của `SlotFiveGame` (Inspector).
- **FX đánh vào nhân vật theo bậc** (art lead 2026-11-30: "phần fx tác động lên nhân vật cũng cần thay đổi theo cấp độ"): mỗi chuỗi có `FxTier` (chỉ để hiển thị, không đổi giá trị): 0 thường, 1 Sức mạnh (chuỗi / nhóm được x`sfPowerMult`), 2 Nova, 3 combo Nova (Nova + thường / Sức mạnh), 4 combo 5x5 / Nova + Nova; lấy bậc cao nhất. Art lead chỉnh lại: "ví dụ vfx sét đánh hiện tại đang màu tím thì power và nova sẽ đổi màu khác và đổi độ dày": chính đòn đổi **màu theo bậc** (thường giữ màu prefab; Sức mạnh vàng cam, lõi #FFF4C2 / viền #FFB020; Nova và các combo xanh băng, lõi #F0FFFF / viền #36E0FF); riêng Sét và Kiếm ở Nova và các combo màu đỏ, lõi #FFE0E0 / viền #FF2A2A (art lead: "đổi màu sét của nova sang màu đỏ", "đổi màu theo cấp độ") cho cả 4 loại Sét, Kiếm, Hồi máu, Khiên (đòn bay, tia nối ô Sét, va chạm), và **dày / to hơn** theo bậc; nhân vật rung và chớp mạnh hơn, số máu to hơn. Bỏ vòng màu icon thêm ở lượt trước. Cập nhật cuối (art lead: "size set của power và nova giảm về như bản đầu, tăng số tia lên và đổi màu thôi"): mọi cỡ của đòn giữ như bậc thường (độ dày, va chạm, rung / chớp nhân vật, cỡ số máu); bậc chỉ đổi **màu** và **số tia Sét**: thường 1, Sức mạnh 2, Nova 3, combo Nova 4, combo 5x5 / Nova + Nova 5 tia, mỗi tia đường riêng, lệch nhau ~45 ms; tia đầu xuất phát từ chuỗi, các tia còn lại từ ô ngẫu nhiên trên bàn (không trùng chuỗi, không sát nhau; random chỉ của phần hiển thị), tất cả đánh về **cùng một điểm** trên nhân vật (art lead: "điểm đến của các tia sét về cùng 1 chỗ trên nhân vật. còn điểm bắt đầu rải random ở các icon trên bàn chơi"); tia nối ô Sét trên bàn 1 / 2 / 2 / 3 / 3 tia. Kiếm, Hồi máu, Khiên chỉ đổi màu (Kiếm: art lead "đổi màu theo cấp độ", số kiếm khí giữ như gốc). Chỉ là hình ảnh: đòn vẫn tính giá trị một lần. Thông số ở bảng `hitFx` và `castColors` của `SlotFiveGame` (Inspector); chỉ tô lại bản spawn, không sửa prefab.
- Không có art riêng ngoài Sức mạnh / Nova của mục 8.
- Sức mạnh nổ: sóng vàng từ viên, các viên trong 3x3 nổ lan theo khoảng cách, chữ "Nổ 3x3". Combo 5x5: sóng lớn. Nova + Sức mạnh: các viên đổi sang Sức mạnh trước rồi mới nổ. Nova + Nova: sóng cầu vồng quét cả bàn. Viên bị nổ diện rộng dùng pop nhẹ để bàn không trắng loá.

## 10. Còn mở
- Thêm lượt (mục 11): art lead đã chọn tối đa 1 (37,3% số nước). Các phương án đã so sánh với tối đa 2: chỉ ăn 4 43,5%; chỉ liên hoàn 3 đợt 31,8%; ăn 5+ hoặc liên hoàn 3 đợt 37,6%; ăn 4 hoặc 4 đợt 45%; ăn 4 hoặc 3 đợt 48,5%.
- Giá trị gốc và máu chưa tune cho match-3 (một nước thường ra ít chuỗi hơn một lượt quay; dây chuyền làm tăng thêm).
- Đo bằng bộ đo độ khó (mục 12, 200 trận / level): bên thắng hầu như **còn đầy máu** (trung bình 97–100% máu khi thắng, cả hai phía). Hồi máu (`sfBHeal` 50) bù hết sát thương thường; trận được quyết bằng một nước nổ lớn vượt cả máu tối đa. Nên tune giá trị gốc / máu trước khi làm level thật, vì mọi núm độ khó đang đo trên nền này.

## 11. Thêm lượt (2026-11-30)
Art lead (bản sửa): "combo 4+( match 4 ) , và nổ liên hoàn từ 3 lần trở lên sẽ đuọc thêm lượt". Bản đầu ("combo lớn từ +4 trở lên… tối đa 2") tính 4 đợt nổ; đã thay bằng hai điều kiện dưới đây.
- Bên vừa đi **giữ lượt** nếu nước đó thoả **một trong hai**:
  - (a) **Ăn 4+**: ở bất kỳ đợt nào có một lần ăn từ `sfExtraTurnMatchLen` (4) viên. Tức là chuỗi thẳng 4+, hoặc nhóm L / T / ├ / + (luôn từ 5 viên), cũng là các nhóm tạo viên Sức mạnh / Nova. Đợt combo đổi chỗ không có chuỗi nên không tính (a). Viên bị nổ lan / nổ 3x3 cũng không tính.
  - (b) **Nổ liên hoàn**: nước có từ `sfExtraTurnCascades` (3) đợt nổ trở lên, tính cả đợt đầu (`Steps.Count >= 3`, tức đợt đầu và 2 đợt rơi tiếp).
- Áp dụng cho cả người chơi và máy. Một bên được thêm tối đa `sfExtraTurnMax` (**1**) lượt liên tiếp: nước thoả điều kiện thứ 2 liên tiếp vẫn chuyển lượt. Chuyển lượt thì bộ đếm về 0. Art lead chọn "Giữ điều kiện, tối đa 1" (bản trước tối đa 2) để giảm tần suất.
- Lượt thêm vẫn tính đủ các bước như lượt thường. Có hai khác biệt về khiên (art lead xác nhận 2026-11-30: "Giữ như vậy"):
  - Đầu lượt thêm, khiên cũ **không bị xoá**, vì bên kia chưa đánh.
  - Cuối lượt thêm, khiên = max(khiên cũ, khiên mới). Hai khiên không cộng dồn.
- Vẫn xáo bàn nếu hết nước đi. Máu về 0 thì trận kết thúc như thường.
- Ghi trên nước đi: `Match3Move.ByMatch`, `ByCascade`, `ExtraTurn`, `WasExtraTurn`, `ExtraTurnsInRow`; mỗi đợt có `Match3Step.MaxMatch` (chuỗi thẳng dài nhất, hoặc số viên của nhóm L / T). Trạng thái: `BattleState.ExtraTurn`, `ExtraTurnsInRow`.
- Luồng: hết Resolving, lượt thêm của người chơi về Idle, lượt thêm của máy về FoeWait.
- Hiển thị:
  - Lúc ra đòn, giữa bàn hiện chữ xanh lá, kèm lý do: "Thêm lượt! Ăn 4+", "Thêm lượt! Liên hoàn x3", hoặc "Đối thủ thêm lượt! …".
  - Banner: "Thêm lượt: đổi chỗ 2 viên" / "Đối thủ được thêm lượt..." (bộ đếm "(1/N)" chỉ hiện khi tối đa > 1).
  - Chữ trên bàn từ đợt 2: "Combo +N  ·  Dây chuyền xM" (N = số đợt đến giờ).
- Bot 200 trận, mặc định (4 viên / 3 đợt / tối đa 1), trung bình 19,9 nước mỗi trận:
  - 64,7% số nước thoả điều kiện; **37,3%** số nước được thêm lượt (7,43 lần mỗi trận). Bản tối đa 2 là 48,5%.
  - Phân theo điều kiện: chỉ ăn 4: 632; chỉ liên hoàn: 217; cả hai: 636. Giới hạn 1 lần chặn 1089 lần.
  - Người chơi 795, máy 690. Mỗi trận có 12,5 lần chuyển lượt (bản tối đa 2: 8,3).

## 12. Level và độ khó (2026-11-30)
Art lead: "tôi cần 1 hệ thống để sau này làm độ khó cho các level". Mỗi level là **dữ liệu** (ScriptableObject), làm level mới chỉ cần sửa asset, không sửa code.

> Từ 2026-11-30 hướng chính là **mục 13** (level nhân vật / quái, bậc theo chênh level, map + trùm). `LevelDef` vẫn dùng được cho màn đặc biệt (luật bàn, icon, seed, bàn mở đầu); các núm máu / hệ số / AI của nó không dùng cùng mục 13 (một trận dùng `Level` **hoặc** `Encounter`, không cả hai).

### 12.1 Asset
- **`LevelDef`** (Create → Slot Five → Level): một level. Mọi ô có dấu tick là **ghi đè tuỳ chọn** lên tuning chung (`SlotFiveTuning.asset`); bỏ tick = giữ tuning chung. Level trống (không tick gì, hệ số 1, AI mặc định) chơi **y hệt** khi không có level.
- **`LevelSet`** (Create → Slot Five → Level Set): danh sách level theo thứ tự, dễ → khó.
- Chỗ để: `Assets/SlotFive/Levels/`. Bộ mẫu: `Assets/SlotFive/Levels/Sample/` (`L01_Tap_Su` … `L05_Chua_Te`, `SampleSet`).
- Chơi một level trong scene: kéo `LevelDef` vào ô **Level** của `SlotFiveGame` (để trống = tuning chung). Code: `SlotFiveMatch.LoadLevel(level)`; level giữ cho các trận mới (R / Trận mới); `LoadLevel(null)` quay về như cũ.

### 12.2 Các núm
| Nhóm | Ô | Tác dụng |
|---|---|---|
| Thông tin | `title`, `notes`, `targetWinRatePct` | Tên trong báo cáo, ghi chú, tỉ lệ thắng mong muốn (chỉ để so trong báo cáo) |
| Máu | `playerMaxHp`, `foeMaxHp` | Máu tối đa (bắt đầu đầy). Máu địch là núm mạnh nhất: 300 → 55%, 440 → 49%, 600 → 32% (máy tham lam) |
| Giá trị của địch | `foeDamageMult`, `foeHealMult`, `foeShieldMult` (0,25–3) | Nhân giá trị **mọi chuỗi của nước địch** (sau dây chuyền / Sức mạnh, làm tròn). Chiêu bay hiển thị đúng số đã nhân. Người chơi không đổi |
| AI địch | `foeSkill` (0–1) | Mỗi nước: xác suất đi nước tốt nhất (tham lam như máy hiện tại); còn lại đi một nước hợp lệ ngẫu nhiên. 1 = máy hiện tại. 0 → 91%, 0,5 → 73%, 0,8 → 62%, 1 → 49% |
| | `foeSeesSpecials` | Tắt: máy chấm nước như thể mọi viên là viên thường (không thấy Sức mạnh / Nova, không chọn nước chỉ có combo). Rất mạnh: với `foeSkill` 0,8 tỉ lệ thắng từ 62% lên 87% |
| Icon rơi | `wElement` (Sét), `wBlade`, `wHeal`, `wShield`, `wLucky` | Trọng số `sfW*` của viên mới và bàn mở đầu. **0 = icon không xuất hiện** (ít icon hơn → nhiều chuỗi, nhiều dây chuyền hơn cho cả hai bên). Phải còn ít nhất 3 icon trên 0 |
| Luật bàn | `cascadeStep`, `powerMult`, `extraTurnMatchLen`, `extraTurnCascades`, `extraTurnMax` | Ghi đè `sfCascadeStep`, `sfPowerMult`, các điều kiện thêm lượt (mục 7, 11). Áp cho cả hai bên |
| Bắt đầu | `seed` | Seed cố định: mọi lần chơi level đều cùng bàn và cùng viên rơi. Bỏ tick = seed mới mỗi trận |
| | `startBoard` | Bàn mở đầu tuỳ chọn: 7 dòng x 7 chữ, `V` Sét, `B` Kiếm, `H` Hồi máu, `S` Khiên, `L` May mắn (hoặc số 1 4 5 6 7; dấu cách bỏ qua). Phải không có chuỗi sẵn và có ít nhất một nước. Trống = sinh ngẫu nhiên |

Không làm (giữ danh sách nhỏ):
- **Số icon khác 5**: bàn luôn dùng 5 icon (`GridConfig`); "ít icon hơn" làm bằng trọng số 0.
- **Hệ số riêng cho người chơi**: dùng máu người chơi và các núm của địch là đủ, khỏi trùng núm.
- **Ai đi trước**: luôn là người chơi (như hiện tại); thêm sau nếu cần.
- **Giá trị gốc `sfB*` theo level**: thuộc phần tune chung (mục 10), không nên khác nhau giữa các level. Hệ số của địch thay cho nó.
- Giờ / thời gian diễn hoạt: không ảnh hưởng độ khó.

### 12.3 Đo độ khó
- Menu **Slot Five → Levels → Measure Difficulty**: chọn một hoặc nhiều `LevelSet` trong Project (không chọn gì = mọi `LevelSet`). Mỗi level chơi **200 trận** bằng logic thuần (không scene, không Play): bot người chơi luôn đi **nước gợi ý** (nước tham lam, cùng cách chấm của máy) đấu máy của level; trận `i` dùng seed `i` (seed cố định của level bị bỏ qua để các trận khác nhau, bàn mở đầu thì giữ). Cùng dữ liệu luôn ra cùng số.
- Kết quả ghi vào `Docs/SlotFive/levels/<tên LevelSet>.md` và `.csv`: tỉ lệ thắng (cạnh mục tiêu), số nước mỗi trận (cả hai bên / người chơi), số lần thêm lượt người / máy, % nước được thêm lượt, máu người chơi còn khi thắng, máu địch còn khi thua, số trận chưa xong (cắt ở 600 nước). Level có lỗi dữ liệu (ví dụ chỉ còn 2 icon, bàn mở đầu có chuỗi) được báo **LỖI** thay vì chạy.
- Gọi từ code / MCP: `SlotFive.Editor.SlotFiveLevelsMenu.Measure(set, new LevelRunOptions { Matches = 200, PlayerSkill = 1 })`; logic ở `LevelRunner.Run` (Runtime, test được). `PlayerSkill` < 1 cho bot người chơi đi ngẫu nhiên một phần (giả lập người chơi kém hơn).
- Bot người chơi giỏi hơn người thật (luôn thấy nước tốt nhất ở đợt đầu), nên tỉ lệ thắng đo được là **mức trên**; lấy nó để xếp thứ tự và tạo đường cong, rồi chỉnh lại khi có playtest.
- Thời gian: ~5 s cho 200 trận khi Unity ở nền; một lần gọi MCP chỉ nên đo 1 bộ ~5 level (gọi quá ~1000 trận một lần bị MCP timeout).

### 12.4 Làm level mới
1. Project → `Assets/SlotFive/Levels/<bộ>/` → Create → Slot Five → Level (hoặc nhân bản một level mẫu, Ctrl+D).
2. Đặt `title`, `targetWinRatePct`; tick và chỉnh các núm cần đổi. Bắt đầu bằng `foeSkill` và `foeMaxHp`, sau đó mới tới hệ số và icon.
3. Thêm level vào `levels` của `LevelSet` đúng thứ tự.
4. Chạy **Slot Five → Levels → Measure Difficulty**, xem `Docs/SlotFive/levels/<bộ>.md`; lệch mục tiêu thì chỉnh và đo lại.
5. Chơi thử: kéo level vào `SlotFiveGame.level`, Play.
- Tạo lại bộ mẫu: **Slot Five → Levels → Create Sample Set** (chỉ tạo file còn thiếu, không ghi đè chỉnh tay).

### 12.5 Bộ mẫu (đo 2026-11-30, 200 trận / level, tuning trong `SlotFiveTuning.asset`)
| # | Level | Thay đổi | Mục tiêu | Thắng | Nước / trận | Thêm lượt người / máy |
|---:|---|---|---:|---:|---:|---:|
| 1 | Tập sự | máu địch 300, `foeSkill` 0,2, không thấy viên đặc biệt | 90% | 91,0% | 12,5 | 2,6 / 1,5 |
| 2 | Lính gác | `foeSkill` 0,5 | 75% | 72,5% | 22,6 | 4,6 / 3,5 |
| 3 | Kỵ sĩ | `foeSkill` 0,8 | 60% | 62,0% | 23,5 | 4,6 / 4,1 |
| 4 | Phù thuỷ | không đổi gì (máy hiện tại) | 50% | 51,5% | 24,0 | 4,7 / 4,2 |
| 5 | Chúa tể | máu địch 500, đòn x1,1 | 40% | 39,0% | 24,7 | 4,7 / 4,5 |

Bảng đầy đủ: `Docs/SlotFive/levels/SampleSet.md` / `.csv`. Bên thắng còn ~97–100% máu ở mọi level (xem mục 10): khi tune lại giá trị gốc / máu thì đo lại bộ mẫu.

### 12.6 Code
- `Runtime/LevelDef.cs`, `Runtime/LevelSet.cs` (asset), `Runtime/SlotFiveLevel.cs` (`IntOpt` / `FloatOpt`, `Match3MoveAi` chọn nước có skill, `SlotFiveLevels.CreateBattle / FoeAi`, `LevelRunner`), `Editor/SlotFiveLevelsMenu.cs` (menu, drawer tick + giá trị).
- Móc nhỏ trong `Match3Battle`: `FoeDamageMult / FoeHealMult / FoeShieldMult`, `ChooseMove(bool seeSpecials)`. `SlotFiveMatch.LoadLevel`, `Level`; `SlotFiveGame.level`.
- Random của AI theo luồng riêng (`StreamFoeAi` 5, `StreamPlayerBot` 6), không đụng luồng bàn: level có `foeSkill` < 1 vẫn rơi cùng viên như level gốc cho tới khi nước đi khác nhau.
- Test: `Tests/EditMode/SlotFiveLevelTests.cs` (16): level null / trống = như cũ, từng núm áp đúng, AI skill 0 / 1 / không thấy viên đặc biệt, seed cố định, bàn mở đầu, báo lỗi, runner tất định. EditMode 124/124.

## 13. Level nhân vật / quái, bậc độ khó, map và trùm (2026-11-30)
Art lead: "sau này sẽ thêm cơ chế trang bị cho nhân vật chính nên các cơ chế tăng máu hay hồi máu không còn ổn nữa. tôi nghĩ nên xây theo kiểu sẽ có các lv thường với khả năng thắng cao để thu thập trang bị, vì có cơ chế nhân vật nên sẽ có lv riêng của nhân vật và quái. độ chênh lv càng nhiều thì quái càng khó. quái trong tầm +- 5lv sẽ tính là lv thường, dưới tầm -5 sẽ là dễ, trên +5 sẽ là trung bình, trên +10 sẽ là khó, trên +20lv sẽ là cực khó. và để qua 1 map sẽ cần vượt qua được trùm cuối". Art lead chọn: độ khó = **chỉ số theo level + AI theo bậc**; mục tiêu thắng 95 / 85 / 60 / 35 / 10; trùm ở **bậc khó**.

### 13.1 Chỉ số theo level
- Mỗi bên có 4 chỉ số: **máu tối đa**, **công** (x mọi giá trị sát thương của bên đó), **hồi** (x giá trị hồi máu), **khiên** (x giá trị khiên). Lv 1 = tuning chung (`sfPlayerMaxHp` cho nhân vật, `sfFoeMaxHp` cho quái, hệ số 1).
- Mỗi level, cả 4 chỉ số tăng `2%` (cộng dồn kiểu lãi kép, chỉnh riêng từng chỉ số trong `ProgressionDef`). Nhân vật và quái dùng **cùng một đường**: hai bên cùng level thì trận như nhau ở lv 1 hay lv 50; độ khó đến từ **chênh level** (`lv quái - lv nhân vật`) và AI của bậc.
- **Quái** (`MonsterDef`): nhân thêm hệ số riêng lên đường đó (máu, công, hồi, khiên); 1 hết = quái thường. `monsterPower` trong `ProgressionDef` nhân công / hồi / khiên của mọi quái.
- **Trang bị** (chưa làm): cộng vào chỉ số nhân vật qua `StatBonus` (máu +, máu %, công %, hồi %, khiên %) của `HeroProfile.Equipment`. Đo độ khó luôn với nhân vật **chưa có trang bị**, nên trang bị chỉ làm dễ hơn so với các con số dưới đây.
- Hệ số áp sau dây chuyền / Sức mạnh, làm tròn; chiêu bay hiển thị đúng số đã nhân. Máy vẫn chấm nước bằng giá trị gốc.

### 13.2 Bậc theo chênh level
| Bậc | Chênh (lv quái - lv nhân vật) | Mục tiêu thắng | AI quái: xác suất đi nước tốt nhất | Thấy viên đặc biệt |
|---|---|---:|---:|---|
| Dễ | dưới -5 | 95% | 0,1 | Không |
| Thường | -5 .. +5 | 85% | 0,4 | Không |
| Trung bình | +6 .. +10 | 60% | 0,5 | Có |
| Khó | +11 .. +20 | 35% | 0,6 | Có |
| Cực khó | từ +21 | 10% | 1 (máy hiện tại) | Có |

Nước còn lại của quái là một nước hợp lệ ngẫu nhiên. Ngưỡng, mục tiêu và AI của từng bậc nằm trong `ProgressionDef.rules.bands`, sửa được.

### 13.3 Map và trùm
- `MapDef`: `mapLevel` (level nhân vật map dành cho), danh sách màn thường (`stages`: quái + level), một **trùm** (`boss`).
- Qua map = **thắng trùm**. `bossNeedsAllStages` (mặc định bật): trùm chỉ mở khi đã thắng mỗi màn thường một lần. Thua thì chơi lại, không mất gì (`MapProgress`; chưa lưu tiến độ ra file).
- Quy ước đặt: màn thường trong ±5 so với `mapLevel` (bậc Thường, để cày trang bị), trùm +11..+20 (bậc Khó). Đặt sai thì báo cáo đo ghi **Cảnh báo** (không chặn).
- Chơi thử trong scene: trên `SlotFiveGame` đặt `progression`, `map`, `mapStage` (0.. số màn - 1, hoặc -1 = trùm), `heroLevel`. Code: `SlotFiveMatch.LoadEncounter(new Encounter(rules, new HeroProfile(lv), monster, monsterLv))`.

### 13.4 Đo
- Menu **Slot Five → Progression → Measure Curve and Maps**: 100 trận mỗi dòng, bot người chơi đi nước gợi ý, nhân vật không có trang bị:
  - đường cong quái thường theo chênh từ -10 tới +30 (nhân vật lv 30) và thắng trung bình theo bậc;
  - mọi màn và trùm của mọi `MapDef`, nhân vật ở `mapLevel`.
- Ghi vào `Docs/SlotFive/levels/progression.md`, `progression_curve.csv`, `map_<tên>.csv`.
- Gọi qua MCP thì chia nhỏ (`SlotFiveProgressionMenu.MeasurePart(100, from, count, maps)` rồi `WriteReport()`). Một lần gọi quá khoảng 1000 trận bị timeout, và `delayCall` không chạy khi Unity ở nền.
- Bộ mẫu (`Slot Five → Progression → Create Sample Data`): `Assets/SlotFive/Progression/` gồm `Progression.asset`, 4 quái (`M_Slime` thường; `M_Golem` máu x1,4, công x0,8, khiên x1,3; `M_Imp` máu x0,7, công x1,3; `M_Boss_Ogre` máu x1,2, công x1,1, trùm), `Maps/Map_01` "Rừng Sương" (lv 5; màn lv 3 / 5 / 6 / 8 / 10, trùm lv 17).

Kết quả (2026-11-30, 100 trận mỗi dòng):

| Bậc | Mục tiêu | Thắng trung bình | Thấp nhất – cao nhất |
|---|---:|---:|---|
| Dễ | 95% | 96,0% | 95–97% |
| Thường | 85% | 86,4% | 82–90% |
| Trung bình | 60% | 60,3% | 60–61% |
| Khó | 35% | 39,4% | 31–48% |
| Cực khó | 10% | 7,3% | 3–12% |

Map 1: Slime lv 3: 88%, Slime lv 5: 86%, Golem lv 6: 94%, Tiểu quỷ lv 8: 81%, Golem lv 10: 89%, **trùm Chúa Ogre lv 17: 37%**.

Nhận xét:
- Trong một bậc, AI là phần chính của độ khó; chỉ số theo level tạo độ dốc bên trong bậc (khó: +11 là 48%, +20 là 31%). Ở ranh giới bậc có bước nhảy (thường +5: 82% → trung bình +6: 60%), vì đổi AI. Đây là chủ ý của thiết kế "AI theo bậc"; muốn mượt hơn thì nâng dần AI trong `bands`.
- Công quan trọng hơn máu: Golem (máu x1,4, công x0,8) **dễ hơn** quái thường cùng level (94% so với 86%) nhưng trận dài gấp rưỡi (33–35 nước). Tiểu quỷ (công x1,3) khó hơn và trận ngắn (14 nước).
- Vấn đề "trận một chiều" (mục 10) vẫn còn, vì hệ này không đổi hồi máu / dây chuyền. Khi có trang bị cộng hồi / máu thì đo lại.

### 13.5 Code
- `Runtime/SlotFiveProgression.cs`: `FighterStats`, `StatBonus`, `DifficultyBand`, `ProgressionRules` (đường chỉ số, bậc), `HeroProfile`, `Encounter` (dựng trận), `MapProgress`, `EncounterRunner`.
- `Runtime/ProgressionDef.cs`, `MonsterDef.cs`, `MapDef.cs` (asset); `Editor/SlotFiveProgressionMenu.cs` (menu).
- Móc trong `Match3Battle`: thêm `PlayerDamageMult / PlayerHealMult / PlayerShieldMult` (như của quái). `SlotFiveMatch.LoadEncounter`, `Encounter`; `SlotFiveGame.progression / map / mapStage / heroLevel`.
- Test `Tests/EditMode/SlotFiveProgressionTests.cs` (21 ca, gồm 11 ca ranh giới bậc). EditMode 145/145.

## 14. Chỉ số nhân vật / quái và icon Năng lượng (2026-11-30)
Art lead: "chỉ số cơ bản của nhân vật và quái sẽ gồm: hp, mp, tấn công, tỉ lệ chí mạng, chính xác, tỉ lệ né, giáp (gần giống khiên nhưng sẽ chỉ giảm st chứ không chặn st), còn ở gameplay sẽ có hồi máu và khiên. thêm 1 icon khác để tích mp để sau này có thể dùng kĩ năng của nhân vật". Art lead chọn: tung xúc xắc **mỗi đòn**; **né thực = né - chính xác**; giáp giảm theo **% có trần**.

### 14.1 Chỉ số
| Chỉ số | Lv 1 (mặc định) | Theo level | Tác dụng |
|---|---|---|---|
| Máu (hp) | `sfPlayerMaxHp` / `sfFoeMaxHp` | +2% mỗi level | Hết máu thì thua |
| MP | `sfMaxMp` (100) | không đổi | Trần năng lượng, tích bằng icon Năng lượng, để dùng kỹ năng (chưa làm) |
| Tấn công | 100 | +2% mỗi level | Sát thương = giá trị chuỗi x tấn công / 100 |
| Chí mạng | 5% | không đổi | Mỗi đòn sát thương có xác suất này gây x`sfCritMult` (1,5) |
| Chính xác | 0% | không đổi | Trừ vào tỉ lệ né của bên bị đánh |
| Né | 5% | không đổi | Mỗi đòn đánh vào có xác suất `max(0, né - chính xác của bên đánh)` trượt hẳn (0 sát thương) |
| Giáp | 0 | không đổi | Sát thương nhận x `(1 - giáp / (giáp + 100))`: giáp 50 giảm 33%, 100 giảm 50%, 300 giảm 75%; luôn còn ít nhất 1 |

- Hồi máu và khiên **không phải chỉ số**, chỉ đến từ icon trên bàn. Giá trị của chúng tự tăng theo đường máu (x hệ số máu của level), để hồi máu giữ nguyên tỉ lệ so với máu tối đa ở mọi level.
- Thứ tự một đòn sát thương (một chuỗi, một chiêu bay): giá trị chuỗi (dây chuyền, Sức mạnh) → x tấn công / 100 → tung **né** (trượt thì dừng) → tung **chí mạng** → **giáp** → làm tròn. Sau đó khiên chặn trước, phần còn lại trừ máu, như cũ.
- Trang bị (chưa làm) cộng vào chỉ số nhân vật qua `StatBonus`: máu (+ / %), MP, tấn công (+ / %), chí mạng, chính xác, né, giáp.
- Quái (`MonsterDef`): máu x, tấn công x, cộng thêm chí mạng / chính xác / né / giáp. Quái mẫu: Golem giáp 40, Tiểu quỷ chí mạng +10% / né +10%, trùm Chúa Ogre giáp 20 / chí mạng +5%.
- Trận không có chỉ số (không level, test cũ) không tung xúc xắc nào, chơi y như trước. Xúc xắc chiến đấu dùng luồng random riêng (`StreamCombat` 7), không làm đổi viên rơi.

### 14.2 Icon Năng lượng (MP)
- Icon thứ 6 trên bàn match-3: **Năng lượng** (chỉ số 8, chữ tạm "MP", màu xanh ngọc; **chưa có art**). Trọng số rơi `sfWMana`: 0 thì không có icon này (bản slot và tuning cũ giữ nguyên 5 icon). `SlotFiveTuning.asset` đặt 12.
- Ăn chuỗi Năng lượng: cộng MP cho bên đi = `sfBMana` (20) cho chuỗi 3, tính dây chuyền / Sức mạnh / nổ như các icon khác; không vượt MP tối đa. Không gây sát thương, không hồi máu. Hiện chữ nổi "+N MP".
- Kỹ năng dùng MP: chưa làm.

### 14.3 Ảnh hưởng tới cân bằng (đo 2026-11-30, bot tham lam hai bên, trận không level)
Thêm icon thứ 6 làm nổ dây chuyền hiếm hẳn, nên hồi máu 50 bù hết sát thương thường:

| Tuning | Thắng | Nước / trận | Máu bên thắng cuối trận | Máu bên thua trước nước kết liễu |
|---|---:|---:|---:|---:|
| 5 icon, hồi 50 (trước đây) | 49% | 23,6 | 98% | 47% |
| **6 icon, hồi 50 (asset hiện tại)** | 41% | **236,6** | | |
| 6 icon, hồi 20 | 48% | 69 | 73% | 15% |
| 6 icon, hồi 20, máu 300 | 54% | 43 | 70% | 20% |
| 6 icon, hồi 20, Sét 22, Kiếm 8 | 54% | 33 | 66% | 21% |
| **6 icon, hồi 20, Sét 25, Kiếm 9** (đề xuất) | 52% | 26,3 | 64% | 22% |

- Phương án đề xuất vừa đưa trận về khoảng 26 nước, vừa sửa "trận một chiều" (mục 10): bên thắng mất khoảng 1/3 máu, bên thua bị bào dần. Người chơi tích khoảng 76 MP mỗi trận.
- Art lead (2026-11-30): **"Chưa đổi"**. Tuning chung giữ nguyên (hồi 50, Sét 15, Kiếm 5, icon Năng lượng trọng số 12), nên trận bot hiện kéo dài khoảng 237 nước. Art lead: **"Giữ icon Mana"** (`sfWMana` giữ 12, không tắt). Bậc độ khó (mục 13) được đo trước khi có icon Năng lượng; phải đo lại khi chốt tuning.

### 14.4 Code
- `Runtime/Match3Combat.cs`: `SideCombat` (hệ số, chí mạng, chính xác, né, giáp của một bên), `Match3Combat.Apply` (tung mỗi đòn), `DodgeChance`, `ArmorReduction`.
- `Match3Battle`: `PlayerCombat` / `FoeCombat` (các hệ số cũ `PlayerDamageMult`… giờ trỏ vào đây), luồng random chiến đấu, MP (`Fighter.Mp / MaxMp`, `Match3Move.ManaGained`). `Chain.Crit / Dodged`, `Cast.Crit / Dodged` cho hiển thị.
- `SlotFiveConst.ManaIcon = 8`, `Kind.Mana`, `IconCount = 9`; tuning mới `sfWMana`, `sfBMana`, `sfMaxMp`, `sfCritMult`. `LevelDef.wMana`; chữ `M` trong bàn mở đầu.
- `FighterStats` (hp, mp, tấn công, chí mạng, chính xác, né, giáp), `StatBonus`, `ProgressionRules` (giá trị gốc lv 1, tăng 2% máu / tấn công mỗi level), `MonsterDef` (bỏ hệ số hồi / khiên, thêm chí mạng / chính xác / né / giáp).
- View (2026-11-30, `Runtime/SlotFiveFighterFx.cs`): art icon Năng lượng = giọt năng lượng xanh ngọc (art lead chọn phương án C; `T_SF_IconSq_Mana`, `T_SF_IconPower_Mana`, `T_SF_IconNova_Mana`). Thanh MP dưới thanh máu mỗi bên ("MP n/max"), đầy dần khi đòn Năng lượng chạm, sáng lên khi đầy. Chí mạng: va chạm to x1,5, vòng vàng + chớp trắng, nhân vật rung x2,2; số vàng to "CHÍ MẠNG -N" bật vào. Né: không có va chạm, vệt đòn bay trượt qua chỗ trống, nhân vật lùi một bước (34 px) ngay trước khi đòn tới rồi về chỗ, chữ "Né!". Số chỉnh trong Inspector của `SlotFiveGame` (mục "Fighter stats view").
- Test `Match3CombatTests.cs` (7): công thức, né 100%, chính xác triệt né, chí mạng 100%, giáp 100, tỉ lệ chí mạng 30% tất định, icon Năng lượng và trần MP. EditMode 152/152.


## 15. Giảm khiên (2026-12-03)

Art lead: "giảm tỉ lệ ra khiên xuống và giảm hiệu lực khiên, hiện tại sát thương đang nhỏ hơn lượng khiên nhận được". Chọn phương án **B**: `sfWShield` 15 → **10**, `sfBShield` 20 → **12** (trong `Assets/SlotFive/SlotFiveTuning.asset`; mặc định trong code `SlotFiveTuning.cs` giữ nguyên vì test cân bằng cũ dựa trên nó).

Đo bằng bot tham lam hai bên, 40 trận, fighter trơn (không level):

| | Trọng số / chuỗi 3 | Khiên mỗi lần ăn | Sát thương / lượt | Khiên chặn | Lượt / trận |
|---|---|---|---|---|---|
| Cũ | 15 / 20 | ~28 | 25 | 23% | ~222 |
| A | 15 / 12 | ~18 | 25 | 16% | ~190 |
| **B (chốt)** | 10 / 12 | ~15 | 31 | 11% | ~110 |
| C | 10 / 10 | ~13 | 30 | 9% | ~136 |
| D | 8 / 10 | ~11 | 33 | 7% | ~74 |

Map 1 sau khi đổi (40 trận mỗi màn, dao động ±6%): 1-1 85%, 1-2 88%, 1-3 90%, 1-4 93%, 1-5 83%, 1-6 83% (mục tiêu 85%); trùm 45% (mục tiêu 35%, trước 34%). Trùm dễ hơn mục tiêu, 1-4 hơi dễ: chỉnh chỉ số quái nếu art lead muốn.

## 16. Thêm lượt cộng dồn (2026-12-03)

Theo video tham khảo của art lead (game ghép 3 có "Còn 1 lượt", ăn combo trong lượt đó thành "Còn 2 lượt"; đọc code client thì số lượt thêm do server gửi và **cộng dồn** vào bộ đếm). Art lead: "ok làm đi", chọn **trần 2, tối đa 4 nước một lượt**.

Luật (bật bằng `sfExtraTurnStack = 1`; 0 = luật mục 11):
- Mỗi nước đủ điều kiện (ăn 4+ hoặc liên hoàn `sfExtraTurnCascades`+) cộng **+1** lượt vào bộ đếm; nước **lớn** (Nova nổ / tạo Nova, ăn 5+, hoặc liên hoàn `sfExtraTurnBigCascades` = 5+) cộng **`sfExtraTurnBigGain` = 2**.
- Bộ đếm tối đa `sfExtraTurnMax` = **2**; mỗi nước tiêu 1; còn thì đi tiếp, hết thì chuyển lượt.
- Một lượt tối đa `sfExtraTurnTurnMax` = **4** nước (kể cả nước đầu); tới 4 là chuyển lượt, bộ đếm bỏ.
- Khiên: lượt thêm giữ khiên như mục 11.
- Hiển thị: giữa bàn "Còn N lượt (Ăn 4+ · +1)" / "(Combo lớn +2)"; banner "Còn N lượt: đổi chỗ 2 viên", lượt đối thủ "Đối thủ còn N lượt...".

Đo bot tham lam hai bên, 60 trận, tuning hiện tại (khiên mục 15):

| | Nước thêm lượt | Nước / lượt | Lượt dài nhất | Lượt 3+ nước | Nước / trận | Bên đi trước thắng |
|---|---|---|---|---|---|---|
| Luật cũ (mục 11) | 28% | 1,38 | 2 | 0% | 102 | 60% |
| Cộng dồn, trần 2, không giới hạn | 49% | 1,96 | 11 | 23% | 36 | 53% |
| **Cộng dồn, trần 2, tối đa 4 (chốt)** | 41% | 1,68 | 4 | 21% | 65 | 60% |

Map 1 sau khi bật (40 trận mỗi màn, ±6%): 1-1 73%, 1-2 88%, 1-3 85%, 1-4 78%, 1-5 75%, 1-6 78% (mục tiêu 85%); trùm 48% (mục tiêu 35%). Màn thường khó hơn mục tiêu, trùm dễ hơn: cần chỉnh chỉ số quái.

Code: `SlotFiveTuning` (`sfExtraTurnStack`, `sfExtraTurnBigGain`, `sfExtraTurnBigCascades`, `sfExtraTurnTurnMax`), `Match3Battle.MakeMove` bước 7, `Match3Move.ExtraGain / ByBig / ExtraTurnsLeft`, `BattleState.ExtraTurnsLeft`, view `SlotFiveGame.OnResolveStarted` + banner. Test `Match3ExtraTurnStackTests` (6). EditMode 190/190.

## 17. Tấn công hero x2, giảm hồi máu (2026-12-04)

Art lead: "giảm chỉ số hồi máu của icon hồi máu, hiện tại hồi quá nhiều gây lật ngược tình thế được" và "tăng tấn công gốc của nhân vật lên gấp đôi".

- `ProgressionRules.heroAttackMult` (mới, `Progression.asset` = **2**): chỉ hero nhân tấn công, quái giữ `baseAttack`. Hero lv 5: tấn công 108 → 216.
- `sfBHeal` 50 → **35** (`SlotFiveTuning.asset`).
- Đo (60 trận mỗi dòng, bot gợi ý, hero lv 5; "lật ngược" = bên thắng từng kém máu ≥ 40 điểm %):

| Tấn công hero | Hồi | Thỏ Bông Sương lv 4: thắng / nước / lật ngược | Sói Đầu Đàn lv 11: thắng / nước / lật ngược |
|---|---:|---|---|
| x1 | 50 | 76% / 26 / 28% | 51% / 30 / 30% |
| x1 | 30 | 85% / 21 / 21% | 66% / 29 / 33% |
| x2 | 50 | 90% / 10 / 8% | 76% / 15 / 20% |
| **x2** | **35** | **90% / 10 / 16%** | **80% / 14 / 16%** |
| x2 | 25 | 93% / 10 / 8% | 86% / 14 / 20% |

- Ghi chú: với tấn công x2, Tinh Anh (mục tiêu 65%) đang thắng ~80%, quái thường ~90% (mục tiêu 85%): bảng level quái rừng (`LT_Map01`, Forest Level Generator) cần đo lại.
- Đo lại bảng `LT_Map01` (2026-12-04, art lead "đo lại luôn"): trần level cũ (Tinh Anh ≤ 14, Thủ Lĩnh ≤ 20, Yêu Vương ≤ 28) không đủ khó sau tấn công x2 (đo: Tinh Anh 80%, Thủ Lĩnh 66%, Yêu Vương 51%). Nới trần: Tinh Anh 9–28, Thủ Lĩnh 13–36, Yêu Vương 22–48, chạy lại **Measure + Generate**. Kết quả: Thường 93% (mục tiêu ~92), Tinh Anh 54% (55), Thủ Lĩnh 55% (54), Yêu Vương dự đoán 31% (30, chưa đo). Level mới: thường 6–12, Tinh Anh 15–27, Thủ Lĩnh 30–34, Yêu Vương 42. Báo cáo: `Docs/SlotFive/levels/forest_Map01.md`.

### 17.1 Level quái theo độ sâu và theo cấp hero, bàn xáo mỗi trận (2026-12-04)

- Art lead: quái thường bị dồn về cùng Lv 11 → chọn **"tăng dần theo độ sâu"**. `ForestGenSettings.normalLvByDepth` (bật cho `LT_Map01`, mặc định tắt cho tool): level quái thường chọn trong cửa sổ `lerp(normalLvFrom 3, normalLvTo 10, độ sâu) ± normalLvSpread 1` (gần mục tiêu nhất trong cửa sổ); quái thường không bị loại vì lệch tỉ lệ thắng nữa; `maxNormal` 4 → 5. Kết quả: đầu rừng Lv 2–5, giữa Lv 5–8, cuối Lv 9–11; quái thường thắng ~96% (mục tiêu 92, dễ hơn một chút), Tinh Anh 55.8%, Thủ Lĩnh 55.4%, Yêu Vương 31%. Sói Đầu Đàn không chạm 55% bằng level (Lv 25: 69%, Lv 26: 49% vì sang bậc Cực khó) → `M_e25` máu 0.85 → 0.94, công 1.3 → 1.69.
- Art lead: "lv của quái tăng dần theo cấp của người chơi để quái không quá yếu khi người chơi đã mạnh" → `SlotFiveGame.forestLevelFollowsHero`: quái gặp trong rừng cộng thêm `cấp hero - cấp hero tham chiếu của bảng ở bước đó` (bảng làm cho hero Lv 5), không bao giờ thấp hơn bảng.
- Art lead: "nếu cùng lv thì phải xáo layout của lv, không để cùng 1 cách sắp xếp" → mỗi trận rừng (và Chơi lại) dùng seed bàn mới (giờ hệ thống trộn bước + level); trước đây seed `sfSeed + số trận` nên trận đầu mỗi lần Play luôn cùng một bàn.
- Test: `ForestLevelAcceptanceTests` cập nhật (31 quái đã có art thật; quái thường theo độ sâu không xét dung sai, kiểm level tăng theo độ sâu). EditMode 343/343.
- Sói Đầu Đàn: chỉ số mới phải sửa cả ở `ForestLevelMenu.Spec` (test nghiệm thu so asset với bảng thiết kế); sau khi áp thật, Lv 23 thắng 55% (Lv 22: 60%, Lv 26: 37%).
- Art lead: "bỏ cơ chế giới hạn 15 lần quay, có thể quay thoải mái; tiến trình reset khi chết, có các mốc hồi sinh, tạm 0 và 50%" → `ForestRules.UnlimitedSpins` và `ForestRules.CheckpointPcts` (logic, mặc định tắt cho test cũ); game bật bằng `SlotFiveGame.forestUnlimitedSpins` (true) và `forestCheckpointPcts` ({0, 50}). Thua bất kỳ trận nào (cả Yêu Vương) thì về mốc sát dưới bước hiện tại: thua ở bước 9 (30%) → về 0, thua ở bước 22 → về bước 15 (50%). Vẫn mất 30% túi như cũ. Dòng "Lượt hôm nay" ẩn; gói mua lượt quay trong Shop giờ không còn tác dụng. Test `ForestWalkTests.UnlimitedSpins_NeverRunOut`, `Checkpoints_0And50_LossGoesBackToTheLastOne`; EditMode 345/345.
- Art lead: "chỉ số của quái tinh anh thủ lĩnh cũng cần mạnh hơn" → chọn **"khó hơn nữa"**: mục tiêu thắng Tinh Anh 55 → **40%**, Thủ Lĩnh 54 → **25%** (`LT_Map01` settings; trần level Tinh Anh 34, Thủ Lĩnh 46). 3 Thủ Lĩnh tăng máu x1.2, công x1.35 (Thần Lộc 0.57/1.15 → 0.68/1.55, Gấu 0.80/1.05 → 0.96/1.42, Nhện Chúa 0.60/1.20 → 0.72/1.62; sửa cả `ForestLevelMenu.Spec` và test M1). Kết quả: Tinh Anh 39% (Lv 26–31), Thần Lộc Lv 36 26%, Nhện Chúa Lv 46 25%. **Gấu Cổ Thụ khoá tay ở Lv 15 (56%)** ở bước 24–29, chưa mở (chờ art lead). Yêu Vương vẫn mục tiêu 30% (Lv 44) → đang dễ hơn Thủ Lĩnh.
- Art lead: "làm cả hai" → mở khoá Gấu Cổ Thụ (6 dòng khoá tay ở Lv 15) và hạ mục tiêu Yêu Vương 30 → **15%** (trần level 60). Kết quả cuối (`LT_Map01`, đo bot): Tinh Anh 39% (Ưng Lv 31, Bà Nấm Lv 28, Sói Lv 26), Thủ Lĩnh 26% (Thần Lộc Lv 36, Gấu Lv 28, Nhện Chúa Lv 46), Yêu Vương 15% (Lv 52), quái thường 96%. EditMode 345/345. Lưu ý: vài lần đổi cài đặt `LT_Map01` bằng script bị mất khi Unity nạp lại asset trước lúc lưu; giờ mọi thay đổi đều kiểm trên file sau khi lưu.

### 17.2 Rừng 100 bước, AI theo bậc, độ khó "cay cú" (2026-12-04)

Art lead: "các bước đi đến cuối không còn là 30 nữa, quá nhanh, để thành 100 ... chơi có cảm giác cay cú và muốn cày trang bị, cày chỉ số ... vượt qua map 1 đang quá dễ, lv người chơi tăng quá chậm".

- **100 bước** (`LT_Map01` `settings.steps` 100; game đặt `ForestRules.Steps` theo bảng). Mốc hồi sinh vẫn 0 và 50% (bước 0, 50).
- **Độ thông minh quái theo bậc** (`ForestGenSettings.aiByTier` bật cho `LT_Map01`): thường 0.4, Tinh Anh 0.65, Thủ Lĩnh 0.85, Yêu Vương 1.0 (thấy cả ô đặc biệt). `Encounter.FoeSkill / FoeSeesSpecials` truyền vào `FoeAi`; bảng đo và trận thật dùng cùng giá trị.
- **Tăng cấp nhanh hơn**: `forestExpPerLevel` 100 → **50** (EXP lên cấp = 50 × cấp).
- **Quái mạnh lên theo cấp nhanh hơn**: `Progression.asset` `monsterPower` 1.7, `hpGrowthPct` / `attackGrowthPct` 5.
- Mục tiêu thắng (hero tham chiếu Lv 5 → 15 theo độ sâu): quái thường **90% → 72%**, Tinh Anh **35%**, Thủ Lĩnh **20%**, Yêu Vương **8%**. Level quái thường theo độ sâu 4 → 26.
- Kết quả đo (đo đủ, cache ~1916 dòng): thường 90% → 69% (Lv 3–4 → Lv 25), Tinh Anh 35% (Lv 20–26), Thủ Lĩnh 21% (Lv 23–29), Yêu Vương 9% (Lv 36). Không cày chỉ số / trang bị thì Thủ Lĩnh và Yêu Vương gần như không qua được.
- Test nghiệm thu (`ForestLevelAcceptanceTests`) bỏ số 30 ghi cứng, dùng `settings.steps`; mục tiêu mới 90 → 70–75 / 35 / 20 / 8. EditMode 345/345.
- **Tool reset**: menu **Slot Five → Reset tiến trình chơi (về ban đầu)** (`Editor/SlotFiveResetSave.cs`): hỏi xác nhận, xoá toàn bộ PlayerPrefs (rừng, túi, cấp + EXP, điểm chỉ số, luyện tập, trang bị, vàng, kim cương, shop, trận đang chờ); đang Play thì thoát Play.
- **Hero bắt đầu từ Lv 1** (art lead "reset sao cấp vẫn là 5?" → "về cấp 1, đo lại"): `heroLevel` của `SlotFiveGame` trong `SlotFive_Match3` 5 → **1** (cấp khi chưa có save, cũng là cấp sau Reset). `LT_Map01`: hero tham chiếu **Lv 1 → 14** (ước tính một lượt 100 bước được ~5.000 EXP, 50 × cấp), quái thường theo độ sâu **Lv 1 → 24**. Đo lại đủ: thường 88% (bước 1–5, Lv 1–2) → 72% (bước 96–99, Lv 24–25), Tinh Anh 36% (Lv 17–25), Thủ Lĩnh 21% (Lv 21–26), Yêu Vương 10% (Lv 34). EditMode 345/345.
- **EXP cộng ngay** (art lead "exp khi nhận ở quà hay khi đánh quái thì phải cộng luôn vào chứ không đợi nhận ở túi"): `SlotFiveGame.forestExpInstant` (true). Ô EXP và trận thắng cộng thẳng vào hero (`ForestHero.GainExp`), lên cấp ngay, popup báo "Lên cấp! Lv X". Túi đi dạo không còn giữ EXP, nên thua chỉ mất vàng và món trong túi. Save cũ còn EXP trong túi thì cộng luôn khi mở game. Vàng, chỉ số, rương vẫn chờ NHẬN TÚI. Test `ForestWalkTests.GainExp_LevelsUpAtOnce`; EditMode 346/346.
