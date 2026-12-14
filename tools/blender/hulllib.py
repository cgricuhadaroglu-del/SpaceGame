"""Gövde modelleri (3. tur): game/data/hulls/*.json layout'undan, ırk biçim diline göre.

Gövde, parçaların ALTINDA kalan tabandır: orta güverte sakin, karakter kenarda/burunda/kıçta.
Detay boyutu gemiyle ölçeklenir (u), 0,1 hücreden küçük öğe yok.
build(style_key, hid, layout) -> (w, h, build_fn); build_fn orijinde model kurar (burun +X).
"""
import json
import math
import os
import random

from mathutils import Vector

import lib2
import partlib
from lib2 import chamfer_rect, glow_mat, hs_mat, inset_poly, inside, pipe, rot2, tapered
from partlib import M, P, STYLES

DATA = os.environ.get('HULLS', '/mnt/project-files/Uzay/game/data/hulls')


def layouts():
    out = {}
    for f in sorted(os.listdir(DATA)):
        if f.endswith('.json'):
            d = json.load(open(os.path.join(DATA, f)))
            out[d['id']] = d['layout']
    return out


# ------------------------------------------------------------------ 2B yardımcılar

def cell_set(layout):
    h, w = len(layout), len(layout[0])
    return {(c, r) for r in range(h) for c in range(w) if layout[r][c] == '#'}, w, h


def cell_xy(c, r, w, h):
    return (c + 0.5 - w / 2, h / 2 - r - 0.5)


def convex_hull(pts):
    pts = sorted(set(pts))
    def cross(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lo, up = [], []
    for p in pts:
        while len(lo) >= 2 and cross(lo[-2], lo[-1], p) <= 1e-9:
            lo.pop()
        lo.append(p)
    for p in reversed(pts):
        while len(up) >= 2 and cross(up[-2], up[-1], p) <= 1e-9:
            up.pop()
        up.append(p)
    return lo[:-1] + up[:-1]   # saat yönü tersine


def outline(layout, shrink=0.05):
    cs, w, h = cell_set(layout)
    corners = []
    for c, r in cs:
        x, y = cell_xy(c, r, w, h)
        corners += [(x - 0.5, y - 0.5), (x + 0.5, y - 0.5), (x + 0.5, y + 0.5), (x - 0.5, y + 0.5)]
    hull = convex_hull(corners)
    k = 1 - 2 * shrink / max(w, h)
    return [(x * (1 - 2 * shrink / w), y * (1 - 2 * shrink / h)) for x, y in hull]


def chaikin(poly, it=3):
    for _ in range(it):
        out = []
        n = len(poly)
        for i in range(n):
            a, b = poly[i], poly[(i + 1) % n]
            out.append((a[0] * 0.75 + b[0] * 0.25, a[1] * 0.75 + b[1] * 0.25))
            out.append((a[0] * 0.25 + b[0] * 0.75, a[1] * 0.25 + b[1] * 0.75))
        poly = out
    return poly


def resample(poly, seg):
    """Her kenarı ~seg uzunluğunda parçalara böl (köşeler korunur)."""
    out = []
    n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        k = max(1, int(round(L / seg)))
        for j in range(k):
            t = j / k
            out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return out


def simplify(poly, minlen):
    """Çok kısa kenarları at (yuvarlatılmış çokgenlerde kuşak parçaları makul boyda olsun)."""
    out = [poly[0]]
    for p in poly[1:]:
        if math.hypot(p[0] - out[-1][0], p[1] - out[-1][1]) >= minlen:
            out.append(p)
    if len(out) > 3 and math.hypot(out[0][0] - out[-1][0], out[0][1] - out[-1][1]) < minlen:
        out.pop()
    return out


def span_y(poly, x):
    ys = []
    n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]
        if (a[0] - x) * (b[0] - x) <= 0 and abs(a[0] - b[0]) > 1e-9:
            t = (x - a[0]) / (b[0] - a[0])
            ys.append(a[1] + (b[1] - a[1]) * t)
    return (min(ys), max(ys)) if ys else (0.0, 0.0)


def span_x(poly, y):
    xs = []
    n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]
        if (a[1] - y) * (b[1] - y) <= 0 and abs(a[1] - b[1]) > 1e-9:
            t = (y - a[1]) / (b[1] - a[1])
            xs.append(a[0] + (b[0] - a[0]) * t)
    return (min(xs), max(xs)) if xs else (0.0, 0.0)


def scale_poly(poly, sx, sy=None, ox=0.0):
    sy = sx if sy is None else sy
    return [((x - ox) * sx + ox, y * sy) for x, y in poly]


def lerp(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)


def clamp(v, a, b):
    return max(a, min(b, v))


def extra_mats(kit, st):
    kit.m['red'] = M('nav_red', lambda: glow_mat('nav_red', '#ff4a3a', 8.0))
    kit.m['green'] = M('nav_green', lambda: glow_mat('nav_green', '#5aff7a', 8.0))
    kit.m['warm'] = M('nav_warm', lambda: glow_mat('nav_warm', '#ffd27a', 4.0, '#443a2a'))
    kit.m['win'] = M(st.key + 'win', lambda: glow_mat(st.key + 'win', st.glass_glow, 3.0, st.dark))


def seed_of(hid, st):
    return sum(ord(c) * (i + 3) for i, c in enumerate(hid + st)) % 100000


# ------------------------------------------------------------------ ortak: kuşak, güverte, kıç, ışıklar

def belt(kit, pts, d, z0, z1, key_fn, gap=0.03, windows=None, u=1.0, rng=None, jitter=0.0):
    """Dış çizgi boyunca bölümlü zırh kuşağı. key_fn(i, orta_nokta) -> kova. windows: (kova, olasılık)."""
    inner = inset_poly(pts, d)
    n = len(pts)
    for i in range(n):
        p0, p1, q0, q1 = pts[i], pts[(i + 1) % n], inner[i], inner[(i + 1) % n]
        L = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
        if L < 0.12:
            continue
        g = min(0.45, gap / L)
        a, b, c, e = lerp(p0, p1, g), lerp(p0, p1, 1 - g), lerp(q0, q1, 1 - g), lerp(q0, q1, g)
        if jitter and rng:
            k = rng.uniform(0.0, jitter)
            c, e = lerp(c, b, k), lerp(e, a, rng.uniform(0.0, jitter))
        mid = ((p0[0] + p1[0] + q0[0] + q1[0]) / 4, (p0[1] + p1[1] + q0[1] + q1[1]) / 4)
        key = key_fn(i, mid)
        zt = z1 + (rng.uniform(-0.04, 0.05) * u if (jitter and rng) else 0.0)
        kit.mb(key, min(0.05 * u, 0.09), 2).prism([a, b, c, e], z0, zt)
        if windows and key != 'paint' and L > 0.9 * u and (rng is None or rng.random() < windows[1]):
            ang = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
            ws = clamp(0.16 * u, 0.13, 0.4)
            nwin = max(1, min(5, int(L / (ws * 2.2))))
            m0, m1 = lerp(p0, q0, 0.5), lerp(p1, q1, 0.5)
            for j in range(nwin):
                c0 = lerp(m0, m1, (j + 0.5) / nwin * 0.7 + 0.15)
                kit.mb('dark', 0.006, 1).box(c0[0], c0[1], ws * 1.35, ws * 0.85, zt - 0.01, zt + 0.02, ang)
                kit.mb(windows[0], 0.0).box(c0[0], c0[1], ws, ws * 0.5, zt, zt + 0.035, ang)
    return inner


def deck_panels(kit, deck, w, h, z, key='plate', skip=None, rng=None, gap=0.05):
    """Sakin güverte: büyük, düzenli paneller (aradaki ince boşluk mürekkep çizgisi verir)."""
    g = max(1, int(round(min(w, h) / 4.5)))
    x = -w / 2
    while x < w / 2 - 1e-6:
        y = -h / 2
        while y < h / 2 - 1e-6:
            x1, y1 = min(x + g, w / 2), min(y + g, h / 2)
            cs = ((x + gap, y + gap), (x1 - gap, y + gap), (x1 - gap, y1 - gap), (x + gap, y1 - gap))
            if all(inside(deck, *c) for c in cs) and not (skip and skip(x, y, x1, y1)):
                kit.mb(key, 0.02, 2).cbox((x + x1) / 2, (y + y1) / 2, x1 - x - 2 * gap, y1 - y - 2 * gap, z, z + 0.035, 0.06 * g)
            y += g
        x += g


def stern_mounts(kit, poly, w, h, d, u, z0=0.2):
    """Kıçta motor yuvaları: koyu blok + ısı kanatçıkları (motor parçaları üstüne oturur)."""
    x = -w / 2 + d * 0.5 + 0.35 * u
    y0, y1 = span_y(poly, x)
    H = (y1 - y0) - 0.5 * u
    n = clamp(int(round(H / (2.2 * u))), 1, 6)
    bw = clamp(0.9 * u, 0.5, 2.4)
    for i in range(n):
        cy = y0 + 0.25 * u + (i + 0.5) * H / n
        bh = H / n - 0.2 * u
        if bh < 0.3:
            continue
        partlib.rb(kit, 'dark', x, cy, bw, bh, z0, z0 + 0.2 * u, bev=0.04)
        k = max(2, int(bh / (0.3 * u)))
        for j in range(k):
            kit.mb('metal', 0.008, 1).box(x, cy - bh / 2 + (j + 0.5) * bh / k, bw * 0.8, clamp(0.09 * u, 0.1, 0.22), z0 + 0.2 * u, z0 + 0.26 * u)


def nav_lights(kit, poly, w, h, u, z=0.5):
    r = clamp(0.085 * u, 0.1, 0.24)
    x = w / 2 - max(1.2, 0.16 * w)
    y0, y1 = span_y(poly, x)
    kit.mb('red', 0.0).sphere(x, y1 - 0.3 * u, z, r)
    kit.mb('green', 0.0).sphere(x, y0 + 0.3 * u, z, r)
    xs = -w / 2 + 0.25 * u
    kit.mb('warm', 0.0).sphere(xs + 0.1, 0.0, z, r * 0.9)


# ------------------------------------------------------------------ insan: Kehribar (pahlı) ve Mavi (yuvarlak)

def human(kit, w, h, layout, rng, rounded=False):
    u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    poly = outline(layout)
    if rounded:
        poly = simplify(chaikin(poly, 3), 0.25 * u)
    d = clamp(0.14 * min(w, h), 0.42, 1.5)
    zb = 0.2
    kit.mb('base', min(0.07 * u, 0.12), 3).prism(poly, 0.0, zb)
    pts = simplify(poly, clamp(1.3 * u, 0.9, 2.8)) if rounded else resample(poly, clamp(1.5 * u, 1.0, 3.2))
    nose_x = w / 2 - max(1.6, 0.2 * w)

    def key_fn(i, mid):
        if mid[0] > nose_x:
            return 'paint'
        if rounded:
            return 'white' if i % 3 == 0 else 'hull'
        return 'hull' if i % 2 else 'plate'
    inner = belt(kit, pts, d, zb, zb + 0.2 * u, key_fn, gap=0.035 * u, windows=('win', 0.6), u=u, rng=rng)
    deck = inset_poly(pts, d + 0.05)
    kit.mb('hull', 0.03, 2).prism(deck, zb, zb + 0.07)
    zd = zb + 0.07
    sw = clamp(0.09 * h, 0.34, 1.1)                 # omurga kuşağı genişliği
    xs0 = -w / 2 + d + 1.2 * u
    xs1 = min(nose_x - 0.4 * u, w * 0.22)
    deck_panels(kit, deck, w, h, zd, 'plate')
    # imza 1: omurga kuşağı (alçak, sakin) + koyu orta kanal + aralıklı kelepçeler
    if xs1 - xs0 > 1.0:
        kit.mb('paint', 0.02, 2).cbox((xs0 + xs1) / 2, 0, xs1 - xs0, sw, zd + 0.035, zd + 0.075, sw * 0.25)
        kit.mb('dark', 0.01).box((xs0 + xs1) / 2, 0, xs1 - xs0 - sw, sw * 0.22, zd + 0.075, zd + 0.09)
        k = max(2, int((xs1 - xs0) / (1.6 * u)))
        for i in range(k):
            kit.mb('metal', 0.012, 1).box(xs0 + (i + 0.5) * (xs1 - xs0) / k, 0, clamp(0.14 * u, 0.12, 0.3), sw * 0.8, zd + 0.075, zd + 0.11)
    # imza 2: burun amblemi (çift chevron) + sensör kubbesi
    y0, y1 = span_y(deck, nose_x - 0.2 * u)
    hh = (y1 - y0) / 2 * 0.86
    tipx = span_x(deck, 0.0)[1] - 0.15 * u
    cw = clamp(0.5 * u, 0.32, 1.2)
    if hh > 0.5 and tipx - nose_x > 0.4:
        for k, key in enumerate(('paint', 'white')):
            off = k * cw * 1.35
            x_t, x_b = tipx - off, nose_x - 0.3 * u - off
            if x_t - x_b < 0.3:
                continue
            sc = 1 - 0.22 * k
            ch = [(x_b, -hh * sc), (x_t, -hh * sc * 0.18), (x_t, hh * sc * 0.18), (x_b, hh * sc),
                  (x_b - cw, hh * sc), (x_t - cw, hh * sc * 0.14), (x_t - cw, -hh * sc * 0.14), (x_b - cw, -hh * sc)]
            if rounded:
                ch = chaikin(ch, 2)
            # chevron dışbükey değil: iki yarım kanat olarak kur
            half = len(ch) // 2
            top = [(x_b, hh * sc), (x_b - cw, hh * sc), (x_t - cw, 0.0), (x_t, 0.0)]
            bot = [(x_b, -hh * sc), (x_t, 0.0), (x_t - cw, 0.0), (x_b - cw, -hh * sc)]
            zt = zd + (0.1 if k == 0 else 0.07) * u
            kit.mb(key, 0.03, 2).prism(top, zd, zt)
            kit.mb(key, 0.03, 2).prism(bot, zd, zt)
    dr = clamp(0.2 * u, 0.16, 0.5)
    sx = span_x(poly, 0.0)[1] - d * 0.5
    kit.mb('dark', 0.02).cyl(sx, 0, dr * 1.25, zb, zb + 0.24 * u, 20)
    kit.mb('glass', 0.0).sphere(sx, 0, zb + 0.24 * u, dr, sz=0.6)
    if rounded:
        # Mavi imzası: kıç üçte birinde beyaz kuşak + ince boya çizgisi
        xb = -w * 0.2
        y0, y1 = span_y(deck, xb)
        bh = (y1 - y0) - 0.15
        kit.mb('white', 0.015, 2).box(xb, 0, clamp(0.45 * u, 0.3, 1.0), bh, zd + 0.035, zd + 0.07)
        kit.mb('paint', 0.01, 1).box(xb + clamp(0.42 * u, 0.3, 0.9), 0, clamp(0.14 * u, 0.1, 0.3), bh * 0.97, zd + 0.035, zd + 0.065)
    else:
        # Kehribar imzası: kıçta çapraz uyarı şeridi
        xa = -w / 2 + d + 0.25 * u
        partlib.stripes(kit, xa, -sw * 0.9, xa + 0.8 * u, sw * 0.9, zd + 0.04, n=4, a='paint', b='black')
    stern_mounts(kit, poly, w, h, d, u, zb)
    nav_lights(kit, poly, w, h, u, zb + 0.24 * u)


# ------------------------------------------------------------------ korsan: kaynaklı hurda + diken + diş

def korsan(kit, w, h, layout, rng):
    u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    poly = outline(layout)
    d = clamp(0.15 * min(w, h), 0.45, 1.6)
    zb = 0.2
    kit.mb('base', min(0.06 * u, 0.1), 2).prism(poly, 0.0, zb)
    pts = resample(poly, clamp(1.25 * u, 0.9, 2.8))
    keys = ('hull', 'plate', 'metal', 'dark', 'hull', 'paint', 'plate')

    def key_fn(i, mid):
        return keys[rng.randrange(len(keys))]
    belt(kit, pts, d, zb, zb + 0.2 * u, key_fn, gap=0.05 * u, u=u, rng=rng, jitter=0.35)
    # dikenler: her iki kuşak ekleminden biri, dışa (pay içinde) ve geriye
    n = len(pts)
    cx = sum(p[0] for p in pts) / n
    for i in range(0, n, 2):
        p = Vector(pts[i])
        out = (p - Vector((cx, 0))).normalized()
        if p.x > w / 2 - 0.3:
            continue
        base = p - out * 0.3 * u
        tip = p + out * 0.17 + Vector((-0.25 * u, 0))
        tip.x = clamp(tip.x, -w / 2 - 0.15, w / 2 + 0.15)
        tip.y = clamp(tip.y, -h / 2 - 0.17, h / 2 + 0.17)
        kit.mb('metal', 0.0).shard((base.x, base.y, zb + 0.1 * u), (tip.x, tip.y, zb + 0.06), clamp(0.11 * u, 0.1, 0.26), 4)
    deck = inset_poly(pts, d + 0.05)
    kit.mb('dark', 0.03, 2).prism(deck, zb, zb + 0.06)
    zd = zb + 0.06
    miss = set()
    deck_panels(kit, deck, w, h, zd, 'hull', skip=lambda x0, y0, x1, y1: rng.random() < 0.14)
    # imza 1: gövdeyi çapraz kesen kırmızı pençe izi (üç paralel şerit)
    L = min(h * 0.62, w * 0.5)
    for k in (-1, 0, 1):
        ox = -w * 0.08 + k * clamp(0.55 * u, 0.4, 1.3)
        kit.mb('paint', 0.015, 1).box(ox, 0, clamp(0.2 * u, 0.16, 0.5), L * (1.0 - 0.18 * abs(k)), zd + 0.035, zd + 0.06, math.radians(-32))
    # imza 2: burunda beyaz diş sırası
    nx = span_x(poly, 0.0)[1]
    xt = nx - d * 0.75
    y0, y1 = span_y(poly, xt)
    k = max(3, int((y1 - y0) / (0.55 * u)))
    for i in range(k):
        yy = y0 + (i + 0.5) * (y1 - y0) / k
        if abs(yy) > (y1 - y0) / 2 - 0.3 * u:
            continue
        kit.mb('white', 0.0).shard((xt - 0.2 * u, yy, zb + 0.22 * u), (min(xt + 0.55 * u, nx - 0.02), yy, zb + 0.1), clamp(0.15 * u, 0.12, 0.36), 4)
    # kaynaklı yamalar (perçinli), asimetrik
    for _ in range(clamp(int(w * h / 22), 1, 7)):
        px, py = rng.uniform(-w * 0.3, w * 0.2), rng.uniform(-h * 0.28, h * 0.28)
        pw, ph = rng.uniform(0.8, 1.6) * u, rng.uniform(0.5, 0.9) * u
        if not all(inside(deck, px + sx * pw * 0.6, py + sy * ph * 0.6) for sx in (-1, 1) for sy in (-1, 1)):
            continue
        ang = rng.uniform(-0.3, 0.3)
        kit.mb(rng.choice(('metal', 'plate', 'paint')), 0.02, 1).box(px, py, pw, ph, zd + 0.035, zd + 0.075, ang)
        for sx in (-1, 1):
            for sy in (-1, 1):
                rx, ry = rot2(sx * pw * 0.4, sy * ph * 0.36, ang)
                kit.mb('rivet', 0.0).cyl(px + rx, py + ry, clamp(0.05 * u, 0.05, 0.1), zd + 0.075, zd + 0.11, 8)
    stern_mounts(kit, poly, w, h, d, u, zb)
    r = clamp(0.085 * u, 0.1, 0.22)
    kit.mb('red', 0.0).sphere(nx - d * 0.4, 0, zb + 0.24 * u, r * 1.2)


# ------------------------------------------------------------------ Orun: akıcı kabuk + damar + kristal sırt

def orun(kit, w, h, layout, rng):
    u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    poly = simplify(chaikin(outline(layout), 4), 0.12 * u)
    zb = 0.18
    kit.mb('base', min(0.09 * u, 0.14), 3).prism(poly, 0.0, zb)
    seam = scale_poly(poly, 0.955, 0.94)
    kit.mb('lamp_soft', 0.0).prism(seam, zb, zb + 0.025)                  # kabuk altından sızan ışık halkası
    sh1 = scale_poly(poly, 0.9, 0.86)
    kit.mb('hull', min(0.1 * u, 0.16), 3).prism(sh1, zb, zb + 0.16 * u)
    sh2 = scale_poly(poly, 0.74, 0.62, ox=-w * 0.04)
    z2 = zb + 0.16 * u
    kit.mb('plate', min(0.07 * u, 0.12), 3).prism(sh2, z2, z2 + 0.06)          # sakin orta güverte
    # damarlar: omurgadan dış kabuğa, geriye taranmış (yaprak gibi)
    n = clamp(int(w / (1.5 * u)), 3, 12)
    rv = clamp(0.065 * u, 0.06, 0.16)
    for i in range(n):
        x = -w * 0.36 + (i + 0.5) * (w * 0.72) / n
        for s in (-1, 1):
            y0, y1 = span_y(sh1, x - 0.5 * u)
            ye = (y1 if s > 0 else y0) * 0.93
            ys = span_y(sh2, x)
            ya = (ys[1] if s > 0 else ys[0]) * 1.0
            tapered('vein', [(x, ya, z2 + 0.02), (x - 0.25 * u, (ya + ye) / 2, z2 + 0.04 * u), (x - 0.6 * u, ye, zb + 0.14 * u)], rv, rv * 0.4, kit.m['metal'])
            kit.mb('lamp', 0.0).sphere(x - 0.6 * u, ye, zb + 0.15 * u, rv * 1.1)
    # imza 1: kristal sırt (orta hat boyunca geriye yatık kıymıklar, öne doğru büyür)
    k = clamp(int(w / (1.3 * u)), 3, 11)
    for i in range(k):
        x = -w * 0.3 + (i + 0.5) * (w * 0.55) / k
        L = clamp((0.45 + 0.4 * i / k) * u, 0.3, 1.6)
        kit.mb('crystal', 0.0).shard((x, 0, z2 + 0.05), (x - L, rng.uniform(-0.1, 0.1) * u, z2 + 0.05 + L * 0.55), clamp(0.17 * u, 0.12, 0.42), 6, rng.random())
    # imza 2: burun kristal tacı
    nx = span_x(poly, 0.0)[1]
    for j in range(5):
        a = (j - 2) * 0.42
        L = clamp(0.75 * u, 0.4, 1.7) * (1.0 - 0.14 * abs(j - 2))
        bx = nx - clamp(1.1 * u, 0.7, 2.4)
        tx = min(bx + L * math.cos(a), nx + 0.12)
        kit.mb('crystal', 0.0).shard((bx, math.sin(a) * 0.5 * u, zb + 0.12 * u), (tx, math.sin(a) * L * 1.1, zb + 0.2 * u), clamp(0.14 * u, 0.1, 0.36), 6, 0.2 * j)
    # kıç: iki-üç yuvarlak ışık ağzı
    xe = -w / 2 + clamp(0.7 * u, 0.5, 1.5)
    y0, y1 = span_y(sh1, xe)
    m = clamp(int((y1 - y0) / (2.0 * u)), 1, 5)
    for i in range(m):
        cy = y0 + (i + 0.5) * (y1 - y0) / m
        rr = clamp(0.3 * u, 0.22, 0.7)
        kit.mb('metal', 0.02).ring(xe, cy, rr, rr * 0.62, zb + 0.16 * u, zb + 0.22 * u, 24)
        kit.mb('lamp', 0.0).sphere(xe, cy, zb + 0.17 * u, rr * 0.6, sz=0.5)


# ------------------------------------------------------------------ Kül: uzun bıçak plakalar + kor çatlak + kristal

def kul_mats(kit):
    from models2 import ash_mat
    kit.m['core'] = M('kul_core', lambda: glow_mat('kul_core', '#ff3a8a', 0.4, '#3a0f26'))
    kit.m['under'] = M('kul_under', lambda: ash_mat('kul_under', '#1e191d', '#3a3238', crack=0))
    kit.m['shell'] = M('kul_shell', lambda: ash_mat('kul_shell', '#3e373d', '#8a7e86', crack=0.8))
    kit.m['shell2'] = M('kul_shell2', lambda: ash_mat('kul_shell2', '#574d55', '#a89aa4', crack=0.5, crack_scale=1.1))
    kit.m['bone'] = M('kul_bone', lambda: ash_mat('kul_bone', '#8a7f78', '#cfc4b8', crack=0))
    kit.m['hot'] = M('kul_hot', lambda: lib2.crystal_mat('kul_hot', '#8a2f66', '#ffc0e0', 3.0))
    kit.m['cry'] = M('kul_cry', lambda: lib2.crystal_mat('kul_cry', '#5a1f46', '#ff6ab0', 1.4))


def kul(kit, w, h, layout, rng):
    kul_mats(kit)
    u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    poly = outline(layout)
    zb = 0.14
    kit.mb('under', min(0.06 * u, 0.1), 2).prism(scale_poly(poly, 0.97, 0.95), 0.0, zb)
    kit.mb('core', 0.0).prism(scale_poly(poly, 0.8, 0.7), zb, zb + 0.02)
    # uzun, bıçak gibi plakalar: orta hattan dış kenara, güçlü geriye tarama; iki yan yarım adım kaydırılmış (asimetri)
    n = clamp(int(round(w / (2.3 * u))), 3, 9)
    step = (w * 0.86) / n
    nx = span_x(poly, 0.0)[1]
    for s in (-1, 1):
        for i in range(n):
            x = -w * 0.43 + (i + 0.5 + (0.28 if s > 0 else -0.1)) * step
            if x > nx - 0.6 * u:
                continue
            y0, y1 = span_y(poly, x - step * 0.55)
            yt = (y1 if s > 0 else y0) * rng.uniform(0.9, 0.99)
            if abs(yt) < 0.4:
                continue
            chord = step * rng.uniform(1.25, 1.6)
            xr = min(x + chord * 0.55, nx - 0.3 * u)
            xtip = max(x - step * rng.uniform(0.75, 1.1), -w / 2 + 0.05)
            z0 = zb + 0.02 + i * 0.045 * u
            zt = z0 + 0.14 * u
            # bıçak: kök orta hatta geniş, uç sivri
            blade = [(xr, s * 0.04), (x + chord * 0.12, yt * 0.5), (xtip + chord * 0.16, yt * 0.9), (xtip, yt),
                     (xtip + chord * 0.3, yt * 0.55), (x - chord * 0.2, s * 0.04)]
            key = 'shell' if (i + (s > 0)) % 2 == 0 else 'shell2'
            kit.mb(key, min(0.05 * u, 0.09), 2).prism(blade, z0, zt)
            # bıçak sırtı: ince açık kenar (keskin ağız hissi)
            edge = [(xr - chord * 0.1, s * 0.12), (x + chord * 0.08, yt * 0.48), (xtip + chord * 0.2, yt * 0.86),
                    (xtip + chord * 0.3, yt * 0.72), (x + chord * 0.02, yt * 0.36)]
            kit.mb('shell2' if key == 'shell' else 'shell', 0.02, 1).prism(edge, zt, zt + 0.04 * u)
    # omurga: uzun kemik bıçak (sakin orta hat)
    xs0, xs1 = -w * 0.4, nx - 0.9 * u
    bw = clamp(0.3 * u, 0.24, 0.7)
    zs = zb + 0.02 + n * 0.045 * u + 0.14 * u
    kit.mb('bone', min(0.05 * u, 0.08), 2).prism([(xs1, 0), (xs1 - 1.2 * u, bw), (xs0 + 0.6 * u, bw * 0.7), (xs0, 0), (xs0 + 0.6 * u, -bw * 0.7), (xs1 - 1.2 * u, -bw)], zs - 0.04, zs + 0.05 * u)
    # imza 1: burunda tek uzun kor mızrak + iki yan kıymık
    L = clamp(1.6 * u, 0.9, 3.4)
    kit.mb('hot', 0.0).shard((nx - L, 0, zs), (nx + 0.1, 0.03 * u, zs + 0.1 * u), clamp(0.26 * u, 0.2, 0.6), 6, 0.3)
    for s in (-1, 1):
        kit.mb('cry', 0.0).shard((nx - L * 0.9, s * 0.2 * u, zs - 0.03), (nx - L * 0.25, s * 0.75 * u, zs + 0.05 * u), clamp(0.15 * u, 0.12, 0.36), 6, 0.1)
    # imza 2: tek yanda (asimetrik) büyük kristal salkımı
    cx, cy = -w * 0.12, span_y(poly, -w * 0.12)[1] * 0.45
    for j in range(6):
        a = rng.uniform(0, 6.28)
        Lc = rng.uniform(0.5, 1.0) * u
        kit.mb('hot' if j == 0 else 'cry', 0.0).shard((cx + rng.uniform(-0.1, 0.1) * u, cy + rng.uniform(-0.1, 0.1) * u, zs),
                                                      (cx + Lc * math.cos(a) * 0.6 - 0.25 * u, cy + Lc * math.sin(a) * 0.6, zs + Lc * 0.8), clamp(0.15 * u, 0.12, 0.4), 6, rng.random())
    # kıç: kor ağızlar
    xe = -w / 2 + clamp(0.55 * u, 0.45, 1.2)
    y0, y1 = span_y(poly, xe)
    m = clamp(int((y1 - y0) / (1.8 * u)), 1, 5)
    for i in range(m):
        cyy = y0 + (i + 0.5) * (y1 - y0) / m
        rr = clamp(0.3 * u, 0.22, 0.7)
        kit.mb('under', 0.03).cyl(xe, cyy, rr * 1.15, 0.05, zb + 0.14 * u, 16)
        kit.mb('lamp', 0.0).sphere(xe - rr * 0.1, cyy, zb + 0.13 * u, rr * 0.7, sz=0.35)


# ------------------------------------------------------------------ Sayıcılar (orgu): dama küp bloklar + kırmızı tarama

def orgu(kit, w, h, layout, rng):
    cs, _, _ = cell_set(layout)
    u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    b = max(1, int(round(min(w, h) / 5.0)))
    zb = 0.14
    gap = clamp(0.05 * b, 0.05, 0.14)
    nbx, nby = math.ceil(w / b), math.ceil(h / b)
    filled = {}
    for i in range(nbx):
        for j in range(nby):
            cells = [(c, r) for c in range(i * b, min(w, (i + 1) * b)) for r in range(j * b, min(h, (j + 1) * b))]
            got = [c for c in cells if c in cs]
            if len(got) * 2 >= len(cells) and got:
                filled[(i, j)] = (min(c for c, _ in got), max(c for c, _ in got) + 1, min(r for _, r in got), max(r for _, r in got) + 1)
    for (i, j), (c0, c1, r0, r1) in filled.items():
        x0, x1 = c0 - w / 2, c1 - w / 2
        y1, y0 = h / 2 - r0, h / 2 - r1
        rim = any((i + di, j + dj) not in filled for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        white = (i + j) % 2 == 0
        kit.mb('base', 0.03).box((x0 + x1) / 2, (y0 + y1) / 2, x1 - x0 - 0.04, y1 - y0 - 0.04, 0.0, zb)
        zt = zb + (0.1 + 0.07 * ((i * 7 + j * 3) % 3)) * u if rim else zb + 0.08
        kit.mb('plate' if white else 'black', min(0.04 * b, 0.07), 2).box((x0 + x1) / 2, (y0 + y1) / 2, x1 - x0 - 2 * gap, y1 - y0 - 2 * gap, zb, zt)
        if rim and not white:
            # siyah kenar bloklarında kırmızı durum ışığı
            kit.mb('lamp', 0.0).box((x0 + x1) / 2, (y0 + y1) / 2, clamp(0.16 * b, 0.12, 0.4), clamp(0.16 * b, 0.12, 0.4), zt, zt + 0.02)
    poly = outline(layout)
    # imza 1: orta hat boyunca kırmızı tarama çizgisi (kesik kesik)
    x0, x1 = span_x(poly, 0.0)
    x0, x1 = x0 + 0.5 * b, x1 - 0.5 * b
    k = max(2, int((x1 - x0) / (0.9 * b)))
    sw = clamp(0.1 * b, 0.1, 0.3)
    for i in range(k):
        if i % 3 == 2:
            continue
        kit.mb('lamp', 0.0).box(x0 + (i + 0.5) * (x1 - x0) / k, 0, (x1 - x0) / k * 0.8, sw, zb + 0.08, zb + 0.1)
    # imza 2: burunda tek kırmızı göz (siyah halka içinde)
    ex = x1 + 0.1 * b
    rr = clamp(0.3 * b, 0.22, 0.9)
    zt = zb + 0.26 * u
    kit.mb('black', 0.02).cyl(ex, 0, rr, zb, zt, 8)
    kit.mb('plate', 0.012).ring(ex, 0, rr * 0.78, rr * 0.55, zt, zt + 0.03, 16)
    kit.mb('lamp', 0.0).sphere(ex, 0, zt, rr * 0.5, sz=0.5)


# ------------------------------------------------------------------ giriş

BUILDERS = {
    'kehribar': lambda kit, w, h, lay, rng: human(kit, w, h, lay, rng, False),
    'mavi': lambda kit, w, h, lay, rng: human(kit, w, h, lay, rng, True),
    'korsan': korsan, 'orun': orun, 'kul': kul, 'orgu': orgu,
}
GLOW = {'kehribar': '#9fd8ff', 'mavi': '#bfe6ff', 'korsan': '#ff7a5a', 'orun': '#7fffd8', 'kul': '#ff7ab8', 'orgu': '#ff5a48'}


def build(style_key, hid, layout):
    h, w = len(layout), len(layout[0])
    st = STYLES[style_key]

    def fn():
        p = P(st.paint, glow=GLOW[style_key], seed=seed_of(hid, style_key))
        kit = partlib.make_kit(st, p)
        extra_mats(kit, st)
        BUILDERS[style_key](kit, w, h, layout, random.Random(p.seed))
        kit.finish()
    return w, h, fn
