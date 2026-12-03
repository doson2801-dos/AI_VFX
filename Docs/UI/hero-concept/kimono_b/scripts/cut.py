"""Kimono swordsman B (dao) -> rig parts. Sources (all 670x1006, same frame as generated/kb_white.png = crop of
../generated/kimono_swordsman_b_dao.png): ChatGPT "keep only X, complete the hidden part" edits L_*.png.
Writes parts_full/<part>.png (canvas RGBA) + parts/<part>.png (cropped) + parts/parts.json, and generated/recompose.png.
usage (from kimono_b/): uv run --no-project --with pillow --with numpy --with scipy python -I scripts/cut.py
"""
import json
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
G = ROOT / "generated"
H, W = 1006, 670
yy, xx = np.mgrid[0:H, 0:W]


def rgb(name):
    return np.asarray(Image.open(G / name).convert("RGB")).astype(float)


def matte(g, fill=True, lo=170, hi=248):
    wt = g.min(2)
    a = np.clip((hi - wt) / (hi - lo), 0, 1)
    solid = nd.binary_fill_holes(a > 0.5) if fill else (a > 0.5)
    inner = nd.binary_erosion(solid, iterations=2)
    a = np.where(inner, 1.0, np.where(solid, np.maximum(a, 0.6), a))
    a1 = np.clip(a, 1e-3, 1)[..., None]
    c = np.where(inner[..., None], g, np.clip((g - 255 * (1 - a1)) / a1, 0, 255))
    return c, a


def biggest(mask, k=1, min_px=50):
    lab, n = nd.label(mask)
    if n == 0:
        return [mask & False] * k
    sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
    order = [i + 1 for i in np.argsort(-sz) if sz[i] >= min_px][:k]
    return [lab == i for i in order]


def part(c, a, mask, soft=0.0):
    al = a * mask
    if soft:
        al = al * np.clip(nd.gaussian_filter(mask.astype(float), soft) * 1.5 - 0.25, 0, 1)
    return np.dstack([c, al * 255]).astype(np.uint8)


P = {}
SRC = rgb("kb_white.png")
# --- head
c, a = matte(rgb("L_face_bald.png")); P["face"] = part(c, a, biggest(a > 0.3)[0])
face_m = P["face"][..., 3] > 128
c, a = matte(rgb("L_hair.png"), fill=False)
hair = biggest(a > 0.2, 1, 500)[0]
hair = nd.binary_dilation(hair, iterations=2) & (a > 0.02)
from PIL import ImageDraw as _D
_poly = Image.new("L", (W, H), 0)
_D.Draw(_poly).polygon([(536, 246), (578, 236), (628, 330), (624, 392), (584, 398), (558, 330), (538, 298)], fill=1)
tail = hair & (np.asarray(_poly) > 0)                       # small ponytail + gold tie (polygon around the tail only)
P["ponytail"] = part(c, a, tail)
P["hair_back"] = part(c, a, hair & ~tail)
# front hair = what the original shows as red hair over the bald head (+ its dark outlines)
r, g_, b = SRC[..., 0], SRC[..., 1], SRC[..., 2]
lum = SRC.mean(2)
redhair = (r > 120) & (r - g_ > 60) & (b < g_ + 25) & ~((r > 190) & (g_ > 132)) & ~((g_ > 110) & (b > 0.75 * g_))   # not ear / skin shading
fm = nd.binary_dilation(face_m, iterations=3)
front = fm & (redhair | ((lum < 80) & nd.binary_dilation(redhair, iterations=3)))
front = nd.binary_opening(front, iterations=1)
front = np.isin(nd.label(front)[0], [i for i, m in enumerate(biggest(front, 40, 120), 1)] and 0) | False
lab, n = nd.label(nd.binary_opening(fm & (redhair | ((lum < 80) & nd.binary_dilation(redhair, iterations=3))), iterations=1))
sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
front = np.isin(lab, [i + 1 for i, v in enumerate(sz) if v >= 120])
front = nd.binary_fill_holes(nd.binary_closing(front, iterations=2)) & fm
front = nd.binary_opening(front, iterations=2)
lab, n = nd.label(front)
sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
front = np.isin(lab, [i + 1 for i, v in enumerate(sz) if v >= 400])      # drop brow / ear / neck crumbs
eye_box = (yy > 205) & (yy < 280) & (xx > 290) & (xx < 470)
em_c, em_a = matte(rgb("L_eyes_mouth.png"))
front &= ~nd.binary_dilation(em_a > 0.3, iterations=2)
P["hair_front"] = np.dstack([SRC, np.clip(nd.gaussian_filter(front.astype(float), 0.7) * 1.4, 0, 1) * 255]).astype(np.uint8)
# eyes / mouth
comps = biggest(em_a > 0.2, 3, 30)
comps.sort(key=lambda m: (nd.center_of_mass(m)[0] > 280, nd.center_of_mass(m)[1]))     # eyes (upper) L->R, then mouth
P["eye_open_R"], P["eye_open_L"], P["mouth"] = [part(em_c, em_a, nd.binary_dilation(m, iterations=2)) for m in comps]
ec_c, ec_a = matte(rgb("L_eyes_closed.png"), fill=False)
comps = sorted(biggest(nd.binary_dilation(ec_a > 0.2, iterations=4), 2, 30), key=lambda m: nd.center_of_mass(m)[1])
P["eye_closed_R"], P["eye_closed_L"] = [part(ec_c, ec_a, m) for m in comps]
# --- dao
c, a = matte(rgb("L_dao.png")); P["dao"] = part(c, a, biggest(a > 0.3)[0])
# --- arms: screen-left arm = R (holds the dao), screen-right = L
c, a = matte(rgb("L_arms.png"))
armR, armL = sorted(biggest(a > 0.3, 2, 500), key=lambda m: nd.center_of_mass(m)[1])
neutral = np.ptp(c, axis=2) < 14                       # black sleeve + grey rim + outlines; skin / brown guard are not
for side, arm, hand_sel, zone in (("R", armR, xx < 236, xx < 300), ("L", armL, yy > 627, yy > 520)):
    hand = arm & hand_sel
    cr, cg, cb = c[..., 0], c[..., 1], c[..., 2]
    skin = (cr > 170) & (cg > 100) & (cr - cb > 40)
    guard = (cr > cg) & (cg >= cb - 4) & (cr - cb > 22) & (c.mean(2) < 150) & (c.mean(2) > 35)
    core = np.any(biggest(arm & (skin | guard) & ~hand & zone, 4, 120), axis=0)          # forearm skin + wrist guard (separate blobs)
    core = nd.binary_closing(core, iterations=4)
    core = nd.binary_fill_holes(nd.binary_closing(core, iterations=2))
    sleeve = arm & ~nd.binary_dilation(core, iterations=5) & ~hand
    sleeve = biggest(sleeve, 1, 500)[0]
    P[f"upperarm_{side}"] = part(c, a, sleeve)
    P[f"forearm_{side}"] = part(c, a, arm & ~sleeve & ~hand)                     # the rest of the arm
    P[f"hand_{side}"] = part(c, a, nd.binary_dilation(hand, iterations=1) & arm)
# --- body: torso above the sash bottom, pelvis = upper hakama fading out over the legs
c, a = matte(rgb("L_body.png"))
body = biggest(a > 0.3)[0]
P["torso"] = part(c, a, body & (yy < 585))
pel = body & (yy >= 560) & (yy < 760)
fade = np.clip((760 - yy) / 60.0, 0, 1)
pp = part(c, a, pel); pp[..., 3] = (pp[..., 3] * fade).astype(np.uint8); P["pelvis"] = pp
# legs: two separate trouser legs + socks + sandals, split at the knee
c, a = matte(rgb("L_legs.png"))
legR, legL = sorted(biggest(a > 0.3, 2, 2000), key=lambda m: nd.center_of_mass(m)[1])
for side, leg, ky in (("R", legR, 790), ("L", legL, 790)):
    P[f"thigh_{side}"] = part(c, a, leg & (yy < ky + 25))
    P[f"shin_{side}"] = part(c, a, leg & (yy >= ky - 10))
# --- sash tails + charm straight from the source (front-most there)
_, fg_a = matte(SRC)
fg = nd.binary_erosion(fg_a > 0.5, iterations=1)   # character silhouette (source background is white too)
white = (lum > 135) & (np.ptp(SRC, axis=2) < 40) & fg
tails = (xx > 300) & (xx < 410) & (yy > 568) & (yy < 700)
tm = np.any(biggest(tails & (white | ((lum < 90) & nd.binary_dilation(tails & white, iterations=2))), 3, 150), axis=0)
tm = nd.binary_fill_holes(nd.binary_closing(tm, iterations=2)) & tails & fg
P["sash_tail"] = np.dstack([SRC, tm * 255]).astype(np.uint8)
cbox = (xx > 426) & (xx < 500) & (yy > 528) & (yy < 780)
bright = cbox & ((lum > 75) | ((r > 120) & (g_ < 90)))
cm = biggest(nd.binary_closing(bright, iterations=2), 1, 200)[0]
cm = nd.binary_fill_holes(nd.binary_dilation(cm, iterations=2)) & cbox & fg & ~(white & (xx < 445))
P["charm"] = np.dstack([SRC, cm * 255]).astype(np.uint8)

ORDER_BACK_TO_FRONT = ["thigh_L", "shin_L", "thigh_R", "shin_R", "pelvis", "forearm_L", "upperarm_L", "hand_L",
                       "sash_tail", "torso", "charm", "ponytail", "hair_back", "face", "eye_open_L", "eye_open_R",
                       "eye_closed_L", "eye_closed_R", "mouth", "hair_front", "forearm_R", "upperarm_R", "dao", "hand_R"]
(ROOT / "parts_full").mkdir(exist_ok=True); (ROOT / "parts").mkdir(exist_ok=True)
info = {}
for n in ORDER_BACK_TO_FRONT:
    im = Image.fromarray(P[n], "RGBA")
    im.save(ROOT / "parts_full" / f"{n}.png")
    bb = im.getbbox()
    im.crop(bb).save(ROOT / "parts" / f"{n}.png")
    info[n] = dict(x=bb[0], y=bb[1], w=bb[2] - bb[0], h=bb[3] - bb[1])
json.dump(dict(source="generated/kb_white.png", canvas=[W, H], order_back_to_front=ORDER_BACK_TO_FRONT, parts=info),
          open(ROOT / "parts" / "parts.json", "w"), indent=1)
comp = Image.new("RGBA", (W, H), "white")
for n in ORDER_BACK_TO_FRONT:
    if "closed" in n:
        continue
    comp.alpha_composite(Image.open(ROOT / "parts_full" / f"{n}.png"))
d = np.abs(np.asarray(comp.convert("RGB")).astype(float) - SRC).mean()
side = Image.new("RGB", (W * 2 + 20, H), "white"); side.paste(Image.open(G / "kb_white.png").convert("RGB"), (0, 0)); side.paste(comp.convert("RGB"), (W + 20, 0))
side.save(G / "recompose.png")
print("parts:", len(info), "recompose mean diff", round(d, 2))
