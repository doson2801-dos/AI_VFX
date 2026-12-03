"""Girl hairstyle + fixed face layout, rebuilt into a COPY of the art lead's rig (female/spine/anim_female.json).

Sources (all edits of generated/head_girl_gen.png = render crop (100,0)-(700,600) at x2 of the female setup pose):
  face_bald_gen.png  hair_only_gen.png  eyes_mouth_gen.png  eyes_closed_gen.png
Per part: matte from white, to render space (/2 + offset), new canvas = bbox, attachment x/y/width/height recomputed
on the same bone (world rotation stays 0). hair_back is a weighted mesh on the hair spike bones: new mesh (contour +
interior grid, Delaunay), each vertex gets the blended weights of the 3 nearest old vertices, so the hair sway still
works. hair_front = the hair over the bald head (+4 px), hair_back = the whole hair.
usage (from Docs/UI/hero-concept/female/):
  uv run --no-project --with pillow --with numpy --with scipy --with scikit-image python -I scripts/head_v2.py
"""
import copy
import json
import math
import shutil
import sys
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image
from scipy.spatial import Delaunay, cKDTree
from skimage.measure import approximate_polygon, find_contours

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
sys.path.insert(0, str(HERE))
import rigmap  # noqa: E402

GEN = ROOT / "generated"
SP = ROOT / "spine"
CROP0, CROPK = (100, 0), 2
d = rigmap.load(SP / "anim_source.json")
W = rigmap.bone_world(d)
SK = d["skeleton"]
RW, RH = 807, 1181                                   # render size of the setup export


def matte(name, thr_lo=170, thr_hi=248, fill=True):
    g = np.asarray(Image.open(GEN / name).convert("RGB")).astype(float)
    wt = g.min(2)
    a = np.clip((thr_hi - wt) / (thr_hi - thr_lo), 0, 1)
    # keep only what is enclosed by / connected to real ink (drop paper noise)
    a[nd.binary_opening(a > 0.05, iterations=1) == 0] = 0
    # inside the outline everything is opaque (pale skin / eye whites are not see-through); only the outer rim is soft
    solid = nd.binary_fill_holes(a > 0.5) if fill else (a > 0.5)
    inner = nd.binary_erosion(solid, iterations=2)
    a = np.where(inner, 1.0, np.where(solid, np.maximum(a, 0.6), a))
    a1 = np.clip(a, 1e-3, 1)[..., None]
    rgb = np.where(inner[..., None], g, np.clip((g - 255 * (1 - a1)) / a1, 0, 255))
    im = Image.fromarray(np.dstack([rgb, a * 255]).astype(np.uint8), "RGBA")
    # crop space -> render space
    full = Image.new("RGBA", (RW, RH))
    small = im.resize((im.width // CROPK, im.height // CROPK), Image.LANCZOS)
    full.alpha_composite(small, CROP0)
    return np.asarray(full).copy()


def keep_components(arr, min_px):
    lab, n = nd.label(arr[..., 3] > 40)
    sizes = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
    keep = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s >= min_px])
    keep = nd.binary_dilation(keep, iterations=2)
    arr[..., 3] = np.where(keep, arr[..., 3], 0)
    return arr


def render_to_world(X, Y):
    return X + SK["x"], SK["y"] + SK["height"] - Y


def world_to_local(bone, x, y):
    a, b, c, dd, wx, wy = W[bone]
    det = a * dd - b * c
    x, y = x - wx, y - wy
    return (dd * x - b * y) / det, (-c * x + a * y) / det


def set_region(slot, att, arr, pad=4):
    """arr: RGBA in render space. writes images/<att>.png and updates the region attachment"""
    ys, xs = np.where(arr[..., 3] > 8)
    x0, y0, x1, y1 = xs.min() - pad, ys.min() - pad, xs.max() + 1 + pad, ys.max() + 1 + pad
    Image.fromarray(arr[y0:y1, x0:x1], "RGBA").save(SP / "images" / f"{att}.png")
    A = d["skins"][0]["attachments"][slot][att]
    bone = rigmap.slot_bone(d, slot)
    cx, cy = render_to_world((x0 + x1) / 2, (y0 + y1) / 2)
    lx, ly = world_to_local(bone, cx, cy)
    A.update(x=round(float(lx), 2), y=round(float(ly), 2), width=int(x1 - x0), height=int(y1 - y0))
    return (x0, y0, x1, y1)


def old_mesh_world(A):
    """weighted mesh -> per vertex: world pos, [(bone index, weight)]"""
    v = A["vertices"]; i = 0; out = []
    while i < len(v):
        n = int(v[i]); i += 1
        px = py = 0.0; ws = []
        for _ in range(n):
            bi, lx, ly, w = int(v[i]), v[i + 1], v[i + 2], v[i + 3]; i += 4
            a, b, c, dd, wx, wy = W[d["bones"][bi]["name"]]
            px += w * (a * lx + b * ly + wx); py += w * (c * lx + dd * ly + wy)
            ws.append((bi, w))
        out.append(((px, py), ws))
    return out


def set_hair_mesh(arr, pad=6):
    ys, xs = np.where(arr[..., 3] > 8)
    x0, y0, x1, y1 = xs.min() - pad, ys.min() - pad, xs.max() + 1 + pad, ys.max() + 1 + pad
    img = arr[y0:y1, x0:x1]
    Image.fromarray(img, "RGBA").save(SP / "images" / "hair_back.png")
    h, w = img.shape[:2]
    m = nd.binary_dilation(img[..., 3] > 8, iterations=4)
    m = nd.binary_fill_holes(m)
    lab, n = nd.label(m)
    big = np.argmax(nd.sum(np.ones_like(lab), lab, range(1, n + 1))) + 1
    m = lab == big
    c = max(find_contours(np.pad(m, 1).astype(float), 0.5), key=len) - 1        # (row, col)
    poly = approximate_polygon(c, tolerance=2.5)[:-1]
    hull = [(float(np.clip(p[1], 0, w)), float(np.clip(p[0], 0, h))) for p in poly]
    inner = [(float(x), float(y)) for y in range(20, h, 34) for x in range(20, w, 34)
             if nd.binary_erosion(m, iterations=12)[y, x]]
    pts = np.array(hull + inner)
    tri = Delaunay(pts)
    tris = []
    for t in tri.simplices:
        cx, cy = pts[t].mean(0)
        # centroid inside, and the edge midpoints inside (avoids triangles bridging concave gaps)
        mids = [(pts[t[i]] + pts[t[(i + 1) % 3]]) / 2 for i in range(3)]
        if all(m[int(min(max(q[1], 0), h - 1)), int(min(max(q[0], 0), w - 1))] for q in [(cx, cy)] + mids):
            tris += [int(i) for i in t]
    # drop vertices no triangle uses (Spine fails on an unused hull vertex), keep hull first and in order
    used = sorted(set(tris))
    remap = {o: i for i, o in enumerate(used)}
    nh = sum(1 for o in used if o < len(hull))
    pts = pts[used]; tris = [remap[i] for i in tris]; hull = hull[:nh] if nh == len(hull) else [None] * nh
    A = d["skins"][0]["attachments"]["hair_back"]["hair_back"]
    old = old_mesh_world(A)
    tree = cKDTree(np.array([o[0] for o in old]))
    verts, uvs = [], []
    for (u, v) in pts:
        wx, wy = render_to_world(x0 + u, y0 + v)
        dist, idx = tree.query((wx, wy), k=3)
        acc = {}
        for dd_, ii in zip(np.atleast_1d(dist), np.atleast_1d(idx)):
            for bi, wgt in old[ii][1]:
                acc[bi] = acc.get(bi, 0) + wgt / max(dd_, 1.0)
        top = sorted(sorted(acc.items(), key=lambda kv: -kv[1])[:4])     # Spine needs bone indices ascending per vertex
        s = sum(wv for _, wv in top)
        verts.append(len(top))
        for bi, wv in top:
            lx, ly = world_to_local(d["bones"][bi]["name"], wx, wy)
            verts += [bi, round(lx, 2), round(ly, 2), round(wv / s, 5)]
        uvs += [round(u / w, 6), round(v / h, 6)]
    A.update(uvs=[float(q) for q in uvs], vertices=[float(q) if isinstance(q, (float, np.floating)) else int(q) for q in verts], triangles=tris, hull=len(hull), width=int(w), height=int(h))
    nh = len(hull)
    A["edges"] = [q for i in range(nh) for q in (i * 2, ((i + 1) % nh) * 2)]     # hull edges (editor data)
    print("hair_back mesh:", len(pts), "verts (hull", len(hull), ")", len(tris) // 3, "triangles", (w, h))


def main():
    (SP / "images").mkdir(parents=True, exist_ok=True)
    for f in (ROOT / "parts").glob("*.png"):                     # body / costume parts from the first pass
        shutil.copy(f, SP / "images" / f.name)
    shutil.copy(Path.home() / "Pictures/spine/arm_bent_15.png", SP / "images" / "arm_bent_15.png")
    face = keep_components(matte("face_bald_gen.png"), 2000)
    hair = keep_components(matte("hair_only_gen.png", fill=False), 300)
    em = keep_components(matte("eyes_mouth_gen.png"), 30)
    ec = keep_components(matte("eyes_closed_gen.png"), 30)
    set_region("face", "face", face)
    F = nd.binary_dilation(face[..., 3] > 128, iterations=4)
    # front hair = what the finished head (head_girl_gen) shows as hair on top of the bald head: there it matches the
    # hair-only image and differs from the bald face; its pixels come from the finished head
    def to_render(name):
        g = Image.open(GEN / name).convert("RGB")
        g = g.resize((g.width // CROPK, g.height // CROPK), Image.LANCZOS)
        full = np.full((RH, RW, 3), 255.0); full[CROP0[1]:CROP0[1] + g.height, CROP0[0]:CROP0[0] + g.width] = np.asarray(g)
        return full
    HG, HO, FB = to_render("head_girl_gen.png"), to_render("hair_only_gen.png"), to_render("face_bald_gen.png")
    dh = np.abs(HG - HO).mean(2); dfc = np.abs(HG - FB).mean(2)
    # front hair = what the finished head (HG) shows as HAIR over / next to the bald head. Colour test on HG itself
    # (the hair-only redraw is shifted ~10 px at the side locks, so it cannot be used for this):
    # hair = brown / chestnut (g < .78 r, b <= 1.15 g, not too bright), not the red scarf, and different from the
    # bald face there (ear / blush / skin match the bald face); dark outline pixels next to hair count as hair.
    r, gg, b = HG[..., 0], HG[..., 1], HG[..., 2]
    lum = HG.mean(2)
    red = (r > 50) & (r > 1.8 * gg) & (b >= 0.95 * gg)                 # scarf incl. its dark folds (b ~ g, hair b < g)
    skinish = (r > 185) & (gg > 120) & (b > 0.75 * gg)                  # ear shading / skin (hair highlights have low b)
    hairc = (gg < 0.78 * r) & (b <= 1.15 * gg + 8) & (lum < 190) & (lum > 25) & ~red & ~skinish
    hairc &= (dfc > 30) & ~nd.binary_dilation(em[..., 3] > 40, iterations=3)
    hairc = nd.binary_opening(hairc, iterations=1)
    dark = (lum < 70) & nd.binary_dilation(hairc, iterations=3) & (dfc > 30) & ~nd.binary_dilation(red, iterations=2)
    m = hairc | dark
    lab, n = nd.label(m)
    sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
    m = np.isin(lab, [i + 1 for i, v in enumerate(sz) if v >= 300])
    near = nd.binary_dilation(F, iterations=30)                     # side lock tips hang a little below the jaw
    front = m & near
    front = nd.binary_fill_holes(nd.binary_closing(np.pad(front, 6), iterations=4))[6:-6, 6:-6] & near
    # filling closes over the ear and thin skin slivers under the bangs: take back whatever is skin, scarf or
    # identical to the bald face
    skin_like = (r > 185) & (gg > 120) & (b > 0.75 * gg)
    front &= ~(nd.binary_opening(skin_like | red | ((dfc <= 30) & (lum > 70)), iterations=1))
    front = front & nd.binary_dilation(nd.binary_opening(front, iterations=3), iterations=3)   # drop 1-3 px slivers
    # under the chin the jaw / neck shading is orange-brown like hair highlights: there only dark hair counts
    mys = np.where(em[..., 3] > 40)[0]
    yy_ = np.arange(RH)[:, None]
    neck = F & (yy_ > mys.max()) & (lum > 110)
    front &= ~neck
    lab, n = nd.label(front)
    sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
    front = np.isin(lab, [i + 1 for i, v in enumerate(sz) if v >= 300])
    soft = np.clip(nd.gaussian_filter(front.astype(float), 1.0) * 1.5 - 0.25, 0, 1)
    # outside the head (far from F) the cut is through the hair mass: fade it, the back hair underneath matches
    hf = np.dstack([HG, soft * 255]).astype(np.uint8)
    set_region("hair_front", "hair_front", hf)
    # where the finished head shows hair, the back hair takes those exact pixels (no seam with the front hair)
    shown = (dh < 38) & (hair[..., 3] > 128)
    hair[..., :3] = np.where(shown[..., None], HG.astype(np.uint8), hair[..., :3])
    set_hair_mesh(hair)
    # eyes / mouth: split by connected groups, left eye = leftmost, mouth = lowest
    lab, n = nd.label(nd.binary_dilation(em[..., 3] > 40, iterations=8))
    comps = sorted([(nd.center_of_mass(lab == i), i) for i in range(1, n + 1)], key=lambda t: t[0][0])
    sizes = {i: (lab == i).sum() for _, i in comps}
    comps = [c for c in comps if sizes[c[1]] > 200]
    mouth = max(comps, key=lambda t: t[0][0]); eyes = sorted([c for c in comps if c is not mouth], key=lambda t: t[0][1])[:2]
    for (cm, i), att in zip(eyes, ["eye_open_L", "eye_open_R"]):
        part = em.copy(); part[..., 3] = np.where(lab == i, part[..., 3], 0); set_region(att, att, part)
    part = em.copy(); part[..., 3] = np.where(lab == mouth[1], part[..., 3], 0); set_region("mouth", "mouth", part)
    lab, n = nd.label(nd.binary_dilation(ec[..., 3] > 40, iterations=8))
    comps = sorted([(nd.center_of_mass(lab == i), i) for i in range(1, n + 1) if (lab == i).sum() > 150], key=lambda t: t[0][1])[:2]
    for (cm, i), att in zip(comps, ["eye_close_L", "eye_close_R"]):
        part = ec.copy(); part[..., 3] = np.where(lab == i, part[..., 3], 0); set_region(att, att, part)
    d["skeleton"]["images"] = "./images/"
    json.dump(d, open(SP / "anim_female.json", "w"))
    print("wrote", SP / "anim_female.json")


if __name__ == "__main__":
    main()
