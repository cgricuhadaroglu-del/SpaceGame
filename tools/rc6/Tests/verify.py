from pathlib import Path
from zipfile import ZipFile
from hashlib import sha256
import json,sys
root=Path(__file__).resolve().parents[1]/'Results'
release=json.loads((root/'archive.json').read_text())
zipfile=Path(sys.argv[1])
def digest(stream):
    h=sha256()
    with stream:
        for chunk in iter(lambda:stream.read(1024**2),b''):h.update(chunk)
    return h.hexdigest()
if digest(zipfile.open('rb'))!=release['sha256']:sys.exit('ZIP özeti uyuşmadı.')
expect={line[66:]:line[:64] for line in (root/'manifest.sha256').read_text().splitlines()}
with ZipFile(zipfile) as z:
    names=[i.filename for i in z.infolist() if not i.is_dir()]
    if len(names)!=release['files'] or set(names)!=set(expect):sys.exit('Dosya listesi uyuşmadı.')
    for n in names:
        if digest(z.open(n))!=expect[n]:sys.exit('Özet hatası '+n)
print('A195 RC6 ZIP ve',len(names),'dosyanın tamamı doğrulandı.')
