import sys, os
from PIL import Image, ImageChops, ImageDraw
def comp(d, i, scale=1.0, dmg=False):
    a = Image.open(os.path.join(d, i + ('_dmg' if dmg else '') + '@2x.png')).convert('RGBA')
    ep = os.path.join(d, i + '_emit@2x.png')
    bg = Image.new('RGBA', a.size, (12, 15, 24, 255)); bg.alpha_composite(a)
    if os.path.exists(ep) and not dmg:
        e = Image.open(ep).convert('RGBA')
        er = Image.new('RGBA', a.size, (0, 0, 0, 255)); er.alpha_composite(e)
        bg = ImageChops.add(bg, er)
    if scale != 1.0:
        bg = bg.resize((round(bg.width * scale), round(bg.height * scale)), Image.LANCZOS)
    return bg.convert('RGB')
def row(items, gap=10):
    h = max(i.height for i in items); w = sum(i.width + gap for i in items)
    r = Image.new('RGB', (w, h), (12, 15, 24)); x = 0
    for i in items:
        r.paste(i, (x, (h - i.height) // 2)); x += i.width + gap
    return r
def stack(rows, labels=None):
    w = max(r.width for r in rows); h = sum(r.height + 22 for r in rows)
    s = Image.new('RGB', (w, h), (12, 15, 24)); y = 0; d = ImageDraw.Draw(s)
    for k, r in enumerate(rows):
        if labels: d.text((4, y + 4), labels[k], fill=(230, 220, 190))
        s.paste(r, (0, y + 20)); y += r.height + 22
    return s
if __name__ == '__main__':
    out, d = sys.argv[1], sys.argv[2]
    ids = sys.argv[3:]
    sc = float(os.environ.get('SC', 1))
    rows = [row([comp(d, i, sc) for i in ids]), row([comp(d, i, 0.5) for i in ids])]
    stack(rows).save(out)
