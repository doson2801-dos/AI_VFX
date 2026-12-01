"""Draws the 7x7 match-3 board art (art lead 2026-12-01: "bớt bo ở 4 góc board, các slot đang lớn hơn icon").

usage: python make_board7.py <out dir> --icons <dir with T_SF_IconSq_*.png> [--gem 62.14] [--rim 2.25]
Writes <out>/T_SF_Board7.png (1000 x 1000, drawn for the 500 x 500 stage px Board rect, so 2 art px per stage px)
and <out>/preview.png (the board with icons dropped in every cell, at stage size x2).
Geometry follows SlotFiveLayout: BoardPad 8, pitch (500 - 16) / 7, cell centres at 2 * (8 + pitch * (i + 0.5)).
Each slot is the icons' own silhouette at GemSize grown by --rim board px (v3), so the icon covers the slot and only a thin
even edge shows; the gold frame
sits in the pad with a small corner radius; purple diamonds on the edge middles like the Drive board.
"""
import argparse
import os

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

S = 2                      # art px per stage px
BOARD = 500 * S
PAD = 8 * S
PITCH = (500 - 16) / 7 * S


def rounded_mask(size, box, r):
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).rounded_rectangle(box, r, fill=255)
    return m


def vgrad(h, top, bottom):
    t = np.linspace(0, 1, h)[:, None]
    return (np.array(top)[None, :] * (1 - t) + np.array(bottom)[None, :] * t)


def icon_shape(icons_dir):
    """Mean alpha (0-255, float) of the 6 normal gem icons: the silhouette every slot is drawn from."""
    names = ["Heal", "Shield", "Volt", "Blade", "Lucky", "Mana"]
    al = [np.array(Image.open(os.path.join(icons_dir, f"T_SF_IconSq_{n}.png")).convert("RGBA"))[..., 3].astype(np.float32)
          for n in names]
    return np.mean(al, 0)


def disk(r):
    r = max(1, int(round(r)))
    return cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * r + 1, 2 * r + 1))


def cell_masks(shape, g, cx, cy, rim, K=4):
    """Anti-aliased masks (0-1) of one slot, as art px tiles at (ox, oy).
    The icon art (shape, n x n) is placed as the game does: an g x g art px square centred at (cx, cy).
    outer = icon silhouette (alpha > 40) grown by rim; inner = silhouette shrunk by 1 art px (slot fill under the icon)."""
    n = shape.shape[0]
    half = g / 2 + rim + 4
    ox, oy = int(np.floor(cx - half)), int(np.floor(cy - half))
    size = int(np.ceil(2 * half)) + 2
    a = K * g / n
    M = np.float32([[a, 0, K * (cx - g / 2 - ox) + 0.5 * a - 0.5],
                    [0, a, K * (cy - g / 2 - oy) + 0.5 * a - 0.5]])
    warped = cv2.warpAffine(shape, M, (size * K, size * K), flags=cv2.INTER_LINEAR, borderValue=0)
    sil = (warped > 40).astype(np.uint8) * 255
    outer = cv2.dilate(sil, disk(rim * K))
    inner = cv2.erode(sil, disk(1 * K))
    down = lambda m: cv2.resize(m.astype(np.float32) / 255, (size, size), interpolation=cv2.INTER_AREA)
    return down(inner), down(outer), (ox, oy)


def build(gem, shape, rim):
    img = Image.new("RGBA", (BOARD, BOARD), (0, 0, 0, 0))
    # panel: deep purple, lighter in the middle
    y, x = np.mgrid[0:BOARD, 0:BOARD]
    d = np.sqrt((x - BOARD / 2) ** 2 + (y - BOARD / 2) ** 2) / (BOARD / 2)
    c0, c1 = np.array([92, 32, 168]), np.array([30, 6, 62])
    k = np.clip(d, 0, 1)[..., None] ** 1.2
    panel = (c0 * (1 - k) + c1 * k).astype(np.uint8)
    frame_r = 18 * S // 2 * 2
    panel_img = Image.fromarray(np.dstack([panel, np.full((BOARD, BOARD), 255, np.uint8)]), "RGBA")
    img.paste(panel_img, (0, 0), rounded_mask((BOARD, BOARD), (0, 0, BOARD - 1, BOARD - 1), frame_r))

    # slots. 2026-12-01 v3 ("các ô slot vẫn chưa có hình đúng với icon"): the slot is the icon's own silhouette
    # (mean alpha of the 6 T_SF_IconSq_* > 40, placed exactly where the game puts a GemSize icon) grown by `rim`
    # board px with a round brush, so a thin even border shows on all 4 sides and the corners follow the icon's.
    # The old rounded rect (gem + 1, r 11) was 0.5 px off the icon at the top but 2-2.5 px at the sides / corners.
    for j in range(7):
        for i in range(7):
            cx = PAD + PITCH * (i + 0.5)
            cy = PAD + PITCH * (j + 0.5)
            inner, outer, (ox, oy) = cell_masks(shape, gem * S, cx, cy, rim * S)
            h, w = outer.shape
            # glow behind the slot
            gm = Image.fromarray((outer * 70).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(4))
            glow = Image.new("RGBA", (w, h), (170, 90, 255, 0))
            glow.putalpha(gm)
            img.alpha_composite(glow, (ox, oy))
            # border: lavender, lighter on top
            bord = vgrad(h, (236, 214, 255), (150, 92, 220))[:, None, :].repeat(w, 1)
            # inside (seen only while a cell is empty): dark purple, a soft glow at the bottom
            yy, xx = np.mgrid[0:h, 0:w]
            gl = np.exp(-(((xx - w / 2) / (w * 0.45)) ** 2 + ((yy - h * 0.95) / (h * 0.35)) ** 2))[..., None]
            base = vgrad(h, (34, 8, 72), (50, 14, 104))[:, None, :].repeat(w, 1)
            inside = np.clip(base + gl * np.array([90, 40, 150]), 0, 255)
            col = bord * (1 - inner[..., None]) + inside * inner[..., None]
            tile = Image.fromarray(np.dstack([col, outer * 255]).round().astype(np.uint8), "RGBA")
            img.alpha_composite(tile, (ox, oy))

    # gold frame in the pad: 7 stage px band, small radius, bevel (light top-left, dark bottom-right)
    band = 7 * S
    gold = Image.new("RGBA", (BOARD, BOARD), (0, 0, 0, 0))
    g = vgrad(BOARD, (255, 236, 150), (214, 132, 20)).astype(np.uint8)
    gold_full = Image.fromarray(np.dstack([np.repeat(g[:, None, :], BOARD, 1), np.full((BOARD, BOARD), 255, np.uint8)]), "RGBA")
    ring = Image.new("L", (BOARD, BOARD), 0)
    dr = ImageDraw.Draw(ring)
    dr.rounded_rectangle((0, 0, BOARD - 1, BOARD - 1), frame_r, fill=255)
    dr.rounded_rectangle((band, band, BOARD - 1 - band, BOARD - 1 - band), max(2, frame_r - band), fill=0)
    gold.paste(gold_full, (0, 0), ring)
    # thin dark line inside and a light line in the middle of the band
    lines = ImageDraw.Draw(gold)
    lines.rounded_rectangle((band, band, BOARD - 1 - band, BOARD - 1 - band), max(2, frame_r - band), outline=(90, 40, 0, 255), width=2)
    lines.rounded_rectangle((band // 2, band // 2, BOARD - 1 - band // 2, BOARD - 1 - band // 2), frame_r - band // 2,
                            outline=(255, 250, 220, 160), width=2)
    lines.rounded_rectangle((0, 0, BOARD - 1, BOARD - 1), frame_r, outline=(120, 60, 0, 255), width=2)
    img.alpha_composite(gold)

    # purple diamonds in gold settings on the edge middles
    for cx, cy in ((BOARD / 2, band / 2), (BOARD / 2, BOARD - band / 2), (band / 2, BOARD / 2), (BOARD - band / 2, BOARD / 2)):
        for rr, col in ((15 * S, (255, 214, 90, 255)), (11 * S, (150, 70, 20, 255)), (9 * S, (178, 70, 255, 255)), (4 * S, (240, 200, 255, 255))):
            pts = [(cx, cy - rr), (cx + rr, cy), (cx, cy + rr), (cx - rr, cy)]
            ImageDraw.Draw(img).polygon(pts, fill=col)
    return img


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("out")
    ap.add_argument("--gem", type=float, default=PITCH / S - 7, help="SlotFiveLayout.GemSize in board px (pitch - 7)")
    ap.add_argument("--icons", required=True, help="dir with T_SF_IconSq_*.png: the slot shape is their silhouette")
    ap.add_argument("--rim", type=float, default=2.25, help="slot border showing around the icon, board px (x0.88 in the scene)")
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    board = build(a.gem, icon_shape(a.icons), a.rim)
    board.save(os.path.join(a.out, "T_SF_Board7.png"))
    if a.icons:
        names = ["Heal", "Shield", "Volt", "Blade", "Lucky", "Mana"]
        icons = [Image.open(os.path.join(a.icons, f"T_SF_IconSq_{n}.png")).convert("RGBA") for n in names]
        prev = Image.new("RGBA", (BOARD, BOARD), (24, 10, 40, 255))
        prev.alpha_composite(board)
        g = int(round(a.gem * S))
        for j in range(7):
            for i in range(7):
                ic = icons[(i * 3 + j * 5) % len(icons)].resize((g, g), Image.LANCZOS)
                cx = PAD + PITCH * (i + 0.5)
                cy = PAD + PITCH * (j + 0.5)
                prev.alpha_composite(ic, (int(round(cx - g / 2)), int(round(cy - g / 2))))
        prev.save(os.path.join(a.out, "preview.png"))
    print("ok", os.path.join(a.out, "T_SF_Board7.png"))


if __name__ == "__main__":
    main()
