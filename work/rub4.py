from PIL import Image
from pathlib import Path
fs=[Image.open(f'work/scritch/{i}.png').convert('RGB') for i in range(120)]
sheet=Image.new('RGB',(5*222,4*194))
for ii,i in enumerate(range(0,120,6)):
 im=fs[i].crop((65,8,287,202));sheet.paste(im,(ii%5*222,ii//5*194))
sheet.save('work/rub-track.png')
colors=sheet.quantize(188).getpalette()
pal=Image.new('P',(16,16));pal.putpalette(colors)
imgs=[i.quantize(palette=pal,dither=Image.Dither.NONE) for i in fs]
imgs[0].save('work/挠下巴.gif',save_all=True,append_images=imgs[1:],loop=0,duration=[30,30,40]*40,disposal=1,optimize=False)

