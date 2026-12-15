#!/usr/bin/env python3
"""Gövde çizimlerini ayrıntılandırır (v0.52 sanat turu).

Girdi: Blender gövde seti (32 px/hücre, `game/assets/sprites_bl/{hulls,variants/*/hulls}`), çıktı: 64 px/hücre.
Siluet ve renk bölgeleri korunur; üstüne kare ızgarasına oturan kaplama işlenir:
  - hücre sınırlarında panel derzi (kare kare hasar kesimiyle aynı çizgiler), bazı panellerde ara derz, kapak, ızgara
  - panel başına hafif ton farkı, köşe perçinleri, fırçalanmış doku, yıpranma
  - siluet kenarında koyu kontur + iç kenar ışığı + ortam kapanması
  - normal haritasına derz ve pah eklenir; ışıma haritası hale kazanır ve çevresini boyar
Oyun dosya adını ve çizim dikdörtgenini hücreden hesaplar; çözünürlük artışı kod gerektirmez.

Kullanım (depo kökünden): python3 tools/artgen/hulldetail.py <ham sprites_bl> <çıktı sprites_bl> [süzgeç]
Ham klasör işlenmemiş 32 px/hücre set olmalı (git geçmişinden: v0.51 ve öncesi). 64 px/hücre dosyalar atlanmaz, yeniden büyütülür:
aynı klasöre iki kez uygulamayın.
"""
import os, sys, zlib
import numpy as np
import cv2
from detail import load, save, blur, sstep, noise, RACE

PAD, CELL = 16, 64

def up(a):
    return np.clip(cv2.resize(a, (a.shape[1] * 2, a.shape[0] * 2), interpolation=cv2.INTER_CUBIC), 0, 1)

def hsh(*v):
    import hashlib
    return int.from_bytes(hashlib.md5(repr(v).encode()).digest()[:4], 'little') / 4294967295.0

def plating(h, w, seed, k, al):
    """Kare ızgarasına oturan derz/perçin/kapak katmanları. (derz, perçin, perçin ışığı, panel tonu) döner."""
    seam = np.zeros((h, w), np.float32); bolt = np.zeros((h, w), np.float32); hi = np.zeros((h, w), np.float32)
    tone = np.zeros((h, w), np.float32)
    nx, ny = (w - 2 * PAD) // CELL, (h - 2 * PAD) // CELL
    organic = k['seam'] < 0.6
    for cy in range(ny):
        for cx in range(nx):
            x0, y0 = PAD + cx * CELL, PAD + cy * CELL
            x1, y1 = x0 + CELL, y0 + CELL
            if al[y0:y1, x0:x1].mean() < 0.15: continue
            r = lambda i: hsh(seed, cx, cy, i)
            tone[y0:y1, x0:x1] = (r(0) - 0.5) * 2
            # hücre sınırı derzleri (sağ ve alt); bazıları atlanır: iki kare tek levha gibi durur
            if r(1) > 0.22: cv2.line(seam, (x1, y0), (x1, y1), 1.0, 1, cv2.LINE_AA)
            if r(2) > 0.22: cv2.line(seam, (x0, y1), (x1, y1), 1.0, 1, cv2.LINE_AA)
            if organic: continue
            t = r(3)
            m = 9
            if t < 0.26:      # ara derz
                if r(4) < 0.5: cv2.line(seam, (x0 + CELL // 2, y0), (x0 + CELL // 2, y1), 0.7, 1, cv2.LINE_AA)
                else: cv2.line(seam, (x0, y0 + CELL // 2), (x1, y0 + CELL // 2), 0.7, 1, cv2.LINE_AA)
            elif t < 0.40:    # bakım kapağı
                a, b = (x0 + m + int(r(5) * 10), y0 + m + int(r(6) * 10)), (x1 - m - int(r(7) * 10), y1 - m - int(r(8) * 10))
                cv2.rectangle(seam, a, b, 0.8, 1, cv2.LINE_AA)
                for px, py in ((a[0] + 4, a[1] + 4), (b[0] - 4, a[1] + 4), (a[0] + 4, b[1] - 4), (b[0] - 4, b[1] - 4)):
                    cv2.circle(bolt, (px, py), 2, 1.0, -1, cv2.LINE_AA); cv2.circle(hi, (px, py), 1, 1.0, -1, cv2.LINE_AA)
            elif t < 0.44:    # havalandırma ızgarası
                vert = r(4) < 0.5
                for j in range(5):
                    o = 16 + j * 8
                    if vert: cv2.line(seam, (x0 + o, y0 + 16), (x0 + o, y1 - 16), 1.0, 2, cv2.LINE_AA)
                    else: cv2.line(seam, (x0 + 16, y0 + o), (x1 - 16, y0 + o), 1.0, 2, cv2.LINE_AA)
            elif t < 0.50:    # çapraz takviye
                cv2.line(seam, (x0 + m, y0 + m), (x1 - m, y1 - m), 0.55, 1, cv2.LINE_AA)
            # köşe perçinleri
            if r(9) < 0.7 * k['bolt']:
                for px, py in ((x0 + 6, y0 + 6), (x1 - 6, y0 + 6), (x0 + 6, y1 - 6), (x1 - 6, y1 - 6)):
                    cv2.circle(bolt, (px, py), 2, 1.0, -1, cv2.LINE_AA); cv2.circle(hi, (px, py), 1, 1.0, -1, cv2.LINE_AA)
    return seam, bolt, hi, tone

def hull_detail(img, nrm, emit, seed, race, plates=None):
    k = RACE.get(race, RACE[''])
    img = up(img); h, w = img.shape[:2]
    rgb, al = img[..., :3], img[..., 3]
    solid = al > 0.5
    d_sil = cv2.distanceTransform(solid.astype(np.uint8), cv2.DIST_L2, 5)
    inside = sstep(d_sil, 2.0, 7.0)

    # ---- netlik ve yerel kontrast (büyütülen çizim bulanık kalmasın, çamur tonlar ayrışsın)
    rgb = rgb + (rgb - blur(rgb, 2.0)) * 0.9
    rgb = rgb + (rgb - blur(rgb, 26.0)) * 0.30
    rgb = np.clip(rgb, 0, 1)
    lum = (rgb * np.array([0.2126, 0.7152, 0.0722], np.float32)).sum(-1)
    mx = rgb.max(-1); sat = (mx - rgb.min(-1)) / np.maximum(mx, 1e-3)
    # kaplama yüzeyi: doygunluğu düşük, çok koyu olmayan (boya şeritleri, camlar, motor ağızları ayrıntı almaz)
    plate = (solid & (sat < 0.5) & (lum > 0.16)).astype(np.float32)
    plate = blur(plate, 1.2) * inside

    seam, bolt, hi, tone = plates or plating(h, w, seed, k, al)
    s_amt = max(0.35, min(1.0, k['seam']))
    seam = blur(seam, 0.6) * s_amt
    seam_p = seam * (0.35 + 0.65 * plate) * inside
    bolt_p = blur(bolt, 0.5) * plate; hi_p = blur(hi, 0.5) * plate

    # ---- yüzey
    g = noise((h, w), seed + 11, 8.0 if w >= h else 0.7, 0.7 if w >= h else 8.0)
    mot = noise((h, w), seed + 23, 14.0)
    mot2 = noise((h, w), seed + 29, 4.0)
    val = 1.0 + plate * (tone * 0.055 + g * 0.018 * k["grain"] + (mot * 0.06 + mot2 * 0.025) * k['mottle'])
    # derz çevresinde kir, derzin içinde koyu çizgi, bir yanında açık pah
    val -= np.clip(blur(seam_p, 3.0) * 1.4, 0, 1) * 0.10 * k['grime']
    rgb = rgb * np.clip(val, 0.4, 1.5)[..., None]
    rgb *= (1 - np.clip(seam_p * 1.5, 0, 1) * 0.55)[..., None]
    bev = np.clip(blur(seam_p, 1.4) * 1.6 - seam_p * 2.0, 0, 1)
    rgb += (1 - rgb) * (bev * 0.20)[..., None]
    rgb *= (1 - np.clip(bolt_p, 0, 1) * 0.5)[..., None]
    rgb += (1 - rgb) * (hi_p * 0.4)[..., None]
    # soyulma: derz ve kenar boyunca açık metal
    edge_zone = np.clip(blur(seam_p, 2.0) * 2.5, 0, 1) + (1 - sstep(d_sil, 3, 9)) * inside
    chips = ((noise((h, w), seed + 41, 1.4) + noise((h, w), seed + 43, 0.8) * 0.5) > (2.3 - 0.3 * min(k['chip'], 2.0))).astype(np.float32)
    chips = blur(chips, 0.6) * np.clip(edge_zone, 0, 1) * plate * min(1.0, k['chip'])
    rgb += (np.array([0.78, 0.76, 0.72], np.float32) - rgb) * (chips * 0.45)[..., None]
    if k['gloss'] > 0:
        sheen = np.clip(noise((h, w), seed + 53, 22.0) * 0.5 + 0.35, 0, 1) * plate
        rgb += (1 - rgb) * (sheen * 0.08 * k['gloss'])[..., None]

    # ---- siluet: ortam kapanması, koyu kontur, iç kenar ışığı
    ao = 1 - sstep(d_sil, 0, 16.0)
    rgb *= (1 - ao * 0.30)[..., None]
    outline = 1 - sstep(d_sil, 1.2, 3.4)
    rgb *= (1 - outline * 0.62)[..., None]
    rim = sstep(d_sil, 3.0, 4.4) * (1 - sstep(d_sil, 5.0, 7.5))
    rgb += (1 - rgb) * (rim * 0.16)[..., None]

    # ---- ışıma
    out_emit = None
    if emit is not None:
        emit = up(emit)
        ecol = emit[..., :3] * emit[..., 3:4]
        rgb += (blur(ecol, 12.0) * 1.6 + blur(ecol, 4.0) * 0.5) * 0.40 * (1 - rgb * 0.5)
        e_rgb = np.clip(ecol + blur(ecol, 6.0) * 0.5, 0, 1)
        e_a = np.clip(e_rgb.max(-1), 0, 1) * np.clip(blur(al, 4.0) * 1.6, 0, 1)
        out_emit = np.concatenate([np.where(e_a[..., None] > 1e-3, e_rgb / np.maximum(e_a[..., None], 1e-3), 0), e_a[..., None]], -1)

    # ---- ton
    rgb = rgb * np.array(k['tint'], np.float32)
    l3 = (rgb * np.array([0.2126, 0.7152, 0.0722], np.float32)).sum(-1, keepdims=True)
    rgb = np.clip(l3 + (rgb - l3) * 1.12, 0, 1)
    rgb = rgb + (rgb * rgb * (3 - 2 * rgb) - rgb) * 0.30
    out = np.concatenate([rgb, al[..., None]], -1)

    # ---- normal: eski normalin eğimi + derz/perçin/siluet pahı
    out_n = None
    if nrm is not None:
        n = up(nrm)[..., :3] * 2 - 1
        nz = np.maximum(n[..., 2], 0.15)
        gx0, gy0 = -n[..., 0] / nz, n[..., 1] / nz       # dH/dx, dH/dy (görüntü ekseni)
        H = -seam_p * 0.10 + bolt_p * 0.05 + plate * (tone * 0.012 + g * 0.004 * k['grain']) + sstep(d_sil, 0, 7.0) * 0.5
        H = blur(H, 0.8)
        S = 11.0
        gx = gx0 * 0.85 + cv2.Sobel(H, cv2.CV_32F, 1, 0, ksize=3) / 8.0 * S
        gy = gy0 * 0.85 + cv2.Sobel(H, cv2.CV_32F, 0, 1, ksize=3) / 8.0 * S
        vx, vy, vz = -gx, gy, np.ones_like(gx)
        ln = np.sqrt(vx * vx + vy * vy + vz * vz)
        out_n = np.stack([vx / ln * 0.5 + 0.5, vy / ln * 0.5 + 0.5, vz / ln * 0.5 + 0.5, al], -1)
    return out, out_n, out_emit, None

def process(src_dir, dst_dir, stem, race):
    p = lambda sfx, d=src_dir: os.path.join(d, f'{stem}{sfx}@2x.png')
    os.makedirs(dst_dir, exist_ok=True)
    img = load(p(''))
    nrm = load(p('_n')) if os.path.exists(p('_n')) else None
    emit = load(p('_emit')) if os.path.exists(p('_emit')) else None
    seed = zlib.crc32(stem.encode())
    k = RACE.get(race, RACE[''])
    plates = plating(img.shape[0] * 2, img.shape[1] * 2, seed, k, up(img)[..., 3])
    out, n, e, _ = hull_detail(img, nrm, emit, seed, race, plates)
    # büyük gövdeler (170 kareden fazla) 32 px/hücre kalır: uzaktan bakılır, dosya boyutu dört kat artmasın
    cells = ((img.shape[1] - PAD) // (CELL // 2)) * ((img.shape[0] - PAD) // (CELL // 2))
    half = lambda a: cv2.resize(a, (a.shape[1] // 2, a.shape[0] // 2), interpolation=cv2.INTER_AREA)
    fit = half if cells > 170 else (lambda a: a)
    save(p('', dst_dir), fit(out))
    if n is not None: save(p('_n', dst_dir), fit(n))
    if e is not None: save(p('_emit', dst_dir), fit(e))
    # hasarlı kopya (_dmg) yalnız enkaz ve ganimet görüntüsünde kullanılır: dokunulmaz, eski dosya kalır

def main():
    if len(sys.argv) < 3:
        print(__doc__); return 1
    src, dst = sys.argv[1], sys.argv[2]
    flt = sys.argv[3] if len(sys.argv) > 3 else ''
    n = 0
    for base, _, files in os.walk(src):
        rel = os.path.relpath(base, src)
        parts = rel.split(os.sep)
        if 'hulls' not in parts: continue
        race = parts[1] if parts[0] == 'variants' and len(parts) > 1 else ''
        for fn in sorted(files):
            if not fn.endswith('@2x.png') or fn.endswith(('_n@2x.png', '_emit@2x.png', '_dmg@2x.png')): continue
            stem = fn[:-len('@2x.png')]
            if flt and flt not in os.path.join(rel, stem): continue
            process(base, os.path.join(dst, rel), stem, race); n += 1
    print('gövde ayrıntılandı:', n)
    return 0

if __name__ == '__main__':
    sys.exit(main())
