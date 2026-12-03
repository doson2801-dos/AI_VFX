"""Final parts: every arm / leg in 2 segments (+ hand), split like the first parts sheet, shapes = the concept.

Reads cut/full/*.png (concept canvas, already completed under overlaps), splits the trousers at the knee and joins the
lower trouser with the wrap + boot, then writes
  cut/final/<part>.png   concept-canvas RGBA (exact setup position, used by rig.py / the PSD)
  parts/<part>.png       cropped RGBA, one file per part (for Spine / any rig tool)
  parts/parts.json       each part's crop box on the concept (x, y, w, h) + draw order
  generated/parts_sheet_v2.png   exploded sheet with names (like the first parts sheet)
usage (from Docs/UI/hero-concept/): uv run --no-project --with pillow --with numpy --with scipy python -I cut/finalize.py
"""
import json
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
META = json.load(open(HERE / "parts.json"))
W, H = META["size"]

# knee line per leg: y at the leg's left / right side (concept px)
KNEE = {"L": ((140, 1415), (365, 1425)), "R": ((365, 1440), (640, 1430))}
OVER_UP, OVER_DOWN = 28, 14   # thigh runs this far below the knee; shin starts this far above it


def load(n):
    return np.asarray(Image.open(HERE / "full" / f"{n}.png")).astype(float)


def knee_y(side):
    (xa, ya), (xb, yb) = KNEE[side]
    xs = np.arange(W)
    return np.interp(xs, [xa, xb], [ya, yb])[None, :]


def ramp(d, width):
    return np.clip(d / width, 0, 1)


out = {}
for side in "LR":
    leg = HERE / "full" / f"leg_{side}.png"                     # cleaned whole leg (trouser + wrap + boot)
    t = load(f"leg_{side}") if leg.exists() else load(f"thigh_{side}")
    yy = np.arange(H)[:, None]
    k = knee_y(side)
    up = t.copy(); up[..., 3] *= ramp((k + OVER_UP) - yy, 6)          # upper: soft-ends just below the knee
    lo = t.copy(); lo[..., 3] *= ramp(yy - (k - OVER_DOWN), 6)        # lower: starts just above the knee
    shin = Image.new("RGBA", (W, H)) if leg.exists() else Image.fromarray(load(f"shin_boot_{side}").astype(np.uint8), "RGBA")
    shin.alpha_composite(Image.fromarray(lo.astype(np.uint8), "RGBA"))  # trouser cuff over the wrap
    out[f"thigh_{side}"] = Image.fromarray(up.astype(np.uint8), "RGBA")
    out[f"shin_{side}"] = shin

order = []
for n in META["order_front_to_back"]:
    if n.startswith("thigh_") or n.startswith("shin_boot_"):
        continue
    if n == "hem_R":
        order += ["hem_L", "hem_R"] if "hem_L" not in order else ["hem_R"]
        order += ["shin_L", "shin_R", "thigh_L", "thigh_R"]
        continue
    if n == "hem_L":
        continue
    if n in ("eye_L", "eye_R"):
        order += [f"eye_open_{n[-1]}", f"eye_closed_{n[-1]}"]
        continue
    order.append(n)
for n in order:
    if n not in out:
        out[n] = Image.open(HERE / "full" / f"{n}.png")

(HERE / "final").mkdir(exist_ok=True)
(ROOT / "parts").mkdir(exist_ok=True)
info = {}
for n in order:
    im = out[n]
    a = np.asarray(im)[..., 3]
    im = Image.fromarray(np.dstack([np.asarray(im)[..., :3], np.where(a < 8, 0, a)]).astype(np.uint8), "RGBA")
    im.save(HERE / "final" / f"{n}.png")
    bb = im.getbbox()
    im.crop(bb).save(ROOT / "parts" / f"{n}.png")
    info[n] = dict(x=bb[0], y=bb[1], w=bb[2] - bb[0], h=bb[3] - bb[1])
json.dump(dict(source="generated/hero_wanderer_b4_final.png", canvas=[W, H], order_front_to_back=order, parts=info),
          open(ROOT / "parts" / "parts.json", "w"), indent=1)

# exploded sheet (back parts first, like the first parts sheet: head group, body, arms, legs, weapon)
groups = [["hair", "ponytail", "head", "eye_open_L", "eye_open_R", "eye_closed_L", "eye_closed_R"],
          ["scarf_neck", "scarf_tail", "torso", "belt_gourd", "hem_L", "hem_R"],
          ["upperarm_R", "forearm_R", "hand_R", "upperarm_L", "forearm_L", "fist_L"],
          ["thigh_L", "shin_L", "thigh_R", "shin_R", "weapon"]]
assert sorted(sum(groups, [])) == sorted(order), set(order) ^ set(sum(groups, []))
gap, lab = 30, 22
rows = []
for g in groups:
    ims = [Image.open(ROOT / "parts" / f"{n}.png") for n in g]
    rw = sum(i.width for i in ims) + gap * (len(ims) + 1); rh = max(i.height for i in ims) + lab + 2 * gap
    r = Image.new("RGB", (rw, rh), "white"); d = ImageDraw.Draw(r); x = gap
    for n, i in zip(g, ims):
        r.paste(i, (x, gap), i); d.text((x, gap + max(j.height for j in ims) + 6), n, fill=(90, 90, 90)); x += i.width + gap
    rows.append(r)
sheet = Image.new("RGB", (max(r.width for r in rows), sum(r.height for r in rows)), "white"); y = 0
for r in rows:
    sheet.paste(r, (0, y)); y += r.height
sheet.save(ROOT / "generated" / "parts_sheet_v2.png")
print(len(order), "parts:", order)
