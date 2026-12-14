import sys
from PIL import Image, ImageChops
old, new, out = sys.argv[1], sys.argv[2], sys.argv[3]
SC = float(sys.argv[4]) if len(sys.argv) > 4 else 1.5
ids = ['wreck_%02d' % i for i in range(1, 13)]
def comp(d, i):
    a = Image.open('%s/%s@2x.png' % (d, i)).convert('RGBA')
    try:
        e = Image.open('%s/%s_emit@2x.png' % (d, i)).convert('RGBA')
        bg = Image.new('RGBA', a.size, (0, 0, 0, 0)); bg.alpha_composite(a)
        add = Image.new('RGB', a.size); add.paste(e.convert('RGB'), mask=e.split()[3])
        rgb = ImageChops.add(bg.convert('RGB'), add)
        al = ImageChops.lighter(a.split()[3], e.split()[3])
        a = Image.merge('RGBA', (*rgb.split(), al))
    except FileNotFoundError:
        pass
    return a.resize((int(a.width * SC), int(a.height * SC)), Image.LANCZOS)
rows = []
for d in (old, new):
    ims = [comp(d, i) for i in ids]
    for part in (ims[:6], ims[6:]):
        rows.append(part)
W = max(sum(i.width + 12 for i in r) for r in rows) + 12
H = sum(max(i.height for i in r) + 12 for r in rows) + 12
S = Image.new('RGBA', (W, H), (12, 14, 22, 255))
y = 12
for k, r in enumerate(rows):
    x = 12
    for i in r:
        S.alpha_composite(i, (x, y)); x += i.width + 12
    y += max(i.height for i in r) + 12
S.convert('RGB').save(out)
