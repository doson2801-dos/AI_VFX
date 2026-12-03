"""Spine CLI frames (512x512 @12 fps, fixed crop -> same origin, lastFrame on) -> export/<clip>.png (one row) + .json
(same format as ../sprite: frame_size, origin, loop, enter / exit pose, per-frame duration) + .gif + contact sheets.
Checks the chain: every clip's first / last frame vs the shared poses N (setup = demo) and R1 (run t=0).
usage (from kimono_b/v3/): uv run --no-project --with pillow --with numpy python -I scripts/pack.py <frames dir>
"""
import glob
import json
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
SRC = Path(sys.argv[1]); OUT = ROOT / "export"; OUT.mkdir(exist_ok=True)
FS, FPS = 512, 12
ORIGIN = (274, 436)
CLIPS = {"idle": (True, "N", "N"), "run_start": (False, "N", "R1"), "run": (True, "R1", "R1"), "run_stop": (False, "R1", "N"),
         "attack": (False, "N", "N"), "skill": (False, "N", "N"), "hit": (False, "N", "N"), "die": (False, "N", "end")}
F = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 22)
FR = {}
for c in CLIPS:
    fs = sorted(glob.glob(str(SRC / f"kimono_b-{c}_*.png")), key=lambda f: int(re.findall(r"_(\d+)\.png$", f)[0]))
    FR[c] = [Image.open(f).convert("RGBA") for f in fs]
P = {"N": FR["idle"][0], "R1": FR["run"][0]}


def same(a, b):
    return np.abs(np.asarray(a).astype(int) - np.asarray(b).astype(int)).max() <= 2   # Spine AA rounding


report = {}
for c, (loop, en, ex) in CLIPS.items():
    fr = FR[c]
    ok_in = same(fr[0], P[en]); ok_out = same(fr[-1], P[ex]) if ex in P else True
    if ok_in: fr[0] = P[en]                                     # make the boundary frames byte-identical
    if ex in P and ok_out: fr[-1] = P[ex]
    edge = [i for i, f in enumerate(fr) if (b := f.getbbox()) and (b[0] == 0 or b[1] == 0 or b[2] == FS or b[3] == FS)]
    report[c] = dict(frames=len(fr), enter_ok=bool(ok_in), exit_ok=bool(ok_out), edge=edge)
    sheet = Image.new("RGBA", (FS * len(fr), FS))
    for i, f in enumerate(fr):
        sheet.alpha_composite(f, (FS * i, 0))
    sheet.save(OUT / f"{c}.png")
    dur = [round(1000 / FPS)] * len(fr)
    json.dump({"image": f"{c}.png", "loop": loop, "frame_size": [FS, FS], "origin": {"x": ORIGIN[0], "y": ORIGIN[1]},
               "enter_pose": en, "exit_pose": ex, "fps": FPS,
               "frames": [{"x": FS * i, "y": 0, "w": FS, "h": FS, "duration_ms": d} for i, d in enumerate(dur)]},
              open(OUT / f"{c}.json", "w"), indent=1)
    gif = []
    for f in fr:
        bg = Image.new("RGBA", (FS, FS), (200, 200, 206, 255)); bg.alpha_composite(f)
        gif.append(bg.convert("RGB").quantize(colors=255, method=Image.Quantize.MEDIANCUT))
    gif[0].save(OUT / f"{c}.gif", save_all=True, append_images=gif[1:], duration=dur, loop=0, disposal=2)
json.dump(report, open(OUT / "check.json", "w"), indent=1)
# contact: demo + first / key frame of the 6 main clips
demo = Image.open(ROOT.parent / "source" / "demo_v3_master.png").convert("RGB")
demo = demo.resize((round(demo.width * FS / demo.height), FS))
keys = [("idle", 0), ("run", 2), ("attack", 3), ("attack", 4), ("skill", 6), ("hit", 1), ("die", -1)]
cs = Image.new("RGB", (demo.width + 20 + (FS + 10) * len(keys), FS + 40), (235, 235, 240))
cs.paste(demo, (0, 40)); d = ImageDraw.Draw(cs); d.text((10, 8), "demo (master)", fill=(30, 30, 30), font=F)
x = demo.width + 20
for c, k in keys:
    bg = Image.new("RGBA", (FS, FS), (200, 200, 206, 255)); bg.alpha_composite(FR[c][k]); cs.paste(bg.convert("RGB"), (x, 40))
    d.text((x + 8, 8), f"{c} {k if k >= 0 else len(FR[c]) - 1}", fill=(30, 30, 30), font=F); x += FS + 10
cs.save(OUT / "contact_demo_vs_anims.png")
rows = []
for c in CLIPS:
    fr = FR[c]; r = Image.new("RGB", (160 + 256 * len(fr), 256), (40, 30, 60)); ImageDraw.Draw(r).text((10, 115), c, fill=(255, 255, 255), font=F)
    for i, f in enumerate(fr):
        bg = Image.new("RGBA", (FS, FS), (40, 30, 60, 255)); bg.alpha_composite(f); r.paste(bg.convert("RGB").resize((256, 256), Image.LANCZOS), (160 + 256 * i, 0))
    rows.append(r)
allf = Image.new("RGB", (max(r.width for r in rows), 256 * len(rows)), (20, 15, 30))
for i, r in enumerate(rows):
    allf.paste(r, (0, 256 * i))
allf.save(OUT / "contact_all_frames.png")
print(json.dumps(report))
