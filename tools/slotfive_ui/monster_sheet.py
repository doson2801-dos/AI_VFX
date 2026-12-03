"""Contact sheet of map 1 monster concepts next to the in-game portraits (style check).
python3 -I tools/slotfive_ui/monster_sheet.py <out.jpg> <png>... ; first row = in-game portraits."""
import sys, glob
from PIL import Image, ImageDraw, ImageFont
F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 22)
def cell(path, size=300, label=None):
    im = Image.open(path).convert('RGBA'); bb = im.getbbox(); im = im.crop(bb) if bb else im
    im.thumbnail((size - 20, size - 50))
    c = Image.new('RGBA', (size, size), (112, 104, 128, 255))
    c.alpha_composite(im, ((size - im.width) // 2, size - 40 - im.height))
    ImageDraw.Draw(c).text((size // 2, size - 20), label or path.split('/')[-1][:-4], font=F, fill='white', anchor='mm')
    return c
out, files = sys.argv[1], sys.argv[2:]
top = sorted(glob.glob('Assets/SlotFive/Art/Monsters/Map01/*.png'))
rows = [[cell(f, 300, 'game: ' + f.split('_Mon_')[-1][:-4]) for f in top], [cell(f) for f in files]]
W = max(len(r) for r in rows) * 300
sheet = Image.new('RGBA', (W, 300 * len(rows)), (60, 50, 70, 255))
for y, r in enumerate(rows):
    for x, c in enumerate(r): sheet.alpha_composite(c, (x * 300, y * 300))
sheet.convert('RGB').save(out, quality=90)
