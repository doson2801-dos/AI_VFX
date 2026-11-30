# Map 1 "Rừng Sương": concept quái

Art lead (2026-11-30): "dựa vào cơ chế độ khó và quái đã lập, lên concept quái cho map 1".

## Tiến trình (tạm dừng 2026-11-30)

**Đã xong cả 6 / 6** (lúc nhận lệnh tạm dừng thì việc đã hoàn tất, không còn quái dở dang):

| Quái | Tài liệu | Asset | Đã đo (100 trận) | Ảnh concept |
|---|---|---|---|---|
| Nấm Sương (`M_MistCap`) | có | có | 85% (1-1) | có |
| Đom Đóm Ma (`M_WispFly`) | có | có | 85% (1-2) | có |
| Rùa Rêu (`M_MossShell`) | có | có | 87% (1-3) | có |
| Sói Gai (`M_ThornWolf`) | có | có | 88% (1-4), 80% (1-6) | có |
| Bọ Ngựa Lá (`M_LeafMantis`) | có | có | 86% (1-5) | có |
| Trùm Thần Lộc Sương (`M_Boss_MistStag`) | có | có | 34% | có |

Còn lại (chưa làm, chờ art lead):
1. Art lead duyệt roster, tên và concept (`Docs/UI/monsters-map01/generated/contact_sheet.png`).
2. Khi chốt tuning chung (mục 6): chạy lại **Slot Five → Progression → Measure Curve and Maps** (qua MCP: `MeasurePart(100, i, 1, false)` từng điểm, `MeasurePart(100, 0, 0, true)` cho map, rồi `WriteReport()`), hạ tấn công các quái map 1 cho tới khi màn thường ~85%, trùm ~35%.
3. Làm sprite thật từ concept (cắt lại tỉ lệ dọc, tách dư ảnh của Đom Đóm thành FX "Né!").
4. Cập nhật `brief_match3.md` mục 13.4 (vẫn ghi roster mẫu cũ của `Map_01`).

Dựa trên hệ level / bậc độ khó / chỉ số ở `Docs/SlotFive/brief_match3.md` mục 13–14. Mọi đặc điểm chiến đấu dưới đây **chỉ dùng các núm đã có** của `MonsterDef` (hệ số máu, hệ số tấn công, chí mạng, chính xác, né, giáp). Kỹ năng MP và cơ chế phase của trùm **chưa có trong code**: đánh dấu *(tương lai)*.

Asset: `Assets/SlotFive/Progression/Monsters/Map01/` (6 quái), `Assets/SlotFive/Progression/Maps/Map_01.asset` (sửa lại theo roster này). Concept art: `Docs/UI/monsters-map01/generated/` (không lên git).

## 1. Chủ đề map

**Rừng Sương**: rừng cổ thụ tím sẫm, sương mù dày bò sát mặt đất, ánh sáng xuyên qua tán lá thành cột. Ban đêm nấm và đom đóm phát sáng xanh ngọc. Đây là map đầu: không đáng sợ, hơi huyền bí, kiểu "khu rừng cổ tích có chút ma mị".

- **Bảng màu**: nền tím than / tím khói (hợp với board tím và sân đá tím đang có), xanh rêu đậm cho cây, điểm nhấn **xanh ngọc phát sáng** (cùng màu icon Năng lượng) cho nấm, đom đóm, mắt quái. Vàng ấm chỉ dùng cho trùm (gạc, ấn trên trán) để trùm nổi bật như "vàng" của khung UI.
- **Hợp với art hiện tại**: game đang theo kiểu **chibi**, viền đậm, bóng bẩy, màu bão hoà (hero áo đỏ, pháp sư địch tím-đỏ-vàng, icon bo tròn có viền). Quái map 1 vẽ cùng kiểu: đầu to, mắt to, viền tối dày, cel-shading 2–3 tông, highlight trắng bóng. Đứng 3/4 quay sang trái (về phía hero), nền trong suốt, để thay vào chỗ `T_SF_HeroFoe_Clean`.
- **Ngôn ngữ hình**: quái thường tròn và mềm (dễ thương, không doạ); quái càng "dạy bài khó" càng nhiều góc nhọn (Sói Gai, Bọ Ngựa Lá); trùm to, cao, đường cong uy nghi.

## 2. Bài học của map

Mỗi quái dạy người chơi một chỉ số, để sau này khi có **trang bị** người chơi biết mình cần gì:

| Quái | Điểm mạnh | Người chơi học được | Trang bị sẽ muốn (sau này) |
|---|---|---|---|
| Nấm Sương | không có | luật cơ bản: ăn Kiếm / Sét gây sát thương, Hồi máu, Khiên | không |
| Đom Đóm Ma | né cao | đòn trượt ("Né!") → cần **chính xác** | vũ khí / nhẫn chính xác |
| Rùa Rêu | giáp | đòn bị giảm, trận dài → cần **tấn công / chí mạng** | vũ khí tấn công, chí mạng |
| Sói Gai | chí mạng cao | bị "CHÍ MẠNG" bất ngờ → cần **máu / giáp**, ăn Khiên sớm | giáp, máu |
| Bọ Ngựa Lá | chính xác cao | né của mình vô dụng → cần **giáp / máu** chứ không phải né | giáp thay vì né |
| Thần Lộc Sương (trùm) | giáp + né + chính xác | tổng hợp: thắng bằng cách ăn chuỗi lớn, không chỉ đánh thường | bộ trang bị cân bằng |

Lưu ý công thức (brief 14.1): giáp là **% giảm đều** mọi đòn, chí mạng nhân **trước** giáp, nên chí mạng không "xuyên giáp"; với giáp hiện tại, tấn công và chí mạng giúp ngang nhau. Muốn "giáp → bắt buộc chí mạng" rõ hơn thì cần một chỉ số **xuyên giáp** *(tương lai, ngoài phạm vi)*.

## 3. Roster

Số trong ngoặc là chỉ số thật khi đánh ở màn đó (tính từ `ProgressionRules`, hero lv 5 có máu 487, tấn công 108, chí mạng 5%, né 5%, chính xác 0, giáp 0).

### 3.1 Nấm Sương (`M_MistCap`)
- **Lore**: nấm nhỏ mọc nơi sương đọng lâu nhất; hút sương mà sống, thở ra bào tử phát sáng. Hiền, chỉ cáu khi bị dẫm.
- **Hình**: cao ~0,6 hero, dáng giọt nước tròn. Mũ nấm tím nhạt loang, đốm tròn xanh ngọc phát sáng, mép mũ nhỏ giọt sương. Thân trắng kem, hai chân ngắn, mắt to đen bóng, má hồng. Một làn sương mỏng quanh chân.
- **Vai trò**: quái nền, không có điểm mạnh riêng. Dạy luật cơ bản.
- **`MonsterDef`**: máu x1,0, tấn công x1,55, chí mạng 0, chính xác 0, né 0, giáp 0.
  (lv 3: máu 458, tấn công 161, chí mạng 5%, né 5%)
- **Màn**: 1-1 (lv 3).
- **Kỹ năng MP** *(tương lai)*: **Bào tử ngủ**: phủ 3 ô ngẫu nhiên bằng bào tử, ô đó không ăn được 1 lượt.

### 3.2 Đom Đóm Ma (`M_WispFly`)
- **Lore**: đom đóm bị sương nuốt mất thân, chỉ còn ánh sáng và đôi cánh mờ. Lơ lửng, chập chờn, đánh vào thì xuyên qua như đánh vào khói.
- **Hình**: nhỏ ~0,5 hero, bay lơ lửng. Thân là quả cầu sáng xanh ngọc trong mờ, bên trong có lõi trắng; 4 cánh chuồn trong suốt viền tím; đuôi là vệt sương uốn. Mắt hai chấm trắng to, miệng cười tinh nghịch. Dư ảnh 1–2 bóng mờ phía sau (gợi ý "né").
- **Vai trò**: **né cao**. Mỗi đòn của người chơi có 30% trượt hẳn (né gốc 5 + 25, chính xác của hero 0). Máu thấp bù lại.
- **`MonsterDef`**: máu x0,8, tấn công x1,35, chí mạng 0, chính xác 0, **né +25**, giáp 0.
  (lv 4: máu 374, tấn công 143, né 30%)
- **Màn**: 1-2 (lv 4).
- **Bài học**: thấy chữ "Né!" nhiều → cần chính xác. Một món +15% chính xác giảm né thực còn 15%.
- **Kỹ năng MP** *(tương lai)*: **Ảo ảnh**: trong 2 lượt tới, né thêm +30%.

### 3.3 Rùa Rêu (`M_MossShell`)
- **Lore**: rùa già ngủ dưới gốc cây cả trăm năm, rêu và đá mọc thành mai. Chậm, lì, không bỏ chạy.
- **Hình**: thấp và rộng ~0,7 hero cao, ~1,2 hero ngang. Mai là khối đá xám xanh phủ rêu xanh đậm, có vài cây nấm nhỏ và một khe nứt phát sáng xanh ngọc. Đầu tròn ló ra, mắt lim dim, mặt hơi cau. Chân to như cột đá.
- **Vai trò**: **giáp**: giáp 30 giảm 23% mọi đòn của người chơi. Trận dài hơn quái nền khoảng 1/3. Thân nhỏ hơn bù cho giáp (giữ trận không kéo quá dài, xem mục 6).
- **`MonsterDef`**: máu x0,75, tấn công x1,3, chí mạng 0, chính xác 0, né 0, **giáp 30**.
  (lv 5: máu 357, tấn công 141, giáp 30 = giảm 23%)
- **Màn**: 1-3 (lv 5).
- **Bài học**: số sát thương nhỏ hơn bình thường → cần tấn công / chí mạng; ăn chuỗi dài (Sức mạnh, Nova) có giá trị hơn ăn lẻ.
- **Kỹ năng MP** *(tương lai)*: **Rút vào mai**: 2 lượt giáp x2, nhưng không đánh.

### 3.4 Sói Gai (`M_ThornWolf`)
- **Lore**: sói mọc gai từ bụi mâm xôi gai sau khi uống nước suối sương. Rình trong sương, cắn một nhát thật đau rồi lùi lại.
- **Hình**: ~0,9 hero, dáng chồm thấp, đầu to kiểu chibi. Lông tím than, bờm và đuôi là **dây gai** xanh rêu có gai đỏ sẫm và vài quả mọng đỏ. Mắt xanh ngọc sắc, nanh trắng to. Móng vuốt vàng nhạt.
- **Vai trò**: **chí mạng cao**: 30% đòn là chí mạng (x1,5). Sát thương không đều, có nước bất ngờ mất nhiều máu.
- **`MonsterDef`**: máu x0,8, tấn công x1,25, **chí mạng +25**, chính xác 0, né 0, giáp 0.
  (lv 6: máu 389, tấn công 138, chí mạng 30%; lv 10: máu 421, tấn công 149)
- **Màn**: 1-4 (lv 6), 1-6 (lv 10, màn thường khó nhất trước trùm).
- **Bài học**: giữ máu cao, ăn Khiên trước khi đến lượt sói → cần máu / giáp.
- **Kỹ năng MP** *(tương lai)*: **Tru trong sương**: đòn kế tiếp chắc chắn chí mạng.

### 3.5 Bọ Ngựa Lá (`M_LeafMantis`)
- **Lore**: bọ ngựa giả làm chiếc lá, đứng yên cả ngày rồi chém một nhát không trượt bao giờ.
- **Hình**: cao gầy ~1 hero. Thân và cánh là lá xanh lục có gân vàng, mép lá hơi khô nâu đỏ. Hai tay lưỡi hái trong suốt như lá non, viền sáng. Đầu tam giác, mắt to xanh ngọc, mặt nghiêm. Đứng tư thế "cầu nguyện" chuẩn bị chém.
- **Vai trò**: **chính xác cao**: chính xác 20 xoá hết né 5% của hero (và cả trang bị né sau này tới +15%). Mọi đòn đều trúng.
- **`MonsterDef`**: máu x0,85, tấn công x1,35, chí mạng 0, **chính xác +20**, né 0, giáp 0.
  (lv 8: máu 430, tấn công 155, chính xác 20%)
- **Màn**: 1-5 (lv 8).
- **Bài học**: trang bị né vô dụng trước quái chính xác → cần giáp / máu. Hiện tại hero né 5% nên khác biệt còn nhỏ; vai trò này rõ dần khi có trang bị né.
- **Kỹ năng MP** *(tương lai)*: **Chém ngược**: chém xoá một hàng ngang trên bàn (viên bị xoá không tính cho ai).

### 3.6 Trùm: Thần Lộc Sương (`M_Boss_MistStag`)
- **Lore**: con hươu thần giữ rừng, gạc là cành cây cổ thụ, hơi thở là sương. Sương của rừng chính là hơi thở của nó; người muốn ra khỏi rừng phải được nó cho qua.
- **Hình**: to nhất map, ~1,6 hero (vẽ cao hơn khung hero, có thể tràn lên). Thân hươu trắng tím nhạt mờ như sương, chân và bụng tan dần thành sương bò trên đất. **Gạc to là cành cây** có lá xanh ngọc phát sáng và vài đèn lồng nấm treo. Ấn vàng hình giọt sương trên trán, mắt vàng sáng không đồng tử. Trên lưng khoác lớp rêu và dây leo như áo choàng. Hạt sáng bay quanh.
- **Vai trò**: **tổng hợp mọi bài học**: giáp 20 (giảm 17%), né 15% (5 + 10), chính xác 10 (xoá né của hero), chí mạng 10%. Máu thấp (x0,57) nhưng lv 17 (chênh +12, bậc Khó: AI 0,6, thấy viên đặc biệt), tấn công cao.
- **`MonsterDef`**: máu x0,57, tấn công x1,15, chí mạng +5, chính xác +10, né +10, giáp 20, `isBoss`.
  (lv 17: máu 344, tấn công 158, chí mạng 10%, né 15%, chính xác 10%, giáp 20)
- **Màn**: trùm (lv 17), mở khi đã thắng cả 6 màn thường.
- **Gimmick trong hệ hiện tại**: không có phase trong code; "khó" đến từ AI bậc Khó + bộ chỉ số trộn: người chơi gặp lại cả "Né!" của Đom Đóm lẫn giáp của Rùa trong một trận. Cách thắng là ăn chuỗi lớn (Sức mạnh, Nova, dây chuyền) vì mỗi đòn lẻ vừa có thể trượt vừa bị giảm.
- **Ý tưởng tương lai** *(chưa có code)*:
  - **Phase 2 "Sương dày"** (dưới 50% máu): né +15, nền trận tối lại, sương phủ mép board.
  - **Kỹ năng MP "Hơi thở sương"**: phủ sương lên 5 ô, ô có sương không thấy icon cho tới khi bị ăn hoặc nổ cạnh.
  - **Kỹ năng MP "Gạc cổ thụ"**: hồi máu bằng 10% máu tối đa và +10 giáp trong 2 lượt.
  - Gọi thêm Đom Đóm Ma (cần hệ nhiều địch, ngoài phạm vi).

## 4. Danh sách màn

Hero ở lv 5 (`mapLevel` 5), chưa có trang bị. Màn thường trong ±5 (bậc Thường, mục tiêu 85%), trùm +12 (bậc Khó, mục tiêu 35%).

| Màn | Quái | Lv | Chênh | Bậc | Mục tiêu | Ý đồ |
|---|---|---:|---:|---|---:|---|
| 1-1 | Nấm Sương | 3 | -2 | Thường | 85% | làm quen |
| 1-2 | Đom Đóm Ma | 4 | -1 | Thường | 85% | né → chính xác |
| 1-3 | Rùa Rêu | 5 | 0 | Thường | 85% | giáp → tấn công |
| 1-4 | Sói Gai | 6 | +1 | Thường | 85% | chí mạng → máu / khiên |
| 1-5 | Bọ Ngựa Lá | 8 | +3 | Thường | 85% | chính xác → giáp |
| 1-6 | Sói Gai | 10 | +5 | Thường | 85% | màn thường khó nhất, chuẩn bị cho trùm |
| Trùm | Thần Lộc Sương | 17 | +12 | Khó | 35% | tổng hợp |

## 5. Kết quả đo

Đo 2026-11-30 bằng **Slot Five → Progression → Measure Curve and Maps** (gọi qua MCP: `MeasurePart` từng phần rồi `WriteReport`), 100 trận mỗi dòng, seed 1..100, bot người chơi đi nước gợi ý, hero lv 5 **chưa có trang bị**, tuning chung **giữ nguyên** (`SlotFiveTuning.asset`: hồi 50, Sét 15, Kiếm 5, `sfWMana` 12). Bảng đầy đủ: `Docs/SlotFive/levels/progression.md`, `map_Map_01.csv`.

| Màn | Quái | Lv | Chênh | Bậc | Mục tiêu | Thắng | Nước / trận | Chưa xong |
|---|---|---:|---:|---|---:|---:|---:|---:|
| 1-1 | Nấm Sương | 3 | -2 | Thường | 85% | **85%** | 79,5 | 0 |
| 1-2 | Đom Đóm Ma | 4 | -1 | Thường | 85% | **85%** | 116,0 | 0 |
| 1-3 | Rùa Rêu | 5 | 0 | Thường | 85% | **87%** | 120,7 | 0 |
| 1-4 | Sói Gai | 6 | +1 | Thường | 85% | **88%** | 66,6 | 0 |
| 1-5 | Bọ Ngựa Lá | 8 | +3 | Thường | 85% | **86%** | 77,8 | 0 |
| 1-6 | Sói Gai | 10 | +5 | Thường | 85% | **80%** | 74,0 | 0 |
| Trùm | Thần Lộc Sương | 17 | +12 | Khó | 35% | **34%** | 123,4 | 0 |

Màn thường trung bình **85,2%**, trùm **34%**. Sói Gai dùng chung một `MonsterDef` ở lv 6 và lv 10, nên 1-4 dễ hơn (88%) và 1-6 khó hơn (80%): đây là độ dốc trong bậc, có chủ ý (1-6 là màn khởi động trước trùm).

So sánh trước khi đổi (roster mẫu cũ, cùng tuning, 20 trận): Slime lv 3 / lv 5 100%, Golem lv 6 / lv 10 100%, Tiểu quỷ lv 8 95%, trùm Chúa Ogre lv 17 20%.

Dò số (bản nháp, 30–50 trận, ghi lại để lần sau khỏi dò lại):
- Quái hệ số 1 cùng level hero: thắng ~100%. Tấn công x1,5 → 80%, x2 → 68%, x2,5 → 48%.
- Rùa giáp 60 (máu x1,1, công x1,2): 52%, **322 nước / trận**. Giáp 30 (máu x1, công x1): 90% nhưng 192 nước, 2/30 trận không xong.
- Trùm giáp 20 + máu x1,1: 0% thắng, 395 nước, 3/8 không xong. Trùm máu x0,85 / công x0,85: 35% nhưng 273 nước. Máu x0,7 / công x1,2: 43%, 102 nước. Chọn **máu thấp, công cao** để trận trùm ngắn.

## 6. Ghi chú cân bằng (quan trọng)

- **Số của quái đang bù cho tuning chung.** Với tuning hiện tại (có icon Năng lượng, hồi 50), quái hệ số 1 gần như không thắng được hero (bậc Thường đo được **98,6%** thay vì 85%; bảng ở brief 13.4 đo trước khi có icon Năng lượng). Vì vậy mọi quái map 1 có tấn công x1,25–1,55. Đây là bù, không phải "quái mạnh": khi art lead chốt tuning mới (ví dụ phương án đề xuất ở brief 14.3: hồi 20, Sét 25, Kiếm 9) thì **phải đo lại và hạ tấn công của các quái này** (giữ nguyên tỉ lệ giữa chúng: Nấm cao nhất, Sói thấp nhất vì có chí mạng).
- Cách gọn hơn về lâu dài: đặt `monsterPower` trong `Progression.asset` (nhân tấn công mọi quái) thay vì nhân trong từng `MonsterDef`. Không làm ở đây vì `Progression.asset` là luật chung do phiên level-difficulty giữ; đường cong đo lại (dưới) cho thấy các bậc khác cũng lệch.
- **Giáp + hồi máu 50 = trận rất dài.** Giáp giảm sát thương nhưng hồi máu không bị giảm, nên quái giáp hồi bù gần hết. Giữ giáp của quái map 1 ≤ 30 và bù bằng máu thấp. Trận của Đom Đóm Ma và Rùa Rêu vẫn dài (~120 nước) so với quái nền (~80).
- Trận nào cũng dài (65–120 nước) vì tuning chung (brief 14.3: bot hai bên tham lam kéo ~237 nước); con số này sẽ giảm khi tune lại.
- Bot người chơi giỏi hơn người thật (luôn thấy nước tốt nhất), nên tỉ lệ thắng thật sẽ thấp hơn; chỉnh lại khi playtest.

Đường cong chung đo cùng lần (quái hệ số 1, hero lv 30, tuning hiện tại), để phiên level-difficulty xem:

| Bậc | Mục tiêu | Thắng trung bình | Thấp – cao |
|---|---:|---:|---|
| Dễ | 95% | 99,3% | 99–100% |
| Thường | 85% | 98,6% | 98–100% |
| Trung bình | 60% | 74,3% | 68–81% |
| Khó | 35% | 27,6% | 7–57% |
| Cực khó | 10% | 0% | 0% |

Bậc Khó dốc rất mạnh (+11: 57%, +20: 7%) và Cực khó 0%: khi chỉ số quái tăng theo level, hồi máu 50 của quái cũng tăng theo, nên chênh lớn là không thể thắng. Trùm map 1 ở +12 vẫn đạt 34% vì máu thấp.

## 7. Concept art

Tạo 2026-11-30 bằng ChatGPT (`tools/gpt_image.py generate --background transparent`, Linux: `GPT_IMAGE_BRIDGE=/home/sondh/Game_AI/gpt-image-skill/gpt-image/scripts/gpt_image.mjs`), mỗi quái 1 ảnh (6 lượt), ảnh tham chiếu style `ref_style_foe.png` (bản chép của `T_SF_HeroFoe_Clean.png`; chỉ lấy cách vẽ, không lấy nhân vật). Cả 6 ảnh là PNG nền trong suốt thật (36–54% pixel trong suốt). Đây là **concept**, chưa phải sprite trong game.

| Quái | Ảnh | Cỡ |
|---|---|---|
| Nấm Sương | `Docs/UI/monsters-map01/generated/mistcap.png` | 1199x1312 |
| Đom Đóm Ma | `Docs/UI/monsters-map01/generated/wispfly.png` | 1536x1024 |
| Rùa Rêu | `Docs/UI/monsters-map01/generated/mossshell.png` | 1536x1024 |
| Sói Gai | `Docs/UI/monsters-map01/generated/thornwolf.png` | 1536x1024 |
| Bọ Ngựa Lá | `Docs/UI/monsters-map01/generated/leafmantis.png` | 1052x1495 |
| Thần Lộc Sương | `Docs/UI/monsters-map01/generated/boss_miststag.png` | 1195x1316 |
| Cả bộ trên nền tím | `Docs/UI/monsters-map01/generated/contact_sheet.png` | 1200x800 |

Nhận xét khi xem:
- Cả bộ cùng style với hero / pháp sư địch (viền đậm, bóng bẩy, mắt to) và cùng bảng màu tím / rêu / xanh ngọc.
- Đom Đóm Ma có thêm vương miện lá vàng và 2 dư ảnh như prompt; Rùa Rêu có thêm râu trắng (hợp lore "rùa già"). Nấm Sương và Thần Lộc nhìn gần thẳng, chưa đúng 3/4 quay trái.
- Rùa Rêu, Sói Gai, Đom Đóm là ảnh ngang (3:2); khung nhân vật địch trong game đang là ảnh dọc, nên khi làm sprite thật cần cắt / đặt lại tỉ lệ.
- Đom Đóm có dư ảnh dính liền với thân: khi làm sprite nên tách dư ảnh ra thành FX riêng (dùng cho "Né!").

Prompt chung (đặt trước mỗi prompt riêng):

> Original chibi monster character for a mobile match-3 battle game. Match only the rendering style of the reference image (bold dark outlines, glossy cel shading with 2-3 tones, saturated colors, crisp white highlights, big expressive eyes); do not copy the reference character. Full body, 3/4 view facing left, single character centered, transparent background, no text, no frame, no ground shadow plate. Setting: a misty purple enchanted forest; palette dark violet, moss green, glowing turquoise accents.

Prompt riêng:
- **mistcap**: Subject: 'Mistcap', a small cute mushroom creature, round teardrop body. Pale lilac mottled mushroom cap with glowing turquoise round spots, little dew drops dripping from the cap rim, cream white stubby body with two short legs and tiny arms, big glossy black eyes, pink cheeks, slightly grumpy pout. A thin wisp of mist curls around its feet.
- **wispfly**: Subject: 'Wisp Fly', a small floating ghost firefly creature. Its body is a translucent glowing turquoise orb with a bright white core, four transparent dragonfly wings edged in violet, a tail made of a curling wisp of mist. Two big white dot eyes and a mischievous grin. One or two faint afterimage copies trail behind it, suggesting it is hard to hit. Hovering, no legs.
- **mossshell**: Subject: 'Mossback Tortoise', a stocky old tortoise, wide and low. Its shell is a grey-blue stone block covered in dark green moss, with a few tiny glowing mushrooms and one crack glowing turquoise. Round head poking out, sleepy half-closed eyes, slightly frowning, thick pillar-like stone legs. Looks heavy and armored but cute.
- **thornwolf**: Subject: 'Thornfang Wolf', a crouching chibi wolf with a big head. Dark violet fur; its mane and tail are made of moss-green bramble vines with dark red thorns and a few red berries. Sharp turquoise eyes, big white fangs, pale gold claws, ready to pounce, fierce but still chibi-cute.
- **leafmantis**: Subject: 'Leafblade Mantis', a tall slim praying mantis disguised as leaves. Body and wings are bright leaf-green leaves with golden veins, leaf edges slightly dried reddish-brown. Two scythe arms shaped like translucent young leaves with glowing edges, raised in a ready-to-strike prayer pose. Triangular head, big turquoise eyes, serious focused expression.
- **boss_miststag**: Subject: boss monster 'Mist Stag', the ancient guardian deer spirit of the misty forest, larger and more majestic than normal monsters but still chibi-proportioned. Pale lilac-white translucent body; its legs and belly dissolve into mist curling on the ground. Huge antlers are ancient tree branches with glowing turquoise leaves and small hanging mushroom lanterns. A golden dewdrop-shaped sigil on its forehead, glowing golden pupil-less eyes. A cloak of moss and vines over its back, small light motes floating around. Calm, regal, intimidating.

## 8. Còn mở

- Art lead duyệt roster, tên và concept; chọn quái nào làm sprite thật.
- Khi chốt tuning chung: đo lại map 1 và hạ tấn công quái (mục 6).
- Kỹ năng MP, phase trùm, xuyên giáp: chưa có code (đánh dấu *tương lai* ở trên).
- `brief_match3.md` mục 13.4 vẫn mô tả roster mẫu cũ của `Map_01`; phiên level-difficulty cập nhật khi tiện.
