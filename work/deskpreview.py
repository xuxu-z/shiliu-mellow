from PIL import Image,ImageDraw
import io,struct,sys
from pathlib import Path
p=Path(__file__).resolve().parent
imgs=[]
with open(p/'desk-frames.bin','rb') as f:
 while data:=f.read(4):
  im=Image.open(io.BytesIO(f.read(struct.unpack('<i',data)[0]))).convert('RGBA')
  if not imgs:im.save(p/'同桌.png')
  bg=Image.new('RGB',im.size,'#e6edf6');bg.paste(im,mask=im.getchannel('A'));imgs.append(bg)
assert len(imgs)==160
if '--check' in sys.argv:
 sheet=Image.new('RGB',(1144,1072));
 for i,k in enumerate((7,40,87,132)):sheet.paste(imgs[k],(572*(i%2),536*(i//2)))
 sheet.save(p/'desk-sheet.png');quit()
pal=Image.new('RGB',(572,536*4))
for i,k in enumerate((7,40,87,132)):pal.paste(imgs[k],(0,i*536))
pal=pal.quantize(256)
frames=[im.quantize(palette=pal,dither=Image.Dither.NONE) for im in imgs]
frames[0].save(p/'十六同桌.gif',save_all=True,append_images=frames[1:],duration=50,loop=0,optimize=False,disposal=1)
assert Image.open(p/'十六同桌.gif').n_frames==160
