"""Forest event motes preview: frames from Unity (menu Slot Five/VFX/Forest Mote/Capture Preview Frames)
-> one GIF per variant (half size, 30 fps) + contact sheet (6 moments x 4 variants) + zoom crop sheet.
Usage: python -I tools/slotfive_ui/forest_mote_preview.py [Docs/UI/forest-event-vfx/preview]
"""
import sys, os, glob
from PIL import Image, ImageDraw

out = sys.argv[1] if len(sys.argv) > 1 else "Docs/UI/forest-event-vfx/preview"
names = {"Exp": "EXP", "Str": "Cuong luc", "Agi": "Than phap", "Vit": "The luc"}
times = [0.1, 0.3, 0.5, 0.8, 1.1, 1.4]
fps = 30
cols = []
for v in names:
    files = sorted(glob.glob(os.path.join(out, "frames", v, "f_*.png")))
    if not files:
        raise SystemExit("no frames for " + v)
    imgs = [Image.open(f).convert("RGB") for f in files]
    small = [im.resize((540, 300), Image.LANCZOS) for im in imgs]
    pal = [s.quantize(colors=255, method=Image.MEDIANCUT, dither=Image.FLOYDSTEINBERG) for s in small]
    # hold the last (empty) frame a bit so the loop reads as one event
    durs = [round(1000 / fps)] * (len(pal) - 1) + [500]
    pal[0].save(os.path.join(out, f"forest_mote_{v}.gif"), save_all=True, append_images=pal[1:], duration=durs, loop=0, disposal=2)
    cols.append((v, [imgs[min(len(imgs) - 1, round(t * fps))] for t in times]))

# contact sheet: rows = variants, cols = moments (half size)
cw, ch, lab = 540, 300, 22
sheet = Image.new("RGB", (cw * len(times) + 110, (ch + 4) * len(cols) + lab), (24, 18, 32))
d = ImageDraw.Draw(sheet)
for j, t in enumerate(times):
    d.text((110 + j * cw + 6, 4), f"t = {t:.1f} s", fill=(230, 230, 230))
for i, (v, ims) in enumerate(cols):
    y = lab + i * (ch + 4)
    d.text((8, y + ch // 2), names[v], fill=(240, 240, 240))
    for j, im in enumerate(ims):
        sheet.paste(im.resize((cw, ch), Image.LANCZOS), (110 + j * cw, y))
sheet.save(os.path.join(out, "forest_mote_contact.png"))

# zoom sheet: effect area only (full res crop around x 405 px of the band) at t = 0.5 s for the 4 variants
zw, zh = 360, 420   # in 1080x600 pixels
zx = 810 - zw // 2
zoom = Image.new("RGB", (zw * 4, zh + lab), (24, 18, 32))
dz = ImageDraw.Draw(zoom)
for i, (v, ims) in enumerate(cols):
    zoom.paste(ims[2].crop((zx, 600 - zh - 20, zx + zw, 580)), (i * zw, lab))
    dz.text((i * zw + 6, 4), names[v] + " t=0.5s (2x)", fill=(240, 240, 240))
zoom.save(os.path.join(out, "forest_mote_zoom.png"))
print("ok", out)
