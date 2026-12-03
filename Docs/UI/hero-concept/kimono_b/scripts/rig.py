"""Spine rig + 6 animations for the kimono swordsman B (parts from scripts/cut.py).

World units = source px (character ~990 tall), root on the ground between the feet (canvas 400, 990).
Limb / tail bones point at their next joint (rotation + length) so IK and rotate keys bend the right way; every
attachment is re-expressed in its bone's space so the setup pose = the concept. Legs: 2-bone IK (thigh, shin) to
ik_foot_* under root. Extra sway bones: hair, ponytail, sash_tail, charm.
usage (from kimono_b/): python3 scripts/rig.py  -> spine/kimono_b.json + spine/images/
"""
import json
import math
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PJ = json.load(open(ROOT / "parts" / "parts.json"))
OX, OY = 400, 990


def wx(x): return x - OX
def wy(y): return OY - y


# bone: (parent, canvas x, y, aim x, y or None, length if no aim)
B = {
    "root": (None, 400, 990, None, 0),
    "hip": ("root", 405, 600, None, 60),
    "chest": ("hip", 410, 480, None, 120),
    "neck": ("chest", 415, 335, None, 30),
    "head": ("neck", 405, 300, None, 200),
    "hair": ("head", 410, 170, None, 120),
    "ponytail": ("head", 548, 262, (598, 362), 0),
    "upperarm_R": ("chest", 345, 410, (288, 462), 0),
    "forearm_R": ("upperarm_R", 288, 462, (240, 452), 0),
    "hand_R": ("forearm_R", 240, 452, (205, 440), 0),
    "weapon": ("hand_R", 205, 440, (75, 975), 0),
    "upperarm_L": ("chest", 520, 395, (556, 545), 0),
    "forearm_L": ("upperarm_L", 556, 545, (572, 622), 0),
    "hand_L": ("forearm_L", 572, 622, (566, 660), 0),
    "sash": ("hip", 372, 548, None, 30),
    "sash_tail": ("sash", 372, 572, (362, 690), 0),
    "charm": ("hip", 448, 538, (466, 760), 0),
    "thigh_R": ("hip", 330, 640, (305, 790), 0),
    "shin_R": ("thigh_R", 305, 790, (295, 905), 0),
    "thigh_L": ("hip", 478, 640, (497, 790), 0),
    "shin_L": ("thigh_L", 497, 790, (505, 905), 0),
}
IKT = {"R": (295, 905), "L": (505, 905)}
SLOT_BONE = {"thigh_L": "thigh_L", "shin_L": "shin_L", "thigh_R": "thigh_R", "shin_R": "shin_R", "pelvis": "hip",
             "forearm_L": "forearm_L", "upperarm_L": "upperarm_L", "hand_L": "hand_L", "torso": "chest",
             "sash_tail": "sash_tail", "charm": "charm", "ponytail": "ponytail", "hair_back": "hair", "face": "head",
             "eye_open_L": "head", "eye_open_R": "head", "eye_closed_L": "head", "eye_closed_R": "head", "mouth": "head",
             "hair_front": "hair", "forearm_R": "forearm_R", "upperarm_R": "upperarm_R", "dao": "weapon", "hand_R": "hand_R"}
HIDDEN = {"eye_closed_L", "eye_closed_R"}


def world():
    W = {}
    for n, (p, x, y, aim, _) in B.items():
        r = math.degrees(math.atan2(wy(aim[1]) - wy(y), wx(aim[0]) - wx(x))) if aim else 0.0
        W[n] = (wx(x), wy(y), r)
    return W


def to_local(px, py, prot, x, y):
    c, s = math.cos(math.radians(-prot)), math.sin(math.radians(-prot))
    dx, dy = x - px, y - py
    return dx * c - dy * s, dx * s + dy * c


def ease(points, kind="rotate"):
    out = []
    for i, pt in enumerate(points):
        t = pt[0]
        k = {"time": round(t, 4)}
        if kind == "rotate":
            k["value"] = round(pt[1], 2)
        else:
            k["x"], k["y"] = round(pt[1], 2), round(pt[2], 2)
        if i + 1 < len(points):
            n = points[i + 1]; d = n[0] - t
            if kind == "rotate":
                k["curve"] = [t + d / 3, pt[1], n[0] - d / 3, n[1]]
            else:
                k["curve"] = [t + d / 3, pt[1], n[0] - d / 3, n[1], t + d / 3, pt[2], n[0] - d / 3, n[2]]
        out.append(k)
    return out


def R(*pts): return {"rotate": ease(list(pts))}
def T(*pts): return {"translate": ease(list(pts), "t")}


def merge(*ds):
    out = {}
    for d in ds:
        for k, v in d.items():
            out.setdefault(k, {}).update(v)
    return out


def sway(T_, amp, phase=0.0):
    """looping sine-ish rotate: 0 -> +amp -> 0 -> -amp -> 0, shifted by phase (fraction of the loop)"""
    pts = [(0, 0), (0.25, amp), (0.5, 0), (0.75, -amp), (1.0, 0)]
    sh = []
    for f, v in pts:
        sh.append(((f + phase) % 1.0, v))
    sh = sorted(set(sh))
    if sh[0][0] != 0:
        # value at 0 by linear interpolation between the wrapped neighbours
        a, b = sh[-1], (sh[0][0] + 1, sh[0][1])
        v0 = a[1] + (b[1] - a[1]) * ((1 - a[0]) / (b[0] - a[0]))
        sh = [(0, v0)] + sh
    if sh[-1][0] != 1.0:
        sh.append((1.0, sh[0][1]))
    return [(f * T_, v) for f, v in sh]


def anims():
    A = {}
    # idle 1.6 s loop: breathing, soft sway on the extras
    t = 1.6
    A["idle"] = {"bones": merge(
        {"hip": T((0, 0, 0), (t / 2, 0, -6), (t, 0, 0))},
        {"chest": R((0, 0), (t / 2, 1.5), (t, 0))},
        {"head": R((0, 0), (t / 2, -2), (t, 0))},
        {"hair": R(*sway(t, 1.5, 0.1))}, {"ponytail": R(*sway(t, 7, 0.2))},
        {"sash_tail": R(*sway(t, 5, 0.3))}, {"charm": R(*sway(t, 5, 0.4))},
        {"upperarm_L": R((0, 0), (t / 2, 3), (t, 0))}, {"upperarm_R": R((0, 0), (t / 2, -2), (t, 0))},
        {"weapon": R((0, 0), (t / 2, 1.5), (t, 0))}),
        "slots": {"eye_open_L": {"attachment": [{"time": 0, "name": "eye_open_L"}, {"time": 1.2, "name": None}, {"time": 1.3, "name": "eye_open_L"}]},
                  "eye_open_R": {"attachment": [{"time": 0, "name": "eye_open_R"}, {"time": 1.2, "name": None}, {"time": 1.3, "name": "eye_open_R"}]},
                  "eye_closed_L": {"attachment": [{"time": 0, "name": None}, {"time": 1.2, "name": "eye_closed_L"}, {"time": 1.3, "name": None}]},
                  "eye_closed_R": {"attachment": [{"time": 0, "name": None}, {"time": 1.2, "name": "eye_closed_R"}, {"time": 1.3, "name": None}]}}}
    # run 0.667 s loop (8 frames @12): IK feet cycle, body bob + lean, free arm swings, dao trails
    t = 0.667; h = t / 2
    def foot(ph):
        # contact front (x-70) -> pushes back (x+70) on the ground -> lifts and comes forward
        pts = [(0, -70, 0), (0.5, 70, 0), (0.75, 0, 55), (1.0, -70, 0)]
        sh = sorted(((f + ph) % 1.0, x, y) for f, x, y in pts)
        if sh[0][0] != 0:
            a, b = sh[-1], (sh[0][0] + 1, sh[0][1], sh[0][2])
            u = (1 - a[0]) / (b[0] - a[0])
            sh = [(0, a[1] + (b[1] - a[1]) * u, a[2] + (b[2] - a[2]) * u)] + sh
        sh.append((1.0, sh[0][1], sh[0][2]))
        return [(f * t, x, y) for f, x, y in sh]
    A["run"] = {"bones": merge(
        {"ik_foot_R": T(*foot(0.0))}, {"ik_foot_L": T(*foot(0.5))},
        {"hip": T((0, 0, -18), (h / 2, 0, 6), (h, 0, -18), (h + h / 2, 0, 6), (t, 0, -18))},
        {"chest": R((0, 9), (h, 11), (t, 9))}, {"head": R((0, -6), (h, -8), (t, -6))},
        {"upperarm_L": R((0, 35), (h, -30), (t, 35))}, {"forearm_L": R((0, 20), (h, 35), (t, 20))},
        {"upperarm_R": R((0, -12), (h, -20), (t, -12))}, {"weapon": R((0, -25), (h, -32), (t, -25))},
        {"hair": R((0, -3), (h, -5), (t, -3))}, {"ponytail": R((0, -18), (h, -26), (t, -18))},
        {"sash_tail": R((0, 22), (h, 32), (t, 22))}, {"charm": R((0, 18), (h, 30), (t, 18))})}
    # attack 0.75 s: wind-up (dao back over the shoulder), forward diagonal slash, recover
    A["attack"] = {"bones": merge(
        {"upperarm_R": R((0, 0), (0.2, -115), (0.32, 25), (0.45, 20), (0.75, 0))},
        {"forearm_R": R((0, 0), (0.2, -25), (0.32, 10), (0.45, 8), (0.75, 0))},
        {"weapon": R((0, 0), (0.2, -150), (0.32, 55), (0.45, 50), (0.75, 0))},
        {"chest": R((0, 0), (0.2, -10), (0.32, 14), (0.45, 12), (0.75, 0))},
        {"hip": T((0, 0, 0), (0.2, 12, -8), (0.32, -30, -16), (0.45, -30, -14), (0.75, 0, 0))},
        {"ik_foot_R": T((0, 0, 0), (0.2, 0, 0), (0.28, -20, 25), (0.34, -45, 0), (0.6, -45, 0), (0.75, 0, 0))},
        {"head": R((0, 0), (0.2, 6), (0.32, -6), (0.75, 0))},
        {"upperarm_L": R((0, 0), (0.2, 15), (0.32, -25), (0.75, 0))},
        {"ponytail": R((0, 0), (0.2, -12), (0.32, 20), (0.5, -6), (0.75, 0))},
        {"sash_tail": R((0, 0), (0.32, 25), (0.55, -8), (0.75, 0))}, {"charm": R((0, 0), (0.32, 22), (0.55, -8), (0.75, 0))},
        {"hair": R((0, 0), (0.32, -4), (0.55, 2), (0.75, 0))})}
    # skill 1.25 s: leaping overhead slam (crouch -> jump with the dao raised high -> smash into the ground -> recover)
    A["skill"] = {"bones": merge(
        {"root": T((0, 0, 0), (0.25, 0, 0), (0.48, -40, 150), (0.6, -70, 0), (1.25, -70, 0))},
        {"hip": T((0, 0, 0), (0.25, 10, -60), (0.4, 0, 10), (0.6, 0, -70), (0.85, 0, -60), (1.25, 0, 0))},
        {"ik_foot_R": T((0, 0, 0), (0.25, 0, 0), (0.42, 20, 60), (0.6, 0, 0), (1.25, 0, 0))},
        {"ik_foot_L": T((0, 0, 0), (0.25, 0, 0), (0.42, 30, 45), (0.6, 0, 0), (1.25, 0, 0))},
        {"upperarm_R": R((0, 0), (0.25, -60), (0.48, -150), (0.6, 35), (0.85, 30), (1.25, 0))},
        {"forearm_R": R((0, 0), (0.25, -10), (0.48, -25), (0.6, 15), (0.85, 12), (1.25, 0))},
        {"weapon": R((0, 0), (0.25, -60), (0.48, -170), (0.6, 70), (0.85, 66), (1.25, 0))},
        {"chest": R((0, 0), (0.25, 10), (0.48, -14), (0.6, 22), (0.85, 20), (1.25, 0))},
        {"head": R((0, 0), (0.25, -4), (0.48, 8), (0.6, -10), (1.25, 0))},
        {"upperarm_L": R((0, 0), (0.25, 20), (0.48, 60), (0.6, -20), (1.25, 0))},
        {"ponytail": R((0, 0), (0.25, 10), (0.48, -30), (0.6, 30), (0.85, -8), (1.25, 0))},
        {"hair": R((0, 0), (0.48, -6), (0.6, 6), (0.85, -2), (1.25, 0))},
        {"sash_tail": R((0, 0), (0.48, -35), (0.6, 35), (0.85, -10), (1.25, 0))},
        {"charm": R((0, 0), (0.48, -30), (0.6, 30), (0.85, -10), (1.25, 0))})}
    # hit 0.5 s: recoil back, eyes shut
    closed = {"eye_open_L": {"attachment": [{"time": 0, "name": None}]}, "eye_open_R": {"attachment": [{"time": 0, "name": None}]},
              "eye_closed_L": {"attachment": [{"time": 0, "name": "eye_closed_L"}]}, "eye_closed_R": {"attachment": [{"time": 0, "name": "eye_closed_R"}]}}
    hit_slots = {k: {"attachment": v["attachment"] + [{"time": 0.4, "name": (k if "open" in k else None)}]} for k, v in closed.items()}
    A["hit"] = {"bones": merge(
        {"hip": T((0, 0, 0), (0.08, 28, -6), (0.5, 0, 0))}, {"chest": R((0, 0), (0.08, -14), (0.5, 0))},
        {"head": R((0, 0), (0.08, -12), (0.5, 0))}, {"upperarm_R": R((0, 0), (0.08, 10), (0.5, 0))},
        {"weapon": R((0, 0), (0.08, 12), (0.5, 0))}, {"upperarm_L": R((0, 0), (0.08, -20), (0.5, 0))},
        {"ponytail": R((0, 0), (0.1, 18), (0.3, -6), (0.5, 0))}, {"sash_tail": R((0, 0), (0.1, -15), (0.3, 6), (0.5, 0))},
        {"charm": R((0, 0), (0.1, -15), (0.3, 6), (0.5, 0))}), "slots": hit_slots}
    # die 1.5 s: stagger, drop to the knees, fall back flat (root rotates about the feet), dao falls from the hand
    A["die"] = {"bones": merge(
        {"hip": T((0, 0, 0), (0.25, 25, -10), (0.6, 10, -150), (1.5, 10, -150))},
        {"chest": R((0, 0), (0.25, -16), (0.6, 18), (0.85, 10), (1.5, 6))},
        {"head": R((0, 0), (0.25, -18), (0.6, 12), (1.0, 20), (1.5, 20))},
        {"root": R((0, 0), (0.6, 0), (1.05, -84), (1.2, -80), (1.5, -82))},
        {"upperarm_R": R((0, 0), (0.25, 15), (0.6, 30), (1.0, 60), (1.5, 60))},
        {"weapon": R((0, 0), (0.6, 10), (1.05, 70), (1.5, 72))},
        {"upperarm_L": R((0, 0), (0.25, -25), (0.6, 10), (1.0, 40), (1.5, 40))},
        {"ponytail": R((0, 0), (0.25, 15), (0.8, -20), (1.15, 25), (1.5, 20))},
        {"sash_tail": R((0, 0), (0.6, 10), (1.1, 40), (1.5, 45))}, {"charm": R((0, 0), (0.6, 10), (1.1, 40), (1.5, 45))}),
        "slots": closed}
    return A


def build():
    out = ROOT / "spine"; (out / "images").mkdir(parents=True, exist_ok=True)
    W = world()
    bones = []
    for n, (p, x, y, aim, ln) in B.items():
        X, Y, r = W[n]
        b = {"name": n}
        if p:
            px, py, pr = W[p]
            lx, ly = to_local(px, py, pr, X, Y)
            b.update(parent=p, x=round(lx, 2), y=round(ly, 2))
            if round(r - pr, 2):
                b["rotation"] = round(r - pr, 2)
        b["length"] = round(math.hypot(wx(aim[0]) - X, wy(aim[1]) - Y), 2) if aim else ln
        bones.append(b)
    for s, (x, y) in IKT.items():
        bones.append({"name": f"ik_foot_{s}", "parent": "root", "x": wx(x), "y": wy(y), "color": "ff3f00ff"})
    slots, skin = [], {}
    for n in PJ["order_back_to_front"]:
        bone = SLOT_BONE[n]
        slots.append({"name": n, "bone": bone, **({} if n in HIDDEN else {"attachment": n})})
        p = PJ["parts"][n]
        shutil.copy(ROOT / "parts" / f"{n}.png", out / "images" / f"{n}.png")
        cx, cy = wx(p["x"] + p["w"] / 2), wy(p["y"] + p["h"] / 2)
        X, Y, r = W[bone]
        lx, ly = to_local(X, Y, r, cx, cy)
        a = {"x": round(lx, 2), "y": round(ly, 2), "width": p["w"], "height": p["h"]}
        if r:
            a["rotation"] = round(-r, 2)
        skin[n] = {n: a}
    ik = [{"name": f"leg_{s}", "order": i, "bones": [f"thigh_{s}", f"shin_{s}"], "target": f"ik_foot_{s}",
           "bendPositive": False} for i, s in enumerate("RL")]
    data = {"skeleton": {"spine": "4.3.26", "images": "./images/", "audio": ""}, "bones": bones, "slots": slots,
            "ik": ik, "skins": [{"name": "default", "attachments": skin}], "animations": anims()}
    (out / "kimono_b.json").write_text(json.dumps(data, indent=1))
    print("rig:", len(bones), "bones,", len(slots), "slots, anims", list(data["animations"]))


if __name__ == "__main__":
    build()
