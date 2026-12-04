"""Fight status HUD, style 3 (art lead 2026-12-04: "kiểu 3, scale nhỏ lại 1 chút; ô tròn để level; quái bỏ khung exp").
Reference: Docs/UI/hud-bars/generated/hud_bars_3options.png (bottom option). The gold ring is cut from that image; the
bars are drawn here as clean 9-slice pills in the same look (glossy fill, dark translucent track with a violet rim) so
they stretch to any length. Output: Assets/SlotFive/Resources/SlotFive/Hud/.
    python3 -I tools/slotfive_ui/hud_bars.py"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/SlotFive/Resources/SlotFive/Hud'; OUT.mkdir(parents=True, exist_ok=True)
SRC = ROOT / 'Docs/UI/hud-bars/generated/hud_bars_3options.png'

# ring: gold circle of option 3, inside made a flat dark disc (the level number goes on top)
im = Image.open(SRC).convert('RGBA')
ring = im.crop((48, 965, 330, 1252))
s = ring.size[0]
mask = Image.new('L', ring.size, 0); ImageDraw.Draw(mask).ellipse((2, 2, s - 3, ring.size[1] - 3), fill=255)
ring.putalpha(mask)
inner = Image.new('RGBA', ring.size, (0, 0, 0, 0))
ImageDraw.Draw(inner).ellipse((30, 30, s - 31, ring.size[1] - 31), fill=(34, 14, 58, 235))
ring.alpha_composite(inner)
ring.resize((128, 128), Image.LANCZOS).save(OUT / 'T_SF_Hud_Ring.png')

def pill(w, h, top, bot, rim=None, alpha=255, gloss=True):
    sc = 4; W, H = w * sc, h * sc
    base = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(base)
    for y in range(H):
        t = y / (H - 1); c = tuple(int(top[i] + (bot[i] - top[i]) * t) for i in range(3))
        d.line((0, y, W, y), fill=c + (alpha,))
    m = Image.new('L', (W, H), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, W - 1, H - 1), H // 2, fill=255)
    out = Image.new('RGBA', (W, H)); out.paste(base, (0, 0), m)
    if gloss:
        g = Image.new('RGBA', (W, H)); ImageDraw.Draw(g).rounded_rectangle((H // 3, H // 7, W - H // 3, H // 2), H // 5, fill=(255, 255, 255, 110))
        out.alpha_composite(g.filter(ImageFilter.GaussianBlur(sc)))
    if rim:
        r = Image.new('RGBA', (W, H)); ImageDraw.Draw(r).rounded_rectangle((1, 1, W - 2, H - 2), H // 2, outline=rim, width=2 * sc)
        out.alpha_composite(r)
    return out.resize((w, h), Image.LANCZOS)

pill(64, 24, (20, 10, 36), (12, 6, 24), rim=(150, 90, 220, 230), alpha=200, gloss=False).save(OUT / 'T_SF_Hud_Track.png')
pill(64, 18, (255, 120, 130), (190, 10, 40)).save(OUT / 'T_SF_Hud_Hp.png')
pill(64, 18, (120, 210, 255), (0, 70, 220)).save(OUT / 'T_SF_Hud_Mp.png')
pill(64, 18, (190, 255, 130), (30, 160, 10)).save(OUT / 'T_SF_Hud_Exp.png')
pill(64, 18, (170, 220, 255), (60, 130, 230)).save(OUT / 'T_SF_Hud_Shield.png')
print(sorted(p.name for p in OUT.glob('*.png')))
# 2026-12-04: forest depth bar (art lead "thanh tiến trình làm lại cho đẹp hơn"): teal glossy pill + soft glow tip
pill(64, 20, (150, 255, 235), (20, 170, 160)).save(OUT / 'T_SF_Hud_Depth.png')
g = Image.new('RGBA', (64, 64)); ImageDraw.Draw(g).ellipse((16, 16, 48, 48), fill=(255, 255, 255, 255))
g = g.filter(ImageFilter.GaussianBlur(7)); c = Image.new('RGBA', (64, 64)); ImageDraw.Draw(c).ellipse((24, 24, 40, 40), fill=(255, 255, 255, 255))
g.alpha_composite(c); g.save(OUT / 'T_SF_Hud_Glow.png')
