"""Forest walk art into the game (2026-12-03): approved art from Docs/UI/forest-slot + Docs/UI/icons-v2 is copied to
Assets/SlotFive/Resources/SlotFive/Forest/ (loaded at runtime by SlotFiveGame.Forest.cs). The reel symbols "Quái" and
"Chỉ số" have no art yet: placeholders are composed here (monster portrait / the three stat icons on a tile).
    python3 -I tools/slotfive_ui/forest_art.py"""
from pathlib import Path
from PIL import Image, ImageDraw
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/SlotFive/Resources/SlotFive/Forest'; OUT.mkdir(parents=True, exist_ok=True)
D = ROOT / 'Docs/UI'
Image.open(D / 'forest-slot/generated/forest_side_loop.png').convert('RGB').save(OUT / 'T_SF_ForestLoop.png')
stat = {'Exp': 'Exp', 'CuongLuc': 'Strength', 'ThanPhap': 'Agility', 'TheLuc': 'Vitality'}
for src, dst in stat.items():
    Image.open(D / f'icons-v2/keep_stat/{src}.png').convert('RGBA').resize((256, 256), Image.LANCZOS).save(OUT / f'T_SF_Forest_{dst}.png')
for n in ['WoodClosed', 'SilverClosed', 'GoldClosed', 'WoodOpen', 'SilverOpen', 'GoldOpen']:
    Image.open(D / f'forest-slot/cut_chest/{n}.png').convert('RGBA').resize((256, 256), Image.LANCZOS).save(OUT / f'T_SF_Chest_{n}.png')
def tile(fill, edge):
    t = Image.new('RGBA', (256, 256)); d = ImageDraw.Draw(t)
    d.rounded_rectangle((6, 6, 249, 249), 46, fill=(40, 16, 30, 255))
    d.rounded_rectangle((14, 14, 241, 241), 40, fill=edge)
    d.rounded_rectangle((26, 26, 229, 229), 32, fill=fill)
    d.ellipse((40, 34, 120, 70), fill=(255, 255, 255, 70))
    return t
# placeholder "Quái": Thorn Wolf portrait on a crimson tile
q = tile((150, 30, 50, 255), (230, 80, 90, 255))
wolf = Image.open(ROOT / 'Assets/SlotFive/Art/Monsters/Map01/T_SF_Mon_ThornWolf.png').convert('RGBA')
wolf = wolf.crop(wolf.getbbox()); wolf.thumbnail((190, 190), Image.LANCZOS)
# 2026-12-04 (art lead: "icon quái quay ra với quái gặp đang k khớp", then "icon quái đồng bộ với các icon khác, thu nhỏ
# quái trong icon"): the tile is the stat-icon tile with its symbol removed (ChatGPT edit of CuongLuc ->
# Docs/UI/icons-v2/generated/monster_tile_empty.png). Stopped reel = this empty tile + the met monster's portrait on top
# (SlotFiveGame.Forest.cs); spinning reel = the tile + a small dark mystery silhouette with "?".
t = Image.open(D / 'icons-v2/generated/monster_tile_empty.png').convert('RGBA')
t = t.crop(t.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()).resize((256, 256), Image.LANCZOS)
t.save(OUT / 'T_SF_Forest_MonsterTile.png')
wolf.thumbnail((150, 150), Image.LANCZOS)
sil = Image.new('RGBA', wolf.size, (60, 6, 20, 0)); sil.putalpha(wolf.getchannel('A').point(lambda v: 210 if v > 40 else 0))
q2 = t.copy(); q2.alpha_composite(sil, ((256 - wolf.width) // 2, (256 - wolf.height) // 2 + 4))
from PIL import ImageFont
f = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 84)
ImageDraw.Draw(q2).text((128, 132), '?', font=f, fill=(255, 222, 130, 255), anchor='mm', stroke_width=6, stroke_fill=(70, 8, 20, 255))
q2.save(OUT / 'T_SF_Forest_Monster.png')
# placeholder "Chỉ số": the three stat icons on a violet tile
s = tile((70, 40, 130, 255), (160, 110, 230, 255))
for i, n in enumerate(['CuongLuc', 'ThanPhap', 'TheLuc']):
    ic = Image.open(D / f'icons-v2/keep_stat/{n}.png').convert('RGBA').resize((104, 104), Image.LANCZOS)
    s.alpha_composite(ic, [(24, 40), (128, 40), (76, 124)][i])
s.save(OUT / 'T_SF_Forest_Stat.png')
print(sorted(p.name for p in OUT.glob('*.png')))
# 2026-12-04: slot frame v2 (art lead approved Docs/UI/forest-slot/generated/slot_frame_v1.png), cropped to its alpha box
fr = Image.open(D / 'forest-slot/generated/slot_frame_v1.png').convert('RGBA')
fr = fr.crop(fr.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox())
fr.resize((960, round(fr.height * 960 / fr.width)), Image.LANCZOS).save(OUT / 'T_SF_SlotFrame.png')
print('slot frame', fr.size)
