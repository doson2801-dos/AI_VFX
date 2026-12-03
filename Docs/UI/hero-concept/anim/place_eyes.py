import sys
from PIL import Image
pos = dict(L=(int(sys.argv[1]), int(sys.argv[2])), R=(int(sys.argv[3]), int(sys.argv[4])))
head = Image.open("anim/head.png"); row = [Image.open("anim/head_with_eyes.png")]
for mode in ("open", "closed"):
    c = head.copy()
    for s in "LR":
        P = Image.open(f"anim/eye_{mode}_{s}.png"); o = Image.open(f"anim/eye_open_{s}.png")
        x, y = pos[s]; c.alpha_composite(P, (x + (o.width - P.width) // 2, y + (o.height - P.height) // 2 if mode == "open" else y + 2))
    row.append(c)
s = Image.new("RGBA", (sum(i.width for i in row) + 20, row[0].height), "white"); x = 0
for i in row: s.alpha_composite(i, (x, 0)); x += i.width + 10
s.convert("RGB").resize((s.width * 2, s.height * 2)).save("generated/head_test.png")
