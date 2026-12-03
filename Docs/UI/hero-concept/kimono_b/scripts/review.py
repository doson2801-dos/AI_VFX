"""Review sheet for the split parts (before rigging): checker background, name, source (ChatGPT redraw vs cut from the
source image), planned pivot (bone joint), plus the recompose next to the source with the deviation.
usage (from kimono_b/): uv run --no-project --with pillow --with numpy python -I scripts/review.py
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "scripts"))
from rig import B, SLOT_BONE  # noqa: E402  (planned bones / pivots)

PJ = json.load(open(ROOT / "parts" / "parts.json"))
SRC_TAG = {n: "GPT vẽ bù" for n in PJ["parts"]}
SRC_TAG.update({"hair_front": "cắt từ gốc", "sash_tail": "cắt từ gốc", "charm": "cắt từ gốc"})
FROM = {"face": "L_face_bald", "hair_back": "L_hair", "ponytail": "L_hair", "eye_open_L": "L_eyes_mouth",
        "eye_open_R": "L_eyes_mouth", "mouth": "L_eyes_mouth", "eye_closed_L": "L_eyes_closed",
        "eye_closed_R": "L_eyes_closed", "dao": "L_dao", "torso": "L_body", "pelvis": "L_body"}
for s in "RL":
    for k in ("upperarm", "forearm", "hand"):
        FROM[f"{k}_{s}"] = "L_arms"
    FROM[f"thigh_{s}"] = FROM[f"shin_{s}"] = "L_legs"
F = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
f1, f2 = ImageFont.truetype(F.replace("Sans", "Sans-Bold"), 15), ImageFont.truetype(F, 13)


def checker(w, h, s=10):
    a = (np.indices((h, w)) // s).sum(0) % 2
    v = np.where(a[..., None], 205, 235).astype(np.uint8)
    return Image.fromarray(np.repeat(v, 3, 2)).convert("RGBA")


groups = [["hair_back", "hair_front", "ponytail", "face", "eye_open_R", "eye_open_L", "eye_closed_R", "eye_closed_L", "mouth"],
          ["torso", "pelvis", "sash_tail", "charm", "dao"],
          ["upperarm_R", "forearm_R", "hand_R", "upperarm_L", "forearm_L", "hand_L"],
          ["thigh_R", "shin_R", "thigh_L", "shin_L"]]
gap, lab = 26, 62
rows = []
for g in groups:
    ims = [Image.open(ROOT / "parts" / f"{n}.png") for n in g]
    cw = [max(i.width, 120) for i in ims]
    rw = sum(cw) + gap * (len(ims) + 1); rh = max(i.height for i in ims) + lab + 2 * gap
    r = Image.new("RGBA", (rw, rh), (250, 250, 250, 255)); d = ImageDraw.Draw(r); x = gap
    top = max(i.height for i in ims)
    for n, i, w in zip(g, ims, cw):
        r.alpha_composite(checker(i.width, i.height), (x, gap)); r.alpha_composite(i, (x, gap))
        # planned pivot = the slot bone's joint, in this part's crop
        p = PJ["parts"][n]; bone = SLOT_BONE[n]; _, bx, by, _, _ = B[bone]
        px, py = bx - p["x"], by - p["y"]
        if 0 <= px <= i.width and 0 <= py <= i.height:
            d.ellipse([x + px - 5, gap + py - 5, x + px + 5, gap + py + 5], outline=(230, 0, 0), width=2)
        tag = SRC_TAG[n]
        d.text((x, gap + top + 6), n, fill=(30, 30, 30), font=f1)
        d.text((x, gap + top + 24), tag + (f" ({FROM[n]})" if n in FROM else ""), fill=(0, 110, 200) if "GPT" in tag else (200, 90, 0), font=f2)
        d.text((x, gap + top + 40), f"pivot: {bone} ({bx},{by})", fill=(120, 120, 120), font=f2)
        x += w + gap
    rows.append(r)
W_ = max(r.width for r in rows)
head = Image.new("RGBA", (W_, 50), (250, 250, 250, 255))
ImageDraw.Draw(head).text((gap, 14), "Kimono B: 24 bộ phận (xanh = GPT vẽ bù từ lớp L_*, cam = cắt từ ảnh gốc; vòng đỏ = pivot dự kiến)", fill=(30, 30, 30), font=f1)
sheet = Image.new("RGBA", (W_, 50 + sum(r.height for r in rows)), (250, 250, 250, 255)); sheet.alpha_composite(head, (0, 0)); y = 50
for r in rows:
    sheet.alpha_composite(r, (0, y)); y += r.height
sheet.convert("RGB").save(ROOT / "generated" / "review_parts_sheet.png")

# recompose vs source (+ deviation inside the character)
src = np.asarray(Image.open(ROOT / "generated" / "kb_white.png").convert("RGB")).astype(float)
comp = Image.new("RGBA", (670, 1006), "white")
for n in PJ["order_back_to_front"]:
    if "closed" not in n:
        comp.alpha_composite(Image.open(ROOT / "parts_full" / f"{n}.png"))
c = np.asarray(comp.convert("RGB")).astype(float)
fgm = src.min(2) < 240
dd = np.abs(c - src).mean(2)
mean_in, big = dd[fgm].mean(), (dd[fgm] > 40).mean() * 100
heat = np.clip(dd * 3, 0, 255).astype(np.uint8)
hm = Image.fromarray(np.dstack([heat, np.zeros_like(heat), np.zeros_like(heat)]))
out = Image.new("RGB", (670 * 3 + 40, 1006 + 60), "white")
out.paste(Image.open(ROOT / "generated" / "kb_white.png").convert("RGB"), (0, 60)); out.paste(comp.convert("RGB"), (690, 60)); out.paste(hm, (1380, 60))
d = ImageDraw.Draw(out)
d.text((10, 10), "ảnh gốc (kimono_swordsman_b_dao.png)", fill=(30, 30, 30), font=f1)
d.text((700, 10), "ghép lại từ 24 bộ phận", fill=(30, 30, 30), font=f1)
d.text((1390, 10), f"độ lệch (đỏ = lệch): TB {mean_in:.1f}/255 trong nhân vật, {big:.1f}% px lệch > 40", fill=(30, 30, 30), font=f1)
out.save(ROOT / "generated" / "review_recompose.png")
print(f"deviation in character: mean {mean_in:.1f}/255, {big:.1f}% px > 40")
