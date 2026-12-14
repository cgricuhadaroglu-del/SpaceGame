#!/usr/bin/env python3
"""Parça çizimlerine hacim katar (v0.48): normal haritasından sol üst ışık, kenar parlaması, yumuşak alt gölge.

Kullanım (depo kökünden), `dotnet run --project tools/Uzay.ArtTool -- hd` sonrası:
    python3 tools/artgen/polish.py [klasör ...]      (varsayılan game/assets/sprites_hd)
Yalnız renk ve hasar görüntülerini değiştirir; ışıma ve normal haritası aynı kalır. İki kez çalıştırmayın (hd'yi yeniden üretin).
"""
import os, sys
import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
L = np.array([-0.46, 0.58, 0.67]); L /= np.linalg.norm(L)   # sol üstten (normal haritasında Y+ yukarı)

def polish(path, npath):
    im = Image.open(path).convert('RGBA')
    a = np.asarray(im, dtype=np.float32) / 255.0
    rgb, al = a[..., :3], a[..., 3:4]
    if os.path.exists(npath):
        n = np.asarray(Image.open(npath).convert('RGB').resize(im.size), dtype=np.float32) / 127.5 - 1.0
        ndl = (n * L).sum(-1, keepdims=True)
        d = ndl - L[2]                                   # düz yüzeyde 0
        lit = np.clip(d, 0, 1); dark = np.clip(-d, 0, 1)
        rgb = rgb * (1 - 0.55 * dark) + (1 - rgb) * np.minimum(0.5, 0.75 * lit) * np.array([1.0, 0.96, 0.86])
    # hafif dikey ton: üst biraz açık, alt biraz koyu
    h = rgb.shape[0]
    g = np.linspace(0.05, -0.07, h, dtype=np.float32)[:, None, None]
    rgb = np.clip(rgb + g * (0.5 + rgb), 0, 1)
    # doygunluk
    lum = (rgb * np.array([0.2126, 0.7152, 0.0722])).sum(-1, keepdims=True)
    rgb = np.clip(lum + (rgb - lum) * 1.12, 0, 1)
    # alt gölge (gövdenin üstünde yükseklik hissi)
    alpha_img = Image.fromarray((al[..., 0] * 255).astype(np.uint8))
    sh = alpha_img.filter(ImageFilter.GaussianBlur(5))
    sh = Image.fromarray(np.roll(np.roll(np.asarray(sh), 4, axis=0), 3, axis=1))
    s = np.asarray(sh, dtype=np.float32)[..., None] / 255.0 * 0.55
    out_a = al + s * (1 - al)
    out_rgb = np.where(out_a > 0, rgb * al / np.maximum(out_a, 1e-5), 0)
    out = np.concatenate([out_rgb, out_a], -1)
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(path, optimize=True)

def main():
    dirs = sys.argv[1:] or [os.path.join(ROOT, 'game', 'assets', 'sprites_hd')]
    n = 0
    for d in dirs:
        for base, _, files in os.walk(d):
            for fn in sorted(files):
                if not fn.endswith('@2x.png') or fn.endswith(('_n@2x.png', '_emit@2x.png')): continue
                stem = fn[:-len('@2x.png')]
                if stem.endswith('_dmg'): stem = stem[:-4]
                polish(os.path.join(base, fn), os.path.join(base, stem + '_n@2x.png'))
                n += 1
    print('cilalandı:', n)

if __name__ == '__main__':
    main()
