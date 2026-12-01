"""Contact sheet of all part images (on a dark background, with names) for review.

usage: uv run --no-project --with pillow python -I tools/hero_parts/contact_sheet.py <images_dir> <out.png> [cell=260]
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

src, out = Path(sys.argv[1]), Path(sys.argv[2])
cell = int(sys.argv[3]) if len(sys.argv) > 3 else 260
files = sorted(src.glob("*.png"))
cols = 6
rows = (len(files) + cols - 1) // cols
sheet = Image.new("RGBA", (cols * cell, rows * (cell + 18)), (34, 34, 44, 255))
d = ImageDraw.Draw(sheet)
for i, f in enumerate(files):
    im = Image.open(f).convert("RGBA")
    im.thumbnail((cell - 8, cell - 8))
    x, y = (i % cols) * cell, (i // cols) * (cell + 18)
    sheet.alpha_composite(im, (x + (cell - im.width) // 2, y + 18 + (cell - im.height) // 2))
    d.text((x + 4, y + 2), f"{f.stem} {Image.open(f).size}", fill=(255, 230, 0, 255))
sheet.convert("RGB").save(out)
