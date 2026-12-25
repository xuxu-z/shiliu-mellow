from PIL import Image,ImageDraw
import struct,io
sheet=Image.new('RGB',(1200,620),'#fafafa');d=ImageDraw.Draw(sheet)
for row,k in enumerate([2,7]):
 with open('../../media/%02d.seq'%k,'rb') as f:
  fps,n=struct.unpack('<di',f.read(12));print(k,fps,n)
  for j in range(n):
   raw=f.read(struct.unpack('<i',f.read(4))[0]);steps=[[0,14,28,46],[41,48,54,57]][row]
   if j not in steps:continue
   im=Image.open(io.BytesIO(raw));print(im.size)
   im=im.crop((155,0,495,298) if row==0 else (105,12,404,281));im.thumbnail((299,299));x=steps.index(j)*300;y=row*310;sheet.paste(im,(x,y));d.text((x,y+286),f'{k}/{j}',fill='black')
sheet.save('work/cat-ears.jpg',quality=96)

