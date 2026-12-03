"""Spine rig + 6 animations for kimono swordsman B, from the approved 15 layers (layers/, facing RIGHT).

World units = layer canvas px (670x1006), root on the ground between the feet. body is split into body_top (kimono
+ sash) and a hakama skirt that fades out over the two separate trouser legs (leg_R / leg_L), so the legs can walk.
Meshes: each leg (thigh / shin weights, 2-bone IK to ik_foot_*), hair (hair / ponytail weights, sway).
Sway bones: hair, ponytail, sash_tail, charm. Weapon bone at the grip, child of arm_R.
usage (from kimono_b/): uv run --no-project --with pillow --with numpy --with scipy python -I scripts/rig2.py
  -> spine/kimono_b.json + spine/images/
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
OX, OY = 280, 995


def wx(x): return x - OX
def wy(y): return OY - y


# bone: (parent, x, y, aim or None, length)
B = {
    "root": (None, 280, 995, None, 0),
    "hip": ("root", 264, 600, None, 60),
    "chest": ("hip", 264, 560, None, 140),
    "head": ("chest", 262, 335, None, 220),
    "hair": ("head", 259, 170, None, 120),
    "ponytail": ("hair", 115, 262, (70, 365), 0),
    "arm_L": ("chest", 149, 395, (108, 660), 0),
    "arm_R": ("chest", 324, 410, (464, 440), 0),
    "weapon": ("arm_R", 464, 440, (594, 975), 0),
    "sash_tail": ("hip", 297, 572, (305, 690), 0),
    "charm": ("hip", 221, 538, (205, 760), 0),
    "thigh_L": ("hip", 191, 640, (174, 790), 0),
    "shin_L": ("thigh_L", 174, 790, (168, 905), 0),
    "thigh_R": ("hip", 339, 640, (362, 790), 0),
    "shin_R": ("thigh_R", 362, 790, (372, 905), 0),
}
IKT = {"L": (168, 905), "R": (372, 905)}
KNEE_Y = 790
# slot (back -> front): (attachment image, bone, kind)
SLOTS = [("arm_L", "arm_L", "region"), ("leg_L", "thigh_L", "leg"), ("leg_R", "thigh_R", "leg"),
         ("hakama", "hip", "region"), ("body_top", "chest", "region"), ("sash_tail", "sash_tail", "region"),
         ("charm", "charm", "region"), ("face", "head", "region"), ("eye_open_L", "head", "region"),
         ("eye_open_R", "head", "region"), ("eye_closed_L", "head", "region"), ("eye_closed_R", "head", "region"),
         ("mouth", "head", "region"), ("hair", "hair", "hair"), ("dao", "weapon", "region"), ("arm_R", "arm_R", "region")]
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


def grid_mesh(box, step, weight_fn, W, bone_index):
    """rectangle grid mesh over box (canvas px); weight_fn(x, y) -> {bone: w}"""
    x0, y0, w, h = box["x"], box["y"], box["w"], box["h"]
    nx, ny = max(2, round(w / step)), max(2, round(h / step))
    xs, ys = np.linspace(0, w, nx + 1), np.linspace(0, h, ny + 1)
    hull = [(x, 0) for x in xs[:-1]] + [(w, y) for y in ys[:-1]] + [(x, h) for x in xs[::-1][:-1]] + [(0, y) for y in ys[::-1][:-1]]
    inner = [(x, y) for y in ys[1:-1] for x in xs[1:-1]]
    pts = np.array(hull + inner, float)
    tri = Delaunay(pts).simplices
    uvs, verts = [], []
    for u, v in pts:
        X, Y = x0 + u, y0 + v
        ws = {b: q for b, q in weight_fn(X, Y).items() if q > 1e-3}
        s = sum(ws.values())
        items = sorted((bone_index[b], b, q / s) for b, q in ws.items())
        verts.append(len(items))
        for bi, b, q in items:
            bx, by, br = W[b]
            lx, ly = to_local(bx, by, br, wx(X), wy(Y))
            verts += [bi, round(lx, 2), round(ly, 2), round(q, 5)]
        uvs += [round(u / w, 6), round(v / h, 6)]
    return {"type": "mesh", "uvs": uvs, "triangles": [int(i) for i in tri.flatten()], "vertices": verts,
            "hull": len(hull), "edges": [q for i in range(len(hull)) for q in (2 * i, 2 * ((i + 1) % len(hull)))],
            "width": w, "height": h}


def smooth(e0, e1, v):
    t = min(max((v - e0) / (e1 - e0), 0), 1)
    return t * t * (3 - 2 * t)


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


def loop(period, amp, phase=0.0, n=4):
    """smooth looping wave sampled at quarter points, shifted by phase (fraction)"""
    pts = [(i / n, amp * math.sin(2 * math.pi * (i / n + phase))) for i in range(n + 1)]
    return [(f * period, v) for f, v in pts]


def eyes(closed_spans):
    """closed_spans [(t0, t1)] -> slot attachment timelines"""
    o = {}
    for side in "LR":
        op, cl = [{"time": 0, "name": f"eye_open_{side}"}], [{"time": 0, "name": None}]
        for t0, t1 in closed_spans:
            op += [{"time": t0, "name": None}] + ([{"time": t1, "name": f"eye_open_{side}"}] if t1 else [])
            cl += [{"time": t0, "name": f"eye_closed_{side}"}] + ([{"time": t1, "name": None}] if t1 else [])
        o[f"eye_open_{side}"] = {"attachment": op}; o[f"eye_closed_{side}"] = {"attachment": cl}
    return o


def anims():
    A = {}
    # facing right: +x = forward, positive rotation = counter-clockwise (forward lean = negative chest rotation)
    t = 1.6
    A["idle"] = {"bones": M(
        {"hip": T((0, 0, 0), (t / 2, 0, -5), (t, 0, 0))}, {"chest": R((0, 0), (t / 2, 1.2), (t, 0))},
        {"head": R((0, 0), (t / 2, 1.5), (t, 0))}, {"hair": R(*loop(t, 1.2, 0.1))}, {"ponytail": R(*loop(t, 6, 0.25))},
        {"sash_tail": R(*loop(t, 4, 0.35))}, {"charm": R(*loop(t, 5, 0.45))},
        {"arm_L": R((0, 0), (t / 2, -2.5), (t, 0))}, {"arm_R": R((0, 0), (t / 2, 1.5), (t, 0))},
        {"weapon": R((0, 0), (t / 2, -1.5), (t, 0))}), "slots": eyes([(1.25, 1.35)])}
    t = 8 / 12; h = t / 2
    def foot(ph):
        base = [(0, 115, 0), (0.5, -115, 0), (0.75, 0, 95), (1.0, 115, 0)]   # contact front -> push back -> lift
        pts = sorted(((f + ph) % 1.0, x, y) for f, x, y in base)
        if pts[0][0] != 0:
            a, b = pts[-1], (pts[0][0] + 1, pts[0][1], pts[0][2]); u = (1 - a[0]) / (b[0] - a[0])
            pts = [(0, a[1] + (b[1] - a[1]) * u, a[2] + (b[2] - a[2]) * u)] + pts
        if pts[-1][0] != 1.0:
            pts.append((1.0, pts[0][1], pts[0][2]))
        return [(f * t, x, y) for f, x, y in pts]
    A["run"] = {"bones": M(
        {"ik_foot_R": T(*foot(0.0))}, {"ik_foot_L": T(*foot(0.5))},
        {"hip": T((0, 0, -40), (h / 2, 0, 0), (h, 0, -40), (h * 1.5, 0, 0), (t, 0, -40))},
        {"chest": R((0, -9), (h, -11), (t, -9))}, {"head": R((0, 5), (h, 7), (t, 5))},
        {"arm_L": R((0, -35), (h, 35), (t, -35))}, {"arm_R": R((0, -10), (h, -16), (t, -10))},
        {"weapon": R((0, -55), (h, -60), (t, -55))}, {"hair": R((0, 3), (h, 5), (t, 3))},
        {"ponytail": R((0, 16), (h, 24), (t, 16))}, {"sash_tail": R((0, 20), (h, 30), (t, 20))},
        {"charm": R((0, 18), (h, 28), (t, 18))})}
    # attack 0.75 s: wind-up (dao raised up and back), diagonal downward slash forward, recover
    A["attack"] = {"bones": M(
        {"arm_R": R((0, 0), (0.22, 115), (0.33, -35), (0.46, -30), (0.75, 0))},
        {"weapon": R((0, 0), (0.22, 80), (0.33, 75), (0.46, 72), (0.75, 0))},
        {"chest": R((0, 0), (0.22, 10), (0.33, -14), (0.46, -12), (0.75, 0))},
        {"head": R((0, 0), (0.22, -5), (0.33, 6), (0.75, 0))},
        {"hip": T((0, 0, 0), (0.22, -12, -8), (0.33, 32, -16), (0.46, 32, -14), (0.75, 0, 0))},
        {"ik_foot_R": T((0, 0, 0), (0.22, 0, 0), (0.28, 22, 28), (0.34, 48, 0), (0.6, 48, 0), (0.75, 0, 0))},
        {"arm_L": R((0, 0), (0.22, -15), (0.33, 25), (0.75, 0))},
        {"ponytail": R((0, 0), (0.22, 12), (0.33, -20), (0.5, 6), (0.75, 0))},
        {"sash_tail": R((0, 0), (0.33, -22), (0.55, 8), (0.75, 0))}, {"charm": R((0, 0), (0.33, -20), (0.55, 8), (0.75, 0))},
        {"hair": R((0, 0), (0.33, 4), (0.55, -2), (0.75, 0))})}
    # skill 1.25 s: leaping overhead slam. Crouch to load -> jump forward with the dao raised high behind the head ->
    # smash straight down into the ground -> hold -> recover. Chosen because the dao is long and heavy: the jump gives
    # the wind-up and the drop adds the weight, and it reads clearly at 256 px (one big vertical arc).
    A["skill"] = {"bones": M(
        {"root": T((0, 0, 0), (0.25, 0, 0), (0.48, 50, 150), (0.6, 90, 0), (1.25, 90, 0))},
        {"hip": T((0, 0, 0), (0.25, -10, -60), (0.4, 0, 10), (0.6, 0, -70), (0.9, 0, -60), (1.25, 0, 0))},
        {"ik_foot_R": T((0, 0, 0), (0.25, 0, 0), (0.42, -20, 60), (0.6, 0, 0), (1.25, 0, 0))},
        {"ik_foot_L": T((0, 0, 0), (0.25, 0, 0), (0.42, -30, 45), (0.6, 0, 0), (1.25, 0, 0))},
        {"arm_R": R((0, 0), (0.25, 50), (0.48, 150), (0.6, -45), (0.9, -40), (1.25, 0))},
        {"weapon": R((0, 0), (0.25, 20), (0.48, 25), (0.6, 80), (0.9, 78), (1.25, 0))},
        {"chest": R((0, 0), (0.25, -10), (0.48, 12), (0.6, -22), (0.9, -20), (1.25, 0))},
        {"head": R((0, 0), (0.25, 4), (0.48, -8), (0.6, 10), (1.25, 0))},
        {"arm_L": R((0, 0), (0.25, -20), (0.48, -55), (0.6, 25), (1.25, 0))},
        {"ponytail": R((0, 0), (0.25, -10), (0.48, 30), (0.6, -30), (0.9, 8), (1.25, 0))},
        {"hair": R((0, 0), (0.48, 6), (0.6, -6), (0.9, 2), (1.25, 0))},
        {"sash_tail": R((0, 0), (0.48, 35), (0.6, -35), (0.9, 10), (1.25, 0))},
        {"charm": R((0, 0), (0.48, 30), (0.6, -30), (0.9, 10), (1.25, 0))})}
    A["hit"] = {"bones": M(
        {"hip": T((0, 0, 0), (0.08, -28, -6), (0.5, 0, 0))}, {"chest": R((0, 0), (0.08, 14), (0.5, 0))},
        {"head": R((0, 0), (0.08, 12), (0.5, 0))}, {"arm_R": R((0, 0), (0.08, -10), (0.5, 0))},
        {"weapon": R((0, 0), (0.08, -10), (0.5, 0))}, {"arm_L": R((0, 0), (0.08, 20), (0.5, 0))},
        {"ponytail": R((0, 0), (0.1, -18), (0.3, 6), (0.5, 0))}, {"sash_tail": R((0, 0), (0.1, 15), (0.3, -6), (0.5, 0))},
        {"charm": R((0, 0), (0.1, 15), (0.3, -6), (0.5, 0))}), "slots": eyes([(0, 0.4)])}
    # die 1.5 s: stagger back, knees give (hip drops), fall backwards flat (root rotates about the feet), eyes shut
    A["die"] = {"bones": M(
        {"hip": T((0, 0, 0), (0.25, -25, -10), (0.6, -10, -110), (1.5, -10, -110))},
        {"chest": R((0, 0), (0.25, 16), (0.6, -14), (0.85, -8), (1.5, -6))},
        {"head": R((0, 0), (0.25, 16), (0.6, -10), (1.0, -16), (1.5, -16))},
        {"root": R((0, 0), (0.6, 0), (1.05, 84), (1.2, 80), (1.5, 82)) | T((0, 0, 0), (0.6, 0, 0), (1.05, 0, 95), (1.2, 0, 85), (1.5, 0, 90))},
        {"arm_R": R((0, 0), (0.25, -15), (0.6, -30), (1.0, -55), (1.5, -55))},
        {"weapon": R((0, 0), (0.6, -10), (1.05, 40), (1.5, 40))},
        {"arm_L": R((0, 0), (0.25, 25), (0.6, -10), (1.0, -35), (1.5, -35))},
        {"ponytail": R((0, 0), (0.25, -15), (0.8, 20), (1.15, -25), (1.5, -20))},
        {"sash_tail": R((0, 0), (0.6, -10), (1.1, -40), (1.5, -45))}, {"charm": R((0, 0), (0.6, -10), (1.1, -40), (1.5, -45))}),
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
    # images: body -> body_top + hakama skirt
    body = full("body"); yy = np.arange(body.shape[0])[:, None]
    top = body.copy(); top[..., 3] = (top[..., 3] * np.clip((598 - yy) / 8.0, 0, 1)).astype(np.uint8)
    hak = body.copy(); hak[..., 3] = (hak[..., 3] * np.clip((yy - 570) / 6.0, 0, 1) * np.clip((805 - yy) / 22.0, 0, 1)).astype(np.uint8)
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
            a = grid_mesh(bx, 28, lambda X, Y, s=s: {f"thigh_{s}": 1 - smooth(KNEE_Y - 35, KNEE_Y + 35, Y),
                                                     f"shin_{s}": smooth(KNEE_Y - 35, KNEE_Y + 35, Y)}, W, BI)
        else:   # hair: ponytail weight in the lower-left tail region
            def hw(X, Y):
                q = smooth(150, 95, X) * smooth(230, 265, Y)
                return {"hair": 1 - q, "ponytail": q}
            a = grid_mesh(bx, 30, hw, W, BI)
        skin[name] = {name: a}
    # Spine 4.3 JSON: constraints live in one "constraints" list with a "type" (a 4.2-style "ik" key is silently dropped)
    ik = [{"type": "ik", "name": f"leg_{s}", "bones": [f"thigh_{s}", f"shin_{s}"], "target": f"ik_foot_{s}",
           "bendPositive": True} for s in "RL"]
    data = {"skeleton": {"spine": "4.3.26", "images": "./images/", "audio": ""}, "bones": bones, "slots": slots,
            "constraints": ik, "skins": [{"name": "default", "attachments": skin}], "animations": anims()}
    (OUT / "kimono_b.json").write_text(json.dumps(data, indent=1))
    print("rig:", len(bones), "bones,", len(slots), "slots, anims", list(data["animations"]))


if __name__ == "__main__":
    build()
