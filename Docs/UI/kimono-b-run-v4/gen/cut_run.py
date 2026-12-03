import sys, numpy as np
sys.path.insert(0, '.')
from cutlib import *
idle = Image.open('I:/Slot_battle/Game_AI/AI_VFX/Assets/SlotFive/Art/Characters/KimonoB/kb_idle.png').convert('RGBA').crop((0, 0, 512, 512))
ia = np.asarray(idle).astype(float); ic, ial = ia[..., :3], ia[..., 3] / 255
print('idle hair_w', hair_w(ic, ial), 'sash', sash_x(ic, ial))
A = load('sheet_run_a.png', 4); B = load('sheet_run_b.png', 4)
for nm, cells in (('a', A), ('b', B)):
    for c, a, g in cells:
        ys = np.where(a > 0.5)[0]
        print(nm, 'hair_w', hair_w(c, a), 'h', (g or ys.max()) - ys.min(), 'ground', g, 'sash', sash_x(c, a))
SC = 119 / np.median([hair_w(c, a) for c, a, g in A + B])
TX = 246
fr = [place(c, a, g, SC, TX) for c, a, g in A + B]
import pickle
for i, f in enumerate(fr): f.save(f'cut_run_{i}.png')
W = Image.new('RGBA', (8 * 256, 300), (128, 128, 128, 255))
from PIL import ImageDraw
d = ImageDraw.Draw(W)
for i, f in enumerate(fr):
    W.alpha_composite(f.crop((100, 120, 400, 500)).resize((200, 253)), (i * 256, 20))
W.convert('RGB').save('chk_run8.png')
for i in range(4):
    x = np.abs(np.asarray(fr[i]).astype(int) - np.asarray(fr[i + 4]).astype(int))[..., 3]
    print('diff a/b', i, (x > 128).sum())
for f in fr: print(f.getbbox())
