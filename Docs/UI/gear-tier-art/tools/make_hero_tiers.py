"""Ban xem truoc: Kimono B mac Ao theo 5 pham (chi doi mau + glow, phuong an f) + cam kiem pham tuong ung (weapon_layer).
Chay tu goc AI_VFX: I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I Docs/UI/gear-tier-art/tools/make_hero_tiers.py

BAN TAM truoc B1/B2: kiem goc duoc xoa bang mask kiem chuan dat theo neo + cv2.inpaint (Telea), ngon tay cat tu frame goc
(da quanh neo) dat len tren kiem moi. Khong dung cho game, chi de art lead xem mau ao / kiem.
"""
import csv, json, os, sys
import numpy as np, cv2
from PIL import Image, ImageFilter, ImageOps

D = 'Docs/UI/gear-tier-art/'
A, M, OUT = D + 'assets/', D + 'mockup/', D + 'mockup/hero_layers/'
SRC = 'Assets/SlotFive/Art/Characters/KimonoB/'
ANC = 'Docs/UI/kimono-b-layers/anchors/'
os.makedirs(OUT, exist_ok=True)

# frame dung trong preview: (anim, index trong json)
FRAMES = [('idle', 0), ('attack', 3), ('run', 2)]
ROW_NAME = {'idle': 'Idle f0', 'attack': 'Attack f2', 'run': 'Run pass_a'}
ART = [0, 1, 0, 2, 0]   # art kiem dung cho moi pham trong preview

# Bang mau ao (bong -> sang). Ao goc: xam den am V ~ 18..75 / 255.
PAL = [((92, 88, 98), (238, 232, 216)),      # Trang: trang nga / xam
       ((14, 52, 34), (104, 190, 110)),      # Luc
       ((14, 32, 78), (96, 156, 236)),       # Lam
       ((38, 16, 66), (168, 104, 226)),      # Tim
       ((18, 16, 22), (74, 62, 54))]         # Hoang Kim: den am + vien vang kim
TRIM = [None, None, None, (214, 170, 255), (255, 206, 84)]   # vien trong (piping)
# 2026-12-05 art lead: KHONG hao quang / glow quanh nhan vat cho Tim / Hoang Kim -> tat glow, va dehalo() xoa vien sang ban trong
GLOW = [None, None, None, None, None]

rows = {(r['anim'], int(r['index'])): r for r in csv.DictReader(open(ANC + 'kb_sword_anchors.csv', encoding='utf-8-sig'))}
ref = Image.open(ANC + 'ref_sword_straight.png').convert('RGBA'); REF_PIV = (70.0, 195.1)
wl = json.load(open(A + 'weapon_layer/weapon_layer.json')); WPIV = tuple(wl['pivot_px'])

def place(sprite, piv, anchor, ang, scale, mirror, size=512):
    """Dat sprite (pivot piv) tai anchor, xoay ang (nguoc chieu kim dong ho, nhu Unity), scale, lat."""
    sp = sprite
    if mirror: sp = ImageOps.mirror(sp); piv = (sp.width - piv[0], piv[1])
    if scale != 1:
        sp = sp.resize((max(1, round(sp.width * scale)), max(1, round(sp.height * scale))), Image.LANCZOS); piv = (piv[0] * scale, piv[1] * scale)
    S = 2 * int(max(sp.size) + 4); big = Image.new('RGBA', (S, S))
    big.alpha_composite(sp, (round(S / 2 - piv[0]), round(S / 2 - piv[1])))
    big = big.rotate(ang, resample=Image.BICUBIC, center=(S / 2, S / 2))
    out = Image.new('RGBA', (size + 2 * S, size + 2 * S)); out.alpha_composite(big, (round(anchor[0] - S / 2) + S, round(anchor[1] - S / 2) + S))
    return out.crop((S, S, S + size, S + size))

def frame(anim, idx):
    r = rows[(anim, idx)]; cx, cy = json.loads(r['cell'])
    im = Image.open(SRC + f'kb_{anim}.png').convert('RGBA').crop((cx, cy, cx + 512, cy + 512))
    return im, r

def skin_mask(hsv): return (hsv[..., 0] <= 13) & (hsv[..., 1] >= 30) & (hsv[..., 1] <= 170) & (hsv[..., 2] >= 150)

def strip_sword(im, r):
    """Xoa kiem goc (tam). Tra ve (anh da xoa, mask ngon tay RGBA)."""
    anchor = json.loads(r['anchor_px']); ang = float(r['angle_deg']); sc = float(r['scale']); mir = r['mirror'] == 'True'
    a = np.array(im); hsv = cv2.cvtColor(np.ascontiguousarray(a[..., :3]), cv2.COLOR_RGB2HSV)
    m = np.array(place(ref, REF_PIV, anchor, ang, sc * 1.12, mir))[..., 3] > 40   # dai hon 12%: luoi goc ve dai hon kiem chuan o vai frame
    m = cv2.dilate(m.astype(np.uint8), np.ones((7, 7), np.uint8)) > 0
    # chi xoa pixel giong kiem: thep (S thap, V cao) / vang / nau chuoi / vien den sat kiem; giu da
    skin = skin_mask(hsv)
    E = m & ~skin & (a[..., 3] > 0)
    # ngon tay: da trong ban kinh 22 quanh neo
    yy, xx = np.mgrid[:512, :512]
    near = (xx - anchor[0]) ** 2 + (yy - anchor[1]) ** 2 < 22 ** 2
    fing = np.zeros_like(a); fm = cv2.dilate((skin & near).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    fing[fm] = a[fm]
    rgb = cv2.inpaint(np.ascontiguousarray(a[..., :3]), E.astype(np.uint8) * 255, 6, cv2.INPAINT_TELEA)
    al = cv2.inpaint(np.ascontiguousarray(a[..., 3]), E.astype(np.uint8) * 255, 6, cv2.INPAINT_TELEA)
    al = np.where(E, np.where(al > 225, 255, 0), a[..., 3]).astype(np.uint8)
    out = np.dstack([rgb, al]); out[al == 0] = 0
    return Image.fromarray(out), Image.fromarray(fing)

def cloth_mask(im):
    a = np.array(im); hsv = cv2.cvtColor(np.ascontiguousarray(a[..., :3]), cv2.COLOR_RGB2HSV)
    V, S = hsv[..., 2].astype(int), hsv[..., 1].astype(int)
    m = (a[..., 3] > 100) & (V >= 18) & (V <= 110) & (S < 110)
    n, lab, st, _ = cv2.connectedComponentsWithStats(m.astype(np.uint8), connectivity=8)
    keep = np.zeros(n, bool); keep[1:] = st[1:, cv2.CC_STAT_AREA] >= 250
    return keep[lab], V

def recolor(im, r):
    m, V = cloth_mask(im)
    a = np.array(im).astype(float)
    lo, hi = np.array(PAL[r][0], float), np.array(PAL[r][1], float)
    t = np.clip((V - 18) / (75 - 18), 0, 1) ** 0.9
    col = lo + (hi - lo) * t[..., None]
    a[..., :3] = np.where(m[..., None], col, a[..., :3])
    if TRIM[r] is not None:
        # vien trong 2 px doc mep vung ao (sat net den) -> sang mau trim
        inner = cv2.erode(m.astype(np.uint8), np.ones((7, 7), np.uint8)) > 0
        sil = np.array(im)[..., 3] > 0
        outer = cv2.dilate((~sil).astype(np.uint8), np.ones((11, 11), np.uint8)) > 0   # chi mep ngoai bong (vien ao, gau tay), bo nep trong
        edge = m & ~inner & outer
        tc = np.array(TRIM[r], float) * (0.85 + 0.3 * t[..., None])
        a[..., :3] = np.where(edge[..., None], tc, a[..., :3])
    out = Image.fromarray(a.clip(0, 255).astype(np.uint8))
    return out

def glow(im, r):
    if GLOW[r] is None: return im
    col, k = GLOW[r]
    al = im.getchannel('A').filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(7))
    g = Image.new('RGBA', im.size, col + (0,)); g.putalpha(al.point(lambda v: int(v * k)))
    out = Image.new('RGBA', im.size); out.alpha_composite(g); out.alpha_composite(im); return out

def dehalo(im, iters=60, gmax=22.0, dark=38, min_area=60):
    """Xoa hao quang / glow / lap lanh quanh nhan vat (art lead 2026-12-05).
    Loang tu nen trong vao trong qua cac pixel "min" (gradient nho, khong phai net den): glow la mang mau tron, con
    nhan vat luon co net den bao ngoai nen vet loang dung o net. Sau do bo cum nho roi rac (tia lap lanh)."""
    a = np.array(im).copy()
    g = cv2.GaussianBlur(cv2.cvtColor(np.ascontiguousarray(a[..., :3]), cv2.COLOR_RGB2GRAY).astype(np.float32), (3, 3), 0)
    grad = np.hypot(cv2.Sobel(g, cv2.CV_32F, 1, 0), cv2.Sobel(g, cv2.CV_32F, 0, 1)) / 4
    soft = ((grad < gmax) & (g > dark)) | (a[..., 3] < 200)
    bg = a[..., 3] == 0
    k = np.ones((3, 3), np.uint8)
    for _ in range(iters):
        grow = (cv2.dilate(bg.astype(np.uint8), k) > 0) & soft & ~bg
        if not grow.any(): break
        bg |= grow
    a[bg] = 0
    n, lab, st, _ = cv2.connectedComponentsWithStats((a[..., 3] > 0).astype(np.uint8), connectivity=8)
    small = np.zeros(n, bool); small[1:] = st[1:, cv2.CC_STAT_AREA] < min_area
    a[small[lab]] = 0
    return Image.fromarray(a)

def hero(anim, idx, r):
    im, row = frame(anim, idx)
    base, fing = strip_sword(im, row)
    body = recolor(base, r)
    sw = dehalo(Image.open(A + f'weapon_layer/T_SF_Weapon_R{r}_{ART[r]}.png').convert('RGBA'))
    sword = place(sw, WPIV, json.loads(row['anchor_px']), float(row['angle_deg']), float(row['scale']), row['mirror'] == 'True')
    out = body.copy(); out.alpha_composite(sword); out.alpha_composite(fing)
    return glow(out, r)

if __name__ == '__main__':
    sys.path.insert(0, 'Docs/UI/meta-tabs-art/tools'); sys.path.insert(0, D + 'tools')
    import make_mockups as mm
    names = ['Trắng', 'Lục', 'Lam', 'Tím', 'Hoàng Kim']
    cols = [(232, 232, 240), (110, 224, 122), (111, 180, 255), (213, 140, 255), (255, 213, 74)]
    box = (40, 30, 472, 500); W, H = box[2] - box[0], box[3] - box[1]
    sheet = Image.new('RGBA', (5 * W + 6 * 10 + 120, 3 * H + 4 * 10 + 40), (34, 14, 52, 255))
    from PIL import ImageDraw
    d = ImageDraw.Draw(sheet); f = mm.font(9); f2 = mm.font(7)
    for c, nm in enumerate(names):
        d.text((120 + 10 + c * (W + 10) + W / 2, 22), nm, font=f, fill=cols[c], anchor='mm')
    orig = []
    for j, (an, ix) in enumerate(FRAMES):
        d.text((60, 40 + 10 + j * (H + 10) + H / 2), ROW_NAME[an], font=f2, fill='white', anchor='mm')
        for r in range(5):
            h = hero(an, ix, r); h.save(OUT + f'kb_{an}_{ix}_R{r}.png')
            sheet.alpha_composite(h.crop(box), (120 + 10 + r * (W + 10), 40 + 10 + j * (H + 10)))
    sheet.save(M + 'hero_tiers.png'); print('hero_tiers ok')

    # ---- man Trang bi: nhan vat mac do tung pham tren be ----
    import make_gear_mockups as gm
    shots = []
    for r in range(5):
        h = Image.open(OUT + f'kb_idle_0_R{r}.png')
        mm.hero_sprite = lambda h=h: h.crop(h.getbbox())
        gm.WORN = [(0, r, ART[r], gm.CAP[r] // 2, False), (1, r, 0, gm.CAP[r] // 2, False), (2, r, 1, gm.CAP[r] // 2, False),
                   (3, r, 2, gm.CAP[r] // 2, False), (4, r, 0, gm.CAP[r] // 2, False), (5, r, 1, gm.CAP[r] // 2, False)]
        s = gm.screen_equip(); shots.append(s)
        if r == 4: s.save(M + 'hero_tiers_equip_R4.png')
    W2, H2 = 432, 768
    out = Image.new('RGBA', (5 * W2 + 6 * 12, H2 + 60), (40, 40, 40, 255)); d = ImageDraw.Draw(out)
    for r, s in enumerate(shots):
        out.alpha_composite(s.resize((W2, H2), Image.LANCZOS), (12 + r * (W2 + 12), 48))
        d.text((12 + r * (W2 + 12) + W2 / 2, 24), names[r], font=mm.font(10), fill=cols[r], anchor='mm')
    out.save(M + 'hero_tiers_equip.png'); print('equip ok')
