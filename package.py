from pathlib import Path
from zipfile import ZipFile, ZIP_STORED
from PIL import Image,ImageDraw
p=Path('release');media=sorted(Path('../../media').glob('*.seq'));assert len(media)==12
with ZipFile(p/'十六桌面小窝.zip','w',ZIP_STORED) as z:
 for f in ['Shiliu.exe','纸箱原声.wav','使用说明.txt']:z.write(p/f,'十六桌面小窝/'+f)
 for file in media:z.write(file,'十六桌面小窝/media/'+file.name)
with ZipFile(p/'十六桌面小窝.zip') as z:assert z.testzip() is None;print(len(z.namelist()),'files, archive OK')
