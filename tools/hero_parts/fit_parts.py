"""Fit the sheet parts onto the original pose (scale / position / rotation per part + draw order).

usage (from project root):
  uv run --no-project --with pillow --with numpy --with scipy --with opencv-python-headless \
      python -I tools/hero_parts/fit_parts.py tools/hero_parts/config_m.json [--preview] [--sweeps 3]

Reads  <out_dir>/sheet_parts/*.png, the original image and tools/hero_parts/layout_<c>_init.json.
Writes <out_dir>/work/layout_fit.json and <out_dir>/work/fit_preview.png (original | composite | diff).
--preview only renders the initial layout (to check the guesses) without optimising.

Method: render all parts in draw order and compare with the original (premultiplied RGB + alpha, blurred) at
1/4 then 1/2 resolution. Coordinate descent: per part, a coarse translation search then Powell on
(cx, cy, rot, log sx, log sy) while the other parts stay fixed (below/above composites are cached, `over` is
associative). Then each part is tried at every draw-order position and kept where the loss is lowest.
Parts with "fit": false (hidden under clothes) keep their initial guess.
"""
import argparse
import math
from pathlib import Path

import cv2
import numpy as np
from scipy.optimize import minimize

import sys
sys.path.insert(0, str(Path(__file__).resolve().parent))
from common import affine, load_json, load_rgba, over, part_image, premul, render, save_json, to_rgb_on, warp, \
    save_rgba

ROOT = Path(__file__).resolve().parent


class Fitter:
    def __init__(self, parts, orig, layout, order, f, blur):
        self.parts, self.layout, self.order, self.f, self.blur = parts, layout, list(order), f, blur
        h, w = orig.shape[:2]
        self.size = (int(round(w * f)), int(round(h * f)))
        small = cv2.resize(orig, self.size, interpolation=cv2.INTER_AREA)
        self.target = self._blur(small)
        self.init = {k: dict(v) for k, v in layout.items()}

    def _blur(self, img):
        return cv2.GaussianBlur(img, (0, 0), self.blur) if self.blur > 0 else img

    def warp_part(self, name, p):
        img = part_image(self.parts[name], p.get("flip", False))
        ph, pw = img.shape[:2]
        m = affine(pw, ph, p["cx"], p["cy"], p["rot"], p["sx"], p["sy"], self.f)
        return warp(img, m, self.size)

    def composite(self, names):
        c = np.zeros((self.size[1], self.size[0], 4), np.float32)
        for n in names:
            c = over(self.warp_part(n, self.layout[n]), c)
        return c

    def loss_img(self, comp):
        d = np.abs(self._blur(comp) - self.target)
        return float(d[..., :3].mean() * 3 + d[..., 3].mean())

    def total(self):
        return self.loss_img(self.composite(self.order))

    def penalty(self, name, p):
        q = self.init[name]
        pen = 0.0
        ls, ly = math.log(p["sx"]), math.log(p["sy"])
        pen += max(0.0, abs(ls - ly) - 0.25) * 2.0            # keep aspect within ~28 %
        pen += max(0.0, abs(ls - math.log(q["sx"])) - 0.35)   # stay near the guessed size
        pen += max(0.0, abs(ly - math.log(q["sy"])) - 0.35)
        pen += max(0.0, math.hypot(p["cx"] - q["cx"], p["cy"] - q["cy"]) - 90) * 0.002
        pen += max(0.0, abs(p["rot"] - q["rot"]) - 30) * 0.002
        return pen

    def fit_part(self, name):
        i = self.order.index(name)
        below = self.composite(self.order[:i])
        above = self.composite(self.order[i + 1:])
        base = dict(self.layout[name])

        def make(x):
            p = dict(base)
            p.update(cx=x[0], cy=x[1], rot=x[2], sx=math.exp(x[3]), sy=math.exp(x[4]))
            return p

        def fun(x):
            p = make(x)
            return self.loss_img(over(above, over(self.warp_part(name, p), below))) + self.penalty(name, p)

        x0 = np.array([base["cx"], base["cy"], base["rot"], math.log(base["sx"]), math.log(base["sy"])])
        # coarse translation search (step ~ 2 px of the working resolution)
        step = 2.0 / self.f
        best = (fun(x0), x0)
        for dx in np.arange(-6, 7) * step:
            for dy in np.arange(-6, 7) * step:
                x = x0 + np.array([dx, dy, 0, 0, 0])
                v = fun(x)
                if v < best[0]:
                    best = (v, x)
        res = minimize(fun, best[1], method="Powell",
                       options={"xtol": 1e-2, "ftol": 1e-6, "maxfev": 600,
                                "direc": np.diag([4 / self.f, 4 / self.f, 2.0, 0.03, 0.03])})
        x = res.x if res.fun < best[0] else best[1]
        self.layout[name] = make(x)
        return min(res.fun, best[0])

    def reorder(self, name):
        cur = self.total()
        best = (cur, list(self.order))
        rest = [n for n in self.order if n != name]
        for k in range(len(rest) + 1):
            cand = rest[:k] + [name] + rest[k:]
            self.order = cand
            v = self.total()
            if v < best[0] - 1e-5:
                best = (v, cand)
        self.order = best[1]
        return best[0]


def preview(parts, orig, layout, order, out_path):
    h, w = orig.shape[:2]
    comp = render(parts, layout, order, (w, h))
    bg = (0.16, 0.16, 0.2)
    a = to_rgb_on(orig, bg)
    b = to_rgb_on(comp, bg)
    diff = np.clip(np.abs(a - b).mean(-1, keepdims=True) * 3, 0, 1)
    d = a * 0.35 + np.concatenate([diff, diff * 0.2, diff * 0.2], -1)
    img = np.concatenate([a, b, np.clip(d, 0, 1)], 1)
    cv2.imwrite(str(out_path), cv2.cvtColor((img * 255).astype(np.uint8), cv2.COLOR_RGB2BGR))
    return comp


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("config")
    ap.add_argument("--preview", action="store_true")
    ap.add_argument("--sweeps", type=int, default=3)
    ap.add_argument("--init", default=None, help="layout json to start from (default layout_<c>_init.json)")
    args = ap.parse_args()
    cfg = load_json(args.config)
    out = Path(cfg["out_dir"])
    work = out / "work"
    work.mkdir(parents=True, exist_ok=True)
    init = load_json(args.init or ROOT / f"layout_{cfg['character']}_init.json")
    orig = premul(load_rgba(cfg["original"]))
    parts = {n: premul(load_rgba(out / "sheet_parts" / f"{n}.png")) for n in init["parts"]}
    layout = {k: dict(v) for k, v in init["parts"].items()}
    order = init["order"]
    if args.preview:
        preview(parts, orig, layout, order, work / "fit_preview_init.png")
        return
    fit_names = [n for n in order if layout[n].get("fit", True)]
    for f, blur, sweeps in ((0.25, 1.5, args.sweeps), (0.5, 1.5, 2)):
        ft = Fitter(parts, orig, layout, order, f, blur)
        print(f"scale {f}: start loss {ft.total():.5f}")
        for s in range(sweeps):
            for n in fit_names:
                ft.fit_part(n)
            if f == 0.25 and s < sweeps - 1:
                for n in fit_names:
                    ft.reorder(n)
            print(f"  sweep {s}: loss {ft.total():.5f}  order {ft.order}")
        layout, order = ft.layout, ft.order
    for n in layout:
        for k in ("cx", "cy", "rot", "sx", "sy"):
            layout[n][k] = round(float(layout[n][k]), 3)
    save_json(work / "layout_fit.json", {"order": order, "parts": layout})
    preview(parts, orig, layout, order, work / "fit_preview.png")
    print("saved", work / "layout_fit.json")


if __name__ == "__main__":
    main()
