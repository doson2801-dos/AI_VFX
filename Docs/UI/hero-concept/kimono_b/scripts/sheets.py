"""Pack the Spine CLI frame export (256x256 @12 fps, one fixed crop for every animation -> same origin) into
export/<anim>.png (one row of frames) + export/<anim>.json, a GIF per anim and a contact sheet of first frames.
usage (from kimono_b/):
  Spine.sh -u 4.3.26 -i spine/kimono_b.spine -o <frames dir> -e spine/export_frames.json
  uv run --no-project --with pillow python -I scripts/sheets.py <frames dir>
"""
import glob
import json
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
SRC = Path(sys.argv[1])
OUT = ROOT / "export"; OUT.mkdir(exist_ok=True)
E = json.load(open(ROOT / "spine" / "export_frames.json"))
S = E["scale"] / 100.0
ORIGIN = (round(-E["cropX"] * S, 1), round(256 + E["cropY"] * S, 1))   # root (between the feet, on the ground)
FPS = 12
LOOP = {"idle": True, "run": True, "attack": False, "skill": False, "hit": False, "die": False}
F = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 16)
firsts = []
for anim in LOOP:
    fs = sorted(glob.glob(str(SRC / f"kimono_b-{anim}_*.png")), key=lambda f: int(re.findall(r"_(\d+)\.png$", f)[0]))
    frames = [Image.open(f).convert("RGBA") for f in fs]
    if LOOP[anim] and len(frames) > 1 and list(frames[-1].getdata()) == list(frames[0].getdata()):
        frames = frames[:-1]                                     # last frame == first frame of the next loop
    sheet = Image.new("RGBA", (256 * len(frames), 256))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (256 * i, 0))
    sheet.save(OUT / f"{anim}.png")
    json.dump({"image": f"{anim}.png", "fps": FPS, "loop": LOOP[anim], "frame_size": [256, 256],
               "origin": {"x": ORIGIN[0], "y": ORIGIN[1], "note": "px from the frame's top-left: root = ground point between the feet"},
               "frames": [{"x": 256 * i, "y": 0, "w": 256, "h": 256, "duration_ms": round(1000 / FPS)} for i in range(len(frames))]},
              open(OUT / f"{anim}.json", "w"), indent=1)
    gif = []
    for fr in frames:
        bg = Image.new("RGBA", (256, 256), (205, 205, 212, 255)); bg.alpha_composite(fr)
        gif.append(bg.convert("RGB").quantize(colors=255, method=Image.Quantize.MEDIANCUT))
    gif[0].save(OUT / f"{anim}.gif", save_all=True, append_images=gif[1:], duration=round(1000 / FPS), loop=0, disposal=2)
    firsts.append((anim, frames[0], len(frames)))
    print(anim, len(frames), "frames")
cs = Image.new("RGBA", (256 * len(firsts) + 10 * (len(firsts) + 1), 256 + 40), (240, 240, 244, 255))
d = ImageDraw.Draw(cs)
for i, (anim, fr, n) in enumerate(firsts):
    x = 10 + i * 266
    cs.alpha_composite(Image.new("RGBA", (256, 256), (205, 205, 212, 255)), (x, 10)); cs.alpha_composite(fr, (x, 10))
    ox, oy = x + ORIGIN[0], 10 + ORIGIN[1]
    d.line([(ox - 6, oy), (ox + 6, oy)], fill=(220, 0, 0), width=2); d.line([(ox, oy - 6), (ox, oy + 6)], fill=(220, 0, 0), width=2)
    d.text((x + 4, 270), f"{anim} ({n} f{', loop' if LOOP[anim] else ''})", fill=(30, 30, 30), font=F)
cs.convert("RGB").save(OUT / "contact_first_frames.png")
print("origin", ORIGIN)
