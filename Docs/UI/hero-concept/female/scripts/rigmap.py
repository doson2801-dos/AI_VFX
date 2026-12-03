"""Setup-pose geometry of the art lead's rig (Spine JSON export): bone world matrices and, for a region attachment,
the mapping image px -> render px of a Spine PNG export of the setup pose (export bounds = skeleton x/y/width/height)."""
import json
import math


def load(path):
    return json.load(open(path))


def bone_world(d):
    W = {}
    for b in d["bones"]:
        r = math.radians(b.get("rotation", 0)); sx, sy = b.get("scaleX", 1), b.get("scaleY", 1)
        shx, shy = math.radians(b.get("shearX", 0)), math.radians(b.get("shearY", 0))
        la, lb = math.cos(r + shx) * sx, math.cos(r + math.pi / 2 + shy) * sy
        lc, ld = math.sin(r + shx) * sx, math.sin(r + math.pi / 2 + shy) * sy
        x, y = b.get("x", 0), b.get("y", 0)
        assert b.get("inherit", "normal") == "normal", b
        if "parent" not in b:
            W[b["name"]] = (la, lb, lc, ld, x, y)
            continue
        pa, pb, pc, pd, px, py = W[b["parent"]]
        W[b["name"]] = (pa * la + pb * lc, pa * lb + pb * ld, pc * la + pd * lc, pc * lb + pd * ld,
                        pa * x + pb * y + px, pc * x + pd * y + py)
    return W


def slot_bone(d, slot):
    return next(s["bone"] for s in d["slots"] if s["name"] == slot)


def region_to_render(d, W, slot, att=None):
    """returns f(u, v) -> (X, Y) render px for image px (u right, v down) of a region attachment"""
    att = att or slot
    a = d["skins"][0]["attachments"][slot][att]
    a_, b_, c_, d_, wx, wy = W[slot_bone(d, slot)]
    r = math.radians(a.get("rotation", 0)); sx, sy = a.get("scaleX", 1), a.get("scaleY", 1)
    w, h = a["width"], a["height"]
    sk = d["skeleton"]

    def f(u, v):
        lx, ly = (u - w / 2) * sx, (h / 2 - v) * sy
        ax = a.get("x", 0) + lx * math.cos(r) - ly * math.sin(r)
        ay = a.get("y", 0) + lx * math.sin(r) + ly * math.cos(r)
        X, Y = a_ * ax + b_ * ay + wx, c_ * ax + d_ * ay + wy
        return X - sk["x"], sk["y"] + sk["height"] - Y
    return f
