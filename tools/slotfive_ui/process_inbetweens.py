"""Kimono B in-betweens: generated ChatGPT PNG -> 512 frame matching its two neighbours.

Run from the project root with the AI_Anim venv python (-I):
  python -I tools/slotfive_ui/process_inbetweens.py [id ...]
For each id (att_2_3 = between attack f2 and f3, sk_1_2 ...): clean alpha, defringe, scale so the red-hair area
(pose-invariant) matches the neighbours', place the hair centroid x at the neighbours' mean and the lowest pixel
at the neighbours' mean bottom, write Docs/UI/kimono-b-inbetween/frames/<id>.png and check_<anim>_<i>.png
(prev | new | next on a dark background). The newest generated version (_vN) is used unless --pick id=file.
"""
import re, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path('Docs/UI/kimono-b-inbetween')
FR, GEN = ROOT / 'frames', ROOT / 'generated'
FS, OX, OY = 512, 236, 476
IDS = ['att_0_1', 'att_2_3', 'att_4_5', 'sk_1_2', 'sk_3_4', 'sk_4_5', 'sk_6_7', 'sk_fix_4', 'run_1_2', 'run_2_3',
       'run_3_4', 'rs_0_1', 'rsp_0_1', 'hit_0_1', 'hit_1_2', 'die_1_2', 'dief_1', 'dief_2', 'dief_3', 'dief_4',
       'idle_0_1', 'idle_1_2', 'idle_2_3', 'idle_3_4']


PREFIX = {'att': 'attack', 'sk': 'skill', 'run': 'run', 'rs': 'run_start', 'rsp': 'run_stop', 'hit': 'hit', 'die': 'die', 'idle': 'idle'}


def die_forward(i):
    """dief_k: forward-fall death frames after the kneel (die f2). Scaled by hair area to the kneel, left end (the
    feet) kept at the kneel's left end, bottom on the ground (476); check = kneel | previous | new."""
    k = int(i.split('_')[1])
    K = np.array(Image.open(FR / 'die_f2.png').convert('RGBA'))
    P = K if k == 1 else np.array(Image.open(FR / f'dief_{k - 1}.png').convert('RGBA'))
    return K, P


def neighbours(i):
    """att_2_3 -> (attack, 2, 3); a redraw sk_fix_4 -> (skill, 4, 4): matched to the frame it replaces."""
    m = re.match(r'([a-z]+)_fix_(\d+)$', i)
    if m:
        return PREFIX[m[1]], int(m[2]), int(m[2])
    a, p, n = re.match(r'([a-z]+)_(\d+)_(\d+)$', i).groups()
    return PREFIX[a], int(p), int(n)


def hair_mask(rgba):
    r, g, b, al = [rgba[..., k].astype(int) for k in range(4)]
    return (al > 128) & (r > 120) & (r > g + 60) & (r > b + 50)


def stats(rgba):
    al = rgba[..., 3] > 40
    ys, xs = np.nonzero(al)
    hm = hair_mask(rgba)
    hy, hx = np.nonzero(hm)
    return dict(area=hm.sum(), hx=hx.mean(), hy=hy.mean(), bottom=ys.max(), top=ys.min())


def clean(img):
    a = np.array(img.convert('RGBA')).astype(np.float32)
    al = a[..., 3]
    al = np.clip((al - 10) / (240 - 10), 0, 1)
    # defringe: semi-transparent light pixels on the edge are the white matte -> pull alpha down, colour toward dark
    lum = a[..., :3].mean(-1)
    edge = (al > 0) & (al < 1)
    light = edge & (lum > 170)
    al[light] *= 0.35
    out = a.copy()
    out[..., 3] = al * 255
    out[al <= 0.02] = 0
    return out.astype(np.uint8)


def latest(i, picks):
    if i in picks:
        return GEN / picks[i]
    vs = sorted(GEN.glob(f'kb_{i}*.png'), key=lambda p: int((re.search(r'_v(\d+)$', p.stem) or [0, 1])[1]))
    return vs[-1] if vs else None


def process_die(i, src):
    K, P = die_forward(i)
    sk = stats(K)
    g = clean(Image.open(src))
    ys, xs = np.nonzero(g[..., 3] > 0)
    g = g[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    k = np.sqrt(sk['area'] / stats(g)['area'])
    gi = Image.fromarray(g).resize((max(1, round(g.shape[1] * k)), max(1, round(g.shape[0] * k))), Image.LANCZOS)
    a = np.array(gi)[..., 3] > 40
    gy, gx = np.nonzero(a)
    ky, kx = np.nonzero(K[..., 3] > 40)
    tx = kx.min() - gx.min()
    tx = min(tx, FS - 4 - gx.max())          # whole body inside the frame
    ty = OY - gy.max()
    canvas = Image.new('RGBA', (FS, FS), (0, 0, 0, 0))
    canvas.alpha_composite(gi, (int(tx), int(ty)))
    c = np.array(canvas)
    c[c[..., 3] == 0] = 0
    Image.fromarray(c).save(FR / f'{i}.png')
    cy, cx = np.nonzero(c[..., 3] > 40)
    print(f'{i}: src={src.name} scale={k:.3f} bbox=({cx.min()},{cy.min()})-({cx.max()},{cy.max()}) '
          f'clipped_px={a.sum() - (c[..., 3] > 40).sum()}')
    W = Image.new('RGBA', (FS * 3, FS + 24), (60, 60, 70, 255))
    d = ImageDraw.Draw(W)
    for j, (im, lab) in enumerate([(K, 'die f2 (kneel)'), (P, 'previous'), (c, f'NEW {i}')]):
        W.alpha_composite(Image.fromarray(im), (FS * j, 24))
        d.text((FS * j + 6, 6), lab, fill='white')
        d.line((FS * j, 24 + OY, FS * j + FS, 24 + OY), fill=(255, 80, 80, 120))
    W.save(ROOT / f'check_die_fwd_{i.split("_")[1]}.png')


def process(i, src):
    if i.startswith('dief_'):
        return process_die(i, src)
    if i.startswith('idle_'):
        return process_idle(i, src)
    anim, p, n = neighbours(i)
    A = np.array(Image.open(FR / f'{anim}_f{p}.png').convert('RGBA'))
    B = np.array(Image.open(FR / f'{anim}_f{n}.png').convert('RGBA'))
    sa, sb = stats(A), stats(B)
    g = clean(Image.open(src))
    ys, xs = np.nonzero(g[..., 3] > 0)
    g = g[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    sg = stats(g)
    k = np.sqrt((sa['area'] + sb['area']) / 2 / sg['area'])
    gi = Image.fromarray(g).resize((max(1, round(g.shape[1] * k)), max(1, round(g.shape[0] * k))), Image.LANCZOS)
    g2 = np.array(gi)
    s2 = stats(g2)
    tx = (sa['hx'] + sb['hx']) / 2 - s2['hx']
    ty = (sa['bottom'] + sb['bottom']) / 2 - s2['bottom']
    canvas = Image.new('RGBA', (FS, FS), (0, 0, 0, 0))
    canvas.alpha_composite(gi, (int(round(tx)), int(round(ty))))
    c = np.array(canvas)
    c[c[..., 3] == 0] = 0
    out = FR / f'{i}.png'
    Image.fromarray(c).save(out)
    cut = (c[..., 3] > 0).sum() - (np.array(gi)[..., 3] > 0).sum()
    print(f'{i}: src={src.name} scale={k:.3f} hair A/B/new={sa["area"]}/{sb["area"]}/{stats(c)["area"]} '
          f'height A/B/new={sa["bottom"]-sa["top"]}/{sb["bottom"]-sb["top"]}/{stats(c)["bottom"]-stats(c)["top"]} '
          f'offset=({tx:.0f},{ty:.0f}) clipped_px={-cut}')
    W = Image.new('RGBA', (FS * 3, FS + 24), (60, 60, 70, 255))
    d = ImageDraw.Draw(W)
    for j, (im, lab) in enumerate([(A, f'{anim} f{p}'), (c, f'NEW {i}'), (B, f'{anim} f{n}')]):
        W.alpha_composite(Image.fromarray(im), (FS * j, 24))
        d.text((FS * j + 6, 6), lab, fill='white')
        d.line((FS * j, 24 + OY, FS * j + FS, 24 + OY), fill=(255, 80, 80, 120))
        d.line((FS * j + OX, 24, FS * j + OX, 24 + FS), fill=(255, 80, 80, 80))
    W.save(ROOT / f'check_{anim}_{p}_{n}.png')


# ---------------------------------------------------------------- idle (2026-12-02 "anim idle cần mượt hơn")
# Idle barely moves, so the feet must be placed to the pixel: scale from the feet span (left sandal's left edge ->
# right sandal's right edge, bottom rows), then the left sandal's left edge and the sole (bottom) put on the
# neighbours'. A frame whose feet or body still differ from the neighbours by more than IDLE_TOL px is reported DROP
# (insert_inbetweens.py only takes the frames listed in IDLE_KEEP.txt).
IDLE_TOL = 2


def feet(rgba):
    """(left foot L, R, right foot L, R, bottom) from the bottom 7 rows: runs left of the sword tip."""
    al = rgba[..., 3] > 40
    ys, _ = np.nonzero(al)
    b = ys.max()
    rows = al[b - 6:b + 1]
    xs = np.nonzero(rows.any(0))[0]
    runs, s0, p = [], xs[0], xs[0]
    for x in xs[1:]:
        if x > p + 3:
            runs.append([s0, p]); s0 = x
        p = x
    runs.append([s0, p])
    lf = runs[0]
    rf = next((r for r in runs[1:] if r[0] < lf[0] + 75), None)
    if rf is None:
        return None
    return dict(lL=lf[0], lR=lf[1], rL=rf[0], rR=rf[1], bot=b)


def body(rgba):
    a = rgba.astype(int)
    r, g, bb = a[..., 0], a[..., 1], a[..., 2]
    white = (a[..., 3] > 128) & (r > 200) & (g > 200) & (bb > 200)
    white[:250] = 0; white[380:] = 0
    sy, sx = np.nonzero(white)
    al = a[..., 3] > 40
    ys, xs = np.nonzero(al[:, :300])
    return dict(sashx=sx.mean(), sashy=sy.mean(), top=ys.min())


def place(g, k, tx, ty):
    gi = Image.fromarray(g).resize((max(1, round(g.shape[1] * k)), max(1, round(g.shape[0] * k))), Image.LANCZOS)
    canvas = Image.new('RGBA', (FS, FS), (0, 0, 0, 0))
    canvas.alpha_composite(gi, (int(tx), int(ty)))
    c = np.array(canvas)
    c[c[..., 3] == 0] = 0
    return c


def process_idle(i, src):
    _, p, n = neighbours(i)
    A = np.array(Image.open(FR / f'idle_f{p}.png').convert('RGBA'))
    B = np.array(Image.open(FR / f'idle_f{n}.png').convert('RGBA'))
    fa, fb = feet(A), feet(B)
    g = clean(Image.open(src))
    ys, xs = np.nonzero(g[..., 3] > 0)
    g = g[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    kh = np.sqrt((stats(A)['area'] + stats(B)['area']) / 2 / stats(g)['area'])
    fg = feet(place(g, kh, 0, 0))   # feet found at about the right size (the run gaps are in frame px)
    span_t = ((fa['rR'] - fa['lL']) + (fb['rR'] - fb['lL'])) / 2
    k0 = kh * span_t / max(1, fg['rR'] - fg['lL'])
    best = None
    for k in np.arange(k0 - 0.02, k0 + 0.0201, 0.0025):   # fine search: feet span + left edge + sole exact
        c0 = place(g, k, 0, 0)
        f0 = feet(c0)
        if f0 is None:
            continue
        tx = round((fa['lL'] + fb['lL']) / 2 - f0['lL'])
        ty = round((fa['bot'] + fb['bot']) / 2 - f0['bot'])
        c = place(g, k, tx, ty)
        f = feet(c)
        if f is None:
            continue
        err = sum(abs(f[q] - (fa[q] + fb[q]) / 2) for q in ('lL', 'lR', 'rL', 'rR', 'bot'))
        if best is None or err < best[0]:
            best = (err, k, tx, ty, c, f)
    err, k, tx, ty, c, f = best
    Image.fromarray(c).save(FR / f'{i}.png')
    ba, bbd, bc = body(A), body(B), body(c)
    dev = {q: max(abs(f[q] - fa[q]), abs(f[q] - fb[q])) for q in ('lL', 'lR', 'rL', 'rR', 'bot')}
    dev['sashx'] = abs(bc['sashx'] - (ba['sashx'] + bbd['sashx']) / 2)
    lo, hi = min(ba['sashy'], bbd['sashy']), max(ba['sashy'], bbd['sashy'])
    dev['sashy'] = max(0.0, lo - bc['sashy'], bc['sashy'] - hi)
    ha, hb, hc = stats(A), stats(B), stats(c)   # head: red-hair centroid x
    dev['hairx'] = abs(hc['hx'] - (ha['hx'] + hb['hx']) / 2)
    lo, hi = min(ba['top'], bbd['top']), max(ba['top'], bbd['top'])
    dev['top'] = max(0, lo - bc['top'], bc['top'] - hi)
    ok = all(v <= IDLE_TOL for v in dev.values())
    print(f"{i}: src={src.name} k={k:.4f} (feet {k0:.4f}, hair {kh:.4f}) offset=({tx},{ty}) feet={f} "
          f"A={fa} B={fb} dev={{{', '.join(f'{q}:{v:.1f}' for q, v in dev.items())}}} -> {'KEEP' if ok else 'DROP'}")
    W = Image.new('RGBA', (FS * 4, FS + 24), (60, 60, 70, 255))
    d = ImageDraw.Draw(W)
    ov = Image.fromarray(A).copy()
    ov.putalpha(Image.fromarray((A[..., 3] * 0.5).astype(np.uint8)))
    onion = Image.new('RGBA', (FS, FS), (0, 0, 0, 0)); onion.alpha_composite(ov)
    cc = Image.fromarray(c).copy(); cc.putalpha(Image.fromarray((c[..., 3] * 0.5).astype(np.uint8))); onion.alpha_composite(cc)
    for j, (im, lab) in enumerate([(Image.fromarray(A), f'idle f{p}'), (Image.fromarray(c), f'NEW {i} {"KEEP" if ok else "DROP"}'),
                                   (Image.fromarray(B), f'idle f{n}'), (onion, f'onion f{p}+new')]):
        W.alpha_composite(im, (FS * j, 24))
        d.text((FS * j + 6, 6), lab, fill='yellow' if 'NEW' in lab else 'white')
        d.line((FS * j, 24 + OY, FS * j + FS, 24 + OY), fill=(255, 80, 80, 120))
        for x in (fa['lL'], fa['rR']):
            d.line((FS * j + x, 24 + OY - 40, FS * j + x, 24 + OY + 10), fill=(80, 255, 120, 160))
    W.save(ROOT / f'check_idle_{p}_{n}.png')
    if not ok:   # dropped: kept for review as <id>_drop.png, insert_inbetweens.py skips the gap
        (FR / f'{i}.png').replace(FR / f'{i}_drop.png')
    elif (FR / f'{i}_drop.png').exists():
        (FR / f'{i}_drop.png').unlink()
    return ok


if __name__ == '__main__':
    picks = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
    ids = [a for a in sys.argv[1:] if '=' not in a and not a.startswith('-')] or IDS
    for i in ids:
        src = latest(i, picks)
        if src is None:
            print(f'{i}: no generated image'); continue
        process(i, src)
