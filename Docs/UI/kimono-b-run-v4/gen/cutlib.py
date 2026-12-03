"""cut ChatGPT sheets -> 512 frames, reusing char-sprite cut_sheets functions"""
import json, numpy as np, scipy.ndimage as nd
from PIL import Image
SRC = open('I:/Slot_battle/Game_AI/AI_VFX/.claude/skills/char-sprite/scripts/cut_sheets.py', encoding='utf-8').read()
code = SRC[SRC.index('import numpy as np'):SRC.index('IDLE_SCALE, HAIR_PX')]
code = code.replace('CFG_PATH = Path(sys.argv[1]).resolve()', 'CFG_PATH=None').replace('CFG = json.load(open(CFG_PATH))', '')
code = code.replace('BASE = CFG_PATH.parent', '').replace('GEN = (BASE / CFG["gen_dir"]).resolve(); OUT = (BASE / CFG["out_dir"]).resolve(); OUT.mkdir(parents=True, exist_ok=True)', '')
code = code.replace('GRID = CFG["grid"]\nPARTS = CFG["parts"]\n', '').replace('DUR = CFG["durations"]\n', '')
G = {'CFG': {'frame_size': 512, 'origin': [236, 476], 'stand_height': 306, 'hair_color': [205, 45, 40], 'anchor_max_lum': 70}}
exec('import json\nfrom pathlib import Path\n' + code, G)
FS = 512; OX, OY = 236, 476

def sash_x(c, a):
    """x centre of the white sash (torso anchor): bright low-saturation pixels in the 35-62% height band"""
    ys = np.where(a > 0.5)[0]; top, bot = ys.min(), ys.max()
    yy = np.arange(a.shape[0])[:, None]
    band = (yy > top + 0.38 * (bot - top)) & (yy < top + 0.62 * (bot - top))
    w = band & (a > 0.9) & (c.min(2) > 200) & (np.ptp(c, axis=2) < 25)
    lab, n = nd.label(nd.binary_closing(w, iterations=2))
    if not n: return None
    sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1)); i = int(np.argmax(sz)) + 1
    return nd.center_of_mass(lab == i)[1], nd.center_of_mass(lab == i)[0]

def load(path, n):
    im = np.asarray(Image.open(path).convert('RGB')).astype(float)
    return [G['cell_parts'](im[y0:y1, x0:x1], kx) for (y0, y1, x0, x1, kx) in G['split_cells'](im, {'n': n, 'cols': n, 'rows': 1})]

def place(c, a, gr, scale, target_x, dx_extra=0, dy_extra=0):
    ys = np.where(a > 0.5)[0]
    ground = gr if gr is not None else ys.max()
    sx, _ = sash_x(c, a)
    rgba = Image.fromarray(np.dstack([c, a * 255]).astype(np.uint8), 'RGBA')
    rgba = rgba.resize((round(rgba.width * scale), round(rgba.height * scale)), Image.LANCZOS)
    dx, dy = round(target_x - sx * scale) + dx_extra, round(OY - ground * scale) + dy_extra
    big = Image.new('RGBA', (FS + 2 * rgba.width, FS + 2 * rgba.height))
    big.alpha_composite(rgba, (dx + rgba.width, dy + rgba.height))
    f = big.crop((rgba.width, rgba.height, rgba.width + FS, rgba.height + FS))
    fa = np.asarray(f).copy()
    al = fa[..., 3] > 40
    thick = nd.binary_opening(al, structure=np.ones((5, 1)))
    g_ = fa[..., :3].astype(int)
    grey = (np.ptp(g_, axis=2) < 30) & (g_.mean(2) > 60) & (g_.mean(2) < 215)
    band = np.zeros_like(al); band[OY - 12:OY + 12] = True
    fa[al & ~nd.binary_dilation(thick, iterations=1) & band & grey] = 0
    return Image.fromarray(G['defringe'](fa), 'RGBA')

def hair_w(c, a): return G['hair_w'](c, a)

def clean_hair_pockets(f, dmax=10):
    fa = np.asarray(f).copy(); c = fa[..., :3].astype(float); a = fa[..., 3] / 255
    ys = np.where(a > 0.5)[0]; top, bot = ys.min(), ys.max()
    head = (np.arange(512) < top + 0.38 * (bot - top))[:, None]
    white = (c.min(2) > 150) & (np.ptp(c, axis=2) < 40) & (a > 0.1) & head
    outside = a < 0.1
    dout = nd.distance_transform_edt(~outside)
    hair = (a > 0.5) & (np.sqrt(((c - [205, 45, 40]) ** 2).sum(2)) < 90)
    dark = (a > 0.5) & (c.mean(2) < 70)
    lab, n = nd.label(white)
    k = 0
    for i, sl in enumerate(nd.find_objects(lab), 1):
        reg = lab == i
        if dout[reg].min() > dmax: continue
        ring = nd.binary_dilation(reg, iterations=2) & ~reg
        if (hair[ring] | (c[ring].mean(1) < 170) | outside[ring]).mean() > 0.8 and hair[ring].mean() > 0.1:
            fa[nd.binary_dilation(reg, iterations=1) & ~hair & (c.min(2) > 150)] = 0; fa[reg] = 0; k += 1
    return Image.fromarray(fa, 'RGBA'), k
