"""Build final part images, assembled.png, compare.png and the Spine skeleton JSON from a fitted layout.

usage (from project root):
  uv run --no-project --with pillow --with numpy --with scipy --with opencv-python-headless \
      python -I tools/hero_parts/build_parts.py tools/hero_parts/config_m.json [--no-transfer]

Inputs : <out_dir>/sheet_parts/*.png, <out_dir>/work/layout_fit.json, optional tools/hero_parts/layout_<c>_adjust.json
         (per-part overrides merged on top of the fit, e.g. hidden legs), the original image.
Outputs: <out_dir>/images_gen/<part>.png   sheet part rescaled to the original pixel density (pure ChatGPT art)
         <out_dir>/images/<part>.png       same, plus "texture transfer": where the part is the visible top layer in
                                           the original pose and colours agree, the original pixels replace the
                                           generated ones (feathered); small silhouette gaps are filled from the
                                           original; trim parts lose pixels that stick outside the original
                                           silhouette. Hidden areas stay generated.
         <out_dir>/assembled.png, assembled_gen.png, compare.png, compare_gen.png (original | assembled | diff)
         <out_dir>/hero_<c>.json            Spine 4.2 skeleton (bones, slots, default skin region attachments)
         <out_dir>/work/placement.json      final per-image placement (centre, rot) used by the checker
Every image is used at scale 1 (only rotation) in Spine.
"""
import argparse
import math
import sys
from pathlib import Path

import cv2
import numpy as np
from scipy import ndimage as ndi

sys.path.insert(0, str(Path(__file__).resolve().parent))
from common import affine, load_json, load_rgba, over, part_image, premul, save_json, save_rgba, to_rgb_on, warp  # noqa

ROOT = Path(__file__).resolve().parent
MARGIN = 4
PAD = 16
AGREE = 0.2       # max blurred colour difference for taking original pixels
GAP = 3           # fill silhouette gaps up to this distance (px) from a part
BORDER = 5        # keep-out band (px) around parts drawn above
BORDER_PART = {"belt": 16, "hand_R": 10, "saya": 10, "gourd": 10}   # wider band for loose / small overlays
NO_TRANSFER = {"katana"}   # keep pure generated art (original blade is crossed by hair / hand)
TRIM = {"hair_back", "hair_front", "coat_front", "coat_back", "belt"}

# bone: (parent, part used to derive the joint, joint rule)
LIMBS = {
    "arm_R": ("arm_upper_R", "arm_lower_R", "hand_R"),
    "arm_L": ("arm_upper_L", "arm_lower_L", "hand_L"),
    "leg_R": ("leg_upper_R", "leg_lower_R", "foot_R"),
    "leg_L": ("leg_upper_L", "leg_lower_L", "foot_L"),
}


# ----------------------------------------------------------------------------------------------- images
def upright(prem, p):
    img = part_image(prem, p.get("flip", False))
    h, w = img.shape[:2]
    nw, nh = max(1, int(round(w * p["sx"]))), max(1, int(round(h * p["sy"])))
    out = cv2.resize(img, (nw, nh), interpolation=cv2.INTER_CUBIC if p["sx"] > 1 else cv2.INTER_AREA)
    out = np.clip(out, 0, 1)
    out[..., :3] = np.minimum(out[..., :3], out[..., 3:4])
    return np.pad(out, ((PAD, PAD), (PAD, PAD), (0, 0)))


def straight(prem):
    a = prem[..., 3:4]
    return np.where(a > 1e-4, prem[..., :3] / np.maximum(a, 1e-4), 0)


def render_imgs(imgs, place, order, size):
    w, h = size
    canvas = np.zeros((h, w, 4), np.float32)
    for n in order:
        img = imgs[n]
        q = place[n]
        m = affine(img.shape[1], img.shape[0], q["cx"], q["cy"], q["rot"])
        canvas = over(warp(img, m, (w, h)), canvas)
    return canvas


def owner(imgs, place, order, size, thr=0.5):
    w, h = size
    own = np.full((h, w), -1, np.int32)
    for i, n in enumerate(order):
        img = imgs[n]
        q = place[n]
        m = affine(img.shape[1], img.shape[0], q["cx"], q["cy"], q["rot"])
        own[cv2.warpAffine(img[..., 3], m, (w, h)) > thr] = i
    return own


def own_mask(imgs, place, n, size, thr=0.5):
    img, q = imgs[n], place[n]
    m = affine(img.shape[1], img.shape[0], q["cx"], q["cy"], q["rot"])
    return cv2.warpAffine(img[..., 3], m, size) > thr


def transfer(imgs, place, order, orig):
    """Replace visible, colour-consistent pixels of each part by the original's pixels."""
    h, w = orig.shape[:2]
    own = owner(imgs, place, order, (w, h))
    oa = orig[..., 3]
    # silhouette gaps: opaque original pixels nobody covers -> nearest owner within GAP px
    gap = (own < 0) & (oa > 0.05)
    dist, (iy, ix) = ndi.distance_transform_edt(own < 0, return_indices=True)
    fill = gap & (dist <= GAP)
    # pixels within BORDER px of a part drawn above part i are not taken by part i (avoids copying a
    # neighbour's edge, e.g. a sash tail or sword handle, into the part below when outlines differ slightly)
    above = np.zeros((h, w), bool)
    near_above = [None] * len(order)
    for i in range(len(order) - 1, -1, -1):
        near_above[i] = above.copy()
        mk = own_mask(imgs, place, order[i], (w, h))
        above |= ndi.binary_dilation(mk, iterations=BORDER_PART.get(order[i], BORDER))
    own_f = own.copy()
    own_f[fill] = own[iy[fill], ix[fill]]
    orig_s = straight(orig)
    out = {}
    for i, n in enumerate(order):
        img = imgs[n].copy()
        if n in NO_TRANSFER:
            out[n] = img
            continue
        q = place[n]
        ih, iw = img.shape[:2]
        m = affine(iw, ih, q["cx"], q["cy"], q["rot"])
        inv = dict(flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
        o_rgb = cv2.warpAffine(orig_s, m, (iw, ih), **inv)
        o_a = cv2.warpAffine(oa, m, (iw, ih), **inv)
        mine = cv2.warpAffine(((own_f == i) & ~near_above[i]).astype(np.float32), m, (iw, ih), **inv) > 0.5
        gapm = cv2.warpAffine((fill & (own_f == i)).astype(np.float32), m, (iw, ih), **inv) > 0.5
        u_rgb = straight(img)
        u_a = img[..., 3]
        agree = np.abs(cv2.GaussianBlur(u_rgb, (0, 0), 5) - cv2.GaussianBlur(o_rgb, (0, 0), 5)).mean(-1) < AGREE
        mask = mine & (o_a > 0.5) & (((u_a > 0.5) & agree) | gapm)
        mask = ndi.binary_opening(mask, iterations=1)
        wgt = np.clip(ndi.distance_transform_edt(mask) / 4.0, 0, 1)
        wgt = np.where(gapm & mask, 1.0, wgt)
        rgb = wgt[..., None] * o_rgb + (1 - wgt[..., None]) * u_rgb
        a = np.where(mask, np.maximum(u_a * (1 - wgt) + o_a * wgt, np.where(gapm, o_a, 0)), u_a)
        if n in TRIM:   # drop visible pixels that stick out of the original silhouette
            out_sil = mine & (u_a > 0) & (cv2.GaussianBlur(o_a, (0, 0), 1.0) < 0.5)
            a = np.where(out_sil, a * cv2.GaussianBlur(o_a, (0, 0), 1.0) * 2, a)
            a = np.clip(a, 0, 1)
        res = np.concatenate([rgb * a[..., None], a[..., None]], -1).astype(np.float32)
        out[n] = res
        print(f"  transfer {n:12s} {mask.mean() * 100:5.1f}% of image from original")
    return out


def crop(img, q):
    """Crop to alpha bbox + MARGIN and move the placement centre accordingly."""
    ys, xs = np.nonzero(img[..., 3] > 1.0 / 255)
    y0, y1 = max(0, ys.min() - MARGIN), min(img.shape[0], ys.max() + 1 + MARGIN)
    x0, x1 = max(0, xs.min() - MARGIN), min(img.shape[1], xs.max() + 1 + MARGIN)
    h, w = img.shape[:2]
    c_old = np.array([(w - 1) / 2, (h - 1) / 2])
    c_new = np.array([x0 + (x1 - x0 - 1) / 2, y0 + (y1 - y0 - 1) / 2])
    t = math.radians(q["rot"])
    r = np.array([[math.cos(t), -math.sin(t)], [math.sin(t), math.cos(t)]])
    d = r @ (c_new - c_old)
    return img[y0:y1, x0:x1], {"cx": q["cx"] + d[0], "cy": q["cy"] + d[1], "rot": q["rot"]}


def compare(orig, comp, path):
    bg = (0.16, 0.16, 0.2)
    a, b = to_rgb_on(orig, bg), to_rgb_on(comp, bg)
    diff = np.clip(np.abs(a - b).mean(-1, keepdims=True) * 3, 0, 1)
    d = a * 0.35 + np.concatenate([diff, diff * 0.2, diff * 0.2], -1)
    img = np.concatenate([a, b, np.clip(d, 0, 1)], 1)
    cv2.imwrite(str(path), cv2.cvtColor((img * 255).astype(np.uint8), cv2.COLOR_RGB2BGR))
    alpha_iou = ((orig[..., 3] > .5) & (comp[..., 3] > .5)).sum() / max(1, ((orig[..., 3] > .5) | (comp[..., 3] > .5)).sum())
    return float(np.abs(a - b).mean()), float(alpha_iou)


# ----------------------------------------------------------------------------------------------- skeleton
def axis_point(q, img, t):
    """Point on the part's long (vertical, image-space) axis: t=0 top edge, t=1 bottom edge -> screen coords."""
    h = img.shape[0]
    v = np.array([0.0, (t - 0.5) * h])
    r = math.radians(q["rot"])
    return np.array([q["cx"] - math.sin(r) * v[1], q["cy"] + math.cos(r) * v[1]])


def joints(place, imgs, root):
    J = {}
    def ap(n, t):
        return axis_point(place[n], imgs[n], t)
    for side in ("R", "L"):
        up, lo, end = LIMBS[f"arm_{side}"]
        J[f"shoulder_{side}"] = ap(up, 0.12)
        J[f"elbow_{side}"] = (ap(up, 0.9) + ap(lo, 0.1)) / 2
        J[f"wrist_{side}"] = ap(lo, 0.9)
        J[f"hand_end_{side}"] = np.array([place[end]["cx"], place[end]["cy"]])
        up, lo, end = LIMBS[f"leg_{side}"]
        J[f"hip_{side}"] = ap(up, 0.08)
        J[f"knee_{side}"] = (ap(up, 0.9) + ap(lo, 0.1)) / 2
        J[f"ankle_{side}"] = ap(lo, 0.88)
        J[f"toe_{side}"] = np.array([place[end]["cx"], place[end]["cy"]])
    J["neck"] = ap("torso", 0.06)
    J["waist"] = ap("belt", 0.18)          # sash knot height
    J["head_top"] = ap("head", 0.0)
    J["hair_back"] = ap("hair_back", 0.2)
    J["saya"] = axis_point_x(place["saya"], imgs["saya"], 0.06)
    J["saya_end"] = axis_point_x(place["saya"], imgs["saya"], 1.0)
    J["katana_grip"] = np.array([place["hand_R"]["cx"], place["hand_R"]["cy"]])
    J["katana_tip"] = axis_point_x(place["katana"], imgs["katana"], 1.0)
    J["gourd"] = ap("gourd", 0.05)
    J["root"] = root
    return J


def axis_point_x(q, img, t):
    """Point on the horizontal image axis (for katana / saya drawn horizontally): t=0 left, t=1 right."""
    w = img.shape[1]
    u = (t - 0.5) * w
    r = math.radians(q["rot"])
    return np.array([q["cx"] + math.cos(r) * u, q["cy"] + math.sin(r) * u])


def build_spine(place, imgs, order, size, char, root):
    J = joints(place, imgs, root)

    def sp(pt):           # screen -> spine world (y up, origin at root)
        return np.array([pt[0] - root[0], root[1] - pt[1]])

    def ang(a, b):        # spine angle of the direction a -> b (screen points)
        d = sp(b) - sp(a)
        return math.degrees(math.atan2(d[1], d[0]))

    def ln(a, b):
        return float(np.linalg.norm(np.asarray(b) - np.asarray(a)))

    # name: (parent, world pos (screen), world spine rotation, length)
    B = {"root": (None, J["root"], 0.0, 0.0)}
    B["hip"] = ("root", J["waist"], 90.0, 0.0)
    B["torso"] = ("hip", J["waist"], ang(J["waist"], J["neck"]), ln(J["waist"], J["neck"]))
    B["head"] = ("torso", J["neck"], ang(J["neck"], J["head_top"]), ln(J["neck"], J["head_top"]))
    B["hair_back"] = ("head", J["hair_back"], 90.0, 0.0)
    B["hair_front"] = ("head", J["head_top"], 90.0, 0.0)
    for s in ("R", "L"):
        B[f"arm_upper_{s}"] = ("torso", J[f"shoulder_{s}"], ang(J[f"shoulder_{s}"], J[f"elbow_{s}"]),
                               ln(J[f"shoulder_{s}"], J[f"elbow_{s}"]))
        B[f"arm_lower_{s}"] = (f"arm_upper_{s}", J[f"elbow_{s}"], ang(J[f"elbow_{s}"], J[f"wrist_{s}"]),
                               ln(J[f"elbow_{s}"], J[f"wrist_{s}"]))
        B[f"hand_{s}"] = (f"arm_lower_{s}", J[f"wrist_{s}"], ang(J[f"wrist_{s}"], J[f"hand_end_{s}"]),
                          ln(J[f"wrist_{s}"], J[f"hand_end_{s}"]) * 2)
        B[f"leg_upper_{s}"] = ("hip", J[f"hip_{s}"], ang(J[f"hip_{s}"], J[f"knee_{s}"]),
                               ln(J[f"hip_{s}"], J[f"knee_{s}"]))
        B[f"leg_lower_{s}"] = (f"leg_upper_{s}", J[f"knee_{s}"], ang(J[f"knee_{s}"], J[f"ankle_{s}"]),
                               ln(J[f"knee_{s}"], J[f"ankle_{s}"]))
        B[f"foot_{s}"] = (f"leg_lower_{s}", J[f"ankle_{s}"], ang(J[f"ankle_{s}"], J[f"toe_{s}"]),
                          ln(J[f"ankle_{s}"], J[f"toe_{s}"]) * 2)
    B["coat_front"] = ("hip", J["waist"], -90.0, 0.0)
    B["coat_back"] = ("hip", J["waist"], -90.0, 0.0)
    B["belt"] = ("hip", J["waist"], 0.0, 0.0)
    B["saya"] = ("hip", J["saya"], ang(J["saya"], J["saya_end"]), ln(J["saya"], J["saya_end"]))
    B["gourd"] = ("belt", J["gourd"], -90.0, 0.0)
    B["katana"] = ("hand_R", J["katana_grip"], ang(J["katana_grip"], J["katana_tip"]),
                   ln(J["katana_grip"], J["katana_tip"]))
    bone_of = {n: n for n in order}

    world = {}
    bones = []
    for name, (parent, pos, rot, length) in B.items():
        wp = sp(pos)
        world[name] = (wp, rot)
        if parent is None:
            lx, ly, lr = wp[0], wp[1], rot
        else:
            pp, pr = world[parent]
            t = math.radians(-pr)
            d = wp - pp
            lx = math.cos(t) * d[0] - math.sin(t) * d[1]
            ly = math.sin(t) * d[0] + math.cos(t) * d[1]
            lr = rot - pr
        b = {"name": name}
        if parent:
            b["parent"] = parent
        if length > 0:
            b["length"] = round(length, 2)
        for k, v in (("x", lx), ("y", ly), ("rotation", (lr + 180) % 360 - 180)):
            if abs(v) > 1e-3:
                b[k] = round(v, 3)
        bones.append(b)

    slots, skin = [], {}
    for n in order:
        slots.append({"name": n, "bone": bone_of[n], "attachment": n})
        q = place[n]
        bp, br = world[bone_of[n]]
        c = sp((q["cx"], q["cy"]))
        t = math.radians(-br)
        d = c - bp
        ax = math.cos(t) * d[0] - math.sin(t) * d[1]
        ay = math.sin(t) * d[0] + math.cos(t) * d[1]
        rot = (-q["rot"] - br + 180) % 360 - 180
        h, w = imgs[n].shape[:2]
        skin[n] = {n: {"x": round(ax, 2), "y": round(ay, 2), "rotation": round(rot, 3), "width": w, "height": h}}
    W, H = size
    return {
        "skeleton": {"hash": f"slotfive_hero_{char}_parts_v1", "spine": "4.2", "x": round(-root[0], 2),
                     "y": round(root[1] - H, 2), "width": W, "height": H, "images": "./images/", "audio": ""},
        "bones": bones,
        "slots": slots,
        "skins": [{"name": "default", "attachments": skin}],
        "animations": {},
    }, J


# ----------------------------------------------------------------------------------------------- main
def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("config")
    ap.add_argument("--no-transfer", action="store_true")
    args = ap.parse_args()
    cfg = load_json(args.config)
    char = cfg["character"]
    out = Path(cfg["out_dir"])
    fit = load_json(out / "work" / "layout_fit.json")
    layout, order = fit["parts"], fit["order"]
    adj_path = ROOT / f"layout_{char}_adjust.json"
    if adj_path.exists():
        adj = load_json(adj_path)
        for n, v in adj.get("parts", {}).items():
            layout[n].update(v)
        order = adj.get("order", order)
    orig = premul(load_rgba(cfg["original"]))
    h, w = orig.shape[:2]
    imgs, place = {}, {}
    for n in order:
        prem = premul(load_rgba(out / "sheet_parts" / f"{n}.png"))
        imgs[n] = upright(prem, layout[n])
        place[n] = {"cx": layout[n]["cx"], "cy": layout[n]["cy"], "rot": layout[n]["rot"]}

    variants = {"gen": imgs}
    if not args.no_transfer:
        variants["final"] = transfer(imgs, place, order, orig)
    for tag, vimgs in variants.items():
        folder = out / ("images" if tag == "final" else "images_gen")
        cimgs, cplace = {}, {}
        for n in order:
            cimgs[n], cplace[n] = crop(vimgs[n], place[n])
            save_rgba(folder / f"{n}.png", cimgs[n])
        # reload as saved (8-bit) so assembled matches exactly what Spine gets
        cimgs = {n: premul(load_rgba(folder / f"{n}.png")) for n in order}
        comp = render_imgs(cimgs, cplace, order, (w, h))
        suffix = "" if tag == "final" else "_gen"
        save_rgba(out / f"assembled{suffix}.png", comp)
        err, iou = compare(orig, comp, out / f"compare{suffix}.png")
        print(f"{tag}: mean abs RGB diff vs original {err:.4f}, alpha IoU {iou:.4f}")
        if tag == "final" or args.no_transfer:
            final_imgs, final_place = cimgs, cplace
    ys, xs = np.nonzero(orig[..., 3] > 0.5)
    root = np.array([(final_place["foot_R"]["cx"] + final_place["foot_L"]["cx"]) / 2, float(ys.max())])
    spine, J = build_spine(final_place, final_imgs, order, (w, h), char, root)
    save_json(out / f"hero_{char}.json", spine)
    save_json(out / "work" / "placement.json", {"order": order, "root": root.tolist(), "parts": final_place,
                                                "joints": {k: [round(float(x), 2) for x in v] for k, v in J.items()}})
    # joint overlay for review
    vis = to_rgb_on(render_imgs(final_imgs, final_place, order, (w, h)), (0.16, 0.16, 0.2))
    vis = cv2.cvtColor((vis * 255).astype(np.uint8), cv2.COLOR_RGB2BGR)
    for k, v in J.items():
        cv2.circle(vis, (int(v[0]), int(v[1])), 7, (0, 255, 255), 2)
        cv2.putText(vis, k, (int(v[0]) + 8, int(v[1]) - 4), cv2.FONT_HERSHEY_SIMPLEX, 0.45, (0, 255, 255), 1)
    cv2.imwrite(str(out / "work" / "joints.png"), vis)
    print("saved", out / f"hero_{char}.json")


if __name__ == "__main__":
    main()
