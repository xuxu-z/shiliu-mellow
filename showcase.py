from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from functools import lru_cache
p=Path('release');bg='#FCF9F3';ink='#443B38';accent='#31665E';colors=['#F1E9DD','#E4EEE7','#EDE8E6','#F5E9DF']
@lru_cache(None)
def font(n):return ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',n)
def text(im,x,y,s,n=18,color=ink):ImageDraw.Draw(im).text((x,y),s,anchor='mm',font=font(n),fill=color)
def tile(im,x,y,w,h,clr):ImageDraw.Draw(im).rounded_rectangle((x,y,x+w-1,y+h-1),radius=18,fill=clr)
def put(im,f,x,y,w=None):
 a=Image.open(str(f)+'.png').convert('RGBA');
 if w and w!=a.width:a=a.resize((w,round(a.height*w/a.width)),Image.Resampling.LANCZOS)
 im.paste(a,(x,y),a)
def gif(frames,name):
 sample=Image.new('RGB',(frames[0].width*3,frames[0].height*3))
 for i in range(9):sample.paste(frames[i*len(frames)//9],(frames[0].width*(i%3),frames[0].height*(i//3)))
 pal=sample.quantize(colors=256);seq=[f.quantize(palette=pal,dither=Image.Dither.NONE) for f in frames]
 file=p/(name+'.gif');seq[0].save(file,save_all=True,append_images=seq[1:],loop=0,duration=50,optimize=False,disposal=1)
 with Image.open(file) as g:print(name,g.size,g.n_frames)
im=Image.new('RGB',(952,966),bg)
for i,(act,label) in enumerate([('SideSit','尾巴绕在脚边'),('Cross','交叉小爪'),('ScratchEar','挠挠耳朵'),('BellySleep','摊开肚皮睡'),('TailPlay','捉自己的尾尖'),('Fish','抱紧小鱼'),('Rear','双爪扑高'),('StretchBack','伸伸后腿'),('Dream','梦里抓老鼠')]):
 x=8+i%3*315;y=8+i//3*319;tile(im,x,y,306,311,colors[i%4]);put(im,'work/daily/7'+act+'25',x,y,305);text(im,x+153,y+286,label,17)
im.save(p/'日常动作.png')
frames=[]
for j in range(105):
 im=Image.new('RGB',(676,670),bg)
 for i,(act,cap) in enumerate([('Nuzzle','蹭蹭手指'),('TailPlay','拍尾尖'),('Fish','抱着小鱼蹬腿'),('Dream','梦里抓老鼠')]):
  x=9+i%2*334;y=9+i//2*330;tile(im,x,y,324,321,colors[i]);put(im,'work/clips/'+act+str(j),x+2,y,320);text(im,x+162,y+297,cap,16)
 frames.append(im)
gif(frames,'十六的小动作')
frames=[]
for j in range(80):
 im=Image.new('RGB',(730,610),bg)
 for i,(act,cap) in enumerate([('Butterfly','扑蝴蝶'),('Pong','追乒乓球')]):
  x=10;y=9+i*300;tile(im,x,y,710,290,colors[i]);put(im,'work/clips/'+act+str(j),x+88,y-10,534);text(im,x+58,y+29,cap,16)
 frames.append(im)
gif(frames,'追逐玩具')
im=Image.new('RGB',(944,386),bg)
for i,caption in enumerate(['猫窝','猫爬架','猫抓板','饭碗','水碗','纸箱','小毯子','玩具篮']):
 x=8+(i%4)*234;y=8+i//4*189;tile(im,x,y,226,181,colors[(i+i//4)%4]);a=Image.open('work/clips/item%d.png'%i).convert('RGBA');a=a.crop(a.getbbox());a.thumbnail((200,117),Image.Resampling.LANCZOS);im.paste(a,(x+(226-a.width)//2,y+72-a.height//2),a);text(im,x+113,y+154,caption,16)
im.save(p/'可摆放的家具.png')
for folder in ['daily','clips']:
 bad=[]
 for f in Path('work/'+folder).glob('*.png'):
  a=Image.open(f).convert('RGBA');l,t,r,b=a.getchannel('A').point(lambda c:255 if c>122 else 0).getbbox()
  if min(l,t,a.width-r,a.height-b)<1:bad.append(f.stem)
 print(folder,'clipped',len(bad),bad[:15])
