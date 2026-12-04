"""Kimono B hakama (art lead 2026-12-04: "quần kiểu hakama ... chỉ cần vẽ riêng chân làm anim rồi cho layer dưới"):
split the ChatGPT layers (gen/L_*.png, all on the same 1024x1536 canvas as gen/hk_white.png) into Spine parts.
Each layer is matted from white; layers holding 2-3 separate things are split by connected pieces (left / right in the image).
  face, hair, dao, top (kimono top + sash), hakama: one piece each
  eye_open_R / eye_open_L / mouth, eye_closed_R / eye_closed_L
  arm_sword (image left, gripping fist) / arm_free (image right)
  leg_R / leg_L (image left / right; complete legs under the hakama), foot_R / foot_L (tabi sock + sandal)
Writes parts/<part>.png (cropped) + parts/parts.json (box on the canvas, draw order front -> back),
check/sheet.png (each part on checker), check/recompose.png (concept | recomposed | diff).
usage (from hakama/): uv run --no-project --with pillow --with numpy --with scipy python -I split.py
"""
import json
from pathlib import Path

import numpy as np
import scipy.ndimage as nd
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent
G, OUT, CHK = ROOT / "gen", ROOT / "parts", ROOT / "check"
OUT.mkdir(exist_ok=True); CHK.mkdir(exist_ok=True)
SRC = np.asarray(Image.open(G / "hk_white.png").convert("RGB")).astype(float)
H, W = SRC.shape[:2]
yy, xx = np.mgrid[0:H, 0:W]


def rgb(n):
    im = Image.open(G / n).convert("RGB")
    if im.size != (W, H):
        im = im.resize((W, H), Image.LANCZOS)
    return np.asarray(im).astype(float)


def matte(g, fill=True, lo=170, hi=248):
    wt = g.min(2)
    a = np.clip((hi - wt) / (hi - lo), 0, 1)
    a[H - 40:] = 0                                   # the grey floor line at the very bottom of the concept
    solid = nd.binary_fill_holes(a > 0.5) if fill else (a > 0.5)
    inner = nd.binary_erosion(solid, iterations=2)
    a = np.where(inner, 1.0, np.where(solid, np.maximum(a, 0.6), a))
    a1 = np.clip(a, 1e-3, 1)[..., None]
    c = np.where(inner[..., None], g, np.clip((g - 255 * (1 - a1)) / a1, 0, 255))
    return c, a


def pieces(a, k, min_px, grow=0):
    m = a > 0.2
    lab, n = nd.label(nd.binary_dilation(m, iterations=grow) if grow else m)
    sz = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
    order = [i + 1 for i in np.argsort(-sz) if sz[i] >= min_px][:k]
    ps = [(lab == i) & m for i in order]
    return sorted(ps, key=lambda p: np.nonzero(p)[1].mean())      # left of the image first


def rgba(c, a, m):
    return np.dstack([c, a * nd.binary_dilation(m, iterations=1) * 255]).astype(np.uint8)


P = {}
for name, layer, fill in (("hair", "L_hair_only", False), ("face", "L_face_bald", True), ("dao", "L_dao_only", True),
                          ("top", "L_top_short", True), ("sash", "L_sash_only", True), ("hakama", "L_hakama_only", True)):
    c, a = matte(rgb(layer + ".png"), fill)
    P[name] = rgba(c, a, np.any(pieces(a, 8, 200, grow=4), axis=0))     # every sizeable piece (ponytail, hem pleats...)
for layer, names, k, mn, grow in (("L_eyes_mouth", None, 3, 30, 2), ("L_eyes_closed", ("eye_closed_R", "eye_closed_L"), 2, 20, 2),
                                  ("L_arms_bare", ("arm_sword", "arm_free"), 2, 500, 2)):
    c, a = matte(rgb(layer + ".png"))
    ps = pieces(a, k, mn, grow)
    if len(ps) == 1 and k == 2:                      # joined at the hip / middle: cut at the emptiest column of the middle half
        m = ps[0]; ys, xs = np.nonzero(m)
        x0, x1 = xs.min(), xs.max()
        lo = (ys.min() + ys.max()) // 2
        cols = m[lo:].sum(0)[x0 + (x1 - x0) // 4: x1 - (x1 - x0) // 4]
        cut = x0 + (x1 - x0) // 4 + int(np.argmin(cols))
        ps = [m & (xx < cut), m & (xx >= cut)]
    if names is None:                                # eyes + mouth: the mouth is the lowest piece
        ps.sort(key=lambda p: np.nonzero(p)[0].mean())
        eyes = sorted(ps[:2], key=lambda p: np.nonzero(p)[1].mean())
        ps, names = eyes + [ps[2]], ("eye_open_R", "eye_open_L", "mouth")
    for n, p in zip(names, ps):
        P[n] = rgba(c, a, p)

# hakama: ChatGPT drew it longer than the concept -> keep it inside the concept's dark hakama silhouette
# (bright concept pixels are socks / sandals / background unless a part in front covers them there)
lum = SRC.mean(2)
cover = np.zeros((H, W), bool)
for n in ("dao", "arm_sword", "arm_free", "top", "sash"):
    cover |= P[n][..., 3] > 128
keep_h = nd.binary_dilation((lum < 110) | cover, iterations=2)
raw_h = P["hakama"][..., 3] > 20
m = raw_h & keep_h
# the luminance clip leaves notches / holes (art lead: "hakama có vài đoạn bị thiếu pixel"): close the sides, fill holes,
# and give the hem a smooth bottom (each column down to the lowest of its neighbours), never outside ChatGPT's hakama
disk = lambda r: (np.add.outer(np.arange(-r, r + 1) ** 2, np.arange(-r, r + 1) ** 2) <= r * r)
m = nd.binary_fill_holes(nd.binary_closing(m, structure=disk(14)) & raw_h)
cols = np.nonzero(m.any(0))[0]
bot = np.full(W, -1)
for x in cols:
    bot[x] = np.nonzero(m[:, x])[0].max()
bot2 = nd.maximum_filter1d(nd.median_filter(bot, 9), 81)
top = np.array([np.nonzero(m[:, x])[0].min() if m[:, x].any() else H for x in range(W)])
m = raw_h & (yy <= bot2[None, :]) & (yy >= top[None, :]) & (bot[None, :] >= 0)
m = nd.binary_fill_holes(m)
P["hakama"][..., 3] = np.where(m, P["hakama"][..., 3], 0).astype(np.uint8)

# lower body: one ChatGPT drawing (art lead 2026-12-04: legs + socks + sandals as one image; merging 2 layers doubled the socks)
c, a = matte(rgb("L_lower_body.png"))
P["legs"] = rgba(c, a, np.any(pieces(a, 4, 300, grow=2), axis=0))
# sleeves as their own parts, the CONCEPT's own pixels (art lead 2026-12-04: "tách thêm phần này ra"; "tay áo tách ra bị to hơn
# bản gốc, và chỉ tách từ chỗ tôi đánh dấu"). Silhouette = the sleeve of the sleeved arms layer (same size as the concept),
# without forearm / wrist guard / hand; the cuff opening is closed and where the concept shows the forearm in it, that area
# is the dark lining (own part, behind the bare arm), so the sleeve has no hole.
ca, aa = matte(rgb("L_arms_only.png"))
r_, g_, b_ = ca[..., 0], ca[..., 1], ca[..., 2]
sr, sg, sb = SRC[..., 0], SRC[..., 1], SRC[..., 2]
src_skin = nd.binary_dilation((sr > 150) & (sg > 95) & (sb > 60) & (sr - sb > 35) & ~((sr > 150) & (sg < 90)), iterations=1)
disk = lambda r: (np.add.outer(np.arange(-r, r + 1) ** 2, np.arange(-r, r + 1) ** 2) <= r * r)


def sleeve(arm):
    skin0 = arm & (r_ > 170) & (g_ > 130) & (b_ > 90) & (r_ - b_ > 40)               # peach skin, not the red crest
    skin = nd.binary_dilation(np.any(pieces(skin0.astype(float), 4, 200), axis=0), iterations=2)
    guard = (r_ - b_ > 25) & (r_ < 170) & (yy > np.nonzero(skin)[0].min() + 40)
    sl = pieces((arm & ~skin & ~nd.binary_dilation(guard, iterations=3)).astype(float), 1, 500)[0]
    ys_ = np.nonzero(sl)[0]; low = yy > ys_.min() + 0.7 * (ys_.max() - ys_.min())
    sl &= ~(low & nd.binary_dilation((r_ > 140) & (r_ - b_ > 35) & (g_ > 70), iterations=1))
    sl = pieces(sl.astype(float), 1, 500)[0]
    sil = nd.binary_fill_holes(nd.binary_closing(sl, structure=disk(40)))
    outer = np.any(pieces((sil & ~src_skin & (SRC.min(2) < 235)).astype(float), 1, 500), axis=0)
    ys_ = np.nonzero(sil)[0]
    lining = sil & ~outer & (yy > ys_.min() + 0.6 * (ys_.max() - ys_.min()))       # the cuff only, not the shoulder
    ps_ = pieces(lining.astype(float), 2, 80)
    lining = np.any(ps_, axis=0) if ps_ else np.zeros((H, W), bool)
    inner_c = np.median(SRC[sil & (SRC.mean(2) < 60)], axis=0)                       # the concept's darkest sleeve tone
    return (np.dstack([SRC, outer * 255]).astype(np.uint8),
            np.dstack([np.zeros((H, W, 3)) + inner_c * 0.8, nd.binary_dilation(lining, iterations=3) * 255]).astype(np.uint8))


arm_near, arm_far = pieces(aa, 2, 500, 2)                    # image left = the sword arm (crest sleeve), right = the free arm
P["sleeve_near"], P["sleeve_lining"] = sleeve(arm_near)
P["sleeve_far"], P["sleeve_far_lining"] = sleeve(arm_far)


def close_cuff(sl, lin):
    """art lead 2026-12-04 (sleeve image: "sửa cái này", after "dạng áo 3 lỗ"): the cuff becomes a clean open hole like the
    armholes of the sleeveless top: the lining is merged into the sleeve as one dark interior (darkest in its middle), the
    red / skin slivers left at the cuff edge are painted over, the outline of the sleeve stays."""
    a_s, a_l = sl[..., 3] > 128, lin[..., 3] > 128
    ys_ = np.nonzero(a_s | a_l)[0]
    low = yy > ys_.min() + 0.6 * (ys_.max() - ys_.min())
    c_ = sl[..., :3].astype(float)
    sliver = a_s & low & (((c_[..., 0] - c_[..., 1]) > 45) | ((c_[..., 0] > 150) & (c_[..., 2] > 70)))
    hole = nd.binary_fill_holes(nd.binary_closing(a_l | sliver, iterations=3)) & ~(a_s & ~sliver & (c_.mean(2) > 75) & low & False)
    hole &= nd.binary_fill_holes(nd.binary_closing(a_s | a_l, iterations=4))
    dist = nd.distance_transform_edt(hole)
    k = np.clip(dist / max(dist.max(), 1), 0, 1)[..., None]
    base = np.median(SRC[(a_s & ~low) & (SRC.mean(2) < 70)], axis=0)            # the sleeve's dark cloth
    inner = base * (0.75 - 0.45 * k)                                               # darker toward the middle of the hole
    out = sl.copy().astype(float)
    out[..., :3] = np.where(hole[..., None], inner, out[..., :3])
    out[..., 3] = np.where(hole, 255, out[..., 3])
    return out.astype(np.uint8)


P.pop("sleeve_lining"); P.pop("sleeve_far_lining")
# close_cuff left a bitten, unevenly shaded cuff -> ChatGPT fixed only the cuffs on an image of the two sleeves as cut here
# (gen/sleeves_in.png, same canvas): L_sleeves_cuff = both sleeves with a clean elliptical opening + dark lining
c, a = matte(rgb("L_sleeves_cuff.png"))
s_near, s_far = pieces(a, 2, 500, 2)
P["sleeve_near"], P["sleeve_far_cuff"] = rgba(c, a, s_near), rgba(c, a, s_far)

# kimono top = sleeveless "áo 3 lỗ" (art lead 2026-12-04: "đổi vạt áo thành dạng áo 3 lỗ"): ChatGPT's sleeveless body
# L_top_nosleeve (crossed front, inner collar, sash, rounded armholes); both sleeves are separate parts. Its kimono hangs
# below the sash: dark cloth lower than the short top (L_top_short) is dropped (the white sash ends stay).
short_bottom = np.array([np.nonzero(P["top"][:, x, 3] > 128)[0].max() if (P["top"][:, x, 3] > 128).any() else -1 for x in range(W)])
short_bottom = nd.maximum_filter1d(short_bottom, 15)
c, a = matte(rgb("L_top_nosleeve.png"))
top = rgba(c, a, np.any(pieces(a, 6, 200, grow=3), axis=0))
dark = c.mean(2) < 150
top[..., 3] = np.where(dark & (yy > short_bottom[None, :] + 2), 0, top[..., 3]).astype(np.uint8)
P["top"] = top
# the far sleeve hangs behind the body: keep only what the sleeveless top does not cover (cut along the armhole), drawn
# behind the top
# behind the top. Visible part = concept pixels; the part under the top = the complete sleeve of the sleeved arms layer,
# so the whole sleeve exists when the arm moves.
hidden = nd.binary_erosion(P["top"][..., 3] > 128, iterations=3)
gpt_far = arm_far & ~((r_ > 170) & (g_ > 130) & (b_ > 90) & (r_ - b_ > 40)) & (ca.mean(2) < 150)   # dark sleeve cloth only
gpt_far = np.any(pieces(gpt_far.astype(float), 1, 300), axis=0)
vis = (P["sleeve_far"][..., 3] > 0) & ~hidden & ~(SRC.min(2) > 215)
full_far = nd.binary_fill_holes(vis | (gpt_far & hidden) | (gpt_far & nd.binary_dilation(vis, iterations=4)))
full_far = np.any(pieces(full_far.astype(float), 1, 300), axis=0)
col = np.where(vis[..., None], SRC, ca)
P["sleeve_far"] = np.dstack([col, full_far * 255]).astype(np.uint8)
P["sleeve_far"] = P.pop("sleeve_far_cuff")                     # the cuff-fixed far sleeve (made from this one, see above)

# hair front / back (art lead 2026-12-04: "tóc tách ra làm tóc trước và tóc sau"): ChatGPT drew the back hair complete
# (behind the skull + ponytail, L_hair_back). Front = the visible hair over the bald head (face silhouette + 4 px)
# plus the locks the back hair does not have; it is cut from the visible hair layer, so it matches the concept.
c, a = matte(rgb("L_hair_back.png"), False)
P["hair_back"] = rgba(c, a, np.any(pieces(a, 8, 200, grow=4), axis=0))
# front: cutting the visible hair along the head left a hard round edge and loose bits -> ChatGPT drew the front hair as one
# clean piece (top + bangs + side locks, L_hair_front)
c, a = matte(rgb("L_hair_front2.png"), False)   # v2: + temple hair behind the ear (no bare scalp), ear left uncovered
P["hair_front"] = rgba(c, a, np.any(pieces(a, 8, 150, grow=4), axis=0))

# draw order front -> back; feet (sock + sandal = the boots gear piece) over the legs, under the hakama
# bare arms (art lead: "vẽ lại 2 tay nhưng không có áo, tôi sẽ dùng mask để đè lớp thân lên"): the top with its sleeves is in front
FRONT = ["hair_front", "eye_open_R", "eye_open_L", "mouth", "sleeve_near", "top", "arm_sword", "dao", "sleeve_far", "arm_free", "face", "hair_back", "hakama"]
FEET = [["legs"]]


def compose(order):
    out = np.full((H, W, 3), 255.0)
    for n in reversed(order):
        a = P[n][..., 3:4] / 255.0
        out = out * (1 - a) + P[n][..., :3] * a
    return out


best = min(FEET, key=lambda f: np.abs(compose(FRONT + f) - SRC).mean())
ORDER = FRONT + best
rec = compose(ORDER)
diff = np.abs(rec - SRC).mean(2)
print(f"recompose mean diff {diff.mean():.2f}/255, px > 40: {(diff > 40).sum()}, feet order {best}")

meta = {"canvas": [W, H], "facing": "left (as the concept; mirror in Spine / Unity)", "order_front_to_back": ORDER, "parts": {}}
for n in ORDER:
    ys, xs = np.nonzero(P[n][..., 3] > 8)
    x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
    Image.fromarray(P[n][y0:y1, x0:x1]).save(OUT / f"{n}.png")
    meta["parts"][n] = {"x": int(x0), "y": int(y0), "w": int(x1 - x0), "h": int(y1 - y0)}
for n in ("eye_closed_R", "eye_closed_L"):         # alternative attachments of the eye slots (not drawn in the recompose)
    ys, xs = np.nonzero(P[n][..., 3] > 8)
    x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
    Image.fromarray(P[n][y0:y1, x0:x1]).save(OUT / f"{n}.png")
    meta["parts"][n] = {"x": int(x0), "y": int(y0), "w": int(x1 - x0), "h": int(y1 - y0), "alt_of": n.replace("closed", "open")}
(OUT / "parts.json").write_text(json.dumps(meta, indent=1, ensure_ascii=False))

# checks
dv = np.clip(diff * 3, 0, 255).astype(np.uint8)
Image.fromarray(np.hstack([SRC, rec, np.dstack([dv] * 3)]).astype(np.uint8)).resize((W * 3 // 2, H // 2)).save(CHK / "recompose.png")


def checker(w, h, s=12):
    y, x = np.mgrid[0:h, 0:w]
    v = np.where(((x // s) + (y // s)) % 2, 205, 245)
    return np.dstack([v] * 3).astype(float)


cells, cw, ch = [], 300, 420
for n in ORDER + ["eye_closed_R", "eye_closed_L"]:
    im = Image.open(OUT / f"{n}.png")
    im.thumbnail((cw - 20, ch - 40))
    bg = Image.fromarray(checker(cw, ch).astype(np.uint8))
    bg.paste(im, ((cw - im.width) // 2, 30 + (ch - 40 - im.height) // 2), im)
    ImageDraw.Draw(bg).text((8, 8), n, fill=(0, 0, 0))
    cells.append(bg)
cols = 6
sheet = Image.new("RGB", (cw * cols, ch * ((len(cells) + cols - 1) // cols)), "white")
for i, c in enumerate(cells):
    sheet.paste(c, ((i % cols) * cw, (i // cols) * ch))
sheet.save(CHK / "sheet.png")
