"""Draws the ritual sign of the dungeon: white lines on a clear picture. Run: python tools/make_sign.py"""
import math, os, random
from PIL import Image, ImageDraw, ImageFilter
N=2048; c=N/2; random.seed(5); im=Image.new('L',(N,N),0); d=ImageDraw.Draw(im)
def ring(r,w): d.ellipse([c-r,c-r,c+r,c+r],outline=255,width=w)
def at(r,a): return (c+r*math.cos(math.radians(a)),c+r*math.sin(math.radians(a)))
for r,w in ((960,16),(900,7),(735,10),(420,12),(385,5),(120,10)): ring(r,w)
for k in (0,60):                                            # two triangles: one soul, broken in three
    p=[at(735,k+90+i*120) for i in range(3)]; d.line(p+[p[0],p[1]],fill=255,width=11,joint='curve')
for i in range(3):
    x,y=at(735,90+i*120); d.ellipse([x-92,y-92,x+92,y+92],fill=0,outline=255,width=11); d.ellipse([x-38,y-38,x+38,y+38],fill=255)
for i in range(36):                                         # runes between the outer rings
    a=i*10; q=[at(random.uniform(775,865),a+random.uniform(-2.6,2.6)) for _ in range(4)]; d.line(q,fill=255,width=9)
for i in range(24): d.line([at(385,i*15),at(355 if i%2 else 320,i*15)],fill=255,width=8)
soft=im.filter(ImageFilter.GaussianBlur(16)); a=Image.eval(soft,lambda v:min(255,int(v*.9))); a=Image.composite(Image.new('L',im.size,255),a,im).resize((1024,1024),Image.LANCZOS)
out=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','_Project','Art','Generated','T_RitualSign.png'); r=Image.new('RGBA',(1024,1024),(255,255,255,0)); r.putalpha(a); r.save(out); print(out)
