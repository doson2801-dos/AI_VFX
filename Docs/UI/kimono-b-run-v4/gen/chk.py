import sys; from PIL import Image
fs=sys.argv[2:]; W=Image.new('RGBA',(len(fs)*300,350),(110,110,118,255))
for i,p in enumerate(fs):
    W.alpha_composite(Image.open(p).crop((96,140,396,490)),(i*300,0))
W.convert('RGB').save(sys.argv[1])
