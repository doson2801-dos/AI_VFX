"""Raised fist arm (source/arm_fist_raised.png) -> straight arm, plus 3 rig segments for Spine.

ChatGPT redrew the arm straight (generated/arm_straight_gen.png, edit of generated/arm_fist_white.png = source x4 on white).
This script: white -> alpha, back to the source scale (/4), cut upper arm / forearm (bracer) / fist with overlaps,
pivots (shoulder, elbow, wrist) in parts_v2/arm_straight.json, and the before/after sheet.
usage (from Docs/UI/hero-concept/):
  uv run --no-project --with pillow --with numpy --with scipy python -I cut_v2/arm_straight.py
"""
import json
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
GEN = ROOT / "generated" / "arm_straight_v4_fit.png"  # v4: elbow on the left, subtle (arm_straight_v4_gen.png, rows refit so the elbow sits at y 855)
SRC = ROOT / "source" / "arm_fist_raised.png"
OUT = ROOT / "parts_v2"
K = 4                      # gen px per source px
# cut lines in gen px (y): wrist = bracer top, elbow = between wrap bands, shoulder = bottom cuff
WRIST, ELBOW, SHOULDER = 425, 855, 1300
OV = 24                    # overlap each side of a joint (gen px), hidden under the front segment

g = np.asarray(Image.open(GEN).convert("RGB")).astype(float)
H, W = g.shape[:2]
white = g.min(2)
bg_seed = white > 238
lab, _ = nd.label(bg_seed)
border = set(np.unique(np.r_[lab[0], lab[-1], lab[:, 0], lab[:, -1]])) - {0}
bg = np.isin(lab, list(border))
# soft edge: pixels next to the background get alpha from their whiteness
near = nd.binary_dilation(bg, iterations=3) & ~bg
alpha = np.where(bg, 0.0, 255.0)
alpha[near] = np.clip((250 - white[near]) / (250 - 150), 0, 1) * 255
alpha = nd.binary_fill_holes(alpha > 0) * alpha + (nd.binary_fill_holes(alpha > 0) & (alpha == 0)) * 255
# un-premultiply white from the soft edge
a1 = np.clip(alpha / 255, 1e-3, 1)[..., None]
rgb = np.clip((g - 255 * (1 - a1)) / a1, 0, 255)
rgb[alpha < 255] = np.where(alpha[alpha < 255, None] > 0, rgb[alpha < 255], 0)
full = np.dstack([rgb, alpha]).astype(np.uint8)

ys, xs = np.where(alpha > 8)
x0, y0, x1, y1 = xs.min() - 8, ys.min() - 8, xs.max() + 9, ys.max() + 9
x0 -= x0 % K; y0 -= y0 % K; x1 += -x1 % K; y1 += -y1 % K
AXIS_X = int(np.median([np.mean(np.where(alpha[y] > 128)[0]) for y in range(WRIST, SHOULDER, 10)]))


def small(arr):
    im = Image.fromarray(arr[y0:y1, x0:x1], "RGBA")
    return im.resize((im.width // K, im.height // K), Image.LANCZOS)


def band(top, bot):
    """keep rows [top, bot) with a hard cut (overlaps are hidden under the front segment)"""
    a = full.copy()
    yy = np.arange(H)[:, None]
    a[..., 3] = np.where((yy >= top) & (yy < bot), a[..., 3], 0)
    return a


segs = {  # name: (rows, pivot y in gen px). front-to-back order = fist? no: forearm cuff covers the wrist
    "arm_straight_upper": ((ELBOW - OV, H), SHOULDER - 20),
    "arm_straight_fore": ((WRIST - 4, ELBOW + OV), ELBOW),
    "arm_straight_fist": ((0, WRIST + OV), WRIST),
}
OUT.mkdir(exist_ok=True)
whole = small(full)
Image.fromarray(full, "RGBA").save(ROOT / "generated" / "arm_straight_rgba_hi.png")   # gen-scale RGBA, used by arm_pose.py
json.dump({"wrist": WRIST, "elbow": ELBOW, "shoulder": SHOULDER - 20, "axis_x": AXIS_X, "ov": OV, "k": K}, open(ROOT / "generated" / "arm_straight_hi.json", "w"))
whole.save(OUT / "arm_straight.png")
info = {"source": "generated/arm_straight_v4_gen.png, refit -> arm_straight_v4_fit.png (ChatGPT edit of source/arm_fist_raised.png)",
        "canvas": list(whole.size), "scale_note": "same pixel scale as source/arm_fist_raised.png",
        "draw_order_front_to_back": ["arm_straight_fore", "arm_straight_fist", "arm_straight_upper"],
        "pivots_canvas_px": {"shoulder": [(AXIS_X - x0) / K, (SHOULDER - 20 - y0) / K],
                             "elbow": [(AXIS_X - x0) / K, (ELBOW - y0) / K],
                             "wrist": [(AXIS_X - x0) / K, (WRIST - y0) / K]},
        "parts": {}}
for n, ((t, b), _) in segs.items():
    im = small(band(t, b))
    bb = im.getbbox()
    im.crop(bb).save(OUT / f"{n}.png")
    info["parts"][n] = dict(x=bb[0], y=bb[1], w=bb[2] - bb[0], h=bb[3] - bb[1])
json.dump(info, open(OUT / "arm_straight.json", "w"), indent=1)

# recompose check (fore over fist over upper) vs whole
comp = Image.new("RGBA", whole.size)
for n in reversed(info["draw_order_front_to_back"]):
    p = info["parts"][n]
    comp.alpha_composite(Image.open(OUT / f"{n}.png"), (p["x"], p["y"]))
d = np.abs(np.asarray(comp).astype(int) - np.asarray(whole).astype(int)).mean()
print("canvas", whole.size, "parts", info["parts"], "recompose diff", round(d, 3))

# before / after sheet (x2 nearest-free lanczos for readability)
src = Image.open(SRC).convert("RGBA")
S = 2
cells = [("truoc (gap)", src), ("sau (duoi thang)", whole), ("3 doan rig", None)]
seg_ims = [(n, Image.open(OUT / f"{n}.png")) for n in ["arm_straight_fist", "arm_straight_fore", "arm_straight_upper"]]
seg_w = sum(i.width for _, i in seg_ims) + 20 * 2
hh = max(src.height, whole.height, sum(i.height for _, i in seg_ims) + 40)
pad, lab_h = 20, 18
cw = [src.width, whole.width, seg_w]
sheet = Image.new("RGB", ((sum(cw) + pad * 4) * S, (hh + lab_h + pad * 2) * S), "white")
dr = ImageDraw.Draw(sheet)
x = pad
for (t, im), w in zip(cells, cw):
    dr.text((x * S, 6 * S), t, fill=(80, 80, 80))
    if im is not None:
        big = im.resize((im.width * S, im.height * S), Image.LANCZOS)
        sheet.paste(big, (x * S, (lab_h + pad + hh - im.height) * S), big)
        if im is whole:
            for k, (px, py) in info["pivots_canvas_px"].items():
                cx, cy = (x + px) * S, (lab_h + pad + hh - im.height + py) * S
                dr.ellipse([cx - 5, cy - 5, cx + 5, cy + 5], outline=(220, 30, 30), width=2)
                dr.text((cx + 10, cy - 6), k, fill=(220, 30, 30))
    else:
        sx = x
        for n, sim in seg_ims:
            big = sim.resize((sim.width * S, sim.height * S), Image.LANCZOS)
            sheet.paste(big, (sx * S, (lab_h + pad) * S), big)
            sx += sim.width + 20
    x += w + pad
sheet.save(ROOT / "generated" / "arm_straight_compare.png")
print("saved", ROOT / "generated" / "arm_straight_compare.png", sheet.size)
