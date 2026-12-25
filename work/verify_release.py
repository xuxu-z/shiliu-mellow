from pathlib import Path
import zipfile,hashlib
r=Path('release'); z=zipfile.ZipFile(r/'十六桌面小窝.zip');assert z.testzip()==None
for path in [r/'Shiliu.exe',next(r.glob('使用*.txt'))]:
 assert z.read(next(n for n in z.namelist() if n.endswith('/'+path.name)))==path.read_bytes()
print('Packaged files match release.')
for p in r.glob('十六*.txt'):print(p.name,hashlib.sha256(p.read_bytes()).hexdigest())
