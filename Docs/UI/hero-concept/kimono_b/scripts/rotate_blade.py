"""Rotate the sabre (blade + guard) of one frame in a ChatGPT sheet around the grip, without a ChatGPT call.
usage: python rotate_blade.py <sheet in> <sheet out> x0 x1 y_max pivot_x pivot_y angle_deg
  x0..x1, y < y_max: the box holding the blade + guard above the fist (hair excluded by colour)
  angle: + = counter-clockwise on screen. The old blade area becomes white (background), then the turned blade is drawn on top.
"""
import sys

import numpy as np
import scipy.ndimage as nd
from PIL import Image

src, dst, x0, x1, ymax, px, py, ang = sys.argv[1], sys.argv[2], *map(float, sys.argv[3:])
im = np.asarray(Image.open(src).convert("RGB")).astype(float)
H, W = im.shape[:2]
yy, xx = np.mgrid[0:H, 0:W]
r, g, b = im[..., 0], im[..., 1], im[..., 2]
ink = im.min(2) < 245
hair = (r > 140) & (g < 0.62 * r) & (b < 0.62 * r)
box = (xx >= x0) & (xx <= x1) & (yy < ymax)
m = box & ink & ~nd.binary_dilation(hair, iterations=2)
lab, n = nd.label(nd.binary_closing(m, iterations=2))
sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
m = lab == np.argmax(sz) + 1
m = nd.binary_fill_holes(nd.binary_dilation(m, iterations=2)) & box & ~hair
alpha = np.clip((245 - im.min(2)) / 60.0, 0, 1) * m
alpha[nd.binary_erosion(m, iterations=3)] = 1
piece = Image.fromarray(np.dstack([im, alpha * 255]).astype(np.uint8), "RGBA")
clear = (nd.binary_dilation(m, iterations=4) | (box & (im.min(2) > 150) & (np.ptp(im, axis=2) < 40))) & box & ~nd.binary_dilation(hair, iterations=1)   # AA rim + faint grey leftovers
out = im.copy(); out[clear] = 255
base = Image.fromarray(out.astype(np.uint8)).convert("RGBA")
rot = piece.rotate(ang, resample=Image.BICUBIC, center=(px, py))
base.alpha_composite(rot)
base.convert("RGB").save(dst)
print("moved", int(m.sum()), "px")
