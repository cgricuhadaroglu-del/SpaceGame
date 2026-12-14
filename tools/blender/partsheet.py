"""partsheet.py NEW_DIR OUT [OLD_DIR] [zoom] [ids...]: yeni parçalar (üstte) ve eskileri (altta) yan yana."""
import sys, os, glob
from PIL import Image, ImageDraw, ImageFont
new, out = sys.argv[1], sys.argv[2]
old = sys.argv[3] if len(sys.argv) > 3 and sys.argv[3] != '-' else None
zoom = float(sys.argv[4]) if len(sys.argv) > 4 else 2
ids = sys.argv[5:] or sorted(os.path.basename(f)[:-7] for f in glob.glob(new + '/*@2x.png') if not any(s in f for s in ('_n@', '_emit@', '_dmg@')))
F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 12)
def ld(d, i, suf=''):
    p = f'{d}/{i}{suf}@2x.png'
    if not os.path.exists(p): return None
    im = Image.open(p).convert('RGBA')
    e = f'{d}/{i}_emit@2x.png'
    if suf == '' and os.path.exists(e):
        em = Image.open(e).convert('RGBA')
        im = Image.alpha_composite(im, em)
    return im.resize((int(im.width * zoom), int(im.height * zoom)), Image.LANCZOS)
cells = []
for i in ids:
    n = ld(new, i); o = ld(old, i) if old else None
    if n is None: continue
    w = max(n.width, o.width if o else 0, 90); h = n.height + (o.height + 6 if o else 0) + 18
    c = Image.new('RGBA', (w, h), (14, 16, 24, 255)); d = ImageDraw.Draw(c)
    d.text((2, 0), i[:int(w / 7)], font=F, fill=(210, 210, 210))
    c.alpha_composite(n, (0, 18))
    if o: c.alpha_composite(o, (0, 18 + n.height + 6))
    cells.append(c)
# raf
rows, cur, x, maxw = [], [], 0, 1900
for c in cells:
    if x + c.width + 10 > maxw and cur: rows.append(cur); cur, x = [], 0
    cur.append(c); x += c.width + 10
if cur: rows.append(cur)
H = sum(max(c.height for c in r) + 10 for r in rows)
s = Image.new('RGBA', (maxw, H), (14, 16, 24, 255)); y = 0
for r in rows:
    x = 0
    for c in r: s.alpha_composite(c, (x, y)); x += c.width + 10
    y += max(c.height for c in r) + 10
s.save(out); print(out, s.size)
