"""Placeholder portraits for Map 1 monsters that have no art yet (Docs/Design/slotfive-monster-levels.md 2).

One flat shape per tier (normal = circle, elite = diamond, chief = hexagon, king = star) in the tier colour, with the
monster's name in small text. Transparent 394x512 like the real portraits (T_SF_Mon_*.png).
Output: Assets/SlotFive/Art/Monsters/Map01/Placeholder/T_SF_MonPH_<id>.png

    python -I tools/slotfive_ui/monster_placeholders.py [--project .]
"""
import argparse
import math
import os

from PIL import Image, ImageDraw, ImageFont

# id, name, tier (spec 2.1 - 2.4; the 6 monsters with real art are not listed)
ROSTER = [
    ("n03_tho_bong_suong", "Thỏ Bông Sương", "N"), ("n04_oc_sen_den", "Ốc Sên Đèn", "N"),
    ("n05_chuot_hat_de", "Chuột Hạt Dẻ", "N"), ("n06_ech_la_sen", "Ếch Lá Sen", "N"),
    ("n07_buom_phan_tim", "Bướm Phấn Tím", "N"), ("n08_sau_ken_ngu", "Sâu Kén Ngủ", "N"),
    ("n11_cu_mat_ngoc", "Cú Mắt Ngọc", "N"), ("n12_nhim_gai_reu", "Nhím Gai Rêu", "N"),
    ("n13_doi_suong", "Dơi Sương", "N"), ("n14_ran_day_leo", "Rắn Dây Leo", "N"),
    ("n15_goc_cay_biet_di", "Gốc Cây Biết Đi", "N"), ("n16_cao_lua_ma", "Cáo Lửa Ma", "N"),
    ("n18_nhen_to_bac", "Nhện Tơ Bạc", "N"), ("n19_qua_bong", "Quạ Bóng", "N"),
    ("n20_bo_canh_cung_da", "Bọ Cánh Cứng Đá", "N"), ("n21_hoa_an_thit", "Hoa Ăn Thịt", "N"),
    ("n22_hon_den_long", "Hồn Đèn Lồng", "N"), ("n23_lon_rung_reu", "Lợn Rừng Rêu", "N"),
    ("n24_ma_suong_ao_choang", "Ma Sương Áo Choàng", "N"),
    ("e25_soi_dau_dan_suong", "Sói Đầu Đàn Sương", "E"), ("e26_ba_nam_co_thu", "Bà Nấm Cổ Thụ", "E"),
    ("e27_ung_gio_bac", "Ưng Gió Bạc", "E"),
    ("b29_gau_co_thu", "Gấu Cổ Thụ", "C"), ("b30_nhen_chua_to_suong", "Nhện Chúa Tơ Sương", "C"),
    ("y31_hac_moc_yeu_vuong", "Hắc Mộc Yêu Vương", "K"),
]
COLOR = {"N": (92, 170, 120), "E": (160, 96, 220), "C": (220, 80, 80), "K": (235, 185, 60)}
W, H = 394, 512


def shape(tier, cx, cy, r):
    if tier == "N":
        return None
    n, rot, inner = {"E": (4, 0, None), "C": (6, math.pi / 6, None), "K": (5, -math.pi / 2, 0.5)}[tier]
    pts = []
    steps = n * 2 if inner else n
    for i in range(steps):
        a = rot + i * 2 * math.pi / steps
        rr = r * (inner if inner and i % 2 else 1)
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    return pts


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--project", default=".")
    a = ap.parse_args()
    out = os.path.join(a.project, "Assets/SlotFive/Art/Monsters/Map01/Placeholder")
    os.makedirs(out, exist_ok=True)
    font = ImageFont.truetype("arialbd.ttf", 34)
    small = ImageFont.truetype("arial.ttf", 26)
    for mid, name, tier in ROSTER:
        im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        c = COLOR[tier]
        dark = tuple(int(v * 0.45) for v in c)
        cx, cy, r = W / 2, 250, 150
        pts = shape(tier, cx, cy, r)
        if pts is None:
            d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=c + (255,), outline=dark + (255,), width=8)
        else:
            d.polygon(pts, fill=c + (255,), outline=dark + (255,), width=8)
        d.text((cx, cy), mid[:3].upper(), font=font, fill=(255, 255, 255, 255), anchor="mm", stroke_width=3, stroke_fill=dark + (255,))
        # name under the shape, wrapped on two lines when long
        words, lines, cur = name.split(), [], ""
        for wd in words:
            t = (cur + " " + wd).strip()
            if d.textlength(t, font=small) > W - 20 and cur:
                lines.append(cur); cur = wd
            else:
                cur = t
        lines.append(cur)
        y = 430
        for ln in lines:
            d.text((cx, y), ln, font=small, fill=(255, 255, 255, 255), anchor="mm", stroke_width=3, stroke_fill=(20, 10, 30, 255))
            y += 32
        im.save(os.path.join(out, f"T_SF_MonPH_{mid}.png"))
    print(f"{len(ROSTER)} placeholders -> {out}")


if __name__ == "__main__":
    main()
