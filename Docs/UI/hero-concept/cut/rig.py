"""Spine rig v2 built from parts cut straight out of the approved concept (cut/full/*.png).

Setup pose = the concept itself (every part stays where it was cut, no rotation). Bones sit on the joints.
usage (from Docs/UI/hero-concept/):
  python3 cut/rig.py json spine/json          -> spine/json/hero_wanderer.json + images/
  uv run --no-project --with psd-tools --with pillow python -I cut/rig.py psd spine/hero_wanderer_setup.psd
Animations are reused from anim/rig.py (same bone names) plus a hair sway.
"""
import json
import shutil
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "anim"))
import rig as rig_v1  # noqa: E402  (animations + curve helpers)

META = json.load(open(HERE.parent / "parts" / "parts.json"))
W, H = META["canvas"]
ORIGIN = (447, 1745)  # concept px of the skeleton origin (between the feet, on the ground)

# bone: (parent, concept px x, y)   -- joints read off the concept
BONES = {
    "root": (None, 447, 1745),
    "hip": ("root", 400, 1100),
    "thigh_L": ("hip", 300, 1160), "shin_L": ("thigh_L", 255, 1420),
    "thigh_R": ("hip", 500, 1160), "shin_R": ("thigh_R", 505, 1435),
    "hem_L": ("hip", 260, 1140), "hem_R": ("hip", 430, 1140),
    "torso": ("hip", 400, 1080),
    "chest": ("torso", 400, 950),
    "scarf_tail": ("chest", 600, 830),
    "neck": ("chest", 440, 830),
    "head": ("neck", 440, 790),
    "hair": ("head", 430, 520),
    "ponytail": ("head", 600, 300),
    "upperarm_R": ("chest", 290, 900), "forearm_R": ("upperarm_R", 210, 1020), "hand_R": ("forearm_R", 175, 862),
    "weapon": ("hand_R", 180, 820),
    "upperarm_L": ("chest", 540, 900), "forearm_L": ("upperarm_L", 610, 1050), "hand_L": ("forearm_L", 640, 1185),
}
# slot -> (bone, default attachment, extra attachments)
SLOT_BONE = {
    "hand_R": "hand_R", "forearm_R": "forearm_R", "upperarm_R": "upperarm_R", "ponytail": "ponytail", "hair": "hair",
    "eye_L": "head", "eye_R": "head", "head": "head", "scarf_neck": "neck", "weapon": "weapon", "fist_L": "hand_L",
    "forearm_L": "forearm_L", "belt_gourd": "hip", "torso": "chest", "upperarm_L": "upperarm_L", "hem_L": "hem_L",
    "hem_R": "hem_R", "thigh_L": "thigh_L", "thigh_R": "thigh_R", "shin_L": "shin_L", "shin_R": "shin_R",
    "scarf_tail": "scarf_tail",
}
ATTS = {"eye_L": ["eye_open_L", "eye_closed_L"], "eye_R": ["eye_open_R", "eye_closed_R"]}
_o = [{"eye_open_L": "eye_L", "eye_open_R": "eye_R"}.get(n, n) for n in META["order_front_to_back"] if "closed" not in n]
ORDER_BACK_TO_FRONT = list(reversed(_o))


def sx(px):
    return px - ORIGIN[0]


def sy(py):
    return ORIGIN[1] - py


def part_img(stem):
    im = Image.open(HERE / "final" / f"{stem}.png")
    bb = im.getbbox()
    return im.crop(bb), bb


def spine_json(out_dir):
    out = Path(out_dir); (out / "images").mkdir(parents=True, exist_ok=True)
    bones = []
    for n, (p, x, y) in BONES.items():
        b = {"name": n}
        if p:
            b.update(parent=p, x=sx(x) - sx(BONES[p][1]), y=sy(y) - sy(BONES[p][2]))
        bones.append(b)
    slots, skin = [], {}
    for slot in ORDER_BACK_TO_FRONT:
        bone = SLOT_BONE[slot]; stems = ATTS.get(slot, [slot])
        slots.append({"name": slot, "bone": bone, "attachment": stems[0]})
        for st in stems:
            im, (x0, y0, x1, y1) = part_img(st)
            im.save(out / "images" / f"{st}.png")
            cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
            skin.setdefault(slot, {})[st] = {"x": round(sx(cx) - sx(BONES[bone][1]), 2), "y": round(sy(cy) - sy(BONES[bone][2]), 2),
                                            "width": im.width, "height": im.height}
    A = rig_v1.animations()
    T = 2.0
    A["idle"]["bones"]["hair"] = {"rotate": rig_v1.ease_rotate([(0, 0), (T / 2 + 0.2, 1.5), (T, 0)])}
    A["attack"]["bones"]["hair"] = {"rotate": rig_v1.ease_rotate([(0, 0), (0.25, 2), (0.43, -4), (0.9, 0)])}
    A["hit"]["bones"]["hair"] = {"rotate": rig_v1.ease_rotate([(0, 0), (0.12, 4), (0.45, 0)])}
    data = {"skeleton": {"spine": "4.2.00", "x": sx(0), "y": 0, "width": W, "height": H, "images": "./images/", "audio": ""},
            "bones": bones, "slots": slots, "skins": [{"name": "default", "attachments": skin}], "animations": A}
    (out / "hero_wanderer.json").write_text(json.dumps(data, indent=1))
    print("wrote", out / "hero_wanderer.json", len(bones), "bones", len(slots), "slots")


def psd(out):
    from psd_tools import PSDImage
    from psd_tools.api.layers import Group, PixelLayer
    doc = PSDImage.new("RGBA", (W, H))
    for slot in ORDER_BACK_TO_FRONT:
        stems = ATTS.get(slot, [slot])
        if len(stems) == 1:
            im, (x0, y0, _, _) = part_img(stems[0])
            PixelLayer.frompil(im, doc, stems[0], y0, x0)
        else:
            g = Group.new(doc, f"{slot} [slot]", open_folder=True)
            for i, st in enumerate(reversed(stems)):
                im, (x0, y0, _, _) = part_img(st)
                lay = PixelLayer.frompil(im, g, st, y0, x0)
                lay.visible = st == stems[0]
    doc.save(out)
    doc.composite().save(Path(out).with_name(Path(out).stem + "_preview.png"))
    print("saved", out, doc.size)


if __name__ == "__main__":
    {"json": spine_json, "psd": psd}[sys.argv[1]](sys.argv[2])
