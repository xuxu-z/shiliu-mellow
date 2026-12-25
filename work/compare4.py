from PIL import Image,ImageDraw
from pathlib import Path
out=Image.new('RGB',(924,445),'#fffbf2');cat=Image.open('work/cat-ears.jpg')
for i,(j,l,t) in enumerate([(42,115,83),(51,116,88),(64,119,87),(69,116,88)]):
 x=8+i*229;a=cat.crop((i*300+45,327,i*300+264,535));out.paste(a,(x,7));f=Image.open('work/scritch/%d.png'%j);out.paste(f.crop((l-24,5,l+195,223)),(x,219))
out.save('work/对照.png')
