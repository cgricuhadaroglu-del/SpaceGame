"""Gezegen dokuları (Blender düğümleriyle prosedürel, equirect bake).
Kullanım: python planetlib.py <çıktı_klasörü> [tür[_v] ...]   ortam: W=2048 SMP=8
Her varyant için: planet_<tür>_<v>.jpg (albedo, sRGB), planet_<tür>_<v>_n.png (R,G = teğet normal, B = su/parlama maskesi),
planet_<tür>_<v>_emit.jpg (gece ışığı / lav), küre koordinatından örneklenir: dikiş ve kutup sıkışması yok.
u = boylam (atan(x,z)), v = enlem (üst satır kuzey, eksen +Y)."""
import bpy, sys, os, math, time, random
import numpy as np

NT = None


class N:
    """Bir düğüm çıkışı (float ya da vektör/renk) + işleç aşırı yükleme."""
    def __init__(s, sock, vec=False):
        s.s = sock; s.vec = vec

    def _b(s, op, o, rev=False):
        if isinstance(o, str): o = hexc(o)
        a, b = (o, s) if rev else (s, o)
        if s.vec or (isinstance(o, N) and o.vec) or isinstance(o, tuple):
            if op == 'MULTIPLY' and not (isinstance(o, N) and o.vec) and not isinstance(o, tuple):
                return vm('SCALE', s, sc=o)
            if op == 'DIVIDE' and not rev and not (isinstance(o, N) and o.vec) and not isinstance(o, tuple):
                return vm('SCALE', s, sc=f('DIVIDE', 1.0, o) if isinstance(o, N) else 1.0 / o)
            if not rev and isinstance(o, (int, float)): o = (o, o, o); b = o
            if rev and isinstance(o, (int, float)): a = (o, o, o)
            return vm(op, a, b)
        return f(op, a, b)

    def __add__(s, o): return s._b('ADD', o)
    def __radd__(s, o): return s._b('ADD', o, True)
    def __sub__(s, o): return s._b('SUBTRACT', o)
    def __rsub__(s, o): return s._b('SUBTRACT', o, True)
    def __mul__(s, o): return s._b('MULTIPLY', o)
    def __rmul__(s, o): return s._b('MULTIPLY', o, True) if not s.vec else s._b('MULTIPLY', o)
    def __truediv__(s, o): return s._b('DIVIDE', o)
    def __rtruediv__(s, o): return s._b('DIVIDE', o, True)
    def __neg__(s): return s * -1.0
    def __pow__(s, o): return f('POWER', s, o)


def _set(node, i, x):
    if x is None: return
    if isinstance(x, N): NT.links.new(x.s, node.inputs[i])
    else:
        dv = node.inputs[i].default_value
        if isinstance(x, (int, float)):
            try: node.inputs[i].default_value = float(x)
            except TypeError: node.inputs[i].default_value = (x, x, x) if len(dv) == 3 else (x, x, x, 1)
        else:
            node.inputs[i].default_value = tuple(x) if len(dv) == len(x) else tuple(x) + (1,)


def f(op, a, b=None, c=None, clamp=False):
    n = NT.nodes.new('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
    _set(n, 0, a); _set(n, 1, b); _set(n, 2, c)
    return N(n.outputs[0])


def vm(op, a, b=None, sc=None):
    n = NT.nodes.new('ShaderNodeVectorMath'); n.operation = op
    _set(n, 0, a); _set(n, 1, b)
    if sc is not None: _set(n, 3, sc)
    if op in ('LENGTH', 'DOT_PRODUCT', 'DISTANCE'): return N(n.outputs[1])
    return N(n.outputs[0], True)


def xyz(x, y, z):
    n = NT.nodes.new('ShaderNodeCombineXYZ'); _set(n, 0, x); _set(n, 1, y); _set(n, 2, z)
    return N(n.outputs[0], True)


def sep(v):
    n = NT.nodes.new('ShaderNodeSeparateXYZ'); _set(n, 0, v)
    return N(n.outputs[0]), N(n.outputs[1]), N(n.outputs[2])


def noise(p, scale, detail=2.0, rough=0.5, lac=2.0, dist=0.0, w=0.0, kind='FBM'):
    n = NT.nodes.new('ShaderNodeTexNoise'); n.noise_dimensions = '4D'; n.noise_type = kind
    _set(n, 'Vector', p); _set(n, 'W', w); _set(n, 'Scale', scale); _set(n, 'Detail', detail)
    _set(n, 'Roughness', rough); _set(n, 'Lacunarity', lac); _set(n, 'Distortion', dist)
    return N(n.outputs[0]), N(n.outputs[1], True)


def vor(p, scale, rnd=1.0, feature='F1', smooth=None):
    n = NT.nodes.new('ShaderNodeTexVoronoi'); n.voronoi_dimensions = '3D'; n.feature = feature
    _set(n, 'Vector', p); _set(n, 'Scale', scale); _set(n, 'Randomness', rnd)
    if smooth is not None: _set(n, 'Smoothness', smooth)
    if feature == 'DISTANCE_TO_EDGE': return N(n.outputs[0])
    return N(n.outputs['Distance']), N(n.outputs['Color'], True), N(n.outputs['Position'], True)


def ss(a, b, x):
    n = NT.nodes.new('ShaderNodeMapRange'); n.interpolation_type = 'SMOOTHSTEP'
    _set(n, 0, x); _set(n, 1, a); _set(n, 2, b); _set(n, 3, 0.0); _set(n, 4, 1.0)
    return N(n.outputs[0])


def lin(a, b, x):
    n = NT.nodes.new('ShaderNodeMapRange'); n.interpolation_type = 'LINEAR'; n.clamp = True
    _set(n, 0, x); _set(n, 1, a); _set(n, 2, b); _set(n, 3, 0.0); _set(n, 4, 1.0)
    return N(n.outputs[0])


def hexc(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def C(h): return hexc(h) if isinstance(h, str) else tuple(h)


def ramp(x, stops, interp='LINEAR'):
    n = NT.nodes.new('ShaderNodeValToRGB'); cr = n.color_ramp; cr.interpolation = interp
    _set(n, 0, x)
    while len(cr.elements) < len(stops): cr.elements.new(0.5)
    for e, (pos, col) in zip(cr.elements, sorted(stops, key=lambda t: t[0])):
        e.position = pos; e.color = C(col) + (1,)
    return N(n.outputs[0], True)


def mix(a, b, t):
    n = NT.nodes.new('ShaderNodeMix'); n.data_type = 'RGBA'; n.clamp_factor = True
    _set(n, 0, t); _set(n, 6, C(a) if isinstance(a, (str, tuple)) else a); _set(n, 7, C(b) if isinstance(b, (str, tuple)) else b)
    return N(n.outputs[2], True)


def rot(p, axis, angle):
    n = NT.nodes.new('ShaderNodeVectorRotate'); n.rotation_type = 'AXIS_ANGLE'
    _set(n, 'Vector', p); _set(n, 'Center', (0, 0, 0)); _set(n, 'Axis', axis); _set(n, 'Angle', angle)
    return N(n.outputs[0], True)


def clamp01(x): return f('MINIMUM', f('MAXIMUM', x, 0.0), 1.0)
def absf(x): return f('ABSOLUTE', x)
def ridge(x): return absf(x - 0.5) * 2.0          # 0 = çizgi üstünde
def warp(p, fr, amt, w=0.0): return p + (noise(p, fr, 2.0, 0.5, w=w)[1] - 0.5) * amt
def unit(rng):
    while True:
        v = np.array([rng.uniform(-1, 1) for _ in range(3)]); l = np.linalg.norm(v)
        if 0.1 < l < 1: return tuple(v / l)
def sph(lat, lon): return (math.cos(lat) * math.sin(lon), math.sin(lat), math.cos(lat) * math.cos(lon))


def craters(p, scale, w, rmin=0.14, rmax=0.4, density=1.0):
    """Voronoi hücresi başına bir krater. Döner: yükseklik, ejekta parlaklığı, x (yarıçapa oranlı uzaklık), tazelik, merkez."""
    d, col, pos = vor(p + (w * 1.37, w * 0.61, -w * 0.83), scale, 1.0)
    cr, cg, cb = sep(col)
    r = rmin + (rmax - rmin) * cr * cr
    x = d / r
    bowl = f('MAXIMUM', 1.0 - x * x, 0.0) * -0.55
    rim = f('EXPONENT', ((x - 1.0) / 0.17) ** 2.0 * -1.0) * 0.4
    peak = f('EXPONENT', (x / 0.14) ** 2.0 * -1.0) * 0.22 * ss(0.3, 0.38, r)      # büyüklerde merkez tepesi
    on = ss(density + 0.001, density - 0.001, cb) if density < 1.0 else 1.0
    h = (bowl + rim + peak) * r * on / scale
    ej = ss(2.6, 1.0, x) * ss(0.85, 1.05, x) * on
    return h, ej, x, cg * on, pos


# ---------------- gezegen türleri: her biri (albedo, yükseklik, emit, maske) döner ----------------

def rock(p, rng, v):
    w = rng.uniform(0, 50)
    pw = warp(p, 1.6, 0.35, w)
    m, _ = noise(pw, 1.25, 6.0, 0.55, w=w)
    # dev havzalar: yuvarlak deniz sınırı
    basin = 0.0
    for k in range(4 if v != 1 else 2):
        c = unit(rng); R = rng.uniform(0.28, 0.5)
        b1 = ss(R, R * 0.72, vm('DISTANCE', pw, c))
        basin = b1 if k == 0 else f('MAXIMUM', basin, b1)
    mare = clamp01(ss(0.47, 0.42, m) * 0.9 + basin * ss(0.62, 0.5, m))
    if v == 1: mare = mare * 0.35                       # Merkür tipi: deniz az, her yer krater
    tone, _ = noise(p, 3.2, 4.0, 0.6, w=w + 3)
    hi = mix('#8f8a82', '#b9b3a6', ss(0.3, 0.7, tone)) if v != 2 else mix('#8a6f5c', '#b79a80', ss(0.3, 0.7, tone))
    hi = mix(hi, '#a39a8c' if v != 1 else '#9a8f86', 0.3)
    lo = mix('#3a3a40', '#4b4744', ss(0.3, 0.7, noise(p, 5.0, 3.0, w=w + 9)[0])) if v != 2 else mix('#40302a', '#57433a', tone)
    col = mix(hi, lo, mare)
    reg, _ = noise(p, 26.0, 4.0, 0.65, w=w)
    col = col * (0.84 + 0.32 * reg)
    wr = ss(0.04, 0.0, ridge(noise(pw, 3.6, 3.0, w=w + 60)[0])) * mare           # deniz kırışık sırtları
    h = m * 0.05 * (1.0 - mare) + wr * 0.004
    bright = 0.0; dark = 0.0
    for i, (sc, dens, amp) in enumerate([(2.3, 0.55, 1.0), (4.6, 0.8, 1.0), (9.5, 0.95, 0.9), (19.0, 1.0, 0.8), (38.0, 1.0, 0.7), (76.0, 1.0, 0.55)]):
        ch, ej, x, fresh, pos = craters(p, sc, w + i * 7.3, density=dens)
        young = 1.0 - mare * (0.55 if i > 1 else 0.2)                              # genç denizlerde krater seyrek
        h = h + ch * amp * young
        bright = bright + ej * ss(0.55, 0.95, fresh) * (0.5 if i < 3 else 0.25) * young
        dark = dark + ss(1.0, 0.6, x) * ss(0.5, 0.2, fresh) * 0.12 * young
        if i in (0, 1):                                                            # ışınlı genç kraterler
            dirn = vm('NORMALIZE', p - pos)
            st = noise(dirn, 7.0, 1.0, 0.7, w=w + i)[0]
            rays = ss(0.58, 0.8, st) * ss(11.0 if i == 0 else 8.0, 1.2, x) * ss(0.8, 0.97, fresh) * ss(0.9, 1.3, x)
            bright = bright + rays * 0.8
    col = col * (1.0 - clamp01(dark)) + mix(hi, '#e8e4dc', 0.6) * clamp01(bright) * 0.45
    return col, h, None, None


def desert(p, rng, v):
    w = rng.uniform(0, 50)
    pw = warp(p, 1.4, 0.5, w)
    m, _ = noise(pw, 1.3, 7.0, 0.55, w=w)
    pal = [('#b4673a', '#8a4526', '#d9a070', '#3b2a26'), ('#c08a52', '#9a6234', '#e3c08e', '#4a3a30'), ('#a8503a', '#70301f', '#d39274', '#2e2226')][v]
    col = mix(pal[1], pal[0], ss(0.32, 0.62, m))
    dust = ss(0.52, 0.7, noise(pw, 2.2, 5.0, 0.6, w=w + 11)[0])
    col = mix(col, pal[2], dust * 0.65)                                         # açık toz bölgeleri
    prov = ss(0.5, 0.62, noise(warp(p, 2.0, 0.6, w + 5), 1.05, 5.0, 0.6, w=w + 33)[0])
    streak = noise(p * (1.0, 3.0, 1.0), 9.0, 3.0, 0.6, w=w)[0]                    # rüzgâr izleri (enlem boyunca)
    col = mix(col, pal[3], prov * (0.55 + 0.4 * streak))                        # koyu bazalt düzlükleri
    h = m * 0.06
    # kanyon sistemi: geniş, dallı çukur vadiler
    cmask = ss(0.5, 0.62, noise(p, 1.5, 2.0, w=w + 9)[0])
    cv = ridge(noise(warp(p, 3.0, 0.25, w + 2), 1.5, 5.0, 0.62, w=w + 50)[0])
    cany = ss(0.06, 0.012, cv) * cmask
    wall = ss(0.1, 0.06, cv) * ss(0.03, 0.06, cv) * cmask
    col = col * (1.0 - 0.45 * cany) + pal[2] * wall * 0.12
    h = h - cany * 0.035
    # kalkan volkanları
    vd, vc, _ = vor(p + (w, 0, 0), 2.2, 1.0)
    vcr, vcg, _ = sep(vc)
    volc = ss(0.3, 0.0, vd) * ss(0.72, 0.78, vcr)
    cald = ss(0.05, 0.03, vd) * ss(0.72, 0.78, vcr)
    h = h + volc * 0.06 - cald * 0.02
    col = mix(col, pal[1], volc * 0.35)
    bright = 0.0
    for i, (sc, dens, amp) in enumerate([(3.4, 0.35, 1.0), (7.0, 0.5, 0.9), (15.0, 0.6, 0.8), (31.0, 0.7, 0.7), (62.0, 0.7, 0.5)]):
        ch, ej, x, fresh, pos = craters(p, sc, w + i * 5.1, density=dens)
        h = h + ch * amp
        bright = bright + ej * ss(0.6, 0.95, fresh) * 0.22
        col = col * (1.0 - ss(1.0, 0.5, x) * 0.12 * ss(0.01, 0.2, fresh))
    col = col + pal[2] * clamp01(bright) * 0.3
    dune = f('SINE', vm('DOT_PRODUCT', p, (60.0, 140.0, 45.0)) + noise(p, 4.0, 3.0, w=w)[0] * 18.0)
    col = col * (1.0 + 0.045 * dune * (1.0 - prov))
    fine, _ = noise(p, 34.0, 4.0, 0.65, w=w)
    col = col * (0.86 + 0.28 * fine)
    _, y, _ = sep(p)
    capn = noise(p, 7.0, 4.0, 0.6, w=w)[0]
    cap = ss(0.86, 0.9, absf(y) + (capn - 0.5) * 0.1)
    trough = ss(0.5, 0.62, noise(rot(p, (0, 1, 0), absf(y) * 14.0), 5.0, 2.0, w=w)[0]) * ss(0.84, 0.92, absf(y))
    col = mix(col, '#e9e6e0', cap * (1.0 - 0.5 * trough))
    return col, h, None, None


def ice(p, rng, v):
    w = rng.uniform(0, 50)
    pw = warp(p, 1.5, 0.5, w)
    m, _ = noise(pw, 1.5, 6.0, 0.55, w=w)
    pal = [('#d9d4c4', '#a9b9c9', '#7f5a45', '#3d4f72'), ('#e6edf2', '#9fc0dc', '#5a7da8', '#2b4470'), ('#d8d0c8', '#b8a8a0', '#8a4a3a', '#48425a')][v]
    col = mix(pal[1], pal[0], ss(0.35, 0.62, m))
    chaos = ss(0.5, 0.62, noise(warp(p, 2.6, 0.5, w + 4), 1.7, 5.0, 0.62, w=w + 21)[0])        # kaos arazisi: kızıl-kahve benekli
    mott = noise(p, 16.0, 4.0, 0.7, w=w)[0]
    col = mix(col, pal[2], chaos * (0.35 + 0.5 * mott))
    h = m * 0.02 + chaos * mott * 0.008
    # linea: gezegeni saran yay biçimli çizgi ağları (üç ölçek), çift sırt
    lines = 0.0
    pl = warp(warp(p, 0.7, 0.22, w + 10), 2.5, 0.05, w + 11)                    # hafif bükülmüş: çizgiler tam düz değil, uzun yaylar
    for i in range(12):
        ax = unit(rng); off = rng.uniform(-0.75, 0.75); wd = rng.choice((0.004, 0.006, 0.006, 0.009, 0.014)); a = rng.uniform(0.45, 1.0)
        r = absf(vm('DOT_PRODUCT', pl, ax) - off)
        seg = ss(0.3, 0.5, noise(p, 1.3, 2.0, w=w + 17 * i)[0] + a * 0.25)     # çizgi boyunca kesintiler
        l = (ss(wd * 2.4, wd, r) - ss(wd * 0.7, 0.0, r) * 0.55) * seg
        lines = f('MAXIMUM', lines, l * a) if i else l * a
        h = h + (ss(wd * 2.4, wd, r) * 0.0035 - ss(wd * 0.7, 0.0, r) * 0.003) * seg * a
    for i, (sc, wd, a) in enumerate([(2.6, 0.007, 0.5), (5.5, 0.006, 0.4)]):
        n = noise(warp(p, 0.8, 0.5, w + 10 * i), sc, 1.5, 0.4, w=w + 40 + 13 * i)[0]
        lines = f('MAXIMUM', lines, ss(wd * 2.2, wd, ridge(n)) * a * chaos)
    col = mix(col, pal[2], clamp01(lines) * 0.8)
    deep = ss(0.01, 0.0, ridge(noise(warp(p, 1.2, 0.6, w + 7), 2.3, 3.0, 0.5, w=w + 80)[0]))
    col = mix(col, pal[3], deep * 0.7)
    h = h - deep * 0.006
    for i, (sc, dens) in enumerate([(4.0, 0.12), (11.0, 0.2), (30.0, 0.3)]):
        ch, ej, x, fresh, pos = craters(p, sc, w + i * 3.3, density=dens)
        h = h + ch * 0.6
        col = col + (1.0, 1.0, 1.0) * ej * 0.1
    _, y, _ = sep(p)
    col = mix(col, '#f1f5f8', ss(0.7, 0.95, absf(y) + (mott - 0.5) * 0.15) * 0.6)
    col = col * (0.9 + 0.2 * noise(p, 40.0, 3.0, 0.6, w=w)[0])
    return col, h, None, 1.0 - chaos * 0.7          # maske: parlak buz (parlama)


def lava(p, rng, v):
    w = rng.uniform(0, 50)
    pw = warp(p, 1.8, 0.45, w)
    m, _ = noise(pw, 1.6, 6.0, 0.55, w=w)
    e1 = vor(warp(warp(pw, 4.0, 0.22, w + 1), 11.0, 0.07, w) + (w, 0, 0), 2.6, 1.0, 'DISTANCE_TO_EDGE')
    e2 = vor(warp(warp(p, 5.0, 0.2, w), 17.0, 0.05, w) + (0, w, 0), 7.5, 1.0, 'DISTANCE_TO_EDGE')
    crn = noise(p, 9.0, 3.0, 0.6, w=w)[0]
    basin = ss(0.44, 0.36, noise(warp(p, 1.0, 0.4, w + 2), 1.15, 4.0, 0.5, w=w + 9)[0])
    flow = noise(warp(p, 4.0, 0.3, w + 5), 6.5, 4.0, 0.6, w=w + 15)[0]
    floes = ss(0.5, 0.58, flow)
    act = ss(0.38, 0.62, noise(p, 1.8, 3.0, 0.55, w=w + 44)[0])                  # etkin bölgeler: çatlakların yalnız bir kısmı kızgın
    crack1 = ss(0.012 + 0.07 * crn * crn, 0.0, e1) * (0.25 + 0.75 * act)
    crack2 = ss(0.03, 0.0, e2) * ss(0.4, 0.62, m) * act
    crust = mix('#161210', '#3a2e2a', ss(0.25, 0.75, m))
    if v == 1:                                                                    # Io tipi: kükürt sarısı/turuncu birikintiler
        sul = ss(0.48, 0.6, noise(pw, 2.4, 5.0, 0.6, w=w + 70)[0])
        crust = mix(crust, mix('#b89a3a', '#c8662a', ss(0.3, 0.7, crn)), sul * 0.8)
    if v == 2: crust = mix(crust, '#2a2630', 0.5)
    plate = noise(p, 22.0, 4.0, 0.65, w=w)[0]
    crust = crust * (0.7 + 0.6 * plate)
    sea = basin * (1.0 - floes)
    col = crust * (1.0 - 0.5 * sea) * (1.0 - 0.6 * clamp01(crack1 + crack2 * 0.6))
    heat = clamp01(crack1 * (1.0 - basin) + crack2 * 0.55 * (1.0 - basin) + sea * (0.55 + 0.5 * ss(0.2, 0.5, flow)) + basin * floes * ss(0.06, 0.0, vor(p, 30.0, 1.0, 'DISTANCE_TO_EDGE')) * 0.5)
    hot = ramp(heat, [(0.0, (0, 0, 0)), (0.25, (0.5, 0.03, 0.0)), (0.55, (1.0, 0.22, 0.02)), (0.85, (1.0, 0.6, 0.12)), (1.0, (1.0, 0.92, 0.6))])
    # volkan: koni + kor krater
    vd, vc, _ = vor(p + (0, 0, w), 2.6, 1.0)
    vcr, _, _ = sep(vc)
    on = ss(0.6, 0.66, vcr)
    volc = ss(0.22, 0.0, vd) * on
    cald = ss(0.035, 0.02, vd) * on
    col = col * (1.0 - cald * 0.6)
    hot = hot + (1.0, 0.5, 0.1) * cald
    h = m * 0.03 + (plate - 0.5) * 0.004 - clamp01(crack1) * 0.01 - sea * 0.012 + volc * 0.04 - cald * 0.015
    return col, h, hot, None


def ocean(p, rng, v):
    w = rng.uniform(0, 50)
    pw = warp(warp(p, 0.9, 0.55, w), 2.4, 0.22, w + 3)
    hgt, _ = noise(pw, [1.25, 1.9, 0.95][v], 9.0, 0.58, w=w)
    sea = [0.52, 0.56, 0.47][v]                                                    # 0 dünya benzeri, 1 takımada, 2 süper kıta
    land = ss(sea, sea + 0.006, hgt)
    e = clamp01((hgt - sea) / 0.2)
    _, y, _ = sep(p)
    latn = absf(y) + (noise(p, 3.0, 3.0, w=w + 8)[0] - 0.5) * 0.12
    moist, _ = noise(warp(p, 1.5, 0.4, w + 6), 2.2, 5.0, 0.6, w=w + 40)
    mtn = noise(pw, 7.0, 6.0, 0.6, w=w + 5, kind='RIDGED_MULTIFRACTAL')[0]
    mt = clamp01(mtn * 0.55) * ss(0.12, 0.5, e) + ss(0.55, 0.95, e) * 0.4          # sıradağ kuşakları
    # iklim: ekvator yağmur ormanı, subtropik çöl, ılıman orman/bozkır, kuzey ormanı, tundra, buz
    trop = mix('#1f3a14', '#0f2a10', ss(0.4, 0.65, moist))
    arid = mix('#b89466', '#8f6a44', ss(0.3, 0.7, noise(p, 5.0, 4.0, w=w)[0]))
    temp = mix('#5a6a2e', '#274a1c', ss(0.38, 0.62, moist))
    boreal = '#1c3320'; tundra = '#5f5a44'
    lc = mix(trop, mix('#6b6a30', arid, ss(0.52, 0.36, moist)), ss(0.1, 0.3, latn) * ss(0.6, 0.38, moist))
    lc = mix(lc, temp, ss(0.38, 0.5, latn))
    lc = mix(lc, boreal, ss(0.58, 0.68, latn))
    lc = mix(lc, tundra, ss(0.72, 0.8, latn))
    lc = mix(lc, '#6e6258', ss(0.3, 0.6, mt))                                     # dağ kayası
    lc = mix(lc, '#eef2f6', ss(0.62, 0.8, mt + latn * 0.5))                       # kar
    riv = ss(0.012, 0.0, ridge(noise(warp(p, 4.0, 0.2, w), 4.5, 3.0, 0.5, w=w + 90)[0])) * ss(0.02, 0.1, e) * ss(0.5, 0.2, mt)
    lc = mix(lc, temp * 0.8, riv * 0.5)
    lc = lc * (0.82 + 0.36 * noise(p, 30.0, 4.0, 0.65, w=w)[0])
    depth = ss(sea, sea - 0.1, hgt)
    wc = mix('#0d5a6e', '#04112e', depth ** 0.5)
    wc = mix(wc, '#1b8a8a', ss(sea - 0.012, sea, hgt) * 0.55)                     # kıyı sığlığı / resif
    wc = wc * (0.9 + 0.2 * noise(warp(p, 3.0, 0.3, w), 6.0, 3.0, w=w + 2)[0])       # akıntı tonları
    col = mix(wc, lc, land)
    icen = noise(p, 12.0, 4.0, 0.65, w=w)[0]
    icecap = ss(0.84, 0.87, latn + (icen - 0.5) * 0.1 + e * 0.06 * land)
    pack = ss(0.76, 0.84, latn + (icen - 0.5) * 0.2) * (1.0 - land) * ss(0.45, 0.6, noise(p, 40.0, 3.0, 0.6, w=w)[0]) * 0.7
    col = mix(col, '#e9eff5', clamp01(icecap + pack))
    h = (e * 0.03 + mt * 0.035) * land + icecap * 0.004
    # şehir ışıkları: kıyı ve ova, çöl/buz/dağ dışında; kümeler + yol ağı izlenimi
    clus = ss(0.5, 0.72, noise(p, 7.0, 4.0, 0.6, w=w + 77)[0])
    dots = ss(0.55, 0.8, noise(p, 90.0, 2.0, 0.7, w=w)[0])
    web = ss(0.06, 0.0, vor(p, 26.0, 1.0, 'DISTANCE_TO_EDGE')) * 0.35
    coast = ss(0.08, 0.0, e) * 0.6
    city = clamp01((clus + coast) * (dots + web * clus)) * land * (1.0 - icecap) * ss(0.45, 0.15, mt) * ss(0.8, 0.6, latn) * (0.35 + 0.65 * ss(0.3, 0.5, moist))
    emit = mix((0, 0, 0), (1.0, 0.66, 0.3), city) if v != 1 else mix((0, 0, 0), (1.0, 0.66, 0.3), city * 0.5)
    water = (1.0 - land) * (1.0 - clamp01(icecap + pack))
    return col, h, emit, water


def gas(p, rng, v):
    w = rng.uniform(0, 50)
    pals = [  # Jüpiter benzeri, Satürn benzeri, Neptün benzeri
        [(0.0, '#4f3428'), (0.18, '#8a5638'), (0.3, '#dccbb0'), (0.42, '#b98a62'), (0.5, '#eee4d0'), (0.6, '#9a6240'), (0.72, '#e2d0b4'), (0.85, '#6e4634'), (1.0, '#d2bc9c')],
        [(0.0, '#7a5c38'), (0.2, '#c9a868'), (0.38, '#ecdcae'), (0.5, '#a8824c'), (0.65, '#e6d2a0'), (0.8, '#8f6e42'), (1.0, '#d9c490')],
        [(0.0, '#12296e'), (0.25, '#2456b0'), (0.45, '#4a8fe0'), (0.6, '#1c3f92'), (0.8, '#5aa0e8'), (1.0, '#2450a8')],
    ][v]
    stretch = (2.6, 7.0, 2.6)
    turb = noise(p * stretch, 1.0, 3.0, 0.55, w=w)[1] - 0.5
    _, y0, _ = sep(p)
    chaos = 0.07 + 0.16 * ss(0.5, 0.9, absf(y0))
    pw = p + turb * chaos
    pw = pw + (noise(pw, 9.0, 2.0, 0.5, w=w + 1)[1] - 0.5) * 0.035
    # girdap fırtınalar: koordinatı merkez ekseni etrafında büker (sarmal kollar)
    storms = []
    big = sph(math.radians(rng.uniform(-28, -16) * (1 if rng.random() < 0.6 else -1)), rng.uniform(0, 6.28))
    storms.append((big, [0.3, 0.16, 0.2][v], 5.5, 0))
    for k in range([7, 4, 5][v]):
        storms.append((sph(math.radians(rng.uniform(-65, 65)), rng.uniform(0, 6.28)), rng.uniform(0.06, 0.13), rng.uniform(3, 6) * rng.choice((-1, 1)), 1 + k % 2))
    for c, R, amt, _ in storms:
        d = vm('LENGTH', (pw - c) * (1.0, 1.8, 1.0))
        pw = rot(pw, c, ss(R * 1.25, 0.0, d) ** 2.0 * amt)
    _, y, _ = sep(pw)
    wav = noise(pw * stretch, 1.15, 3.0, 0.55, w=w + 5)[0] - 0.5
    yb = y + wav * [0.13, 0.05, 0.09][v] + (noise(pw * (6.0, 14.0, 6.0), 1.0, 3.0, 0.6, w=w + 8)[0] - 0.5) * [0.05, 0.015, 0.03][v]
    band = noise(xyz(0.0, yb, 0.0), [2.3, 3.2, 1.9][v], 2.6, 0.55, w=w + 20)[0]
    band = lin(0.36, 0.64, band)
    col = ramp(band, pals)
    b2 = noise(xyz(0.0, yb, 0.0), 26.0, 2.0, 0.5, w=w + 31)[0]
    col = col * (0.9 + 0.2 * b2)                                                 # ince ikincil şeritler
    fil = noise(pw * (5.0, 34.0, 5.0), 1.0, 4.0, 0.6, w=w + 2)[0]
    fil2 = noise(pw * (12.0, 110.0, 12.0), 1.0, 3.0, 0.6, w=w + 3)[0]
    edd = noise(pw, 15.0, 4.0, 0.65, w=w + 4)[0]                                 # eşyönlü girdap dokusu (kuşak içi)
    col = col * (0.6 + 0.6 * fil + 0.2 * fil2) * (0.8 + 0.4 * edd)
    if v == 0:
        fest = ss(0.6, 0.78, noise(pw * (3.0, 12.0, 3.0), 1.0, 3.0, w=w + 9)[0]) * ss(0.18, 0.05, absf(y - 0.12))
        col = mix(col, '#55607a', fest * 0.55)                                   # ekvator kuşağı kenarında mavi-gri festonlar
    acc = ['#b5482a', '#d9b070', '#16255e'][v]; lite = ['#f4eee0', '#f3e8c4', '#eef4ff'][v]
    for c, R, amt, kind in storms:
        d = vm('LENGTH', (p + turb * chaos * 0.4 - c) * (1.0, 1.8, 1.0)) / R
        sw = noise(pw * (9.0, 18.0, 9.0), 1.0, 3.0, 0.6, w=w + 6)[0]
        if kind == 0:
            core = mix(acc, mix(acc, lite, 0.35), ss(0.35, 0.7, sw))
            col = mix(col, lite, ss(1.3, 0.95, d) * ss(0.8, 0.95, d) * 0.7)     # açık yakalık
            col = mix(col, core * (1.0 - 0.25 * ss(0.5, 0.9, d)), ss(0.92, 0.8, d))
        elif kind == 1:
            col = mix(col, lite, ss(1.0, 0.7, d) * (0.6 + 0.4 * sw))             # beyaz oval
        else:
            col = mix(col, mix(acc, (0.1, 0.07, 0.06), 0.5), ss(1.0, 0.7, d) * 0.75)   # koyu mavna
    if v == 2:
        cir = ss(0.62, 0.8, noise(pw * (3.0, 22.0, 3.0), 1.0, 4.0, 0.6, w=w + 12)[0]) * ss(0.7, 0.2, absf(y))
        col = mix(col, '#f2f6ff', cir * 0.6)                                     # metan sirrus şeritleri
    # kutup: bantlar dağılır, siklon kümeleri
    pol = ss(0.72, 0.93, absf(y0))
    cd, cc, _ = vor(p, 7.0, 1.0)
    cyc = f('SINE', cd * 22.0 + noise(p, 14.0, 2.0, w=w)[0] * 5.0) * 0.5 + 0.5
    polc = mix(['#4a5670', '#8a8a6a', '#18306e'][v], ['#8f9ab0', '#c8c096', '#3a66b8'][v], cyc * ss(0.6, 0.1, cd) * 0.8 + edd * 0.3)
    col = mix(col, polc, pol * 0.85)
    h = (fil - 0.5) * 0.004 + (edd - 0.5) * 0.004 + (band - 0.5) * 0.004
    return col, h, None, None


def moon(p, rng, v):
    """Ay: v0 gri kraterli (Ay), v1 buzlu çizgili (Europa), v2 kükürtlü volkanik (Io)."""
    if v == 0: return rock(p, rng, 0)
    if v == 1: return ice(p, rng, 0)
    return lava(p, rng, 1)


TYPES = {'rock': rock, 'desert': desert, 'ice': ice, 'lava': lava, 'ocean': ocean, 'gas': gas}
HSCALE = {'rock': 1.0, 'desert': 0.9, 'ice': 1.2, 'lava': 1.0, 'ocean': 0.9, 'gas': 0.25}


# ---------------- bake ----------------

def setup(W):
    global NT
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'
    sc.cycles.samples = int(os.environ.get('SMP', 8)); sc.cycles.use_denoising = False
    sc.render.bake.margin = 0; sc.render.threads_mode = 'FIXED'; sc.render.threads = int(os.environ.get('THREADS', 3))
    bpy.ops.mesh.primitive_plane_add(size=2)
    ob = bpy.context.object
    m = bpy.data.materials.new('pl'); m.use_nodes = True; NT = m.node_tree; NT.nodes.clear()
    ob.data.materials.append(m)
    tc = NT.nodes.new('ShaderNodeTexCoord')
    u, v, _ = sep(N(tc.outputs['UV'], True))
    lon = (u - 0.5) * (2 * math.pi); lat = (v - 0.5) * math.pi
    cl = f('COSINE', lat)
    p = xyz(cl * f('SINE', lon), f('SINE', lat), cl * f('COSINE', lon))
    em = NT.nodes.new('ShaderNodeEmission'); out = NT.nodes.new('ShaderNodeOutputMaterial')
    NT.links.new(em.outputs[0], out.inputs['Surface'])
    img = bpy.data.images.new('bk', W, W // 2, float_buffer=True, alpha=False)
    img.colorspace_settings.name = 'Non-Color'
    tn = NT.nodes.new('ShaderNodeTexImage'); tn.image = img; NT.nodes.active = tn
    return ob, p, em, img


def bake(em, img, val):
    for l in list(em.inputs['Color'].links): NT.links.remove(l)
    if isinstance(val, N): NT.links.new(val.s, em.inputs['Color'])
    else:
        x = float(val); em.inputs['Color'].default_value = (x, x, x, 1)
    bpy.ops.object.bake(type='EMIT')
    a = np.empty(img.size[0] * img.size[1] * 4, np.float32); img.pixels.foreach_get(a)
    return a.reshape(img.size[1], img.size[0], 4)[::-1, :, :3].copy()


def srgb(x):
    x = np.clip(x, 0, 1)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - 0.055)


def normal_from_height(H, k):
    h, w = H.shape
    lat = (0.5 - (np.arange(h) + 0.5) / h) * math.pi
    dlon = (np.roll(H, -1, 1) - np.roll(H, 1, 1)) * (w / (4 * math.pi))
    Hp = np.pad(H, ((1, 1), (0, 0)), mode='edge')
    dlat = -(Hp[2:] - Hp[:-2]) * (h / (2 * math.pi))
    cl = np.maximum(np.cos(lat), 0.05)[:, None]
    nx = -k * dlon / cl; ny = -k * dlat
    fade = np.clip(np.cos(lat) / 0.12, 0, 1)[:, None]          # kutupta boylam türevi patlar: söndür
    nx *= fade; ny *= fade
    l = np.sqrt(nx * nx + ny * ny + 1)
    return nx / l, ny / l


def build(outdir, typ, v, W, prefix='planet'):
    from PIL import Image
    t0 = time.time()
    ob, p, em, img = setup(W)
    rng = random.Random(hash((typ, v)) % 100000 if False else sum(map(ord, typ)) * 131 + v * 977)
    fn = TYPES.get(typ, moon)
    col, h, emit, mask = fn(p, rng, v)
    A = bake(em, img, col)
    H = bake(em, img, h)[:, :, 0]
    M = bake(em, img, mask)[:, :, 0] if mask is not None else np.zeros_like(H)
    name = f'{prefix}_{typ}_{v}' if prefix == 'planet' else f'{prefix}_{v}'
    Image.fromarray((srgb(A) * 255 + 0.5).astype(np.uint8)).save(f'{outdir}/{name}.jpg', quality=92, subsampling=0)
    nx, ny = normal_from_height(H, 13.0 * HSCALE.get(typ, 1.0))
    nimg = np.stack([nx * 0.5 + 0.5, ny * 0.5 + 0.5, np.clip(M, 0, 1)], -1)
    ni = Image.fromarray((nimg * 255 + 0.5).astype(np.uint8)).resize((W // 2, W // 4), Image.LANCZOS)
    ni.save(f'{outdir}/{name}_n.png', optimize=True)
    if emit is not None:
        E = bake(em, img, emit)
        Image.fromarray((srgb(E) * 255 + 0.5).astype(np.uint8)).resize((W // 2, W // 4), Image.LANCZOS).save(f'{outdir}/{name}_emit.jpg', quality=88)
    np.save(f'/tmp/bl/pl/h/h_{name}.npy', H.astype(np.float16))
    print(f'{name}: {time.time() - t0:.0f} sn, {len(NT.nodes)} düğüm', flush=True)


if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    W = int(os.environ.get('W', 2048))
    want = sys.argv[2:] or [f'{t}_{v}' for t in TYPES for v in range(3)] + ['moon_0', 'moon_1', 'moon_2']
    for wn in want:
        t, _, v = wn.rpartition('_')
        if t == 'moon': build(out, 'moon', int(v), W // 2, prefix='moon')
        else: build(out, t, int(v), W)
