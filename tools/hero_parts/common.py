"""Shared helpers for the hero parts pipeline (not a CLI).

Transform convention (screen space of the original image, y down):
  a part image of size (w, h) is placed so its centre lands on (cx, cy), scaled by (sx, sy) in its own frame,
  then rotated by `rot` degrees CLOCKWISE on screen. `flip` mirrors the part image horizontally first.
Spine (y up, CCW positive) rotation = -rot.
"""
import json
import math
from pathlib import Path

import cv2
import numpy as np
from PIL import Image


def load_rgba(path):
    return np.array(Image.open(path).convert("RGBA")).astype(np.float32) / 255.0


def premul(img):
    out = img.copy()
    out[..., :3] *= out[..., 3:4]
    return out


def save_rgba(path, prem):
    """Save a premultiplied float image as straight-alpha PNG."""
    a = prem[..., 3:4]
    rgb = np.where(a > 1e-4, prem[..., :3] / np.maximum(a, 1e-4), 0)
    out = np.concatenate([rgb, a], -1)
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(out * 255 + 0.5, 0, 255).astype(np.uint8)).save(path)


def affine(w, h, cx, cy, rot, sx=1.0, sy=1.0, f=1.0):
    """2x3 matrix mapping part-image pixel coords -> canvas coords (canvas scaled by f)."""
    t = math.radians(rot)
    c, s = math.cos(t), math.sin(t)
    a = np.array([[c * sx, -s * sy], [s * sx, c * sy]]) * f
    centre = np.array([(w - 1) / 2.0, (h - 1) / 2.0])
    b = np.array([cx, cy]) * f - a @ centre
    return np.hstack([a, b[:, None]])


def warp(prem, m, size):
    return cv2.warpAffine(prem, m, size, flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)


def over(top, bottom):
    return top + bottom * (1.0 - top[..., 3:4])


def part_image(prem, flip):
    return prem[:, ::-1].copy() if flip else prem


def render(parts, layout, order, size, f=1.0, use_scale=True):
    """Composite premultiplied parts in `order` (back -> front). Returns float HxWx4 premultiplied."""
    w, h = size
    canvas = np.zeros((int(round(h * f)), int(round(w * f)), 4), np.float32)
    for name in order:
        p = layout[name]
        img = part_image(parts[name], p.get("flip", False))
        ph, pw = img.shape[:2]
        sx, sy = (p["sx"], p["sy"]) if use_scale else (1.0, 1.0)
        m = affine(pw, ph, p["cx"], p["cy"], p["rot"], sx, sy, f)
        canvas = over(warp(img, m, (canvas.shape[1], canvas.shape[0])), canvas)
    return canvas


def owner_map(parts, layout, order, size, use_scale=True, thr=0.5):
    """Index (into order) of the top-most part whose alpha > thr at each pixel, -1 where none."""
    w, h = size
    own = np.full((h, w), -1, np.int32)
    for i, name in enumerate(order):
        p = layout[name]
        img = part_image(parts[name], p.get("flip", False))
        ph, pw = img.shape[:2]
        sx, sy = (p["sx"], p["sy"]) if use_scale else (1.0, 1.0)
        m = affine(pw, ph, p["cx"], p["cy"], p["rot"], sx, sy)
        a = cv2.warpAffine(img[..., 3], m, (w, h), flags=cv2.INTER_LINEAR)
        own[a > thr] = i
    return own


def to_rgb_on(prem, bg):
    return prem[..., :3] + np.array(bg, np.float32) * (1 - prem[..., 3:4])


def load_json(path):
    return json.loads(Path(path).read_text(encoding="utf-8"))


def save_json(path, data):
    Path(path).write_text(json.dumps(data, indent=2, ensure_ascii=False), encoding="utf-8")
