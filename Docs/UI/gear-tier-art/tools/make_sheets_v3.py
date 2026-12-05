"""Ghep frame v3 thanh sprite sheet dinh dang kb_* (o 512, MOT hang, goc chan 236,476, json frame + duration_ms).
Chay tu goc AI_VFX: I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I Docs/UI/gear-tier-art/tools/make_sheets_v3.py
Vao : sets_anim/frames_v3/<bo>_{idle_NN,attack_NN}.png (fix_set_jitter.py, SETS_VER=v3)
Ra  : sets_anim/sheets_v3/<bo>/kb_{idle,attack}.png/.json        than KHONG kiem (ghep lop kiem runtime)
      sets_anim/sheets_v3/<bo>/kb_{idle,attack}_sword.png/.json  co kiem pham Tim (xem truoc)
      sets_anim/sheets_v3/<bo>/kb_{idle,attack}_fingers.png      lop ngon tay (de len chuoi kiem), cung o voi sheet than
      sets_anim/sheets_v3/overview.png
Frame giong het nhau dung chung 1 o (nhu kb_idle goc: rect trong json co the lap).
"""
import copy, hashlib, json, os, sys
import numpy as np, cv2
from PIL import Image, ImageDraw
D = 'Docs/UI/gear-tier-art/'
W = D + 'sets_anim/'
SRC = 'Assets/SlotFive/Art/Characters/KimonoB/'
sys.path.insert(0, D + 'tools'); sys.path.insert(0, 'Docs/UI/meta-tabs-art/tools')
import make_hero_tiers as ht
import make_set_anim as ms
import make_mockups as mm
VER = sys.argv[1] if len(sys.argv) > 1 else 'v3'   # vd: make_sheets_v3.py v4 -> frames_v4 -> sheets_v4
OUT = W + f'sheets_{VER}/'

def sword_and_fingers(fr, anim, i, art):
    row = ht.rows[(anim, i)]; anchor = json.loads(row['anchor_px'])
    sw = ht.dehalo(Image.open(D + f'assets/weapon_layer/T_SF_Weapon_R3_{art}.png').convert('RGBA'))
    sword = ht.place(sw, ht.WPIV, anchor, float(row['angle_deg']), float(row['scale']), row['mirror'] == 'True')
    a = np.array(fr); H = cv2.cvtColor(np.ascontiguousarray(a[..., :3]), cv2.COLOR_RGB2HSV)
    yy, xx = np.mgrid[:512, :512]
    near = (xx - anchor[0]) ** 2 + (yy - anchor[1]) ** 2 < 22 ** 2
    core = ((xx - anchor[0]) ** 2 + (yy - anchor[1]) ** 2 < 13 ** 2) & (a[..., 3] > 128)
    fm = cv2.dilate(((ht.skin_mask(H) & near) | core).astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    fing = np.zeros_like(a); fing[fm] = a[fm]; fing = Image.fromarray(fing)
    out = fr.copy(); out.alpha_composite(sword); out.alpha_composite(fing)
    return out, fing

def pack(frames, base_json, image_name, note):
    """frames: list (Image, json_frame_dict). Gop o trung nhau, xep 1 hang."""
    cells, keys, rects = [], {}, []
    for im, f in frames:
        h = hashlib.md5(im.tobytes()).hexdigest()
        if h not in keys:
            keys[h] = len(cells); cells.append(im)
        rects.append(keys[h])
    sheet = Image.new('RGBA', (512 * len(cells), 512))
    for k, im in enumerate(cells): sheet.alpha_composite(im, (512 * k, 0))
    j = copy.deepcopy(base_json); j['image'] = image_name; j['note'] = note; j.pop('inbetweens', None)
    j['frames'] = []
    for (im, f), k in zip(frames, rects):
        g = dict(f); g.update({'x': 512 * k, 'y': 0, 'w': 512, 'h': 512}); j['frames'].append(g)
    return sheet, j, len(cells)

def main():
    os.makedirs(OUT, exist_ok=True)
    JI = json.load(open(SRC + 'kb_idle.json')); JA = json.load(open(SRC + 'kb_attack.json'))
    ov_rows = []
    for sname, (title, art) in ms.SETS.items():
        od = OUT + sname + '/'; os.makedirs(od, exist_ok=True)
        info = []
        for anim, J in (('idle', JI), ('attack', JA)):
            body = [(Image.open(W + f'frames_{VER}/{sname}_{anim}_{k:02d}.png').convert('RGBA'), f) for k, f in enumerate(J['frames'])]
            sw, fg = [], []
            for k, (im, f) in enumerate(body):
                s_, f_ = sword_and_fingers(im, anim, k, art); sw.append((s_, f)); fg.append((f_, f))
            note = (f'{title} (Tim), ban xem truoc {VER}. Gia tri frame / duration_ms / markers giong kb_{anim}.json goc; '
                    f'o 512, goc chan (236, 476). Frame giong nhau dung chung o.')
            for suffix, fr, extra in (('', body, ' Than KHONG kiem: ghep lop kiem runtime theo kb_sword_anchors.json, de lop ngon tay kb_' + anim + '_fingers.png len tren.'),
                                      ('_sword', sw, f' Co kiem T_SF_Weapon_R3_{art} dat theo neo (chi de xem truoc).')):
                sheet, j, n = pack(fr, J, f'{anim}{suffix}.png', note + extra)
                sheet.save(od + f'kb_{anim}{suffix}.png'); json.dump(j, open(od + f'kb_{anim}{suffix}.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
                info.append((anim + suffix, len(fr), n))
            # ngon tay: cung cach xep o voi sheet than
            sheet_b, jb, _ = pack(body, J, 'x', '')
            order = {}
            for (im, f), g in zip(fg, jb['frames']): order.setdefault(g['x'] // 512, im)
            fs = Image.new('RGBA', sheet_b.size)
            for k, im in order.items(): fs.alpha_composite(im, (512 * k, 0))
            fs.save(od + f'kb_{anim}_fingers.png')
        ov_rows.append((title, sname, info))
        print(sname, info)
    # overview: moi bo 2 hang (idle o duy nhat | attack 11 frame), ban co kiem
    TH = 150; cols = 11
    ov = Image.new('RGBA', (140 + cols * 124, 40 + len(ov_rows) * 2 * (TH + 10)), (30, 12, 46, 255)); d = ImageDraw.Draw(ov)
    d.text((10, 20), f'sheets_{VER}: mỗi bộ 2 hàng — idle (ô duy nhất) / attack (11 frame), bản có kiếm Tím', font=mm.font(7), fill=(255, 222, 120), anchor='lm')
    y = 40
    for title, sname, info in ov_rows:
        for anim in ('idle', 'attack'):
            sh = Image.open(OUT + f'{sname}/kb_{anim}_sword.png'); n = sh.width // 512
            d.text((10, y + TH / 2), f'{title}\n{anim} ({n} ô)', font=mm.font(6), fill='white', anchor='lm')
            for k in range(min(n, cols)):
                c = Image.new('RGBA', (512, 512), (46, 30, 62, 255)); c.alpha_composite(sh.crop((512 * k, 0, 512 * k + 512, 512)))
                ov.alpha_composite(c.crop((40, 60, 472, 500)).resize((120, TH), Image.LANCZOS), (140 + k * 124, y))
            y += TH + 10
    ov.save(OUT + 'overview.png'); print('overview ok')

if __name__ == '__main__':
    main()
