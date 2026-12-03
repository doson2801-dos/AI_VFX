"""Rotate the weapon of one 512 RGBA frame around the grip (transparent background, so nothing to patch).
usage: python rotate_blade_rgba.py <sheet.png> <frame> x0 y0 x1 y1 pivot_x pivot_y angle_deg   (box = blade + guard only, angle + = CCW)"""
import sys
import numpy as np
from PIL import Image

path, k = sys.argv[1], int(sys.argv[2]); x0, y0, x1, y1, px, py, ang = map(float, sys.argv[3:])
sheet = Image.open(path).convert("RGBA"); fr = np.asarray(sheet.crop((512 * k, 0, 512 * k + 512, 512))).copy()
yy, xx = np.mgrid[0:512, 0:512]
box = (xx >= x0) & (xx <= x1) & (yy >= y0) & (yy <= y1) & (fr[..., 3] > 0)
piece = fr.copy(); piece[..., 3] = np.where(box, piece[..., 3], 0)
fr[..., 3] = np.where(box, 0, fr[..., 3])
base = Image.fromarray(fr, "RGBA")
base.alpha_composite(Image.fromarray(piece, "RGBA").rotate(ang, resample=Image.BICUBIC, center=(px, py)))
sheet.paste(base, (512 * k, 0)); sheet.save(path)
