#!/usr/bin/env python3
"""Boya geçişi (v0.70): işlenmiş çizimlere (detail.py / hulldetail.py çıktısı) elle boyanmış illüstrasyon dokusu katar.

Vektör üretimin düz dolgu + sert geçiş görünümünü kırar; biçim ve yerleşim değişmez:
  - fırça darbesi: Kuwahara süzgeci düz alanları boya lekelerine çevirir, yön değiştiren fırça izi dokusu biner
  - renk sıcaklığı: açıklar ırkın ışık rengine, gölgeler tamamlayıcı soğuk/sıcak tona kayar; alan içinde pigment dalgalanması
  - çizgi: kontur kalınlığı yer yer artar/solar, kenar vurgusu kuru fırça gibi kesik
  - malzeme (ırk): Kehribar boyalı metal (is, çizik), Mavi sırlı seramik (yumuşak geçiş, net parlama lekesi),
    Korsan pas ve akıntı, Orun hücreli organik doku, Kül bazalt taneciği ve çatlak, Sayıcılar mat panel (çok az doku)
  - kâğıt greni ve en çok ~1 px'lik el titremesi (kenarda sıfırlanır: döşenen parçalar ek yerinde kaymaz);
    titreme renk, hasar, normal ve ışıma katmanına AYNI uygulanır (katmanlar ve namlu kesimi hizalı kalır)
Işık yönü pişirilmez (parçalar döner); yönlü ışık oyunda normal haritasından gelir.

Kullanım (girdi = boyanmamış klasör; aynı klasöre iki kez uygulanmaz, girdi için git'teki boya öncesi sürümü kullan):
    python3 tools/artgen/paint.py <girdi sprites_hd|sprites_bl> <çıktı> [süzgeç]
"""
import os, sys, zlib
import numpy as np
import cv2
from PIL import Image

LUMA = np.array([0.2126, 0.7152, 0.0722], np.float32)

# ırk boyası: kuw = leke yarıçapı karışımı, stroke = fırça izi, temp = (gölge tonu, ışık tonu), pig = pigment dalgası,
# grain = kâğıt greni, wob = el titremesi (px), line = çizgi kalınlık oynaması
RACE = {
    '':       dict(kuw=0.75, stroke=1.0, shadow=(0.90, 0.93, 1.10), light=(1.07, 1.02, 0.90), pig=1.0, grain=1.0, wob=1.0, line=1.0),
    'mavi':   dict(kuw=0.85, stroke=0.35, shadow=(0.90, 0.96, 1.12), light=(1.03, 1.03, 1.00), pig=0.6, grain=0.5, wob=0.6, line=0.5),
    'korsan': dict(kuw=0.75, stroke=1.3, shadow=(0.94, 0.90, 1.04), light=(1.08, 1.00, 0.88), pig=1.5, grain=1.3, wob=1.4, line=1.5),
    'orun':   dict(kuw=0.85, stroke=0.6, shadow=(0.92, 0.94, 1.12), light=(1.00, 1.06, 0.98), pig=1.3, grain=0.7, wob=1.2, line=0.8),
    'kul':    dict(kuw=0.70, stroke=0.8, shadow=(0.96, 0.92, 1.06), light=(1.08, 0.99, 0.94), pig=1.0, grain=1.5, wob=1.0, line=1.2),
    'orgu':   dict(kuw=0.45, stroke=0.25, shadow=(0.96, 0.98, 1.05), light=(1.02, 1.01, 0.99), pig=0.35, grain=0.6, wob=0.3, line=0.3),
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

def rot_noise(shape, seed, ang, sx, sy):
    """Belli açıda uzayan gürültü (fırça izi)."""
    h, w = shape
    d = int(np.ceil(np.hypot(h, w))) + 8
    n = noise((d, d), seed, sx, sy)
    M = cv2.getRotationMatrix2D((d / 2, d / 2), ang, 1.0)
    n = cv2.warpAffine(n, M, (d, d), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
    y0, x0 = (d - h) // 2, (d - w) // 2
    return n[y0:y0 + h, x0:x0 + w]

def kuwahara(rgb, r):
    """Dört çeyrekli Kuwahara: her piksel en düzgün komşu çeyreğin ortalamasını alır (boya lekesi)."""
    k = r + 1
    lum = (rgb * LUMA).sum(-1)
    best_v = None; out = None
    for ay, ax in ((0, 0), (0, r), (r, 0), (r, r)):     # çapa = çeyreğin pikseli içerdiği köşe
        m = cv2.boxFilter(rgb, -1, (k, k), anchor=(ax, ay), borderType=cv2.BORDER_REFLECT)
        l1 = cv2.boxFilter(lum, -1, (k, k), anchor=(ax, ay), borderType=cv2.BORDER_REFLECT)
        l2 = cv2.boxFilter(lum * lum, -1, (k, k), anchor=(ax, ay), borderType=cv2.BORDER_REFLECT)
        v = l2 - l1 * l1
        if out is None:
            out, best_v = m.copy(), v.copy()
        else:
            sel = v < best_v
            out[sel] = m[sel]; best_v[sel] = v[sel]
    return out

def warp_field(shape, seed, amp):
    h, w = shape
    if amp <= 0 or min(h, w) < 24: return None
    dx = noise(shape, seed + 301, 7.0) * amp * 0.55
    dy = noise(shape, seed + 302, 7.0) * amp * 0.55
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    edge = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy))
    fall = sstep(edge, 1.0, 9.0)                         # sınırda sıfır: komşu kareyle ek yeri kaymaz
    return (xx + np.clip(dx, -1.4, 1.4) * fall, yy + np.clip(dy, -1.4, 1.4) * fall)

def warp(img, field):
    if field is None: return img
    return cv2.remap(img, field[0], field[1], cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)

def lerp(rgb, col, a):
    return rgb + (np.array(col, np.float32) - rgb) * a[..., None]

def paint(img, emit, seed, race, hull=False):
    k = RACE.get(race, RACE[''])
    h, w = img.shape[:2]
    rgb, al = img[..., :3].copy(), img[..., 3]
    solid = al > 0.5
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1e-3)
    ink = solid & (mx < 0.17)
    fill = (solid & ~ink).astype(np.float32)
    d_ink = cv2.distanceTransform((solid & ~ink).astype(np.uint8), cv2.DIST_L2, 3)   # kontura uzaklık
    em = np.zeros_like(al) if emit is None else blur(emit[..., :3].max(-1) * emit[..., 3], 2.5)
    lit = np.clip(em * 4, 0, 1)                           # ışıyan yerler: boya dokusu orada kısılır
    body = fill * (1 - lit)
    metal = body * (sat < 0.45) * (mx > 0.2)

    # ---- 1) boya lekesi
    kw = kuwahara(rgb, 2)
    kw2 = kuwahara(rgb, 1)
    src = rgb.copy()
    keep = sstep(d_ink, 0.0, 2.5)                         # kontur dibinde ince leke, içeride geniş
    kmix = kw2 + (kw - kw2) * keep[..., None]
    rgb = rgb + (kmix - rgb) * (k['kuw'] * fill)[..., None]
    # ince ayrıntı (cıvata, derz) lekede erimesin: özgün çizimin ince farkının bir kısmı geri biner
    rgb += (src - blur(src, 1.2)) * (0.45 * fill)[..., None]

    # ---- 2) fırça izi: yönü parça parça değişen uzun gürültü
    sel = noise((h, w), seed + 101, 16.0)
    s0 = rot_noise((h, w), seed + 103, 12, 5.0, 0.7)
    s1 = rot_noise((h, w), seed + 105, 72, 5.0, 0.7)
    s2 = rot_noise((h, w), seed + 107, 131, 5.0, 0.7)
    w0, w1, w2 = sstep(sel, -0.1, -0.5), 1 - np.abs(np.clip(sel * 2.2, -1, 1)), sstep(sel, 0.1, 0.5)
    stroke = (s0 * w0 + s1 * w1 + s2 * w2) / np.maximum(w0 + w1 + w2, 1e-3)
    stroke = np.clip(stroke, -2, 2)
    amt = 0.06 * k['stroke'] * (1.0 if not hull else 0.7)
    rgb *= (1 + stroke * amt * body)[..., None]
    # iz tepelerinde pigment biraz ısınır, çukurda soğur
    rgb += (stroke * amt * 0.35 * body)[..., None] * np.array([1.0, 0.2, -0.9], np.float32)

    # ---- 3) pigment dalgası (alan içinde ton oynaması) ve renk sıcaklığı
    p1 = noise((h, w), seed + 201, 11.0); p2 = noise((h, w), seed + 203, 5.0)
    pg = 0.035 * k['pig']
    rgb *= (1 + (p1 * pg) * body)[..., None] * (1 + np.array([1, 0, -1], np.float32) * (p2 * pg * 0.6 * body)[..., None])
    lum = np.clip((rgb * LUMA).sum(-1), 0, 1)
    ws, wh = (1 - lum) ** 2 * fill, sstep(lum, 0.35, 0.9) * fill
    rgb *= 1 + ws[..., None] * (np.array(k['shadow'], np.float32) - 1) + wh[..., None] * (np.array(k['light'], np.float32) - 1)

    # ---- 4) malzeme
    crev = (1 - sstep(d_ink, 0.5, 6.0)) * body
    if race == '':          # boyalı metal: is lekesi, ince çizik
        soot = sstep(noise((h, w), seed + 401, 8.0) + crev * 1.2, 1.0, 2.0) * metal
        rgb *= (1 - soot * 0.22)[..., None]
        scr = (np.abs(rot_noise((h, w), seed + 403, 25, 9.0, 0.5)) < 0.035) & (noise((h, w), seed + 405, 6.0) > 0.9)
        rgb = lerp(rgb, (0.86, 0.82, 0.74), blur(scr.astype(np.float32), 0.5) * 0.5 * metal)
    elif race == 'mavi':    # sır: yumuşat, net parlama lekesi
        soft = blur(rgb, 1.6)
        rgb = rgb + (soft - rgb) * (0.45 * body * sstep(d_ink, 2.0, 5.0))[..., None]
        g = noise((h, w), seed + 411, 6.5) + sstep(d_ink, 3, 12) * 1.1
        spec = sstep(g, 1.75, 1.95) * body * (mx > 0.45)
        rgb = lerp(rgb, (1.0, 1.0, 1.0), spec * 0.42)
    elif race == 'korsan':  # pas: girintide ve akıntı çizgilerinde
        blot = noise((h, w), seed + 421, 5.0) * 0.8 + noise((h, w), seed + 422, 1.6) * 0.5 + crev * 1.3
        rust = sstep(blot, 0.75, 1.7) * metal
        streak = sstep(noise((h, w), seed + 423, 0.8, 9.0) + noise((h, w), seed + 424, 9.0), 1.5, 2.4) * metal
        rgb = lerp(rgb, (0.58, 0.27, 0.10), np.clip(rust * 0.55 + streak * 0.35, 0, 0.7))
        rgb = lerp(rgb, (0.84, 0.48, 0.18), sstep(blot, 1.7, 2.3) * metal * 0.35)      # taze pas çekirdeği
        dark = sstep(noise((h, w), seed + 425, 7.0), 1.1, 1.9) * body
        rgb *= (1 - dark * 0.25)[..., None]
    elif race == 'orun':    # hücreli doku: damar ağı + ıslak nokta
        c = noise((h, w), seed + 431, 3.2)
        vein = (1 - sstep(np.abs(c), 0.0, 0.16)) * body * sstep(d_ink, 1.5, 4.0)
        rgb *= (1 - vein * 0.16)[..., None]
        rgb *= (1 + sstep(c, 0.4, 1.6) * 0.07 * body - sstep(-c, 0.4, 1.6) * 0.05 * body)[..., None]
        wet = sstep(noise((h, w), seed + 433, 1.3) + sstep(d_ink, 3, 9) * 0.6, 2.35, 2.6) * body
        rgb = lerp(rgb, (0.92, 1.0, 0.96), wet * 0.5)
    elif race == 'kul':     # bazalt: tanecik, çatlak, kor yakınında sıcak gölge
        spk = noise((h, w), seed + 441, 0.75)
        rgb *= (1 + np.clip(spk, -2, 2) * 0.055 * body)[..., None]
        cr = (1 - sstep(np.abs(noise((h, w), seed + 443, 4.5)), 0.0, 0.05)) * (noise((h, w), seed + 445, 9.0) > 0.2)
        rgb *= (1 - cr * 0.3 * body * sstep(d_ink, 1.5, 4.0))[..., None]
        warm = np.clip(blur(em, 6.0) * 2.5, 0, 1) * body
        rgb *= 1 + warm[..., None] * np.array([0.16, 0.02, -0.06], np.float32)
    elif race == 'orgu':    # mat panel: 8 px ızgara izi, başka doku yok
        yy, xx = np.mgrid[0:h, 0:w]
        grid = (((xx % 8) == 0) | ((yy % 8) == 0)).astype(np.float32)
        rgb *= (1 - grid * 0.045 * body * sstep(d_ink, 1.0, 3.0))[..., None]

    # ---- 5) çizgi: kalınlık oynar, kenar vurgusu kesik kuru fırça
    ln = noise((h, w), seed + 501, 6.0)
    thick = (cv2.dilate(ink.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(np.float32) - ink) * sstep(ln, 0.5, 1.2) * fill
    rgb *= (1 - thick * 0.5 * min(k['line'], 1.5) / 1.5)[..., None]
    rim = sstep(d_ink, 0.8, 1.8) * (1 - sstep(d_ink, 2.4, 3.8)) * body
    dry = sstep(noise((h, w), seed + 503, 2.2) + ln * 0.4, 0.2, 1.1)
    rgb += (1 - rgb) * (rim * dry * 0.12 * k['line'])[..., None]
    rgb *= (1 - rim * (1 - dry) * 0.07 * k['line'])[..., None]

    # ---- 6) kâğıt greni
    gr = noise((h, w), seed + 601, 0.9) * 0.6 + noise((h, w), seed + 603, 2.2) * 0.4
    rgb *= (1 + gr * 0.022 * k['grain'] * (fill * (1 - lit * 0.7)))[..., None]

    return np.concatenate([np.clip(rgb, 0, 1), al[..., None]], -1)

def process(src_dir, dst_dir, stem, race, hull=False):
    p = lambda sfx, d=src_dir: os.path.join(d, f'{stem}{sfx}@2x.png')
    if not os.path.exists(p('')): return False
    os.makedirs(dst_dir, exist_ok=True)
    img = load(p(''))
    emit = load(p('_emit')) if os.path.exists(p('_emit')) else None
    if emit is not None and emit.shape != img.shape: emit = None
    seed = zlib.crc32(stem.encode())
    k = RACE.get(race, RACE[''])
    field = None if hull else warp_field(img.shape[:2], seed, k['wob'])   # gövde ızgaraya oturur: titreme yok
    save(p('', dst_dir), warp(paint(img, emit, seed, race, hull), field))
    if os.path.exists(p('_dmg')):
        d = load(p('_dmg'))
        if d.shape == img.shape:
            save(p('_dmg', dst_dir), warp(paint(d, emit, seed, race, hull), field))
    if field is not None:
        for sfx in ('_n', '_emit'):
            if os.path.exists(p(sfx)):
                x = load(p(sfx))
                if x.shape == img.shape: save(p(sfx, dst_dir), warp(x, field))
    return True

def main():
    if len(sys.argv) < 3:
        print(__doc__); return 1
    src, dst = sys.argv[1], sys.argv[2]
    flt = sys.argv[3].split(',') if len(sys.argv) > 3 else []
    n = 0
    for base, _, files in os.walk(src):
        rel = os.path.relpath(base, src)
        parts = rel.split(os.sep)
        if parts[0] not in ('parts', 'hulls', 'variants'): continue
        race = parts[1] if parts[0] == 'variants' and len(parts) > 1 else ''
        for fn in sorted(files):
            if not fn.endswith('@2x.png') or fn.endswith(('_n@2x.png', '_emit@2x.png', '_dmg@2x.png')): continue
            stem = fn[:-len('@2x.png')]
            if flt and not any(f in os.path.join(rel, stem) for f in flt): continue
            if process(base, os.path.join(dst, rel), stem, race, hull='hulls' in parts): n += 1
    print('boyandı:', n)
    return 0

if __name__ == '__main__':
    sys.exit(main())
