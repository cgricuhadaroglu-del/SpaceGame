#!/usr/bin/env python3
"""Gemi çizimlerine ayrıntı ve hacim katar (v0.52 sanat turu). polish.py'nin yerini alır.

Düz vektör çıktısını (ArtTool hd, 64 px/hücre) "boyanmış metal" gibi yeniden işler:
  - siyah kontur yerine komşu rengin koyusu (renkli kontur), iç çizgiler daha ince görünür
  - her biçime pah (yükseklik alanı) ve bundan üretilen ayrıntılı normal haritası (yıldız ışığı derzleri yakalar)
  - büyük düz yüzeylerde iç panel derzi, köşe cıvataları, fırçalanmış metal dokusu
  - yıpranma: kenar soyulması, girintilerde kir, alacalı ton
  - ışıyan yerlerin çevreye vuran renkli ışığı, ışıma haritasında yumuşak hale
  - yönsüz temas gölgesi (parça gövdenin üstünde durur)
Işık yönü pişirilmez: parçalar ve gemi döner, yönlü ışığı oyun normal haritasından verir.

Kullanım (depo kökünden; önce ham çıktı: `dotnet run --project tools/Uzay.ArtTool -- hd`):
    python3 tools/artgen/detail.py <ham sprites_hd> <çıktı sprites_hd> [süzgeç]
Ham klasör işlenmemiş ArtTool çıktısıdır; aynı klasöre iki kez uygulamayın.
"""
import os, sys, zlib
import numpy as np
import cv2
from PIL import Image

# ırk işçiliği: (derz, cıvata, doku, alaca, soyulma, kir, parlaklık, sıcaklık)
RACE = {
    '':       dict(seam=1.0, bolt=1.0, grain=1.0, mottle=1.0, chip=1.0, grime=1.0, gloss=0.0, tint=(1.03, 1.0, 0.95)),
    'mavi':   dict(seam=0.7, bolt=0.35, grain=0.25, mottle=0.5, chip=0.25, grime=0.5, gloss=1.0, tint=(0.97, 1.0, 1.05)),
    'korsan': dict(seam=1.0, bolt=1.3, grain=1.2, mottle=1.9, chip=2.0, grime=1.7, gloss=0.0, tint=(1.04, 0.98, 0.94)),
    'orun':   dict(seam=0.0, bolt=0.0, grain=0.0, mottle=1.3, chip=0.0, grime=0.8, gloss=0.8, tint=(0.97, 1.02, 1.02)),
    'kul':    dict(seam=0.5, bolt=0.0, grain=0.6, mottle=1.6, chip=0.6, grime=1.2, gloss=0.0, tint=(1.0, 0.98, 0.98)),
    'orgu':   dict(seam=1.2, bolt=0.4, grain=0.3, mottle=0.4, chip=0.15, grime=0.4, gloss=0.7, tint=(0.98, 1.0, 1.03)),
}

def load(path):
    return np.asarray(Image.open(path).convert('RGBA'), dtype=np.float32) / 255.0

def save(path, arr):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(path, optimize=True)

def blur(x, s):
    return cv2.GaussianBlur(x, (0, 0), s)

def sstep(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)

def noise(shape, seed, sx, sy=None):
    r = np.random.RandomState(seed & 0x7fffffff).rand(*shape).astype(np.float32)
    n = cv2.GaussianBlur(r, (0, 0), sigmaX=sx, sigmaY=sy or sx)
    n -= n.mean(); n /= (n.std() + 1e-6)
    return n

def analyze(img, emit):
    """Biçim çözümlemesi: kontur, bölge içi uzaklık, yapısal (metal) yüzey maskesi."""
    rgb, al = img[..., :3], img[..., 3]
    solid = al > 0.5
    mx = rgb.max(-1); mn = rgb.min(-1)
    ink = solid & (mx < 0.2)
    fill = solid & ~ink
    d_in = cv2.distanceTransform(fill.astype(np.uint8), cv2.DIST_L2, 5)        # biçim içinde kontura uzaklık
    d_sil = cv2.distanceTransform(solid.astype(np.uint8), cv2.DIST_L2, 5)     # siluet kenarına uzaklık
    sat = (mx - mn) / np.maximum(mx, 1e-3)
    em = np.zeros_like(al) if emit is None else emit[..., :3].max(-1) * emit[..., 3]
    em_near = blur(em, 3.0) > 0.08
    # yapısal yüzey: doygunluğu düşük (metal, kaplama, zırh), ışımayan, çok koyu olmayan
    metal = fill & (sat < 0.42) & ~em_near & (mx > 0.24)
    return dict(solid=solid, ink=ink, fill=fill, d_in=d_in, d_sil=d_sil, sat=sat, em=em, metal=metal)

def detail(img, emit, seed, race, an=None, hull=False):
    """Bir çizimi işler; (renk, normal, ışıma) döner. an: hasarlı kopyada sağlam çizimin çözümlemesi (aynı derz ve cıvata)."""
    k = RACE.get(race, RACE[''])
    h, w = img.shape[:2]
    rgb, al = img[..., :3].copy(), img[..., 3]
    A = an or analyze(img, emit)
    solid, ink, fill, d_in, d_sil, metal = A['solid'], A['ink'], A['fill'], A['d_in'], A['d_sil'], A['metal']
    if an is not None:
        # hasar katmanı: kurum ve delikler yeni koyu alanlardır; yapısal ayrıntı oraya işlenmez
        ink_now = (al > 0.5) & (rgb.max(-1) < 0.2)
        fresh = ink_now & ~ink
        metal = metal & ~cv2.dilate(fresh.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool)
    else:
        fresh = np.zeros_like(ink)

    # ---- 1) renkli kontur: siyah yerine çevredeki dolgunun koyusu
    wgt = fill.astype(np.float32)
    near = blur(rgb * wgt[..., None], 3.0) / np.maximum(blur(wgt, 3.0), 1e-3)[..., None]
    outer = sstep(d_sil, 0.0, 3.5)                      # siluet kenarı daha koyu kalır
    inkcol = near * (0.20 + 0.16 * outer)[..., None]
    lum_n = (near * np.array([0.2126, 0.7152, 0.0722], np.float32)).sum(-1, keepdims=True)
    inkcol = lum_n * 0.25 * 0.35 + inkcol * 0.65 + (inkcol - inkcol.mean(-1, keepdims=True)) * 0.5
    rgb = np.where((ink & ~fresh)[..., None], np.clip(inkcol, 0.02, 1), rgb)

    # ---- 2) yükseklik alanı
    H = sstep(d_sil, 0, 12.0 if not hull else 9.0) * 1.0          # siluet pahı
    H += sstep(d_in, 0, 5.0) * 0.22                               # her biçim hafifçe kabarık
    H -= ink.astype(np.float32) * 0.10                            # kontur = derz

    # ---- 3) iç panel derzi (büyük düz metal yüzeyler) ve cıvatalar
    seam = np.zeros((h, w), np.float32); bolt = np.zeros((h, w), np.float32); bolt_hi = np.zeros((h, w), np.float32)
    if k['seam'] > 0 or k['bolt'] > 0:
        n_lab, lab, stats, _ = cv2.connectedComponentsWithStats(metal.astype(np.uint8), connectivity=4)
        for i in range(1, n_lab):
            x, y, bw, bh, area = stats[i]
            if area < 900 or min(bw, bh) < 26: continue
            m = lab[y:y + bh, x:x + bw] == i
            d = d_in[y:y + bh, x:x + bw]
            if d[m].max() < 13: continue
            inset = 7.5 if d[m].max() < 22 else 9.5
            core = (m & (d > inset)).astype(np.uint8)
            if core.sum() < 180: continue
            if k['seam'] > 0:
                edge = cv2.morphologyEx(core, cv2.MORPH_GRADIENT, np.ones((3, 3), np.uint8)).astype(np.float32)
                edge = blur(edge, 0.7) * m
                seam[y:y + bh, x:x + bw] = np.maximum(seam[y:y + bh, x:x + bw], np.clip(edge * 1.6, 0, 1) * min(1.0, k['seam']))
                # geniş yüzeyde ara derz: uzun eksene dik bölme
                if max(bw, bh) > 84 and k['seam'] >= 0.7:
                    rs = np.random.RandomState((seed + i * 977) & 0x7fffffff)
                    nd = int(max(bw, bh) // 62)
                    for j in range(nd):
                        f = (j + 1) / (nd + 1) + rs.uniform(-0.05, 0.05)
                        ln = np.zeros_like(core)
                        if bw >= bh: ln[:, int(bw * f)] = 1
                        else: ln[int(bh * f), :] = 1
                        ln = blur((ln & core).astype(np.float32), 0.7)
                        seam[y:y + bh, x:x + bw] = np.maximum(seam[y:y + bh, x:x + bw], np.clip(ln * 2.2, 0, 1))
            if k['bolt'] > 0:
                ring = (m & (d > inset * 0.42)).astype(np.uint8) * 255
                pts = cv2.goodFeaturesToTrack(ring, 12, 0.25, 15)
                if pts is not None:
                    rs = np.random.RandomState((seed + i * 131) & 0x7fffffff)
                    for (px, py) in pts.reshape(-1, 2):
                        if rs.rand() > k['bolt']: continue
                        cv2.circle(bolt, (int(round(px + x)), int(round(py + y))), 2, 1.0, -1, cv2.LINE_AA)
                        cv2.circle(bolt_hi, (int(round(px + x)), int(round(py + y))), 1, 1.0, -1, cv2.LINE_AA)
    bolt *= metal; bolt_hi *= metal
    H -= seam * 0.09
    H += blur(bolt, 0.8) * 0.07

    # ---- 4) yüzey: fırçalanmış doku, alaca, kir, soyulma
    met = blur(metal.astype(np.float32), 0.8) * metal
    horiz = w >= h
    g = noise((h, w), seed + 11, 7.0 if horiz else 0.6, 0.6 if horiz else 7.0)
    mot = noise((h, w), seed + 23, 9.0)
    fine = noise((h, w), seed + 37, 0.9)
    val = 1.0 + met * (g * 0.035 * k['grain'] + mot * 0.055 * k['mottle'])
    val += fill * mot * 0.02 * k['mottle']
    H += met * g * 0.006 * k['grain']
    # girinti kiri: kontura yakın ve alaca yüksekse koyulaşır
    crev = (1 - sstep(d_in, 0.5, 7.0)) * fill
    val -= crev * (0.20 + 0.12 * np.clip(mot, -1, 1.5) * k['grime'])
    # biçim içi yumuşak kabarıklık (yönsüz): ortası biraz açık
    val += sstep(d_in, 3, 14) * 0.05 * fill
    rgb = rgb * np.clip(val, 0.3, 1.6)[..., None]
    # kenar ışığı: konturun hemen içinde ince açık çizgi
    rim = (sstep(d_in, 1.0, 2.2) * (1 - sstep(d_in, 2.6, 4.2))) * fill
    rgb += (1 - rgb) * (rim * (0.13 + 0.05 * k['gloss']))[..., None]
    # soyulma: kenar boyunca açık metal çentikler
    chipm = ((fine * 0.5 + noise((h, w), seed + 41, 1.6)) > (2.25 - 0.3 * min(k['chip'], 2.0))) & (d_in > 1.0) & (d_in < 3.6) & metal
    chipm = blur(chipm.astype(np.float32), 0.6) * min(1.0, k['chip'])
    rgb += (np.array([0.74, 0.72, 0.68], np.float32) - rgb) * (chipm * 0.4)[..., None]
    # derz ve cıvata boyası
    rgb *= (1 - seam * 0.42)[..., None]
    seam_hi = np.clip(blur(seam, 1.3) - seam, 0, 1) * metal
    rgb += (1 - rgb) * (seam_hi * 0.16)[..., None]
    rgb *= (1 - np.clip(blur(bolt, 0.5), 0, 1) * 0.55)[..., None]
    rgb += (1 - rgb) * (blur(bolt_hi, 0.5) * 0.45)[..., None]
    # seramik/kabuk parlaması: geniş yumuşak açık leke
    if k['gloss'] > 0:
        sheen = sstep(d_in, 6, 20) * np.clip(noise((h, w), seed + 53, 14.0) * 0.5 + 0.4, 0, 1) * fill
        rgb += (1 - rgb) * (sheen * 0.09 * k['gloss'])[..., None]

    # ---- 5) ışıyan yerlerin çevreye vuran ışığı
    out_emit = None
    if emit is not None:
        ecol = emit[..., :3] * emit[..., 3:4]
        spill = blur(ecol, 9.0) * 1.5 + blur(ecol, 3.0) * 0.5
        rgb += spill * 0.42 * (1 - rgb * 0.5)
        halo = blur(ecol, 5.0) * 0.9
        e_rgb = np.clip(ecol + halo * 0.55, 0, 1)
        e_a = np.clip(e_rgb.max(-1), 0, 1) * solid_soft(al)
        out_emit = np.concatenate([np.where(e_a[..., None] > 1e-3, e_rgb / np.maximum(e_a[..., None], 1e-3), 0), e_a[..., None]], -1)

    # ---- 6) ton: ırk sıcaklığı, doygunluk, kontrast
    rgb = rgb * np.array(k['tint'], np.float32)
    lum = (rgb * np.array([0.2126, 0.7152, 0.0722], np.float32)).sum(-1, keepdims=True)
    rgb = lum + (rgb - lum) * 1.10
    rgb = np.clip(rgb, 0, 1)
    rgb = rgb + (rgb * rgb * (3 - 2 * rgb) - rgb) * 0.35

    # ---- 7) normal haritası
    Hs = blur(H, 0.8)
    gx = cv2.Sobel(Hs, cv2.CV_32F, 1, 0, ksize=3) / 8.0
    gy = cv2.Sobel(Hs, cv2.CV_32F, 0, 1, ksize=3) / 8.0
    S = 11.0
    nx, ny, nz = -gx * S, gy * S, np.ones_like(gx)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nrm = np.stack([nx / ln * 0.5 + 0.5, ny / ln * 0.5 + 0.5, nz / ln * 0.5 + 0.5, al], -1)

    # ---- 8) temas gölgesi (yalnız parçalar)
    if hull:
        out = np.concatenate([rgb, al[..., None]], -1)
    else:
        s = blur(al, 5.0)[..., None] * 0.6
        a3 = al[..., None]
        oa = a3 + s * (1 - a3)
        out = np.concatenate([np.where(oa > 0, rgb * a3 / np.maximum(oa, 1e-5), 0), oa], -1)
    return out, nrm, out_emit, A

def solid_soft(al):
    return np.clip(blur(al, 4.0) * 1.6, 0, 1)

def process(src_dir, dst_dir, stem, race, hull=False):
    p = lambda sfx, d=src_dir: os.path.join(d, f'{stem}{sfx}@2x.png')
    if not os.path.exists(p('')): return False
    os.makedirs(dst_dir, exist_ok=True)
    img = load(p(''))
    emit = load(p('_emit')) if os.path.exists(p('_emit')) else None
    seed = zlib.crc32(stem.encode())
    out, nrm, e, an = detail(img, emit, seed, race, hull=hull)
    save(p('', dst_dir), out); save(p('_n', dst_dir), nrm)
    if e is not None: save(p('_emit', dst_dir), e)
    if os.path.exists(p('_dmg')):
        dout, _, _, _ = detail(load(p('_dmg')), emit, seed, race, an=an, hull=hull)
        save(p('_dmg', dst_dir), dout)
    return True

def main():
    if len(sys.argv) < 3:
        print(__doc__); return 1
    src, dst = sys.argv[1], sys.argv[2]
    flt = sys.argv[3] if len(sys.argv) > 3 else ''
    n = 0
    for base, _, files in os.walk(src):
        rel = os.path.relpath(base, src)
        parts = rel.split(os.sep)
        race = parts[1] if parts[0] == 'variants' and len(parts) > 1 else ''
        for fn in sorted(files):
            if not fn.endswith('@2x.png') or fn.endswith(('_n@2x.png', '_emit@2x.png', '_dmg@2x.png')): continue
            stem = fn[:-len('@2x.png')]
            if flt and flt not in os.path.join(rel, stem): continue
            if process(base, os.path.join(dst, rel), stem, race, hull='hulls' in parts): n += 1
    print('ayrıntılandı:', n)
    return 0

if __name__ == '__main__':
    sys.exit(main())
