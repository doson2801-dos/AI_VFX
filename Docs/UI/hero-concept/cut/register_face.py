"""Register the bald-head fill (face_fill_gen.png) under the face and write cut/full/head.png. Same idea as register_fill.py."""
import json
from pathlib import Path
import numpy as np, scipy.ndimage as nd
from PIL import Image
HERE = Path(__file__).resolve().parent
L = json.load(open(HERE / "face_fill_layout.json")); x0, y0, x1, y1 = L["bbox"]; left, top = L["left"], L["top"]
inp = Image.open(HERE / "face_fill_in.png"); gen = Image.open(HERE / "face_fill_gen.png").convert("RGB")
k = gen.width / inp.width
g = np.asarray(gen).astype(float); ga = ~((g.min(2) >= 236) & (g.max(2) - g.min(2) < 18))
meta = json.load(open(HERE / "parts.json")); W, H = meta["size"]
v = np.asarray(Image.open(HERE / "visible" / "head.png")).astype(float)
o = v[y0:y1, x0:x1]; ys, xs = np.nonzero(o[..., 3] > 0)
sel = np.random.default_rng(0).choice(len(ys), min(5000, len(ys)), replace=False); ys, xs = ys[sel], xs[sel]; oc = o[ys, xs, :3]
best = None
for s in np.arange(0.9, 1.11, 0.01):
    for oy in range(-40, 41, 2):
        for ox in range(-40, 41, 2):
            gx = np.round((left + xs * s) * k + ox).astype(int); gy = np.round((top + ys * s) * k + oy).astype(int)
            ok = (gx >= 0) & (gy >= 0) & (gx < gen.width) & (gy < gen.height)
            d = np.full(len(xs), 255.0); d[ok] = np.abs(g[gy[ok], gx[ok]] - oc[ok]).mean(1)
            if best is None or d.mean() < best[0]: best = (d.mean(), s, ox, oy)
e, s, ox, oy = best; print("face fit", round(e, 1), round(s, 3), ox, oy)
# resample the whole gen canvas into concept space
X0, Y0 = x0 - left, y0 - top; bw, bh = inp.width, inp.height
YY, XX = np.mgrid[0:bh, 0:bw]
gx = np.clip(np.round((left + (XX - left) * s) * k + ox).astype(int), 0, gen.width - 1)
gy = np.clip(np.round((top + (YY - top) * s) * k + oy).astype(int), 0, gen.height - 1)
fa = nd.gaussian_filter(nd.binary_opening(ga, iterations=1)[gy, gx].astype(float), 0.6)
piece = Image.fromarray(np.dstack([g[gy, gx], fa * 255]).astype(np.uint8), "RGBA")
full = Image.new("RGBA", (W, H)); full.paste(piece, (X0, Y0))
# keep the fill only under the parts in front of the face (hair, eyes, ponytail...), never over the scarf / blade
order = meta["order_front_to_back"]
front = np.zeros((H, W), bool)
for n in order[:order.index("head")]:
    front |= np.asarray(Image.open(HERE / "visible" / f"{n}.png"))[..., 3] > 0
front = nd.binary_dilation(front, iterations=2)
fa_full = np.asarray(full)[..., 3].astype(float) * front
full = Image.fromarray(np.dstack([np.asarray(full)[..., :3], fa_full.astype(np.uint8)]), "RGBA")
full.alpha_composite(Image.open(HERE / "visible" / "head.png"))
full.save(HERE / "full" / "head.png")

# eyes: open = the concept cut; closed = the blink edit (face_closed_gen.png over face_crop.png at concept px 180,440),
# cut with the same rule (not skin, inside the eye box) so the closed lids are not clipped by the open-eye shape
cg = Image.open(HERE / "face_closed_gen.png").convert("RGB").resize((440, 340), Image.LANCZOS)
canvas = Image.new("RGB", (W, H), "white"); canvas.paste(cg, (180, 440))
c = np.asarray(canvas).astype(int); Rc, Gc, Bc = c[..., 0], c[..., 1], c[..., 2]
skin_c = (Rc > 200) & (Gc > 130) & (Bc > 90) & (Rc - Bc > 45) & (c.min(2) < 235)
hair_full = np.asarray(Image.open(HERE / "visible" / "hair.png"))[..., 3] > 0
for side, box in (("L", (240, 585, 325, 680)), ("R", (355, 520, 510, 665))):
    op = Image.open(HERE / "visible" / f"eye_{side}.png"); op.save(HERE / "full" / f"eye_open_{side}.png")
    x0b, y0b, x1b, y1b = box
    m = np.zeros((H, W), bool); m[y0b:y1b, x0b:x1b] = True
    m &= ~nd.binary_erosion(skin_c, iterations=1) & ~hair_full
    white = (c.min(2) > 225)
    yy = np.arange(H)[:, None]
    m &= ~(white & ((yy < 632) if side == "R" else True))   # no leftover eye white in the blink (cheek glint stays)
    m = nd.binary_opening(m, iterations=1)
    a = (nd.gaussian_filter(m.astype(float), 0.5) * 255).astype(np.uint8)
    Image.fromarray(np.dstack([c.astype(np.uint8), a]), "RGBA").save(HERE / "full" / f"eye_closed_{side}.png")
print("eyes done")
