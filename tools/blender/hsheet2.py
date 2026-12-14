import sys, os
sys.path.insert(0, '/tmp/bl/tools')
from PIL import Image, ImageDraw
import hsheet
ORDER = ['hull_dreadnought', 'hull_battleship', 'hull_carrier', 'hull_cruiser', 'hull_destroyer', 'hull_freighter', 'hull_frigate', 'hull_hauler', 'hull_miner', 'hull_nest', 'hull_corvette', 'hull_scout', 'hull_tower', 'hull_interceptor', 'hull_drone']
rows = []
for st, name in (('kehribar', 'KEHRIBAR'), ('mavi', 'MAVI'), ('korsan', 'KORSAN'), ('orun', 'ORUN'), ('kul', 'KUL'), ('orgu', 'SAYICILAR')):
    for root, tag in (('/tmp/bl/out3', '1. tur'), ('/tmp/bl/out4', '2. tur')):
        d = os.path.join(root, 'hulls') if st == 'kehribar' else os.path.join(root, 'variants', st, 'hulls')
        im = hsheet.row(d, ORDER, 0.36, 2600)
        ImageDraw.Draw(im).text((8, 4), f'{name} - {tag}', fill=(255, 230, 150) if tag[0] == '2' else (200, 200, 200))
        rows.append(im)
out = Image.new('RGB', (2600, sum(r.height for r in rows)), (52, 58, 72))
y = 0
for r in rows:
    out.paste(r, (0, y)); y += r.height
out.save('/tmp/bl/hulls2_sheet.png')
print(out.size)
