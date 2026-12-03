"""Demo pose: ChatGPT body (sprite/gen/demo/demo_hold_a.png) + the REAL dao from the approved layers (layers/dao.png).
Art lead (arrow sketch): the blade goes from the fist diagonally DOWN and FORWARD (to the right) in front of the hakama,
cutting edge down. ChatGPT's own short sword is cut away; the dao is rotated in on the grip, drawn over the body,
and the fist is drawn back on top. Canvas widened to the right for the long blade.
usage (from kimono_b/): uv run --no-project --with pillow --with numpy --with scipy python -I scripts/demo_dao.py
"""
import math
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
D = ROOT / "sprite" / "gen" / "demo"
PAD_R = 140
GRIP = (322, 652)             # fist centre (demo px)
ANGLE = 35.0                  # blade direction, degrees below horizontal, pointing right (forward)
# layers/dao.png mirrored so the cutting edge faces down after the turn: grip (hilt middle), tip
L_GRIP, L_TIP = (45, 100), (186, 612)   # not mirrored: the curved cutting edge ends up facing down

g = np.asarray(Image.open(D / "demo_hold_a.png").convert("RGB")).astype(float)
wt = g.min(2)
a = np.clip((248 - wt) / (248 - 170), 0, 1)
solid = nd.binary_fill_holes(a > 0.5)
a = np.where(nd.binary_erosion(solid, iterations=2), 1.0, np.where(solid, np.maximum(a, 0.6), a))
yy, xx = np.mgrid[0:g.shape[0], 0:g.shape[1]]
a[(xx < 300) & (yy > 600) & (yy < 830)] = 0                 # ChatGPT's short blade + guard (on white)
g0 = g.copy()
a[(xx < 310) & (yy > 684) & (yy < 760) & ~((g[..., 0] > 190) & (g[..., 0] > g[..., 2] + 25))] = 0   # guard edge below the fist (not skin)
# ChatGPT's hilt end / pommel right of the fist sits on the hakama: paint it over with the nearest hakama pixels
hilt = (xx > 340) & (xx < 410) & (yy > 612) & (yy < 672) & ((wt > 70) | ((g[..., 0] - g[..., 2]) > 25))
hilt = nd.binary_dilation(hilt, iterations=2) & (xx > 338) & (xx < 412) & (yy > 610) & (yy < 674)
_, (iy, ix) = nd.distance_transform_edt(hilt, return_indices=True)
g[hilt] = g[iy[hilt], ix[hilt]]
wt = g.min(2)
a1 = np.clip(a, 1e-3, 1)[..., None]
rgb = np.clip((g - 255 * (1 - a1)) / a1, 0, 255)
demo = Image.fromarray(np.dstack([rgb, a * 255]).astype(np.uint8), "RGBA")
# the fist, taken whole from the ChatGPT drawing (an ellipse around it), drawn back over the new hilt
fist_m = (((xx - 323) / 27.0) ** 2 + ((yy - 652) / 36.0) ** 2 <= 1) & (a > 0.5)
fist = Image.fromarray(np.dstack([np.clip((g0 - 255 * (1 - a1)) / a1, 0, 255), fist_m * 255]).astype(np.uint8), "RGBA")

dao = Image.open(ROOT / "layers" / "dao.png").convert("RGBA")
ang_l = math.degrees(math.atan2(L_TIP[1] - L_GRIP[1], L_TIP[0] - L_GRIP[0]))
big = Image.new("RGBA", (1400, 1400)); big.alpha_composite(dao, (700 - L_GRIP[0], 700 - L_GRIP[1]))
big = big.rotate(-(ANGLE - ang_l), resample=Image.BICUBIC, center=(700, 700))
W, H = demo.width + PAD_R, demo.height
canvas = Image.new("RGBA", (W + 1400, H + 1400))
canvas.alpha_composite(demo, (700, 700))
canvas.alpha_composite(big, (GRIP[0], GRIP[1]))          # big's centre (700,700) lands on the grip
canvas.alpha_composite(fist, (700, 700))
out = canvas.crop((700, 700, 700 + W, 700 + H))
out.save(D / "demo_hold_final_rgba.png")
white = Image.new("RGBA", out.size, "white"); white.alpha_composite(out)
white.convert("RGB").save(D / "demo_hold_final.png")
src = Image.open(ROOT / "sprite" / "gen" / "ref_right.png").convert("RGB")
cmp = Image.new("RGB", (src.width + W + 40, H), "white"); cmp.paste(src, (0, 0)); cmp.paste(white.convert("RGB"), (src.width + 40, 0))
cmp.save(ROOT / "generated" / "demo_compare.png")
print("demo", W, H)
