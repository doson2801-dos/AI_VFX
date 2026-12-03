# Cut the eyeless head to the old head's size and test-fit the eye / mouth parts (template match on the old head).
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
old = Image.open("anim/head_with_eyes.png"); old.load()  # head.png = eyeless head cut to this size
w = Image.open("generated/head_noeyes.png").convert("RGB").resize((old.width + 40, old.height + 40), Image.LANCZOS)
r, g, b = w.split()
mn = ImageChops.darker(ImageChops.darker(r, g), b); mx = ImageChops.lighter(ImageChops.lighter(r, g), b)
near = ImageChops.multiply(mn.point(lambda v: 255 if v >= 236 else 0), ImageChops.subtract(mx, mn).point(lambda v: 255 if v < 16 else 0))
for p in [(0, 0), (w.width - 1, 0), (0, w.height - 1), (w.width - 1, w.height - 1)]:
    if near.getpixel(p) == 255: ImageDraw.floodfill(near, p, 128)
a = near.point(lambda v: 0 if v == 128 else 255).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.7))
w.putalpha(a); new = w.crop((20, 20, 20 + old.width, 20 + old.height))
new.save("anim/head.png")
O = np.asarray(old.convert("RGB")).astype(float)
def fit(part):
    P = Image.open(f"anim/{part}.png"); pa = np.asarray(P).astype(float); m = pa[..., 3:] / 255
    best = None
    for y in range(0, O.shape[0] - P.height):
        for x in range(0, O.shape[1] - P.width):
            d = (((O[y:y + P.height, x:x + P.width] - pa[..., :3]) ** 2) * m).sum()
            if best is None or d < best[0]: best = (d, x, y)
    return P, best[1], best[2]
out = {}
for mode in ("open", "closed"):
    c = new.copy()
    for part in (f"eye_{mode}_L", f"eye_{mode}_R"):
        P, x, y = fit(part if mode == "open" else part.replace("closed", "open"))
        if mode == "closed":
            Q = Image.open(f"anim/{part}.png"); x += (P.width - Q.width) // 2; y += P.height - Q.height - 8; P = Q
        c.alpha_composite(P, (x, y)); out[part] = (x, y)
    c.save(f"anim/_test_face_{mode}.png")
print(out)
