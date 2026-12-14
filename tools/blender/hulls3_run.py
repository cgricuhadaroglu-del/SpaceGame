"""Gövde levhası: hulls_run.py <outroot> <stil> [id ...]   (S ve SMP ortam değişkeni atlas'tan)
kehribar -> <outroot>/hulls ; diğerleri -> <outroot>/variants/<stil>/hulls"""
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
os.environ.setdefault('HULLS', '/tmp/bl/hulldata')
import atlas
import hulllib3 as hulllib

root, style = sys.argv[1], sys.argv[2]
ids = sys.argv[3:]
lay = hulllib.layouts()
ids = ids or sorted(lay)
out = os.path.join(root, 'hulls') if style == 'kehribar' else os.path.join(root, 'variants', style, 'hulls')
os.makedirs(out, exist_ok=True)
builders = []
for hid in ids:
    w, h, fn = hulllib.build(style, hid, lay[hid])
    builders.append((hid, w, h, fn))
t = time.time()
dt, n, area = atlas.render_sheet(builders, out)
print(f'HULLS {style} {",".join(ids)} n={n} alan={area:.0f} render={dt:.1f}s toplam={time.time()-t:.1f}s', flush=True)
