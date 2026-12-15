#!/usr/bin/env python3
"""Kaplama dokuları (v0.52 sanat turu): kare kare çizilen gövde ve çatı levhaları için döşenebilir doku + normal haritası.

Çıktı `game/assets/sprites_bl/tiles/<ad>@2x.png` ve `<ad>_n@2x.png` (512 px = 8 hücre, 64 px/hücre, kenarları sarar).
Dokular açık nötr gridir; oyun ırk rengini çarpar (ShipView.TilePalette). Derzler hücre sınırına oturur.
  plate   : köşeli çelik levha, perçin, kapak, ızgara (Kehribar, korsan ve benzerleri)
  ceramic : geniş pürüzsüz seramik karo, ince derz (Mavi Birlik, Sayıcılar)
  organic : kabuk/pul dokusu, derz yok (Orun, Kül, Filiz)
  deck    : iç güverte ızgara zemini

Kullanım (depo kökünden): python3 tools/artgen/platesheet.py
"""
import os, zlib
import numpy as np
import cv2
from PIL import Image

N, CELL = 512, 64
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'game', 'assets', 'sprites_bl', 'tiles')

def wblur(x, s, sy=None):
    """Kenarları saran bulanıklık (doku döşenebilir kalsın)."""
    p = int(max(s, sy or s) * 3) + 2
    return cv2.GaussianBlur(np.pad(x, p, mode='wrap'), (0, 0), sigmaX=s, sigmaY=sy or s)[p:-p, p:-p]

def wnoise(seed, sx, sy=None):
    r = np.random.RandomState(seed).rand(N, N).astype(np.float32)
    n = wblur(r, sx, sy)
    n -= n.mean(); return n / (n.std() + 1e-6)

def hsh(*v):
    import hashlib
    return int.from_bytes(hashlib.md5(repr(v).encode()).digest()[:4], 'little') / 4294967295.0

def bolts(layer, hi, pts):
    for px, py in pts:
        cv2.circle(layer, (px % N, py % N), 2, 1.0, -1, cv2.LINE_AA); cv2.circle(hi, (px % N, py % N), 1, 1.0, -1, cv2.LINE_AA)

def sheet(kind, seed):
    seam = np.zeros((N, N), np.float32); bolt = np.zeros((N, N), np.float32); hi = np.zeros((N, N), np.float32)
    tone = np.zeros((N, N), np.float32); dark = np.zeros((N, N), np.float32)
    for cy in range(8):
        for cx in range(8):
            x0, y0, x1, y1 = cx * CELL, cy * CELL, cx * CELL + CELL, cy * CELL + CELL
            r = lambda i: hsh(seed, kind, cx, cy, i)
            tone[y0:y1, x0:x1] = (r(0) - 0.5) * 2
            if kind == 'organic': continue
            # hücre sınırı (sol ve üst): her karede var, kare kare kesim ve yerleşimle aynı çizgi
            cv2.line(seam, (x0, y0), (x0, y1 - 1), 1.0, 1); cv2.line(seam, (x0, y0), (x1 - 1, y0), 1.0, 1)
            t = r(3)
            if kind == 'plate':
                if t < 0.24:
                    if r(4) < 0.5: cv2.line(seam, (x0 + 32, y0), (x0 + 32, y1), 0.7, 1)
                    else: cv2.line(seam, (x0, y0 + 32), (x1, y0 + 32), 0.7, 1)
                elif t < 0.38:
                    a, b = (x0 + 10 + int(r(5) * 9), y0 + 10 + int(r(6) * 9)), (x1 - 10 - int(r(7) * 9), y1 - 10 - int(r(8) * 9))
                    cv2.rectangle(seam, a, b, 0.8, 1)
                    bolts(bolt, hi, [(a[0] + 4, a[1] + 4), (b[0] - 4, a[1] + 4), (a[0] + 4, b[1] - 4), (b[0] - 4, b[1] - 4)])
                elif t < 0.44:
                    for j in range(5):
                        o = 16 + j * 8
                        if r(4) < 0.5: cv2.line(dark, (x0 + o, y0 + 17), (x0 + o, y1 - 17), 1.0, 2, cv2.LINE_AA)
                        else: cv2.line(dark, (x0 + 17, y0 + o), (x1 - 17, y0 + o), 1.0, 2, cv2.LINE_AA)
                elif t < 0.50:
                    cv2.line(seam, (x0 + 9, y0 + 9), (x1 - 9, y1 - 9), 0.5, 1, cv2.LINE_AA)
                if r(9) < 0.75:
                    bolts(bolt, hi, [(x0 + 7, y0 + 7), (x1 - 7, y0 + 7), (x0 + 7, y1 - 7), (x1 - 7, y1 - 7)])
            elif kind == 'ceramic':
                if t < 0.14: cv2.rectangle(seam, (x0 + 14, y0 + 14), (x1 - 14, y1 - 14), 0.45, 1)
                elif t < 0.22: cv2.circle(seam, (x0 + 32, y0 + 32), 12, 0.5, 1, cv2.LINE_AA)
                if r(9) < 0.3: bolts(bolt, hi, [(x0 + 8, y0 + 8)])
            elif kind == 'deck':
                # ızgara zemin: ince çubuklar + ortada yürüme levhası
                for j in range(1, 8):
                    cv2.line(dark, (x0 + j * 8, y0 + 3), (x0 + j * 8, y1 - 3), 0.55, 1)
                cv2.rectangle(seam, (x0 + 5, y0 + 5), (x1 - 5, y1 - 5), 0.5, 1)
                bolts(bolt, hi, [(x0 + 5, y0 + 5), (x1 - 5, y0 + 5), (x0 + 5, y1 - 5), (x1 - 5, y1 - 5)])

    base = {'plate': 0.80, 'ceramic': 0.86, 'organic': 0.78, 'deck': 0.74}[kind]
    grain = {'plate': 0.02, 'ceramic': 0.006, 'organic': 0.0, 'deck': 0.012}[kind]
    mott = {'plate': 0.05, 'ceramic': 0.025, 'organic': 0.07, 'deck': 0.04}[kind]
    g = wnoise(seed + 1, 8.0, 0.7); m1 = wnoise(seed + 2, 16.0); m2 = wnoise(seed + 3, 4.0)
    v = base + tone * (0.05 if kind != 'ceramic' else 0.03) + g * grain + m1 * mott + m2 * mott * 0.4
    H = tone * 0.02 + g * grain * 0.2
    if kind == 'organic':
        # kabuk pulları: hücre dokusu (Voronoi benzeri), pul kenarı koyu, ortası kabarık
        rs = np.random.RandomState(seed + 9)
        pts = rs.rand(150, 2) * N
        yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
        d1 = np.full((N, N), 1e9, np.float32); d2 = np.full((N, N), 1e9, np.float32)
        for px, py in pts:
            dx = np.abs(xx - px); dx = np.minimum(dx, N - dx); dy = np.abs(yy - py); dy = np.minimum(dy, N - dy)
            d = np.sqrt(dx * dx + dy * dy * 2.2)   # x boyunca uzun pullar
            nd1 = np.minimum(d1, d); d2 = np.minimum(d2, np.maximum(d1, d)); d1 = nd1
        edge = np.clip((d2 - d1) / 7.0, 0, 1)
        v = v * (0.80 + 0.20 * edge) + (1 - np.clip(d1 / 30.0, 0, 1)) * 0.05
        H += edge * 0.10 + (1 - np.clip(d1 / 30.0, 0, 1)) * 0.06
    s = wblur(seam, 0.6)
    v *= 1 - np.clip(s * 1.5, 0, 1) * 0.50
    v -= np.clip(wblur(seam, 3.0) * 1.4, 0, 1) * 0.06
    v += (1 - v) * np.clip(wblur(s, 1.4) * 1.6 - s * 2.0, 0, 1) * 0.22
    v *= 1 - np.clip(wblur(dark, 0.6), 0, 1) * 0.6
    v *= 1 - np.clip(wblur(bolt, 0.5), 0, 1) * 0.45
    v += (1 - v) * wblur(hi, 0.5) * 0.4
    if kind in ('plate', 'deck'):
        zone = np.clip(wblur(seam, 2.0) * 2.5, 0, 1)
        chips = ((wnoise(seed + 5, 1.4) + wnoise(seed + 6, 0.8) * 0.5) > 2.2).astype(np.float32)
        v += (0.95 - v) * wblur(chips, 0.6) * zone * 0.5
    H += -s * 0.10 - wblur(dark, 0.6) * 0.08 + wblur(bolt, 0.8) * 0.05
    H = wblur(H, 0.8)
    Hp = np.pad(H, 1, mode='wrap')
    gx = (Hp[1:-1, 2:] - Hp[1:-1, :-2]) / 2 * 11.0; gy = (Hp[2:, 1:-1] - Hp[:-2, 1:-1]) / 2 * 11.0
    nx, ny, nz = -gx, gy, np.ones_like(gx); ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nrm = np.stack([nx / ln * 0.5 + 0.5, ny / ln * 0.5 + 0.5, nz / ln * 0.5 + 0.5], -1)
    warm = np.array([1.0, 0.99, 0.97], np.float32)
    rgb = np.clip(v, 0, 1)[..., None] * warm
    return rgb, nrm

def main():
    os.makedirs(OUT, exist_ok=True)
    for i, kind in enumerate(('plate', 'ceramic', 'organic', 'deck')):
        rgb, nrm = sheet(kind, 4100 + i * 37)
        Image.fromarray((np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, f'{kind}@2x.png'), optimize=True)
        Image.fromarray((np.clip(nrm, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, f'{kind}_n@2x.png'), optimize=True)
    print('kaplama dokuları:', OUT)

if __name__ == '__main__':
    main()
