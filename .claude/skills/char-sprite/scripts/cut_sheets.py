"""char-sprite: ChatGPT sprite sheets -> FS x FS frames with one foot origin, chained clips, JSON for the game.

usage: uv run --no-project --with pillow --with numpy --with scipy python -I cut_sheets.py <character.json>
character.json (see ../assets/character.example.json): gen_dir (sheets sheet_<part>.png), out_dir, frame_size,
origin, stand_height, parts (clip -> image parts), grid (part -> frames in its one row), stand_idx (part -> index of
the demo stand pose, -1 = last), durations, hair_color (RGB of the main hair colour: head-size measure),
anchor_max_lum (x anchor = centre of pixels darker than this, e.g. a dark costume).
Per cell: split on white gaps, ground line = longest thin grey line in the lower cell (used, then erased), matte
from white, paper / halo removal with the weapon blade protected, scale (stand height / hair width), place on the
foot origin, defringe. Shared pose frames N (idle 0) and R1 (run 0) make every clip boundary pixel-identical.
Writes <out_dir>/<clip>.png (one row) + .json + chain.json + contact_all_frames.png.
"""
import json
import sys
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image, ImageDraw, ImageFont

CFG_PATH = Path(sys.argv[1]).resolve()
CFG = json.load(open(CFG_PATH))
BASE = CFG_PATH.parent
GEN = (BASE / CFG["gen_dir"]).resolve(); OUT = (BASE / CFG["out_dir"]).resolve(); OUT.mkdir(parents=True, exist_ok=True)
GRID = CFG["grid"]
PARTS = CFG["parts"]
FS = CFG.get("frame_size", 512)
ORIGIN = tuple(CFG.get("origin", [round(FS * 0.535), round(FS * 0.852)]))
STAND_H = CFG.get("stand_height", FS * 0.598)
DUR = CFG["durations"]
LOOP = {"idle": True, "run": True}
HAIR_RGB = np.array(CFG.get("hair_color", [200, 50, 40]), float)
ANCHOR_LUM = CFG.get("anchor_max_lum", 70)
MARGIN = CFG.get("window_margin", 80)
# clips whose frames are placed by the FRONT foot (rightmost sandal on the ground) instead of the costume centre, at the
# x of the front foot of the shared stand pose N (idle frame 0): a planted front foot then does not slide
FRONT_FOOT = set(CFG.get("anchor_front_foot", []))
FRONT_FOOT_FROM = CFG.get("anchor_front_foot_from", {})   # clip -> first frame index anchored by the front foot
FOOT_RGB = np.array(CFG.get("foot_color", [200, 150, 80]), float)
FOOT_TARGET = [None]


def front_foot_x(c, a, ground, band=22):
    """x of the rightmost foot blob (foot-coloured pixels just above the ground row), or None"""
    yy = np.arange(a.shape[0])[:, None]
    near = (yy >= ground - band) & (yy <= ground + 2)
    col = np.sqrt(((c - FOOT_RGB) ** 2).sum(2)) < 75
    m = near & (a > 0.5) & col
    lab, n = nd.label(nd.binary_closing(m, iterations=2))
    if not n:
        return None
    best = max(range(1, n + 1), key=lambda i: nd.center_of_mass(lab == i)[1] if (lab == i).sum() > 30 else -1)
    return nd.center_of_mass(lab == best)[1]   # px each side of a cell; raise it when weapons reach far into the next cell
DEBUG = False
V3 = True


def is_hair(c, a, thr=0.8):
    d = np.sqrt(((c - HAIR_RGB) ** 2).sum(2))
    return (a > thr) & (d < 70)


def matte(g, lo=170, hi=248):
    wt = g.min(2)
    a = np.clip((hi - wt) / (hi - lo), 0, 1)
    solid = nd.binary_fill_holes(a > 0.5)
    inner = nd.binary_erosion(solid, iterations=2)
    a = np.where(inner, 1.0, np.where(solid, np.maximum(a, 0.6), a))
    a1 = np.clip(a, 1e-3, 1)[..., None]
    c = np.where(inner[..., None], g, np.clip((g - 255 * (1 - a1)) / a1, 0, 255))
    return c, a


def cell_parts(g, keep_x):
    """g: cell window (a bit wider than the cell); keep_x: (x0, x1) of this cell's own content in the window"""
    g = g.copy()
    Hc = g.shape[0]
    neutral = (np.ptp(g, axis=2) < 25) & (g.mean(2) > 60) & (g.min(2) < 235)
    line = nd.binary_opening(neutral, structure=np.ones((1, 45))) & ~nd.binary_opening(neutral, structure=np.ones((9, 9)))
    line &= (np.arange(Hc) > 0.6 * Hc)[:, None]
    ground = None
    if line.sum() > 80:
        lab_l, _ = nd.label(nd.binary_dilation(line, structure=np.ones((3, 1))))
        cands = [(sl[0].start + sl[0].stop) / 2 for sl in nd.find_objects(lab_l)
                 if sl[1].stop - sl[1].start > 45 and sl[0].stop - sl[0].start <= 10]
        if cands:
            ground = max(cands)
            gl = neutral & (np.abs(np.arange(Hc) - ground)[:, None] <= 5) & ~nd.binary_opening(neutral, structure=np.ones((9, 9)))
            g[nd.binary_dilation(gl, iterations=2)] = 255          # paint the ground line white BEFORE matting
    c, a = matte(g)
    if ground is not None:
        # paper enclosed between the feet, the hakama and the (removed) ground line: white areas reaching the ground row
        wl, nw = nd.label(g.min(2) > 228)
        gy = int(round(ground))
        touch = set(np.unique(wl[max(gy - 4, 0):gy + 3])) - {0}
        lum_g = g.mean(2)
        metal_g = (lum_g > 110) & (lum_g < 225) & (np.ptp(g, axis=2) < 30)
        keep_bevel = nd.uniform_filter(metal_g.astype(float), 9) > 0.3          # blade tip resting on the ground
        a[np.isin(wl, list(touch)) & ~keep_bevel] = 0
    # white paper that survived the matte: (1) near-white pixels connected to the outside through near-white
    # (halos along the outline, gaps between hair / arm / sword), (2) pure paper-white islands enclosed by the figure
    nw = (g.min(2) > 212) & (np.ptp(g, axis=2) < 30)
    outside = a < 0.05
    halo = nd.binary_dilation(outside, iterations=3, mask=outside | nw) & nw    # only a thin band along the outline
    lum0 = g.mean(2)
    metal = (lum0 > 110) & (lum0 < 225) & (np.ptp(g, axis=2) < 30) & (a > 0.5)
    near_metal = nd.uniform_filter(metal.astype(float), 9) > 0.3            # blade edge bevel: keep
    # the sabre blade (big neutral-grey region with mid tones) and a margin around it: keep its edge bevel / outline
    neut = (np.ptp(g, axis=2) < 30) & (lum0 > 95) & (lum0 < 252) & (a > 0.1)
    lb, nb_ = nd.label(neut)
    blade = np.zeros_like(neut)
    for i, sl in enumerate(nd.find_objects(lb), 1):
        reg = lb[sl] == i
        if reg.sum() > 1200 and lum0[sl][reg].mean() < 215:
            blade[sl] |= reg
    blade = nd.binary_dilation(blade, iterations=5)
    near_metal |= blade
    a[halo & ~near_metal] = 0
    # blade edge bevel with a broken outline: close the outline, fill, and make the light metal-side pixels opaque
    solid2 = nd.binary_fill_holes(nd.binary_closing(np.pad(a > 0.5, 4), iterations=4))[4:-4, 4:-4]
    bevel = solid2 & (a < 0.9) & near_metal & ~(np.arange(g.shape[0])[:, None] < 0)
    a[bevel] = 1.0
    c[bevel] = g[bevel]
    # light pockets between hair strands near the outline (grey-white enclosed by red hair + outline)
    hair = is_hair(g, a, 0.5)
    lp, nlp = nd.label((g.min(2) > 170) & (np.ptp(g, axis=2) < 40) & (a > 0))
    if nlp:
        d_out = nd.distance_transform_edt(~outside)
        for i, sl in enumerate(nd.find_objects(lp), 1):
            isl = lp[sl] == i
            if isl.sum() > 1500 or d_out[sl][isl].min() > 25:
                continue
            y0, y1 = max(sl[0].start - 4, 0), sl[0].stop + 4; x0, x1 = max(sl[1].start - 4, 0), sl[1].stop + 4
            reg = lp[y0:y1, x0:x1] == i
            ring = nd.binary_dilation(reg, iterations=4) & ~reg
            if hair[y0:y1, x0:x1][ring].mean() > 0.25:
                a[y0:y1, x0:x1][reg] = 0
    # paper islands: pure white, large, and with no shading (sash / socks / blade / teeth carry grey shading or are small)
    pw, npw = nd.label((g.min(2) >= 247) & (a > 0))
    if npw:
        szp = nd.sum(np.ones_like(pw), pw, range(1, npw + 1))
        dist_out = nd.distance_transform_edt(~outside)
        lum = g.mean(2)
        drop = []
        for i, sl in enumerate(nd.find_objects(pw), 1):
            isl = pw[sl] == i
            if szp[i - 1] >= 150:
                # paper hole vs white cloth (sash / collar / socks): cloth carries light grey fold shading around it
                y0, y1 = max(sl[0].start - 3, 0), sl[0].stop + 3; x0, x1 = max(sl[1].start - 3, 0), sl[1].stop + 3
                reg = pw[y0:y1, x0:x1] == i
                ring = nd.binary_dilation(reg, iterations=3) & ~reg
                gw = g[y0:y1, x0:x1]
                # paper gap = white pocket next to the red hair in the upper body (between hair, neck and shoulder);
                # white cloth (sash, collar, socks) is never framed by hair
                hr = is_hair(gw, np.ones(gw.shape[:2]), 0.5)
                hair_ring = hr[ring].mean()
                fy = np.where(a > 0.5)[0]
                upper = (sl[0].start + sl[0].stop) / 2 < fy.min() + 0.45 * (fy.max() - fy.min())
                shade = ((gw.min(2) > 175) & (gw.min(2) < 247) & (np.ptp(gw, axis=2) < 30))[ring].mean()
                if DEBUG: print('island', szp[i - 1], 'hair', round(hair_ring, 2), 'shade', round(shade, 2), 'y', sl[0].start, 'x', sl[1].start, 'h', g.shape[0])
                Hc2 = float(g.shape[0]) ** 2
                rel, cy = szp[i - 1] / Hc2, (sl[0].start + sl[0].stop) / 2 / g.shape[0]
                # big paper gaps (between legs / arm and body) or white pockets high up (hair, neck); the white
                # sash / collar pieces are smaller and sit at mid height
                if rel > 0.0025 or (cy < 0.40 and rel > 0.0005) or (hair_ring > 0.12 and upper):
                    drop.append(i)
                continue
            if szp[i - 1] < 6 or dist_out[sl][isl].min() > 10:
                continue                                        # tiny, or deep inside (eye whites, teeth, sash)
            # small pocket near the outline (white between hair strands): its ring must not be blade metal
            y0, y1 = max(sl[0].start - 3, 0), sl[0].stop + 3; x0, x1 = max(sl[1].start - 3, 0), sl[1].stop + 3
            ring = nd.binary_dilation(pw[y0:y1, x0:x1] == i, iterations=3) & ~(pw[y0:y1, x0:x1] == i)
            metal = ((lum[y0:y1, x0:x1] > 120) & (np.ptp(g[y0:y1, x0:x1], axis=2) < 30))[ring].mean()
            if metal < 0.4:
                drop.append(i)
        a[np.isin(pw, drop) & ~blade] = 0
    rim = (a > 0) & nd.binary_dilation(a <= 0.05, iterations=1) & (g.min(2) > 185)
    a[rim & (np.ptp(g, axis=2) < 30)] *= 0.35                    # soften the leftover light grey fringe
    lab, n = nd.label(a > 0.15)
    if n:
        sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
        coms = nd.center_of_mass(np.ones_like(lab), lab, range(1, n + 1))
        biggest = sz.max()
        for i in range(1, n + 1):
            cx = coms[i - 1][1]
            if sz[i - 1] < max(30, 0.003 * biggest) or not (keep_x[0] <= cx <= keep_x[1]):
                a[lab == i] = 0                                     # specks / pieces of the neighbouring frame
    return c, a, ground


def defringe(fa):
    """clean outer edge at final size (art lead: "tách nền kĩ, không để gai viền"), without eating thin detail:
    - spikes: opaque pixels with at most 2 opaque 8-neighbours (hair-thin paper whiskers) are removed, twice;
      1 px outlines (blade edge) have 2+ neighbours along the line and stay;
    - specks < 12 px removed;
    - white halo: a light rim pixel (lum > 200) whose colour 2 px inside is dark (< 150: hair, cloth) takes that
      inner colour; light-on-light (blade bevel, sash, socks) is kept."""
    al = fa[..., 3].astype(float) / 255
    m = al > 0.45
    k = np.ones((3, 3)); k[1, 1] = 0
    for _ in range(2):
        nb = nd.convolve(m.astype(int), k, mode="constant")
        m &= ~(nb <= 2)
    lab, n = nd.label(m)
    if n > 1:
        sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
        m = np.isin(lab, [i + 1 for i, v in enumerate(sz) if v >= 12 * (FS / 256) ** 2])
    inner = nd.binary_erosion(m, iterations=2)
    rim = m & ~inner
    rgb = fa[..., :3].copy()
    if inner.any() and rim.any():
        _, (iy, ix) = nd.distance_transform_edt(~inner, return_indices=True)
        lum = rgb.mean(2)
        cand = rim & (lum > 200)
        inner_lum = lum[iy, ix]
        halo = cand & (inner_lum < 150)
        rgb[halo] = rgb[iy[halo], ix[halo]]
    a = np.where(m, al, 0)
    a = np.where(nd.binary_erosion(m, iterations=1), np.maximum(a, 1.0), a)
    return np.dstack([rgb, (np.clip(a, 0, 1) * 255).astype(np.uint8)])


def gaps(profile, min_gap=6):
    """runs of empty entries -> list of (start, end) content spans"""
    spans, on, st, empty = [], False, 0, 0
    for i, v in enumerate(profile):
        if v and not on:
            on, st = True, i
        if not v and on:
            empty += 1
            if empty >= min_gap:
                spans.append((st, i - empty + 1)); on = False; empty = 0
            continue
        empty = 0
    if on:
        spans.append((st, len(profile)))
    return spans


def split_cells(im, gd):
    ink = im.min(2) < 225
    rows = [r for r in gaps(ink.any(1), 8) if r[1] - r[0] > 40]
    if len(rows) != gd["rows"]:
        H = im.shape[0]; rows = [(int(i * H / gd["rows"]), int((i + 1) * H / gd["rows"])) for i in range(gd["rows"])]
    cells = []
    for y0, y1 in rows:
        cols = [cc for cc in gaps(ink[y0:y1].any(0), 10) if cc[1] - cc[0] > 40]
        if len(cols) != gd["cols"]:
            W = im.shape[1]; cols = [(int(i * W / gd["cols"]), int((i + 1) * W / gd["cols"])) for i in range(gd["cols"])]
        # window = content span + 80 px each side (whole limbs crossing the gap stay); own content = centroid inside
        for j, (x0, x1) in enumerate(cols):
            lx = 0 if j == 0 else (cols[j - 1][1] + x0) // 2
            rx = im.shape[1] if j == len(cols) - 1 else (x1 + cols[j + 1][0]) // 2
            wx0, wx1 = max(x0 - MARGIN, 0), min(x1 + MARGIN, im.shape[1])
            cells.append((max(y0 - 4, 0), y1 + 4, wx0, wx1, (lx - wx0, rx - wx0)))
    return cells[:gd["n"]]


def hair_w(c, a):
    """width of the red hair block: the most stable head-size measure across poses (height changes with flowing hair)"""
    red = is_hair(c, a)
    lab, n = nd.label(nd.binary_closing(red, iterations=3))
    sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
    xs = np.where(lab == np.argmax(sz) + 1)[1]
    return xs.max() - xs.min()


def hair_h(c, a):
    ys_all = np.where(a > 0.5)[0]
    top = (np.arange(a.shape[0]) < ys_all.min() + 0.42 * (ys_all.max() - ys_all.min()))[:, None]   # head only (not the sleeve crest)
    red = top & (a > 0.8) & (c[..., 0] > 140) & (c[..., 0] - c[..., 1] > 70) & (c[..., 2] < c[..., 1] + 30)
    lab, n = nd.label(nd.binary_closing(red, iterations=3))
    if not n:
        return None
    sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
    ys = np.where(lab == np.argmax(sz) + 1)[0]
    return ys.max() - ys.min()


IDLE_SCALE, HAIR_PX = [None], [None]
contact = []
FR = {}
DEBUG = False
def load_cells(anim, gd):
    im = np.asarray(Image.open(GEN / f"sheet_{anim}.png").convert("RGB")).astype(float)
    return [cell_parts(im[y0:y1, x0:x1], kx) for (y0, y1, x0, x1, kx) in split_cells(im, gd)]


def stand_scale(cells):
    c0, a0, gr0 = cells[0]
    ys = np.where(a0 > 0.5)[0]
    return STAND_H / ((gr0 if gr0 is not None else ys.max()) - ys.min())


if V3:
    # scale: parts that contain the demo stand pose are scaled by its standing height (-> STAND_H); run parts have no
    # stand pose: calibrate the hair-block height on trans_start (stand frame 0 sets the scale, run stride frame 3
    # gives the hair block of a running pose), then match it; die_b (lying) uses die_a's scale
    STAND_IDX = CFG["stand_idx"]
    def split_ref(ref):
        """'skill_b' or 'skill_b:0-2' (frames 0..2 of that image) -> (name, index list or None)"""
        if ":" not in ref:
            return ref, None
        name, rng = ref.split(":"); a, b = (int(x) for x in rng.split("-"))
        return name, list(range(a, b + 1))
    CELLS = {}
    for ps in PARTS.values():
        for ref in ps:
            nm = split_ref(ref)[0]
            if nm not in CELLS:
                CELLS[nm] = load_cells(nm, {"n": GRID[nm], "cols": GRID[nm], "rows": 1})
    def sscale(part):
        c = CELLS[part][STAND_IDX[part]]
        ys = np.where(c[1] > 0.5)[0]
        return STAND_H / ((c[2] if c[2] is not None else ys.max()) - ys.min())
    IDLE_SCALE[0] = sscale("idle")
    HAIR_W = float(np.median([hair_w(c, a) for c, a, _ in CELLS["idle"]])) * IDLE_SCALE[0]
    JOBS = []
    for anim, parts in PARTS.items():
        cells, scales, prev = [], [], None
        for ref in parts:
            part, idx = split_ref(ref)
            pc = CELLS[part] if idx is None else [CELLS[part][i] for i in idx]
            if part in STAND_IDX:
                sc = sscale(part)                                   # measured on the full image
            elif part in CFG.get("reuse_prev_scale", ["die_b"]):
                sc = prev
            else:
                sc = HAIR_W / float(np.median([hair_w(c, a) for c, a, _ in pc]))   # same hair-block WIDTH as idle
            prev = sc
            cells += pc; scales += [sc] * len(pc)
        JOBS.append((anim, cells, scales, cells[0][2]))
for anim, cells, scales, gr0 in JOBS:
    scale = scales[0]
    frames = []
    for (c, a, gr), scale in zip(cells, scales):
        ys_, _ = np.where(a > 0.5)
        ground = gr if gr is not None else ys_.max()
        dk = (a > 0.9) & (c.mean(2) < ANCHOR_LUM)
        ax = np.nonzero(dk)[1].mean() if dk.any() else np.nonzero(a > 0.5)[1].mean()   # per-frame anchor
        rgba = Image.fromarray(np.dstack([c, a * 255]).astype(np.uint8), "RGBA")
        rgba = rgba.resize((round(rgba.width * scale), round(rgba.height * scale)), Image.LANCZOS)
        f = Image.new("RGBA", (FS, FS))
        f.alpha_composite(rgba, (0, 0)) if False else None
        dx, dy = round(ORIGIN[0] - ax * scale), round(ORIGIN[1] - ground * scale)
        if anim in FRONT_FOOT and FOOT_TARGET[0] is not None and len(frames) >= FRONT_FOOT_FROM.get(anim, 0):
            ffx = front_foot_x(c, a, ground)
            if ffx is not None:
                dx = round(FOOT_TARGET[0] - ffx * scale)
        big = Image.new("RGBA", (FS + 2 * rgba.width, FS + 2 * rgba.height))
        big.alpha_composite(rgba, (dx + rgba.width, dy + rgba.height))
        f = big.crop((rgba.width, rgba.height, rgba.width + FS, rgba.height + FS))
        fa = np.asarray(f).copy()                                  # drop small bits cut by the frame edge
        lab_f, nf = nd.label(fa[..., 3] > 0)
        for i, sl in enumerate(nd.find_objects(lab_f), 1):
            edge_touch = sl[0].start == 0 or sl[1].start == 0 or sl[0].stop == FS or sl[1].stop == FS
            if edge_touch and (lab_f[sl] == i).sum() < 300 * (FS / 256) ** 2:
                fa[lab_f == i] = 0
        # leftover drawn ground line around the foot row: thin (<= 3 px tall) grey runs with nothing above / below
        al = fa[..., 3] > 40
        thick = nd.binary_opening(al, structure=np.ones((5, 1)))       # anything at least 5 px tall
        g_ = fa[..., :3].astype(int)
        grey = (np.ptp(g_, axis=2) < 30) & (g_.mean(2) > 60) & (g_.mean(2) < 215)
        band = np.zeros_like(al); band[ORIGIN[1] - 12:ORIGIN[1] + 12] = True
        thin_line = al & ~nd.binary_dilation(thick, iterations=1) & band & grey
        fa[thin_line] = 0
        fa = defringe(fa)
        f = Image.fromarray(fa, "RGBA")
        frames.append(f)
    FR[anim] = frames
    if anim == "idle":                                       # front-foot x of the stand pose N in the final frame
        c0, a0, g0 = cells[0]
        ys0 = np.where(a0 > 0.5)[0]
        ff0 = front_foot_x(c0, a0, g0 if g0 is not None else ys0.max())
        ax0 = np.nonzero((a0 > 0.9) & (c0.mean(2) < ANCHOR_LUM))[1].mean()
        FOOT_TARGET[0] = ORIGIN[0] + (ff0 - ax0) * scales[0] if ff0 is not None else None
    print(f"{anim}: {len(frames)} frames, scales {sorted(set(round(x, 3) for x in scales))}, ground line {'yes' if gr0 is not None else 'no'}")

# ---- chaining: the last frame of one anim IS the first frame of the next (pixel-identical shared pose frames)
#   N  = stand pose (idle frame 1)     R1 = run pose (run frame 1)
#   idle  N..N (loop)  | run_start N..R1 | run R1..R1 (loop) | run_stop R1..N
#   attack / skill / hit  N..N          | die N..(lying, end)
N, R1 = FR["idle"][0], FR["run"][0]
T = FR.pop("transitions", None)
SEQ = {
    "idle": (FR["idle"] + [N], [125, 250, 250, 250, 125], True, "N", "N"),
    "run_start": ([N] + T[1:3] + [R1], [83, 83, 83, 83], False, "N", "R1") if T else None,
    "run": (FR["run"] + [R1], [42, 83, 83, 83, 83, 83, 41], True, "R1", "R1"),
    "run_stop": ([R1] + T[5:7] + [N], [83, 83, 125, 83], False, "R1", "N") if T else None,
    "attack": ([N] + FR["attack"][1:-1] + [N], DUR["attack"], False, "N", "N"),
    "skill": ([N] + FR["skill"][1:-1] + [N], DUR["skill"], False, "N", "N"),
    "hit": ([N] + FR["hit"][1:-1] + [N], DUR["hit"], False, "N", "N"),
    "die": ([N] + FR["die"][1:], DUR["die"], False, "N", "end"),
}
chain = {}
for anim, v in SEQ.items():
    if v is None:
        continue
    frames, dur, loop, enter, exit_ = v
    assert len(frames) == len(dur), anim
    sheet = Image.new("RGBA", (FS * len(frames), FS))
    for i, f in enumerate(frames):
        sheet.alpha_composite(f, (FS * i, 0))
    sheet.save(OUT / f"{anim}.png")
    json.dump({"image": f"{anim}.png", "loop": loop, "frame_size": [FS, FS], "origin": {"x": ORIGIN[0], "y": ORIGIN[1]},
               "enter_pose": enter, "exit_pose": exit_,
               "note": "first / last frames are the shared pose frames: play the next anim from its frame 0 right after this one's last frame",
               "frames": [{"x": FS * i, "y": 0, "w": FS, "h": FS, "duration_ms": d} for i, d in enumerate(dur)]},
              open(OUT / f"{anim}.json", "w"), indent=1)
    gif = []
    for f in frames:
        bg = Image.new("RGBA", (FS, FS), (205, 205, 212, 255)); bg.alpha_composite(f)
        gif.append(bg.convert("RGB").quantize(colors=255, method=Image.Quantize.MEDIANCUT))
    gif[0].save(OUT / f"{anim}.gif", save_all=True, append_images=gif[1:], duration=dur, loop=0, disposal=2)
    contact.append((anim, frames))
    chain[anim] = {"enter": enter, "exit": exit_, "loop": loop}
json.dump({"poses": {"N": "stand (idle frame 0)", "R1": "run (run frame 0)"}, "anims": chain,
           "rule": "switch anims only at a frame whose pose equals the next anim's enter pose: idle/attack/skill/hit end on N; "
                   "go idle -> run via run_start, run -> idle via run_stop; die ends the chain"},
          open(OUT / "chain.json", "w"), indent=1)
# check: every boundary pair is pixel-identical
import itertools
P = {"N": N, "R1": R1}
for anim, v in SEQ.items():
    if v:
        fr, _, _, en, ex = v
        assert fr[0].tobytes() == P[en].tobytes(), anim
        if ex in P:
            assert fr[-1].tobytes() == P[ex].tobytes(), anim
print("chain ok:", {k: (c["enter"], c["exit"]) for k, c in chain.items()})

F = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 16)
cols = max(len(fr) for _, fr in contact)
cs = Image.new("RGBA", (cols * (FS + 4) + 120, len(contact) * (FS + 6)), (240, 240, 244, 255)); d = ImageDraw.Draw(cs)
for r, (anim, frames) in enumerate(contact):
    d.text((8, r * (FS + 6) + FS // 2), anim, fill=(30, 30, 30), font=F)
    for i, f in enumerate(frames):
        x, y = 120 + i * (FS + 4), r * (FS + 6) + 3
        cs.alpha_composite(Image.new("RGBA", (FS, FS), (205, 205, 212, 255)), (x, y)); cs.alpha_composite(f, (x, y))
        d.line([(x + ORIGIN[0] - 6, y + ORIGIN[1]), (x + ORIGIN[0] + 6, y + ORIGIN[1])], fill=(220, 0, 0), width=2)
cs.convert("RGB").save(OUT / "contact_all_frames.png")
