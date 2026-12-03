"""Cut a 3 x 2 (or any grid) icon sheet with transparent gaps into square icons.
python3 -I tools/slotfive_ui/icon_cut.py <sheet.png> <out_dir> <name1,name2,...> [size=512]
Tiles are found by alpha-column / alpha-row gaps, read left->right, top->bottom; each is centred on a square canvas."""
import sys, os
from PIL import Image
sheet, out, names = sys.argv[1], sys.argv[2], sys.argv[3].split(',')
size = int(sys.argv[4]) if len(sys.argv) > 4 else 512
im = Image.open(sheet).convert('RGBA'); a = im.getchannel('A').point(lambda v: 255 if v > 40 else 0)
W, H = im.size
def runs(proj):
    r, on = [], None
    for i, v in enumerate(proj + [0]):
        if v and on is None: on = i
        if not v and on is not None:
            if i - on > 40: r.append((on, i))
            on = None
    return r
rows = runs([1 if a.crop((0, y, W, y + 1)).getbbox() else 0 for y in range(H)])
tiles = []
for y0, y1 in rows:
    band = a.crop((0, y0, W, y1))
    for x0, x1 in runs([1 if band.crop((x, 0, x + 1, y1 - y0)).getbbox() else 0 for x in range(W)]):
        tiles.append((x0, y0, x1, y1))
assert len(tiles) == len(names), f'{len(tiles)} tiles, {len(names)} names'
os.makedirs(out, exist_ok=True)
for (x0, y0, x1, y1), n in zip(tiles, names):
    t = im.crop((x0, y0, x1, y1)); s = max(t.size); c = Image.new('RGBA', (s, s))
    c.alpha_composite(t, ((s - t.width) // 2, (s - t.height) // 2))
    c.resize((size, size), Image.LANCZOS).save(f'{out}/{n}.png')
print(len(tiles), 'icons ->', out)
