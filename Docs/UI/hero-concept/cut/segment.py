"""Cut the approved concept (hero_wanderer_b4_final) into rig parts.

Every opaque pixel goes to the first part (front -> back) whose polygon contains it and whose colour test passes.
usage (from Docs/UI/hero-concept/):
  uv run --no-project --with pillow --with numpy --with scipy python -I cut/segment.py
outputs: cut/seg_overlay.png (colour map), cut/visible/<part>.png (full-canvas RGBA, visible pixels only), cut/parts.json
"""
import json
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
SRC = HERE.parent / "generated" / "hero_wanderer_b4_final.png"

rgb = np.asarray(Image.open(SRC).convert("RGB")).astype(int)
H, W = rgb.shape[:2]
R, G, B = rgb[..., 0], rgb[..., 1], rgb[..., 2]
mx, mn = rgb.max(2), rgb.min(2)

# opaque = not the white background connected to the border
near = (mn >= 236) & ((mx - mn) < 16)
lab, _ = nd.label(near)
edge = set(np.unique(np.r_[lab[0], lab[-1], lab[:, 0], lab[:, -1]])) - {0}
alpha = ~np.isin(lab, list(edge))
# enclosed white gaps (between arm and body etc.) are background too; small ones (eye whites, teeth, glints) stay
hole_lab, n = nd.label(near & alpha)
sizes = nd.sum(np.ones_like(hole_lab), hole_lab, index=np.arange(1, n + 1))
cy = nd.center_of_mass(np.ones_like(hole_lab), hole_lab, index=np.arange(1, n + 1))
gap_ids = [i + 1 for i in range(n) if sizes[i] > 600 and cy[i][0] > 820]   # face whites (eyes, teeth) stay
big = np.isin(hole_lab, gap_ids)
alpha &= ~big
alpha = nd.binary_erosion(alpha, iterations=1)

Rf, Gf, Bf = R + 1e-3, G + 1e-3, B + 1e-3
red = (R > 110) & (Gf / Rf < 0.545) & (Bf / Gf > 0.72)       # hair (skin shadows are greener / yellower)
# dark outline pixels go to whichever of hair / non-hair colour is nearer
skin_like = (R > 180) & ~red & alpha & (mn < 230)
_, (iy, ix) = nd.distance_transform_edt(~(red | skin_like), return_indices=True)
hair_c = red | ((mx < 120) & red[iy, ix])               # hair
navy = (B >= R) & (B > G - 5) & (mx < 150)                   # scarf / trousers / inner robe
blade = (B > R + 8) & (B > 150)                              # lavender steel
dark = mx < 90
tan = (R > 140) & (G > 110) & (R - B > 35) & (B < 190)
tan_c = nd.binary_dilation(tan, iterations=3)
cloth = (G > 160) & (R > 190) & (R - B > 30)                  # cream jacket cloth (skin is redder / darker green)
cloth_c = nd.binary_dilation(cloth, iterations=3)
skin = (R > 200) & (G > 130) & (B > 90) & (R - B > 45) & (mn < 235)
not_skin = ~nd.binary_erosion(skin, iterations=1)
tear_skin = (R - G > 70) & (R > 200) & (G > 115)               # orange skin seen through the trouser tears
navy_d = nd.binary_dilation(navy, iterations=2)
yy, xx = np.mgrid[0:H, 0:W]
teeth = (xx > 315) & (xx < 435) & (yy > 685) & (yy < 750)
grey = ((mx - mn < 45) & (mn > 105) & (B >= R - 5) | (B > R + 10) & (mx > 115)) & ~teeth   # steel incl. its shade
steel = nd.binary_dilation(grey | blade, iterations=2) & ~teeth


def poly(pts):
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).polygon(pts, fill=1)
    return np.asarray(m).astype(bool)


ALL = np.ones((H, W), bool)
# name, polygon, colour test  (front -> back)
PARTS = [
    ("hem_R", [(400, 1232), (495, 1232), (495, 1338), (400, 1338)], cloth_c | navy_d),   # flap + its sewn patch
    ("hand_R", [(125, 800), (150, 770), (205, 763), (228, 785), (240, 830), (222, 868), (170, 880), (128, 862)], ALL),
    ("forearm_R", [(112, 850), (170, 862), (225, 850), (240, 900), (222, 958), (160, 968), (118, 925)], ALL),
    ("upperarm_R", [(140, 940), (230, 878), (305, 880), (335, 935), (300, 1005), (265, 1045), (195, 1050), (148, 1000)], ~navy),
    ("ponytail", [(505, 90), (560, 0), (790, 15), (770, 230), (730, 330), (600, 325), (545, 255), (540, 170)], ALL),
    ("hair", [(0, 0), (894, 0), (894, 700), (700, 705), (600, 765), (470, 795), (380, 805), (300, 775), (240, 720),
              (150, 725), (0, 705)], hair_c & ~steel),
    ("eye_L", [(240, 585), (325, 585), (325, 680), (240, 680)], not_skin),
    ("eye_R", [(355, 520), (510, 520), (510, 665), (355, 665)], not_skin),
    ("head", [(0, 0), (894, 0), (894, 700), (700, 705), (600, 765), (470, 795), (380, 805), (300, 775), (240, 720),
              (150, 725), (0, 705)], ~steel & ~navy),
    ("scarf_neck", [(285, 800), (330, 745), (450, 775), (560, 745), (615, 770), (625, 830), (585, 885), (500, 905),
                    (420, 910), (340, 895), (285, 855)], navy_d & ~steel),
    ("weapon", [(0, 780), (280, 730), (560, 700), (890, 600), (900, 600), (900, 775), (600, 795), (320, 835), (220, 885),
                (120, 895), (0, 915)], ~navy),
    ("fist_L", [(580, 1185), (700, 1175), (700, 1270), (665, 1305), (600, 1305), (572, 1250)], ALL),
    ("forearm_L", [(565, 1040), (650, 1028), (695, 1080), (700, 1185), (600, 1200), (578, 1120)], ALL),
    ("belt_gourd", [(228, 1048), (500, 1038), (512, 1085), (500, 1110), (530, 1112), (560, 1150), (578, 1220), (565, 1280),
                    (520, 1300), (470, 1290), (452, 1240), (448, 1135), (240, 1158)], ~(cloth & (B > 110))),
    ("torso", [(240, 870), (330, 855), (420, 865), (500, 855), (562, 875), (545, 960), (522, 1050), (500, 1062), (238, 1062),
               (222, 1010), (258, 960)], ALL),
    ("upperarm_L", [(505, 870), (565, 865), (605, 935), (670, 995), (665, 1052), (600, 1062), (560, 1052), (528, 1012),
                    (505, 960)], ALL),
    ("hem_L", [(135, 1140), (330, 1140), (345, 1300), (330, 1370), (300, 1450), (185, 1450), (130, 1400)], cloth_c & ~navy & ~tear_skin),
    ("hem_R", [(375, 1140), (455, 1135), (565, 1290), (625, 1400), (560, 1395), (455, 1455), (415, 1455), (378, 1300)], cloth_c & ~navy & ~tear_skin),
    ("thigh_L", [(130, 1140), (405, 1140), (405, 1580), (130, 1580)], ALL),
    ("thigh_R", [(405, 1140), (640, 1140), (640, 1600), (405, 1600)], ALL),
    ("shin_boot_L", [(100, 1540), (405, 1540), (405, 1760), (100, 1760)], ALL),
    ("shin_boot_R", [(405, 1540), (700, 1540), (700, 1760), (405, 1760)], ALL),
    ("scarf_tail", [(545, 740), (900, 740), (900, 1220), (690, 1220), (600, 900)], ~steel),
]

# thighs vs shins: trousers end where the navy cloth ends, so shins take the non-navy wraps / boots inside the thigh box
LEG_SPLIT = {"thigh_L": 1545, "thigh_R": 1570}

claimed = np.zeros((H, W), bool)
masks = {}
for name, pts, test in PARTS:
    m = poly(pts) & test & alpha & ~claimed
    if name in LEG_SPLIT:
        yy = np.arange(H)[:, None]
        m &= (yy < LEG_SPLIT[name] - 25) | navy_d
        m &= yy < LEG_SPLIT[name] + 15
    masks[name] = masks.get(name, np.zeros((H, W), bool)) | m
    claimed |= m
NAMES = list(dict.fromkeys(p[0] for p in PARTS[1:]))   # PARTS[0] is the hem_R patch, it must not set the layer order

# snap cuts to the drawn outlines: every closed colour area (bounded by dark lines) goes whole to the part that owns
# most of it; outline pixels go to the front-most part next to them (within 3 px)
Lum = 0.3 * R + 0.59 * G + 0.11 * B
line = (Lum < 38) & alpha
reg, nreg = nd.label(alpha & ~line)
idx = np.zeros((H, W), int)
for k, name in enumerate(NAMES, 1):
    idx[masks[name]] = k
votes = np.zeros((nreg + 1, len(NAMES) + 1), int)
np.add.at(votes, (reg.ravel(), idx.ravel()), 1)
votes[:, 0] = 0
owner = votes.argmax(1)
share = votes.max(1) / np.maximum(votes.sum(1), 1)
owner[(share < 0.8) | (votes.sum(1) > 25000)] = 0   # mixed / huge areas keep the polygon + colour assignment
owner[0] = 0
snapped = {n: np.zeros((H, W), bool) for n in NAMES}
area = owner[reg]
for k, name in enumerate(NAMES, 1):
    snapped[name] = (area == k) & (reg > 0)
taken = np.zeros((H, W), bool)
for k, name in enumerate(NAMES, 1):          # front -> back
    near_part = nd.binary_dilation(snapped[name], iterations=3)
    got = line & near_part & ~taken
    snapped[name] |= got
    taken |= got
rest = alpha & ~np.logical_or.reduce([snapped[n] for n in NAMES])   # includes the areas not snapped
for name in NAMES:                           # thick dark areas far from any region keep the first assignment
    snapped[name] |= rest & masks[name]
for name in ("eye_L", "eye_R"):              # eyes keep their colour cut (the face skin around them is one area)
    snapped[name] = masks[name]
    for other in NAMES:
        if other != name:
            snapped[other] &= ~masks[name]
wpoly = poly([(0, 780), (280, 730), (560, 700), (890, 600), (900, 600), (900, 775), (600, 795), (320, 835), (220, 885),
              (120, 895), (0, 915)])
st = steel & wpoly & ~snapped["hand_R"]
for other in NAMES:
    if other not in ("weapon", "hand_R"):
        snapped[other] &= ~st
snapped["weapon"] |= st & alpha
masks = snapped

# face: keep its main blob (face + ear); stray outline bits inside the hair go to the hair
lab_h, nh = nd.label(masks["head"])
if nh > 1:
    sz = nd.sum(np.ones_like(lab_h), lab_h, index=np.arange(1, nh + 1))
    keep = lab_h == (np.argmax(sz) + 1)
    masks["hair"] |= masks["head"] & ~keep
    masks["head"] = keep
left = alpha & ~np.logical_or.reduce([masks[n] for n in NAMES])
print("unassigned px:", int(left.sum()))

# give stray unassigned pixels to the nearest part
if left.any():
    idx = np.zeros((H, W), int)
    for k, name in enumerate(NAMES, 1):
        idx[masks[name]] = k
    _, (iy, ix) = nd.distance_transform_edt(idx == 0, return_indices=True)
    near_k = idx[iy, ix]
    for k, name in enumerate(NAMES, 1):
        masks[name] |= left & (near_k == k)

# drop small stray islands (they go to the part they touch most)
for name in NAMES:
    lab_s, ns = nd.label(masks[name])
    if ns > 1:
        sz = nd.sum(np.ones_like(lab_s), lab_s, index=np.arange(1, ns + 1))
        masks[name] = np.isin(lab_s, np.nonzero(sz >= 40)[0] + 1)

rng = np.random.default_rng(3)
over = np.zeros((H, W, 3), np.uint8) + 255
(HERE / "visible").mkdir(exist_ok=True)
meta = {}
for name in NAMES:
    m = masks[name]
    c = rng.integers(40, 230, 3)
    over[m] = (0.45 * rgb[m] + 0.55 * c).astype(np.uint8)
    a = (m * 255).astype(np.uint8)
    Image.fromarray(np.dstack([rgb.astype(np.uint8), a]), "RGBA").save(HERE / "visible" / f"{name}.png")
    ys, xs = np.nonzero(m)
    meta[name] = dict(px=int(m.sum()), bbox=[int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1])
o = Image.fromarray(over)
d = ImageDraw.Draw(o)
for name, v in meta.items():
    x0, y0, x1, y1 = v["bbox"]
    d.text(((x0 + x1) // 2 - 20, (y0 + y1) // 2), name, fill=(0, 0, 0))
o.save(HERE / "seg_overlay.png")
json.dump(dict(source=str(SRC.name), size=[W, H], order_front_to_back=NAMES, parts=meta),
          open(HERE / "parts.json", "w"), indent=1)
print({k: v["px"] for k, v in meta.items()})
