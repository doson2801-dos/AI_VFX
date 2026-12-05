"""Do + sua giat demo 3 bo (sets_anim) so voi sheet goc Kimono B. Chi ghi Docs/UI/gear-tier-art/sets_anim/.
Chay tu goc AI_VFX: I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I Docs/UI/gear-tier-art/tools/fix_set_jitter.py

Moc khong doi theo ao (lay mask tren frame GOC da xoa kiem tam):
  head = toc do + da quanh toc (mat), feetL / feetR = 2 cum duoi cung (dep), belt = dai trang, hand = da quanh hand_px.
Do: dich (dx, dy) cua tung vung tren frame moi so voi frame goc (tim nguyen +-14 px theo sai so xam + alpha).
Sua: (1) similarity (dich + scale + xoay) moi -> goc tu cac moc dau / chan / dai (chan nang nhat, khoa goc chan),
     (2) Vo Si Dao / Lang Khach: dan lai DAU / TOC / MAT bang pixel sheet goc (QD 3: dau theo sheet goc);
         An Anh giu bang tran ve moi -> chi keo vung dau ve dung cho,
     (3) keo nam tay ve hand_px goc (truong dich chuyen cuc bo), (4) idle = warp tho cua f0 da sua + dau tu tung frame idle goc.
"""
import json, os, sys
import numpy as np, cv2
from PIL import Image, ImageDraw

D = 'Docs/UI/gear-tier-art/'
W = D + 'sets_anim/'
sys.path.insert(0, D + 'tools'); sys.path.insert(0, 'Docs/UI/meta-tabs-art/tools')
import make_set_anim as ms
import make_hero_tiers as ht
import make_mockups as mm
SRC = 'Assets/SlotFive/Art/Characters/KimonoB/'
IDLE = json.load(open(SRC + 'kb_idle.json'))['frames']
PASTE_HEAD = {'samurai': True, 'ronin': True, 'shinobi': True}
BAND = {'shinobi'}   # giu bang tran ve moi tren dau goc
HEAD_KEY = 'head'
V = os.environ.get('SETS_VER', 'v2')
for p in (f'gif_{V}', f'compare_{V}', f'frames_{V}'): os.makedirs(W + p, exist_ok=True)

def gray(a): return cv2.cvtColor(np.ascontiguousarray(a[..., :3]), cv2.COLOR_RGB2GRAY).astype(np.float32)
def hsv(a): return cv2.cvtColor(np.ascontiguousarray(a[..., :3]), cv2.COLOR_RGB2HSV)

def regions(o, i_attack=None, hand=None):
    """Mask moc tren frame goc o (RGBA uint8)."""
    H = hsv(o); al = o[..., 3] > 128
    hair = al & ((H[..., 0] <= 8) | (H[..., 0] >= 170)) & (H[..., 1] > 120) & (H[..., 2] > 60)
    n, lab, st, _ = cv2.connectedComponentsWithStats(hair.astype(np.uint8))
    if n > 1:
        big = 1 + np.argmax(st[1:, cv2.CC_STAT_AREA]); hair = lab == big
    hz = cv2.dilate(hair.astype(np.uint8), np.ones((31, 31), np.uint8)) > 0
    head = (hair | (ht.skin_mask(H) & hz) | (al & hz & (H[..., 2] < 40))) & al      # toc + mat + net trong vung dau
    ys = np.nonzero(al)[0]; yb = ys.max()
    sandal = al & (H[..., 0] >= 8) & (H[..., 0] <= 30) & (H[..., 1] >= 50) & (H[..., 2] >= 110)
    band = sandal & (np.arange(512)[:, None] >= yb - 30)
    band = cv2.morphologyEx(band.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8)) > 0
    n, lab, st, cen = cv2.connectedComponentsWithStats(band.astype(np.uint8))
    comps = sorted(range(1, n), key=lambda k: -st[k, cv2.CC_STAT_AREA])[:2]
    comps = sorted(comps, key=lambda k: cen[k][0])
    feet = {}
    if len(comps) == 2:
        feet['footL'], feet['footR'] = lab == comps[0], lab == comps[1]
    elif comps:
        feet['footL'] = lab == comps[0]
    white = al & (H[..., 1] < 40) & (H[..., 2] > 200) & (np.arange(512)[:, None] < yb - 40) & ~hz
    n, lab, st, _ = cv2.connectedComponentsWithStats(white.astype(np.uint8))
    hy = np.nonzero(head)[0]
    face = head & (np.arange(512)[:, None] >= hy.min() + 0.45 * (hy.max() - hy.min())) if hy.size else head
    R = {'head': head, 'face': face, **feet}
    if n > 1:
        R['belt'] = lab == 1 + np.argmax(st[1:, cv2.CC_STAT_AREA])
    if hand is not None:
        yy, xx = np.mgrid[:512, :512]
        R['hand'] = ht.skin_mask(H) & al & ((xx - hand[0]) ** 2 + (yy - hand[1]) ** 2 < 26 ** 2)
    return {k: v for k, v in R.items() if v.sum() >= 30}

def offset(o, n, m, r=20):
    """(dx, dy): vung m cua goc o nam o (x + dx, y + dy) tren frame moi n. Tim tho buoc 2 roi tinh +-1."""
    go, gn, an = gray(o), gray(n), n[..., 3] > 128
    ys, xs = np.nonzero(m)
    def e(dx, dy):
        yy, xx = ys + dy, xs + dx
        ok = (yy >= 0) & (yy < 512) & (xx >= 0) & (xx < 512)
        return np.mean(np.abs(go[ys[ok], xs[ok]] - gn[yy[ok], xx[ok]])) + 150 * np.mean(~an[yy[ok], xx[ok]])
    best = min((e(dx, dy), dx, dy) for dy in range(-r, r + 1, 2) for dx in range(-r, r + 1, 2))
    best = min([best] + [(e(dx, dy), dx, dy) for dy in range(best[2] - 1, best[2] + 2) for dx in range(best[1] - 1, best[1] + 2)])
    return best[1], best[2], round(float(best[0]), 1)

def measure(o, n, hand):
    R = regions(o, hand=hand); out = {}
    for k, m in R.items():
        dx, dy, e = offset(o, n, m)
        if max(abs(dx), abs(dy)) >= 20: continue          # cham bien tim -> khong tin (vung doi hinh)
        ys, xs = np.nonzero(m)
        out[k] = {'dx': dx, 'dy': dy, 'err': e, 'c': [round(float(xs.mean()), 1), round(float(ys.mean()), 1)]}
    return out

def similarity(meas):
    """Similarity moi -> goc tu 2 diem: tam dau va trung diem 2 dep (khoa goc chan). Thieu thi chi dich."""
    feet = [meas[k] for k in ('footL', 'footR') if k in meas]
    pts = []
    if feet:
        pts.append(([np.mean([f['c'][0] + f['dx'] for f in feet]), np.mean([f['c'][1] + f['dy'] for f in feet])],
                    [np.mean([f['c'][0] for f in feet]), np.mean([f['c'][1] for f in feet])]))
    hk = 'face' if HEAD_KEY == 'face' and 'face' in meas else 'head'
    if hk in meas:
        h = meas[hk]; pts.append(([h['c'][0] + h['dx'], h['c'][1] + h['dy']], h['c']))
    if not pts: return np.float32([[1, 0, 0], [0, 1, 0]])
    if len(pts) == 1:
        (sx, sy), (dx, dy) = pts[0]; return np.float32([[1, 0, dx - sx], [0, 1, dy - sy]])
    (a0, b0), (a1, b1) = pts                      # a = moi, b = goc ; 0 = chan, 1 = dau
    va, vb = np.subtract(a1, a0), np.subtract(b1, b0)
    sc = np.clip(np.hypot(*vb) / max(1e-3, np.hypot(*va)), 0.82, 1.15)
    rot = np.clip(np.arctan2(vb[1], vb[0]) - np.arctan2(va[1], va[0]), -0.1, 0.1)
    c, s_ = sc * np.cos(rot), sc * np.sin(rot)
    R = np.array([[c, -s_], [s_, c]])
    t = np.array(b0) - R @ np.array(a0)            # chan khop chinh xac
    return np.float32([[R[0, 0], R[0, 1], t[0]], [R[1, 0], R[1, 1], t[1]]])

def warp_rgba(a, M):
    f = a.astype(np.float32) / 255; pm = np.dstack([f[..., :3] * f[..., 3:], f[..., 3:]])
    w = cv2.warpAffine(pm, M, (512, 512), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_CONSTANT)
    w = np.clip(w, 0, 1); al = w[..., 3:]
    rgb = np.where(al > 1e-4, w[..., :3] / np.maximum(al, 1e-4), 0)
    out = (np.dstack([np.clip(rgb, 0, 1), al]) * 255 + 0.5).astype(np.uint8); out[out[..., 3] < 3] = 0
    return out

def local_pull(a, center, d, r0=16, r1=38):
    """Keo vung quanh center di mot doan d=(dx,dy) (pixel dich ve), mem dan tu r0 toi r1."""
    if abs(d[0]) + abs(d[1]) < 0.5: return a
    yy, xx = np.mgrid[:512, :512].astype(np.float32)
    rr = np.hypot(xx - center[0], yy - center[1])
    w = np.clip((r1 - rr) / (r1 - r0), 0, 1); w = w * w * (3 - 2 * w)
    mx, my = (xx - d[0] * w).astype(np.float32), (yy - d[1] * w).astype(np.float32)
    f = a.astype(np.float32) / 255; pm = np.dstack([f[..., :3] * f[..., 3:], f[..., 3:]])
    o = cv2.remap(pm, mx, my, cv2.INTER_CUBIC, borderMode=cv2.BORDER_CONSTANT); o = np.clip(o, 0, 1); al = o[..., 3:]
    rgb = np.where(al > 1e-4, o[..., :3] / np.maximum(al, 1e-4), 0)
    out = (np.dstack([np.clip(rgb, 0, 1), al]) * 255 + 0.5).astype(np.uint8); out[out[..., 3] < 3] = 0
    return out

def head_swap(a, o, R, setname):
    """Dan dau / toc / mat goc; An Anh giu bang tran ve moi (tach bang mau trong vung dau goc no 5 px, nua tren)."""
    band = None
    if setname in BAND:
        H = hsv(a); hz = cv2.dilate(R["head"].astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
        hy = np.nonzero(R['head'])[0]; top = np.arange(512)[:, None] < hy.min() + 0.6 * (hy.max() - hy.min())
        band = hz & top & (a[..., 3] > 128) & ~ht.skin_mask(H) & ~(((H[..., 0] <= 8) | (H[..., 0] >= 170)) & (H[..., 1] > 120))             & (((H[..., 1] < 60) & (H[..., 2] > 80)) | ((H[..., 0] >= 120) & (H[..., 0] <= 165) & (H[..., 1] > 60)) | (H[..., 2] < 50))
        band = cv2.morphologyEx(band.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)) > 0
        n_, lab, st, _ = cv2.connectedComponentsWithStats(band.astype(np.uint8))
        keep = np.zeros(n_, bool); keep[1:] = st[1:, cv2.CC_STAT_AREA] >= 80; band = keep[lab]
        bandpx = a.copy()
    a = paste_head(a, o, R)
    if band is not None: a[band] = bandpx[band]
    return a

def paste_head(new, orig, R):
    m = cv2.dilate(R['head'].astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    m = m & (orig[..., 3] > 0)
    n_, lab, st, _ = cv2.connectedComponentsWithStats(m.astype(np.uint8))
    if n_ > 1: m = lab == 1 + np.argmax(st[1:, cv2.CC_STAT_AREA])   # chi cum dau chinh (bo vet inpaint kiem goc tren dau)
    out = new.copy()
    H = hsv(new); hair_n = (new[..., 3] > 0) & ((H[..., 0] <= 8) | (H[..., 0] >= 170)) & (H[..., 1] > 120) & (H[..., 2] > 60)
    hair_n = cv2.dilate(hair_n.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    zone = cv2.dilate(m.astype(np.uint8), np.ones((61, 61), np.uint8)) > 0
    out[hair_n & zone & (orig[..., 3] == 0)] = 0      # toc cu cua ban moi thoi ra ngoai bong goc -> bo
    out[m] = orig[m]
    return out

BODY_FLOW = V >= 'v4'
def body_feat(a):
    """Anh dac trung cho optical flow: bong (alpha) + dai trang, lam mo -> khong phu thuoc mau ao."""
    al = (a[..., 3] > 100).astype(np.float32)
    H = hsv(a); white = ((H[..., 1] < 45) & (H[..., 2] > 200) & (a[..., 3] > 100)).astype(np.float32)
    f = cv2.GaussianBlur(0.65 * al + 0.35 * white, (0, 0), 2.0)
    return (f * 255).astype(np.uint8)

def body_flow(a, o, R, hand, sigma=9.0, maxd=22.0):
    """Warp luoi mem vung THAN (co -> goi) cua frame moi de bong + dai khop goc. Flow Farneback tren bong, lam min manh
    (sigma) nen chi sua TAM / huong (ao day hon goc van giu), trong so 0 o dau / tay / dep (da khoa)."""
    fo, fn = body_feat(o), body_feat(a)
    flow = cv2.calcOpticalFlowFarneback(fo, fn, None, 0.5, 4, 41, 6, 7, 1.5, 0)
    flow = np.dstack([cv2.GaussianBlur(flow[..., c], (0, 0), sigma) for c in range(2)])
    mag = np.hypot(flow[..., 0], flow[..., 1]); flow *= np.minimum(1, maxd / np.maximum(mag, 1e-3))[..., None]
    yy, xx = np.mgrid[:512, :512].astype(np.float32)
    prot = np.zeros((512, 512), np.float32)
    if 'head' in R: prot = np.maximum(prot, cv2.dilate(R['head'].astype(np.uint8), np.ones((9, 9), np.uint8)).astype(np.float32))
    for k in ('footL', 'footR'):
        if k in R: prot = np.maximum(prot, cv2.dilate(R[k].astype(np.uint8), np.ones((11, 11), np.uint8)).astype(np.float32))
    if hand is not None: prot = np.maximum(prot, ((xx - hand[0]) ** 2 + (yy - hand[1]) ** 2 < 20 ** 2).astype(np.float32))
    w = 1 - np.clip(cv2.GaussianBlur(prot, (0, 0), 8) * 1.6, 0, 1)
    mx, my = xx + flow[..., 0] * w, yy + flow[..., 1] * w
    f = a.astype(np.float32) / 255; pm = np.dstack([f[..., :3] * f[..., 3:], f[..., 3:]])
    out = cv2.remap(pm, mx.astype(np.float32), my.astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_CONSTANT)
    out = np.clip(out, 0, 1); al = out[..., 3:]
    rgb = np.where(al > 1e-4, out[..., :3] / np.maximum(al, 1e-4), 0)
    res = (np.dstack([np.clip(rgb, 0, 1), al]) * 255 + 0.5).astype(np.uint8); res[res[..., 3] < 3] = 0
    return res

def body_center(img, o):
    """Tam bong vung than (co -> goi, theo hang cua frame goc o) + tam dai trang."""
    R = regions(o); al_o = o[..., 3] > 100
    ys = np.nonzero(al_o)[0]; y0 = (np.nonzero(R['head'])[0].max() + 4) if 'head' in R else ys.min() + 80
    y1 = ys.max() - 40
    al = img[..., 3] > 100; band = np.zeros_like(al); band[y0:y1] = True
    yy, xx = np.nonzero(al & band)
    c = [float(xx.mean()), float(yy.mean())] if xx.size else [0.0, 0.0]
    H = hsv(img); wb = (H[..., 1] < 45) & (H[..., 2] > 200) & al & band
    yb, xb = np.nonzero(wb)
    b = [float(xb.mean()), float(yb.mean())] if xb.size > 40 else None
    inter = (al & al_o & band).sum(); uni = ((al | al_o) & band).sum()
    return {'c': c, 'belt': b, 'iou': round(float(inter / max(1, uni)), 3)}

def motion_jitter(new_seq, orig_seq):
    """|delta tam than moi - delta tam than goc| cho moi buoc frame -> frame (px)."""
    cn = [body_center(n, o) for n, o in zip(new_seq, orig_seq)]
    co = [body_center(o, o) for o in orig_seq]
    out = []
    for k in range(len(cn) - 1):
        dn = np.subtract(cn[k + 1]['c'], cn[k]['c']); do = np.subtract(co[k + 1]['c'], co[k]['c'])
        j = float(np.hypot(*(dn - do)))
        jb = None
        if cn[k]['belt'] and cn[k + 1]['belt'] and co[k]['belt'] and co[k + 1]['belt']:
            jb = float(np.hypot(*(np.subtract(cn[k + 1]['belt'], cn[k]['belt']) - np.subtract(co[k + 1]['belt'], co[k]['belt']))))
        out.append({'body': round(j, 1), 'belt': None if jb is None else round(jb, 1), 'iou': cn[k + 1]['iou']})
    return out

def fix(o, n, hand, setname):
    global HEAD_KEY
    HEAD_KEY = 'face' if setname in BAND else 'head'
    meas0 = measure(o, n, hand)
    M = similarity(meas0); a = warp_rgba(n, M)
    R = regions(o, hand=hand)
    if PASTE_HEAD[setname] and 'head' in R:
        a = head_swap(a, o, R, setname)
    else:
        m1 = measure(o, a, hand)
        hk = 'face' if 'face' in m1 else ('head' if 'head' in m1 else None)
        if hk:
            c = m1[hk]['c']; a = local_pull(a, (c[0] + m1[hk]['dx'], c[1] + m1[hk]['dy']), (-m1[hk]['dx'], -m1[hk]['dy']), 34, 70)
    if BODY_FLOW:
        a = body_flow(a, o, R, hand)
        if PASTE_HEAD[setname] and 'head' in R: a = head_swap(a, o, R, setname)   # dau goc chinh xac lai sau warp
    m2 = measure(o, a, hand)
    if 'hand' in m2:
        hx, hy = m2['hand']['dx'], m2['hand']['dy']; k = min(1.0, 10.0 / max(1e-3, np.hypot(hx, hy)))   # keo toi da 10 px
        c = m2['hand']['c']; a = local_pull(a, (c[0] + hx, c[1] + hy), (-hx * k, -hy * k))
    # dep: keo tung ban chan ve dung cho goc (toi da 14 px), khoa goc chan tung ben
    if (setname, CUR_I) in LEG_FIX:
        a = leg_transplant(a, o)
    for _ in range(2):                                     # 2 vong: lan 2 an not phan con lai
        m3 = measure(o, a, hand)
        for fk in ('footL', 'footR'):
            if fk in m3 and abs(m3[fk]['dx']) + abs(m3[fk]['dy']) >= 2:
                fx, fy = m3[fk]['dx'], m3[fk]['dy']; k = min(1.0, 14.0 / max(1e-3, np.hypot(fx, fy)))
                c = m3[fk]['c']; a = local_pull(a, (c[0] + fx, c[1] + fy), (-fx * k, -fy * k), 14, 34)
    return a, meas0, measure(o, a, hand), M

LEG_FIX = {('shinobi', 4), ('shinobi', 5)}   # chan sau buoc dai ve ngan -> dung lai chan sau cua than B1
CUR_I = -1
def leg_transplant(a, o):
    """Thay chan sau (nua trai duoi dai) bang pixel than goc B1, doi mau quan theo mau quan cua ban moi (chan truoc)."""
    R = regions(o)
    if 'belt' not in R: return a
    ys, xs = np.nonzero(R['belt']); by, bx = ys.max(), xs.mean()
    yy, xx = np.mgrid[:512, :512]
    zone = (yy > by + 6) & (xx < bx - 4)
    # mau quan moi: pixel toi trong vung chan truoc cua ban moi
    Hn = hsv(a); front = (yy > by + 6) & (xx >= bx) & (a[..., 3] > 200) & (Hn[..., 2] < 110) & (Hn[..., 2] > 18)
    if front.sum() < 50: return a
    cols = a[front][:, :3].astype(float); v = Hn[front][:, 2].astype(float)
    lo = cols[v <= np.percentile(v, 15)].mean(0); hi = cols[v >= np.percentile(v, 90)].mean(0)
    oc = o.copy().astype(float); cm, V = ht.cloth_mask(Image.fromarray(o))
    t = np.clip((V - 18) / (75 - 18), 0, 1)[..., None]
    oc[..., :3] = np.where(cm[..., None], lo + (hi - lo) * t, oc[..., :3])
    oc = oc.clip(0, 255).astype(np.uint8)
    out = a.copy()
    soft = cv2.GaussianBlur(zone.astype(np.float32), (0, 0), 2.0)[..., None]   # mep mem 2 px
    out = (out.astype(float) * (1 - soft) + oc.astype(float) * soft).clip(0, 255).astype(np.uint8)
    out[zone & (o[..., 3] == 0)] = 0
    return out

def stats(seq):
    """seq: list meas theo frame. Tra: lech tuyet doi moi moc, va giat = |delta(frame->frame) moi - goc| = |d_i+1 - d_i|."""
    keys = ['head', 'face', 'footL', 'footR', 'belt', 'hand']; res = {}
    for k in keys:
        d = [(m[k]['dx'], m[k]['dy']) if k in m else None for m in seq]
        off = [float(np.hypot(*v)) for v in d if v]
        jit = [float(np.hypot(b[0] - a[0], b[1] - a[1])) for a, b in zip(d, d[1:]) if a and b]
        res[k] = {'off_max': round(max(off), 1) if off else None, 'off_mean': round(float(np.mean(off)), 1) if off else None,
                  'jit_max': round(max(jit), 1) if jit else None, 'jit_mean': round(float(np.mean(jit)), 1) if jit else None}
    return res

NAMES = {'face': 'mặt', 'head': 'đầu', 'footL': 'chân trái', 'footR': 'chân phải', 'belt': 'đai', 'hand': 'tay'}
def note(m):
    s = []
    for k in ('head', 'face', 'footL', 'footR', 'belt', 'hand'):
        if k not in m: continue
        dx, dy = m[k]['dx'], m[k]['dy']
        if abs(dx) + abs(dy) < 2: continue
        parts = []
        if dy: parts.append(('thấp ' if dy > 0 else 'cao ') + f'{abs(dy)}')
        if dx: parts.append(('phải ' if dx > 0 else 'trái ') + f'{abs(dx)}')
        s.append(f'{NAMES[k]} ' + ', '.join(parts) + ' px')
    miss = [NAMES[k] for k in ('face', 'footL', 'footR', 'hand') if k not in m]
    if miss: s.append('không đo được (đổi hình / lệch > 20 px): ' + ', '.join(miss))
    return '; '.join(s) or 'khớp (≤ 1 px)'

def onion(o, n):
    """goc do / moi xanh: alpha cua tung ban."""
    ao, an = o[..., 3] > 100, n[..., 3] > 100
    c = np.zeros((512, 512, 4), np.uint8); c[..., 3] = 255; c[..., :3] = (24, 16, 30)
    c[ao & ~an] = (235, 60, 60, 255); c[an & ~ao] = (60, 220, 235, 255); c[ao & an] = (200, 200, 200, 255)
    # net cua 2 ban
    eo = cv2.Canny(gray(o).astype(np.uint8), 60, 140) > 0; en = cv2.Canny(gray(n).astype(np.uint8), 60, 140) > 0
    c[eo] = (255, 80, 80, 255); c[en] = (80, 240, 255, 255); c[eo & en] = (255, 255, 255, 255)
    return Image.fromarray(c)

BOX = (100, 120, 420, 500)
def table(setname, title, rows, path):
    """rows: (label, orig, new_before, new_after, note_before, note_after, manual). Moi frame 1 hang."""
    cw, ch = 200, 238; colx = [0, 210, 420, 630, 840, 1050]
    T = Image.new('RGBA', (1500, 50 + len(rows) * (ch + 8)), (26, 12, 40, 255)); d = ImageDraw.Draw(T)
    f, fs = mm.font(8), mm.font(5.5, False)
    for x, s in zip(colx, ['Gốc', 'Mới (trước)', 'Onion trước', 'Mới (sau sửa)', 'Onion sau', 'Ghi chú']):
        d.text((x + 100, 24), s, font=f, fill=(255, 222, 120), anchor='mm')
    d.text((1490, 8), f'{title}: đỏ = gốc, xanh = mới, trắng = trùng', font=fs, fill='white', anchor='ra')
    for r, (lab, o, nb, na, tb, ta, man) in enumerate(rows):
        y = 44 + r * (ch + 8)
        def put(im, x):
            im = Image.fromarray(im) if isinstance(im, np.ndarray) else im
            bg = Image.new('RGBA', (512, 512), (46, 30, 62, 255)); bg.alpha_composite(im)
            T.alpha_composite(bg.crop(BOX).resize((cw, ch), Image.LANCZOS), (x, y))
        put(o, colx[0]); put(nb, colx[1]); put(onion(o, nb), colx[2]); put(na, colx[3]); put(onion(o, na), colx[4])
        d.text((colx[0] + 4, y + 4), lab, font=fs, fill='white')
        tx = colx[5] + 4
        for k, line in enumerate(['TRƯỚC: ' + tb, 'SAU: ' + ta] + ([man] if man else [])):
            for j, chunk in enumerate([line[i:i + 52] for i in range(0, len(line), 52)]):
                d.text((tx, y + 10 + k * 70 + j * 16), chunk, font=fs, fill=(255, 190, 190) if k == 0 else ((190, 255, 200) if k == 1 else (255, 230, 150)))
    T.save(path)

def _gif_save(ims, path, durs):
    try:
        ims[0].save(path, save_all=True, append_images=ims[1:], duration=durs, loop=0, disposal=2)
    except PermissionError:
        ims[0].save(path.replace('.gif', '_new.gif'), save_all=True, append_images=ims[1:], duration=durs, loop=0, disposal=2)
        print('KHOA, ghi', path.replace('.gif', '_new.gif'))

def zoom_gif(setname, orig_seq, before, after, path, durs):
    ims = []
    for o, b, a in zip(orig_seq, before, after):
        row = Image.new('RGBA', (3 * 330, 380), (46, 30, 62, 255)); dd = ImageDraw.Draw(row)
        for c, (im, lab) in enumerate([(o, 'Gốc'), (b, 'Mới trước'), (a, 'Mới sau sửa')]):
            im = Image.fromarray(im) if isinstance(im, np.ndarray) else im
            bg = Image.new('RGBA', (512, 512), (46, 30, 62, 255)); bg.alpha_composite(im)
            row.alpha_composite(bg.crop((136, 150, 356, 400)).resize((330, 375 - 22), Image.LANCZOS), (c * 330, 24))
            dd.text((c * 330 + 165, 12), lab, font=mm.font(8), fill=(255, 222, 120), anchor='mm')
            dd.line((c * 330, 24 + (476 - 150) * 353 / 250, c * 330 + 330, 24 + (476 - 150) * 353 / 250), fill=(255, 80, 80))
        ims.append(row.convert('P', palette=Image.ADAPTIVE, colors=255))
    _gif_save(ims, path, durs)

def main():
    rep = {}
    seqs = {}
    orig_attack = [ms.base_body(i) for i in range(11)]   # than goc da xoa kiem (B1 neu co)
    orig_attack_full = [ht.frame('attack', i)[0] for i in range(11)]
    atk_d = [f['duration_ms'] for f in ms.ATK]
    idle_orig = []
    sheet = Image.open(SRC + 'kb_idle.png').convert('RGBA')
    for f in IDLE: idle_orig.append(np.array(sheet.crop((f['x'], f['y'], f['x'] + 512, f['y'] + 512))))
    spec = __import__('importlib.util').util.spec_from_file_location('mib', 'tools/slotfive_ui/make_idle_breath.py')
    mib = __import__('importlib.util').util.module_from_spec(spec); spec.loader.exec_module(mib)
    for sname, (title, art) in ms.SETS.items():
        frames, _ = ms.cut(sname)
        hands = [json.loads(ht.rows[('attack', i)]['hand_px']) for i in range(11)]
        before, after, mb, ma, rows = [], [], [], [], []
        for i in range(11):
            o = np.array(orig_attack[i]); n = np.array(frames[i])
            global CUR_I; CUR_I = i
            a, m0, m1, M = fix(o, n, hands[i], sname)
            before.append(n); after.append(a); mb.append(m0); ma.append(m1)
            Image.fromarray(a).save(W + f'frames_{V}/{sname}_attack_{i:02d}.png')
            rows.append((f'attack {i} {ms.ATK[i]["name"]}', o, n, a, note(m0), note(m1), ''))
        # idle: f0 da sua -> warp tho theo breath cua tung frame idle goc; dau tu frame idle goc (co chop mat)
        f0 = after[0]; idle_new_b, idle_new_a, ib, ia = [], [], [], []
        f0b = before[0]
        for k, f in enumerate(IDLE):
            o = idle_orig[k]
            nb = mib.warp(f0b, f['breath'])
            na = mib.warp(f0, f['breath'])
            if PASTE_HEAD[sname]:
                R = regions(o); na = head_swap(na, o, R, sname) if 'head' in R else na
            idle_new_b.append(nb); idle_new_a.append(na)
            Image.fromarray(na).save(W + f'frames_{V}/{sname}_idle_{k:02d}.png')
            ib.append(measure(o, nb, None)); ia.append(measure(o, na, None))
        for k in (0, 3, 12, 25):
            rows.append((f'idle {IDLE[k]["name"]}', idle_orig[k], idle_new_b[k], idle_new_a[k], note(ib[k]), note(ia[k]), ''))
        rep[sname] = {'attack_before': stats(mb), 'attack_after': stats(ma), 'idle_before': stats(ib), 'idle_after': stats(ia),
                      'frames': [{'i': i, 'name': ms.ATK[i]['name'], 'before': mb[i], 'after': ma[i], 'note_before': note(mb[i]), 'note_after': note(ma[i])} for i in range(11)]}
        table(sname, title, rows, W + f'compare_{V}/{sname}_frame_table.png')
        zoom_gif(sname, [np.array(x) for x in orig_attack_full], before, after, W + f'gif_{V}/{sname}_zoom_compare.gif', atk_d)
        # GIF v2 co kiem
        atk = [(ms.add_sword(Image.fromarray(after[i]), i, art)[0], atk_d[i]) for i in range(11)]
        idl = [(ms.add_sword(Image.fromarray(idle_new_a[k]), 0, art)[0], IDLE[k]['duration_ms']) for k in range(len(IDLE))]
        ms.save_gif(idl, W + f'gif_{V}/{sname}_idle.gif'); ms.save_gif(atk, W + f'gif_{V}/{sname}_attack.gif')
        ms.save_gif(idl[:17] + atk + idl[:17], W + f'gif_{V}/{sname}_idle_attack.gif')
        seqs[sname] = (title, idl[:9] + atk + idl[:9])
    io = [(Image.fromarray(idle_orig[k]), IDLE[k]['duration_ms']) for k in range(9)]
    seqs = {'goc': ('Gốc (kimono)', io + [(x, d) for x, d in zip(orig_attack_full, atk_d)] + io), **seqs}
    keys = list(seqs); n = min(len(v[1]) for v in seqs.values()); ims, durs = [], []
    for f in range(n):
        row = Image.new('RGBA', (len(keys) * 324, 380), (46, 30, 62, 255))
        for c, k in enumerate(keys):
            t = ms.on_bg(seqs[k][1][f][0]).resize((324, 352), Image.LANCZOS); row.alpha_composite(t, (c * 324, 28))
            ImageDraw.Draw(row).text((c * 324 + 162, 14), seqs[k][0], font=mm.font(8), fill=(255, 222, 120), anchor='mm')
        ims.append(row.convert('P', palette=Image.ADAPTIVE, colors=255)); durs.append(max(20, seqs['goc'][1][f][1]))
    _gif_save(ims, W + f'gif_{V}/sets_compare_idle_attack.gif', durs)
    json.dump(rep, open(W + f'jitter_report_{V}.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    for s, v in rep.items():
        print(s)
        for ph in ('attack_before', 'attack_after', 'idle_before', 'idle_after'):
            print('  ', ph, {k: (x['off_max'], x['jit_max'], x['jit_mean']) for k, x in v[ph].items() if x['off_max'] is not None})

if __name__ == '__main__':
    main()
