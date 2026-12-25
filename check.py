from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np
clips=[];files=sorted(Path('work/frames').glob('*.png'));print(len(files));sheet=Image.new('RGB',(1280,1152),'#f4eddd');d=ImageDraw.Draw(sheet)
for i,p in enumerate(files):
 im=Image.open(p);a=np.array(im)[:,:,3];
 if a[0].max()>100 or a[-1].max()>100 or a[:,[0,319,320,639]].max()>100:clips.append(p.stem)
 if i in [68,104,106,108,152,187,190,224,225,249,264,266,267,268,269,270,271,287,289,306,309,346,349,352,396,432,464,466,469,502,504,508]:
  b=im.crop((320,0,640,288)).resize((224,202));k=getattr(d,'k',0);x=k%5*250;y=k//5*163;sheet.paste(b,(x,y-38),b);d.text((x+10,y+20),str(i),fill='black');d.k=k+1
print('Edges',clips);sheet.save('work/motion.png')
