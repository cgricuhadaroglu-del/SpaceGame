"""Parça arketipleri (3. tur): her oyun parçası için 3B model. Tablo tools/artgen/gen.py ile aynı kimlikleri kapsar.

Kurallar: parça merkezi orijinde, X∈[-w/2,w/2] (burun/namlu +X, motor memesi -X), Y∈[-h/2,h/2], z yukarı.
Her arketip f(kit, w, h, P) imzalıdır; P: ramp (ana, koyu, açık), glow, tier, unique, seed.
Kova anahtarları: base (koyu yuva), hull (gövde boyası), plate (açık plaka), metal, dark, rivet, acc/acc_d/acc_l (kademe/tür
rengi), lamp (ışık), glass, gold, tierpip.
"""
import math
import random

from lib2 import (Kit, MB, chamfer_rect, crystal_mat, glass_mat, glow_mat, hs_mat, hexc, pipe, rot2, tapered, rivets)

TIER_COL = {1: '#b8b0a4', 2: '#7fd66a', 3: '#5ab8ff', 4: '#b88aff', 5: '#ffd45a'}
R_GREEN = ('#5fa83a', '#3f7a25', '#9be06a'); R_BLUE = ('#3f7fd0', '#2a5a9a', '#7fb8ff'); R_VIOLET = ('#8a5ad0', '#5f3a9a', '#c09aff')
R_GOLD = ('#d8a83a', '#a07a20', '#ffe08a'); R_CYAN = ('#3fb8c8', '#2a8290', '#9ff0ff'); R_PINK = ('#d05a9a', '#9a3a6e', '#ff9ad0')
R_ORANGE = ('#e07a2a', '#a8551a', '#ffb060'); R_WHITE = ('#d8d8e0', '#a0a0b0', '#ffffff'); R_TEAL = ('#3fae98', '#2a7d6d', '#7fe0c8')
R_ASH = ('#5a5258', '#3a3438', '#8a8088'); R_RED = ('#b5473a', '#8a3329', '#d46a55'); R_STEEL = ('#6e6a66', '#4b4845', '#8f8a84')
R_AMBER = ('#e0a23a', '#b67a22', '#f3c66c'); R_LIME = ('#7f9a3a', '#5a7025', '#d8ff7a'); R_SHIELD = ('#3f93a8', '#2a6a7a', '#9ff0ff')
R_CARGO = ('#a67a4a', '#6b4f33', '#d0a878'); R_MINE = ('#7b52b0', '#553a80', '#e3b8ff'); R_ARMOR = ('#a39a8c', '#7d7569', '#c8c0b2')

# ------------------------------------------------------------------ stil (ırk) tanımı

class Style:
    def __init__(self, key, base, hull, plate, metal, dark, wear, grime, round_=False, spikes=None, glass='#1c3a4c', glass_glow='#9fd8ff', paint=None):
        self.key, self.base, self.hull, self.plate, self.metal, self.dark = key, base, hull, plate, metal, dark
        self.wear, self.grime, self.round, self.spikes = wear, grime, round_, spikes
        self.glass, self.glass_glow, self.paint = glass, glass_glow, paint


STYLES = {
    # sıcak boyalı çizgi roman tonu: koyu sıcak yuva, kum rengi gövde, krem plaka
    'kehribar': Style('kehribar', '#4a3f36', '#9a876e', '#b9a78c', '#857b70', '#2e2823', '#e9dcc4', '#2a1f17', paint=R_AMBER),
    'mavi': Style('mavi', '#3b4654', '#b9c2cc', '#dfe4e8', '#8e98a6', '#232a33', '#f4f7fa', '#1a222c', round_=True, paint=R_BLUE),
    'korsan': Style('korsan', '#2c2420', '#6e5a4c', '#8a7462', '#6a625c', '#1a1512', '#c9b9a0', '#150f0c', spikes='scrap', paint=R_RED),
    'orun': Style('orun', '#1f4a44', '#3f9a88', '#6cc4b0', '#5a8a84', '#143430', '#d8fff4', '#0e2a26', round_=True, spikes='crystal',
                  glass='#2a1f4c', glass_glow='#b89aff', paint=R_VIOLET),
    'kul': Style('kul', '#221c21', '#4c444b', '#62585f', '#3e373d', '#141014', '#9c8f98', '#0c080b', spikes='shard',
                 glass='#3a0f26', glass_glow='#ff7ab8', paint=R_PINK),
    'orgu': Style('orgu', '#16171a', '#e2e2dc', '#f4f4ee', '#9a9a96', '#0c0d0f', '#ffffff', '#08090a', paint=('#e03a2e', '#a0261c', '#ff7a6a'),
                  glass='#2a0c0a', glass_glow='#ff5a48'),
}

MATS = {}


def M(key, maker):
    if key not in MATS:
        MATS[key] = maker()
    return MATS[key]


class P:
    def __init__(self, ramp, glow=None, tier=1, unique=False, seed=1, kind=None, **kw):
        self.ramp, self.glow, self.tier, self.unique, self.seed, self.kind = ramp, glow or ramp[2], tier, unique, seed, kind
        self.__dict__.update(kw)


def make_kit(st, p):
    s = st.key
    if p.ramp is R_AMBER and st.paint is not R_AMBER:
        p = P(st.paint, glow=p.glow if p.glow != R_AMBER[2] else st.paint[2], tier=p.tier, unique=p.unique, seed=p.seed, kind=p.kind,
              **{k: v for k, v in p.__dict__.items() if k not in ('ramp', 'glow', 'tier', 'unique', 'seed', 'kind')})
    m = {
        'base': M(s + 'base', lambda: hs_mat(s + 'base', st.base, wear=st.metal, wear_amt=0.8, grime=st.grime, grime_amt=0.5, metal=0.4)),
        'hull': M(s + 'hull', lambda: hs_mat(s + 'hull', st.hull, wear=st.wear, grime=st.grime, grime_amt=0.5)),
        'plate': M(s + 'plate', lambda: hs_mat(s + 'plate', st.plate, var=0.08, wear=st.wear, grime=st.grime, grime_amt=0.45)),
        'metal': M(s + 'metal', lambda: hs_mat(s + 'metal', st.metal, wear=st.wear, metal=0.75, rough=0.35, grime=st.grime, grime_amt=0.4)),
        'dark': M(s + 'dark', lambda: hs_mat(s + 'dark', st.dark, wear=st.metal, wear_amt=0.7, grime_amt=0.15, metal=0.5)),
        'rivet': M(s + 'rivet', lambda: hs_mat(s + 'rivet', st.metal, wear_amt=0, grime_amt=0, scratch=0, metal=0.8, dmg=False)),
        'glass': M(s + 'glass', lambda: glass_mat(s + 'glass', st.glass, st.glass_glow, 0.5)),
        'gold': M('gold', lambda: hs_mat('gold', '#e8b840', wear='#fff0b0', grime_amt=0.2, metal=0.9, rough=0.25, emit='#ffd45a', emit_str=0.25)),
        'black': M('black', lambda: hs_mat('black', '#15120f', wear_amt=0.2, grime_amt=0, scratch=0)),
        'white': M('white', lambda: hs_mat('white', '#efe6d2', wear_amt=0.5, grime_amt=0.3)),
        'paint': M(s + 'paint', lambda: hs_mat(s + 'paint', st.paint[0], var=0.05, wear=st.wear, wear_amt=1.2, grime=st.grime, grime_amt=0.45)),
    }
    r = p.ramp
    m['acc'] = M('acc' + r[0], lambda: hs_mat('acc' + r[0], r[0], var=0.05, wear=r[2], wear_amt=1.1, grime=st.grime, grime_amt=0.45))
    m['acc_d'] = M('accd' + r[1], lambda: hs_mat('accd' + r[1], r[1], wear=r[0], grime=st.grime, grime_amt=0.4))
    m['acc_l'] = M('accl' + r[2], lambda: hs_mat('accl' + r[2], r[2], wear='#ffffff', wear_amt=0.5, grime_amt=0.3))
    g = p.glow
    m['lamp'] = M('lamp' + g, lambda: glow_mat('lamp' + g, g, 4.0, r[1]))
    m['lamp_soft'] = M('lamps' + g, lambda: glow_mat('lamps' + g, g, 1.2, r[1]))
    tc = TIER_COL[p.tier]
    m['tierpip'] = M('tier' + tc, lambda: glow_mat('tier' + tc, tc, 3.0, '#222222'))
    m['crystal'] = M('cry' + g, lambda: crystal_mat('cry' + g, r[1], g, 1.6))
    kit = Kit(m, seed=p.seed)
    kit.st = st
    return kit


# ------------------------------------------------------------------ ortak yapı taşları

def rb(kit, key, cx, cy, sx, sy, z0, z1, c=None, bev=0.03, rot=0.0):
    """Stile göre köşe: yuvarlak stillerde çok kırıklı yay, diğerlerinde pah."""
    c = min(sx, sy) * (0.3 if kit.st.round else 0.14) if c is None else c
    if kit.st.round:
        pts = []
        hx, hy = sx / 2 - c, sy / 2 - c
        for qx, qy, a0 in ((hx, hy, 0), (-hx, hy, 90), (-hx, -hy, 180), (hx, -hy, 270)):
            for k in range(5):
                a = math.radians(a0 + k * 22.5)
                pts.append((qx + c * math.cos(a), qy + c * math.sin(a)))
        kit.mb(key, bev).prism(pts, z0, z1, cx, cy, rot)
    else:
        kit.mb(key, bev).cbox(cx, cy, sx, sy, z0, z1, c, rot)


def socket(kit, w, h, p, frame=True, shape='full'):
    """Parça yuvası. shape: full (tam hücre), slim (dar namlu yatağı: siluet silah gibi okunur), oct (sekizgen), none.
    Ayrıca köşe cıvataları, kademe noktaları ve (benzersizse) altın köşe."""
    if shape == 'full':
        rb(kit, 'base', 0, 0, w - 0.08, h - 0.08, 0.0, 0.1, c=0.1 if not kit.st.round else 0.2, bev=0.03)
        if frame:
            rb(kit, 'hull', 0, 0, w - 0.2, h - 0.2, 0.1, 0.16, bev=0.02)
    elif shape == 'oct':
        c = min(w, h) * 0.26
        rb(kit, 'base', 0, 0, w - 0.08, h - 0.08, 0.0, 0.1, c=c, bev=0.03)
        rb(kit, 'hull', 0, 0, w - 0.2, h - 0.2, 0.1, 0.16, c=c * 0.9, bev=0.02)
    elif shape == 'slim':
        hh = max(0.5, h * 0.62)
        rb(kit, 'base', 0, 0, w - 0.08, hh, 0.0, 0.1, c=0.12, bev=0.03)
        rb(kit, 'hull', -0.02, 0, w - 0.22, hh - 0.14, 0.1, 0.16, bev=0.02)
    ex, ey = w / 2 - 0.14, (h / 2 - 0.14) if shape == 'full' else 0.0
    if shape == 'full':
        for sx in (-1, 1):
            for sy in (-1, 1):
                kit.mb('rivet', 0.0).cyl(sx * ex, sy * ey, 0.04, 0.1, 0.15, 8)
    # kademe noktaları: sağ alt (slim'de yatağın alt kenarı)
    py = -h / 2 + 0.1 if shape in ('full', 'none') else (-max(0.5, h * 0.62) / 2 + 0.09 if shape == 'slim' else -h / 2 + 0.1)
    px = w / 2 - 0.16 if shape != 'oct' else w / 2 - 0.16 - min(w, h) * 0.26
    for i in range(p.tier):
        kit.mb('tierpip', 0.0).cyl(px - i * 0.11, py, 0.04, 0.0, 0.2, 8)
    if p.unique:
        L, t = 0.26, 0.055
        for sx in (-1, 1):
            for sy in (-1, 1):
                x, y = sx * (w / 2 - 0.05), sy * (h / 2 - 0.05)
                kit.mb('gold', 0.008, 1).box(x - sx * L / 2, y, L, t, 0.0, 0.22)
                kit.mb('gold', 0.008, 1).box(x, y - sy * L / 2, t, L, 0.0, 0.22)
    style_dress(kit, w, h, p)


def style_dress(kit, w, h, p):
    """Irk imzası (iri, oyun boyutunda okunur): Kül kıymık dizisi, Orun köşe kristal salkımı, korsan kaynaklı hurda yama
    ve dikenler, Sayıcılar dama şeridi + kırmızı tarama gözü, Mavi beyaz kuşak."""
    rng = random.Random(p.seed * 7 + 3)
    sp = kit.st.spikes
    k = kit.st.key
    if sp == 'shard':
        for sgn in (-1, 1):
            n = max(2, int(w * 2))
            for i in range(n):
                x = -w / 2 + (i + 0.6) * w / n + rng.uniform(-0.06, 0.06)
                L = rng.uniform(0.28, 0.42)
                kit.mb('crystal', 0.0).shard((x, sgn * (h / 2 - 0.3), 0.14), (x - L * 0.9, sgn * (h / 2 - 0.03), 0.24), 0.085, 5, rng.random())
        kit.mb('lamp_soft', 0.0).box(0, 0, w - 0.5, 0.05, 0.1, 0.115)
    elif sp == 'crystal':
        for sx, sy in ((-1, 1), (1, -1)):
            bx, by = sx * (w / 2 - 0.2), sy * (h / 2 - 0.2)
            for j in range(4):
                a = rng.uniform(0, 6.28)
                L = rng.uniform(0.12, 0.22)
                kit.mb('crystal', 0.0).shard((bx, by, 0.12), (bx + L * math.cos(a), by + L * math.sin(a), 0.4 + 0.1 * j), 0.07, 6, rng.random())
        kit.mb('crystal', 0.0).torus(0, 0, 0.1, min(w, h) / 2 - 0.1, 0.02, nu=40, nv=5)
    elif sp == 'scrap':
        for sgn in (-1, 1):
            for _ in range(max(1, int(w))):
                x = rng.uniform(-w / 2 + 0.25, w / 2 - 0.2)
                kit.mb('metal', 0.0).shard((x, sgn * (h / 2 - 0.22), 0.1), (x - 0.3, sgn * (h / 2 - 0.0), 0.16), 0.075, 4)
        # kaynaklı yama + perçin
        px, py = rng.uniform(-w / 4, w / 4), rng.choice((-1, 1)) * (h / 2 - 0.2)
        kit.mb('paint', 0.012).box(px, py, 0.34, 0.16, 0.16, 0.2, rng.uniform(-0.25, 0.25))
        for dx in (-0.12, 0.12):
            kit.mb('rivet', 0.0).cyl(px + dx, py, 0.03, 0.2, 0.23, 6)
    if k == 'orgu':
        n = int(w * 4)
        for i in range(n):
            if i % 2 == 0:
                kit.mb('black', 0.0).box(-w / 2 + 0.1 + (i + 0.5) * (w - 0.2) / n, h / 2 - 0.15, (w - 0.2) / n, 0.1, 0.16, 0.18)
                kit.mb('black', 0.0).box(-w / 2 + 0.1 + (i + 1.5) * (w - 0.2) / n, -h / 2 + 0.15, (w - 0.2) / n, 0.1, 0.16, 0.18)
        kit.mb('paint', 0.0).cyl(-w / 2 + 0.2, h / 2 - 0.3, 0.05, 0.16, 0.2, 8)
    if k == 'mavi':
        kit.mb('white', 0.008).box(-w / 2 + 0.2, 0, 0.09, h - 0.3, 0.16, 0.185)
        kit.mb('paint', 0.008).box(-w / 2 + 0.31, 0, 0.05, h - 0.3, 0.16, 0.185)


def bolts_ring(kit, cx, cy, r, z, n=8, key='rivet', rr=0.03):
    for i in range(n):
        a = 2 * math.pi * (i + 0.5) / n
        kit.mb(key, 0.0).cyl(cx + r * math.cos(a), cy + r * math.sin(a), rr, z, z + 0.035, 8)


def vent(kit, cx, cy, sx, sy, z, horiz=True, n=None):
    kit.mb('dark', 0.008, 1).box(cx, cy, sx, sy, z - 0.02, z + 0.005)
    L = sx if horiz else sy
    n = n or max(3, int(L / 0.08))
    for i in range(n):
        t = (i + 0.5) / n - 0.5
        if horiz:
            kit.mb('metal', 0.005, 1).box(cx + t * sx, cy, 0.03, sy * 0.9, z - 0.02, z + 0.025)
        else:
            kit.mb('metal', 0.005, 1).box(cx, cy + t * sy, sx * 0.9, 0.03, z - 0.02, z + 0.025)


def stripes(kit, x0, y0, x1, y1, z, n=5, a='gold', b='black'):
    kit.mb(b, 0.0).box((x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0, z, z + 0.015)
    w = (x1 - x0) / n
    sh = (y1 - y0) * 0.8
    i = -int(math.ceil(sh / w)) - 1
    cl = lambda x: min(max(x, x0), x1)
    while x0 + i * w < x1:
        xa = x0 + i * w
        pts = [(cl(xa), y0), (cl(xa + w * 0.5), y0), (cl(xa + w * 0.5 + sh), y1), (cl(xa + sh), y1)]
        uniq = []
        for q in pts:
            if not uniq or abs(uniq[-1][0] - q[0]) > 1e-4 or abs(uniq[-1][1] - q[1]) > 1e-4:
                uniq.append(q)
        if len(uniq) >= 3 and abs(uniq[0][0] - uniq[-1][0]) + abs(uniq[0][1] - uniq[-1][1]) > 1e-4:
            kit.mb('white' if a == 'white' else a, 0.0).prism(uniq, z + 0.004, z + 0.02)
        i += 1


def barrel(kit, x0, x1, y, z, r, key='metal', bands=3, muzzle=True, band_key='dark'):
    """+X yönünde namlu: gövde, bilezikler, ağız freni."""
    kit.mb(key, 0.0).tube((x0, y, z), (x1, y, z), r, 16)
    for i in range(bands):
        t = x0 + (x1 - x0) * (i + 0.6) / (bands + 0.6)
        kit.mb(band_key, 0.0).tube((t - r * 0.35, y, z), (t + r * 0.35, y, z), r * 1.28, 16)
    if muzzle:
        kit.mb('dark', 0.0).tube((x1 - r * 1.3, y, z), (x1, y, z), r * 1.45, 16)
        kit.mb('black', 0.0).tube((x1 - 0.01, y, z), (x1 + 0.004, y, z), r * 0.8, 12)


def dome(kit, key, cx, cy, z, r, sz=0.55):
    kit.mb(key, 0.0).sphere(cx, cy, z, r, sz=sz, u=32, v=14)


# ------------------------------------------------------------------ arketipler: zırh, köprü, kargo

def armor(kit, w, h, p, n=1):
    socket(kit, w, h, p, frame=False)
    cw = w / n
    for i in range(n):
        cx = -w / 2 + cw * (i + 0.5)
        rb(kit, 'acc_d', cx, 0, cw - 0.16, h - 0.16, 0.1, 0.2, bev=0.03)
        rb(kit, 'acc', cx, 0, cw - 0.3, h - 0.3, 0.2, 0.32, bev=0.045)
        # çapraz takviye kirişi + merkez göbek
        kit.mb('acc_l', 0.012).box(cx, 0, (cw - 0.36) * 1.05, 0.09, 0.32, 0.36, math.radians(40))
        kit.mb('metal', 0.012).cyl(cx, 0, 0.11, 0.32, 0.4, 8)
        bolts_ring(kit, cx, 0, min(cw, h) * 0.3, 0.32, 6)


def armor_reactive(kit, w, h, p):
    socket(kit, w, h, p, frame=False)
    rb(kit, 'dark', 0, 0, w - 0.14, h - 0.14, 0.1, 0.16, bev=0.02)
    nx, ny = int(round(w * 2)), int(round(h * 2))
    for i in range(nx):
        for j in range(ny):
            cx = -w / 2 + 0.1 + (i + 0.5) * (w - 0.2) / nx
            cy = -h / 2 + 0.1 + (j + 0.5) * (h - 0.2) / ny
            rb(kit, 'acc' if (i + j) % 2 == 0 else 'acc_d', cx, cy, (w - 0.2) / nx - 0.05, (h - 0.2) / ny - 0.05, 0.16, 0.3, bev=0.03)
            kit.mb('paint', 0.01).cbox(cx, cy, 0.2, 0.2, 0.3, 0.34, 0.05)


def bridge(kit, w, h, p):
    socket(kit, w, h, p)
    # uzun kokpit: arka gövde + öne sivrilen cam kanopi + anten
    rb(kit, 'acc', -w * 0.2, 0, w * 0.5, h * 0.62, 0.16, 0.36, bev=0.04)
    rb(kit, 'plate', -w * 0.22, 0, w * 0.34, h * 0.4, 0.36, 0.44, bev=0.025)
    x0, x1 = w * 0.0, w / 2 - 0.12
    kit.mb('metal', 0.03).prism([(x0, -h * 0.3), (x1 - 0.12, -h * 0.2), (x1, 0), (x1 - 0.12, h * 0.2), (x0, h * 0.3)], 0.16, 0.3)
    kit.mb('glass', 0.025).prism([(x0 + 0.04, -h * 0.22), (x1 - 0.16, -h * 0.14), (x1 - 0.07, 0), (x1 - 0.16, h * 0.14), (x0 + 0.04, h * 0.22)], 0.3, 0.4)
    kit.mb('metal', 0.006, 1).box((x0 + x1) / 2 - 0.02, 0, x1 - x0 - 0.12, 0.025, 0.4, 0.42)
    for sy in (-1, 1):
        kit.mb('lamp', 0.0).box(-w * 0.36, sy * h * 0.2, 0.1, 0.05, 0.36, 0.385)
    kit.mb('metal', 0.0).tube((-w * 0.38, 0, 0.44), (-w * 0.38, 0, 0.75), 0.018, 6)
    kit.mb('lamp', 0.0).sphere(-w * 0.38, 0, 0.75, 0.03)


def cargo(kit, w, h, p):
    socket(kit, w, h, p)
    nx, ny = max(1, int(round(w))), max(1, int(round(h)))
    for i in range(nx):
        for j in range(ny):
            cx = -w / 2 + (i + 0.5) * w / nx
            cy = -h / 2 + (j + 0.5) * h / ny
            sx, sy = w / nx - 0.24, h / ny - 0.26
            rb(kit, 'acc', cx, cy, sx, sy, 0.16, 0.42, c=0.04, bev=0.03)
            for t in (-0.25, 0.25):
                kit.mb('acc_d', 0.008, 1).box(cx + t * sx, cy, 0.06, sy + 0.03, 0.16, 0.44)
            kit.mb('acc_l', 0.008, 1).box(cx, cy, sx * 0.3, sy * 0.3, 0.42, 0.45)
            kit.mb('metal', 0.0).cyl(cx, cy, 0.035, 0.45, 0.48, 8)


# ------------------------------------------------------------------ silahlar

def cannon(kit, w, h, p):
    socket(kit, w, h, p, shape='slim')
    z = 0.34
    # kama bloğu (renkli), geri tepme silindirleri, uzun namlu
    bx = -w / 2 + 0.36
    rb(kit, 'acc', bx, 0, 0.5, h * 0.66, 0.16, 0.5, bev=0.04)
    kit.mb('metal', 0.02).cyl(bx, 0, 0.16, 0.5, 0.56, 16)
    kit.mb('lamp', 0.0).cyl(bx, 0, 0.08, 0.56, 0.58, 12)
    bolts_ring(kit, bx, 0, 0.21, 0.5, 6)
    for sy in (-1, 1):
        kit.mb('dark', 0.0).tube((bx + 0.2, sy * h * 0.2, z - 0.06), (bx + 0.2 + w * 0.28, sy * h * 0.2, z - 0.06), 0.045, 10)
    barrel(kit, bx + 0.22, w / 2 - 0.06, 0, z, min(0.13, h * 0.14), key='dark', bands=max(2, int(w * 1.5)), band_key='acc_d')
    kit.mb('acc_d', 0.015).box(bx + 0.45, 0, 0.2, h * 0.5, 0.16, 0.3)


def laser(kit, w, h, p):
    socket(kit, w, h, p, shape='slim')
    z = 0.32
    bx = -w / 2 + 0.3
    rb(kit, 'acc_d', bx, 0, 0.42, h * 0.6, 0.16, 0.46, bev=0.035)
    vent(kit, bx, 0, 0.26, h * 0.34, 0.46, horiz=False)
    # odak çubuğu: cam tüp + soğutma halkaları + parlak uç
    x0, x1 = bx + 0.2, w / 2 - 0.14
    kit.mb('metal', 0.0).tube((x0, 0, z), (x1, 0, z), 0.075, 14)
    kit.mb('lamp_soft', 0.0).tube((x0 + 0.08, 0, z + 0.03), (x1 - 0.1, 0, z + 0.03), 0.045, 10)
    n = max(3, int((x1 - x0) / 0.14))
    for i in range(n):
        t = x0 + (x1 - x0) * (i + 0.5) / n
        kit.mb('acc', 0.0).tube((t - 0.025, 0, z), (t + 0.025, 0, z), 0.115, 14)
    kit.mb('dark', 0.0).tube((x1 - 0.06, 0, z), (x1 + 0.03, 0, z), 0.12, 14)
    kit.mb('lamp', 0.0).sphere(x1 + 0.04, 0, z, 0.075)


def mining_laser(kit, w, h, p):
    socket(kit, w, h, p, shape='slim')
    z = 0.32
    bx = -w / 2 + 0.28
    rb(kit, 'metal', bx, 0, 0.36, h * 0.6, 0.16, 0.42, bev=0.03)
    stripes(kit, bx - 0.14, -h * 0.26, bx + 0.14, -h * 0.26 + 0.12, 0.42, 3)
    x0, x1 = bx + 0.16, w / 2 - 0.2
    n = max(4, int((x1 - x0) / 0.11))
    for i in range(n):   # bobin yığını
        t = x0 + (x1 - x0) * (i + 0.5) / n
        kit.mb('acc' if i % 2 == 0 else 'acc_d', 0.0).tube((t - 0.04, 0, z), (t + 0.04, 0, z), 0.15 - 0.03 * i / n, 14)
    kit.mb('dark', 0.0).tube((x0, 0, z), (x1, 0, z), 0.07, 10)
    kit.mb('crystal', 0.0).shard((x1 - 0.04, 0, z), (w / 2 - 0.02, 0, z), 0.1, 6)


def void_lance(kit, w, h, p):
    socket(kit, w, h, p, shape='slim')
    z = 0.3
    bx = -w / 2 + 0.3
    kit.mb('metal', 0.02).cyl(bx, 0, min(0.26, h * 0.3), 0.16, 0.36, 20)
    kit.mb('acc_d', 0.015).ring(bx, 0, min(0.26, h * 0.3), 0.17, 0.36, 0.42, 20)
    dome(kit, 'lamp', bx, 0, 0.38, 0.15)
    x1 = w / 2 - 0.16
    for sy in (-1, 1):   # iki ince ray, arada enerji teli
        kit.mb('metal', 0.0).tube((bx + 0.15, sy * 0.07, z), (x1, sy * 0.05, z), 0.028, 8)
    kit.mb('lamp_soft', 0.0).tube((bx + 0.2, 0, z), (x1, 0, z), 0.022, 8)
    for i in range(3):
        t = bx + 0.3 + (x1 - bx - 0.4) * i / 2
        kit.mb('acc', 0.008, 1).box(t, 0, 0.05, 0.24, z - 0.06, z + 0.06)
    kit.mb('lamp', 0.0).sphere(x1 + 0.04, 0, z, 0.085)
    kit.mb('acc_d', 0.0).torus(x1 + 0.04, 0, z, 0.11, 0.022, nu=20, nv=6)


def ion_cannon(kit, w, h, p):
    socket(kit, w, h, p, shape='slim')
    z = 0.32
    bx = -w / 2 + 0.3
    rb(kit, 'acc_d', bx, 0, 0.4, h * 0.62, 0.16, 0.44, bev=0.035)
    dome(kit, 'lamp', bx, 0, 0.44, 0.13)
    x0, x1 = bx + 0.18, w / 2 - 0.1
    kit.mb('metal', 0.0).tube((x0, 0, z), (x1, 0, z), 0.085, 14)
    n = max(5, int((x1 - x0) / 0.09))
    for i in range(n):   # sarmal bobin görünümü: sık halkalar, biri ışıklı
        t = x0 + (x1 - x0) * (i + 0.5) / n
        kit.mb('lamp_soft' if i % 3 == 1 else 'acc', 0.0).tube((t - 0.02, 0, z), (t + 0.02, 0, z), 0.12, 14)
    kit.mb('lamp', 0.0).sphere(x1 + 0.02, 0, z, 0.09)


def missile_rack(kit, w, h, p):
    socket(kit, w, h, p)
    rb(kit, 'metal', -0.04, 0, w - 0.36, h - 0.3, 0.16, 0.3, bev=0.03)
    n = max(3, int(round(h * 4)))
    for i in range(n):
        y = -h / 2 + 0.2 + (i + 0.5) * (h - 0.4) / n
        r = min(0.07, (h - 0.4) / n * 0.42)
        kit.mb('acc_d', 0.0).tube((-w / 2 + 0.22, y, 0.33), (w / 2 - 0.3, y, 0.33), r, 12)
        kit.mb('white', 0.0).tube((w / 2 - 0.34, y, 0.33), (w / 2 - 0.2, y, 0.33), r * 0.8, 12)
        kit.mb('acc', 0.0).tube((w / 2 - 0.2, y, 0.33), (w / 2 - 0.08, y, 0.33), r * 0.8, 12, r2=0.01)
    for t in (-0.3, 0.15):
        kit.mb('dark', 0.01).box(t * w, 0, 0.07, h - 0.34, 0.3, 0.43)


def flak(kit, w, h, p):
    socket(kit, w, h, p, shape='slim')
    bx = -w / 2 + 0.34
    rb(kit, 'acc', bx, 0, 0.46, h * 0.68, 0.16, 0.44, bev=0.04)
    dome(kit, 'acc_l', bx, 0, 0.44, 0.15, sz=0.5)
    for i, y in enumerate((-h * 0.2, 0, h * 0.2)):   # üç kısa kalın namlu, kademeli
        x1 = w / 2 - 0.14 - (0.12 if i != 1 else 0)
        barrel(kit, bx + 0.2, x1, y, 0.3, 0.07, key='dark', bands=1, band_key='acc_d')
    kit.mb('metal', 0.015).box(bx + 0.42, 0, 0.12, h * 0.6, 0.16, 0.38)


def point_defense(kit, w, h, p):
    socket(kit, w, h, p, shape='oct')
    r = min(w, h) * 0.3
    kit.mb('metal', 0.02).cyl(0, 0, r, 0.16, 0.3, 20)
    bolts_ring(kit, 0, 0, r * 0.82, 0.3, 6)
    rb(kit, 'acc', -0.02, 0, r * 1.2, r * 1.0, 0.3, 0.44, bev=0.03)
    for sy in (-1, 1):
        for dz in (0.0,):
            barrel(kit, 0.05, w / 2 - 0.1, sy * r * 0.28, 0.38, 0.03, bands=0, muzzle=False)
    # radar kulakçığı
    kit.mb('plate', 0.0).sphere(-r * 0.5, r * 0.55, 0.46, r * 0.36, sz=0.3)
    kit.mb('lamp', 0.0).sphere(-r * 0.5, r * 0.55, 0.5, 0.03)


def torpedo(kit, w, h, p):
    socket(kit, w, h, p, shape='slim')
    z = 0.34
    rb(kit, 'metal', -0.05, 0, w - 0.3, h * 0.7, 0.16, 0.3, bev=0.03)
    r = min(0.17, h * 0.2)
    kit.mb('acc_d', 0.0).tube((-w / 2 + 0.2, 0, z), (w / 2 - 0.42, 0, z), r, 18)
    kit.mb('white', 0.0).tube((w / 2 - 0.44, 0, z), (w / 2 - 0.26, 0, z), r * 0.95, 18)
    kit.mb('acc', 0.0).tube((w / 2 - 0.26, 0, z), (w / 2 - 0.06, 0, z), r * 0.95, 18, r2=0.02)
    for sy in (-1, 1):
        kit.mb('acc', 0.01).box(-w / 2 + 0.3, sy * (r + 0.03), 0.2, 0.08, z - 0.04, z + 0.04)
    for t in (-0.25, 0.05):
        kit.mb('dark', 0.0).tube((t * w - 0.03, 0, z), (t * w + 0.03, 0, z), r * 1.15, 18)
    stripes(kit, -w / 2 + 0.2, -h / 2 + 0.12, -w / 2 + 0.7, -h / 2 + 0.2, 0.16, 4)


def repair_beam(kit, w, h, p):
    socket(kit, w, h, p, shape='slim')
    z = 0.3
    bx = -w / 2 + 0.3
    rb(kit, 'white', bx, 0, 0.42, h * 0.62, 0.16, 0.4, bev=0.035)
    kit.mb('acc', 0.008, 1).box(bx, 0, 0.26, 0.08, 0.4, 0.43)   # artı işareti
    kit.mb('acc', 0.008, 1).box(bx, 0, 0.08, 0.26, 0.4, 0.43)
    x1 = w / 2 - 0.2
    kit.mb('metal', 0.0).tube((bx + 0.2, 0, z), (x1 - 0.1, 0, z), 0.055, 12)
    for sy in (-1, 1):   # çatal emitör
        kit.mb('metal', 0.0).tube((x1 - 0.16, sy * 0.05, z), (x1 + 0.04, sy * 0.13, z), 0.03, 8)
    kit.mb('lamp', 0.0).sphere(x1 + 0.02, 0, z, 0.08)
    kit.mb('acc_d', 0.0).tube((x1 - 0.2, 0, z), (x1 - 0.12, 0, z), 0.1, 12)


def tractor(kit, w, h, p):
    socket(kit, w, h, p, shape='slim')
    z = 0.3
    bx = -w / 2 + 0.3
    rb(kit, 'acc_d', bx, 0, 0.4, h * 0.62, 0.16, 0.4, bev=0.035)
    for sy in (-1, 1):   # iki uzun mıknatıs çatalı
        kit.mb('metal', 0.012).box(0.1, sy * h * 0.2, w * 0.55, 0.07, 0.16, z + 0.03)
        kit.mb('acc', 0.01).box(w / 2 - 0.2, sy * h * 0.2, 0.14, 0.1, 0.16, z + 0.06)
    for i in range(4):
        kit.mb('lamp_soft', 0.0).box(bx + 0.35 + i * (w * 0.5 / 4), 0, 0.04, h * 0.3 - i * 0.02, 0.16, 0.2)


# ------------------------------------------------------------------ taretler (namluyu oyun çizer; biz yatağı ve kuleyi veririz)

def turret(kit, w, h, p, heavy=False, light=False):
    socket(kit, w, h, p, shape='oct')
    s = min(w, h)
    r = s * (0.4 if not light else 0.36)
    kit.mb('metal', 0.025).cyl(0, 0, r, 0.16, 0.26, 28)
    kit.mb('dark', 0.01).ring(0, 0, r * 0.93, r * 0.8, 0.26, 0.29, 28)
    bolts_ring(kit, 0, 0, r * 0.87, 0.29, 12 if heavy else 8)
    # kule: sekizgen zırh kabuk (renkli), arkada karşı ağırlık, yanlarda mühimmat kutuları
    rr = r * 0.74
    pts = [(rr * math.cos(math.radians(a)), rr * math.sin(math.radians(a))) for a in (22.5, 67.5, 112.5, 157.5, 202.5, 247.5, 292.5, 337.5)]
    kit.mb('acc', 0.04).prism(pts, 0.26, 0.46)
    kit.mb('acc_d', 0.03).prism([(x * 0.62, y * 0.62) for x, y in pts], 0.46, 0.54)
    kit.mb('acc_d', 0.02).box(-rr * 0.95, 0, rr * 0.5, rr * 0.9, 0.26, 0.4)
    if heavy:
        for sy in (-1, 1):
            kit.mb('metal', 0.02).box(0, sy * rr * 1.02, rr * 0.9, rr * 0.3, 0.26, 0.4)
            vent(kit, 0, sy * rr * 1.02, rr * 0.7, rr * 0.18, 0.4)
        # namlu beşiği öne
        kit.mb('metal', 0.02).box(rr * 0.95, 0, rr * 0.4, rr * 1.0, 0.26, 0.42)
    kit.mb('lamp', 0.0).cyl(-rr * 0.3, rr * 0.3, 0.035 * s, 0.54, 0.57, 10)


# ------------------------------------------------------------------ enerji: reaktör, kalkan, kondansatör

def reactor(kit, w, h, p, large=False):
    socket(kit, w, h, p, shape='oct')
    s = min(w, h)
    r = s * 0.36
    n = 8
    pts = [(r * 1.12 * math.cos(2 * math.pi * (i + 0.5) / n), r * 1.12 * math.sin(2 * math.pi * (i + 0.5) / n)) for i in range(n)]
    kit.mb('metal', 0.035).prism(pts, 0.16, 0.34)
    # soğutma dişleri çevrede
    for i in range(n):
        a = 2 * math.pi * i / n
        kit.mb('dark', 0.012).box(r * 1.02 * math.cos(a), r * 1.02 * math.sin(a), r * 0.3, r * 0.34, 0.16, 0.4, a)
    kit.mb('acc_d', 0.02).ring(0, 0, r * 0.82, r * 0.56, 0.34, 0.44, 32)
    kit.mb('gold' if p.unique else 'acc', 0.015).ring(0, 0, r * 0.62, r * 0.5, 0.44, 0.5, 32)
    dome(kit, 'lamp', 0, 0, 0.4, r * 0.5, sz=0.6)
    bolts_ring(kit, 0, 0, r * 0.7, 0.44, 8)
    if w > h:   # uzun reaktör: iki yanda tank
        for sx in (-1, 1):
            kit.mb('acc_d', 0.0).tube((sx * (w / 2 - 0.22), -h * 0.28, 0.28), (sx * (w / 2 - 0.22), h * 0.28, 0.28), 0.11, 14)
    if large:
        for i in range(4):
            a = math.pi / 4 + i * math.pi / 2
            pipe('cool', [(r * 0.85 * math.cos(a), r * 0.85 * math.sin(a), 0.4), (s * 0.4 * math.cos(a), s * 0.4 * math.sin(a), 0.3),
                          (s * 0.44 * math.cos(a), s * 0.44 * math.sin(a), 0.14)], 0.04, kit.m['acc'])
            kit.mb('lamp_soft', 0.0).sphere(r * 0.3 * math.cos(a), r * 0.3 * math.sin(a), 0.4 + r * 0.26, r * 0.08)


def shield(kit, w, h, p):
    socket(kit, w, h, p, shape='oct')
    s = min(w, h)
    r = s * 0.34
    rb(kit, 'metal', 0, 0, w - 0.3, h - 0.3, 0.16, 0.26, bev=0.03)
    n = 12 if kit.st.round else 6
    pts = [(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n)) for i in range(n)]
    kit.mb('acc_d', 0.03).prism(pts, 0.26, 0.38)
    kit.mb('acc', 0.02).prism([(x * 0.78, y * 0.78) for x, y in pts], 0.38, 0.44)
    dome(kit, 'lamp_soft', 0, 0, 0.42, r * 0.56, sz=0.55)
    dome(kit, 'lamp', 0, 0, 0.5, r * 0.26, sz=0.6)
    for sx in (-1, 1):   # dört köşe projektör
        for sy in (-1, 1):
            cx, cy = sx * (w / 2 - 0.26), sy * (h / 2 - 0.26)
            kit.mb('dark', 0.01).cyl(cx, cy, 0.09, 0.26, 0.32, 12)
            kit.mb('lamp', 0.0).sphere(cx, cy, 0.33, 0.045)
            pipe('feed', [(cx, cy, 0.3), (cx * 0.7, cy * 0.7, 0.34), (cx * 0.45, cy * 0.45, 0.4)], 0.022, kit.m['acc_d'])


def capacitor(kit, w, h, p):
    socket(kit, w, h, p)
    rb(kit, 'dark', 0, 0, w - 0.26, h - 0.26, 0.16, 0.3, bev=0.03)
    n = max(3, int(round(h * 3)))
    for i in range(n):
        y = -h / 2 + 0.22 + (i + 0.5) * (h - 0.44) / n
        kit.mb('metal', 0.0).tube((-w / 2 + 0.24, y, 0.32), (w / 2 - 0.24, y, 0.32), min(0.09, (h - 0.44) / n * 0.42), 12)
        kit.mb('lamp', 0.0).tube((-w * 0.2, y, 0.34), (w * 0.2 - (i % 3) * 0.06 * w, y, 0.34), min(0.07, (h - 0.44) / n * 0.34), 10)
    for sx in (-1, 1):
        kit.mb('acc', 0.012).box(sx * (w / 2 - 0.2), 0, 0.1, h - 0.3, 0.16, 0.42)


# ------------------------------------------------------------------ sensörler

def scanner(kit, w, h, p, long=False):
    socket(kit, w, h, p, shape='oct')
    cs = [(-w * 0.22, 0), (w * 0.22, 0)] if long else [(0, 0)]
    r = min(w / len(cs), h) * 0.34
    if long:
        kit.mb('metal', 0.015).box(0, 0, w * 0.4, 0.1, 0.16, 0.26)
    for i, (cx, cy) in enumerate(cs):
        kit.mb('metal', 0.02).cyl(cx, cy, r * 1.05, 0.16, 0.24, 24)
        kit.mb('plate', 0.02).cyl(cx, cy, r * 0.95, 0.24, 0.3, 24)
        kit.mb('acc', 0.012).ring(cx, cy, r * 0.95, r * 0.78, 0.3, 0.35, 24)
        kit.mb('acc_d', 0.012).ring(cx, cy, r * 0.56, r * 0.42, 0.3, 0.33, 20)
        kit.mb('dark', 0.01).cyl(cx, cy, r * 0.2, 0.3, 0.36, 12)
        kit.mb('metal', 0.0).tube((cx - r * 0.7, cy - r * 0.7, 0.3), (cx, cy, 0.56), 0.03, 8)   # besleme kolu
        kit.mb('lamp', 0.0).sphere(cx, cy, 0.57, 0.07)


def ecm(kit, w, h, p):
    socket(kit, w, h, p, shape='oct')
    r = min(w, h) * 0.3
    kit.mb('acc_d', 0.03).cyl(0, 0, r, 0.16, 0.34, 6)
    dome(kit, 'lamp_soft', 0, 0, 0.34, r * 0.55)
    for i in range(3):
        a = math.pi / 2 + i * 2 * math.pi / 3
        x, y = r * 0.95 * math.cos(a), r * 0.95 * math.sin(a)
        kit.mb('metal', 0.0).tube((x, y, 0.2), (x * 1.25, y * 1.25, 0.6), 0.02, 6)
        kit.mb('lamp', 0.0).sphere(x * 1.25, y * 1.25, 0.6, 0.035)


# ------------------------------------------------------------------ hangar

def hangar(kit, w, h, p):
    socket(kit, w, h, p)
    rb(kit, 'dark', 0, 0, w - 0.3, h - 0.3, 0.1, 0.14, bev=0.02)
    # güverte: yön okları, uyarı şeritli kenarlar, kapı rayları, iniş ışıkları
    stripes(kit, -w / 2 + 0.18, h / 2 - 0.34, w / 2 - 0.18, h / 2 - 0.22, 0.14, int(w * 4), a='acc')
    stripes(kit, -w / 2 + 0.18, -h / 2 + 0.22, w / 2 - 0.18, -h / 2 + 0.34, 0.14, int(w * 4), a='acc')
    for i in range(3):
        x = -w * 0.25 + i * w * 0.25
        kit.mb('acc_l', 0.0).prism([(x - 0.1, -0.16), (x + 0.1, 0), (x - 0.1, 0.16), (x - 0.04, 0)], 0.14, 0.16)
    for sx in (-1, 1):
        kit.mb('metal', 0.015).box(sx * (w / 2 - 0.2), 0, 0.12, h - 0.4, 0.14, 0.3)
        for k in range(5):
            kit.mb('lamp', 0.0).cyl(sx * (w / 2 - 0.34), -h / 2 + 0.45 + k * (h - 0.9) / 4, 0.03, 0.14, 0.17, 8)
    # park halinde küçük dron
    kit.mb('acc', 0.02).prism([(-0.1, -0.14), (0.2, 0), (-0.1, 0.14), (-0.02, 0)], 0.16, 0.26, -w * 0.3, 0)


# ------------------------------------------------------------------ motorlar

def engine(kit, w, h, p):
    """kind: bell, ion, vector, petal, coil, sphere, smooth, crystal, cowl, ring. bells: meme sayısı."""
    socket(kit, w, h, p, shape='none')
    kind = p.kind or 'bell'
    bells = getattr(p, 'bells', 1)
    z = 0.36
    hx = w * 0.14                       # gövde bloğu merkezi (sağ yarı)
    hw_, hh = w * 0.56, h - 0.24
    rb(kit, 'metal', hx, 0, hw_, hh, 0.1, 0.3, bev=0.035)
    # renkli yakıt/ısı bloğu + ızgara
    rb(kit, 'acc', hx + hw_ * 0.14, 0, hw_ * 0.56, hh * 0.78, 0.3, 0.46, bev=0.035)
    vent(kit, hx + hw_ * 0.14, 0, hw_ * 0.4, hh * 0.6, 0.46, horiz=True)
    for sy in (-1, 1):
        pipe('fuel', [(hx + hw_ * 0.4, sy * hh * 0.42, 0.34), (hx, sy * hh * 0.45, 0.36), (hx - hw_ * 0.42, sy * hh * 0.36, 0.34)], 0.03, kit.m['acc_d'])
    x_n = hx - hw_ / 2                  # memenin başladığı yer
    x_e = -w / 2 + 0.05                 # meme ağzı
    L = x_n - x_e
    for b in range(bells):
        cy = (b - (bells - 1) / 2) * h / bells
        r = min(h / bells * 0.4, 0.62 * L + 0.12, 1.1)
        if kind in ('bell', 'petal', 'coil', 'cowl', 'smooth'):
            wall = 'dark' if kind == 'cowl' else 'metal'
            r0 = r * 0.5
            # üstten kesit: çan iki yan duvar, içi boş; derinde kararan, ağızda parlayan iç yüzey
            for sy in (-1, 1):
                kit.mb(wall, 0.02).prism([(x_n + 0.04, cy + sy * r0), (x_e, cy + sy * r), (x_e, cy + sy * (r - 0.09)), (x_n + 0.04, cy + sy * (r0 - 0.07))], 0.1, z + 0.1)
            kit.mb('black', 0.0).prism([(x_n + 0.04, cy - r0 + 0.06), (x_e + 0.02, cy - r + 0.08), (x_e + 0.02, cy + r - 0.08), (x_n + 0.04, cy + r0 - 0.06)], 0.1, 0.16)
            xm = x_e + L * 0.62
            rm = r0 + (r - r0) * 0.38
            kit.mb('lamp_soft', 0.0).prism([(xm, cy - rm + 0.08), (x_e + 0.02, cy - r + 0.1), (x_e + 0.02, cy + r - 0.1), (xm, cy + rm - 0.08)], 0.16, 0.19)
            xm2 = x_e + L * 0.3
            rm2 = r0 + (r - r0) * 0.7
            kit.mb('lamp', 0.0).prism([(xm2, cy - rm2 + 0.12), (x_e + 0.02, cy - r + 0.13), (x_e + 0.02, cy + r - 0.13), (xm2, cy + rm2 - 0.12)], 0.19, 0.22)
            kit.mb('acc_d', 0.02).box(x_n + 0.03, cy, 0.1, r0 * 2 + 0.12, 0.1, z + 0.16)
            for k in range(2):   # çan takviye kaburgaları
                t = x_e + L * (0.3 + 0.35 * k)
                rr = r0 + (r - r0) * (1 - (t - x_e) / L)
                for sy in (-1, 1):
                    kit.mb('acc_d', 0.01).box(t, cy + sy * (rr - 0.02), 0.06, 0.12, 0.1, z + 0.14)
            if kind == 'petal':
                for sy in (-1, 1):
                    for k in range(3):
                        t = x_e + L * (0.12 + 0.26 * k)
                        rr = r0 + (r - r0) * (1 - (t - x_e) / L)
                        kit.mb('acc', 0.012).prism([(t, cy + sy * rr), (t + L * 0.2, cy + sy * (rr - 0.04)), (t + L * 0.16, cy + sy * (rr + 0.1)), (t - 0.03, cy + sy * (rr + 0.12))], 0.14, z + 0.18)
            if kind == 'coil':
                for i in range(4):
                    t = x_e + L * (0.15 + 0.2 * i)
                    rr = r * (1.0 - 0.5 * (t - x_e) / L) + 0.02
                    kit.mb('acc' if i % 2 == 0 else 'lamp_soft', 0.012).box(t, cy, 0.07, rr * 2 + 0.1, 0.22, 0.27)
            if kind == 'smooth':
                kit.mb('acc', 0.0).sphere(x_n + 0.02, cy, z, r0 * 1.25, sx=1.2, sz=0.6)
        elif kind == 'ion':
            kit.mb('dark', 0.02).box(x_e + L * 0.5, cy, L, r * 1.9, 0.1, z + 0.1)
            for i in range(4):
                kit.mb('lamp', 0.0).box(x_e + 0.03, cy - r * 0.7 + i * r * 0.47, 0.05, r * 0.3, 0.16, z + 0.08)
                kit.mb('acc', 0.01).box(x_e + L * 0.55, cy - r * 0.7 + i * r * 0.47, L * 0.7, r * 0.12, z + 0.1, z + 0.14)
        elif kind == 'vector':
            kit.mb('metal', 0.0).sphere(x_e + L * 0.6, cy, z - 0.04, r * 0.75)
            kit.mb('dark', 0.0).tube((x_e + L * 0.5, cy, z - 0.04), (x_e, cy, z - 0.04), r * 0.4, 16, r2=r * 0.62)
            kit.mb('lamp', 0.0).tube((x_e + L * 0.3, cy, z - 0.04), (x_e - 0.006, cy, z - 0.04), r * 0.3, 14, r2=r * 0.5)
            kit.mb('acc', 0.0).torus(x_e + L * 0.6, cy, z - 0.04, r * 0.76, 0.025, nu=24, nv=6)
        elif kind == 'sphere':
            kit.mb('lamp', 0.0).sphere(x_e + L * 0.5, cy, z, r * 0.62)
            for i in range(3):
                kit.mb('acc_d', 0.0).torus(x_e + L * 0.5, cy, z, r * 0.74, 0.028, nu=28, nv=6, sz=1.0)
            kit.mb('metal', 0.0).tube((x_n, cy, z), (x_e + L * 0.8, cy, z), r * 0.3, 12)
            for sy in (-1, 1):
                kit.mb('metal', 0.012).box(x_e + L * 0.5, cy + sy * r * 0.86, L * 0.9, 0.06, 0.1, z + 0.06)
        elif kind == 'crystal':
            kit.mb('metal', 0.0).tube((x_n + 0.04, cy, z), (x_e + L * 0.5, cy, z), r * 0.5, 16, r2=r * 0.7)
            rng = random.Random(p.seed + b)
            for i in range(6):
                a = rng.uniform(-0.5, 0.5)
                kit.mb('crystal', 0.0).shard((x_e + L * 0.55, cy + a * r, z), (x_e - 0.0 + rng.uniform(0, L * 0.2), cy + a * r * 2.0, z + rng.uniform(-0.05, 0.1)), r * 0.24, 6, rng.random())
        elif kind == 'ring':
            kit.mb('metal', 0.0).tube((x_n, cy, z), (x_e + L * 0.5, cy, z), r * 0.28, 12)
            kit.mb('acc', 0.0).torus(x_e + L * 0.42, cy, 0.2, r * 0.8, 0.07, nu=36, nv=8)
            kit.mb('lamp', 0.0).torus(x_e + L * 0.42, cy, 0.23, r * 0.8, 0.035, nu=36, nv=6)
            kit.mb('lamp_soft', 0.0).cyl(x_e + L * 0.42, cy, r * 0.5, 0.11, 0.13, 20)


# ------------------------------------------------------------------ rol modülleri (motif)

def module(kit, w, h, p):
    socket(kit, w, h, p)
    mo = p.kind
    rng = random.Random(p.seed)
    if mo == 'drill':
        rb(kit, 'acc_d', -w * 0.22, 0, w * 0.4, h * 0.7, 0.16, 0.44, bev=0.04)
        kit.mb('metal', 0.0).tube((-w * 0.05, 0, 0.34), (w / 2 - 0.08, 0, 0.34), h * 0.33, 20, r2=0.03)
        for i in range(5):   # matkap helezonu
            t = -w * 0.02 + i * (w * 0.5 - 0.1) / 5
            rr = h * 0.33 * (1 - (i + 0.3) / 5.6)
            kit.mb('acc', 0.0).torus(t, 0, 0.34, rr, 0.03, nu=20, nv=6)
        dome(kit, 'lamp', -w * 0.24, 0, 0.44, 0.1)
    elif mo in ('prospect', 'survey', 'cloak', 'market', 'xeno'):
        r = min(w, h) * 0.3
        kit.mb('metal', 0.02).cyl(0, 0, r, 0.16, 0.3, 20 if mo != 'xeno' else 4)
        kit.mb('acc', 0.015).ring(0, 0, r * 0.9, r * 0.62, 0.3, 0.36, 24)
        if mo == 'xeno':
            kit.mb('crystal', 0.02).cbox(0, 0, r * 0.9, r * 0.9, 0.3, 0.42, 0.05)
        elif mo == 'market':
            kit.mb('gold', 0.01).cyl(0, 0, r * 0.5, 0.3, 0.38, 20)
            kit.mb('black', 0.004, 1).box(0, 0, r * 0.16, r * 0.6, 0.38, 0.4)
        elif mo == 'cloak':
            dome(kit, 'lamp_soft', 0, 0, 0.32, r * 0.58)
            for k in range(3):
                kit.mb('acc_d', 0.0).torus(0, 0, 0.4, r * (0.25 + 0.15 * k), 0.012, nu=20, nv=4)
        else:
            dome(kit, 'glass', 0, 0, 0.32, r * 0.58)
            kit.mb('lamp', 0.0).sphere(0, 0, 0.42, r * 0.2)
        if mo == 'survey':
            kit.mb('metal', 0.0).tube((r * 0.6, r * 0.6, 0.2), (r * 0.9, r * 0.9, 0.55), 0.015, 6)
            kit.mb('lamp', 0.0).sphere(r * 0.9, r * 0.9, 0.55, 0.03)
    elif mo == 'refinery':
        for sy in (-1, 1):
            kit.mb('acc', 0.02).cyl(-w * 0.2, sy * h * 0.2, min(w, h) * 0.17, 0.16, 0.5, 18)
            kit.mb('acc_l', 0.0).sphere(-w * 0.2, sy * h * 0.2, 0.5, min(w, h) * 0.17, sz=0.4)
        rb(kit, 'metal', w * 0.2, 0, w * 0.3, h * 0.6, 0.16, 0.4, bev=0.03)
        kit.mb('lamp', 0.0).box(w * 0.2, 0, w * 0.16, h * 0.3, 0.4, 0.42)
        pipe('p', [(-w * 0.2, h * 0.2, 0.5), (0, h * 0.26, 0.5), (w * 0.2, h * 0.2, 0.42)], 0.035, kit.m['metal'])
        pipe('p', [(-w * 0.2, -h * 0.2, 0.5), (0, -h * 0.26, 0.5), (w * 0.2, -h * 0.2, 0.42)], 0.035, kit.m['metal'])
    elif mo == 'ore':
        rb(kit, 'acc_d', 0, 0, w - 0.3, h - 0.3, 0.16, 0.36, bev=0.03)
        rb(kit, 'dark', 0, 0, w - 0.46, h - 0.46, 0.36, 0.37, bev=0.0)
        for i in range(int(w * h * 5)):
            kit.mb(rng.choice(('metal', 'acc', 'plate', 'crystal')), 0.0).sphere(rng.uniform(-w / 2 + 0.34, w / 2 - 0.34), rng.uniform(-h / 2 + 0.34, h / 2 - 0.34), 0.38, rng.uniform(0.05, 0.11), sz=0.7, u=8, v=5)
        kit.mb('metal', 0.01).box(0, 0, 0.06, h - 0.34, 0.36, 0.44)
    elif mo == 'archaeology':
        rb(kit, 'acc', 0, 0, w - 0.34, h - 0.34, 0.16, 0.34, bev=0.03)
        kit.mb('dark', 0.01).box(-w * 0.18, 0, w * 0.3, h * 0.36, 0.34, 0.36)
        kit.mb('crystal', 0.0).shard((-w * 0.26, 0, 0.36), (-w * 0.08, 0.03, 0.44), 0.06, 5)
        kit.mb('white', 0.01).box(w * 0.2, 0, w * 0.22, h * 0.3, 0.34, 0.38)
        kit.mb('black', 0.0).box(w * 0.2, 0.03, w * 0.16, 0.02, 0.38, 0.39)
    elif mo == 'probe':
        rb(kit, 'metal', 0, 0, w - 0.3, h - 0.34, 0.16, 0.3, bev=0.03)
        for i in range(3):
            y = (i - 1) * h * 0.2
            kit.mb('acc_d', 0.0).tube((-w * 0.3, y, 0.32), (w * 0.34, y, 0.32), 0.06, 12)
            kit.mb('lamp', 0.0).sphere(w * 0.34, y, 0.32, 0.05)
    elif mo == 'lab':
        rb(kit, 'white', 0, 0, w - 0.3, h - 0.3, 0.16, 0.3, bev=0.03)
        cols = ('#5fd0a0', '#ff9a4a', '#b88aff', '#ff6aa8')
        nx, ny = (2, 2) if h >= 2 else (max(2, int(w * 1.5)), 1)
        for i in range(nx):
            for j in range(ny):
                cx = -w / 2 + 0.3 + (i + 0.5) * (w - 0.6) / nx
                cy = -h / 2 + 0.3 + (j + 0.5) * (h - 0.6) / ny
                r = min((w - 0.6) / nx, (h - 0.6) / ny) * 0.34
                kit.mb('metal', 0.015).ring(cx, cy, r * 1.15, r * 0.9, 0.3, 0.36, 20)
                c = cols[(i + 2 * j) % 4]
                kit.m['vat' + c] = M('vat' + c, lambda c=c: glow_mat('vat' + c, c, 2.5, '#222233'))
                dome(kit, 'vat' + c, cx, cy, 0.32, r * 0.9, sz=0.5)
    elif mo == 'smuggler':
        rb(kit, 'acc_d', 0, 0, w - 0.28, h - 0.32, 0.16, 0.3, bev=0.03)
        rivets(kit, 'rivet', -w / 2 + 0.26, -h / 2 + 0.26, w / 2 - 0.26, h / 2 - 0.26, 0.3, step=0.16)
        kit.mb('dark', 0.01).box(0, 0, w * 0.5, h * 0.2, 0.3, 0.32)
        kit.mb('lamp', 0.0).box(w * 0.2, 0, 0.06, 0.04, 0.32, 0.335)
    elif mo == 'repairbay':
        rb(kit, 'dark', 0, 0, w - 0.3, h - 0.3, 0.16, 0.2, bev=0.02)
        kit.mb('acc', 0.012).box(0, -h * 0.12, w * 0.4, 0.1, 0.2, 0.25)
        kit.mb('acc', 0.012).box(0, -h * 0.12, 0.1, h * 0.36, 0.2, 0.25)
        kit.mb('metal', 0.015).box(0, h * 0.28, w - 0.4, 0.09, 0.2, 0.44)          # köprü vinci
        kit.mb('gold', 0.015).box(-w * 0.15, h * 0.28, 0.16, 0.14, 0.44, 0.5)
        kit.mb('metal', 0.0).tube((-w * 0.15, h * 0.28, 0.44), (-w * 0.05, h * 0.05, 0.3), 0.025, 8)
        kit.mb('lamp', 0.0).sphere(-w * 0.05, h * 0.05, 0.3, 0.04)
    elif mo == 'capacitor':
        capacitor(kit, w, h, p)
    elif mo == 'fabricator':
        rb(kit, 'metal', 0, 0, w - 0.3, h - 0.3, 0.16, 0.24, bev=0.03)
        kit.mb('dark', 0.01).box(0, -h * 0.05, w * 0.5, h * 0.44, 0.24, 0.26)
        kit.mb('lamp', 0.01).box(0, -h * 0.05, w * 0.2, h * 0.16, 0.26, 0.32)       # basılan sıcak parça
        kit.mb('acc', 0.015).box(0, h * 0.3, w - 0.44, 0.1, 0.24, 0.5)
        kit.mb('acc_d', 0.012).box(0, h * 0.12, 0.09, h * 0.36, 0.44, 0.5)
        kit.mb('metal', 0.0).tube((0, -h * 0.05, 0.46), (0, -h * 0.05, 0.33), 0.03, 8)
    elif mo == 'magazine':
        rb(kit, 'dark', 0, 0, w - 0.28, h - 0.28, 0.16, 0.3, bev=0.03)
        n = int(round(min(w, h) * 2))
        for i in range(n):
            for j in range(n):
                cx = -w / 2 + 0.3 + (i + 0.5) * (w - 0.6) / n
                cy = -h / 2 + 0.3 + (j + 0.5) * (h - 0.6) / n
                kit.mb('metal', 0.008).ring(cx, cy, 0.1, 0.07, 0.3, 0.33, 12)
                kit.mb('acc', 0.0).sphere(cx, cy, 0.32, 0.065, sz=0.8, u=10, v=6)
    elif mo == 'quarters':
        rb(kit, 'plate', 0, 0, w - 0.28, h - 0.28, 0.16, 0.3, bev=0.03)
        for sx in (-1, 1):
            for sy in (-1, 1):
                cx, cy = sx * w * 0.2, sy * h * 0.2
                rb(kit, 'hull', cx, cy, w * 0.3, h * 0.3, 0.3, 0.38, bev=0.02)
                kit.mb('lamp', 0.0).box(cx, cy, w * 0.14, h * 0.08, 0.38, 0.395)
        kit.mb('acc', 0.008).box(0, 0, w - 0.34, 0.06, 0.3, 0.33)
        kit.mb('acc', 0.008).box(0, 0, 0.06, h - 0.34, 0.3, 0.33)
    elif mo == 'corridor':
        rb(kit, 'plate', 0, 0, w - 0.2, h - 0.3, 0.16, 0.2, bev=0.02)
        for i in range(3):
            x = -0.22 + i * 0.22
            kit.mb('acc', 0.0).prism([(x - 0.06, -0.14), (x + 0.06, 0), (x - 0.06, 0.14), (x - 0.11, 0.14), (x + 0.01, 0), (x - 0.11, -0.14)], 0.2, 0.215)
        for sy in (-1, 1):
            kit.mb('metal', 0.008).box(0, sy * (h / 2 - 0.17), w - 0.24, 0.04, 0.2, 0.3)
    elif mo == 'supply':
        rb(kit, 'white', 0, 0, w - 0.34, h - 0.34, 0.16, 0.38, c=0.04, bev=0.03)
        kit.mb('acc', 0.008, 1).box(0, 0, 0.3, 0.09, 0.38, 0.41)
        kit.mb('acc', 0.008, 1).box(0, 0, 0.09, 0.3, 0.38, 0.41)
    elif mo == 'radiator':
        rb(kit, 'dark', 0, 0, w - 0.2, h - 0.2, 0.16, 0.2, bev=0.02)
        n = int(w * 9)
        for i in range(n):
            x = -w / 2 + 0.16 + (i + 0.5) * (w - 0.32) / n
            kit.mb('acc' if i % 4 else 'lamp_soft', 0.004, 1).box(x, 0, 0.035, h - 0.3, 0.2, 0.36)
        for sy in (-1, 1):
            kit.mb('metal', 0.0).tube((-w / 2 + 0.14, sy * (h / 2 - 0.16), 0.28), (w / 2 - 0.14, sy * (h / 2 - 0.16), 0.28), 0.03, 8)
    elif mo == 'tractor':
        tractor(kit, w, h, p)
    elif mo == 'rocketpod':
        rb(kit, 'acc_d', 0, 0, w - 0.3, h - 0.3, 0.16, 0.34, bev=0.03)
        for sx in (-1, 1):
            for sy in (-1, 1):
                kit.mb('black', 0.0).cyl(sx * 0.15, sy * 0.15, 0.085, 0.34, 0.35, 12)
                kit.mb('acc', 0.0).sphere(sx * 0.15, sy * 0.15, 0.34, 0.06, u=10, v=6)
    elif mo == 'living':
        for i in range(int(w * 2)):
            cx = -w / 2 + 0.3 + (i + 0.5) * (w - 0.6) / (w * 2)
            kit.mb('acc', 0.0).sphere(cx, 0, 0.2, 0.22, sy=1.4 * h, sz=0.6)
            kit.mb('lamp_soft', 0.0).sphere(cx, 0, 0.3, 0.08, sy=2.0)
        tapered('vine', [(-w / 2 + 0.15, -h * 0.3, 0.2), (0, -h * 0.36, 0.26), (w / 2 - 0.15, -h * 0.28, 0.2)], 0.04, 0.02, kit.m['acc_d'])
        tapered('vine', [(-w / 2 + 0.15, h * 0.3, 0.2), (0, h * 0.36, 0.26), (w / 2 - 0.15, h * 0.28, 0.2)], 0.04, 0.02, kit.m['acc_d'])
    else:
        rb(kit, 'acc', 0, 0, w - 0.3, h - 0.3, 0.16, 0.36, bev=0.03)


def kor_cannon(kit, w, h, p):
    """Benzersiz ağır top: iki kat kalın namlu, kor ağız."""
    socket(kit, w, h, p)
    z = 0.42
    rb(kit, 'acc', -w / 2 + 0.55, 0, 0.8, h * 0.74, 0.16, 0.6, bev=0.05)
    kit.mb('metal', 0.02).cyl(-w / 2 + 0.55, 0, 0.26, 0.6, 0.68, 20)
    kit.mb('lamp', 0.0).cyl(-w / 2 + 0.55, 0, 0.14, 0.68, 0.7, 14)
    barrel(kit, -w / 2 + 0.9, w / 2 - 0.1, 0, z, 0.2, bands=5, band_key='acc_d')
    kit.mb('lamp', 0.0).sphere(w / 2 - 0.1, 0, z, 0.16)
    for sy in (-1, 1):
        vent(kit, 0.2, sy * h * 0.36, w * 0.4, 0.14, 0.18)


# ------------------------------------------------------------------ tablo: kimlik -> (işlev, P)

def _v(fn, tier, ramp, unique=False, **kw):
    return (fn, P(ramp, tier=tier, unique=unique, **kw))


def _e(ramp, glow, kind='bell', bells=1, tier=1, unique=False, seed=300):
    return (engine, P(ramp, glow=glow, tier=tier, unique=unique, seed=seed, kind=kind, bells=bells))


def _m(ramp, motif, tier=1, unique=False, seed=400):
    return (module, P(ramp, tier=tier, unique=unique, seed=seed, kind=motif))


A1 = lambda k, w, h, p: armor(k, w, h, p, 1)
A2 = lambda k, w, h, p: armor(k, w, h, p, 2)
TL = lambda k, w, h, p: turret(k, w, h, p, light=True)
TH = lambda k, w, h, p: turret(k, w, h, p, heavy=True)
RL = lambda k, w, h, p: reactor(k, w, h, p, large=True)
SL = lambda k, w, h, p: scanner(k, w, h, p, long=True)

PARTS = {
    'scanner': _v(scanner, 1, R_STEEL, glow='#9fd8ff'), 'ecm_suite': _v(ecm, 2, R_VIOLET),
    'armor_plate': _v(A1, 1, R_ARMOR), 'armor_plate_wide': _v(A2, 1, R_ARMOR),
    'bridge': _v(bridge, 1, R_AMBER, glow='#9fd8ff'), 'cannon': _v(cannon, 1, R_RED, glow='#ffb060'),
    'laser': _v(laser, 1, R_RED, glow='#ff7a5a'), 'mining_laser': _v(mining_laser, 1, R_MINE),
    'turret': _v(turret, 2, R_RED), 'cargo_bay': _v(cargo, 1, R_CARGO),
    'engine_small': _e(R_AMBER, '#ffb35a', seed=1), 'engine_medium': _e(R_AMBER, '#ffb35a', seed=2), 'engine_large': _e(R_AMBER, '#ffb35a', tier=3, seed=3),
    'reactor_small': _v(reactor, 1, R_LIME), 'shield_generator': _v(shield, 1, R_SHIELD),
    'missile_rack': _v(missile_rack, 2, R_RED), 'flak_cannon': _v(flak, 2, R_RED), 'armor_reactive': _v(armor_reactive, 2, R_ARMOR),
    'void_lance': _v(void_lance, 3, R_MINE),
    'turret_light': _v(TL, 1, R_RED), 'turret_heavy': _v(TH, 3, R_RED), 'point_defense': _v(point_defense, 2, R_STEEL, glow='#ffd27a'),
    'ion_cannon': _v(ion_cannon, 3, R_BLUE), 'torpedo_launcher': _v(torpedo, 3, R_RED), 'repair_beam': _v(repair_beam, 2, R_GREEN),
    'hangar': _v(hangar, 3, R_AMBER, glow='#ffd27a'), 'reactor_large': _v(RL, 3, R_LIME), 'scanner_long': _v(SL, 3, R_STEEL, glow='#9fd8ff'),
    # motorlar
    'engine_ion': _e(R_BLUE, '#7fd0ff', 'ion', 2, 2, seed=301), 'engine_vector': _e(R_GREEN, '#ffd98a', 'vector', tier=2, seed=302),
    'engine_heavy': _e(R_STEEL, '#ff9a3a', 'bell', 2, 2, seed=303), 'engine_afterburner': _e(R_ORANGE, '#ffc060', 'petal', tier=3, seed=304),
    'engine_small_t3': _e(R_BLUE, '#7fe0ff', tier=3, seed=305), 'engine_medium_t3': _e(R_BLUE, '#7fe0ff', tier=3, seed=306),
    'engine_fusion': _e(R_CYAN, '#c8f8ff', 'coil', tier=4, seed=307), 'engine_plasma': _e(R_VIOLET, '#d0a8ff', 'coil', tier=4, seed=308),
    'engine_antimatter': _e(R_PINK, '#ffb0e0', 'sphere', tier=5, seed=309), 'engine_titan': _e(R_GOLD, '#fff0b0', 'coil', 2, 5, seed=310),
    'engine_mavi': _e(R_BLUE, '#a8d8ff', 'smooth', tier=3, seed=311), 'engine_orun': _e(R_TEAL, '#7fffd8', 'crystal', tier=4, seed=312),
    'engine_kul': _e(R_ASH, '#ff8ac0', 'cowl', tier=4, seed=313), 'skip_drive': _e(R_GOLD, '#fff0b0', 'ring', tier=5, unique=True, seed=314),
    'solar_sail': _e(R_GOLD, '#fff8d0', 'ion', 1, 3, True, 315), 'drift_engine': _e(R_CYAN, '#a0ffe8', 'smooth', tier=4, unique=True, seed=316),
    'comet_drive': _e(R_WHITE, '#d8f0ff', 'petal', tier=5, unique=True, seed=317), 'corsair_engine': _e(R_RED, '#ff7a5a', 'petal', tier=5, unique=True, seed=318),
    'engine_orgu': _e(('#e0e0da', '#a8a8a2', '#ffffff'), '#ff6a58', 'ring', tier=3, seed=401),
    # rol modülleri
    'drill_heavy': _m(R_VIOLET, 'drill', 3, seed=401), 'prospector': _m(R_VIOLET, 'prospect', 2, seed=402), 'refinery': _m(R_ORANGE, 'refinery', 3, seed=403),
    'ore_hold': _m(R_ORANGE, 'ore', 2, seed=404), 'archaeology_kit': _m(R_GOLD, 'archaeology', 2, seed=405), 'survey_scanner': _m(R_BLUE, 'survey', 2, seed=406),
    'probe_launcher': _m(R_CYAN, 'probe', 3, seed=407), 'xeno_decoder': _m(R_TEAL, 'xeno', 3, seed=408), 'analysis_lab': _m(R_CYAN, 'lab', 4, seed=409),
    'research_lab': _m(R_CYAN, 'lab', 1, seed=410), 'market_link': _m(R_GOLD, 'market', 2, seed=411), 'smuggler_hold': _m(R_ASH, 'smuggler', 3, seed=412),
    'repair_bay': _m(R_GREEN, 'repairbay', 3, seed=413), 'capacitor': _m(R_CYAN, 'capacitor', 2, seed=414), 'capacitor_large': _m(R_CYAN, 'capacitor', 3, seed=415),
    'fabricator': _m(R_ORANGE, 'fabricator', 3, seed=416), 'missile_magazine': _m(R_RED, 'magazine', 2, seed=417), 'quarters': _m(R_STEEL, 'quarters', 1, seed=418),
    'corridor': _m(R_STEEL, 'corridor', 1, seed=419), 'quarters_large': _m(R_STEEL, 'quarters', 3, seed=428), 'supply_bay': _m(R_GREEN, 'supply', 2, seed=420), 'radiator': _m(R_ORANGE, 'radiator', 1, seed=421),
    'radiator_large': _m(R_ORANGE, 'radiator', 3, seed=422), 'tractor_beam': _m(R_GOLD, 'tractor', 2, seed=423), 'rocket_pod': _m(R_RED, 'rocketpod', 1, seed=424),
    'dust_cloak': _m(R_ASH, 'cloak', 5, True, 425), 'phase_cloak': _m(R_VIOLET, 'cloak', 5, True, 426), 'living_hull': _m(R_GREEN, 'living', 5, True, 427),
    'cargo_bay_t3': _v(cargo, 3, R_BLUE), 'kor_cannon': _v(kor_cannon, 5, R_ORANGE, True, glow='#ff8a3a'),
    # kademe varyantları
    'mining_laser_t2': _v(mining_laser, 2, R_GREEN), 'mining_laser_t4': _v(mining_laser, 4, R_PINK),
    'cannon_t2': _v(cannon, 2, R_ORANGE), 'cannon_t3': _v(cannon, 3, R_BLUE), 'flak_t3': _v(flak, 3, R_BLUE),
    'laser_t2': _v(laser, 2, R_GREEN), 'laser_t3': _v(laser, 3, R_BLUE), 'laser_t4': _v(laser, 4, R_VIOLET),
    'missile_t3': _v(missile_rack, 3, R_BLUE), 'missile_t4': _v(missile_rack, 4, R_VIOLET), 'missile_t5': _v(missile_rack, 5, R_GOLD),
    'plasma_t4': _v(void_lance, 4, R_GREEN), 'pd_heavy': _v(point_defense, 3, R_BLUE),
    'turret_light_t3': _v(TL, 3, R_BLUE), 'turret_t4': _v(turret, 4, R_VIOLET), 'turret_plasma': _v(TH, 4, R_GREEN), 'turret_nova': _v(TH, 5, R_GOLD),
    'armor_nanite': _v(armor_reactive, 3, R_GREEN), 'armor_t5': _v(armor_reactive, 5, R_GOLD), 'armor_wide_t4': _v(A2, 4, R_VIOLET),
    'shield_t2': _v(shield, 2, R_GREEN), 'shield_t3': _v(shield, 3, R_BLUE), 'shield_t4': _v(shield, 4, R_VIOLET),
    'reactor_fusion': _v(RL, 4, R_CYAN), 'repair_beam_t4': _v(repair_beam, 4, R_VIOLET),
    # benzersizler
    'admiral_bridge': _v(bridge, 5, R_GOLD, True, glow='#9fd8ff'), 'ancient_core': _v(reactor, 5, R_GOLD, True), 'ark_reactor': _v(reactor, 4, R_CYAN, True),
    'chrono_reactor': _v(reactor, 5, R_VIOLET, True), 'titan_reactor': _v(RL, 5, R_ORANGE, True),
    'beacon_core': _v(SL, 4, R_GOLD, True), 'choir_array': _v(SL, 5, R_TEAL, True), 'whisper_array': _v(SL, 5, R_ASH, True, glow='#ff9ad0'),
    'siren_beacon': _v(ecm, 4, R_PINK, True), 'comet_armor': _v(A1, 5, R_WHITE, True), 'titan_plate': _v(A2, 5, R_ORANGE, True),
    'phoenix_plating': _v(armor_reactive, 5, R_ORANGE, True), 'vault_plating': _v(armor_reactive, 5, R_STEEL, True),
    'eater_shield': _v(shield, 5, R_PINK, True), 'mirror_shield': _v(shield, 5, R_WHITE, True), 'tide_shield': _v(shield, 5, R_BLUE, True),
    'shield_projector': _v(shield, 5, R_GOLD, True),
    'frost_lance': _v(cannon, 4, R_CYAN, True), 'graviton_cannon': _v(cannon, 5, R_VIOLET, True), 'warlord_cannon': _v(cannon, 5, R_RED, True),
    'hoard_cannon': _v(turret, 5, R_GOLD, True), 'reef_turret': _v(turret, 4, R_TEAL, True), 'storm_turret': _v(turret, 5, R_BLUE, True),
    'leviathan_maw': _v(void_lance, 5, R_RED, True), 'warden_lance': _v(void_lance, 5, R_GOLD, True),
    'pulsar_lance': _v(laser, 5, R_CYAN, True), 'nanite_beam': _v(repair_beam, 5, R_GREEN, True),
    'mavi_beam': _v(laser, 3, R_BLUE), 'orun_chime': _v(void_lance, 4, R_TEAL), 'kul_dust': _v(flak, 4, R_ASH, glow='#ff8ac0'),
    'orgu_pulse': _v(cannon, 2, R_WHITE, glow='#ff6a58'), 'orgu_lance': _v(turret, 4, R_WHITE, glow='#ff6a58'),
    'hive_hangar': _v(hangar, 5, R_ORANGE, True), 'swarm_bay': _v(hangar, 5, R_TEAL, True),
}
