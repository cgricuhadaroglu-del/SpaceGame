"""Gövde modelleri, 3. tasarım turu: yalnız Kül ve Orun.

Kül: soğumuş lav/obsidyen kabuk. Voronoi levhalar (değişken boy, kırık kenar), ana damarlara yaklaştıkça genişleyen
kor çatlaklar, sınıfa göre bıçak / kor ambarı / yarık / dağ sırtı / krater.
Orun: koyu zar taban üstünde sınıfa özgü canlı formu (damla, ok yaprak, tohum kesesi, çene, mızrak, vatoz, açık kabuk,
kaplumbağa sırtı, zırhlı dev, çiçek, mercan) + dallanan biyolüminesan damar.
"""
import math
import random

import lib2
import partlib
from lib2 import glow_mat, hs_mat, inside, rot2, tapered
from partlib import M, P, STYLES
from hulllib import chaikin, clamp, outline, resample, scale_poly, seed_of, simplify, span_x, span_y, layouts  # noqa: F401
from hulllib2 import CLS, GLOW, WAR, area, centroid, clip, ellipse, kul_mats, mats2


# ================================================================== ortak geometri

def voronoi(poly, seeds, ax=1.0):
    Pp = [(x / ax, y) for x, y in poly]
    S = [(x / ax, y) for x, y in seeds]
    cells = []
    for i, (sx, sy) in enumerate(S):
        c = Pp
        for j, (tx, ty) in enumerate(S):
            if i == j:
                continue
            c = clip(c, (sx + tx) / 2, (sy + ty) / 2, sx - tx, sy - ty)
            if len(c) < 3:
                break
        cells.append([(x * ax, y) for x, y in c] if len(c) >= 3 else None)
    return cells


def darts(poly, rng, d0, ax=1.0, dfun=None, tries=5000, fixed=()):
    xs, ys = [p[0] for p in poly], [p[1] for p in poly]
    pts = [(x, y, d0) for x, y in fixed]
    for _ in range(tries):
        x, y = rng.uniform(min(xs), max(xs)), rng.uniform(min(ys), max(ys))
        if not inside(poly, x, y):
            continue
        d = d0 * (dfun(x, y) if dfun else 1.0) * rng.uniform(0.6, 1.45)
        if all(math.hypot((x - px) / ax, y - py) >= (d + pd) / 2 for px, py, pd in pts):
            pts.append((x, y, d))
    return [(x, y) for x, y, _ in pts]


def rough(p, rng, amp, seg, gfun=None):
    """Kenarları böl, noktaları yalnız İÇE doğru rastgele çek (dışarı taşmaz; aralar değişken genişlikte çatlak olur)."""
    if area(p) < 0:
        p = p[::-1]
    cx, cy = centroid(p)
    out = []
    for x, y in resample(p, seg):
        g = (gfun(x, y) if gfun else amp) * rng.uniform(0.45, 1.6)
        dx, dy = cx - x, cy - y
        L = math.hypot(dx, dy) or 1.0
        k = min(0.42, g / L)
        out.append((x + dx * k, y + dy * k))
    return out


def dist_pl(x, y, lines):
    best = 1e9
    for ln in lines:
        for i in range(len(ln) - 1):
            ax_, ay_ = ln[i]
            bx, by = ln[i + 1]
            dx, dy = bx - ax_, by - ay_
            t = clamp(((x - ax_) * dx + (y - ay_) * dy) / (dx * dx + dy * dy + 1e-9), 0, 1)
            best = min(best, math.hypot(x - ax_ - dx * t, y - ay_ - dy * t))
    return best


def wander(rng, x0, y0, x1, y1, n, amp):
    pts = []
    for i in range(n + 1):
        t = i / n
        k = math.sin(math.pi * t) if 0 < i < n else 0.0
        nx, ny = -(y1 - y0), (x1 - x0)
        L = math.hypot(nx, ny) or 1.0
        o = rng.uniform(-amp, amp) * k
        pts.append((x0 + (x1 - x0) * t + nx / L * o, y0 + (y1 - y0) * t + ny / L * o))
    return pts


def sc(p, k, kx=None):
    cx, cy = centroid(p)
    kx = k if kx is None else kx
    return [(cx + (x - cx) * kx, cy + (y - cy) * k) for x, y in p]


# ================================================================== KÜL

KUL_KIND = {'scout': 'blade', 'interceptor': 'blade', 'drone': 'blade', 'freighter': 'hold', 'hauler': 'hold', 'miner': 'hold',
            'corvette': 'twin', 'frigate': 'twin', 'destroyer': 'twin', 'cruiser': 'twin', 'carrier': 'rift',
            'battleship': 'ridge', 'dreadnought': 'ridge', 'nest': 'crater', 'tower': 'crater'}


def kul3(kit, w, h, layout, rng, cls):
    kul_mats(kit)
    kit.m['ember'] = M('kul_ember3b', lambda: glow_mat('kul_ember3b', '#ff3f8a', 1.0, '#5a1030'))
    kit.m['white_hot'] = M('kul_whot3b', lambda: glow_mat('kul_whot3b', '#ffb0d0', 1.9, '#7a2040'))
    kit.m['core'] = M('kul_core3b', lambda: glow_mat('kul_core3b', '#e02a6c', 0.55, '#3a0c20'))
    from models2 import ash_mat
    kit.m['shell'] = M('kul3_shell', lambda: ash_mat('kul3_shell', '#3e373d', '#8a7e86', crack=0.16, crack_scale=1.3))
    kit.m['shell2'] = M('kul3_shell2', lambda: ash_mat('kul3_shell2', '#574d55', '#a89aa4', crack=0))
    kit.m['shell3'] = M('kul3_shell3', lambda: ash_mat('kul3_shell3', '#2a242a', '#6a5f68', crack=0.18, crack_scale=1.0))
    kit.m['shell4'] = M('kul3_shell4', lambda: ash_mat('kul3_shell4', '#463a44', '#96848e', crack=0))
    kind = cls['kind']
    form = KUL_KIND.get(kind, 'twin')
    u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    hull = outline(layout)
    if area(hull) < 0:
        hull = hull[::-1]
    zb = 0.12
    X0, X1 = span_x(hull, 0.0)
    Lx = X1 - X0
    H2 = h / 2
    # pürüzlü kırık dış çizgi (yalnız içe, küçük)
    poly = rough(hull, rng, clamp(0.07 * u, 0.05, 0.13), clamp(0.55 * u, 0.4, 1.1))
    kit.mb('under', min(0.05 * u, 0.09), 2).prism(poly, 0.0, zb * 0.6)
    kit.mb('core', 0.0).prism(sc(poly, 0.975, 0.985), zb * 0.6, zb)

    # --- sınıf planı: ana damarlar (kalın çatlak), boşluklar (kor çukuru), levha yönü
    veins, voids, ax = [], [], 1.0
    target = clamp(int(w * h / 4.6) + 6, 9, 110)
    if form == 'blade':
        ax = 2.0
        for s in (-1, 1):
            veins.append(wander(rng, X0 + 0.1 * Lx, s * 0.2 * h, X1 - 0.25 * Lx, s * 0.1 * h, 5, 0.05 * h))
    elif form == 'twin':
        ax = 1.6
        veins.append(wander(rng, X0 + 0.05 * Lx, 0, X1 - 0.18 * Lx, 0, 7, 0.07 * h))
        for s in (-1, 1):                                       # dallar: merkez yarıktan kenara
            for k in range(clamp(int(Lx / (3.2 * u)), 1, 5)):
                bx = X0 + Lx * rng.uniform(0.15, 0.75)
                veins.append(wander(rng, bx, 0, bx - rng.uniform(0.3, 1.2) * u, s * H2 * 0.95, 3, 0.1 * h))
    elif form == 'hold':
        if kind == 'freighter':
            voids = [(X0 + Lx * t, 0, Lx * 0.105, h * 0.25) for t in (0.24, 0.5, 0.76)]
        elif kind == 'hauler':
            voids = [(X0 + Lx * t, s * h * 0.2, Lx * 0.13, h * 0.12) for t in (0.33, 0.68) for s in (-1, 1)]
        else:
            voids = [(X1 - Lx * 0.25, 0, Lx * 0.15, h * 0.24), (X0 + Lx * 0.32, h * 0.2, Lx * 0.1, h * 0.1), (X0 + Lx * 0.32, -h * 0.2, Lx * 0.1, h * 0.1)]
        for i in range(len(voids) - 1):
            veins.append(wander(rng, voids[i][0], voids[i][1], voids[i + 1][0], voids[i + 1][1], 3, 0.06 * h))
    elif form == 'rift':
        ax = 1.4
        voids = [(X0 + Lx * 0.47, 0, Lx * 0.31, h * 0.17)]
        for s in (-1, 1):
            for t in (0.2, 0.5, 0.78):
                veins.append(wander(rng, X0 + Lx * t, s * h * 0.17, X0 + Lx * (t - 0.06), s * H2 * 0.95, 3, 0.05 * h))
    elif form == 'ridge':
        ax = 1.5
        ne = 3 if kind == 'dreadnought' else 2
        eyes = [(X0 + Lx * (0.2 + 0.56 * (i + 0.5) / ne), s * h * 0.3) for i in range(ne) for s in (-1, 1)]
        for ex, ey in eyes:
            voids.append((ex, ey, 0.085 * h, 0.085 * h))
            veins.append(wander(rng, ex, ey, ex - rng.uniform(0.2, 1.0) * u, math.copysign(H2 * 0.96, ey), 3, 0.04 * h))
            veins.append(wander(rng, ex, ey, ex + rng.uniform(0.6, 1.6) * u, ey * 0.42, 3, 0.04 * h))
    else:                                                       # krater
        R = 0.19 * min(w, h)
        voids = [(0, 0, R, R)]
        k = 5 if kind == 'tower' else 7
        a0 = rng.uniform(0, 6.28)
        for i in range(k):
            a = a0 + 2 * math.pi * i / k + rng.uniform(-0.15, 0.15)
            veins.append(wander(rng, R * math.cos(a), R * math.sin(a), 0.75 * w * math.cos(a), 0.75 * h * math.sin(a), 4, 0.05 * h))

    def in_void(x, y, k=1.0):
        return any(((x - vx) / (va * k)) ** 2 + ((y - vy) / (vb * k)) ** 2 < 1 for vx, vy, va, vb in voids)

    d0 = math.sqrt(w * h / target) * 0.95
    gmin = clamp(0.022 * u, 0.028, 0.045)
    gmax = clamp(0.075 * u, 0.065, 0.17) * (0.6 if form == 'crater' else 1.0)
    fall = clamp(0.3 * u, 0.26, 0.7)
    jag = 0.045 * math.sqrt(w * h / target)

    def gap(x, y):
        return gmin + gmax * math.exp(-dist_pl(x, y, veins) / fall) if veins else gmin * 1.6

    def dens(x, y):                                             # kenara ve damara yakın küçük, ortada büyük levha
        e = min(H2 - abs(y), x - X0, X1 - x)
        return 0.62 + 0.75 * clamp(e / (0.3 * h), 0, 1)

    if form == 'crater':
        seeds = []
        for ri, rr in enumerate((0.3, 0.42)):
            n = (7 if kind == 'tower' else 9) + ri * 3
            for i in range(n):
                a = 2 * math.pi * (i + 0.5 * ri) / n + rng.uniform(-0.1, 0.1)
                x, y = rr * w * math.cos(a) * rng.uniform(0.9, 1.1), rr * h * math.sin(a) * rng.uniform(0.9, 1.1)
                if inside(poly, x, y):
                    seeds.append((x, y))
        seeds = darts(poly, rng, d0 * 0.8, ax, None, 1500, seeds)
    else:
        seeds = darts(poly, rng, d0, ax, dens)
    cells = voronoi(poly, seeds, ax)

    def height(x, y):
        z = 0.1 + 0.26 * rng.random()
        if form == 'ridge':
            z += 0.5 * max(0.0, 1 - abs(y) / (0.36 * h)) ** 1.3
        elif form == 'crater':
            r = math.hypot(x / w, y / h)
            z += 0.4 * max(0.0, 1 - abs(r - 0.24) / 0.14)        # krater dudağı yüksek
        elif form in ('hold', 'rift'):
            z += 0.22 * max(0.0, 1 - abs(abs(y) - 0.33 * h) / (0.2 * h))
        return zb + z * u

    keys = ('shell', 'shell2', 'shell3', 'shell4', 'shell3', 'shell')
    seg = clamp(d0 * 0.22, 0.2, 0.7)
    tops = []
    for cell, (sx_, sy_) in zip(cells, seeds):
        if cell is None or abs(area(cell)) < 0.3:
            continue
        cx, cy = centroid(cell)
        if in_void(cx, cy, 0.92):
            continue
        q = rough(cell, rng, 0, seg, lambda x, y: gap(x, y) * 1.5 + jag * (2.6 if rng.random() < 0.22 else rng.random()))
        if len(q) < 3 or abs(area(q)) < 0.12:
            continue
        zt = height(cx, cy)
        key = keys[rng.randrange(len(keys))]
        kit.mb(key, min(0.07 * u, 0.11), 2).prism(q, zb * 0.5, zt)
        A = abs(area(q))
        tops.append((cx, cy, zt, A, q))
        if A > 1.1 * u * u and rng.random() < 0.75:              # ikinci kat: kaymış, kırık kenarlı levha
            k = rng.uniform(0.45, 0.7)
            q2 = rough(sc(q, k), rng, 0.06 * math.sqrt(A), seg * 0.8)
            ox, oy = rng.uniform(-0.1, 0.1) * math.sqrt(A), rng.uniform(-0.1, 0.1) * math.sqrt(A)
            q2 = [(x + ox, y + oy) for x, y in q2]
            z2 = zt + rng.uniform(0.07, 0.15) * u
            kit.mb(keys[(keys.index(key) + 1 + rng.randrange(2)) % 4], min(0.05 * u, 0.08), 2).prism(q2, zt, z2)
            if A > 3 * u * u and rng.random() < 0.7:            # üçüncü kat: obsidyen sırt
                q3 = rough(sc(q2, 0.5), rng, 0.04 * math.sqrt(A), seg * 0.7)
                kit.mb('shell3', min(0.04 * u, 0.07), 2).prism(q3, z2, z2 + rng.uniform(0.08, 0.14) * u)
        elif A < 0.8 * u * u and rng.random() < 0.25:           # küçük levha: kor leke (kılcal ışıma)
            kit.mb('core', 0.0).cyl(cx, cy, clamp(0.09 * u, 0.07, 0.16), zt, zt + 0.008, 7)

    # --- kor çukurları: parlak kor yatağı + kömür adacıkları + yükseltilmiş kırık dudak
    for vx, vy, va, vb in voids:
        el = rough(ellipse(vx, vy, va * 1.02, vb * 1.02, 22), rng, 0.08 * min(va, vb), 0.5 * min(va, vb))
        kit.mb('core', 0.0).prism(el, zb, zb + 0.012)
        kit.mb('ember', 0.0).prism(rough(ellipse(vx, vy, va * 0.8, vb * 0.72, 18), rng, 0.12 * vb, 0.4 * vb), zb + 0.012, zb + 0.02)
        for _ in range(clamp(int(va / vb * 1.5), 1, 5)):
            hx = vx + rng.uniform(-0.6, 0.6) * va
            kit.mb('white_hot', 0.0).prism(rough(ellipse(hx, vy + rng.uniform(-0.2, 0.2) * vb, min(va, vb) * rng.uniform(0.25, 0.4), vb * rng.uniform(0.18, 0.3), 10), rng, 0.08 * vb, 0.3 * vb), zb + 0.02, zb + 0.028)
        nrim = clamp(int(2 * math.pi * (va + vb) / 2 / (0.6 * u)), 6, 26)
        for i in range(nrim):
            a = 2 * math.pi * (i + rng.uniform(-0.25, 0.25)) / nrim
            rx, ry = vx + va * 1.08 * math.cos(a), vy + vb * 1.08 * math.sin(a)
            if not inside(poly, rx, ry) or rng.random() < 0.12:
                continue
            s = clamp(rng.uniform(0.22, 0.4) * u, 0.2, 0.9)
            blk = rough([(-s, -s * 0.6), (s, -s * 0.5), (s * 0.8, s * 0.6), (-s * 0.7, s * 0.55)], rng, s * 0.12, s * 0.7)
            kit.mb('shell3' if i % 3 else 'shell2', min(0.05 * u, 0.08), 2).prism(blk, zb, zb + rng.uniform(0.34, 0.6) * u, rx, ry, a + math.pi / 2)
        if form == 'rift':                                      # hangar: yarığı aşan kaburga köprüleri + kor gözler
            nb = clamp(int(va * 2 / (1.1 * u)), 4, 12)
            for i in range(nb):
                bx = vx - va * 0.82 + (i + 0.5) * va * 1.64 / nb
                bh = vb * math.sqrt(max(0.05, 1 - ((bx - vx) / va) ** 2))
                kit.mb('shell3', 0.03, 2).prism(rough([(-0.13 * u, -bh), (0.13 * u, -bh), (0.09 * u, bh), (-0.1 * u, bh)], rng, 0.03 * u, 0.5 * u), zb, zb + 0.3 * u, bx, vy, rng.uniform(-0.12, 0.12))
        elif min(va, vb) > 0.5:                                 # kömür adacıkları
            for i in range(clamp(int(va * vb / (0.5 * u * u)), 1, 5)):
                ix, iy = vx + rng.uniform(-0.5, 0.5) * va, vy + rng.uniform(-0.5, 0.5) * vb
                s = rng.uniform(0.14, 0.26) * min(va, vb) + 0.08
                kit.mb('shell3', 0.03, 2).prism(rough(ellipse(0, 0, s * 1.4, s, 7), rng, s * 0.25, s), zb, zb + 0.14 * u, ix, iy, rng.uniform(0, 3.1))
        if form == 'ridge':                                     # kor göz: yedigen yuva + sıcak çekirdek
            kit.mb('shell3', 0.03).ring(vx, vy, va * 1.25, va * 0.8, zb, zb + 0.5 * u, 7)
            kit.mb('ember', 0.0).sphere(vx, vy, zb + 0.3 * u, va * 0.72, sz=0.6)
            kit.mb('white_hot', 0.0).sphere(vx + 0.1 * va, vy, zb + 0.3 * u + va * 0.36, va * 0.3, sz=0.4)

    # --- sınıf imzaları
    def blade(xa, xb, y, hw, zt, layers=3):
        """Uzun obsidyen bıçak: kırık kenarlı, üst üste daralan katmanlar; sırtı açık renk."""
        base = [(xa, y), (xa + (xb - xa) * 0.25, y + hw), (xa + (xb - xa) * 0.7, y + hw * 0.75), (xb, y), (xa + (xb - xa) * 0.7, y - hw * 0.75), (xa + (xb - xa) * 0.3, y - hw)]
        z = zt
        for i in range(layers):
            k = (1.0, 0.62, 0.2)[i]
            p = rough(sc(base, k, 1 - 0.06 * i), rng, 0.12 * hw * k, clamp(0.4 * u, 0.25, 0.8))
            z1 = z + (0.2 - 0.05 * i) * u
            kit.mb(('shell3', 'shell4', 'bone')[i], min(0.06 * u, 0.1), 2).prism(p, z, z1)
            z = z1
        return z

    ztop = zb + 0.42 * u
    if form == 'blade':
        blade(X0 + 0.06 * Lx, X1 - 0.04, 0, clamp(0.22 * h, 0.4, 1.0), ztop - 0.06 * u)
    elif form == 'twin':
        yb = 0.27 * h
        hwb = clamp(0.13 * h, 0.34, 1.0)
        for s in (-1, 1):
            xa, xb = X0 + 0.1 * Lx, X1 - 0.14 * Lx
            ylim = min(abs(v) for xx in (xa, xb - 0.2 * Lx) for v in span_y(hull, xx))
            yy = s * min(yb, ylim - hwb - 0.1)
            blade(xa + rng.uniform(0, 0.06) * Lx, xb, yy, hwb, ztop, 3)
        if kind == 'cruiser':                                   # yarık boyunca sıcak düğümler
            for t in (0.3, 0.52, 0.72):
                kit.mb('white_hot', 0.0).sphere(X0 + Lx * t, veins[0][int(t * 7)][1], zb, 0.2 * u, sz=0.3)
    elif form == 'ridge':
        # katmanlı dağ sırtı: omurga boyunca üç teras + tepe bıçakları
        z = zb + 0.62 * u
        for i, (k, key) in enumerate(((1.0, 'shell'), (0.74, 'shell2'), (0.5, 'shell3'))):
            base = ellipse(X0 + Lx * 0.47, 0, Lx * 0.4 * k, h * 0.15 * k + 0.1, 20)
            base = [(x + 0.06 * Lx * (1 - k), y) for x, y in base]
            p = rough(base, rng, 0.05 * h * k, clamp(0.8 * u, 0.5, 1.6))
            z1 = z + (0.16 - 0.02 * i) * u
            kit.mb(key, min(0.07 * u, 0.11), 2).prism(p, z, z1)
            z = z1
        nb = clamp(int(Lx / (4.2 * u)), 3, 6)
        for i in range(nb):
            bx = X0 + Lx * (0.2 + 0.5 * (i + 0.5) / nb)
            L = clamp(0.085 * h * (0.8 + 0.5 * i / nb), 0.5, 1.6)
            kit.mb('cry' if i % 2 else 'hot', 0.0).shard((bx, rng.uniform(-0.05, 0.05) * h, z - 0.03), (bx - L * 1.3, rng.uniform(-0.1, 0.1) * h, z + L * 0.8), L * 0.42, 6, rng.random())
    elif form == 'crater':
        kit.mb('ember', 0.0).sphere(0, 0, zb, voids[0][2] * 0.5, sz=0.5)
        kit.mb('white_hot', 0.0).sphere(0.05 * voids[0][2], 0, zb + voids[0][2] * 0.2, voids[0][2] * 0.2, sz=0.4)

    # --- asimetrik kıymık kümeleri: yalnız bir yanda yoğun
    side = rng.choice((-1, 1))
    nclu = clamp(int(w * h / 26) + 1, 1, 7)
    csz = clamp(0.065 * h + 0.14, 0.32, 1.25)
    used = 0
    for cx, cy, zt, A, q in sorted(tops, key=lambda t: -t[3]):
        if used >= nclu:
            break
        if cy * side < 0.08 * h or cx > X1 - 1.6 * csz or in_void(cx, cy, 1.5):
            continue
        vx, vy = q[rng.randrange(len(q))]
        vx, vy = clamp(vx, -w / 2 + 0.5, w / 2 - 0.5), clamp(vy, -h / 2 + 0.5, h / 2 - 0.5)
        used += 1
        for j in range(rng.randrange(4, 8)):
            a = rng.uniform(0, 6.28)
            L = rng.uniform(0.5, 1.0) * csz
            tx = clamp(vx + L * math.cos(a) * 0.7 - 0.2 * csz, -w / 2 + 0.3, w / 2 - 0.3)
            ty = clamp(vy + L * math.sin(a) * 0.7, -h / 2 + 0.3, h / 2 - 0.3)
            kit.mb('hot' if j == 0 else 'cry', 0.0).shard((vx + rng.uniform(-0.1, 0.1) * csz, vy + rng.uniform(-0.1, 0.1) * csz, zb), (tx, ty, zt + L * 0.7), csz * rng.uniform(0.2, 0.34), 6, rng.random())

    # --- burun ve kıç
    if kind in WAR and form != 'blade':
        L = clamp(1.3 * u, 0.8, 2.8)
        zs = zb + 0.36 * u
        kit.mb('hot', 0.0).shard((X1 - L, 0, zs), (X1 - 0.03, 0.03 * u, zs + 0.06 * u), clamp(0.22 * u, 0.18, 0.5), 6, 0.3)
    elif form == 'blade':
        kit.mb('hot', 0.0).shard((X1 - clamp(1.0 * u, 0.7, 1.6), 0, ztop + 0.2 * u), (X1 - 0.03, 0, ztop + 0.24 * u), clamp(0.16 * u, 0.13, 0.3), 6, 0.3)
    xe = -w / 2 + clamp(0.5 * u, 0.42, 1.1)
    y0, y1 = span_y(hull, xe)
    m = clamp(cls['eng'], 1, max(1, int((y1 - y0) / 0.8)))
    for i in range(m):
        cy = y0 + (i + 0.5) * (y1 - y0) / m
        rr = clamp(min(0.3 * u, (y1 - y0) / m * 0.38), 0.2, 0.7)
        kit.mb('shell3', 0.03).cyl(xe, cy, rr * 1.2, 0.05, zb + 0.36 * u, 7)
        kit.mb('lamp', 0.0).sphere(xe - rr * 0.1, cy, zb + 0.35 * u, rr * 0.72, sz=0.35)


# ================================================================== ORUN

def orun_mats(kit):
    kit.m['memb'] = M('orun_memb3', lambda: hs_mat('orun_memb3', '#163f3a', var=0.05, wear='#2f6f64', wear_amt=0.4, grime='#0a1f1c', grime_amt=0.5, rough=0.5))
    kit.m['memb2'] = M('orun_memb3b', lambda: hs_mat('orun_memb3b', '#22584f', var=0.06, wear='#3f8a7c', wear_amt=0.4, grime='#0e2a26', grime_amt=0.5, rough=0.45))
    kit.m['shA'] = M('orun_shA3', lambda: hs_mat('orun_shA3', '#3f9a88', var=0.07, wear='#8fd8c4', wear_amt=0.6, grime='#17443c', grime_amt=0.6, rough=0.4))
    kit.m['shB'] = M('orun_shB3', lambda: hs_mat('orun_shB3', '#6cc4b0', var=0.06, wear='#c4f4e6', wear_amt=0.6, grime='#1f5a50', grime_amt=0.55, rough=0.38))
    kit.m['shC'] = M('orun_shC3', lambda: hs_mat('orun_shC3', '#a6e6d2', var=0.05, wear='#eafff8', wear_amt=0.5, grime='#2f7a6c', grime_amt=0.5, rough=0.35))
    kit.m['pearl'] = M('orun_pearl3', lambda: hs_mat('orun_pearl3', '#e4f2ea', var=0.04, wear='#ffffff', wear_amt=0.4, grime='#6aa89a', grime_amt=0.4, rough=0.3))
    kit.m['violet'] = M('orun_vio3', lambda: hs_mat('orun_vio3', '#5f62ae', var=0.07, wear='#b0b4ee', wear_amt=0.5, grime='#2a1f4a', grime_amt=0.5, rough=0.4))
    kit.m['veinG'] = M('orun_veinG3', lambda: glow_mat('orun_veinG3', '#9affe2', 1.5, '#2f9a80'))
    kit.m['bio'] = M('orun_bio3', lambda: glow_mat('orun_bio3', '#3fe0b0', 0.7, '#1f6a58'))
    kit.m['bioV'] = M('orun_bioV3', lambda: glow_mat('orun_bioV3', '#c08aff', 1.6, '#4a2f7a'))


class O:
    """Orun çizim bağlamı: normalleştirilmiş (-1..1) form koordinatlarını gövde içine oturtur."""

    def __init__(self, kit, w, h, poly, rng, u, zb):
        self.kit, self.w, self.h, self.poly, self.rng, self.u, self.zb = kit, w, h, poly, rng, u, zb
        self.sh = scale_poly(poly, 0.955, 0.93)
        self.xa, self.xb = span_x(self.sh, 0.0)
        self.nv = 0

    def pt(self, x, y):
        X = clamp(x * (self.w / 2 - 0.16), self.xa + 0.02, self.xb - 0.02)
        lo, hi = span_y(self.sh, X)
        return (X, clamp(y * (self.h / 2 - 0.16), lo + 0.01, hi - 0.01))

    def fit(self, pts, smooth=2):
        p = [self.pt(x, y) for x, y in pts]
        return chaikin(p, smooth) if smooth else p

    def shell(self, pts, z0, z1, key, smooth=2, bev=None):
        p = self.fit(pts, smooth)
        self.kit.mb(key, min(0.09 * self.u, 0.14) if bev is None else bev, 3).prism(p, z0, z1)
        return p

    def layered(self, pts, z0, keys=('shA', 'shB', 'shC'), dz=0.1, ks=(1.0, 0.8, 0.58), smooth=2, glow=True):
        """Üst üste daralan katmanlar: kabukta ton geçişi. En alt katın kenarında biyolüminesan kontur."""
        z = z0
        p0 = None
        for k, key in zip(ks, keys):
            q = sc(pts, k)
            p = self.shell(q, z, z + dz * self.u, key, smooth)
            p0 = p0 or p
            z += dz * self.u
        if glow:
            self.kit.mb('bio', 0.0).prism(sc(p0, 1.045), z0 - 0.012, z0 + 0.012)
        return p0, z

    def vein(self, x, y, ang, L, r, z, depth, within, mat='veinG', curl=0.0):
        """Kalından inceye dallanan organik damar (emisyon). within: içinde kalınacak çokgen."""
        if self.nv > 420 or L < 0.25 or r < 0.028:
            return
        rng = self.rng
        pts = [(x, y, z)]
        n = 4
        a = ang
        kids = []
        for i in range(n):
            a += rng.uniform(-0.28, 0.28) + curl
            x += math.cos(a) * L / n
            y += math.sin(a) * L / n
            if not inside(within, x, y):
                break
            pts.append((x, y, z - 0.01 * i))
            if depth > 0 and i < n - 1:
                kids.append((x, y, a + rng.choice((-1, 1)) * rng.uniform(0.55, 0.95), i))
        if len(pts) < 2:
            return
        tapered('ov', pts, r, r * 0.45, self.kit.m[mat])
        self.nv += 1
        for kx, ky, ka, i in kids:
            self.vein(kx, ky, ka, L * (0.62 - 0.08 * i), r * 0.6, z, depth - 1, within, mat, -curl)
        if depth > 0 and len(pts) == n + 1:
            self.vein(x, y, a, L * 0.6, r * 0.55, z, depth - 1, within, mat, curl)

    def midrib(self, p, z, r=None, n=None, depth=2, mat='veinG', x0=None, x1=None):
        """Formun ekseni boyunca ana damar + iki yana dallar."""
        xs = [q[0] for q in p]
        xa = min(xs) + 0.08 * (max(xs) - min(xs)) if x0 is None else x0
        xb = max(xs) - 0.1 * (max(xs) - min(xs)) if x1 is None else x1
        r = r or clamp(0.07 * self.u, 0.06, 0.17)
        tapered('ov', [(xa, 0, z), ((xa + xb) / 2, 0, z + 0.01), (xb, 0, z)], r * 0.8, r * 1.1, self.kit.m[mat])
        n = n or clamp(int((xb - xa) / (1.5 * self.u)), 2, 9)
        for i in range(n):
            x = xa + (i + 0.6) * (xb - xa) / n
            lo, hi = span_y(p, x)
            for s in (-1, 1):
                self.vein(x, 0, s * (1.15 + self.rng.uniform(-0.2, 0.2)) , abs(hi if s > 0 else lo) * 0.95, r * 0.75, z, depth, p, mat, -s * 0.08)

    def eye(self, x, y, r, z, key='glass'):
        X, Y = self.pt(x, y)
        self.kit.mb('pearl', 0.02).ring(X, Y, r, r * 0.7, z, z + 0.07 * self.u, 24)
        self.kit.mb(key, 0.0).sphere(X, Y, z + 0.05 * self.u, r * 0.68, sz=0.6)

    def pod(self, X, Y, r, z, key='lamp_soft'):
        self.kit.mb('pearl', 0.02).ring(X, Y, r, r * 0.72, z - 0.02, z + 0.06 * self.u, 20)
        self.kit.mb(key, 0.0).sphere(X, Y, z, r * 0.66, sz=0.45)

    def crystals(self, xa, xb, z, cs, n, back=True, y=0.0):
        for i in range(n):
            x = xa + (i + 0.5) * (xb - xa) / n
            L = cs * (0.75 + 0.8 * i / max(1, n - 1))
            self.kit.mb('crystal', 0.0).shard((x, y, z - 0.03), (x - (L if back else -L * 0.4), y + self.rng.uniform(-0.12, 0.12) * L, z + L * 0.55), cs * 0.4, 6, self.rng.random())
            if i % 2 == 0 and cs > 0.4:
                for s in (-1, 1):
                    self.kit.mb('crystal', 0.0).shard((x - 0.1 * L, y + s * cs * 0.3, z - 0.03), (x - L * 0.7, y + s * cs * 0.75, z + L * 0.3), cs * 0.2, 6, self.rng.random())


def mirror(half):
    """Üst yarı (y>=0) noktalarından kapalı simetrik çokgen."""
    return half + [(x, -y) for x, y in reversed(half) if abs(y) > 1e-6]


def orun3(kit, w, h, layout, rng, cls):
    orun_mats(kit)
    kind = cls['kind']
    u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    poly = simplify(chaikin(outline(layout), 4), 0.12 * u)
    zb = 0.16
    o = O(kit, w, h, poly, rng, u, zb)
    # taban: koyu zar (layout'u kaplar) + kenardan sızan ışık + iç zar
    kit.mb('memb', min(0.09 * u, 0.14), 3).prism(poly, 0.0, zb)
    kit.mb('bio', 0.0).prism(scale_poly(poly, 0.965, 0.95), zb, zb + 0.02)
    kit.mb('memb2', min(0.05 * u, 0.08), 2).prism(scale_poly(poly, 0.93, 0.9), zb, zb + 0.05)
    z = zb + 0.05
    for i, (px, py) in enumerate(resample(poly, clamp(0.8 * u, 0.6, 1.6))):      # zar ışınları (yüzgeç kılçığı)
        tapered('ray', [(px * 0.78, py * 0.4, z + 0.01), (px * 0.9, py * 0.8, z + 0.015), (px * 0.925, py * 0.9, z)], clamp(0.035 * u, 0.032, 0.07), 0.02, kit.m['shA'])
    X0, X1 = o.xa, o.xb
    Lx = X1 - X0
    cs = clamp(0.1 * h + 0.14, 0.42, 1.8)
    rv = clamp(0.07 * u, 0.06, 0.17)

    def stern_mouths(n, xr=-0.9, yr=0.5):
        for i in range(n):
            yy = (i + 0.5) / n * 2 - 1
            X, Y = o.pt(xr, yy * yr)
            rr = clamp(min(0.3 * u, h * yr / n * 0.36), 0.18, 0.75)
            kit.mb('pearl', 0.02).ring(X, Y, rr, rr * 0.62, z, z + 0.14 * u, 20)
            kit.mb('lamp', 0.0).sphere(X, Y, z + 0.1 * u, rr * 0.6, sz=0.5)

    if kind == 'scout':
        # damla gövde + iki uzun duyarga
        drop = mirror([(-0.92, 0.0), (-0.8, 0.5), (-0.4, 0.82), (0.0, 0.7), (0.3, 0.38), (0.52, 0.0)])
        p, zt = o.layered(drop, z, dz=0.11)
        o.midrib(p, zt, depth=1, n=2)
        o.eye(0.2, 0, clamp(0.16 * h, 0.4, 0.7), zt - 0.03 * u)
        for s in (-1, 1):
            a = o.pt(0.3, s * 0.3)
            b = o.pt(0.72, s * 0.72)
            c = o.pt(0.97, s * 0.5)
            tapered('ant', [a + (zt - 0.1 * u,), b + (z + 0.1 * u,), c + (z + 0.04,)], 0.11 * u, 0.045 * u, kit.m['shC'])
            kit.mb('lamp', 0.0).sphere(c[0], c[1], z + 0.06, clamp(0.13 * u, 0.11, 0.2))
        stern_mouths(1, -0.86)
    elif kind == 'drone':
        seedp = mirror([(-0.9, 0.0), (-0.5, 0.75), (0.3, 0.7), (0.9, 0.0)])
        p, zt = o.layered(seedp, z, dz=0.09, ks=(1.0, 0.72))
        o.eye(0.25, 0.1, clamp(0.2 * h, 0.3, 0.5), zt - 0.02)
        stern_mouths(1, -0.7, 0.3)
    elif kind == 'interceptor':
        # ok ucu yaprak: sivri burun, geriye taranmış çengeller, orta damar
        leaf = mirror([(-0.55, 0.0), (-0.95, 0.5), (-0.9, 0.95), (-0.1, 0.8), (0.55, 0.3), (0.97, 0.0)])
        p, zt = o.layered(leaf, z, dz=0.1, ks=(1.0, 0.7), smooth=1)
        o.midrib(p, zt, n=2, depth=0)
        X, Y = o.pt(0.5, 0)
        kit.mb('crystal', 0.0).shard((X - cs * 0.6, 0, zt), (min(X + cs * 0.9, X1 + 0.1), 0, zt + 0.1), cs * 0.3, 6, 0.2)
        stern_mouths(1, -0.5, 0.3)
    elif kind == 'corvette':
        # yüzgeçli tohum: iğ gövde + iki taranmış yüzgeç zarı
        for s in (-1, 1):
            fin = [(0.2, s * 0.35), (-0.05, s * 0.97), (-0.9, s * 0.97), (-0.6, s * 0.35)]
            pf = o.shell(fin, z, z + 0.06 * u, 'violet', 1)
            for t in (0.25, 0.5, 0.75):
                a = o.pt(0.1 - 0.6 * t, s * 0.4)
                b = o.pt(-0.1 - 0.7 * t, s * 0.92)
                tapered('fr', [a + (z + 0.08 * u,), b + (z + 0.07 * u,)], rv * 0.9, rv * 0.4, kit.m['veinG'])
        body = mirror([(-0.95, 0.0), (-0.7, 0.4), (0.0, 0.52), (0.6, 0.3), (0.96, 0.0)])
        p, zt = o.layered(body, z + 0.04 * u, dz=0.1)
        o.midrib(p, zt, depth=1, n=3)
        o.eye(0.55, 0, 0.36, zt - 0.05 * u)
        stern_mouths(2, -0.82, 0.3)
    elif kind == 'frigate':
        # mürekkep balığı: oval manto + dalgalı yüzgeç eteği + öne uzanan kollar + iki göz
        ns = 7
        for s in (-1, 1):
            for i in range(ns):
                X, Y = o.pt(-0.8 + 1.35 * (i + 0.5) / ns, s * 0.78)
                kit.mb('violet' if i % 2 else 'shA', 0.03, 2).sphere(X, Y, z + 0.02, Lx * 0.7 / ns * 0.62, sy=1.25, sz=0.22)
        mantle = mirror([(-0.95, 0.0), (-0.8, 0.45), (-0.2, 0.66), (0.4, 0.55), (0.7, 0.0)])
        p, zt = o.layered(mantle, z + 0.03 * u, dz=0.11)
        o.midrib(p, zt, depth=2, n=3)
        for k in range(5):
            yy = (k - 2) * 0.17
            a = o.pt(0.6, yy)
            b = o.pt(0.85, yy * 1.6 + 0.05 * math.sin(k))
            c = o.pt(0.98, yy * 1.2)
            tapered('arm', [a + (zt - 0.12 * u,), b + (z + 0.1 * u,), c + (z + 0.03,)], 0.13 * u, 0.05 * u, kit.m['shB'])
        for s in (-1, 1):
            o.eye(0.5, s * 0.52, 0.36, z + 0.1 * u)
        stern_mouths(2, -0.86, 0.3)
    elif kind == 'destroyer':
        # ince mızrak: iki ucu sivri dar iğ + üç çift taranmış yüzgeç + kristal mızrak ucu
        for i, t in enumerate((-0.55, -0.1, 0.35)):
            for s in (-1, 1):
                fin = [(t + 0.22, s * 0.3), (t - 0.05, s * (0.95 - 0.12 * i)), (t - 0.3, s * (0.95 - 0.12 * i)), (t - 0.12, s * 0.3)]
                o.shell(fin, z, z + 0.06 * u, 'violet' if i % 2 else 'shA', 1)
                a, b = o.pt(t + 0.05, s * 0.32), o.pt(t - 0.16, s * (0.9 - 0.12 * i))
                tapered('fr', [a + (z + 0.08 * u,), b + (z + 0.07 * u,)], rv * 0.8, rv * 0.4, kit.m['veinG'])
        lance = mirror([(-0.97, 0.0), (-0.6, 0.36), (0.1, 0.4), (0.7, 0.22), (0.97, 0.0)])
        p, zt = o.layered(lance, z + 0.03 * u, dz=0.11, ks=(1.0, 0.72, 0.45))
        o.midrib(p, zt, depth=0, n=5)
        o.crystals(X0 + 0.25 * Lx, X0 + 0.7 * Lx, zt, cs * 0.8, 4)
        X, _ = o.pt(0.62, 0)
        kit.mb('crystal', 0.0).shard((X, 0, zt - 0.05), (X1 + 0.08, 0, z + 0.1), cs * 0.45, 6, 0.1)
        stern_mouths(2, -0.88, 0.24)
    elif kind == 'cruiser':
        # vatoz: geniş kanatlar + kabarık gövde iği + baş boynuzları + kuyruk dikeni
        wing = mirror([(-0.97, 0.0), (-0.6, 0.26), (-0.2, 0.42), (-0.42, 0.97), (0.22, 0.95), (0.58, 0.32), (0.86, 0.26), (0.97, 0.0)])
        pw = o.shell(wing, z, z + 0.08 * u, 'shA', 2)
        kit.mb('bio', 0.0).prism(sc(pw, 1.02), z - 0.01, z + 0.012)
        wing2 = mirror([(-0.7, 0.0), (-0.3, 0.36), (-0.3, 0.8), (0.14, 0.8), (0.5, 0.28), (0.8, 0.0)])
        pw2 = o.shell(wing2, z + 0.08 * u, z + 0.14 * u, 'shB', 2)
        body = mirror([(-0.9, 0.0), (-0.5, 0.24), (0.2, 0.3), (0.7, 0.2), (0.93, 0.0)])
        p, zt = o.layered(body, z + 0.14 * u, keys=('shB', 'shC', 'pearl'), dz=0.1, glow=False)
        # kanat damarları: gövdeden kanat ucuna yelpaze
        for s in (-1, 1):
            for t in (-0.25, 0.0, 0.25, 0.45):
                a = o.pt(t, s * 0.28)
                o.vein(a[0], a[1], s * (1.75 - 0.9 * (t + 0.25)), 0.42 * h, rv, z + 0.15 * u, 2, pw2, 'veinG', -s * 0.05)
            o.eye(0.62, s * 0.36, clamp(0.06 * h, 0.4, 0.6), z + 0.14 * u)
            hx, hy = o.pt(0.8, s * 0.24)
            tapered('horn', [(hx, hy, z + 0.14 * u), (hx + 0.7 * u, hy + s * 0.1 * u, z + 0.1), (min(hx + 1.4 * u, X1 + 0.1), hy - s * 0.2 * u, z + 0.05)], 0.2 * u, 0.07 * u, kit.m['shC'])
        o.crystals(X0 + 0.2 * Lx, X0 + 0.66 * Lx, zt, cs * 0.9, 5)
        tapered('tail', [(X0 + 0.16 * Lx, 0, zt), (X0 + 0.06 * Lx, 0.03 * h, z + 0.1), (X0 - 0.02, -0.02 * h, z)], 0.2 * u, 0.06 * u, kit.m['shC'])
        stern_mouths(2, -0.86, 0.2)
    elif kind == 'carrier':
        # açık kabuklu: iki yelpaze kaburgalı kabuk yarısı, arasında ışıklı yuva gözleri
        inner = mirror([(-0.9, 0.0), (-0.8, 0.3), (0.7, 0.3), (0.9, 0.0)])
        pi_ = o.shell(inner, z, z + 0.03, 'memb', 2)
        for s in (-1, 1):
            n = 11
            valve = [(-0.95, s * 0.2)] + [(-0.95 + 1.9 * i / n, s * (0.97 - (0.05 if i % 2 else 0) - 0.3 * abs(i / n - 0.5) ** 2 * 4 * 0.5)) for i in range(n + 1)] + [(0.95, s * 0.36), (0.0, s * 0.3)]
            pv = o.shell(valve, z, z + 0.14 * u, 'shA', 1)
            valve2 = [(-0.8, s * 0.4)] + [(-0.8 + 1.6 * i / 8, s * 0.82) for i in range(9)] + [(0.8, s * 0.46), (0.0, s * 0.42)]
            o.shell(valve2, z + 0.14 * u, z + 0.22 * u, 'shB', 2)
            valve3 = [(-0.55, s * 0.5), (-0.5, s * 0.7), (0.5, s * 0.7), (0.55, s * 0.54), (0.0, s * 0.5)]
            o.shell(valve3, z + 0.22 * u, z + 0.28 * u, 'shC', 2)
            hx, hy = o.pt(-0.9, s * 0.25)                         # menteşeden yelpaze kaburgalar
            for i in range(9):
                tx, ty = o.pt(-0.75 + 1.6 * i / 8, s * 0.93)
                tapered('rib', [(hx + (tx - hx) * 0.25, hy + (ty - hy) * 0.45, z + 0.3 * u), (tx, ty, z + 0.16 * u)], rv * 1.5, rv * 0.7, kit.m['shC'])
            for i in range(4):
                a = o.pt(-0.6 + 0.4 * i, s * 0.5)
                o.vein(a[0], a[1], s * 1.4, 0.2 * h, rv * 0.8, z + 0.29 * u, 1, o.fit(valve2, 0), 'veinG')
        m = clamp(int(Lx / (1.9 * u)), 4, 8)
        pr = clamp(0.085 * h, 0.4, 0.85)
        for i in range(m):
            for s in (-1, 1):
                X, Y = o.pt(-0.72 + 1.4 * (i + 0.5) / m, s * 0.14)
                o.pod(X, Y, pr, z + 0.05)
        tapered('ov', [o.pt(-0.8, 0) + (z + 0.04,), o.pt(0.8, 0) + (z + 0.04,)], rv, rv * 0.6, kit.m['bioV'])
        kit.mb('pearl', 0.03).sphere(*o.pt(-0.93, 0), z + 0.1 * u, 0.5 * u, sz=0.6)          # menteşe
        o.eye(0.9, 0, clamp(0.07 * h, 0.4, 0.7), z + 0.05)
        stern_mouths(2, -0.9, 0.5)
    elif kind in ('freighter', 'hauler'):
        # tohum keseleri: sap omurga + şişkin keseler (freighter tek sıra 4, hauler çift sıra 3)
        rows = (0.0,) if kind == 'freighter' else (-0.46, 0.46)
        n = 4 if kind == 'freighter' else 3
        a, b = o.pt(-0.92, 0), o.pt(0.75, 0)
        stem_z = z + 0.1 * u
        for yr in rows:
            for i in range(n):
                X, Y = o.pt(-0.78 + 1.5 * (i + 0.5) / n, yr)
                ra = Lx * 0.75 / n * 0.5
                rb = (h / 2 - 0.3) * (0.86 if kind == 'freighter' else 0.42)
                kit.mb(('shA', 'shB', 'shC')[(i + (yr > 0)) % 3], 0.0).sphere(X, Y, z, 1.0, sx=ra, sy=rb, sz=0.5 * u, u=28, v=14)
                kit.mb('veinG', 0.0).sphere(X, Y, z + 0.5 * u - 0.03, 1.0, sx=ra * 0.72, sy=rv * 0.9, sz=0.06)        # kese dikişi ışığı
                for s in (-1, 1):                               # kese üstünde kıvrık yan damarlar
                    tapered('ov', [(X - ra * 0.3, Y + s * rb * 0.15, z + 0.48 * u), (X - ra * 0.5, Y + s * rb * 0.55, z + 0.38 * u), (X - ra * 0.25, Y + s * rb * 0.85, z + 0.2 * u)], rv * 0.7, rv * 0.35, kit.m['veinG'])
                    tapered('ov', [(X + ra * 0.3, Y + s * rb * 0.15, z + 0.48 * u), (X + ra * 0.55, Y + s * rb * 0.5, z + 0.38 * u), (X + ra * 0.4, Y + s * rb * 0.8, z + 0.2 * u)], rv * 0.7, rv * 0.35, kit.m['veinG'])
                if kind == 'hauler':                            # saptan keseye kol
                    tapered('stalk', [(X, 0, stem_z + 0.1 * u), (X, Y * 0.5, z + 0.4 * u), (X, Y * 0.8, z + 0.45 * u)], 0.12 * u, 0.07 * u, kit.m['pearl'])
        if kind == 'hauler':
            tapered('stem', [a + (stem_z,), ((a[0] + b[0]) / 2, 0, stem_z + 0.08 * u), b + (stem_z,)], 0.2 * u, 0.13 * u, kit.m['pearl'])
        o.eye(0.9, 0, clamp(0.08 * h, 0.36, 0.6), z + 0.03)
        stern_mouths(2, -0.94, 0.5)
    elif kind == 'miner':
        # çeneli kıskaç: arka gövde kütlesi + ağzı saran iki dişli çene + ışıklı ağız
        body = mirror([(-0.95, 0.0), (-0.85, 0.6), (-0.4, 0.9), (0.05, 0.8), (0.2, 0.4), (0.12, 0.0)])
        p, zt = o.layered(body, z, dz=0.12)
        o.midrib(p, zt, depth=1, n=2, x1=o.pt(0.0, 0)[0])
        mx, my = o.pt(0.42, 0)
        kit.mb('bio', 0.0).sphere(mx, my, z, 1.0, sx=Lx * 0.2, sy=h * 0.2, sz=0.05)
        kit.mb('lamp_soft', 0.0).sphere(mx - 0.1 * Lx, my, z + 0.02, 1.0, sx=Lx * 0.09, sy=h * 0.11, sz=0.08)
        for s in (-1, 1):
            jaw = [(0.0, s * 0.5), (0.1, s * 0.95), (0.6, s * 0.95), (0.9, s * 0.6), (0.97, s * 0.12), (0.8, s * 0.16), (0.62, s * 0.5), (0.25, s * 0.42)]
            pj = o.shell(jaw, z, z + 0.16 * u, 'shB', 1)
            jaw2 = [(0.1, s * 0.62), (0.18, s * 0.86), (0.58, s * 0.86), (0.82, s * 0.58), (0.74, s * 0.46), (0.5, s * 0.66)]
            o.shell(jaw2, z + 0.16 * u, z + 0.24 * u, 'shC', 1)
            for t in range(4):                                  # dişler: ağza bakan beyaz kıymıklar
                bx, by = o.pt(0.3 + 0.17 * t, s * (0.44 - 0.07 * t))
                kit.mb('white', 0.0).shard((bx, by, z + 0.1 * u), (bx + 0.05 * u, by - s * 0.5 * u, z + 0.05), clamp(0.14 * u, 0.12, 0.24), 5, 0.3 * t)
            o.eye(-0.15, s * 0.5, 0.38, zt - 0.1 * u)
            a0 = o.pt(0.15, s * 0.74)
            o.vein(a0[0], a0[1], -s * 0.15, 0.4 * Lx, rv, z + 0.25 * u, 1, o.fit(jaw2, 0), 'veinG')
        stern_mouths(2, -0.9, 0.45)
    elif kind == 'battleship':
        # kaplumbağa sırtı: altıgen pullar (Voronoi), kenar pulları, omurgada kristal sıra
        cara = mirror([(-0.95, 0.0), (-0.85, 0.6), (-0.4, 0.93), (0.4, 0.9), (0.8, 0.5), (0.9, 0.0)])
        pc = o.shell(cara, z, z + 0.08 * u, 'shA', 2)
        kit.mb('bio', 0.0).prism(sc(pc, 1.02), z - 0.01, z + 0.012)
        kit.mb('bio', 0.0).prism(sc(pc, 0.97), z + 0.08 * u, z + 0.08 * u + 0.015)     # pul aralarından ışık
        xs = [q[0] for q in pc]
        xa, xb = min(xs), max(xs)
        seeds = []
        nc = 6
        for i in range(nc):                                     # omurga sırası (büyük)
            seeds.append((xa + (i + 0.5) * (xb - xa) / nc, 0.0))
        for i in range(nc + 1):                                 # yan sıralar (şaşırtmalı)
            for s in (-1, 1):
                seeds.append((xa + i * (xb - xa) / nc, s * 0.27 * h))
        for i in range(nc * 2):                                 # kenar pulları
            for s in (-1, 1):
                seeds.append((xa + (i + 0.5) * (xb - xa) / (nc * 2), s * 0.44 * h))
        seeds = [(x, y) for x, y in seeds if inside(pc, x, y)]
        for cell, (sx_, sy_) in zip(voronoi(sc(pc, 0.97), seeds), seeds):
            if cell is None or abs(area(cell)) < 0.4:
                continue
            g = clamp(0.06 * u, 0.06, 0.13)
            q = sc(cell, 1 - 2 * g / math.sqrt(abs(area(cell))))
            central = abs(sy_) < 0.1 * h
            edge = abs(sy_) > 0.4 * h
            z1 = z + 0.08 * u + (0.2 if central else 0.08 if edge else 0.14) * u
            kit.mb('shA' if edge else 'shB', min(0.07 * u, 0.11), 3).prism(chaikin(q, 1), z + 0.08 * u, z1)
            kit.mb('shB' if edge else 'shC', min(0.05 * u, 0.08), 2).prism(chaikin(sc(q, 0.66), 1), z1, z1 + 0.05 * u)
            if central:
                kit.mb('pearl', 0.03, 2).prism(chaikin(sc(q, 0.36), 1), z1 + 0.05 * u, z1 + 0.09 * u)
                cx, cy = centroid(q)
                kit.mb('crystal', 0.0).shard((cx, 0, z1 + 0.05 * u), (cx - cs * 1.1, 0, z1 + cs * 0.7), cs * 0.42, 6, rng.random())
            elif not edge:
                cx, cy = centroid(q)
                o.pod(cx, cy, clamp(0.05 * h, 0.3, 0.6), z1 + 0.05 * u, 'lamp_soft')
        # baş + yüzgeçler
        head = mirror([(0.72, 0.0), (0.78, 0.3), (0.95, 0.2), (0.98, 0.0)])
        o.shell(head, z, z + 0.2 * u, 'shC', 2)
        for s in (-1, 1):
            o.eye(0.9, s * 0.16, clamp(0.04 * h, 0.36, 0.5), z + 0.2 * u)
            for t, k in ((0.62, 'violet'), (-0.78, 'violet')):
                fl = [(t + 0.14, s * 0.55), (t + 0.22, s * 0.97), (t - 0.12, s * 0.97), (t - 0.1, s * 0.55)]
                o.shell(fl, zb + 0.02, z + 0.04 * u, k, 2)
        stern_mouths(4, -0.93, 0.6)
    elif kind == 'dreadnought':
        # zırhlı dev: birbirine binen hilal zırh halkaları (izopod/nautilus bölmeleri) + büyük kristal omurga
        nseg = 9
        zt = z
        for i in range(nseg):
            t0 = -0.95 + 1.75 * i / nseg
            t1 = t0 + 1.75 / nseg * 1.22
            wd = 0.95 * math.sin(math.pi * (0.16 + 0.76 * (i + 0.5) / nseg)) ** 0.55
            seg_ = mirror([(t0, 0.0), (t0 - 0.02, wd * 0.6), (t0 - 0.05, wd), (t1 - 0.1, wd), (t1 - 0.03, wd * 0.5), (t1, 0.0)])
            zi = z + (0.06 + 0.035 * i) * u
            key = ('shA', 'shB')[i % 2]
            ps = o.shell(seg_, z, zi + 0.1 * u, key, 2)
            kit.mb('veinG', 0.0).prism([(x + 0.12 * u, y * 0.97) for x, y in ps], z, zi + 0.012)       # halka önünden sızan ışık
            seg2 = mirror([(t0 + 0.04, 0.0), (t0 + 0.03, wd * 0.7), (t1 - 0.12, wd * 0.72), (t1 - 0.06, 0.0)])
            o.shell(seg2, zi + 0.1 * u, zi + 0.16 * u, 'shC' if i % 2 else 'shB', 2)
            for s in (-1, 1):                                   # halka başına dallanan damar + kenar ışık kesesi
                a = o.pt((t0 + t1) / 2 - 0.02, s * 0.1)
                o.vein(a[0], a[1], s * 1.5, 0.3 * h * wd, rv, zi + 0.17 * u, 1, o.fit(seg2, 0), 'veinG', -s * 0.06)
                if i % 2 == 0:
                    X, Y = o.pt((t0 + t1) / 2, s * wd * 0.86)
                    o.pod(X, Y, clamp(0.04 * h, 0.34, 0.62), zi + 0.1 * u, 'lamp_soft')
            zt = zi + 0.16 * u
        head = mirror([(0.74, 0.0), (0.76, 0.42), (0.9, 0.34), (0.98, 0.0)])
        ph = o.shell(head, z, zt + 0.02 * u, 'pearl', 2)
        for s in (-1, 1):
            o.eye(0.88, s * 0.2, clamp(0.045 * h, 0.4, 0.7), zt + 0.02 * u, 'glass')
        # kristal omurga: büyük, arkaya yatık, burna doğru büyüyen
        o.crystals(X0 + 0.14 * Lx, X0 + 0.82 * Lx, zt - 0.2 * u, cs * 1.15, 9)
        # kıçta sarmal (nautilus): küçülen bölme küreleri
        sx_, sy_ = o.pt(-0.8, 0)
        for k in range(8):
            a = k * 0.85
            r = clamp(0.1 * h, 0.7, 1.4) * (1 - 0.09 * k)
            R = 0.16 * h * (1 - 0.1 * k)
            kit.mb('pearl' if k % 2 else 'shC', 0.0).sphere(sx_ + R * math.cos(a), sy_ + R * math.sin(a), zt - 0.3 * u, r * 0.55, sz=0.55)
        stern_mouths(6, -0.96, 0.7)
    elif kind == 'nest':
        # çiçek: iki kat taç yaprak + ışıklı göbek + erkek organ keseleri
        for layer, (npet, rr, key, off) in enumerate(((8, 0.97, 'shA', 0.0), (8, 0.7, 'shB', math.pi / 8))):
            for i in range(npet):
                a = off + 2 * math.pi * i / npet
                pet = [(0.16, 0.0), (0.5 * rr, 0.26 * rr), (rr, 0.0), (0.5 * rr, -0.26 * rr)]
                pet = [rot2(x, y, a) for x, y in pet]
                zz = z + 0.07 * u * layer
                pp = o.shell(pet, zz, zz + 0.08 * u, key, 2)
                kit.mb('violet' if layer else 'shC', 0.03, 2).prism(sc(pp, 0.55), zz + 0.08 * u, zz + 0.12 * u)
                a0 = o.pt(0.2 * math.cos(a), 0.2 * math.sin(a))
                a1 = o.pt(rr * 0.86 * math.cos(a), rr * 0.86 * math.sin(a))
                tapered('ov', [a0 + (zz + 0.14 * u,), a1 + (zz + 0.13 * u,)], rv, rv * 0.4, kit.m['veinG'])
        R = 0.17 * min(w, h)
        kit.mb('pearl', 0.03).ring(0, 0, R * 1.2, R * 0.85, z, z + 0.3 * u, 28)
        kit.mb('lamp_soft', 0.0).sphere(0, 0, z + 0.2 * u, R * 0.84, sz=0.5)
        for i in range(6):
            a = 2 * math.pi * i / 6 + 0.3
            o.pod(R * 1.75 * math.cos(a), R * 1.75 * math.sin(a), 0.36, z + 0.24 * u, 'lamp')
    else:   # tower
        # mercan: taban rozeti + gövde + dallanan kollar, uçlarda ışıklı polipler
        ros = [rot2(0.9 * (1 if i % 2 else 0.72), 0, 2 * math.pi * i / 10) for i in range(10)]
        pr_, zt = o.layered(ros, z, dz=0.08, ks=(1.0, 0.7))
        kit.mb('shC', 0.03).cyl(0, 0, 0.6, z, zt + 0.1 * u, 9)
        kit.mb('lamp_soft', 0.0).sphere(0, 0, zt + 0.1 * u, 0.42, sz=0.5)
        for i in range(5):
            a = 2 * math.pi * i / 5 + 0.3
            e = o.pt(0.86 * math.cos(a), 0.86 * math.sin(a))
            m_ = (e[0] * 0.5 + 0.2 * math.cos(a + 1.5), e[1] * 0.5 + 0.2 * math.sin(a + 1.5))
            tapered('br', [(0.4 * math.cos(a), 0.4 * math.sin(a), zt + 0.08 * u), m_ + (zt + 0.06 * u,), e + (zt,)], 0.2, 0.11, kit.m['pearl'])
            kit.mb('lamp', 0.0).sphere(e[0], e[1], zt + 0.02, 0.2)
            for s in (-1, 1):
                b = o.pt(0.62 * math.cos(a + s * 0.42), 0.62 * math.sin(a + s * 0.42))
                tapered('br', [m_ + (zt + 0.06 * u,), b + (zt,)], 0.12, 0.07, kit.m['pearl'])
                kit.mb('veinG', 0.0).sphere(b[0], b[1], zt + 0.02, 0.14)


# ================================================================== giriş

def build(style_key, hid, layout):
    h, w = len(layout), len(layout[0])
    st = STYLES[style_key]
    cls = CLS.get(hid, dict(kind='frigate', eng=2))

    def fn():
        p = P(st.paint, glow=GLOW[style_key], seed=seed_of(hid, style_key) + 31)
        kit = partlib.make_kit(st, p)
        mats2(kit, st)
        rng = random.Random(p.seed)
        if style_key == 'orun':
            orun3(kit, w, h, layout, rng, cls)
        elif style_key == 'kul':
            kul3(kit, w, h, layout, rng, cls)
        else:
            raise ValueError('hulllib3 yalnız kul ve orun')
        kit.finish()
    return w, h, fn
