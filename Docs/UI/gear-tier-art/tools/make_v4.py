"""v4: KHOP GOC 100 % ve dang. Nen = CHINH than goc da xoa kiem (B1, chi doc Docs/UI/kimono-b-layers/prototype/layers/),
chi thay pixel TRONG vung ao cua goc bang hoa van / mau cua bo moi (lay tu frame v3 da can, warp luoi mem theo bong goc).
Ngoai viền goc chi cho phep giap / ao nho ra <= GROW px o vung vai -> nguc (giap vai), con lai cat theo viền goc.
Dau / toc / mat / tay / dep / dai trang / bao tay = pixel goc (An Anh: giu bang tran ve moi).
Chay tu goc AI_VFX: I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I Docs/UI/gear-tier-art/tools/make_v4.py
Ra: sets_anim/frames_v4/, gif_v4/ (+ _slow x0.25), compare_v4/ (bang tung frame + bieu do chuyen dong than), jitter_report_v4.json
"""
import json, os, sys, importlib.util
import numpy as np, cv2
from PIL import Image, ImageDraw
D = 'Docs/UI/gear-tier-art/'
W = D + 'sets_anim/'
SRC = 'Assets/SlotFive/Art/Characters/KimonoB/'
B1 = 'Docs/UI/kimono-b-layers/prototype/layers/'
sys.path.insert(0, D + 'tools'); sys.path.insert(0, 'Docs/UI/meta-tabs-art/tools')
os.environ['SETS_VER'] = 'v4'
import make_hero_tiers as ht
import make_set_anim as ms
import fix_set_jitter as fj
import make_mockups as mm
V = 'v4'
for p in ('frames_v4', 'gif_v4', 'compare_v4'): os.makedirs(W + p, exist_ok=True)
JI = json.load(open(SRC + 'kb_idle.json')); JA = json.load(open(SRC + 'kb_attack.json'))
GROW = {'samurai': 6, 'ronin': 2, 'shinobi': 3}   # px giap / ao duoc nho ra ngoai vien goc (vai -> dai)

def b1_body(anim, k):
    """Than B1 cua frame k (idle: frame dau tien dung chung o)."""
    J = JI if anim == 'idle' else JA
    f = J['frames'][k]
    first = next(i for i, g in enumerate(J['frames']) if (g['x'], g['y']) == (f['x'], f['y']))
    p = B1 + f'{anim}/body_{first:02d}_{J["frames"][first]["name"]}.png'
    return np.array(Image.open(p).convert('RGBA'))

def cloth_region(o):
    """Vung ao cua goc (kimono + hakama) da lap net gap ben trong: mask ao + dong 7 px, tru da / toc / trang / dep."""
    cm, _ = ht.cloth_mask(Image.fromarray(o))
    Hh = fj.hsv(o)
    emblem = (((Hh[..., 0] <= 8) | (Hh[..., 0] >= 170)) & (Hh[..., 1] > 120)) & (o[..., 3] > 100)
    reg = cv2.morphologyEx((cm | emblem).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8)) > 0
    H = fj.hsv(o); al = o[..., 3] > 100
    R = fj.regions(o)
    head = cv2.dilate(R['head'].astype(np.uint8), np.ones((5, 5), np.uint8)) > 0 if 'head' in R else np.zeros_like(al)
    keep_out = ht.skin_mask(H) | head | ((H[..., 1] < 45) & (H[..., 2] > 190))   # huy hieu lua do tren tay ao KHONG giu (la ao)
    sandal = (H[..., 0] >= 8) & (H[..., 0] <= 30) & (H[..., 1] >= 50) & (H[..., 2] >= 110)
    keep_out |= sandal
    # bao tay / day da nau (S vua, V vua) giu goc
    keep_out |= (H[..., 0] <= 20) & (H[..., 1] >= 90) & (H[..., 2] >= 40) & (H[..., 2] < 150)
    keep_out = cv2.dilate(keep_out.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    keep_out &= ~(cv2.dilate(emblem.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0) | head   # huy hieu la ao, khong giu
    inner = cv2.erode(al.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0   # giu net viền ngoai cua goc
    return reg & ~keep_out & inner

def palette(tex, reg):
    H = fj.hsv(tex); m = reg & (tex[..., 3] > 200) & (H[..., 2] < 140) & (H[..., 2] > 15)
    if m.sum() < 50: return np.array([30, 20, 40.]), np.array([120, 80, 160.])
    c = tex[m][:, :3].astype(float); v = H[m][:, 2].astype(float)
    return c[v <= np.percentile(v, 15)].mean(0), c[v >= np.percentile(v, 90)].mean(0)

def compose(o, tex, setname, hand):
    """o: than goc RGBA; tex: frame bo moi (da can v3). Tra frame v4."""
    R = fj.regions(o, hand=hand)
    t = fj.body_flow(tex, o, R, hand)                 # can hoa van theo bong goc
    reg = cloth_region(o)
    out = o.copy()
    lo, hi = palette(t, reg)
    _, Vo = ht.cloth_mask(Image.fromarray(o)); tt = np.clip((Vo - 18) / (75 - 18), 0, 1)[..., None]
    fallback = (lo + (hi - lo) * tt).clip(0, 255)
    has = t[..., 3] > 160
    out[..., :3] = np.where((reg & has)[..., None], t[..., :3], np.where(reg[..., None], fallback, out[..., :3])).astype(np.uint8)
    # giap / ao nho ra ngoai viền goc: chi vung co -> dai, <= GROW px, khong phai toc / da
    al_o = o[..., 3] > 0
    ys = np.nonzero(al_o)[0]
    hb = np.nonzero(R['head'])[0].max() if 'head' in R else ys.min() + 80
    bb = np.nonzero(R['belt'])[0].max() if 'belt' in R else hb + 90
    band = np.zeros_like(al_o); band[max(0, hb - 10):bb] = True
    ring = (cv2.dilate(al_o.astype(np.uint8), np.ones((2 * GROW[setname] + 1, 2 * GROW[setname] + 1), np.uint8)) > 0) & ~al_o & band
    H = fj.hsv(t)
    hairskin = ht.skin_mask(H) | (((H[..., 0] <= 8) | (H[..., 0] >= 170)) & (H[..., 1] > 120))
    add = ring & (t[..., 3] > 160) & ~hairskin
    out[add] = t[add]
    # An Anh: bang tran ve moi
    if setname in fj.BAND and 'head' in R:
        out = _band_over(out, t, R)
    return out

def _band_over(out, t, R):
    H = fj.hsv(t); hz = cv2.dilate(R['head'].astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    hy = np.nonzero(R['head'])[0]; top = np.arange(512)[:, None] < hy.min() + 0.6 * (hy.max() - hy.min())
    band = hz & top & (t[..., 3] > 128) & ~ht.skin_mask(H) & ~(((H[..., 0] <= 8) | (H[..., 0] >= 170)) & (H[..., 1] > 120)) \
        & (((H[..., 1] < 60) & (H[..., 2] > 80)) | ((H[..., 0] >= 120) & (H[..., 0] <= 165) & (H[..., 1] > 60)) | (H[..., 2] < 50))
    band = cv2.morphologyEx(band.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)) > 0
    n_, lab, st, _ = cv2.connectedComponentsWithStats(band.astype(np.uint8))
    keep = np.zeros(n_, bool); keep[1:] = st[1:, cv2.CC_STAT_AREA] >= 80; band = keep[lab]
    out = out.copy(); out[band] = t[band]; return out

def sword(fr, anim, k, art):
    row = ht.rows[(anim, k)]; anchor = json.loads(row['anchor_px'])
    sw = ht.dehalo(Image.open(D + f'assets/weapon_layer/T_SF_Weapon_R3_{art}.png').convert('RGBA'))
    s_ = ht.place(sw, ht.WPIV, anchor, float(row['angle_deg']), float(row['scale']), row['mirror'] == 'True')
    a = np.array(fr); H = fj.hsv(a); yy, xx = np.mgrid[:512, :512]
    near = (xx - anchor[0]) ** 2 + (yy - anchor[1]) ** 2 < 22 ** 2
    core = ((xx - anchor[0]) ** 2 + (yy - anchor[1]) ** 2 < 13 ** 2) & (a[..., 3] > 128)
    fm = cv2.dilate(((ht.skin_mask(H) & near) | core).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    fing = np.zeros_like(a); fing[fm] = a[fm]
    out = fr.copy(); out.alpha_composite(s_); out.alpha_composite(Image.fromarray(fing)); return out

def onion2(a, b):
    """a do (N-1), b xanh (N), trang trung."""
    return fj.onion(a, b)

def chart(rows_by_set, path):
    """bieu do: moi bo 1 khung, truc x = buoc frame, y = |delta than moi - delta goc| (px); do = v3, xanh = v4, vach 2 px."""
    Wd, Hh = 1400, 190 * len(rows_by_set) + 40
    c = Image.new('RGBA', (Wd, Hh), (26, 12, 40, 255)); d = ImageDraw.Draw(c); f = mm.font(6, False)
    d.text((10, 14), 'Giật thân (tâm bóng cổ→gối): |Δ mới − Δ gốc| mỗi bước frame. Đỏ = v3, xanh = v4, vạch vàng = 2 px', font=mm.font(7), fill=(255, 222, 120), anchor='lm')
    for r, (title, labels, v3, v4) in enumerate(rows_by_set):
        y0 = 40 + r * 190; x0 = 60; w = Wd - 80; h = 150
        d.rectangle((x0, y0, x0 + w, y0 + h), outline=(90, 70, 120)); d.text((x0 + 4, y0 + 4), title, font=mm.font(7), fill='white')
        top = max(10, max(v3 + v4))
        Y = lambda v: y0 + h - v / top * (h - 20)
        d.line((x0, Y(2), x0 + w, Y(2)), fill=(255, 210, 80))
        n = len(labels); X = lambda i: x0 + 10 + i * (w - 20) / max(1, n - 1)
        for seq, col in ((v3, (255, 90, 90)), (v4, (90, 255, 140))):
            d.line([(X(i), Y(v)) for i, v in enumerate(seq)], fill=col, width=2)
            for i, v in enumerate(seq): d.ellipse((X(i) - 3, Y(v) - 3, X(i) + 3, Y(v) + 3), fill=col)
        for i, lab in enumerate(labels):
            if n <= 16 or i % 3 == 0: d.text((X(i), y0 + h + 10), lab, font=f, fill=(200, 190, 220), anchor='mm')
        d.text((x0 + w - 4, y0 + 4), f'max v3 {max(v3):.1f} → v4 {max(v4):.1f}; tb {np.mean(v3):.1f} → {np.mean(v4):.1f}', font=f, fill='white', anchor='ra')
    c.save(path)

BOX = (100, 120, 420, 500)
def table(title, rows, path):
    """moi frame 1 hang: goc | moi v4 | onion goc-moi | onion goc N/N-1 | onion moi N/N-1 | ghi chu"""
    cw, ch = 200, 238; colx = [0, 210, 420, 630, 840, 1050]
    T = Image.new('RGBA', (1500, 50 + len(rows) * (ch + 8)), (26, 12, 40, 255)); d = ImageDraw.Draw(T)
    for x, s_ in zip(colx, ['Gốc', 'Mới v4', 'Onion gốc/mới', 'Gốc N vs N-1', 'Mới N vs N-1', 'Ghi chú']):
        d.text((x + 100, 24), s_, font=mm.font(8), fill=(255, 222, 120), anchor='mm')
    d.text((1490, 8), f'{title}: onion đỏ = gốc / frame trước, xanh = mới / frame này', font=mm.font(5.5, False), fill='white', anchor='ra')
    for r, (lab, o, n, op, np_, txt) in enumerate(rows):
        y = 44 + r * (ch + 8)
        for x, im in zip(colx, [o, n, fj.onion(o, n), fj.onion(op, o) if op is not None else None, fj.onion(np_, n) if np_ is not None else None]):
            if im is None: continue
            im = Image.fromarray(im) if isinstance(im, np.ndarray) else im
            bg = Image.new('RGBA', (512, 512), (46, 30, 62, 255)); bg.alpha_composite(im)
            T.alpha_composite(bg.crop(BOX).resize((cw, ch), Image.LANCZOS), (x, y))
        d.text((4, y + 4), lab, font=mm.font(5.5, False), fill='white')
        for j, line in enumerate(txt.split('\n')):
            d.text((colx[5] + 4, y + 12 + j * 16), line, font=mm.font(5.5, False), fill=(190, 255, 200))
    T.save(path)

def zoom_gif(seqs, durs, path):
    ims = []
    for f in range(len(durs)):
        row = Image.new('RGBA', (len(seqs) * 300, 360), (46, 30, 62, 255)); dd = ImageDraw.Draw(row)
        for c, (lab, seq) in enumerate(seqs):
            bg = Image.new('RGBA', (512, 512), (46, 30, 62, 255)); bg.alpha_composite(Image.fromarray(seq[f]) if isinstance(seq[f], np.ndarray) else seq[f])
            row.alpha_composite(bg.crop((136, 150, 356, 400)).resize((300, 340), Image.LANCZOS), (c * 300, 20))
            dd.text((c * 300 + 150, 10), lab, font=mm.font(7), fill=(255, 222, 120), anchor='mm')
            yl = 20 + (476 - 150) * 340 / 250; dd.line((c * 300, yl, c * 300 + 300, yl), fill=(255, 80, 80))
        ims.append(row.convert('P', palette=Image.ADAPTIVE, colors=255))
    ms._gif_save(ims, path, durs)

def main():
    rep = {}; seqs = {}; chart_rows = []
    oa = [b1_body('attack', i) for i in range(11)]
    oi = [b1_body('idle', k) for k in range(len(JI['frames']))]
    ad = [f['duration_ms'] for f in JA['frames']]; idd = [f['duration_ms'] for f in JI['frames']]
    hands_a = [json.loads(ht.rows[('attack', i)]['hand_px']) for i in range(11)]
    for sname, (title, art) in ms.SETS.items():
        v3a = [np.array(Image.open(W + f'frames_v3/{sname}_attack_{i:02d}.png').convert('RGBA')) for i in range(11)]
        v3i = [np.array(Image.open(W + f'frames_v3/{sname}_idle_{k:02d}.png').convert('RGBA')) for k in range(len(oi))]
        cache = {}
        v4a = []
        for i in range(11):
            a = compose(oa[i], v3a[i], sname, hands_a[i]); v4a.append(a)
            Image.fromarray(a).save(W + f'frames_v4/{sname}_attack_{i:02d}.png')
        v4i = []
        for k in range(len(oi)):
            key = (oi[k].tobytes()[::997], v3i[k].tobytes()[::997])
            if key not in cache: cache[key] = compose(oi[k], v3i[k], sname, None)
            v4i.append(cache[key]); Image.fromarray(cache[key]).save(W + f'frames_v4/{sname}_idle_{k:02d}.png')
        # do: chuoi attack + f7 -> idle f0 (cho noi)
        seq_o = oa + [oi[0]]; s3 = v3a + [v3i[0]]; s4 = v4a + [v4i[0]]
        j3, j4 = fj.motion_jitter(s3, seq_o), fj.motion_jitter(s4, seq_o)
        ji3, ji4 = fj.motion_jitter(v3i, oi), fj.motion_jitter(v4i, oi)
        lm3 = [fj.measure(seq_o[i], s3[i], hands_a[i] if i < 11 else None) for i in range(12)]
        lm4 = [fj.measure(seq_o[i], s4[i], hands_a[i] if i < 11 else None) for i in range(12)]
        names = [f['name'] for f in JA['frames']] + ['idle f0']
        labels = [f'{names[k]}→{names[k + 1]}' for k in range(11)]
        chart_rows.append((f'{title} attack (+ f7→idle)', labels, [x['body'] for x in j3], [x['body'] for x in j4]))
        chart_rows.append((f'{title} idle 35 frame', [f['name'] for f in JI['frames']][1:], [x['body'] for x in ji3], [x['body'] for x in ji4]))
        def lmtxt(m):
            return '; '.join(f"{fj.NAMES[k]} {abs(m[k]['dx'])+abs(m[k]['dy'])}px" for k in ('head', 'footL', 'footR', 'hand') if k in m and abs(m[k]['dx']) + abs(m[k]['dy']) >= 2) or 'mốc ≤ 1 px'
        rows = []
        for i in range(11):
            t = (f"thân giật v3 {j3[i-1]['body'] if i else '-'} → v4 {j4[i-1]['body'] if i else '-'} px; IoU thân {j4[i-1]['iou'] if i else '-'}\n"
                 f"đai giật v3 {j3[i-1]['belt'] if i else '-'} → v4 {j4[i-1]['belt'] if i else '-'}\nmốc v4: {lmtxt(lm4[i])}")
            rows.append((f'attack {i} {names[i]}', oa[i], v4a[i], oa[i - 1] if i else None, v4a[i - 1] if i else None, t))
        rows.append(('f7 → idle f0', oi[0], v4i[0], oa[10], v4a[10], f"thân giật v3 {j3[10]['body']} → v4 {j4[10]['body']} px"))
        for k in (3, 12, 25):
            rows.append((f'idle {JI["frames"][k]["name"]}', oi[k], v4i[k], oi[k - 1], v4i[k - 1], f"thân giật v3 {ji3[k-1]['body']} → v4 {ji4[k-1]['body']} px"))
        table(title, rows, W + f'compare_v4/{sname}_frame_table.png')
        rep[sname] = {'attack_body_jitter_v3': j3, 'attack_body_jitter_v4': j4, 'idle_body_jitter_v3': ji3, 'idle_body_jitter_v4': ji4,
                      'attack_landmarks_v3': lm3, 'attack_landmarks_v4': lm4,
                      'summary': {'attack_body_max': [max(x['body'] for x in j3), max(x['body'] for x in j4)],
                                  'attack_body_mean': [round(float(np.mean([x['body'] for x in j3])), 2), round(float(np.mean([x['body'] for x in j4])), 2)],
                                  'idle_body_max': [max(x['body'] for x in ji3), max(x['body'] for x in ji4)],
                                  'attack_iou_min_v4': min(x['iou'] for x in j4)}}
        print(sname, rep[sname]['summary'])
        # GIF
        atk = [(sword(Image.fromarray(v4a[i]), 'attack', i, art), ad[i]) for i in range(11)]
        idl = [(sword(Image.fromarray(v4i[k]), 'idle', k, art), idd[k]) for k in range(len(oi))]
        for nm, sq in (('idle', idl), ('attack', atk), ('idle_attack', idl[:17] + atk + idl[:17])):
            ms.save_gif(sq, W + f'gif_v4/{sname}_{nm}.gif')
            ms.save_gif([(f_, d_ * 4) for f_, d_ in sq], W + f'gif_v4/{sname}_{nm}_slow.gif')
        zoom_gif([('Gốc', oa), ('v3', v3a), ('v4', v4a)], ad, W + f'gif_v4/{sname}_zoom_compare.gif')
        zoom_gif([('Gốc', oa), ('v3', v3a), ('v4', v4a)], [d_ * 4 for d_ in ad], W + f'gif_v4/{sname}_zoom_compare_slow.gif')
        seqs[sname] = (title, idl[:9] + atk + idl[:9])
    chart(chart_rows, W + 'compare_v4/body_motion_chart.png')
    sheet = Image.open(SRC + 'kb_idle.png').convert('RGBA')
    io = [(sheet.crop((f['x'], f['y'], f['x'] + 512, f['y'] + 512)), f['duration_ms']) for f in JI['frames'][:9]]
    orig_full = [ht.frame('attack', i)[0] for i in range(11)]
    seqs = {'goc': ('Gốc (kimono)', io + list(zip(orig_full, ad)) + io), **seqs}
    for slow in (1, 4):
        keys = list(seqs); n = min(len(v[1]) for v in seqs.values()); ims, durs = [], []
        for f in range(n):
            row = Image.new('RGBA', (len(keys) * 324, 380), (46, 30, 62, 255))
            for c, k in enumerate(keys):
                t = ms.on_bg(seqs[k][1][f][0]).resize((324, 352), Image.LANCZOS); row.alpha_composite(t, (c * 324, 28))
                ImageDraw.Draw(row).text((c * 324 + 162, 14), seqs[k][0], font=mm.font(8), fill=(255, 222, 120), anchor='mm')
            ims.append(row.convert('P', palette=Image.ADAPTIVE, colors=255)); durs.append(max(20, seqs['goc'][1][f][1]) * slow)
        ms._gif_save(ims, W + f'gif_v4/sets_compare_idle_attack{"_slow" if slow > 1 else ""}.gif', durs)
    json.dump(rep, open(W + 'jitter_report_v4.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print('v4 ok')

if __name__ == '__main__':
    main()
