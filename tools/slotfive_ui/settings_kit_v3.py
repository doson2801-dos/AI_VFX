"""Settings / Home sprites v3 (2026-12-03, art lead "bố cục ổn nhưng cần vẽ lại asset"): built from the button set in use
(Assets/SlotFive/Art_Local/UISheet: violet cracked stone, gold filigree corners, pink gem studs) plus two ChatGPT edits of
those buttons (Docs/UI/match3-settings/generated/edit_gear.png, edit_home.png). Output T_SF_Set_*.png, import 200 px/unit.

    python3 -I tools/slotfive_ui/settings_kit_v3.py [--out DIR]
"""
import sys
import colorsys
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
LOCAL = ROOT / "Assets/SlotFive/Art_Local/UISheet"
GEN = ROOT / "Docs/UI/match3-settings/generated"
OUT = Path(sys.argv[sys.argv.index("--out") + 1]) if "--out" in sys.argv else ROOT / "Assets/SlotFive/Art/UISheet"
SCALE = 0.7          # T_SF_A_Panel is drawn for 2 px per game px; 0.7 keeps the gold rim close to the buttons' rim

def load(p):
    return Image.open(p).convert("RGBA")

def rebuild(panel, C, N=200):
    """9-slice source from T_SF_A_Panel: the 4 corners, one clean column / row per edge (clear of the centre studs)."""
    W, H = panel.size
    out = Image.new("RGBA", (2 * C + N, 2 * C + N))
    for sx, dx in ((0, 0), (W - C, C + N)):
        for sy, dy in ((0, 0), (H - C, C + N)):
            out.paste(panel.crop((sx, sy, sx + C, sy + C)), (dx, dy))
    out.paste(panel.crop((300, 0, 301, C)).resize((N, C)), (C, 0))
    out.paste(panel.crop((300, H - C, 301, H)).resize((N, C)), (C, C + N))
    out.paste(panel.crop((0, H // 2, C, H // 2 + 1)).resize((C, N)), (0, C))
    out.paste(panel.crop((W - C, H // 2, W, H // 2 + 1)).resize((C, N)), (C + N, C))
    # Flat inside (art lead 2026-12-03: the panel's lighter centre showed as a bright rectangle): every violet stone
    # pixel inside the gold line (inset 50) becomes the panel's inner colour; gold corners and pink gems stay.
    fill = panel.getpixel((57, H // 2))
    px = out.load()
    S = out.width
    for y in range(50, S - 50):
        for x in range(50, S - 50):
            r, g, b, a = px[x, y]
            h, l, s_ = colorsys.rgb_to_hls(r / 255, g / 255, b / 255)
            corner = (x < C or x >= S - C) and (y < C or y >= S - C)
            if corner and not (0.68 <= h <= 0.83 and l > 0.12):
                continue   # keep the ornament (gold, gem, their outlines)
            px[x, y] = fill
    return out

def scaled(img, k):
    return img.resize((round(img.width * k), round(img.height * k)), Image.LANCZOS)

def header(blank):
    """Title plate = the plain stone button (rounded stone, gold corners, pink gems) at 88 px tall, 9-sliced left / right
    (art lead 2026-12-03: the plate cut from the panel was too rough). Border 32."""
    k = 88 / blank.height
    small = scaled(blank, k)
    C = 32
    W, H = small.size
    out = Image.new("RGBA", (2 * C + 120, H))
    out.paste(small.crop((0, 0, C, H)), (0, 0))
    out.paste(small.crop((W - C, 0, W, H)), (C + 120, 0))
    out.paste(small.crop((W // 2 - 30, 0, W // 2 + 30, H)).resize((120, H), Image.LANCZOS), (C, 0))
    return out

def blank_button(btn):
    """T_SF_A_New without its icon: left half replaced by the mirrored (empty) right half."""
    W, H = btn.size
    out = btn.copy()
    flip = btn.transpose(Image.FLIP_LEFT_RIGHT)
    half = W // 2
    out.paste(flip.crop((0, 0, half, H)), (0, 0))
    return out

def recolor(img, hue, sat=1.0, light=1.0):
    """Moves the violet stone (hue 0.68..0.83) to another hue; gold corners and pink gems keep their colour
    (art lead 2026-12-03: "làm cho 3 nút này khác biệt nhau")."""
    out = img.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            h, l, s_ = colorsys.rgb_to_hls(r / 255, g / 255, b / 255)
            if 0.68 <= h <= 0.83 and s_ > 0.12:
                nr, ng, nb = colorsys.hls_to_rgb(hue, min(1, l * light), min(1, s_ * sat))
                px[x, y] = (round(nr * 255), round(ng * 255), round(nb * 255), a)
    return out

def stud(panel, box, inner):
    """Centre ornament of the panel edge; the violet stone on the inner side of the gold line (rows `inner`) is cleared
    so the flat frame shows through (it was lighter and made a bright patch)."""
    out = panel.crop(box)
    px = out.load()
    for y in inner:
        for x in range(out.width):
            r, g, b, a = px[x, y]
            h, l, s_ = colorsys.rgb_to_hls(r / 255, g / 255, b / 255)
            if 0.68 <= h <= 0.83 and l > 0.12:
                px[x, y] = (0, 0, 0, 0)
    return out

def trim(img):
    return img.crop(img.getbbox())

def save(img, name):
    img.save(OUT / f"{name}.png")
    print(name, img.size)

if __name__ == "__main__":
    panel = load(LOCAL / "T_SF_A_Panel.png")
    save(scaled(rebuild(panel, 110), SCALE), "T_SF_Set_Frame")              # border 77
    save(scaled(stud(panel, (478, 0, 602, 64), range(42, 64)), SCALE), "T_SF_Set_StudTop")
    save(scaled(stud(panel, (478, 296, 602, 360), range(0, 22)), SCALE), "T_SF_Set_StudBottom")
    new = load(LOCAL / "T_SF_A_New.png")
    save(new, "T_SF_Set_Replay")
    save(blank_button(new), "T_SF_Set_Close")
    blank = blank_button(new)
    save(header(blank), "T_SF_Set_Header")                                  # border 32 left / right
    save(recolor(blank, 0.36, 1.0, 1.0), "T_SF_Set_BtnGreen")    # Chơi lại
    save(recolor(blank, 0.60, 1.1, 1.05), "T_SF_Set_BtnBlue")    # Về Home
    save(recolor(blank, 0.99, 1.1, 1.0), "T_SF_Set_BtnRed")      # Đóng
    save(load(LOCAL / "T_SF_A_Spin.png"), "T_SF_Set_Play")
    # ChatGPT edits come back larger: bring them to the size of the button they were made from.
    for src, name, like in (("edit_gear.png", "T_SF_Set_Gear", "T_SF_A_Help.png"), ("edit_home.png", "T_SF_Set_Home", "T_SF_A_New.png")):
        if (GEN / src).exists():
            img, ref = trim(load(GEN / src)), load(LOCAL / like)
            save(img.resize((ref.width, round(img.height * ref.width / img.width)), Image.LANCZOS), name)
        else:
            print("missing", src)
