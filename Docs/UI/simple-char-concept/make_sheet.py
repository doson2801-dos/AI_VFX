from PIL import Image, ImageDraw, ImageFont
import sys
items=[("dir_a_cat_wanderer.png","A · Mèo lãng khách","Calico, nón lá, khăn navy, kiếm gỗ"),
       ("dir_b_swordgirl.png","B · Nữ kiếm khách giản lược","Đuôi ngựa, áo kem, đoản đao"),
       ("dir_c_mochi_knight.png","C · Hiệp sĩ bánh mochi","Mũ nồi, khiên vung, kiếm thìa")]
W=720; pad=40; top=110; H=W
fb="/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"; fr="/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
F1=ImageFont.truetype(fb,40); F2=ImageFont.truetype(fb,34); F3=ImageFont.truetype(fr,26); F4=ImageFont.truetype(fr,22)
cols=len(items); sw=pad+cols*(W+pad); sh=top+H+150+96+pad
S=Image.new("RGB",(sw,sh),(246,242,232)); d=ImageDraw.Draw(S)
d.text((pad,30),"Concept nhân vật casual mobile, 3 hướng (thiết kế gốc)",font=F1,fill=(60,40,30))
for i,(f,name,desc) in enumerate(items):
    x=pad+i*(W+pad)
    im=Image.open(f).convert("RGB"); im.thumbnail((W-24,H-24))
    d.rounded_rectangle((x,top,x+W,top+H),24,fill="white",outline=(200,190,175),width=3)
    S.paste(im,(x+(W-im.width)//2,top+(H-im.height)//2))
    d.text((x+10,top+H+20),name,font=F2,fill=(60,40,30))
    d.text((x+10,top+H+70),desc,font=F3,fill=(110,90,75))
    # phone-size check: 96px and 64px
    y=top+H+150
    d.text((x+10,y),"Cỡ nhỏ (96 / 64 px):",font=F4,fill=(110,90,75))
    for k,s in enumerate((96,64)):
        t=Image.open(f).convert("RGB"); t.thumbnail((s,s))
        S.paste(t,(x+260+k*120,y))
S.save("compare_sheet.png"); print(S.size)
