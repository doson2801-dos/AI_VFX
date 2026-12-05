"""v3: dau vao ve lai cac frame loi (art lead duyet 2026-12-06). Chi doc Docs/UI/kimono-b-layers/prototype/layers (B1), chi ghi sets_anim/.
  prep  -> sets_anim/input_v3/: frame don 1024 (body B1 x2 + cham xanh tai hand_px) va strip 2x2 An Anh (body B1 + cham xanh)
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw
D = 'Docs/UI/gear-tier-art/'
W = D + 'sets_anim/'
B1 = 'Docs/UI/kimono-b-layers/prototype/layers/attack/'
sys.path.insert(0, D + 'tools'); sys.path.insert(0, 'Docs/UI/meta-tabs-art/tools')
import make_hero_tiers as ht
import make_set_anim as ms
os.makedirs(W + 'input_v3', exist_ok=True); os.makedirs(W + 'redraw', exist_ok=True)

def body(i):
    p = B1 + f'body_{i:02d}_{ms.ATK[i]["name"]}.png'
    return Image.open(p).convert('RGBA') if os.path.exists(p) else ht.strip_sword(*ht.frame('attack', i))[0]

def hand(i):
    r = ht.rows[('attack', i)]
    return json.loads(r['hand_px'] if r['hand_px'] not in ('', 'None') else r['anchor_px'])

def dot(im, i, scale=1, off=(0, 0)):
    x, y = hand(i); d = ImageDraw.Draw(im); r = 4 * scale
    d.ellipse((off[0] + x * scale - r, off[1] + y * scale - r, off[0] + x * scale + r, off[1] + y * scale + r), fill=(0, 255, 0, 255))

SINGLE = [('samurai', 2), ('samurai', 4), ('ronin', 2)]

def prep():
    for s, i in SINGLE:
        im = body(i).resize((1024, 1024), Image.LANCZOS); dot(im, i, 2); im.save(W + f'input_v3/{s}_attack_{i:02d}.png')
    for g, idxs in enumerate(ms.GROUPS):
        sh = Image.new('RGBA', (1024, 1024))
        for k, i in enumerate(idxs):
            sh.alpha_composite(body(i), ((k % 2) * 512, (k // 2) * 512)); dot(sh, i, 1, ((k % 2) * 512, (k // 2) * 512))
        sh.save(W + f'input_v3/shinobi_G{g}.png')
    print('prep v3 ok')

def clean_dot(a):
    """xoa cham xanh con sot (xanh la thuan)."""
    m = (a[..., 1] > 180) & (a[..., 0] < 90) & (a[..., 2] < 90) & (a[..., 3] > 0)
    a[m] = 0; return a

if __name__ == '__main__':
    prep()
