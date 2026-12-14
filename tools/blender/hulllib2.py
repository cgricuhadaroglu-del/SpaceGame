"""Gövde modelleri, 2. tasarım turu: her gövde SINIFI kendi ana formuna/işlevine sahip.

build(style_key, hid, layout) -> (w, h, build_fn). Burun +X. Dış çizgi layout dolu hücrelerini kapsar,
ek formlar (kanat, etek, kıskaç) yalnız sınır kutusunun boş köşelerinde (+0,2 hücre pay).
Detay hiyerarşisi: ana form -> kuşak/üst yapı/modül -> kapak, ızgara, perçin, boru, pencere, ışık.
"""
import math
import random

from mathutils import Vector

import lib2
import partlib
from lib2 import glow_mat, hs_mat, inset_poly, inside, pipe, rot2, tapered
from partlib import M, P, STYLES
from hulllib import (belt, cell_set, chaikin, clamp, convex_hull, deck_panels, layouts, lerp, outline, resample,
                     scale_poly, seed_of, simplify, span_x, span_y)

# sınıf özellikleri: kind = ana form, eng = motor bloğu sayısı
CLS = {
    'hull_scout': dict(kind='scout', eng=1), 'hull_interceptor': dict(kind='interceptor', eng=1),
    'hull_drone': dict(kind='drone', eng=1), 'hull_corvette': dict(kind='corvette', eng=2),
    'hull_frigate': dict(kind='frigate', eng=2), 'hull_destroyer': dict(kind='destroyer', eng=2),
    'hull_freighter': dict(kind='freighter', eng=2), 'hull_hauler': dict(kind='hauler', eng=2),
    'hull_miner': dict(kind='miner', eng=2), 'hull_cruiser': dict(kind='cruiser', eng=3),
    'hull_carrier': dict(kind='carrier', eng=4), 'hull_battleship': dict(kind='battleship', eng=4),
    'hull_dreadnought': dict(kind='dreadnought', eng=6), 'hull_nest': dict(kind='nest', eng=3),
    'hull_tower': dict(kind='tower', eng=2),
}
WAR = ('interceptor', 'corvette', 'frigate', 'destroyer', 'cruiser', 'battleship', 'dreadnought')
GLOW = {'kehribar': '#9fd8ff', 'mavi': '#bfe6ff', 'korsan': '#ff7a5a', 'orun': '#7fffd8', 'kul': '#ff7ab8', 'orgu': '#ff5a48'}


def area(p):
    return 0.5 * sum(p[i - 1][0] * p[i][1] - p[i][0] * p[i - 1][1] for i in range(len(p)))


def centroid(p):
    return (sum(q[0] for q in p) / len(p), sum(q[1] for q in p) / len(p))


def clip(poly, px, py, nx, ny):
    """Dışbükey çokgeni yarı düzlemle kes: (q-p).n >= 0 kalan."""
    out = []
    n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]
        da = (a[0] - px) * nx + (a[1] - py) * ny
        db = (b[0] - px) * nx + (b[1] - py) * ny
        if da >= 0:
            out.append(a)
        if da * db < 0:
            t = da / (da - db)
            out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return out


def ellipse(cx, cy, a, b, n=28, rot=0.0):
    return [(cx + rot2(a * math.cos(2 * math.pi * i / n), b * math.sin(2 * math.pi * i / n), rot)[0],
             cy + rot2(a * math.cos(2 * math.pi * i / n), b * math.sin(2 * math.pi * i / n), rot)[1]) for i in range(n)]


def mats2(kit, st):
    s = st.key
    kit.m['red'] = M('nav_red', lambda: glow_mat('nav_red', '#ff4a3a', 9.0))
    kit.m['green'] = M('nav_green', lambda: glow_mat('nav_green', '#5aff7a', 9.0))
    kit.m['warm'] = M('nav_warm', lambda: glow_mat('nav_warm', '#ffd27a', 5.0, '#443a2a'))
    kit.m['win'] = M(s + 'win2', lambda: glow_mat(s + 'win2', st.glass_glow, 4.0, st.dark))
    kit.m['eng'] = M(s + 'engglow', lambda: glow_mat(s + 'engglow', '#ffb45a' if s in ('kehribar', 'korsan') else st.glass_glow, 2.5, st.dark))
    kit.m['pure'] = M('purewhite', lambda: hs_mat('purewhite', '#f4f6f8', var=0.03, wear='#ffffff', wear_amt=0.3, grime='#8a96a4', grime_amt=0.25))
    kit.m['rust'] = M('rust', lambda: hs_mat('rust', '#96583a', var=0.1, wear='#c9a184', grime='#3a2218', grime_amt=0.7))
    kit.m['steel'] = M('steel2', lambda: hs_mat('steel2', '#7c8288', var=0.08, wear='#c8ccd0', grime='#2a2622', grime_amt=0.6, metal=0.6, rough=0.45))
    kit.m['bio'] = M(s + 'bio', lambda: glow_mat(s + 'bio', '#3fe0b0', 0.55, '#1f6a58'))
    kit.m['veinm'] = M(s + 'veinm', lambda: hs_mat(s + 'veinm', '#c8f4e2', var=0.04, wear='#ffffff', wear_amt=0.3, grime_amt=0.2))
    kit.m['deckd'] = M(s + 'deckd', lambda: hs_mat(s + 'deckd', st.dark, var=0.05, wear=st.metal, wear_amt=0.5, grime_amt=0.3))


class Ctx:
    pass


# ================================================================== ortak detay parçaları

def seam(c, x0, y0, x1, y1, wd=None):
    wd = wd or clamp(0.05 * c.u, 0.045, 0.1)
    L = math.hypot(x1 - x0, y1 - y0)
    c.kit.mb('black', 0.0).box((x0 + x1) / 2, (y0 + y1) / 2, L, wd, c.zd + 0.03, c.zd + 0.042, math.atan2(y1 - y0, x1 - x0))


def hatch(c, x, y, s, rot=0.0, key='plate', z=None):
    z = c.zd + 0.035 if z is None else z
    c.kit.mb('dark', 0.01, 1).cbox(x, y, s * 1.18, s * 0.92, z, z + 0.02, s * 0.14, rot)
    c.kit.mb(c.K(key), 0.02, 2).cbox(x, y, s, s * 0.74, z, z + 0.05, s * 0.12, rot)
    hx, hy = rot2(s * 0.3, 0, rot)
    c.kit.mb('rivet', 0.0).cyl(x + hx, y + hy, clamp(s * 0.08, 0.045, 0.1), z + 0.05, z + 0.08, 8)
    c.kit.mb('rivet', 0.0).cyl(x - hx, y - hy, clamp(s * 0.08, 0.045, 0.1), z + 0.05, z + 0.08, 8)


def grille(c, x, y, sx, sy, n=None, rot=0.0, z=None, glow=False):
    z = c.zd + 0.035 if z is None else z
    c.kit.mb('dark', 0.012, 1).box(x, y, sx, sy, z, z + 0.03, rot)
    if glow:
        c.kit.mb('eng', 0.0).box(x, y, sx * 0.86, sy * 0.8, z + 0.03, z + 0.036, rot)
    n = n or max(3, int(sx / clamp(0.2 * c.u, 0.16, 0.4)))
    for i in range(n):
        ox, oy = rot2(-sx / 2 + (i + 0.5) * sx / n, 0, rot)
        c.kit.mb('metal', 0.008, 1).box(x + ox, y + oy, sx / n * 0.45, sy * 0.88, z + 0.03, z + 0.06, rot)


def win_row(c, x0, y0, x1, y1, n, z, ws=None):
    ws = ws or clamp(0.15 * c.u, 0.13, 0.34)
    ang = math.atan2(y1 - y0, x1 - x0)
    for i in range(n):
        t = (i + 0.5) / n
        x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        c.kit.mb('dark', 0.006, 1).box(x, y, ws * 1.3, ws * 0.8, z - 0.006, z + 0.012, ang)
        c.kit.mb('win', 0.0).box(x, y, ws, ws * 0.5, z, z + 0.022, ang)


def rivrow(c, x0, y0, x1, y1, z, step=None):
    step = step or clamp(0.32 * c.u, 0.26, 0.6)
    r = clamp(0.045 * c.u, 0.042, 0.09)
    L = math.hypot(x1 - x0, y1 - y0)
    n = max(1, int(L / step))
    mb = c.kit.mb('rivet', 0.0)
    for i in range(n + 1):
        t = i / n
        mb.cyl(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, r, z, z + 0.03, 8)


def barbette(c, x, y, r, z=None, key='metal'):
    """Silah yatağı: zırh halkası + koyu çukur + cıvata çemberi."""
    z = c.zd + 0.035 if z is None else z
    c.kit.mb(c.K(key), 0.02, 2).ring(x, y, r, r * 0.72, z, z + 0.09 * c.u, 24)
    c.kit.mb('dark', 0.01, 1).cyl(x, y, r * 0.72, z, z + 0.03, 20)
    for i in range(8):
        a = i * math.pi / 4 + 0.39
        c.kit.mb('rivet', 0.0).cyl(x + r * 0.86 * math.cos(a), y + r * 0.86 * math.sin(a), clamp(r * 0.07, 0.04, 0.1), z + 0.09 * c.u, z + 0.09 * c.u + 0.03, 8)


def tier(c, x, y, sx, sy, z0, hh, key='plate', windows=True, ch=None, lamp=None):
    """Üst yapı katı: pahlı blok + kenar perçini + yan pencere sırası."""
    ch = min(sx, sy) * 0.16 if ch is None else ch
    if c.round:
        pts = chaikin(lib2.chamfer_rect(sx, sy, min(sx, sy) * 0.3), 2)
        c.kit.mb(c.K(key), 0.03, 2).prism(pts, z0, z0 + hh, x, y)
    else:
        c.kit.mb(c.K(key), 0.03, 2).cbox(x, y, sx, sy, z0, z0 + hh, ch)
    zt = z0 + hh
    if windows and sx > 1.2 * c.u:
        n = clamp(int(sx / (0.5 * c.u)), 2, 9)
        for s in (-1, 1):
            win_row(c, x - sx * 0.36, y + s * (sy / 2 - 0.16 * c.u), x + sx * 0.36, y + s * (sy / 2 - 0.16 * c.u), n, zt)
    return zt


def tank(c, x0, x1, y, r, key='plate'):
    """Yatay tank: kapsül + bantlar."""
    z = c.zd + r * 0.75
    c.kit.mb(c.K(key), 0.0).tube((x0 + r, y, z), (x1 - r, y, z), r, 16)
    c.kit.mb(c.K(key), 0.0).sphere(x0 + r, y, z, r)
    c.kit.mb(c.K(key), 0.0).sphere(x1 - r, y, z, r)
    n = max(2, int((x1 - x0) / (1.1 * c.u)))
    for i in range(n):
        xx = x0 + (i + 0.5) * (x1 - x0) / n
        c.kit.mb('metal', 0.0).tube((xx - 0.05 * c.u, y, z), (xx + 0.05 * c.u, y, z), r * 1.07, 16)


def spine(c, x0, x1, sw, key='paint', glow=False):
    zd, u = c.zd, c.u
    if x1 - x0 < 0.8:
        return
    c.kit.mb(c.K(key), 0.02, 2).cbox((x0 + x1) / 2, 0, x1 - x0, sw, zd + 0.035, zd + 0.075, sw * 0.25)
    c.kit.mb('dark', 0.01, 1).box((x0 + x1) / 2, 0, x1 - x0 - sw, sw * 0.26, zd + 0.075, zd + 0.09)
    if glow:
        c.kit.mb('eng', 0.0).box((x0 + x1) / 2, 0, x1 - x0 - sw * 1.4, sw * 0.1, zd + 0.09, zd + 0.096)
    k = max(2, int((x1 - x0) / (1.5 * u)))
    for i in range(k):
        c.kit.mb('metal', 0.012, 1).box(x0 + (i + 0.5) * (x1 - x0) / k, 0, clamp(0.14 * u, 0.12, 0.3), sw * 0.84, zd + 0.075, zd + 0.115)


def chevron(c, x_t, hh, cw, key, zt, sweep=None):
    """Tek chevron (iki kanat); uç x_t'de, kanatlar geriye."""
    sweep = sweep if sweep is not None else hh * 1.1
    top = [(x_t - sweep, hh), (x_t - sweep - cw, hh), (x_t - cw, 0.0), (x_t, 0.0)]
    bot = [(x_t - sweep, -hh), (x_t, 0.0), (x_t - cw, 0.0), (x_t - sweep - cw, -hh)]
    c.kit.mb(c.K(key), 0.03, 2).prism(top, c.zd + 0.035, zt)
    c.kit.mb(c.K(key), 0.03, 2).prism(bot, c.zd + 0.035, zt)


def number(c, x, y, s):
    """Gövde numarası: boyalı blok rakam hissi (3 hane)."""
    pat = ((1, 1, 1, 0, 1, 1, 1), (0, 1, 0, 0, 1, 0, 0), (1, 1, 0, 1, 1, 0, 1))
    for d, p in enumerate(pat):
        for k in range(3):
            if p[k * 2] or k == 1:
                c.kit.mb('pure' if c.style != 'korsan' else 'white', 0.0).box(x + d * s * 0.8, y + (k - 1) * s * 0.42, s * (0.55 if p[k * 2] else 0.2), s * 0.2, c.zd + 0.036, c.zd + 0.05)


def fin(c, side, xa, xb, xt, key='hull', z1=None, pad=0.14):
    """Sınır kutusunun boş köşesinde kanat/etek: gövde kenarındaki xa..xb kirişinden dış uca (xt)."""
    w, h = c.w, c.h
    ya = span_y(c.poly, xa)
    yb = span_y(c.poly, xb)
    ya = ya[1] if side > 0 else ya[0]
    yb = yb[1] if side > 0 else yb[0]
    yt = side * (h / 2 + pad)
    if abs(yt) - min(abs(ya), abs(yb)) < 0.45:
        return False
    xt = clamp(xt, -w / 2 - 0.1, w / 2 + 0.1)
    z1 = z1 or c.zb + 0.1 * c.u
    pts = [(xa, ya * 0.9), (xb, yb * 0.9), (xt + (xb - xa) * 0.22, yt), (xt, yt)]
    c.kit.mb(c.K(key), 0.04, 2).prism(pts, 0.03, z1)
    # kanat ucu boyası + kiriş
    tip = [lerp(pts[0], pts[3], 0.72), lerp(pts[1], pts[2], 0.72), pts[2], pts[3]]
    c.kit.mb(c.K('paint'), 0.02, 1).prism(tip, z1, z1 + 0.03)
    m0, m1 = lerp(pts[0], pts[1], 0.5), lerp(pts[3], pts[2], 0.5)
    c.kit.mb('metal', 0.01, 1).box((m0[0] + m1[0]) / 2, (m0[1] + m1[1]) / 2, math.hypot(m1[0] - m0[0], m1[1] - m0[1]) * 0.62,
                                   clamp(0.1 * c.u, 0.08, 0.2), z1, z1 + 0.035, math.atan2(m1[1] - m0[1], m1[0] - m0[0]))
    return True


def engines(c, n):
    """Kıç motor blokları: zırhlı yuva + ısı kanatçıkları + sıcak ışıma şeridi."""
    w, u, zb = c.w, c.u, c.zb
    x = -w / 2 + c.d * 0.5 + 0.4 * u
    y0, y1 = span_y(c.poly, x)
    H = (y1 - y0) - 0.5 * u
    bw = clamp(1.0 * u, 0.55, 2.6)
    n = max(1, min(n, int(H / 0.8)))
    for i in range(n):
        cy = y0 + 0.25 * u + (i + 0.5) * H / n
        bh = H / n - clamp(0.22 * u, 0.12, 0.5)
        if bh < 0.3:
            continue
        partlib.rb(c.kit, 'dark', x, cy, bw, bh, zb, zb + 0.22 * u, bev=0.04)
        c.kit.mb(c.K('metal'), 0.015, 1).box(x + bw * 0.42, cy, bw * 0.14, bh * 0.92, zb + 0.22 * u, zb + 0.27 * u)
        c.kit.mb('eng', 0.0).box(x - bw * 0.36, cy, bw * 0.16, bh * 0.7, zb + 0.22 * u, zb + 0.228 * u)
        k = max(2, int(bh / (0.3 * u)))
        for j in range(k):
            c.kit.mb('metal', 0.008, 1).box(x + bw * 0.03, cy - bh / 2 + (j + 0.5) * bh / k, bw * 0.5, clamp(0.09 * u, 0.09, 0.22), zb + 0.22 * u, zb + 0.27 * u)


def nav(c, z=None):
    u, w = c.u, c.w
    z = z or c.zb + 0.24 * u
    r = clamp(0.1 * u, 0.13, 0.28)
    x = w / 2 - max(1.2, 0.16 * w)
    y0, y1 = span_y(c.poly, x)
    for key, yy in (('red', y1 - 0.32 * u), ('green', y0 + 0.32 * u)):
        c.kit.mb('dark', 0.0).cyl(x, yy, r * 1.35, z - 0.05, z, 12)
        c.kit.mb(key, 0.0).sphere(x, yy, z, r)
    xs = -w * 0.18
    y0, y1 = span_y(c.poly, xs)
    for yy in (y1 - 0.3 * u, y0 + 0.3 * u):
        c.kit.mb('warm', 0.0).sphere(xs, yy, z, r * 0.8)


def cab(c, x, y, sx, sy, zt=None):
    """Köprü/kabin: yükseltilmiş blok + öne bakan cam şeridi + çatı detayı."""
    z0 = c.zd + 0.035
    zt = zt or z0 + 0.16 * c.u
    partlib.rb(c.kit, c.K('plate'), x, y, sx, sy, z0, zt, bev=0.035)
    c.kit.mb('glass', 0.0).box(x + sx * 0.3, y, sx * 0.22, sy * 0.72, zt - 0.01, zt + 0.03)
    c.kit.mb('dark', 0.01, 1).box(x - sx * 0.2, y, sx * 0.3, sy * 0.5, zt, zt + 0.03)
    c.kit.mb('warm', 0.0).sphere(x - sx * 0.2, y, zt + 0.03, clamp(0.07 * c.u, 0.07, 0.16))


# ================================================================== insan yapımı sınıflar (kehribar, mavi, korsan)

def human(kit, w, h, layout, rng, cls, style):
    c = Ctx()
    c.kit, c.w, c.h, c.rng, c.style = kit, w, h, rng, style
    c.round = style == 'mavi'
    kind = cls['kind']
    u = c.u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    pool = {'plate': ('plate', 'hull', 'steel', 'rust', 'plate'), 'hull': ('hull', 'plate', 'rust', 'steel'),
            'paint': ('paint', 'paint', 'rust'), 'metal': ('metal', 'steel'), 'white': ('white',)}
    if style == 'korsan':
        c.K = lambda k: rng.choice(pool[k]) if k in pool else k
    elif style == 'mavi':
        c.K = lambda k: 'pure' if k == 'white' else k
    else:
        c.K = lambda k: k
    K = c.K
    poly = outline(layout)
    if c.round:
        poly = simplify(chaikin(poly, 3), 0.25 * u)
    c.poly = poly
    d = c.d = clamp(0.14 * min(w, h), 0.42, 1.5)
    zb = c.zb = 0.2
    # --- ana form ekleri (boş köşelerde)
    if kind in ('scout', 'interceptor'):
        for s in (-1, 1):
            fin(c, s, -w / 2 + 0.15, -w * 0.02, -w / 2 - 0.05, 'hull')
    elif kind == 'destroyer':
        for s in (-1, 1):
            fin(c, s, -w / 2 + 0.3, -w / 2 + 2.6, -w / 2 - 0.05, 'hull')
    elif kind in ('battleship', 'dreadnought', 'cruiser', 'carrier'):
        for s in (-1, 1):                                  # kıç zırh etekleri + burun yanak zırhı
            fin(c, s, -w / 2 + 0.4, -w / 2 + 0.16 * w, -w / 2 + 0.02 * w, 'plate', zb + 0.06 * u)
            fin(c, s, w / 2 - 0.3 * w, w / 2 - 0.12 * w, w / 2 - 0.26 * w, 'plate', zb + 0.06 * u)
    elif kind == 'miner':
        for s in (-1, 1):                                  # ön kıskaç çeneleri
            ya = span_y(poly, w / 2 - 0.9)
            yy = (ya[1] if s > 0 else ya[0])
            jaw = [(w / 2 - 1.6, yy * 0.98), (w / 2 - 0.2, yy * 0.75), (w / 2 + 0.15, s * (h / 2 - 0.1)), (w / 2 - 0.5, s * (h / 2 + 0.1)), (w / 2 - 1.5, s * (h / 2 + 0.05))]
            kit.mb(K('metal'), 0.04, 2).prism(jaw, 0.03, zb + 0.16 * u)
            kit.mb('black', 0.0).box(w / 2 - 0.75, s * (h / 2 - 0.12), 1.0, 0.16, zb + 0.16 * u, zb + 0.175 * u)
    kit.mb('base', min(0.07 * u, 0.12), 3).prism(poly, 0.0, zb)
    seg = clamp(1.5 * u, 1.0, 3.2)
    if kind in ('scout', 'interceptor', 'drone'):
        seg = 0.9
    elif kind in ('hauler', 'freighter', 'miner'):
        seg = clamp(2.2 * u, 1.6, 3.2)
    pts = simplify(poly, clamp(seg * 0.85, 0.8, 2.8)) if c.round else resample(poly, seg)
    c.pts = pts
    nose_frac = {'scout': 0.3, 'interceptor': 0.36, 'destroyer': 0.26, 'hauler': 0.1, 'freighter': 0.1, 'miner': 0.0,
                 'carrier': 0.1, 'nest': 0.0, 'tower': 0.0}.get(kind, 0.2)
    nose_x = w / 2 - max(1.0, nose_frac * w) if nose_frac > 0 else w
    heavy = kind in ('battleship', 'dreadnought')

    def key_fn(i, mid):
        if style == 'korsan':
            return rng.choice(('hull', 'plate', 'steel', 'rust', 'hull', 'paint', 'plate'))
        if mid[0] > nose_x:
            return 'paint'
        if kind in ('hauler', 'freighter', 'miner'):
            return 'steel' if i % 2 else 'hull'
        if c.round:
            return 'pure' if i % 2 == 0 else 'hull'
        if heavy and i % 4 == 0:
            return 'paint'
        return 'hull' if i % 2 else 'plate'
    bz = zb + (0.26 if heavy else 0.2) * u
    belt(kit, pts, d, zb, bz, key_fn, gap=0.035 * u, windows=('win', 0.75 if kind not in ('hauler', 'miner') else 0.3), u=u, rng=rng,
         jitter=0.3 if style == 'korsan' else 0.0)
    deck = inset_poly(pts, d + 0.05)
    c.deck = deck
    kit.mb('hull', 0.03, 2).prism(deck, zb, zb + 0.07)
    zd = c.zd = zb + 0.07
    if heavy or kind in ('cruiser', 'carrier'):
        # ikinci (iç) zırh kuşağı: alçak koyu çelik, perçinli
        d2 = d * 0.42
        belt(kit, inset_poly(pts, d + 0.06), d2, zd, zd + 0.09 * u, lambda i, m: 'steel' if i % 2 else 'deckd', gap=0.03 * u, u=u, rng=rng)
        deck = c.deck = inset_poly(pts, d + d2 + 0.12)
    # güverte panelleri: iki ton, düzenli
    g = max(1, int(round(min(w, h) / 4.5)))
    par = [0]

    def skip(x0, y0, x1, y1):
        par[0] = int(round((x0 + w / 2) / g)) + int(round((y0 + h / 2) / g))
        return False
    for tone, sel in (('plate', 0), ('hull', 1)):
        deck_panels(kit, deck, w, h, zd, K(tone) if style == 'korsan' else tone,
                    skip=lambda x0, y0, x1, y1, sel=sel: (int(round((x0 + w / 2) / g)) + int(round((y0 + h / 2) / g))) % 2 != sel)
    c.tipx = span_x(deck, 0.0)[1]
    c.sternx = span_x(deck, 0.0)[0]
    FEATURES[kind](c)
    engines(c, cls['eng'])
    nav(c)
    if style == 'korsan':
        korsan_dress(c)


def _hh(c, x, f=0.86):
    y0, y1 = span_y(c.deck, x)
    return (y1 - y0) / 2 * f


def f_scout(c):
    u, w, zd, kit, K = c.u, c.w, c.zd, c.kit, c.K
    # sensör burnu: çanak halka + kubbe + geriye iki anten
    sx = c.tipx - 0.35 * u
    r = clamp(0.34 * u, 0.3, 0.7)
    kit.mb(K('metal'), 0.02).ring(sx - r, 0, r, r * 0.66, zd, zd + 0.12 * u, 24)
    kit.mb('glass', 0.0).sphere(sx - r, 0, zd + 0.1 * u, r * 0.62, sz=0.6)
    for s in (-1, 1):
        pipe('ant', [(sx - r, s * r * 0.8, zd + 0.12 * u), (sx - r - 0.8 * u, s * r * 1.5, zd + 0.16 * u), (sx - r - 1.9 * u, s * r * 1.7, zd + 0.1 * u)], clamp(0.045 * u, 0.045, 0.09), kit.m['metal'])
        kit.mb('warm', 0.0).sphere(sx - r - 1.9 * u, s * r * 1.7, zd + 0.1 * u, clamp(0.07 * u, 0.07, 0.14))
    # ince boya omurgası + yan sensör kapsülleri
    spine(c, c.sternx + 1.0 * u, sx - 2 * r - 0.2 * u, clamp(0.36 * u, 0.26, 0.6))
    xm = -w * 0.05
    hh = _hh(c, xm, 0.8)
    for s in (-1, 1):
        kit.mb('dark', 0.02).cyl(xm, s * hh, r * 0.6, zd, zd + 0.08 * u, 16)
        kit.mb('glass', 0.0).sphere(xm, s * hh, zd + 0.08 * u, r * 0.42, sz=0.6)
    hatch(c, -w * 0.22, 0.0 + _hh(c, -w * 0.22, 0.45), 0.5 * u)


def f_interceptor(c):
    u, w, zd, kit, K = c.u, c.w, c.zd, c.kit, c.K
    # büyük ok ucu boya + tek kokpit + çift namlu yuvası
    hh = _hh(c, 0.0, 0.9)
    chevron(c, c.tipx - 0.1 * u, hh, clamp(0.7 * u, 0.5, 1.0), 'paint', zd + 0.09 * u, sweep=min(hh * 1.3, c.w * 0.4))
    kit.mb('glass', 0.0).sphere(c.tipx - 1.3 * u, 0, zd + 0.06, clamp(0.3 * u, 0.24, 0.5), sx=1.6, sz=0.5)
    for s in (-1, 1):
        kit.mb('dark', 0.0).tube((0.0, s * hh * 0.6, zd + 0.09), (c.tipx - 0.5 * u, s * hh * 0.35, zd + 0.09), clamp(0.07 * u, 0.06, 0.12), 10)


def f_drone(c):
    u, zd, kit, K = c.u, c.zd, c.kit, c.K
    r = clamp(0.4 * u, 0.32, 0.6)
    kit.mb(K('metal'), 0.02).ring(0.4, 0.3, r, r * 0.6, zd, zd + 0.08, 20)
    kit.mb('red', 0.0).sphere(0.4, 0.3, zd + 0.06, r * 0.5, sz=0.5)
    kit.mb(K('paint'), 0.015, 1).box(-0.6, 0.3, 0.7, 0.2, zd + 0.035, zd + 0.06)
    kit.mb('metal', 0.01, 1).box(-0.2, 0.3, 0.12, 1.6, zd + 0.035, zd + 0.07)


def f_corvette(c):
    u, w, h, zd, kit, K = c.u, c.w, c.h, c.zd, c.kit, c.K
    # yan motor naselleri (kıç yarı) + köprü kamburu + tek ön yatak
    x0, x1 = c.sternx + 0.2 * u, -w * 0.02
    hh = _hh(c, (x0 + x1) / 2, 0.82)
    for s in (-1, 1):
        partlib.rb(kit, K('plate'), (x0 + x1) / 2, s * hh, x1 - x0, clamp(0.75 * u, 0.6, 1.3), zd + 0.035, zd + 0.17 * u, bev=0.04)
        grille(c, (x0 + x1) / 2 - 0.2 * u, s * hh, (x1 - x0) * 0.5, clamp(0.4 * u, 0.3, 0.7), z=zd + 0.17 * u, glow=True)
        kit.mb(K('paint'), 0.012, 1).box(x1 - 0.3 * u, s * hh, 0.22 * u, clamp(0.75 * u, 0.6, 1.3) * 0.9, zd + 0.17 * u, zd + 0.19 * u)
    cab(c, w * 0.12, 0, 1.5 * u, 1.3 * u)
    barbette(c, c.tipx - 1.0 * u, 0, clamp(0.5 * u, 0.4, 0.9))
    spine(c, c.sternx + 0.9 * u, w * 0.12 - 0.9 * u, clamp(0.4 * u, 0.3, 0.7))


def f_frigate(c):
    u, w, zd, kit, K = c.u, c.w, c.zd, c.kit, c.K
    sw = clamp(0.09 * c.h, 0.34, 1.1)
    spine(c, c.sternx + 1.1 * u, w * 0.1, sw, glow=True)
    hh = _hh(c, c.tipx - 1.6 * u, 0.9)
    cw = clamp(0.5 * u, 0.36, 1.0)
    chevron(c, c.tipx - 0.2 * u, hh, cw, 'paint', zd + 0.1 * u)
    chevron(c, c.tipx - 0.2 * u - cw * 1.5, hh * 0.8, cw * 0.8, 'white', zd + 0.075 * u)
    for s in (-1, 1):
        barbette(c, -w * 0.12, s * _hh(c, -w * 0.12, 0.55), clamp(0.52 * u, 0.4, 0.9))
        hatch(c, w * 0.12, s * _hh(c, w * 0.12, 0.62), 0.55 * u)
    grille(c, c.sternx + 1.4 * u, 0.0 + _hh(c, c.sternx + 1.4 * u, 0.6), 1.0 * u, 0.4 * u)
    partlib.stripes(kit, c.sternx + 0.2 * u, -sw * 0.9, c.sternx + 0.95 * u, sw * 0.9, zd + 0.04, n=4, a=K('paint'), b='black')
    number(c, -w * 0.3, -_hh(c, -w * 0.3, 0.6), 0.5 * u)


def f_destroyer(c):
    u, w, zd, kit, K = c.u, c.w, c.zd, c.kit, c.K
    # boydan boya omurga rayı (ışıklı hendek), ok ucu burun, sıralı yan kabarcıklar
    sw = clamp(0.5 * u, 0.4, 0.9)
    spine(c, c.sternx + 0.8 * u, c.tipx - 0.5 * u, sw, key='plate', glow=True)
    hh = _hh(c, c.tipx - 1.8 * u, 0.92)
    chevron(c, c.tipx - 0.25 * u, hh, clamp(0.55 * u, 0.4, 0.9), 'paint', zd + 0.1 * u, sweep=hh * 1.6)
    n = 3
    for i in range(n):
        x = c.sternx + 1.4 * u + i * (w * 0.5 / n)
        for s in (-1, 1):
            yy = s * _hh(c, x, 0.7)
            partlib.rb(kit, K('plate'), x + (0.3 * u if s > 0 else 0), yy, 1.1 * u, 0.6 * u, zd + 0.035, zd + 0.13 * u, bev=0.03)
            win_row(c, x - 0.35 * u, yy, x + 0.35 * u + (0.3 * u if s > 0 else 0), yy, 2, zd + 0.13 * u)
    barbette(c, w * 0.08, 0, clamp(0.42 * u, 0.36, 0.8))
    number(c, -w * 0.12, _hh(c, -w * 0.12, 0.5), 0.45 * u)


def f_freighter(c):
    u, w, h, zd, kit, K = c.u, c.w, c.h, c.zd, c.kit, c.K
    # konteyner ızgarası: çelik çerçeve + renkli konteyner tavanları (2 x N), burunda kabin
    x0, x1 = c.sternx + 1.2 * u, c.tipx - 2.0 * u
    hh = _hh(c, 0.0, 0.92)
    n = max(2, int((x1 - x0) / 1.9))
    bw = (x1 - x0) / n
    cols = ('paint', 'pure' if c.style != 'korsan' else 'white', 'plate', 'steel', 'paint', 'hull')
    for i in range(n):
        for s in (-1, 1):
            cx, cy = x0 + (i + 0.5) * bw, s * hh * 0.5
            kit.mb('steel', 0.015, 1).box(cx, cy, bw - 0.08, hh - 0.1, zd + 0.035, zd + 0.06)
            if c.rng.random() < 0.82:
                key = K(cols[(i * 2 + (s > 0) + c.rng.randrange(3)) % len(cols)])
                kit.mb(key, 0.025, 2).box(cx, cy, bw - 0.3, hh - 0.34, zd + 0.06, zd + 0.2 * u)
                for k in range(3):
                    kit.mb('black', 0.0).box(cx - (bw - 0.3) * 0.3 + k * (bw - 0.3) * 0.3, cy, 0.05, hh - 0.44, zd + 0.2 * u, zd + 0.2 * u + 0.012)
            else:
                kit.mb('deckd', 0.01, 1).box(cx, cy, bw - 0.3, hh - 0.34, zd + 0.06, zd + 0.07)
    kit.mb('metal', 0.012, 1).box((x0 + x1) / 2, 0, x1 - x0, 0.14, zd + 0.06, zd + 0.24 * u)
    cab(c, c.tipx - 0.95 * u, 0, 1.5 * u, _hh(c, c.tipx - 0.95 * u, 1.5))
    partlib.stripes(kit, x1 + 0.05, -hh, x1 + 0.3 * u + 0.05, hh, zd + 0.04, n=2, a=K('paint'), b='black')


def f_hauler(c):
    u, w, h, zd, kit, K = c.u, c.w, c.h, c.zd, c.kit, c.K
    # boyuna yük rayları + kelepçeler, asimetrik kabin (burun-üst köşe), yan yakıt tankları
    x0, x1 = c.sternx + 1.2 * u, c.tipx - 1.6 * u
    hh = _hh(c, 0.0, 0.9)
    for k in (-1, 0, 1):
        y = k * hh * 0.42
        kit.mb('steel', 0.012, 1).box((x0 + x1) / 2, y, x1 - x0, 0.16 * u, zd + 0.035, zd + 0.1 * u)
        m = max(3, int((x1 - x0) / (1.2 * u)))
        for i in range(m):
            kit.mb(K('paint') if i % 2 == 0 else 'metal', 0.012, 1).box(x0 + (i + 0.5) * (x1 - x0) / m, y, 0.3 * u, 0.4 * u, zd + 0.1 * u, zd + 0.15 * u)
    for s in (-1, 1):
        tank(c, x0 + 0.2 * u, x1 - 0.6 * u, s * hh * 0.86, clamp(0.26 * u, 0.22, 0.45), 'plate' if s > 0 else 'paint')
    cab(c, c.tipx - 0.8 * u, hh * 0.45, 1.3 * u, hh * 0.8)
    grille(c, c.tipx - 0.8 * u, -hh * 0.5, 1.0 * u, hh * 0.5)
    partlib.stripes(kit, x0 - 0.9 * u, -hh, x0 - 0.5 * u, hh, zd + 0.04, n=2, a=K('paint'), b='black')


def f_miner(c):
    u, w, h, zd, kit, K = c.u, c.w, c.h, c.zd, c.kit, c.K
    # burunda matkap yuvası (uyarı şeritli halka), ortada çift cevher kapağı, yan cevher tankları, vinç rayı
    r = clamp(0.2 * h, 0.7, 1.5)
    dx = c.tipx - r * 0.75
    partlib.stripes(kit, dx - r * 1.25, -r * 1.25, dx + r * 0.6, r * 1.25, zd + 0.036, n=5, a='gold', b='black')
    kit.mb(K('metal'), 0.03).ring(dx, 0, r, r * 0.7, zd + 0.035, zd + 0.2 * u, 28)
    kit.mb('dark', 0.01).cyl(dx, 0, r * 0.7, zd, zd + 0.05, 24)
    for i in range(6):
        a = i * math.pi / 3
        kit.mb('steel', 0.0).shard((dx + r * 0.2 * math.cos(a), r * 0.2 * math.sin(a), zd + 0.05), (dx + r * 0.62 * math.cos(a + 0.5), r * 0.62 * math.sin(a + 0.5), zd + 0.1), r * 0.14, 4)
    kit.mb('warm', 0.0).sphere(dx, 0, zd + 0.08, r * 0.16)
    x0, x1 = c.sternx + 1.3 * u, dx - r * 1.35
    hh = _hh(c, (x0 + x1) / 2, 0.9)
    dw = (x1 - x0) * 0.62
    for s in (-1, 1):                                       # ambar kapakları (orta dikiş + menteşe)
        kit.mb(K('plate'), 0.025, 2).box((x0 + x1) / 2, s * hh * 0.24, dw, hh * 0.44, zd + 0.035, zd + 0.09 * u)
        for k in range(3):
            kit.mb('metal', 0.01, 1).box((x0 + x1) / 2 - dw * 0.35 + k * dw * 0.35, s * hh * 0.47, 0.3 * u, 0.14 * u, zd + 0.09 * u, zd + 0.12 * u)
        partlib.stripes(kit, (x0 + x1) / 2 - dw / 2, s * hh * 0.03 - (0.07 * u if s < 0 else -0.0), (x0 + x1) / 2 + dw / 2, s * hh * 0.03 + (0.07 * u if s > 0 else 0.0) + 0.001, zd + 0.09 * u, n=7, a='gold', b='black')
        tank(c, x0, x1, s * hh * 0.84, clamp(0.3 * u, 0.24, 0.5), 'rust' if s > 0 else 'plate')
    cab(c, x0 - 0.1 * u, 0, 0.9 * u, hh * 0.7)


def f_cruiser(c):
    u, w, h, zd, kit, K = c.u, c.w, c.h, c.zd, c.kit, c.K
    # omuzlar: yan silah sponsonları; kademeli hisar; köprü camı; omurga
    xs0, xs1 = -w * 0.14, w * 0.2
    hh = _hh(c, (xs0 + xs1) / 2, 1.0)
    sy = clamp(0.2 * h, 1.0, 2.4)
    for s in (-1, 1):
        cy = s * (hh - sy * 0.42)
        sp = [(xs0 - sy * 0.6, cy - s * sy * 0.5), (xs1 + sy * 0.6, cy - s * sy * 0.5), (xs1, cy + s * sy * 0.5), (xs0, cy + s * sy * 0.5)]
        kit.mb(K('plate'), 0.04, 2).prism(sp, zd + 0.035, zd + 0.2 * u)
        kit.mb(K('paint'), 0.015, 1).box((xs0 + xs1) / 2, cy + s * sy * 0.36, (xs1 - xs0) * 0.9, sy * 0.12, zd + 0.2 * u, zd + 0.22 * u)
        for k in (0.25, 0.75):
            barbette(c, xs0 + (xs1 - xs0) * k, cy - s * sy * 0.05, sy * 0.3, zd + 0.2 * u)
        rivrow(c, xs0 - sy * 0.4, cy - s * sy * 0.4, xs1 + sy * 0.4, cy - s * sy * 0.4, zd + 0.2 * u)
    cx = -w * 0.26
    z1 = tier(c, cx, 0, w * 0.2, h * 0.34, zd + 0.035, 0.16 * u, 'plate')
    z2 = tier(c, cx - w * 0.01, 0, w * 0.12, h * 0.2, z1, 0.1 * u, 'hull')
    kit.mb('glass', 0.0).box(cx + w * 0.05, 0, w * 0.015 + 0.2, h * 0.14, z2 - 0.01, z2 + 0.03)
    kit.mb('metal', 0.01, 1).box(cx - w * 0.03, 0, 0.14 * u, h * 0.26, z2, z2 + 0.05)
    spine(c, cx + w * 0.11, c.tipx - 2.2 * u, clamp(0.09 * h, 0.4, 0.9), glow=True)
    hh2 = _hh(c, c.tipx - 2.0 * u, 0.9)
    chevron(c, c.tipx - 0.3 * u, hh2, clamp(0.5 * u, 0.4, 1.0), 'paint', zd + 0.1 * u)
    barbette(c, c.tipx - 2.4 * u, 0, clamp(0.55 * u, 0.5, 1.0))
    number(c, -w * 0.42, -_hh(c, -w * 0.42, 0.55), 0.5 * u)
    grille(c, c.sternx + 1.5 * u, 0, 1.2 * u, h * 0.3, glow=True)


def f_carrier(c):
    u, w, h, zd, kit, K = c.u, c.w, c.h, c.zd, c.kit, c.K
    # uçuş güvertesi şeridi (üst üçte bir), hangar ağızları (alt kenar), ada kule
    hh = _hh(c, 0.0, 1.0)
    fy, fw = hh * 0.42, hh * 0.62
    x0, x1 = c.sternx + 0.6 * u, c.tipx - 0.9 * u
    kit.mb('deckd', 0.02, 2).cbox((x0 + x1) / 2, fy, x1 - x0, fw, zd + 0.035, zd + 0.07, fw * 0.2)
    zf = zd + 0.07
    n = max(4, int((x1 - x0) / (1.4 * u)))
    for i in range(n):
        kit.mb('pure', 0.0).box(x0 + (i + 0.5) * (x1 - x0) / n, fy, (x1 - x0) / n * 0.55, 0.12 * u, zf, zf + 0.012)
    for k in range(5):                                      # eşik çizgileri
        kit.mb('pure', 0.0).box(x0 + 0.5 * u, fy - fw * 0.36 + k * fw * 0.18, 0.7 * u, 0.09 * u, zf, zf + 0.012)
    kit.mb(K('paint'), 0.0).box(x1 - 0.5 * u, fy, 0.16 * u, fw * 0.8, zf, zf + 0.012)
    m = max(5, int((x1 - x0) / (1.8 * u)))
    for i in range(m):                                      # güverte kenar ışıkları
        for s in (-1, 1):
            kit.mb('warm' if i % 2 else 'green', 0.0).sphere(x0 + (i + 0.5) * (x1 - x0) / m, fy + s * fw * 0.46, zf, clamp(0.07 * u, 0.1, 0.18))
    # hangar ağızları
    k = 4
    hx0, hx1 = -w * 0.3, w * 0.24
    for i in range(k):
        x = hx0 + (i + 0.5) * (hx1 - hx0) / k
        yy = -hh * 0.72
        kit.mb(K('plate'), 0.03, 2).box(x, yy, (hx1 - hx0) / k * 0.86, hh * 0.44, zd + 0.035, zd + 0.15 * u)
        kit.mb('dark', 0.01, 1).box(x, yy - hh * 0.02, (hx1 - hx0) / k * 0.62, hh * 0.3, zd + 0.15 * u, zd + 0.155 * u)
        kit.mb('eng', 0.0).box(x, yy - hh * 0.02, (hx1 - hx0) / k * 0.5, hh * 0.07, zd + 0.155 * u, zd + 0.162 * u)
        partlib.stripes(kit, x - (hx1 - hx0) / k * 0.31, yy + hh * 0.14, x + (hx1 - hx0) / k * 0.31, yy + hh * 0.19, zd + 0.15 * u, n=4, a='gold', b='black')
    # ada kule
    ix = w * 0.31
    z1 = tier(c, ix, -hh * 0.62, 2.6 * u, hh * 0.5, zd + 0.035, 0.2 * u, 'plate')
    z2 = tier(c, ix + 0.2 * u, -hh * 0.62, 1.4 * u, hh * 0.3, z1, 0.12 * u, 'hull', windows=False)
    kit.mb('glass', 0.0).box(ix + 0.75 * u, -hh * 0.62, 0.28 * u, hh * 0.24, z2 - 0.01, z2 + 0.03)
    kit.mb('metal', 0.01, 1).box(ix - 0.2 * u, -hh * 0.62, 0.12 * u, hh * 0.44, z2, z2 + 0.05)
    kit.mb('red', 0.0).sphere(ix - 0.7 * u, -hh * 0.62, z1 + 0.03, clamp(0.08 * u, 0.1, 0.18))
    number(c, x0 + 1.6 * u, fy, 0.6 * u)
    hatch(c, -w * 0.4, -hh * 0.5, 0.6 * u)
    grille(c, c.tipx - 1.6 * u, -hh * 0.3, 1.0 * u, hh * 0.3)


def cross_belt(c, x, key='paint'):
    y0, y1 = span_y(c.deck, x)
    bw = clamp(0.4 * c.u, 0.4, 1.0)
    c.kit.mb(c.K(key), 0.02, 2).box(x, (y0 + y1) / 2, bw, (y1 - y0) * 0.98, c.zd + 0.035, c.zd + 0.07)
    rivrow(c, x - bw * 0.32, y0 + 0.2, x - bw * 0.32, y1 - 0.2, c.zd + 0.07, step=0.5 * c.u)
    rivrow(c, x + bw * 0.32, y0 + 0.2, x + bw * 0.32, y1 - 0.2, c.zd + 0.07, step=0.5 * c.u)


def f_battleship(c):
    u, w, h, zd, kit, K = c.u, c.w, c.h, c.zd, c.kit, c.K
    # merkez hat barbetleri (4), iki katlı hisar, çapraz kuşaklar, yan kazamat sırası
    for x in (-w * 0.2, w * 0.18):
        cross_belt(c, x)
    cx = -w * 0.02
    z1 = tier(c, cx, 0, w * 0.16, h * 0.4, zd + 0.035, 0.18 * u, 'plate')
    z2 = tier(c, cx, 0, w * 0.09, h * 0.24, z1, 0.12 * u, 'hull')
    kit.mb('glass', 0.0).box(cx + w * 0.035, 0, 0.3 * u, h * 0.16, z2 - 0.01, z2 + 0.03)
    kit.mb('metal', 0.01, 1).box(cx - w * 0.02, 0, 0.14 * u, h * 0.3, z2, z2 + 0.05)
    r = clamp(0.1 * h, 0.9, 1.5)
    for x in (-w * 0.33, -w * 0.13, w * 0.1, w * 0.29):
        barbette(c, x + (w * 0.02 if x > 0 else -w * 0.01), 0, r)
    for i in range(6):                                      # kazamatlar
        x = -w * 0.34 + i * w * 0.115
        for s in (-1, 1):
            yy = s * _hh(c, x, 0.8)
            partlib.rb(kit, K('hull'), x, yy, 1.5 * u * 0.6, 0.7 * u * 0.7, zd + 0.035, zd + 0.11 * u, bev=0.03)
            kit.mb('dark', 0.0).tube((x, yy, zd + 0.1 * u), (x, yy + s * 0.5 * u, zd + 0.1 * u), 0.06 * u, 8)
    hh = _hh(c, c.tipx - 2.0 * u, 0.9)
    chevron(c, c.tipx - 0.3 * u, hh, clamp(0.5 * u, 0.5, 1.2), 'paint', zd + 0.1 * u)
    chevron(c, c.tipx - 0.3 * u - 1.1 * u, hh * 0.8, 0.4 * u, 'white', zd + 0.07 * u)
    number(c, -w * 0.43, -_hh(c, -w * 0.43, 0.6), 0.5 * u)
    for s in (-1, 1):
        grille(c, c.sternx + 1.4 * u, s * _hh(c, c.sternx + 1.4 * u, 0.5), 1.2 * u, 0.5 * u, glow=True)
        hatch(c, w * 0.36, s * _hh(c, w * 0.36, 0.5), 0.6 * u)


def f_dreadnought(c):
    u, w, h, zd, kit, K = c.u, c.w, c.h, c.zd, c.kit, c.K
    # katmanlı üst yapı (3 kat, kıç-orta), omurga topu hendeği (orta->burun, ışıklı), yan barbetler, çapraz kuşaklar
    for x in (-w * 0.36, -w * 0.04, w * 0.2):
        cross_belt(c, x)
    cx = -w * 0.2
    z1 = tier(c, cx, 0, w * 0.26, h * 0.46, zd + 0.035, 0.16 * u, 'plate')
    z2 = tier(c, cx - w * 0.01, 0, w * 0.18, h * 0.32, z1, 0.12 * u, 'hull')
    z3 = tier(c, cx - w * 0.02, 0, w * 0.09, h * 0.18, z2, 0.1 * u, 'plate')
    kit.mb('glass', 0.0).box(cx + w * 0.018, 0, 0.3 * u, h * 0.12, z3 - 0.01, z3 + 0.03)
    kit.mb('metal', 0.01, 1).box(cx - w * 0.04, 0, 0.14 * u, h * 0.24, z3, z3 + 0.05)
    kit.mb('red', 0.0).sphere(cx - w * 0.055, 0, z3 + 0.05, 0.16)
    for s in (-1, 1):                                       # üst yapı yan kanatları: ızgara + boru
        grille(c, cx, s * h * 0.27, w * 0.12, 0.5 * u, z=z1, glow=False)
        pipe('p', [(cx - w * 0.12, s * h * 0.2, z1 + 0.04), (cx - w * 0.16, s * h * 0.2, z1 + 0.04), (cx - w * 0.19, s * h * 0.12, zd + 0.1)], 0.07 * u, kit.m['metal'])
    # omurga topu
    tx0, tx1 = cx + w * 0.15, c.tipx - 0.3 * u
    tw = clamp(0.11 * h, 1.0, 1.7)
    kit.mb(K('plate'), 0.03, 2).cbox((tx0 + tx1) / 2, 0, tx1 - tx0, tw * 1.5, zd + 0.035, zd + 0.13 * u, tw * 0.3)
    kit.mb('dark', 0.015, 1).box((tx0 + tx1) / 2 + tw * 0.2, 0, tx1 - tx0 - tw * 0.6, tw * 0.62, zd + 0.13 * u, zd + 0.14 * u)
    kit.mb('eng', 0.0).box((tx0 + tx1) / 2 + tw * 0.2, 0, tx1 - tx0 - tw * 1.2, tw * 0.16, zd + 0.14 * u, zd + 0.146 * u)
    m = int((tx1 - tx0) / (1.6 * u))
    for i in range(m):
        xx = tx0 + (i + 0.5) * (tx1 - tx0) / m
        kit.mb('metal', 0.015, 1).box(xx, 0, 0.26 * u, tw * 1.36, zd + 0.13 * u, zd + 0.19 * u)
        if i % 2 == 0:
            for s in (-1, 1):
                kit.mb(K('paint'), 0.01, 1).box(xx + 0.8 * u, s * tw * 0.56, 0.9 * u, tw * 0.16, zd + 0.13 * u, zd + 0.15 * u)
    kit.mb(K('metal'), 0.03).ring(tx1 - 0.1, 0, tw * 0.72, tw * 0.42, zd + 0.035, zd + 0.22 * u, 20)
    kit.mb('eng', 0.0).cyl(tx1 - 0.1, 0, tw * 0.42, zd + 0.05, zd + 0.09, 16)
    r = clamp(0.085 * h, 0.9, 1.3)
    for x in (-w * 0.02, w * 0.11, w * 0.24, w * 0.35):
        for s in (-1, 1):
            hh = _hh(c, x, 0.62)
            if hh > tw + r:
                barbette(c, x, s * hh, r)
    for s in (-1, 1):
        number(c, w * 0.02, s * _hh(c, w * 0.02, 0.28), 0.5 * u)
        hatch(c, -w * 0.41, s * _hh(c, -w * 0.41, 0.3), 0.6 * u)
        hatch(c, w * 0.17, s * _hh(c, w * 0.17, 0.3), 0.55 * u)
        grille(c, c.sternx + 1.3 * u, s * _hh(c, c.sternx + 1.3 * u, 0.5), 1.2 * u, 0.5 * u, glow=True)
    hh = _hh(c, c.tipx - 2.4 * u, 0.9)
    for s in (-1, 1):                                       # burun yanak boyası (hendeğin iki yanında yarım chevron)
        x_t = c.tipx - 0.6 * u
        pts = [(x_t - hh * 1.0, s * hh), (x_t - hh * 1.0 - 1.1 * u, s * hh), (x_t - 1.1 * u, s * tw * 0.85), (x_t, s * tw * 0.85)]
        kit.mb(K('paint'), 0.03, 2).prism(pts, zd + 0.035, zd + 0.1 * u)


def f_nest(c):
    u, w, h, zd, kit, K = c.u, c.w, c.h, c.zd, c.kit, c.K
    # kovan: merkez kapak halkası, radyal kollar, kollar arasında ışıklı hangar gözleri
    R = min(w, h) / 2 - c.d - 0.3
    r0 = R * 0.34
    kit.mb(K('metal'), 0.03).ring(0, 0, r0, r0 * 0.72, zd + 0.035, zd + 0.18 * u, 32)
    kit.mb('deckd', 0.01).cyl(0, 0, r0 * 0.72, zd, zd + 0.05, 24)
    for i in range(6):
        a = i * math.pi / 3
        kit.mb(K('plate'), 0.01, 1).prism([(0.05, 0.02), (r0 * 0.66, r0 * 0.3), (r0 * 0.66, -r0 * 0.3)], zd + 0.05, zd + 0.075, rot=a + 0.52)
    kit.mb('warm', 0.0).sphere(0, 0, zd + 0.09, r0 * 0.14)
    n = 8
    for i in range(n):
        a = i * 2 * math.pi / n
        ca, sa = math.cos(a), math.sin(a)
        kit.mb('steel', 0.015, 1).box(ca * (r0 + R) / 2, sa * (r0 + R) / 2, R - r0, 0.2 * u, zd + 0.035, zd + 0.12 * u, a)
        b = a + math.pi / n
        px, py = math.cos(b) * R * 0.7, math.sin(b) * R * 0.7
        kit.mb(K('paint') if i % 2 == 0 else K('plate'), 0.03, 2).cbox(px, py, R * 0.44, R * 0.4, zd + 0.035, zd + 0.13 * u, R * 0.1, b)
        kit.mb('dark', 0.01, 1).cbox(px, py, R * 0.3, R * 0.26, zd + 0.13 * u, zd + 0.136 * u, R * 0.07, b)
        kit.mb('eng', 0.0).box(px, py, R * 0.2, R * 0.05, zd + 0.136 * u, zd + 0.142 * u, b)


def f_tower(c):
    u, w, h, zd, kit, K = c.u, c.w, c.h, c.zd, c.kit, c.K
    # savunma kulesi: köşe burçları + merkez kubbe + çapraz boya
    R = min(w, h) / 2 - c.d
    for a in (0.785, 2.356):
        kit.mb(K('paint'), 0.015, 1).box(0, 0, R * 2.1, 0.3 * u, zd + 0.035, zd + 0.06, a)
    for sx in (-1, 1):
        for sy in (-1, 1):
            kit.mb(K('plate'), 0.03, 2).cbox(sx * R * 0.62, sy * R * 0.62, R * 0.6, R * 0.6, zd + 0.035, zd + 0.18 * u, R * 0.12)
            barbette(c, sx * R * 0.62, sy * R * 0.62, R * 0.2, zd + 0.18 * u)
    kit.mb(K('metal'), 0.03).ring(0, 0, R * 0.42, R * 0.3, zd + 0.035, zd + 0.2 * u, 24)
    kit.mb('glass', 0.0).sphere(0, 0, zd + 0.1 * u, R * 0.28, sz=0.6)


FEATURES = {'scout': f_scout, 'interceptor': f_interceptor, 'drone': f_drone, 'corvette': f_corvette, 'frigate': f_frigate,
            'destroyer': f_destroyer, 'freighter': f_freighter, 'hauler': f_hauler, 'miner': f_miner, 'cruiser': f_cruiser,
            'carrier': f_carrier, 'battleship': f_battleship, 'dreadnought': f_dreadnought, 'nest': f_nest, 'tower': f_tower}


def korsan_dress(c):
    """Korsan işçiliği: kaynaklı yamalar, dikiş, diken, diş, pençe izi (sınıf formunun üstüne)."""
    kit, w, h, u, zd, rng, zb = c.kit, c.w, c.h, c.u, c.zd, c.rng, c.zb
    n = len(c.pts)
    cx = sum(p[0] for p in c.pts) / n
    for i in range(0, n, 2):
        p = Vector(c.pts[i])
        out = (p - Vector((cx, 0))).normalized()
        if p.x > w / 2 - 0.3:
            continue
        base = p - out * 0.3 * u
        tip = p + out * 0.17 + Vector((-0.25 * u, 0))
        tip.x = clamp(tip.x, -w / 2 - 0.15, w / 2 + 0.15)
        tip.y = clamp(tip.y, -h / 2 - 0.17, h / 2 + 0.17)
        kit.mb('steel', 0.0).shard((base.x, base.y, zb + 0.1 * u), (tip.x, tip.y, zb + 0.06), clamp(0.11 * u, 0.1, 0.26), 4)
    for _ in range(clamp(int(w * h / 14), 2, 12)):
        px, py = rng.uniform(-w * 0.4, w * 0.3), rng.uniform(-h * 0.36, h * 0.36)
        pw, ph = rng.uniform(0.8, 1.7) * u, rng.uniform(0.5, 1.0) * u
        if not all(inside(c.deck, px + sx * pw * 0.6, py + sy * ph * 0.6) for sx in (-1, 1) for sy in (-1, 1)):
            continue
        ang = rng.uniform(-0.35, 0.35)
        kit.mb(rng.choice(('steel', 'rust', 'plate', 'paint')), 0.02, 1).box(px, py, pw, ph, zd + 0.035, zd + 0.075, ang)
        for t in range(5):                                   # kaynak dikişi (kesik boncuk)
            ox, oy = rot2(-pw * 0.4 + t * pw * 0.2, ph * 0.5, ang)
            kit.mb('rivet', 0.0).box(px + ox, py + oy, pw * 0.13, 0.07 * u, zd + 0.075, zd + 0.1, ang)
        for sx in (-1, 1):
            for sy in (-1, 1):
                rx, ry = rot2(sx * pw * 0.4, sy * ph * 0.34, ang)
                kit.mb('rivet', 0.0).cyl(px + rx, py + ry, clamp(0.05 * u, 0.05, 0.1), zd + 0.075, zd + 0.11, 8)
    L = min(h * 0.6, w * 0.4)
    for k in (-1, 0, 1):                                     # pençe izi (kıç çeyrek, üst yapının dışında)
        ox = max(-w * 0.36, -w / 2 + L * 0.3 + 1.0) + k * clamp(0.5 * u, 0.4, 0.9)
        kit.mb('paint', 0.015, 1).box(ox, 0, clamp(0.2 * u, 0.16, 0.5), L * (1.0 - 0.18 * abs(k)), zd + 0.2 * u, zd + 0.2 * u + 0.03, math.radians(-32))
    nx = span_x(c.poly, 0.0)[1]
    xt = nx - c.d * 0.75
    y0, y1 = span_y(c.poly, xt)
    k = max(3, int((y1 - y0) / (0.55 * u)))
    for i in range(k):
        yy = y0 + (i + 0.5) * (y1 - y0) / k
        if abs(yy) > (y1 - y0) / 2 - 0.3 * u:
            continue
        kit.mb('white', 0.0).shard((xt - 0.2 * u, yy, zb + 0.24 * u), (min(xt + 0.55 * u, nx - 0.02), yy, zb + 0.1), clamp(0.15 * u, 0.12, 0.36), 4)


# ================================================================== Orun: loblu kabuk + damar ağı + kristal sırt

def orun(kit, w, h, layout, rng, cls):
    kind = cls['kind']
    u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    poly = simplify(chaikin(outline(layout), 4), 0.12 * u)
    zb = 0.18
    # yüzgeçler (çevik sınıflar): boş köşelerde zar kanat
    if kind in ('scout', 'interceptor', 'destroyer', 'corvette', 'frigate'):
        for s in (-1, 1):
            xa, xb = -w / 2 + 0.25, -w * 0.05
            ya, yb = span_y(poly, xa), span_y(poly, xb)
            ya, yb = (ya[1], yb[1]) if s > 0 else (ya[0], yb[0])
            if h / 2 + 0.12 - min(abs(ya), abs(yb)) > 0.45:
                tipp = (-w / 2 + 0.02, s * (h / 2 + 0.12))
                leaf = chaikin([(xa, ya * 0.85), ((xa + xb) / 2, (ya + yb) / 2), (xb, yb * 0.88), lerp((xb, yb), tipp, 0.6), tipp], 2)
                kit.mb('plate', 0.03, 2).prism(leaf, 0.04, zb - 0.02)
                tapered('fv', [(xb, yb * 0.85, zb), lerp((xb, yb), tipp, 0.5) + (zb,), tipp + (zb - 0.04,)], 0.07 * u, 0.03 * u, kit.m['metal'])
                kit.mb('lamp', 0.0).sphere(tipp[0] + 0.12, tipp[1] - s * 0.14, zb, clamp(0.08 * u, 0.09, 0.16))
    kit.mb('base', min(0.09 * u, 0.14), 3).prism(poly, 0.0, zb)
    kit.mb('bio', 0.0).prism(scale_poly(poly, 0.955, 0.94), zb, zb + 0.025)      # kenardan sızan ışık
    sh1 = scale_poly(poly, 0.94, 0.915)
    z1 = zb + 0.12 * u
    kit.mb('hull', min(0.1 * u, 0.16), 3).prism(sh1, zb, z1)
    # loblar: uzunluk boyunca üst üste binen kabuk pulları (öndeki üstte)
    nl = {'scout': 2, 'interceptor': 1, 'drone': 1, 'corvette': 2, 'frigate': 2, 'destroyer': 3, 'freighter': 3, 'hauler': 2,
          'miner': 2, 'cruiser': 3, 'carrier': 4, 'battleship': 4, 'dreadnought': 5, 'nest': 1, 'tower': 1}[kind]
    x0, x1 = span_x(sh1, 0.0)
    Lx = x1 - x0
    lobes = []
    for i in range(nl):
        t = (i + 0.5) / nl
        cx = x0 + Lx * (0.08 + 0.84 * t)
        a = Lx * 0.84 / nl * 0.72 + 0.1 * u
        b = min(abs(v) for xx in (cx - a * 0.6, cx, cx + a * 0.6) for v in span_y(sh1, clamp(xx, x0 + 0.05, x1 - 0.05))) * 0.93
        if b < 0.3:
            continue
        zt = z1 + (0.05 + 0.05 * i) * u
        el = ellipse(cx, 0, a, b, 32)
        # ön uç sivri, arka kör: damla
        el = [(cx + (x - cx) * (1.12 if x > cx else 0.9), y * (1 - 0.25 * max(0, (x - cx) / a) ** 2)) for x, y in el]
        el = [(clamp(x, x0 + 0.04, x1 - 0.04), y) for x, y in el]
        kit.mb('hull' if i % 2 else 'plate', min(0.08 * u, 0.12), 3).prism(el, z1 - 0.02, zt)
        ring = [(cx + (x - cx) * 0.8, y * 0.78) for x, y in el]
        kit.mb('bio', 0.0).prism(ring, zt, zt + 0.012)                           # biyolüminesan kontur
        inner = [(cx + (x - cx) * 0.78, y * 0.755) for x, y in el]
        kit.mb('plate' if i % 2 else 'hull', min(0.05 * u, 0.08), 2).prism(inner, zt, zt + 0.04 * u)
        lobes.append((cx, a, b, zt + 0.04 * u))
    # damar ağı: her lobda omurgadan kenara dallanan damarlar + uç ışıkları
    rv = clamp(0.06 * u, 0.055, 0.15)
    for cx, a, b, zt in lobes:
        nv = clamp(int(a * 2 / (1.1 * u)), 2, 6)
        for j in range(nv):
            xv = cx - a * 0.6 + (j + 0.5) * a * 1.3 / nv
            for s in (-1, 1):
                ye = s * b * 1.08 * math.sqrt(max(0.05, 1 - ((xv - 0.35 * u - cx) / (a * 1.1)) ** 2))
                mid = (xv - 0.15 * u, ye * 0.55, zt + 0.02)
                tapered('vein', [(xv, s * b * 0.08, zt + 0.01), mid, (xv - 0.4 * u, ye, zt - 0.05 * u)], rv, rv * 0.45, kit.m['veinm'])
                tapered('vein', [mid, (xv + 0.25 * u, ye * 0.8, zt), (xv + 0.3 * u, ye * 0.97, zt - 0.05 * u)], rv * 0.6, rv * 0.3, kit.m['veinm'])
                kit.mb('lamp', 0.0).sphere(xv - 0.4 * u, ye, zt - 0.04 * u, clamp(rv * 1.1, 0.075, 0.16))
    # sınıf imzası
    nx = span_x(poly, 0.0)[1]
    cs = clamp(0.11 * h + 0.15, 0.45, 1.9)                     # kristal boyu gemiyle ölçeklenir
    if kind in WAR:
        k = clamp(int(Lx / (cs * 2.2)), 3, 14)                # kristal sırt
        for i in range(k):
            x = x0 + Lx * 0.12 + (i + 0.5) * Lx * 0.66 / k
            L = cs * (0.8 + 0.9 * i / k)
            zt = max(z for cx, a, b, z in lobes) if lobes else z1
            kit.mb('crystal', 0.0).shard((x, 0, zt - 0.03), (x - L, rng.uniform(-0.12, 0.12) * L, zt + L * 0.5), cs * 0.42, 6, rng.random())
            if i % 2 == 0:
                for s in (-1, 1):
                    kit.mb('crystal', 0.0).shard((x - 0.1 * L, s * cs * 0.3, zt - 0.03), (x - L * 0.75, s * cs * 0.75, zt + L * 0.3), cs * 0.2, 6, rng.random())
        for j in range(7):                                    # burun tacı
            a = (j - 3) * 0.36
            L = cs * 1.5 * (1.0 - 0.12 * abs(j - 3))
            bx = nx - cs * 2.0
            tx = min(bx + L * math.cos(a), nx + 0.12)
            kit.mb('crystal', 0.0).shard((bx, math.sin(a) * cs * 0.9, zb + 0.14 * u), (tx, math.sin(a) * L * 1.15, zb + 0.22 * u), cs * 0.27, 6, 0.2 * j)
    else:
        # sivil/taşıyıcı: burunda göz kubbesi + gövdede ışıklı gözenek keseleri
        r = clamp(0.1 * h, 0.4, 1.2)
        kit.mb('metal', 0.02).ring(nx - r * 1.6, 0, r, r * 0.7, zb + 0.1 * u, zb + 0.2 * u + 0.06 * nl * u, 28)
        kit.mb('glass', 0.0).sphere(nx - r * 1.6, 0, zb + 0.2 * u + 0.05 * nl * u, r * 0.68, sz=0.6)
    if kind in ('carrier', 'nest', 'hauler', 'freighter', 'miner', 'tower'):
        m = clamp(int(Lx / (1.8 * u)), 3, 9)
        for i in range(m):
            x = x0 + Lx * 0.14 + (i + 0.5) * Lx * 0.68 / m
            for s in (-1, 1):
                yy = s * min(abs(v) for v in span_y(sh1, x)) * 0.62
                pr = clamp(0.36 * u, 0.3, 0.8)
                zt = max(z for cx, a, b, z in lobes) if lobes else z1
                kit.mb('metal', 0.02).ring(x, yy, pr, pr * 0.72, zt - 0.02, zt + 0.06 * u, 20)
                kit.mb('lamp_soft' if kind != 'miner' else 'lamp', 0.0).sphere(x, yy, zt, pr * 0.66, sz=0.45)
    # kıç ışık ağızları
    xe = -w / 2 + clamp(0.7 * u, 0.5, 1.5)
    y0, y1 = span_y(sh1, xe)
    m = clamp(cls['eng'], 1, max(1, int((y1 - y0) / 0.7)))
    for i in range(m):
        cy = y0 + (i + 0.5) * (y1 - y0) / m
        rr = clamp(min(0.34 * u, (y1 - y0) / m * 0.4), 0.2, 0.8)
        kit.mb('metal', 0.02).ring(xe, cy, rr, rr * 0.62, zb + 0.1 * u, zb + 0.2 * u, 24)
        kit.mb('lamp', 0.0).sphere(xe, cy, zb + 0.15 * u, rr * 0.6, sz=0.5)


# ================================================================== Kül: obsidyen levha kütleleri + kor çatlaklar

def kul_mats(kit):
    from models2 import ash_mat
    kit.m['core'] = M('kul_core2', lambda: glow_mat('kul_core2', '#e8306e', 0.75, '#4a0f28'))
    kit.m['under'] = M('kul_under', lambda: ash_mat('kul_under', '#1e191d', '#3a3238', crack=0))
    kit.m['shell'] = M('kul_shell', lambda: ash_mat('kul_shell', '#3e373d', '#8a7e86', crack=0.8))
    kit.m['shell2'] = M('kul_shell2', lambda: ash_mat('kul_shell2', '#574d55', '#a89aa4', crack=0.5, crack_scale=1.1))
    kit.m['shell3'] = M('kul_shell3', lambda: ash_mat('kul_shell3', '#2c262c', '#6a5f68', crack=1.0, crack_scale=0.8))
    kit.m['bone'] = M('kul_bone', lambda: ash_mat('kul_bone', '#8a7f78', '#cfc4b8', crack=0))
    kit.m['hot'] = M('kul_hot', lambda: lib2.crystal_mat('kul_hot', '#8a2f66', '#ff9ac8', 1.6))
    kit.m['cry'] = M('kul_cry', lambda: lib2.crystal_mat('kul_cry', '#5a1f46', '#ff6ab0', 1.4))


def kul(kit, w, h, layout, rng, cls):
    kul_mats(kit)
    kind = cls['kind']
    u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    poly = outline(layout)
    zb = 0.12
    # taban: kor ışığı (çatlaklardan görünür) + ince koyu kenar
    kit.mb('under', min(0.05 * u, 0.09), 2).prism(poly, 0.0, zb * 0.6)
    kit.mb('core', 0.0).prism(scale_poly(poly, 0.975, 0.96), zb * 0.6, zb)
    # levhalara böl
    target = clamp(int(w * h / 11) + 3, 4, 22)
    pieces = [poly]
    x0, x1 = span_x(poly, 0.0)
    guard = 0
    while len(pieces) < target and guard < 200:
        guard += 1
        pieces.sort(key=lambda p: -abs(area(p)))
        p = pieces.pop(0)
        cx, cy = centroid(p)
        cx += rng.uniform(-0.15, 0.15) * u
        cy += rng.uniform(-0.15, 0.15) * u
        if kind in ('hauler', 'freighter', 'miner', 'tower'):
            ang = rng.choice((0.0, math.pi / 2)) + rng.uniform(-0.3, 0.3)          # bloklu
        elif kind == 'nest':
            ang = math.atan2(cy, cx) + rng.uniform(-0.3, 0.3) if abs(cx) + abs(cy) > 0.5 else rng.uniform(0, math.pi)
        elif kind in ('destroyer', 'interceptor', 'scout'):
            ang = rng.choice((1, -1)) * rng.uniform(0.25, 0.6)                    # uzun çapraz yarıklar
        else:
            ang = rng.choice((1, -1)) * rng.uniform(0.5, 1.25)
        nx_, ny_ = -math.sin(ang), math.cos(ang)
        a = clip(p, cx, cy, nx_, ny_)
        b = clip(p, cx, cy, -nx_, -ny_)
        if len(a) >= 3 and len(b) >= 3 and abs(area(a)) > 0.5 and abs(area(b)) > 0.5:
            pieces += [a, b]
        else:
            pieces.append(p)
    g = clamp(0.04 * u, 0.04, 0.085)                          # çatlak yarı genişliği
    keys = ('shell', 'shell2', 'shell3', 'shell')
    tops = []
    for i, p in enumerate(pieces):
        if area(p) < 0:
            p = p[::-1]
        q = inset_poly(p, g)
        if len(q) < 3 or area(q) <= 0.05 or not all(inside(p, *v) for v in q):
            cxx, cyy = centroid(p)
            q = [(cxx + (x - cxx) * 0.8, cyy + (y - cyy) * 0.8) for x, y in p]
        cxx, cyy = centroid(q)
        # öne doğru yükselen, rastgele kırık yükseklikler
        zt = zb + (0.12 + 0.3 * rng.random() + 0.1 * (cxx - x0) / max(1.0, x1 - x0)) * u
        key = keys[rng.randrange(len(keys))]
        kit.mb(key, min(0.07 * u, 0.11), 2).prism(q, zb * 0.5, zt)
        A = abs(area(q))
        tops.append((cxx, cyy, zt, A, q))
        if A > 2.2 * u * u:                                   # ikinci kat: küçük, kaymış levha
            k = rng.uniform(0.42, 0.62)
            ox, oy = rng.uniform(-0.12, 0.12) * math.sqrt(A), rng.uniform(-0.12, 0.12) * math.sqrt(A)
            q2 = [(cxx + ox + (x - cxx) * k, cyy + oy + (y - cyy) * k) for x, y in q]
            key2 = keys[(keys.index(key) + 1 + rng.randrange(2)) % 3]
            kit.mb(key2, min(0.05 * u, 0.08), 2).prism(q2, zt, zt + rng.uniform(0.06, 0.13) * u)
            if A > 7 * u * u and rng.random() < 0.7:          # üçüncü kat: kemik sırt bıçağı
                a = rng.uniform(-0.5, 0.5)
                L = math.sqrt(A) * 0.5
                kit.mb('bone', 0.03, 2).prism([(L * 0.5, 0), (0, L * 0.09), (-L * 0.5, 0), (0, -L * 0.09)], zt + 0.1 * u, zt + 0.17 * u, cxx + ox, cyy + oy, a)
        elif rng.random() < 0.5:                              # küçük levhada ince çizik hattı
            a = rng.uniform(0, math.pi)
            L = math.sqrt(A) * 0.5
            kit.mb('core', 0.0).box(cxx, cyy, L, clamp(0.05 * u, 0.045, 0.09), zt, zt + 0.008, a)
    # asimetrik kıymık kümeleri (çatlak kavşaklarında), yalnız bir yanda yoğun
    side = rng.choice((-1, 1))
    nclu = clamp(int(w * h / 30) + 1, 1, 7)
    cs = clamp(0.07 * h + 0.12, 0.3, 1.3)
    tops_s = sorted(tops, key=lambda t: -t[3])
    used = 0
    for cxx, cyy, zt, A, q in tops_s:
        if used >= nclu:
            break
        if cyy * side < -0.15 * h or cxx > x1 - 1.5 * cs:
            continue
        vx, vy = q[rng.randrange(len(q))]
        used += 1
        for j in range(rng.randrange(4, 8)):
            a = rng.uniform(0, 6.28)
            L = rng.uniform(0.5, 1.0) * cs
            tx = clamp(vx + L * math.cos(a) * 0.7 - 0.2 * cs, -w / 2 + 0.3, w / 2 - 0.3)
            ty = clamp(vy + L * math.sin(a) * 0.7, -h / 2 + 0.3, h / 2 - 0.3)
            vx, vy = clamp(vx, -w / 2 + 0.45, w / 2 - 0.45), clamp(vy, -h / 2 + 0.45, h / 2 - 0.45)
            kit.mb('hot' if j == 0 else 'cry', 0.0).shard((vx + rng.uniform(-0.1, 0.1) * cs, vy + rng.uniform(-0.1, 0.1) * cs, zb), (tx, ty, zt + L * 0.7), cs * rng.uniform(0.2, 0.34), 6, rng.random())
    nx = x1
    if kind in WAR:                                           # burun mızrağı + yan kıymıklar
        L = clamp(1.7 * u, 0.9, 3.6)
        zs = zb + 0.32 * u
        kit.mb('hot', 0.0).shard((nx - L, 0, zs), (nx - 0.02, 0.04 * u, zs + 0.08 * u), clamp(0.27 * u, 0.2, 0.62), 6, 0.3)
        for s, k in ((-1, 0.9), (1, 0.6)):
            kit.mb('cry', 0.0).shard((nx - L * 0.95, s * 0.25 * u, zs - 0.03), (nx - L * (0.95 - k * 0.75), s * 0.8 * u * k, zs + 0.05 * u), clamp(0.16 * u, 0.12, 0.38), 6, 0.1)
    else:                                                     # kör burun: kor göz
        r = clamp(0.09 * h, 0.35, 1.1)
        kit.mb('shell3', 0.03).ring(nx - r * 1.5, 0, r, r * 0.6, zb, zb + 0.34 * u, 7)
        kit.mb('hot', 0.0).sphere(nx - r * 1.5, 0, zb + 0.3 * u, r * 0.55, sz=0.6)
    # kıç kor ağızları
    xe = -w / 2 + clamp(0.55 * u, 0.45, 1.2)
    y0, y1 = span_y(poly, xe)
    m = clamp(cls['eng'], 1, max(1, int((y1 - y0) / 0.8)))
    for i in range(m):
        cyy = y0 + (i + 0.5) * (y1 - y0) / m
        rr = clamp(min(0.32 * u, (y1 - y0) / m * 0.4), 0.2, 0.75)
        kit.mb('shell3', 0.03).cyl(xe, cyy, rr * 1.2, 0.05, zb + 0.34 * u, 7)
        kit.mb('lamp', 0.0).sphere(xe - rr * 0.1, cyy, zb + 0.33 * u, rr * 0.72, sz=0.35)


# ================================================================== Sayıcılar (orgu): dama küp bloklar

def edges(n, b, center):
    """0..n aralığını b'lik bloklara böl; center=True ise ortada tam blok, uçlarda artık."""
    if not center or (n // b) % 2 == 1 and n % b == 0:
        e = list(range(0, n, b)) + [n]
        return e
    mid0 = (n - b) // 2
    e = [mid0, mid0 + b]
    while e[0] > 0:
        e.insert(0, max(0, e[0] - b))
    while e[-1] < n:
        e.append(min(n, e[-1] + b))
    return e


def orgu(kit, w, h, layout, rng, cls):
    kind = cls['kind']
    cs, _, _ = cell_set(layout)
    u = clamp(min(w, h) / 6.0, 0.62, 2.3)
    b = max(1, int(round(min(w, h) / 5.0)))
    zb = 0.14
    gap = clamp(0.05 * b, 0.05, 0.14)
    ex, ey = edges(w, b, False), edges(h, b, True)
    filled = {}
    for i in range(len(ex) - 1):
        for j in range(len(ey) - 1):
            got = [(c, r) for c in range(ex[i], ex[i + 1]) for r in range(ey[j], ey[j + 1]) if (c, r) in cs]
            if got:
                filled[(i, j)] = (min(c for c, _ in got), max(c for c, _ in got) + 1, min(r for _, r in got), max(r for _, r in got) + 1)
    jm = next(j for j in range(len(ey) - 1) if ey[j] <= (h - 1) / 2 < ey[j + 1])        # orta blok satırı
    ymid = h / 2 - (ey[jm] + ey[jm + 1]) / 2
    imax = max(i for (i, j) in filled if j == jm)
    for (i, j), (c0, c1, r0, r1) in filled.items():
        x0, x1 = c0 - w / 2, c1 - w / 2
        y1, y0 = h / 2 - r0, h / 2 - r1
        cx, cy, sx, sy = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0
        rim = any((i + di, j + dj) not in filled for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        white = (i + j) % 2 == 0
        kit.mb('base', 0.03).box(cx, cy, sx - 0.04, sy - 0.04, 0.0, zb)
        zt = zb + (0.12 + 0.08 * ((i * 7 + j * 3) % 3)) * u if rim else zb + 0.08
        kit.mb('plate' if white else 'black', min(0.04 * b, 0.07), 2).box(cx, cy, sx - 2 * gap, sy - 2 * gap, zb, zt)
        m = min(sx, sy)
        if m < 0.9:
            continue
        if white:
            # iç içe kare oluk + ortada küçük siyah düğüm
            kit.mb('black', 0.0).box(cx, cy, sx * 0.74, sy * 0.74, zt, zt + 0.008)
            kit.mb('plate', 0.015, 1).box(cx, cy, sx * 0.74 - 0.07 * m, sy * 0.74 - 0.07 * m, zt, zt + 0.03)
            if (i + 2 * j) % 3 == 0:
                kit.mb('black', 0.01, 1).box(cx, cy, m * 0.2, m * 0.2, zt + 0.03, zt + 0.06)
        else:
            # kırmızı devre izi (L biçimli) + kenar bloklarında durum ışığı
            t = clamp(0.06 * m, 0.05, 0.14)
            sgn = 1 if (i + j) % 4 == 1 else -1
            if (i * 5 + j * 3) % 3 == 0:
                kit.mb('lamp', 0.0).box(cx, cy + sgn * sy * 0.22, sx * 0.56, t * 0.8, zt, zt + 0.008)
                kit.mb('lamp', 0.0).box(cx + sgn * sx * 0.28, cy, t * 0.8, sy * 0.44 + t, zt, zt + 0.008)
            else:
                kit.mb('deckd', 0.01, 1).box(cx, cy, sx * 0.5, sy * 0.5, zt, zt + 0.02)
            if rim and (i + j) % 4 == 1:
                kit.mb('lamp', 0.0).box(cx - sgn * sx * 0.2, cy - sgn * sy * 0.16, clamp(0.18 * m, 0.14, 0.42), clamp(0.18 * m, 0.14, 0.42), zt, zt + 0.02)
    # imza 1: orta blok satırının ORTASINDA kırmızı tarama çizgisi
    row = sorted(i for (i, j) in filled if j == jm)
    xa, xb = filled[(row[0], jm)][0] - w / 2 + 0.3 * b, filled[(row[-1], jm)][1] - w / 2 - 0.5 * b
    k = max(2, int((xb - xa) / (0.9 * b)))
    sw = clamp(0.1 * b, 0.1, 0.3)
    for i in range(k):
        if i % 3 == 2:
            continue
        kit.mb('lamp', 0.0).box(xa + (i + 0.5) * (xb - xa) / k, ymid, (xb - xa) / k * 0.8, sw, zb + 0.3 * u, zb + 0.3 * u + 0.012)
        kit.mb('black', 0.0).box(xa + (i + 0.5) * (xb - xa) / k, ymid, (xb - xa) / k * 0.8 + 0.1, sw * 2.4, zb + 0.02, zb + 0.3 * u)
    # imza 2: burunda kırmızı göz (blok içinde kalır)
    ex_ = filled[(imax, jm)][1] - w / 2 - 0.5 * min(b, filled[(imax, jm)][1] - filled[(imax, jm)][0])
    bwid = filled[(imax, jm)][1] - filled[(imax, jm)][0]
    rr = min(clamp(0.34 * b, 0.26, 1.0), 0.42 * bwid)
    ex_ = filled[(imax, jm)][1] - w / 2 - 0.5 * bwid
    zt = zb + 0.34 * u
    kit.mb('black', 0.02).cyl(ex_, ymid, rr, zb, zt, 8)
    kit.mb('plate', 0.012).ring(ex_, ymid, rr * 0.78, rr * 0.55, zt, zt + 0.03, 16)
    kit.mb('lamp', 0.0).sphere(ex_, ymid, zt, rr * 0.5, sz=0.5)
    # sınıf imzası
    if kind in ('carrier', 'nest', 'tower', 'battleship', 'dreadnought', 'cruiser'):
        # çekirdek: merkezde yükseltilmiş siyah küp + kırmızı halka; büyüklerde iki yan uydu küp
        R = clamp(0.2 * min(w, h), 0.7, 2.6)
        cxs = [(-w * 0.12, ymid)] + ([(-w * 0.3, ymid), (w * 0.1, ymid)] if kind in ('battleship', 'dreadnought') else [])
        for qx, qy in cxs:
            kit.mb('black', 0.03, 2).box(qx, qy, R * 1.5, R * 1.5, zb, zb + 0.4 * u)
            kit.mb('lamp', 0.0).ring(qx, qy, R * 0.6, R * 0.5, zb + 0.4 * u, zb + 0.4 * u + 0.012, 4)
            kit.mb('plate', 0.02, 1).box(qx, qy, R * 0.5, R * 0.5, zb + 0.4 * u, zb + 0.46 * u, math.pi / 4)
    if kind in ('carrier', 'nest', 'hauler', 'freighter', 'miner'):
        # kapı gözleri: üst ve alt kenar satırında kırmızı çerçeveli siyah kareler
        for (i, j), (c0, c1, r0, r1) in filled.items():
            if j in (jm - 1, jm + 1) and i % 2 == 0 and (c1 - c0) >= b and (r1 - r0) >= b:
                cx, cy = (c0 + c1) / 2 - w / 2, h / 2 - (r0 + r1) / 2
                s = (c1 - c0) * 0.5
                kit.mb('lamp', 0.0).box(cx, cy, s * 1.16, s * 1.16, zb + 0.3 * u, zb + 0.3 * u + 0.01)
                kit.mb('black', 0.01, 1).box(cx, cy, s, s, zb + 0.3 * u, zb + 0.3 * u + 0.03)
    if kind in ('scout', 'interceptor', 'destroyer', 'corvette', 'frigate'):
        # ok: orta satırın iki yanında öne bakan kırmızı chevron çifti
        for s in (-1, 1):
            yy = ymid + s * clamp(0.22 * h, 0.7, 1.4)
            for k in range(2):
                xx = w * 0.05 - k * clamp(0.6 * u, 0.5, 1.0)
                kit.mb('lamp', 0.0).box(xx, yy, clamp(0.5 * u, 0.4, 0.8), clamp(0.09 * u, 0.08, 0.16), zb + 0.3 * u, zb + 0.3 * u + 0.012, -s * 0.6)


# ================================================================== giriş

def build(style_key, hid, layout):
    h, w = len(layout), len(layout[0])
    st = STYLES[style_key]
    cls = CLS.get(hid, dict(kind='frigate', eng=2))

    def fn():
        p = P(st.paint, glow=GLOW[style_key], seed=seed_of(hid, style_key) + 7)
        kit = partlib.make_kit(st, p)
        mats2(kit, st)
        rng = random.Random(p.seed)
        if style_key in ('kehribar', 'mavi', 'korsan'):
            human(kit, w, h, layout, rng, cls, style_key)
        elif style_key == 'orun':
            orun(kit, w, h, layout, rng, cls)
        elif style_key == 'kul':
            kul(kit, w, h, layout, rng, cls)
        else:
            orgu(kit, w, h, layout, rng, cls)
        kit.finish()
    return w, h, fn
