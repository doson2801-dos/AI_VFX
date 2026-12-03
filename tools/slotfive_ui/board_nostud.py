"""Removes the 4 diamond studs in the middle of the T_SF_Board7 frame edges (2026-12-03, art lead "bỏ chứ k phải cắt
như thế kia": the studs were half cut by the image edge). Each stud area is covered by the same strip of frame one
cell pitch (138 art px) away, so the gold line and the slot outlines carry on. Backup of the original:
Docs/UI/match3-settings/backup/T_SF_Board7_before_nostud.png (the script always starts from it).

    python3 -I tools/slotfive_ui/board_nostud.py
"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
src = Image.open(ROOT / "Docs/UI/match3-settings/backup/T_SF_Board7_before_nostud.png").convert("RGBA")
out = src.copy()
P, A, B, D = 138, 464, 536, 44          # pitch, stud span along the edge, depth into the board
for box, shift in (((0, A, D, B), (0, -P)), ((1000 - D, A, 1000, B), (0, -P)),
                   ((A, 0, B, D), (-P, 0)), ((A, 1000 - D, B, 1000), (-P, 0))):
    x0, y0, x1, y1 = box
    out.paste(src.crop((x0 + shift[0], y0 + shift[1], x1 + shift[0], y1 + shift[1])), (x0, y0))
# The gold frame shades along its length: blend its rows / columns between the two ends of the patch instead.
F = 20                                   # frame depth (art px)
o = out.load()
def lerp(p, q, t):
    return tuple(round(p[i] + (q[i] - p[i]) * t) for i in range(4))
for d in range(F):
    for edge in ("L", "R", "T", "B"):
        for k in range(A, B):
            t = (k - (A - 1)) / (B - (A - 1))
            if edge in "LR":
                x = d if edge == "L" else 999 - d
                o[x, k] = lerp(o[x, A - 1], o[x, B], t)
            else:
                y = d if edge == "T" else 999 - d
                o[k, y] = lerp(o[A - 1, y], o[B, y], t)
out.save(ROOT / "Assets/SlotFive/Art/UI/T_SF_Board7.png")
print("ok")
