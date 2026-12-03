import sys, json; sys.path.insert(0, '.')
from cutlib import *
OUT = 'I:/Slot_battle/Game_AI/AI_VFX/Docs/UI/kimono-b-run-v4/'
KB = 'I:/Slot_battle/Game_AI/AI_VFX/Assets/SlotFive/Art/Characters/KimonoB/'
def frame0(clip, i=0):
    j = json.load(open(KB + f'kb_{clip}.json')); im = Image.open(KB + f'kb_{clip}.png').convert('RGBA')
    f = j['frames'][i]; return im.crop((f['x'], f['y'], f['x'] + 512, f['y'] + 512))
N = frame0('idle')
na = np.asarray(N).astype(float); TX = sash_x(na[..., :3], na[..., 3] / 255)[0]
HW = hair_w(na[..., :3], na[..., 3] / 255)
A = load('sheet_run_a.png', 4); B = load('sheet_run_b.png', 4)
S = load('sheet_start.png', 4); P = load('sheet_stop.png', 4)
def stand_sc(cells, i):
    c, a, g = cells[i]; ys = np.where(a > 0.5)[0]; return 306 / ((g if g is not None else ys.max()) - ys.min())
sc_run = HW / np.median([hair_w(c, a) for c, a, g in A + B])
sc_s, sc_p = stand_sc(S, 0), stand_sc(P, 3)
print('scales run %.4f start %.4f stop %.4f' % (sc_run, sc_s, sc_p))
print('hair_w after scale: run', [round(hair_w(c, a) * sc_run) for c, a, g in A], 'start', [round(hair_w(c, a) * sc_s) for c, a, g in S], 'stop', [round(hair_w(c, a) * sc_p) for c, a, g in P], 'idle', HW)
cl = lambda f: clean_hair_pockets(f)[0]
RUN = [cl(place(c, a, g, sc_run, TX)) for c, a, g in A + B]
R1 = RUN[0]
ST = [cl(place(c, a, g, sc_s, TX)) for c, a, g in S]
SP = [cl(place(c, a, g, sc_p, TX)) for c, a, g in P]
for i, f in enumerate(ST + SP): f.save(f'cut_tr_{i}.png')
for i, f in enumerate(RUN): f.save(f'cut_run_{i}.png')
