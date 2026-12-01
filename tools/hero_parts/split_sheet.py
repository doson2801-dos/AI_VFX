"""Split a generated parts sheet (transparent PNG) into one PNG per part.

usage (from project root):
  uv run --no-project --with pillow --with numpy --with scipy --with opencv-python-headless \
      python -I tools/hero_parts/split_sheet.py tools/hero_parts/config_m.json

The config lists, per sheet, the part names in reading order (rows top->bottom, then left->right).
Steps: alpha > threshold -> connected components; components smaller than `min_area` are merged into the
nearest big component; big components are sorted into rows (by bbox centre y) then by x and named from the list.
Each part is cropped to its bbox + 4 px margin, faint alpha (< clean_alpha) is zeroed, and saved to
<out_dir>/sheet_parts/<part>.png. A labelled contact sheet `<out_dir>/sheet_parts/_index.png` is written for review.
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

MARGIN = 4


def rows_order(boxes):
    """Sort boxes (y0, y1, x0, x1) into reading order: a box starts a new row if its centre y is below the
    current row's lowest bottom-half line."""
    idx = sorted(range(len(boxes)), key=lambda i: (boxes[i][0] + boxes[i][1]) / 2)
    rows, cur, cur_bottom = [], [], None
    for i in idx:
        cy = (boxes[i][0] + boxes[i][1]) / 2
        if cur and cy > cur_bottom:
            rows.append(cur)
            cur = []
        if not cur:
            cur_bottom = boxes[i][1]
        cur.append(i)
        cur_bottom = min(cur_bottom, boxes[i][1])
    if cur:
        rows.append(cur)
    return [i for r in rows for i in sorted(r, key=lambda i: boxes[i][2])]


def split(sheet_path, names, out_dir, threshold=32, min_area=1500, clean_alpha=12):
    rgba = np.array(Image.open(sheet_path).convert("RGBA"))
    a = rgba[..., 3]
    lab, n = ndi.label(a > threshold, structure=np.ones((3, 3)))
    areas = ndi.sum(np.ones_like(a), lab, range(1, n + 1))
    big = [i + 1 for i in range(n) if areas[i] >= min_area]
    small = [i + 1 for i in range(n) if areas[i] < min_area]
    if len(big) != len(names):
        raise SystemExit(f"{sheet_path}: {len(big)} big components but {len(names)} names; adjust min_area")
    # merge small fragments (and faint alpha pixels) into the nearest big component
    big_mask = np.isin(lab, big)
    dist, (iy, ix) = ndi.distance_transform_edt(~big_mask, return_indices=True)
    owner = lab[iy, ix]                          # nearest big label for every pixel
    for s in small:
        lab[lab == s] = np.bincount(owner[lab == s]).argmax()
    # visible pixels within 24 px of a part go to the nearest part; far / faint noise (alpha < clean_alpha) is dropped
    full = np.where((a >= clean_alpha) & (dist <= 24), owner, 0)
    boxes = []
    for b in big:
        ys, xs = np.nonzero(full == b)
        boxes.append((ys.min(), ys.max(), xs.min(), xs.max()))
    order = rows_order(boxes)
    out_dir.mkdir(parents=True, exist_ok=True)
    index = Image.fromarray(rgba).convert("RGBA")
    bg = Image.new("RGBA", index.size, (30, 30, 40, 255))
    bg.alpha_composite(index)
    draw = ImageDraw.Draw(bg)
    for name, k in zip(names, order):
        b = big[k]
        y0, y1, x0, x1 = boxes[k]
        y0, x0 = max(0, y0 - MARGIN), max(0, x0 - MARGIN)
        y1, x1 = min(a.shape[0] - 1, y1 + MARGIN), min(a.shape[1] - 1, x1 + MARGIN)
        crop = rgba[y0:y1 + 1, x0:x1 + 1].copy()
        keep = (full[y0:y1 + 1, x0:x1 + 1] == b) & (crop[..., 3] >= clean_alpha)
        crop[~keep] = 0
        Image.fromarray(crop).save(out_dir / f"{name}.png")
        draw.rectangle([x0, y0, x1, y1], outline=(255, 220, 0, 255), width=2)
        draw.text((x0 + 4, y0 + 4), name, fill=(255, 255, 0, 255))
        print(f"{name:14s} {Path(sheet_path).name} bbox x{x0}-{x1} y{y0}-{y1}")
    return bg


def main():
    cfg_path = Path(sys.argv[1])
    cfg = json.loads(cfg_path.read_text(encoding="utf-8"))
    out = Path(cfg["out_dir"]) / "sheet_parts"
    for sheet in cfg["sheets"]:
        idx = split(Path(sheet["path"]), sheet["names"], out, sheet.get("threshold", 32), sheet.get("min_area", 1500))
        idx.convert("RGB").save(out / f"_index_{Path(sheet['path']).stem}.png")


if __name__ == "__main__":
    main()
