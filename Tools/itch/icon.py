import sys
from PIL import Image, ImageDraw, ImageFilter
out, preview = sys.argv[1], sys.argv[2]
N=512; K=4; W=N*K
img=Image.new("RGB",(W,W))
d=ImageDraw.Draw(img)
# background: station navy, a little lighter at the top (one light direction for the set)
for y in range(W):
    t=y/W; c=tuple(int(a+(b-a)*t) for a,b in zip((26,36,54),(10,14,22)))
    d.line([(0,y),(W,y)],fill=c)
cx=cy=W//2
# ring: door yellow, shaded top to bottom for volume
R=W*0.36; w=W*0.075
ringmask=Image.new("L",(W,W),0); ImageDraw.Draw(ringmask).ellipse([cx-R,cy-R,cx+R,cy+R],outline=255,width=int(w))
grad=Image.new("RGB",(W,W)); gdr=ImageDraw.Draw(grad)
for y in range(W):
    t=min(max((y-(cy-R))/(2*R),0),1); gdr.line([(0,y),(W,y)],fill=tuple(int(a+(b-a)*t) for a,b in zip((246,196,72),(168,112,24))))
img=Image.composite(grad,img,ringmask)
# a small, tight red glow right around the ball only
glow=Image.new("L",(W,W),0); ImageDraw.Draw(glow).ellipse([cx-W*0.13,cy-W*0.13,cx+W*0.13,cy+W*0.13],fill=255)
glow=glow.filter(ImageFilter.GaussianBlur(W*0.03))
img=Image.composite(Image.new("RGB",(W,W),(120,26,22)),img,glow.point(lambda v:int(v*0.6)))
d=ImageDraw.Draw(img)
# ball: power red, hot core, highlight top-left
r=W*0.12
d.ellipse([cx-r,cy-r,cx+r,cy+r],fill=(225,58,44))
r3=r*0.22; d.ellipse([cx-r3-r*0.4,cy-r3-r*0.4,cx+r3-r*0.4,cy+r3-r*0.4],fill=(255,214,190))
icon=img.resize((N,N),Image.LANCZOS)
icon.save(out)
# preview at target sizes, side by side on a light and a dark strip
pv=Image.new("RGB",(512+64+32+16+70,560),(200,200,200))
x=10
for s in (512,64,32,16):
    pv.paste(icon.resize((s,s),Image.LANCZOS),(x,10)); x+=s+10
pv.paste(Image.new("RGB",(pv.width,30),(30,30,30)),(0,530))
pv.save(preview)
