import sys, json
import numpy as np, scipy.ndimage as nd
from PIL import Image
src, outdir = sys.argv[1], sys.argv[2]
im = np.array(Image.open(src).convert("RGB")).astype(int)
mn, mx = im.min(2), im.max(2)
near = (mn >= 236) & ((mx - mn) < 16)
lab, n = nd.label(near)
edge = set(np.unique(np.r_[lab[0], lab[-1], lab[:, 0], lab[:, -1]])) - {0}
bg = np.isin(lab, list(edge))
fg = ~bg
grp, g = nd.label(nd.binary_dilation(fg, iterations=7))
out = []
for i, sl in enumerate(nd.find_objects(grp), 1):
    m = (grp[sl] == i) & fg[sl]
    if m.sum() < 400: continue
    a = (nd.gaussian_filter(nd.binary_erosion(m, iterations=1).astype(float), 0.7) * 255).astype(np.uint8)
    rgba = np.dstack([im[sl].astype(np.uint8), a])
    y0, x0 = sl[0].start, sl[1].start
    out.append(dict(x=int(x0), y=int(y0), w=int(m.shape[1]), h=int(m.shape[0]), img=rgba))
out.sort(key=lambda o: (o["y"] // 150, o["x"]))
meta = []
for k, o in enumerate(out):
    name = f"part_{k:02d}.png"
    Image.fromarray(o.pop("img"), "RGBA").save(f"{outdir}/{name}")
    meta.append(dict(file=name, **o))
json.dump(meta, open(f"{outdir}/raw_parts.json", "w"), indent=1)
print(im.shape, len(meta)); [print(m) for m in meta]
