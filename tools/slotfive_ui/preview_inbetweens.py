"""GIF previews (real per-frame durations) before / after of every changed anim, a contact sheet of all anims
(new / redrawn frames marked) and check_skill_fix.png.
Run from the project root after insert_inbetweens.py:  python -I tools/slotfive_ui/preview_inbetweens.py"""
import json
from pathlib import Path
from PIL import Image, ImageDraw

ART = Path('Assets/SlotFive/Art/Characters/KimonoB')
ROOT = Path('Docs/UI/kimono-b-inbetween')
BG = (60, 60, 70, 255)
S = 320  # preview size


def frames(d, anim):
    sheet = Image.open(d / f'kb_{anim}.png').convert('RGBA')
    j = json.loads((d / f'kb_{anim}.json').read_text(encoding='utf-8'))
    for i, f in enumerate(j['frames']):
        yield i, f, sheet.crop((f['x'], f['y'], f['x'] + f['w'], f['y'] + f['h']))


def gif(d, anim, out):
    ims, durs = [], []
    for i, f, im in frames(d, anim):
        bg = Image.new('RGBA', im.size, BG)
        bg.alpha_composite(im)
        bg = bg.resize((S, S), Image.LANCZOS)
        ImageDraw.Draw(bg).text((6, 6), f"{f.get('name', 'f%d' % i)} {f['duration_ms']}ms", fill='white')
        ims.append(bg.convert('RGB').quantize(colors=255, method=Image.MEDIANCUT))
        durs.append(f['duration_ms'])
    durs[-1] += 400   # short pause before the loop restarts
    ims[0].save(out, save_all=True, append_images=ims[1:], duration=durs, loop=0, disposal=1)


ANIMS = ('idle', 'run_start', 'run', 'run_stop', 'attack', 'skill', 'hit', 'die')


def changed(anim):
    return (ART / f'kb_{anim}.json').read_bytes() != (ROOT / 'backup' / f'kb_{anim}.json').read_bytes()


def fix_check(out):
    """skill: in-between before | old dive frame (backup f4) | redrawn | in-between after."""
    sk = {f.get('name'): im for _, f, im in frames(ART, 'skill')}
    old = {i: im for i, _, im in frames(ROOT / 'backup', 'skill')}
    if 'sk_fix_4' not in sk:
        return
    cells = [('index 5 sk_3_4', sk.get('sk_3_4')), ('old f4', old[4]), ('NEW f4 sk_fix_4', sk['sk_fix_4']),
             ('index 7 sk_4_5', sk.get('sk_4_5'))]
    W = Image.new('RGBA', (512 * 4, 536), BG)
    d = ImageDraw.Draw(W)
    for k, (lab, im) in enumerate(cells):
        if im is not None:
            W.alpha_composite(im, (512 * k, 24))
        d.text((512 * k + 6, 6), lab, fill='yellow' if 'NEW' in lab else 'white')
    W.save(out)


def contact(out):
    rows = []
    for anim in ANIMS:
        fr = list(frames(ART, anim))
        row = Image.new('RGBA', (256 * len(fr), 280), BG)
        d = ImageDraw.Draw(row)
        for i, f, im in fr:
            new = not f.get('name', 'f%d' % i).startswith('f')
            if new:
                d.rectangle((256 * i, 0, 256 * i + 255, 279), fill=(80, 70, 50, 255))
            row.alpha_composite(im.resize((256, 256), Image.LANCZOS), (256 * i, 24))
            d.text((256 * i + 5, 5), f"{anim} {i}: {f.get('name', 'f%d' % i)} {f['duration_ms']}ms" + (' NEW' if new else ''),
                   fill='yellow' if new else 'white')
        rows.append(row)
    W = Image.new('RGBA', (max(r.width for r in rows), sum(r.height for r in rows)), BG)
    y = 0
    for r in rows:
        W.alpha_composite(r, (0, y)); y += r.height
    W.save(out)


if __name__ == '__main__':
    for anim in ANIMS:
        if changed(anim):
            gif(ROOT / 'backup', anim, ROOT / f'{anim}_before.gif')
            gif(ART, anim, ROOT / f'{anim}_after.gif')
    contact(ROOT / 'frames_after.png')
    fix_check(ROOT / 'check_skill_fix.png')
    print('ok')
