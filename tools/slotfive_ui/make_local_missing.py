"""Tao asset con thieu cho bo Local (ra thu muc xem truoc, KHONG ghi vao Assets/).

Chay tu goc project AI_VFX:
  C:/Users/PC/.local/bin/uv.exe run --no-project --with pillow --with numpy --with scipy python -I tools/slotfive_ui/make_local_missing.py

Dau ra trong Docs/UI/local-missing-assets/:
  T_SF_Board7.png              ban 7x7 kieu Local (1000x1000), tam o trung voi ban Drive
  T_SF_IconPower_<X>.png       match 4: icon Local + vien/quang vang + lap lanh
  T_SF_IconNova_<X>.png        match 5: icon Local + vien cau vong + nhieu lap lanh
  preview_specials.png, preview_board.png
Icon dac biet cung kich thuoc anh va cung khung alpha (bbox) voi T_SF_IconSq_<X>.png cua Local;
hieu ung nam trong bbox do, icon goc duoc thu nho vua du de chua vien + quang.
Mana: chi lam khi co Docs/UI/local-missing-assets/T_SF_IconSq_Mana.png (agent khac ve); chua co thi bo qua, chay lai sau.
"""
import colorsys
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageFont
from scipy import ndimage as ndi

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
A = os.path.join(ROOT, "Assets", "SlotFive")
OUT = os.path.join(ROOT, "Docs", "UI", "local-missing-assets")
DRIVE_BOARD = os.path.join(A, "Art", "UI", "T_SF_Board7.png")
LOCAL_GRID = os.path.join(A, "Art_Local", "UISheet", "T_SF_ReelGridSq.png")
LOCAL_SQ = os.path.join(A, "Art_Local", "UISheet", "T_SF_IconSq_{}.png")
DRIVE_SPEC = os.path.join(A, "Art", "Icons", "Special", "T_SF_Icon{}_{}.png")
KINDS = ["Blade", "Heal", "Lucky", "Shield", "Volt", "Mana"]

# So do tu T_SF_ReelGridSq.png (564x564), quy ra ti le theo canh anh
REF = 564.0
C_FRAME = (129, 112, 192)   # vien khung ngoai, day 4px
C_BG = (41, 33, 63)         # nen / khe giua o
C_CELLEDGE = (117, 97, 169)  # vien o, day 2px
C_CELLIN = (28, 23, 48)     # long o
FRAME_PX, CELLEDGE_PX, GAP_PX, OUTER_R = 4, 2, 4, 10  # bo goc ngoai ~10px, goc o vuong (0)
SS = 4
MARGIN = 3.5  # le giua mep vien va mep bbox (cho outline + quang ngan)
RING_POWER, RING_NOVA = 10.5, 10.5  # do day vien moi (px o 128)
NOVA_TURNS = 2  # so vong pho mau quanh chu vi Nova


def measure_drive_cells():
    d = np.array(Image.open(DRIVE_BOARD).convert("RGB")).astype(int).sum(2)
    m = ndi.binary_opening(d < 170, iterations=4)
    lab, _ = ndi.label(m)
    cells = []
    for s in ndi.find_objects(lab):
        h, w = s[0].stop - s[0].start, s[1].stop - s[1].start
        if 100 < h < 150 and 100 < w < 150:
            cells.append((s[1].start, s[0].start, s[1].stop, s[0].stop))
    assert len(cells) == 49, len(cells)
    cells.sort(key=lambda r: ((r[1] + r[3]) // 2 // 100, r[0]))
    return cells


def regularize(raw):
    """Vien ngoc o giua canh lam lech bbox vai o; lay tam trung vi theo cot/hang, kich thuoc trung vi."""
    w = int(np.median([c[2] - c[0] for c in raw]))
    h = int(np.median([c[3] - c[1] for c in raw]))
    mx = [np.median([(raw[r * 7 + c][0] + raw[r * 7 + c][2]) / 2 for r in range(7)]) for c in range(7)]
    my = [np.median([(raw[r * 7 + c][1] + raw[r * 7 + c][3]) / 2 for c in range(7)]) for r in range(7)]
    return [(mx[i % 7] - w / 2, my[i // 7] - h / 2, mx[i % 7] + w / 2, my[i // 7] + h / 2) for i in range(49)]


def make_board(cells, size=1000):
    k = size / REF
    W = size * SS
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img)
    fr, rad = FRAME_PX * k * SS, OUTER_R * k * SS
    dr.rounded_rectangle([0, 0, W - 1, W - 1], rad, fill=C_FRAME + (255,))
    dr.rounded_rectangle([fr, fr, W - 1 - fr, W - 1 - fr], rad - fr, fill=C_BG + (255,))
    cx = [(c[0] + c[2]) / 2 for c in cells[:7]]
    pitch = (cx[-1] - cx[0]) / 6
    half = (pitch - GAP_PX * k) / 2
    bd = CELLEDGE_PX * k * SS
    for c in cells:
        mx, my = (c[0] + c[2]) / 2, (c[1] + c[3]) / 2
        b = [(mx - half) * SS, (my - half) * SS, (mx + half) * SS, (my + half) * SS]
        dr.rectangle(b, fill=C_CELLEDGE + (255,))
        dr.rectangle([b[0] + bd, b[1] + bd, b[2] - bd, b[3] - bd], fill=C_CELLIN + (255,))
    return img.resize((size, size), Image.LANCZOS)


def board_centers(img):
    a = np.array(img.convert("RGB")).astype(int)
    m = ndi.binary_opening(np.abs(a - np.array(C_CELLIN)).sum(2) < 6, iterations=4)
    lab, _ = ndi.label(m)
    out = []
    for s in ndi.find_objects(lab):
        h, w = s[0].stop - s[0].start, s[1].stop - s[1].start
        if 80 < h < 150 and 80 < w < 150:
            out.append(((s[1].start + s[1].stop) / 2, (s[0].start + s[0].stop) / 2))
    out.sort(key=lambda p: (int(p[1] // 100), p[0]))
    return out


def star4(d, cx, cy, r, ss):
    pts = []
    for i in range(8):
        ang = math.pi / 4 * i - math.pi / 2
        rr = r if i % 2 == 0 else r * 0.22
        pts.append((cx * ss + math.cos(ang) * rr * ss, cy * ss + math.sin(ang) * rr * ss))
    d.polygon(pts, fill=(255, 255, 255, 255))


def sparkles(canvas, spots, ss=4):
    W, H = canvas.size
    lay = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    glow = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for (x, y, r, col) in spots:
        gd.ellipse([(x - r * .7) * ss, (y - r * .7) * ss, (x + r * .7) * ss, (y + r * .7) * ss], fill=col + (150,))
        star4(d, x, y, r, ss)
    glow = glow.filter(ImageFilter.GaussianBlur(2.0 * ss))
    out = Image.alpha_composite(glow, lay).resize((W, H), Image.LANCZOS)
    return Image.alpha_composite(canvas, out)


def alpha_bbox(im, thr=10):
    a = np.array(im)[..., 3]
    ys, xs = np.where(a > thr)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def _hsv(h, s, v):
    h = (h % 1.0) * 6
    i = np.floor(h)
    f = h - i
    p, q, t = v * (1 - s), v * (1 - s * f), v * (1 - s * (1 - f))
    i = i.astype(int) % 6
    r = np.choose(i, [v, q, p, p, t, v])
    g = np.choose(i, [t, v, v, q, p, p])
    b = np.choose(i, [p, p, t, v, v, q])
    return np.stack([r, g, b], -1) * 255


def _rr_mask(W, H, cx, cy, hw, hh, r, ss=4):
    """Mat na hinh chu nhat bo goc giai tich (supersample, thu bang LANCZOS), 0..1."""
    im = Image.new("L", (W * ss, H * ss), 0)
    ImageDraw.Draw(im).rounded_rectangle(
        [(cx - hw) * ss, (cy - hh) * ss, (cx + hw) * ss - 1, (cy + hh) * ss - 1], max(r, 0.5) * ss, fill=255)
    return np.array(im.resize((W, H), Image.LANCZOS)).astype(np.float32) / 255


def _arc_param(px, py, ha, hb, rc):
    """Tham so do dai cung s doc duong bo goc (tam duong vien), bat dau goc tren-trai di theo kim dong ho."""
    a2, b2, q = 2 * ha, 2 * hb, math.pi * rc / 2
    L = 2 * a2 + 2 * b2 + 4 * q
    ax, ay = np.abs(px), np.abs(py)
    stb = ax <= ha
    slr = (ax > ha) & (ay <= hb)
    th = np.arctan2(np.where(py < 0, py + hb, py - hb), np.where(px > 0, px - ha, px + ha))
    tr, br, bl, tl = (px > ha) & (py < -hb), (px > ha) & (py > hb), (px < -ha) & (py > hb), (px < -ha) & (py < -hb)
    s = np.select(
        [stb & (py < 0), stb & (py >= 0), slr & (px > 0), slr & (px <= 0), tr, br, bl, tl],
        [px + ha, a2 + q + b2 + q + (ha - px), a2 + q + (py + hb), 2 * a2 + 3 * q + b2 + (hb - py),
         a2 + (th + math.pi / 2) * rc, a2 + q + b2 + th * rc,
         a2 + q + b2 + q + a2 + (th - math.pi / 2) * rc, 2 * a2 + 3 * q + 2 * b2 + (th + math.pi) * rc], 0.0)
    return s, L


def measure_icon(src):
    """Do cua icon Local: ban kinh goc ngoai (khop IoU voi alpha) va do day vien goc (buoc nhay mau doc 4 canh)."""
    W, H = src.size
    x0, y0, x1, y1 = alpha_bbox(src)
    a = np.array(src).astype(np.float32)
    al = a[..., 3] > 128
    bw, bh = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    best = (-1, 12.0)
    for r in np.arange(6, 40, 0.5):
        m = _rr_mask(W, H, cx, cy, bw / 2, bh / 2, r) > 0.5
        iou = (m & al).sum() / max((m | al).sum(), 1)
        if iou > best[0]:
            best = (iou, float(r))
    sides = []
    for side in range(4):
        ds = []
        for f in np.linspace(.35, .65, 7):
            if side < 2:
                x = int(x0 + f * bw)
                prof = a[y0:y0 + 30, x, :3] if side == 0 else a[y1 - 1:y1 - 31:-1, x, :3]
            else:
                y = int(y0 + f * bh)
                prof = a[y, x0:x0 + 30, :3] if side == 2 else a[y, x1 - 1:x1 - 31:-1, :3]
            g = np.convolve(np.linalg.norm(np.diff(prof, axis=0), axis=1), [.5, 1, .5], "same")
            ds.append(int(np.argmax(g[4:20])) + 5)
        sides.append(int(np.median(ds)))
    med = float(np.median(sides))
    sides = [s if s <= 1.6 * med else int(med) for s in sides]  # bo ngoai le (vd nut chai o Heal)
    return best[1], max(sides), sides


def make_special(src, kind):
    """Power/Nova: giu kich thuoc anh + bbox alpha icon Local. Hinh bo goc giai tich (supersample 4x, LANCZOS).
    Ruot icon goc (ben trong vien goc do bang measure_icon) duoc cat ra roi scale khit vung ben trong vien moi;
    vien moi: outline toi ngoai ~2px + vien mau + duong toi mep trong."""
    nova = kind == "Nova"
    W, H = src.size
    x0, y0, x1, y1 = alpha_bbox(src)
    bw, bh = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    r0, depth, _ = measure_icon(src)
    hw, hh, r = bw / 2 - MARGIN, bh / 2 - MARGIN, r0 - MARGIN
    ring_w = RING_NOVA if nova else RING_POWER
    OUTL = 2.0                                          # outline toi o mep ngoai

    # --- ruot: cat ben trong vien goc, scale vua khit vung trong vien moi (chua 1px de ring de len)
    d0 = depth + 1
    inner = src.crop((x0 + d0, y0 + d0, x1 - d0, y1 - d0))
    iw, ih = round(2 * (hw - ring_w) + 2), round(2 * (hh - ring_w) + 2)
    inner = inner.resize((iw, ih), Image.LANCZOS).convert("RGBA")
    rgb_i, a_i = inner.convert("RGB"), inner.getchannel("A")
    rgb_i = ImageEnhance.Color(rgb_i).enhance(1.12)
    rgb_i = ImageEnhance.Brightness(rgb_i).enhance(1.06)
    inner = rgb_i.convert("RGBA")
    inner.putalpha(a_i)
    base = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    base.alpha_composite(inner, (round(cx - iw / 2), round(cy - ih / 2)))
    m_in = _rr_mask(W, H, cx, cy, hw - ring_w + 1, hh - ring_w + 1, r - ring_w + 1)
    b = np.array(base).astype(np.float32)
    b[..., 3] *= m_in
    # qua sang mem sau bieu tuong (screen, rat nhe)
    yy, xx = np.mgrid[0:H, 0:W]
    px, py = xx + 0.5 - cx, yy + 0.5 - cy
    rad = np.sqrt((px / (hw - ring_w)) ** 2 + (py / (hh - ring_w)) ** 2)
    blob = np.exp(-(rad / 0.62) ** 2)[..., None] * (0.20 if not nova else 0.22)
    if nova:
        bc = _hsv(np.arctan2(py, px) / (2 * math.pi) * 1.0, 0.35, 1.0)
    else:
        bc = np.broadcast_to(np.array([255, 205, 80.0]), (H, W, 3))
    b[..., :3] = 255 - (255 - b[..., :3]) * (1 - blob * bc / 255)
    base = Image.fromarray(np.clip(b, 0, 255).astype(np.uint8), "RGBA")

    def band(i0, i1):
        return np.clip(_rr_mask(W, H, cx, cy, hw - i0, hh - i0, r - i0) - _rr_mask(W, H, cx, cy, hw - i1, hh - i1, r - i1), 0, 1)

    rc = r - ring_w / 2
    s, L = _arc_param(px, py, hw - r, hh - r, rc)
    qx, qy = np.abs(px) - (hw - r), np.abs(py) - (hh - r)
    sd = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r  # <0 ben trong
    ring = band(OUTL - 0.5, ring_w)
    t = np.clip((-sd - OUTL) / (ring_w - OUTL), 0, 1)
    gy, gx = np.gradient(ndi.gaussian_filter(sd, 1.0))
    n = np.sqrt(gx ** 2 + gy ** 2) + 1e-6
    lit = np.clip((gx * -0.5 + gy * -0.85) / n, -1, 1)          # phap tuyen ra ngoai huong len-trai > 0
    if nova:
        rgb = _hsv(s / L * NOVA_TURNS, 1.0, 1.0)
    else:
        v = np.clip((yy - y0) / bh, 0, 1)[..., None]
        rgb = np.array([255, 230, 120.0]) * (1 - v) + np.array([230, 150, 30.0]) * v   # vang sang -> vang cam
        dark = np.clip(-lit, 0, 1) * np.clip(t * 1.4, 0, 1)                            # mat toi: ngả cam, khong xỉn
        rgb = rgb * (1 - dark[..., None] * 0.55) + np.array([225, 120, 10.0]) * dark[..., None] * 0.55
        hi = np.clip(lit, 0, 1) * np.clip(1 - t * 2.2, 0, 1)
        rgb = rgb + (255 - rgb) * hi[..., None] * 0.45
    mg = MARGIN - 0.3
    g = np.clip(1 - np.maximum(sd, 0) / mg, 0, 1) ** 1.6 * (1 - _rr_mask(W, H, cx, cy, hw, hh, r)) * (0.55 if nova else 0.5)

    def layer(color, alpha):
        l = np.zeros((H, W, 4), np.float32)
        l[..., :3] = color
        l[..., 3] = np.clip(alpha, 0, 1) * 255
        return Image.fromarray(l.astype(np.uint8), "RGBA")

    gcol = rgb if nova else np.array([255, 190, 50.0])
    out = layer(gcol, g)
    out = Image.alpha_composite(out, base)
    out = Image.alpha_composite(out, layer(rgb, ring))
    out = Image.alpha_composite(out, layer((20, 8, 32), band(0, OUTL) * 0.95))                # outline toi o mep ngoai
    out = Image.alpha_composite(out, layer((20, 8, 32), band(ring_w - 1.5, ring_w) * 0.9))    # duong toi mep trong
    if nova:
        out = Image.alpha_composite(out, layer((255, 255, 255), band(ring_w * 0.42, ring_w * 0.42 + 1.1) * 0.7))
    else:
        out = Image.alpha_composite(out, layer((255, 255, 255), band(OUTL, OUTL + 1.1) * np.clip(lit * 1.3 + 0.15, 0, 1) * 0.85))
    d = rc * 0.7071

    def at(sx, sy):
        return cx + sx * (hw - r + d), cy + sy * (hh - r + d)
    if nova:
        spots = [(*at(-1, -1), 11, (255, 110, 200)), (*at(1, 1), 11, (110, 220, 255))]
    else:
        spots = [(*at(1, -1), 10, (255, 215, 90))]
    out = sparkles(out, spots)
    a = np.array(out)
    mask = np.zeros((H, W), bool)
    mask[y0:y1, x0:x1] = True
    a[~mask] = 0
    return Image.fromarray(a, "RGBA")


def preview_on_board(local, cells, kinds):
    """Ban Local 7x7 co vai icon Power/Nova xen lan icon thuong, co that (1000px)."""
    def ld(p):
        return Image.open(p).convert("RGBA").resize((112, 112), Image.LANCZOS)
    norm = {k: ld(local_normal(k)) for k in kinds}
    pw = {k: ld(os.path.join(OUT, f"T_SF_IconPower_{k}.png")) for k in kinds}
    nv = {k: ld(os.path.join(OUT, f"T_SF_IconNova_{k}.png")) for k in kinds}
    im = local.copy()
    rnd = random.Random(11)
    special = {3: "P", 10: "N", 16: "P", 22: "N", 29: "P", 31: "N", 37: "P", 45: "N", 24: "P"}
    for i, c in enumerate(cells):
        mx, my = round((c[0] + c[2]) / 2), round((c[1] + c[3]) / 2)
        k = rnd.choice(kinds)
        ic = {"P": pw, "N": nv}.get(special.get(i), norm)[k]
        im.alpha_composite(ic, (mx - 56, my - 56))
    return im


def font(sz):
    for f in ("C:/Windows/Fonts/segoeui.ttf", "C:/Windows/Fonts/arial.ttf"):
        if os.path.exists(f):
            return ImageFont.truetype(f, sz)
    return ImageFont.load_default()


def local_normal(k):
    return os.path.join(OUT, "T_SF_IconSq_Mana.png") if k == "Mana" else LOCAL_SQ.format(k)


def preview_specials(kinds):
    cs, pad, lab = 128, 28, 130
    rows = ["Thuong", "Power", "Nova"]
    W = lab + len(kinds) * (cs + pad) + pad
    H = 30 + len(rows) * 2 * (cs + pad) + pad + 70
    im = Image.new("RGBA", (W, H), (22, 18, 36, 255))
    d = ImageDraw.Draw(im)
    f = font(14)
    y = 30
    for i, k in enumerate(kinds):
        d.text((lab + pad + i * (cs + pad) + 40, 8), k, fill=(220, 210, 255), font=f)
    for r in rows:
        for who in ("Local", "Drive"):
            d.text((8, y + 55), f"{r} - {who}", fill=(200, 190, 240), font=f)
            for i, k in enumerate(kinds):
                if who == "Local":
                    p = local_normal(k) if r == "Thuong" else os.path.join(OUT, f"T_SF_Icon{r}_{k}.png")
                else:
                    p = os.path.join(A, "Art", "Icons", f"T_SF_Icon_{k}.png") if r == "Thuong" else DRIVE_SPEC.format(r, k)
                if os.path.exists(p):
                    ic = Image.open(p).convert("RGBA")
                    if ic.size != (cs, cs):
                        ic = ic.resize((cs, cs), Image.LANCZOS)
                    im.alpha_composite(ic, (lab + pad + i * (cs + pad), y))
            y += cs + pad
    d.text((8, y + 20), "Local 48px", fill=(200, 190, 240), font=f)
    for i, k in enumerate(kinds):
        x = lab + pad + i * (cs + pad)
        for j, r in enumerate(rows):
            p = local_normal(k) if r == "Thuong" else os.path.join(OUT, f"T_SF_Icon{r}_{k}.png")
            if os.path.exists(p):
                im.alpha_composite(Image.open(p).convert("RGBA").resize((48, 48), Image.LANCZOS), (x + j * 52, y + 8))
    return im


def preview_board(local, drive, cells, kinds):
    ics = {k: Image.open(local_normal(k)).convert("RGBA") for k in kinds}
    filled = local.copy()
    rnd = random.Random(5)
    for c in cells:
        mx, my = round((c[0] + c[2]) / 2), round((c[1] + c[3]) / 2)
        ic = ics[rnd.choice(list(ics))].resize((112, 112), Image.LANCZOS)
        filled.alpha_composite(ic, (mx - 56, my - 56))
    im = Image.new("RGBA", (1000 * 3 + 40, 1030), (14, 12, 24, 255))
    d = ImageDraw.Draw(im)
    for i, (t, b) in enumerate([("Local (moi)", local), ("Drive", drive), ("Local + icon Local", filled)]):
        im.alpha_composite(b.convert("RGBA"), (i * 1020, 30))
        d.text((i * 1020 + 10, 6), t, fill=(230, 220, 255), font=font(16))
    return im.convert("RGB")


def main():
    os.makedirs(OUT, exist_ok=True)
    g = Image.open(LOCAL_GRID)
    print("Local ReelGridSq:", g.size, "-> khung %dpx, vien o %dpx, khe %dpx, bo goc ngoai %dpx (tren %d)" % (
        FRAME_PX, CELLEDGE_PX, GAP_PX, OUTER_R, REF))
    raw = measure_drive_cells()
    cells = regularize(raw)
    rdev = [math.hypot((a[0] + a[2] - b[0] - b[2]) / 2, (a[1] + a[3] - b[1] - b[3]) / 2) for a, b in zip(raw, cells)]
    print("Do tho vs luoi trung vi: max lech %.1f px, so o lech >2px: %d (do vien ngoc o giua canh)" % (max(rdev), sum(d > 2 for d in rdev)))
    cx = [(c[0] + c[2]) / 2 for c in cells[:7]]
    cy = [(cells[i * 7][1] + cells[i * 7][3]) / 2 for i in range(7)]
    print("Rect o Drive tho (x0,y0,x1,y1 long o toi), moi hang 7 o:")
    for r in range(7):
        print(" ", r, [raw[r * 7 + c] for c in range(7)])
    wd = [c[2] - c[0] for c in cells]
    print("buoc X %.2f, buoc Y %.2f, tam o dau (le) x=%.1f y=%.1f, rong long o %d..%d" % (
        (cx[-1] - cx[0]) / 6, (cy[-1] - cy[0]) / 6, cx[0], cy[0], min(wd), max(wd)))
    local = make_board(cells)
    local.save(os.path.join(OUT, "T_SF_Board7.png"))
    lc = board_centers(local)
    dc = [((c[0] + c[2]) / 2, (c[1] + c[3]) / 2) for c in raw]  # so voi do tho cua Drive
    assert len(lc) == 49, len(lc)
    print("Lech tam o toi da Local vs Drive: %.2f px" % max(math.hypot(a[0] - b[0], a[1] - b[1]) for a, b in zip(lc, dc)))

    made, skipped = [], []
    for k in KINDS:
        p = local_normal(k)
        if not os.path.exists(p):
            skipped.append(k)
            continue
        src = Image.open(p).convert("RGBA")
        rr, dd, sd_ = measure_icon(src)
        print("Icon Local %s: size %s, bbox %s, ban kinh goc %.1f, do day vien goc 4 canh %s" % (k, src.size, tuple(int(v) for v in alpha_bbox(src)), rr, sd_))
        for kind in ("Power", "Nova"):
            o = make_special(src, kind)
            assert o.size == src.size and alpha_bbox(o)[0] >= alpha_bbox(src)[0] and alpha_bbox(o)[3] <= alpha_bbox(src)[3]
            o.save(os.path.join(OUT, f"T_SF_Icon{kind}_{k}.png"))
        made.append(k)
    print("Da lam:", made, "| Bo qua (thieu icon goc):", skipped)
    preview_on_board(local, cells, made).convert("RGB").save(os.path.join(OUT, "preview_on_board.png"))
    preview_specials(made).save(os.path.join(OUT, "preview_specials.png"))
    preview_board(local, Image.open(DRIVE_BOARD).convert("RGBA"), cells, made).save(os.path.join(OUT, "preview_board.png"))


if __name__ == "__main__":
    main()
