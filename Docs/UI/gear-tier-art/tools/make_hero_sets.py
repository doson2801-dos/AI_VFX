"""Bang so sanh 3 bo trang bi (phuong an B: ao doi kieu) x 2 pham (Tim, Hoang Kim) + icon Ao / Mu / Giay / Kiem cua moi bo.
Chay tu goc AI_VFX: I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I Docs/UI/gear-tier-art/tools/make_hero_sets.py"""
import sys
sys.path.insert(0, 'Docs/UI/meta-tabs-art/tools')
import make_mockups as mm
from PIL import Image, ImageDraw

D = 'Docs/UI/gear-tier-art/'
A, G, M = D + 'assets/', D + 'generated/', D + 'mockup/'
FRAME = ['T_SF_Slot_R3_Purple.png', None]
RCOL = {3: (213, 140, 255), 4: (255, 213, 74)}
# bo -> (ten, mo ta ngan, file anh nhan vat theo pham, art index: Ao, Mu, Giay, Kiem R3, Kiem R4)
SETS = [('Võ Sĩ Đạo', 'samurai|giáp vai + giáp ngực|bốt giáp · không vẽ mũ', {3: G + 'hero_armor_R3.png', 4: G + 'hero_armor_R4.png'}, dict(Armor=1, Hat=0, Boots=2, W3=1, W4=0)),
        ('Lãng Khách', 'ronin|haori dài, dép tabi|nón trên ảnh: BỎ (QĐ 3)', {3: G + 'hero_set_ronin_R3.png', 4: G + 'hero_set_ronin_R4.png'}, dict(Armor=2, Hat=1, Boots=1, W3=2, W4=1)),
        ('Ẩn Ảnh', 'shinobi|áo ngắn + khăn choàng|băng trán vẽ kèm áo', {3: G + 'hero_set_shinobi_R3.png', 4: G + 'hero_set_shinobi_R4.png'}, dict(Armor=0, Hat=2, Boots=0, W3=0, W4=2))]

def cl(im):
    im = im.convert('RGBA'); a = im.getchannel('A'); h = a.histogram()
    if sum(h[:12]) < 0.05 * im.width * im.height:
        im.putalpha(a.point(lambda v: 0 if v <= 218 else (255 if v >= 244 else round((v - 218) * 255 / 26))))
    # khong glow (art lead 2026-12-05): bo pixel ban trong xa phan dac
    sys.path.insert(0, D + 'tools'); import make_hero_tiers as ht
    return ht.dehalo(im, min_area=400)

def fitH(im, h):
    im = im.crop(im.getchannel('A').point(lambda v: 255 if v > 30 else 0).getbbox())
    return im.resize((round(im.width * h / im.height), h), Image.LANCZOS)

def slot(c, x, y, s, path, r):
    fr = Image.open(mm.A + 'T_SF_Slot_R3_Purple.png' if r == 3 else A + 'T_SF_Slot_R4_Gold.png').convert('RGBA').resize((s, s), Image.LANCZOS)
    c.alpha_composite(fr, (x, y))
    ic = Image.open(path).convert('RGBA').resize((round(s * 0.8), round(s * 0.8)), Image.LANCZOS)
    c.alpha_composite(ic, (x + round(s * 0.1), y + round(s * 0.08)))

HH, IS = 380, 78          # cao nhan vat, co o icon
CW = 300 + IS + 20         # rong 1 cot pham
out = Image.new('RGBA', (200 + 2 * CW + 30, 60 + 3 * (HH + 30)), (30, 12, 46, 255))
d = ImageDraw.Draw(out)
for i, r in enumerate((3, 4)):
    d.text((200 + i * CW + CW / 2, 26), 'Tím' if r == 3 else 'Hoàng Kim', font=mm.font(12), fill=RCOL[r], anchor='mm')
for j, (name, desc, heroes, art) in enumerate(SETS):
    y0 = 56 + j * (HH + 30)
    d.rounded_rectangle((8, y0 - 6, out.width - 8, y0 + HH + 12), radius=14, outline=(120, 90, 160), width=2)
    d.text((100, y0 + HH / 2 - 16), name, font=mm.font(13), fill=(255, 222, 120), anchor='mm')
    d.text((100, y0 + HH / 2 + 14), f'art {art["Armor"]} Áo · {art["Hat"]} Mũ · {art["Boots"]} Giày', font=mm.font(6, False), fill=(205, 186, 232), anchor='mm')
    for line, s in enumerate(desc.split('|')):
        d.text((100, y0 + HH / 2 + 40 + line * 18), s, font=mm.font(6, False), fill=(205, 186, 232), anchor='mm')
    for i, r in enumerate((3, 4)):
        x0 = 200 + i * CW
        h = fitH(cl(Image.open(heroes[r])), HH)
        out.alpha_composite(h, (x0 + (300 - h.width) // 2, y0 + 4))
        icons = [A + f'T_SF_Gear_Armor_R{r}_{art["Armor"]}.png', A + f'T_SF_Gear_Hat_R{r}_{art["Hat"]}.png',
                 A + f'T_SF_Gear_Boots_R{r}_{art["Boots"]}.png', A + f'T_SF_Gear_Weapon_R{r}_{art["W%d" % r]}.png']
        for k, p in enumerate(icons):
            slot(out, x0 + 300, y0 + 8 + k * (IS + 14), IS, p, r)
out.save(M + 'hero_sets_ABC.png'); print('ok', out.size)
