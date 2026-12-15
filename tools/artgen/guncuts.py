"""Geri tepen namlu kesimlerinin kontrol levhası (v0.64).
game/scripts/ShipView.GunCuts.cs içindeki tabloyu okur; her silah × ırk için iki görüntü üretir:
solda kesim dikdörtgeni (yeşil), sağda tam geri tepmiş hâl (oyundaki çizimin aynısı: bant kayar, kesimin gerisi gizlenir).
Kullanım: python3 tools/artgen/guncuts.py cikti.png [parça,parça,...] [geri tepme, kare; varsayılan 0.36]
"""
import os, re, sys
from PIL import Image, ImageDraw

ROOT = os.path.join(os.path.dirname(__file__), '..', '..')
SPR = os.path.join(ROOT, 'game/assets/sprites_hd')
RACES = ['', 'mavi', 'korsan', 'orun', 'kul', 'orgu']
src = open(os.path.join(ROOT, 'game/scripts/ShipView.GunCuts.cs'), encoding='utf-8').read()
num = lambda s: [float(x) for x in re.findall(r'([0-9.]+)f', s)]
TABLE = {}
for m in re.finditer(r'\["(\w+)"\] = (new GunCut\[\] \{(.*?)\}|Same\((.*?)\)),\s*\n', src):
    if m.group(3):
        TABLE[m.group(1)] = [num(x) for x in re.findall(r'new\((.*?)\)', m.group(3))]
    else:
        TABLE[m.group(1)] = [num(m.group(4))] * 6
FAM = {m.group(1): (m.group(2), m.group(3) == 'true') for m in re.finditer(r'\["(\w+)"\] = \("(\w+)", (true|false)\)', src)}

def cut_of(part, race, w, h):
    fam, framed = FAM[part]
    x0, x1, y0, y1 = TABLE[fam][RACES.index(race)]
    if framed:
        x1 = min(x1, 1 - 26 / w); y0 = max(y0, 23.5 / h); y1 = min(y1, 1 - 29.5 / h)
    return x0, x1, y0, y1

def path(p, r):
    f = f'{SPR}/variants/{r}/parts/{p}@2x.png' if r else f'{SPR}/parts/{p}@2x.png'
    return f if os.path.exists(f) else f'{SPR}/parts/{p}@2x.png'

def recoiled(im, c, shift_px):
    w, h = im.size
    x0, x1, y0, y1 = int(c[0] * w), int(c[1] * w), int(c[2] * h), int(c[3] * h)
    s = int(min(shift_px, (x1 - x0) * 0.8))
    out = im.copy()
    out.paste((0, 0, 0, 0), (x0, y0, x1, y1))
    band = im.crop((x0 + s, y0, x1, y1))
    out.paste(band, (x0, y0))
    return out

def main():
    out = sys.argv[1]
    parts = sys.argv[2].split(',') if len(sys.argv) > 2 and sys.argv[2] else list(FAM)
    rec = float(sys.argv[3]) if len(sys.argv) > 3 else 0.36
    S = 2
    ims = {(p, r): Image.open(path(p, r)).convert('RGBA') for p in parts for r in RACES}
    cw = max(i.size[0] for i in ims.values()) * S * 2 + 16
    ch = max(i.size[1] for i in ims.values()) * S + 16
    sheet = Image.new('RGB', (cw * 6 + 100, ch * len(parts)), (28, 30, 36))
    d = ImageDraw.Draw(sheet)
    for j, p in enumerate(parts):
        d.text((2, j * ch + ch // 2), p, fill=(255, 255, 255))
        for i, r in enumerate(RACES):
            im = ims[(p, r)]; w, h = im.size
            c = cut_of(p, r, w, h)
            x0, y0 = 100 + i * cw, j * ch
            a = im.resize((w * S, h * S), Image.NEAREST); sheet.paste(a, (x0, y0), a)
            d.rectangle((x0 + c[0] * w * S, y0 + c[2] * h * S, x0 + c[1] * w * S, y0 + c[3] * h * S), outline=(0, 255, 0))
            b = recoiled(im, c, rec * 64).resize((w * S, h * S), Image.NEAREST)
            sheet.paste(b, (x0 + w * S + 4, y0), b)
            d.text((x0, y0 + h * S), r or 'kehribar', fill=(150, 150, 150))
    sheet.save(out)

main()
