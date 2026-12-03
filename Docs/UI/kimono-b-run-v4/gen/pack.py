import json, numpy as np
from PIL import Image, ImageDraw, ImageFont
OUT = 'I:/Slot_battle/Game_AI/AI_VFX/Docs/UI/kimono-b-run-v4/'
KB = 'I:/Slot_battle/Game_AI/AI_VFX/Assets/SlotFive/Art/Characters/KimonoB/'
O = lambda p: Image.open(p).convert('RGBA')
N = O('N.png'); RUN = [O(f'cut_run_{i}.png') for i in range(8)]; TR = [O(f'cut_tr_{i}.png') for i in range(8)]
R1 = RUN[0]
NOTE = "first / last frames are the shared pose frames: play the next anim from its frame 0 right after this one's last frame"
def clip(name, cells, seq, loop, enter, exit_, extra=None):
    """cells: unique frames; seq: [(cell index, duration, name)]"""
    sheet = Image.new('RGBA', (512 * len(cells), 512))
    for i, c in enumerate(cells): sheet.paste(c, (512 * i, 0))
    sheet.save(OUT + f'kb_{name}.png')
    j = {"image": f"{name}.png", "loop": loop, "frame_size": [512, 512], "origin": {"x": 236, "y": 476},
         "enter_pose": enter, "exit_pose": exit_, "note": NOTE + (" " + extra if extra else ""),
         "frames": [{"x": 512 * ci, "y": 0, "w": 512, "h": 512, "duration_ms": d, "name": nm} for ci, d, nm in seq],
         "markers": [], "inbetweens": []}
    json.dump(j, open(OUT + f'kb_{name}.json', 'w'), indent=1)
    return [(cells[ci], d) for ci, d, _ in seq]
run = clip('run', RUN, [(0, 35, 'R1_contact')] + [(i, 70, nm) for i, nm in zip(range(1, 8),
           ['down_a', 'pass_a', 'up_a', 'contact_b', 'down_b', 'pass_b', 'up_b'])] + [(0, 35, 'R1_contact')], True, 'R1', 'R1',
           "v4 2026-12-03: 8-pose cycle (contact/down/passing/up x2), R1 cell reused as first and last frame.")
rs = clip('run_start', [N, TR[1], TR[2], TR[3], R1], [(0, 42, 'N'), (1, 100, 'lean'), (2, 83, 'push_off'), (3, 70, 'up'), (4, 42, 'R1')],
          False, 'N', 'R1')
rp = clip('run_stop', [R1, TR[5], TR[6], N], [(0, 42, 'R1'), (1, 100, 'brake'), (2, 125, 'settle'), (3, 83, 'N')], False, 'R1', 'N')
# chain check against the live idle frame 0
ni = Image.open(KB + 'kb_idle.png').convert('RGBA').crop((0, 0, 512, 512))
for nm in ('run', 'run_start', 'run_stop'):
    j = json.load(open(OUT + f'kb_{nm}.json')); im = Image.open(OUT + f'kb_{nm}.png').convert('RGBA')
    fr = [im.crop((f['x'], 0, f['x'] + 512, 512)) for f in j['frames']]
    P = {'N': ni, 'R1': R1}
    assert fr[0].tobytes() == P[j['enter_pose']].tobytes() and fr[-1].tobytes() == P[j['exit_pose']].tobytes(), nm
    print(nm, len(j['frames']), 'frames', sum(f['duration_ms'] for f in j['frames']), 'ms', im.size, 'chain ok')
BG = (196, 200, 208, 255)
def gif(path, seq):
    fr = []
    for f, d in seq:
        bg = Image.new('RGBA', (512, 512), BG); bg.alpha_composite(f)
        dr = ImageDraw.Draw(bg); dr.line([(150, 476), (330, 476)], fill=(120, 120, 130), width=1)
        fr.append(bg.crop((96, 120, 416, 500)).convert('RGB'))
    pal = fr[0].quantize(colors=255, method=Image.Quantize.MEDIANCUT)
    q = [x.quantize(palette=pal, dither=Image.Dither.NONE) for x in fr]
    q[0].save(path, save_all=True, append_images=q[1:], duration=[d for _, d in seq], loop=0, disposal=2, optimize=False)
gif(OUT + 'preview_run.gif', run * 3)
gif(OUT + 'preview_run_start.gif', rs + [(R1, 600)])
gif(OUT + 'preview_run_stop.gif', rp + [(N, 600)])
ij = json.load(open(KB + 'kb_idle.json')); iim = Image.open(KB + 'kb_idle.png').convert('RGBA')
idle = [(iim.crop((f['x'], f['y'], f['x'] + 512, f['y'] + 512)), f['duration_ms']) for f in ij['frames']]
gif(OUT + 'preview_chain_idle_run_idle.gif', idle[:9] + [(N, 100)] + rs + run * 3 + rp + idle[:9])
# old run GIF for comparison (live json)
oj = json.load(open(KB + 'kb_run.json')); oim = Image.open(KB + 'kb_run.png').convert('RGBA')
old = [(oim.crop((f['x'], f['y'], f['x'] + 512, f['y'] + 512)), f['duration_ms']) for f in oj['frames']]
gif(OUT + 'preview_run_OLD.gif', old * 3)
# contact: old run / new run / run_start / run_stop
try: F = ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 18)
except Exception: F = ImageFont.load_default()
rows = [('run CU (v3)', [f for f, _ in old]), ('run MOI (v4)', [f for f, _ in run]), ('run_start v4', [f for f, _ in rs]), ('run_stop v4', [f for f, _ in rp])]
cw, ch = 260, 330
cols = max(len(r[1]) for r in rows)
cs = Image.new('RGBA', (150 + cols * cw, len(rows) * (ch + 30)), (236, 236, 240, 255)); d = ImageDraw.Draw(cs)
for r, (lab, frs) in enumerate(rows):
    y = r * (ch + 30) + 24
    d.text((8, y + ch // 2), lab, fill=(20, 20, 20), font=F)
    for i, f in enumerate(frs):
        x = 150 + i * cw
        cell = Image.new('RGBA', (cw - 6, ch), BG); cell.alpha_composite(f.crop((110, 150, 110 + cw - 6, 150 + ch)))
        cs.alpha_composite(cell, (x, y))
        d.line([(x, y + 476 - 150), (x + cw - 6, y + 476 - 150)], fill=(220, 0, 0), width=1)
        d.line([(x, y + 476 - 150 - 306), (x + cw - 6, y + 476 - 150 - 306)], fill=(0, 120, 220), width=1)
        d.text((x + 4, y - 20), str(i), fill=(60, 60, 60), font=F)
cs.convert('RGB').save(OUT + 'contact_run_old_vs_new.png')
# scale check: idle N, new R1, down, up, run_start lean, run_stop brake
sel = [('idle N', N), ('R1 contact', RUN[0]), ('down', RUN[1]), ('up', RUN[3]), ('start lean', TR[1]), ('stop brake', TR[5])]
sk = Image.new('RGBA', (len(sel) * 300, 400), (236, 236, 240, 255)); d = ImageDraw.Draw(sk)
for i, (lab, f) in enumerate(sel):
    cell = Image.new('RGBA', (290, 360), BG); cell.alpha_composite(f.crop((100, 130, 390, 490))); sk.alpha_composite(cell, (i * 300, 36))
    d.text((i * 300 + 6, 8), lab, fill=(20, 20, 20), font=F)
d.line([(0, 36 + 346), (sk.width, 36 + 346)], fill=(220, 0, 0), width=1)
d.line([(0, 36 + 346 - 306), (sk.width, 36 + 346 - 306)], fill=(0, 120, 220), width=1)
d.line([(0, 36 + 323 - 130), (sk.width, 36 + 323 - 130)], fill=(0, 160, 80), width=1)
sk.convert('RGB').save(OUT + 'scale_check_idle_vs_run.png')
