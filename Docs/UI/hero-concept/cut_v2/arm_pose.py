"""Slightly bent arm from the straight arm (cut_v2/arm_straight.py): forearm + fist rotate about the elbow.

The elbow point is on the LEFT (art lead), so bending moves the forearm toward the right (clockwise on screen).
Works at gen scale (generated/arm_straight_rgba_hi.png), then /4 to the source pixel scale.
usage (from Docs/UI/hero-concept/):
  uv run --no-project --with pillow --with numpy --with scipy python -I cut_v2/arm_pose.py [angle_deg=15]
-> parts_v2/arm_bent_<angle>.png + generated/arm_bent_compare.png
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
ANG = float(sys.argv[1]) if len(sys.argv) > 1 else 15.0
hi = Image.open(ROOT / "generated" / "arm_straight_rgba_hi.png")
J = json.load(open(ROOT / "generated" / "arm_straight_hi.json"))
W, H = hi.size
E = (J["axis_x"], J["elbow"])
a = np.asarray(hi).copy()
yy = np.arange(H)[:, None]
OVU = 40
upper = a.copy(); upper[..., 3] = np.where(yy >= E[1] - OVU, upper[..., 3], 0)
fore = a.copy(); fore[..., 3] = np.where(yy < E[1] + J["ov"], fore[..., 3], 0)
fr = Image.fromarray(fore, "RGBA").rotate(-ANG, resample=Image.BICUBIC, center=E)   # PIL: positive = counter-clockwise
fa = np.asarray(fr)[..., 3]
# upper overlap (rows above the elbow) fills the opened wedge on the outer (left) side only up to the forearm's
# rotated bottom edge; outside the forearm silhouette it would show as a straight stub, so drop it there
xx = np.arange(W)[None, :]
t = math.radians(ANG)
y_back = E[1] + (xx - E[0]) * math.sin(-t) + (yy - E[1]) * math.cos(t)        # y in the forearm's unrotated frame
up = np.asarray(Image.fromarray(upper, "RGBA")).copy()
over = yy < E[1]
keep = (fa > 8) | (y_back > E[1] + J["ov"] - 2)
up[..., 3] = np.where(over & ~keep, 0, up[..., 3])
# inner side (right): the forearm's bottom corner pokes past the upper arm's outline below the elbow -> trim it
fr_a = np.asarray(fr).copy()
redge = np.array([np.where(r > 128)[0].max() if (r > 128).any() else W for r in a[..., 3]])[:, None]
fr_a[..., 3] = np.where((yy > E[1]) & (xx > E[0]) & (xx > redge - 16), 0, fr_a[..., 3])   # keep the upper arm's outline
fr = Image.fromarray(fr_a, "RGBA")
out = Image.fromarray(up, "RGBA"); out.alpha_composite(fr)
ys, xs = np.where(np.asarray(out)[..., 3] > 8)
k = J["k"]
x0, y0 = (xs.min() - 8) // k * k, (ys.min() - 8) // k * k
x1, y1 = (xs.max() + 9 + k) // k * k, (ys.max() + 9 + k) // k * k
crop = out.crop((x0, y0, x1, y1))
small = crop.resize((crop.width // k, crop.height // k), Image.LANCZOS)
name = f"arm_bent_{int(ANG)}"
small.save(ROOT / "parts_v2" / f"{name}.png")
print(name, small.size)

src = Image.open(ROOT / "source" / "arm_fist_raised.png").convert("RGBA")
st = Image.open(ROOT / "parts_v2" / "arm_straight.png")
S, pad, lab = 2, 20, 20
ims = [("goc (gap)", src), ("duoi thang", st), (f"gap nhe {int(ANG)} do", small)]
hh = max(i.height for _, i in ims)
sheet = Image.new("RGB", ((sum(i.width for _, i in ims) + pad * 4) * S, (hh + lab + pad * 2) * S), "white")
d = ImageDraw.Draw(sheet); x = pad
for t, im in ims:
    b = im.resize((im.width * S, im.height * S), Image.LANCZOS)
    sheet.paste(b, (x * S, (lab + pad + hh - im.height) * S), b); d.text((x * S, 8 * S), t, fill=(80, 80, 80)); x += im.width + pad
sheet.save(ROOT / "generated" / "arm_bent_compare.png")
