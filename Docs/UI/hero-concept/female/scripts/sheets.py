"""Female asset from the art lead's male parts (~/Pictures, copied to female/source_parts/).

Every part keeps its exact file size and outline (alpha), so the new PNGs drop into the existing Spine rig (meshes too).
  make : lay the parts on 3 white sheets (native pixel size) -> generated/sheet_<name>.png + sheet_layout.json
  cut  : after ChatGPT redraws a sheet (generated/sheet_<name>_gen.png), register each part (shift / scale search),
         take its pixels, clip to the ORIGINAL alpha -> parts/<part>.png (same size as the source part)
usage (from Docs/UI/hero-concept/female/):
  uv run --no-project --with pillow --with numpy --with scipy python -I scripts/sheets.py make|cut
"""
import json
import sys
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "source_parts"
GEN = ROOT / "generated"
OUT = ROOT / "parts"
SHEETS = {  # name: (canvas, rows of parts)
    "head": ((1536, 1024), [["hair_back", "hair_front", "face"],
                            ["eye_open_L", "eye_open_R", "eye_close_L", "eye_close_R", "mouth"]]),
    "cloth": ((1536, 1024), [["clt4", "clt3", "scarf_tail", "torso"],
                             ["hips", "clt1", "clt2", "belt_gourd", "scarf_neck", "belt_2"],
                             ["scrarf_2", "shoulder"]]),
    "limbs": ((1536, 1024), [["left_hand", "right_hand", "left_leg", "right_leg", "Layer 1", "hold"]]),
}
KEEP = ["weapon_dadao"]   # copied unchanged
# face features: ChatGPT redraws them with a new shape (lashes etc.) and moves them a little, so they are not clipped
# to the old outline: the new piece is matted from white, fitted inside the old canvas and centred on the old centroid
# cloth parts: the old torn holes inside the outline are filled (new design has no holes); outer outline unchanged
FILL_HOLES = ["clt1", "clt2", "clt3", "clt4", "torso", "hips", "left_leg", "right_leg", "scarf_tail"]
FREE = ["eye_open_L", "eye_open_R", "eye_close_L", "eye_close_R", "mouth"]


def make():
    lay = {}
    for name, ((W, H), rows) in SHEETS.items():
        sheet = Image.new("RGBA", (W, H), "white")
        ims = [[Image.open(SRC / f"{p}.png").convert("RGBA") for p in r] for r in rows]
        tot_h = sum(max(i.height for i in r) for r in ims)
        gy = (H - tot_h) // (len(rows) + 1)
        y = gy
        for r, ri in zip(rows, ims):
            rw = sum(i.width for i in ri)
            gx = (W - rw) // (len(ri) + 1)
            assert gx >= 20 and gy >= 20, (name, gx, gy)
            x = gx
            rh = max(i.height for i in ri)
            for p, im in zip(r, ri):
                py = y + (rh - im.height) // 2
                sheet.alpha_composite(im, (x, py))
                lay[p] = dict(sheet=name, x=x, y=py, w=im.width, h=im.height)
                x += im.width + gx
            y += rh + gy
        sheet.convert("RGB").save(GEN / f"sheet_{name}.png")
        print(name, "ok")
    json.dump(lay, open(GEN / "sheet_layout.json", "w"), indent=1)


def cut():
    lay = json.load(open(GEN / "sheet_layout.json"))
    OUT.mkdir(exist_ok=True)
    gens = {}
    for p, L in lay.items():
        gp = GEN / f"sheet_{L['sheet']}_gen.png"
        if not gp.exists():
            continue
        if L["sheet"] not in gens:
            g = Image.open(gp).convert("RGB")
            W, H = SHEETS[L["sheet"]][0]
            if g.size != (W, H):
                g = g.resize((W, H), Image.LANCZOS)
            gens[L["sheet"]] = np.asarray(g).astype(float)
        G = gens[L["sheet"]]
        src = np.asarray(Image.open(SRC / f"{p}.png").convert("RGBA")).astype(float)
        A = src[..., 3]
        if p in FREE:
            free(p, L, G, A)
            continue
        m = A > 128
        # register on the silhouette: gen "not white" mask vs source alpha, search shift + scale
        best = None
        for s in (0.97, 0.985, 1.0, 1.015, 1.03):
            for dx in range(-24, 25, 2):
                for dy in range(-24, 25, 2):
                    w, h = int(round(L["w"] * s)), int(round(L["h"] * s))
                    cx, cy = L["x"] + L["w"] / 2 + dx, L["y"] + L["h"] / 2 + dy
                    x0, y0 = int(round(cx - w / 2)), int(round(cy - h / 2))
                    if x0 < 0 or y0 < 0 or x0 + w > G.shape[1] or y0 + h > G.shape[0]:
                        continue
                    crop = G[y0:y0 + h, x0:x0 + w]
                    nw = crop.min(2) < 236
                    nwr = np.asarray(Image.fromarray(nw.astype(np.uint8) * 255).resize((L["w"], L["h"]), Image.NEAREST)) > 0
                    iou = (nwr & m).sum() / max((nwr | m).sum(), 1)
                    if best is None or iou > best[0]:
                        best = (iou, x0, y0, w, h)
        iou, x0, y0, w, h = best
        crop = Image.fromarray(G[y0:y0 + h, x0:x0 + w].astype(np.uint8)).resize((L["w"], L["h"]), Image.LANCZOS)
        g = np.asarray(crop).astype(float)
        # outline comes from the NEW drawing (matte from white, inside the outline always opaque, soft rim);
        # the old alpha only bounds it (+6 px) and keeps intended fades (wrist / sleeve ends)
        wt = g.min(2)
        a = np.clip((248 - wt) / (248 - 170), 0, 1)
        solid = nd.binary_fill_holes(a > 0.5)
        inner = nd.binary_erosion(solid, iterations=2)
        a = np.where(inner, 1.0, np.where(solid, np.maximum(a, 0.6), a))
        old = nd.maximum_filter(A, size=13) / 255.0
        a = a * old
        lab, n = nd.label(a > 0.2)
        if n > 1:                                                     # drop specks of other parts / paper noise
            sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
            keep = np.isin(lab, [i + 1 for i, v in enumerate(sz) if v >= max(40, 0.02 * sz.max())])
            a = a * nd.binary_dilation(keep, iterations=2)
        a1 = np.clip(a, 1e-3, 1)[..., None]
        rgb = np.where(inner[..., None], g, np.clip((g - 255 * (1 - a1)) / a1, 0, 255))
        out = np.dstack([rgb, a * 255]).astype(np.uint8)
        hole = np.zeros(1)
        Image.fromarray(out, "RGBA").save(OUT / f"{p}.png")
        print(f"{p:14s} iou {iou:.3f} shift ({x0 - L['x']},{y0 - L['y']}) scale {w / L['w']:.3f} holes {hole.sum()}")
    for p in KEEP:
        Image.open(SRC / f"{p}.png").save(OUT / f"{p}.png")


def free(p, L, G, A):
    pad = 60
    x0, y0 = max(L["x"] - pad, 0), max(L["y"] - pad, 0)
    win = G[y0:L["y"] + L["h"] + pad, x0:L["x"] + L["w"] + pad]
    ink = win.min(2) < 230
    lab, n = nd.label(nd.binary_dilation(ink, iterations=6))
    cy, cx = L["h"] / 2 + L["y"] - y0, L["w"] / 2 + L["x"] - x0
    # the component nearest to where the part should be
    best = min(range(1, n + 1), key=lambda i: np.hypot(*(np.array(nd.center_of_mass(lab == i)) - (cy, cx))))
    m = lab == best
    ys, xs = np.where(m & ink)
    crop = win[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    wt = crop.min(2)
    a = np.clip((250 - wt) / (250 - 170), 0, 1)                    # soft matte from white
    a1 = np.clip(a, 1e-3, 1)[..., None]
    rgb = np.clip((crop - 255 * (1 - a1)) / a1, 0, 255)
    piece = Image.fromarray(np.dstack([rgb, a * 255]).astype(np.uint8), "RGBA")
    # old visible size -> fit the new piece to the old bbox (keep aspect)
    oy, ox = np.where(A > 40)
    ow, oh = ox.max() - ox.min() + 1, oy.max() - oy.min() + 1
    s = min(ow / piece.width, oh / piece.height, (L["w"] - 2) / piece.width, (L["h"] - 2) / piece.height) * 1.0
    s = max(s, min(ow * 0.9 / piece.width, (L["w"] - 2) / piece.width, (L["h"] - 2) / piece.height))
    piece = piece.resize((max(1, round(piece.width * s)), max(1, round(piece.height * s))), Image.LANCZOS)
    ccy, ccx = nd.center_of_mass(A)
    out = Image.new("RGBA", (L["w"], L["h"]))
    px = int(round(min(max(ccx - piece.width / 2, 0), L["w"] - piece.width)))
    py = int(round(min(max(ccy - piece.height / 2, 0), L["h"] - piece.height)))
    out.alpha_composite(piece, (px, py))
    out.save(OUT / f"{p}.png")
    print(f"{p:14s} free piece {piece.size} in {L['w']}x{L['h']} (old visible {ow}x{oh})")


if __name__ == "__main__":
    {"make": make, "cut": cut}[sys.argv[1]]()
