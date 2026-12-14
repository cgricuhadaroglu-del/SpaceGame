"""2. tur karşılaştırma levhaları. Hepsi aynı 'oyun ışığı' ile: albedo × cel (3 bant) N·L + emisyon + 2 px dış çizgi
(oyundaki kontur shader'ının yerine). Kullanım: compare2.py ESKI ILK YENI CIKTI_KLASORU"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

OLD, FIRST, NEW, OUT = sys.argv[1:5]
os.makedirs(OUT, exist_ok=True)
L = np.array([-0.55, 0.55, 0.63])
L /= np.linalg.norm(L)
BG = (12, 14, 22, 255)
F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 20)
FB = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 24)
FS = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 15)


def load(p):
    return np.asarray(Image.open(p).convert('RGBA')).astype(np.float32) / 255


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def cel(base, size='@2x'):
    if not os.path.exists(base + size + '.png'):
        return None
    a = load(base + size + '.png')
    n = load(base + '_n' + size + '.png')[..., :3] * 2 - 1
    em = 0
    if os.path.exists(base + '_emit' + size + '.png'):
        e = load(base + '_emit' + size + '.png')
        em = e[..., :3] * e[..., 3:4]
    d = (n * L).sum(axis=2, keepdims=True)
    shade = 0.5 + 0.38 * smooth(0.3, 0.4, d) + 0.2 * smooth(0.8, 0.88, d)   # düz yüzey (N·L≈0.63) orta bantta
    rgb = np.clip(a[..., :3] * shade + em * 0.9, 0, 1)
    al = a[..., 3]
    k = 2 if size == '@2x' else 1
    dil = al.copy()
    for dy in range(-k, k + 1):
        for dx in range(-k, k + 1):
            dil = np.maximum(dil, np.roll(np.roll(al, dy, 0), dx, 1))
    ink = np.array([0x1e, 0x1a, 0x17]) / 255
    out_rgb = rgb * al[..., None] + ink * (1 - al[..., None])
    return Image.fromarray((np.dstack([out_rgb, dil]) * 255 + 0.5).astype('uint8'), 'RGBA')


def placeholder(w, h, text):
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([2, 2, w - 3, h - 3], outline=(60, 64, 80, 255), width=2)
    d.text((w // 2 - 40, h // 2 - 10), text, font=F, fill=(110, 115, 130, 255))
    return im


def sheet(rows, heads, path, title, zoom=1.0):
    def z(im):
        return im.resize((int(im.width * zoom), int(im.height * zoom)), Image.LANCZOS) if zoom != 1 and im else im
    rows = [(lab, [z(i) for i in ims]) for lab, ims in rows]
    ncol = len(heads)
    colw = [max(r[1][i].width for r in rows) for i in range(ncol)]
    rowh = [max(i.height for i in r[1]) for r in rows]
    gap = 28
    W = sum(colw) + gap * (ncol + 1)
    H = 100 + sum(rowh) + 44 * len(rows) + gap
    s = Image.new('RGBA', (W, H), BG)
    d = ImageDraw.Draw(s)
    d.text((gap, 14), title, font=FB, fill=(235, 235, 235))
    x = gap
    cols = [(255, 190, 110), (200, 200, 200), (140, 220, 255), (140, 220, 255), (140, 220, 255)]
    for i, h in enumerate(heads):
        d.text((x, 58), h, font=F, fill=cols[min(i, len(cols) - 1)])
        x += colw[i] + gap
    y = 100
    for (lab, ims), rh in zip(rows, rowh):
        d.text((gap, y), lab, font=F, fill=(220, 220, 220))
        y += 34
        x = gap
        for i, im in enumerate(ims):
            s.alpha_composite(im, (x, y + (rh - im.height) // 2))
            x += colw[i] + gap
        y += rh + 10
    s.save(path)
    print(path, s.size)


ROWS = [('Kehribar fırkateyn (10×6)', 'hulls/hull_frigate'),
        ('Kül fırkateyn, uzaylı (10×6)', 'variants/kul/hulls/hull_frigate'),
        ('Ticaret istasyonu (8×8)', 'stations/station_trade')]
rows = []
EXTRA = [('Kehribar fırkateyn, silah yuvalarına taret takılı (vitrin)', 'hulls/hull_frigate_vitrin')]
for lab, rel in ROWS[:1] + EXTRA + ROWS[1:]:
    n = cel(f'{NEW}/{rel}')
    o = cel(f'{OLD}/{rel}') or placeholder(n.width, n.height, 'yok')
    f = cel(f'{FIRST}/{rel}') or placeholder(n.width, n.height, 'yok')
    n1 = cel(f'{NEW}/{rel}', '@1x')
    rows.append((lab, [o, f, n, n1]))
sheet(rows, ['Eski SVG', 'İlk Blender (1. tur)', 'Yeni Blender (2. tur)', 'Yeni, oyun boyutu @1x'],
      f'{OUT}/1-once-sonra.png', 'Aynı oyun ışığıyla (cel, 3 bant) karşılaştırma, @2x', zoom=1.5)

rel = 'hulls/hull_dreadnought'
if os.path.exists(f'{NEW}/{rel}@2x.png'):
    o, n, n1 = cel(f'{OLD}/{rel}'), cel(f'{NEW}/{rel}'), cel(f'{NEW}/{rel}', '@1x')
    sheet([('Eski SVG', [o]), ('Yeni Blender (2. tur)', [n]), ('Yeni, oyun boyutu @1x', [n1])], ['Dretnot (40×14), @2x'],
          f'{OUT}/2-dretnot.png', 'Dretnot: eski ve yeni')

# yakın plan: yeni albedo + hasarlı + normal (dokuların kendisi)
det = []
for lab, rel in ROWS:
    b = f'{NEW}/{rel}'
    det.append((lab, [Image.open(b + '@2x.png').convert('RGBA'), Image.open(b + '_dmg@2x.png').convert('RGBA'),
                      Image.open(b + '_n@2x.png').convert('RGBA'), Image.open(b + '_emit@2x.png').convert('RGBA')]))
sheet(det, ['Albedo (renk)', 'Hasarlı', 'Normal map', 'Işık (emisyon)'], f'{OUT}/3-katmanlar.png',
      'Oyuna giden katmanlar (yeni), @2x', zoom=1.5)
