"""Per-part ChatGPT clean-up: one edit per part (part alone on white), then register back and keep concept pixels.
  python3 cut/redo.py make     -> cut/redo/<job>_in.png + cut/redo/jobs.json (manifest for gpt_image batch)
  uv run ... python -I cut/redo.py merge   -> cut/full/<part>.png for the redone parts
"""
import json, sys
from pathlib import Path
import numpy as np
from PIL import Image
HERE = Path(__file__).resolve().parent
R = HERE / "redo"
META = json.load(open(HERE / "parts.json")); W, H = META["size"]
JOBS = {  # job: (parts it covers, what to say about it)
 "hair": (["hair"], "the spiky red hair mass of the character (the hair only, no face, no skin, no ponytail). Complete the inner area that was hidden by the face so the hair is one solid hair shape seen from the front, keep every outer spike exactly"),
 "head": (["head"], "a bald head with face and ear, no hair. Remove every hair strand and hair outline line lying on the face and forehead, leave clean skin there; keep the mouth smile, nose, ear, chin and neck exactly; no eyes, no eyebrows"),
 "weapon": (["weapon"], "a single broad single-edged dadao saber with ring pommel, wrapped handle and round gold guard. Draw it as one complete clean weapon: remove all pieces of hand, scarf and hair stuck on it, complete the blade and handle where they were hidden, keep its exact outline, length, width, angle and tip shape"),
 "torso": (["torso"], "a sleeveless cream vest torso with navy inner shirt and the navy scarf collar. Complete it as one clean torso piece, keep shape, patches and stitches exactly"),
 "scarf_neck": (["scarf_neck"], "the navy scarf wrapped around the neck. Remove the lavender blade fragments, make it one clean scarf wrap, keep its shape exactly"),
 "upperarm_L": (["upperarm_L"], "a bare upper arm with a cream cloth wrap around the elbow. Remove the navy band at the shoulder, complete the shoulder end as bare skin with a rounded top, keep shape exactly"),
 "leg_L": (["thigh_L", "shin_boot_L"], "one leg: baggy navy torn trouser leg (with a brown waistband at the top) ending in a cream ankle wrap and a brown boot tied with rope. Remove all beige jacket-cloth fragments stuck on the trousers, make it one complete clean leg, keep shape, tears and outline exactly"),
 "leg_R": (["thigh_R", "shin_boot_R"], "one leg: baggy navy torn trouser leg with a sewn patch (brown waistband at the top) ending in a cream ankle wrap and a brown boot tied with rope. Remove all beige jacket-cloth fragments stuck on the trousers, make it one complete clean leg, keep shape, tears and outline exactly"),
 "hem_L": (["hem_L"], "a torn beige jacket flap. Remove stray skin and outline fragments, complete it as one clean flap, keep the torn edges exactly"),
 "hem_R": (["hem_R"], "a torn beige jacket flap with a sewn navy patch. Remove stray fragments and white holes that are not tears, complete it as one clean flap, keep the torn edges exactly"),
}
PAD = 40

def crop_box(parts):
    a = np.zeros((H, W), bool)
    for p in parts:
        a |= np.asarray(Image.open(HERE / "full" / f"{p}.png"))[..., 3] > 0
    ys, xs = np.nonzero(a)
    return [int(v) for v in (max(0, xs.min() - PAD), max(0, ys.min() - PAD), min(W, xs.max() + PAD), min(H, ys.max() + PAD))]

def make():
    jobs = []
    for j, (parts, desc) in JOBS.items():
        bb = crop_box(parts)
        c = Image.new("RGBA", (W, H))
        for p in parts[::-1]:
            c.alpha_composite(Image.open(HERE / "full" / f"{p}.png"))
        w = Image.new("RGB", (bb[2] - bb[0], bb[3] - bb[1]), "white"); cc = c.crop(bb); w.paste(cc, (0, 0), cc)
        w.save(R / f"{j}_in.png")
        jobs.append(dict(id=j, mode="edit", edit_target=f"{j}_in.png", out=f"{j}_gen.png",
            prompt=f"This is one body part cut out of a finished chibi character illustration, for 2D skeletal animation: {desc}. "
                   "Only clean and complete it: keep the same art style, colours, shading and thin dark outline, the same size, position and framing in the image, and do not redraw or restyle the parts that are already clean. Plain white background, nothing else in the image, no text."))
        json.dump(bb, open(R / f"{j}_box.json", "w"))
    json.dump(dict(version=1, jobs=jobs), open(R / "jobs.json", "w"), indent=1)

def merge():
    import scipy.ndimage as nd
    for j, (parts, _) in JOBS.items():
        g = R / f"{j}_gen.png"
        if not g.exists(): print("missing", j); continue
        x0, y0, x1, y1 = json.load(open(R / f"{j}_box.json")); bw, bh = x1 - x0, y1 - y0
        gi = np.asarray(Image.open(g).convert("RGB").resize((bw, bh), Image.LANCZOS)).astype(float)
        ref = np.asarray(Image.open(R / f"{j}_in.png").convert("RGB")).astype(float)
        rm = ref.min(2) < 236
        best = None   # small shift search
        for dy in range(-12, 13, 2):
            for dx in range(-12, 13, 2):
                sh = np.roll(np.roll(gi, dy, 0), dx, 1)
                e = np.abs(sh[rm] - ref[rm]).mean()
                if best is None or e < best[0]: best = (e, dx, dy)
        e, dx, dy = best; gi = np.roll(np.roll(gi, dy, 0), dx, 1)
        ga = ~((gi.min(2) >= 236) & (gi.max(2) - gi.min(2) < 18))
        ga = nd.binary_opening(ga, iterations=1)
        lab, n = nd.label(ga); sz = nd.sum(ga, lab, range(1, n + 1)); ga = np.isin(lab, np.nonzero(sz >= 0.02 * sz.max())[0] + 1)
        holes = nd.binary_fill_holes(ga) & ~ga; hl, hn = nd.label(holes)
        hs = nd.sum(holes, hl, range(1, hn + 1)); ga |= np.isin(hl, np.nonzero(hs < 60)[0] + 1)   # pin holes only
        # shape rule: the part never grows past its concept silhouette except where a part in front hid it
        order = META["order_front_to_back"]
        own = np.zeros((H, W), bool); front = np.zeros((H, W), bool)
        for p in parts:
            own |= np.asarray(Image.open(HERE / "visible" / f"{p}.png"))[..., 3] > 0
        for p in order[:min(order.index(q) for q in parts)]:
            front |= np.asarray(Image.open(HERE / "visible" / f"{p}.png"))[..., 3] > 0
        allowed = nd.binary_dilation(own, iterations=2) | nd.binary_dilation(front, iterations=2)
        if j == "weapon":
            allowed[:] = True        # the blade is drawn whole
        ga &= allowed[y0:y1, x0:x1]
        rgb = gi.copy(); keep = rm & (np.abs(gi - ref).mean(2) < 30); rgb[keep] = ref[keep]   # concept pixels where they agree
        a = nd.gaussian_filter(ga.astype(float), 0.6) * 255
        piece = np.zeros((H, W, 4)); piece[y0:y1, x0:x1, :3] = rgb; piece[y0:y1, x0:x1, 3] = a
        name = parts[0] if len(parts) == 1 else f"leg_{j[-1]}"
        Image.fromarray(piece.astype(np.uint8), "RGBA").save(HERE / "full" / f"{name}.png")
        print(j, "err", round(e, 1), "shift", dx, dy)

{"make": make, "merge": merge}[sys.argv[1]]()
