"""Facing-right set: keep both arms, move only the dao into the screen-left (hanging) fist.
The dao keeps its length and is rotated about the grip so its tip rests on the ground.
usage: move_dao.py SRC_LAYERS OUT_DIR {out|front}
  out   = tip points away from the body (screen-left)
  front = tip points forward, across the legs (screen-right)"""
import json, math, sys
from pathlib import Path
from PIL import Image

src, out, mode = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3]
out.mkdir(parents=True, exist_ok=True)
d = json.load(open(src / "layers.json")); P = {k: dict(v) for k, v in d["parts"].items()}
GROUND = 995
arm = P["arm_L"]; fist = (arm["x"] + 60, arm["y"] + 290)              # centre of the hanging fist
dao = Image.open(src / "dao.png"); w, h = dao.size
grip, tip = (43, 100), (203, 622)                                     # grip centre / blade tip in dao.png
if mode == "out":                                                     # mirror so the tip points left
    dao = dao.transpose(Image.FLIP_LEFT_RIGHT); grip, tip = (w - 1 - grip[0], grip[1]), (w - 1 - tip[0], tip[1])
pad = Image.new("RGBA", (w + 2 * h, 3 * h)); pad.alpha_composite(dao, (h, h))
c = (h + grip[0], h + grip[1])
def place(a):                                                         # a: PIL degrees, + = CCW = tip swings to +x
    r = pad.rotate(a, center=c, resample=Image.BICUBIC); bb = r.getbbox()
    return r, bb, fist[1] - c[1] + bb[3]                              # canvas y of the lowest blade pixel
sign = 1 if mode == "front" else -1                                   # front: tip to +x ; out: tip to -x
lo, hi = 0.0, 80.0                                                    # smallest tilt whose blade stays above GROUND
for _ in range(30):
    mid = (lo + hi) / 2
    if place(sign * mid)[2] > GROUND: lo = mid
    else: hi = mid
rot = sign * hi
r, bb, _ = place(rot); r = r.crop(bb)
gx, gy = c[0] - bb[0], c[1] - bb[1]
P["dao"].update(x=fist[0] - gx, y=fist[1] - gy, w=r.width, h=r.height, pivot=list(fist),
                note=f"moved into screen-left fist, {mode}, rotated {rot:.1f} deg (length kept)")
minx = min(0, min(p["x"] for p in P.values())); maxx = max(d["canvas"][0], max(p["x"] + p["w"] for p in P.values()))
off = -minx + (8 if minx < 0 else 0); W = maxx + off + (8 if maxx > d["canvas"][0] else 0)
for p in P.values():
    p["x"] += off; p["pivot"] = [p["pivot"][0] + off, p["pivot"][1]]
order = [n for n in d["order_back_to_front"] if n != "dao"]
order.insert(order.index("arm_L"), "dao")                             # behind the fist that holds it
if mode == "front":                                                   # charm hangs in front of the blade
    order.remove("charm"); order.insert(order.index("dao") + 1, "charm")
for n in P:
    (r if n == "dao" else Image.open(src / f"{n}.png")).save(out / f"{n}.png")
json.dump({"source": d["source"] + f"; dao moved to screen-left fist ({mode})", "canvas": [W, d["canvas"][1]],
           "order_back_to_front": order, "parts": P}, open(out / "layers.json", "w"), ensure_ascii=False, indent=1)
cv = Image.new("RGBA", (W, d["canvas"][1]))
for n in order:
    if "closed" in n: continue
    cv.alpha_composite(Image.open(out / f"{n}.png"), (P[n]["x"], P[n]["y"]))
cv.save(out / "_recompose.png"); print(mode, round(rot, 1), W)
