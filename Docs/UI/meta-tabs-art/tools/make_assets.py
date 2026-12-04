"""Cat / dung asset UI 3 man Meta + thanh tab tu anh ChatGPT trong generated/ -> assets/.
Chay tu goc project: <venv python> -I Docs/UI/meta-tabs-art/tools/make_assets.py"""
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageFont
import colorsys, os
G = 'Docs/UI/meta-tabs-art/generated/'
A = 'Docs/UI/meta-tabs-art/assets/'
os.makedirs(A, exist_ok=True)

def clean(im, thr=10):
    im = im.convert('RGBA'); im.putalpha(im.getchannel('A').point(lambda v: 0 if v < thr else v)); return im

def trim(im):
    return im.crop(im.getchannel('A').point(lambda v: 255 if v > 24 else 0).getbbox())

def fit_square(im, size, margin=0.04):
    im = trim(im); s = int(size * (1 - 2 * margin)); r = min(s / im.width, s / im.height)
    im = im.resize((max(1, round(im.width * r)), max(1, round(im.height * r))), Image.LANCZOS)
    c = Image.new('RGBA', (size, size), (0, 0, 0, 0)); c.alpha_composite(im, ((size - im.width) // 2, (size - im.height) // 2)); return c

def to_height(im, h):
    im = trim(im); return im.resize((round(im.width * h / im.height), h), Image.LANCZOS)

def components(im, n_expected, min_area=2000):
    """Tach cac cum alpha roi nhau (icon sheet). Tra ve list bbox sap theo hang roi cot."""
    a = im.getchannel('A').point(lambda v: 255 if v > 24 else 0).resize((im.width // 8, im.height // 8))
    a = a.filter(ImageFilter.MaxFilter(5))
    w, h = a.size; px = a.load(); seen = set(); boxes = []
    for y in range(h):
        for x in range(w):
            if px[x, y] and (x, y) not in seen:
                st = [(x, y)]; seen.add((x, y)); x0 = x1 = x; y0 = y1 = y; cnt = 0
                while st:
                    cx, cy = st.pop(); cnt += 1
                    x0, x1, y0, y1 = min(x0, cx), max(x1, cx), min(y0, cy), max(y1, cy)
                    for nx, ny in ((cx+1, cy), (cx-1, cy), (cx, cy+1), (cx, cy-1)):
                        if 0 <= nx < w and 0 <= ny < h and px[nx, ny] and (nx, ny) not in seen:
                            seen.add((nx, ny)); st.append((nx, ny))
                if cnt * 64 >= min_area:
                    boxes.append((x0 * 8, y0 * 8, min(im.width, (x1 + 1) * 8), min(im.height, (y1 + 1) * 8)))
    assert len(boxes) == n_expected, (len(boxes), boxes)
    rowh = im.height / (2 if n_expected in (4, 6) else 1)
    boxes.sort(key=lambda b: (int(((b[1] + b[3]) / 2) // rowh), b[0]))
    return boxes

def save(im, n): im.save(A + n + '.png'); print(n, im.size)

# ---------- icon sheets ----------
for sheet, names, n in [
    ('tab_icons_sheet.png', ['T_SF_TabIcon_Equip', 'T_SF_TabIcon_Home', 'T_SF_TabIcon_Upgrade', 'T_SF_TabIcon_Shop'], 4),
    ('gear_icons_sheet.png', ['T_SF_Gear_Weapon', 'T_SF_Gear_Hat', 'T_SF_Gear_Armor', 'T_SF_Gear_Boots', 'T_SF_Gear_Ring', 'T_SF_Gear_Jade'], 6),
    ('shop_icons_sheet.png', ['T_SF_Shop_Gift', 'T_SF_Shop_Spins', 'T_SF_Shop_Claimed'], 3)]:
    im = clean(Image.open(G + sheet))
    for name, b in zip(names, components(im, n)):
        save(fit_square(im.crop(b), 128), name)

# ---------- panel 9-slice ----------
save(to_height(clean(Image.open(G + 'panel.png')), 200), 'T_SF_Panel')

# ---------- buttons: green goc -> doi mau phan than (chi pixel xanh la) ----------
btn = to_height(clean(Image.open(G + 'button_green.png')), 72)
def recolor(im, hue_deg=None, sat_mul=1.0, val_mul=1.0, grey_all=False):
    out = im.copy(); p = out.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = p[x, y]
            if not a: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            body = 0.17 < h < 0.45 and s > 0.25          # than xanh la
            if grey_all:
                s2 = s * 0.12; v2 = v * (0.62 if body else 0.55)
                rr, gg, bb = colorsys.hsv_to_rgb(0.75, s2, v2)
            elif body:
                rr, gg, bb = colorsys.hsv_to_rgb(hue_deg / 360, min(1, s * sat_mul), min(1, v * val_mul))
            else:
                continue
            p[x, y] = (int(rr * 255), int(gg * 255), int(bb * 255), a)
    return out
save(btn, 'T_SF_Btn_Green')
save(recolor(btn, 46, 0.95, 1.3), 'T_SF_Btn_Gold')
save(recolor(btn, 208, 1.0, 0.95), 'T_SF_Btn_Blue')
save(recolor(btn, 356, 1.0, 0.95), 'T_SF_Btn_Red')
save(recolor(btn, grey_all=True), 'T_SF_Btn_Disabled')

# ---------- o trang bi: vien bac -> tint theo do hiem ----------
slot = fit_square(clean(Image.open(G + 'slot_neutral.png')), 128, 0.0)
def tint_rim(im, col, strength=1.0, dark=1.0):
    out = im.copy(); p = out.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = p[x, y]
            if not a: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s < 0.18 and v > 0.25:   # kim loai xam (khong phai long tim)
                l = v * dark
                tr = tuple(min(255, int((c / 255) * l * 255 * 1.25 + l * 60)) for c in col)
                p[x, y] = tuple(int(o * (1 - strength) + t * strength) for o, t in zip((r, g, b), tr)) + (a,)
    return out
RAR = {'R0_White': (230, 230, 236), 'R1_Green': (90, 220, 90), 'R2_Blue': (70, 150, 255), 'R3_Purple': (200, 100, 255), 'R4_Orange': (255, 110, 10)}
for k, c in RAR.items():
    save(tint_rim(slot, c, 1.0 if k != 'R0_White' else 0.0), 'T_SF_Slot_' + k)
save(tint_rim(slot, (120, 100, 150), 1.0, 0.6), 'T_SF_Slot_Empty')

# ---------- ve bang code ----------
S4 = 4
def rr_mask(w, h, rad, inset=0):
    m = Image.new('L', (w * S4, h * S4), 0)
    ImageDraw.Draw(m).rounded_rectangle((inset * S4, inset * S4, (w - inset) * S4 - 1, (h - inset) * S4 - 1), radius=rad * S4, fill=255)
    return m
def vgrad(w, h, c0, c1):
    g = Image.new('RGBA', (1, h))
    for y in range(h):
        t = y / max(1, h - 1); g.putpixel((0, y), tuple(int(c0[i] + (c1[i] - c0[i]) * t) for i in range(len(c0))))
    return g.resize((w, h))
def layer(w, h, c0, c1, rad, inset=0):
    m = rr_mask(w, h, rad, inset).resize((w, h), Image.LANCZOS)
    out = Image.new('RGBA', (w, h), (0, 0, 0, 0)); g = vgrad(w, h, c0, c1); g.putalpha(ImageChops.multiply(g.getchannel('A'), m)); out.alpha_composite(g); return out

# o long toi (cot, the chi so, toast): 64x64, 9-slice 16
inset = layer(64, 64, (122, 70, 170, 255), (90, 50, 130, 255), 14)
inset.alpha_composite(layer(64, 64, (34, 12, 54, 240), (22, 6, 36, 240), 12, 2))
save(inset, 'T_SF_PanelInset')
# thanh tab: 64x80, 9-slice L0 R0 T12 B4; vien vang tren
bar = vgrad(64, 80, (44, 18, 70, 255), (18, 6, 30, 255))
d = ImageDraw.Draw(bar); d.rectangle((0, 0, 63, 2), fill=(250, 200, 70, 255)); d.rectangle((0, 3, 63, 4), fill=(150, 90, 30, 255)); d.rectangle((0, 5, 63, 6), fill=(90, 40, 120, 255))
save(bar, 'T_SF_TabBar')
# o tab dang chon: 64x80, 9-slice L12 R12 T12 B8 ; nen tim sang + dai vang 6 px phia tren (Indicator)
sel = layer(64, 80, (112, 44, 168, 235), (46, 14, 74, 210), 10)
glow = Image.new('L', (64, 80), 0); ImageDraw.Draw(glow).ellipse((-10, 2, 74, 70), fill=120); glow = glow.filter(ImageFilter.GaussianBlur(10))
sel.alpha_composite(Image.merge('RGBA', (Image.new('L', (64, 80), 255), Image.new('L', (64, 80), 220), Image.new('L', (64, 80), 255), ImageChops.multiply(glow.point(lambda v: v // 2), sel.getchannel('A')))))
d = ImageDraw.Draw(sel); d.rounded_rectangle((4, 0, 59, 5), radius=3, fill=(255, 214, 90, 255)); d.line((6, 1, 57, 1), fill=(255, 246, 200, 255))
save(sel, 'T_SF_TabSelected')
# vach ngan tab: 4x64
dv = Image.new('RGBA', (4, 64), (0, 0, 0, 0)); dd = ImageDraw.Draw(dv); dd.line((1, 6, 1, 57), fill=(10, 2, 18, 255)); dd.line((2, 6, 2, 57), fill=(120, 70, 160, 160))
save(dv, 'T_SF_TabDivider')
# cham badge "!" 32x32
F = 'C:/Windows/Fonts/arialbd.ttf'
bd = Image.new('RGBA', (128, 128), (0, 0, 0, 0)); d = ImageDraw.Draw(bd)
d.ellipse((4, 4, 123, 123), fill=(255, 200, 70, 255)); d.ellipse((12, 12, 115, 115), fill=(200, 20, 40, 255)); d.ellipse((22, 16, 105, 60), fill=(255, 110, 120, 120))
d.text((64, 66), '!', font=ImageFont.truetype(F, 84), fill='white', anchor='mm', stroke_width=3, stroke_fill=(110, 0, 20))
save(bd.resize((32, 32), Image.LANCZOS), 'T_SF_Badge')
# nhan MOI: 48x24, 9-slice 10
nw = layer(48, 24, (255, 90, 140, 255), (200, 20, 80, 255), 7); ImageDraw.Draw(nw).rounded_rectangle((0, 0, 47, 23), radius=7, outline=(255, 220, 120, 255), width=2)
save(nw, 'T_SF_TagNew')
# con tro / o dang chon: 128x128, 9-slice 28 (vien vang sang)
cur = Image.new('RGBA', (128 * S4, 128 * S4), (0, 0, 0, 0)); d = ImageDraw.Draw(cur)
d.rounded_rectangle((6 * S4, 6 * S4, 122 * S4, 122 * S4), radius=22 * S4, outline=(255, 230, 120, 255), width=6 * S4)
cur = cur.resize((128, 128), Image.LANCZOS); g2 = cur.filter(ImageFilter.GaussianBlur(5)); g2.alpha_composite(cur)
save(g2, 'T_SF_SlotCursor')
# be dung hero (vong phep mo) 256x96
pd = Image.new('RGBA', (256 * 2, 96 * 2), (0, 0, 0, 0)); d = ImageDraw.Draw(pd)
d.ellipse((10, 40, 502, 172), fill=(140, 60, 220, 110)); d.ellipse((60, 62, 452, 150), outline=(255, 210, 110, 200), width=5); d.ellipse((110, 78, 402, 134), outline=(190, 120, 255, 200), width=3)
pd = pd.filter(ImageFilter.GaussianBlur(2)).resize((256, 96), Image.LANCZOS)
save(pd, 'T_SF_HeroPedestal')
# hao quang sau hero / popup: 256x256
rays = Image.new('L', (512, 512), 0); d = ImageDraw.Draw(rays)
import math
for i in range(16):
    a0 = i * math.tau / 16; a1 = a0 + math.tau / 40
    d.polygon([(256, 256), (256 + 400 * math.cos(a0), 256 + 400 * math.sin(a0)), (256 + 400 * math.cos(a1), 256 + 400 * math.sin(a1))], fill=150)
rad = Image.radial_gradient('L').resize((512, 512)).point(lambda v: 255 - v)
rays = ImageChops.multiply(rays.filter(ImageFilter.GaussianBlur(4)), rad)
glow = Image.new('L', (512, 512), 0); ImageDraw.Draw(glow).ellipse((156, 156, 356, 356), fill=200); glow = glow.filter(ImageFilter.GaussianBlur(40))
al = ImageChops.lighter(rays, glow)
rz = Image.merge('RGBA', (Image.new('L', (512, 512), 255), Image.new('L', (512, 512), 225), Image.new('L', (512, 512), 140), al)).resize((256, 256), Image.LANCZOS)
save(rz, 'T_SF_RewardRays')

# ---------- nen 3 man: bien the toi cua nen B ----------
mist = Image.open('Assets/SlotFive/Resources/SlotFive/Home/T_SF_BgHome_Mist.png').convert('RGB').resize((1080, 1920), Image.LANCZOS)
dark = mist.filter(ImageFilter.GaussianBlur(10))
dark = Image.blend(dark, Image.new('RGB', dark.size, (10, 3, 20)), 0.35)
vig = Image.new('L', dark.size, 0); ImageDraw.Draw(vig).ellipse((-300, -120, 1380, 2040), fill=255); vig = vig.filter(ImageFilter.GaussianBlur(160))
dark = Image.composite(dark, Image.new('RGB', dark.size, (6, 2, 12)), vig)
dark.save(A + 'T_SF_BgMeta@2x.png'); dark.resize((540, 960), Image.LANCZOS).save(A + 'T_SF_BgMeta.png'); print('T_SF_BgMeta ok')
