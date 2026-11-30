"""Turn the ChatGPT re-generated Slot Five UI art (Docs/UI/slotfive-bg/generated/regen_*.png) into the T_SF_* sprites
that SlotFiveSceneBuild.AssignUiSheet loads (layout 2 / v6.2 names). Made 2026-11-30 because the original UISheet art
is not in git (only on the Windows machine).

usage: uv run --no-project --with pillow --with numpy --with scipy python -I tools/slotfive_ui/regen.py <generated_dir> <out_dir>
Also writes T_SF_HpBar / HpBarLow / ShieldBar (no bars.py needed).
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

src, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)


def load(name):
    return Image.open(os.path.join(src, name)).convert("RGBA")


def save(img, name):
    img.save(os.path.join(out, name + ".png"))
    print(f"{name}.png {img.size[0]}x{img.size[1]}")


def crop_alpha(img, pad=2, solid=8):
    a = np.asarray(img)[..., 3]
    ys, xs = np.nonzero(a > solid)
    return img.crop((max(xs.min() - pad, 0), max(ys.min() - pad, 0),
                     min(xs.max() + 1 + pad, img.width), min(ys.max() + 1 + pad, img.height)))


def parts(img, n, merge=10, axis="x"):
    """The n biggest opaque blobs (small sparkles merged by dilation), sorted left->right (or top->bottom).
    Soft glows / ink bleed can join neighbours, so stricter alpha and smaller merges are tried until n real blobs show."""
    alpha = np.asarray(img)[..., 3]
    for solid in (16, 64, 128, 200, 240):
        for m in sorted({merge, 6, 3, 1}, reverse=True):
            a = alpha > solid
            lab, count = ndimage.label(ndimage.binary_dilation(a, iterations=m) if m else a)
            sizes = ndimage.sum(a, lab, range(1, count + 1))
            order = np.argsort(sizes)[::-1]
            if count >= n and sizes[order[n - 1]] > 0.15 * sizes[order[0]] * (1 if axis == "x" else 0.1):
                keep = order[:n] + 1
                break
        else:
            continue
        break
    else:
        if axis == "x":
            return valley_split(img, n)
        sys.exit(f"could not split into {n} parts")
    found = []
    for k in keep:
        ys, xs = np.nonzero((lab == k) & a)
        found.append(((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1), k))
    found.sort(key=lambda f: (f[0][0] if axis == "x" else f[0][1]))
    rgba = np.asarray(img)
    res = []
    for (x0, y0, x1, y1), k in found:
        piece = rgba[y0:y1, x0:x1].copy()
        piece[..., 3] = np.where(lab[y0:y1, x0:x1] == k, piece[..., 3], 0)   # drop other blobs inside the box
        res.append(Image.fromarray(piece))
    return res, [f[0] for f in found]


def valley_split(img, n, solid=128):
    """Items that touch side by side: cut at the n-1 deepest dips of the per-column opaque count."""
    a = np.asarray(img)[..., 3] > solid
    count = np.convolve(a.sum(axis=0).astype(float), np.ones(15) / 15, mode="same")
    xs = np.nonzero(count > 1)[0]
    x0, x1 = xs.min(), xs.max() + 1
    mins = [x for x in range(x0 + 20, x1 - 20) if count[x] <= count[x - 10] and count[x] <= count[x + 10] and count[x] < count[x - 10:x + 11].max()]
    cuts = []
    for x in sorted(mins, key=lambda x: count[x]):
        if all(abs(x - c) > 100 for c in cuts):
            cuts.append(x)
        if len(cuts) == n - 1:
            break
    edges = [x0] + sorted(cuts) + [x1]
    boxes = [(edges[i], 0, edges[i + 1], img.height) for i in range(n)]
    return [crop_alpha(img.crop(b), 0) for b in boxes], boxes


def square(img, size, fill=1.0):
    """Centre on a transparent square canvas, scaled so the longer side is size*fill."""
    s = size * fill / max(img.size)
    img = img.resize((max(1, round(img.width * s)), max(1, round(img.height * s))), Image.LANCZOS)
    c = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    c.alpha_composite(img, ((size - img.width) // 2, (size - img.height) // 2))
    return c


def inner_colour(img, fallback):
    """Median colour of the fully opaque pixels in the frame's central area (the frame's own fill colour)."""
    a = np.asarray(img)
    h, w = a.shape[:2]
    c = a[int(h * 0.2):int(h * 0.8), int(w * 0.2):int(w * 0.8)].reshape(-1, 4)
    c = c[c[:, 3] > 250]
    return tuple(int(v) for v in np.median(c[:, :3], axis=0)) if len(c) > 500 else fallback


def solid_inside(img, color, inset=0.05, radius=0.08):
    """Put an opaque rounded plate under a frame, for when the generator left the frame's centre (semi-)transparent."""
    color = inner_colour(img, color)
    w, h = img.size
    plate = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(plate).rounded_rectangle((w * inset, h * inset, w * (1 - inset), h * (1 - inset)),
                                            radius=w * radius, fill=color + (255,))
    plate.alpha_composite(img)
    return plate


def fit_width(img, w):
    return img.resize((w, max(1, round(img.height * w / img.width))), Image.LANCZOS)


# --- 5 square icons: Volt, Blade, Lucky, Shield, Heal (prompt order) ---
def columns(img, n, solid=128):
    """Split a row of items at empty columns of the solid (alpha > solid) mask; faint glows may bridge items."""
    a = np.asarray(img)[..., 3] > solid
    used = a.any(axis=0)
    runs, x = [], 0
    while x < len(used):
        if used[x]:
            x0 = x
            while x < len(used) and used[x]:
                x += 1
            runs.append((x0, x))
        x += 1
    runs = sorted(sorted(runs, key=lambda r: r[1] - r[0])[::-1][:n])
    if len(runs) != n:
        # Items touch (shadows overlap): cut at the thinnest column near each of the n-1 even boundaries.
        count = a.sum(axis=0)
        xs = np.nonzero(count)[0]
        x0, x1 = xs.min(), xs.max() + 1
        step = (x1 - x0) / n
        cuts = [x0]
        for k in range(1, n):
            lo, hi = int(x0 + step * (k - 0.25)), int(x0 + step * (k + 0.25))
            cuts.append(lo + int(np.argmin(count[lo:hi])))
        cuts.append(x1)
        runs = list(zip(cuts[:-1], cuts[1:]))
    return [crop_alpha(img.crop((x0, 0, x1, img.height)), 0, solid) for x0, x1 in runs]


icons = columns(load("regen_icons_sq.png"), 5, solid=240)
for name, piece in zip(["Volt", "Blade", "Lucky", "Shield", "Heal"], icons):
    save(square(piece, 128), "T_SF_IconSq_" + name)

# --- reel grid 564x564: generated board + 16 drawn wells (geometry fixed by SlotFiveLayout v6.2) ---
board = solid_inside(crop_alpha(load("regen_board.png"), 0), (34, 12, 64)).resize((564, 564), Image.LANCZOS)
ORIGIN, CELL, STEP = 12, 132, 136
wells = Image.new("RGBA", board.size, (0, 0, 0, 0))
d = ImageDraw.Draw(wells)
for r in range(4):
    for c in range(4):
        x, y = ORIGIN + c * STEP, ORIGIN + r * STEP
        d.rounded_rectangle((x, y, x + CELL - 1, y + CELL - 1), radius=16, fill=(22, 8, 44, 215), outline=(176, 120, 255, 150), width=2)
shadow = wells.filter(ImageFilter.GaussianBlur(3))
board.alpha_composite(shadow)
board.alpha_composite(wells)
save(board, "T_SF_ReelGridSq")

# --- background, heroes, panel, legend ---
bg = load("regen_bg_b_arena.png").convert("RGB")
# The stage draws the background stretched to 540x960, so cut it to 9:16 first (trim the sides, keep the full height).
tw = round(bg.height * 9 / 16)
if tw < bg.width:
    x0 = (bg.width - tw) // 2
    bg = bg.crop((x0, 0, x0 + tw, bg.height))
save(bg.resize((1080, 1920), Image.LANCZOS).convert("RGBA"), "T_SF_StageBg_B")
save(fit_width(crop_alpha(load("regen_hero_player.png")), 512), "T_SF_HeroPlayer_Clean")
save(fit_width(crop_alpha(load("regen_hero_foe.png")), 512), "T_SF_HeroFoe_Clean")
save(fit_width(crop_alpha(load("regen_panel_a.png")), 1080), "T_SF_A_Panel")
legend = solid_inside(square(crop_alpha(load("regen_legend.png")), 512), (44, 16, 84))
inner = Image.new("RGBA", legend.size, (0, 0, 0, 0))   # flat centre for the legend text (generator left a blotch there)
ImageDraw.Draw(inner).rounded_rectangle((70, 70, 442, 442), radius=48, fill=inner_colour(legend, (44, 16, 84)) + (240,))
legend.alpha_composite(inner.filter(ImageFilter.GaussianBlur(18)))
save(legend, "T_SF_PanelLegend")

# --- buttons: Help (round), Fast (square), Spin (big), New (wide) ---
btns, _ = parts(load("regen_buttons_a_v2.png"), 4)
for name, piece, w in zip(["Help", "Fast", "Spin", "New"], btns, [160, 160, 400, 300]):
    save(fit_width(piece, w), "T_SF_A_" + name)

# --- HUD: track, green fill (rows), then two tags ---
hud = load("regen_hud.png")
rows, boxes = parts(hud, 4, axis="y")
save(fit_width(rows[0], 440), "T_SF_HpTrack")
fill = fit_width(rows[1], 300)
save(fill, "T_SF_HpFill")


def hue_shift(img, turn):
    """Rotate the hue (0..1 of a turn), keep alpha."""
    hsv = np.asarray(img.convert("RGB").convert("HSV")).copy()
    hsv[..., 0] = (hsv[..., 0].astype(int) + int(turn * 255)) % 256
    out = Image.fromarray(hsv, "HSV").convert("RGBA")
    out.putalpha(img.getchannel("A"))
    return out


# The fill is already a bare bar here, so make the three bars directly (bars.py is for the old sheet with the bar in its track).
save(fill, "T_SF_HpBar")
save(hue_shift(fill, -0.24), "T_SF_HpBarLow")
save(hue_shift(fill, 0.33), "T_SF_ShieldBar")
tags = sorted(zip(boxes[2:], rows[2:]), key=lambda t: t[0][0])   # left = player (blue), right = foe (red)
save(fit_width(tags[0][1], 160), "T_SF_TagPlayer")
save(fit_width(tags[1][1], 160), "T_SF_TagFoe")
