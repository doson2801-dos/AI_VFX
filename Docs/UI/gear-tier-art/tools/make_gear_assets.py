"""Cat icon trang bi 6 o x 5 pham x 3 art tu sheet ChatGPT trong generated/ -> assets/.
Chay tu goc AI_VFX: I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I Docs/UI/gear-tier-art/tools/make_gear_assets.py

- Kiem: generated/sword_R{r}.png (3 kiem dung, mui len, trai -> phai = art 0..2)
    -> assets/T_SF_Gear_Weapon_R{r}_{a}.png      icon 256 (kiem xoay 45 do, mui len phai)
    -> assets/weapon_layer/T_SF_Weapon_R{r}_{a}.png  lop vu khi viec 7: mui thang len, ti le o 512 cua sheet Kimono B,
       cung canvas + cung pivot (diem nam) cho ca 15 thanh; so lieu trong weapon_layer/weapon_layer.json
- 5 o con lai: generated/gear_<Slot>.png (luoi 5 cot pham x 3 hang art) -> assets/T_SF_Gear_<Slot>_R{r}_{a}.png 256
- Tai nguyen: generated/materials.png (2 icon trai -> phai) -> T_SF_Icon_Stone / T_SF_Icon_Recipe 256 + ban 64 inline
- Khung o pham 5: T_SF_Slot_R4_Gold (doi mau tu T_SF_Slot_R4_Orange)
"""
import json, os, colorsys
from PIL import Image, ImageFilter

D = 'Docs/UI/gear-tier-art/'
G, A = D + 'generated/', D + 'assets/'
META = 'Docs/UI/meta-tabs-art/assets/'
REF = D + 'ref/ref_sword_straight.png'
os.makedirs(A + 'weapon_layer', exist_ok=True)
SLOTS = ['Hat', 'Armor', 'Boots', 'Ring', 'Jade']

def clean(im, thr=12):
    im = im.convert('RGBA')
    a = im.getchannel('A'); hist = a.histogram(); n = im.width * im.height
    if sum(hist[:thr]) < 0.05 * n:
        # ChatGPT tra 'nen trong' gia: nen trang alpha ~150-215, vat the alpha >= 245 -> keo lai alpha
        lo, hi = 218, 244
        im.putalpha(a.point(lambda v: 0 if v <= lo else (255 if v >= hi else round((v - lo) * 255 / (hi - lo)))))
        return im
    im.putalpha(a.point(lambda v: 0 if v < thr else v)); return im

def solid(im, t=128): return im.getchannel('A').point(lambda v: 255 if v > t else 0)

def trim(im, t=24): return im.crop(im.getchannel('A').point(lambda v: 255 if v > t else 0).getbbox())

def fit_square(im, size, margin=0.05):
    im = trim(im); s = int(size * (1 - 2 * margin)); r = min(s / im.width, s / im.height)
    im = im.resize((max(1, round(im.width * r)), max(1, round(im.height * r))), Image.LANCZOS)
    c = Image.new('RGBA', (size, size)); c.alpha_composite(im, ((size - im.width) // 2, (size - im.height) // 2)); return c

def components(im, min_area=4000, step=4):
    """Cum alpha roi nhau -> list bbox (x0,y0,x1,y1)."""
    a = im.getchannel('A').point(lambda v: 255 if v > 24 else 0).resize((im.width // step, im.height // step)).filter(ImageFilter.MaxFilter(3))
    w, h = a.size; px = a.load(); seen = bytearray(w * h); boxes = []
    for y in range(h):
        for x in range(w):
            if px[x, y] and not seen[y * w + x]:
                st = [(x, y)]; seen[y * w + x] = 1; x0 = x1 = x; y0 = y1 = y; cnt = 0
                while st:
                    cx, cy = st.pop(); cnt += 1
                    x0, x1, y0, y1 = min(x0, cx), max(x1, cx), min(y0, cy), max(y1, cy)
                    for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                        if 0 <= nx < w and 0 <= ny < h and px[nx, ny] and not seen[ny * w + nx]:
                            seen[ny * w + nx] = 1; st.append((nx, ny))
                if cnt * step * step >= min_area:
                    boxes.append((max(0, x0 * step - 2), max(0, y0 * step - 2), min(im.width, (x1 + 1) * step + 2), min(im.height, (y1 + 1) * step + 2)))
    return boxes

def grid_sort(boxes, rows):
    boxes = sorted(boxes, key=lambda b: (b[1] + b[3]) / 2)
    n = len(boxes) // rows
    return [sorted(boxes[i * n:(i + 1) * n], key=lambda b: b[0]) for i in range(rows)]

def grid_cells(sh, cols=5, rows=3, pad=10):
    """Luoi 5 x 3: cum alpha dac (>100) gan vao o theo tam, gop bbox moi o (glow / tia sang dinh nhau khong lam hong)."""
    W, H = sh.size; cw, ch = W / cols, H / rows
    core = sh.copy(); core.putalpha(sh.getchannel('A').point(lambda v: 255 if v > 100 else 0))
    cells = [[None] * cols for _ in range(rows)]
    for b in components(core, min_area=600, step=2):
        cx, cy = (b[0] + b[2]) / 2, (b[1] + b[3]) / 2
        i, j = min(rows - 1, int(cy // ch)), min(cols - 1, int(cx // cw))
        o = cells[i][j]
        cells[i][j] = b if o is None else (min(o[0], b[0]), min(o[1], b[1]), max(o[2], b[2]), max(o[3], b[3]))
    for i in range(rows):
        for j in range(cols):
            assert cells[i][j], ('o trong', i, j)
            b = cells[i][j]; cells[i][j] = (max(0, b[0] - pad), max(0, b[1] - pad), min(W, b[2] + pad), min(H, b[3] + pad))
    return cells

def save(im, path): im.save(path); return path

# ---------------- kiem ----------------
def sword_geom(im):
    """im: kiem dung, da trim. Tra (tip_y, tsuba_cy, grip_cx) theo pixel cua im."""
    a = solid(im); W, H = a.size
    widths = []
    for y in range(H):
        b = a.crop((0, y, W, y + 1)).getbbox(); widths.append((b[2] - b[0]) if b else 0)
    tip = next(y for y in range(H) if widths[y])
    lo, hi = int(H * 0.55), int(H * 0.92)
    ymax = max(range(lo, hi), key=lambda y: widths[y]); mw = widths[ymax]
    y0 = ymax
    while y0 > lo and widths[y0 - 1] >= 0.8 * mw: y0 -= 1
    y1 = ymax
    while y1 < hi and widths[y1 + 1] >= 0.8 * mw: y1 += 1
    tsuba = (y0 + y1) / 2
    # tam chuoi: trung binh tam cac hang ngay duoi tsuba
    xs = []
    for y in range(y1 + 4, min(H, y1 + 4 + int(H * 0.08))):
        b = a.crop((0, y, W, y + 1)).getbbox()
        if b: xs.append((b[0] + b[2]) / 2)
    return tip, tsuba, sum(xs) / len(xs), (y0, y1)

REF_TIP, REF_TSUBA, GRIP_OFF = 19, 167, 28.1   # do tu ref_sword_straight.png (o 512), notes kimono-b-layers/anchors
REF_BLADE = REF_TSUBA - REF_TIP                  # 148 px

def make_swords():
    layer, meta = [], {}
    for r in range(5):
        sh = clean(Image.open(G + f'sword_R{r}.png'))
        bx = sorted(components(sh), key=lambda b: b[0])
        assert len(bx) == 3, (r, len(bx), bx)
        for k, b in enumerate(bx):
            sw = trim(sh.crop(b))
            tip, ts, gx, tsb = sword_geom(sw)
            s = REF_BLADE / (ts - tip)
            sm = sw.resize((round(sw.width * s), round(sw.height * s)), Image.LANCZOS)
            layer.append((r, k, sm, gx * s, ts * s + GRIP_OFF, ts * s))
            # icon 256: xoay 45 do, mui len phai (giong T_SF_Gear_Weapon cu)
            ic = sw.rotate(-45, resample=Image.BICUBIC, expand=True)
            save(fit_square(ic, 256, 0.04), A + f'T_SF_Gear_Weapon_R{r}_{k}.png')
            meta[f'R{r}_{k}'] = {'src_bbox': b, 'scale_from_sheet': round(s, 4), 'tsuba_rows_sheet': tsb}
    # canvas chung: pivot = diem nam
    L = max(l[3] for l in layer)
    R_ = max(l[2].width - l[3] for l in layer)
    T = max(l[4] for l in layer); B = max(l[2].height - l[4] for l in layer)
    half = int(max(L, R_)) + 4; top = int(T) + 4; bot = int(B) + 4
    CW, CH = 2 * half, top + bot
    out = {'canvas': [CW, CH], 'pivot_px': [half, top], 'pivot_norm_unity': [0.5, round(bot / CH, 4)],
           'note': 'Pivot = diem nam (tsuba + 28.1 px theo chieu chuoi, o 512 cua sheet Kimono B). Mui thang len (goc 0). '
                   'Ti le: luoi dai tu tsuba toi mui = 148 px nhu kiem goc idle f0. Dat sprite tai anchor_px + angle_deg + mirror + scale '
                   'trong Docs/UI/kimono-b-layers/anchors/kb_sword_anchors.json.', 'items': {}}
    for r, k, sm, gx, gy, ty in layer:
        c = Image.new('RGBA', (CW, CH)); ox, oy = round(half - gx), round(top - gy)
        c.alpha_composite(sm, (ox, oy))
        save(c, A + f'weapon_layer/T_SF_Weapon_R{r}_{k}.png')
        out['items'][f'T_SF_Weapon_R{r}_{k}'] = {'tsuba_px': [half, round(oy + ty, 1)], 'tip_y': oy + 0, 'sprite_size': list(sm.size)} | meta[f'R{r}_{k}']
    json.dump(out, open(A + 'weapon_layer/weapon_layer.json', 'w'), indent=1)
    print('swords ok, canvas', CW, CH, 'pivot', half, top)

# ---------------- 5 o con lai ----------------
def make_gear():
    done = []
    for slot in SLOTS:
        p = G + f'gear_{slot}.png'
        if not os.path.exists(p): continue
        sh = clean(Image.open(p))
        for a_, row in enumerate(grid_cells(sh)):
            for r, b in enumerate(row):
                save(fit_square(sh.crop(b), 256, 0.06), A + f'T_SF_Gear_{slot}_R{r}_{a_}.png')
        done.append(slot)
    print('gear ok', done)

# ---------------- tai nguyen ----------------
def make_materials():
    p = G + 'materials.png'
    if not os.path.exists(p): return
    sh = clean(Image.open(p))
    bx = sorted(components(sh, min_area=20000), key=lambda b: b[0])
    assert len(bx) == 2, bx
    for n, b in zip(['T_SF_Icon_Stone', 'T_SF_Icon_Recipe'], bx):
        ic = fit_square(sh.crop(b), 256, 0.04); save(ic, A + n + '.png')
        save(fit_square(sh.crop(b), 64, 0.02), A + n + '_64.png')
    print('materials ok')

# ---------------- khung o pham 5: vang kim ----------------
def make_gold_frame():
    im = Image.open(META + 'T_SF_Slot_R4_Orange.png').convert('RGBA')
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s > 0.35 and 0.0 <= h <= 0.14:          # vien cam -> vang kim, sang hon, giam bao hoa nhe
                h = 0.122 + 0.012 * v; s = min(1, s * 1.0); v = min(1, v * 1.06)
                r, g, b = [round(c * 255) for c in colorsys.hsv_to_rgb(h, s, v)]
                px[x, y] = (r, g, b, a)
    save(im, A + 'T_SF_Slot_R4_Gold.png'); print('gold frame ok')

if __name__ == '__main__':
    import sys
    what = sys.argv[1:] or ['swords', 'gear', 'materials', 'frame']
    if 'frame' in what: make_gold_frame()
    if 'swords' in what: make_swords()
    if 'gear' in what: make_gear()
    if 'materials' in what: make_materials()
