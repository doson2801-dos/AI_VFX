"""Mockup trang bi 5 pham x 3 art + panel nang cap trong DetailSheet.
Dung lai helper ve cua Docs/UI/meta-tabs-art/tools/make_mockups.py (toa do khung 540x960, xuat 2x).
Chay tu goc AI_VFX: I:/Slot_battle/AI_Anim/.venv/Scripts/python.exe -I Docs/UI/gear-tier-art/tools/make_gear_mockups.py"""
import json, os, sys
sys.path.insert(0, 'Docs/UI/meta-tabs-art/tools')
import make_mockups as mm
from PIL import Image, ImageDraw, ImageEnhance

D = 'Docs/UI/gear-tier-art/'
A, M = D + 'assets/', D + 'mockup/'
os.makedirs(M, exist_ok=True)
K = mm.K
text, put, put9, button, rich, tw = mm.text, mm.put, mm.put9, mm.button, mm.rich, mm.tw
WHITE, LILAC, GOLD, UP, DOWN, MISS = mm.WHITE, mm.LILAC, mm.GOLD, mm.UP, mm.DOWN, mm.MISS

RAR_TXT = mm.RAR_TXT[:4] + [(255, 213, 74)]           # pham 5 Hoang Kim: vang kim
RAR_NAME = ['Trắng', 'Lục', 'Lam', 'Tím', 'Hoàng Kim']
SLOT_FRAME = [mm.A + 'T_SF_Slot_' + n + '.png' for n in mm.RAR_SLOT[:4]] + [A + 'T_SF_Slot_R4_Gold.png']
GEAR = ['Weapon', 'Hat', 'Armor', 'Boots', 'Ring', 'Jade']
GEAR_NAME = ['Kiếm', 'Mũ', 'Áo', 'Giày', 'Nhẫn', 'Ngọc bội']
CAP = [20, 40, 60, 80, 100]
SUBSTAT = ['Chí mạng', 'Né tránh', 'Né tránh', 'Chính xác', 'Chính xác', 'Chí mạng']
MAINSTAT = ['Tấn công', 'Phòng thủ', 'Sinh lực', 'Né tránh', 'Chí mạng', 'Chính xác']
STONE, RECIPE = A + 'T_SF_Icon_Stone.png', A + 'T_SF_Icon_Recipe.png'
ICON_ST, ICON_RE = ('icon', STONE), ('icon', RECIPE)

def icon(g, r, k):
    p = A + f'T_SF_Gear_{GEAR[g]}_R{r}_{k}.png'
    return mm.img(p) if os.path.exists(p) else mm.a('T_SF_Gear_' + GEAR[g])   # chua co art -> icon tam cu

def slot(c, rect, item=None, cursor=False, label=None, faded=None, show_lv=True):
    """item: (g, rar, art, lv, new)"""
    x, y, w, h = rect
    if item is None:
        mm.slot(c, rect, None, cursor, label, faded); return
    g, r, k, lv, new = item
    put(c, mm.img(SLOT_FRAME[r]), rect)
    s = 0.74 if g else 0.86
    put(c, icon(g, r, k), (x + w * (1 - s) / 2, y + h * (1 - s) / 2 - h * 0.03, w * s, h * s))
    if show_lv: text(c, (x + w - 7, y + h - 11), f'Lv{lv}', 13 if w >= 72 else 11, WHITE, 'rm', stroke=3)
    text(c, (x + 7, y + h - 11), '●' * (r + 1), 8, RAR_TXT[r], 'lm', stroke=2)
    if new:
        put9(c, 'T_SF_TagNew', (x - 3, y - 3, 36, 18)); text(c, (x + 15, y + 6), 'MỚI', 10, WHITE, 'mm', stroke=2, sc=(110, 0, 40))
    if cursor: put9(c, 'T_SF_SlotCursor', (x - 6, y - 6, w + 12, h + 12))

def blank(w, h, col=(22, 8, 36, 255)): return Image.new('RGBA', (w * K, h * K), col)

# ---------------- 1. luoi tong quan: pham x loai x art ----------------
def gear_grid(cell=72, gap=8):
    bw = 5 * (cell + gap) + 20; bh = 3 * (cell + gap) + 46
    c = blank(2 * bw + 40, 3 * bh + 70)
    text(c, (20, 22), 'Trang bị 6 ô × 5 phẩm × 3 art (cột = phẩm, hàng = art 0/1/2)', 18, GOLD, 'lm')
    for g in range(6):
        ox = 20 + (g % 2) * (bw + 10); oy = 50 + (g // 2) * bh
        text(c, (ox, oy + 12), GEAR_NAME[g], 17, WHITE, 'lm')
        for r in range(5):
            text(c, (ox + 20 + r * (cell + gap) + cell / 2, oy + 32), RAR_NAME[r], 12, RAR_TXT[r], 'mm')
            for k in range(3):
                slot(c, (ox + 20 + r * (cell + gap), oy + 42 + k * (cell + gap), cell, cell), (g, r, k, CAP[r] // 2, False), show_lv=False)
    return c

def gear_slots_64():
    """Co that 64 px (khung 540 -> 64 diem = 128 px anh 2x). Moi hang 1 loai, 15 o: 5 pham x 3 art."""
    c = blank(20 + 15 * 70 + 4 * 10, 40 + 6 * 72)
    text(c, (10, 18), 'Cỡ ô 64 (đúng tỉ lệ khung 540): mỗi nhóm 3 ô = 1 phẩm', 14, GOLD, 'lm')
    for g in range(6):
        for r in range(5):
            for k in range(3):
                x = 10 + (r * 3 + k) * 70 + r * 10
                slot(c, (x, 34 + g * 72, 64, 64), (g, r, k, CAP[r], False), show_lv=False)
    return c

# ---------------- 2. lop vu khi viec 7: dat thu len idle f0 ----------------
def weapon_fit():
    js = json.load(open(A + 'weapon_layer/weapon_layer.json'))
    px, py = js['pivot_px']
    ax, ay, ang = 195.3, 365.3, 237.5   # kb_sword_anchors.csv: idle,0,f0 anchor_px / angle_deg
    hero = mm.img('Assets/SlotFive/Art/Characters/KimonoB/kb_idle.png').crop((0, 0, 512, 512))
    box = (120, 150, 400, 480)
    W, H = box[2] - box[0], box[3] - box[1]
    out = Image.new('RGBA', (5 * W + 60, 3 * H + 70), (40, 30, 50, 255))
    d = ImageDraw.Draw(out); f = mm.font(9)
    d.text((10, 2), 'Thử lớp vũ khí (pivot = điểm nắm) đặt theo neo idle f0: anchor (%.1f, %.1f), góc %.1f°. Kiếm gốc vẫn còn bên dưới.' % (ax, ay, ang), font=f, fill='white')
    for r in range(5):
        for k in range(3):
            sw = mm.img(A + f'weapon_layer/T_SF_Weapon_R{r}_{k}.png')
            S = 2 * max(sw.size); big = Image.new('RGBA', (S, S)); big.alpha_composite(sw, (S // 2 - px, S // 2 - py))
            big = big.rotate(ang, resample=Image.BICUBIC, center=(S // 2, S // 2))
            fr = hero.copy(); tmp = Image.new('RGBA', (512 + 2 * S, 512 + 2 * S)); tmp.alpha_composite(big, (round(ax - S / 2) + S, round(ay - S / 2) + S))
            fr.alpha_composite(tmp.crop((S, S, S + 512, S + 512)))
            out.alpha_composite(fr.crop(box), (10 + r * (W + 10), 40 + k * (H + 10)))
        d.text((10 + r * (W + 10) + W // 2, 34), RAR_NAME[r], font=f, fill=tuple(RAR_TXT[r]), anchor='mm')
    return out

def weapon_layer_sheet():
    js = json.load(open(A + 'weapon_layer/weapon_layer.json')); px, py = js['pivot_px']; CW, CH = js['canvas']
    out = Image.new('RGBA', (15 * (CW + 8) + 8, CH + 40), (40, 30, 50, 255)); d = ImageDraw.Draw(out)
    for i in range(15):
        r, k = divmod(i, 3); x = 8 + i * (CW + 8)
        d.rectangle((x, 30, x + CW - 1, 30 + CH - 1), outline=(90, 80, 110))
        out.alpha_composite(mm.img(A + f'weapon_layer/T_SF_Weapon_R{r}_{k}.png'), (x, 30))
        ts = js['items'][f'T_SF_Weapon_R{r}_{k}']['tsuba_px'][1]
        d.line((x, 30 + ts, x + CW, 30 + ts), fill=(255, 200, 0)); d.ellipse((x + px - 3, 30 + py - 3, x + px + 3, 30 + py + 3), outline=(0, 255, 255), width=2)
        d.text((x + CW // 2, 14), f'R{r}_{k}', font=mm.font(6), fill=tuple(RAR_TXT[r]), anchor='mm')
    return out

# ---------------- 3. man Trang bi voi icon moi ----------------
BAG = [(5, 4, 1, 3, True), (0, 3, 2, 12, True), (2, 1, 0, 5, False), (4, 2, 1, 2, False), (3, 0, 2, 6, False), (1, 4, 0, 8, False),
       (0, 0, 1, 4, False), (2, 3, 1, 9, False), (4, 4, 2, 15, False), (1, 1, 2, 3, False), (3, 2, 0, 7, False), (5, 1, 1, 2, False)]
WORN = [(0, 2, 1, 14, False), (1, 3, 0, 22, False), (2, 4, 2, 31, False), (3, 1, 2, 11, False), None, (5, 0, 0, 6, False)]

def balance_chips(c, x, y, stone=35, recipe=2):
    for i, (p, v) in enumerate([(STONE, stone), (RECIPE, recipe)]):
        cx = x + i * 92
        put9(c, 'T_SF_ChipWallet', (cx + 14, y + 2, 74, 24), src=mm.img(mm.H + 'T_SF_ChipWallet.png'))
        put(c, mm.img(p), (cx, y - 2, 32, 32))
        text(c, (cx + 80, y + 14), str(v), 15, WHITE, 'rm')

def screen_equip():
    c = mm.base_screen()
    mm.header(c, 'TRANG BỊ', (170, 14, 200, 40))
    put(c, mm.a('T_SF_HeroPedestal'), (160, 300, 220, 82))
    hs = mm.hero_sprite(); hh = 262; hw = hs.width * hh / hs.height
    put(c, hs, (270 - hw / 2 - 6, 340 - hh + 8, hw, hh))
    for i, (sx, sy) in enumerate([(24, 80), (24, 170), (24, 260), (444, 80), (444, 170), (444, 260)]):
        it = WORN[i]
        slot(c, (sx, sy, 72, 72), it, label=None if it else mm.GEAR_NAME[i], faded=None if it else i)
    mm.statcard(c, (24, 366, 492, 128))
    text(c, (28, 522), 'Túi đồ ', 18, WHITE, 'lm'); text(c, (28 + tw('Túi đồ ', 18), 522), '12 / 30', 18, GOLD, 'lm')
    balance_chips(c, 158, 507)
    button(c, (352, 500, 164, 44), 'Red', 'BÁN TRẮNG')
    put9(c, 'T_SF_PanelInset', (24, 548, 492, 328))
    grid = Image.new('RGBA', c.size)
    for n in range(20):
        rr, cc = divmod(n, 5)
        slot(grid, (24 + 6 + cc * 98 + 2, 548 + 6 + rr * 98, 88, 88), BAG[n] if n < len(BAG) else None, cursor=(n == 1))
    clip = Image.new('L', c.size, 0); ImageDraw.Draw(clip).rectangle((24 * K, 551 * K, 516 * K, 873 * K), fill=255)
    grid.putalpha(Image.composite(grid.getchannel('A'), Image.new('L', c.size, 0), clip)); c.alpha_composite(grid)
    mm.tabbar(c, 0)
    return c

# ---------------- 4. DetailSheet + panel nang cap ----------------
def stone_cost(lv): return 1 + lv // 10
def recipe_cost(lv): return 1 if lv % 10 == 0 else 0

def upgrade_panel(c, x, y, w, item, lv, stone, recipe, main=('Tấn công', 18, 1)):
    """Panel nang cap, cao 336. item=(g, rar, art). Trang thai suy ra tu lv / so du."""
    g, r, k = item; cap = CAP[r]
    put9(c, 'T_SF_PanelInset', (x, y, w, 316))
    text(c, (x + 20, y + 24), 'NÂNG CẤP', 18, GOLD, 'lm')
    rich(c, x + w - 20, y + 24, [('Lv ', LILAC), (str(lv), WHITE), (f' / {cap}', LILAC)], 18, 'r')
    # thanh level + vach moc 10
    bx, by, bw_ = x + 20, y + 46, w - 40
    d = ImageDraw.Draw(c)
    d.rounded_rectangle((bx * K, by * K, (bx + bw_) * K, (by + 14) * K), radius=7 * K, fill=(20, 6, 34), outline=(120, 90, 160), width=K)
    f = lv / cap
    fill = (255, 213, 74) if lv >= cap else (110, 224, 122)
    if f > 0: d.rounded_rectangle(((bx + 2) * K, (by + 2) * K, (bx + 2 + (bw_ - 4) * f) * K, (by + 12) * K), radius=5 * K, fill=fill)
    for m in range(10, cap, 10):
        mx = bx + bw_ * m / cap
        d.line((mx * K, (by - 3) * K, mx * K, (by + 17) * K), fill=(255, 222, 120) if m > lv else (90, 70, 40), width=K)
    nxt = next((m for m in range(10, cap, 10) if m >= lv), None)
    if lv >= cap:
        rich(c, x + w / 2, y + 92, [('Đã đạt giới hạn phẩm ', LILAC), (RAR_NAME[r], RAR_TXT[r]), (f' (Lv {cap})', LILAC)], 15, 'm')
        rich(c, x + w / 2, y + 122, [(f'{main[0]} ', LILAC), (str(main[1]), WHITE)], 17, 'm')
        text(c, (x + w / 2, y + 166), 'Đổi sang món phẩm cao hơn để lên tiếp.', 14, LILAC, 'mm', bold=False, stroke=1)
        button(c, (x + 20, y + 236, w - 40, 64), 'Disabled', 'TỐI ĐA', f'Lv {cap} / {cap}')
        return
    # xem truoc chi so
    rich(c, x + 20, y + 88, [(f'{main[0]}  ', LILAC), (str(main[1]), WHITE), ('  →  ', LILAC), (str(main[1] + main[2]), UP), (f'   ▲ +{main[2]}', UP)], 17)
    rich(c, x + 20, y + 114, [(f'{SUBSTAT[g]}  ', LILAC), ('1,2%', WHITE), ('  →  ', LILAC), ('1,3%', UP)], 15)
    # chi phi
    sc, rc = stone_cost(lv), recipe_cost(lv)
    text(c, (x + 20, y + 150), f'Chi phí Lv {lv} → {lv + 1}', 15, WHITE, 'lm')
    for i, (p, need, have, nm) in enumerate([(STONE, sc, stone, 'Đá nâng cấp'), (RECIPE, rc, recipe, 'Công thức')]):
        cx = x + 20 + i * (w - 40) / 2; cw = (w - 40) / 2 - 8
        put9(c, 'T_SF_Panel', (cx, y + 164, cw, 56), scale=0.22)
        if need == 0:
            put(c, ImageEnhance.Color(mm.img(p)).enhance(0.2), (cx + 6, y + 168, 46, 46), 0.45)
            text(c, (cx + 58, y + 182), nm, 13, LILAC, 'lm', bold=False, stroke=1)
            text(c, (cx + 58, y + 202), f'cần ở mốc Lv {nxt}' if nxt else 'không cần', 13, LILAC, 'lm', bold=False, stroke=1)
        else:
            put(c, mm.img(p), (cx + 6, y + 168, 46, 46))
            text(c, (cx + 58, y + 182), nm, 13, LILAC, 'lm', bold=False, stroke=1)
            rich(c, cx + 58, y + 203, [(f'×{need}', WHITE), ('   có ', LILAC), (str(have), UP if have >= need else MISS)], 16)
    # nut
    ok_s, ok_r = stone >= sc, recipe >= rc
    n_max = 0; s_, r_, L = stone, recipe, lv
    while L < cap and s_ >= stone_cost(L) and r_ >= recipe_cost(L):
        s_ -= stone_cost(L); r_ -= recipe_cost(L); L += 1; n_max += 1
    b1 = (x + 20, y + 236, (w - 50) * 0.52, 64); b2 = (x + 30 + (w - 50) * 0.52, y + 236, (w - 50) * 0.48, 64)
    if ok_s and ok_r:
        button(c, b1, 'Green', 'NÂNG CẤP', [(f'Lv {lv + 1}', WHITE)])
    elif not ok_r:
        button(c, b1, 'Disabled', 'NÂNG CẤP', [(f'Thiếu {rc - recipe} ', MISS), (ICON_RE, None)])
    else:
        button(c, b1, 'Disabled', 'NÂNG CẤP', [(f'Thiếu {sc - stone} ', MISS), (ICON_ST, None)])
    if n_max >= 2:
        button(c, b2, 'Gold', f'NÂNG ×{n_max}', [(f'tốn {stone - s_} ', WHITE), (ICON_ST, None)] + ([(f' {recipe - r_} ', WHITE), (ICON_RE, None)] if recipe - r_ else []))
    else:
        button(c, b2, 'Disabled', 'NÂNG TỐI ĐA', 'chưa đủ 2 lần')

def detail_upgrade(item=(0, 2, 1), lv=14, stone=35, recipe=2, worn=True, base=None):
    g, r, k = item
    c = base if base is not None else screen_equip()
    mm.dim(c); mm.tabbar(c, 0, locked=True)
    ox, oy, W = 20, 64, 500
    put9(c, 'T_SF_Panel', (ox, oy, W, 800))
    nm = f'{GEAR_NAME[g]} {RAR_NAME[r]} Lv{lv}'
    rich(c, ox + W / 2, oy + 34, [(nm + '  ', RAR_TXT[r]), ('●' * (r + 1), RAR_TXT[r])], 21, 'm')
    cols = [('ĐANG MẶC', (g, 1, 2, 9) if not worn else None), ('MÓN NÀY', (g, r, k, lv))]
    for j, (title, it) in enumerate(cols):
        cx = ox + 20 + j * 240
        put9(c, 'T_SF_PanelInset', (cx, oy + 60, 220, 200))
        text(c, (cx + 110, oy + 78), title, 15, GOLD, 'mm')
        if it is None:
            text(c, (cx + 110, oy + 150), '(đang mặc món này)', 15, LILAC, 'mm', bold=False, stroke=1)
        else:
            gg, rr, kk, ll = it
            slot(c, (cx + 74, oy + 94, 72, 72), (gg, rr, kk, ll, False))
            text(c, (cx + 110, oy + 184), f'{GEAR_NAME[gg]} {RAR_NAME[rr]} Lv{ll}', 15, RAR_TXT[rr], 'mm')
            text(c, (cx + 110, oy + 206), '● ' + RAR_NAME[rr] + f' · tối đa Lv{CAP[rr]}', 13, RAR_TXT[rr], 'mm', bold=False, stroke=1)
            text(c, (cx + 110, oy + 234), f'{MAINSTAT[gg]} +{18 if j else 11}', 16, WHITE, 'mm')
    put9(c, 'T_SF_PanelInset', (ox + 20, oy + 270, 460, 84))
    text(c, (ox + 40, oy + 290), 'Chênh chỉ số trận', 15, GOLD, 'lm')
    text(c, (ox + 40, oy + 316), '(đang mặc: không đổi)' if worn else f'▲  +7 {MAINSTAT[g]}', 16, LILAC if worn else UP, 'lm', bold=not worn)
    upgrade_panel(c, ox + 20, oy + 364, 460, item, lv, stone, recipe, (MAINSTAT[g], 18, 1))
    by = oy + 716
    button(c, (ox + 20, by, 180, 64), 'Gold' if worn else 'Green', 'THÁO' if worn else 'MẶC')
    button(c, (ox + 210, by, 140, 64), 'Red', [('BÁN +12 ', WHITE), (mm.COIN, None)])
    button(c, (ox + 360, by, 120, 64), 'Blue', 'ĐÓNG')
    return c

def upgrade_states():
    """5 trang thai panel nang cap, moi panel 460x336, dat canh nhau."""
    S = [('Đủ tài nguyên (Lam Lv14/60)', (0, 2, 1), 14, 35, 2),
         ('Thiếu Đá (Lam Lv14/60)', (0, 2, 1), 14, 1, 2),
         ('Mốc 10: thiếu Công thức (Lv20→21)', (0, 2, 1), 20, 35, 0),
         ('Mốc 10: đủ (Lục Lv30/40)', (0, 1, 0), 30, 12, 1),
         ('TỐI ĐA (Hoàng Kim Lv100/100)', (0, 4, 2), 100, 35, 2)]
    c = blank(3 * 480 + 20, 2 * 360 + 20)
    for i, (lab, it, lv, s, rc) in enumerate(S):
        x = 10 + (i % 3) * 480; y = 10 + (i // 3) * 360
        text(c, (x + 10, y + 14), lab, 15, WHITE, 'lm')
        upgrade_panel(c, x + 10, y + 32, 460, it, lv, s, rc)
    # o trong cuoi: so du + quy tac
    x, y = 10 + 2 * 480, 10 + 360
    text(c, (x + 10, y + 14), 'Quy tắc giá (mặc định kế hoạch Q6)', 15, WHITE, 'lm')
    for j, s in enumerate(['Đá mỗi Lv = 1 + floor(Lv / 10)', '1 Công thức ở mỗi mốc 10 (Lv10→11, 20→21…)',
                           'Giới hạn Lv: Trắng 20 · Lục 40 · Lam 60', 'Tím 80 · Hoàng Kim 100',
                           'Vạch vàng trên thanh = mốc cần Công thức', 'NÂNG ×n: nâng liên tiếp tới khi hết đủ']):
        text(c, (x + 14, y + 50 + j * 28), '• ' + s, 14, LILAC, 'lm', bold=False, stroke=1)
    balance_chips(c, x + 14, y + 230)
    text(c, (x + 14, y + 280), 'Chip số dư (màn Trang bị, cạnh "Túi đồ")', 13, LILAC, 'lm', bold=False, stroke=1)
    return c

def materials_sheet():
    c = blank(560, 200)
    for i, (p, nm) in enumerate([(STONE, 'Đá nâng cấp'), (RECIPE, 'Công thức nâng cấp')]):
        x = 20 + i * 270
        put(c, mm.img(p), (x, 10, 128, 128)); put(c, mm.img(p), (x + 140, 58, 48, 48)); put(c, mm.img(p.replace('.png', '_64.png')), (x + 196, 70, 24, 24))
        text(c, (x + 64, 156), nm, 15, WHITE, 'mm')
        rich(c, x + 64, 182, [('Túi: ', LILAC), (ICON_ST if i == 0 else ICON_RE, None), (' +3', UP)], 15, 'm')
    return c

if __name__ == '__main__':
    what = sys.argv[1:] or ['all']
    gear_grid().save(M + 'gear_grid.png')
    gear_slots_64().save(M + 'gear_slots_64.png')
    if os.path.exists(A + 'weapon_layer/weapon_layer.json'):
        weapon_fit().save(M + 'weapon_fit_idle.png'); weapon_layer_sheet().save(M + 'weapon_layer_sheet.png')
    if os.path.exists(STONE):
        eq = screen_equip(); eq.save(M + 'equip.png')
        det = detail_upgrade(worn=False); det.save(M + 'equip_detail_upgrade.png')
        detail_upgrade(item=(4, 4, 2), lv=10, stone=6, recipe=0, worn=True).save(M + 'equip_detail_upgrade_recipe.png')
        upgrade_states().save(M + 'upgrade_states.png')
        materials_sheet().save(M + 'materials.png')
        mm.compare('Docs/UI/meta-tabs-art/ingame/equip_detail.png', det, M + 'compare_equip_detail.png', ('In-game hiện tại', 'Mới: panel nâng cấp'))
        mm.compare('Docs/UI/meta-tabs-art/ingame/equip.png', eq, M + 'compare_equip.png', ('In-game hiện tại', 'Mới: icon theo phẩm + art'))
    print('ok')
