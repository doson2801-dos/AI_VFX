# Concept nhân vật đơn giản, phong cách casual mobile (2026-12-02)

Art lead: "gen 1 bộ concept nhân vật khác đơn giản hơn như phong cách của capybara go".
Chỉ học **phong cách chung** (khối tròn mềm, chibi đầu to, viền đều, tô phẳng 2–3 tông, ít chi tiết, màu tươi, đọc rõ ở cỡ nhỏ). Không chép nhân vật, tên, asset của Capybara Go; không dùng capybara hay con vật gặm nhấm tròn nâu giống nó.

Tất cả qua `gpt_image.mjs` (ChatGPT, không API key). `generated/` không lên git.

## Ba hướng (`generated/jobs_v1.json`, 3 ảnh generate)
| Hướng | File | Mô tả |
|---|---|---|
| A · Mèo lãng khách | `generated/dir_a_cat_wanderer.png` | Mèo tam thể tròn, nón lá sứt mép, khăn navy dài bay, áo gile kem có miếng vá, túi da, vác kiếm gỗ. Giữ chủ đề phong trần + bảng màu navy / kem của hero hiện tại. |
| B · Nữ kiếm khách giản lược | `generated/dir_b_swordgirl.png` | Bản giản lược cùng chủ đề với `hero-concept/`: tóc nâu đỏ đuôi ngựa kẹp vàng, khăn navy, áo kem cụt tay vá, thắt lưng khoá đồng + hồ lô, vác đoản đao bản rộng. |
| C · Hiệp sĩ bánh mochi | `generated/dir_c_mochi_knight.png` | Tự chọn: tinh linh bánh mochi trắng tròn, đội nồi đồng làm mũ (tua đỏ), khăn đỏ, khiên nắp vung gỗ, kiếm thìa gỗ. |

Sheet so sánh có tên + bản thu nhỏ 96 / 64 px: **`generated/compare_sheet.png`** (ghép bằng `make_sheet.py`, chạy trong `generated/`: `python3 ../make_sheet.py`; cần PIL + font DejaVu).

## Chọn hướng A để làm tiếp (đề xuất, chờ art lead)
- A đúng tinh thần casual mobile nhất: khối tròn, mặt đơn giản (mắt chấm, miệng "ω"), bóng lưng rõ nhờ nón lá + khăn; ở 64 px vẫn nhận ra.
- Vẫn nối được với chủ đề kiếm khách phong trần (nón, khăn navy, áo vá, kiếm) nên dùng chung thế giới với hero hiện tại.
- B đẹp nhưng nét mặt / tóc còn kiểu anime, nhiều chi tiết hơn hai hướng kia, ít "casual" hơn; ở 64 px chi tiết tóc và đao bị nhoè.
- C dễ thương, đọc rõ nhất ở cỡ nhỏ, nhưng lệch chủ đề kiếm khách; hợp làm pet / quái thân thiện hơn là nhân vật chính.

Sheet turnaround (trước / 3/4 / sau) + 4 biểu cảm (vui, quyết tâm, bị đánh, ngạc nhiên) cho A: `generated/dir_a_cat_sheet.png` (`generated/jobs_v2.json`, generate có `references` = ảnh A).
- Đạt: tỉ lệ, màu, nét giữ đúng bản A; mặt sau đúng (tai đảo bên, nút khăn, kiếm gỗ vắt ngang lưng, đuôi tam thể); 4 biểu cảm đọc rõ.
- Lệch: ô "trước" vẫn hơi nghiêng như 3/4, chưa thật chính diện; ở bản sau thân dưới khăn hơi lẫn. Cần thì sửa riêng ô trước bằng edit.

## Prompt
Phần phong cách dùng chung ở cả 3 prompt:
> Style: clean flat vector game art, uniform medium-thick dark brown outline, flat colours with only 2-3 tones per area (base + one soft shadow + tiny highlight), no texture, no gradients, very few details, bright cheerful saturated palette, soft rounded shapes everywhere, highly readable silhouette at small phone size. Full body, standing, slight 3/4 front view, centered, plain white background, no text, no logo.

Phần mô tả nhân vật từng hướng: xem `generated/jobs_v1.json`. Prompt sheet A: `generated/jobs_v2.json`.

## Lưu ý công cụ
- `out` tương đối trong manifest được tính theo **thư mục đang đứng khi chạy**, không phải thư mục manifest (lần 1 ảnh rơi ra `simple-char-concept/`, đã chuyển vào `generated/`). Dùng đường dẫn tuyệt đối cho `out` / `references`.
- Trường tham chiếu trong manifest là `references` (mảng), không phải `reference`.
