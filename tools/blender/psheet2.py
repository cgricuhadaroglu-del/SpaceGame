"""Eski (üst) / yeni (alt) gezegen karşılaştırma levhası. Kullanım: psheet2.py <eski> <yeni> <çıktı>"""
import sys, os, importlib.util
from PIL import Image, ImageDraw
src = open('/tmp/bl/tools/psheet.py').read().split("d=sys.argv[1]")[0]
ns = {}; exec(src, ns); sphere = ns['sphere']
old, new, out = sys.argv[1:4]
names = sorted(f[:-4] for f in os.listdir(new) if f.endswith('.jpg'))
S = 300
sheet = Image.new('RGB', (len(names) * (S * 2 + 16), 2 * (S + 24) + 150 * 2 + 20), (5, 6, 10)); dr = ImageDraw.Draw(sheet)
for i, n in enumerate(names):
    X = i * (S * 2 + 16)
    for r, d in enumerate((old, new)):
        Y = r * (S + 24 + 150 + 10)
        dr.text((X + 4, Y + 4), n + (' - eski' if r == 0 else ' - yeni'), fill=(230, 230, 230))
        sheet.paste(sphere(f'{d}/{n}', S), (X, Y + 20)); sheet.paste(sphere(f'{d}/{n}', S, lon0=3.4, L=(-0.5, 0.3, 0.7)), (X + S, Y + 20))
        sheet.paste(Image.open(f'{d}/{n}.jpg').resize((300, 150)), (X + 150, Y + 22 + S))
sheet.save(out)
