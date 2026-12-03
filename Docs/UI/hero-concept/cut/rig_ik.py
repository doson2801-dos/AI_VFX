"""Spine rig v3 = rig v2 (cut/rig.py) + limb bones laid along the limbs (rotation + length) + leg IK.

Bones that point along a limb: thigh/shin (hip->knee->ankle), upperarm/forearm (shoulder->elbow->wrist).
Hands, weapon and the rest keep world rotation 0, so the reused animations (rotate keys = offsets from setup)
still read the same. Leg IK: ik_foot_L / ik_foot_R targets under root at the ankles (feet stay planted when the
hip moves). Attachments are re-expressed in the rotated bone space, so the setup pose = the concept, unchanged.
usage (from Docs/UI/hero-concept/):
  python3 cut/rig_ik.py spine/rig_json            -> hero_wanderer.json + images/
  python3 cut/rig_ik.py spine/rig_test --test     -> same + animation "test_pose" (crouch, bent elbows) for checking
"""
import json
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
import importlib.util  # noqa: E402
_spec = importlib.util.spec_from_file_location("rig_v2", HERE / "rig.py")
v2 = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(v2)

# joint -> next joint the bone points at (concept px); length = distance
AIM = {
    "thigh_L": (255, 1420), "shin_L": (262, 1605),
    "thigh_R": (505, 1435), "shin_R": (528, 1612),
    "upperarm_R": (210, 1020), "forearm_R": (175, 862),
    "upperarm_L": (610, 1050), "forearm_L": (640, 1185),
    "hand_R": None, "hand_L": None,
}
TIP_LEN = {"hand_R": 60, "hand_L": 60, "weapon": 300, "head": 260, "neck": 40, "hip": 60, "torso": 120, "chest": 110}
IK = {"L": ("thigh_L", "shin_L", (262, 1605)), "R": ("thigh_R", "shin_R", (528, 1612))}


def world():
    """world (x, y, rot) in Spine space for every bone"""
    out = {}
    for n, (p, x, y) in v2.BONES.items():
        rot = 0.0
        if AIM.get(n):
            ax, ay = AIM[n]
            rot = math.degrees(math.atan2(v2.sy(ay) - v2.sy(y), v2.sx(ax) - v2.sx(x)))
        out[n] = (v2.sx(x), v2.sy(y), rot)
    return out


def to_local(px, py, prot, x, y):
    c, s = math.cos(math.radians(-prot)), math.sin(math.radians(-prot))
    dx, dy = x - px, y - py
    return dx * c - dy * s, dx * s + dy * c


def build(out_dir, test=False):
    out = Path(out_dir)
    v2.spine_json(out)                                    # writes images + v2 json, we re-express it
    data = json.loads((out / "hero_wanderer.json").read_text())
    W = world()
    bones = []
    for n, (p, x, y) in v2.BONES.items():
        wx, wy, wr = W[n]
        b = {"name": n}
        if p:
            px, py, pr = W[p]
            lx, ly = to_local(px, py, pr, wx, wy)
            b.update(parent=p, x=round(lx, 2), y=round(ly, 2))
            if round(wr - pr, 2):
                b["rotation"] = round(wr - pr, 2)
        if AIM.get(n):
            ax, ay = AIM[n]
            b["length"] = round(math.hypot(v2.sx(ax) - wx, v2.sy(ay) - wy), 2)
        elif n in TIP_LEN:
            b["length"] = TIP_LEN[n]
        bones.append(b)
    for side, (_, _, (ax, ay)) in IK.items():
        bones.append({"name": f"ik_foot_{side}", "parent": "root", "x": v2.sx(ax), "y": v2.sy(ay), "color": "ff3f00ff"})
    data["bones"] = bones
    # attachments: v2 stored them relative to an unrotated bone at the same origin -> rotate into bone space
    for slot, atts in data["skins"][0]["attachments"].items():
        bone = v2.SLOT_BONE[slot]
        wx, wy, wr = W[bone]
        for a in atts.values():
            lx, ly = to_local(0, 0, wr, a["x"], a["y"])
            a["x"], a["y"] = round(lx, 2), round(ly, 2)
            if wr:
                a["rotation"] = round(-wr, 2)
    data["ik"] = [{"name": f"leg_{s}", "order": i, "bones": [t, sh], "target": f"ik_foot_{s}", "bendPositive": s == "R"}
                  for i, (s, (t, sh, _)) in enumerate(IK.items())]
    for an in data["animations"].values():               # thigh rotate keys are overridden by IK: drop them
        for s in "LR":
            an["bones"].pop(f"thigh_{s}", None)
    if test:
        data["animations"]["test_pose"] = {"bones": {
            "hip": {"translate": [{"time": 0}, {"time": 0.5, "y": -70, "x": 25}, {"time": 1}]},
            "forearm_R": {"rotate": [{"time": 0}, {"time": 0.5, "value": -45}, {"time": 1}]},
            "forearm_L": {"rotate": [{"time": 0}, {"time": 0.5, "value": 50}, {"time": 1}]},
            "upperarm_L": {"rotate": [{"time": 0}, {"time": 0.5, "value": 30}, {"time": 1}]},
            "upperarm_R": {"rotate": [{"time": 0}, {"time": 0.5, "value": -25}, {"time": 1}]},
        }}
    (out / "hero_wanderer.json").write_text(json.dumps(data, indent=1))
    print("rig v3:", len(bones), "bones,", len(data["slots"]), "slots, ik", [k["name"] for k in data["ik"]])


if __name__ == "__main__":
    build(sys.argv[1], "--test" in sys.argv)
