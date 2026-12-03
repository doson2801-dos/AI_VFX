import sys
from PIL import Image, ImageDraw, ImageFont
A='/home/sondh/Game_AI/AI_VFX/Assets/SlotFive/Art/'
OUT=sys.argv[1]
SIDE='/home/sondh/Game_AI/AI_VFX/Docs/UI/forest-slot/generated/forest_side_v1.png'
F='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
def font(s): return ImageFont.truetype(F,s)
def load(p): return Image.open(A+p).convert('RGBA')
def nine(img,w,h,b,scale=1.0):
    W,H=img.size; bs=int(b*scale)
    out=Image.new('RGBA',(w,h))
    xs=[0,b,W-b,W]; ys=[0,b,H-b,H]; dx=[0,bs,w-bs,w]; dy=[0,bs,h-bs,h]
    for i in range(3):
        for j in range(3):
            src=img.crop((xs[i],ys[j],xs[i+1],ys[j+1])); tw,th=dx[i+1]-dx[i],dy[j+1]-dy[j]
            if tw>0 and th>0: out.paste(src.resize((tw,th),Image.LANCZOS),(dx[i],dy[j]))
    return out
def hslice(img,w,h,b):
    W,H=img.size; s=h/H; bs=int(b*s)
    out=Image.new('RGBA',(w,h))
    out.paste(img.crop((0,0,b,H)).resize((bs,h)),(0,0))
    out.paste(img.crop((b,0,W-b,H)).resize((w-2*bs,h)),(bs,0))
    out.paste(img.crop((W-b,0,W,H)).resize((bs,h)),(w-bs,0))
    return out
def text(d,xy,s,size,fill=(255,255,255),anchor='mm',stroke=(40,16,60)):
    d.text(xy,s,font=font(size),fill=fill,anchor=anchor,stroke_width=max(2,size//10),stroke_fill=stroke)
def put(base,img,x,y,w=None,h=None):
    if w: img=img.resize((w,h),Image.LANCZOS)
    base.alpha_composite(img,(x,y))
def screen(result=False):
    bg=Image.new('RGBA',(1080,1920))
    gd=ImageDraw.Draw(bg)
    for y in range(1920):
        t=y/1919; gd.line((0,y,1080,y),fill=(int(48-20*t),int(22-10*t),int(96-40*t),255))
    side=Image.open(SIDE).convert('RGBA').resize((1080,720),Image.LANCZOS).crop((0,60,1080,660))
    BY=410
    bg.alpha_composite(side,(0,BY))
    gd.rectangle((0,BY-6,1080,BY),fill=(200,150,70)); gd.rectangle((0,BY+600,1080,BY+606),fill=(200,150,70))
    d=ImageDraw.Draw(bg)
    frame=load('UISheet/T_SF_Set_Frame.png'); header=load('UISheet/T_SF_Set_Header.png')
    # top bar: hero chip + gear
    chip=Image.new('RGBA',(430,96)); cd=ImageDraw.Draw(chip)
    cd.rounded_rectangle((0,0,429,95),48,fill=(40,20,70,220),outline=(230,180,80),width=4)
    cd.ellipse((8,8,88,88),fill=(200,60,50),outline=(255,215,120),width=4)
    put(bg,chip,24,24)
    text(d,(72,72),'Lv6',26)
    text(d,(130,52),'Kiếm Sĩ',28,anchor='lm')
    d.rounded_rectangle((130,78,430,98),10,fill=(20,10,40))
    d.rounded_rectangle((130,78,130+int(300*0.62),98),10,fill=(110,200,255))
    text(d,(280,88),'EXP 372/600',16)
    put(bg,load('UISheet/T_SF_BtnSettings.png'),956,24,100,100)
    # progress card
    put(bg,nine(frame,940,250,77,0.75),70,170)
    put(bg,hslice(header,420,80,32),330,138)
    text(d,(540,178),'Rừng Sương',38)
    text(d,(540,262),'Độ sâu 40%  ·  Bước 12 / 30',34,fill=(235,220,255))
    x0,x1,yb=150,930,330
    d.rounded_rectangle((x0,yb-14,x1,yb+14),14,fill=(25,12,45),outline=(200,150,70),width=3)
    d.rounded_rectangle((x0+3,yb-11,x0+int((x1-x0)*0.40),yb+11),11,fill=(90,230,200))
    for p,lab,col in [(0.25,'Tinh Anh',(190,110,255)),(0.5,'Thủ Lĩnh',(255,90,90)),(1.0,'Yêu Vương',(255,200,60))]:
        x=x0+int((x1-x0)*p)
        d.polygon([(x,yb-26),(x+14,yb),(x,yb+26),(x-14,yb)],fill=col,outline=(60,20,40))
        text(d,(x if p<1 else x-30,yb+52),lab,22,fill=col)
    hx=x0+int((x1-x0)*0.40)
    d.ellipse((hx-24,yb-24,hx+24,yb+24),fill=(200,60,50),outline=(255,255,255),width=4)
    # hero on the path
    try:
        sheet=load('Characters/KimonoB/kb_run.png'); fr=sheet.crop((0,0,512,512)).resize((300,300),Image.LANCZOS)
        put(bg,fr,330,610)
    except Exception as e: print('hero',e)
    text(d,(540,440),'(nền cuộn ngang sang trái khi quay, hero chạy tại chỗ)',22,fill=(235,225,250))
    # slot machine
    put(bg,nine(frame,960,450,77,0.75),60,1040)
    put(bg,hslice(header,360,76,32),360,1010)
    text(d,(540,1048),'ĐI DẠO',34)
    tiles={'QUÁI':((150,40,60),(255,120,120)),'EXP':((30,90,170),(120,200,255)),
           'CHỈ SỐ':((40,120,60),(140,240,140)),'RƯƠNG':((150,95,20),(255,210,90))}
    reels=[['EXP','RƯƠNG','QUÁI'],['CHỈ SỐ','RƯƠNG','EXP'],['QUÁI','RƯƠNG','CHỈ SỐ']]
    for i,col in enumerate(reels):
        rx=135+i*285
        d.rounded_rectangle((rx,1090,rx+240,1450),22,fill=(25,12,45),outline=(200,150,70),width=4)
        for j,name in enumerate(col):
            cy=1150+j*115; c1,c2=tiles[name]
            alpha_dim=j!=1
            box=(rx+30,cy-45+ (0),rx+210,cy+75-45)
            t=Image.new('RGBA',(180,100),(0,0,0,0)); td=ImageDraw.Draw(t)
            td.rounded_rectangle((0,0,179,99),20,fill=c1+(255,),outline=c2+(255,),width=5)
            if alpha_dim: t.putalpha(t.getchannel('A').point(lambda a:a*0.45))
            put(bg,t,rx+30,cy-30)
            text(d,(rx+120,cy+20),name,26 if len(name)>4 else 30,fill=(255,255,255) if not alpha_dim else (200,190,210))
    
    d.rounded_rectangle((110,1217,970,1313),18,outline=(255,220,120),width=5)
    text(d,(540,1515),'Lượt hôm nay: 9 / 15',30,fill=(255,235,180))
    # spin button
    put(bg,load('UISheet/T_SF_Set_Play.png'),310,1535,460,150)
    text(d,(540,1610),'QUAY',60,fill=(70,35,10),stroke=(255,230,150))
    # bag + buttons
    d.rounded_rectangle((90,1695,990,1755),40,fill=(40,20,70,230),outline=(200,150,70),width=4)
    text(d,(540,1725),'Túi đi dạo:  EXP 240  ·  Chỉ số +2  ·  Rương 1',28,fill=(255,240,210))
    for k,(name,lab) in enumerate([('UISheet/T_SF_Set_BtnBlue.png','VỀ NHÀ'),('UISheet/T_SF_Set_BtnGreen.png','NHÂN VẬT')]):
        bx=90+k*470
        put(bg,load(name),bx,1765,430,140)
        text(d,(bx+250,1835),lab,38)
    if result:
        ov=Image.new('RGBA',bg.size,(10,0,25,170)); bg.alpha_composite(ov); d=ImageDraw.Draw(bg)
        put(bg,nine(frame,820,760,77,0.75),130,560)
        put(bg,hslice(header,460,84,32),310,525)
        text(d,(540,567),'RƯƠNG BẠC!',38)
        d.rounded_rectangle((340,660,740,1000),30,fill=(60,40,25),outline=(255,210,90),width=6)
        text(d,(540,830),'(concept rương)',28,fill=(255,230,180))
        text(d,(540,1060),'Đã cho vào túi đi dạo',32,fill=(235,220,255))
        text(d,(540,1110),'Mở khi "Về nhà"',26,fill=(200,190,220))
        put(bg,load('UISheet/T_SF_Set_Play.png'),340,1170,400,150)
        text(d,(540,1243),'TIẾP',50,fill=(70,35,10),stroke=(255,230,150))
    return bg
a=screen(False); b=screen(True)
sheet=Image.new('RGBA',(2200,1960),(30,20,40,255))
sheet.paste(a,(20,20)); sheet.paste(b,(1100,20))
sheet.convert('RGB').save(OUT)
a.convert('RGB').save(OUT.replace('.png','_main.png'))
print('ok')
