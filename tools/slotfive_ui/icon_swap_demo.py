"""Gameplay comparison: swap the board icons of a game screenshot for the new icon set.
python3 -I tools/slotfive_ui/icon_swap_demo.py <shot.png> <new_icon_dir> <out.jpg>
Grid of Docs/UI/match3-settings/shots/v3_hud.png (1080x1920): cell (0,0) at (122,162), pitch 121.5, icon 108 px.
Each cell is classified by the nearest old T_SF_IconSq_* tile colour (border ring average)."""
import sys
from PIL import Image, ImageStat
shot, new_dir, out = sys.argv[1:4]
SPECIAL = {(2, 3): 'power', (4, 0): 'power', (5, 5): 'nova', (1, 2): 'nova'}   # demo cells shown as Power / Nova on both sides
X0, Y0, P, S = 122, 162, 121.5, 108
ks = ['Volt', 'Blade', 'Heal', 'Shield', 'Lucky', 'Mana']
def ring_mean(img):
    img = img.convert('RGB').resize((S, S)); m = Image.new('L', (S, S), 0)
    m.paste(255, (8, 8, S - 8, S - 8)); m.paste(0, (30, 30, S - 30, S - 30))
    return ImageStat.Stat(img, m).mean
ref = {k: ring_mean(Image.open(f'Assets/SlotFive/Art/UISheet/T_SF_IconSq_{k}.png').convert('RGBA')) for k in ks}
new = {k: Image.open(f'{new_dir}/{k}.png').convert('RGBA').resize((S + 4, S + 4), Image.LANCZOS) for k in ks}
im = Image.open(shot).convert('RGBA'); res = im.copy()
for r in range(7):
    for c in range(7):
        x, y = round(X0 + c * P), round(Y0 + r * P)
        mc = ring_mean(im.crop((x, y, x + S, y + S)))
        k = min(ks, key=lambda k: sum((a - b) ** 2 for a, b in zip(mc, ref[k])))
        sp = SPECIAL.get((r, c))
        if sp:
            oldp = f'Assets/SlotFive/Art/Icons/Special/T_SF_Icon{sp.capitalize()}_{k}.png'
            im.alpha_composite(Image.open(oldp).convert('RGBA').resize((S + 4, S + 4), Image.LANCZOS), (x - 2, y - 2))
            res.alpha_composite(Image.open(f'{new_dir}_{sp}/{k}.png').convert('RGBA').resize((S + 4, S + 4), Image.LANCZOS), (x - 2, y - 2))
        else:
            res.alpha_composite(new[k], (x - 2, y - 2))
side = Image.new('RGB', (2 * 1080 + 40, 1920), (20, 10, 30)); side.paste(im.convert('RGB'), (0, 0)); side.paste(res.convert('RGB'), (1120, 0))
side.resize((side.width // 2, 960)).save(out, quality=92)
res.convert('RGB').save(out.replace('.jpg', '_new_full.jpg'), quality=92)
