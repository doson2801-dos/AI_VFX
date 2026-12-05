"""B0 (plan_2026-12-05 viec 7, phuong an f): do diem neo kiem cua Kimono B tu dong tren sheet hien co.

Chay (AI_Anim venv, -I), tu goc project AI_VFX:
  python -I tools/slotfive_ui/kb_weapon_anchor.py --src Assets/SlotFive/Art/Characters/KimonoB \
      --out Docs/UI/kimono-b-layers/anchors [--overrides Docs/UI/kimono-b-layers/anchors/kb_sword_overrides.json]
Chi DOC anh nguon; chi GHI vao --out.

Phuong phap (chi tiet: notes.md cung thu muc out):
1. Mask mau tren moi o 512 (HSV OpenCV): thep = S<45 & V>=105 (luoi xam trang, khong gom vien toi);
   vang = H 12..32 & S>=90 & V>=110 (tsuba / dau chuoi / dep / mat); da = H<=25 & 30<=S<=170 & V>=150.
2. Luoi = thanh phan lien thong thep (sau close 3x3) dai nhat & thuon nhat (PCA). Dau goc luoi = dau gan cum vang
   nhat; tsuba = tam cum vang do (neu khong co: dau goc luoi).
3. Kiem chuan = luoi + tsuba cua idle f0, dua ve he chuan (tsuba o goc, luoi chi thang len = goc 0).
   Moi o: tim (goc, lat guong, scale, dich +-4 px) de diem mau kiem chuan trung luoi nhieu nhat (F1) -> goc, scale.
4. Neo nam tay = diem cung tren kiem chuan (tsuba + G0 theo chieu chuoi, G0 do tu tay trong idle f0) dat theo goc /
   scale da tim -> sprite vu khi cung (pivot = neo) dat vao dung cho. Tay do that (da gan truc chuoi) ghi rieng.
5. z: diem kiem chuan (co 2 px) roi vao vung co alpha nhung khong phai thep / vang = bi che. Bi che > 12 % -> back.
6. grip_occluded = co da tren doan chuoi; held = da cach neo <= 14 px.
Goc (angle_deg): quy uoc Unity, 0 = mui kiem chi thang len, duong = xoay nguoc chieu kim dong ho tren man hinh.
"""
import argparse, json, csv, math
from pathlib import Path
import numpy as np
import cv2
from PIL import Image, ImageDraw, ImageFont

ANIMS = ['idle', 'run_start', 'run', 'run_stop', 'attack', 'skill', 'hit', 'die']
CELL = 512
OCC_BACK = 0.12
REF_EXCLUDE_LINE = ((220.0, 393.3), (265.0, 440.0))  # o idle f0: mep luoi duoi-trai, tat nam ben trai-duoi


def masks(cell):
    rgb = cell[..., :3]
    al = cell[..., 3] > 128
    hsv = cv2.cvtColor(np.ascontiguousarray(rgb), cv2.COLOR_RGB2HSV)
    H, S, V = (hsv[..., i].astype(int) for i in range(3))
    steel = al & (S < 45) & (V >= 105)
    gold = al & (H >= 12) & (H <= 32) & (S >= 90) & (V >= 110)
    skin = al & (H <= 25) & (S >= 30) & (S <= 170) & (V >= 150) & ~gold
    return al, steel, gold, skin


def rot(theta_deg, pts):
    """Xoay vector anh (y xuong) nguoc chieu kim dong ho tren man hinh theta do."""
    t = math.radians(theta_deg)
    c, s = math.cos(t), math.sin(t)
    x, y = pts[..., 0], pts[..., 1]
    return np.stack([x * c + y * s, -x * s + y * c], -1)


def unity_angle(dx, dy):
    return math.degrees(math.atan2(-dx, -dy)) % 360


def find_blade(steel, gold):
    m = cv2.morphologyEx(steel.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8))
    n, lab, stats, _ = cv2.connectedComponentsWithStats(m, 8)
    best = None
    for i in range(1, n):
        if stats[i, cv2.CC_STAT_AREA] < 150:
            continue
        ys, xs = np.nonzero(lab == i)
        P = np.stack([xs, ys], 1).astype(float)
        c = P.mean(0)
        ev, evec = np.linalg.eigh(np.cov((P - c).T))
        major = evec[:, 1]
        proj = (P - c) @ major
        L = proj.max() - proj.min()
        el = math.sqrt(ev[1] / max(ev[0], 1e-6))
        score = L * min(el, 6)
        if best is None or score > best[0]:
            best = (score, i, P, c, major, proj, L, el)
    if best is None:
        return None
    _, i, P, c, major, proj, L, el = best
    blade = lab == i
    e1 = P[proj <= proj.min() + 5].mean(0)
    e2 = P[proj >= proj.max() - 5].mean(0)
    gn, glab, gst, gcen = cv2.connectedComponentsWithStats(gold.astype(np.uint8), 8)
    gcomps = []
    for g in range(1, gn):
        if 12 <= gst[g, cv2.CC_STAT_AREA] <= 900:
            gy, gx = np.nonzero(glab == g)
            gcomps.append((g, np.stack([gx, gy], 1).astype(float), gcen[g]))

    def near(e):
        bd, bc = 1e9, None
        for g, gp, gc in gcomps:
            d = np.sqrt(((gp - e) ** 2).sum(1)).min()
            if d < bd:
                bd, bc = d, (g, gc)
        return bd, bc
    d1, c1 = near(e1)
    d2, c2 = near(e2)
    if d1 <= d2:
        base, tip, dg, cg = e1, e2, d1, c1
    else:
        base, tip, dg, cg = e2, e1, d2, c2
    tsuba_found = cg is not None and dg < 25
    tsuba = np.array(cg[1]) if tsuba_found else base.copy()
    tsuba_mask = (glab == cg[0]) if tsuba_found else np.zeros_like(blade)
    return dict(blade=blade, base=base, tip=tip, tsuba=tsuba, tsuba_found=tsuba_found,
                tsuba_mask=tsuba_mask, L=L, elong=el)


def build_reference(cell):
    al, steel, gold, skin = masks(cell)
    b = find_blade(steel, gold)
    # sua tay kiem chuan: o idle f0 tat trang dinh vao mui luoi -> cat phan duoi-trai duong mep luoi
    (x0, y0), (x1, y1) = REF_EXCLUDE_LINE
    yy, xx = np.mgrid[0:CELL, 0:CELL]
    cross = (x1 - x0) * (yy - y0) - (y1 - y0) * (xx - x0)
    b['blade'] = b['blade'] & ~(cross > 0)
    T0 = b['tsuba']
    ys, xs = np.nonzero(b['blade'])
    P = np.stack([xs, ys], 1).astype(float)
    far = P[np.argmax(((P - T0) ** 2).sum(1))]
    th0 = unity_angle(*(far - T0))
    canon = rot(-th0, P - T0)                    # luoi trong he chuan (chi len: y am)
    ty, tx = np.nonzero(b['tsuba_mask'])
    tsu = rot(-th0, np.stack([tx, ty], 1).astype(float) - T0)
    # chuoi: di theo -huong luoi tu tsuba
    d = (far - T0) / np.linalg.norm(far - T0)
    hand_t, handle_len = [], 0
    sy, sx = np.nonzero(skin)
    S = np.stack([sx, sy], 1).astype(float) - T0
    t = S @ (-d)
    perp = np.abs(S @ np.array([-d[1], d[0]]))
    sel = (t > 4) & (t < 90) & (perp < 12)
    G0 = float(np.median(t[sel])) if sel.sum() > 10 else 24.0
    for k in range(4, 120):
        p = (T0 - d * k).round().astype(int)
        if not (0 <= p[0] < CELL and 0 <= p[1] < CELL) or not al[p[1], p[0]]:
            break
        handle_len = k
    blade_len = float(np.linalg.norm(far - T0))
    # duong tam luoi trong he chuan (cho kiem tra z doc theo luoi, khong phu thuoc be rong luoi tung frame)
    center = []
    for tt in range(8, int(blade_len) - 6, 2):
        selc = np.abs(-canon[:, 1] - tt) <= 1
        if selc.sum() >= 3:
            center.append((float(np.median(canon[selc, 0])), -float(tt)))
    return dict(T0=T0, th0=th0, canon=canon, tsuba=tsu, G0=G0, handle_len=handle_len, center=np.array(center),
                blade_len=blade_len, cell=cell, blade_mask=b['blade'], tsuba_mask=b['tsuba_mask'])


def fit(ref, steel_blade, steel_any, T, al):
    pts = ref['canon'][::2]
    tgt = steel_blade
    n_t = tgt.sum()

    def score(theta, mir, s, off):
        q = pts.copy()
        if mir:
            q[:, 0] = -q[:, 0]
        p = rot(theta, q * s) + T + off
        pi = p.round().astype(int)
        ok = (pi[:, 0] >= 0) & (pi[:, 0] < CELL) & (pi[:, 1] >= 0) & (pi[:, 1] < CELL)
        hit = np.zeros(len(pi), bool)
        hit[ok] = tgt[pi[ok, 1], pi[ok, 0]]
        # F1 xap xi: diem mau / 2 vi lay moi 2 pixel
        # moi diem mau = 2 pixel kiem chuan = 2*s^2 pixel o dich (Dice xap xi)
        a = 2.0 * s * s
        return 2 * hit.sum() * a / (len(pi) * a + n_t)
    best = (-1,)
    for mir in (False, True):
        for s in np.arange(0.70, 1.36, 0.05):
            for th in range(0, 360, 3):
                f = score(th, mir, s, np.zeros(2))
                if f > best[0]:
                    best = (f, th, mir, s, np.zeros(2))
    f, th, mir, s, off = best
    for th2 in np.arange(th - 3, th + 3.01, 0.5):
        for s2 in np.arange(s - 0.05, s + 0.051, 0.01):
            for dx in range(-4, 5):
                for dy in range(-4, 5):
                    o = np.array([dx, dy], float)
                    f2 = score(th2, mir, s2, o)
                    if f2 > best[0]:
                        best = (f2, th2, mir, s2, o)
    return best


def place(ref, theta, mir, s, T, which='canon'):
    q = ref[which].copy()
    if mir:
        q[:, 0] = -q[:, 0]
    return rot(theta, q * s) + T


def measure(cell, ref, override=None):
    al, steel, gold, skin = masks(cell)
    b = find_blade(steel, gold)
    if b is None:
        return dict(visible=False, notes='khong thay luoi')
    T = b['tsuba']
    f1, th, mir, s, off = fit(ref, b['blade'], steel, T, al)
    T = T + off
    th = float(th) % 360
    up = rot(th, np.array([[0.0, -1.0]]))[0]          # huong mui kiem
    hdir = -up
    grip = T + hdir * ref['G0'] * s
    # tay that: da gan truc chuoi
    sy, sx = np.nonzero(skin)
    S = np.stack([sx, sy], 1).astype(float) - T
    t = S @ hdir
    perp = np.abs(S @ np.array([-hdir[1], hdir[0]]))
    sel = (t > 2) & (t < ref['handle_len'] * s + 8) & (perp < 8)
    hand = None
    if sel.sum() > 25:
        hand = T + hdir * float(np.median(t[sel]))
    grip_occ = bool(sel.sum() > 12)
    held = hand is not None and np.linalg.norm(hand - grip) <= 14
    # z: diem kiem chuan da dat, co lai 2 px
    bm = np.zeros((CELL, CELL), np.uint8)
    pb = place(ref, th, mir, s, T).round().astype(int)
    ok = (pb[:, 0] >= 0) & (pb[:, 0] < CELL) & (pb[:, 1] >= 0) & (pb[:, 1] < CELL)
    bm[pb[ok, 1], pb[ok, 0]] = 1
    bm = cv2.morphologyEx(bm, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8))
    core = cv2.erode(bm, np.ones((5, 5), np.uint8)).astype(bool)
    n_core = max(core.sum(), 1)
    # z doc theo duong tam luoi: moi mau co thep / vang trong o 5x5 -> thay; khong thep ma co alpha -> bi che;
    # khong alpha -> het luoi (luoi frame nay ngan hon) bo qua
    pc = place(ref, th, mir, s, T, 'center').round().astype(int)
    sv = cv2.dilate((steel | gold).astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool)
    n_see = n_cov = n_cov_skin = 0
    for x, y in pc:
        if not (0 <= x < CELL and 0 <= y < CELL):
            continue
        if sv[y, x]:
            n_see += 1
        elif al[y, x]:
            n_cov += 1
            n_cov_skin += bool(skin[max(0, y - 2):y + 3, max(0, x - 2):x + 3].any())
    occ = n_cov / max(n_see + n_cov, 1)
    occ_skin = n_cov_skin / max(n_see + n_cov, 1)
    ring = cv2.dilate(bm, np.ones((13, 13), np.uint8)).astype(bool) & ~cv2.dilate(bm, np.ones((5, 5), np.uint8)).astype(bool)
    body_contact = (ring & al & ~steel).sum() / max(ring.sum(), 1)
    z = 'back' if occ > OCC_BACK else 'front'
    # chieu dai luoi thay duoc: pham vi pixel luoi doc truc tu tsuba
    by, bx = np.nonzero(b['blade'])
    Bp = np.stack([bx, by], 1).astype(float) - T
    length = float(np.percentile(Bp @ up, 99.5)) if len(Bp) else 0.0
    # nhoe: ti le alpha ban trong quanh luoi
    a = cell[..., 3]
    soft = ((a > 10) & (a < 200) & cv2.dilate(bm, np.ones((7, 7), np.uint8)).astype(bool)).sum() / max(bm.sum(), 1)
    notes = []
    if not b['tsuba_found']:
        notes.append('khong thay tsuba vang -> dung dau goc luoi')
    if not held:
        notes.append('tay khong nam chuoi (roi / tha)' if hand is None else 'tay lech neo %.0f px' % np.linalg.norm(hand - grip))
    if occ > OCC_BACK:
        notes.append('luoi bi che %.0f%%' % (occ * 100))
    if body_contact < 0.12:
        notes.append('kiem tach khoi than, z khong anh huong')
    if soft > 0.2:
        notes.append('alpha mem quanh luoi %.0f%% (nhoe?)' % (soft * 100))
    conf = 'high' if (f1 >= 0.80 and b['tsuba_found'] and held) else ('medium' if f1 >= 0.65 else 'low')
    r = dict(visible=True, anchor_px=[round(float(grip[0]), 1), round(float(grip[1]), 1)],
             angle_deg=round(th, 1), mirror=bool(mir), scale=round(float(s), 3),
             length_px=round(length, 1), z=z, grip_occluded=grip_occ, held=bool(held),
             tsuba_px=[round(float(T[0]), 1), round(float(T[1]), 1)],
             hand_px=None if hand is None else [round(float(hand[0]), 1), round(float(hand[1]), 1)],
             fit_f1=round(float(f1), 3), occluded_frac=round(float(occ), 3), occluded_by_skin=round(float(occ_skin), 3),
             body_contact=round(float(body_contact), 3), soft_alpha=round(float(soft), 3),
             confidence=conf, source='auto', notes='; '.join(notes))
    if override:
        for k, v in override.items():
            if k not in ('why',):
                r[k] = v
        r['source'] = 'manual'
        r['notes'] = (r['notes'] + '; ' if r['notes'] else '') + 'override: ' + override.get('why', '')
    return r


def font(sz):
    for f in ('C:/Windows/Fonts/arial.ttf', 'C:/Windows/Fonts/segoeui.ttf'):
        try:
            return ImageFont.truetype(f, sz)
        except OSError:
            pass
    return ImageFont.load_default()


def ref_sword_rgba(ref):
    """Cat kiem chuan tu idle f0 (luoi + vien + tsuba + doan chuoi) va xoay ve goc 0, tsuba o (W/2, PAD_TOP+len)."""
    cell = ref['cell']
    m = (ref['blade_mask'] | ref['tsuba_mask']).astype(np.uint8)
    m = cv2.dilate(m, np.ones((5, 5), np.uint8))
    T0, th0 = ref['T0'], ref['th0']
    up = rot(th0, np.array([[0.0, -1.0]]))[0]
    for k in range(0, ref['handle_len'] + 1):
        p = (T0 - up * k).round().astype(int)
        cv2.circle(m, (int(p[0]), int(p[1])), 6, 1, -1)
    rgba = cell.copy()
    rgba[..., 3] = (rgba[..., 3] * m).astype(np.uint8)
    W = 140
    H = int(ref['blade_len'] + ref['handle_len'] + 40)
    cy = int(ref['blade_len'] + 20)
    # anh xa dich -> nguon: p_src = T0 + rot(th0, p_dst - (W/2, cy))
    t = math.radians(th0)
    c, s = math.cos(t), math.sin(t)
    M = np.array([[c, s, T0[0] - c * W / 2 - s * cy], [-s, c, T0[1] + s * W / 2 - c * cy]])
    out = cv2.warpAffine(rgba, M, (W, H), flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP,
                         borderMode=cv2.BORDER_CONSTANT, borderValue=(0, 0, 0, 0))
    return out, (W / 2, cy)


def draw_cell(cell, r, ref, title):
    bg = Image.new('RGBA', (CELL, CELL), (58, 96, 60, 255))
    bg.alpha_composite(Image.fromarray(cell))
    ov = np.zeros((CELL, CELL, 4), np.uint8)
    if r.get('visible'):
        T = np.array(r['tsuba_px'])
        pb = place(ref, r['angle_deg'], r['mirror'], r['scale'], T).round().astype(int)
        ok = (pb[:, 0] >= 0) & (pb[:, 0] < CELL) & (pb[:, 1] >= 0) & (pb[:, 1] < CELL)
        mm = np.zeros((CELL, CELL), np.uint8)
        mm[pb[ok, 1], pb[ok, 0]] = 1
        mm = cv2.morphologyEx(mm, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8))
        ov[mm > 0] = (255, 60, 60, 110)
    bg.alpha_composite(Image.fromarray(ov))
    d = ImageDraw.Draw(bg)
    if r.get('visible'):
        T = np.array(r['tsuba_px'])
        th = r['angle_deg']
        up = rot(th, np.array([[0.0, -1.0]]))[0]
        tip = T + up * ref['blade_len'] * r['scale']
        pom = T - up * ref['handle_len'] * r['scale']
        d.line([tuple(pom), tuple(T)], fill=(255, 150, 0, 255), width=2)
        d.line([tuple(T), tuple(tip)], fill=(0, 220, 255, 255), width=2)
        a = r['anchor_px']
        d.ellipse([a[0] - 5, a[1] - 5, a[0] + 5, a[1] + 5], outline=(255, 255, 0, 255), width=2)
        d.line([a[0] - 9, a[1], a[0] + 9, a[1]], fill=(255, 255, 0, 255))
        d.line([a[0], a[1] - 9, a[0], a[1] + 9], fill=(255, 255, 0, 255))
        if r.get('hand_px'):
            h = r['hand_px']
            d.rectangle([h[0] - 3, h[1] - 3, h[0] + 3, h[1] + 3], outline=(255, 0, 255, 255), width=2)
    colz = {'front': (120, 255, 120), 'back': (255, 120, 120)}
    cc = {'high': (120, 255, 120), 'medium': (255, 220, 80), 'low': (255, 90, 90)}
    f = font(22)
    d.text((8, 6), title, fill=(255, 255, 255), font=f)
    if r.get('visible'):
        d.text((8, 32), '%.1f deg  s%.2f%s' % (r['angle_deg'], r['scale'], '  M' if r['mirror'] else ''), fill=(255, 255, 255), font=f)
        d.text((8, 58), 'z=%s  occ %.0f%%' % (r['z'], r['occluded_frac'] * 100), fill=colz[r['z']], font=f)
        d.text((8, 84), '%s  F1 %.2f%s' % (r['confidence'], r['fit_f1'], '  MANUAL' if r['source'] == 'manual' else ''), fill=cc[r['confidence']], font=f)
    else:
        d.text((8, 32), 'KHONG THAY KIEM', fill=(255, 90, 90), font=f)
    return bg


def fit_test(cells, ref, sw, piv, path):
    """Ban thu: kiem chuan (cat tu idle f0, xoay ve 0) dat lai theo tsuba / goc / lat / scale, phu do nhat len frame goc."""
    tiles = []
    f = font(20)
    for title, cell, r in cells:
        bg = Image.new('RGBA', (CELL, CELL), (58, 96, 60, 255))
        bg.alpha_composite(Image.fromarray(cell))
        left = bg.copy()
        if r.get('visible'):
            src = sw.copy()
            if r['mirror']:
                src = src[:, ::-1].copy()
            px, py = (sw.shape[1] - piv[0]) if r['mirror'] else piv[0], piv[1]
            t = math.radians(r['angle_deg'])
            c, sn = math.cos(t), math.sin(t)
            sc = r['scale']
            T = r['tsuba_px']
            # dich = T + R(theta) * sc * (src - piv)
            M = np.array([[c * sc, sn * sc, 0.0], [-sn * sc, c * sc, 0.0]])
            M[:, 2] = np.array(T) - M[:, :2] @ np.array([px, py])
            w = cv2.warpAffine(src, M, (CELL, CELL), flags=cv2.INTER_LINEAR, borderValue=(0, 0, 0, 0))
            tint = w.astype(float)
            tint[..., :3] = tint[..., :3] * 0.55 + np.array([255, 70, 70]) * 0.45
            tint[..., 3] *= 0.6
            bg.alpha_composite(Image.fromarray(tint.clip(0, 255).astype(np.uint8)))
            d = ImageDraw.Draw(bg)
            a = r['anchor_px']
            d.ellipse([a[0] - 4, a[1] - 4, a[0] + 4, a[1] + 4], outline=(255, 255, 0, 255), width=2)
        pair = Image.new('RGBA', (CELL * 2, CELL), (0, 0, 0, 255))
        pair.paste(left, (0, 0))
        pair.paste(bg, (CELL, 0))
        ImageDraw.Draw(pair).text((8, 6), title, fill=(255, 255, 255), font=f)
        tiles.append(pair.resize((CELL, CELL // 2), Image.LANCZOS))
    cols = 2
    rws = (len(tiles) + cols - 1) // cols
    sheet = Image.new('RGB', (cols * CELL, rws * CELL // 2), (30, 30, 30))
    for k, t in enumerate(tiles):
        sheet.paste(t.convert('RGB'), ((k % cols) * CELL, (k // cols) * (CELL // 2)))
    sheet.save(path)


FIT_TEST = [('idle', 0), ('run', 3), ('run_stop', 1), ('attack', 1), ('attack', 2), ('attack', 5), ('attack', 8),
            ('skill', 1), ('skill', 4), ('skill', 6), ('skill', 9), ('hit', 2), ('die', 3), ('die', 7)]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--src', required=True)
    ap.add_argument('--out', required=True)
    ap.add_argument('--overrides', default=None)
    a = ap.parse_args()
    src, out = Path(a.src), Path(a.out)
    out.mkdir(parents=True, exist_ok=True)
    ovr = {}
    if a.overrides and Path(a.overrides).exists():
        ovr = json.loads(Path(a.overrides).read_text(encoding='utf-8')).get('overrides', {})
    sheets = {}
    for an in ANIMS:
        sheets[an] = (json.loads((src / f'kb_{an}.json').read_text(encoding='utf-8')),
                      np.array(Image.open(src / f'kb_{an}.png').convert('RGBA')))
    j0, im0 = sheets['idle']
    f0 = j0['frames'][0]
    ref = build_reference(im0[f0['y']:f0['y'] + CELL, f0['x']:f0['x'] + CELL].copy())
    sw, piv = ref_sword_rgba(ref)
    Image.fromarray(sw).save(out / 'ref_sword_straight.png')
    result = dict(
        source=str(src).replace('\\', '/'), frame_size=[CELL, CELL], origin=j0['origin'],
        convention=dict(
            anchor_px='diem nam tay tren kiem cung (pivot sprite vu khi), toa do pixel trong o 512, goc tren-trai, y xuong',
            angle_deg='Unity: 0 = mui kiem chi thang len, duong = xoay nguoc chieu kim dong ho tren man hinh (localEulerAngles.z)',
            mirror='true = lat kiem chuan theo truc luoi (localScale.x = -1 truoc khi xoay)',
            scale='ti le kich thuoc so voi kiem trong idle f0',
            length_px='chieu dai luoi thay duoc tu tsuba toi mui (pixel o 512)',
            z='front = ve truoc than, back = sau than (luoi bi than che > %d %%)' % int(OCC_BACK * 100),
            grip_occluded='co tay / ngon (da) de len chuoi -> can lop ngon tay',
            held='tay that nam gan neo (<= 14 px)'),
        reference=dict(anim='idle', frame='f0', tsuba_px=[round(float(v), 1) for v in ref['T0']],
                       angle_deg=round(ref['th0'], 1), grip_offset_px=round(ref['G0'], 1),
                       blade_len_px=round(ref['blade_len'], 1), handle_len_px=ref['handle_len'],
                       sprite='ref_sword_straight.png', sprite_pivot_tsuba=list(piv),
                       sprite_pivot_grip=[piv[0], piv[1] + round(ref['G0'], 1)]),
        overrides=ovr, anims={})
    rows = []
    for an in ANIMS:
        j, im = sheets[an]
        cache = {}
        frames = []
        tiles = []
        for i, f in enumerate(j['frames']):
            key = (f['x'], f['y'])
            name = f.get('name', str(i))
            okey = f'{an}/{i}'
            if key not in cache or okey in ovr:
                cell = im[f['y']:f['y'] + CELL, f['x']:f['x'] + CELL].copy()
                r = measure(cell, ref, ovr.get(okey))
                if key not in cache:
                    cache[key] = r
                    tiles.append(draw_cell(cell, r, ref, f'{an} {i} {name}'))
            else:
                r = cache[key]
            rr = dict(index=i, name=name, cell=[f['x'], f['y']], duration_ms=f['duration_ms'], **r)
            frames.append(rr)
            rows.append(dict(anim=an, **{k: (json.dumps(v) if isinstance(v, list) else v) for k, v in rr.items()}))
        result['anims'][an] = frames
        cols = min(len(tiles), 6)
        rws = (len(tiles) + cols - 1) // cols
        sheet = Image.new('RGBA', (cols * 340, rws * 340), (30, 30, 30, 255))
        for k, t in enumerate(tiles):
            sheet.paste(t.resize((340, 340), Image.LANCZOS), ((k % cols) * 340, (k // cols) * 340))
        sheet.convert('RGB').save(out / f'check_{an}.png')
    ft = []
    for an, i in FIT_TEST:
        j, im = sheets[an]
        fr = j['frames'][i]
        ft.append((f'{an} {i} {fr.get("name", "")}', im[fr['y']:fr['y'] + CELL, fr['x']:fr['x'] + CELL].copy(),
                   result['anims'][an][i]))
    fit_test(ft, ref, sw, piv, out / 'check_fit_ref_sword.png')
    held = [fr for an in ANIMS for fr in result['anims'][an] if fr.get('held') and fr.get('hand_px')]
    dh = [math.dist(fr['hand_px'], fr['anchor_px']) for fr in held]
    if dh:
        print('hand-anchor px: median %.1f p90 %.1f max %.1f (n=%d)' % (np.median(dh), np.percentile(dh, 90), max(dh), len(dh)))
    (out / 'kb_sword_anchors.json').write_text(json.dumps(result, ensure_ascii=False, indent=1), encoding='utf-8')
    keys = ['anim', 'index', 'name', 'cell', 'duration_ms', 'visible', 'anchor_px', 'angle_deg', 'mirror', 'scale',
            'length_px', 'z', 'grip_occluded', 'held', 'tsuba_px', 'hand_px', 'fit_f1', 'occluded_frac',
            'occluded_by_skin', 'body_contact', 'soft_alpha', 'confidence', 'source', 'notes']
    with open(out / 'kb_sword_anchors.csv', 'w', newline='', encoding='utf-8-sig') as fh:
        w = csv.DictWriter(fh, keys, extrasaction='ignore')
        w.writeheader()
        w.writerows(rows)
    uniq = {}
    for an in ANIMS:
        for fr in result['anims'][an]:
            uniq[(an, tuple(fr['cell']))] = fr
    from collections import Counter
    print('cells', len(uniq), Counter(v['confidence'] for v in uniq.values() if v.get('visible')),
          Counter(v['z'] for v in uniq.values() if v.get('visible')), 'manual', sum(v['source'] == 'manual' for v in uniq.values()))
    print('ref', result['reference'])


if __name__ == '__main__':
    main()
