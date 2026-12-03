"""Split v2 (art lead: keep the ChatGPT layers as they are, only complete what is hidden): every L_*.png layer is
one part, cleanly matted from white; layers holding 2-3 separate things are split by connected pieces only.
  L_hair -> hair            L_face_bald -> face          L_eyes_mouth -> eye_open_R / eye_open_L / mouth
  L_eyes_closed -> eye_closed_R / eye_closed_L           L_dao -> dao (hilt completed under the hand)
  L_arms -> arm_R / arm_L (sleeve + forearm + guard + fist, completed at the shoulder)
  L_body -> body (kimono top + sash + hakama + feet, completed under arms / dao / charm)
  L_legs -> leg_R / leg_L (each trouser leg complete, for walking / running)
  charm, sash_tail: cut from the source (front-most there, nothing hidden)
Writes layers/<part>.png (cropped) + layers/layers.json, generated/layers_sheet.png, generated/layers_recompose.png.
usage (from kimono_b/): uv run --no-project --with pillow --with numpy --with scipy python -I scripts/layers.py
"""
import json
import sys
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
G = ROOT / "generated"
# art lead 2026-12-02: "cho nhân vật quay sang hướng ngược lại" -> default faces RIGHT (mirrored); --left keeps the concept
LEFT = "--left" in sys.argv
OUT = ROOT / ("layers_facing_left" if LEFT else "layers"); OUT.mkdir(exist_ok=True)
TAG = "_left" if LEFT else ""
H, W = 1006, 670
yy, xx = np.mgrid[0:H, 0:W]


def rgb(n):
    return np.asarray(Image.open(G / n).convert("RGB")).astype(float)


def matte(g, fill=True, lo=170, hi=248):
    wt = g.min(2)
    a = np.clip((hi - wt) / (hi - lo), 0, 1)
    solid = nd.binary_fill_holes(a > 0.5) if fill else (a > 0.5)
    inner = nd.binary_erosion(solid, iterations=2)
    a = np.where(inner, 1.0, np.where(solid, np.maximum(a, 0.6), a))
    a1 = np.clip(a, 1e-3, 1)[..., None]
    c = np.where(inner[..., None], g, np.clip((g - 255 * (1 - a1)) / a1, 0, 255))
    return c, a


def pieces(a, k, min_px, grow=0):
    lab, n = nd.label(nd.binary_dilation(a > 0.2, iterations=grow) if grow else a > 0.2)
    sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
    order = [i + 1 for i in np.argsort(-sz) if sz[i] >= min_px][:k]
    return [(lab == i) for i in order]


def keep(c, a, m):
    return np.dstack([c, a * m * 255]).astype(np.uint8)


P, SRC_TAG = {}, {}
for name, layer, fill in (("hair", "L_hair", False), ("face", "L_face_bald", True), ("dao", "L_dao", True), ("body", "L_body", True)):
    c, a = matte(rgb(layer + ".png"), fill)
    P[name] = keep(c, a, nd.binary_dilation(pieces(a, 1, 500)[0], iterations=2)); SRC_TAG[name] = f"GPT ({layer})"
c, a = matte(rgb("L_eyes_mouth.png"))
ps = sorted(pieces(a, 3, 30, grow=3), key=lambda m: (nd.center_of_mass(m)[0] > 280, nd.center_of_mass(m)[1]))
for n, m in zip(["eye_open_R", "eye_open_L", "mouth"], ps):
    P[n] = keep(c, a, m); SRC_TAG[n] = "GPT (L_eyes_mouth)"
c, a = matte(rgb("L_eyes_closed.png"), fill=False)
for n, m in zip(["eye_closed_R", "eye_closed_L"], sorted(pieces(a, 2, 30, grow=4), key=lambda m: nd.center_of_mass(m)[1])):
    P[n] = keep(c, a, m); SRC_TAG[n] = "GPT (L_eyes_closed)"
for layer, names in (("L_arms_v2", ["arm_R", "arm_L"]), ("L_legs", ["leg_R", "leg_L"])):   # v2: dao arm completed up to the shoulder
    c, a = matte(rgb(layer + ".png"))
    for n, m in zip(names, sorted(pieces(a, 2, 500), key=lambda m: nd.center_of_mass(m)[1])):
        P[n] = keep(c, a, nd.binary_dilation(m, iterations=2)); SRC_TAG[n] = f"GPT ({layer})"
# charm + sash tails from the source
S = rgb("kb_white.png"); r, g_, b = S[..., 0], S[..., 1], S[..., 2]; lum = S.mean(2)
_, fa = matte(S); fg = nd.binary_erosion(fa > 0.5, iterations=1)
white = (lum > 135) & (np.ptp(S, axis=2) < 40) & fg
tails = (xx > 300) & (xx < 410) & (yy > 568) & (yy < 700)
lab, n = nd.label(tails & (white | ((lum < 90) & nd.binary_dilation(tails & white, iterations=2))))
sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
tm = np.isin(lab, [i + 1 for i, v in enumerate(sz) if v >= 150])
tm = nd.binary_fill_holes(nd.binary_closing(tm, iterations=2)) & tails & fg
P["sash_tail"] = np.dstack([S, tm * 255]).astype(np.uint8); SRC_TAG["sash_tail"] = "cắt từ gốc"
cbox = (xx > 426) & (xx < 500) & (yy > 528) & (yy < 780)
lab, n = nd.label(nd.binary_closing(cbox & ((lum > 75) | ((r > 120) & (g_ < 90))), iterations=2))
sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
cm = lab == (np.argmax(sz) + 1)
cm = nd.binary_fill_holes(nd.binary_dilation(cm, iterations=2)) & cbox & fg & ~(white & (xx < 445))
P["charm"] = np.dstack([S, cm * 255]).astype(np.uint8); SRC_TAG["charm"] = "cắt từ gốc"

ORDER = ["leg_L", "leg_R", "body", "sash_tail", "charm", "arm_L", "face", "eye_open_L", "eye_open_R",
         "eye_closed_L", "eye_closed_R", "mouth", "hair", "arm_R", "dao"]   # hair has a hole at the face: it goes in front
PIVOT = {"leg_L": (478, 640), "leg_R": (330, 640), "body": (405, 600), "sash_tail": (372, 572), "charm": (448, 538),
         "arm_L": (520, 395), "hair": (410, 170), "face": (405, 300), "eye_open_L": (405, 300), "eye_open_R": (405, 300),
         "eye_closed_L": (405, 300), "eye_closed_R": (405, 300), "mouth": (405, 300), "arm_R": (345, 410), "dao": (205, 440)}
if not LEFT:                                   # mirror every part + the source; pivots x -> W-1-x
    P = {k: np.ascontiguousarray(v[:, ::-1]) for k, v in P.items()}
    PIVOT = {k: (W - 1 - x, y) for k, (x, y) in PIVOT.items()}
    S = np.ascontiguousarray(S[:, ::-1])
info = {}
for n in ORDER:
    im = Image.fromarray(P[n], "RGBA"); bb = im.getbbox()
    im.crop(bb).save(OUT / f"{n}.png")
    info[n] = dict(x=bb[0], y=bb[1], w=bb[2] - bb[0], h=bb[3] - bb[1], source=SRC_TAG[n], pivot=PIVOT[n])
json.dump(dict(source="generated/kb_white.png (crop of ../generated/kimono_swordsman_b_dao.png)" + ("" if LEFT else ", mirrored: faces right"), canvas=[W, H],
               order_back_to_front=ORDER, parts=info), open(OUT / "layers.json", "w"), indent=1, ensure_ascii=False)

# recompose + deviation (legs are an alternative to the hakama in body; recompose uses body)
comp = Image.new("RGBA", (W, H), "white")
for n in ORDER:
    if "closed" in n or n.startswith("leg_"):
        continue
    comp.alpha_composite(Image.fromarray(P[n], "RGBA"))
cc = np.asarray(comp.convert("RGB")).astype(float)
fgm = S.min(2) < 240
dd = np.abs(cc - S).mean(2)
mean_in, big = dd[fgm].mean(), (dd[fgm] > 40).mean() * 100
F = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
f1, f2 = ImageFont.truetype(F.replace("Sans", "Sans-Bold"), 15), ImageFont.truetype(F, 13)
heat = np.clip(dd * 3, 0, 255).astype(np.uint8)
out = Image.new("RGB", (W * 3 + 40, H + 60), "white")
out.paste(Image.fromarray(S.astype(np.uint8)), (0, 60)); out.paste(comp.convert("RGB"), (W + 20, 60))
out.paste(Image.fromarray(np.dstack([heat, 0 * heat, 0 * heat])), (2 * W + 40, 60))
d = ImageDraw.Draw(out)
d.text((10, 10), "ảnh gốc" + ("" if LEFT else " (lật ngang)"), fill=(30, 30, 30), font=f1); d.text((W + 30, 10), "ghép lại từ các lớp (body, không dùng leg_*)", fill=(30, 30, 30), font=f1)
d.text((2 * W + 50, 10), f"độ lệch: TB {mean_in:.1f}/255, {big:.1f}% px > 40", fill=(30, 30, 30), font=f1)
out.save(G / f"layers_recompose{TAG}.png")


def checker(w, h, s=10):
    a = (np.indices((h, w)) // s).sum(0) % 2
    return Image.fromarray(np.repeat(np.where(a[..., None], 205, 235).astype(np.uint8), 3, 2)).convert("RGBA")


groups = [["hair", "face", "eye_open_R", "eye_open_L", "eye_closed_R", "eye_closed_L", "mouth"],
          ["body", "sash_tail", "charm", "arm_R", "arm_L"], ["leg_R", "leg_L", "dao"]]
gap, lab_h = 26, 62; rows = []
for gp in groups:
    ims = [Image.open(OUT / f"{n}.png") for n in gp]
    cw = [max(i.width, 130) for i in ims]
    rw = sum(cw) + gap * (len(ims) + 1); top = max(i.height for i in ims); rh = top + lab_h + 2 * gap
    rr = Image.new("RGBA", (rw, rh), (250, 250, 250, 255)); dr = ImageDraw.Draw(rr); x = gap
    for n, i, w in zip(gp, ims, cw):
        rr.alpha_composite(checker(i.width, i.height), (x, gap)); rr.alpha_composite(i, (x, gap))
        px, py = info[n]["pivot"][0] - info[n]["x"], info[n]["pivot"][1] - info[n]["y"]
        if 0 <= px <= i.width and 0 <= py <= i.height:
            dr.ellipse([x + px - 5, gap + py - 5, x + px + 5, gap + py + 5], outline=(230, 0, 0), width=2)
        dr.text((x, gap + top + 6), n, fill=(30, 30, 30), font=f1)
        dr.text((x, gap + top + 24), info[n]["source"], fill=(0, 110, 200) if "GPT" in info[n]["source"] else (200, 90, 0), font=f2)
        dr.text((x, gap + top + 40), f"pivot {tuple(info[n]['pivot'])}", fill=(120, 120, 120), font=f2)
        x += w + gap
    rows.append(rr)
Wm = max(rr.width for rr in rows)
sheet = Image.new("RGBA", (Wm, 50 + sum(rr.height for rr in rows)), (250, 250, 250, 255))
ImageDraw.Draw(sheet).text((gap, 14), ("Kimono B (quay trái, như concept)" if LEFT else "Kimono B (quay PHẢI, lật ngang)") + ", tách theo lớp: xanh = lớp ChatGPT (đã vẽ bù phần khuất), cam = cắt từ gốc; vòng đỏ = pivot dự kiến", fill=(30, 30, 30), font=f1)
y = 50
for rr in rows:
    sheet.alpha_composite(rr, (0, y)); y += rr.height
sheet.convert("RGB").save(G / f"layers_sheet{TAG}.png")
print(len(info), "parts; recompose deviation", round(mean_in, 1), "/255,", round(big, 1), "% px > 40")
