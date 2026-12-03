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
q.alpha_composite(wolf, ((256 - wolf.width) // 2, (256 - wolf.height) // 2 + 6)); q.save(OUT / 'T_SF_Forest_Monster.png')
# placeholder "Chỉ số": the three stat icons on a violet tile
s = tile((70, 40, 130, 255), (160, 110, 230, 255))
for i, n in enumerate(['CuongLuc', 'ThanPhap', 'TheLuc']):
    ic = Image.open(D / f'icons-v2/keep_stat/{n}.png').convert('RGBA').resize((104, 104), Image.LANCZOS)
    s.alpha_composite(ic, [(24, 40), (128, 40), (76, 124)][i])
s.save(OUT / 'T_SF_Forest_Stat.png')
print(sorted(p.name for p in OUT.glob('*.png')))
