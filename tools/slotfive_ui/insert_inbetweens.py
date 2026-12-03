"""Rebuild the Kimono B sheets (kb_<anim>.png + json) with the hand-drawn in-between / redrawn frames.

Run from the project root (AI_Anim venv python, -I):  python -I tools/slotfive_ui/insert_inbetweens.py
Re-runnable: the source is always the backup of the original sheets in Docs/UI/kimono-b-inbetween/backup/ (made on
the first run from Assets/SlotFive/Art/Characters/KimonoB/). An in-between listed in PLAN is inserted after frame
`after` when Docs/UI/kimono-b-inbetween/frames/<id>.png exists (missing / dropped ones are skipped). Its duration
`ms` is taken from the frame before it (default) or from a later hold frame (`take_from`), so every clip keeps its
total length and the hit / take-off frames keep their start times. Writes `markers` [{name, ms}] into the json
(start times of the key frames; the importer copies them into SpriteAnimSet, SlotFiveHeroSpine reads them).
"""
import json, shutil
from pathlib import Path
from PIL import Image

ART = Path('Assets/SlotFive/Art/Characters/KimonoB')
ROOT = Path('Docs/UI/kimono-b-inbetween')
BK, FR = ROOT / 'backup', ROOT / 'frames'

# after = original frame index; take_from = original frame index whose duration pays for the new frame
PLAN = {
    'attack': [
        dict(id='att_0_1', after=0, ms=40, take_from=0),   # f0 83 -> 43 + 40: sabre lifted upright (wind-up)
        dict(id='att_2_3', after=2, ms=41, take_from=2),   # f2 83 -> 42 + 41: swing coming down; f3 still at 233
        dict(id='att_4_5', after=4, ms=50, take_from=4),   # f4 100 -> 50 + 50: rising out of the lunge
    ],
    'skill': [
        dict(id='sk_1_2', after=1, ms=70, take_from=1),    # f1 200 -> 130 + 70: push-off; f2 still at 283
        dict(id='sk_3_4', after=3, ms=73, take_from=3),    # f3 183 -> 110 + 73: blade vertical; f4 still at 566
        dict(id='sk_4_5', after=4, ms=33, take_from=6),    # f4 is 33 ms: pays from the f6 300 ms hold
        dict(id='sk_6_7', after=6, ms=90, take_from=6),    # f6 hold 300 -> 177 (after both): rising out of the lunge
    ],
    # run loops (f6 == f0, the R1 pose): split the 83 ms stride frames; R1 frames untouched
    'run': [
        dict(id='run_1_2', after=1, ms=41, take_from=1),
        dict(id='run_2_3', after=2, ms=41, take_from=2),
        dict(id='run_3_4', after=3, ms=41, take_from=3),
    ],
    'run_start': [dict(id='rs_0_1', after=0, ms=41, take_from=0)],    # N 83 -> 42 + 41
    'run_stop': [dict(id='rsp_0_1', after=0, ms=41, take_from=0)],   # R1 83 -> 42 + 41
    'hit': [
        dict(id='hit_0_1', after=0, ms=41, take_from=0),   # N 83 -> 42 + 41: knock-back starts
        dict(id='hit_1_2', after=1, ms=83, take_from=1),   # 167 -> 84 + 83; recover frame still at 250
    ],
    'die': [dict(id='die_1_2', after=1, ms=62, take_from=1)],   # (die_2_3 / die_3_4: old backward fall, unused)
    # idle loops (f4 == f0, the N pose): one in-between per gap, f3 -> f4 is the loop seam. ms / take_from only
    # book-keep the insert: EVEN re-times the whole clip afterwards.
    'idle': [
        dict(id='idle_0_1', after=0, ms=16, take_from=1),
        dict(id='idle_1_2', after=1, ms=16, take_from=1),
        dict(id='idle_2_3', after=2, ms=16, take_from=2),
        dict(id='idle_3_4', after=3, ms=16, take_from=3),
    ],
}
# original frame index -> redrawn frame id (frames/<id>.png); the original stays in backup/
REPLACE = {'skill': {4: 'sk_fix_4'}}
# anim -> (last original frame kept, its new duration, [(new frame id, ms), ...]): every original frame after it is
# dropped (kept in backup/) and these frames follow. die (user 2026-12-02: "sau khi quỳ xuống thì ngã úp mặt
# xuống"): kneel, then slump forward (slow), topple (fast), slam down face-down, lie still (held, last frame).
TAIL = {'die': (2, 125, [('dief_1', 167), ('dief_2', 83), ('dief_3', 125), ('dief_4', 542)])}
# anims re-timed evenly after the inserts (same total; frame 0 takes the rounding rest). idle (2026-12-02 "anim idle
# cần mượt hơn"): 9 frames -> f0 112 + 8 x 111 = 1000 ms; the loop replays frames 1..8 (f0 == f8) = 888 ms.
EVEN = {'idle'}
COLS = 8   # 8 x 512 = 4096 px per row
# 2026-12-03: run / run_start / run_stop are the art-lead approved v4 set (Docs/UI/kimono-b-run-v4/, 8-pose cycle,
# upright body, drawn bob). backup/ still holds the OLD 10-frame crouched run; rebuilding from it would overwrite v4
# in Assets. The v4 sheets are final (no in-betweens to add), so this tool leaves them alone. PLAN entries kept as record.
SKIP_RUN = {a: 'v4 run set from Docs/UI/kimono-b-run-v4/ is final; backup/ holds the old run'
            for a in ('run', 'run_start', 'run_stop')}
# markers by ORIGINAL frame index (start time of that frame in the new clip)
MARKERS = {
    'attack': {'hit': 3, 'follow': 4, 'recover': 5},
    'skill': {'crouch': 1, 'takeoff': 2, 'apex': 3, 'hit': 4, 'land': 5, 'rise': 7},
    'hit': {'recover': 2},
    'die': {'kneel': 2, 'lean': 'dief_1', 'fall': 'dief_2', 'down': 'dief_3', 'rest': 'dief_4'},
}


def build(anim):
    src_png, src_json = BK / f'kb_{anim}.png', BK / f'kb_{anim}.json'
    if not src_png.exists():
        BK.mkdir(parents=True, exist_ok=True)
        shutil.copy2(ART / f'kb_{anim}.png', src_png)
        shutil.copy2(ART / f'kb_{anim}.json', src_json)
    sheet = Image.open(src_png).convert('RGBA')
    j = json.loads(src_json.read_text(encoding='utf-8'))
    old = j['frames']
    frames = [dict(img=sheet.crop((f['x'], f['y'], f['x'] + f['w'], f['y'] + f['h'])), ms=f['duration_ms'], orig=i,
                   name=f'f{i}') for i, f in enumerate(old)]
    used = []
    for orig, rid in REPLACE.get(anim, {}).items():
        p = FR / f'{rid}.png'
        if p.exists():
            f = next(f for f in frames if f['orig'] == orig)
            f['img'], f['name'] = Image.open(p).convert('RGBA'), rid
            used.append(rid)
    if anim in TAIL and all((FR / f'{fid}.png').exists() for fid, _ in TAIL[anim][2]):
        keep, ms, new = TAIL[anim]
        frames = [f for f in frames if f['orig'] <= keep]
        frames[-1]['ms'] = ms
        frames += [dict(img=Image.open(FR / f'{fid}.png').convert('RGBA'), ms=fms, orig=None, name=fid) for fid, fms in new]
        used += [fid for fid, _ in new]
    for ins in sorted(PLAN[anim], key=lambda d: -d['after']):
        p = FR / f"{ins['id']}.png"
        if not p.exists():
            continue
        payer = next(f for f in frames if f['orig'] == ins['take_from'])
        assert payer['ms'] - ins['ms'] >= 16, ins
        payer['ms'] -= ins['ms']
        k = next(n for n, f in enumerate(frames) if f['orig'] == ins['after'])
        frames.insert(k + 1, dict(img=Image.open(p).convert('RGBA'), ms=ins['ms'], orig=None, name=ins['id']))
        used.append(ins['id'])
    if anim in EVEN and used:
        total = sum(f['duration_ms'] for f in old)
        d = total // len(frames)
        for f in frames:
            f['ms'] = d
        frames[0]['ms'] = total - d * (len(frames) - 1)
    if not used:   # nothing to add / replace: the original sheet as is
        shutil.copy2(src_png, ART / f'kb_{anim}.png')
        shutil.copy2(src_json, ART / f'kb_{anim}.json')
        print(anim, 'unchanged (original)')
        return
    fs = j['frame_size'][0]
    # Rows of at most COLS frames: the importer caps textures at 4096, a longer single row would be scaled down.
    cols = min(COLS, len(frames))
    rows = (len(frames) + cols - 1) // cols
    out = Image.new('RGBA', (fs * cols, fs * rows), (0, 0, 0, 0))
    jf, t, starts = [], 0, {}
    for n, f in enumerate(frames):
        x, y = fs * (n % cols), fs * (n // cols)
        out.paste(f['img'], (x, y))
        jf.append(dict(x=x, y=y, w=fs, h=fs, duration_ms=f['ms'], name=f['name']))
        if f['orig'] is not None:
            starts[f['orig']] = t   # (a redrawn frame keeps its orig index)
        starts[f['name']] = t
        t += f['ms']
    assert t == sum(f['duration_ms'] for f in old), (anim, t)
    j['frames'] = jf
    j['markers'] = [dict(name=k, ms=starts[v]) for k, v in MARKERS.get(anim, {}).items()]   # list: Unity JsonUtility
    j['inbetweens'] = sorted(used)
    out.save(ART / f'kb_{anim}.png')
    (ART / f'kb_{anim}.json').write_text(json.dumps(j, indent=1), encoding='utf-8')
    print(anim, len(old), '->', len(frames), 'frames, total', t, 'ms, markers', j['markers'],
          '| durations', [f['ms'] for f in frames])


if __name__ == '__main__':
    for a in PLAN:
        if a == 'idle':   # 2026-12-02: idle is built by make_idle_breath.py (breath warp + blink of f0); entry kept as record
            print('idle skipped (tools/slotfive_ui/make_idle_breath.py owns kb_idle.*)')
            continue
        if a in SKIP_RUN:
            print(a, 'skipped (', SKIP_RUN[a], ')')
            continue
        build(a)
