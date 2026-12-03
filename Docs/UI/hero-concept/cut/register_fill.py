"""Register each AI-completed piece (fill_sheet_gen.png) onto the concept and keep only the hidden areas.

The ChatGPT edit moves / rescales pieces a little, so every piece is matched by scale + offset against its visible
concept pixels (min colour difference). Fill pixels are only kept where a part in front covered this one (so the
silhouette never grows into the background); the concept pixels always stay on top.
usage (from Docs/UI/hero-concept/): uv run --no-project --with pillow --with numpy --with scipy python -I cut/register_fill.py
"""
import json
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image

HERE = Path(__file__).resolve().parent
lay = json.load(open(HERE / "fill_layout.json"))
meta = json.load(open(HERE / "parts.json"))
ORDER = meta["order_front_to_back"]
SW, SH = lay["size"]
gen = Image.open(HERE / "fill_sheet_gen.png").convert("RGB")
k = gen.width / SW                                   # gen px per sheet px
g = np.asarray(gen).astype(float)
g_alpha = ~((g.min(2) >= 236) & (g.max(2) - g.min(2) < 18))
g_alpha = nd.binary_opening(g_alpha, iterations=1)

W, H = meta["size"]
P = 300   # pad so sheet boxes that start outside the canvas still slice
vis = {n: np.pad(np.asarray(Image.open(HERE / "visible" / f"{n}.png")), ((P, P), (P, P), (0, 0))) for n in ORDER}
front_of = {}
acc = np.zeros((H + 2 * P, W + 2 * P), bool)
for n in ORDER:
    front_of[n] = acc.copy()
    acc |= vis[n][..., 3] > 0

WHOLE = {"weapon"}
SKIP = set()
TARGET = {"head": "hair"}   # sheet piece "head" (hair + face) fills the hair; the face gets its own fill            # take the whole generated piece (it is redrawn complete), still registered
(HERE / "full").mkdir(exist_ok=True)
report = {}
for n, b in lay["boxes"].items():
    if n in SKIP:
        continue
    sheet_name, n = n, TARGET.get(n, n)
    x0, y0, x1, y1 = b["src"]; dx, dy = b["dst"]
    o = vis[n][y0 + P:y1 + P, x0 + P:x1 + P].astype(float)          # concept crop (RGBA) in its sheet box
    om = o[..., 3] > 0
    bw, bh = x1 - x0, y1 - y0
    best = None
    # search: scale s (sheet px -> gen px = k*s), offset (ox, oy) in gen px around the expected box
    ys, xs = np.nonzero(om)
    sel = np.random.default_rng(0).choice(len(ys), min(4000, len(ys)), replace=False)
    ys, xs = ys[sel], xs[sel]
    oc = o[ys, xs, :3]
    for s in np.arange(0.96, 1.041, 0.01):   # the edit keeps the layout: search near identity only
        for oy in range(-18, 19, 2):
            for ox in range(-18, 19, 2):
                gx = np.round((dx + xs * s) * k + ox).astype(int); gy = np.round((dy + ys * s) * k + oy).astype(int)
                ok = (gx >= 0) & (gy >= 0) & (gx < gen.width) & (gy < gen.height)
                d = np.full(len(xs), 255.0)
                d[ok] = np.abs(g[gy[ok], gx[ok]] - oc[ok]).mean(1)
                e = d.mean()
                if best is None or e < best[0]:
                    best = (e, s, ox, oy)
    e, s, ox, oy = best
    # refine at 1 px
    for s2 in np.arange(s - 0.02, s + 0.021, 0.005):
        for oy2 in range(oy - 3, oy + 4):
            for ox2 in range(ox - 3, ox + 4):
                gx = np.round((dx + xs * s2) * k + ox2).astype(int); gy = np.round((dy + ys * s2) * k + oy2).astype(int)
                ok = (gx >= 0) & (gy >= 0) & (gx < gen.width) & (gy < gen.height)
                d = np.full(len(xs), 255.0); d[ok] = np.abs(g[gy[ok], gx[ok]] - oc[ok]).mean(1)
                if d.mean() < best[0]:
                    best = (d.mean(), s2, ox2, oy2)
    e, s, ox, oy = best
    report[n] = dict(err=round(float(e), 1), scale=round(float(s), 3), ox=ox, oy=oy)
    # resample the gen piece into concept space over the padded box
    YY, XX = np.mgrid[0:bh, 0:bw]
    gx = np.clip(np.round((dx + XX * s) * k + ox).astype(int), 0, gen.width - 1)
    gy = np.clip(np.round((dy + YY * s) * k + oy).astype(int), 0, gen.height - 1)
    fill_rgb = g[gy, gx]; fill_a = g_alpha[gy, gx]
    # palette guard: fill pixels must look like this part (outlines always pass)
    vis_px = o[..., :3][o[..., 3] > 0]
    pal = vis_px[np.random.default_rng(1).choice(len(vis_px), min(3000, len(vis_px)), replace=False)]
    fr = fill_rgb.reshape(-1, 3)
    dmin = np.full(len(fr), 1e9)
    for c0 in range(0, len(pal), 500):
        d = ((fr[:, None, :] - pal[None, c0:c0 + 500, :]) ** 2).sum(2).min(1)
        dmin = np.minimum(dmin, d)
    lum = fr @ np.array([0.3, 0.59, 0.11])
    like = ((dmin < 40 ** 2) | (lum < 60)).reshape(fill_a.shape)
    fill_a &= like
    fill_a = nd.binary_opening(fill_a, iterations=1)
    if n not in WHOLE:
        allowed = front_of[n][y0 + P:y1 + P, x0 + P:x1 + P] | (o[..., 3] > 0)
        allowed = nd.binary_dilation(allowed, iterations=2)
        fill_a &= allowed
    a = nd.gaussian_filter(fill_a.astype(float), 0.6)
    piece = np.dstack([fill_rgb, a * 255]).astype(np.uint8)
    pimg = Image.fromarray(piece, "RGBA")
    pimg.alpha_composite(Image.fromarray(o.astype(np.uint8), "RGBA"))   # concept pixels always on top
    full = Image.new("RGBA", (W, H)); full.paste(pimg, (x0, y0))
    full.save(HERE / "full" / f"{n}.png")
for n in ORDER:          # parts without fill: visible pixels as they are
    if n not in set(TARGET.get(b, b) for b in lay["boxes"]) and n not in ("eye_L", "eye_R"):
        Image.fromarray(vis[n][P:-P, P:-P], "RGBA").save(HERE / "full" / f"{n}.png")
json.dump(report, open(HERE / "register_report.json", "w"), indent=1)
print(report)
