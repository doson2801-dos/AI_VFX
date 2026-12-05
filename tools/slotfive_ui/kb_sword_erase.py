"""B1 / B2 (plan_2026-12-05 viec 7): xoa kiem khoi sheet than Kimono B + cat lop ngon tay. PROTOTYPE idle + attack.

Chay tu goc AI_VFX (AI_Anim venv, -I). Chi doc Assets, chi ghi vao Docs/UI/kimono-b-layers/prototype/.
  python -I tools/slotfive_ui/kb_sword_erase.py masks          # mask kiem + diem tiep xuc than -> chon frame can ChatGPT
  python -I tools/slotfive_ui/kb_sword_erase.py grid NAME a/i [a/i ...]   # luoi 2x2 (<=4 o) cho ChatGPT edit
  python -I tools/slotfive_ui/kb_sword_erase.py merge NAME OUT.png        # can chinh ket qua ChatGPT, ghep CHI vung mask
  python -I tools/slotfive_ui/kb_sword_erase.py build                     # than da xoa kiem + ngon tay + kiem moi -> GIF / contact

Mask kiem (moi o): luoi thep (close 7, lap lo) + tsuba vang + dai chuoi doc truc (tsuba -> dau chuoi) tru da tay,
no 3 px de an vien toi; khong an vao da (giu ban tay). Vung mask nam tren nen -> alpha 0; vung mask nam tren than
(than bi luoi che) -> lay tu anh ChatGPT da can chinh, chi trong mask (+ lam mem 1 px), ngoai mask giu nguyen pixel.
Lop ngon tay: da trong ban kinh quanh hand_px (do o B0) + vien 1 px, cat tu sheet goc; ve tren kiem moi.
"""
import sys, json, math
from pathlib import Path
import numpy as np
import cv2
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).parent))
import kb_weapon_anchor as K   # noqa: E402
import make_idle_breath as MIB  # noqa: E402  (chi dung ham warp, khong chay build)

ART = Path('Assets/SlotFive/Art/Characters/KimonoB')
ANCH = Path('Docs/UI/kimono-b-layers/anchors/kb_sword_anchors.json')
WL = Path('Docs/UI/gear-tier-art/assets/weapon_layer')
OUT = Path('Docs/UI/kimono-b-layers/prototype')
CELL = 512
CHROMA = (0, 177, 64)
PROTO = {'idle': [0], 'attack': list(range(11))}
WEAPONS = ['T_SF_Weapon_R0_0', 'T_SF_Weapon_R2_1', 'T_SF_Weapon_R4_2']


def load(an):
    j = json.loads((ART / f'kb_{an}.json').read_text(encoding='utf-8'))
    im = np.array(Image.open(ART / f'kb_{an}.png').convert('RGBA'))
    return j, im


def cell_of(an, i):
    j, im = load(an)
    f = j['frames'][i]
    return im[f['y']:f['y'] + CELL, f['x']:f['x'] + CELL].copy(), f


ANC = None


def anchor(an, i):
    global ANC
    if ANC is None:
        ANC = json.loads(ANCH.read_text(encoding='utf-8'))
    return ANC['anims'][an][i]


def sword_mask(cell, r):
    """Mask xoa kiem. Neu xoa ca dai chuoi lam ban tay roi khoi than (chuoi nam DUOI co tay / bao co tay, vd attack
    f1 / f2) thi chi xoa chuoi toi ngay sau tay, va ghi r['_behind_t'] = khoang cach (px) tu tsuba: phan kiem moi xa
    hon moc nay ve SAU than."""
    m = _sword_mask(cell, r, None)
    r['_behind_t'] = None
    if r.get('hand_px'):
        c = cell.copy()
        c[m] = 0
        a = (c[..., 3] > 0).astype(np.uint8)
        n, lab, st, _ = cv2.connectedComponentsWithStats(a, 8)
        hx, hy = (int(round(v)) for v in r['hand_px'])
        ys, xs = np.nonzero(a)
        if len(xs):
            k = np.argmin((xs - hx) ** 2 + (ys - hy) ** 2)
            hc = lab[ys[k], xs[k]]
            if st[hc, cv2.CC_STAT_AREA] < 0.5 * st[1:, cv2.CC_STAT_AREA].max():
                ht = math.dist(r['hand_px'], r['tsuba_px'])
                r['_behind_t'] = ht + 4
                # giu lai dai co tay noi ban tay voi than (pixel trong mask, xa hon tay, gan CA tay lan than);
                # dau chuoi thoi ra nen (chi cham tay) van bi xoa
                big = 1 + int(np.argmax(st[1:, cv2.CC_STAT_AREA]))
                T = np.array(r['tsuba_px'])
                up = K.rot(r['angle_deg'], np.array([[0.0, -1.0]]))[0]
                yy, xx = np.mgrid[0:CELL, 0:CELL]
                tt = (xx - T[0]) * (-up[0]) + (yy - T[1]) * (-up[1])
                k9 = np.ones((19, 19), np.uint8)
                restore = m & (tt > ht + 4) & (cell[..., 3] > 0) \
                    & cv2.dilate((lab == hc).astype(np.uint8), k9).astype(bool) \
                    & cv2.dilate((lab == big).astype(np.uint8), k9).astype(bool)
                m2 = m & ~restore
                c2 = cell.copy()
                c2[m2] = 0
                n2, lab2, st2, _ = cv2.connectedComponentsWithStats((c2[..., 3] > 0).astype(np.uint8), 8)
                if st2[lab2[ys[k], xs[k]], cv2.CC_STAT_AREA] >= 0.5 * st2[1:, cv2.CC_STAT_AREA].max():
                    m = m2
                else:
                    m = _sword_mask(cell, r, ht + 4)
    return m


def _sword_mask(cell, r, limit_t):
    al, steel, gold, skin = K.masks(cell)
    b = K.find_blade(steel, gold)
    m = cv2.morphologyEx(b['blade'].astype(np.uint8), cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8))
    ff = m.copy()
    h, w = ff.shape
    flood = np.zeros((h + 2, w + 2), np.uint8)
    cv2.floodFill(ff, flood, (0, 0), 1)
    m = m | (1 - ff)                                        # lap lo trong luoi (gan song toi)
    m |= b['tsuba_mask'].astype(np.uint8)
    # dai chuoi
    T = np.array(r['tsuba_px'])
    up = K.rot(r['angle_deg'], np.array([[0.0, -1.0]]))[0]
    hl = ANC['reference']['handle_len_px'] * r['scale'] + 4
    hw = 7 * max(r['scale'], 0.8)
    yy, xx = np.mgrid[0:CELL, 0:CELL]
    P = np.stack([xx - T[0], yy - T[1]], -1)
    t = P @ (-up)
    perp = np.abs(P @ np.array([up[1], -up[0]]))
    hl = hl - 2                                            # khong an qua dau chuoi vao co tay / bao co tay
    if limit_t is not None:
        hl = min(hl, limit_t)
    strip = (t > -3) & (t < hl) & (perp < hw + 1) & (cell[..., 3] > 0)
    m |= strip.astype(np.uint8)
    # kiem chuan dat theo neo B0: bat mui luoi / doan luoi ma mau thep khong bat duoc (chi phan nam tren nen)
    tm = np.zeros((CELL, CELL), np.uint8)
    pb = K.place(ref_sword(), r['angle_deg'], r['mirror'], r['scale'], T).round().astype(int)
    ok = (pb[:, 0] >= 0) & (pb[:, 0] < CELL) & (pb[:, 1] >= 0) & (pb[:, 1] < CELL)
    tm[pb[ok, 1], pb[ok, 0]] = 1
    tm = cv2.morphologyEx(tm, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    # luoi tach theo mau chi lay phan gan kiem chuan (tat trang / dep dinh vao mui luoi o idle bi loai)
    m &= cv2.dilate(tm, np.ones((15, 15), np.uint8)) | strip.astype(np.uint8) | b['tsuba_mask'].astype(np.uint8)
    m |= tm
    # cum vang (tsuba / mu chuoi) cham tsuba hoac dai chuoi (khong lay dep rom o gan mui luoi)
    gn, glab = cv2.connectedComponents(gold.astype(np.uint8), 8)
    near = cv2.dilate((strip | b['tsuba_mask']).astype(np.uint8), np.ones((9, 9), np.uint8)).astype(bool)
    for g in range(1, gn):
        c = glab == g
        if c.sum() < 900 and (c & near).any():
            m |= c.astype(np.uint8)
    m = cv2.dilate(m, np.ones((11, 11), np.uint8))         # no 5 px: vien toi + song luoi toi
    # bao ve da that (cum >= 60 px); vet sang vang nhat cua tsuba cung lot nguong 'da' nhung chi la net manh
    sn, slab, sst, _ = cv2.connectedComponentsWithStats(skin.astype(np.uint8), 8)
    big_skin = np.isin(slab, [k for k in range(1, sn) if sst[k, cv2.CC_STAT_AREA] >= 60])
    protect = cv2.dilate(big_skin.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool)
    m = m.astype(bool) & ~protect          # ca pixel vien mo (alpha thap) cua kiem
    return m


_REF = None


def ref_sword():
    global _REF
    if _REF is None:
        c, _ = cell_of('idle', 0)
        _REF = K.build_reference(c)
    return _REF


def drop_islands(c, min_area=300):
    """Sau khi xoa: bo manh nho tach roi than (mui luoi / vien sot)."""
    a = (c[..., 3] > 0).astype(np.uint8)
    n, lab, st, _ = cv2.connectedComponentsWithStats(a, 8)
    for k in range(1, n):
        if st[k, cv2.CC_STAT_AREA] < min_area:
            c[lab == k] = 0
    return c


def fingers_layer(cell, r):
    if not r.get('held') or not r.get('hand_px'):
        return np.zeros_like(cell)
    al, steel, gold, skin = K.masks(cell)
    hx, hy = r['hand_px']
    yy, xx = np.mgrid[0:CELL, 0:CELL]
    near = ((xx - hx) ** 2 + (yy - hy) ** 2) < (24 * max(r['scale'], 0.8)) ** 2
    n, lab = cv2.connectedComponents((skin & near).astype(np.uint8), 8)
    keep = np.zeros_like(skin)
    for k in range(1, n):
        c = lab == k
        if c.sum() >= 15:
            keep |= c
    keep = cv2.dilate(keep.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool) & al & ~steel
    out = np.zeros_like(cell)
    out[keep] = cell[keep]
    return out


def contact(cell, m):
    """Ti le vien mask cham than (alpha ngoai mask) -> can ve lai bang ChatGPT."""
    al = cell[..., 3] > 128
    ring = cv2.dilate(m.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool) & ~m
    return float((ring & al).sum() / max(ring.sum(), 1))


def on_bg(img, bg=(58, 96, 60)):
    c = Image.new('RGBA', (img.shape[1], img.shape[0]), bg + (255,))
    c.alpha_composite(Image.fromarray(img))
    return c


def cmd_masks():
    OUT.mkdir(parents=True, exist_ok=True)
    tiles, rep = [], []
    for an, idx in PROTO.items():
        for i in idx:
            cell, f = cell_of(an, i)
            r = anchor(an, i)
            m = sword_mask(cell, r)
            fg = fingers_layer(cell, r)
            c = contact(cell, m)
            rep.append((an, i, f['name'], round(c, 3), int(m.sum())))
            v = cell.copy()
            v[m] = (v[m] * 0.3 + np.array([255, 0, 0, 255]) * 0.7).astype(np.uint8)
            fm = fg[..., 3] > 0
            v[fm] = (v[fm] * 0.4 + np.array([255, 255, 0, 255]) * 0.6).astype(np.uint8)
            t = on_bg(v)
            ImageDraw.Draw(t).text((8, 8), f'{an} {i} {f["name"]} contact {c:.2f}', fill='white')
            tiles.append(t.resize((384, 384)))
    sh = Image.new('RGB', (4 * 384, ((len(tiles) + 3) // 4) * 384))
    for k, t in enumerate(tiles):
        sh.paste(t.convert('RGB'), ((k % 4) * 384, (k // 4) * 384))
    sh.save(OUT / 'masks_check.png')
    for x in rep:
        print(*x)


def cmd_grid(name, keys):
    """2x2 o 512 tren nen chroma, de ChatGPT xoa kiem. Luu kem danh sach o."""
    gd = OUT / 'gpt'
    gd.mkdir(parents=True, exist_ok=True)
    g = np.zeros((1024, 1024, 3), np.uint8)
    g[:] = CHROMA
    meta = []
    for k, key in enumerate(keys):
        an, i = key.split('/')
        cell, _ = cell_of(an, int(i))
        a = cell[..., 3:4].astype(float) / 255
        rgb = cell[..., :3] * a + np.array(CHROMA) * (1 - a)
        X, Y = (k % 2) * 512, (k // 2) * 512
        g[Y:Y + 512, X:X + 512] = rgb.astype(np.uint8)
        meta.append(dict(key=key, x=X, y=Y))
    Image.fromarray(g).save(gd / f'{name}_in.png')
    (gd / f'{name}_in.json').write_text(json.dumps(meta, indent=1), encoding='utf-8')
    print(gd / f'{name}_in.png')


def align(src_gray, dst_gray, valid):
    """ECC affine: tim warp dua anh ChatGPT (dst) ve o goc (src), chi dung vung valid (ngoai mask, co than)."""
    warp = np.eye(2, 3, dtype=np.float32)
    try:
        _, warp = cv2.findTransformECC(src_gray, dst_gray, warp, cv2.MOTION_AFFINE,
                                       (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-6),
                                       valid.astype(np.uint8), 5)
    except cv2.error:
        pass
    return warp


def cmd_merge(name, outpng):
    gd = OUT / 'gpt'
    meta = json.loads((gd / f'{name}_in.json').read_text(encoding='utf-8'))
    res = np.array(Image.open(outpng).convert('RGB'))
    if res.shape[:2] != (1024, 1024):
        res = cv2.resize(res, (1024, 1024), interpolation=cv2.INTER_AREA)
    fixed = gd / 'fixed'
    fixed.mkdir(exist_ok=True)
    for e in meta:
        an, i = e['key'].split('/')
        i = int(i)
        cell, _ = cell_of(an, i)
        r = anchor(an, i)
        m = sword_mask(cell, r)
        X, Y = e['x'], e['y']
        # vung o rong hon de ECC co le
        pad = 24
        x0, y0 = max(X - pad, 0), max(Y - pad, 0)
        big = res[y0:y0 + 512 + 2 * pad, x0:x0 + 512 + 2 * pad]
        a = cell[..., 3:4].astype(float) / 255
        orig_rgb = (cell[..., :3] * a + np.array(CHROMA) * (1 - a)).astype(np.uint8)
        cand = big[(Y - y0):(Y - y0) + 512, (X - x0):(X - x0) + 512]
        valid = (cell[..., 3] > 128) & ~cv2.dilate(m.astype(np.uint8), np.ones((25, 25), np.uint8)).astype(bool)
        sg = cv2.cvtColor(orig_rgb, cv2.COLOR_RGB2GRAY).astype(np.float32)
        dg = cv2.cvtColor(np.ascontiguousarray(cand), cv2.COLOR_RGB2GRAY).astype(np.float32)
        w = align(sg, dg, valid)
        al_img = cv2.warpAffine(np.ascontiguousarray(cand), w, (512, 512), flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP,
                                borderMode=cv2.BORDER_REPLICATE)
        err = float(np.abs(al_img.astype(int) - orig_rgb.astype(int))[valid].mean())
        # alpha trong mask: chroma -> trong suot
        d = np.abs(al_img.astype(int) - np.array(CHROMA)).sum(-1)
        hsv = cv2.cvtColor(al_img, cv2.COLOR_RGB2HSV)
        green = (hsv[..., 0] > 45) & (hsv[..., 0] < 85) & (hsv[..., 1] > 90) & (hsv[..., 2] > 70)
        alpha_new = np.where(green | (d < 90), 0, 255).astype(np.uint8)
        alpha_new = cv2.morphologyEx(alpha_new, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
        new = cell.copy()
        mm = m.copy()
        new[mm, :3] = al_img[mm]
        new[mm, 3] = alpha_new[mm]
        # mep chroma con dinh: day mau xanh ve trung tinh
        # vien xanh: pixel con ngả xanh ro (hue xanh la, bao hoa) -> trong suot; con lai khu xanh G <= max(R, B)
        hv0 = cv2.cvtColor(np.ascontiguousarray(new[..., :3]), cv2.COLOR_RGB2HSV).astype(int)
        gk = mm & (hv0[..., 0] > 40) & (hv0[..., 0] < 90) & (hv0[..., 1] > 60)
        new[gk] = 0
        g = new[..., 1].astype(int)
        mx = np.maximum(new[..., 0], new[..., 2]).astype(int)
        sp = mm & (new[..., 3] > 0) & (g > mx)
        new[sp, 1] = mx[sp].astype(np.uint8)
        # ChatGPT doi khi de lai vet tsuba / chuoi vang trong vung ve lai: inpaint (OpenCV) cac pixel vang-nau trong mask
        hv = cv2.cvtColor(np.ascontiguousarray(new[..., :3]), cv2.COLOR_RGB2HSV).astype(int)
        skin = K.masks(cell)[3]
        bad = mm & (new[..., 3] > 0) & (hv[..., 0] >= 8) & (hv[..., 0] <= 34) & (hv[..., 1] >= 45) & (hv[..., 2] >= 50)             & ~cv2.dilate(skin.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool)
        bad = cv2.dilate(bad.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool) & mm & (new[..., 3] > 0)
        if bad.any():
            new[..., :3] = cv2.inpaint(np.ascontiguousarray(new[..., :3]), bad.astype(np.uint8), 4, cv2.INPAINT_TELEA)
        Image.fromarray(new).save(fixed / f'{an}_{i:02d}.png')
        print(e['key'], 'align err %.1f' % err, 'warp', np.round(w, 3).tolist())


def clean_tsuba(c, r):
    """Vet vien tsuba vang con sot sat nam tay (vung bao ve da): xoa pixel vang-nau quanh tsuba, tru da."""
    hsv = cv2.cvtColor(np.ascontiguousarray(c[..., :3]), cv2.COLOR_RGB2HSV).astype(int)
    al, steel, gold, skin = K.masks(c)
    tx, ty = r['tsuba_px']
    yy, xx = np.mgrid[0:CELL, 0:CELL]
    near = (xx - tx) ** 2 + (yy - ty) ** 2 < (24 * r["scale"]) ** 2
    goldish = (hsv[..., 0] >= 10) & (hsv[..., 0] <= 34) & (hsv[..., 1] >= 45) & (hsv[..., 2] >= 60)
    kill = near & goldish & ~cv2.dilate(skin.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool)
    c[kill] = 0
    return c


def erased_cell(an, i):
    """Than da xoa kiem: dung ban ChatGPT da ghep neu co, khong thi xoa mask ve trong suot."""
    p = OUT / 'gpt' / 'fixed' / f'{an}_{i:02d}.png'
    cell, _ = cell_of(an, i)
    # o trung pixel voi o da sua (vd attack f7 = f0): lay ban ghep moi nhat trong cac o giong nhau
    import hashlib
    hc = hashlib.md5(cell.tobytes()).hexdigest()
    cands = []
    for q in (OUT / 'gpt' / 'fixed').glob('*.png') if (OUT / 'gpt' / 'fixed').exists() else []:
        a2, i2 = q.stem.rsplit('_', 1)
        if hashlib.md5(cell_of(a2, int(i2))[0].tobytes()).hexdigest() == hc:
            cands.append(q)
    if cands:
        p = max(cands, key=lambda q: q.stat().st_mtime)
    r = anchor(an, i)
    if p.exists():
        return drop_islands(clean_tsuba(np.array(Image.open(p).convert('RGBA')), r))
    m = sword_mask(cell, r)
    c = cell.copy()
    c[m] = 0
    return drop_islands(clean_tsuba(c, r))


def weapon_sprite(name):
    return np.array(Image.open(WL / f'{name}.png').convert('RGBA'))


def place_weapon(spr, r, pivot):
    if r['mirror']:
        spr = spr[:, ::-1].copy()
        px = spr.shape[1] - pivot[0]
    else:
        px = pivot[0]
    t = math.radians(r['angle_deg'])
    c, s = math.cos(t), math.sin(t)
    sc = r['scale']
    M = np.array([[c * sc, s * sc, 0.0], [-s * sc, c * sc, 0.0]])
    M[:, 2] = np.array(r['anchor_px']) - M[:, :2] @ np.array([px, pivot[1]])
    # premultiplied de vien sach
    a = spr[..., 3:].astype(np.float32) / 255
    pm = np.dstack([spr[..., :3] * a, spr[..., 3:].astype(np.float32)])
    w = cv2.warpAffine(pm, M, (CELL, CELL), flags=cv2.INTER_LINEAR, borderValue=(0, 0, 0, 0))
    al = w[..., 3:] / 255
    rgb = np.where(al > 1e-3, w[..., :3] / np.maximum(al, 1e-3), 0)
    return np.dstack([rgb, w[..., 3:]]).clip(0, 255).astype(np.uint8)


def over(dst, src):
    a = Image.fromarray(dst)
    a.alpha_composite(Image.fromarray(src))
    return np.array(a)


def idle_frames(E0, M0, f0cell):
    """Idle: than f0 da xoa kiem, uon theo nhip tho cua tung frame (MIB.warp), chi thay vung mask (giu mat / chop)."""
    j, im = load('idle')
    out = []
    for i, f in enumerate(j['frames']):
        orig = im[f['y']:f['y'] + CELL, f['x']:f['x'] + CELL].copy()
        s = f['breath']
        Ew = MIB.warp(E0, s)
        Mw = MIB.warp(np.dstack([np.zeros((CELL, CELL, 3), np.uint8), (M0 * 255).astype(np.uint8)]), s)[..., 3] > 127
        Mw = cv2.dilate(Mw.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool)
        c = orig.copy()
        c[Mw] = Ew[Mw]
        out.append((f, orig, c))
    return out


def cmd_build():
    OUT.mkdir(parents=True, exist_ok=True)
    wl = json.loads((WL / 'weapon_layer.json').read_text(encoding='utf-8'))
    pivot = wl['pivot_px']
    sprs = {n: weapon_sprite(n) for n in WEAPONS}
    anims = {}
    # idle
    f0cell, _ = cell_of('idle', 0)
    r0 = anchor('idle', 0)
    E0 = erased_cell('idle', 0)
    M0 = sword_mask(f0cell, r0)
    anims['idle'] = [(f, orig, body, anchor('idle', k)) for k, (f, orig, body) in enumerate(idle_frames(E0, M0, f0cell))]
    j, im = load('attack')
    anims['attack'] = []
    for i, f in enumerate(j['frames']):
        orig = im[f['y']:f['y'] + CELL, f['x']:f['x'] + CELL].copy()
        anims['attack'].append((f, orig, erased_cell('attack', i), anchor('attack', i)))
    for an, frs in anims.items():
        variants = {'orig': [], 'body': []}
        for n in WEAPONS:
            variants[n] = []
        for f, orig, body, r in frs:
            variants['orig'].append(orig)
            variants['body'].append(body)
            fg = fingers_layer(orig, r)
            sword_mask(orig, r)                                 # dat r['_behind_t']
            for n in WEAPONS:
                wp = place_weapon(sprs[n], r, pivot)
                if r.get('_behind_t'):
                    # phan chuoi xa hon tay: ve SAU than (co tay de len chuoi)
                    T = np.array(r['tsuba_px'])
                    up = K.rot(r['angle_deg'], np.array([[0.0, -1.0]]))[0]
                    yy, xx = np.mgrid[0:CELL, 0:CELL]
                    tt = (xx - T[0]) * (-up[0]) + (yy - T[1]) * (-up[1])
                    back = wp.copy()
                    back[tt <= r['_behind_t']] = 0
                    wp[tt > r['_behind_t']] = 0
                    c = over(back, body)
                    c = over(c, wp)
                else:
                    c = over(body, wp)
                if r.get('held'):
                    c = over(c, fg)
                variants[n].append(c)
        dur = [f['duration_ms'] for f, *_ in frs]
        # GIF: goc | than | 3 kiem canh nhau
        keys = ['orig', 'body'] + WEAPONS
        labels = ['goc', 'than (xoa kiem)'] + [n.replace('T_SF_Weapon_', '') for n in WEAPONS]
        crop = (40, 40, 472, 500) if an == 'attack' else (110, 150, 362, 490)
        cw, ch = crop[2] - crop[0], crop[3] - crop[1]
        gframes = []
        for k in range(len(frs)):
            row = Image.new('RGBA', (cw * len(keys), ch + 22), (58, 96, 60, 255))
            d = ImageDraw.Draw(row)
            for q, key in enumerate(keys):
                row.alpha_composite(on_bg(variants[key][k]).crop(crop), (q * cw, 22))
                d.text((q * cw + 6, 4), labels[q], fill='white')
            d.text((cw * len(keys) - 120, 4), f'{an} {k} {frs[k][0].get("name", "")}', fill=(255, 255, 160))
            gframes.append(row.convert('RGB'))
        gframes[0].save(OUT / f'proto_{an}.gif', save_all=True, append_images=gframes[1:], duration=dur, loop=0,
                        disposal=2)
        # contact sheet: o duy nhat, hang = bien the
        uniq = []
        seen = set()
        for k, (f, *_) in enumerate(frs):
            if (f['x'], f['y']) not in seen:
                seen.add((f['x'], f['y']))
                uniq.append(k)
        tw, th = cw // 2 * 2, ch
        sheet = Image.new('RGB', (len(uniq) * cw, len(keys) * (ch + 4)), (30, 30, 30))
        for q, key in enumerate(keys):
            for u, k in enumerate(uniq):
                sheet.paste(on_bg(variants[key][k]).crop(crop).convert('RGB'), (u * cw, q * (ch + 4)))
            ImageDraw.Draw(sheet).text((4, q * (ch + 4) + 4), labels[q], fill='white')
        sheet.save(OUT / f'contact_{an}.png')
        # tang doi chieu: than da xoa kiem va lop ngon tay rieng (PNG) de B3 dung thu
        ld = OUT / 'layers' / an
        ld.mkdir(parents=True, exist_ok=True)
        for k in uniq:
            f, orig, body, r = frs[k]
            Image.fromarray(body).save(ld / f'body_{k:02d}_{f.get("name", "")}.png')
            Image.fromarray(fingers_layer(orig, r)).save(ld / f'fingers_{k:02d}_{f.get("name", "")}.png')
        print(an, len(frs), 'frames', len(uniq), 'unique')


if __name__ == '__main__':
    K.ANIMS  # noqa
    cmd = sys.argv[1]
    if cmd == 'masks':
        ANC = json.loads(ANCH.read_text(encoding='utf-8'))
        cmd_masks()
    elif cmd == 'grid':
        cmd_grid(sys.argv[2], sys.argv[3:])
    elif cmd == 'merge':
        ANC = json.loads(ANCH.read_text(encoding='utf-8'))
        cmd_merge(sys.argv[2], sys.argv[3])
    elif cmd == 'build':
        ANC = json.loads(ANCH.read_text(encoding='utf-8'))
        cmd_build()
