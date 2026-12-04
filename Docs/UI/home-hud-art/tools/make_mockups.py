"""Ghep mockup HUD Home moi len anh chup Unity 540x960.
Chay: <venv python> -I make_mockups.py (tu goc project)."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import math
D = 'Docs/UI/home-hud-art/'
A = D + 'assets/'
BASE = 'Docs/UI/slotfive-meta-tabs/shots/forest_progress_compact.png'
BG_FLAT = (16, 1, 32)
F_B = 'C:/Windows/Fonts/arialbd.ttf'

def font(sz): return ImageFont.truetype(F_B, sz)

def nine(im, w, h, L, T, R, B, scale):
    """Ve 9-slice: border tinh theo px texture, ket qua o kich thuoc hien thi (w,h); scale = hien thi/texture."""
    W, H = im.size
    tw, th = round(w / scale), round(h / scale)
    out = Image.new('RGBA', (tw, th), (0, 0, 0, 0))
    xs = [(0, L, 0, L), (L, W - R, L, tw - R), (W - R, W, tw - R, tw)]
    ys = [(0, T, 0, T), (T, H - B, T, th - B), (H - B, H, th - B, th)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if sx1 > sx0 and sy1 > sy0 and dx1 > dx0 and dy1 > dy0:
                out.alpha_composite(im.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.LANCZOS), (dx0, dy0))
    return out.resize((w, h), Image.LANCZOS)

def text(img, xy, s, sz, fill=(255, 255, 255), anchor='la', stroke=2, sc=(26, 6, 40)):
    ImageDraw.Draw(img).text(xy, s, font=font(sz), fill=fill, anchor=anchor, stroke_width=stroke, stroke_fill=sc)

def paste(img, path, box):
    x, y, w, h = box
    img.alpha_composite(Image.open(A + path).convert('RGBA').resize((w, h), Image.LANCZOS), (x, y))

def hud(img, exp=154, expmax=250, lv=5, gold=30, kc=0):
    # khung thong tin nhan vat: texture 517x144, hien thi cao 72 (x0.5), 9-slice L150 T36 R70 B36
    plate = nine(Image.open(A + 'T_SF_PlateProfile.png').convert('RGBA'), 262, 72, 150, 36, 70, 36, 0.5)
    px, py = 4, 6
    # chan dung duoi khung: tam vong trong ~ (33,35) hien thi, ban kinh trong ~24
    paste(img, 'T_SF_Portrait_KimonoB.png', (px + 33 - 25, py + 35 - 25, 50, 50))
    img.alpha_composite(plate, (px, py))
    # Lv
    paste(img, 'T_SF_BadgeLevel.png', (px - 2, py + 44, 30, 30))
    text(img, (px + 13, py + 61), f'Lv{lv}', 12, anchor='mm', stroke=2)
    # ten + so EXP
    text(img, (px + 78, py + 30), 'Kiếm Sĩ', 15, anchor='lm')
    text(img, (px + 232, py + 31), f'{exp}/{expmax}', 12, fill=(196, 255, 170), anchor='rm', stroke=2)
    # thanh EXP: track 9-slice 64x28 (L14 R14 T10 B10) -> 156x12 ; fill 64x20 (L10 R10) theo ti le
    bx, by, bw, bh = px + 74, py + 41, 160, 13
    img.alpha_composite(nine(Image.open(A + 'T_SF_ExpTrack.png').convert('RGBA'), bw, bh, 14, 10, 14, 10, 0.5), (bx, by))
    fw = max(10, round((bw - 6) * exp / expmax))
    img.alpha_composite(nine(Image.open(A + 'T_SF_ExpFill.png').convert('RGBA'), fw, bh - 6, 10, 6, 10, 6, 0.5), (bx + 3, by + 3))
    # vi: 2 chip xep doc, texture 404x72 -> cao 32, 9-slice L60 T20 R60 B20
    chip = Image.open(A + 'T_SF_ChipWallet.png').convert('RGBA')
    for i, (ic, val, col) in enumerate([('T_SF_Icon_Gold.png', gold, (255, 226, 120)), ('T_SF_Icon_Diamond.png', kc, (150, 245, 255))]):
        cx, cy = 388, 7 + i * 37
        img.alpha_composite(nine(chip, 146, 32, 60, 20, 60, 20, 32 / 72), (cx, cy))
        paste(img, ic, (cx - 14, cy - 3, 38, 38))
        text(img, (cx + 128, cy + 16), f'{val:,}'.replace(',', '.'), 17, fill=col, anchor='rm', stroke=2)

def swap_bg(shot, bg):
    """Thay nen phang (16,1,32) bang nen moi, mem o mep; giu thanh tab (y>=880)."""
    W, H = shot.size
    sp, bp = shot.load(), bg.load()
    out = shot.copy(); op = out.load()
    for y in range(880):
        for x in range(W):
            r, g, b = sp[x, y][:3]
            d = math.sqrt((r - 16) ** 2 + (g - 1) ** 2 + (b - 32) ** 2)
            if d < 22:
                t = 1 - d / 22
                br = bp[x, y]
                op[x, y] = tuple(round(br[i] * t + (r, g, b)[i] * (1 - t)) for i in range(3)) + (255,)
    return out

def clear_old_hud(img, bg=None):
    if bg is None:
        ImageDraw.Draw(img).rectangle((0, 0, 539, 80), fill=BG_FLAT + (255,))
    else:
        img.paste(bg.crop((0, 0, 540, 81)), (0, 0))

shot = Image.open(BASE).convert('RGBA')
# A: HUD moi, nen giu nguyen
a = shot.copy(); clear_old_hud(a); hud(a); a.save(D + 'mockup/A_hud_only.png')
# B/C: HUD moi + nen
for tag, f in [('B_hud_bg_mist', 'T_SF_BgHome_Mist.png'), ('C_hud_bg_gradient', 'T_SF_BgHome_Gradient.png')]:
    bg = Image.open(A + f).convert('RGBA')
    m = swap_bg(shot, bg); clear_old_hud(m, bg); hud(m); m.save(D + 'mockup/' + tag + '.png')
# so sanh 4 anh canh nhau (truoc / A / B / C)
imgs = [shot] + [Image.open(D + 'mockup/' + n + '.png') for n in ('A_hud_only', 'B_hud_bg_mist', 'C_hud_bg_gradient')]
sheet = Image.new('RGBA', (540 * 4 + 30, 990), (40, 40, 40, 255))
for i, im in enumerate(imgs):
    sheet.alpha_composite(im, (i * 550, 30))
    text(sheet, (i * 550 + 270, 15), ['Hiện tại', 'A: HUD mới', 'B: + nền sương', 'C: + nền gradient'][i], 18, anchor='mm')
sheet.save(D + 'mockup/compare_all.png')
# phong to HUD 2x de soat chu
z = Image.new('RGBA', (1080, 3 * 180 + 20), (40, 40, 40, 255))
for i, n in enumerate(('A_hud_only', 'B_hud_bg_mist', 'C_hud_bg_gradient')):
    z.alpha_composite(Image.open(D + 'mockup/' + n + '.png').crop((0, 0, 540, 90)).resize((1080, 180), Image.LANCZOS), (0, i * 185))
z.save(D + 'mockup/hud_zoom2x.png')
print('ok')
# bang asset tren nen toi (soat mep trong suot)
import os
names = ['T_SF_Icon_Gold', 'T_SF_Icon_Diamond', 'T_SF_BadgeLevel', 'T_SF_Portrait_KimonoB', 'T_SF_ChipWallet', 'T_SF_PlateProfile', 'T_SF_ExpTrack', 'T_SF_ExpFill']
sh = Image.new('RGBA', (1100, 560), (30, 15, 45, 255)); x, y = 10, 30
for n in names:
    im = Image.open(A + n + '.png').convert('RGBA')
    if im.height < 40: im = im.resize((im.width * 3, im.height * 3), Image.NEAREST)
    if x + im.width > 1090: x, y = 10, y + 230
    sh.alpha_composite(im, (x, y)); text(sh, (x, y - 18), f'{n} {Image.open(A + n + ".png").size}', 11, anchor='la', stroke=1)
    x += max(im.width, 190) + 20
sh.save(D + 'mockup/assets_sheet.png')
print('sheet ok')
