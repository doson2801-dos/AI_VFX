"""Cut the Settings / Home UI sprites (2026-12-03, Docs/UI/match3-settings/) from the two approved ChatGPT kits:
popup frame + header + studs from kit_B, buttons + gear from kit_C. Output: Assets/SlotFive/Art/UISheet/T_SF_*.png
(half the kit resolution; import at 200 px per unit so one kit px = 0.25 game px).

    python3 -I tools/slotfive_ui/settings_kit.py [--out DIR]
"""
import sys
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
GEN = ROOT / "Docs/UI/match3-settings/generated"
OUT = Path(sys.argv[sys.argv.index("--out") + 1]) if "--out" in sys.argv else ROOT / "Assets/SlotFive/Art/UISheet"
HALF = 0.5

def half(img):
    return img.resize((round(img.width * HALF), round(img.height * HALF)), Image.LANCZOS)

def save(img, name):
    img.save(OUT / f"{name}.png")
    print(name, img.size)

def frame(b):
    # Body of the kit_B window (kit px): x 48..1623, y 310..892. Header / studs are cut out by rebuilding the frame
    # from its 4 clean corners, one clean column / row per edge and the interior (9-slice: border = C).
    x0, y0, x1, y1 = 48, 310, 1624, 893
    C, N = 120, 160      # corner size, stretch zone size (kit px)
    out = Image.new("RGBA", (2 * C + N, 2 * C + N))
    for sx, dx in ((x0, 0), (x1 - C, C + N)):
        for sy, dy in ((y0, 0), (y1 - C, C + N)):
            out.paste(b.crop((sx, sy, sx + C, sy + C)), (dx, dy))
    out.paste(b.crop((300, y0, 301, y0 + C)).resize((N, C)), (C, 0))
    out.paste(b.crop((300, y1 - C, 301, y1)).resize((N, C)), (C, C + N))
    out.paste(b.crop((x0, 450, x0 + C, 451)).resize((C, N)), (0, C))
    out.paste(b.crop((x1 - C, 450, x1, 451)).resize((C, N)), (C + N, C))
    # Flat interior in the colour the edge strips end on (the kit's soft centre glow would show as a square).
    cols = [b.getpixel((300, y0 + C - 1)), b.getpixel((300, y1 - C)), b.getpixel((x0 + C - 1, 450)), b.getpixel((x1 - C, 450))]
    fill = tuple(sum(c[i] for c in cols) // 4 for i in range(4))
    out.paste(Image.new("RGBA", (N, N), fill), (C, C))
    return half(out)

def header(b):
    # Violet gem bar on the top edge: x 540..1130, y 256..364; rows under the edge line (y 310) mirror the rows above.
    box = (538, 254, 1132, 366)
    crop = b.crop(box)
    A = b.split()[3].load()
    mask = Image.new("L", crop.size, 0)
    m = mask.load()
    mid = 310
    for y in range(box[1], box[3]):
        ry = y if y <= mid else 2 * mid - y
        xs = [x for x in range(box[0], box[2]) if A[x, ry] > 40]
        if not xs:
            continue
        for x in range(xs[0], xs[-1] + 1):
            m[x - box[0], y - box[1]] = 255
    crop.putalpha(Image.composite(crop.split()[3], mask, mask))
    return half(crop.crop(crop.getbbox()))

def stud(b):
    s = b.crop((22, 552, 74, 630))
    return half(s.crop(s.getbbox()))

def blob(c, box):
    s = c.crop(box)
    return half(s.crop(s.getbbox()))

if __name__ == "__main__":
    b = Image.open(GEN / "kit_B.png").convert("RGBA")
    c = Image.open(GEN / "kit_C.png").convert("RGBA")
    save(frame(b), "T_SF_PopupFrame")
    save(header(b), "T_SF_PopupHeader")
    save(stud(b), "T_SF_PopupStud")
    save(blob(c, (38, 10, 270, 246)), "T_SF_BtnSettings")
    save(blob(c, (298, 42, 802, 210)), "T_SF_BtnPrimary")
    save(blob(c, (814, 42, 1334, 210)), "T_SF_BtnSecondary")
    save(blob(c, (1350, 46, 1646, 206)), "T_SF_BtnClose")
