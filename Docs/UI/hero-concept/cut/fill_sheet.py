"""Lay the cut parts that have hidden areas on one white sheet (for a ChatGPT completion edit), and composite back.
usage: python3 cut/fill_sheet.py make  -> cut/fill_sheet.png + cut/fill_layout.json
       python3 cut/fill_sheet.py merge <generated.png> -> cut/full/<part>.png (B4 pixels on top of the AI fill)
"""
import json, sys
from pathlib import Path
from PIL import Image, ImageChops, ImageFilter
HERE = Path(__file__).resolve().parent
PARTS = ["weapon", "head", "torso", "thigh_L", "thigh_R", "hem_L", "hem_R", "upperarm_L", "upperarm_R", "forearm_R",
         "scarf_tail", "scarf_neck", "forearm_L"]
PAD = {"weapon": (40, 60), "head": (40, 110), "torso": (60, 60), "thigh_L": (40, 70), "thigh_R": (40, 70)}
meta = json.load(open(HERE / "parts.json"))["parts"]

def make():
    boxes, x, y, rowh, W = {}, 30, 30, 0, 1700
    for n in PARTS:
        x0, y0, x1, y1 = meta[n]["bbox"]; px, py = PAD.get(n, (40, 40))
        w, h = x1 - x0 + 2 * px, y1 - y0 + 2 * py
        if x + w > W: x, y, rowh = 30, y + rowh + 30, 0
        boxes[n] = dict(src=[x0 - px, y0 - py, x1 + px, y1 + py], dst=[x, y]); x += w + 30; rowh = max(rowh, h)
    H = y + rowh + 30
    sheet = Image.new("RGB", (W, H), "white")
    for n, b in boxes.items():
        im = Image.open(HERE / "visible" / f"{n}.png").crop(b["src"])
        sheet.paste(im, tuple(b["dst"]), im)
    sheet.save(HERE / "fill_sheet.png"); json.dump(dict(size=[W, H], boxes=boxes), open(HERE / "fill_layout.json", "w"), indent=1)
    print(W, H)

def merge(gen):
    lay = json.load(open(HERE / "fill_layout.json")); W, H = lay["size"]
    g = Image.open(gen).convert("RGB").resize((W, H), Image.LANCZOS)
    (HERE / "full").mkdir(exist_ok=True)
    for n, b in lay["boxes"].items():
        x0, y0, x1, y1 = b["src"]; dx, dy = b["dst"]
        part = g.crop((dx, dy, dx + x1 - x0, dy + y1 - y0))
        r, gg, bb = part.split()
        mn = ImageChops.darker(ImageChops.darker(r, gg), bb)
        a = mn.point(lambda v: 0 if v >= 238 else 255).filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.GaussianBlur(0.7))
        filled = part.convert("RGBA"); filled.putalpha(a)
        orig = Image.open(HERE / "visible" / f"{n}.png").crop(b["src"])
        filled.alpha_composite(orig)   # exact concept pixels win
        full = Image.new("RGBA", tuple(json.load(open(HERE / "parts.json"))["size"]))
        full.paste(filled, (x0, y0))
        full.save(HERE / "full" / f"{n}.png")
    print("merged", len(lay["boxes"]))

if __name__ == "__main__":
    make() if sys.argv[1] == "make" else merge(sys.argv[2])
