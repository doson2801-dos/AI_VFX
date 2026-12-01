"""Check a Spine skeleton JSON against assembled.png.

usage (from project root):
  uv run --no-project --with pillow --with numpy --with scipy --with opencv-python-headless \
      python -I tools/hero_parts/check_spine.py Docs/UI/hero-chibi/parts/m/hero_m.json

Reads the JSON only (bones -> world transforms, default-skin region attachments, slot draw order), renders the
images from the skeleton's "images" folder with those transforms (y up, origin = root, canvas from skeleton x/y/
width/height) and compares with assembled.png next to the JSON. Also compares every attachment's corner points
with work/placement.json. Prints max corner error (px), mean / 99th-percentile pixel diff and writes
work/spine_check.png (assembled | from JSON | diff x4). Exit code 1 if the corner error exceeds 2 px.
"""
import math
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from common import affine, load_json, load_rgba, over, premul, to_rgb_on, warp  # noqa
import cv2  # noqa


def world_bones(bones):
    W = {}
    for b in bones:
        x, y, r = b.get("x", 0.0), b.get("y", 0.0), b.get("rotation", 0.0)
        if "parent" in b:
            px, py, pr = W[b["parent"]]
            t = math.radians(pr)
            W[b["name"]] = (px + math.cos(t) * x - math.sin(t) * y, py + math.sin(t) * x + math.cos(t) * y, pr + r)
        else:
            W[b["name"]] = (x, y, r)
    return W


def corners(w, h, cx, cy, rot):
    m = affine(w, h, cx, cy, rot)
    pts = np.array([[0, 0, 1], [w - 1, 0, 1], [0, h - 1, 1], [w - 1, h - 1, 1]], float)
    return pts @ m.T


def main():
    path = Path(sys.argv[1])
    sk = load_json(path)
    base = path.parent
    s = sk["skeleton"]
    W, H = int(s["width"]), int(s["height"])
    root = (-s["x"], s["y"] + H)
    wb = world_bones(sk["bones"])
    att = sk["skins"][0]["attachments"]
    img_dir = (base / s["images"]).resolve()
    place = load_json(base / "work" / "placement.json")["parts"]
    canvas = np.zeros((H, W, 4), np.float32)
    worst = 0.0
    for slot in sk["slots"]:
        name = slot["attachment"]
        a = att[slot["name"]][name]
        bx, by, br = wb[slot["bone"]]
        t = math.radians(br)
        wx = bx + math.cos(t) * a["x"] - math.sin(t) * a["y"]
        wy = by + math.sin(t) * a["x"] + math.cos(t) * a["y"]
        rot_screen = -(br + a.get("rotation", 0.0))
        cx, cy = root[0] + wx, root[1] - wy
        img = premul(load_rgba(img_dir / f"{name}.png"))
        h, w = img.shape[:2]
        assert (w, h) == (a["width"], a["height"]), f"{name}: size mismatch"
        q = place[name]
        err = np.abs(corners(w, h, cx, cy, rot_screen) - corners(w, h, q["cx"], q["cy"], q["rot"])).max()
        worst = max(worst, float(err))
        canvas = over(warp(img, affine(w, h, cx, cy, rot_screen), (W, H)), canvas)
    ref = premul(load_rgba(base / "assembled.png"))
    d = np.abs(canvas - ref).max(-1)
    print(f"{path.name}: {len(sk['slots'])} slots, {len(sk['bones'])} bones; max corner error {worst:.3f} px; "
          f"pixel diff mean {d.mean():.5f}, p99 {np.percentile(d, 99):.4f}, max {d.max():.4f}")
    bg = (0.16, 0.16, 0.2)
    vis = np.concatenate([to_rgb_on(ref, bg), to_rgb_on(canvas, bg), np.repeat(np.clip(d * 4, 0, 1)[..., None], 3, -1)], 1)
    cv2.imwrite(str(base / "work" / "spine_check.png"), cv2.cvtColor((vis * 255).astype(np.uint8), cv2.COLOR_RGB2BGR))
    sys.exit(0 if worst <= 2.0 else 1)


if __name__ == "__main__":
    main()
