import numpy as np; from PIL import Image
f=np.asarray(Image.open('cut_tr_5.png')).copy()
box=f[338:356,229:250]
rgb=box[...,:3].astype(int); lum=rgb.mean(2)
dark=rgb[(lum<70)&(box[...,3]>200)]
col=np.median(dark,0).astype(np.uint8); print(col)
m=(lum>=60)&(box[...,3]>0)
box[m,:3]=col
f[338:356,229:250]=box
Image.fromarray(f).save('cut_tr_5.png')
c=Image.fromarray(f).crop((200,300,300,380)); bg=Image.new('RGBA',c.size,(110,110,118,255)); bg.alpha_composite(c); bg.resize((500,400),Image.NEAREST).convert('RGB').save('chk_z.png')
