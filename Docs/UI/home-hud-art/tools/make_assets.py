"""Cat / lam sach asset HUD Home tu anh ChatGPT trong generated/ -> assets/.
Chay: <venv python> -I make_assets.py  (tu thu muc goc project)."""
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import os
G = 'Docs/UI/home-hud-art/generated/'
A = 'Docs/UI/home-hud-art/assets/'
os.makedirs(A, exist_ok=True)

def clean(im, thr=10):
    im = im.convert('RGBA')
    a = im.getchannel('A').point(lambda v: 0 if v < thr else v)
    im.putalpha(a)
    return im

def trim(im, pad=0):
    bb = im.getchannel('A').point(lambda v: 255 if v > 24 else 0).getbbox()
    x0, y0, x1, y1 = bb
    return im.crop((max(0, x0 - pad), max(0, y0 - pad), min(im.width, x1 + pad), min(im.height, y1 + pad)))

def fit_square(im, size, margin=0.04):
    im = trim(im)
    s = int(size * (1 - 2 * margin))
    r = min(s / im.width, s / im.height)
    im = im.resize((max(1, round(im.width * r)), max(1, round(im.height * r))), Image.LANCZOS)
    c = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    c.alpha_composite(im, ((size - im.width) // 2, (size - im.height) // 2))
    return c

def to_height(im, h):
    im = trim(im)
    return im.resize((round(im.width * h / im.height), h), Image.LANCZOS)

# 1-2 icon
fit_square(clean(Image.open(G + 'coin_gold.png')), 128).save(A + 'T_SF_Icon_Gold.png')
fit_square(clean(Image.open(G + 'gem_diamond.png')), 128).save(A + 'T_SF_Icon_Diamond.png')
# 3 chip vi (9-slice)
to_height(clean(Image.open(G + 'chip_wallet.png')), 72).save(A + 'T_SF_ChipWallet.png')
# 4 khung thong tin nhan vat (9-slice ngang)
to_height(clean(Image.open(G + 'plate_profile.png')), 144).save(A + 'T_SF_PlateProfile.png')
# 5 chan dung: cat tron
p = clean(Image.open(G + 'portrait_kimonob.png'))
p = p.crop((16, 16, p.width - 16, p.height - 16)).resize((256, 256), Image.LANCZOS)
m = Image.new('L', (1024, 1024), 0); ImageDraw.Draw(m).ellipse((8, 8, 1015, 1015), fill=255)
m = m.resize((256, 256), Image.LANCZOS)
p.putalpha(ImageChops.multiply(p.getchannel('A'), m))
p.save(A + 'T_SF_Portrait_KimonoB.png')
# 6 huy hieu Lv
fit_square(clean(Image.open(G + 'badge_level.png')), 96, 0.02).save(A + 'T_SF_BadgeLevel.png')

# 7 thanh EXP: track + fill, ve bang code (2x do phan giai hien thi 14 px)
def pill(w, h, top, bot, rim=None, rimw=0, gloss=True):
    S = 4; W, H = w * S, h * S
    grad = Image.new('RGBA', (1, H))
    for y in range(H):
        t = y / (H - 1)
        grad.putpixel((0, y), tuple(int(top[i] + (bot[i] - top[i]) * t) for i in range(3)) + (255,))
    body = grad.resize((W, H))
    mask = Image.new('L', (W, H), 0); ImageDraw.Draw(mask).rounded_rectangle((0, 0, W - 1, H - 1), radius=H // 2, fill=255)
    out = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    if rim:
        out.paste(Image.new('RGBA', (W, H), rim + (255,)), (0, 0), mask)
        r = rimw * S
        m2 = Image.new('L', (W, H), 0); ImageDraw.Draw(m2).rounded_rectangle((r, r, W - 1 - r, H - 1 - r), radius=(H - 2 * r) // 2, fill=255)
        out.paste(body, (0, 0), m2)
    else:
        out.paste(body, (0, 0), mask)
    if gloss:
        g = Image.new('L', (W, H), 0)
        ImageDraw.Draw(g).rounded_rectangle((H // 3, H // 6, W - 1 - H // 3, H // 2 - S), radius=H // 6, fill=110)
        g = g.filter(ImageFilter.GaussianBlur(S))
        out.alpha_composite(Image.merge('RGBA', (Image.new('L', (W, H), 255),) * 3 + (ImageChops.multiply(g, mask),)))
    return out.resize((w, h), Image.LANCZOS)

pill(64, 28, (16, 6, 26), (44, 20, 66), rim=(214, 160, 52), rimw=2, gloss=False).save(A + 'T_SF_ExpTrack.png')
pill(64, 20, (150, 236, 110), (46, 160, 60)).save(A + 'T_SF_ExpFill.png')

# 8 nen phuong an 1: anh ChatGPT -> 540x960 (+ ban goc 941x1672 giu trong generated/)
bg = Image.open(G + 'bg_mist_forest.png').convert('RGB')
bg.resize((540, 960), Image.LANCZOS).save(A + 'T_SF_BgHome_Mist.png')
bg.resize((1080, 1920), Image.LANCZOS).save(A + 'T_SF_BgHome_Mist@2x.png')

# 9 nen phuong an 2: gradient tim + vignette + vang rung mo (khong goi ChatGPT)
W, H = 540, 960
grad = Image.new('RGB', (1, H))
for y in range(H):
    t = y / (H - 1)
    c0, c1 = (30, 12, 48), (14, 6, 24)
    grad.putpixel((0, y), tuple(int(c0[i] + (c1[i] - c0[i]) * t) for i in range(3)))
g2 = grad.resize((W, H))
loop = Image.open('Assets/SlotFive/Resources/SlotFive/Forest/T_SF_ForestLoop.png').convert('RGB')
lp = loop.resize((round(loop.width * H / loop.height), H)).crop((0, 0, W, H)).filter(ImageFilter.GaussianBlur(14))
g2 = Image.blend(g2, lp, 0.18)
vig = Image.new('L', (W, H), 0); ImageDraw.Draw(vig).ellipse((-140, -60, W + 140, H + 60), fill=255)
vig = vig.filter(ImageFilter.GaussianBlur(90))
g2 = Image.composite(g2, Image.new('RGB', (W, H), (6, 2, 12)), vig)
g2.save(A + 'T_SF_BgHome_Gradient.png')
for f in sorted(os.listdir(A)):
    print(f, Image.open(A + f).size)

# 4b: duc lo tron trong suot o o avatar cua khung (de chan dung nam duoi khung)
pl = Image.open(A + 'T_SF_PlateProfile.png').convert('RGBA')
px = pl.load()
cx, cy, R = 66, 70, 54
for y in range(pl.height):
    for x in range(0, 135):
        d = ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5
        if d < R:
            r, g, b, a = px[x, y]
            lum = 0.3 * r + 0.59 * g + 0.11 * b
            if lum < 70:  # long tim toi, khong dung vao vien vang
                k = min(1.0, max(0.0, (lum - 45) / 25))  # mep mem
                px[x, y] = (r, g, b, int(a * k))
pl.save(A + 'T_SF_PlateProfile.png')
print('plate hole ok')
