"""Export the Kimono B hakama parts for the art lead / Spine (art lead 2026-12-04: "xuất sheet ra rồi gửi folder cho tôi").
export/
  parts/<part>.png          cropped parts (as parts/)
  parts.json                box of each part on the 1024x1536 concept canvas + draw order (front -> back)
  kimono_b_hakama_setup.psd layers at their place on the concept canvas, back -> front; eyes as groups "eye_R [slot]" /
                            "eye_L [slot]" with the open eye visible and the closed one hidden (PhotoshopToSpine: untick
                            "Ignore hidden layers")
  sheet.png, recompose.png  previews
usage (from hakama/): uv run --no-project --with pillow --with psd-tools python -I export_parts.py
"""
import json
import shutil
from pathlib import Path

from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import Group, PixelLayer

ROOT = Path(__file__).resolve().parent
SRC, OUT = ROOT / "parts", ROOT / "export"
if OUT.exists():
    shutil.rmtree(OUT)
(OUT / "parts").mkdir(parents=True)
meta = json.loads((SRC / "parts.json").read_text())
for p in SRC.glob("*.png"):
    shutil.copy(p, OUT / "parts" / p.name)
shutil.copy(SRC / "parts.json", OUT / "parts.json")
shutil.copy(ROOT / "check" / "sheet.png", OUT / "sheet.png")
shutil.copy(ROOT / "check" / "recompose.png", OUT / "recompose.png")

W, H = meta["canvas"]
psd = PSDImage.new("RGBA", (W, H))
for name in reversed(meta["order_front_to_back"]):            # psd-tools appends on top: back -> front
    box = meta["parts"][name]
    im = Image.open(SRC / f"{name}.png").convert("RGBA")
    if name.startswith("eye_open_"):
        side = name[-1]
        g = Group.new(psd, f"eye_{side} [slot]", open_folder=True)
        cb = meta["parts"][f"eye_closed_{side}"]
        closed = PixelLayer.frompil(Image.open(SRC / f"eye_closed_{side}.png").convert("RGBA"), g, f"eye_closed_{side}", cb["y"], cb["x"])
        closed.visible = False
        PixelLayer.frompil(im, g, name, box["y"], box["x"])
    else:
        PixelLayer.frompil(im, psd, name, box["y"], box["x"])
psd.save(OUT / "kimono_b_hakama_setup.psd")
print("exported", OUT, len(list((OUT / "parts").glob("*.png"))), "png, psd", psd.size)
