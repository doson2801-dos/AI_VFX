"""Demo dong idle + attack cua 3 bo trang bi (phuong an B), pham Tim. Ban xem truoc, chi ghi Docs/UI/gear-tier-art/sets_anim/.
Chay tu goc AI_VFX (venv AI_Anim, -I):
  .../make_set_anim.py prep          -> sets_anim/input/strip_G{0,1,2}.png  (2x2 o 512, kiem goc da xoa TAM bang inpaint)
  (ChatGPT edit moi strip x moi bo -> sets_anim/generated/<set>_G{g}.png)
  .../make_set_anim.py build         -> cat, can ve dung o 512 theo goc chan, them kiem pham Tim theo neo, idle tho, GIF + contact sheet
"""
import csv, json, os, sys, importlib.util
import numpy as np, cv2
from PIL import Image, ImageDraw

D = 'Docs/UI/gear-tier-art/'
W = D + 'sets_anim/'
SRC = 'Assets/SlotFive/Art/Characters/KimonoB/'
ANC = 'Docs/UI/kimono-b-layers/anchors/'
for p in ('input', 'generated', 'frames', 'gif', 'contact'): os.makedirs(W + p, exist_ok=True)
sys.path.insert(0, D + 'tools'); sys.path.insert(0, 'Docs/UI/meta-tabs-art/tools')
import make_hero_tiers as ht   # place(), strip_sword(), frame(), skin_mask()

GROUPS = [[0, 1, 2, 3], [4, 5, 6, 7], [8, 9, 10]]
SETS = {'samurai': ('Võ Sĩ Đạo', 1), 'ronin': ('Lãng Khách', 2), 'shinobi': ('Ẩn Ảnh', 0)}   # ten, art kiem R3
ATK = json.load(open(SRC + 'kb_attack.json'))['frames']

def prep():
    for g, idxs in enumerate(GROUPS):
        sheet = Image.new('RGBA', (1024, 1024))
        for k, i in enumerate(idxs):
            im, row = ht.frame('attack', i)
            base, _ = ht.strip_sword(im, row)
            sheet.alpha_composite(base, ((k % 2) * 512, (k // 2) * 512))
        sheet.save(W + f'input/strip_G{g}.png')
    print('prep ok')

def align(new, orig):
    """Tim dich (dx, dy) +-16 px de vung khong doi (toc, da, dep: khong phai ao) cua frame moi khop frame goc."""
    o = np.array(orig); n = np.array(new)
    cm, _ = ht.cloth_mask(orig)
    keep = (o[..., 3] > 128) & ~cm
    keep = cv2.erode(keep.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    go = cv2.cvtColor(o[..., :3], cv2.COLOR_RGB2GRAY).astype(np.float32)
    gn = cv2.cvtColor(n[..., :3], cv2.COLOR_RGB2GRAY).astype(np.float32); an = n[..., 3] > 128
    best = (1e18, 0, 0)
    ys, xs = np.nonzero(keep)
    for dy in range(-16, 17, 2):
        for dx in range(-16, 17, 2):
            yy, xx = ys - dy, xs - dx
            ok = (yy >= 0) & (yy < 512) & (xx >= 0) & (xx < 512)
            yy, xx, y0, x0 = yy[ok], xx[ok], ys[ok], xs[ok]
            e = np.mean(np.abs(go[y0, x0] - gn[yy, xx])) + 120 * np.mean(~an[yy, xx])
            if e < best[0]: best = (e, dx, dy)
    e0, bx, by = best
    for dy in range(by - 1, by + 2):
        for dx in range(bx - 1, bx + 2):
            yy, xx = ys - dy, xs - dx
            ok = (yy >= 0) & (yy < 512) & (xx >= 0) & (xx < 512)
            e = np.mean(np.abs(go[ys[ok], xs[ok]] - gn[yy[ok], xx[ok]])) + 120 * np.mean(~an[yy[ok], xx[ok]])
            if e < best[0]: best = (e, dx, dy)
    return best[1], best[2], best[0]

def cleana(im):
    a = im.getchannel('A'); h = a.histogram()
    if sum(h[:12]) < 0.05 * im.width * im.height:   # nen trong gia
        im.putalpha(a.point(lambda v: 0 if v <= 218 else (255 if v >= 244 else round((v - 218) * 255 / 26))))
    return im

# strip dung cho moi bo: uu tien sets_anim/candidates/<bo>_G<g>_me.png (1 tac gia / bo cho dong nhat), khong co thi generated/
B1 = 'Docs/UI/kimono-b-layers/prototype/layers/attack/'   # than da xoa kiem cua B1 (chi doc)
def base_body(i):
    p = B1 + f'body_{i:02d}_{ATK[i]["name"]}.png'
    return Image.open(p).convert('RGBA') if os.path.exists(p) else ht.strip_sword(*ht.frame('attack', i))[0]

def _clean_dot(a):
    m = (a[..., 1] > 180) & (a[..., 0] < 90) & (a[..., 2] < 90) & (a[..., 3] > 0)   # cham xanh danh dau tay
    m |= (a[..., 2] > 190) & (a[..., 0] < 80) & (a[..., 1] > 70) & (a[..., 1] < 180) & (a[..., 3] > 0)   # cham xanh duong danh dau dep
    a = a.copy(); a[m] = 0; return a

def strip_path(setname, g):
    for p in (W + f'candidates/{setname}_G{g}_v3b.png', W + f'candidates/{setname}_G{g}_v3.png', W + f'candidates/{setname}_G{g}_me.png', W + f'generated/{setname}_G{g}.png'):
        if os.path.exists(p): return p

def scale_about(cell, k, piv=(236, 476)):
    if k == 1: return cell
    im = cell.resize((round(512 * k), round(512 * k)), Image.LANCZOS)
    c = Image.new('RGBA', (512, 512)); c.alpha_composite(im, (round(piv[0] - piv[0] * k), round(piv[1] - piv[1] * k)))
    return c

def hand_err(fr, i):
    """Khoang cach (px) tu tam tay goc (hand_px trong csv) toi tam da gan nhat cua frame moi (soat neo <= 3 px)."""
    row = ht.rows[('attack', i)]
    hp = json.loads(row['hand_px']) if row['hand_px'] not in ('', 'None', 'null') else json.loads(row['anchor_px'])
    a = np.array(fr); hsv = cv2.cvtColor(np.ascontiguousarray(a[..., :3]), cv2.COLOR_RGB2HSV)
    yy, xx = np.mgrid[:512, :512]
    m = ht.skin_mask(hsv) & (a[..., 3] > 128) & ((xx - hp[0]) ** 2 + (yy - hp[1]) ** 2 < 26 ** 2)
    if m.sum() < 20: return 99.0
    return float(np.hypot(xx[m].mean() - hp[0], yy[m].mean() - hp[1]))

def _keep(base):
    o = np.array(base); cm, _ = ht.cloth_mask(base)
    return cv2.erode(((o[..., 3] > 128) & ~cm).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0

def _err(go, keep, gn, an, dx, dy):
    ys, xs = np.nonzero(keep); yy, xx = ys - dy, xs - dx
    ok = (yy >= 0) & (yy < gn.shape[0]) & (xx >= 0) & (xx < gn.shape[1])
    return np.mean(np.abs(go[ys[ok], xs[ok]] - gn[yy[ok], xx[ok]])) + 120 * np.mean(~an[yy[ok], xx[ok]])

def _gray(im): return cv2.cvtColor(np.array(im)[..., :3], cv2.COLOR_RGB2GRAY).astype(np.float32)

def global_fit(strip, bases):
    """ChatGPT hay lech / co gian CA sheet: tim 1 scale (quanh tam sheet) + dich chung cho ca strip, o 1/2 do phan giai."""
    ob = Image.new('RGBA', (1024, 1024)); kp = np.zeros((1024, 1024), bool)
    for k, b in enumerate(bases):
        x0, y0 = (k % 2) * 512, (k // 2) * 512; ob.alpha_composite(b, (x0, y0)); kp[y0:y0 + 512, x0:x0 + 512] = _keep(b)
    h = lambda im: im.resize((512, 512), Image.LANCZOS)
    go = _gray(h(ob)); keep = cv2.resize(kp.astype(np.uint8), (512, 512), interpolation=cv2.INTER_NEAREST) > 0
    best = None
    for k_ in np.arange(0.86, 1.10, 0.02):
        sz = round(1024 * k_); im = strip.resize((sz, sz), Image.LANCZOS)
        c = Image.new('RGBA', (1024, 1024)); c.alpha_composite(im, ((1024 - sz) // 2, (1024 - sz) // 2)) if sz <= 1024 else c.alpha_composite(im.crop(((sz - 1024) // 2, (sz - 1024) // 2, (sz - 1024) // 2 + 1024, (sz - 1024) // 2 + 1024)))
        gn = _gray(h(c)); an = np.array(h(c))[..., 3] > 128
        for dy in range(-24, 25, 2):
            for dx in range(-24, 25, 2):
                e = _err(go, keep, gn, an, dx, dy)
                if best is None or e < best[0]: best = (e, k_, dx * 2, dy * 2, c)
    return best

def cut(setname):
    frames, log = {}, []
    for g, idxs in enumerate(GROUPS):
        p = strip_path(setname, g)
        if not p: continue
        im = cleana(Image.open(p).convert('RGBA')).resize((1024, 1024), Image.LANCZOS)
        im = Image.fromarray(_clean_dot(np.array(im)))
        bases = [base_body(i) for i in idxs]
        e0, kg, gdx, gdy, fit = global_fit(im, bases)
        for k, i in enumerate(idxs):
            x0, y0 = (k % 2) * 512, (k // 2) * 512
            big = Image.new('RGBA', (1024 + 128, 1024 + 128)); big.alpha_composite(fit, (64 + gdx, 64 + gdy))
            cell = big.crop((64 + x0, 64 + y0, 64 + x0 + 512, 64 + y0 + 512))
            base = bases[k]; go, keep = _gray(base), _keep(base)
            gn, an = _gray(cell), np.array(cell)[..., 3] > 128
            best = min(((_err(go, keep, gn, an, dx, dy), dx, dy) for dy in range(-6, 7) for dx in range(-6, 7)))
            err, dx, dy = best
            c = Image.new('RGBA', (512, 512)); c.alpha_composite(ht.dehalo(cell, iters=3), (dx, dy))   # khong glow (art lead); chi boc 3 px mep de khong an vao toc
            frames[i] = c
            log.append({'i': i, 'name': ATK[i]['name'], 'src': os.path.basename(p), 'strip_scale': round(float(kg), 2),
                        'strip_dx': gdx, 'strip_dy': gdy, 'dx': dx, 'dy': dy, 'err': round(float(err), 1),
                        'hand_px_err': round(hand_err(c, i), 1)})
    # frame ve lai don (v3): sets_anim/redraw/<bo>_attack_NN.png (dau vao body B1 x2) -> 512, tinh +-6
    for i in range(11):
        p = W + f'redraw/{setname}_attack_{i:02d}.png'
        if not os.path.exists(p): continue
        raw = Image.fromarray(_clean_dot(np.array(cleana(Image.open(p).convert('RGBA')).resize((1024, 1024), Image.LANCZOS))))
        base = base_body(i); go, keep = _gray(base), _keep(base)
        # ChatGPT hay phong to / dich ca hinh: tim scale (0.60-1.10, quanh tam) + dich o 1/2 do phan giai
        g2, k2 = _gray(base.resize((256, 256), Image.LANCZOS)), cv2.resize(keep.astype(np.uint8), (256, 256), interpolation=cv2.INTER_NEAREST) > 0
        best = None
        for k_ in np.arange(0.60, 1.11, 0.02):
            sz = round(512 * k_); im_ = raw.resize((sz, sz), Image.LANCZOS)
            c_ = Image.new('RGBA', (512, 512)); c_.alpha_composite(im_, ((512 - sz) // 2, (512 - sz) // 2)) if sz <= 512 else c_.alpha_composite(im_.crop(((sz - 512) // 2, (sz - 512) // 2, (sz - 512) // 2 + 512, (sz - 512) // 2 + 512)))
            h_ = c_.resize((256, 256), Image.LANCZOS); gn_, an_ = _gray(h_), np.array(h_)[..., 3] > 128
            for dy in range(-30, 31, 2):
                for dx in range(-30, 31, 2):
                    e_ = _err(g2, k2, gn_, an_, dx, dy)
                    if best is None or e_ < best[0]: best = (e_, k_, dx * 2, dy * 2, c_)
        _, ks, sdx, sdy, c_ = best
        cell = Image.new('RGBA', (512, 512)); cell.alpha_composite(c_, (0, 0))
        big = Image.new('RGBA', (640, 640)); big.alpha_composite(cell, (64 + sdx, 64 + sdy)); cell = big.crop((64, 64, 576, 576))
        gn, an = _gray(cell), np.array(cell)[..., 3] > 128
        err, dx, dy = min(((_err(go, keep, gn, an, dx, dy), dx, dy) for dy in range(-8, 9) for dx in range(-8, 9)))
        c = Image.new('RGBA', (512, 512)); c.alpha_composite(ht.dehalo(cell, iters=3), (dx, dy)); frames[i] = c
        log = [e for e in log if e['i'] != i] + [{'i': i, 'name': ATK[i]['name'], 'src': os.path.basename(p), 'single_scale': round(float(ks), 2), 'single_dx': sdx, 'single_dy': sdy, 'dx': dx, 'dy': dy, 'err': round(float(err), 1)}]
    return frames, log

def add_sword(fr, i, art):
    row = ht.rows[('attack', i)]
    anchor = json.loads(row['anchor_px'])
    sw = ht.dehalo(Image.open(D + f'assets/weapon_layer/T_SF_Weapon_R3_{art}.png').convert('RGBA'))   # khong glow (art lead)
    sword = ht.place(sw, ht.WPIV, anchor, float(row['angle_deg']), float(row['scale']), row['mirror'] == 'True')
    a = np.array(fr); hsv = cv2.cvtColor(np.ascontiguousarray(a[..., :3]), cv2.COLOR_RGB2HSV)
    yy, xx = np.mgrid[:512, :512]
    # lop tay de chuoi: lay tu chinh frame cua bo (nam tay + gang / bang tay moi): da trong r 22 + moi pixel dac trong r 13
    near = (xx - anchor[0]) ** 2 + (yy - anchor[1]) ** 2 < 22 ** 2
    core = ((xx - anchor[0]) ** 2 + (yy - anchor[1]) ** 2 < 13 ** 2) & (a[..., 3] > 128)
    fm = cv2.dilate(((ht.skin_mask(hsv) & near) | core).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    fing = np.zeros_like(a); fing[fm] = a[fm]
    out = fr.copy(); out.alpha_composite(sword); out.alpha_composite(Image.fromarray(fing))
    return out, int(fm.sum())

def idle_clip(f0):
    spec = importlib.util.spec_from_file_location('mib', 'tools/slotfive_ui/make_idle_breath.py'); mib = importlib.util.module_from_spec(spec); spec.loader.exec_module(mib)
    a = np.array(f0); out = []
    for t in range(0, 3200, 100):
        out.append((Image.fromarray(mib.warp(a, mib.breath(t))), 100))
    return out

def _gif_save(ims, path, durs):
    """Ghi GIF; file dang mo (bi khoa) thi ghi <ten>_new.gif."""
    try:
        ims[0].save(path, save_all=True, append_images=ims[1:], duration=durs, loop=0, disposal=2)
    except PermissionError:
        ims[0].save(path.replace('.gif', '_new.gif'), save_all=True, append_images=ims[1:], duration=durs, loop=0, disposal=2)
        print('KHOA, ghi', path.replace('.gif', '_new.gif'))

BG = (46, 30, 62, 255)
def on_bg(im, box=(40, 30, 472, 500)):
    c = Image.new('RGBA', im.size, BG); c.alpha_composite(im); return c.crop(box)

def save_gif(seq, path, scale=0.75):
    ims = [on_bg(f) for f, _ in seq]
    ims = [i.resize((round(i.width * scale), round(i.height * scale)), Image.LANCZOS).convert('P', palette=Image.ADAPTIVE, colors=255) for i in ims]
    _gif_save(ims, path, [max(20, d) for _, d in seq])

def label(im, s, col=(255, 222, 120)):
    sys.path.insert(0, 'Docs/UI/meta-tabs-art/tools'); import make_mockups as mm
    c = im.copy(); ImageDraw.Draw(c).text((c.width / 2, 14), s, font=mm.font(8), fill=col, anchor='mm'); return c

def build():
    import make_mockups as mm
    report = {}
    seqs = {}
    # ban goc kimono de so
    orig_atk = [(ht.frame('attack', i)[0], f['duration_ms']) for i, f in enumerate(ATK)]
    seqs['goc'] = ('Gốc (kimono)', [(ht.frame('idle', 0)[0], 100)] * 8 + orig_atk + [(ht.frame('idle', 0)[0], 100)] * 8, None)
    for sname, (title, art) in SETS.items():
        frames, log = cut(sname)
        if len(frames) < 11:
            print(sname, 'thieu frame', sorted(frames)); continue
        done, fing = [], []
        for i in range(11):
            fr, nf = add_sword(frames[i], i, art); done.append(fr); fing.append(nf)
            fr.save(W + f'frames/{sname}_attack_{i:02d}.png')
        idle = [(add_sword(f, 0, art)[0], d) for f, d in idle_clip(frames[0])]
        atk = [(done[i], ATK[i]['duration_ms']) for i in range(11)]
        save_gif(idle, W + f'gif/{sname}_idle.gif'); save_gif(atk, W + f'gif/{sname}_attack.gif')
        save_gif(idle[:16] + atk + idle[:16], W + f'gif/{sname}_idle_attack.gif')
        seqs[sname] = (title, idle[:8] + atk + idle[:8], log)
        # contact sheet attack: hang tren goc (da xoa kiem tam), hang duoi moi
        cs = Image.new('RGBA', (11 * 220 + 12, 2 * 250 + 40), (30, 12, 46, 255)); dd = ImageDraw.Draw(cs)
        dd.text((10, 16), f'{title} (Tím): hàng trên gốc, hàng dưới mới + kiếm R3_{art}', font=mm.font(8), fill=(255, 222, 120), anchor='lm')
        for i in range(11):
            for r_, im in enumerate([ht.frame('attack', i)[0], done[i]]):
                t = on_bg(im).resize((216, 235), Image.LANCZOS); cs.alpha_composite(t, (6 + i * 220, 30 + r_ * 250))
            dd.text((6 + i * 220 + 108, 30 + 2 * 250), f'{i} {ATK[i]["name"]} {ATK[i]["duration_ms"]}ms', font=mm.font(5), fill='white', anchor='mm')
        cs.save(W + f'contact/{sname}_attack_contact.png')
        report[sname] = {'align': log, 'finger_px': fing}
    # GIF ghep 3 bo + goc: cung timeline (moi bo dung cung chuoi do dai)
    keys = [k for k in ['goc', 'samurai', 'ronin', 'shinobi'] if k in seqs]
    n = min(len(seqs[k][1]) for k in keys)
    ims, durs = [], []
    for f in range(n):
        row = Image.new('RGBA', (len(keys) * 324, 380), (46, 30, 62, 255))
        for c, k in enumerate(keys):
            t = on_bg(seqs[k][1][f][0]).resize((324, 352), Image.LANCZOS)
            row.alpha_composite(t, (c * 324, 28))
            ImageDraw.Draw(row).text((c * 324 + 162, 14), seqs[k][0], font=mm.font(8), fill=(255, 222, 120), anchor='mm')
        ims.append(row.convert('P', palette=Image.ADAPTIVE, colors=255)); durs.append(max(20, seqs['goc'][1][f][1]))
    ims[0].save(W + 'gif/sets_compare_idle_attack.gif', save_all=True, append_images=ims[1:], duration=durs, loop=0, disposal=2)
    json.dump(report, open(W + 'report.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print('build ok', list(report))

if __name__ == '__main__':
    {'prep': prep, 'build': build}[sys.argv[1]]()
