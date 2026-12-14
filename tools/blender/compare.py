"""Önce/sonra levhası: eski SVG çıktısı ile Blender çıktısını aynı 'oyun ışığı' ile yan yana koyar.
Işık: albedo * (ortam + yayılım(N·L)) + emisyon; L = sol üstten yıldız (oyundaki varsayılana yakın)."""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OLD, NEW, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ROWS = [
    ('Kehribar fırkateyn', 'hulls/hull_frigate'),
    ('Kül fırkateyn (uzaylı)', 'variants/kul/hulls/hull_frigate'),
    ('Ticaret istasyonu', 'stations/station_trade'),
]
L = np.array([-0.55, 0.55, 0.63])
L = L / np.linalg.norm(L)
BG = (12, 14, 22)
F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 18)
FB = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 22)


def load(p):
    return np.asarray(Image.open(p).convert('RGBA')).astype(np.float32) / 255


def lit(base):
    a = load(base + '@2x.png')
    n = load(base + '_n@2x.png')[..., :3] * 2 - 1
    try:
        e = load(base + '_emit@2x.png')
        em = e[..., :3] * e[..., 3:4]
    except FileNotFoundError:
        em = 0
    d = np.clip((n * L).sum(axis=2, keepdims=True), 0, 1)
    rgb = a[..., :3] * (0.35 + 0.85 * d) + em * 0.9
    return np.dstack([np.clip(rgb, 0, 1), a[..., 3]])


def img(x):
    return Image.fromarray((x * 255).astype('uint8'), 'RGBA')


cells = []
for label, rel in ROWS:
    o, n = OLD + '/' + rel, NEW + '/' + rel
    cells.append((label, [Image.open(o + '@2x.png').convert('RGBA'), img(lit(o)),
                          Image.open(n + '@2x.png').convert('RGBA'), img(lit(n)),
                          Image.open(n + '_dmg@2x.png').convert('RGBA'),
                          Image.open(n + '@1x.png').convert('RGBA')]))
heads = ['Eski SVG (albedo)', 'Eski, oyun ışığı', 'Blender (albedo)', 'Blender, oyun ışığı', 'Blender hasarlı', 'Blender @1x']
colw = [max(c[1][i].width for c in cells) for i in range(6)]
rowh = [max(i.height for i in c[1]) for c in cells]
gap = 24
W = sum(colw) + gap * 7
H = 60 + sum(rowh) + 40 * len(cells) + gap
sheet = Image.new('RGBA', (W, H), BG + (255,))
d = ImageDraw.Draw(sheet)
x = gap
for i, h in enumerate(heads):
    col = (255, 200, 120) if i < 2 else (150, 220, 255)
    d.text((x, 18), h, font=FB if i in (1, 3) else F, fill=col)
    x += colw[i] + gap
y = 60
for (label, ims), rh in zip(cells, rowh):
    d.text((gap, y), label, font=F, fill=(220, 220, 220))
    y += 30
    x = gap
    for i, im in enumerate(ims):
        sheet.alpha_composite(im, (x, y + (rh - im.height) // 2))
        x += colw[i] + gap
    if True:
        d.line([(gap * 2 + colw[0] + colw[1] + gap // 2, y - 30), (gap * 2 + colw[0] + colw[1] + gap // 2, y + rh)],
               fill=(60, 64, 80), width=2)
    y += rh + 10
sheet.save(OUT)
print(OUT, sheet.size)
