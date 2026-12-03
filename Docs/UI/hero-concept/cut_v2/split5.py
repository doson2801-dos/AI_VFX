"""Concept v2 (source/hero_concept_v2.png, 1867x1200): split out 5 parts, everything else stays one body layer.

Parts: hand_R (grip hand + bracer), dao, eye_L, eye_R (+ closed), mouth, hair (+ ponytail + clip), body.
- Removed area = where the concept differs from generated/body_v2_gen.png (ChatGPT edit of the concept with the
  5 parts removed, pixel-aligned), split between the parts by zones + colour; outlines go to the nearest part.
- hair / eyes / mouth / hand are front layers: cut straight from the concept (exact pixels).
- body = concept, with the gen image only where a removed part used to be (bald head, blank face, shoulder...).
- dao / eyes / closed eyes: ChatGPT edits of the concept itself (generated/dao_only_gen.png, eyes_only_gen.png,
  eyes_closed_gen.png), aligned on the concept; their pixels only where something in front hid the part.
- closed eyes: the closed-eye edit over the whole open-eye footprint.
Writes parts_v2/<part>.png (cropped), parts_v2/parts.json, cut_v2/full/<part>.png (canvas size), checks.
usage (from Docs/UI/hero-concept/): uv run --no-project --with pillow --with numpy --with scipy python -I cut_v2/split5.py
"""
import json
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "parts_v2"; FULL = ROOT / "cut_v2" / "full"
OUT.mkdir(exist_ok=True); FULL.mkdir(exist_ok=True)
CROP = (614, -20)          # generated/hero_v2_white.png origin on the concept canvas

src = Image.open(ROOT / "source" / "hero_concept_v2.png").convert("RGBA")
W, H = src.size
C = np.asarray(src).astype(float)
A = C[..., 3]


def to_canvas(path):
    im = Image.open(path).convert("RGB")
    can = Image.new("RGB", (W, H), "white"); can.paste(im, CROP)
    return np.asarray(can).astype(float)


G = to_canvas(ROOT / "generated" / "body_v2_gen.png")
# concept over white, to compare with the gen image
Cw = C[..., :3] * (A[..., None] / 255) + 255 * (1 - A[..., None] / 255)
D = np.full((H, W), 1e9)
for dy in range(-2, 3):          # tolerate the 1-2 px line shifts of the gen image
    for dx in range(-2, 3):
        D = np.minimum(D, np.abs(Cw - np.roll(G, (dy, dx), (0, 1))).max(2))
# gen background (white, connected to the border): anything the concept draws there was a removed part
gw = (G.min(2) >= 236) & (G.max(2) - G.min(2) < 18)
gl, _ = nd.label(gw)
GBG = np.isin(gl, np.unique(np.r_[gl[0], gl[-1], gl[:, 0], gl[:, -1]]))
GBG = nd.binary_erosion(GBG, iterations=1)
R = ((D > 45) | GBG) & (A > 8)
R = nd.binary_closing(R, iterations=1) & (A > 8)


def poly(pts):
    m = Image.new("L", (W, H)); ImageDraw.Draw(m).polygon(pts, fill=1); return np.asarray(m).astype(bool)


Z = {
    "eye_L": poly([(795, 398), (850, 398), (850, 458), (795, 458)]),
    "eye_R": poly([(852, 348), (992, 348), (992, 442), (852, 442)]),
    "mouth": poly([(846, 458), (936, 458), (936, 506), (846, 506)]),
    "hand_R": poly([(703, 512), (790, 512), (800, 560), (792, 626), (728, 656), (703, 600)]),
    "dao": poly([(628, 540), (700, 515), (780, 495), (830, 500), (1232, 405), (1245, 420), (1200, 520), (1000, 545),
                 (860, 565), (820, 592), (700, 612), (628, 605)]),
}
r, g, b = Cw[..., 0], Cw[..., 1], Cw[..., 2]
lum = Cw @ np.array([0.3, 0.59, 0.11])
hairc = (r > 110) & (g / (r + 1) < 0.68) & (b / (g + 1) > 0.65)
skin = (r > 200) & (g / (r + 1) > 0.7) & (g / (r + 1) < 0.86) & (b / (g + 1) > 0.7) & (b / (g + 1) < 0.92)
dark = lum < 90
yy, xx = np.mgrid[0:H, 0:W]

lab = np.zeros((H, W), np.int8)          # 0 body, 1 hair, 2 eye_L, 3 eye_R, 4 mouth, 5 dao, 6 hand
NAMES = {1: "hair", 2: "eye_L", 3: "eye_R", 4: "mouth", 5: "dao", 6: "hand_R"}
head = R & (yy < 560)
lab[head] = 1
lab[R & Z["dao"] & ~hairc] = 5
lab[(lab == 1) & skin & ~hairc] = 0                 # face skin between the strands stays on the body
for k, n in ((2, "eye_L"), (3, "eye_R"), (4, "mouth")):
    lab[R & Z[n] & ~hairc] = k
# eye whites / pale eye pixels over the gen background are not in R (white vs white): take them by the box
for k, n in ((2, "eye_L"),):
    lab[Z[n] & (A > 8) & ~hairc & ~skin & (lab == 0) & ~nd.binary_dilation(lab == 1, iterations=1)] = k
lab[(lab == 5) & dark & nd.binary_dilation(R & hairc, iterations=2)] = 1
lab[(lab == 5) & (xx > 840) & (r > 1.35 * g) & (r > 60)] = 1   # red hair strands crossing the blade
hz = R & Z["hand_R"]
skin_h = (r > 225) & (g / (r + 1) < 0.86) & (b / (g + 1) > 0.66)   # lit + shaded skin (wrap / gold fail this)
lab[hz] = 6
lab[hz & ~skin_h & ~dark & (yy <= 590)] = 5
# dark outlines in the hand zone: the hand is in front, so an outline within 4 px of skin is the hand's
near_skin = nd.binary_dilation(hz & skin_h, iterations=4)
lab[hz & dark & (yy <= 590)] = 5
lab[hz & dark & near_skin] = 6
lab[hz & (yy > 580) & (xx > 732)] = 6                          # bracer top lip under the fist
# the dao layer is the redrawn dao: outlines round the fingers must stay with the hand
lab[hz & (lab == 5) & (lum < 60) & nd.binary_dilation(lab == 6, iterations=3)] = 6
lab[hz & (lab == 5) & (r > 200) & (g / (r + 1) < 0.8) & (b / (g + 1) > 0.6)] = 6   # skin bits under the grip
pale = (Cw.min(2) > 195) & (Cw.max(2) - Cw.min(2) < 45)             # light rims of the fingers over the white
lab[hz & (lab == 5) & pale & nd.binary_dilation(lab == 6, iterations=4) & ~poly([(655, 556), (790, 516), (797, 541), (665, 586)])] = 6
# dark pixels in the eye / mouth boxes that touch hair go with the hair (strand outlines)
for k, n in ((2, "eye_L"), (3, "eye_R"), (4, "mouth")):
    box = Z[n] & R & dark
    h1 = nd.binary_dilation(lab == 1, iterations=2)
    nearhair = box & h1 & ~nd.binary_dilation(R & Z[n] & ~dark & ~hairc, iterations=1)
    lab[nearhair] = 1
# tiny islands -> body neighbours
for k in (1, 5, 6):                       # eyes / mouth keep their small dots (smirk corner, highlights)
    m = lab == k
    cc, n = nd.label(m)
    if n:
        sizes = nd.sum(m, cc, range(1, n + 1))
        for i, s in enumerate(sizes, 1):
            if s < 25:
                lab[cc == i] = 0 if k != 1 else 0


loose = (D > 18) & (A > 8)
for _ in range(3):
    for k in NAMES:
        grow = nd.binary_dilation(lab == k, iterations=1) & (lab == 0) & loose
        lab[grow] = k


def rgba(mask, rgb=None, alpha=None):
    rgb = C[..., :3] if rgb is None else rgb
    a = A if alpha is None else alpha
    return np.dstack([rgb, np.where(mask, a, 0)]).astype(np.uint8)


# ---- hidden parts redrawn by ChatGPT ON the concept (edits of generated/hero_v2_white.png, same framing):
#      register each on the concept pixels it shares (small scale / shift only), use it only where hidden
def gen_layer(path):
    X = to_canvas(path)
    xw = (X.min(2) >= 236) & (X.max(2) - X.min(2) < 18)
    xl, _ = nd.label(xw)
    xbg = np.isin(xl, np.unique(np.r_[xl[0], xl[-1], xl[:, 0], xl[:, -1]]))
    return np.dstack([X, nd.gaussian_filter((~xbg).astype(float), 0.6) * 255])


def align(X, vmask, centre, rots=(0.0,)):
    """find scale / rotation / shift that puts X on the concept pixels in vmask; returns X resampled"""
    vy, vx = np.nonzero(vmask)
    sel = np.random.default_rng(0).choice(len(vy), min(3000, len(vy)), replace=False); vy, vx = vy[sel], vx[sel]
    vc = C[vy, vx, :3]; cx, cy = centre

    def src(px, py, s, rot, ox, oy):
        c_, s_ = np.cos(np.radians(rot)), np.sin(np.radians(rot))
        dx, dy = (px - cx - ox) / s, (py - cy - oy) / s
        return (np.clip(np.round(cx + dx * c_ - dy * s_).astype(int), 0, W - 1),
                np.clip(np.round(cy + dx * s_ + dy * c_).astype(int), 0, H - 1))

    best = None
    for rot in rots:
        for s in np.arange(0.96, 1.041, 0.01):
            for oy in range(-10, 11):
                for ox in range(-10, 11):
                    sx_, sy_ = src(vx, vy, s, rot, ox, oy)
                    ok = X[sy_, sx_, 3] > 128
                    e = np.where(ok, np.abs(X[sy_, sx_, :3] - vc).mean(1), 160).mean()
                    if best is None or e < best[0]: best = (e, s, rot, ox, oy)
    e, s, rot, ox, oy = best
    sx_, sy_ = src(xx, yy, s, rot, ox, oy)
    return best, X[sy_, sx_]



# ---- dao: redrawn dao aligned on the concept (blade and hilt each)
vis = lab == 5
DX0 = gen_layer(ROOT / "generated" / "dao_only_gen.png")
ROTS = tuple(np.arange(-2.0, 2.01, 0.5))
bd, DXb = align(DX0, vis & (xx > 812), (1020, 470), ROTS)      # blade (pivot ~ its middle)
bh, DXh = align(DX0, vis & (xx < 830), (725, 565), ROTS)       # hilt: ring, wrap, guard
print("dao blade err %.1f scale %.2f rot %.1f shift %d %d" % bd); print("dao hilt err %.1f scale %.2f rot %.1f shift %d %d" % bh)
DX = np.where((xx < 812)[..., None], DXh, DXb)
# alpha of the redrawn dao: its solid shape with holes filled (keeps the white highlight stripes, drops the
# stray white strokes the edit left where the fingers were); the ring's hole stays open
dz = nd.binary_dilation(Z["dao"], iterations=6)
solid = ((DX[..., :3].min(2) < 225) | (DX[..., :3].max(2) - DX[..., :3].min(2) > 25)) & (DX[..., 3] > 128) & dz
shape = nd.binary_fill_holes(nd.binary_closing(solid, iterations=2))
cc, n = nd.label(shape); sz = nd.sum(shape, cc, range(1, n + 1))
shape = np.isin(cc, np.nonzero(sz > 500)[0] + 1)
shape &= ~((DX[..., :3].min(2) >= 245) & ~solid)
da = nd.gaussian_filter(shape.astype(float), 0.6) * 255

# ---- clean the labels (torn bits)
# a) "dao" pixels that are not dao at all (hair strand / chin outline bits): outside the redrawn dao shape, or
#    far from its colour while a hair / body neighbour is close -> nearest non-dao label
notdao = (lab == 5) & (xx >= 818) & (~nd.binary_dilation(shape, iterations=2) | ((np.abs(C[..., :3] - DX[..., :3]).max(2) > 90) & ~nd.binary_erosion(shape, iterations=3)))
other = (lab != 5) & (A > 8) & ~notdao
oi = nd.distance_transform_edt(~other, return_distances=False, return_indices=True)
lab[notdao] = lab[oi[0][notdao], oi[1][notdao]]
# b) hand: one clean piece (no thin slivers of the grip / guard); slivers go back to the dao
hm = lab == 6
core = nd.binary_opening(hm, iterations=2)
cc, n = nd.label(core)
if n:
    keep = cc == (np.argmax(nd.sum(core, cc, range(1, n + 1))) + 1)
    keep = nd.binary_dilation(keep, iterations=2) & hm
    lab[hm & ~keep] = np.where(shape[hm & ~keep], 5, 0)
# b2) above the bracer the hand is only skin + outline: grip / guard colours there go back to the dao
hm = lab == 6
goldc = (b / (g + 1) < 0.6) & (g / (r + 1) > 0.6) & (lum > 110)
wrapc = (g / (r + 1) > 0.86) & (lum > 150)
lab[hm & (yy < 585) & goldc & ~nd.binary_erosion(hm, iterations=3)] = 5
lab[(lab == 6) & goldc & (xx > 772) & (yy < 590)] = 5          # guard rim next to the thumb
# pale finger rims that ended up on the grip (outside the redrawn dao's solid core) belong to the hand
rim = (lab == 5) & (xx < 818) & pale & ~nd.binary_erosion(shape, iterations=2) & nd.binary_dilation(lab == 6, iterations=4)
lab[rim] = 6
# c) hair: drop loose crumbs not attached to the hair mass
hm = lab == 1
cc, n = nd.label(hm)
if n:
    sz = nd.sum(hm, cc, range(1, n + 1))
    lab[hm & np.isin(cc, np.nonzero(sz < 150)[0] + 1)] = 0
# orphans: removed pixels (concept differs from the body redraw) that no part took -> nearest part within 5 px
orph = R & (lab == 0) & (A > 8)
pi_d, pi = nd.distance_transform_edt(lab == 0, return_distances=True, return_indices=True)
take = orph & (pi_d <= 5)
lab[take] = lab[pi[0][take], pi[1][take]]
# d) eye outlines that stayed on the body (dark, next to an eye, inside its box) belong to that eye
for k, n in ((2, "eye_L"), (3, "eye_R")):
    near = nd.binary_dilation(lab == k, iterations=3) & Z[n]
    lab[(lab == 0) & near & (A > 8) & ~skin & ~hairc] = k
vis = lab == 5

layers = {}
for k, n in NAMES.items():
    if n != "dao":
        layers[n] = rgba(lab == k)

# ---- body: concept + gen fill under the removed parts
removed = lab > 0
g_alpha = nd.gaussian_filter((~GBG).astype(float), 0.6) * 255  # gen alpha: everything but its background
# stray grey marks the gen image left on the bald head / face -> nearest skin colour
Gf = G.copy()
gsat = G.max(2) - G.min(2); glum = G @ np.array([0.3, 0.59, 0.11])
grey = removed & (yy < 520) & (gsat < 40) & (glum > 120) & (glum < 236)
if grey.any():
    gi = nd.distance_transform_edt(grey, return_distances=False, return_indices=True)
    Gf[grey] = G[gi[0][grey], gi[1][grey]]
# the concept has light halos next to its dark lines: take the gen pixels on a 2 px ring round the removed area
ring = (nd.binary_dilation((lab >= 1) & (lab <= 4), iterations=2) & ~removed & (G.min(2) < 225) & (A > 250)
        & ~nd.binary_dilation(lab >= 5, iterations=3))   # face features only, not the dao / hand edges
ring &= np.abs(Cw - G).max(2) < 50                          # only soft halos, never a real line of the concept
w = np.where(removed, 1.0, np.where(ring, 1.0, 0.0))
w = np.maximum(w, removed)
body_rgb = np.where((removed | ring)[..., None], Gf, C[..., :3])
body_a = np.where(removed, np.minimum(g_alpha, A), A)     # never outside the concept silhouette
# under the eyes / mouth the face must stay solid even where the gen face is a bit narrower: nearest gen skin
skinlike = ~GBG & (gsat > 35) & (glum > 150)
hole = removed & (lab >= 2) & (lab <= 4) & ~skinlike           # gen outline / grey / white where an eye was
if hole.any():
    src_ok = skinlike                                         # gen skin to copy from
    hi = nd.distance_transform_edt(~src_ok, return_distances=False, return_indices=True)
    body_rgb[hole] = Gf[hi[0][hole], hi[1][hole]]
    body_a[hole] = A[hole]
layers["body"] = np.dstack([body_rgb, body_a]).astype(np.uint8)

# the body under the eyes stays plain skin (concept pixels at the face edge that are not skin -> nearest skin)
eyefoot = nd.binary_dilation((lab == 2) | (lab == 3), iterations=3) & (A > 8)
bad = eyefoot & ~((body_rgb[..., 0] > 200) & (body_rgb[..., 1] / (body_rgb[..., 0] + 1) > 0.68))
good = (body_rgb[..., 0] > 200) & (body_rgb[..., 1] / (body_rgb[..., 0] + 1) > 0.68) & (body_a > 250) & (yy < 520)
if bad.any():
    bi = nd.distance_transform_edt(~good, return_distances=False, return_indices=True)
    body_rgb[bad] = body_rgb[bi[0][bad], bi[1][bad]]
    body_a[bad] = A[bad]
layers["body"] = np.dstack([body_rgb, body_a]).astype(np.uint8)
np.save(ROOT / "cut_v2" / "lab.npy", lab)

# dao layer.
# Blade: the redraw is warped column by column so its top / bottom edges land on the concept's edges (measured
# where the concept shows a real edge against the background, fitted as straight lines along the blade), then
# colour-matched with one global per-channel fit. Concept pixels wherever the blade is visible, the warped redraw
# where something in front hides it -> one continuous blade, the visible part exactly the concept.
HILT_X = 818
xs_b = np.arange(HILT_X, W)
cols = {}
for x in range(HILT_X, 1240):
    cv = np.nonzero(vis[:, x])[0]; gv = np.nonzero(shape[:, x])[0]
    if len(gv) < 5:
        continue
    t_real = b_real = None
    if len(cv):
        t, bb2 = cv.min(), cv.max()
        if A[max(t - 2, 0), x] < 60: t_real = t
        if A[min(bb2 + 2, H - 1), x] < 60: b_real = bb2
    cols[x] = (gv.min(), gv.max(), t_real, b_real)
def fit(idx):
    xsf = np.array([x for x, v in cols.items() if v[idx + 2] is not None], float)
    d = np.array([cols[int(x)][idx + 2] - cols[int(x)][idx] for x in xsf], float)
    if len(xsf) < 10:
        return lambda x: np.zeros_like(np.asarray(x, float))
    k, c0 = np.polyfit(xsf, d, 1)
    res = d - (k * xsf + c0); keep = np.abs(res) < 3
    k, c0 = np.polyfit(xsf[keep], d[keep], 1)
    return lambda x: k * np.asarray(x, float) + c0
dtop, dbot = fit(0), fit(1)
DW = DX.copy(); SW = shape.copy()
for x, (tg, bg_, _, _) in cols.items():
    tc, bc = tg + dtop(x), bg_ + dbot(x)
    ys = np.arange(H)
    yg = tg + (ys - tc) * (bg_ - tg) / max(bc - tc, 1)
    band = (ys > tc - 6) & (ys < bc + 6)
    yi = np.clip(np.round(yg).astype(int), 0, H - 1)
    DW[band, x] = DX[yi[band], x]
    SW[:, x] = False; SW[band, x] = shape[yi[band], x]
# global colour fit on the visible blade interior
vf = vis & (xx >= HILT_X) & (A > 250) & nd.binary_erosion(SW, iterations=2)
Xf = np.c_[DW[..., :3][vf], np.ones(vf.sum())]
M = np.linalg.lstsq(Xf, C[..., :3][vf], rcond=None)[0]
DWc = np.clip(np.einsum("hwc,cd->hwd", np.dstack([DW[..., :3], np.ones((H, W))]), M), 0, 255)
daw = nd.gaussian_filter(SW.astype(float), 0.6) * 255
# shadows the chin / hair strands cast on the blade belong to whatever casts them: move those concept pixels to
# the nearest front layer (the composite stays the concept), the blade gets the clean redraw there
lumC = C[..., :3] @ np.array([0.3, 0.59, 0.11]); lumD = DWc @ np.array([0.3, 0.59, 0.11])
shad = np.zeros_like(vis)   # tried: moving them made the body / hair layers carry blade bits -> keep the demo's shading on the blade
if shad.any():
    nz = (lab != 5) & (A > 8)
    si_ = nd.distance_transform_edt(~nz, return_distances=False, return_indices=True)
    tgt = lab[si_[0], si_[1]]
    for k, n in ((0, "body"), (1, "hair"), (6, "hand_R")):
        m = shad & (tgt == k)
        if m.any():
            Lr = layers[n].astype(float); Lr[m, :3] = C[m, :3]; Lr[m, 3] = A[m]; layers[n] = Lr.astype(np.uint8)
            lab[m] = k
    vis = lab == 5
    print("blade shadow pixels moved to the front layers:", int(shad.sum()))
hid = SW & ~vis & nd.binary_dilation(A > 8, iterations=2)
blade_rgb = np.where(vis[..., None], C[..., :3], DWc)
blade_a = np.where(vis, A, np.where(hid, daw, 0))
# hilt (ring, wrap, guard): concept pixels, the redraw only where the hand / thumb hides it
DXc = DX[..., :3]
hilt_vis = vis & (xx < HILT_X)
handle_band = poly([(655, 552), (790, 512), (800, 545), (665, 590)])   # the wrapped grip, ring to guard
guard_zone = poly([(768, 500), (822, 495), (826, 590), (772, 592)])
under_hand = shape & (handle_band | guard_zone) & (A > 250)           # grip + guard: redraw only where something hides it
dao_rgb = np.where((xx < HILT_X)[..., None], np.where(hilt_vis[..., None], C[..., :3], DXc), blade_rgb)
dao_a = np.where(xx >= HILT_X, blade_a, np.where(hilt_vis, A, np.where(under_hand, da, 0)))
dm_ = nd.binary_dilation(dao_a > 16, iterations=1)                   # drop specks not attached to the dao
cc, n = nd.label(dm_)
if n:
    dao_a = np.where(cc == np.argmax(nd.sum(dm_, cc, range(1, n + 1))) + 1, dao_a, 0)
layers["dao"] = np.dstack([dao_rgb, dao_a]).astype(np.uint8)
dv = vis & (A > 250)
print("dao visible part vs redraw: mean diff %.1f /255" % np.abs(DX[..., :3][dv] - C[..., :3][dv]).mean())


# open eyes: concept pixels + the redrawn eyes under hair strands that crossed them
EX = gen_layer(ROOT / "generated" / "eyes_only_gen.png")
be, EX = align(EX, (lab == 2) | (lab == 3), (895, 400))
print("eyes align err %.1f scale %.2f rot %.1f shift %d %d" % be)
for k, n in ((2, "eye_L"), (3, "eye_R")):
    under_hair = Z[n] & (lab == 1) & nd.binary_dilation(lab == k, iterations=6)
    e_a = np.where(under_hair, EX[..., 3], 0)
    e = np.dstack([EX[..., :3], e_a])
    own = lab == k
    layers[n] = np.where(own[..., None], rgba(own).astype(float), e).astype(np.uint8)

# closed eyes: the concept redrawn with eyes closed (pixel-aligned); take it over the whole open-eye footprint
CX = to_canvas(ROOT / "generated" / "eyes_closed_gen.png")
for n in ("eye_L", "eye_R"):
    foot = nd.binary_dilation(layers[n][..., 3] > 0, iterations=2) & (A > 8)
    a_ = nd.gaussian_filter(foot.astype(float), 0.5) * np.minimum(A, 255)
    layers[n.replace("eye", "eye_closed")] = np.dstack([CX, a_]).astype(np.uint8)
layers = {("eye_open" + n[3:] if n in ("eye_L", "eye_R") else n): v for n, v in layers.items()}

ORDER = ["hand_R", "hair", "mouth", "eye_open_L", "eye_closed_L", "eye_open_R", "eye_closed_R", "body", "dao"]  # front->back
info = {}
for n in ORDER:
    im = Image.fromarray(layers[n], "RGBA"); im.save(FULL / f"{n}.png")
    bb = im.getbbox(); im.crop(bb).save(OUT / f"{n}.png")
    info[n] = dict(x=bb[0], y=bb[1], w=bb[2] - bb[0], h=bb[3] - bb[1])
json.dump(dict(source="source/hero_concept_v2.png", canvas=[W, H], order_front_to_back=ORDER,
               note="eye_closed_* are alternative attachments of the eye slots (hidden in setup)", parts=info),
          open(OUT / "parts.json", "w"), indent=1)

# ---- checks: recompose (open eyes) vs concept, on white
def comp(names):
    c = Image.new("RGBA", (W, H), (255, 255, 255, 255))
    for n in reversed([o for o in ORDER if o in names]):
        c.alpha_composite(Image.open(FULL / f"{n}.png"))
    return c.convert("RGB")


rc = comp([n for n in ORDER if "closed" not in n])
cw = Image.fromarray(Cw.astype(np.uint8))
diff = np.abs(np.asarray(rc).astype(float) - Cw).mean()
bb = src.getbbox(); bb = (bb[0] - 10, 0, bb[2] + 10, H)
cl = comp([n for n in ORDER if "open" not in n])
s3 = Image.new("RGB", ((bb[2] - bb[0]) * 3, H), "white")
for i, im in enumerate((cw, rc, cl)):
    s3.paste(im.crop(bb), (i * (bb[2] - bb[0]), 0))
s3.save(ROOT / "generated" / "parts_v2_recompose.png")
dm_ = (np.abs(np.asarray(rc).astype(float) - Cw).max(2) > 40)
print("recompose mean diff %.2f /255, pixels off>40: %d" % (diff, dm_.sum()))
print(json.dumps(info))

# ---- quick-look sheet (parts with names) + layered PSD (concept positions, eye slots as groups)
groups = [["hair", "eye_open_L", "eye_open_R", "eye_closed_L", "eye_closed_R", "mouth"], ["hand_R", "dao"], ["body"]]
rows = []
for gp in groups:
    ims = [Image.open(OUT / f"{n}.png") for n in gp]
    sc = 1.0 if gp != ["body"] else 0.6
    ims = [i.resize((round(i.width * sc), round(i.height * sc))) for i in ims]
    rw = sum(i.width for i in ims) + 30 * (len(ims) + 1); rh = max(i.height for i in ims) + 70
    rimg = Image.new("RGB", (rw, rh), (235, 235, 240)); d = ImageDraw.Draw(rimg); x = 30
    for n, i in zip(gp, ims):
        rimg.paste(i, (x, 30), i); d.text((x, 30 + max(j.height for j in ims) + 8), n, fill=(60, 60, 60)); x += i.width + 30
    rows.append(rimg)
rc_s = Image.open(ROOT / "generated" / "parts_v2_recompose.png"); rc_s = rc_s.resize((rc_s.width * 700 // rc_s.height, 700))
sheet_w = max(max(r_.width for r_ in rows), rc_s.width)
sheet_img = Image.new("RGB", (sheet_w, sum(r_.height for r_ in rows) + rc_s.height + 40), "white"); y = 0
for r_ in rows:
    sheet_img.paste(r_, (0, y)); y += r_.height
ImageDraw.Draw(sheet_img).text((10, y + 10), "concept  |  ghep lai (mat mo)  |  ghep lai (mat nham)", fill=(0, 0, 0))
sheet_img.paste(rc_s, (0, y + 40))
sheet_img.save(ROOT / "generated" / "parts_v2_sheet.png")
try:
    from psd_tools import PSDImage
    from psd_tools.api.layers import Group, PixelLayer
    doc = PSDImage.new("RGBA", (W, H))
    for n in reversed(ORDER):
        if n.startswith("eye_closed"):
            continue
        if n.startswith("eye_open"):
            side = n[-1]
            gp = Group.new(doc, f"eye_{side} [slot]", open_folder=True)
            for st in (f"eye_closed_{side}", n):
                im = Image.open(FULL / f"{st}.png"); bb = im.getbbox()
                lay = PixelLayer.frompil(im.crop(bb), gp, st, bb[1], bb[0]); lay.visible = st == n
            continue
        im = Image.open(FULL / f"{n}.png"); bb = im.getbbox()
        PixelLayer.frompil(im.crop(bb), doc, n, bb[1], bb[0])
    doc.save(OUT / "hero_v2_parts.psd")
    print("psd saved")
except ImportError:
    print("psd skipped (run with --with psd-tools)")
