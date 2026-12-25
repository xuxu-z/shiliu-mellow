"""Draw translucent grain and tapered pencil marks in local head/body coordinates."""
from PIL import Image, ImageDraw
import math,random,numpy as np
from pathlib import Path
rng=random.Random(1616); gen=np.random.default_rng(16)
for face in (True,False):
 size=600 if face else 840
 scale=size/(120 if face else 220)
 z=np.zeros((size,size,4),dtype='float32')
 for layer in range(4):
  strokes=Image.new('RGBA',(size,size)); d=ImageDraw.Draw(strokes)
  for i in range([2600,7200,7200,3500][layer]*(1 if face else 2)):
   x,y=rng.random()*size,rng.random()*size
   u=x/scale-(60 if face else 110);v=y/scale-(60 if face else 110)
   if face:
    # Nose bridge fans up into the forehead and out around the eye sockets.
    a=math.atan2(v-10,1.05*u)
    if v>5:a=math.atan2(.8*(v-12),u*.9)
    if v<0 and abs(u)<17:a=math.atan2(v-18,u*.62)
    if v<-7 and abs(u)>19:a=math.atan2(v+2,u*.6)
   else:a=1.1-.35*math.cos(u*.03+v*.025)+.12*math.sin(v*.04)
   a+=rng.gauss(0,.14 if layer!=2 else .28)
   if layer==3:a+=.48
   length=scale*rng.uniform(1,6 if face else 10)*(1.65 if layer==0 else 1);w=scale*rng.uniform(.09,.4 if layer else 1.15)
   dx,dy=math.cos(a),math.sin(a); bend=rng.uniform(-.07,.07)*length
   color=rng.choice([(255,239,198),(253,228,208),(255,253,232),(78,59,61),(42,45,68),(85,58,43),(174,102,63)])
   alpha=rng.randint(20,87 if layer else 46)
   pts=[(x+dx*length*t-(n*w+b)*dy,y+dy*length*t+(n*w+b)*dx) for t,n,b in [(0,0,0),(.38,.6,bend*.58),(1,0,bend),(.42,-.45,bend*.6)]]
   d.polygon(pts,fill=(*color,alpha))
  f=np.asarray(strokes).astype('float32');a=f[:,:,3:]/255;z[:,:,:3]=f[:,:,:3]*a+z[:,:,:3]*(1-a);z[:,:,3:]=a+z[:,:,3:]*(1-a)
 noise=gen.normal(size=(size,size,1));val=np.where(noise>0,np.array([255,248,213]),np.array([61,51,60]));a=np.minimum(.43,abs(noise)*.134)
 z[:,:,:3]=val*a+z[:,:,:3]*(1-a);z[:,:,3:]=a+z[:,:,3:]*(1-a);z[:,:,:3]/=np.maximum(.00001,z[:,:,3:]);z[:,:,3:]*=255
 im=Image.fromarray(np.uint8(z.clip(0,255)));im.quantize(256,method=Image.Quantize.FASTOCTREE).save('sketch.png' if face else 'paper.png')
