"""Gezegen dokuları 2. tur: gaz devi ve buz gezegeni yeniden (planetlib üstüne).
Kullanım: python planetlib2.py <çıktı_klasörü> [gas_0 gas_1 gas_2 ice_0 ice_1 ice_2 moon_1]   ortam: W=2048 SMP=8
Gaz: elle kurulmuş kuşak tablosu + çok kademeli, jetlerle makaslanan domain warp + hücre başına girdap (kuşak kenarı kıvrımları),
     büyük fırtına + oval zincirleri, kaotik kutup siklonları (Satürn'de kutup altıgeni).
Buz: gürültüyle bükülmüş Voronoi kenarı + ridged eş-eğri ağları (düzensiz, kesintili, çift sırtlı linea), kaos arazisi,
     hücre yönlü oluk demetleri, ışınlı kraterler, kutup kırağısı."""
import sys, os, math, time, random
import numpy as np
import planetlib as L
from planetlib import (N, f, vm, xyz, sep, noise, vor, ss, lin, ramp, mix, rot, clamp01, absf, ridge, warp, unit, sph, craters)


def nvec(p, scale, detail=2.0, rough=0.5, w=0.0):
    return noise(p, scale, detail, rough, w=w)[1] - 0.5


def vortices(pw, p, scale, R, amt, w, gate=0.5, sq=(1.0, 1.0, 1.0)):
    """Voronoi hücresi başına bir girdap: koordinatı hücre merkezi ekseninde büker. gate: hücrelerin ne kadarı etkin."""
    off = (w * 0.7, w * 0.31, -w * 0.53)
    d, col, pos = vor(p * sq + off, scale, 1.0)
    cr, cg, cb = sep(col)
    dw = d / scale
    on = ss(1.0 - gate - 0.02, 1.0 - gate + 0.02, cb)
    ang = ss(R, 0.0, dw) ** 2.0 * (cr - 0.5) * (2.0 * amt) * on
    ax = (pos - off) / sq
    return rot(pw, vm('NORMALIZE', ax), ang), ss(R * 0.8, 0.0, dw) * on, cg


def gas2(p, rng, v):
    w = rng.uniform(0, 50)
    _, y0, _ = sep(p)
    ay0 = absf(y0)
    A = [1.3, 0.62, 0.75][v]
    calm = 0.55 + 0.9 * ss(0.3, 0.7, noise(p * (1.0, 2.5, 1.0), 1.3, 2.0, w=w + 70)[0])      # sakin ve çalkantılı bölgeler
    Y = (0.0, 1.0, 0.0)

    def jet(k, ph): return f('SINE', y0 * k + ph)
    # 1) büyük menderesler (boylam boyunca uzun)
    pw = p + nvec(p * (1.5, 4.6, 1.5), 1.0, 2.0, 0.5, w) * (0.07 * A, 0.055 * A, 0.07 * A)
    pw = rot(pw, Y, jet(8.0, 1.0 + w) * 0.3)                                            # zonal jet makası
    # 2) yinelemeli akış kıvrımı: her adımda jet makası + warp (mermer/girdap dokusu, kuşak kenarları kıvrılır)
    for k, (sx, sy, fr, amp, jk, ja) in enumerate([(2.4, 5.5, 1.3, 0.12, 15.0, 0.16), (2.0, 3.6, 2.9, 0.07, 27.0, 0.08), (1.5, 2.4, 6.2, 0.036, 41.0, 0.04), (1.0, 1.6, 13.0, 0.016, 0.0, 0.0)]):
        pw = pw + nvec(pw * (sx, sy, sx), fr, 3.0, 0.55, w + 3 + 4 * k) * calm * (amp * A)
        if ja: pw = rot(pw, Y, jet(jk, 2.0 + w + k) * ja)
    # 3) seyrek sarmal girdaplar (kuşak kenarlarında kıvrım)
    pw, _, _ = vortices(pw, p, 2.7, 0.115, 2.8 * A + 0.6, w + 1, gate=0.3, sq=(1.0, 1.7, 1.0))
    pw, _, _ = vortices(pw, p, 5.6, 0.055, 3.2 * A + 0.7, w + 2, gate=0.3, sq=(1.0, 1.5, 1.0))
    pw = pw + nvec(pw, 24.0, 2.0, 0.6, w + 11) * (0.01 * A + 0.003)
    # büyük fırtına + ovaller (merkez ekseni etrafında sarmal)
    storms = []
    sgn = -1 if rng.random() < 0.7 else 1
    lon0 = rng.uniform(0, 6.28)
    if v == 0:
        storms.append((sph(math.radians(-21 * (1 if sgn < 0 else -1)), lon0), 0.27, 4.2, 0, 1.9))
        for k in range(7):                                                               # beyaz oval zinciri (inci dizisi)
            storms.append((sph(math.radians(-37 + rng.uniform(-1.5, 1.5)), lon0 + 0.9 + k * 0.62 + rng.uniform(-0.1, 0.1)), rng.uniform(0.045, 0.07), 4.0, 1, 1.3))
        for k in range(6):
            storms.append((sph(math.radians(rng.choice((14, 17, 31, -29, 44, -50)) + rng.uniform(-2, 2)), rng.uniform(0, 6.28)), rng.uniform(0.05, 0.1), rng.uniform(3, 5) * rng.choice((-1, 1)), rng.choice((1, 2, 2)), 1.6))
    elif v == 1:
        storms.append((sph(math.radians(38 * sgn), lon0), 0.13, 5.0, 1, 2.3))            # büyük beyaz fırtına
        for k in range(5):
            storms.append((sph(math.radians(rng.uniform(-60, 60)), rng.uniform(0, 6.28)), rng.uniform(0.04, 0.075), rng.uniform(3, 5), rng.choice((1, 2)), 1.8))
    else:
        storms.append((sph(math.radians(-24), lon0), 0.2, 4.5, 2, 1.7))                  # büyük koyu leke
        storms.append((sph(math.radians(-52), lon0 + 1.9), 0.09, 4.0, 2, 1.5))
        for k in range(3):
            storms.append((sph(math.radians(rng.uniform(-65, 65)), rng.uniform(0, 6.28)), rng.uniform(0.03, 0.05), rng.uniform(3, 5), 1, 2.4))
    for c, R, amt, _, el in storms:
        d = vm('LENGTH', (pw - c) * (1.0, el, 1.0))
        pw = rot(pw, c, ss(R * 1.5, 0.0, d) ** 2.0 * amt)
    _, y, _ = sep(pw)
    t = y * 0.5 + 0.5
    tabs = [
        # Jüpiter: gri-mavi kutuplar, kalın pas rengi NEB/SEB, parlak ekvator kuşağı
        [(0.0, '#4c5563'), (0.075, '#5f6670'), (0.11, '#9a8f80'), (0.145, '#d8ccb6'), (0.175, '#a8785a'), (0.2, '#8d6046'), (0.225, '#e3d8c2'),
         (0.27, '#eadfc9'), (0.292, '#7d4f38'), (0.318, '#9c6a4a'), (0.336, '#efe6d3'), (0.385, '#e9dcc3'), (0.4, '#7a442c'), (0.43, '#a8663f'),
         (0.452, '#c08a60'), (0.47, '#74402a'), (0.486, '#f2ead8'), (0.515, '#e6d6b8'), (0.54, '#efe4cc'), (0.553, '#6c3a26'), (0.585, '#9a5632'),
         (0.61, '#b0704a'), (0.628, '#f0e6d0'), (0.675, '#e2d4b8'), (0.69, '#8f5c3e'), (0.715, '#a87858'), (0.75, '#d8ccb4'),
         (0.79, '#94765e'), (0.825, '#c4b8a4'), (0.87, '#8a8884'), (0.93, '#5d6672'), (1.0, '#48515f')],
        # Satürn: soluk altın/bal, yumuşak ama katmanlı
        [(0.0, '#6f6a52'), (0.07, '#8d8460'), (0.12, '#b79f66'), (0.18, '#d9c48c'), (0.215, '#b9995c'), (0.25, '#e4d29e'), (0.31, '#cdb072'),
         (0.345, '#a88748'), (0.375, '#e9d9a8'), (0.43, '#dcc68c'), (0.455, '#b08e50'), (0.475, '#f0e2b6'), (0.53, '#f3e8c2'), (0.552, '#c2a060'),
         (0.6, '#e6d39c'), (0.64, '#b59356'), (0.67, '#e2cf9a'), (0.72, '#c9ae72'), (0.76, '#a98a50'), (0.8, '#cfba84'), (0.86, '#a39664'),
         (0.92, '#7f7a58'), (1.0, '#5f6452')],
        # buz devi: derin mavi → gök mavisi ince kuşaklar
        [(0.0, '#16307a'), (0.1, '#1d3f95'), (0.18, '#3b74cc'), (0.24, '#2a58b0'), (0.3, '#4f90e0'), (0.36, '#2d62bc'), (0.42, '#3f80d6'),
         (0.47, '#63a6ec'), (0.53, '#4a8ee0'), (0.58, '#2c5fb8'), (0.64, '#5a9ce8'), (0.7, '#3068c0'), (0.77, '#4684d8'), (0.84, '#2850a6'),
         (0.92, '#1c3c8e'), (1.0, '#142c72')],
    ][v]
    col = ramp(t, tabs)
    b2 = noise(xyz(0.0, y, 0.0), 34.0, 2.0, 0.5, w=w + 31)[0]
    col = col * (0.9 + 0.2 * b2)                                                         # ince ikincil şeritler
    # kuşak içi lifler (akışı izler) ve çalkantı dokusu
    fil = noise(pw * (4.0, 26.0, 4.0), 1.0, 4.0, 0.6, w=w + 2)[0]
    fil2 = noise(pw * (11.0, 95.0, 11.0), 1.0, 3.0, 0.6, w=w + 3)[0]
    edd = noise(pw, 13.0, 4.0, 0.65, w=w + 4)[0]
    tex = [1.0, 0.6, 0.7][v]
    col = col * (1.0 + tex * (0.42 * (fil - 0.5) + 0.16 * (fil2 - 0.5) + 0.34 * (edd - 0.5)))
    # koyu kuşaklarda açık/koyu türbülans lekeleri
    lum = vm('DOT_PRODUCT', col, (0.3, 0.5, 0.2))
    belt = ss(0.42, 0.18, lum)
    blot = noise(pw * (2.0, 5.0, 2.0), 3.2, 4.0, 0.62, w=w + 41)[0]
    lite = ['#f4eee0', '#f6ecc8', '#eef4ff'][v]
    col = mix(col, lite, belt * ss(0.6, 0.78, blot) * [0.5, 0.3, 0.25][v])
    col = col * (1.0 - belt * ss(0.42, 0.25, blot) * 0.25)
    if v == 0:
        # ekvator kuşağı kenarından sarkan mavi-gri festonlar (eğik tüyler)
        fest = ss(0.56, 0.74, noise(rot(pw, Y, y * 5.0) * (3.0, 9.0, 3.0), 1.0, 3.0, w=w + 9)[0]) * ss(0.11, 0.045, absf(y - 0.055))
        col = mix(col, '#4f5c78', fest * 0.6)
    acc = ['#b8482a', '#e9dcae', '#0f1c50'][v]
    for c, R, amt, kind, el in storms:
        d = vm('LENGTH', (p + nvec(p * (1.5, 4.6, 1.5), 1.0, 2.0, 0.5, w) * (0.03 * A) - c) * (1.0, el, 1.0)) / R
        sw = noise(pw * (8.0, 16.0, 8.0), 1.0, 3.0, 0.6, w=w + 6)[0]
        if kind == 0:                                                                    # büyük kırmızı leke
            core = mix(acc, mix('#d98a5a', lite, 0.25), ss(0.3, 0.75, sw))
            col = mix(col, lite, ss(1.35, 1.0, d) * ss(0.82, 0.98, d) * 0.75)
            col = mix(col, core * (1.0 - 0.3 * ss(0.45, 0.92, d)), ss(0.94, 0.8, d))
            col = mix(col, '#8f2f1c', ss(0.3, 0.0, d) * 0.45)
        elif kind == 1:
            col = mix(col, lite, ss(1.05, 0.25, d) * (0.45 + 0.5 * sw))
            col = col * (1.0 - ss(1.5, 1.05, d) * ss(0.85, 1.1, d) * 0.18)                 # koyu yakalık
        else:
            dk = mix(acc, (0.06, 0.05, 0.05), 0.4) if v != 2 else acc
            col = mix(col, dk, ss(1.05, 0.3, d) * (0.8 if v == 2 else 0.55))
            if v == 2:                                                                   # lekeye eşlik eden parlak metan bulutları
                comp = ss(0.55, 0.75, noise(pw * (4.0, 30.0, 4.0), 1.0, 3.0, w=w + 13)[0]) * ss(1.7, 1.15, d) * ss(0.95, 1.1, d)
                col = mix(col, '#f4f8ff', comp * 0.9)
    if v == 2:
        cir = ss(0.63, 0.8, noise(pw * (2.5, 26.0, 2.5), 1.0, 4.0, 0.6, w=w + 12)[0])
        latm = ss(0.5, 0.62, noise(xyz(0.0, y, 0.0), 5.0, 1.0, w=w + 14)[0])              # yalnız bazı enlemlerde
        col = mix(col, '#f2f6ff', cir * latm * ss(0.75, 0.4, absf(y)) * 0.75)
    # kutup: kuşaklar dağılır, kaotik siklon alanı
    pedge = [0.8, 0.86, 0.84][v]
    pol = ss(pedge - 0.07, pedge + 0.07, ay0 + (noise(p, 5.0, 3.0, w=w + 50)[0] - 0.5) * 0.07)
    pp, cyc, cg = vortices(p, p, 4.5, 0.07, 3.0, w + 5, gate=1.0)
    pp, _, _ = vortices(pp, p, 9.5, 0.033, 2.6, w + 6, gate=0.7)
    pn = noise(pp + nvec(pp, 4.0, 3.0, 0.6, w + 52) * 0.12, 7.0, 5.0, 0.62, w=w + 53)[0]
    pfil = noise(pp, 26.0, 3.0, 0.6, w=w + 54)[0]
    prm = [[(0.0, '#2f3a50'), (0.35, '#4c5a74'), (0.5, '#7d8798'), (0.62, '#a9a595'), (0.8, '#c9c2b0'), (1.0, '#e8e2d2')],
           [(0.0, '#4f553e'), (0.4, '#7c7a52'), (0.6, '#a59a66'), (0.8, '#c9b982'), (1.0, '#e6d8a6')],
           [(0.0, '#0f2262'), (0.4, '#1b3a8c'), (0.65, '#2f62b8'), (0.85, '#4f8cd8'), (1.0, '#9cc4f0')]][v]
    polc = ramp(clamp01(lin(0.3, 0.72, pn) + (cyc - 0.3) * 0.25 * (cg - 0.3)), prm) * (0.85 + 0.3 * pfil)
    col = mix(col, polc, pol * [0.92, 0.6, 0.6][v])
    if v == 1:                                                                           # Satürn kutup altıgeni (kuzey)
        px, py, pz = sep(p)
        lon = f('ARCTAN2', px, pz)
        a = f('FRACT', lon / (math.pi / 3.0) + 0.5) * (math.pi / 3.0) - math.pi / 6.0
        hr = f('SQRT', px * px + pz * pz) * f('COSINE', a) + (noise(p, 9.0, 2.0, w=w)[0] - 0.5) * 0.012
        north = ss(0.8, 0.9, py)
        col = mix(col, '#6a6e4e', ss(0.02, 0.008, absf(hr - 0.27)) * north * 0.8)
        col = mix(col, '#4d573f', ss(0.25, 0.2, hr) * north * 0.55)
        col = mix(col, '#2f3a30', ss(0.05, 0.02, hr) * north * 0.8)                       # kutup gözü
    h = (fil - 0.5) * 0.003 + (edd - 0.5) * 0.004 + (lum - 0.5) * 0.002
    return col, h, None, None


def linea(e, wd):
    """Çift sırt profili: koyu bant + ortada açık çizgi. e = çizgiye uzaklık. Döner: (renk maskesi, yükseklik)."""
    band = ss(wd * 2.4, wd, e)
    mid = ss(wd * 0.75, wd * 0.15, e)
    return band - mid * 0.6, ss(wd * 2.6, wd * 1.2, e) * ss(wd * 0.3, wd * 0.9, e) - mid * 0.7


def ice2(p, rng, v):
    w = rng.uniform(0, 50)
    pw = warp(p, 1.5, 0.5, w)
    m, _ = noise(pw, 1.5, 6.0, 0.55, w=w)
    _, y, _ = sep(p)
    ay = absf(y)
    #        parlak ova, mavimsi/gri ova, kirli eski bölge, çizgi rengi, derin çatlak
    pal = [('#e2ddd0', '#b4c1cc', '#9a7a62', '#6e4634', '#3d4f72'),       # Europa
           ('#eef3f6', '#bcd3e4', '#a9b8c4', '#4f7fb0', '#2b5a94'),       # Enceladus
           ('#c9c2b6', '#a59c92', '#5f554e', '#d8d2c6', '#3a3640')][v]    # Ganymede
    mott = noise(p, 16.0, 4.0, 0.7, w=w)[0]
    fine = noise(p, 44.0, 3.0, 0.65, w=w + 1)[0]
    old = ss(0.44, 0.6, noise(warp(warp(p, 0.9, 0.6, w + 4), 3.0, 0.2, w + 5), [1.15, 0.9, 1.3][v], 5.0, 0.6, w=w + 21)[0])
    col = mix(pal[1], pal[0], ss(0.35, 0.62, m))
    col = mix(col, pal[2], old * ([0.55, 0.35, 0.92][v]) * (0.55 + 0.45 * mott) if v != 2 else old * 0.92)
    h = m * 0.018
    # kaos arazisi: kırılmış buz blokları, kızıl-kahve dolgu
    chaos = ss(0.57, 0.66, noise(warp(p, 2.6, 0.5, w + 4), 2.4, 5.0, 0.62, w=w + 31)[0]) * [1.0, 0.35, 0.5][v]
    bd, bc, _ = vor(warp(p, 14.0, 0.03, w), 34.0, 1.0)
    be = vor(warp(p, 14.0, 0.03, w), 34.0, 1.0, 'DISTANCE_TO_EDGE')
    br, _, _ = sep(bc)
    blocks = ss(0.03, 0.12, be) * (0.4 + 0.6 * br)
    col = mix(col, mix(pal[3], pal[0], blocks * 0.85), chaos * 0.8)
    h = h + chaos * (blocks - 0.5) * 0.004
    # --- linea ağları: bükülmüş Voronoi kenarları (üç ölçek), değişken genişlik, kesintili ---
    lmask = 0.0
    wvar = 0.45 + 1.4 * noise(p, 2.8, 3.0, 0.6, w=w + 60)[0]
    nets = [[(1.25, 0.013, 0.95, 0.44), (2.6, 0.012, 0.8, 0.47), (5.5, 0.014, 0.6, 0.5)],
            [(1.6, 0.009, 0.7, 0.46), (3.6, 0.010, 0.55, 0.5)],
            [(1.1, 0.03, 0.0, 0.4), (3.0, 0.012, 0.35, 0.5)]][v]
    for i, (sc, wd, a, thr) in enumerate(nets):
        q = warp(warp(p, 0.8 * sc, 0.55 / sc, w + 10 + i), 2.9 * sc, 0.2 / sc, w + 20 + i)
        q = warp(q, 9.0 * sc, 0.05 / sc, w + 30 + i)
        e = vor(q + (w * (i + 1), 0.0, w), sc, 1.0, 'DISTANCE_TO_EDGE')
        seg = ss(thr, thr + 0.1, noise(warp(p, 2.0, 0.4, w + i), 1.5 + i * 0.9, 3.0, 0.55, w=w + 17 * (i + 1))[0])    # ağın yalnız bir kısmı görünür
        lm, lh = linea(e, wd * wvar)
        if a > 0:
            lmask = f('MAXIMUM', lmask, lm * seg * a) if (i or v == 2) else lm * seg * a
            h = h + lh * seg * a * 0.0018
        if i == 0: e0 = e
    # --- dolaşan ince çizgiler: ridged eş-eğriler (dallanır, birleşir) ---
    for i, (sc, wd, a) in enumerate([[(2.1, 0.009, 0.6), (4.6, 0.008, 0.45), (9.0, 0.009, 0.3)], [(3.0, 0.007, 0.5), (6.5, 0.007, 0.35)], [(2.4, 0.007, 0.25)]][v]):
        q = warp(warp(p, 1.1, 0.5, w + 40 + i), 4.5, 0.1, w + 45 + i)
        n = noise(q, sc, 1.6, 0.4, w=w + 80 + 13 * i)[0]
        seg = ss(0.46, 0.58, noise(p, 2.3, 2.0, w=w + 90 + 7 * i)[0])
        lm, lh = linea(ridge(n) * 0.5, wd * wvar)
        lmask = f('MAXIMUM', lmask, lm * seg * a)
        h = h + lh * seg * a * 0.0015
    lmask = clamp01(lmask)
    pfade = 1.0 - 0.6 * ss(0.72, 0.9, ay)
    if v == 2:
        # Ganymede: açık renkli oluklu arazi şeritleri (büyük hücre kenarları boyunca), hücre başına yönlü oluk demeti
        lane = ss(0.075, 0.04, e0 + (noise(p, 6.0, 3.0, w=w + 71)[0] - 0.5) * 0.06)
        gd, gc, _ = vor(warp(p, 1.2, 0.3, w + 72), 2.2, 1.0)
        gdir = vm('NORMALIZE', gc - (0.5, 0.5, 0.5))
        gq = warp(p, 2.0, 0.12, w + 73)
        gr = f('SINE', vm('DOT_PRODUCT', gq, gdir) * 170.0 + noise(gq, 5.0, 2.0, w=w + 74)[0] * 9.0)
        col = mix(col, pal[3] * (0.9 + 0.08 * gr), lane * 0.85)
        h = h + lane * gr * 0.0007
        col = mix(col, mix(pal[2], '#000000', 0.2), lmask * 0.5 * (1.0 - lane))
    else:
        col = mix(col, pal[3], lmask * pfade * (0.85 if v == 0 else 0.6))
        # yer yer aynı yöne uzanan ince oluk demetleri (hücre başına yön)
        gd, gc, _ = vor(warp(p, 1.5, 0.4, w + 72), 3.1, 1.0)
        gdir = vm('NORMALIZE', gc - (0.5, 0.5, 0.5))
        gq = warp(warp(p, 2.0, 0.2, w + 73), 7.0, 0.04, w + 75)
        gr = ss(0.55, 0.95, f('SINE', vm('DOT_PRODUCT', gq, gdir) * 95.0 + noise(gq, 4.0, 2.0, w=w + 74)[0] * 12.0))
        gm = ss(0.56, 0.68, noise(warp(p, 1.4, 0.5, w + 76), 2.0, 3.0, w=w + 77)[0])
        col = mix(col, pal[3], gr * gm * (0.4 if v == 0 else 0.22) * pfade)
        h = h + gr * gm * 0.0012
    # derin taze çatlaklar (mavi)
    dq = warp(warp(p, 1.2, 0.6, w + 7), 5.0, 0.08, w + 8)
    deep = ss(0.012, 0.0, ridge(noise(dq, 2.3, 3.0, 0.5, w=w + 80)[0])) * ss(0.5, 0.6, noise(p, 1.9, 2.0, w=w + 81)[0])
    if v == 1:
        # Enceladus kaplan çizgileri: güney kutbunda dört paralel, hafif dalgalı mavi yarık
        px, _, pz = sep(warp(p, 3.0, 0.08, w + 82))
        tg = ss(0.035, 0.012, absf(f('SINE', px * 13.0 + pz * 2.0))) * ss(-0.82, -0.9, y) * ss(0.36, 0.3, absf(pz))
        deep = f('MAXIMUM', deep, tg)
        col = mix(col, '#d9ecf8', ss(-0.7, -0.88, y) * 0.5)
    col = mix(col, pal[4], deep * 0.75)
    h = h - deep * 0.006
    # kraterler: az, büyükleri ışınlı
    bright = 0.0
    dens = [[0.1, 0.16, 0.25], [0.25, 0.4, 0.5], [0.5, 0.7, 0.85]][v]
    for i, sc in enumerate([3.6, 9.5, 26.0]):
        ch, ej, x, fresh, pos = craters(p, sc, w + i * 3.3, density=dens[i])
        cm = (ss(0.2, -0.3, y) * 0.85 + 0.15) if v == 1 else (0.35 + 0.65 * old if v == 2 else 1.0)     # Enceladus: kuzey kraterli
        h = h + ch * 0.7 * cm
        bright = bright + ej * ss(0.5, 0.9, fresh) * 0.35 * cm
        col = col * (1.0 - ss(1.0, 0.55, x) * 0.1 * cm)
        if i == 0:
            dirn = vm('NORMALIZE', p - pos)
            st = noise(dirn, 7.0, 1.0, 0.7, w=w + i)[0]
            rays = ss(0.56, 0.8, st) * ss(9.0, 1.2, x) * ss(0.7, 0.95, fresh) * ss(0.9, 1.3, x)
            bright = bright + rays * 0.9 * cm
    col = mix(col, '#f6f7f5', clamp01(bright) * 0.6)
    # kutup: kırağı + pürüzlü tepecik dokusu
    polar = ss(0.68, 0.93, ay + (mott - 0.5) * 0.18)
    hum = noise(p, 70.0, 3.0, 0.7, w=w + 95)[0]
    col = mix(col, mix('#eef3f7', '#cfdbe6', ss(0.35, 0.7, hum)), polar * [0.62, 0.5, 0.5][v])
    h = h + polar * (hum - 0.5) * 0.0015
    col = col * (0.88 + 0.24 * fine)
    return col, h, None, clamp01(1.0 - chaos * 0.7 - old * [0.3, 0.1, 0.6][v])          # maske: parlak buz (parlama)


def moon2(p, rng, v): return ice2(p, rng, 0)


def build(outdir, typ, v, W, prefix='planet'):
    from PIL import Image
    t0 = time.time()
    ob, p, em, img = L.setup(W)
    rng = random.Random(sum(map(ord, typ)) * 131 + v * 977 + 5)
    fn = {'gas': gas2, 'ice': ice2}.get(typ, moon2)
    col, h, emit, mask = fn(p, rng, v)
    A = L.bake(em, img, col)
    H = L.bake(em, img, h)[:, :, 0]
    M = L.bake(em, img, mask)[:, :, 0] if mask is not None else np.zeros_like(H)
    name = f'{prefix}_{typ}_{v}' if prefix == 'planet' else f'{prefix}_{v}'
    Image.fromarray((L.srgb(A) * 255 + 0.5).astype(np.uint8)).save(f'{outdir}/{name}.jpg', quality=92, subsampling=0)
    nx, ny = L.normal_from_height(H, 13.0 * L.HSCALE.get(typ, 1.2))
    nimg = np.stack([nx * 0.5 + 0.5, ny * 0.5 + 0.5, np.clip(M, 0, 1)], -1)
    Image.fromarray((nimg * 255 + 0.5).astype(np.uint8)).resize((W // 2, W // 4), Image.LANCZOS).save(f'{outdir}/{name}_n.png', optimize=True)
    print(f'{name}: {time.time() - t0:.0f} sn, {len(L.NT.nodes)} düğüm', flush=True)


if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    W = int(os.environ.get('W', 2048))
    want = sys.argv[2:] or ['gas_0', 'gas_1', 'gas_2', 'ice_0', 'ice_1', 'ice_2']
    for wn in want:
        t, _, v = wn.rpartition('_')
        if t == 'moon': build(out, 'moon', int(v), W // 2, prefix='moon')
        else: build(out, t, int(v), W)
