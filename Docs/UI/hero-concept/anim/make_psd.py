"""Layered PSD of the setup pose (same placement as rig.py) for Photoshop -> Spine (PhotoshopToSpine script).

usage (from Docs/UI/hero-concept/anim/):
  uv run --no-project --with psd-tools --with pillow python -I make_psd.py ../spine/hero_wanderer_setup.psd

Layer order = draw order (top layer = front). One layer per attachment, rotation / head scale baked into the pixels.
Eye slots are groups tagged "[slot]" holding the open (visible) and closed (hidden) eye, so the script puts both
attachments in one slot. Every other layer name = attachment = slot name (same names as the .spine project).
"""
import sys
from pathlib import Path

from PIL import Image
from psd_tools import PSDImage
from psd_tools.api.layers import Group, PixelLayer

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rig  # noqa: E402

SIZE, ORIGIN = (1000, 1500), (500, 1420)


def placed(bone, stem, x, y, rot):
    im = rig.img(stem)
    if rig.under_head(bone):
        hx, hy = rig.BONES["head"][1], rig.BONES["head"][2]
        x, y = hx + (x - hx) * rig.HEAD_SCALE, hy + (y - hy) * rig.HEAD_SCALE
        im = im.resize((round(im.width * rig.HEAD_SCALE), round(im.height * rig.HEAD_SCALE)), Image.LANCZOS)
    im = im.rotate(rot, expand=True, resample=Image.BICUBIC)
    cx, cy = ORIGIN[0] + x, ORIGIN[1] - y
    return im, int(cx - im.width / 2), int(cy - im.height / 2)


def main(out):
    layers = []  # back -> front: (slot, [(name, img, left, top, visible)])
    for slot, bone, stem, x, y, rot in rig.PARTS:
        items = [(stem, *placed(bone, stem, x, y, rot), True)]
        for s2, x2, y2, r2 in rig.EXTRA_ATTACHMENTS.get(slot, []):
            items.append((s2, *placed(bone, s2, x2, y2, r2), False))
        layers.append((slot, items))
    # crop the canvas to the content + margin
    l = min(i[2] for _, it in layers for i in it); t = min(i[3] for _, it in layers for i in it)
    r = max(i[2] + i[1].width for _, it in layers for i in it); b = max(i[3] + i[1].height for _, it in layers for i in it)
    m = 20; dx, dy = l - m, t - m
    psd = PSDImage.new("RGBA", (r - l + 2 * m, b - t + 2 * m))
    for slot, items in layers:  # psd-tools appends on top, so back -> front order works
        if len(items) == 1:
            name, im, x, y, vis = items[0]
            PixelLayer.frompil(im, psd, name, y - dy, x - dx)
        else:
            g = Group.new(psd, f"{slot} [slot]", open_folder=True)
            for name, im, x, y, vis in reversed(items):  # first item (default attachment) ends on top
                lay = PixelLayer.frompil(im, g, name, y - dy, x - dx)
                lay.visible = vis
    psd.save(out)
    comp = Image.new("RGBA", psd.size, (255, 255, 255, 255))
    for slot, items in layers:
        name, im, x, y, vis = items[0]
        comp.alpha_composite(im, (x - dx, y - dy))
    comp.convert("RGB").save(Path(out).with_suffix(".check.png"))
    print("saved", out, psd.size, "layers", sum(len(i) for _, i in layers))


if __name__ == "__main__":
    main(sys.argv[1])
