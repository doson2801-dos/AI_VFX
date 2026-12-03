"""Seamless horizontal loop of the side-view forest (art lead 2026-12-03: "tách cảnh rừng ... 1 texture seamless để chạy loop").
Takes columns [X0, X1) of forest_side_v1.png (X0 / X1 = the most similar column pair, found on a 1/4 scale search)
and cross-fades the first O columns with the columns right after X1, so the right edge flows into the left edge.
Writes forest_side_loop.png and a 3x tiled check image. Run: python3 -I tools/slotfive_ui/forest_loop.py"""
from PIL import Image
D = 'Docs/UI/forest-slot/generated/'
X0, X1, O = 148, 1288, 96
im = Image.open(D + 'forest_side_v1.png').convert('RGBA')
H = im.size[1]
tex = im.crop((X0, 0, X1, H))
after = im.crop((X1, 0, X1 + O, H))
for i in range(O):
    t = (i + 0.5) / O
    t = t * t * (3 - 2 * t)                    # smoothstep
    col = Image.blend(after.crop((i, 0, i + 1, H)), tex.crop((i, 0, i + 1, H)), t)
    tex.paste(col, (i, 0))
tex.save(D + 'forest_side_loop.png')
w = tex.size[0]
check = Image.new('RGBA', (w * 3, H))
for k in range(3): check.paste(tex, (k * w, 0))
check.convert('RGB').resize((w * 3 // 2, H // 2)).save(D + 'forest_side_loop_check3x.jpg', quality=90)
print(tex.size)
