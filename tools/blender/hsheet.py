"""hsheet.py <out.png> <scale> <dir> [ids...]  : gövdeleri (albedo+emisyon) koyu zeminde satıra diz"""
import sys, os
from PIL import Image, ImageChops
def comp(d, hid):
    a = Image.open(os.path.join(d, hid + '@2x.png')).convert('RGBA')
    bg = Image.new('RGBA', a.size, (52, 58, 72, 255)); bg.alpha_composite(a)
    e = os.path.join(d, hid + '_emit@2x.png')
    if os.path.exists(e):
        em = Image.open(e).convert('RGBA'); k = Image.new('RGBA', a.size, (0, 0, 0, 255)); k.alpha_composite(em)
        bg = ImageChops.add(bg.convert('RGB'), k.convert('RGB')).convert('RGBA')
    return bg.convert('RGB')
def row(d, ids, sc, maxw=2400):
    ims = [comp(d, i) for i in ids]
    ims = [im.resize((max(1, int(im.width * sc)), max(1, int(im.height * sc))), Image.LANCZOS) for im in ims]
    rows, cur, x = [], [], 0
    for im in ims:
        if cur and x + im.width + 10 > maxw: rows.append(cur); cur, x = [], 0
        cur.append(im); x += im.width + 10
    rows.append(cur)
    H = sum(max(i.height for i in r) + 10 for r in rows)
    out = Image.new('RGB', (maxw, H), (52, 58, 72)); y = 0
    for r in rows:
        x = 5; rh = max(i.height for i in r)
        for im in r: out.paste(im, (x, y + (rh - im.height) // 2 + 5)); x += im.width + 10
        y += rh + 10
    return out
if __name__ == '__main__':
    out, sc, d = sys.argv[1], float(sys.argv[2]), sys.argv[3]
    ids = sys.argv[4:] or sorted(f[:-7] for f in os.listdir(d) if f.endswith('@2x.png') and '_n@' not in f and '_emit@' not in f and '_dmg@' not in f)
    row(d, ids, sc).save(out)
