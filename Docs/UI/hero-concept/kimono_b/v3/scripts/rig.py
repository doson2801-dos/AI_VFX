"""Kimono B v3 Spine rig + animations from layers/ (one master demo -> one set of layers -> every frame).

World units = layer canvas px (640x1040), root on the ground between the feet (290, 995), y up, facing RIGHT.
D = the sabre arm / leg on the screen-left side, F = the free (screen-right) side.
The sabre ALWAYS points forward (art lead): rest pose = the demo; attack / skill swing it, every clip starts and
ends on the demo pose (setup), so the shared boundary frames are pixel-identical.
Clips: idle, run_start, run, run_stop, attack, skill, hit, die.
usage (from kimono_b/v3/): uv run --no-project --with pillow --with numpy --with scipy python -I scripts/rig.py
"""
import json
import math
import shutil
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.spatial import Delaunay

ROOT = Path(__file__).resolve().parent.parent
LJ = json.load(open(ROOT / "layers" / "layers.json"))
OUT = ROOT / "spine"; IMG = OUT / "images"
OX, OY = 290, 995


def wx(x): return x - OX
def wy(y): return OY - y


B = {  # bone: (parent, x, y, aim or None, length)
    "root": (None, 290, 995, None, 0),
    "hip": ("root", 295, 625, None, 60),
    "chest": ("hip", 295, 560, None, 140),
    "head": ("chest", 295, 400, None, 300),
    "hair": ("head", 290, 230, None, 120),
    "ponytail": ("hair", 155, 300, (128, 385), 0),
    "upperarm_F": ("chest", 355, 440, (395, 575), 0),
    "forearm_F": ("upperarm_F", 395, 575, (405, 690), 0),
    "upperarm_D": ("chest", 210, 430, (160, 575), 0),
    "forearm_D": ("upperarm_D", 160, 575, (165, 680), 0),
    "weapon": ("forearm_D", 165, 680, (585, 975), 0),
    "thigh_D": ("hip", 232, 640, (215, 790), 0),
    "shin_D": ("thigh_D", 215, 790, (205, 925), 0),
    "thigh_F": ("hip", 360, 640, (375, 790), 0),
    "shin_F": ("thigh_F", 375, 790, (385, 920), 0),
}
IKT = {"D": (205, 925), "F": (385, 920)}
KNEE_Y = 790
SLOTS = [  # (attachment, bone, kind) back -> front
    ("leg_F", "thigh_F", "leg"), ("leg_D", "thigh_D", "leg"), ("upperarm_F", "upperarm_F", "region"),
    ("forearm_F", "forearm_F", "region"), ("hakama", "hip", "region"), ("body_top", "chest", "region"),
    ("hair_back", "hair", "hair"), ("face", "head", "region"), ("eye_open_back", "head", "region"),
    ("eye_open_front", "head", "region"), ("eye_closed_back", "head", "region"), ("eye_closed_front", "head", "region"),
    ("mouth", "head", "region"), ("hair_front", "head", "region"), ("upperarm_D", "upperarm_D", "region"),
    ("dao", "weapon", "region"), ("forearm_D", "forearm_D", "region")]
HIDDEN = {"eye_closed_back", "eye_closed_front"}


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


def full(name):
    p = LJ["parts"][name]
    im = Image.new("RGBA", tuple(LJ["canvas"]))
    im.alpha_composite(Image.open(ROOT / "layers" / f"{name}.png"), (p["x"], p["y"]))
    return np.asarray(im).copy()


def save_crop(arr, name, pad=2):
    ys, xs = np.where(arr[..., 3] > 4)
    x0, y0 = max(xs.min() - pad, 0), max(ys.min() - pad, 0)
    x1, y1 = min(xs.max() + 1 + pad, arr.shape[1]), min(ys.max() + 1 + pad, arr.shape[0])
    Image.fromarray(arr[y0:y1, x0:x1], "RGBA").save(IMG / f"{name}.png")
    return dict(x=int(x0), y=int(y0), w=int(x1 - x0), h=int(y1 - y0))


def smooth(e0, e1, v):
    t = min(max((v - e0) / (e1 - e0), 0), 1)
    return t * t * (3 - 2 * t)


def grid_mesh(box, step, weight_fn, W, BI):
    x0, y0, w, h = box["x"], box["y"], box["w"], box["h"]
    nx, ny = max(2, round(w / step)), max(2, round(h / step))
    xs, ys = np.linspace(0, w, nx + 1), np.linspace(0, h, ny + 1)
    hull = [(x, 0) for x in xs[:-1]] + [(w, y) for y in ys[:-1]] + [(x, h) for x in xs[::-1][:-1]] + [(0, y) for y in ys[::-1][:-1]]
    pts = np.array(hull + [(x, y) for y in ys[1:-1] for x in xs[1:-1]], float)
    tri = Delaunay(pts).simplices
    uvs, verts = [], []
    for u, v in pts:
        X, Y = x0 + u, y0 + v
        ws = {b: q for b, q in weight_fn(X, Y).items() if q > 1e-3}
        s = sum(ws.values())
        items = sorted((BI[b], b, q / s) for b, q in ws.items())     # Spine: bone indices ascending per vertex
        verts.append(len(items))
        for bi, b, q in items:
            bx, by, br = W[b]
            lx, ly = to_local(bx, by, br, wx(X), wy(Y))
            verts += [bi, round(float(lx), 2), round(float(ly), 2), round(float(q), 5)]
        uvs += [round(float(u / w), 6), round(float(v / h), 6)]
    return {"type": "mesh", "uvs": uvs, "triangles": [int(i) for i in tri.flatten()], "vertices": verts,
            "hull": len(hull), "edges": [q for i in range(len(hull)) for q in (2 * i, 2 * ((i + 1) % len(hull)))],
            "width": int(w), "height": int(h)}


def ease(points, kind="rotate"):
    out = []
    for i, pt in enumerate(points):
        t = pt[0]; k = {"time": round(t, 4)}
        if kind == "rotate":
            k["value"] = round(pt[1], 2)
        else:
            k["x"], k["y"] = round(pt[1], 2), round(pt[2], 2)
        if i + 1 < len(points):
            n = points[i + 1]; d = n[0] - t
            k["curve"] = ([t + d / 3, pt[1], n[0] - d / 3, n[1]] if kind == "rotate" else
                          [t + d / 3, pt[1], n[0] - d / 3, n[1], t + d / 3, pt[2], n[0] - d / 3, n[2]])
        out.append(k)
    return out


def R(*p): return {"rotate": ease(list(p))}
def T(*p): return {"translate": ease(list(p), "t")}


def M(*ds):
    o = {}
    for d in ds:
        for k, v in d.items():
            o.setdefault(k, {}).update(v)
    return o


def loop(period, amp, phase=0.0, n=8):
    return [(i / n * period, amp * math.sin(2 * math.pi * (i / n + phase))) for i in range(n + 1)]


def eyes(spans):
    o = {}
    for side in ("back", "front"):
        op, cl = [{"time": 0, "name": f"eye_open_{side}"}], [{"time": 0, "name": None}]
        for t0, t1 in spans:
            op += [{"time": t0, "name": None}] + ([{"time": t1, "name": f"eye_open_{side}"}] if t1 else [])
            cl += [{"time": t0, "name": f"eye_closed_{side}"}] + ([{"time": t1, "name": None}] if t1 else [])
        o[f"eye_open_{side}"] = {"attachment": op}; o[f"eye_closed_{side}"] = {"attachment": cl}
    return o


# ---- run cycle as functions of the phase (0..1), so run_start / run_stop can end / start on its exact t=0 pose
RUN_T = 8 / 12


def run_pose(ph):
    """bone -> (kind, value) at phase ph of the run cycle"""
    s2 = math.sin(4 * math.pi * ph)                      # 2 bobs per cycle
    def foot(p):
        # contact front (x+110) -> slides back on the ground -> lifts and swings forward
        p %= 1.0
        if p < 0.5:
            return 110 - 440 * p, 0.0
        q = (p - 0.5) / 0.5
        return -110 + 220 * q, 90 * math.sin(math.pi * q)
    fd, ff = foot(ph), foot(ph + 0.5)
    sw = math.sin(2 * math.pi * ph)
    return {"ik_foot_D": ("t", fd), "ik_foot_F": ("t", ff), "hip": ("t", (8, -30 + 22 * s2)),
            "chest": ("r", -12 + 2 * s2), "head": ("r", 6), "upperarm_F": ("r", 40 * sw), "forearm_F": ("r", 35 + 15 * sw),
            "upperarm_D": ("r", -12 * sw - 8), "forearm_D": ("r", 6),
            "weapon": ("r", -((-12 + 2 * s2) + (-12 * sw - 8) + 6) + 3 * sw),   # cancel chest + arm: blade stays forward
            "hair": ("r", 3), "ponytail": ("r", -18 - 6 * s2)}


def run_tracks(t0, t1, ph0, ph1, n=8):
    tr = {}
    for i in range(n + 1):
        f = i / n; t = t0 + (t1 - t0) * f; ph = ph0 + (ph1 - ph0) * f
        for b, (k, v) in run_pose(ph).items():
            if k == "r":
                tr.setdefault(b, {}).setdefault("rotate", []).append((t, v))
            else:
                tr.setdefault(b, {}).setdefault("translate", []).append((t, v[0], v[1]))
    return {b: {k: ease(p, "rotate" if k == "rotate" else "t") for k, p in d.items()} for b, d in tr.items()}


def blend_tracks(t_len, to_run):
    """setup (all zero) <-> run phase-0 pose over t_len"""
    pose = run_pose(0.0); tr = {}
    for b, (k, v) in pose.items():
        z = (0.0, 0.0) if k == "t" else 0.0
        a, c = (z, v) if to_run else (v, z)
        if k == "r":
            tr[b] = {"rotate": ease([(0, a), (t_len, c)])}
        else:
            tr[b] = {"translate": ease([(0, a[0], a[1]), (t_len, c[0], c[1])], "t")}
    return tr


def anims():
    A = {}
    t = 1.6
    A["idle"] = {"bones": M(
        {"hip": T((0, 0, 0), (t / 2, 0, -6), (t, 0, 0))}, {"chest": R((0, 0), (t / 2, 1.2), (t, 0))},
        {"head": R((0, 0), (t / 2, 1.5), (t, 0))}, {"hair": R(*loop(t, 1.2, 0.0))}, {"ponytail": R(*loop(t, 6, 0.0))},
        {"upperarm_F": R((0, 0), (t / 2, 3), (t, 0))}, {"upperarm_D": R((0, 0), (t / 2, -2), (t, 0))},
        {"weapon": R((0, 0), (t / 2, 1.5), (t, 0))}), "slots": eyes([(1.25, 1.35)])}
    A["run_start"] = {"bones": blend_tracks(3 / 12, True)}
    A["run"] = {"bones": run_tracks(0, RUN_T, 0.0, 1.0)}
    A["run_stop"] = {"bones": blend_tracks(4 / 12, False)}
    # attack: raise the sabre forward and up over the head, fast diagonal cut down to the front, back to the demo pose
    A["attack"] = {"bones": M(
        {"upperarm_D": R((0, 0), (0.25, 205), (0.33, 45), (0.5, 40), (0.83, 0))},
        {"forearm_D": R((0, 0), (0.25, 20), (0.33, -5), (0.5, -5), (0.83, 0))},
        {"weapon": R((0, 0), (0.25, 25), (0.33, -15), (0.5, -12), (0.83, 0))},
        {"chest": R((0, 0), (0.25, 8), (0.33, -14), (0.5, -12), (0.83, 0))},
        {"head": R((0, 0), (0.25, 4), (0.33, -6), (0.83, 0))},
        {"hip": T((0, 0, 0), (0.25, -10, 0), (0.33, 30, -22), (0.5, 30, -20), (0.83, 0, 0))},
        {"ik_foot_F": T((0, 0, 0), (0.25, 0, 0), (0.29, 30, 30), (0.33, 60, 0), (0.62, 60, 0), (0.83, 0, 0))},
        {"upperarm_F": R((0, 0), (0.25, 25), (0.33, -30), (0.83, 0))},
        {"ponytail": R((0, 0), (0.25, 12), (0.33, -22), (0.55, 8), (0.83, 0))},
        {"hair": R((0, 0), (0.33, -4), (0.55, 2), (0.83, 0))})}
    # skill: crouch, leap forward with the sabre raised high, smash it down into the ground in front, hold, recover
    A["skill"] = {"bones": M(
        {"root": T((0, 0, 0), (0.25, 0, 0), (0.5, 60, 60), (0.62, 110, 0), (1.25, 110, 0), (1.5, 0, 0))},
        {"hip": T((0, 0, 0), (0.25, -10, -70), (0.42, 0, 10), (0.62, 0, -80), (0.95, 0, -70), (1.25, 0, 0), (1.5, 0, 0))},
        {"ik_foot_D": T((0, 0, 0), (0.25, 0, 0), (0.45, -30, 70), (0.62, 0, 0), (1.5, 0, 0))},
        {"ik_foot_F": T((0, 0, 0), (0.25, 0, 0), (0.45, -10, 60), (0.62, 0, 0), (1.5, 0, 0))},
        {"upperarm_D": R((0, 0), (0.25, 60), (0.5, 175), (0.62, 70), (0.95, 65), (1.25, 0), (1.5, 0))},
        {"forearm_D": R((0, 0), (0.5, 20), (0.62, -5), (1.25, 0), (1.5, 0))},
        {"weapon": R((0, 0), (0.5, 25), (0.62, 10), (0.95, 10), (1.25, 0), (1.5, 0))},
        {"chest": R((0, 0), (0.25, -10), (0.5, 12), (0.62, -24), (0.95, -20), (1.25, 0), (1.5, 0))},
        {"head": R((0, 0), (0.25, -4), (0.5, 8), (0.62, -10), (1.25, 0), (1.5, 0))},
        {"upperarm_F": R((0, 0), (0.25, -20), (0.5, 50), (0.62, -25), (1.25, 0), (1.5, 0))},
        {"ponytail": R((0, 0), (0.25, 10), (0.5, -30), (0.62, 30), (0.95, -8), (1.25, 0), (1.5, 0))},
        {"hair": R((0, 0), (0.5, -6), (0.62, 6), (0.95, -2), (1.25, 0), (1.5, 0))})}
    # hit: recoil back (facing right: back = -x, lean back = +rotation), eyes shut
    A["hit"] = {"bones": M(
        {"hip": T((0, 0, 0), (0.08, -28, -6), (0.5, 0, 0))}, {"chest": R((0, 0), (0.08, 14), (0.5, 0))},
        {"head": R((0, 0), (0.08, 12), (0.5, 0))}, {"upperarm_D": R((0, 0), (0.08, 10), (0.5, 0))},
        {"weapon": R((0, 0), (0.08, -24), (0.5, 0))}, {"upperarm_F": R((0, 0), (0.08, 20), (0.5, 0))},
        {"ponytail": R((0, 0), (0.1, -18), (0.3, 6), (0.5, 0))}), "slots": eyes([(0.08, 0.42)])}
    # die: stagger back, knees give, fall back flat (root rotates about the feet), sabre lies forward on the ground
    # die: stagger back, fall backward flat (root turns about the feet and slides forward so the body stays in the
    # frame), lies on the ground, the sabre stays in the hand pointing forward along the ground
    A["die"] = {"bones": M(
        {"hip": T((0, 0, 0), (0.25, -25, -10), (0.6, -10, -60), (1.0, 0, 0), (1.5, 0, 0))},
        {"chest": R((0, 0), (0.25, 16), (0.6, -10), (1.0, 0), (1.5, 0))},
        {"head": R((0, 0), (0.25, 16), (0.6, -10), (1.0, -14), (1.5, -14))},
        {"root": R((0, 0), (0.6, 0), (1.05, 90), (1.2, 86), (1.5, 88)) | T((0, 0, 0), (0.6, 30, 0), (1.05, 160, 95), (1.2, 160, 85), (1.5, 160, 90))},
        {"upperarm_D": R((0, 0), (0.25, -15), (0.6, -20), (1.0, 0), (1.5, 0))},
        {"weapon": R((0, 0), (0.6, 10), (1.05, -52), (1.5, -52))},
        {"upperarm_F": R((0, 0), (0.25, 25), (0.6, -10), (1.0, -35), (1.5, -35))},
        {"ponytail": R((0, 0), (0.25, -15), (0.8, 20), (1.15, -25), (1.5, -20))}),
        "slots": eyes([(0.25, None)])}
    return A


def build():
    IMG.mkdir(parents=True, exist_ok=True)
    for f in IMG.glob("*.png"):
        f.unlink()
    W = world()
    bones = []
    for n, (p, x, y, aim, ln) in B.items():
        X, Y, r = W[n]; b = {"name": n}
        if p:
            px, py, pr = W[p]; lx, ly = to_local(px, py, pr, X, Y)
            b.update(parent=p, x=round(lx, 2), y=round(ly, 2))
            if round(r - pr, 2):
                b["rotation"] = round(r - pr, 2)
        b["length"] = round(math.hypot(wx(aim[0]) - X, wy(aim[1]) - Y), 2) if aim else ln
        bones.append(b)
    for s, (x, y) in IKT.items():
        bones.append({"name": f"ik_foot_{s}", "parent": "root", "x": wx(x), "y": wy(y), "color": "ff3f00ff"})
    BI = {b["name"]: i for i, b in enumerate(bones)}
    body = full("body"); yy = np.arange(body.shape[0])[:, None]
    top = body.copy(); top[..., 3] = (top[..., 3] * np.clip((700 - yy) / 10.0, 0, 1)).astype(np.uint8)
    hak = body.copy(); hak[..., 3] = (hak[..., 3] * np.clip((yy - 640) / 8.0, 0, 1) * np.clip((800 - yy) / 40.0, 0, 1)).astype(np.uint8)
    boxes = {"body_top": save_crop(top, "body_top"), "hakama": save_crop(hak, "hakama")}
    for n in LJ["parts"]:
        if n != "body":
            boxes[n] = save_crop(full(n), n)
    slots, skin = [], {}
    for name, bone, kind in SLOTS:
        slots.append({"name": name, "bone": bone, **({} if name in HIDDEN else {"attachment": name})})
        bx = boxes[name]
        if kind == "region":
            X, Y, r = W[bone]
            lx, ly = to_local(X, Y, r, wx(bx["x"] + bx["w"] / 2), wy(bx["y"] + bx["h"] / 2))
            a = {"x": round(lx, 2), "y": round(ly, 2), "width": bx["w"], "height": bx["h"]}
            if r:
                a["rotation"] = round(-r, 2)
        elif kind == "leg":
            s = name[-1]
            a = grid_mesh(bx, 30, lambda X, Y, s=s: {f"thigh_{s}": 1 - smooth(KNEE_Y - 40, KNEE_Y + 40, Y),
                                                     f"shin_{s}": smooth(KNEE_Y - 40, KNEE_Y + 40, Y)}, W, BI)
        else:
            def hw(X, Y):
                q = smooth(185, 150, X) * smooth(270, 310, Y)
                return {"hair": 1 - q, "ponytail": q}
            a = grid_mesh(bx, 32, hw, W, BI)
        skin[name] = {name: a}
    cons = [{"type": "ik", "name": f"leg_{s}", "bones": [f"thigh_{s}", f"shin_{s}"], "target": f"ik_foot_{s}",
             "bendPositive": True} for s in "DF"]
    data = {"skeleton": {"spine": "4.3.26", "images": "./images/", "audio": ""}, "bones": bones, "slots": slots,
            "constraints": cons, "skins": [{"name": "default", "attachments": skin}], "animations": anims()}
    (OUT / "kimono_b_v3.json").write_text(json.dumps(data, indent=1))
    print("rig:", len(bones), "bones,", len(slots), "slots, clips", list(data["animations"]))


if __name__ == "__main__":
    build()
