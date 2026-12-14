"""İstasyonlar (8 arketip) + atlama kapısı — tur 3.
Kullanım: python stationlib.py [id ...]   (boş = hepsi)
Çıktı: /tmp/bl/out3/stations, /tmp/bl/out3/gates
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import lib2
import partlib
from lib2 import MB, chamfer_rect, glass_mat, glow_mat, hs_mat, pipe, rot2, tapered
from partlib import M, P, STYLES

pi = math.pi
OUT = os.environ.get('OUT4', '/tmp/bl/out4')
LV = 3  # istasyon seviyesi (1 çekirdek, 2 orta, 3 tam)


# ------------------------------------------------------------------ ortak

def K(seed, ramp=partlib.R_AMBER, glow=None, style='kehribar'):
    kit = partlib.make_kit(STYLES[style], P(ramp, glow=glow, seed=seed))
    m = kit.m
    m['win'] = M('st_win', lambda: glow_mat('st_win', '#ffd68a', 3.2, '#3a2a18'))
    m['winc'] = M('st_winc', lambda: glow_mat('st_winc', '#a8e4ff', 3.0, '#182a3a'))
    m['navg'] = M('st_navg', lambda: glow_mat('st_navg', '#6aff7a', 6.0, '#103018'))
    m['navr'] = M('st_navr', lambda: glow_mat('st_navr', '#ff4a3a', 6.0, '#301010'))
    m['navw'] = M('st_navw', lambda: glow_mat('st_navw', '#fff2c8', 6.0, '#302818'))
    m['hot'] = M('st_hot', lambda: glow_mat('st_hot', '#ff6a14', 7.0, '#5a1a08'))
    m['hot2'] = M('st_hot2', lambda: glow_mat('st_hot2', '#ffc24a', 9.0, '#6a3008'))
    m['ember'] = M('st_ember', lambda: glow_mat('st_ember', '#c8300c', 1.6, '#3a100a'))
    m['grow'] = M('st_grow', lambda: glow_mat('st_grow', '#8cff5a', 2.6, '#1c4a18'))
    m['gglass'] = M('st_gglass', lambda: glass_mat('st_gglass', '#245a2c', '#7ff05a', 1.1))
    m['solar'] = M('st_solar', lambda: hs_mat('st_solar', '#1f3550', var=0.12, wear='#4a6a8a', wear_amt=0.4, grime_amt=0.2, metal=0.6, rough=0.2))
    m['cargo_a'] = M('st_ca', lambda: hs_mat('st_ca', '#a85a30', var=0.1, wear='#d8a880'))
    m['cargo_b'] = M('st_cb', lambda: hs_mat('st_cb', '#3a7286', var=0.1, wear='#8ab8c4'))
    m['cargo_c'] = M('st_cc', lambda: hs_mat('st_cc', '#b09a3a', var=0.1, wear='#e0d48a'))
    m['rock'] = M('st_rock', lambda: hs_mat('st_rock', '#6e5e50', var=0.22, wear='#a89684', wear_amt=0.8, grime_amt=0.8, rough=0.9, metal=0.0, noise_scale=2.0, dmg=False))
    m['ore'] = M('st_ore', lambda: hs_mat('st_ore', '#8a5ac0', var=0.25, wear='#e3b8ff', wear_amt=1.2, grime_amt=0.6, rough=0.4, metal=0.5, emit='#b88aff', emit_str=0.5, dmg=False))
    m['tank'] = M('st_tank', lambda: hs_mat('st_tank', '#d8c8a4', var=0.05, wear='#fff4dc', wear_amt=0.6, grime='#5a3a20', grime_amt=0.7, rough=0.4))
    m['chan'] = M('st_chan', lambda: glow_mat('st_chan', '#bff4ff', 4.0, '#18303a'))
    return kit


def mb(kit, key, bev=0.03, seg=2):
    k = '%s@%g' % (key, bev)
    if k not in kit.b:
        kit.b[k] = MB(k, kit.m[key], bev, seg)
    return kit.b[k]


def pol(d, a, off=0.0):
    return rot2(d, off, a)


def sector(b, r0, r1, a0, a1, z0, z1, n=6):
    pts = [(r1 * math.cos(a0 + (a1 - a0) * i / n), r1 * math.sin(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]
    pts += [(r0 * math.cos(a1 + (a0 - a1) * i / n), r0 * math.sin(a1 + (a0 - a1) * i / n)) for i in range(n + 1)]
    b.prism(pts, z0, z1)


def truss(kit, p0, p1, z, w=0.18, r=0.045, key='metal', n=None):
    """İki raylı zikzak kafes kiriş."""
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    L = math.hypot(dx, dy)
    a = math.atan2(dy, dx)
    n = n or max(2, int(L / (w * 2.2)))
    b = mb(kit, key, 0.0)
    for s in (-1, 1):
        ox, oy = rot2(0, s * w, a)
        b.tube((p0[0] + ox, p0[1] + oy, z), (p1[0] + ox, p1[1] + oy, z), r, 8)
    for k in range(n):
        s = 1 if k % 2 == 0 else -1
        q0 = rot2(L * k / n, -s * w, a)
        q1 = rot2(L * (k + 1) / n, s * w, a)
        b.tube((p0[0] + q0[0], p0[1] + q0[1], z), (p0[0] + q1[0], p0[1] + q1[1], z), r * 0.7, 6)


def nav(kit, x, y, z, key='navg', r=0.075):
    r = max(r, 0.115)
    mb(kit, 'dark', 0.0).cyl(x, y, r * 1.5, z - 0.08, z, 10)
    mb(kit, key, 0.0).sphere(x, y, z + r * 0.4, r, u=12, v=6)


def win_arc(kit, r, z, n, key='win', w=0.2, d=0.1, a0=0.0, skip=()):
    """Daire üzerinde teğet pencere sırası."""
    w, d = w * 1.15, max(d, 0.15)
    for i in range(n):
        if i in skip:
            continue
        a = a0 + 2 * pi * i / n
        mb(kit, key, 0.0).box(r * math.cos(a), r * math.sin(a), d, w, z, z + 0.05, a)


def win_row(kit, cx, cy, n, step, z, a=0.0, key='win', w=0.16, d=0.1):
    """a yönünde dizili pencere sırası (merkez cx,cy)."""
    w, d = w * 1.1, max(d, 0.15)
    for i in range(n):
        t = (i - (n - 1) / 2) * step
        x, y = rot2(t, 0, a)
        mb(kit, key, 0.0).box(cx + x, cy + y, w, d, z, z + 0.05, a)


def panel_solar(kit, cx, cy, sx, sy, z, a=0.0, nx=3, ny=2):
    mb(kit, 'solar', 0.012).box(cx, cy, sx, sy, z, z + 0.05, a)
    for i in range(nx + 1):
        x, y = rot2((i / nx - 0.5) * sx, 0, a)
        mb(kit, 'metal', 0.0).box(cx + x, cy + y, 0.035, sy, z + 0.05, z + 0.075, a)
    for j in range(ny + 1):
        x, y = rot2(0, (j / ny - 0.5) * sy, a)
        mb(kit, 'metal', 0.0).box(cx + x, cy + y, sx, 0.035, z + 0.05, z + 0.075, a)


def dish(kit, x, y, z, r=0.32):
    mb(kit, 'metal', 0.0).tube((x, y, z - 0.3), (x, y, z), 0.05, 8)
    mb(kit, 'plate', 0.0).sphere(x, y, z, r, sz=0.28, u=20, v=8)
    mb(kit, 'dark', 0.0).sphere(x, y, z + 0.06, r * 0.72, sz=0.12, u=16, v=6)
    mb(kit, 'metal', 0.0).sphere(x, y, z + 0.12, 0.07)


def container(kit, x, y, a, rng, z=0.3, L=0.46, Wd=0.3):
    key = rng.choice(('cargo_a', 'cargo_b', 'cargo_c'))
    mb(kit, key, 0.02).box(x, y, L, Wd, z, z + 0.24, a)
    for t in (-0.28, 0.28):
        ox, oy = rot2(t * L, 0, a)
        mb(kit, 'dark', 0.0).box(x + ox, y + oy, 0.035, Wd * 0.9, z + 0.24, z + 0.255, a)


def tank_sphere(kit, x, y, r, z=0.2, band='acc'):
    zc = z + r * 0.75
    mb(kit, 'tank', 0.0).sphere(x, y, zc, r, sz=0.78, u=32, v=14)
    mb(kit, band, 0.0).torus(x, y, zc, r * 0.99, r * 0.07, nu=40, nv=8)
    # iki çapraz kuşak + vana kapağı
    for a in (pi / 4, 3 * pi / 4):
        pts = [(x + r * 1.0 * math.cos(a) * t, y + r * 1.0 * math.sin(a) * t, zc + r * 0.79 * math.sqrt(max(0, 1 - t * t))) for t in (-0.98, -0.7, -0.35, 0, 0.35, 0.7, 0.98)]
        pipe('strap', pts, r * 0.055, kit.m[band])
    mb(kit, 'metal', 0.02).cyl(x, y, r * 0.2, zc + r * 0.74, zc + r * 0.86, 12)
    mb(kit, 'gold', 0.0).cyl(x, y, r * 0.1, zc + r * 0.86, zc + r * 0.9, 8)


def hub_oct(kit, w, z0=0.0, body='hull', top='plate', h=0.8):
    mb(kit, 'base', 0.06).prism(chamfer_rect(w * 1.08, w * 1.08, w * 0.32), z0, z0 + h * 0.5)
    mb(kit, body, 0.07, 3).prism(chamfer_rect(w, w, w * 0.29), z0 + h * 0.15, z0 + h)
    mb(kit, top, 0.04).prism(chamfer_rect(w * 0.82, w * 0.82, w * 0.24), z0 + h, z0 + h + 0.14)


# ------------------------------------------------------------------ 1) ticaret: halka + konteyner

def station_trade():
    kit = K(88)
    rng = kit.rng
    R, N = 3.12, 12
    seg = 2 * pi * R / N
    for i in range(N if LV >= 2 else 0):
        a = 2 * pi * (i + 0.5) / N
        cx, cy = pol(R, a)
        t = a + pi / 2
        mb(kit, 'hull', 0.07, 3).cbox(cx, cy, seg * 0.86, 0.84, 0.2, 0.62, 0.16, t)
        mb(kit, 'paint' if i % 3 == 0 else 'plate', 0.035).cbox(cx, cy, seg * 0.6, 0.42, 0.62, 0.73, 0.09, t)
        if i % 3 == 0:
            mb(kit, 'dark', 0.01).box(cx, cy, seg * 0.3, 0.14, 0.73, 0.76, t)
        else:
            mb(kit, 'metal', 0.01).cyl(cx, cy, 0.12, 0.73, 0.79, 14)
        for s in (-1, 1):
            ox, oy = rot2(0, s * 0.31, t)
            for k in (-1, 1):
                kx, ky = rot2(k * seg * 0.2, 0, t)
                if rng.random() < 0.82:
                    mb(kit, 'win', 0.0).box(cx + ox + kx, cy + oy + ky, 0.3, 0.16, 0.6, 0.66, t)
        b = a + pi / N
        bx, by = pol(R, b)
        mb(kit, 'metal', 0.03).cbox(bx, by, 0.26, 0.98, 0.14, 0.68, 0.06, b + pi / 2)
    if LV >= 2:
        mb(kit, 'dark', 0.0).torus(0, 0, 0.3, R, 0.2, nu=96, nv=10, sz=0.6)
    # çapraz kafes kollar + konteyner yığınları
    for i in range(4 if LV >= 3 else 0):
        a = pi / 4 + i * pi / 2
        truss(kit, pol(1.25, a), pol(2.75, a), 0.3, w=0.14)
        pipe('feed', [pol(1.2, a) + (0.42,), pol(2.75, a) + (0.42,)], 0.05, kit.m['paint'])
        for d in (1.62, 2.16):
            for s in (-1, 1):
                x, y = pol(d, a, s * 0.44)
                container(kit, x, y, a, rng)
                if rng.random() < 0.6:
                    x2, y2 = pol(d + rng.uniform(-0.03, 0.03), a, s * 0.44)
                    container(kit, x2, y2, a, rng, z=0.54)
    # güneş panelleri (eksenlerde)
    for i in range(4):
        a = i * pi / 2
        mb(kit, 'metal', 0.0).tube(pol(1.2, a) + (0.3,), pol(2.75, a) + (0.3,), 0.05, 8)
        for s in (-1, 1):
            x, y = pol(2.0, a, s * 0.5)
            panel_solar(kit, x, y, 1.0, 0.6, 0.27, a, 3, 1)
    # yanaşma kolları
    for i in range(4):
        a = i * pi / 2
        x, y = pol(3.68, a)
        mb(kit, 'paint', 0.05).cbox(x, y, 0.56, 0.62, 0.2, 0.66, 0.1, a)
        x, y = pol(3.9, a)
        mb(kit, 'dark', 0.02).cbox(x, y, 0.12, 0.7, 0.24, 0.6, 0.04, a)
        x, y = pol(3.66, a)
        mb(kit, 'black', 0.0).box(x, y, 0.3, 0.3, 0.66, 0.68, a)
        nav(kit, *pol(3.82, a, 0.36), 0.66, 'navg')
        nav(kit, *pol(3.82, a, -0.36), 0.66, 'navr')
    # merkez
    hub_oct(kit, 2.7)
    mb(kit, 'paint', 0.04).prism(chamfer_rect(1.95, 1.95, 0.57), 0.94, 1.12)
    win_arc(kit, 1.12, 0.93, 16, 'win', w=0.22, d=0.1, a0=pi / 16)
    for i in range(8):
        a = i * pi / 4 + pi / 8
        x, y = pol(1.3, a)
        mb(kit, 'metal', 0.02).box(x, y, 0.2, 0.34, 0.5, 0.84, a)
    mb(kit, 'glass', 0.0).sphere(0, 0, 1.1, 0.78, sz=0.5, u=48, v=16)
    for i in range(6):
        a = i * pi / 3
        pts = [(0.78 * math.cos(a) * t, 0.78 * math.sin(a) * t, 1.1 + 0.39 * math.sqrt(max(0, 1 - t * t))) for t in (1.0, 0.7, 0.35, 0.0)]
        pipe('rib', pts, 0.04, kit.m['metal'])
    mb(kit, 'metal', 0.02).cyl(0, 0, 0.16, 1.44, 1.56, 14)
    mb(kit, 'navw', 0.0).sphere(0, 0, 1.6, 0.09)
    if LV >= 2:
        dish(kit, 0.98, -0.98, 1.25, 0.3)
    kit.finish()


# ------------------------------------------------------------------ 2) maden: yakalanmış kaya + matkap + cevher kolları

def rock(kit, x, y, r, rng, z=0.3, n=4, key='rock'):
    mb(kit, key, 0.0).sphere(x, y, z, r, sx=1.0, sy=0.86, sz=0.7, rot=rng.uniform(0, pi), u=9, v=6)
    for i in range(n):
        a = rng.uniform(0, 2 * pi)
        d = r * rng.uniform(0.35, 0.62)
        rr = r * rng.uniform(0.4, 0.62)
        mb(kit, key, 0.0).sphere(x + d * math.cos(a), y + d * math.sin(a), z + rng.uniform(0, 0.15), rr,
                                 sx=rng.uniform(0.8, 1.2), sy=rng.uniform(0.7, 1.0), sz=0.75, rot=rng.uniform(0, pi), u=7, v=5)


def station_mining():
    kit = K(21, partlib.R_MINE, glow='#e3b8ff')
    rng = kit.rng
    # yakalanmış asteroit (+X)
    rock(kit, 2.55, 0.05, 1.18, rng, z=0.25, n=6)
    for a, d, r in ((0.5, 0.75, 0.2), (2.2, 0.6, 0.17), (4.3, 0.8, 0.22), (5.4, 0.5, 0.15)):
        mb(kit, 'ore', 0.0).sphere(2.55 + d * math.cos(a), 0.05 + d * math.sin(a), 0.95, r, sz=0.6, u=6, v=4)
    # kıskaç kolları
    for s in (-1, 1):
        pts = [(0.9, s * 1.0, 0.6), (1.7, s * 1.62, 0.9), (2.9, s * 1.5, 0.95), (3.5, s * 0.75, 0.8)]
        tapered('claw', pts, 0.15, 0.1, kit.m['paint'])
        mb(kit, 'metal', 0.0).sphere(1.7, s * 1.62, 0.9, 0.2)
        mb(kit, 'dark', 0.0).sphere(3.5, s * 0.75, 0.8, 0.16)
        nav(kit, 2.9, s * 1.5, 1.14, 'navw', 0.07)
    # matkap: gövde + çizgili koni + lazer ucu
    mb(kit, 'metal', 0.03).box(1.2, 0, 0.5, 0.62, 0.5, 1.0)
    mb(kit, 'dark', 0.0).tube((1.3, 0, 0.95), (1.62, 0, 0.95), 0.3, 16)
    for k in range(4):
        x0 = 1.62 + k * 0.14
        r0, r1 = 0.27 - k * 0.055, 0.27 - (k + 1) * 0.055
        mb(kit, 'gold' if k % 2 == 0 else 'black', 0.0).tube((x0, 0, 0.95), (x0 + 0.14, 0, 0.95), r0, 14, r1)
    mb(kit, 'lamp', 0.0).sphere(2.2, 0, 0.98, 0.1)
    # merkez: eritme ocağı
    hub_oct(kit, 2.5, body='hull', top='plate', h=0.85)
    mb(kit, 'dark', 0.03).ring(-0.1, 0, 0.74, 0.5, 0.95, 1.2, 24)
    mb(kit, 'hot', 0.0).cyl(-0.1, 0, 0.52, 0.9, 1.08, 20)
    mb(kit, 'hot2', 0.0).cyl(-0.05, 0.08, 0.22, 1.08, 1.1, 12)
    for i in range(6):
        a = i * pi / 3 + pi / 6
        x, y = pol(0.74, a)
        mb(kit, 'metal', 0.01).cyl(-0.1 + x, y, 0.08, 1.2, 1.25, 8)
    win_row(kit, -0.1, 1.08, 3, 0.34, 0.97, 0, 'win', 0.22, 0.1)
    win_row(kit, -0.1, -1.08, 3, 0.34, 0.97, 0, 'win', 0.22, 0.1)
    partlib.stripes(kit, 0.62, -0.5, 0.98, 0.5, 0.99, 4)
    if LV >= 2:
        # cevher bantı (-X): kafes + açık kasalar
        truss(kit, (-1.2, 0), (-3.7, 0), 0.3, w=0.3, r=0.05)
        mb(kit, 'dark', 0.01).box(-2.45, 0, 2.5, 0.3, 0.3, 0.38)
        for k in range(4):
            x = -1.6 - k * 0.6
            mb(kit, 'acc_d' if k % 2 else 'metal', 0.02).box(x, 0, 0.46, 0.56, 0.36, 0.6)
            mb(kit, 'black', 0.0).box(x, 0, 0.34, 0.44, 0.6, 0.61)
            if k < 3:
                for j in range(3):
                    mb(kit, 'ore' if (k + j) % 2 else 'rock', 0.0).sphere(x + rng.uniform(-0.08, 0.08), (j - 1) * 0.13, 0.6, 0.12, sz=0.7, u=6, v=4)
        mb(kit, 'paint', 0.04).cbox(-3.72, 0, 0.4, 0.8, 0.2, 0.62, 0.1)
        nav(kit, -3.75, 0.28, 0.62, 'navg')
        nav(kit, -3.75, -0.28, 0.62, 'navr')
    # silo kolları (±Y)
    for s in ((-1, 1) if LV >= 3 else ()):
        truss(kit, (-0.2, s * 1.2), (-0.2, s * 2.5), 0.3, w=0.2)
        for dx in (-0.62, 0.42):
            x, y = -0.2 + dx + 0.1, s * 2.95
            mb(kit, 'hull', 0.03).cyl(x, y, 0.5, 0.15, 0.85, 20)
            mb(kit, 'acc', 0.0).torus(x, y, 0.62, 0.5, 0.05, nu=28, nv=6)
            mb(kit, 'plate', 0.0).cyl(x, y, 0.5, 0.85, 1.05, 20, r2=0.2)
            mb(kit, 'acc_d', 0.0).cyl(x, y, 0.2, 1.05, 1.1, 12)
            mb(kit, 'lamp', 0.0).cyl(x, y, 0.09, 1.1, 1.12, 8)
        mb(kit, 'metal', 0.03).box(-0.2, s * 2.95, 0.5, 0.3, 0.2, 0.6)
        mb(kit, 'paint', 0.03).cbox(-0.2, s * 3.6, 0.9, 0.4, 0.2, 0.55, 0.08)
        nav(kit, -0.2, s * 3.72, 0.56, 'navw')
        # bağlı küçük kayalar
        rock(kit, -1.7, s * 2.2, 0.36, rng, z=0.2, n=2)
        mb(kit, 'metal', 0.0).tube((-0.9, s * 1.0, 0.5), (-1.6, s * 2.05, 0.4), 0.03, 6)
    dish(kit, -0.85, 0.85, 1.25, 0.26)
    kit.finish()


# ------------------------------------------------------------------ 3) dökümhane: fırın yarığı + bacalar + radyatör kanatları

def station_forge():
    kit = K(33, partlib.R_ORANGE, glow='#ffb060')
    rng = kit.rng
    # radyatör kanatları (±Y)
    for s in ((-1, 1) if LV >= 3 else ()):
        mb(kit, 'base', 0.03).box(0.1, s * 2.0, 0.5, 1.0, 0.25, 0.55)
        mb(kit, 'dark', 0.02).box(0.1, s * 2.95, 4.3, 1.25, 0.2, 0.34)
        for k in range(9):
            x = 0.1 + (k - 4) * 0.47
            mb(kit, 'metal', 0.02).box(x, s * 2.95, 0.26, 1.36, 0.3, 0.52)
            if k < 8:
                mb(kit, 'ember' if k in (0, 7) else 'hot', 0.0).box(x + 0.235, s * 2.95, 0.12, 1.1 - abs(k - 3.5) * 0.08, 0.3, 0.36)
        mb(kit, 'paint', 0.03).box(0.1, s * 3.68, 4.5, 0.2, 0.24, 0.6)
        nav(kit, -2.05, s * 3.68, 0.62, 'navr')
        nav(kit, 2.25, s * 3.68, 0.62, 'navg')
    # ana fırın gövdesi
    mb(kit, 'base', 0.06).cbox(0.1, 0, 4.5, 3.2, 0.0, 0.5, 0.5)
    mb(kit, 'hull', 0.08, 3).cbox(0.1, 0, 4.2, 2.9, 0.15, 0.95, 0.45)
    mb(kit, 'plate', 0.04).cbox(0.1, 0, 3.5, 2.1, 0.95, 1.1, 0.3)
    # erimiş metal yarığı + ızgara
    mb(kit, 'black', 0.0).cbox(0.25, 0, 2.7, 1.1, 1.1, 1.13, 0.15)
    mb(kit, 'hot', 0.0).cbox(0.25, 0, 2.5, 0.9, 1.08, 1.15, 0.12)
    mb(kit, 'hot2', 0.0).cbox(0.25, 0, 2.2, 0.36, 1.15, 1.16, 0.1)
    for k in range(4):
        mb(kit, 'dark', 0.02).box(0.25 + (k - 1.5) * 0.66, 0, 0.16, 1.24, 1.12, 1.26)
    mb(kit, 'dark', 0.03).box(0.25, 0.62, 2.9, 0.16, 1.1, 1.24)
    mb(kit, 'dark', 0.03).box(0.25, -0.62, 2.9, 0.16, 1.1, 1.24)
    partlib.stripes(kit, -1.2, 0.82, 1.7, 1.0, 1.1, 9)
    partlib.stripes(kit, -1.2, -1.0, 1.7, -0.82, 1.1, 9)
    win_row(kit, 0.1, 1.4, 5, 0.5, 0.93, 0, 'win', 0.26, 0.1)
    win_row(kit, 0.1, -1.4, 5, 0.5, 0.93, 0, 'win', 0.26, 0.1)
    # bacalar (-X)
    mb(kit, 'base', 0.05).cbox(-2.75, 0, 1.5, 3.3, 0.1, 0.7, 0.3)
    for y, r in ((-1.1, 0.44), (0.0, 0.52), (1.1, 0.44)):
        x = -2.95
        mb(kit, 'metal', 0.0).cyl(x, y, r, 0.6, 1.7, 22, r2=r * 0.82)
        mb(kit, 'paint', 0.0).torus(x, y, 1.05, r * 0.94, 0.06, nu=28, nv=6)
        mb(kit, 'dark', 0.0).torus(x, y, 1.68, r * 0.8, 0.07, nu=28, nv=6)
        mb(kit, 'hot', 0.0).cyl(x, y, r * 0.66, 1.6, 1.71, 16)
        mb(kit, 'hot2', 0.0).cyl(x, y, r * 0.3, 1.71, 1.72, 10)
    pipe('fp', [(-2.2, -1.1, 0.9), (-1.9, -0.6, 1.0), (-1.9, 0.6, 1.0), (-2.2, 1.1, 0.9)], 0.09, kit.m['metal'])
    if LV >= 2:
        # döküm hattı (+X): külçe bandı + pota
        mb(kit, 'dark', 0.02).box(3.0, 0, 1.7, 0.6, 0.25, 0.5)
        mb(kit, 'metal', 0.02).box(3.0, 0.34, 1.7, 0.09, 0.3, 0.6)
        mb(kit, 'metal', 0.02).box(3.0, -0.34, 1.7, 0.09, 0.3, 0.6)
        for k, key in enumerate(('hot2', 'hot2', 'hot', 'ember')):
            mb(kit, key, 0.0).box(2.42 + k * 0.38, 0, 0.24, 0.4, 0.5, 0.58)
        mb(kit, 'paint', 0.04).cbox(3.72, 0, 0.4, 1.0, 0.2, 0.66, 0.1)
        nav(kit, 3.78, 0.36, 0.68, 'navg')
        nav(kit, 3.78, -0.36, 0.68, 'navr')
        for s in (-1, 1):
            mb(kit, 'metal', 0.02).cyl(2.55, s * 1.05, 0.34, 0.3, 0.8, 16)
            mb(kit, 'dark', 0.0).cyl(2.55, s * 1.05, 0.26, 0.8, 0.82, 14)
            mb(kit, 'ember', 0.0).cyl(2.55, s * 1.05, 0.18, 0.82, 0.83, 12)
    kit.finish()


# ------------------------------------------------------------------ 4) çiftlik: cam sera yaprakları

def greenhouse(kit, d, a, L=2.1, Wd=1.0, i=0):
    cx, cy = pol(d, a)
    mb(kit, 'hull', 0.05).cbox(cx, cy, L + 0.16, Wd + 0.16, 0.15, 0.42, 0.26, a)
    mb(kit, 'gglass', 0.0).sphere(cx, cy, 0.42, 1.0, sx=L / 2, sy=Wd / 2, sz=0.42, rot=a, u=32, v=12)
    # kaburgalar
    for t in (-0.6, -0.2, 0.2, 0.6):
        lx = t * L / 2 * 1.0
        hw = Wd / 2 * math.sqrt(1 - t * t)
        pts = []
        for k in range(5):
            ph = pi * k / 4
            x, y = rot2(lx, hw * math.cos(ph), a)
            pts.append((cx + x, cy + y, 0.42 + 0.42 * math.sqrt(1 - t * t) * math.sin(ph) + 0.01))
        pipe('grib', pts, 0.04, kit.m['plate'])
    # omurga büyüme ışığı
    for t in (-0.4, 0.0, 0.4):
        x, y = rot2(t * L / 2, 0, a)
        mb(kit, 'grow', 0.0).box(cx + x, cy + y, 0.26, 0.1, 0.83, 0.86, a)
    x, y = pol(d + L / 2 + 0.1, a)
    mb(kit, 'paint', 0.03).cbox(x, y, 0.26, 0.5, 0.15, 0.5, 0.06, a)
    nav(kit, x, y, 0.52, 'navg' if i % 2 == 0 else 'navw', 0.07)


def station_farm():
    kit = K(44, partlib.R_GREEN, glow='#9be06a')
    for i in range(6):
        if (LV == 1 and i % 3) or (LV == 2 and i % 2):
            continue
        a = i * pi / 3 + pi / 6
        mb(kit, 'metal', 0.0).tube(pol(1.0, a) + (0.4,), pol(1.7, a) + (0.4,), 0.16, 12)
        mb(kit, 'acc', 0.0).tube(pol(1.3, a) + (0.4,), pol(1.45, a) + (0.4,), 0.2, 12)
        greenhouse(kit, 2.62, a, i=i)
        # yapraklar arası su tankı
        b = a + pi / 6
        x, y = pol(1.62, b)
        mb(kit, 'tank', 0.0).sphere(x, y, 0.5, 0.3, sz=0.8, u=20, v=10)
        mb(kit, 'cargo_b', 0.0).torus(x, y, 0.5, 0.3, 0.035, nu=24, nv=6)
        mb(kit, 'metal', 0.0).tube(pol(1.1, b) + (0.4,), pol(1.4, b) + (0.4,), 0.06, 8)
    hub_oct(kit, 2.3, h=0.7)
    mb(kit, 'acc', 0.04).ring(0, 0, 0.98, 0.8, 0.84, 0.98, 32)
    mb(kit, 'gglass', 0.0).sphere(0, 0, 0.9, 0.84, sz=0.55, u=48, v=16)
    for i in range(6):
        a = i * pi / 3
        pts = [(0.84 * math.cos(a) * t, 0.84 * math.sin(a) * t, 0.9 + 0.46 * math.sqrt(max(0, 1 - t * t))) for t in (1.0, 0.7, 0.35, 0.0)]
        pipe('rib', pts, 0.045, kit.m['plate'])
    mb(kit, 'plate', 0.02).cyl(0, 0, 0.17, 1.3, 1.42, 14)
    mb(kit, 'grow', 0.0).sphere(0, 0, 1.45, 0.1)
    win_arc(kit, 1.06, 0.72, 12, 'win', w=0.2, d=0.1, a0=pi / 12)
    kit.finish()


# ------------------------------------------------------------------ 5) sınır karakolu: zırhlı yıldız kale + taret burçları

def station_frontier():
    kit = K(55, partlib.R_STEEL, glow='#ffb060')
    # eksen zırh burunları (kama)
    for i in range(4):
        a = i * pi / 2
        mb(kit, 'base', 0.05).prism([(1.2, -1.0), (2.9, -0.55), (3.85, 0), (2.9, 0.55), (1.2, 1.0)], 0.1, 0.5, rot=a)
        mb(kit, 'hull', 0.06).prism([(1.2, -0.8), (2.8, -0.4), (3.55, 0), (2.8, 0.4), (1.2, 0.8)], 0.5, 0.78, rot=a)
        mb(kit, 'plate', 0.03).prism([(1.5, -0.5), (2.6, -0.24), (3.1, 0), (2.6, 0.24), (1.5, 0.5)], 0.78, 0.9, rot=a)
        x, y = pol(2.05, a)
        mb(kit, 'dark', 0.01).box(x, y, 0.7, 0.14, 0.9, 0.93, a)
        if i == 0:
            partlib.stripes(kit, 2.5, -0.3, 2.95, 0.3, 0.905, 3)
        nav(kit, *pol(3.6, a), 0.6, 'navr' if i % 2 else 'navg', 0.08)
    # çapraz burçlar + taretler
    for i in range(4):
        if LV == 1 or (LV == 2 and i % 2):
            continue
        a = pi / 4 + i * pi / 2
        x, y = pol(1.9, a)
        mb(kit, 'metal', 0.04).box(x, y, 1.5, 0.7, 0.15, 0.6, a)
        x, y = pol(2.95, a)
        mb(kit, 'base', 0.05).cyl(x, y, 0.98, 0.1, 0.55, 8)
        mb(kit, 'hull', 0.06).cyl(x, y, 0.86, 0.55, 0.8, 8)
        mb(kit, 'gold', 0.0).ring(x, y, 0.72, 0.62, 0.8, 0.825, 24)
        lib2.turret(kit, x, y, 0.5, 0.8, ang=a, barrels=2, body='paint', metal='metal', dark='dark')
    # çekirdek
    mb(kit, 'base', 0.06).prism(chamfer_rect(3.5, 3.5, 1.05), 0.0, 0.6)
    mb(kit, 'hull', 0.08, 3).prism(chamfer_rect(3.2, 3.2, 0.95), 0.2, 1.0)
    for i in range(8):
        a = i * pi / 4
        x, y = pol(1.3, a)
        mb(kit, 'plate', 0.035).cbox(x, y, 0.52, 0.86, 1.0, 1.13, 0.1, a)
        x, y = pol(1.3, a)
        mb(kit, 'rivet', 0.0).cyl(x, y, 0.07, 1.13, 1.17, 8)
    mb(kit, 'paint', 0.05).prism(chamfer_rect(1.7, 1.7, 0.5), 1.0, 1.4)
    win_arc(kit, 0.86, 1.37, 8, 'winc', w=0.3, d=0.1, a0=pi / 8)
    mb(kit, 'dark', 0.04).prism(chamfer_rect(1.1, 1.1, 0.32), 1.4, 1.58)
    mb(kit, 'metal', 0.0).cyl(0, 0, 0.12, 1.58, 1.9, 10)
    mb(kit, 'navr', 0.0).sphere(0, 0, 1.94, 0.09)
    dish(kit, 0.3, -0.3, 1.75, 0.24)
    kit.finish()


# ------------------------------------------------------------------ 6) fabrika: C biçimli tersane + vinç + montaj kolları

def station_factory():
    kit = K(66, partlib.R_GOLD, glow='#c09aff')
    rng = kit.rng
    m = kit.m
    m['weld'] = M('st_weld', lambda: glow_mat('st_weld', '#c9a8ff', 8.0, '#2a1a4a'))
    # iskele kirişleri
    for s in (-1, 1):
        mb(kit, 'base', 0.05).box(0.6, s * 2.75, 6.5, 0.95, 0.1, 0.5)
        mb(kit, 'hull', 0.05).box(0.6, s * 2.75, 6.3, 0.72, 0.5, 0.74)
        for k in range(5):
            x = -1.5 + k * 1.15
            mb(kit, 'plate', 0.03).cbox(x, s * 2.75, 0.8, 0.5, 0.74, 0.82, 0.06)
            mb(kit, 'win', 0.0).box(x, s * 2.34, 0.3, 0.1, 0.56, 0.7)
        partlib.stripes(kit, 3.3, s * 2.75 - 0.3, 3.8, s * 2.75 + 0.3, 0.745, 3)
        nav(kit, 3.78, s * 3.1, 0.76, 'navg' if s > 0 else 'navr')
        nav(kit, 3.78, s * 2.4, 0.76, 'navw', 0.06)
        # ray
        mb(kit, 'dark', 0.01).box(1.0, s * 2.2, 5.4, 0.12, 0.74, 0.86)
    # atölye bloğu (-X)
    mb(kit, 'base', 0.06).cbox(-2.9, 0, 1.9, 6.4, 0.0, 0.6, 0.35)
    mb(kit, 'hull', 0.07, 3).cbox(-2.95, 0, 1.6, 5.0, 0.3, 1.05, 0.3)
    mb(kit, 'paint', 0.04).cbox(-3.05, 0, 1.0, 3.4, 1.05, 1.2, 0.18)
    for k in range(3):
        partlib.vent(kit, -3.05, (k - 1) * 1.05, 0.6, 0.6, 1.22, horiz=False, n=4)
    mb(kit, 'black', 0.0).box(-2.13, 0, 0.06, 2.2, 0.3, 0.95)
    win_row(kit, -2.2, 1.8, 3, 0.36, 1.03, pi / 2, 'win', 0.22, 0.1)
    win_row(kit, -2.2, -1.8, 3, 0.36, 1.03, pi / 2, 'win', 0.22, 0.1)
    for s in (-1, 1):
        mb(kit, 'metal', 0.0).cyl(-3.45, s * 2.05, 0.26, 1.0, 1.6, 14, r2=0.2)
        mb(kit, 'dark', 0.0).cyl(-3.45, s * 2.05, 0.15, 1.6, 1.62, 10)
    # yapım halindeki gemi: omurga + kaburgalar + kısmi kaplama
    mb(kit, 'metal', 0.02).box(0.7, 0, 4.2, 0.2, 0.2, 0.45)
    hw = lambda t: 1.05 * (1 - max(0.0, t - 0.45) ** 2 * 2.6)
    for k in range(9):
        t = k / 8
        x = -1.3 + t * 3.9
        w = hw(t)
        mb(kit, 'metal', 0.015).box(x, 0, 0.11, w * 2, 0.25, 0.5)
    for s in (-1, 1):
        pts = [(-1.3 + k / 8 * 3.9, s * hw(k / 8), 0.42) for k in range(0, 9, 2)] + [(2.95, 0, 0.42)]
        pipe('str', pts, 0.055, m['metal'])
    mb(kit, 'plate', 0.04).prism([(-1.35, -1.08), (-0.1, -1.08), (0.25, -0.5), (0.25, 0.5), (-0.1, 1.08), (-1.35, 1.08)], 0.5, 0.64)
    mb(kit, 'paint', 0.03).cbox(-0.75, 0, 0.7, 0.9, 0.64, 0.78, 0.12)
    mb(kit, 'winc', 0.0).box(-0.45, 0, 0.1, 0.5, 0.74, 0.8)
    mb(kit, 'plate', 0.03).prism([(0.35, 0.2), (1.2, 0.2), (1.2, 1.02), (0.35, 1.02)], 0.5, 0.6)
    # köprü vinçleri
    for x, ty in ((1.75, 0.55), (3.05, -0.8)):
        mb(kit, 'gold', 0.03).box(x, 0, 0.34, 4.7, 1.25, 1.45)
        for k in range(7):
            mb(kit, 'black', 0.0).box(x, (k - 3) * 0.66, 0.35, 0.16, 1.45, 1.46)
        for s in (-1, 1):
            mb(kit, 'metal', 0.03).box(x, s * 2.2, 0.6, 0.36, 0.86, 1.3)
        mb(kit, 'dark', 0.03).box(x, ty, 0.56, 0.5, 1.4, 1.6)
        mb(kit, 'metal', 0.0).tube((x, ty, 1.4), (x, ty, 0.7), 0.035, 6)
        mb(kit, 'navw', 0.0).sphere(x + 0.2, ty, 1.63, 0.07)
    container(kit, 3.05, -0.8, 0, rng, z=0.5, L=0.6, Wd=0.4)
    # montaj kolları + kaynak ışığı
    for bx, s, tx, ty in ((-0.3, 1, 0.55, 1.05), (0.75, -1, 0.3, -0.95), (2.4, 1, 2.2, 0.55), (-0.9, -1, -0.2, -1.1)):
        by = s * 2.2
        mb(kit, 'acc', 0.03).cyl(bx, by, 0.24, 0.86, 1.0, 12)
        ex, ey = (bx + tx) / 2 + 0.25, (by + ty) / 2 + s * 0.2
        mb(kit, 'acc', 0.0).tube((bx, by, 1.0), (ex, ey, 1.15), 0.09, 10)
        mb(kit, 'dark', 0.0).sphere(ex, ey, 1.15, 0.13)
        mb(kit, 'metal', 0.0).tube((ex, ey, 1.15), (tx, ty, 0.72), 0.065, 8)
        mb(kit, 'weld', 0.0).sphere(tx, ty, 0.68, 0.1)
    kit.finish()


# ------------------------------------------------------------------ 7) rafineri: tank kümeleri + borular + meşale

def station_refinery():
    kit = K(77, partlib.R_ORANGE, glow='#ffb060')
    # platform
    mb(kit, 'base', 0.05).prism(chamfer_rect(3.0, 3.0, 0.8), 0.0, 0.35, ox=0.2)
    truss(kit, (-3.3, -1.7), (-3.3, 1.7), 0.2, w=0.16)
    # büyük küre tanklar (-X yayı)
    for a in (2 * pi / 3, pi, 4 * pi / 3):
        x, y = pol(2.62, a)
        mb(kit, 'metal', 0.0).tube(pol(1.0, a) + (0.3,), (x, y, 0.3), 0.14, 10)
        mb(kit, 'dark', 0.03).cyl(x, y, 0.8, 0.1, 0.35, 8)
        tank_sphere(kit, x, y, 1.0, 0.2, 'acc')
    # yatay tanklar (+X alt)
    for k in range(3):
        y = -1.25 - k * 0.78
        mb(kit, 'tank', 0.0).tube((1.2, y, 0.6), (3.2, y, 0.6), 0.34, 18)
        mb(kit, 'tank', 0.0).sphere(1.2, y, 0.6, 0.34, sx=0.6)
        mb(kit, 'tank', 0.0).sphere(3.2, y, 0.6, 0.34, sx=0.6)
        for x in (1.6, 2.8):
            mb(kit, 'cargo_b' if k != 1 else 'acc', 0.0).tube((x - 0.07, y, 0.6), (x + 0.07, y, 0.6), 0.37, 18)
        mb(kit, 'dark', 0.02).box(2.2, y, 0.2, 0.3, 0.86, 0.98)
    mb(kit, 'metal', 0.03).box(2.2, -2.05, 0.3, 2.3, 0.1, 0.4)
    mb(kit, 'paint', 0.04).cbox(3.7, -2.05, 0.36, 1.5, 0.2, 0.6, 0.08)
    nav(kit, 3.74, -1.5, 0.62, 'navg')
    nav(kit, 3.74, -2.6, 0.62, 'navr')
    pipe('p1', [(1.0, -0.6, 0.7), (1.7, -0.8, 1.05), (2.2, -1.25, 1.0), (2.2, -2.81, 1.0)], 0.08, kit.m['acc'])
    # damıtma kuleleri (merkez)
    for x, y, r, h in ((0.0, 0.25, 0.56, 1.9), (0.75, -0.3, 0.42, 1.5), (-0.5, -0.6, 0.36, 1.25)):
        mb(kit, 'hull', 0.0).cyl(x, y, r, 0.3, h, 22)
        for z in (0.6, 0.95, 1.3):
            if z < h - 0.2:
                mb(kit, 'metal', 0.0).torus(x, y, z, r, 0.05, nu=28, nv=6)
        mb(kit, 'plate', 0.0).sphere(x, y, h, r, sz=0.45, u=24, v=8)
        mb(kit, 'paint', 0.0).cyl(x, y, r * 0.3, h + r * 0.38, h + r * 0.38 + 0.1, 10)
    mb(kit, 'navw', 0.0).sphere(0.0, 0.25, 2.26, 0.08)
    mb(kit, 'acc', 0.0).torus(0.15, -0.1, 0.45, 1.25, 0.08, nu=64, nv=8)
    win_row(kit, 0.2, 1.4, 4, 0.4, 0.33, 0, 'win', 0.24, 0.1)
    # boru rafı (+Y) ve meşale kolu
    for k in range(3):
        y = 1.75 + k * 0.24
        pipe('rack', [(-1.3, y, 0.45), (0.5, y, 0.45), (1.9, y + 0.1, 0.45)], 0.07, kit.m['metal' if k != 1 else 'acc'])
    for x in (-1.0, 0.0, 1.0):
        mb(kit, 'dark', 0.02).box(x, 2.0, 0.14, 0.9, 0.2, 0.56)
    mb(kit, 'metal', 0.03).cyl(1.5, 2.1, 0.4, 0.15, 0.75, 14)
    mb(kit, 'dark', 0.0).cyl(1.5, 2.1, 0.3, 0.75, 0.78, 12)
    truss(kit, (1.6, 2.2), (3.2, 3.25), 0.5, w=0.16)
    mb(kit, 'dark', 0.0).cyl(3.3, 3.3, 0.24, 0.3, 0.95, 12, r2=0.17)
    mb(kit, 'hot', 0.0).sphere(3.3, 3.3, 1.02, 0.22, sz=0.7)
    mb(kit, 'hot2', 0.0).sphere(3.34, 3.34, 1.12, 0.12)
    mb(kit, 'ember', 0.0).sphere(3.52, 3.5, 1.0, 0.14)
    # küçük tank çifti (+X üst)
    for x, y in ((2.35, 0.55), (3.05, 1.05)):
        mb(kit, 'metal', 0.0).tube((1.2, 0.3, 0.3), (x, y, 0.3), 0.08, 8)
        tank_sphere(kit, x, y, 0.5, 0.15, 'cargo_b')
    kit.finish()


# ------------------------------------------------------------------ 8) uzaylı: sarmal kabuk + kristal + dokunaç

def station_alien():
    kit = K(99, partlib.R_VIOLET, glow='#c8a4ff', style='orun')
    rng = kit.rng
    m = kit.m
    m['orb'] = M('st_orb', lambda: glow_mat('st_orb', '#8affea', 5.0, '#104a40'))
    m['pore'] = M('st_pore', lambda: glow_mat('st_pore', '#b89aff', 4.0, '#2a1f4c'))
    # sarmal kabuk: büyüyen odacıklar (sınır kutusu merkeze alınır)
    n = 15
    ch = []
    for k in range(n):
        t = k / (n - 1)
        ang = 0.6 + k * 0.62
        rad = 0.28 * math.exp(0.132 * k)
        ch.append((rad * math.cos(ang), rad * math.sin(ang), 0.3 + 0.82 * t ** 1.25, t, ang))
    ox = (min(c[0] - c[2] for c in ch) + max(c[0] + c[2] for c in ch)) / 2
    oy = (min(c[1] - c[2] for c in ch) + max(c[1] + c[2] for c in ch)) / 2
    # dokunaçlar: kabuğun altından, hepsi aynı yöne kıvrılır
    for i in range(6):
        a0 = i * pi / 3 + 0.2
        L = 3.55 if i % 2 == 0 else 3.2
        pts = []
        for j in range(7):
            t = j / 6
            a = a0 + 0.95 * t * t
            d = 1.0 + (L - 1.0) * t
            pts.append((d * math.cos(a), d * math.sin(a), 0.22 + 0.12 * math.sin(t * pi)))
        tapered('tent', pts, 0.24, 0.09, m['hull'])
        ex, ey, ez = pts[-1]
        mb(kit, 'dark', 0.0).sphere(ex, ey, ez, 0.24, sz=0.7)
        mb(kit, 'orb', 0.0).sphere(ex, ey, ez + 0.1, 0.17)
        for j in (3, 4):
            mx, my, mz = pts[j]
            mb(kit, 'orb', 0.0).sphere(mx, my, mz + 0.12, 0.085)
    for k, (x, y, r, t, ang) in enumerate(ch):
        x, y = x - ox, y - oy
        mb(kit, 'hull' if k % 2 else 'plate', 0.0).sphere(x, y, 0.4 + 0.1 * t, r, sz=0.62, u=28, v=12)
        if k >= 4:
            mb(kit, 'dark', 0.0).torus(x, y, 0.4 + 0.1 * t + r * 0.36, r * 0.55, 0.045, nu=28, nv=6)
            mb(kit, 'pore', 0.0).sphere(x, y, 0.4 + 0.1 * t + r * 0.58, max(0.1, r * 0.2), sz=0.5)
        if k >= 9:
            # odacık sırtında dışa bakan kristal diken
            da = math.atan2(y + oy, x + ox)
            L = 0.55 + 0.5 * t
            bx, by = x + r * 0.72 * math.cos(da), y + r * 0.72 * math.sin(da)
            tx, ty = x + (r * 0.72 + L) * math.cos(da), y + (r * 0.72 + L) * math.sin(da)
            lim = 3.8 / max(3.8, math.hypot(tx, ty))
            mb(kit, 'crystal', 0.0).shard((bx, by, 0.45), (tx * lim, ty * lim, 0.8), 0.17 + 0.1 * t, 6, twist=k)
    # çekirdek kristal (sarmalın gözü)
    mb(kit, 'crystal', 0.0).shard((-ox, -oy, 0.5), (-ox, -oy, 1.5), 0.3, 6)
    for i in range(5):
        a = i * 2 * pi / 5 + 0.3
        mb(kit, 'crystal', 0.0).shard((-ox + 0.2 * math.cos(a), -oy + 0.2 * math.sin(a), 0.5), (-ox + 0.66 * math.cos(a), -oy + 0.66 * math.sin(a), 1.05), 0.15, 6, twist=a)
    kit.finish()


# ------------------------------------------------------------------ atlama kapısı (10x10)

def gate_ring():
    kit = K(111, partlib.R_AMBER, glow='#ffd98a')
    R0, R1 = 3.2, 4.38
    N = 12
    gap = math.radians(3.2)
    mb(kit, 'base', 0.0).ring(0, 0, R1 - 0.08, R0, 0.0, 0.36, 96)
    mb(kit, 'dark', 0.0).ring(0, 0, R0 + 0.16, R0 + 0.02, 0.36, 0.5, 96)
    for i in range(N):
        a0 = 2 * pi * i / N + gap / 2
        a1 = 2 * pi * (i + 1) / N - gap / 2
        am = (a0 + a1) / 2
        diag = i % 3 == 1
        sector(mb(kit, 'hull', 0.06), R0 + 0.14, R1, a0, a1, 0.3, 0.72, 6)
        ins = math.radians(3.0)
        sector(mb(kit, 'paint' if i % 3 == 0 else 'plate', 0.035), R0 + 0.42, R1 - 0.2, a0 + ins, a1 - ins, 0.72, 0.84, 6)
        # enerji kanalı: plakanın ortasında yay
        ins2 = math.radians(6.0)
        sector(mb(kit, 'black', 0.0), 3.69, 3.93, a0 + ins2 * 0.8, a1 - ins2 * 0.8, 0.84, 0.855, 5)
        sector(mb(kit, 'chan', 0.0), 3.75, 3.87, a0 + ins2, a1 - ins2, 0.84, 0.87, 5)
        # iç dudak yayıcı dişi
        x, y = pol(R0 + 0.16, am)
        mb(kit, 'metal', 0.03).cbox(x, y, 0.36, 0.56, 0.36, 0.66, 0.08, am)
        x, y = pol(R0 + 0.06, am)
        mb(kit, 'chan', 0.0).box(x, y, 0.1, 0.3, 0.5, 0.69, am)
        # ek yeri: kelepçe + ışık yarığı
        b = 2 * pi * i / N
        x, y = pol(3.8, b)
        mb(kit, 'ember' if False else 'black', 0.0).box(x, y, 1.1, 0.12, 0.3, 0.42, b)
        for d in (3.48, 4.14):
            x, y = pol(d, b)
            mb(kit, 'metal', 0.03).cbox(x, y, 0.3, 0.42, 0.4, 0.8, 0.06, b)
            mb(kit, 'rivet', 0.0).cyl(x, y, 0.08, 0.8, 0.84, 8)
        for d in (4.2,):
            for s in (-1, 1):
                x, y = pol(d, am, s * 0.62)
                mb(kit, 'rivet', 0.0).cyl(x, y, 0.065, 0.72, 0.76, 8)
    # 4 çapraz pilon: dış yayıcı + lamba
    for i in range(4):
        a = pi / 4 + i * pi / 2
        x, y = pol(4.38, a)
        mb(kit, 'base', 0.05).cbox(x, y, 1.0, 0.95, 0.15, 0.7, 0.2, a)
        mb(kit, 'paint', 0.04).cbox(x, y, 0.8, 0.7, 0.7, 0.9, 0.16, a)
        x, y = pol(4.6, a)
        mb(kit, 'dark', 0.0).cyl(x, y, 0.27, 0.9, 0.98, 16)
        mb(kit, 'lamp', 0.0).sphere(x, y, 1.0, 0.19, sz=0.7)
        for s in (-1, 1):
            x, y = pol(4.1, a, s * 0.62)
            mb(kit, 'metal', 0.02).box(x, y, 0.7, 0.16, 0.3, 0.78, a)
    # eksen seyir lambaları
    for i in range(4):
        a = i * pi / 2
        x, y = pol(4.36, a)
        mb(kit, 'metal', 0.03).cbox(x, y, 0.3, 0.5, 0.3, 0.8, 0.06, a)
        nav(kit, x, y, 0.84, 'navg' if i in (0, 1) else 'navr', 0.08)
    kit.finish()



# ====================================================================== TUR 2
# Yeniden tasarlananlar: fabrika, uzaylı, rafineri. Seviye (LV) kapıları tüm arketiplerde.
import random


def tank2(kit, x, y, r, z=0.2, band='acc'):
    """Küre tank: enlem halkaları (üstten eş merkezli çember), merdiven şeridi, vana + seviye ışığı."""
    zc = z + r * 0.75
    mb(kit, 'tank', 0.0).sphere(x, y, zc, r, sz=0.78, u=36, v=16)
    mb(kit, band, 0.0).torus(x, y, zc + r * 0.1, r * 0.985, r * 0.075, nu=44, nv=8)
    hx, hy = x + r * 0.22, y + r * 0.18
    mb(kit, 'metal', 0.02).cyl(hx, hy, r * 0.2, zc + r * 0.66, zc + r * 0.8, 12)
    mb(kit, 'dark', 0.0).cyl(hx, hy, r * 0.13, zc + r * 0.8, zc + r * 0.83, 10)
    pts = [(x + r * 1.0 * math.cos(2.4) * t, y + r * 1.0 * math.sin(2.4) * t, zc + r * 0.8 * math.sqrt(max(0, 1 - t * t))) for t in (0.98, 0.8, 0.55, 0.3, 0.1)]
    pipe('tp', pts, r * 0.05, kit.m['metal'])
    # merdiven şeridi (tek yön) + seviye göstergesi
    a = 0.6
    mb(kit, 'win', 0.0).box(x + r * 0.55 * math.cos(a + pi), y + r * 0.55 * math.sin(a + pi), r * 0.3, r * 0.13, zc + r * 0.58, zc + r * 0.7, a + pi)


def station_refinery():
    kit = K(77, partlib.R_ORANGE, glow='#ffb060')
    # platform + ışıklı kenar
    mb(kit, 'base', 0.05).prism(chamfer_rect(3.2, 3.2, 0.85), 0.0, 0.35, ox=0.2)
    mb(kit, 'hull', 0.04).prism(chamfer_rect(2.7, 2.7, 0.7), 0.35, 0.45, ox=0.2)
    win_row(kit, 0.2, 1.5, 5, 0.42, 0.34, 0, 'win', 0.26, 0.14)
    win_row(kit, 0.2, -1.5, 5, 0.42, 0.34, 0, 'win', 0.26, 0.14) if LV == 1 else None
    # büyük küre tanklar (-X yayı)
    big = (2 * pi / 3, pi, 4 * pi / 3) if LV >= 2 else (pi,)
    for a in big:
        x, y = pol(2.62, a)
        mb(kit, 'metal', 0.0).tube(pol(1.0, a) + (0.3,), (x, y, 0.3), 0.15, 10)
        mb(kit, 'dark', 0.03).cyl(x, y, 0.82, 0.1, 0.35, 8)
        tank2(kit, x, y, 1.0, 0.2, 'acc')
    if LV >= 2:
        truss(kit, (-3.3, -1.7), (-3.3, 1.7), 0.2, w=0.16)
        # yatay tanklar (+X alt)
        for k in range(3):
            y = -1.3 - k * 0.8
            mb(kit, 'tank', 0.0).tube((1.2, y, 0.6), (3.2, y, 0.6), 0.35, 18)
            mb(kit, 'tank', 0.0).sphere(1.2, y, 0.6, 0.35, sx=0.6)
            mb(kit, 'tank', 0.0).sphere(3.2, y, 0.6, 0.35, sx=0.6)
            for x in (1.55, 2.85):
                mb(kit, 'cargo_b' if k != 1 else 'acc', 0.0).tube((x - 0.09, y, 0.6), (x + 0.09, y, 0.6), 0.385, 18)
            mb(kit, 'dark', 0.02).box(2.2, y, 0.34, 0.3, 0.86, 0.99)
            mb(kit, 'win', 0.0).box(2.2, y, 0.2, 0.16, 0.99, 1.01)
        mb(kit, 'metal', 0.03).box(2.2, -2.1, 0.3, 2.4, 0.1, 0.4)
        mb(kit, 'paint', 0.04).cbox(3.72, -2.1, 0.4, 1.6, 0.2, 0.6, 0.08)
        nav(kit, 3.76, -1.5, 0.62, 'navg')
        nav(kit, 3.76, -2.7, 0.62, 'navr')
        pipe('p1', [(1.0, -0.6, 0.7), (1.7, -0.8, 1.05), (2.2, -1.3, 1.0), (2.2, -2.9, 1.0)], 0.09, kit.m['acc'])
    # damıtma kuleleri (merkez): tepe feneri + ısıtıcı kuşağı (emisyon)
    for x, y, r, h in ((0.0, 0.25, 0.6, 1.9), (0.8, -0.35, 0.44, 1.5), (-0.55, -0.6, 0.38, 1.25)):
        mb(kit, 'hull', 0.0).cyl(x, y, r, 0.3, h, 24)
        mb(kit, 'hot', 0.0).torus(x, y, 0.52, r * 1.02, 0.06, nu=30, nv=6)
        for z in (0.85, 1.25):
            if z < h - 0.2:
                mb(kit, 'metal', 0.0).torus(x, y, z, r, 0.055, nu=28, nv=6)
        mb(kit, 'plate', 0.0).sphere(x, y, h, r, sz=0.45, u=24, v=8)
        mb(kit, 'paint', 0.0).cyl(x, y, r * 0.42, h + r * 0.34, h + r * 0.34 + 0.08, 12)
        mb(kit, 'hot2', 0.0).cyl(x, y, r * 0.24, h + r * 0.34 + 0.08, h + r * 0.34 + 0.11, 10)
    mb(kit, 'acc', 0.0).torus(0.15, -0.1, 0.5, 1.3, 0.09, nu=64, nv=8)
    if LV >= 3:
        # boru rafı (+Y) ve meşale kolu
        for k in range(3):
            y = 1.85 + k * 0.26
            pipe('rack', [(-1.3, y, 0.45), (0.5, y, 0.45), (1.9, y + 0.1, 0.45)], 0.08, kit.m['metal' if k != 1 else 'acc'])
        for x in (-1.0, 0.0, 1.0):
            mb(kit, 'dark', 0.02).box(x, 2.1, 0.16, 0.95, 0.2, 0.58)
            mb(kit, 'navw', 0.0).cyl(x, 2.1, 0.07, 0.58, 0.61, 8)
        mb(kit, 'metal', 0.03).cyl(1.5, 2.2, 0.42, 0.15, 0.75, 14)
        mb(kit, 'dark', 0.0).cyl(1.5, 2.2, 0.32, 0.75, 0.78, 12)
        mb(kit, 'ember', 0.0).cyl(1.5, 2.2, 0.2, 0.78, 0.8, 12)
        truss(kit, (1.6, 2.3), (3.1, 3.2), 0.5, w=0.16)
        mb(kit, 'dark', 0.0).cyl(3.2, 3.25, 0.28, 0.3, 0.95, 12, r2=0.2)
        mb(kit, 'hot', 0.0).sphere(3.2, 3.25, 1.02, 0.3, sz=0.7)
        mb(kit, 'hot2', 0.0).sphere(3.26, 3.3, 1.14, 0.17)
        mb(kit, 'ember', 0.0).sphere(3.48, 3.5, 1.0, 0.16)
        # küçük tank çifti (+X üst)
        for x, y in ((2.35, 0.55), (3.05, 1.1)):
            mb(kit, 'metal', 0.0).tube((1.2, 0.3, 0.3), (x, y, 0.3), 0.08, 8)
            tank2(kit, x, y, 0.52, 0.15, 'cargo_b')
    kit.finish()


def station_factory():
    """C biçimli tersane: koyu havuz zemini üstünde tek net odak (yarım gemi) + iki sarı köprü vinç + kaynak ışıkları."""
    kit = K(66, partlib.R_GOLD, glow='#c09aff')
    m = kit.m
    m['weld'] = M('st_weld2', lambda: glow_mat('st_weld2', '#d8c0ff', 14.0, '#3a2a6a'))
    m['weldc'] = M('st_weldc', lambda: glow_mat('st_weldc', '#ffffff', 16.0, '#6a5a9a'))
    m['flood'] = M('st_flood', lambda: glow_mat('st_flood', '#fff0c0', 7.0, '#4a3a18'))
    # atölye bloğu (-X): her seviyede
    mb(kit, 'base', 0.06).cbox(-2.9, 0, 1.9, 5.2 if LV == 1 else 6.4, 0.0, 0.6, 0.35)
    mb(kit, 'hull', 0.07, 3).cbox(-2.95, 0, 1.6, 4.6 if LV == 1 else 5.0, 0.3, 1.05, 0.3)
    mb(kit, 'paint', 0.04).cbox(-3.05, 0, 1.0, 3.4, 1.05, 1.2, 0.18)
    for k in range(3):
        partlib.vent(kit, -3.05, (k - 1) * 1.05, 0.6, 0.6, 1.22, horiz=False, n=4)
    mb(kit, 'black', 0.0).box(-2.13, 0, 0.06, 2.4, 0.3, 0.95)
    mb(kit, 'flood', 0.0).box(-2.1, 0, 0.06, 2.0, 0.95, 1.02)
    win_row(kit, -2.2, 1.85, 3, 0.4, 1.03, pi / 2, 'win', 0.26, 0.15)
    win_row(kit, -2.2, -1.85, 3, 0.4, 1.03, pi / 2, 'win', 0.26, 0.15)
    for s in (-1, 1):
        mb(kit, 'metal', 0.0).cyl(-3.45, s * 2.05, 0.28, 1.0, 1.6, 14, r2=0.22)
        mb(kit, 'dark', 0.0).cyl(-3.45, s * 2.05, 0.17, 1.6, 1.62, 10)
    # yan kirişler (C'nin kolları)
    Lb = 3.0 if LV == 1 else 6.5
    cxb = -2.0 + Lb / 2 - 0.65
    for s in (-1, 1):
        mb(kit, 'base', 0.05).box(cxb, s * 2.8, Lb, 1.0, 0.1, 0.5)
        mb(kit, 'hull', 0.05).box(cxb, s * 2.8, Lb - 0.2, 0.76, 0.5, 0.76)
        nk = 2 if LV == 1 else 5
        for k in range(nk):
            x = -1.5 + k * 1.15
            mb(kit, 'plate', 0.03).cbox(x, s * 2.8, 0.84, 0.5, 0.76, 0.84, 0.06)
            mb(kit, 'win', 0.0).box(x, s * 2.8, 0.44, 0.16, 0.84, 0.86)
        xe = cxb + Lb / 2 - 0.3
        partlib.stripes(kit, xe - 0.5, s * 2.8 - 0.32, xe, s * 2.8 + 0.32, 0.765, 3)
        nav(kit, xe + 0.12, s * 3.12, 0.78, 'navg' if s > 0 else 'navr')
        if LV >= 2:
            mb(kit, 'dark', 0.01).box(1.0, s * 2.24, 5.4, 0.14, 0.76, 0.88)  # vinç rayı
    if LV >= 2:
        # koyu havuz zemini: gemi buna karşı okunur
        mb(kit, 'black', 0.02).box(1.0, 0, 5.6, 4.4, 0.02, 0.12)
        for k in range(5):
            mb(kit, 'dark', 0.0).box(-1.2 + k * 1.1, 0, 0.06, 4.3, 0.12, 0.135)
        # yapım hâlindeki gemi: arka yarı kaplı (boyalı, parlak), ön yarı çıplak kaburga
        hw = lambda t: 1.0 * (1 - max(0.0, t - 0.4) ** 2 * 2.4)
        mb(kit, 'plate', 0.02).box(0.85, 0, 4.3, 0.26, 0.2, 0.52)       # omurga
        for k in range(5):                                                 # ön kaburgalar (az ve kalın)
            t = 0.45 + k * 0.125
            x = -1.3 + t * 4.3
            mb(kit, 'plate', 0.02).box(x, 0, 0.17, hw(t) * 2, 0.25, 0.58)
        for s in (-1, 1):
            pts = [(-1.3 + t * 4.3, s * hw(t), 0.46) for t in (0.42, 0.55, 0.7, 0.85, 0.96)] + [(3.05, 0, 0.46)]
            pipe('str', pts, 0.085, m['plate'])
        # kaplı arka gövde
        mb(kit, 'plate', 0.05, 3).prism([(-1.4, -1.02), (0.35, -1.02), (0.62, -0.7), (0.62, 0.7), (0.35, 1.02), (-1.4, 1.02), (-1.6, 0.7), (-1.6, -0.7)], 0.5, 0.74)
        mb(kit, 'paint', 0.035).prism([(-1.2, -0.62), (0.2, -0.62), (0.4, -0.4), (0.4, 0.4), (0.2, 0.62), (-1.2, 0.62)], 0.74, 0.86)
        mb(kit, 'winc', 0.0).box(0.12, 0, 0.16, 0.6, 0.86, 0.9)
        for s in (-1, 1):
            mb(kit, 'dark', 0.02).box(-1.55, s * 0.55, 0.36, 0.42, 0.4, 0.7)   # motor yuvaları
            mb(kit, 'ember', 0.0).box(-1.74, s * 0.55, 0.04, 0.3, 0.45, 0.65)
        # kaplama sınırında kaynak ışıkları (emisyonun odağı)
        for x, y, big in ((0.66, 0.72, 1), (0.66, -0.3, 0), (1.5, -0.86, 1)):
            mb(kit, 'weldc', 0.0).sphere(x, y, 0.84, 0.14 if big else 0.1)
            mb(kit, 'weld', 0.0).sphere(x, y, 0.8, 0.3 if big else 0.2, sz=0.4)
    # köprü vinçleri (sarı, çizgili): l2'de 1, l3'te 2
    cranes = ((1.35, 0.72),) if LV == 2 else (((1.35, 0.72), (2.95, -0.86)) if LV >= 3 else ())
    for x, ty in cranes:
        mb(kit, 'gold', 0.035).box(x, 0, 0.4, 4.8, 1.25, 1.47)
        for k in range(5):
            mb(kit, 'black', 0.0).box(x, (k - 2) * 0.95, 0.41, 0.24, 1.47, 1.48)
        for s in (-1, 1):
            mb(kit, 'metal', 0.03).box(x, s * 2.24, 0.66, 0.4, 0.88, 1.32)
        mb(kit, 'dark', 0.03).box(x, ty, 0.62, 0.56, 1.42, 1.62)
        mb(kit, 'flood', 0.0).cyl(x, ty, 0.12, 1.62, 1.65, 10)
        mb(kit, 'metal', 0.0).tube((x, ty, 1.4), (x, ty, 0.86), 0.04, 6)
    if LV >= 3:
        # ikinci vincin taşıdığı zırh levhası + tek montaj kolu
        mb(kit, 'plate', 0.03).cbox(2.95, -0.86, 0.9, 0.56, 0.9, 1.0, 0.1)
        mb(kit, 'acc', 0.03).cyl(0.2, 2.24, 0.26, 0.88, 1.02, 12)
        mb(kit, 'acc', 0.0).tube((0.2, 2.24, 1.02), (0.5, 1.5, 1.2), 0.1, 10)
        mb(kit, 'dark', 0.0).sphere(0.5, 1.5, 1.2, 0.14)
        mb(kit, 'metal', 0.0).tube((0.5, 1.5, 1.2), (0.66, 0.76, 0.86), 0.07, 8)
    kit.finish()


def station_alien():
    """Tek gözlü yaşayan istasyon: büyük ışıklı göz çekirdeği, üç kabuk lobu, kristal taç, ışık uçlu dokunaçlar."""
    kit = K(99, partlib.R_VIOLET, glow='#c8a4ff', style='orun')
    m = kit.m
    m['orb'] = M('st_orb2', lambda: glow_mat('st_orb2', '#8affea', 6.0, '#104a40'))
    m['eye'] = M('st_eye', lambda: glow_mat('st_eye', '#b8fff2', 11.0, '#1a6a5c'))
    m['eye2'] = M('st_eye2', lambda: glow_mat('st_eye2', '#3fe0c4', 3.0, '#0c3a34'))
    m['pore'] = M('st_pore2', lambda: glow_mat('st_pore2', '#b89aff', 4.0, '#2a1f4c'))
    # dokunaçlar (altta): hepsi aynı yöne kıvrılır
    nt = 3 if LV == 1 else 6
    for i in range(nt):
        a0 = i * 2 * pi / nt + 0.35
        Lt = (3.6 if i % 2 == 0 else 3.15) if LV >= 2 else 2.9
        pts = []
        for j in range(8):
            t = j / 7
            a = a0 + 1.0 * t * t
            d = 0.9 + (Lt - 0.9) * t
            pts.append((d * math.cos(a), d * math.sin(a), 0.22 + 0.14 * math.sin(t * pi)))
        tapered('tent', pts, 0.3, 0.1, m['hull'])
        ex, ey, ez = pts[-1]
        mb(kit, 'dark', 0.0).sphere(ex, ey, ez, 0.27, sz=0.7)
        mb(kit, 'orb', 0.0).sphere(ex, ey, ez + 0.1, 0.2)
        for j in (3, 5):
            mx, my, mz = pts[j]
            mb(kit, 'orb', 0.0).sphere(mx, my, mz + 0.16, 0.1)
    # üç kabuk lobu (l2+): büyük, yassı, üst üste binen; sırtında tek kat gözenek dizisi
    if LV >= 2:
        for i in range(3):
            a = i * 2 * pi / 3 + pi / 2
            cx, cy = pol(1.55, a)
            mb(kit, 'base', 0.0).sphere(cx, cy, 0.3, 1.0, sx=1.42, sy=1.12, sz=0.5, rot=a, u=36, v=12)
            mb(kit, 'hull', 0.0).sphere(cx, cy, 0.42, 1.0, sx=1.28, sy=0.98, sz=0.6, rot=a, u=36, v=14)
            cx2, cy2 = pol(1.75, a)
            mb(kit, 'plate', 0.0).sphere(cx2, cy2, 0.62, 1.0, sx=0.86, sy=0.6, sz=0.5, rot=a, u=30, v=12)
            for k in (-1, 0, 1):
                px, py = pol(2.02, a, k * 0.42)
                mb(kit, 'dark', 0.0).torus(px, py, 0.93 - abs(k) * 0.1, 0.16, 0.04, nu=18, nv=6)
                mb(kit, 'pore', 0.0).sphere(px, py, 0.9 - abs(k) * 0.1, 0.12, sz=0.5)
    # kristal taç (l3): loblar arasında üç büyük kristal salkımı
    if LV >= 3:
        for i in range(3):
            a = i * 2 * pi / 3 + pi / 2 + pi / 3
            bx, by = pol(1.25, a)
            tx, ty = pol(3.3, a)
            mb(kit, 'crystal', 0.0).shard((bx, by, 0.45), (tx, ty, 0.9), 0.36, 6, twist=i)
            for s in (-1, 1):
                b2 = pol(1.35, a, s * 0.3)
                t2 = pol(2.45, a + s * 0.33)
                mb(kit, 'crystal', 0.0).shard(b2 + (0.45,), t2 + (0.8,), 0.22, 6, twist=i + s)
    # göz çekirdeği: koyu yuva, parlak iris, dikey kristal göz bebeği
    mb(kit, 'hull', 0.0).sphere(0, 0, 0.5, 1.42, sz=0.62, u=48, v=16)
    mb(kit, 'dark', 0.0).torus(0, 0, 1.12, 0.98, 0.13, nu=56, nv=10)
    mb(kit, 'black', 0.0).cyl(0, 0, 0.94, 1.0, 1.16, 40)
    mb(kit, 'eye2', 0.0).sphere(0, 0, 1.12, 0.9, sz=0.28, u=40, v=10)
    mb(kit, 'eye', 0.0).sphere(0, 0, 1.2, 0.6, sz=0.34, u=36, v=10)
    mb(kit, 'black', 0.0).sphere(0, 0, 1.36, 0.42, sx=0.3, sz=0.2, rot=0.5, u=24, v=8)
    for k in range(9):
        a = k * 2 * pi / 9
        x, y = pol(1.22, a)
        mb(kit, 'pore', 0.0).sphere(x, y, 0.82, 0.075, sz=0.6)
    kit.finish()


def gate_ring2():
    """Kapı: ilk tur + daha geniş enerji kanalı ve büyük lambalar (LV'den bağımsız)."""
    global LV
    gate_ring()


# ---------------------------------------------------------------- enkaz parçaları

def WK(seed):
    kit = K(seed)
    m = kit.m
    m['soot'] = M('wk_soot', lambda: hs_mat('wk_soot', '#241e1b', var=0.25, wear='#6a5a4c', wear_amt=0.9, grime='#0c0a09', grime_amt=1.6, rough=0.9, metal=0.2))
    m['burnt'] = M('wk_burnt', lambda: hs_mat('wk_burnt', '#54463a', var=0.3, wear='#b9a78c', wear_amt=1.4, grime='#15100c', grime_amt=2.2, rough=0.8, metal=0.4))
    m['bpaint'] = M('wk_bpaint', lambda: hs_mat('wk_bpaint', '#8a5a1a', var=0.3, wear='#e0b060', wear_amt=1.6, grime='#15100c', grime_amt=2.4, rough=0.7, metal=0.3))
    m['molten'] = M('wk_molten', lambda: glow_mat('wk_molten', '#ff7a1c', 7.0, '#5a1a08'))
    m['molten2'] = M('wk_molten2', lambda: glow_mat('wk_molten2', '#ffd060', 10.0, '#6a3008'))
    return kit


def jag(p0, p1, n, amp, rng):
    """p0→p1 arasında pürüzlü yırtık hattı (uçlar hariç ara noktalar)."""
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    L = math.hypot(dx, dy) or 1
    nx, ny = -dy / L, dx / L
    out = []
    for i in range(1, n):
        t = i / n + rng.uniform(-0.25, 0.25) / n
        o = rng.uniform(-amp, amp) * (1 if i % 2 else -1) * rng.uniform(0.5, 1)
        out.append((p0[0] + dx * t + nx * abs(o) * (1 if i % 2 else -0.6), p0[1] + dy * t + ny * abs(o) * (1 if i % 2 else -0.6)))
    return out


def hot_edge(kit, pts, z, rng, w=0.07, p=0.75):
    """Yırtık hattı boyunca kızgın metal parçaları."""
    for i in range(len(pts) - 1):
        if rng.random() > p:
            continue
        a, b = pts[i], pts[i + 1]
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        ang = math.atan2(b[1] - a[1], b[0] - a[0])
        mb(kit, 'molten2' if rng.random() < 0.3 else 'molten', 0.0).box((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, L * 0.9, w, z, z + 0.03, ang)


def rebar(kit, x, y, a, rng, n=3, L=0.4, z=0.2):
    for k in range(n):
        aa = a + rng.uniform(-0.6, 0.6)
        ll = L * rng.uniform(0.5, 1.2)
        ox, oy = rot2(0, (k - (n - 1) / 2) * 0.14, a)
        p0 = (x + ox, y + oy, z)
        p1 = (x + ox + ll * 0.6 * math.cos(a), y + oy + ll * 0.6 * math.sin(a), z + 0.04)
        p2 = (x + ox + ll * math.cos(aa), y + oy + ll * math.sin(aa), z - 0.03)
        pipe('rb', [p0, p1, p2], 0.03, kit.m['metal'])


def chips(kit, rng, w, h, n):
    """Çevreye saçılmış küçük kırıntılar."""
    for i in range(n):
        a = rng.uniform(0, 2 * pi)
        x, y = (w / 2 - 0.2) * math.cos(a) * rng.uniform(0.75, 1.0), (h / 2 - 0.2) * math.sin(a) * rng.uniform(0.75, 1.0)
        r = rng.uniform(0.07, 0.15)
        pts = [(r * rng.uniform(0.6, 1.2) * math.cos(k * 2 * pi / 5 + a), r * rng.uniform(0.6, 1.2) * math.sin(k * 2 * pi / 5 + a)) for k in range(5)]
        mb(kit, rng.choice(('soot', 'burnt', 'metal')), 0.01).prism(pts, 0.1, 0.18, ox=x, oy=y)
        if rng.random() < 0.3:
            mb(kit, 'molten', 0.0).sphere(x, y, 0.19, r * 0.4)


def wreck_plate(seed, w, h, paint=True):
    def f():
        kit = WK(seed)
        rng = random.Random(seed)
        a, b = w / 2 - 0.15, h / 2 - 0.15
        c = [(-a, -b * 0.7), (-a * 0.5, -b), (a * 0.7, -b), (a, -b * 0.2), (a * 0.8, b), (-a * 0.3, b * 0.9), (-a, b * 0.3)]
        tear = [c[3]] + jag(c[3], c[4], 5, 0.16, rng) + [c[4]]
        tear2 = [c[6]] + jag(c[6], c[0], 4, 0.14, rng) + [c[0]]
        pts = c[:3] + tear + [c[5]] + tear2[:-1]
        mb(kit, 'soot', 0.02).prism(pts, 0.1, 0.2)
        ins = [(x * 0.86, y * 0.84) for x, y in pts]
        mb(kit, 'burnt', 0.03).prism(ins, 0.2, 0.32)
        if paint:
            pp = [(-a * 0.55, -b * 0.6), (-a * 0.05, -b * 0.62)] + jag((-a * 0.05, -b * 0.62), (0.0, b * 0.55), 4, 0.12, rng) + [(0.0, b * 0.55), (-a * 0.5, b * 0.5)]
            mb(kit, 'bpaint', 0.02).prism(pp, 0.32, 0.36)
        chips(kit, rng, w, h, 5)
        h2x, h2y = -a * 0.55, b * 0.2
        mb(kit, 'black', 0.0).cyl(h2x, h2y, 0.13, 0.3, 0.375, 7)
        mb(kit, 'molten', 0.0).ring(h2x, h2y, 0.17, 0.12, 0.3, 0.378, 7)
        for k in range(3):
            x = -a * 0.6 + k * a * 0.55
            mb(kit, 'dark', 0.0).box(x, 0, 0.05, h * 0.6, 0.32, 0.34, 0.05)
        for i in range(4):
            mb(kit, 'rivet', 0.0).cyl(rng.uniform(-a * 0.7, a * 0.5), rng.uniform(-b * 0.6, b * 0.6), 0.06, 0.32, 0.36, 8)
        # yanık deliği
        hx, hy = a * 0.3, -b * 0.15
        mb(kit, 'black', 0.0).cyl(hx, hy, 0.24, 0.3, 0.375, 9)
        mb(kit, 'molten', 0.0).ring(hx, hy, 0.29, 0.23, 0.3, 0.38, 9)
        hot_edge(kit, tear, 0.2, rng)
        hot_edge(kit, tear2, 0.2, rng, p=0.5)
        rebar(kit, c[3][0] * 0.9, (c[3][1] + c[4][1]) / 2, 0.0, rng, 3, 0.35)
        kit.finish()
    return f


def wreck_beam(seed, w, h):
    def f():
        kit = WK(seed)
        rng = random.Random(seed)
        a = w / 2 - 0.2
        k0, k1, k2 = (-a, -0.25), (0.2, 0.1), (a, 0.45 if h > 1.5 else 0.15)
        truss(kit, k0, k1, 0.3, w=0.3, r=0.07, key='burnt')
        truss(kit, k1, k2, 0.3, w=0.3, r=0.07, key='soot')
        mb(kit, 'burnt', 0.03).cbox(k1[0], k1[1], 0.7, 0.9, 0.15, 0.5, 0.1, 0.2)
        mb(kit, 'bpaint', 0.02).cbox(k1[0], k1[1], 0.4, 0.6, 0.5, 0.58, 0.08, 0.2)
        for p, ang in ((k0, pi), (k2, 0.25)):
            rebar(kit, p[0], p[1], ang, rng, 4, 0.3, 0.3)
            for s in (-1, 1):
                ox, oy = rot2(0, s * 0.3, ang)
                mb(kit, 'molten', 0.0).sphere(p[0] + ox, p[1] + oy, 0.3, 0.09)
        mb(kit, 'soot', 0.02).box(-a * 0.5, -0.12, 0.5, 0.8, 0.12, 0.26, 0.3)
        kit.finish()
    return f


def wreck_engine(seed, w, h):
    def f():
        kit = WK(seed)
        rng = random.Random(seed)
        s = min(w, h) / 3
        body = [(-0.5, -1.0), (0.9, -1.0), (1.15, -0.5)] + jag((1.15, -0.5), (0.9, 0.9), 5, 0.2, rng) + [(0.9, 0.9), (-0.5, 1.0), (-0.9, 0.5), (-0.9, -0.5)]
        body = [(x * s, y * s) for x, y in body]
        mb(kit, 'soot', 0.03).prism(body, 0.1, 0.45)
        mb(kit, 'burnt', 0.04).prism([(x * 0.8, y * 0.8) for x, y in body], 0.45, 0.6)
        # nozul (−X): açık çan, içi kor
        mb(kit, 'metal', 0.0).tube((-0.8 * s, 0, 0.42), (-1.3 * s, 0, 0.42), 0.4 * s, 18, 0.62 * s)
        mb(kit, 'black', 0.0).tube((-1.02 * s, 0, 0.62), (-1.3 * s, 0, 0.62), 0.3 * s, 12, 0.5 * s)
        mb(kit, 'ember', 0.0).sphere(-1.0 * s, 0, 0.5, 0.3 * s, sz=0.6)
        mb(kit, 'dark', 0.0).torus(-0.82 * s, 0, 0.42, 0.42 * s, 0.05, nu=20, nv=6, sz=1.0)
        # ızgara + boru
        partlib.vent(kit, 0.15 * s, 0, 0.7 * s, 0.9 * s, 0.61, horiz=False, n=4)
        pipe('ep', [(-0.4 * s, 0.7 * s, 0.6), (0.3 * s, 0.85 * s, 0.7), (0.7 * s, 0.5 * s, 0.62)], 0.06, kit.m['acc_d'])
        tear = [(body[2])] + [body[i] for i in range(3, 8)]
        hot_edge(kit, tear, 0.45, rng, w=0.08)
        rebar(kit, 1.0 * s, 0.1 * s, 0.1, rng, 3, 0.35, 0.3)
        chips(kit, rng, w, h, 4)
        kit.finish()
    return f


def wreck_ribs(seed, w, h):
    def f():
        kit = WK(seed)
        rng = random.Random(seed)
        a = w / 2 - 0.25
        spine = [(-a, 0.1, 0.3), (-a * 0.3, -0.05, 0.36), (a * 0.4, 0.12, 0.32), (a, -0.15, 0.25)]
        pipe('sp', spine, 0.14, kit.m['burnt'])
        chips(kit, rng, w, h, 6)
        n = 6
        for k in range(n):
            t = k / (n - 1)
            x = -a * 0.9 + t * a * 1.8
            hwid = (h / 2 - 0.3) * (0.6 + 0.4 * math.sin(t * pi))
            for s in (-1, 1):
                if rng.random() < 0.2:
                    continue
                bend = rng.uniform(-0.25, 0.25)
                ln = hwid * rng.uniform(0.55, 1.0)
                pts = [(x, 0.03, 0.34), (x + bend * 0.3, s * ln * 0.5, 0.5), (x + bend, s * ln, 0.3)]
                tapered('rib', pts, 0.1, 0.05, kit.m['burnt' if k % 2 else 'metal'])
                if rng.random() < 0.4:
                    mb(kit, 'molten', 0.0).sphere(x + bend, s * ln, 0.3, 0.07)
        # asılı kalmış kaplama parçası
        mb(kit, 'burnt', 0.03).prism([(-a * 0.7, 0.2), (-a * 0.1, 0.25), (0.0, h / 2 - 0.4), (-a * 0.6, h / 2 - 0.3)], 0.5, 0.58)
        mb(kit, 'bpaint', 0.02).prism([(-a * 0.6, 0.3), (-a * 0.25, 0.32), (-a * 0.2, h / 2 - 0.55), (-a * 0.55, h / 2 - 0.5)], 0.58, 0.62)
        kit.finish()
    return f


def wreck_wing(seed, w, h):
    def f():
        kit = WK(seed)
        rng = random.Random(seed)
        a, b = w / 2 - 0.2, h / 2 - 0.2
        root = [(-a, b)] + jag((-a, b), (-a * 0.8, -b), 5, 0.18, rng) + [(-a * 0.8, -b)]
        pts = root + [(a * 0.3, -b), (a, -b * 0.1), (a * 0.9, b * 0.3), (a * 0.1, b)]
        mb(kit, 'soot', 0.03).prism(pts, 0.1, 0.24)
        mb(kit, 'burnt', 0.04).prism([(x * 0.85 + 0.08, y * 0.8) for x, y in pts], 0.24, 0.38)
        mb(kit, 'bpaint', 0.02).prism([(a * 0.15, -b * 0.7), (a * 0.8, -b * 0.1), (a * 0.72, b * 0.2), (a * 0.05, b * 0.7)], 0.38, 0.43)
        partlib.stripes(kit, -a * 0.5, -b * 0.5, -a * 0.1, b * 0.5, 0.385, 3)
        nav(kit, a * 0.82, 0.02, 0.43, 'navr', 0.08)
        hot_edge(kit, root, 0.24, rng, w=0.08)
        rebar(kit, -a * 0.9, 0, pi, rng, 4, 0.3, 0.2)
        chips(kit, rng, w, h, 4)
        mb(kit, 'black', 0.0).cyl(-a * 0.3, b * 0.45, 0.15, 0.3, 0.385, 7)
        mb(kit, 'molten', 0.0).ring(-a * 0.3, b * 0.45, 0.19, 0.14, 0.3, 0.388, 7)
        kit.finish()
    return f


def wreck_cockpit(seed, w, h):
    def f():
        kit = WK(seed)
        rng = random.Random(seed)
        s = min(w, h) / 2 - 0.2
        tear = [(-s, s * 0.8)] + jag((-s, s * 0.8), (-s * 0.7, -s), 4, 0.15, rng) + [(-s * 0.7, -s)]
        pts = tear + [(s * 0.4, -s * 0.8), (s, 0), (s * 0.4, s * 0.8)]
        mb(kit, 'soot', 0.03).prism(pts, 0.1, 0.34)
        mb(kit, 'burnt', 0.04).prism([(x * 0.8 + 0.05, y * 0.78) for x, y in pts], 0.34, 0.5)
        mb(kit, 'glass', 0.0).sphere(s * 0.25, 0, 0.5, s * 0.42, sx=1.2, sz=0.5, u=20, v=8)
        mb(kit, 'black', 0.0).box(s * 0.2, s * 0.1, s * 0.5, 0.05, 0.66, 0.7, 0.7)
        mb(kit, 'black', 0.0).box(s * 0.3, -s * 0.1, s * 0.4, 0.04, 0.66, 0.7, -0.5)
        hot_edge(kit, tear, 0.34, rng)
        rebar(kit, -s * 0.8, 0, pi, rng, 3, 0.3, 0.2)
        kit.finish()
    return f


def wreck_turret(seed, w, h):
    def f():
        kit = WK(seed)
        rng = random.Random(seed)
        s = min(w, h) / 2 - 0.25
        mb(kit, 'soot', 0.03).cyl(0, 0, s, 0.1, 0.3, 8)
        mb(kit, 'burnt', 0.03).ring(0, 0, s * 0.85, s * 0.6, 0.3, 0.42, 20)
        mb(kit, 'black', 0.0).cyl(0, 0, s * 0.6, 0.28, 0.33, 16)
        mb(kit, 'ember', 0.0).cyl(0.1, -0.05, s * 0.3, 0.33, 0.34, 10)
        mb(kit, 'bpaint', 0.03).prism([(-s * 0.5, -s * 0.4), (s * 0.3, -s * 0.45), (s * 0.5, 0.0), (0, s * 0.2), (-s * 0.55, s * 0.1)], 0.42, 0.6, rot=0.5)
        pipe('brl', [(0.1, 0.1, 0.55), (s * 0.7, s * 0.5, 0.6), (s * 1.05, s * 1.0, 0.4)], 0.07, kit.m['metal'])
        pipe('brl', [(0.0, 0.25, 0.55), (s * 0.4, s * 0.75, 0.56)], 0.07, kit.m['dark'])
        mb(kit, 'molten', 0.0).sphere(s * 0.4, s * 0.75, 0.56, 0.08)
        kit.finish()
    return f


def wreck_cargo(seed, w, h):
    def f():
        kit = WK(seed)
        rng = random.Random(seed)
        s = min(w, h) / 2 - 0.2
        mb(kit, 'soot', 0.02).prism([(-s, -s * 0.5), (s * 0.6, -s), (s, s * 0.3), (-s * 0.2, s), (-s, s * 0.4)], 0.1, 0.2)
        for k, (x, y, a, key) in enumerate(((-s * 0.3, -s * 0.2, 0.3, 'cargo_a'), (s * 0.3, s * 0.1, -0.5, 'cargo_b'), (-s * 0.1, s * 0.5, 1.2, 'cargo_c'))):
            mb(kit, key, 0.03).box(x, y, s * 0.9, s * 0.5, 0.2, 0.46 + 0.1 * (k == 1), a)
            mb(kit, 'black', 0.0).box(x, y, s * 0.5, s * 0.3, 0.46 + 0.1 * (k == 1), 0.47 + 0.1 * (k == 1), a + 0.2)
        mb(kit, 'molten', 0.0).box(s * 0.5, -s * 0.6, s * 0.5, 0.07, 0.2, 0.23, 0.9)
        rebar(kit, s * 0.6, s * 0.4, 0.6, rng, 3, 0.3, 0.2)
        kit.finish()
    return f


WRECKS = [
    ('wreck_01', 3, 2, wreck_plate(301, 3, 2)),
    ('wreck_02', 4, 2, wreck_beam(302, 4, 2)),
    ('wreck_03', 3, 3, wreck_engine(303, 3, 3)),
    ('wreck_04', 4, 3, wreck_ribs(304, 4, 3)),
    ('wreck_05', 4, 2, wreck_wing(305, 4, 2)),
    ('wreck_06', 2, 2, wreck_cockpit(306, 2, 2)),
    ('wreck_07', 2, 2, wreck_turret(307, 2, 2)),
    ('wreck_08', 2, 2, wreck_cargo(308, 2, 2)),
    ('wreck_09', 2, 2, wreck_plate(309, 2, 2, paint=False)),
    ('wreck_10', 4, 3, wreck_plate(310, 4, 3)),
    ('wreck_11', 2, 2, wreck_engine(311, 2, 2)),
    ('wreck_12', 3, 2, wreck_ribs(312, 3, 2)),
]

BASE = [('station_trade', station_trade), ('station_mining', station_mining), ('station_forge', station_forge),
        ('station_farm', station_farm), ('station_frontier', station_frontier), ('station_factory', station_factory),
        ('station_refinery', station_refinery), ('station_alien', station_alien)]


def lv_fn(fn, lv):
    def f():
        global LV
        LV = lv
        try:
            fn()
        finally:
            LV = 3
    return f


def all_stations():
    out = [(n, 8, 8, lv_fn(f, 3)) for n, f in BASE]
    for lv in (1, 2):  # _l3 = taban dosyanın kopyası (main sonunda)
        out += [('%s_l%d' % (n, lv), 8, 8, lv_fn(f, lv)) for n, f in BASE]
    return out


def main():
    import atlas
    ids = sys.argv[1:]
    sel = lambda bl: [b for b in bl if not ids or b[0] in ids]
    for name, bl in (('stations', sel(all_stations())), ('gates', sel([('gate_ring', 10, 10, gate_ring)])), ('wrecks', sel(WRECKS))):
        if not bl:
            continue
        out = os.path.join(OUT, name)
        os.makedirs(out, exist_ok=True)
        # büyük levhaları böl (bellek/süre): en çok 8 istasyon bir levhada
        step = 8 if name == 'stations' else 99
        for i in range(0, len(bl), step):
            dt, n, area = atlas.render_sheet(bl[i:i + step], out)
            print('[%s] %d model, %.0f hücre, %.0f sn' % (name, n, area, dt), flush=True)
        for f in os.listdir(out):
            p = os.path.join(out, f)
            if os.path.isfile(p) and '@2x' not in f:
                os.remove(p)
        if name == 'stations' and not ids:
            import shutil
            for n, _ in BASE:
                for suf in ('', '_n', '_emit', '_dmg'):
                    shutil.copyfile(os.path.join(out, '%s%s@2x.png' % (n, suf)), os.path.join(out, '%s_l3%s@2x.png' % (n, suf)))


if __name__ == '__main__':
    main()
