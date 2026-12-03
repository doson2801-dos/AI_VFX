import json, numpy as np
from PIL import Image, ImageDraw
raw = json.load(open("anim/_raw/raw_parts.json")); R = {m["file"][5:7]: m for m in raw}
names = {"00":"head","01":"hair_front","02":"hair_back","03":"ponytail","04":"eye_open_L","05":"eye_open_R",
 "10":"mouth","11":"scarf_neck","12":"scarf_tail","13":"torso","15":"upperarm_R","16":"upperarm_L","17":"belt_gourd",
 "18":"forearm_R","19":"forearm_L","20":"hand_grip_R","21":"fist_L","22":"hips","23":"thigh_L","24":"thigh_R",
 "25":"shin_boot_L","26":"shin_boot_R","27":"weapon_dadao"}
out = []
def save(name, img, x, y):
    img.save(f"anim/{name}.png"); out.append(dict(name=name, file=f"{name}.png", sheet_x=x, sheet_y=y, w=img.width, h=img.height))
for k, n in names.items():
    m = R[k]; save(n, Image.open("anim/_raw/" + m["file"]), m["x"], m["y"])
for a, b, n in (("06","07","eye_closed_L"), ("08","09","eye_closed_R")):
    A, B = R[a], R[b]; x0, y0 = min(A["x"],B["x"]), min(A["y"],B["y"])
    x1, y1 = max(A["x"]+A["w"],B["x"]+B["w"]), max(A["y"]+A["h"],B["y"]+B["h"])
    c = Image.new("RGBA", (x1-x0, y1-y0))
    for M in (A, B): c.alpha_composite(Image.open("anim/_raw/" + M["file"]), (M["x"]-x0, M["y"]-y0))
    save(n, c, x0, y0)
H = R["14"]; img = Image.open("anim/_raw/" + H["file"]); a = np.array(img)[:, :, 3]
cols = np.where(a.max(0) == 0)[0]; mid = [c for c in cols if 0.3*img.width < c < 0.7*img.width]
if mid:
    c = int(np.median(mid)); save("hem_L", img.crop((0,0,c,img.height)).crop(img.crop((0,0,c,img.height)).getbbox()), H["x"], H["y"])
    r = img.crop((c,0,img.width,img.height)); bb = r.getbbox(); save("hem_R", r.crop(bb), H["x"]+c+bb[0], H["y"]+bb[1])
else: save("hem_flaps", img, H["x"], H["y"])
json.dump(dict(sheet="../generated/parts_sheet_v1.png", parts=out), open("anim/parts.json","w"), indent=1)
# contact sheet with names
cell=230; cols_n=6; rows=(len(out)+cols_n-1)//cols_n
s = Image.new("RGB", (cols_n*cell, rows*(cell+20)), (60,60,70)); d = ImageDraw.Draw(s)
for i, p in enumerate(sorted(out, key=lambda p: p["name"])):
    im = Image.open("anim/" + p["file"]); im.thumbnail((cell-10, cell-10))
    x, y = (i%cols_n)*cell, (i//cols_n)*(cell+20); s.paste(im, (x+5, y+5), im); d.text((x+5, y+cell+3), p["name"], fill="white")
s.save("anim/_contact.png"); print(len(out), [p["name"] for p in out])
