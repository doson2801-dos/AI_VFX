"""Kimono B idle = breathing + blink, every frame built from THE SAME idle frame 0 (no "boiling" line work).

Run from the project root (AI_Anim venv python, -I):  python -I tools/slotfive_ui/make_idle_breath.py
Then Unity: Slot Five > Import Kimono B Sprite Anim.  Re-runnable; it owns kb_idle.* (insert_inbetweens.py skips idle).

2026-12-02 (user: "theo chuyá»ƒn Ä‘á»™ng cá»§a scale vá»«a rá»“i, gen láº¡i cÃ¡c áº£nh Ä‘á»ƒ mÆ°á»£t nhÆ° váº­y, kÃ¨m chá»›p máº¯t"):
- Source: Docs/UI/kimono-b-inbetween/idle_breath/src_f0.png = idle frame 0 as it was shown by the one-image idle
  (made on the first run from the 8-frame sheet, kept in backup/idle_8f/).
- Breath: the curve of the code scale it replaces (SlotFiveHeroSpine.IdleBreathAt: s = sin(2 pi t / 1.6 s),
  scaleY 1 + 0.0125 s, scaleX 1 - 0.004 s, feet pivot) as a smooth warp along y instead of a uniform scale: sandals /
  ankles (y >= FOOT_Y) never move, the lift grows (smoothstep) from the knees / hips up to the chest, shoulders + head
  ride on top rigidly (+-LIFT_PX at the peak, whole px per frame). Bicubic remap on premultiplied RGBA (clean alpha).
- Blink: eye states from ChatGPT edits of the head (generated/eye_half.png, eye_closed.png; ref idle_breath/
  eye_ref_head_x8.png = head crop x8), aligned on f0 (ECC affine outside the eyes), only two small soft eye ellipses
  pasted; the eyes are pasted BEFORE the warp, so they move with that frame's body.
- Clip: frame 0 = src f0 (exact pixels, the N pose every clip starts / ends on), then two breaths at 100 ms per step
  (16 steps per 1.6 s breath); the loop replays frames 1..last = 3200 ms (last == f0, exact). One blink per loop
  (every 3.2 s, natural rate, no code needed): mid exhale of the 2nd breath, half 50 / closed 60 / half 50 / open 40 ms.
  Identical frames share one sheet cell (json rects may repeat), so the texture stays small.
"""
import hashlib, json, shutil
from pathlib import Path
import numpy as np
import cv2
from PIL import Image, ImageDraw

ART = Path('Assets/SlotFive/Art/Characters/KimonoB')
ROOT = Path('Docs/UI/kimono-b-inbetween')
WD = ROOT / 'idle_breath'
GEN = ROOT / 'generated'
BK8 = ROOT / 'backup' / 'idle_8f'          # the 8-frame ChatGPT idle sheet this replaces

FS = 512
PIVOT = (236, 476)                          # feet origin (kb_*.json)
PERIOD_MS, STEP_MS, BREATHS = 1600, 100, 2
AMP_X = 0.004                               # scaleX opposite phase (code: idleBreathX)
LIFT_PX = 3                                 # shoulders + head lift at the breath peak (code scale 0.0125 x 306 px = 3.8)
FOOT_Y, SHOULDER_Y, NECK_Y = 432, 292, 262  # no motion below FOOT_Y; smoothstep FOOT_Y -> SHOULDER_Y; rigid above
# Per frame the lift is rounded to whole pixels (sheet steps every 100 ms anyway): shoulders / head move by an exact
# integer, so the face is never resampled (no soft / sharp pulsing); only the torso band between is stretched.
# scaleX (opposite phase) acts on the torso only (zero at the feet and above the neck, head untouched).
BLINK_AT = 2400                             # loop ms (mid exhale of breath 2: s = 0)
BLINK = [('half', 50), ('closed', 60), ('half', 50), ('open', 40)]   # one blink, 200 ms = two breath steps
CROP = (190, 180)                           # head crop origin of eye_ref_head_x8.png (128 px x 8)
EYES = [((243, 237), (17, 11)), ((270, 242), (10, 10))]   # (center, radii) of the near / far eye on f0
COLS = 8


def smooth(u):
    u = np.clip(u, 0, 1)
    return u * u * (3 - 2 * u)


def lift(y):
    """Upward displacement (px) at the breath peak of a pixel on row y (frame coords)."""
    return LIFT_PX * smooth((FOOT_Y - np.asarray(y, np.float64)) / (FOOT_Y - SHOULDER_Y))


def xweight(y):
    y = np.asarray(y, np.float64)
    return smooth((FOOT_Y - y) / (FOOT_Y - SHOULDER_Y)) * smooth((y - NECK_Y) / (SHOULDER_Y - NECK_Y))


def warp(img, s):
    """img RGBA uint8 (f0 or f0 + eyes) at breath value s in [-1, 1] (+ = breathe in)."""
    s = round(s * LIFT_PX) / LIFT_PX        # whole-pixel lift of the shoulders / head
    if s == 0:
        return img.copy()
    yy, xx = np.mgrid[0:FS, 0:FS].astype(np.float64)
    ys = yy.copy()
    for _ in range(6):                      # forward y_out = y_src - s lift(y_src): solve for y_src
        ys = yy + s * lift(ys)
    w = xweight(ys)
    xs = PIVOT[0] + (xx - PIVOT[0]) / (1 - AMP_X * s * w)
    a = img.astype(np.float32) / 255
    pm = np.dstack([a[..., :3] * a[..., 3:], a[..., 3:]])
    out = cv2.remap(pm, xs.astype(np.float32), ys.astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_CONSTANT)
    out = np.clip(out, 0, 1)
    al = out[..., 3:]
    rgb = np.where(al > 1e-4, out[..., :3] / np.maximum(al, 1e-4), 0)
    res = np.dstack([np.clip(rgb, 0, 1), al])
    res = (res * 255 + 0.5).astype(np.uint8)
    res[res[..., 3] < 2] = 0                # no faint ringing halo outside the silhouette
    res[FOOT_Y:] = img[FOOT_Y:]             # sandals: exact source pixels
    return res


def breath(t_ms):
    return float(np.sin(2 * np.pi * t_ms / PERIOD_MS))


# ------------------------------------------------------------------------------------------------------------- eyes
def eye_mask(feather=2.5):
    m = np.zeros((FS, FS), np.float32)
    yy, xx = np.mgrid[0:FS, 0:FS]
    for (cx, cy), (rx, ry) in EYES:
        r = np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)
        m = np.maximum(m, np.clip((1 - r) * min(rx, ry) / feather + 0.5, 0, 1))
    return m


def eye_state(f0, name):
    """f0 with the eyes of generated/eye_<name>.png (aligned, soft eye mask). Cached in idle_breath/f0_eyes_<name>.png."""
    out_p = WD / f'f0_eyes_{name}.png'
    src = GEN / f'eye_{name}.png'
    if out_p.exists() and out_p.stat().st_mtime > src.stat().st_mtime:
        return np.array(Image.open(out_p).convert('RGBA'))
    ref = np.array(Image.open(WD / 'eye_ref_head_x8.png').convert('RGB')).astype(np.float32)   # 1024
    gen = np.array(Image.open(src).convert('RGB').resize((1024, 1024), Image.LANCZOS)).astype(np.float32)
    mask8 = cv2.resize(eye_mask(), None, fx=8, fy=8)[CROP[1] * 8:CROP[1] * 8 + 1024, CROP[0] * 8:CROP[0] * 8 + 1024]
    keep = ((cv2.dilate((mask8 > 0).astype(np.uint8), np.ones((41, 41))) == 0)).astype(np.uint8)
    g = lambda im: cv2.GaussianBlur(cv2.cvtColor(im, cv2.COLOR_RGB2GRAY), (0, 0), 3)
    W = np.eye(2, 3, dtype=np.float32)
    cc, W = cv2.findTransformECC(g(ref), g(gen), W, cv2.MOTION_AFFINE,
                                 (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 300, 1e-6), keep, 5)
    al = cv2.warpAffine(gen, W, (1024, 1024), flags=cv2.INTER_CUBIC | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)
    # colour: per-channel gain from a ring of skin around the eyes
    ring = (cv2.dilate((mask8 > 0).astype(np.uint8), np.ones((49, 49))) > 0) & (mask8 == 0)
    gain = ref[ring].mean(0) / np.maximum(al[ring].mean(0), 1)
    al = np.clip(al * gain, 0, 255)
    small = np.array(Image.fromarray(al.astype(np.uint8)).resize((128, 128), Image.LANCZOS)).astype(np.float32)
    res = f0.copy().astype(np.float32)
    m = eye_mask()[CROP[1]:CROP[1] + 128, CROP[0]:CROP[0] + 128, None]
    sub = res[CROP[1]:CROP[1] + 128, CROP[0]:CROP[0] + 128, :3]
    res[CROP[1]:CROP[1] + 128, CROP[0]:CROP[0] + 128, :3] = sub * (1 - m) + small * m
    res = np.clip(res + 0.5, 0, 255).astype(np.uint8)
    print(f'eye {name}: ECC {cc:.3f}, shift {W[0, 2] / 8:+.2f},{W[1, 2] / 8:+.2f} px, scale {W[0, 0]:.3f}/{W[1, 1]:.3f}, gain {np.round(gain, 3)}')
    Image.fromarray(res).save(out_p)
    return res


# ------------------------------------------------------------------------------------------------------------ sheet
def timeline():
    """[(name, loop time of the pose (ms), eye state, duration ms)]; frame 0 + the loop."""
    fr = [('f0', 0, 'open', STEP_MS)]
    n = PERIOD_MS * BREATHS // STEP_MS
    i = 1
    while i <= n:
        t = i * STEP_MS
        if t == BLINK_AT:
            tt = t
            for k, (eye, ms) in enumerate(BLINK):
                fr.append((f'blink{k}_{eye}', tt, eye, ms))
                tt += ms
            i += sum(ms for _, ms in BLINK) // STEP_MS
            continue
        fr.append((f'b{i:02d}', t, 'open', STEP_MS))
        i += 1
    return fr


def build():
    WD.mkdir(parents=True, exist_ok=True)
    if not (BK8 / 'kb_idle.json').exists():   # first run: keep the replaced sheet (never one this script made)
        assert 'make_idle_breath' not in (ART / 'kb_idle.json').read_text(encoding='utf-8'), 'backup missing'
        BK8.mkdir(parents=True, exist_ok=True)
        for ext in ('png', 'json'):
            shutil.copy2(ART / f'kb_idle.{ext}', BK8 / f'kb_idle.{ext}')
    if not (WD / 'src_f0.png').exists():
        Image.open(BK8 / 'kb_idle.png').convert('RGBA').crop((0, 0, FS, FS)).save(WD / 'src_f0.png')
    f0 = np.array(Image.open(WD / 'src_f0.png').convert('RGBA'))
    eyes = {'open': f0, 'half': eye_state(f0, 'half'), 'closed': eye_state(f0, 'closed')}
    cells, keys, frames = [], {}, []
    for name, t, eye, ms in timeline():
        im = warp(eyes[eye], breath(t))
        h = hashlib.md5(im.tobytes()).hexdigest()
        if h not in keys:
            keys[h] = len(cells)
            cells.append(im)
        c = keys[h]
        frames.append(dict(x=FS * (c % COLS), y=FS * (c // COLS), w=FS, h=FS, duration_ms=ms, name=name,
                           breath=round(breath(t), 4), eye=eye))
    assert keys[hashlib.md5(f0.tobytes()).hexdigest()] == 0 and frames[0]['x'] == 0 and frames[-1]['x'] == 0 \
        and frames[-1]['y'] == 0, 'frame 0 / last frame must be the exact source f0'
    cols = min(COLS, len(cells))
    sheet = np.zeros((FS * ((len(cells) + cols - 1) // cols), FS * cols, 4), np.uint8)
    for k, im in enumerate(cells):
        sheet[FS * (k // cols):FS * (k // cols + 1), FS * (k % cols):FS * (k % cols + 1)] = im
    j = json.loads((BK8 / 'kb_idle.json').read_text(encoding='utf-8'))
    for k in ('inbetweens', 'markers'):
        j.pop(k, None)
    j.update(image='idle.png', loop=True, frames=frames,
             note='first / last frames are the shared pose frames (exact idle f0). Built by '
                  'tools/slotfive_ui/make_idle_breath.py: breath warp of f0 (1.6 s, 16 steps) x2 + one blink; '
                  'repeated rects = identical frames sharing one cell.',
             markers=[dict(name='blink', ms=sum(f['duration_ms'] for f in frames[:[f['name'] for f in frames].index('blink0_half')]))])
    Image.fromarray(sheet).save(ART / 'kb_idle.png')
    (ART / 'kb_idle.json').write_text(json.dumps(j, indent=1), encoding='utf-8')
    tot = sum(f['duration_ms'] for f in frames)
    print(f'idle: {len(frames)} frames, {len(cells)} cells, sheet {sheet.shape[1]}x{sheet.shape[0]}, total {tot} ms, '
          f'loop {tot - frames[0]["duration_ms"]} ms')
    return f0, eyes, frames, sheet


# ---------------------------------------------------------------------------------------------------------- preview
BG = (60, 60, 70, 255)


def previews(f0, eyes, frames, sheet):
    cell = lambda f: sheet[f['y']:f['y'] + FS, f['x']:f['x'] + FS]
    # GIF: real durations, 3 loops (frame 0 once, then frames 1..last); upper body 2x so the motion is visible
    seq = frames + frames[1:] * 2
    ims, durs = [], []
    for f in seq:
        im = Image.new('RGBA', (FS, FS), BG)
        im.alpha_composite(Image.fromarray(cell(f)))
        im = im.crop((136, 150, 376, 490)).resize((480, 680), Image.LANCZOS)
        d = ImageDraw.Draw(im)
        d.line((0, (476 - 150) * 2, 480, (476 - 150) * 2), fill=(255, 210, 0))   # feet line
        d.text((6, 6), f"{f['name']} {f['duration_ms']}ms s={f['breath']:+.2f}", fill='white')
        ims.append(im.convert('RGB').quantize(colors=255, method=Image.MEDIANCUT))
        durs.append(f['duration_ms'])
    ims[0].save(ROOT / 'idle_breath_blink.gif', save_all=True, append_images=ims[1:], duration=durs, loop=0, disposal=1)
    # blink_check: eye area x8 for open / half / closed on f0 and the 4 blink frames as built
    x0, y0, w, h = 222, 222, 64, 36
    items = [('f0 open', f0), ('f0 + half', eyes['half']), ('f0 + closed', eyes['closed'])] + \
            [(f"{f['name']} s={f['breath']:+.2f}", cell(f)) for f in frames if f['name'].startswith('blink')]
    W = Image.new('RGBA', (w * 8 * 3, (h * 8 + 20) * ((len(items) + 2) // 3)), BG)
    d = ImageDraw.Draw(W)
    for k, (lab, im) in enumerate(items):
        c = Image.new('RGBA', (w, h), BG)
        c.alpha_composite(Image.fromarray(im).crop((x0, y0, x0 + w, y0 + h)))
        X, Y = (k % 3) * w * 8, (k // 3) * (h * 8 + 20)
        W.alpha_composite(c.resize((w * 8, h * 8), Image.NEAREST), (X, Y + 20))
        d.text((X + 6, Y + 4), lab, fill='white')
    W.save(ROOT / 'blink_check.png')


def check(frames, sheet):
    """Sandals never move; every frame's silhouette bottom = f0's."""
    f0 = sheet[:FS, :FS]
    for f in frames:
        c = sheet[f['y']:f['y'] + FS, f['x']:f['x'] + FS]
        assert np.array_equal(c[FOOT_Y:], f0[FOOT_Y:]), f['name']
    ys = np.nonzero(f0[..., 3].max(1) > 0)[0]
    print('feet rows', FOOT_Y, '..', ys.max(), 'identical in all', len(frames), 'frames; max lift at head',
          f'+-{LIFT_PX} px (whole px per frame)')


if __name__ == '__main__':
    f0, eyes, frames, sheet = build()
    check(frames, sheet)
    previews(f0, eyes, frames, sheet)
    print('ok')
