"""Hero wanderer cut-out rig: setup pose + Spine JSON + preview render.

usage (from Docs/UI/hero-concept/anim/):
  python3 rig.py preview            -> ../generated/rig_preview.png (setup pose next to the approved concept)
  python3 rig.py json <out_dir>      -> <out_dir>/hero_wanderer.json + images/ (for Spine CLI import)

Coordinates: Spine world units = parts-sheet pixels, y up, origin between the feet.
Setup bones have no rotation; each part's world centre / rotation is given here, attachment offsets are derived.
"""
import json
import math
import shutil
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent

# bone: (parent, world x, world y)
BONES = {
    "root": (None, 0, 0),
    "hip": ("root", 0, 430),
    "thigh_L": ("hip", -58, 430), "shin_L": ("thigh_L", -62, 215),
    "thigh_R": ("hip", 58, 430), "shin_R": ("thigh_R", 62, 215),
    "hem_L": ("hip", -60, 500), "hem_R": ("hip", 70, 500),
    "torso": ("hip", 0, 470),
    "chest": ("torso", 0, 620),
    "scarf_tail": ("chest", 60, 715),
    "neck": ("chest", 5, 712),
    "head": ("neck", 5, 760),
    "ponytail": ("head", 45, 1000),
    "upperarm_R": ("chest", -100, 690), "forearm_R": ("upperarm_R", -205, 545), "hand_R": ("forearm_R", -178, 765),
    "weapon": ("hand_R", -178, 765),
    "upperarm_L": ("chest", 100, 690), "forearm_L": ("upperarm_L", 122, 520), "hand_L": ("forearm_L", 138, 365),
}

# slot (draw order back -> front): (bone, attachment file stem, world centre x, y, rotation deg CCW)
PARTS = [
    ("scarf_tail", "scarf_tail", "scarf_tail", 200, 700, 0),
    ("ponytail", "ponytail", "ponytail", 60, 1040, 0),
    ("hair_back", "head", "hair_back", 12, 905, 0),
    ("weapon", "weapon", "weapon_dadao", -16, 809, 15),
    ("upperarm_L", "upperarm_L", "upperarm_L", 118, 605, 8),
    ("forearm_L", "forearm_L", "forearm_L", 132, 445, 4),
    ("fist_L", "hand_L", "fist_L", 140, 355, 0),
    ("shin_boot_L", "shin_L", "shin_boot_L", -64, 116, 0),
    ("shin_boot_R", "shin_R", "shin_boot_R", 64, 116, 0),
    ("thigh_L", "thigh_L", "thigh_L", -58, 305, 0),
    ("thigh_R", "thigh_R", "thigh_R", 58, 305, 0),
    ("hips", "hip", "hips", 0, 420, 0),
    ("hem_L", "hem_L", "hem_L", -62, 395, 0),
    ("hem_R", "hem_R", "hem_R", 66, 395, 0),
    ("torso", "chest", "torso", 0, 590, 0),
    ("belt_gourd", "hip", "belt_gourd", 25, 462, 0),
    ("upperarm_R", "upperarm_R", "upperarm_R", -150, 620, -35),
    ("forearm_R", "forearm_R", "forearm_R", -195, 650, 185),
    ("scarf_neck", "neck", "scarf_neck", 5, 725, 0),
    ("head", "head", "head", 10, 860, 0),
    ("eye_L", "head", "eye_open_L", -59.5, 828.5, 0),
    ("eye_R", "head", "eye_open_R", 26, 846, 0),
    ("hair_front", "head", "hair_front", 5, 905, 0),
    ("hand_R", "hand_R", "hand_grip_R", -178, 772, 0),
]
HEAD_SCALE = 1.35  # head bone scale in setup pose (chibi head); applies to the head bone and its children

EXTRA_ATTACHMENTS = {"eye_L": [("eye_closed_L", -59.5, 822, 0)], "eye_R": [("eye_closed_R", 26, 840, 0)]}


def img(stem):
    return Image.open(HERE / f"{stem}.png").convert("RGBA")


def under_head(bone):
    while bone:
        if bone == "head":
            return True
        bone = BONES[bone][0]
    return False


def render(pose=None, size=(1000, 1500), origin=(500, 1420)):
    """Setup-pose render (pose: optional {bone: (dx, dy, drot)} applied in world space, preview only)."""
    canvas = Image.new("RGBA", size, (0, 0, 0, 0))
    hx, hy = BONES["head"][1], BONES["head"][2]
    for slot, bone, stem, x, y, rot in PARTS:
        im = img(stem)
        if under_head(bone):
            x, y = hx + (x - hx) * HEAD_SCALE, hy + (y - hy) * HEAD_SCALE
            im = im.resize((round(im.width * HEAD_SCALE), round(im.height * HEAD_SCALE)), Image.LANCZOS)
        im = im.rotate(rot, expand=True, resample=Image.BICUBIC)
        cx, cy = origin[0] + x, origin[1] - y
        canvas.alpha_composite(im, (int(cx - im.width / 2), int(cy - im.height / 2)))
    return canvas


def preview():
    rig = render()
    bb = rig.getbbox()
    rig = rig.crop(bb)
    ref = Image.open(HERE.parent / "generated" / "hero_wanderer_b4_final_cut.png").convert("RGBA")
    h = 1000
    rig = rig.resize((int(rig.width * h / rig.height), h), Image.LANCZOS)
    ref = ref.resize((int(ref.width * h / ref.height), h), Image.LANCZOS)
    s = Image.new("RGBA", (rig.width + ref.width + 30, h), (255, 255, 255, 255))
    s.alpha_composite(rig, (0, 0)); s.alpha_composite(ref, (rig.width + 30, 0))
    s.convert("RGB").save(HERE.parent / "generated" / "rig_preview.png")
    print("bbox", bb)


def key(t, v, nxt=None):
    k = {"time": round(t, 4)}
    k.update(v)
    return k


def ease_rotate(points):
    """points [(t, value)] -> rotate timeline with ease-in-out curves."""
    out = []
    for i, (t, v) in enumerate(points):
        k = {"time": round(t, 4), "value": v}
        if i + 1 < len(points):
            t1, v1 = points[i + 1]
            d = t1 - t
            k["curve"] = [t + d / 3, v, t1 - d / 3, v1]
        out.append(k)
    return out


def ease_translate(points):
    out = []
    for i, (t, x, y) in enumerate(points):
        k = {"time": round(t, 4), "x": x, "y": y}
        if i + 1 < len(points):
            t1, x1, y1 = points[i + 1]
            d = t1 - t
            k["curve"] = [t + d / 3, x, t1 - d / 3, x1, t + d / 3, y, t1 - d / 3, y1]
        out.append(k)
    return out


def animations():
    A = {}
    # idle: 2 s breathing loop, scarf / hair / ponytail follow-through, one blink.
    T = 2.0
    A["idle"] = {
        "bones": {
            "hip": {"translate": ease_translate([(0, 0, 0), (T / 2, 0, -6), (T, 0, 0)])},
            "chest": {"rotate": ease_rotate([(0, 0), (T / 2, 1.5), (T, 0)]),
                      "scale": [{"time": 0, "x": 1, "y": 1, "curve": [T / 6, 1, T / 3, 1, T / 6, 1, T / 3, 1.02]},
                                {"time": T / 2, "x": 1, "y": 1.02, "curve": [2 * T / 3, 1, 5 * T / 6, 1, 2 * T / 3, 1.02, 5 * T / 6, 1]},
                                {"time": T, "x": 1, "y": 1}]},
            "head": {"rotate": ease_rotate([(0, 0), (T / 2 + 0.15, -2), (T, 0)])},
            "upperarm_R": {"rotate": ease_rotate([(0, 0), (T / 2, -2), (T, 0)])},
            "forearm_R": {"rotate": ease_rotate([(0, 0), (T / 2, 3), (T, 0)])},
            "upperarm_L": {"rotate": ease_rotate([(0, 0), (T / 2, 2.5), (T, 0)])},
            "forearm_L": {"rotate": ease_rotate([(0, 0), (T / 2, -3), (T, 0)])},
            "scarf_tail": {"rotate": ease_rotate([(0, 0), (T / 4, 4), (3 * T / 4, -4), (T, 0)])},
            "ponytail": {"rotate": ease_rotate([(0, 0), (T / 2 + 0.25, 5), (T, 0)])},
            "hem_L": {"rotate": ease_rotate([(0, 0), (T / 2 + 0.2, -2), (T, 0)])},
            "hem_R": {"rotate": ease_rotate([(0, 0), (T / 2 + 0.2, 2), (T, 0)])},
        },
        "slots": {
            "eye_L": {"attachment": [{"time": 0, "name": "eye_open_L"}, {"time": 1.4, "name": "eye_closed_L"}, {"time": 1.5, "name": "eye_open_L"}]},
            "eye_R": {"attachment": [{"time": 0, "name": "eye_open_R"}, {"time": 1.4, "name": "eye_closed_R"}, {"time": 1.5, "name": "eye_open_R"}]},
        },
    }
    # attack: 0.9 s. The hero faces -x (art faces left; flip scaleX in game). Lift the blade further back
    # (anticipation), overhead chop through the top to the front-low (-x), hold, recover.
    a = [0, 0.25, 0.38, 0.5, 0.9]
    A["attack"] = {
        "bones": {
            "hip": {"translate": ease_translate([(a[0], 0, 0), (a[1], 15, -10), (a[2], -45, -22), (a[3], -48, -24), (a[4], 0, 0)])},
            "chest": {"rotate": ease_rotate([(a[0], 0), (a[1], -8), (a[2], 14), (a[3], 16), (a[4], 0)])},
            "head": {"rotate": ease_rotate([(a[0], 0), (a[1], -4), (a[2], 6), (a[3], 6), (a[4], 0)])},
            "upperarm_R": {"rotate": ease_rotate([(a[0], 0), (a[1], -35), (a[2], 95), (a[3], 100), (a[4], 0)])},
            "forearm_R": {"rotate": ease_rotate([(a[0], 0), (a[1], -15), (a[2], 45), (a[3], 48), (a[4], 0)])},
            "weapon": {"rotate": ease_rotate([(a[0], 0), (a[1], -15), (a[2], 50), (a[3], 55), (a[4], 0)])},
            "upperarm_L": {"rotate": ease_rotate([(a[0], 0), (a[1], 20), (a[2], -25), (a[3], -25), (a[4], 0)])},
            "thigh_L": {"rotate": ease_rotate([(a[0], 0), (a[1], 3), (a[2], -12), (a[3], -12), (a[4], 0)])},
            "thigh_R": {"rotate": ease_rotate([(a[0], 0), (a[1], -4), (a[2], 10), (a[3], 10), (a[4], 0)])},
            "scarf_tail": {"rotate": ease_rotate([(a[0], 0), (a[1], 8), (a[2], -10), (a[3] + 0.1, -14), (a[4], 0)])},
            "ponytail": {"rotate": ease_rotate([(a[0], 0), (a[1], 6), (a[2] + 0.05, -14), (a[4], 0)])},
        },
    }
    # hit: 0.45 s knock-back away from the foe (+x), lean back, eyes shut.
    h = [0, 0.08, 0.2, 0.45]
    A["hit"] = {
        "bones": {
            "hip": {"translate": ease_translate([(h[0], 0, 0), (h[1], 30, 0), (h[2], 36, -4), (h[3], 0, 0)])},
            "chest": {"rotate": ease_rotate([(h[0], 0), (h[1], -10), (h[2], -8), (h[3], 0)])},
            "head": {"rotate": ease_rotate([(h[0], 0), (h[1], -12), (h[2], -9), (h[3], 0)])},
            "upperarm_L": {"rotate": ease_rotate([(h[0], 0), (h[1], 15), (h[3], 0)])},
            "scarf_tail": {"rotate": ease_rotate([(h[0], 0), (h[1] + 0.05, 10), (h[3], 0)])},
        },
        "slots": {
            "eye_L": {"attachment": [{"time": 0, "name": "eye_closed_L"}, {"time": h[2], "name": "eye_open_L"}]},
            "eye_R": {"attachment": [{"time": 0, "name": "eye_closed_R"}, {"time": h[2], "name": "eye_open_R"}]},
        },
    }
    return A


def spine_json(out_dir):
    out = Path(out_dir)
    (out / "images").mkdir(parents=True, exist_ok=True)
    bones = []
    for name, (parent, x, y) in BONES.items():
        b = {"name": name}
        if parent:
            px, py = BONES[parent][1], BONES[parent][2]
            b.update(parent=parent, x=x - px, y=y - py)
        if name == "head":
            b.update(scaleX=HEAD_SCALE, scaleY=HEAD_SCALE)
        bones.append(b)
    slots, skin = [], {}
    stems = set()

    def att(bone, stem, x, y, rot):
        w, h = img(stem).size
        bx, by = BONES[bone][1], BONES[bone][2]
        stems.add(stem)
        return {"x": round(x - bx, 2), "y": round(y - by, 2), "rotation": rot, "width": w, "height": h}

    for slot, bone, stem, x, y, rot in PARTS:
        slots.append({"name": slot, "bone": bone, "attachment": stem})
        skin.setdefault(slot, {})[stem] = att(bone, stem, x, y, rot)
        for s2, x2, y2, r2 in EXTRA_ATTACHMENTS.get(slot, []):
            skin[slot][s2] = att(bone, s2, x2, y2, r2)
    for s in stems:
        shutil.copy(HERE / f"{s}.png", out / "images" / f"{s}.png")
    data = {
        "skeleton": {"spine": "4.2.00", "x": -300, "y": 0, "width": 600, "height": 1150, "images": "./images/", "audio": ""},
        "bones": bones, "slots": slots,
        "skins": [{"name": "default", "attachments": skin}],
        "animations": animations(),
    }
    (out / "hero_wanderer.json").write_text(json.dumps(data, indent=1))
    print("wrote", out / "hero_wanderer.json", len(bones), "bones", len(slots), "slots")


if __name__ == "__main__":
    if sys.argv[1] == "preview":
        preview()
    else:
        spine_json(sys.argv[2])
