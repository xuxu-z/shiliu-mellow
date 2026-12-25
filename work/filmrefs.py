from PIL import Image,ImageDraw
import struct,io
sheet=Image.new('RGB',(1200,7*156),'#fafafa');d=ImageDraw.Draw(sheet)
for row,k in enumerate([0,2,3,7,8,9,11]):
 with open('../../media/%02d.seq'%k,'rb') as f:
  fps,n=struct.unpack('<di',f.read(12));print(k,fps,n)
  for j in range(n):
   raw=f.read(struct.unpack('<i',f.read(4))[0]);steps=[int((n-1)*i/6) for i in range(7)]
   if j not in steps:continue
   im=Image.open(io.BytesIO(raw));im.thumbnail((170,139));x=steps.index(j)*171;y=row*156;sheet.paste(im,(x,y));d.text((x,y+139),f'{k}/{j}',fill='black')
sheet.save('work/cat-contact.jpg',quality=93)
