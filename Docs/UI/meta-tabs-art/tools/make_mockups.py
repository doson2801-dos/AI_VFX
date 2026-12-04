"""Mockup skin moi cho 3 man Meta (Trang bi / Nang cap / Shop), thanh tab, popup chi tiet mon, popup MetaReward.
Ve lai tung khoi theo dung toa do SlotFiveLayout (khung 540x960), xuat o 2x (1080x1920) nhu anh chup in-game.
Chay tu goc project: <venv python> -I Docs/UI/meta-tabs-art/tools/make_mockups.py"""
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance

D = 'Docs/UI/meta-tabs-art/'
A = D + 'assets/'
H = 'Assets/SlotFive/Resources/SlotFive/Home/'
FO = 'Assets/SlotFive/Resources/SlotFive/Forest/'
SHOT = 'Docs/UI/home-hud-art/ingame/'
K = 2  # 2x
FB, FR = 'C:/Windows/Fonts/arialbd.ttf', 'C:/Windows/Fonts/arial.ttf'
_c = {}

def img(path):
    if path not in _c:
        _c[path] = Image.open(path).convert('RGBA')
    return _c[path]

def a(n): return img(A + n + '.png')

# ---- mau chu tren nen toi ----
WHITE, LILAC, GOLD, CYAN = (255, 255, 255), (205, 186, 232), (255, 222, 120), (150, 230, 255)
UP, DOWN, MISS = (120, 255, 140), (255, 120, 120), (255, 150, 150)
STROKE = (26, 6, 40)
RAR_TXT = [(232, 232, 240), (110, 224, 122), (111, 180, 255), (213, 140, 255), (255, 170, 70)]  # Trang Luc Lam Tim Cam (de doc tren nen toi)
RAR_NAME = ['Trắng', 'Lục', 'Lam', 'Tím', 'Cam']
RAR_SLOT = ['R0_White', 'R1_Green', 'R2_Blue', 'R3_Purple', 'R4_Orange']
GEAR = ['Weapon', 'Hat', 'Armor', 'Boots', 'Ring', 'Jade']
GEAR_NAME = ['Vũ khí', 'Mũ', 'Áo', 'Giày', 'Nhẫn', 'Ngọc bội']

def font(sz, bold=True): return ImageFont.truetype(FB if bold else FR, round(sz * K))

def nine(im, w, h, L, T, R, B, scale):
    """9-slice. w,h: px dich (2x). scale: px dich / px texture cho phan vien."""
    W, Hh = im.size
    tw, th = max(L + R + 1, round(w / scale)), max(T + B + 1, round(h / scale))
    out = Image.new('RGBA', (tw, th), (0, 0, 0, 0))
    xs = [(0, L, 0, L), (L, W - R, L, tw - R), (W - R, W, tw - R, tw)]
    ys = [(0, T, 0, T), (T, Hh - B, T, th - B), (Hh - B, Hh, th - B, th)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if sx1 > sx0 and sy1 > sy0 and dx1 > dx0 and dy1 > dy0:
                out.alpha_composite(im.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.LANCZOS), (dx0, dy0))
    return out.resize((round(w), round(h)), Image.LANCZOS)

# 9-slice cua tung asset: (L,T,R,B) px texture, ti le vien hien thi (px 540 / px texture)
SLICE = {
    'T_SF_Panel': ((40, 40, 40, 40), 0.45),
    'T_SF_PanelInset': ((16, 16, 16, 16), 0.5),
    'T_SF_ChipWallet': ((60, 20, 60, 20), None),        # theo chieu cao
    'T_SF_TabBar': ((2, 12, 2, 4), 1.0),
    'T_SF_TabSelected': ((14, 14, 14, 10), 1.0),
    'T_SF_TagNew': ((10, 10, 10, 10), 0.75),
    'T_SF_SlotCursor': ((32, 32, 32, 32), 0.6),
}
BTN_SLICE = (44, 30, 44, 30)

def put9(c, name, r, scale=None, src=None):
    x, y, w, h = r
    (L, T, R, B), sc = SLICE.get(name, (BTN_SLICE, None))
    im = src if src is not None else a(name)
    if scale is None: scale = sc if sc is not None else h / im.height
    c.alpha_composite(nine(im, w * K, h * K, L, T, R, B, scale * K), (round(x * K), round(y * K)))

def put(c, im, r, alpha=1.0):
    x, y, w, h = r
    im = im.resize((round(w * K), round(h * K)), Image.LANCZOS)
    if alpha < 1: im.putalpha(im.getchannel('A').point(lambda v: int(v * alpha)))
    c.alpha_composite(im, (round(x * K), round(y * K)))

def text(c, xy, s, sz, fill=WHITE, anchor='la', bold=True, stroke=2, sc=STROKE):
    ImageDraw.Draw(c).text((xy[0] * K, xy[1] * K), s, font=font(sz, bold), fill=fill, anchor=anchor, stroke_width=round(stroke * K / 2), stroke_fill=sc)

def tw(s, sz, bold=True): return font(sz, bold).getlength(s) / K

def rich(c, x, y, parts, sz, anchor='l', bold=True, stroke=2):
    """parts: list of (str | ('icon', name), color). Ve tren 1 dong, tam doc y. anchor l/m/r."""
    ic = sz * 1.25
    total = sum(tw(p, sz, bold) if isinstance(p, str) else ic + 2 for p, _ in parts)
    cx = x if anchor == 'l' else (x - total / 2 if anchor == 'm' else x - total)
    for p, col in parts:
        if isinstance(p, str):
            text(c, (cx, y), p, sz, col, 'lm', bold, stroke); cx += tw(p, sz, bold)
        else:
            put(c, img(p[1]), (cx + 1, y - ic / 2, ic, ic)); cx += ic + 2

COIN, KC = ('icon', H + 'T_SF_Icon_Gold.png'), ('icon', H + 'T_SF_Icon_Diamond.png')

def button(c, r, kind, line1, line2=None, l2col=None):
    """kind: Green Gold Blue Red Disabled. line1/line2: list parts cho rich() hoac str."""
    put9(c, 'T_SF_Btn_' + kind, r)
    x, y, w, h = r
    dis = kind == 'Disabled'
    col = (222, 214, 230) if dis else WHITE
    sc = (40, 36, 48) if dis else {'Green': (20, 70, 10), 'Gold': (110, 60, 0), 'Blue': (10, 40, 100), 'Red': (100, 0, 10)}[kind]
    if isinstance(line1, str): line1 = [(line1, col)]
    if line2 is None:
        _btn_line(c, x + w / 2, y + h / 2 - 1, line1, 19 if h >= 50 else 16, sc)
    else:
        if isinstance(line2, str): line2 = [(line2, l2col or col)]
        _btn_line(c, x + w / 2, y + h * 0.36, line1, 17, sc)
        _btn_line(c, x + w / 2, y + h * 0.70, line2, 13, sc)

def _btn_line(c, x, y, parts, sz, sc):
    ic = sz * 1.25
    total = sum(tw(p, sz) if isinstance(p, str) else ic + 2 for p, _ in parts)
    cx = x - total / 2
    for p, col in parts:
        if isinstance(p, str):
            text(c, (cx, y), p, sz, col, 'lm', True, 3, sc); cx += tw(p, sz)
        else:
            put(c, img(p[1]), (cx + 1, y - ic / 2, ic, ic)); cx += ic + 2

# ---------------- khoi dung chung ----------------
def base_screen():
    return img(A + 'T_SF_BgMeta@2x.png').copy()

def header(c, title, title_r, gold=30, kc=0):
    put9(c, 'T_SF_ChipWallet', title_r, src=img(H + 'T_SF_ChipWallet.png'))
    x, y, w, h = title_r
    text(c, (x + w / 2, y + h / 2), title, 21, GOLD, 'mm', stroke=3)
    # vi: MetaWallet (376, 8, 152, 52) -> 2 chip cao 24
    for i, (ic, v, col) in enumerate([(H + 'T_SF_Icon_Gold.png', gold, GOLD), (H + 'T_SF_Icon_Diamond.png', kc, CYAN)]):
        cy = 8 + i * 28
        put9(c, 'T_SF_ChipWallet', (392, cy, 136, 24), src=img(H + 'T_SF_ChipWallet.png'))
        put(c, img(ic), (378, cy - 3, 30, 30))
        text(c, (516, cy + 12), f'{v:,}'.replace(',', '.'), 15, col, 'rm')

TABS = [((0, 112), 'TRANG BỊ', 'Equip'), ((112, 204), 'HOME', 'Home'), ((316, 112), 'NÂNG CẤP', 'Upgrade'), ((428, 112), 'SHOP', 'Shop')]

def tabbar(c, sel=1, badges=(True, False, True, True), locked=False):
    put9(c, 'T_SF_TabBar', (0, 880, 540, 80))
    for i, ((x, w), label, ic) in enumerate(TABS):
        if i > 0: put(c, a('T_SF_TabDivider'), (x - 2, 884, 4, 60))
        on = i == sel
        if on: put9(c, 'T_SF_TabSelected', (x + 3, 881, w - 6, 66))
        icon = a('T_SF_TabIcon_' + ic)
        if not on: icon = ImageEnhance.Brightness(ImageEnhance.Color(icon).enhance(0.6)).enhance(0.8)
        s = 46 if i == 1 else 38
        put(c, icon, (x + w / 2 - s / 2, 906 - s / 2 - (2 if i == 1 else 0), s, s))
        text(c, (x + w / 2, 936), label, 16, WHITE if on else (190, 172, 214), 'mm', bold=on, stroke=2)
        if badges[i]: put(c, a('T_SF_Badge'), (x + w - 28, 884, 20, 20))
    if locked:
        sh = Image.new('RGBA', (540 * K, 80 * K), (0, 0, 0, 140)); c.alpha_composite(sh, (0, 880 * K))

def dim(c, alpha=150, upto=880):
    c.alpha_composite(Image.new('RGBA', (540 * K, upto * K), (4, 0, 10, alpha)), (0, 0))

STATS = [('Cấp', '5'), ('Sinh lực', '547'), ('Nội lực', '108'), ('Tấn công', '244'), ('Phòng thủ', '0'), ('Chí mạng', '5,1%'), ('Chính xác', '0%'), ('Né tránh', '5%')]

def statcard(c, r):
    put9(c, 'T_SF_Panel', r)
    x, y, w, h = r
    for i, (k, v) in enumerate(STATS):
        cx = x + 26 + (i % 2) * 240; cy = y + 22 + (i // 2) * 28
        text(c, (cx, cy), k, 16, LILAC, 'lm', bold=False, stroke=1)
        text(c, (cx + tw(k, 16, False) + 8, cy), v, 16, WHITE, 'lm')

def slot(c, r, item=None, cursor=False, label=None, faded_icon=None):
    """item: (gear idx, rarity, lv, new)"""
    x, y, w, h = r
    if item is None:
        put(c, a('T_SF_Slot_Empty'), r)
        if faded_icon is not None:
            ic = ImageEnhance.Color(a('T_SF_Gear_' + GEAR[faded_icon])).enhance(0.0)
            put(c, ic, (x + w * 0.2, y + h * 0.12, w * 0.6, w * 0.6), 0.35)
        if label: text(c, (x + w / 2, y + h - 13), label, 12, (200, 186, 220), 'mm', stroke=2)
    else:
        g, rar, lv, new = item
        put(c, a('T_SF_Slot_' + RAR_SLOT[rar]), r)
        put(c, a('T_SF_Gear_' + GEAR[g]), (x + w * 0.16, y + w * 0.1, w * 0.68, w * 0.68))
        text(c, (x + w - 8, y + h - 12), f'Lv{lv}', 13, WHITE, 'rm', stroke=3)
        text(c, (x + 8, y + h - 12), '●' * (rar + 1), 9, RAR_TXT[rar], 'lm', stroke=2)
        if new:
            put9(c, 'T_SF_TagNew', (x - 3, y - 3, 36, 18)); text(c, (x + 15, y + 6), 'MỚI', 10, WHITE, 'mm', stroke=2, sc=(110, 0, 40))
    if cursor: put9(c, 'T_SF_SlotCursor', (x - 6, y - 6, w + 12, h + 12))

def hero_sprite():
    im = img('Assets/SlotFive/Art/Characters/KimonoB/kb_idle.png').crop((0, 0, 512, 512))
    return im.crop(im.getbbox())

# ---------------- man Trang bi ----------------
BAG = [(5, 0, 3, True), (0, 0, 4, True), (2, 1, 5, False), (4, 2, 2, False), (3, 3, 6, False), (1, 4, 8, False)]

def screen_equip(equipped_weapon=True):
    c = base_screen()
    header(c, 'TRANG BỊ', (170, 14, 200, 40))
    # hero
    put(c, a('T_SF_HeroPedestal'), (160, 300, 220, 82))
    hs = hero_sprite(); hh = 262; hw = hs.width * hh / hs.height
    put(c, hs, (270 - hw / 2 - 6, 340 - hh + 8, hw, hh))
    slots = [(24, 80), (24, 170), (24, 260), (444, 80), (444, 170), (444, 260)]
    for i, (sx, sy) in enumerate(slots):
        it = (0, 2, 4, False) if (i == 0 and equipped_weapon) else None
        slot(c, (sx, sy, 72, 72), it, label=None if it else GEAR_NAME[i], faded_icon=None if it else i)
    statcard(c, (24, 366, 492, 128))
    text(c, (28, 522), 'Túi đồ ', 18, WHITE, 'lm'); text(c, (28 + tw('Túi đồ ', 18), 522), '6 / 30', 18, GOLD, 'lm')
    button(c, (352, 500, 164, 44), 'Red', 'BÁN TRẮNG')
    put9(c, 'T_SF_PanelInset', (24, 548, 492, 328))
    grid = Image.new('RGBA', c.size, (0, 0, 0, 0))
    for k in range(20):
        r_, cc = divmod(k, 5)
        rect = (24 + 6 + cc * 98 + 2, 548 + 6 + r_ * 98, 88, 88)
        slot(grid, rect, BAG[k] if k < len(BAG) else None, cursor=(k == 0))
    clip = Image.new('L', c.size, 0); ImageDraw.Draw(clip).rectangle((24 * K, 551 * K, 516 * K, 873 * K), fill=255)
    grid.putalpha(Image.composite(grid.getchannel('A'), Image.new('L', c.size, 0), clip))
    c.alpha_composite(grid)
    tabbar(c, 0)
    return c

def detail_sheet(c, from_worn=False):
    dim(c); tabbar(c, 0, locked=True)
    ox, oy = 20, 150
    put9(c, 'T_SF_Panel', (ox, oy, 500, 640))
    rich(c, ox + 250, oy + 36, [('Kiếm Trắng Lv4  ', RAR_TXT[0]), ('●', RAR_TXT[0])], 22, 'm')
    for j, (title, ce) in enumerate([('ĐANG MẶC', None), ('MÓN NÀY', (0, 0, 4))]):
        cx = ox + 20 + j * 240
        put9(c, 'T_SF_PanelInset', (cx, oy + 70, 220, 300))
        text(c, (cx + 110, oy + 92), title, 16, GOLD, 'mm')
        if ce is None:
            slot(c, (cx + 70, oy + 116, 80, 80), None, faded_icon=0)
            text(c, (cx + 110, oy + 220), '(ô trống)', 16, LILAC, 'mm', bold=False, stroke=1)
        else:
            g, rar, lv = ce
            slot(c, (cx + 70, oy + 116, 80, 80), (g, rar, lv, False))
            text(c, (cx + 110, oy + 220), 'Kiếm Trắng Lv4', 17, RAR_TXT[rar], 'mm')
            text(c, (cx + 110, oy + 246), '● Trắng', 15, RAR_TXT[rar], 'mm', bold=False, stroke=1)
            text(c, (cx + 110, oy + 280), 'Tấn công +8', 17, WHITE, 'mm')
    put9(c, 'T_SF_PanelInset', (ox + 20, oy + 380, 460, 150))
    text(c, (ox + 40, oy + 404), 'Chênh chỉ số trận', 16, GOLD, 'lm')
    text(c, (ox + 40, oy + 436), '▲  +8 Tấn công', 17, UP, 'lm')
    text(c, (ox + 40, oy + 466), '▼  -2 Né tránh', 17, DOWN, 'lm')
    button(c, (ox + 20, oy + 548, 180, 64), 'Green', 'THÁO' if from_worn else 'MẶC')
    button(c, (ox + 210, oy + 548, 140, 64), 'Red', [('BÁN +12 ', WHITE), (COIN, None)])
    button(c, (ox + 360, oy + 548, 120, 64), 'Blue', 'ĐÓNG')
    return c

# ---------------- man Nang cap ----------------
ROWS = [('Cường lực', 10, 'T_SF_Forest_Strength', 'gốc 9 + tự phân 0 + rèn 0', '+ nhặt 1 + đồ 0', 'mỗi điểm: +1 Tấn công,', '+0,05% Chí mạng'),
        ('Thân pháp', 9, 'T_SF_Forest_Agility', 'gốc 9 + tự phân 0 + rèn 0', '+ nhặt 0 + đồ 0', 'mỗi điểm: +0,10% Né tránh,', '+0,15% Chính xác'),
        ('Thể lực', 29, 'T_SF_Forest_Vitality', 'gốc 9 + tự phân 0 + rèn 20', '+ nhặt 0 + đồ 0', 'mỗi điểm: +5 Sinh lực,', '+0,5 Phòng thủ')]

def screen_upgrade(toast=True, free=12):
    c = base_screen()
    header(c, 'NÂNG CẤP', (150, 14, 220, 40))
    put9(c, 'T_SF_Panel', (24, 64, 492, 56))
    rich(c, 46, 92, [('Điểm tự do: ', WHITE), (str(free), GOLD), ('   (+3 điểm mỗi cấp)', LILAC)], 18)
    for i, (nm, tot, ic, d1, d2, e1, e2) in enumerate(ROWS):
        y = 134 + i * 150
        put9(c, 'T_SF_Panel', (24, y, 492, 140))
        if i == 0: put9(c, 'T_SF_SlotCursor', (18, y - 6, 504, 152))
        put(c, img(FO + ic + '.png'), (36, y + 14, 64, 64))
        text(c, (112, y + 26), f'{nm} {tot}', 20, WHITE, 'lm')
        text(c, (112, y + 52), d1, 14, LILAC, 'lm', bold=False, stroke=1)
        text(c, (112, y + 72), d2, 14, LILAC, 'lm', bold=False, stroke=1)
        text(c, (112, y + 102), e1, 14, (160, 226, 255), 'lm', bold=False, stroke=1)
        text(c, (112, y + 122), e2, 14, (160, 226, 255), 'lm', bold=False, stroke=1)
        button(c, (356, y + 12, 148, 56), 'Gold' if free > 0 else 'Disabled', '+ ĐIỂM')
        tr = (356, y + 74, 148, 56)
        if i == 0: button(c, tr, 'Green', [('RÈN 50 ', WHITE), (COIN, None)], 'Cấp 0 / 20')
        elif i == 1: button(c, tr, 'Disabled', [('RÈN 75 ', (222, 214, 230)), (COIN, None)], [('Thiếu 45 ', MISS), (COIN, None)])
        else: button(c, tr, 'Disabled', 'TỐI ĐA', 'Cấp 20 / 20')
    statcard(c, (24, 590, 492, 128))
    text(c, (28, 748), 'Giá rèn = làm tròn 5 của 50 × 1,18^cấp (tối đa 20 cấp).', 14, LILAC, 'lm', bold=False, stroke=1)
    text(c, (28, 770), 'Mỗi cấp +1 điểm chỉ số.', 14, LILAC, 'lm', bold=False, stroke=1)
    if toast:
        put9(c, 'T_SF_PanelInset', (70, 820, 400, 44))
        rich(c, 270, 842, [('Thiếu 45 ', MISS), (COIN, None)], 18, 'm')
    tabbar(c, 2)
    return c

# ---------------- man Shop ----------------
def screen_shop(daily_claimed=False, gold=30, kc=80):
    c = base_screen()
    header(c, 'SHOP', (170, 14, 200, 40), gold, kc)
    put9(c, 'T_SF_Panel', (24, 70, 492, 100))
    put(c, a('T_SF_Shop_Gift'), (40, 82, 76, 76), 0.55 if daily_claimed else 1)
    text(c, (128, 106), 'Quà hằng ngày', 19, GOLD, 'lm'); text(c, (128, 134), 'Rương gỗ miễn phí', 15, LILAC, 'lm', bold=False, stroke=1)
    if daily_claimed:
        button(c, (332, 92, 148, 56), 'Disabled', 'ĐÃ NHẬN'); put(c, a('T_SF_Shop_Claimed'), (300, 84, 40, 40))
    else:
        button(c, (332, 92, 148, 56), 'Gold', 'NHẬN')
    put9(c, 'T_SF_Panel', (24, 184, 492, 110))
    put(c, a('T_SF_Shop_Spins'), (40, 200, 78, 78))
    text(c, (128, 224), '+5 lượt quay', 19, WHITE, 'lm'); text(c, (128, 252), 'Hôm nay 0 / 3', 15, LILAC, 'lm', bold=False, stroke=1)
    button(c, (332, 211, 148, 56), 'Disabled', [('100 ', (222, 214, 230)), (COIN, None)], [('Thiếu 70 ', MISS), (COIN, None)])
    chests = [('Rương gỗ', 'T_SF_Chest_WoodClosed', 20, '0 / 5', 'Green'), ('Rương bạc', 'T_SF_Chest_SilverClosed', 60, '2 / 2', 'Out'),
              ('Rương vàng', 'T_SF_Chest_GoldClosed', 150, '0 / 1', 'Miss')]
    for t, (nm, ch, price, cnt, st) in enumerate(chests):
        x = 24 + t * 168
        put9(c, 'T_SF_Panel', (x, 308, 156, 200))
        text(c, (x + 78, 334), nm, 17, GOLD, 'mm')
        put(c, img(FO + ch + '.png'), (x + 26, 346, 104, 76), 0.6 if st == 'Out' else 1)
        text(c, (x + 78, 432), 'Hôm nay ' + cnt, 14, LILAC, 'mm', bold=False, stroke=1)
        br = (x + 8, 448, 140, 52)
        if st == 'Green': button(c, br, 'Green', [(f'{price} ', WHITE), (KC, None)])
        elif st == 'Out': button(c, br, 'Disabled', 'HẾT LƯỢT', 'hôm nay')
        else: button(c, br, 'Disabled', [(f'{price} ', (222, 214, 230)), (KC, None)], [('Thiếu 70 ', MISS), (KC, None)])
    text(c, (28, 540), 'Hàng làm mới lúc 0 giờ. Không dùng tiền thật.', 15, LILAC, 'lm', bold=False, stroke=1)
    tabbar(c, 3, badges=(True, False, True, not daily_claimed))
    return c

# ---------------- popup MetaReward tren Home ----------------
def home_with_bar():
    c = img(SHOT + 'home_hud_idle.png').copy()
    tabbar(c, 1)
    return c

def reward_popup():
    c = home_with_bar()
    dim(c, 160, 960); tabbar(c, 1, locked=True); dim(c, 0)
    put(c, a('T_SF_RewardRays'), (120, 40, 300, 300), 0.8)
    put9(c, 'T_SF_Panel', (50, 120, 440, 640))
    put9(c, 'T_SF_ChipWallet', (110, 98, 320, 50), src=img(H + 'T_SF_ChipWallet.png'))
    text(c, (270, 123), 'ĐÃ NHẬN TÚI', 22, GOLD, 'mm', stroke=3)
    rich(c, 270, 184, [('EXP +40', (196, 255, 170)), ('  ·  ', LILAC), ('Vàng +15 ', GOLD), (COIN, None), ('  ·  ', LILAC), ('Chỉ số +2', CYAN)], 16, 'm')
    put9(c, 'T_SF_PanelInset', (74, 210, 392, 360))
    text(c, (90, 232), 'Rương đã mở: 2', 17, WHITE, 'lm')
    rows = [((2, 1, 5), 'Áo Lục Lv5', True, None), ((5, 3, 2), 'Ngọc bội Tím Lv2', True, None), ((0, 0, 1), 'Kiếm Trắng Lv1', False, 6)]
    for j, ((g, r, lv), nm, new, sold) in enumerate(rows):
        y = 256 + j * 92
        slot(c, (90, y, 72, 72), (g, r, lv, False))
        text(c, (176, y + 22), nm, 17, RAR_TXT[r], 'lm')
        text(c, (176 + tw(nm, 17) + 6, y + 22), '●' * (r + 1), 11, RAR_TXT[r], 'lm')
        if new:
            put9(c, 'T_SF_TagNew', (176, y + 40, 46, 22)); text(c, (199, y + 51), 'MỚI', 12, WHITE, 'mm', stroke=2, sc=(110, 0, 40))
        else:
            rich(c, 176, y + 52, [(f'Kho đầy: tự bán +{sold} ', MISS), (COIN, None)], 14)
    text(c, (270, 610), 'Xem món mới ở tab Trang bị (chấm "!").', 15, LILAC, 'mm', bold=False, stroke=1)
    button(c, (180, 676, 180, 60), 'Blue', 'ĐÓNG')
    return c

# ---------------- bang trang thai ----------------
def states_sheet():
    c = Image.new('RGBA', (1080 * 1, 1500), (22, 8, 36, 255))
    def lab(x, y, s): text(c, (x, y), s, 10, (200, 190, 220), 'la', bold=False, stroke=1)
    lab(16, 10, 'Hàng 1: Nâng cấp · Hàng 2: Shop · Hàng 3: bottom sheet · Hàng 4: BÁN TRẮNG thường / tắt')
    row = [('Gold', '+ ĐIỂM', None), ('Disabled', '+ ĐIỂM', None), ('Green', [('RÈN 50 ', WHITE), (COIN, None)], 'Cấp 3 / 20'),
           ('Disabled', [('RÈN 75 ', (222, 214, 230)), (COIN, None)], [('Thiếu 45 ', MISS), (COIN, None)]), ('Disabled', 'TỐI ĐA', 'Cấp 20 / 20')]
    for i, (k, l1, l2) in enumerate(row): button(c, (8 + i * 106, 30, 102, 52), k, l1, l2)
    row = [('Gold', 'NHẬN', None), ('Disabled', 'ĐÃ NHẬN', None), ('Green', [('20 ', WHITE), (KC, None)], None),
           ('Green', [('100 ', WHITE), (COIN, None)], None), ('Disabled', 'HẾT LƯỢT', 'hôm nay')]
    for i, (k, l1, l2) in enumerate(row): button(c, (8 + i * 106, 92, 102, 52), k, l1, l2)
    row = [('Green', 'MẶC'), ('Green', 'THAY'), ('Gold', 'THÁO'), ('Red', [('BÁN +12 ', WHITE), (COIN, None)]), ('Blue', 'ĐÓNG')]
    for i, (k, l1) in enumerate(row): button(c, (8 + i * 106, 154, 102, 52), k, l1)
    button(c, (16, 216, 150, 44), 'Red', 'BÁN TRẮNG'); button(c, (176, 216, 150, 44), 'Disabled', 'BÁN TRẮNG')
    lab(16, 274, 'Ô đồ: trống / Trắng / Lục / Lam / Tím / Cam / mới + đang chọn')
    slot(c, (16, 294, 64, 64), None, label='Mũ', faded_icon=1)
    for r in range(5): slot(c, (90 + r * 72, 294, 64, 64), (r, r, r * 2 + 1, False))
    slot(c, (460, 294, 64, 64), (5, 2, 3, True), cursor=True)
    lab(16, 372, 'Thanh tab: thường / chọn + badge / bị khoá')
    for j, (sel, lk) in enumerate([(1, False), (3, True)]):
        t = Image.new('RGBA', (1080, 1920), (0, 0, 0, 0)); tabbar(t, sel, locked=lk)
        c.alpha_composite(t.crop((0, 1760, 1080, 1920)), (0, (392 + j * 90) * K))
    return c.crop((0, 0, 1080, 1140))

def compare(before, after, out, labels=('Hiện tại', 'Mới')):
    b = Image.open(before).convert('RGBA').resize((540, 960), Image.LANCZOS) if isinstance(before, str) else before.resize((540, 960), Image.LANCZOS)
    af = after.resize((540, 960), Image.LANCZOS)
    s = Image.new('RGBA', (1100, 1000), (40, 40, 40, 255))
    s.alpha_composite(b, (0, 40)); s.alpha_composite(af, (560, 40))
    d = ImageDraw.Draw(s); f = ImageFont.truetype(FB, 22)
    d.text((270, 20), labels[0], font=f, fill='white', anchor='mm'); d.text((830, 20), labels[1], font=f, fill='white', anchor='mm')
    s.save(out)

if __name__ == '__main__':
    M = D + 'mockup/'
    eq = screen_equip(); eq.save(M + 'equip.png')
    det = detail_sheet(screen_equip()); det.save(M + 'equip_detail.png')
    up = screen_upgrade(); up.save(M + 'upgrade.png')
    sh = screen_shop(); sh.save(M + 'shop.png')
    screen_shop(daily_claimed=True).save(M + 'shop_daily_claimed.png')
    rw = reward_popup(); rw.save(M + 'reward_popup.png')
    hb = home_with_bar(); hb.save(M + 'home_tabbar.png')
    states_sheet().save(M + 'states.png')
    compare(SHOT + 'tab_equip.png', eq, M + 'compare_equip.png')
    compare(SHOT + 'equip_detail_popup.png', det, M + 'compare_equip_detail.png')
    compare(SHOT + 'tab_upgrade_toast.png', up, M + 'compare_upgrade.png')
    compare(SHOT + 'tab_shop.png', sh, M + 'compare_shop.png')
    compare(SHOT + 'reward_popup.png', rw, M + 'compare_reward.png')
    compare(SHOT + 'home_hud_idle.png', hb, M + 'compare_home_tabbar.png')
    allm = Image.new('RGBA', (540 * 5 + 40, 960), (40, 40, 40, 255))
    for i, im in enumerate([hb, eq, up, sh, rw]): allm.alpha_composite(im.resize((540, 960), Image.LANCZOS), (i * 550, 0))
    allm.save(M + 'overview.png')
    print('ok')
