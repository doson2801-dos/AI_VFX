"""Kimono B v3: layers from the art lead's master demo (source/demo_v3_master.png, padded to gen/master_white.png).
8 ChatGPT "keep only X, complete the hidden part" edits (gen/jobs_layers.json) -> parts at master resolution
(character ~960 px tall). Arms are split into sleeve (upper) and forearm+hand at the sleeve hem by colour.
Writes layers/<part>.png (cropped) + layers/layers.json + gen/recompose.png (master | recompose | diff).
usage (from kimono_b/v3/): uv run --no-project --with pillow --with numpy --with scipy python -I scripts/cut.py
"""
import json
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
G = ROOT / "gen"; OUT = ROOT / "layers"; OUT.mkdir(exist_ok=True)
M = np.asarray(Image.open(G / "master_white.png").convert("RGB")).astype(float)
H, W = M.shape[:2]
yy, xx = np.mgrid[0:H, 0:W]


def rgb(n):
    return np.asarray(Image.open(G / f"{n}.png").convert("RGB").resize((W, H), Image.LANCZOS)).astype(float)


def matte(g, fill=True, lo=170, hi=248):
    wt = g.min(2)
    a = np.clip((hi - wt) / (hi - lo), 0, 1)
    solid = nd.binary_fill_holes(a > 0.5) if fill else (a > 0.5)
    inner = nd.binary_erosion(solid, iterations=2)
    a = np.where(inner, 1.0, np.where(solid, np.maximum(a, 0.6), a))
    a1 = np.clip(a, 1e-3, 1)[..., None]
    c = np.where(inner[..., None], g, np.clip((g - 255 * (1 - a1)) / a1, 0, 255))
    return c, a


def pieces(a, k, min_px, grow=0):
    m = a > 0.2
    if grow:
        m = nd.binary_dilation(m, iterations=grow)
    lab, n = nd.label(m)
    sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
    return [lab == i + 1 for i in np.argsort(-sz)[:k] if sz[i] >= min_px]


def keep(c, a, m):
    return np.dstack([c, a * m * 255]).astype(np.uint8)


P, SRC = {}, {}
for name, layer, fill in (("hair", "L_hair", False), ("face", "L_face", True), ("dao", "L_dao", True), ("body", "L_body", True)):
    c, a = matte(rgb(layer), fill)
    P[name] = keep(c, a, nd.binary_dilation(pieces(a, 1, 500)[0], iterations=2)); SRC[name] = layer
# hair: the hair-only layer is complete (also behind the face) -> hair_back; hair_front = what the master shows as
# red hair over the face (bangs, side locks), so the face / eyes stay visible exactly as in the master
F = nd.binary_dilation(P["face"][..., 3] > 128, iterations=3)
r_, g_, b_ = M[..., 0], M[..., 1], M[..., 2]
lumM = M.mean(2)
redhair = (r_ > 110) & (g_ < 0.62 * r_) & (b_ < 0.62 * r_) & ~((r_ > 190) & (g_ > 125))
hl = P["hair"][..., 3] > 128
front = F & hl & (redhair | ((lumM < 70) & nd.binary_dilation(redhair, iterations=3)))
front = nd.binary_opening(front, iterations=1)
lab_, n_ = nd.label(front)
sz_ = nd.sum(np.ones_like(lab_), lab_, range(1, n_ + 1))
front = np.isin(lab_, [i + 1 for i, v in enumerate(sz_) if v >= 150])
front = nd.binary_closing(front, iterations=2) & F
soft = np.clip(nd.gaussian_filter(front.astype(float), 0.8) * 1.5 - 0.25, 0, 1)
P["hair_front"] = np.dstack([M, soft * 255]).astype(np.uint8); SRC["hair_front"] = "master (hair over the face)"
P["hair_back"] = P.pop("hair"); SRC["hair_back"] = SRC.pop("hair")
c, a = matte(rgb("L_eyes_mouth"))
ps = sorted(pieces(a, 3, 20, grow=3), key=lambda m: (nd.center_of_mass(m)[0] > 0.5 * (np.where(a > 0.2)[0].min() + np.where(a > 0.2)[0].max()) + 5, nd.center_of_mass(m)[1]))
ps_eyes = sorted([m for m in ps if not m is max(ps, key=lambda q: nd.center_of_mass(q)[0])], key=lambda m: nd.center_of_mass(m)[1])
mouth = max(ps, key=lambda q: nd.center_of_mass(q)[0])
P["eye_open_back"], P["eye_open_front"] = [keep(c, a, m) for m in ps_eyes[:2]]
P["mouth"] = keep(c, a, mouth)
c, a = matte(rgb("L_eyes_closed"), fill=False)
ec = sorted(pieces(a, 2, 20, grow=4), key=lambda m: nd.center_of_mass(m)[1])
P["eye_closed_back"], P["eye_closed_front"] = [keep(c, a, m) for m in ec]
for k in ("eye_open_back", "eye_open_front", "mouth", "eye_closed_back", "eye_closed_front"):
    SRC[k] = "L_eyes"
# arms: screen-left = dao arm ("arm_D"), screen-right = free arm ("arm_F"); sleeve vs forearm+hand by colour
c, a = matte(rgb("L_arms"))
armD, armF = sorted(pieces(a, 2, 500), key=lambda m: nd.center_of_mass(m)[1])
cr, cg, cb = c[..., 0], c[..., 1], c[..., 2]
skin = (cr > 170) & (cg > 100) & (cr - cb > 40)
guard = (cr > cg) & (cg >= cb - 4) & (cr - cb > 22) & (c.mean(2) < 150) & (c.mean(2) > 35)
for side, arm in (("D", armD), ("F", armF)):
    arm = nd.binary_dilation(arm, iterations=2) & (a > 0.02)
    core = np.any(pieces((arm & (skin | guard)).astype(float), 4, 80), axis=0) if (arm & (skin | guard)).any() else arm & False
    core = nd.binary_fill_holes(nd.binary_closing(core, iterations=4))
    top = np.where(core)[0].min()
    sleeve = arm & ~nd.binary_dilation(core, iterations=4) & (yy < top + 12)
    sleeve = max(pieces(sleeve.astype(float), 3, 200), key=lambda m: m.sum())
    fore = arm & ~sleeve
    P[f"upperarm_{side}"] = keep(c, a, sleeve); P[f"forearm_{side}"] = keep(c, a, fore)
    SRC[f"upperarm_{side}"] = SRC[f"forearm_{side}"] = "L_arms"
c, a = matte(rgb("L_legs"))
for side, m in zip(("D", "F"), sorted(pieces(a, 2, 2000), key=lambda m: nd.center_of_mass(m)[1])):
    P[f"leg_{side}"] = keep(c, a, nd.binary_dilation(m, iterations=2)); SRC[f"leg_{side}"] = "L_legs"

ORDER = ["leg_F", "leg_D", "upperarm_F", "forearm_F", "body", "hair_back", "face", "eye_open_back", "eye_open_front",
         "eye_closed_back", "eye_closed_front", "mouth", "hair_front", "upperarm_D", "dao", "forearm_D"]
info = {}
for n in ORDER:
    im = Image.fromarray(P[n], "RGBA"); bb = im.getbbox()
    im.crop(bb).save(OUT / f"{n}.png")
    info[n] = dict(x=bb[0], y=bb[1], w=bb[2] - bb[0], h=bb[3] - bb[1], source=SRC[n])
json.dump(dict(source="gen/master_white.png (source/demo_v3_master.png + 40/30 px white pad)", canvas=[W, H],
               order_back_to_front=ORDER, parts=info), open(OUT / "layers.json", "w"), indent=1)
comp = Image.new("RGBA", (W, H), "white")
for n in ORDER:
    if "closed" in n or n.startswith("leg_"):
        continue
    comp.alpha_composite(Image.fromarray(P[n], "RGBA"))
cc = np.asarray(comp.convert("RGB")).astype(float)
fg = M.min(2) < 240
d = np.abs(cc - M).mean(2)
out = Image.new("RGB", (W * 3 + 40, H), "white")
out.paste(Image.fromarray(M.astype(np.uint8)), (0, 0)); out.paste(comp.convert("RGB"), (W + 20, 0))
hm = np.clip(d * 3, 0, 255).astype(np.uint8); out.paste(Image.fromarray(np.dstack([hm, 0 * hm, 0 * hm])), (2 * W + 40, 0))
out.save(G / "recompose.png")
print(len(info), "parts; deviation in character", round(d[fg].mean(), 1), "/255,", round((d[fg] > 40).mean() * 100, 1), "% px > 40")
for n in ORDER: print(n, info[n])
