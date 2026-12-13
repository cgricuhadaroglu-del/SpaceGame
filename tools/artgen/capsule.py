# Steam kapsül taslakları (görev 86, karar 449): oyun karesi + logo. Girdi: /tmp/x/cap_*.png (--clean ile çekilmiş kareler), /tmp/logo/*.png
from PIL import Image, ImageFilter, ImageDraw, ImageEnhance
import os
src = {k: Image.open(f'/tmp/x/cap_{k}.png').convert('RGB') for k in ('gate', 'battle', 'station', 'orun')}
logos = {'uzay': Image.open('/tmp/logo/logo_uzay@2x.png').convert('RGBA'), 'kadim': Image.open('/tmp/logo/logo_kadim_kapilar@2x.png').convert('RGBA')}
OUT = '/mnt/project-files/indirmeler/steam-kapsul'
# (ad, genişlik, yükseklik, kaynak, odak (x,y oranı), logo boyu oranı, logo konumu)
SIZES = [('header', 920, 430, 'gate', (0.55, 0.3), 0.62, 'right'),
         ('small', 462, 174, 'gate', (0.55, 0.3), 0.75, 'center'),
         ('main', 1232, 706, 'gate', (0.55, 0.3), 0.5, 'right'),
         ('vertical', 748, 896, 'gate', (0.55, 0.3), 0.85, 'top'),
         ('library', 600, 900, 'gate', (0.55, 0.3), 0.85, 'top'),
         ('page_bg', 1438, 810, 'station', (0.2, 0.6), 0, None)]

def cover(img, w, h, focus):
    sw, sh = img.size
    k = max(w / sw, h / sh) * 1.15
    im = img.resize((int(sw * k), int(sh * k)), Image.LANCZOS)
    fx, fy = int(im.width * focus[0] - w / 2), int(im.height * focus[1] - h / 2)
    fx = max(0, min(im.width - w, fx)); fy = max(0, min(im.height - h, fy))
    return im.crop((fx, fy, fx + w, fy + h))

def vignette(im):
    w, h = im.size
    m = Image.new('L', (w, h), 0); d = ImageDraw.Draw(m)
    d.ellipse((-w * 0.2, -h * 0.25, w * 1.2, h * 1.25), fill=255)
    m = m.filter(ImageFilter.GaussianBlur(min(w, h) * 0.12))
    dark = ImageEnhance.Brightness(im).enhance(0.35)
    return Image.composite(im, dark, m)

for logo_key, logo in logos.items():
    for name, w, h, s, focus, lk, pos in SIZES:
        im = vignette(cover(src[s], w, h, focus)).convert('RGBA')
        if pos:
            lw = int(w * lk) if pos != 'top' else int(w * lk)
            lh = int(logo.height * lw / logo.width)
            if lh > h * (0.8 if pos != 'top' else 0.45):
                lh = int(h * (0.8 if pos != 'top' else 0.45)); lw = int(logo.width * lh / logo.height)
            L = logo.resize((lw, lh), Image.LANCZOS)
            x = {'right': w - lw - int(w * 0.04), 'center': (w - lw) // 2, 'top': (w - lw) // 2}[pos]
            y = {'right': (h - lh) // 2, 'center': (h - lh) // 2, 'top': int(h * 0.06)}[pos]
            im.alpha_composite(L, (x, y))
        im.convert('RGB').save(os.path.join(OUT, f'{logo_key}_{name}_{w}x{h}.png'))
    # kütüphane logosu (saydam) 1280x720
    L = logo.copy(); L.thumbnail((1280, 720)); bg = Image.new('RGBA', (1280, 720), (0, 0, 0, 0)); bg.alpha_composite(L, ((1280 - L.width) // 2, (720 - L.height) // 2)); bg.save(os.path.join(OUT, f'{logo_key}_library_logo_1280x720.png'))
print('tamam')
