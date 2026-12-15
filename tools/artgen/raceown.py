# -*- coding: utf-8 -*-
"""v0.67: ortak kalan parçaların ırk başına KENDİ tasarımı.

raceparts.py bu dosyayı en sonda yükler. Buradaki çizimler ortak taban levhası + ortada simge düzenini kullanmaz:
her parça işlevini anlatan kendi siluetini taşır ve altı ırkta ayrı çizilir.
  1. bölüm: algılayıcılar (tarayıcı, yüzey tarayıcı, uzun menzil dizisi, karıştırıcı), radyatörler, Kehribar hangarı.
Renkler P[...] paletinden; algılayıcı ışığı SCAN, ısı HEAT tablosundan. Silahlar +x'e bakar, motorun ağzı solda.
"""
import sys, math, random
_G = sys.modules['__main__'] if hasattr(sys.modules.get('__main__'), 'PARTS') else __import__('gen')
globals().update({k_: v_ for k_, v_ in vars(_G).items() if not k_.startswith('__')})
import raceparts as _rp
globals().update({k_: v_ for k_, v_ in vars(_rp).items() if not k_.startswith('__')})

SCAN, SCAN_D = '#7ae0c8', '#5ad8b8'
VIO, VIO_D = '#c890ff', '#a060ff'
HEAT = {'kehribar': '#ffb060', 'mavi': '#ffd9a8', 'korsan': '#ff8a3a', 'orun': '#ffd27a'}


# ---------------------------------------------------------------- kısa kalem
def R(d, x, y, w, h, fill, rx=0, sw=1.6, **k): d.add(rect(x, y, w, h, fill, rx=rx, sw=sw, **k))
def O(d, x, y, r, fill, sw=1.6, **k): d.add(circ(x, y, r, fill, sw=sw, **k))
def G(d, points, fill, sw=1.8, **k): d.add(poly(points, fill, sw=sw, **k))
def L(d, x1, y1, x2, y2, col=INK, sw=1.5, op=1.0): d.add(line(x1, y1, x2, y2, col, sw, op))
def A(d, dd, fill='none', sw=1.6, stroke=INK, **k): d.add(path(dd, fill, sw=sw, stroke=stroke, **k))
def E(d, cx, cy, rx, ry, fill, sw=1.6, rot=0): d.add(_ell(cx, cy, rx, ry, fill, sw, rot))
def Gl(d, x, y, r, col, a=.7): d.emit.append(circ(x, y, r * .9, d.glow(col, round(a * .55, 3)), sw=0))   # hale kısık: ışık katmanı toplanarak biner, çizimi boğmasın
def Lit(d, s): d.add(s); d.emit.append(s)
def Tube(d, dd, col, w=1.6, lit=False):
    """Mürekkep kenarlı boru / kablo; lit ise ışık katmanına da yazılır."""
    d.add(path(dd, 'none', sw=w + 1.8, extra='stroke-linecap="round"'))
    s = path(dd, 'none', sw=w, stroke=col, extra='stroke-linecap="round"')
    d.add(s)
    if lit: d.emit.append(s)
def Bar(d, x1, y1, x2, y2, col, w=1.6, lit=False):
    d.add(line(x1, y1, x2, y2, INK, w + 1.8)); s = line(x1, y1, x2, y2, col, w); d.add(s)
    if lit: d.emit.append(s)
def Dot(d, x, y, r, col, a=.7):
    """Işıklı nokta: koyu yuva + renk + hale."""
    d.add(circ(x, y, r + .7, INK, sw=0)); s = circ(x, y, r, col, sw=0); d.add(s); d.emit.append(s); Gl(d, x, y, r * 3.2, col, a)
def _bz(p0, p1, p2, t):
    u = 1 - t
    return (u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0], u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1])
def _sg(st): return {'kul': P['weapon_l'], 'orgu': P['accent']}.get(st.key, SCAN)
def _glass(d, base='#3f7fd0', lt='#bfe0ff', dk='#1f3f76'): return d.cel(base, lt, dk, hi=.32, lo=.7)
def _WH(d): return d.cel(P['armor'], P['armor_l'], P['armor_d'])
def _tint(fn, ramp, tier, unique=True):
    """Algılayıcı ışığını (SCAN) başka renge çevirip kademe imzası ekler."""
    def g(st):
        d = fn(st)
        if st.key not in ('kul', 'orgu'): recolor(d, {SCAN: ramp[2], SCAN_D: ramp[0], VIO: ramp[2], VIO_D: ramp[0]})
        return tier_trim(d, tier, unique)
    return g


# ================================================================ TARAYICI 1×1
def own_scanner(st):
    """Kehribar döner tablada çanak; Mavi radom; Korsan eğri çanak + yagi; Orun duyarga yelpazesi; Kül yüzen göz; Sayıcılar faz dizisi."""
    d = Doc(C, C); k = st.key; g = _sg(st)
    if k == 'mavi':
        O(d, 16, 16, 13.2, _M(d), 2.2); O(d, 16, 16, 10.6, _WH(d), 1.8)
        for q in ('M6,13 Q16,17.5 26,13', 'M7.2,20.5 Q16,24 24.8,20.5', 'M16,5.6 Q11.5,16 16,26.4', 'M16,5.6 Q20.5,16 16,26.4'):
            A(d, q, sw=.9, stroke=P['metal'])
        A(d, 'M5.6,16.6 Q16,21 26.4,16.6', sw=2.2, stroke=st.p1)
        gloss(d, 9.5, 8.5, 5.5, 5.5)
        for a in (20, 140, 260):
            Dot(d, 16 + math.cos(math.radians(a)) * 12, 16 + math.sin(math.radians(a)) * 12, 1.1, g, .6)
    elif k == 'korsan':
        G(d, [(4, 7), (13, 3.5), (27, 5.5), (29, 17), (26, 28), (10, 29), (3, 22)], _M(d), 2.4)
        G(d, [(5, 16), (9, 10), (17, 10), (21, 15), (20, 23), (13, 26), (7, 23)], _ML(d), 1.9)
        G(d, [(11.5, 12), (17.5, 13), (17, 18.5), (11, 17.5)], P['weapon'], 1.1); rivets(d, [(12.6, 13.4), (16.2, 17)], r=.7)
        L(d, 13, 19, 9, 22.5, P['metal_d'], 1.2); Dot(d, 13.5, 19.5, 1.4, g)
        Bar(d, 19, 27.5, 27.5, 6, P['metal_l'], 1.3)
        for t, ln in ((.22, 5.2), (.46, 4.2), (.7, 3.2), (.92, 2.2)):
            x, y = 19 + 8.5 * t, 27.5 - 21.5 * t
            L(d, x - .93 * ln, y - .37 * ln, x + .93 * ln, y + .37 * ln, INK, 1.5)
        A(d, 'M6,7.5 Q11,12 5.5,15', sw=1, stroke=P['accent'])
        Dot(d, 27.5, 5.5, 1.2, P['ember'], .7)
    elif k == 'orun':
        d.add(poly([(6.5, 4), (16, 2.6), (25.5, 4), (20.5, 18), (11.5, 18)], P['weapon'], sw=0, extra='opacity="0.38"'))
        E(d, 16, 22, 10.5, 7.6, _M(d), 2.2)
        for dd, (tx, ty) in (('M11.5,19 C8,13 6,9 6.5,4.4', (6.5, 4)), ('M16,17.5 C15.4,11 16.6,7 16,3', (16, 2.8)), ('M20.5,19 C24,13 26,9 25.5,4.4', (25.5, 4))):
            Tube(d, dd, P['metal_ll'], 1.7); Dot(d, tx, ty, 1.5, g)
        E(d, 16, 22.6, 4.8, 3.3, _WP(d), 1.4); d.add(circ(14.8, 21.8, .9, '#ffffff', sw=0)); Gl(d, 16, 22.6, 7, P['weapon_l'], .45)
    elif k == 'kul':
        G(d, [(3.5, 27), (7, 10), (12.5, 4), (13.5, 23)], _M(d), 2.1); G(d, [(18.5, 23), (20, 3.5), (25.5, 9), (28.5, 27)], _ML(d), 2.1)
        G(d, [(7, 30), (16, 24.5), (25.5, 30), (16, 31)], _MD(d), 1.8)
        _pl(d, [(6, 24), (9, 18.5), (8, 13)], g, 1); _pl(d, [(26, 23), (23, 17), (24, 11.5)], g, 1)
        eye = [(16, 8.2), (20.6, 14.8), (16, 21.4), (11.4, 14.8)]
        G(d, eye, P['weapon'], 1.6); d.emit.append(poly(eye, g, sw=0, extra='opacity="0.85"')); L(d, 16, 10.6, 16, 19, INK, 1.5); Gl(d, 16, 14.8, 10, g, .7)
    elif k == 'orgu':
        R(d, 3, 3, 26, 26, P['metal'], sw=2.4); R(d, 5.2, 5.2, 21.6, 21.6, 'none', sw=.9, stroke=P['weapon_d'])
        for i in range(3):
            for j in range(3):
                hot = (i, j) == (2, 0)
                s = rect(7.4 + i * 6, 7.4 + j * 6, 5.2, 5.2, g if hot else P['weapon'], sw=.7); d.add(s)
                if hot: d.emit.append(s); Gl(d, 10 + i * 6, 10 + j * 6, 7, g, .7)
        d.emit.append(rect(15.6, 5.6, .9, 20.8, g, sw=0, extra='opacity="0.6"'))
    else:
        G(d, _ngon(16, 16, 13.8, 8, 22.5), _M(d), 2.4); O(d, 16, 16, 9.2, P['metal_d'], 1.4)
        stripes(d, '<rect x="7" y="24.4" width="18" height="3.4"/>', 7, 24.4, 18, 3.4, st.p1, INK, step=3)
        E(d, 14.6, 15.4, 10.6, 8, _ML(d), 2, rot=-38); E(d, 15.2, 14.8, 7.6, 5.4, _M(d), 1.1, rot=-38)
        for (x, y) in ((8.4, 10.6), (20.4, 21.4)): L(d, x, y, 21.6, 8.4, P['metal_d'], 1.1)
        L(d, 15, 15, 21.6, 8.4, INK, 1.7)
        R(d, 19.8, 6.6, 3.8, 3.8, g, rx=.6, sw=1); d.emit.append(rect(20.4, 7.2, 2.6, 2.6, '#e8fff8', sw=0)); Gl(d, 21.7, 8.5, 6.5, SCAN_D, .8)
        d.emit.append(path('M8.5,12.5 A9,9 0 0 1 16.5,7', 'none', sw=1.2, stroke=g, extra='opacity="0.6"'))
        rivets(d, [(5.6, 11.6), (5.6, 20.4), (26.4, 20.4)], r=.9)
    damage(d, 91, [(4, 4, C - 8, C - 8)], holes=0)
    return d


# ================================================================ YÜZEY TARAYICI 1×1
def own_survey(st):
    """Aşağı bakan göz: Kehribar siperlikli kamera, Mavi halkalı göz kapsülü, Korsan bantlı dürbün, Orun petek göz, Kül jeot, Sayıcılar nişangâh."""
    d = Doc(C, C); k = st.key; g = {'kul': P['weapon_l'], 'orgu': P['accent'], 'orun': P['window']}.get(k, '#7fb8ff')
    if k == 'mavi':
        A(d, 'M3.5,23 Q16,32 28.5,23', sw=3.4); A(d, 'M3.5,23 Q16,32 28.5,23', sw=1.6, stroke=P['metal_l'])
        E(d, 16, 15, 13, 9.4, _WH(d), 2.2); A(d, 'M4.5,12.5 Q16,7.5 27.5,12.5', sw=1.6, stroke=st.p1)
        O(d, 16, 15.6, 6.6, _M(d), 1.6); O(d, 16, 15.6, 4.6, _glass(d), 1.2); d.add(circ(14.6, 14.2, 1.1, '#ffffff', sw=0)); Gl(d, 16, 15.6, 8, g, .55)
        Dot(d, 6.5, 15.6, 1, g, .5); Dot(d, 25.5, 15.6, 1, g, .5)
    elif k == 'korsan':
        G(d, [(3, 13), (11, 9), (17, 27), (9, 30), (4, 25)], _M(d), 2.2)
        G(d, [(7.3, 26.7), (2.7, 21.3), (22.1, 3.6), (27.9, 10.4)], _ML(d), 2)
        for t in (.28, .58):
            x, y = 5 + 20 * t, 24 - 17 * t
            Bar(d, x - .65 * 4.6, y - .76 * 4.6, x + .65 * 4.6, y + .76 * 4.6, P['weapon'], 1.4)
        E(d, 25, 7, 5.2, 2.8, _glass(d, '#a85a20', '#ffd0a0', '#5a2a10'), 1.5, rot=49.6)
        L(d, 25, 7, 27, 5.6, INK, .8); L(d, 25, 7, 23.4, 7.6, INK, .8); L(d, 25, 7, 25.6, 9.2, INK, .8); Gl(d, 25, 7, 6, P['window'], .6)
        A(d, 'M9,29 Q14,31 20,24', sw=1, stroke=P['accent']); rivets(d, [(6, 14.5), (13.5, 26)], r=.8)
    elif k == 'orun':
        E(d, 16, 16.5, 13.4, 11.6, _M(d), 2.2); E(d, 16, 16.5, 10.4, 8.8, P['panel'], 1.2)
        for (x, y, r) in [(16, 16.5, 3.5)] + [(16 + math.cos(math.radians(a)) * 6.6, 16.5 + math.sin(math.radians(a)) * 5.6, 2.7) for a in range(0, 360, 60)]:
            O(d, x, y, r, _glass(d, P['window_d'], P['window'], P['metal_d']), 1); d.add(circ(x - r * .3, y - r * .35, r * .28, '#ffffff', sw=0))
        Gl(d, 16, 16.5, 12, g, .45)
    elif k == 'kul':
        G(d, [(3, 10), (12, 3), (15, 8), (13, 16), (15, 24), (11, 29), (4, 24)], _M(d), 2.2)
        G(d, [(29, 9), (21, 3), (18, 8), (20, 16), (18, 25), (22, 29), (28, 23)], _ML(d), 2.2)
        core = [(15, 8), (18, 8), (20, 16), (18, 25), (15, 24), (13, 16)]
        G(d, core, P['weapon'], 1.2); d.emit.append(poly(core, g, sw=0, extra='opacity="0.8"'))
        for (x, y, x2, y2) in ((14.5, 12, 18.6, 13.5), (14, 17, 19, 19), (15, 21.5, 18.4, 22.6)): L(d, x, y, x2, y2, '#ffffff', .8, .7)
        Gl(d, 16.5, 16, 11, g, .7)
    elif k == 'orgu':
        R(d, 3, 3, 26, 26, P['metal'], sw=2.4)
        R(d, 7, 7, 18, 18, 'none', sw=1.5, stroke=P['weapon']); R(d, 11, 11, 10, 10, 'none', sw=1.2, stroke=P['weapon'])
        for (x1, y1, x2, y2) in ((16, 4.2, 16, 9), (16, 23, 16, 27.8), (4.2, 16, 9, 16), (23, 16, 27.8, 16)): L(d, x1, y1, x2, y2, P['weapon'], 1.2)
        Lit(d, rect(14, 14, 4, 4, g, sw=0)); Gl(d, 16, 16, 8, g, .8)
    else:
        G(d, [(22, 8.6), (30, 4.6), (30, 27.4), (22, 23.4)], _MD(d), 2)
        A(d, plate_d(3, 6, 21, 20, st, 5), _M(d), 2.4); R(d, 5.4, 7.6, 16.2, 2.6, st.p1, sw=.8)
        O(d, 13.5, 17, 7, P['metal_d'], 1.8); O(d, 13.5, 17, 5, _glass(d), 1.2); d.add(circ(12, 15.4, 1.2, '#ffffff', sw=0)); Gl(d, 13.5, 17, 8, g, .55)
        O(d, 26.2, 16, 2.3, _glass(d), 1); L(d, 23.4, 11, 28.8, 8.6, P['metal'], .9); L(d, 23.4, 21, 28.8, 23.4, P['metal'], .9)
        rivets(d, [(5.6, 23.6), (21.6, 23.6)], r=.8)
    damage(d, 406, [(4, 4, C - 8, C - 8)], holes=0)
    return tier_trim(d, 2)


# ================================================================ UZUN MENZİL DİZİSİ 2×1
def own_scanner_long(st):
    """Kehribar kafes kirişte iki çanak; Mavi girişim halkaları; Korsan üç ayrı anten; Orun tüy duyargalar; Kül dikili taşlar; Sayıcılar doğrusal dizi."""
    W = 2 * C; d = Doc(W, C); k = st.key; g = _sg(st)
    if k == 'mavi':
        R(d, 5, 14.4, 54, 3.2, _WH(d), rx=1.6, sw=1.6)
        for cx in (14.5, 49.5):
            d.add(circ(cx, 16, 10, 'none', sw=4.4)); d.add(circ(cx, 16, 10, 'none', sw=2.4, stroke=P['armor_l']))
            d.add(path(f'M{f(cx - 9.2)},{f(12.0)} A10,10 0 0 1 {f(cx + 9.2)},{f(12.0)}', 'none', sw=1, stroke='#ffffff', extra='opacity="0.7"'))
            Dot(d, cx, 6, 1.2, g); Dot(d, cx, 26, 1.2, g); O(d, cx, 16, 2.6, st.p1, 1.2)
        O(d, 32, 16, 7.4, _WH(d), 2); A(d, 'M24.8,17 Q32,20.6 39.2,17', sw=1.8, stroke=st.p1); gloss(d, 27.6, 10.8, 4, 4)
        Dot(d, 32, 13.6, 1.3, g)
    elif k == 'korsan':
        G(d, [(3, 13.6), (30, 13), (61, 14.2), (60.4, 18.6), (31, 19.4), (3.6, 18.4)], _M(d), 2.2)
        G(d, [(4, 16), (7.5, 7.5), (15, 5.5), (21.5, 10), (22, 21), (16, 27), (7.5, 25)], _ML(d), 2)
        G(d, [(9, 9), (14.5, 8), (15, 13), (9.5, 14)], P['weapon'], 1.1); L(d, 13, 16.5, 17.5, 11.5, INK, 1.5); Dot(d, 17.8, 11.2, 1.3, g)
        for i, x in enumerate((29, 33.5, 38, 42.5)):
            ln = 10.5 - i * 2.2; L(d, x, 16 - ln, x + 1, 16 + ln, INK, 1.7)
        d.add(circ(52.5, 16, 7.2, 'none', sw=3.8)); d.add(circ(52.5, 16, 7.2, 'none', sw=1.8, stroke=P['metal_ll']))
        L(d, 47.4, 10.9, 57.6, 21.1, INK, 1.2)
        A(d, 'M12,6 Q32,0.5 52,8.8', sw=1, stroke=P['accent']); A(d, 'M20,24 Q36,31 50,23', sw=1, stroke=P['weapon_l'])
        rivets(d, [(26, 16.2), (46, 16.4)], r=.9); Dot(d, 60, 16.4, 1.3, P['ember'])
    elif k == 'orun':
        for sgn in (-1, 1):
            p0, p1, p2 = (32 + sgn * 6, 16), (32 + sgn * 18, 17.5), (32 + sgn * 29, 8)
            for i in range(1, 9):
                t = i / 9.0; x, y = _bz(p0, p1, p2, t); ln = 7.2 * (1 - t * .55)
                for vy in (-1, 1):
                    L(d, x, y, x + sgn * ln * .45, y + vy * ln, INK, 2.2); L(d, x, y, x + sgn * ln * .45, y + vy * ln, P['weapon_l'] if i % 2 else P['metal_ll'], 1)
            Tube(d, f'M{f(p0[0])},{f(p0[1])} Q{f(p1[0])},{f(p1[1])} {f(p2[0])},{f(p2[1])}', P['metal_ll'], 1.8); Dot(d, p2[0], p2[1], 1.6, g)
        E(d, 32, 16.5, 8, 7.4, _M(d), 2.2); E(d, 32, 16.8, 4, 3.4, _WP(d), 1.3); d.add(circ(30.8, 15.8, .9, '#ffffff', sw=0)); Gl(d, 32, 16.8, 7, P['weapon_l'], .5)
    elif k == 'kul':
        for i, (x, h, w) in enumerate(((6, 13, 7), (15, 18, 8), (24, 23, 8.5), (40, 23, 8.5), (49, 18, 8), (58, 13, 7))):
            lean = (-1 if x < 32 else 1) * 1.5
            G(d, [(x - w / 2, 28), (x - w * .3 + lean, 28 - h * .8), (x + lean * 1.6, 28 - h), (x + w * .4 + lean, 28 - h * .7), (x + w / 2, 28)], (_ML(d), d.cel(P['metal_ll'], P['armor_l'], P['metal_l']))[i % 2], 1.9)
            _pl(d, [(x - 1, 26), (x + .6, 28 - h * .55), (x - .4 + lean, 28 - h * .82)], g, .9)
        _pl(d, [(4, 29.5), (15, 28.6), (24, 29.8), (32, 28.4), (40, 29.8), (49, 28.6), (60, 29.5)], g, 1.2)
        eye = [(32, 7), (36.4, 14.5), (32, 22), (27.6, 14.5)]
        G(d, eye, P['weapon'], 1.6); d.emit.append(poly(eye, g, sw=0, extra='opacity="0.85"')); L(d, 32, 9.6, 32, 19.4, INK, 1.5); Gl(d, 32, 14.5, 11, g, .7)
    elif k == 'orgu':
        R(d, 4.5, 6, 55, 20, P['metal'], sw=2.4); R(d, 1.6, 4, 3.6, 24, P['weapon'], sw=1.4); R(d, 58.8, 4, 3.6, 24, P['weapon'], sw=1.4)
        for i in range(8):
            for j in range(2):
                hot = i == 5
                s = rect(7.4 + i * 6.3, 9.2 + j * 7.4, 5, 5.6, g if hot else P['weapon'], sw=.7); d.add(s)
                if hot: d.emit.append(s)
        Gl(d, 41.4, 16, 11, g, .7); d.emit.append(rect(7, 15.5, 50, 1, g, sw=0, extra='opacity="0.5"'))
    else:
        for y in (12.4, 19.6): Bar(d, 6, y, 59, y, P['metal_l'], 1.3)
        for i in range(9):
            x = 22 + i * 4.2; L(d, x, 12.4 if i % 2 else 19.6, x + 4.2, 19.6 if i % 2 else 12.4, INK, 1.1)
        A(d, plate_d(26, 7.5, 13, 17, st, 4), _M(d), 2.1); R(d, 27.6, 9.2, 9.8, 2.6, st.p1, sw=.8); Dot(d, 32.5, 18.6, 1.5, g)
        E(d, 14, 16, 12, 9.6, _ML(d), 2.1, rot=-30); E(d, 14.6, 15.4, 8.8, 6.6, _M(d), 1.1, rot=-30)
        L(d, 7, 9.8, 21.4, 8.4, P['metal_d'], 1.1); L(d, 19, 23.6, 21.4, 8.4, P['metal_d'], 1.1); L(d, 14.4, 15.6, 21.4, 8.4, INK, 1.7)
        R(d, 19.8, 6.6, 3.6, 3.6, g, rx=.6, sw=1); Gl(d, 21.6, 8.4, 6.5, SCAN_D, .8)
        E(d, 49.5, 16, 7.6, 6, _ML(d), 1.9, rot=30); E(d, 49.2, 15.6, 5.2, 3.9, _M(d), 1, rot=30)
        L(d, 49.4, 15.8, 54, 21.6, INK, 1.5); Dot(d, 54.2, 21.8, 1.3, g)
        L(d, 59, 16, 62.6, 16, INK, 2.2); Dot(d, 61.6, 16, 1.1, '#e8fff8')
    damage(d, 117, [(4, 6, 56, 20)], holes=0)
    return d


# ================================================================ KARIŞTIRICI (ECM) 1×1
def own_ecm(st):
    """Kehribar çubuk antenli kutu; Mavi diyapazon; Korsan akü + tel yumağı; Orun şakayık; Kül çatlak taş + yıldırım; Sayıcılar parazit dama."""
    d = Doc(C, C); k = st.key; g = VIO if k not in ('kul', 'orgu') else _sg(st)
    if k == 'mavi':
        for x in (8.6, 20):
            R(d, x, 2.6, 3.4, 18, _WH(d), rx=1.7, sw=1.6)
        for y in (7, 11.5, 16):
            Lit(d, path(f'M12.4,{y} Q16,{y - 3.2} 19.6,{y}', 'none', sw=1.3, stroke=g))
        O(d, 16, 23, 7.6, _WH(d), 2); A(d, 'M8.8,24 Q16,27.6 23.2,24', sw=1.6, stroke=st.p1); Dot(d, 16, 21.6, 1.6, g); Gl(d, 16, 11, 9, VIO_D, .5)
    elif k == 'korsan':
        G(d, [(4.6, 15), (27, 14), (28, 28.6), (5.4, 29.4)], _M(d), 2.3); R(d, 7, 12, 3.6, 3.6, P['metal_ll'], sw=1); R(d, 21.4, 11.6, 3.6, 3.6, P['weapon'], sw=1)
        G(d, [(15, 19), (24, 18.4), (24.6, 25.6), (15.6, 26)], _ML(d), 1.2); rivets(d, [(16.6, 20.4), (23, 24.4)], r=.7)
        Tube(d, 'M8.8,12.6 C3,3 14,1.6 13,9.4 C12,2.6 22,2 20,9.4 C21,3.4 29.4,5.4 23.2,12.2', P['weapon_l'], 1.4)
        s = poly([(16, 3), (17.2, 6.2), (20.4, 7), (17.4, 8.4), (17.8, 11.6), (16, 9.2), (13.6, 11.2), (14.4, 8.2), (11.8, 6.6), (15, 6.2)], g, sw=.8); Lit(d, s); Gl(d, 16, 7.4, 8, VIO_D, .7)
        L(d, 8, 22, 12, 22, P['accent'], 1.2); L(d, 8, 25, 11, 25, P['accent'], 1.2)
    elif k == 'orun':
        for i, a in enumerate((-64, -34, 0, 34, 64)):
            ca, sa = math.sin(math.radians(a)), -math.cos(math.radians(a)); ln = 17 - abs(a) * .05
            x2, y2 = 16 + ca * ln, 23 + sa * ln; mx, my = 16 + ca * ln * .5 + sa * 3 * (1 if i % 2 else -1), 23 + sa * ln * .5 - ca * 3 * (1 if i % 2 else -1)
            Tube(d, f'M16,23 Q{f(mx)},{f(my)} {f(x2)},{f(y2)}', P['metal_ll'], 2); Dot(d, x2, y2, 1.5, g, .6)
        E(d, 16, 24.6, 10.6, 5.8, _M(d), 2.2); E(d, 16, 24.2, 4.6, 2.4, _WP(d), 1.2); Gl(d, 16, 12, 12, VIO_D, .35)
    elif k == 'kul':
        G(d, [(5, 8), (14, 3), (26, 6), (29, 18), (24, 28), (10, 29), (3, 20)], _M(d), 2.3)
        G(d, [(14, 3), (26, 6), (29, 18), (22, 14), (17, 8)], _ML(d), 1.2)
        for pts_ in ([(16, 16), (12, 12), (13.4, 9), (8, 6.6)], [(16, 16), (21, 13.6), (21.6, 10), (26.4, 8.6)], [(16, 16), (19.6, 20), (23, 20.6), (25, 26)], [(16, 16), (11.6, 19), (11, 23), (6.6, 25.6)]):
            _pl(d, pts_, INK, 2.8, emit=False); _pl(d, pts_, g, 1.3)
        G(d, [(16, 12.6), (19, 16), (16, 19.4), (13, 16)], '#ffffff', 1.1); Gl(d, 16, 16, 12, g, .7)
    elif k == 'orgu':
        R(d, 3, 3, 26, 26, P['metal'], sw=2.4); rnd = random.Random(121)
        for i in range(5):
            for j in range(5):
                v = rnd.random()
                if v < .42: continue
                hot = (i, j) in ((1, 3), (3, 1))
                s = rect(5.6 + i * 4.3, 5.6 + j * 4.3, 3.5, 3.5, g if hot else (P['weapon'] if v > .62 else P['weapon_d']), sw=0); d.add(s)
                if hot: d.emit.append(s); Gl(d, 7.3 + i * 4.3, 7.3 + j * 4.3, 6, g, .7)
    else:
        for x, h in ((7.4, 8.6), (14.7, 10.4), (22, 8.6)):
            R(d, x, 12 - h, 2.6, h, P['metal_d'], sw=1); Dot(d, x + 1.3, 12.4 - h, 1.2, g, .6)
        A(d, plate_d(3.5, 10.5, 25, 18.5, st, 5), _M(d), 2.4)
        stripes(d, '<rect x="6" y="24.2" width="20" height="3"/>', 6, 24.2, 20, 3, st.p1, INK, step=3)
        O(d, 16, 17.4, 5.4, P['metal_d'], 1.6)
        for a in range(0, 360, 60): L(d, 16 + math.cos(math.radians(a)) * 3, 17.4 + math.sin(math.radians(a)) * 3, 16 + math.cos(math.radians(a)) * 5, 17.4 + math.sin(math.radians(a)) * 5, P['metal_ll'], .9)
        Lit(d, circ(16, 17.4, 2.6, g, sw=1)); Gl(d, 16, 17.4, 9, VIO_D, .8)
        rivets(d, [(6, 13.4), (26, 13.4)], r=.8)
    damage(d, 121, [(4, 4, 24, 24)], holes=0)
    return d


# ================================================================ RADYATÖR 1×1 ve 2×1
def own_radiator(st, wc, tier):
    """Kehribar manifoldlu kanat yığını; Mavi kıvrımlı borulu kapsül; Korsan yamalı petek ızgara; Orun damarlı yaprak; Kül kor yarıklı taş; Sayıcılar kare iğne soğutucu."""
    W = wc * C; d = Doc(W, C); k = st.key; g = HEAT.get(k) or (P['ember'] if k == 'kul' else P['accent'])
    if k == 'mavi':
        R(d, 2.5, 5, W - 5, 22, _WH(d), rx=11, sw=2.2)
        R(d, 6, 8.4, W - 12, 15.2, 'none', rx=7.6, sw=.9, stroke=P['metal'])
        n = 5 * wc - 1; x0, x1 = 9.5, W - 9.5; st_ = (x1 - x0) / n
        dd = f'M{f(x0)},16'
        for i in range(n): dd += f' Q{f(x0 + st_ * (i + .5))},{f(16 + (5.6 if i % 2 else -5.6))} {f(x0 + st_ * (i + 1))},16'
        Tube(d, dd, g, 1.7, lit=True)
        O(d, 6.6, 16, 2.6, st.p1, 1.2); O(d, W - 6.6, 16, 2.6, st.p1, 1.2); Gl(d, W / 2, 16, 13 * wc, g, .35)
    elif k == 'korsan':
        G(d, [(2.6, 5), (W * .5, 3.4), (W - 3, 5.6), (W - 2.4, 27), (W * .46, 28.6), (3.4, 27.4)], _M(d), 2.3)
        x, y, w, h = 5.6, 7.4, W - 11.2, 17.6
        R(d, x, y, w, h, '#140f0d', sw=1.4)
        cid = d.clip(f'<rect x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(h)}"/>')
        mesh = ''.join(line(x + i * 4, y, x + i * 4 + h, y + h, P['metal_l'], 1) + line(x + i * 4, y, x + i * 4 - h, y + h, P['metal_l'], 1) for i in range(-1, int(w / 4) + 6))
        d.add(f'<g clip-path="url(#{cid})">{mesh}</g>')
        hx = x + w * .3; d.emit.append(f'<ellipse cx="{f(hx)}" cy="16" rx="{f(w * .34)}" ry="8" fill="{d.glow(g, .85)}"/>')
        d.emit.append(f'<ellipse cx="{f(hx)}" cy="16" rx="{f(w * .12)}" ry="3.4" fill="#ffe0b0" opacity="0.7"/>')
        px = x + w * .58
        G(d, [(px, 9.6), (px + 8.4, 8.6), (px + 9.4, 18.6), (px + .8, 19.6)], _ML(d), 1.4); rivets(d, [(px + 1.8, 11), (px + 7.4, 10.4), (px + 7.8, 17.2), (px + 2.2, 18)], r=.7)
        Tube(d, f'M{f(W - 6)},27 V29.6 H{f(W * .62)}', P['weapon'], 1.5); rivets(d, [(4.6, 6.8), (W - 5, 7.2)], r=.8)
    elif k == 'orun':
        A(d, f'M2.6,16 Q{f(W * .3)},-1 {f(W - 2.6)},16 Q{f(W * .3)},33 2.6,16 Z', _M(d), 2.2)
        d.add(path(f'M6,16 Q{f(W * .32)},5 {f(W - 7)},16 Q{f(W * .32)},27 6,16 Z', P['metal_d'], sw=0, extra='opacity="0.55"'))
        Tube(d, f'M3,16 H{f(W - 4)}', g, 1.5, lit=True)
        n = 4 * wc
        for i in range(n):
            t = (i + .7) / (n + .6); x = 4 + (W - 9) * t; hh = 10.5 * math.sin(math.pi * min(1, t * 1.25 + .12)) ** .8 * (1 - t * .25)
            for sg in (-1, 1):
                s = path(f'M{f(x)},16 Q{f(x + 2.4)},{f(16 + sg * hh * .5)} {f(x + 5.4)},{f(16 + sg * hh)}', 'none', sw=1, stroke=g); Lit(d, s)
        Gl(d, W * .42, 16, 12 * wc, g, .4)
    elif k == 'kul':
        G(d, [(6.6, 3), (W - 4.6, 3), (W - 2.4, 8), (W - 2.4, 25.4), (W - 7, 29), (4.4, 29), (2.4, 24.6), (2.4, 7.4)], _M(d), 2.3)
        G(d, [(W - 4.6, 3), (W - 2.4, 8), (W - 2.4, 25.4), (W - 6.4, 21), (W - 7.6, 8.6)], P['metal_d'], 1)
        rnd = random.Random(421 + wc)
        for y in (9.4, 16, 22.6):
            n = 4 * wc + 1; pts_ = [(5.4 + (W - 13) * i / n, y + rnd.uniform(-2.2, 2.2)) for i in range(n + 1)]
            _pl(d, pts_, INK, 3.6, emit=False); _pl(d, pts_, g, 1.7); _pl(d, pts_, '#ffe0e8', .6)
        Gl(d, W * .45, 16, 13 * wc, g, .5)
    elif k == 'orgu':
        R(d, 2.4, 2.4, W - 4.8, C - 4.8, P['metal'], sw=2.4); cols = 4 * wc
        for i in range(cols):
            heat = 1 - abs(i - (cols - 1) / 2.0) / ((cols - 1) / 2.0)
            for j in range(4):
                h2 = heat * (1.0 if j in (1, 2) else .6)
                col = g if h2 > .62 else ('#a8524c' if h2 > .3 else P['weapon'])
                s = rect(5 + i * (W - 10 - 4.6) / (cols - 1), 5 + j * 5.8, 4.6, 4.6, col, sw=.6); d.add(s)
                if h2 > .62: d.emit.append(s)
        Gl(d, W / 2, 16, 11 * wc, g, .6)
    else:
        n = 6 * wc; fw = (W - 9.0) / n
        R(d, 3, 9.4, W - 6, 19.8, '#1a1310', sw=1.6)
        for i in range(n):
            R(d, 4.6 + i * fw, 9.4, fw - 2.2, 19.8, _M(d), sw=1)
            if i: Lit(d, rect(4.6 + i * fw - 1.7, 11, 1.2, 15.4, g, sw=0, extra=f'opacity="{f(.95 - abs(i - n / 2.0) / n * .9)}"'))
        R(d, 2, 26.6, W - 4, 3, P['metal_d'], sw=1.3)
        R(d, 2, 3, W - 4, 6.4, _ML(d), rx=2, sw=2)
        stripes(d, f'<rect x="8" y="4.4" width="{f(W - 16.0)}" height="3.6"/>', 8, 4.4, W - 16, 3.6, st.p1, INK, step=3)
        R(d, 1.4, 2.2, 4.4, 8, P['metal_d'], sw=1.2); R(d, W - 5.8, 2.2, 4.4, 8, P['metal_d'], sw=1.2)
        Tube(d, f'M{f(W - 3.6)},10 V24', P['metal_ll'], 1.4); Gl(d, W / 2, 19, 12 * wc, g, .4)
    damage(d, 421 + wc, [(4, 4, W - 8, C - 8)], holes=0)
    return tier_trim(d, tier)


# ================================================================ HANGAR 2×2 (Kehribar)
def kb_hangar(st):
    """Kehribar uçuş güvertesi: iki yana açılmış şeritli sürgü kapak, hidrolik kollar, iniş çizgileri, raydaki dron, kumanda kulübesi."""
    W = 2 * C; d = Doc(W, W)
    A(d, plate_d(2, 2, W - 4, W - 4, st, 9), _M(d), 2.6)
    R(d, 9, 8, 46, 42, '#1d1917', rx=1, sw=2)
    for x in range(13, 51, 6): L(d, x, 29, x + 3, 29, '#e8d8a8', 1, .5)
    for (x, y, sx, sy) in ((14, 20, 1, 1), (50, 20, -1, 1), (14, 38, 1, -1), (50, 38, -1, -1)):
        A(d, f'M{x + sx * 4},{y} H{x} V{y + sy * 4}', sw=1.1, stroke='#e8d8a8', extra='opacity="0.6"')
    for y0, ys in ((8, 13.4), (41, 41)):
        R(d, 9, y0, 46, 9, _ML(d), sw=1.6)
        stripes(d, f'<rect x="9.8" y="{ys}" width="44.4" height="3.6"/>', 9.8, ys, 44.4, 3.6, st.p1, INK, step=4)
        for x in (20, 32, 44): L(d, x, y0 + (1 if y0 < 20 else 4.6), x, y0 + (4.6 if y0 < 20 else 8), P['metal'], 1)
    for x in (4.2, 56.8):
        R(d, x, 19, 3, 20, P['metal_d'], sw=1.2); R(d, x + .7, 23, 1.6, 12, P['metal_ll'], sw=.6)
    L(d, 15, 29, 49, 29, P['metal_l'], 1.4)
    G(d, [(19, 22.6), (27, 25), (27, 33), (19, 35.4), (21, 29)], _MD(d), 1.3)
    G(d, [(23, 24.6), (41, 29), (23, 33.4), (26.4, 29)], _ML(d), 1.5); R(d, 27.6, 28, 5, 2, st.p1, sw=.6)
    for x in (15, 25, 35, 45):
        for y in (19, 39): d.emit.append(circ(x, y, 1, '#ffd27a', sw=0)); d.add(circ(x, y, 1, '#ffd27a', sw=.5))
    Gl(d, 41.5, 29, 4, '#9fe8ff', .6)
    R(d, 6, 52.4, 21, 7.4, st.p2, rx=1, sw=1.5)
    for x in (8.6, 14.6, 20.6): Lit(d, rect(x, 54.4, 4, 3, '#9fe8ff', sw=.6))
    R(d, 40, 53.4, 17, 5, st.p1, sw=1.1); L(d, 43, 56, 54, 56, INK, 1.1)
    rivets(d, [(6, 6), (58, 6), (33, 56)], r=1.2)
    damage(d, 101, [(6, 6, W - 12, W - 12)], holes=1)
    return d


def _or_kb(name, fn):
    old = PARTS[name]
    return lambda st: fn(st) if st.key == 'kehribar' else old(st)

_hangar = _or_kb('hangar', kb_hangar)
PARTS.update({
    'scanner': own_scanner, 'survey_scanner': own_survey, 'scanner_long': own_scanner_long, 'ecm_suite': own_ecm,
    'beacon_core': _tint(own_scanner_long, R_GOLD, 4), 'choir_array': _tint(own_scanner_long, R_TEAL, 5), 'whisper_array': _tint(own_scanner_long, R_ASH, 5),
    'siren_beacon': _tint(own_ecm, R_PINK, 4),
    'radiator': lambda st: own_radiator(st, 1, 1), 'radiator_large': lambda st: own_radiator(st, 2, 3),
    'hangar': _hangar, 'hive_hangar': variant(_hangar, 5, R_ORANGE, unique=True), 'swarm_bay': variant(_hangar, 5, R_TEAL, unique=True),
})


# ================================================================ 2. BÖLÜM: HANGAR 2×2 (öteki beş ırk)
def _cs(a, r, cx=0.0, cy=0.0): return (cx + math.cos(math.radians(a)) * r, cy + math.sin(math.radians(a)) * r)

def mv_hangar(st):
    """Mavi: yuvarlak fırlatma kuyusu, halka ışıkları, beşikte kapsül dron."""
    W = 2 * C; d = Doc(W, W); c = 32; lg = '#9fe8ff'
    O(d, c, c, 29.5, _WH(d), 2.6); A(d, 'M5,41 Q32,56 59,41', sw=2.6, stroke=st.p1)
    O(d, c, c, 23.5, _M(d), 1.8); O(d, c, c, 19, '#121a24', 1.8)
    for a in range(0, 360, 45): Dot(d, *_cs(a + 22.5, 21.3, c, c), 1.1, lg, .5)
    A(d, 'M18,25 Q32,19 46,25', sw=1.3, stroke=P['metal_l']); A(d, 'M18,39 Q32,45 46,39', sw=1.3, stroke=P['metal_l'])
    for i, x in enumerate((43, 46.5, 50)):
        d.emit.append(path(f'M{x},28.5 L{x + 2.6},32 L{x},35.5', 'none', sw=1.1, stroke=lg, extra=f'opacity="{.9 - i * .25}"'))
    E(d, 30, 32, 10.5, 5.2, _WH(d), 1.6); E(d, 34, 32, 4.2, 2.7, _glass(d), 1); L(d, 21, 32, 26.5, 32, st.p1, 1.6)
    d.emit.append(_ell(19, 32, 2.2, 3.4, lg, 0, extra='opacity="0.9"')); Gl(d, 18, 32, 6, lg, .6)
    gloss(d, 9, 9, 11, 11)
    damage(d, 101, [(8, 8, W - 16, W - 16)], holes=1)
    return d

def ks_hangar(st):
    """Korsan: üstü açık hurda güverte, köşeden vinç kolu, zincir, variller, kaba ok dron."""
    W = 2 * C; d = Doc(W, W)
    G(d, [(3, 6), (24, 3), (60, 5), (61, 30), (58, 60), (30, 61), (4, 58), (2, 32)], _M(d), 2.6)
    G(d, [(8, 11), (55, 9), (56, 52), (10, 54)], '#17110e', 2)
    for y in (20, 31, 42): L(d, 9.4, y, 55, y - 1, P['metal'], 1, .7)
    d.add(_ell(38, 45, 8, 4, '#0a0705', 0, extra='opacity="0.7"'))
    G(d, [(26, 25.6), (32, 20.6), (31, 28)], P['metal_d'], 1); G(d, [(26, 36), (32, 41), (31, 34)], P['metal_d'], 1)
    G(d, [(15, 23.6), (39, 30.6), (16, 38), (22.6, 31)], _ML(d), 1.7); G(d, [(17.4, 27), (27.6, 30.6), (18.4, 34.6), (22, 31)], P['weapon'], 1)
    d.emit.append(circ(35.6, 30.6, 1, P['ember'], sw=0))
    Bar(d, 55, 8, 43, 21, P['metal_l'], 2.4); O(d, 55, 8.6, 3, P['metal_d'], 1.4)
    A(d, 'M43,21 V26.4 Q43,29.6 40.2,28.6', sw=1.5, stroke=P['metal_ll'])
    for i in range(6): d.add(circ(12.5 + i * 3.3, 48.6 - (i % 2) * .8, 1.4, 'none', sw=1, stroke=P['metal_ll']))
    O(d, 50, 45, 4.2, P['weapon'], 1.4); O(d, 50, 45, 1.7, P['weapon_d'], .8); O(d, 45, 49.4, 3.3, _ML(d), 1.2); O(d, 45, 49.4, 1.2, P['metal_d'], .7)
    G(d, [(8.6, 55.4), (31, 56.6), (30, 59.6), (8, 58.6)], P['weapon'], 1)
    G(d, [(49.6, 54), (58, 53.4), (58.4, 59), (50.2, 59.4)], _ML(d), 1.2); rivets(d, [(51.6, 55.6), (56.8, 57.6), (6, 8.4), (58, 7.6)], r=.9)
    Dot(d, 58, 31, 1.4, P['ember'])
    damage(d, 101, [(8, 8, W - 16, W - 16)], holes=1)
    return d

def or_hangar2(st):
    """Orun: kabuk içinde üç kuluçka kesesi, her kesede larva dron."""
    W = 2 * C; d = Doc(W, W)
    E(d, 32, 32, 29.5, 28.6, _M(d), 2.6)
    for q in ('M32,31 Q25,30 22,25', 'M32,31 Q39,30 42,25', 'M32,31 Q31,37 32,42'): Tube(d, q, P['metal_ll'], 1.6)
    for i, (x, y) in enumerate(((20.5, 22.5), (43.5, 22.5), (32, 45))):
        E(d, x, y, 11, 9.6, P['panel'], 1.9); d.add(_ell(x, y, 9.6, 8.2, P['weapon'], 0, extra='opacity="0.34"'))
        E(d, x + .4, y + .6, 6, 3.1, _ML(d), 1.2, rot=(-22, 22, 0)[i]); Dot(d, x + 3.6, y + (-.9, 2, .6)[i], 1.1, P['window'], .6)
        d.add(path(f'M{f(x - 8.0)},{f(y - 3.0)} Q{f(x)},{f(y - 9.6)} {f(x + 8.0)},{f(y - 3.0)}', 'none', sw=.9, stroke='#ffffff', extra='opacity="0.35"'))
    O(d, 32, 30.6, 3.6, _WP(d), 1.3); Gl(d, 32, 30.6, 6, P['weapon_l'], .6)
    for a in (200, 250, 290, 340): Dot(d, *_cs(a, 25.4, 32, 32), .9, P['weapon_l'], .5)
    damage(d, 101, [(8, 8, W - 16, W - 16)], holes=1)
    return d

def ku_hangar2(st):
    """Kül: dişli mağara ağzı, karanlıkta iki kor göz."""
    W = 2 * C; d = Doc(W, W); g = P['weapon_l']
    G(d, [(8, 4), (40, 3), (58, 10), (61, 34), (55, 58), (22, 61), (5, 52), (3, 22)], _M(d), 2.6)
    G(d, [(40, 3), (58, 10), (61, 34), (53, 30), (47, 12)], _ML(d), 1.2)
    G(d, [(10, 32), (17, 18), (33, 13), (50, 19), (55, 32), (49, 46), (33, 51), (17, 45)], '#0d0a0c', 2.2)
    Gl(d, 33, 32, 17, P['ember'], .35)
    for x in (19.5, 26.5, 33.5, 40.5, 47.5):
        yt = 14 + abs(x - 33.5) * .36; yb = 50 - abs(x - 33.5) * .36
        G(d, [(x - 3.3, yt), (x + .6, yt + 8.6), (x + 3.3, yt)], _ML(d), 1.2); G(d, [(x - 3.3, yb), (x - .6, yb - 7.6), (x + 3.3, yb)], _ML(d), 1.2)
    for (x, y) in ((26, 32.6), (40.5, 31)):
        s = poly([(x - 3.4, y), (x, y - 2), (x + 3.4, y), (x, y + 2)], g, sw=.8); Lit(d, s); Gl(d, x, y, 6, g, .8)
    _pl(d, [(6, 50), (11, 44), (9, 38)], g, 1.1); _pl(d, [(57, 51), (52, 56), (45, 57.4)], g, 1.1); _pl(d, [(12, 9), (17, 11.6), (22, 8.6)], g, 1)
    damage(d, 101, [(8, 8, W - 16, W - 16)], holes=1)
    return d

def og_hangar2(st):
    """Sayıcılar: dört gözlü depo, üç gözde kare dron, biri boş ve işaretli."""
    W = 2 * C; d = Doc(W, W); g = P['accent']; wh = P['weapon']
    R(d, 3, 3, 58, 58, P['metal'], sw=2.6)
    for i in range(2):
        for j in range(2):
            x, y = 7.5 + i * 25.5, 7.5 + j * 25.5; cx, cy = x + 11.75, y + 11.75
            R(d, x, y, 23.5, 23.5, P['panel'], sw=1.3, stroke=wh)
            if (i, j) == (1, 1):
                for (sx, sy) in ((-1, -1), (1, -1), (1, 1), (-1, 1)): A(d, f'M{f(cx + sx * 7.0)},{f(cy + sy * 3.6)} V{f(cy + sy * 7.0)} H{f(cx + sx * 3.6)}', sw=1, stroke=g)
                Lit(d, rect(cx - 1.6, cy - 1.6, 3.2, 3.2, g, sw=0)); Gl(d, cx, cy, 8, g, .7)
            else:
                G(d, [(cx, cy - 7.4), (cx + 7.4, cy), (cx, cy + 7.4), (cx - 7.4, cy)], wh, 1.3); R(d, cx - 2.6, cy - 2.6, 5.2, 5.2, P['metal'], sw=.7)
                d.emit.append(rect(cx - .9, cy - .9, 1.8, 1.8, g, sw=0)); R(d, x + 1.6, y + 1.6, 3, 3, wh, sw=0)
    for i in range(4): L(d, 30.2 + i * 1.2, 30.2, 30.2 + i * 1.2, 33.8, wh, .6)
    damage(d, 101, [(8, 8, W - 16, W - 16)], holes=1)
    return d


# ================================================================ NOKTA SAVUNMA BATARYASI 2×2
def own_pd_battery(st):
    """Kehribar tamburlu ikiz gatling + arama radarı; Mavi ikiz raylı küreler; Korsan kaynak dörtlü + çalıntı top; Orun diken kestaneleri;
    Kül kor püskürten çeneler; Sayıcılar kare iğne kafaları."""
    W = 2 * C; d = Doc(W, W); k = st.key; wl = P['weapon_l']
    if k == 'mavi':
        R(d, 4, 5, 40, 54, _WH(d), rx=19, sw=2.6); A(d, 'M6.4,40 Q24,52 41.6,40', sw=2.2, stroke=st.p1)
        for cy in (18.5, 45.5):
            for y in (cy - 3.2, cy + 3.2):
                R(d, 29, y - 1.2, 30, 2.4, _ML(d), rx=1.2, sw=1); d.emit.append(line(36, y, 57, y, wl, .8, .9))
            O(d, 25, cy, 10.4, _M(d), 1.8); O(d, 25, cy, 7.2, _WH(d), 1.5); gloss(d, 20, cy - 5, 4, 4); Dot(d, 60.4, cy, 1.5, wl)
        O(d, 12.4, 32, 5.8, _M(d), 1.6); O(d, 12.4, 32, 3.4, _glass(d), 1); d.add(circ(11.4, 31, .8, '#ffffff', sw=0))
        d.emit.append(path('M5.6,26.4 A8.6,8.6 0 0 1 19.2,26.4', 'none', sw=1, stroke=wl, extra='opacity="0.7"'))
    elif k == 'korsan':
        G(d, [(4, 7), (30, 4), (47, 8), (48, 56), (22, 60), (5, 55)], _M(d), 2.6)
        for y, ln in ((14.4, 33), (18.8, 29), (23.2, 34), (27.6, 30)):
            R(d, 26, y - 1.5, ln, 3, _ML(d), sw=1); d.emit.append(circ(26 + ln - .6, y, .9, wl, sw=0))
        R(d, 44, 12.4, 3.4, 17.4, P['weapon'], sw=1)
        G(d, [(11, 11.6), (29, 10), (31, 32), (12, 33.4)], _MD(d), 2); R(d, 15, 19.6, 11, 2.6, '#0d0907', sw=.8); rivets(d, [(13.4, 13.6), (27.6, 12.4), (28.6, 30), (14, 31)], r=.9)
        R(d, 24, 44.6, 27, 3.4, _ML(d), sw=1); R(d, 46, 43.4, 4.6, 5.8, P['metal_d'], sw=.9); d.emit.append(circ(51.6, 46.3, 1, wl, sw=0))
        O(d, 19, 46.4, 7.6, _MD(d), 1.7); G(d, [(13, 41), (22.6, 40), (23, 52.4), (13.6, 52)], _M(d), 1.4)
        R(d, 32, 51, 12, 7.6, P['weapon'], sw=1.3); L(d, 32, 54.8, 44, 54.8, INK, 1)
        for i in range(5): R(d, 27.6 + i * .2, 35 + i * 3.2, 2.6, 2, '#c8a040', sw=.5)
        A(d, 'M6.4,38 Q10,33 15,36.6', sw=1.5); L(d, 10.6, 36, 8, 31, P['metal_ll'], 1.2); Dot(d, 7.6, 30.4, 1.2, P['ember'])
    elif k == 'orun':
        E(d, 23, 32, 20, 28, _M(d), 2.6); A(d, 'M8,22 Q23,14 38,22', sw=1, stroke=P['metal_ll'], extra='opacity="0.7"'); A(d, 'M8,43 Q23,51 38,43', sw=1, stroke=P['metal_ll'], extra='opacity="0.7"')
        for cy in (18.5, 45.5):
            for a in (-34, -17, 0, 17, 34):
                x2, y2 = _cs(a, 34 - abs(a) * .16, 24, cy)
                G(d, [_cs(a - 90, 2.1, 24, cy), (x2, y2), _cs(a + 90, 2.1, 24, cy)], _WP(d), 1.1); d.emit.append(circ(x2, y2, 1.1, wl, sw=0)); Gl(d, x2, y2, 3.4, wl, .5)
            E(d, 22.6, cy, 8.6, 7.6, _ML(d), 1.8); E(d, 24, cy, 3.6, 3, _WP(d), 1.1); d.add(circ(23, cy - 1, .8, '#ffffff', sw=0))
        O(d, 11, 32, 4.4, _glass(d, P['window_d'], P['window'], P['metal_d']), 1.3); Gl(d, 11, 32, 6, P['window'], .5)
    elif k == 'kul':
        G(d, [(5, 8), (26, 3), (40, 9), (42, 54), (25, 61), (6, 55), (3, 30)], _M(d), 2.6); G(d, [(26, 3), (40, 9), (42, 54), (34, 44), (33, 14)], P['metal_d'], 1)
        for cy in (18.5, 45.5):
            G(d, [(16, cy - 9.5), (38, cy - 8.5), (59, cy - 3), (41, cy - 2.6), (30, cy - 3.4)], _ML(d), 1.7)
            G(d, [(16, cy + 9.5), (38, cy + 8.5), (55, cy + 3), (41, cy + 2.6), (30, cy + 3.4)], _M(d), 1.7)
            s = poly([(27, cy), (33, cy - 2.4), (52, cy), (33, cy + 2.4)], wl, sw=0); d.add(poly([(25, cy), (32, cy - 3.6), (54, cy), (32, cy + 3.6)], '#120c10', sw=1)); Lit(d, s); Gl(d, 44, cy, 9, P['ember'], .6)
            for x in (36, 42, 48): G(d, [(x - 1.4, cy - 2.9), (x, cy - .2), (x + 1.4, cy - 2.9)], P['metal_ll'], .6)
        eye = [(12.5, 26.6), (16.4, 32), (12.5, 37.4), (8.6, 32)]
        G(d, eye, P['weapon'], 1.4); d.emit.append(poly(eye, wl, sw=0, extra='opacity="0.85"')); L(d, 12.5, 28.6, 12.5, 35.4, INK, 1.2); Gl(d, 12.5, 32, 7, wl, .6)
    elif k == 'orgu':
        g = P['accent']; wh = P['weapon']
        R(d, 3, 3, 40, 58, P['metal'], sw=2.6)
        for cy in (18, 46):
            for (dx, dy) in ((0, -4.2), (0, 4.2)):
                R(d, 34, cy + dy - 1.5, 26, 3, wh, sw=1)
                for x in (40, 46, 52): L(d, x, cy + dy - 3, x, cy + dy + 3, INK, 1)
                d.emit.append(rect(59, cy + dy - 1, 1.6, 2, g, sw=0))
            R(d, 14, cy - 10, 22, 20, wh, sw=1.8); R(d, 18, cy - 6, 14, 12, P['panel'], sw=1)
            Lit(d, rect(22.6, cy - 2.4, 4.8, 4.8, g, sw=0)); Gl(d, 25, cy, 8, g, .6)
        for i in range(3):
            for j in range(3): R(d, 5.4 + i * 2.5, 28.6 + j * 2.5, 1.9, 1.9, g if (i, j) == (1, 1) else wh, sw=0)
    else:
        A(d, plate_d(3, 3, 44, 58, st, 9), _M(d), 2.6)
        stripes(d, '<rect x="42" y="8" width="4" height="48"/>', 42, 8, 4, 48, st.p1, INK, step=4)
        for cy in (18, 46):
            R(d, 25, cy - 6.4, 9, 12.8, _MD(d), rx=1, sw=1.4)
            for y in (cy - 4, cy, cy + 4):
                R(d, 33, y - 1.3, 27, 2.6, _ML(d), sw=1); d.emit.append(circ(59.6, y, .9, wl, sw=0))
            R(d, 44.6, cy - 6, 2.6, 12, P['metal_d'], sw=.9); R(d, 54, cy - 5.6, 2.4, 11.2, P['metal_d'], sw=.9)
            O(d, 16, cy, 9.6, _ML(d), 1.9); O(d, 16, cy, 6, P['metal_d'], 1.2)
            for a in range(0, 360, 45): L(d, *_cs(a, 2.2, 16, cy), *_cs(a, 5.6, 16, cy), P['metal_ll'], .9)
            O(d, 16, cy, 1.8, st.p1, .8)
            for i in range(4): R(d, 22.4 + i * .1, cy + (9.6 if cy < 32 else -11.6) , 2.4, 2, '#d8a83a', sw=.5)
        Tube(d, 'M24,27 Q28,32 24,37', '#d8a83a', 1.6)
        O(d, 36, 32, 5.6, _MD(d), 1.6); Bar(d, 31.6, 30.4, 40.4, 33.6, P['metal_ll'], 1.6); Dot(d, 36, 32, 1.4, '#ffd060')
        rivets(d, [(6.4, 7), (6.4, 57), (39.6, 6.6), (39.6, 57.4)], r=1)
    damage(d, 95, [(8, 8, 36, W - 16)], holes=1)
    return tier_trim(d, 4)


PARTS.update({
    'hangar': lambda st: {'mavi': mv_hangar, 'korsan': ks_hangar, 'orun': or_hangar2, 'kul': ku_hangar2, 'orgu': og_hangar2}.get(st.key, kb_hangar)(st),
    'pd_battery': own_pd_battery,
})
PARTS.update({'hive_hangar': variant(PARTS['hangar'], 5, R_ORANGE, unique=True), 'swarm_bay': variant(PARTS['hangar'], 5, R_TEAL, unique=True)})


# ================================================================ 3. BÖLÜM: ANA KALKAN, ANA AMBAR, KONDANSATÖR BATARYASI (3×3)
def _tone(h, k):
    c = [int(h[i:i + 2], 16) for i in (1, 3, 5)]
    c = [min(255, int(v + (255 - v) * (k - 1))) if k > 1 else int(v * k) for v in c]
    return '#%02x%02x%02x' % tuple(c)
def _cl(d, c): return d.cel(c, _tone(c, 1.28), _tone(c, .7))
def Ering(d, cx, cy, rx, ry, col, w, rot=0, lit=False):
    tr = f' transform="rotate({f(float(rot))} {f(float(cx))} {f(float(cy))})"'
    d.add(f'<ellipse cx="{f(float(cx))}" cy="{f(float(cy))}" rx="{f(float(rx))}" ry="{f(float(ry))}" fill="none" stroke="{INK}" stroke-width="{f(w + 2.0)}"{tr}/>')
    s = f'<ellipse cx="{f(float(cx))}" cy="{f(float(cy))}" rx="{f(float(rx))}" ry="{f(float(ry))}" fill="none" stroke="{col}" stroke-width="{f(float(w))}"{tr}/>'
    d.add(s)
    if lit: d.emit.append(s)
def _eye(d, cx, cy, r, g):
    e = [(cx, cy - r), (cx + r * .62, cy), (cx, cy + r), (cx - r * .62, cy)]
    G(d, e, P['weapon'], 1.6); d.emit.append(poly(e, g, sw=0, extra='opacity="0.85"')); L(d, cx, cy - r * .64, cx, cy + r * .64, INK, 1.4); Gl(d, cx, cy, r * 1.5, g, .7)
COPPER = '#c8843a'

def own_shield_capital(st):
    """Kehribar halkalı altıgen projektör + dört kondansatör; Mavi üç eğik halkada küre; Korsan hurda çatıda çatlak kubbe;
    Orun iki katlı nilüfer; Kül taş çemberinde kor küre; Sayıcılar iç içe kare ve baklava."""
    W = 3 * C; d = Doc(W, W); c = 48.0; k = st.key; SG = P['shield_glow']
    if k == 'mavi':
        R(d, 3, 3, 90, 90, _WH(d), rx=30, sw=2.8); O(d, c, c, 37, _M(d), 2); O(d, c, c, 32, P['panel'], 1.4)
        for rot in (-30, 30, 90):
            Ering(d, c, c, 39, 14, P['armor_l'], 2.4, rot)
            for sgn in (0, 180): Dot(d, *_cs(rot + sgn, 39, c, c), 1.6, SG, .6)
        O(d, c, c, 15.5, _SH(d), 2.2); gloss(d, 38, 38, 8, 8); O(d, c, c, 6.4, SG, 1.3)
        A(d, 'M9,70 Q20,88 40,90', sw=2.2, stroke=st.p1); A(d, 'M87,26 Q76,8 56,6', sw=2.2, stroke=st.p1)
    elif k == 'korsan':
        G(d, [(4, 8), (40, 3), (90, 7), (93, 50), (89, 91), (44, 93), (6, 89), (3, 44)], _M(d), 2.8)
        Bar(d, 9, 12, 88, 86, P['metal_l'], 4); Bar(d, 88, 11, 10, 87, P['metal_l'], 4)
        for t in (.2, .8): rivets(d, [(9 + 79 * t, 12 + 74 * t), (88 - 78 * t, 11 + 76 * t)], r=1.2)
        R(d, 66, 8, 20, 30, _MD(d), rx=2, sw=1.8)
        for y in (13, 21, 29): R(d, 64.6, y, 22.8, 3, P['weapon'], sw=.9)
        R(d, 68, 68, 19, 15, P['cargo_l'], sw=1.6); R(d, 70.6, 65.6, 3.4, 3, P['accent'], sw=.8); R(d, 81, 65.6, 3.4, 3, P['weapon'], sw=.8)
        O(d, 14, 22, 8, _MD(d), 1.6)
        for r_ in (6, 4, 2): d.add(circ(14, 22, r_, 'none', sw=1.1, stroke=COPPER))
        dome = [_cs(i * 40 + 8, 26 * (.88 + .16 * ((i * .618) % 1)), 43, 51) for i in range(9)]
        Tube(d, 'M72,38 Q70,46 62,48', P['weapon_l'], 1.6); Tube(d, 'M70,70 Q66,62 62,58', '#0d0907', 1.6); Tube(d, 'M20,26 Q24,34 27,38', COPPER, 1.6)
        G(d, dome, _SH(d), 2.4); O(d, 43, 51, 15, P['shield_d'], 1.4); O(d, 43, 51, 7.4, SG, 1.6)
        _pl(d, [(30, 36), (37, 44), (35, 50), (42, 57), (40, 66)], INK, 1.2, emit=False)
        G(d, [(47, 33), (60, 36), (58, 48), (46, 45)], _ML(d), 1.4); rivets(d, [(48.6, 35.4), (58, 38), (56.4, 46), (47.6, 43.4)], r=1)
        for i in range(7): d.add(circ(8 + i * 3.6, 80 + (i % 2), 1.6, 'none', sw=1.1, stroke=P['metal_ll']))
        Dot(d, 86, 88, 1.8, P['ember'])
    elif k == 'orun':
        E(d, c, c, 44.5, 43.6, _M(d), 2.8)
        for (x, y, q) in ((12, 12, 'M9,20 Q8,9 19,9'), (84, 12, 'M87,20 Q88,9 77,9'), (12, 84, 'M9,76 Q8,87 19,87'), (84, 84, 'M87,76 Q88,87 77,87')):
            Tube(d, q, P['metal_ll'], 1.6); Dot(d, float(q.split()[-1].split(',')[0]), float(q.split()[-1].split(',')[1]), 1.4, SG, .5)
        for j in range(8):
            T = _rot(c, c, j * 45 + 22.5)
            G(d, [T(10, -9), T(28, -12.5), T(41, 0), T(28, 12.5), T(10, 9)], d.cel(P['shield_d'], P['shield'], P['panel']), 1.8)
        for j in range(8):
            T = _rot(c, c, j * 45)
            G(d, [T(6, -7), T(20, -10), T(32, 0), T(20, 10), T(6, 7)], _SH(d), 1.8)
            a_, b_ = T(9, 0), T(27, 0); d.add(line(a_[0], a_[1], b_[0], b_[1], SG, 1.1, .8)); d.emit.append(line(a_[0], a_[1], b_[0], b_[1], SG, 1, .7))
        for j in range(8): Dot(d, *_cs(j * 45 + 22.5, 12.4, c, c), 1.1, '#ffffff', .4)
        O(d, c, c, 8.6, SG, 1.6); d.add(circ(45.4, 45.4, 2.2, '#ffffff', sw=0))
    elif k == 'kul':
        G(d, [(10, 4), (60, 3), (88, 12), (93, 52), (84, 90), (36, 93), (6, 82), (3, 30)], _M(d), 2.8)
        G(d, [(60, 3), (88, 12), (93, 52), (82, 46), (72, 16)], P['metal_d'], 1.1)
        tips = [_cs(a, 21, c, c) for a in range(-90, 270, 60)]
        for i in range(6):
            a_, b_ = tips[i], tips[(i + 2) % 6]; d.emit.append(line(a_[0], a_[1], b_[0], b_[1], SG, 1.2, .7)); d.add(line(a_[0], a_[1], b_[0], b_[1], P['shield'], 1, .8))
        for j in range(6):
            T = _rot(c, c, j * 60 - 90)
            G(d, [T(22, -6.4), T(37, -5), T(43.5, 0), T(36, 5.6), T(22, 6.4), T(26.6, 0)], (_ML(d), d.cel(P['metal_ll'], P['armor_l'], P['metal_l']))[j % 2], 2)
            p0, p1, p2 = T(28, 1), T(33, -1.6), T(39, .6); _pl(d, [p0, p1, p2], SG, 1)
        O(d, c, c, 11, P['panel'], 2); O(d, c, c, 7.6, SG, 1.4)
    elif k == 'orgu':
        wh = P['weapon']
        R(d, 3, 3, 90, 90, P['metal'], sw=2.8)
        for i in range(1, 6): L(d, 3 + i * 15, 4, 3 + i * 15, 92, P['metal_l'], .7, .7); L(d, 4, 3 + i * 15, 92, 3 + i * 15, P['metal_l'], .7, .7)
        for (x, y) in ((6, 6), (80, 6), (6, 80), (80, 80)):
            R(d, x, y, 10, 10, wh, sw=1.4)
            for i in range(3): L(d, x + 2.6 + i * 2.4, y + 2.4, x + 2.6 + i * 2.4, y + 7.6, INK, .9)
        R(d, 14, 14, 68, 68, 'none', sw=2, stroke=wh)
        G(d, _ngon(c, c, 35, 4), _SH(d), 2.4); R(d, 33, 33, 30, 30, P['panel'], sw=1.6, stroke=wh)
        G(d, _ngon(c, c, 12, 4), wh, 1.4); Lit(d, rect(43.6, 43.6, 8.8, 8.8, SG, sw=1))
    else:
        A(d, plate_d(3, 3, 90, 90, st, 14), _M(d), 2.8)
        for (x, y) in ((17, 17), (79, 17), (17, 79), (79, 79)):
            Bar(d, x + (c - x) * .28, y + (c - y) * .28, x + (c - x) * .5, y + (c - y) * .5, COPPER, 3.2)
            O(d, x, y, 10, _ML(d), 2); O(d, x, y, 6.4, P['metal_d'], 1.2)
            for a in (0, 120, 240): L(d, *_cs(a + 30, 6.4, x, y), *_cs(a + 30, 9.6, x, y), INK, 1.2)
            Dot(d, x, y, 2, SG, .6)
        O(d, c, c, 34.5, P['metal_d'], 2.2)
        for i in range(16):
            if i % 2: G(d, [_cs(i * 22.5, 30.4, c, c), _cs(i * 22.5, 34, c, c), _cs(i * 22.5 + 22.5, 34, c, c), _cs(i * 22.5 + 22.5, 30.4, c, c)], st.p1, .6)
        O(d, c, c, 29.6, _MD(d), 1.8)
        hx = _ngon(c, c, 25.5, 6); G(d, hx, _SH(d), 2.4); G(d, _ngon(c, c, 16, 6), P['shield_d'], 1.6)
        for q in hx: L(d, c + (q[0] - c) * .63, c + (q[1] - c) * .63, q[0], q[1], INK, 1.3)
        O(d, c, c, 8.6, SG, 1.6)
        Tube(d, 'M8,34 V62', P['metal_ll'], 2); Tube(d, 'M88,34 V62', P['metal_ll'], 2)
        R(d, 37, 84.6, 22, 7, st.p2, rx=1, sw=1.5)
        for x in (40.6, 46.6, 52.6): Dot(d, x + 1.4, 88.1, 1.1, SG, .5)
        rivets(d, [(48, 6.6), (6.6, 48), (89.4, 48)], r=1.2)
    d.emit.append(circ(c if k != 'korsan' else 43, c if k != 'korsan' else 51, 6.4, '#ffffff', sw=0, extra='opacity="0.9"'))
    d.emit.append(circ(c if k != 'korsan' else 43, c if k != 'korsan' else 51, 18, SG, sw=0, extra='opacity="0.3"')); Gl(d, c if k != 'korsan' else 43, c if k != 'korsan' else 51, 40, SG, .7)
    damage(d, 71, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


def _box(d, x, y, w, h, col, rot=0.0, step=4):
    """Oluklu konteyner / sandık."""
    tr = f'transform="rotate({f(float(rot))} {f(x + w / 2.0)} {f(y + h / 2.0)})"' if rot else ''
    s = [rect(x, y, w, h, _cl(d, col), sw=1.6)]
    for i in range(1, int(w / step)): s.append(line(x + i * step, y + 1.6, x + i * step, y + h - 1.6, INK, .6, .35))
    s.append(rect(x + w - 3.4, y + 1.2, 2.2, h - 2.4, _tone(col, .6), sw=.6)); s.append(rect(x + 2, y + h * .34, min(8.0, w * .3), h * .3, P['cream'], sw=.6))
    d.add(f'<g {tr}>' + ''.join(s) + '</g>')

def own_cargo_capital(st):
    """Kehribar konteyner sahası + köprü vinç; Mavi döner kapsül rafı; Korsan ganimet yığını; Orun kese salkımı;
    Kül altıgen taş kuyular; Sayıcılar sayılmış küp ızgarası + kırmızı seçici."""
    W = 3 * C; d = Doc(W, W); c = 48.0; k = st.key
    if k == 'mavi':
        R(d, 3, 3, 90, 90, _WH(d), rx=26, sw=2.8); O(d, c, c, 39, _M(d), 2); O(d, c, c, 35, '#18222e', 1.6)
        for i, a in enumerate(range(-90, 270, 60)):
            x, y = _cs(a, 23.5, c, c); h = _cs(a, 9, c, c); L(d, h[0], h[1], x, y, P['metal_l'], 2)
            if i == 2:
                d.add(_ell(x, y, 10, 6.4, 'none', 0, a + 90, extra=f'stroke="{P["metal_ll"]}" stroke-width="1" stroke-dasharray="2.4 2"')); continue
            E(d, x, y, 10.4, 6.6, _CG(d), 1.7, rot=a + 90); p_, q_ = _cs(a + 90, 3.2, x, y), _cs(a - 90, 3.2, x, y)
            T = _rot(x, y, a + 90); u, v = T(-3.4, -6), T(-3.4, 6); L(d, u[0], u[1], v[0], v[1], P['cream'], 1.4); u, v = T(3.4, -6), T(3.4, 6); L(d, u[0], u[1], v[0], v[1], INK, .8)
            Dot(d, *_cs(a, 36.6, c, c), 1.1, '#9fe8ff', .5)
        O(d, c, c, 9.6, _WH(d), 2); O(d, c, c, 4.2, st.p1, 1.2); gloss(d, 42, 42, 5, 5)
        Bar(d, 84, 84, 66, 62, P['armor_l'], 2.6); O(d, 84, 84, 4.4, _M(d), 1.5); A(d, 'M62.6,63.6 L66,62 L64.4,58.6', sw=1.6, stroke=P['metal_ll'])
    elif k == 'korsan':
        G(d, [(4, 7), (44, 3), (91, 6), (93, 48), (90, 91), (40, 93), (5, 90), (3, 46)], _M(d), 2.8)
        G(d, [(9, 12), (87, 10), (88, 86), (10, 87)], '#17110e', 1.8)
        _box(d, 12, 15, 44, 19, '#e0a23a', -7); _box(d, 42, 37, 42, 18, '#4a90d9', 9)
        for (x, y, w, h, col, rot) in ((14, 42, 20, 17, P['cargo'], -12), (62, 14, 18, 16, P['cargo_l'], 14), (20, 64, 22, 18, P['cargo_l'], 6), (50, 62, 15, 14, P['cargo'], -18)):
            tr = f'transform="rotate({rot} {x + w / 2} {y + h / 2})"'
            d.add(rect(x, y, w, h, _cl(d, col), sw=1.6, extra=tr)); d.add(line(x + 1.5, y + 1.5, x + w - 1.5, y + h - 1.5, INK, 1, .6) [:-2] + f' {tr}/>'); d.add(line(x + w - 1.5, y + 1.5, x + 1.5, y + h - 1.5, INK, 1, .6)[:-2] + f' {tr}/>')
        for (x, y, r_, col) in ((74, 66, 6, P['weapon']), (80, 76, 5, P['metal_l']), (68, 78, 5.4, P['weapon'])):
            O(d, x, y, r_, _cl(d, col), 1.5); O(d, x, y, r_ * .42, _tone(col, .6), .8)
        R(d, 38, 76, 15, 9, _cl(d, '#8a6a2a'), rx=1, sw=1.5); Lit(d, rect(40, 77.6, 11, 2.6, '#ffd45a', sw=0)); Gl(d, 45.5, 79, 9, '#ffd45a', .7)
        net = [(58, 10), (87, 10), (88, 36), (76, 32), (66, 36), (56, 28)]
        cid = d.clip(f'<polygon points="{pts(net)}"/>')
        d.add(f'<g clip-path="url(#{cid})">' + ''.join(line(50 + i * 5, 8, 50 + i * 5 + 30, 38, P['accent'], .9, .75) + line(50 + i * 5, 38, 50 + i * 5 + 30, 8, P['accent'], .9, .75) for i in range(-5, 9)) + '</g>')
        rivets(d, [(6.4, 9.6), (89.6, 8.6), (89, 89), (7, 88.6)], r=1.2); Dot(d, 12.6, 83, 1.6, P['ember'])
    elif k == 'orun':
        E(d, c, c, 44.5, 43.6, _M(d), 2.8); E(d, c, c, 38.6, 37.6, P['panel'], 1.6)
        sacs = [(c, c, 10.5)] + [(*_cs(a, 21.5, c, c), 9.6) for a in range(-90, 270, 60)] + [(*_cs(a, 32.6, c, c), 5) for a in range(-60, 300, 60)]
        for i in range(1, 7): Tube(d, f'M{f(c)},{f(c)} L{f(sacs[i][0])},{f(sacs[i][1])}', P['metal_ll'], 1.4)
        for i, (x, y, r_) in enumerate(sacs):
            if i in (3, 5):
                O(d, x, y, r_, P['panel'], 1.4); d.add(circ(x, y, r_ - 1.4, P['weapon'], sw=0, extra='opacity="0.3"')); continue
            O(d, x, y, r_, _CG(d), 1.6); d.add(path(f'M{f(x - r_ * .62)},{f(y - r_ * .2)} Q{f(x - r_ * .3)},{f(y - r_ * .78)} {f(x + r_ * .3)},{f(y - r_ * .66)}', 'none', sw=1.1, stroke='#ffffff', extra='opacity="0.5" stroke-linecap="round"'))
            if r_ > 6: O(d, x + r_ * .2, y + r_ * .24, r_ * .3, P['cargo_d'], .8); d.emit.append(circ(x + r_ * .2, y + r_ * .24, r_ * .14, P['window'], sw=0))
        Gl(d, c, c, 30, P['window'], .25)
    elif k == 'kul':
        g = P['weapon_l']; rnd = random.Random(73)
        G(d, [(10, 4), (60, 3), (88, 11), (93, 52), (85, 90), (36, 93), (6, 83), (3, 30)], _M(d), 2.8)
        for j, y in enumerate((19.5, 36.5, 53.5, 70.5)):
            xs = (20.5, 39, 57.5, 76) if j % 2 == 0 else (29.75, 48.25, 66.75)
            for i, x in enumerate(xs):
                G(d, _ngon(x, y, 10.6, 6, 30), (_ML(d), d.cel(P['metal_ll'], P['armor_l'], P['metal_l']))[(i + j) % 2], 1.7); G(d, _ngon(x, y, 6.6, 6, 30), '#120c10', 1.1)
                if rnd.random() < .55:
                    ch = [(x + math.cos(a) * rnd.uniform(2.6, 5), y + math.sin(a) * rnd.uniform(2.6, 5)) for a in [q * math.tau / 5 for q in range(5)]]
                    Lit(d, poly(ch, g, sw=.8)); Gl(d, x, y, 8, P['ember'], .6)
        _pl(d, [(8, 80), (15, 84), (24, 82), (30, 88)], g, 1.2); _pl(d, [(84, 14), (88, 22), (86, 30)], g, 1.2)
    elif k == 'orgu':
        g = P['accent']; wh = P['weapon']
        R(d, 3, 3, 90, 90, P['metal'], sw=2.8); R(d, 6.4, 6.4, 83.2, 83.2, 'none', sw=1, stroke=P['weapon_d'])
        for i in range(6):
            for j in range(6):
                x, y = 10.4 + i * 12.9, 10.4 + j * 12.9
                if (i * 7 + j * 3) % 5 == 0: R(d, x, y, 10.6, 10.6, P['panel'], sw=.8, stroke=P['metal_ll']); continue
                R(d, x, y, 10.6, 10.6, wh, sw=1.1)
                for q in range(1 + (i + j) % 4): L(d, x + 2.4 + q * 2, y + 2.6, x + 2.4 + q * 2, y + 8, INK, .9)
        px, py = 10.4 + 3 * 12.9, 10.4 + 2 * 12.9
        d.emit.append(line(4, py + 5.3, 92, py + 5.3, g, .8, .55)); d.emit.append(line(px + 5.3, 4, px + 5.3, 92, g, .8, .55))
        Lit(d, rect(px - 1.6, py - 1.6, 13.8, 13.8, 'none', sw=1.8, stroke=g)); Gl(d, px + 5.3, py + 5.3, 13, g, .6)
    else:
        A(d, plate_d(3, 3, 90, 90, st, 12), _M(d), 2.8); R(d, 8, 8, 80, 80, '#2a221a', rx=1, sw=1.8)
        stripes(d, '<rect x="9" y="82.4" width="78" height="4.6"/>', 9, 82.4, 78, 4.6, st.p1, INK, step=5)
        for (x, y, w, col) in ((11, 11, 34, st.p1), (47, 11, 38, P['cargo']), (11, 31, 25, P['cream']), (38, 31, 26, st.p2), (66, 31, 19, P['cargo_l']), (11, 60, 40, P['cargo']), (53, 60, 32, st.p1)):
            _box(d, x, y, w, 18, col)
        for x in (5.4, 88.2): R(d, x, 6, 2.4, 84, P['metal_d'], sw=.9)
        R(d, 4.6, 49.6, 86.8, 7, _ML(d), sw=1.7)
        for i in range(10): L(d, 8 + i * 8.2, 50.6, 12.1 + i * 8.2, 55.6, INK, .8, .7); L(d, 12.1 + i * 8.2, 50.6, 8 + i * 8.2, 55.6, INK, .8, .7)
        R(d, 56, 46.4, 14, 13.4, _cl(d, st.p1), rx=1, sw=1.6); L(d, 58, 49, 68, 49, INK, 1.2); L(d, 58, 57.2, 68, 57.2, INK, 1.2); O(d, 63, 53.1, 2.4, P['metal_d'], 1); Dot(d, 63, 53.1, 1, '#ffd27a', .5)
        rivets(d, [(48, 5.6), (48, 90.2)], r=1.1)
    damage(d, 73, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


def _arc(cx, cy, r, a0, a1):
    p0, p1 = _cs(a0, r, cx, cy), _cs(a1, r, cx, cy)
    return f'M{f(p0[0])},{f(p0[1])} A{f(float(r))},{f(float(r))} 0 {1 if (a1 - a0) % 360 > 180 else 0} 1 {f(p1[0])},{f(p1[1])}'

def own_capacitor_bank(st):
    """Kehribar altı silindir + bakır bara + şalter; Mavi üç cam plazma tüpü; Korsan atlama kablolu akü yığını;
    Orun kristal jeot; Kül yıldırım atan dikili taşlar; Sayıcılar abaküs."""
    W = 3 * C; d = Doc(W, W); c = 48.0; k = st.key
    g = {'kehribar': '#9ff0ff', 'mavi': '#9ff0ff', 'korsan': '#ffd27a'}.get(k, P['weapon_l'] if k != 'orgu' else P['accent'])
    if k == 'mavi':
        R(d, 3, 3, 90, 90, _WH(d), rx=24, sw=2.8); Tube(d, 'M11,24 V72', st.p1, 2.4)
        for i, y in enumerate((24, 48, 72)):
            lvl = (.88, .56, .3)[i]
            R(d, 14, y - 8, 68, 16, '#122030', rx=8, sw=2); Lit(d, rect(16, y - 6, 64 * lvl, 12, g, rx=6, sw=0, extra='opacity="0.88"'))
            d.add(line(20, y - 4.6, 20 + 56 * lvl, y - 4.6, '#ffffff', 1.2, .7)); Gl(d, 16 + 32 * lvl, y, 20, g, .4)
            for x in (33, 57): R(d, x, y - 8.8, 2.6, 17.6, _WH(d), sw=.8)
            R(d, 8.6, y - 9.6, 9.4, 19.2, _M(d), rx=3, sw=1.7); R(d, 78, y - 9.6, 9.4, 19.2, _M(d), rx=3, sw=1.7); Dot(d, 82.7, y, 1.4, g, .5)
    elif k == 'korsan':
        G(d, [(4, 7), (44, 3), (91, 6), (93, 48), (90, 91), (40, 93), (5, 90), (3, 46)], _M(d), 2.8)
        bats = ((10, 11, 30, 20, P['metal_l'], -4), (50, 9, 34, 24, P['weapon'], 3), (11, 42, 24, 27, P['cargo_l'], 5), (43, 44, 22, 18, P['metal_ll'], -8), (62, 60, 24, 25, P['metal_l'], 6), (20, 74, 30, 14, P['weapon_d'], -3))
        term = []
        for (x, y, w, h, col, rot) in bats:
            tr = f'transform="rotate({rot} {x + w / 2} {y + h / 2})"'
            s = rect(x, y, w, h, _cl(d, col), rx=1.5, sw=1.8) + rect(x + 2.4, y + h - 5.6, (w - 4.8) * (.3 + ((x * 7 + y) % 6) / 9.0), 3, g, sw=.5)
            for q in range(3): s += circ(x + w * (.3 + q * .2), y + h * .42, 1.5, P['metal_d'], sw=.7)
            s += rect(x + 2.4, y + 1.8, 4, 3.6, P['cream'], sw=.8) + rect(x + w - 6.4, y + 1.8, 4, 3.6, P['weapon_l'], sw=.8)
            d.add(f'<g {tr}>{s}</g>'); term.append(((x + 4.4, y + 3.6), (x + w - 4.4, y + 3.6)))
        for (a, b, col) in ((term[0][1], term[1][0], P['weapon_l']), (term[1][1], term[4][1], '#0d0907'), (term[2][1], term[3][0], P['weapon_l']), (term[3][1], term[4][0], '#0d0907'), (term[0][0], term[2][0], '#0d0907'), (term[5][1], term[4][0], P['weapon_l'])):
            Tube(d, f'M{f(a[0])},{f(a[1])} Q{f((a[0] + b[0]) / 2 + (b[1] - a[1]) * .22)},{f((a[1] + b[1]) / 2 - (b[0] - a[0]) * .22 - 3)} {f(b[0])},{f(b[1])}', col, 1.7)
        sx, sy = term[1][0]
        Lit(d, poly([_cs(i * 36, 5.6 if i % 2 == 0 else 2.2, sx, sy) for i in range(10)], g, sw=.8)); Gl(d, sx, sy, 10, g, .8)
        rivets(d, [(6.4, 9.6), (89.6, 8.6), (89, 89), (7, 88.6)], r=1.2)
    elif k == 'orun':
        E(d, c, c, 44.5, 43.6, _M(d), 2.8); E(d, c, c, 37, 36, P['panel'], 1.6)
        for j, (a, ln, w) in enumerate(((-90, 34, 6.5), (-48, 26, 5), (-10, 33, 6), (34, 24, 5), (70, 31, 6.4), (112, 25, 5), (150, 33, 6), (196, 26, 5.4), (236, 31, 6))):
            T = _rot(c, c, a); lvl = (.9, .5, .7)[j % 3]
            G(d, [T(4, -w), T(ln * .72, -w * 1.15), T(ln, 0), T(ln * .72, w * 1.15), T(4, w)], _WP(d), 1.7)
            d.emit.append(poly([T(6, 0), T(ln * .66, -w * .55), T(ln * .92, 0)], g, sw=0, extra=f'opacity="{lvl}"')); d.add(poly([T(6, 0), T(ln * .66, -w * .55), T(ln * .92, 0)], '#ffffff', sw=0, extra='opacity="0.28"'))
        O(d, c, c, 7.6, g, 1.5); d.emit.append(circ(c, c, 6, '#ffffff', sw=0, extra='opacity="0.8"')); Gl(d, c, c, 34, g, .5)
    elif k == 'kul':
        rnd = random.Random(75)
        G(d, [(10, 4), (60, 3), (88, 11), (93, 52), (85, 90), (36, 93), (6, 83), (3, 30)], _M(d), 2.8)
        ob = ((25, 25), (71, 24), (72, 71), (24, 72))
        for i in range(4):
            a, b = ob[i], ob[(i + 1) % 4]
            for rep in range(2):
                n = 6; pts_ = [(a[0] + (b[0] - a[0]) * q / n + (rnd.uniform(-4.4, 4.4) if 0 < q < n else 0), a[1] + (b[1] - a[1]) * q / n + (rnd.uniform(-4.4, 4.4) if 0 < q < n else 0)) for q in range(n + 1)]
                _pl(d, pts_, INK, 2.8, emit=False); _pl(d, pts_, g, 1.2)
        for i, (x, y) in enumerate(ob):
            G(d, [(x - 12, y + 2), (x - 5, y - 11), (x + 7, y - 12), (x + 13, y - 2), (x + 8, y + 11), (x - 6, y + 12)], (_ML(d), d.cel(P['metal_ll'], P['armor_l'], P['metal_l']))[i % 2], 2)
            G(d, [(x - 4, y), (x, y - 5), (x + 4.6, y - 1), (x + 1, y + 5)], '#120c10', 1); Dot(d, x + .4, y - .2, 1.8, g, .7)
        O(d, c, c, 9, P['panel'], 1.9); O(d, c, c, 6, g, 1.3); d.emit.append(circ(c, c, 5, '#ffffff', sw=0, extra='opacity="0.8"')); Gl(d, c, c, 26, g, .6)
    elif k == 'orgu':
        wh = P['weapon']
        R(d, 3, 3, 90, 90, P['metal'], sw=2.8); R(d, 7, 7, 82, 82, 'none', sw=1.6, stroke=wh)
        for r_, n in enumerate((7, 5, 6, 3, 4)):
            y = 18 + r_ * 15; L(d, 11, y, 85, y, P['metal_ll'], 1.2)
            for i in range(8):
                x = 12 + i * 7.6 if i < n else 12 + i * 7.6 + 12.2 - 0
                if i >= n: x = 85 - (8 - i) * 7.6
                s = rect(x, y - 5, 6.4, 10, g if i == n - 1 else (wh if i < n else P['metal_l']), sw=1); d.add(s)
                if i == n - 1: d.emit.append(s); Gl(d, x + 3.2, y, 8, g, .6)
    else:
        A(d, plate_d(3, 3, 90, 90, st, 13), _M(d), 2.8)
        for y in (13, 45, 79): Bar(d, 26, y, 80, y, COPPER, 3.2)
        Bar(d, 13, 13, 26, 13, COPPER, 3.2); Bar(d, 13, 13, 13, 30, COPPER, 3.2); Bar(d, 13, 66, 13, 79, COPPER, 3.2); Bar(d, 13, 79, 26, 79, COPPER, 3.2)
        for i, x in enumerate((30, 53, 76)):
            for j, y in enumerate((29, 62)):
                lvl = (.9, .62, .4)[(i + j) % 3]
                R(d, x - 2.2, y - 16, 4.4, 5, COPPER, sw=1); R(d, x - 2.2, y + 11, 4.4, 5, COPPER, sw=1)
                O(d, x, y, 11.4, _ML(d), 2); O(d, x, y, 8, P['metal_d'], 1.2)
                Lit(d, path(_arc(x, y, 8, -90, -90 + 359 * lvl), 'none', sw=2.6, stroke=g)); O(d, x, y, 3.4, _M(d), 1); Dot(d, x, y, 1.3, g, .5)
                Gl(d, x, y, 13, g, .35)
        A(d, plate_d(6.4, 30, 13.2, 36, st, 4), _cl(d, st.p2), 1.8)
        stripes(d, '<rect x="7.6" y="31.4" width="10.8" height="3.4"/>', 7.6, 31.4, 10.8, 3.4, st.p1, INK, step=3)
        R(d, 11.4, 38, 3.2, 11, '#1a1310', sw=.8); Bar(d, 13, 40, 13, 45.4, P['cream'], 2); O(d, 13, 39.6, 2.2, P['weapon'], .9)
        O(d, 13, 57.6, 4.4, P['cream'], 1.2); L(d, 13, 57.6, 15.6, 55, P['weapon'], 1.1)
        rivets(d, [(48, 5.8), (89.6, 48), (48, 90.2)], r=1.2)
    damage(d, 75, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


PARTS.update({'shield_capital': own_shield_capital, 'cargo_hold_capital': own_cargo_capital, 'capacitor_bank': own_capacitor_bank})


# ================================================================ 4. BÖLÜM: KEHRİBAR BÜYÜK PARÇALARI (ağır sanayi: kiriş, piston, tank, şalter, şerit)
BRASS = '#c8a040'
def _bell(d, xt, xm, cy, ht, hm, ribs=(.3, .6), fl=None, em=None):
    """Sola açılan çan lüle: boğaz (xt, yarı ht) → ağız (xm, yarı hm); takviye kaburgaları, kararmış ağız, alev."""
    fl = fl or P['flame']; em = em or P['ember']; xq = xm + (xt - xm) * .42; hq = hm - (hm - ht) * .2
    G(d, [(xt, cy - ht), (xq, cy - hq), (xm, cy - hm), (xm, cy + hm), (xq, cy + hq), (xt, cy + ht)], _ML(d), 2.4)
    for t in ribs:
        x = xt + (xm - xt) * t; h = ht + (hq - ht) * min(1, t / .58) if t < .58 else hq + (hm - hq) * (t - .58) / .42
        L(d, x, cy - h, x, cy + h, INK, 1.5); L(d, x + 1.2, cy - h + 1.5, x + 1.2, cy + h - 1.5, P['metal_ll'], .8, .7)
    E(d, xm + hm * .09, cy, hm * .1, hm * .9, '#140f0d', 1.2)
    d.emit.append(_ell(xm + hm * .09, cy, hm * .085, hm * .84, fl, 0, extra='opacity="0.92"'))
    d.emit.append(f'<ellipse cx="{f(xm + hm * .2)}" cy="{f(cy)}" rx="{f(hm * .5)}" ry="{f(hm * .95)}" fill="{d.glow(em, .8)}"/>')
def _tank(d, x, y, w, h, st, band=True):
    R(d, x, y, w, h, _cl(d, P['cream']), rx=min(w, h) / 2.0, sw=1.9)
    if band:
        if h > w: R(d, x, y + h * .3, w, 2.6, st.p1, sw=.7); R(d, x, y + h * .66, w, 1.6, P['metal_d'], sw=0)
        else: R(d, x + w * .3, y, 2.6, h, st.p1, sw=.7); R(d, x + w * .66, y, 1.6, h, P['metal_d'], sw=0)
    d.add(line(x + w * .24, y + h * .16, x + w * (.24 if h > w else .7), y + h * (.5 if h > w else .16), '#ffffff', 1.4, .6))
def _spiral(d, x, y, r):
    O(d, x, y, r, _ML(d), 2); O(d, x, y, r * .68, P['metal_d'], 1.2)
    for a in range(0, 360, 60): A(d, f'M{f(x)},{f(y)} Q{f(_cs(a + 40, r * .4, x, y)[0])},{f(_cs(a + 40, r * .4, x, y)[1])} {f(_cs(a, r * .64, x, y)[0])},{f(_cs(a, r * .64, x, y)[1])}', sw=1, stroke=P['metal_ll'])
    O(d, x, y, r * .2, P['metal_ll'], .9)
def _hz(d, x, y, w, h, st, step=4): stripes(d, f'<rect x="{f(float(x))}" y="{f(float(y))}" width="{f(float(w))}" height="{f(float(h))}"/>', x, y, w, h, st.p1, INK, step=step)
def _dart(d, x, y, s, rot=0.0, st=None):
    tr = f'transform="translate({f(float(x))} {f(float(y))}) rotate({f(float(rot))}) scale({f(float(s))})"'
    g_ = poly([(-9, -6), (-3, -2.4), (-3, 2.4), (-9, 6), (-7, 0)], P['metal_d'], sw=1.2) + poly([(-6, -3.4), (10, 0), (-6, 3.4), (-3.4, 0)], _ML(d), sw=1.3)
    if st: g_ += rect(-2, -1, 4.6, 2, st.p1, sw=.5)
    d.add(f'<g {tr}>{g_}</g>')

def kb_siege(st):
    """Demiryolu topu: perçinli kazamat, eğimli zırh maskesi, mermi tablasında pirinç mermi, çemberli kalın namlu, yan delikli ağız freni."""
    W, H = 4 * C, 2 * C; d = Doc(W, H); cy = 32
    for sg in (-1, 1):
        y = cy + sg * 21
        R(d, 30, y - 4.5, 44, 9, _ML(d), rx=2, sw=1.8); R(d, 74, y - 2.2, 22, 4.4, P['metal_ll'], rx=1, sw=1.1); R(d, 94, y - 3.6, 4.6, 7.2, P['metal_d'], sw=1.1)
        for x in (38, 50, 62): L(d, x, y - 4.5, x, y + 4.5, INK, 1)
    G(d, [(62, 21.2), (84, 23.4), (84, 40.6), (62, 42.8)], _ML(d), 2)
    for x in (66, 72.5, 79): R(d, x, 20.8 + (x - 62) * .09, 3, 22.4 - (x - 62) * .18, P['metal_d'], sw=.9)
    R(d, 84, 25.4, 21, 13.2, _M(d), sw=1.8); L(d, 86, 28, 103, 28, P['metal_ll'], 1, .7)
    R(d, 104, 20.8, 12, 22.4, _ML(d), rx=1, sw=1.9)
    for x in (106.4, 110.6):
        R(d, x, 22.6, 2.2, 6, '#140f0d', sw=.5); R(d, x, 35.4, 2.2, 6, '#140f0d', sw=.5)
    A(d, plate_d(3, 5, 50, 54, st, 8), _M(d), 2.8)
    G(d, [(46, 7), (62, 18), (62, 46), (46, 57), (40, 32)], _AR(d), 2.2); L(d, 50, 14, 50, 50, P['armor_d'], 1.3); R(d, 53, 28, 5, 8, P['weapon'], sw=1.1)
    _hz(d, 6.4, 8.4, 30, 4, st)
    R(d, 8, 23.6, 27, 16.8, '#1d1714', rx=1, sw=1.5)
    G(d, [(10, 27.6), (26, 27.6), (32, 32), (26, 36.4), (10, 36.4)], _cl(d, BRASS), 1.2); R(d, 13, 27.6, 2.2, 8.8, COPPER, sw=.6); R(d, 21, 27.6, 1.4, 8.8, P['metal_d'], sw=0)
    R(d, 8, 45, 15, 7, _cl(d, st.p2), rx=1, sw=1.1); L(d, 10.4, 48.5, 20.6, 48.5, P['cream'], 1.2); Dot(d, 30, 48.6, 1.7, '#ffd27a')
    rivets(d, [(6.4, 16.4), (6.4, 55.4), (38, 55.6), (38, 16.4)], r=1.1)
    damage(d, 41, [(6, 8, 60, H - 16)], holes=1)
    return tier_trim(d, 4)

def kb_lance(st):
    """Hızlandırıcı köprüsü: arkada üç kondansatör tamburu, bakır bara, portal çerçevelerden geçen yalıtkanlı ışın çubuğu, uçta odak kafesi."""
    W, H = 6 * C, 2 * C; d = Doc(W, H); cy = 32; wl = P['weapon_l']
    for y in (10.4, 48.6): R(d, 46, y, 132, 5, _M(d), sw=1.6)
    for i in range(16): L(d, 50 + i * 8, 15.4, 54 + i * 8, 48.6, INK, .7, .28)
    Tube(d, 'M52,7 H170', P['cream'], 1.8); Tube(d, 'M52,57 H170', P['cream'], 1.8)
    R(d, 46, 29.2, 140, 5.6, '#140f0d', rx=1, sw=1.1); Lit(d, rect(47, 30.4, 138, 3.2, wl, sw=0))
    for i, x in enumerate((64, 92, 120, 148, 172)):
        hh = 27 - i * 2.2
        R(d, x - 2.6, cy - hh, 5.2, hh - 6.5, _ML(d), sw=1.4); R(d, x - 2.6, cy + 6.5, 5.2, hh - 6.5, _ML(d), sw=1.4)
        R(d, x - 3.8, cy - hh - 1.6, 7.6, 4, st.p1, sw=1); R(d, x - 3.8, cy + hh - 2.4, 7.6, 4, st.p1, sw=1)
        R(d, x - 1.7, cy - 6.5, 3.4, 13, P['cream'], rx=1.2, sw=.9); Gl(d, x, cy, 9, wl, .45)
    for sg in (-1, 1):
        G(d, [(176, cy + sg * 3), (188, cy + sg * 9), (190, cy + sg * 7), (180, cy + sg * 1.6)], _ML(d), 1.3)
    _hot(d, 187, cy, 12, wl, .9)
    A(d, plate_d(3, 3, 46, 58, st, 8), _M(d), 2.8)
    for i, y in enumerate((14, 32, 50)):
        R(d, 7, y - 7, 37, 14, _ML(d), rx=3, sw=1.8)
        for x in (11, 36): R(d, x, y - 7.6, 3, 15.2, COPPER, sw=.8)
        R(d, 17, y - 3, 16, 6, '#10202a', rx=1, sw=.9); Lit(d, rect(18, y - 2, 14 * (.9, .65, .4)[i], 4, wl, sw=0))
    Bar(d, 44, 14, 50, 29.4, COPPER, 2.6); Bar(d, 44, 50, 50, 34.6, COPPER, 2.6); Gl(d, 26, 32, 24, wl, .4)
    rivets(d, [(5.6, 6), (5.6, 58), (46.4, 6), (46.4, 58)], r=1)
    damage(d, 43, [(6, 8, 110, H - 16)], holes=2)
    return tier_trim(d, 5)

def kb_turret_siege(st):
    """Barbet üstünde köşeli kule evi: üç namlu (körük + ağız), iki yana uzanan telemetre kolları, dönüş alanı şeridi, mühimmat kapakları."""
    W = 4 * C; d = Doc(W, W); c = 64.0
    A(d, plate_d(3, 3, 122, 122, st, 16), _M(d), 2.8)
    O(d, c, c, 55, P['metal_d'], 2.2)
    for i in range(24):
        if i % 2: G(d, [_cs(i * 15, 50.4, c, c), _cs(i * 15, 54.6, c, c), _cs(i * 15 + 15, 54.6, c, c), _cs(i * 15 + 15, 50.4, c, c)], st.p1, .5)
    O(d, c, c, 49.6, _MD(d), 1.8); rivets(d, [_cs(a, 45.6, c, c) for a in range(0, 360, 30)], r=1.2)
    for sg in (-1, 1):
        R(d, 50, c + sg * 33 - 9, 9, 18, _M(d), sw=1.6); O(d, 54.5, c + sg * 40, 3.6, _glass(d), 1.2); d.emit.append(circ(54.5, c + sg * 40, 1.4, '#bfe0ff', sw=0))
    for y in (48, 64, 80):
        R(d, 86, y - 3.8, 30, 7.6, _ML(d), sw=1.6); R(d, 113, y - 5, 8, 10, _M(d), rx=1, sw=1.5); R(d, 115, y - 3, 2, 6, '#140f0d', sw=.4)
        G(d, [(84, y - 6.4), (93, y - 4.4), (93, y + 4.4), (84, y + 6.4)], _cl(d, P['cream']), 1.2); L(d, 87, y - 5.4, 87, y + 5.4, INK, .7, .5); L(d, 90, y - 4.8, 90, y + 4.8, INK, .7, .5)
    G(d, [(32, 38), (68, 30), (88, 42), (88, 86), (68, 98), (32, 90), (24, 64)], _AR(d), 2.6)
    A(d, 'M40,44 L66,38 L80,46 V82 L66,90 L40,84 Z', sw=1.1, stroke=P['armor_d'])
    for y in (52, 68):
        R(d, 44, y, 13, 9.6, _M(d), rx=1, sw=1.3); L(d, 44, y + 2, 44, y + 7.6, P['metal_ll'], 1.6); L(d, 51, y + 4.8, 54.6, y + 4.8, INK, 1.1)
    _hz(d, 62, 58, 14, 4, st); _hz(d, 62, 66, 14, 4, st); O(d, 34, 64, 3.6, P['metal_d'], 1.2); Dot(d, 34, 64, 1.6, '#ffd27a')
    for y in range(100, 116, 4): L(d, 20, y, 27, y, P['metal_ll'], 1.1)
    L(d, 20, 98, 20, 116, INK, 1.2); L(d, 27, 98, 27, 116, INK, 1.2)
    damage(d, 45, [(14, 14, 100, 100)], holes=2)
    return tier_trim(d, 5)

def kb_colossus(st):
    """Roket deneme standı: kaburgalı dev çan, gimbal pistonları, iki küre tank, turbopompa çifti, yalıtımlı borular, dört ayar lülesi."""
    W = 5 * C; d = Doc(W, W); cy = 80.0
    for y in (13, 147): _bell(d, 74, 56, y, 4, 9, ribs=(.5,))
    A(d, plate_d(62, 4, 94, 152, st, 16), _M(d), 2.8)
    for (x1, y1, x2, y2) in ((68, 10, 150, 60), (68, 60, 150, 10), (68, 100, 150, 150), (68, 150, 150, 100)): L(d, x1, y1, x2, y2, P['metal_d'], 2.2, .8)
    _hz(d, 147, 22, 5, 116, st, step=5)
    for y in (38, 122):
        O(d, 118, y, 27, _cl(d, P['cream']), 2.2); A(d, _arc(118, y, 27, 160, 380), sw=2.6, stroke=st.p1); A(d, f'M{f(100.0)},{f(y - 14.0)} Q{f(106.0)},{f(y - 21.0)} {f(116.0)},{f(y - 22.0)}', sw=1.8, stroke='#ffffff', extra='opacity="0.6" stroke-linecap="round"')
        O(d, 118, y, 5, P['metal_d'], 1.3); rivets(d, [_cs(a, 22, 118, y) for a in (20, 110, 200, 290)], r=1)
        Tube(d, f'M{f(96.0)},{f(y + (10 if y < cy else -10))} Q84,{f(y + (26 if y < cy else -26))} 86,{f(cy + (-13 if y < cy else 13))}', P['cream'], 3.4)
    _spiral(d, 86, cy, 14); _spiral(d, 108, cy, 8.6); Tube(d, 'M98,80 H102', COPPER, 2.6)
    R(d, 126, 70, 16, 20, _cl(d, st.p2), rx=1, sw=1.6)
    for y in (74, 80, 86): Dot(d, 134, y, 1.3, ('#9ff0a0', '#ffd27a', '#ffd27a')[(y - 74) // 6], .5)
    _bell(d, 76, 4, cy, 15, 64, ribs=(.22, .42, .58, .8))
    for sg in (-1, 1):
        Bar(d, 80, cy + sg * 40, 50, cy + sg * 37, P['metal_ll'], 3.4); O(d, 80, cy + sg * 40, 4, P['metal_d'], 1.4); O(d, 50, cy + sg * 37, 3, P['metal_d'], 1.2)
    rivets(d, [(66, 8), (152, 8), (66, 152), (152, 152)], r=1.3)
    damage(d, 47, [(66, 14, 84, 132)], holes=2)
    return tier_trim(d, 5)

def kb_thruster(st, n):
    """n=2: tek gimballi çan + yakıt tankı. n=3: ısı kalkanlı ikiz çan, ortada turbopompa, egzoz bacaları."""
    W = n * C; d = Doc(W, W)
    if n == 2:
        A(d, plate_d(26, 3, 35, 58, st, 8), _M(d), 2.6)
        _tank(d, 41, 8, 15, 48, st); O(d, 33.4, 52, 3.4, P['cream'], 1.1); L(d, 33.4, 52, 35.4, 50.2, P['weapon'], 1)
        Tube(d, 'M41,32 H31', COPPER, 2.2)
        _bell(d, 31, 3, 32, 6.4, 22, ribs=(.34, .66))
        for sg in (-1, 1): Bar(d, 34, 32 + sg * 19, 19, 32 + sg * 15.6, P['metal_ll'], 2); O(d, 34, 32 + sg * 19, 2.4, P['metal_d'], 1)
        _hz(d, 28, 5.4, 11, 3, st, step=3)
    else:
        A(d, plate_d(40, 3, 53, 90, st, 12), _M(d), 2.8)
        _tank(d, 75, 24, 14, 48, st)
        for y in (13, 83): O(d, 70, y, 5, '#140f0d', 1.5); Gl(d, 70, y, 6, P['ember'], .6)
        for cy in (26, 70): _bell(d, 45, 3, cy, 7, 21, ribs=(.3, .56, .8))
        R(d, 39, 5, 6, 86, P['metal_d'], sw=1.4); _hz(d, 40.2, 8, 3.6, 80, st, step=4)
        _spiral(d, 59, 48, 12.6)
        Tube(d, 'M59,35.6 Q58,26 46,26', P['cream'], 2.6); Tube(d, 'M59,60.4 Q58,70 46,70', P['cream'], 2.6); Tube(d, 'M71.4,48 H75', COPPER, 2.4)
        rivets(d, [(50, 7), (50, 89), (89, 7), (89, 89)], r=1.1)
    damage(d, 49 + n, [(W * .44, 6, W * .5, W - 12)], holes=1)
    return tier_trim(d, 3 if n == 2 else 4)

def kb_reactor_capital(st):
    """Basınç kabı: cıvatalı kapak, sekiz kontrol çubuğu başlığı, gözetleme camı, köşelerde dört ısı eşanjörü ve bakır devreler, gösterge paneli."""
    W = 4 * C; d = Doc(W, W); c = 64.0; RG = P['reactor_glow']; RC = P['reactor']
    A(d, plate_d(3, 3, 122, 122, st, 16), _M(d), 2.8)
    _hz(d, 34, 6.6, 60, 4, st); _hz(d, 34, 117.4, 60, 4, st)
    for (x, y) in ((21, 21), (107, 21), (21, 107), (107, 107)):
        Bar(d, x + (c - x) * .2, y + (c - y) * .2, x + (c - x) * .46, y + (c - y) * .46, COPPER, 3.6)
        O(d, x, y, 13.4, _cl(d, P['cream']), 2); O(d, x, y, 8.4, P['metal_d'], 1.2)
        for a in (45, 135): L(d, *_cs(a, 8, x, y), *_cs(a + 180, 8, x, y), P['metal_ll'], 1.1)
        Dot(d, x, y, 1.6, RG, .5)
    O(d, c, c, 41, _MD(d), 2.4); O(d, c, c, 36, _ML(d), 2); rivets(d, [_cs(a, 38.6, c, c) for a in range(0, 360, 20)], r=1.1)
    O(d, c, c, 28, _M(d), 1.6)
    for i, a in enumerate(range(0, 360, 45)):
        x, y = _cs(a + 22.5, 20, c, c); O(d, x, y, 4.8, P['metal_d'], 1.3)
        if i % 3 != 2: Lit(d, circ(x, y, 2.6, RG, sw=.7)); Gl(d, x, y, 6, RG, .5)
        else: O(d, x, y, 2.6, P['metal_ll'], .7)
    O(d, c, c, 11, '#10180c', 2); O(d, c, c, 8, d.radial('#ffffff', RC, RG), 1.2)
    d.emit.append(circ(c, c, 7.4, RG, sw=0, extra='opacity="0.9"')); Gl(d, c, c, 34, RG, .7)
    R(d, 51, 104.6, 26, 10, _cl(d, st.p2), rx=1, sw=1.5)
    for x in (56, 64, 72): O(d, x, 109.6, 2.8, P['cream'], .9); L(d, x, 109.6, x + 1.6, 108, P['weapon'], .9)
    damage(d, 51, [(14, 14, 100, 100)], holes=2)
    return tier_trim(d, 4)

def kb_reactor_core(st):
    """Santral: üç basınç kabı, ortada türbin salonu, buhar boruları, iki soğutma kulesi, pencereli kumanda binası, dışa çıkan baralar."""
    W = 5 * C; d = Doc(W, W); RG = P['reactor_glow']; RC = P['reactor']
    A(d, plate_d(3, 3, 154, 154, st, 18), _M(d), 2.8)
    Bar(d, 8, 80, 40, 80, COPPER, 3.6); Bar(d, 120, 80, 152, 80, COPPER, 3.6)
    for (x, y, tx, ty) in ((44, 40, 56, 62), (116, 40, 104, 62), (80, 128, 80, 98)):
        Tube(d, f'M{x},{y} L{tx},{ty}', P['cream'], 4.4)
    for (x, y) in ((44, 38), (116, 38), (80, 128)):
        O(d, x, y, 24, _MD(d), 2.4); O(d, x, y, 19.6, _ML(d), 1.9); rivets(d, [_cs(a, 21.8, x, y) for a in range(0, 360, 30)], r=1)
        for a in range(0, 360, 60): O(d, *_cs(a, 13, x, y), 2.6, P['metal_d'], .9)
        O(d, x, y, 8, '#10180c', 1.7); O(d, x, y, 5.6, d.radial('#ffffff', RC, RG), 1); d.emit.append(circ(x, y, 5.2, RG, sw=0, extra='opacity="0.9"')); Gl(d, x, y, 24, RG, .6)
    R(d, 40, 62, 80, 36, _ML(d), rx=2, sw=2.2); _hz(d, 41.4, 63.4, 77.2, 3.4, st); _hz(d, 41.4, 93.2, 77.2, 3.4, st)
    for i in range(1, 10): L(d, 40 + i * 8, 68, 40 + i * 8, 92, INK, .9, .4)
    for x in (58, 80, 102): _spiral(d, x, 80, 7.4)
    for (x, y) in ((30, 124), (130, 124)):
        O(d, x, y, 19, _cl(d, P['cream']), 2.2); O(d, x, y, 13, '#1a1310', 1.6); d.add(circ(x, y, 16, 'none', sw=.9, stroke=P['metal_d']))
        d.emit.append(circ(x, y, 10, '#e8fff0', sw=0, extra='opacity="0.3"')); d.emit.append(circ(x - 2, y - 2, 5, '#ffffff', sw=0, extra='opacity="0.3"')); Gl(d, x, y, 22, '#e8fff0', .3)
    R(d, 62, 9, 36, 13, _cl(d, st.p2), rx=1, sw=1.7)
    for i in range(5): Lit(d, rect(65 + i * 6.4, 12.6, 4.4, 5, '#9fe8ff', sw=.6))
    rivets(d, [(8, 8), (152, 8), (8, 152), (152, 152)], r=1.4)
    damage(d, 53, [(16, 16, 128, 128)], holes=3)
    return tier_trim(d, 5)

def kb_hangar_capital(st):
    """Uçuş güvertesi: mekikli katapult rayı, şeritli asansör platformu, balıksırtı park etmiş dronlar, tutucu teller, radarlı kumanda adası."""
    W = 4 * C; d = Doc(W, W)
    A(d, plate_d(3, 3, 122, 122, st, 14), _M(d), 2.8); R(d, 9, 9, 110, 110, '#231e1a', rx=1, sw=2)
    R(d, 14, 26, 100, 4.4, '#0f0c0a', sw=1)
    for x in range(18, 110, 8): L(d, x, 28.2, x + 4, 28.2, P['cream'], 1, .55)
    for x in range(18, 112, 12): d.emit.append(circ(x, 21, .9, '#ffd27a', sw=0)); d.emit.append(circ(x, 35.4, .9, '#ffd27a', sw=0)); d.add(circ(x, 21, .9, '#ffd27a', sw=.4)); d.add(circ(x, 35.4, .9, '#ffd27a', sw=.4))
    _dart(d, 56, 28.2, 1.5, 0, st); R(d, 76, 24.4, 8, 8, _cl(d, st.p1), sw=1.2); d.emit.append(_ell(41, 28.2, 2, 3, '#9fe8ff', 0, extra='opacity="0.8"'))
    for y in (44, 49, 54): L(d, 14, y, 60, y, P['metal_ll'], .9, .8)
    for x in (14, 60): R(d, x - 1.6, 42, 3.2, 14, P['metal_d'], sw=.9)
    R(d, 66, 44, 48, 48, _ML(d), sw=2)
    for (x, y, w, h) in ((67.4, 45.4, 45.2, 3.6), (67.4, 87, 45.2, 3.6), (67.4, 49, 3.6, 38), (109, 49, 3.6, 38)): _hz(d, x, y, w, h, st)
    R(d, 73, 51, 34, 34, '#2c2622', sw=1.2); A(d, 'M73,51 L107,85 M107,51 L73,85', sw=.8, stroke=P['metal'], extra='opacity="0.5"')
    _dart(d, 90, 68, 1.7, -90, st)
    for i in range(3): _dart(d, 22 + i * 15, 70 + i * 2, 1.15, -62, st)
    L(d, 13, 88, 60, 94, P['cream'], 1, .5)
    R(d, 12, 99, 44, 17, _cl(d, st.p2), rx=1, sw=1.8)
    for i in range(5): Lit(d, rect(15.4 + i * 6.4, 107.6, 4.4, 5, '#9fe8ff', sw=.6))
    O(d, 48, 104, 5, _MD(d), 1.4); Bar(d, 44, 102, 52, 106, P['metal_ll'], 1.6); Dot(d, 48, 104, 1.1, '#ffd27a', .5)
    A(d, 'M98,100 H106 L100,114', sw=3.4, stroke=P['cream'], extra='opacity="0.75" stroke-linecap="round"')
    rivets(d, [(6.4, 6.4), (121.6, 6.4), (121.6, 121.6)], r=1.2)
    damage(d, 55, [(14, 14, 100, 100)], holes=2)
    return tier_trim(d, 4)

def kb_silo(st):
    """Dikey fırlatma hücreleri: iki sıra menteşeli kapak (ikisi açık, füze burnu görünür), ortada ızgaralı egzoz kanalı."""
    W = 3 * C; d = Doc(W, W); wl = P['weapon_l']
    A(d, plate_d(3, 3, 90, 90, st, 12), _M(d), 2.8)
    R(d, 42, 7, 12, 79, '#140f0d', sw=1.6); d.emit.append(rect(43.4, 10, 9.2, 73, P['ember'], sw=0, extra='opacity="0.28"'))
    for y in range(11, 84, 5): L(d, 43, y, 53, y, P['metal_l'], 1.2)
    for ci, x in enumerate((10, 58)):
        for j in range(4):
            y = 7.6 + j * 20
            if (ci, j) in ((0, 1), (1, 2)):
                R(d, x, y, 28, 17, '#1d1714', sw=1.5); O(d, x + 14, y + 8.5, 6.4, _WP(d), 1.4); O(d, x + 14, y + 8.5, 2.4, P['cream'], .8); Gl(d, x + 14, y + 8.5, 9, wl, .5)
                hx = x - 3.4 if ci == 0 else x + 27.4; R(d, hx, y - .6, 4, 18.2, _ML(d), sw=1.2); d.emit.append(circ(x + (25 if ci == 0 else 3), y + 3, .9, '#ffd27a', sw=0))
            else:
                R(d, x, y, 28, 17, _ML(d), rx=1, sw=1.6); R(d, x - 1.2 if ci == 0 else x + 26.2, y + 2, 3, 13, P['metal_d'], sw=.9)
                L(d, x + (20 if ci == 0 else 8), y + 5.4, x + (20 if ci == 0 else 8), y + 11.6, INK, 1.4); R(d, x + (5 if ci == 0 else 15), y + 6.4, 8, 4.2, P['cream'], sw=.6)
                for q in range(j + 1): L(d, x + (6.2 if ci == 0 else 16.2) + q * 1.7, y + 7.2, x + (6.2 if ci == 0 else 16.2) + q * 1.7, y + 9.8, INK, .7)
    _hz(d, 10, 87, 76, 3, st, step=4); rivets(d, [(6.4, 48), (89.6, 48), (48, 5.6)], r=1.1)
    damage(d, 57, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


def _kb(name, fn): PARTS[name] = _or_kb(name, fn)
for _n, _f in (('siege_cannon', kb_siege), ('spinal_lance', kb_lance), ('turret_siege', kb_turret_siege), ('engine_colossus', kb_colossus),
               ('thruster_large', lambda st: kb_thruster(st, 2)), ('thruster_capital', lambda st: kb_thruster(st, 3)),
               ('reactor_capital', kb_reactor_capital), ('reactor_core', kb_reactor_core), ('hangar_capital', kb_hangar_capital), ('missile_silo', kb_silo)):
    _kb(_n, _f)


# ================================================================ 5. BÖLÜM: ROL MODÜLLERİ (eski "levha + ortada simge" düzeninin yerine)
GOLD, GREEN, CYAN, TEALC, ORNG = '#ffd45a', '#9be06a', '#9ff0ff', '#7fe0c8', '#ffb060'
def _cc(st, col): return {'kul': P['weapon_l'], 'orgu': P['accent']}.get(st.key, col)
def _MN(d): return d.cel(P['mining'], P['mining_glow'], P['mining_d'])
def _slab(d, W, H, sw=2.3):
    """Kül taş levhası (yalnız Kül çizimlerinde ortak zemin)."""
    G(d, [(W * .2, 3), (W - 4.6, 3), (W - 2.4, H * .26), (W - 2.4, H - 7), (W - 7, H - 3), (4.4, H - 3), (2.4, H * .76), (2.4, H * .24)], _M(d), sw)
    G(d, [(W - 4.6, 3), (W - 2.4, H * .26), (W - 2.4, H - 7), (W - 6.4, H * .66), (W - 7.6, H * .28)], P['metal_d'], 1)
def _scrap(d, W, H, sw=2.3, seed=1):
    rnd = random.Random(seed); j = lambda: rnd.uniform(-1.2, 1.2)
    G(d, [(3 + j(), 5 + j()), (W * .45, 3 + j()), (W - 3 + j(), 5.4 + j()), (W - 2.6 + j(), H - 5 + j()), (W * .5, H - 3 + j()), (3.4 + j(), H - 4.6 + j())], _M(d), sw)
def _black(d, W, H, sw=2.4): R(d, 3, 3, W - 6, H - 6, P['metal'], sw=sw)

def own_prospector(st):
    """Cevher arayıcı: Kehribar karot sondajı, Mavi prizma tayfölçer, Korsan kazma + külçe, Orun kök duyargaları, Kül damarlı yarık taş, Sayıcılar numune ızgarası."""
    d = Doc(C, C); k = st.key; g = _cc(st, P['mining_glow'])
    if k == 'mavi':
        O(d, 16, 16, 13, _WH(d), 2.2); O(d, 16, 16, 10, '#18222e', 1.3)
        G(d, [(16, 8.6), (22.6, 21), (9.4, 21)], _glass(d, '#8fb8e8', '#ffffff', '#4a6a9a'), 1.3)
        d.emit.append(line(6.4, 17, 12.6, 15.4, '#ffffff', 1.2)); d.add(line(6.4, 17, 12.6, 15.4, '#ffffff', 1.2))
        for i, col in enumerate(('#ff8a7a', '#ffd45a', g)):
            s = line(19.6, 14.6 + i * 1.6, 26, 12.4 + i * 3.4, col, 1.1); d.add(s); d.emit.append(s)
        Dot(d, 16, 24.4, 1, g, .5)
    elif k == 'korsan':
        _scrap(d, C, C, seed=402)
        Bar(d, 7, 25, 24, 8, P['cargo_l'], 1.8); A(d, 'M17,5.4 Q25,6 28,13.6', sw=3.6); A(d, 'M17,5.4 Q25,6 28,13.6', sw=1.8, stroke=P['metal_ll'])
        Bar(d, 9, 9, 19, 19, P['cargo_l'], 1.6); R(d, 5.4, 5.4, 6.4, 5, P['metal_ll'], sw=1.1, extra='transform="rotate(45 8.6 7.9)"')
        s = poly([(19, 22), (23.6, 20.4), (26.6, 23.6), (24.4, 27.4), (20, 26.6)], g, sw=1); Lit(d, s); Gl(d, 23, 24, 6, g, .6)
    elif k == 'orun':
        for dd, (x, y) in (('M16,12 C10,15 7,20 6,26', (6, 26)), ('M16,12 C14,18 13,23 13.6,28', (13.6, 28)), ('M16,12 C18,18 20,23 19.6,28', (19.6, 28)), ('M16,12 C22,15 25,20 26.6,25', (26.6, 25))):
            Tube(d, dd, P['metal_ll'], 1.5); Dot(d, x, y, 1.3, g, .55)
        E(d, 16, 10.6, 9.4, 7, _M(d), 2.1); E(d, 16, 10.4, 4.4, 3, _MN(d), 1.2); d.add(circ(14.8, 9.6, .8, '#ffffff', sw=0))
    elif k == 'kul':
        G(d, [(4, 12), (13, 4), (15, 12), (12, 20), (14.6, 28), (6, 26), (3, 19)], _M(d), 2.1); G(d, [(18, 4), (27, 8), (29, 20), (24, 28), (17.6, 27), (15.4, 20), (18.4, 12)], _ML(d), 2.1)
        _pl(d, [(15, 5), (16.8, 12), (13.8, 20), (16, 28)], INK, 3, emit=False); _pl(d, [(15, 5), (16.8, 12), (13.8, 20), (16, 28)], g, 1.5); Gl(d, 15.6, 16, 9, g, .6)
        for (x, y) in ((8, 8), (25, 25.6)): G(d, [(x - 1.6, y), (x, y - 1.8), (x + 1.8, y + .4), (x, y + 1.6)], P['metal_ll'], .6)
    elif k == 'orgu':
        _black(d, C, C)
        for i in range(4):
            for j in range(4):
                v = (i * 5 + j * 3) % 7; hot = (i, j) == (2, 1)
                s = rect(5.8 + i * 5.3, 5.8 + j * 5.3, 4.2, 4.2, g if hot else (P['weapon'], P['weapon_d'], P['metal_ll'], P['metal_l'])[v % 4], sw=0); d.add(s)
                if hot: d.emit.append(s); Gl(d, 7.9 + i * 5.3, 7.9 + j * 5.3, 6, g, .7)
    else:
        G(d, _ngon(16, 16, 13.6, 6, 30), _M(d), 2.3)
        for a in (90, 210, 330): Bar(d, 16, 16, *_cs(a, 11.4, 16, 16), P['metal_ll'], 1.8); O(d, *_cs(a, 11.4, 16, 16), 1.7, P['metal_d'], .9)
        O(d, 16, 16, 6.2, _MD(d), 1.6); O(d, 16, 16, 4, _MN(d), 1.1); A(d, 'M13.4,16.6 Q16,12.6 18.6,15.4 Q16.6,18.8 14.6,17', sw=.9); Gl(d, 16, 16, 7, g, .5)
        for i, col in enumerate(('#b07a4a', '#6fd3e0', g)): R(d, 21.6 + i * 2.6, 3.8, 2, 5.4, col, rx=.8, sw=.6)
    damage(d, 402, [(4, 4, C - 8, C - 8)], holes=0)
    return tier_trim(d, 2)

def own_xeno(st):
    """Çözücü: Kehribar delikli şerit makinesi, Mavi şifre halkaları, Korsan mengenede çalıntı tablet, Orun sarmal kabuk, Kül rün taşı, Sayıcılar ikili matris."""
    d = Doc(C, C); k = st.key; g = _cc(st, TEALC)
    if k == 'mavi':
        O(d, 16, 16, 13.2, _WH(d), 2.2)
        for r_, a0 in ((10.2, 10), (7, 50), (3.8, 0)):
            d.add(circ(16, 16, r_, 'none', sw=2.6)); d.add(circ(16, 16, r_, 'none', sw=1.3, stroke=(st.p1, P['metal_l'], g)[(int(r_) // 3) % 3]))
            for a in range(a0, 360 + a0, 60 if r_ > 5 else 120): L(d, *_cs(a, r_ - 1.3, 16, 16), *_cs(a, r_ + 1.3, 16, 16), INK, .9)
        Dot(d, 16, 16, 1.5, g); Dot(d, *_cs(-40, 10.2, 16, 16), .9, g, .5)
    elif k == 'korsan':
        _scrap(d, C, C, seed=408)
        R(d, 4.6, 9, 4, 14, P['metal_ll'], sw=1.2); R(d, 23.4, 9, 4, 14, P['metal_ll'], sw=1.2); Bar(d, 2.6, 16, 5, 16, P['metal_d'], 1.6); Bar(d, 27, 16, 29.6, 16, P['metal_d'], 1.6)
        G(d, [(9, 8), (23, 9), (22.4, 24), (9.6, 23)], '#0f1a18', 1.6)
        for i, y in enumerate((11.6, 15, 18.4)):
            s = line(11.4, y, 20.6 - (i % 2) * 3.4, y + .3, g, 1.1); d.add(s); d.emit.append(s)
        L(d, 18, 9, 14, 23.6, INK, .8); Tube(d, 'M22,22 Q27,27 20,29', P['weapon_l'], 1.1); Gl(d, 16, 16, 8, g, .4)
    elif k == 'orun':
        E(d, 16, 16.4, 13.2, 12, _M(d), 2.2)
        A(d, 'M16,16.4 c2.2,-1.6 4.6,.6 3.4,3 c-1.6,3 -6.6,2.6 -7.6,-1 c-1.2,-4.6 3.6,-8 8.2,-6.4 c5.4,2 6.6,8.6 3,12.4', sw=3)
        s = path('M16,16.4 c2.2,-1.6 4.6,.6 3.4,3 c-1.6,3 -6.6,2.6 -7.6,-1 c-1.2,-4.6 3.6,-8 8.2,-6.4 c5.4,2 6.6,8.6 3,12.4', 'none', sw=1.4, stroke=g); Lit(d, s)
        for a in (200, 240, 280): Dot(d, *_cs(a, 9.6, 16, 16.4), .8, P['weapon_l'], .5)
    elif k == 'kul':
        _slab(d, C, C)
        for i, pts_ in enumerate(([(8, 8), (8, 14), (11.6, 11)], [(14.6, 9), (18, 12), (14.6, 15), (18, 18)], [(22, 9), (25, 12), (22, 15)], [(9, 20), (12, 24), (9, 27)], [(16, 20), (16, 26), (20, 23)])):
            _pl(d, pts_, INK, 2.6, emit=False); _pl(d, pts_, g, 1.2)
        Gl(d, 15, 16, 12, g, .45)
    elif k == 'orgu':
        _black(d, C, C); wh = P['weapon']
        for j in range(5):
            for i in range(2):
                on = (j * 3 + i) % 3 != 0; d.add(rect(6 + i * 4.4, 5.8 + j * 4.2, 3.4, 3.2, wh if on else 'none', sw=.7, stroke=wh))
            hot = j == 2
            s = rect(19, 5.8 + j * 4.2, 3.4 + ((j * 2) % 3) * 2, 3.2, g if hot else wh, sw=0); d.add(s)
            if hot: d.emit.append(s); Gl(d, 22, 7.4 + j * 4.2, 6, g, .7)
        L(d, 15.4, 16, 17.6, 16, wh, 1)
    else:
        A(d, plate_d(3, 8, 26, 21, st, 5), _M(d), 2.3)
        G(d, [(9, 3), (23, 3), (23, 16), (9, 16)], _cl(d, P['cream']), 1.3)
        for (x, y) in ((11.4, 5.6), (15, 5.6), (20, 5.6), (13, 8.6), (18, 8.6), (11.4, 11.6), (16.6, 11.6), (20, 11.6)): d.add(circ(x, y, .8, INK, sw=0))
        R(d, 6, 14.6, 20, 4.4, P['metal_d'], rx=1, sw=1.1)
        for i in range(5): R(d, 6.6 + i * 3.9, 21.4, 2.9, 2.6, P['cream'], sw=.6)
        Dot(d, 24.6, 26, 1.1, g, .6); Lit(d, rect(7, 25.2, 11, 1.8, g, sw=0))
    damage(d, 408, [(4, 4, C - 8, C - 8)], holes=0)
    return tier_trim(d, 3)

def own_market(st):
    """Pazar bağlantısı: Kehribar fiyat panosu, Mavi uydu ağı küresi, Korsan eğri terazi, Orun spor düğümleri, Kül adak çanağı, Sayıcılar sayım sütunları."""
    d = Doc(C, C); k = st.key; g = _cc(st, GOLD)
    if k == 'mavi':
        O(d, 16, 16, 7.6, _WH(d), 2); A(d, 'M8.6,17 Q16,20.6 23.4,17', sw=1.5, stroke=st.p1); gloss(d, 11.6, 11, 4, 4)
        Ering(d, 16, 16, 13, 5.4, g, 1.1, -25, lit=True); Ering(d, 16, 16, 13, 5.4, P['armor_l'], 1.1, 40)
        for (a, rot) in ((20, -25), (200, -25), (110, 40)):
            T = _rot(16, 16, rot); x, y = T(math.cos(math.radians(a)) * 13, math.sin(math.radians(a)) * 5.4); Dot(d, x, y, 1.3, g, .6)
    elif k == 'korsan':
        _scrap(d, C, C, seed=411)
        Bar(d, 16, 6, 16, 26, P['metal_ll'], 1.6); Bar(d, 6, 11.6, 26, 8.4, P['cargo_l'], 1.6); R(d, 11, 25, 10, 3, P['metal_d'], sw=1)
        for (x, y0, y1) in ((6.6, 11.6, 19), (25.4, 8.6, 14)):
            L(d, x, y0, x - 3, y1, P['accent'], .8); L(d, x, y0, x + 3, y1, P['accent'], .8); A(d, f'M{f(x - 4.0)},{f(float(y1))} Q{f(float(x))},{f(y1 + 4.0)} {f(x + 4.0)},{f(float(y1))} Z', _ML(d), 1.2)
        Lit(d, circ(6.6, 18.4, 1.8, g, sw=.7)); Gl(d, 6.6, 18.4, 5, g, .6); O(d, 25.4, 13.6, 1.4, P['weapon'], .6)
    elif k == 'orun':
        nodes = ((16, 7), (7, 23), (25, 23))
        for i in range(3):
            a, b = nodes[i], nodes[(i + 1) % 3]; Tube(d, f'M{a[0]},{a[1]} Q16,17 {b[0]},{b[1]}', P['metal_ll'], 1.4)
            m = _bz(a, (16, 17), b, .5); Dot(d, m[0], m[1], 1, g, .6)
        for (x, y) in nodes: E(d, x, y, 5, 4.4, _M(d), 1.8); O(d, x, y, 2, g, .8); d.emit.append(circ(x, y, 1.6, g, sw=0))
        Gl(d, 16, 17, 12, g, .3)
    elif k == 'kul':
        G(d, [(4, 13), (28, 12), (25, 24), (20, 28), (11, 28), (7, 24)], _M(d), 2.2); E(d, 16, 13, 11.6, 4.6, '#120c10', 1.6)
        for (x, y) in ((11.6, 12.6), (16.4, 14), (20.6, 12.4), (15, 11.4)): Lit(d, _ell(x, y, 2.2, 1.3, g, .6)); Gl(d, x, y, 4, g, .5)
        _pl(d, [(8, 20), (11, 23), (10, 26)], g, .9); G(d, [(13, 3), (16, 7), (13.6, 8.6)], _ML(d), 1); G(d, [(20, 4), (21.6, 8.4), (18.6, 8)], _ML(d), 1)
    elif k == 'orgu':
        _black(d, C, C); wh = P['weapon']
        for i, n in enumerate((2, 3, 3, 5)):
            for j in range(n):
                hot = i == 3 and j == n - 1
                s = rect(5.8 + i * 5.4, 23 - j * 4.2, 4.2, 3.2, g if hot else wh, sw=0); d.add(s)
                if hot: d.emit.append(s); Gl(d, 7.9 + i * 5.4, 24.6 - j * 4.2, 6, g, .7)
    else:
        L(d, 24, 9, 27, 3.4, INK, 1.6); Dot(d, 27.2, 3.2, 1.1, g, .6)
        A(d, plate_d(3, 6, 26, 22, st, 5), _M(d), 2.3); R(d, 5.6, 8.6, 20.8, 13.6, '#16110c', rx=1, sw=1.1)
        for i, (w, up) in enumerate(((9, True), (6, False), (11, True))):
            y = 10.6 + i * 4.2; col = GREEN if up else P['weapon_l']
            s = rect(7, y, w, 2.2, g, sw=0); d.add(s); d.emit.append(s)
            t = poly([(21, y + (2.4 if up else -.2)), (22.8, y + (-.4 if up else 2.6)), (24.6, y + (2.4 if up else -.2))], col, sw=0); d.add(t); d.emit.append(t)
        O(d, 9, 25.4, 2, _cl(d, BRASS), .9); R(d, 13, 24.2, 11, 2.4, st.p1, sw=.6)
    damage(d, 411, [(4, 4, C - 8, C - 8)], holes=0)
    return tier_trim(d, 2)

def own_supply(st):
    """İkmal: Kehribar kayışlı palet, Mavi kapsül dağıtıcı, Korsan bidon + fişeklik, Orun besin tomurcukları, Kül kor küpleri, Sayıcılar paket küpleri."""
    d = Doc(C, C); k = st.key; g = _cc(st, GREEN)
    if k == 'mavi':
        O(d, 16, 16, 13.2, _WH(d), 2.2); O(d, 16, 16, 4, st.p1, 1.2)
        for i, a in enumerate((45, 135, 225, 315)):
            x, y = _cs(a, 7.8, 16, 16); E(d, x, y, 4.6, 3, _cl(d, '#5fa83a') if i != 2 else '#18222e', 1.2, rot=a + 90)
        Dot(d, 16, 16, 1.3, g, .6)
    elif k == 'korsan':
        _scrap(d, C, C, seed=420)
        for (x, col) in ((6, '#5f7a3a'), (14.6, P['weapon'])):
            R(d, x, 9, 7.6, 15, _cl(d, col), rx=1, sw=1.4); R(d, x + 4.4, 6.4, 3, 3.4, P['metal_d'], sw=.9); A(d, f'M{x + 1.4},{11} L{x + 6.2},{16} M{x + 6.2},{11} L{x + 1.4},{16}', sw=.8)
        for i in range(6): R(d, 23.4 + (i % 2) * .8, 6 + i * 3.6, 4, 2.4, _cl(d, BRASS), rx=.6, sw=.6)
        Dot(d, 8, 27, 1.1, g, .5)
    elif k == 'orun':
        Tube(d, 'M5,27 C10,22 22,22 27,27', P['metal_ll'], 2); Tube(d, 'M16,23.6 V17', P['metal_ll'], 1.6); Tube(d, 'M9,24.6 Q8,20 9.6,17', P['metal_ll'], 1.4); Tube(d, 'M23,24.6 Q24,20 22.4,17', P['metal_ll'], 1.4)
        for (x, y, r_) in ((16, 11, 6.4), (8.6, 13.6, 4.6), (23.4, 13.6, 4.6)):
            E(d, x, y, r_ * .86, r_, _cl(d, '#5fa83a'), 1.5); d.add(path(f'M{f(x - r_ * .4)},{f(y - r_ * .3)} Q{f(float(x))},{f(y - r_ * .8)} {f(x + r_ * .3)},{f(y - r_ * .5)}', 'none', sw=.9, stroke='#ffffff', extra='opacity="0.5"'))
        Gl(d, 16, 12, 9, g, .35)
    elif k == 'kul':
        for (x, y, s_) in ((10, 17, 1.0), (22, 19, .82)):
            G(d, [(x - 6 * s_, y - 5 * s_), (x + 6 * s_, y - 5.6 * s_), (x + 7.4 * s_, y + 3 * s_), (x + 4 * s_, y + 9.6 * s_), (x - 4.6 * s_, y + 9.6 * s_), (x - 7.4 * s_, y + 2 * s_)], (_M(d), _ML(d))[x > 16], 2)
            s = _ell(x, y - 5 * s_, 4.6 * s_, 1.8 * s_, g, .8); Lit(d, s); Gl(d, x, y - 5 * s_, 6 * s_, g, .6); _pl(d, [(x - 3 * s_, y), (x - 1 * s_, y + 3 * s_), (x - 2.6 * s_, y + 6 * s_)], g, .9)
    elif k == 'orgu':
        _black(d, C, C); wh = P['weapon']
        for i in range(3):
            for j in range(3):
                if (i, j) == (2, 2):
                    Lit(d, rect(7.4 + i * 6, 7.4 + j * 6, 5.2, 5.2, 'none', sw=1, stroke=g)); continue
                R(d, 7.4 + i * 6, 7.4 + j * 6, 5.2, 5.2, wh, sw=.7); L(d, 7.4 + i * 6, 10 + j * 6, 12.6 + i * 6, 10 + j * 6, INK, .7); L(d, 10 + i * 6, 7.4 + j * 6, 10 + i * 6, 12.6 + j * 6, INK, .7)
    else:
        R(d, 3, 24, 26, 5, _cl(d, P['cargo']), sw=1.6)
        for x in (5.6, 14, 22.4): R(d, x, 26.4, 4, 2.6, '#1d1714', sw=0)
        R(d, 5, 12, 12, 12, _cl(d, P['cargo_l']), sw=1.5); R(d, 17, 12, 10, 12, _cl(d, '#5f7a3a'), sw=1.5); R(d, 9, 3.6, 14, 8.4, _cl(d, P['cargo']), sw=1.5)
        R(d, 20, 15, 4, 6, P['cream'], sw=0); R(d, 19, 16.4, 6, 3.2, P['cream'], sw=0); d.emit.append(rect(20.6, 17.2, 2.8, 1.6, g, sw=0))
        Bar(d, 15, 3.6, 15, 24, st.p1, 1.3); rivets(d, [(7, 14), (11.6, 5.6)], r=.7)
    damage(d, 420, [(4, 4, C - 8, C - 8)], holes=0)
    return tier_trim(d, 2)

def own_rocket_pod(st):
    """Roket kovanı (+x): Kehribar zırhlı üç tüp, Mavi ikiz ince füze kapsülü, Korsan kayışlı uyumsuz demet, Orun saplı tohumlar, Kül kıymık demeti, Sayıcılar üç çubuk."""
    d = Doc(C, C); k = st.key; wl = P['weapon_l']
    if k == 'mavi':
        R(d, 3, 6, 22, 20, _WH(d), rx=9, sw=2.2); A(d, 'M5,20 Q14,25 23,20', sw=1.5, stroke=st.p1)
        for y in (11.6, 20.4):
            R(d, 9, y - 2, 17, 4, _ML(d), rx=2, sw=1.1); G(d, [(26, y - 2), (30, y), (26, y + 2)], _WP(d), 1); d.emit.append(circ(29, y, .8, wl, sw=0))
        Dot(d, 6.6, 16, 1, wl, .5)
    elif k == 'korsan':
        _scrap(d, 20, C, seed=424)
        for (y, ln, w, col) in ((8, 19, 4.4, P['metal_ll']), (13.4, 22, 3.6, P['weapon']), (18.6, 17, 5, P['metal_l']), (24.4, 21, 3.6, P['cargo_l'])):
            R(d, 7, y - w / 2, ln, w, _cl(d, col), sw=1.1); G(d, [(7 + ln, y - w / 2), (7 + ln + 3.4, y), (7 + ln, y + w / 2)], P['weapon'], .9); G(d, [(7, y - w / 2), (4.6, y - w / 2 - 1.4), (9, y - w / 2)], P['metal_d'], .6); d.emit.append(circ(7 + ln + 2.2, y, .8, P['weapon_l'], sw=0))
        Bar(d, 14, 5, 15, 27.6, P['accent'], 1.4); Bar(d, 20, 6, 20.6, 26.6, P['accent'], 1.2)
    elif k == 'orun':
        E(d, 8.6, 16, 6.6, 12, _M(d), 2.1)
        for (y, a) in ((8, -14), (16, 0), (24, 14)):
            T = _rot(10, y, a); Tube(d, f'M{f(T(0, 0)[0])},{f(T(0, 0)[1])} L{f(T(9, 0)[0])},{f(T(9, 0)[1])}', P['metal_ll'], 1.4)
            G(d, [T(8, -2.6), T(15, -3), T(20, 0), T(15, 3), T(8, 2.6)], _WP(d), 1.2); p_ = T(19, 0); d.emit.append(circ(p_[0], p_[1], .9, wl, sw=0)); Gl(d, p_[0], p_[1], 3.4, wl, .5)
    elif k == 'kul':
        G(d, [(3, 8), (12, 4), (16, 10), (16, 23), (11, 28), (4, 25)], _M(d), 2.2)
        for (y, ln, w) in ((9, 14, 2.6), (16, 17, 3.2), (23, 13, 2.6)):
            G(d, [(11, y - w), (12 + ln * .6, y - w * .7), (12 + ln, y), (12 + ln * .6, y + w * .7), (11, y + w)], (_ML(d), d.cel(P['metal_ll'], P['armor_l'], P['metal_l']))[y == 16], 1.3)
            Lit(d, line(9, y, 13, y, wl, 1.6)); Gl(d, 10, y, 4, P['ember'], .6)
    elif k == 'orgu':
        R(d, 3, 4, 14, 24, P['metal'], sw=2.2)
        for y in (9, 16, 23):
            R(d, 9, y - 2, 17, 4, P['weapon'], sw=1); Lit(d, rect(26, y - 2, 3.4, 4, P['accent'], sw=.7)); R(d, 5, y - 1.2, 2.4, 2.4, P['weapon'], sw=0)
    else:
        A(d, plate_d(2.6, 4, 21, 24, st, 5), _M(d), 2.3); _hz(d, 4.6, 6, 4, 20, st, step=3)
        for y in (9.6, 16, 22.4):
            R(d, 10, y - 2.5, 17, 5, _ML(d), rx=1, sw=1.2); O(d, 27.4, y, 2.3, '#140f0d', 1); d.add(circ(27.6, y, 1.3, P['weapon'], sw=0)); d.emit.append(circ(27.6, y, .7, wl, sw=0))
        R(d, 17, 5.6, 2.6, 20.8, P['metal_d'], sw=.9); rivets(d, [(12.6, 6.4), (12.6, 25.6)], r=.7)
    damage(d, 424, [(4, 4, C - 8, C - 8)], holes=0)
    return d

def own_cloak(st, dust):
    """Benzersiz eşya (ırktan bağımsız): toz pelerini = dönen toz girdabı; faz pelerini = üst üste kaymış hayalet çerçeveler + kristal."""
    d = Doc(C, C)
    if dust:
        O(d, 16, 16, 13, '#2a2628', 2.2); rnd = random.Random(425)
        for arm in range(3):
            for i in range(9):
                a = arm * 120 + i * 26; r_ = 2.6 + i * 1.15; x, y = _cs(a, r_, 16, 16)
                d.add(circ(x, y, .45 + i * .07, ('#8a8088', '#d8d0d4', '#6a6268')[i % 3], sw=0, extra=f'opacity="{f(1 - i * .07)}"'))
        O(d, 16, 16, 2.6, '#0d0b0c', 1.1); d.emit.append(circ(16, 16, 1.2, '#e8d8e0', sw=0)); Gl(d, 16, 16, 9, '#b8a8b0', .4)
        d.add(circ(16, 16, 13, 'none', sw=1, stroke='#8a8088', extra='stroke-dasharray="2 3"'))
    else:
        for i, (dx, op) in enumerate(((-4.4, .3), (-2.2, .55), (0, 1))):
            d.add(rect(8 + dx, 8 + dx * .6, 16, 16, '#3a2a5a' if i == 2 else 'none', rx=2, sw=1.6 if i == 2 else 1.1, stroke=INK if i == 2 else '#c09aff', extra=f'opacity="{op}"'))
            if i < 2: d.emit.append(rect(8 + dx, 8 + dx * .6, 16, 16, 'none', rx=2, sw=1, stroke='#c09aff', extra=f'opacity="{op}"'))
        cr = [(16, 10.6), (20, 16), (16, 21.4), (12, 16)]
        G(d, cr, d.cel('#8a5ad0', '#e0c8ff', '#5f3a9a'), 1.2); d.emit.append(poly(cr, '#c09aff', sw=0, extra='opacity="0.8"')); L(d, 16, 10.6, 16, 21.4, '#ffffff', .7, .6); Gl(d, 16, 16, 10, '#c09aff', .6)
    damage(d, 425, [(4, 4, C - 8, C - 8)], holes=0)
    return tier_trim(d, 5, True)

PARTS.update({'prospector': own_prospector, 'xeno_decoder': own_xeno, 'market_link': own_market, 'supply_bay': own_supply, 'rocket_pod': own_rocket_pod,
              'dust_cloak': lambda st: own_cloak(st, True), 'phase_cloak': lambda st: own_cloak(st, False)})


# ---------------------------------------------------------------- 2×1 modüller
def own_archaeology(st):
    """Kazı takımı: Kehribar açık alet çantası + tablet, Mavi tarama beşiği, Korsan mezar soyguncusu, Orun kehribar reçinede fosil, Kül kalıntı sırası, Sayıcılar katalog tepsisi."""
    W = 2 * C; d = Doc(W, C); k = st.key; g = _cc(st, GOLD)
    if k == 'mavi':
        R(d, 3, 6, 58, 20, _WH(d), rx=10, sw=2.2); R(d, 14, 9, 36, 14, '#18222e', rx=7, sw=1.4)
        G(d, [(24, 18), (28, 11.6), (37, 12.6), (41, 17.6), (34, 20.4)], _cl(d, '#a8824a'), 1.2); L(d, 28, 14, 35, 17, g, .9)
        Ering(d, 32, 16, 3.4, 8.6, g, 1.1, 0, lit=True); Gl(d, 32, 16, 9, g, .5)
        O(d, 8.6, 16, 2.6, st.p1, 1.1); O(d, 55.4, 16, 2.6, st.p1, 1.1)
    elif k == 'korsan':
        _scrap(d, W, C, seed=405)
        E(d, 17, 18, 11, 8.6, _cl(d, P['cargo_l']), 1.8); A(d, 'M11,11.6 Q17,14 23,11', sw=1.3, stroke=P['accent']); G(d, [(13, 8), (17, 11.6), (21, 7.6), (17, 6)], _cl(d, P['cargo_l']), 1.2)
        for (x, y) in ((27, 23), (30.6, 25.4), (25, 26.4), (33.6, 22.6)): Lit(d, _ell(x, y, 2.2, 1.5, g, .6))
        Gl(d, 29, 24.6, 8, g, .6)
        Bar(d, 36, 26, 57, 8, P['metal_ll'], 2); A(d, 'M57,8 Q60.6,6 59.6,10.6', sw=3.4); A(d, 'M57,8 Q60.6,6 59.6,10.6', sw=1.6, stroke=P['metal_ll'])
        G(d, [(45, 26), (46.4, 18), (44.6, 15), (47.6, 12.6), (50.6, 15), (49, 18), (50.6, 26)], _cl(d, '#a8824a'), 1.2); d.emit.append(circ(47.6, 15.4, .8, g, sw=0))
    elif k == 'orun':
        Tube(d, 'M4,10 Q9,16 4,22', P['metal_ll'], 2); Tube(d, 'M60,10 Q55,16 60,22', P['metal_ll'], 2)
        E(d, 32, 16, 23, 12, _cl(d, '#d89a3a'), 2.2); d.add(_ell(27, 12, 12, 4.6, '#ffffff', 0, -8, extra='opacity="0.3"'))
        A(d, 'M33,16 c1.6,-1.2 3.4,.4 2.6,2.2 c-1.2,2.4 -5,2 -5.8,-.8 c-1,-3.6 2.6,-6.2 6.2,-5 c4.2,1.4 5.2,6.6 2.4,9.6', sw=1.4, stroke='#5a3410')
        for (x, y) in ((20, 18), (44, 12)): G(d, [(x - 2.4, y), (x, y - 1.6), (x + 2.6, y + .4), (x, y + 1.6)], '#5a3410', .5)
        Gl(d, 32, 16, 16, '#ffd27a', .4); d.emit.append(_ell(32, 16, 16, 7, '#ffd27a', 0, extra='opacity="0.25"'))
    elif k == 'kul':
        _slab(d, W, C)
        for i, x in enumerate((9, 21, 33, 45)):
            G(d, [(x, 14 + (i % 2) * 2), (x + 3, 8), (x + 8, 9 + (i % 3)), (x + 9, 16), (x + 4, 19)], _cl(d, P['cream']), 1.2)
            _pl(d, [(x + 1, 23.6), (x + 8, 23.6 + (i % 2))], g, 1.2)
        Gl(d, 30, 22, 16, g, .35)
    elif k == 'orgu':
        _black(d, W, C); wh = P['weapon']
        for i in range(6):
            x = 6 + i * 9; R(d, x, 9, 7.6, 14, 'none', sw=.9, stroke=wh); cx, cy = x + 3.8, 16
            if i == 0: d.add(circ(cx, cy, 2.2, wh, sw=0))
            elif i == 1: d.add(poly([(cx, cy - 2.4), (cx + 2.4, cy + 2), (cx - 2.4, cy + 2)], wh, sw=0))
            elif i == 2: R(d, cx - .9, cy - 3.4, 1.8, 6.8, wh, sw=0)
            elif i == 3: R(d, cx - 2, cy - 2, 4, 4, wh, sw=0)
            elif i == 4: R(d, cx - 2.6, cy - .8, 5.2, 1.6, wh, sw=0); R(d, cx - .8, cy - 2.6, 1.6, 5.2, wh, sw=0)
            else: Lit(d, rect(cx - 1.8, cy - 1.8, 3.6, 3.6, g, sw=0)); Gl(d, cx, cy, 6, g, .7)
    else:
        A(d, plate_d(2, 3, 28.6, 26, st, 4), _M(d), 2.2); A(d, plate_d(33.4, 3, 28.6, 26, st, 4), _M(d), 2.2); R(d, 29.6, 7, 4.8, 18, P['metal_d'], sw=1.1)
        R(d, 5, 6, 22.6, 20, '#2a2622', rx=1, sw=1)
        Bar(d, 7.6, 10, 18, 12.6, P['cargo_l'], 1.5); R(d, 18, 10.6, 5, 4.4, P['cream'], sw=.7)
        G(d, [(8, 22), (14, 16.6), (17.4, 20.6)], P['metal_ll'], .9); L(d, 15.6, 18.6, 22, 15.6, P['cargo_l'], 1.6); L(d, 19, 23.6, 25, 20, P['metal_ll'], 1.2)
        R(d, 37, 7, 21.4, 18, '#3a2f22', rx=1, sw=1.5)
        for i in range(3):
            s = line(40, 11 + i * 5, 55 - (i % 2) * 5, 11 + i * 5, g, 1.4); d.add(s); d.emit.append(s)
        Gl(d, 47.6, 16, 11, g, .45); rivets(d, [(4.4, 5.4), (59.6, 5.4)], r=.7)
    damage(d, 405, [(4, 4, W - 8, C - 8)], holes=0)
    return tier_trim(d, 2)

def own_probe(st):
    """Sonda fırlatıcı (+x): Kehribar raylı pistonlu sonda, Mavi cam tüpte küre, Korsan sapan, Orun karahindiba tohumu, Kül oluktaki kıymık, Sayıcılar köşeli çerçevelerde küp."""
    W = 2 * C; d = Doc(W, C); k = st.key; g = _cc(st, CYAN)
    if k == 'mavi':
        R(d, 3, 7, 56, 18, _WH(d), rx=9, sw=2.2); R(d, 19, 9.6, 33, 12.8, '#18222e', rx=6.4, sw=1.3)
        O(d, 33, 16, 5, _WH(d), 1.3); A(d, 'M28.4,16.6 Q33,19 37.6,16.6', sw=1.2, stroke=st.p1); L(d, 38, 16, 42, 16, P['metal_ll'], 1); Dot(d, 42.6, 16, .9, g, .6)
        for x in (22, 27, 44, 49): d.emit.append(line(x, 10.4, x, 21.6, g, .8, .55))
        E(d, 58.6, 16, 2, 6, '#18222e', 1.2); O(d, 10, 16, 3.4, st.p1, 1.2)
    elif k == 'korsan':
        _scrap(d, 34, C, seed=407)
        Bar(d, 8, 16, 34, 5.6, P['cargo_l'], 2.4); Bar(d, 8, 16, 34, 26.4, P['cargo_l'], 2.4); Bar(d, 4, 16, 11, 16, P['cargo_l'], 3)
        A(d, 'M34,5.6 Q18,16 34,26.4', sw=1.3, stroke=P['accent'])
        R(d, 19, 12.4, 12, 7.2, _ML(d), rx=1, sw=1.3); R(d, 22, 11.6, 2, 8.8, P['weapon'], sw=.6); L(d, 31, 14, 37, 9.6, INK, 1.1); Dot(d, 37.4, 9.2, 1, P['ember'], .6); Dot(d, 28, 16, .9, g, .5)
        for x in (44, 50, 56): d.emit.append(line(x, 16, x + 3, 16, g, .9, .5))
    elif k == 'orun':
        G(d, [(15, 7), (40, 3.6), (31, 13.4), (22, 13.6)], _WP(d), 1.5); G(d, [(15, 25), (40, 28.4), (31, 18.6), (22, 18.4)], _WP(d), 1.5)
        E(d, 13, 16, 10.4, 10, _M(d), 2.2); E(d, 15, 16, 3.6, 4.4, P['panel'], 1.1)
        L(d, 20, 16, 48, 16, INK, 2.2); L(d, 20, 16, 48, 16, P['metal_ll'], 1)
        for a in (-60, -30, 0, 30, 60):
            x, y = _cs(a, 9.6, 48, 16); L(d, 48, 16, x, y, P['metal_ll'], .9); Dot(d, x, y, .9, g, .5)
        E(d, 34, 16, 3, 2, _cl(d, '#a8824a'), .9)
    elif k == 'kul':
        _slab(d, W, C)
        for y in (11, 21): _pl(d, [(20, y), (34, y + (.8 if y < 16 else -.8)), (48, y), (59, y + (.6 if y < 16 else -.6))], g, 1.1)
        G(d, [(15, 16), (24, 10.6), (45, 16), (24, 21.4)], _ML(d), 1.8); L(d, 17, 16, 43, 16, P['metal_d'], .9)
        Lit(d, poly([(21, 16), (25, 13.6), (30, 16), (25, 18.4)], g, sw=.7)); Gl(d, 25, 16, 8, g, .6); G(d, [(5, 9), (12, 8), (13, 24), (6, 23)], _M(d), 1.5)
    elif k == 'orgu':
        _black(d, 22, C); wh = P['weapon']
        R(d, 8, 11, 10, 10, wh, sw=1.2); Lit(d, rect(11.4, 14.4, 3.2, 3.2, g, sw=0))
        for i, x in enumerate((26, 37, 48)):
            A(d, f'M{x + 5},{5 + i * 2.4} H{x} V{27 - i * 2.4} H{x + 5}', sw=3.4); A(d, f'M{x + 5},{5 + i * 2.4} H{x} V{27 - i * 2.4} H{x + 5}', sw=1.6, stroke=wh)
        for x in (24, 32, 40, 54, 59): d.emit.append(rect(x, 15.4, 2.6, 1.2, g, sw=0, extra='opacity="0.8"'))
    else:
        A(d, plate_d(2, 5, 58, 22, st, 5), _M(d), 2.3); R(d, 16, 13, 40, 6, P['metal_d'], sw=1.1)
        for x in range(20, 54, 4): L(d, x, 13.6, x, 18.4, P['metal_l'], .8)
        R(d, 4, 9, 9, 14, _ML(d), rx=1, sw=1.5); A(d, 'M13,16 l2,-3 l2,6 l2,-6 l2,6 l2,-6 l1.6,3', sw=1.2, stroke=P['metal_ll'])
        R(d, 31, 4.6, 10, 4.6, _cl(d, '#2a5a9a'), sw=.9); R(d, 31, 22.8, 10, 4.6, _cl(d, '#2a5a9a'), sw=.9); L(d, 36, 9, 36, 23, INK, 1.2)
        O(d, 36, 16, 6.4, _ML(d), 1.6); E(d, 43, 16, 2, 5.6, _M(d), 1.1); L(d, 43, 16, 47, 16, INK, 1); Dot(d, 47.4, 16, .9, g, .6); O(d, 34.6, 16, 2, _glass(d), .8)
        _hz(d, 54, 8, 4, 16, st, step=3)
    damage(d, 407, [(4, 4, W - 8, C - 8)], holes=0)
    return tier_trim(d, 3)

def own_lab(st, hc, tier, seed):
    """Laboratuvar 2×1 / 2×2: Kehribar tezgâh (mikroskop, tüp, yazıcı; büyüğünde santrifüj + konsol), Mavi molekül masası, Korsan imbik,
    Orun kültür zarları, Kül bakış havuzu, Sayıcılar sonuç matrisi."""
    W, H = 2 * C, hc * C; d = Doc(W, H); k = st.key; g = _cc(st, CYAN); cy = H / 2.0; big = hc == 2
    if k == 'mavi':
        R(d, 3, 3, 58, H - 6, _WH(d), rx=12, sw=2.3); r_ = 11 if not big else 22
        O(d, 32, cy, r_, '#18222e', 1.6); Ering(d, 32, cy, r_ * .86, r_ * .34, st.p1, 1, -20)
        at = [(0, 0)] + [_cs(a, r_ * .52) for a in ((30, 150, 270) if not big else (30, 102, 174, 246, 318))]
        for (x, y) in at[1:]: s = line(32, cy, 32 + x, cy + y, g, 1); d.add(s); d.emit.append(s)
        for i, (x, y) in enumerate(at): Lit(d, circ(32 + x, cy + y, (2.6 if i == 0 else 1.8) * (1.5 if big else 1), g if i else '#ffffff', sw=.7))
        Gl(d, 32, cy, r_ * 1.2, g, .5)
        for x in (8.6, 55.4): R(d, x - 2.6, cy - 5, 5.2, 10, _M(d), rx=2, sw=1.1); d.emit.append(rect(x - 1.2, cy - 3, 2.4, 2, g, sw=0))
    elif k == 'korsan':
        _scrap(d, W, H, seed=seed)
        py = cy if not big else 44
        O(d, 14, py, 8, _cl(d, P['weapon_d']), 1.8); s = circ(14, py, 5.6, '#7fc04a', sw=.8); Lit(d, s)
        for (x, y) in ((12, py - 1.6), (16, py + 1.4), (14.6, py - 3)): d.add(circ(x, y, .9, '#d8ffa0', sw=0))
        Tube(d, f'M20,{f(py - 5)} C26,{f(py - 14)} 26,{f(py + 8)} 31,{f(py - 2)} C34,{f(py - 10)} 36,{f(py + 8)} 40,{f(py)} L45,{f(py)}', COPPER, 1.5)
        R(d, 45, py - 6.4, 9.6, 12.8, _glass(d, '#3f6a4a', '#b8ffc8', '#1f3a2a'), rx=1.5, sw=1.4); R(d, 47, py - 8.6, 5.6, 2.6, P['metal_ll'], sw=.8); Gl(d, 14, py, 10, '#9be06a', .5)
        if big:
            R(d, 30, 8, 24, 16, '#10202a', rx=1, sw=1.8); _pl(d, [(34, 10), (40, 16), (38, 20), (44, 22)], INK, 1.1, emit=False)
            for i in range(3): s = line(33, 12 + i * 4, 44 - i * 3, 12 + i * 4, g, 1.1); d.add(s); d.emit.append(s)
            O(d, 14, 16, 7, _cl(d, P['cargo']), 1.6); O(d, 14, 16, 4.4, P['cargo_d'], 1)
    elif k == 'orun':
        E(d, 32, cy, 29.5, H / 2.0 - 3, _M(d), 2.4)
        cs = ((19, cy, 9), (45, cy, 9)) if not big else ((20, 20, 11), (44, 20, 11), (20, 44, 11), (44, 44, 11))
        for i, (x, y, r_) in enumerate(cs):
            O(d, x, y, r_, P['panel'], 1.6); d.add(circ(x, y, r_ - 1.4, g, sw=0, extra='opacity="0.16"'))
            for a in range(i * 37, 360 + i * 37, 72):
                p1, p2 = _cs(a, r_ * .5, x, y), _cs(a + 24, r_ * .82, x, y); p3 = _cs(a - 20, r_ * .78, x, y)
                for q in (f'M{f(float(x))},{f(float(y))} L{f(p1[0])},{f(p1[1])} L{f(p2[0])},{f(p2[1])}', f'M{f(p1[0])},{f(p1[1])} L{f(p3[0])},{f(p3[1])}'):
                    s = path(q, 'none', sw=.9, stroke=g if i % 2 == 0 else '#b8ffa0'); d.add(s); d.emit.append(s)
            O(d, x, y, 1.6, '#ffffff', .6)
        Gl(d, 32, cy, 20, g, .3)
    elif k == 'kul':
        _slab(d, W, H); ry = 9 if not big else 19
        E(d, 32, cy, 20, ry, '#120c10', 2); s = _ell(32, cy, 17, ry - 2.6, g, 0, extra='opacity="0.55"'); d.add(s); d.emit.append(s)
        for (x, y) in ((24, cy - 2), (36, cy + 2), (31, cy - ry * .4)): G(d, [(x - 3, y), (x, y - 2.4), (x + 3.4, y + .6), (x, y + 2.2)], _ML(d), 1)
        Gl(d, 32, cy, 22, g, .5)
        for a in range(0, 360, 45 if big else 90): Dot(d, *_cs(a + 20, 1, 32 + math.cos(math.radians(a + 20)) * 25, cy + math.sin(math.radians(a + 20)) * (ry + 5)), .9, g, .5)
    elif k == 'orgu':
        _black(d, W, H); rows = 3 * hc + (1 if big else 0)
        for i in range(8):
            for j in range(rows):
                v = (i * 3 + j * 5) % 8; hot = (i, j) == (5, 1)
                s = rect(6.6 + i * 6.5, 6.4 + j * 7.4, 5.2, 5.6, g if hot else (P['weapon'], P['weapon'], P['weapon_d'], P['metal_ll'], P['metal_l'], P['weapon'], P['weapon_d'], P['metal_l'])[v], sw=0); d.add(s)
                if hot: d.emit.append(s); Gl(d, 9.2 + i * 6.5, 9.2 + j * 7.4, 8, g, .7)
        d.emit.append(rect(5, 6.4 + 7.4 + 2.4, 54, .9, g, sw=0, extra='opacity="0.5"'))
    else:
        A(d, plate_d(2, 3, 60, H - 6, st, 6), _M(d), 2.4); R(d, 5, 6, 54, H - 12, '#2a2622', rx=1, sw=1.1)
        by = 16.0
        Bar(d, 14, by, 21, by - 6.4, P['metal_ll'], 1.6); O(d, 14, by, 5.8, _ML(d), 1.5); O(d, 14, by, 2.8, _glass(d), .9)
        R(d, 26, by + 1, 17, 4.6, P['metal_d'], sw=.9)
        for i, col in enumerate((g, ORNG, GREEN)):
            s = rect(27.6 + i * 5.2, by - 7, 3.4, 9, col, rx=1.4, sw=.8); Lit(d, s)
        R(d, 46, by - 8, 11, 16, _cl(d, P['cream']), sw=1); A(d, f'M47.6,{f(by + 4)} l2,-5 l2,3 l2,-7 l2,5', sw=.9, stroke=P['weapon'])
        if big:
            O(d, 17, 45, 10, _ML(d), 1.8); O(d, 17, 45, 7, P['metal_d'], 1.1)
            for a in range(0, 360, 60): Lit(d, circ(*_cs(a, 4.8, 17, 45), 1.3, g, sw=.5))
            O(d, 17, 45, 1.6, P['metal_ll'], .7)
            R(d, 32, 36, 25, 19, '#10202a', rx=1, sw=1.8)
            for i in range(5):
                h_ = (9, 5, 12, 7, 10)[i]; s = rect(34.6 + i * 4.4, 52 - h_, 3, h_, g, sw=0); d.add(s); d.emit.append(s)
            Gl(d, 44, 45, 14, g, .4); L(d, 6, 32, 58, 32, P['metal'], .8, .6)
        Gl(d, 32, by - 2, 10, g, .3)
    damage(d, seed, [(4, 4, W - 8, H - 8)], holes=1 if big else 0)
    return tier_trim(d, tier)

def own_smuggler(st):
    """Kaçakçı bölmesi: Kehribar yarı açık sahte döşeme, Mavi mühürlü çift cidarlı çanta, Korsan branda altı ganimet, Orun deri kıvrımı, Kül oyuk taş, Sayıcılar gölge satır."""
    W = 2 * C; d = Doc(W, C); k = st.key; g = _cc(st, GOLD)
    if k == 'mavi':
        R(d, 3, 6, 58, 20, _WH(d), rx=10, sw=2.2); d.add(rect(6.4, 9, 51.2, 14, 'none', rx=7, sw=1, stroke=st.p1, extra='stroke-dasharray="2.6 2"'))
        L(d, 32, 6.6, 32, 25.4, st.p1, 1.4); O(d, 32, 16, 5.2, _cl(d, P['weapon']), 1.4); O(d, 32, 16, 2.2, P['weapon_l'], .7)
        R(d, 43, 13, 11, 6, '#18222e', rx=3, sw=1); Dot(d, 48.4, 16, 1, g, .6)
    elif k == 'korsan':
        _scrap(d, W, C, seed=412)
        R(d, 8, 12, 18, 13, _cl(d, '#8a6a2a'), rx=1, sw=1.5); Lit(d, rect(10, 13.6, 14, 2.6, g, sw=0)); Gl(d, 17, 15, 8, g, .6)
        for x in (29, 34): R(d, x, 14, 3.6, 10, _cl(d, '#3f6a4a'), rx=1.4, sw=1); R(d, x + .8, 11.4, 2, 3, P['cargo_l'], sw=.6)
        G(d, [(22, 5), (60, 6), (61, 22), (54, 27), (46, 22), (40, 27), (33, 12), (26, 11)], _cl(d, P['weapon_d']), 1.8)
        A(d, 'M34,9 Q44,14 52,24 M44,8 Q52,12 58,20', sw=.9, extra='opacity="0.5"')
        O(d, 49, 14, 3.6, P['cream'], 1); d.add(circ(47.8, 13.6, .8, INK, sw=0)); d.add(circ(50.2, 13.6, .8, INK, sw=0)); L(d, 47.6, 17.6, 50.4, 17.6, P['cream'], 1.6)
    elif k == 'orun':
        E(d, 32, 16, 29.5, 13.4, _M(d), 2.3)
        for x in (18, 31, 44): O(d, x, 17.6, 4.6, P['cargo_d'], 1); d.emit.append(circ(x, 17.6, 1.2, g, sw=0, extra='opacity="0.7"'))
        A(d, 'M6,15 Q32,2 58,15 Q32,24 6,15 Z', _ML(d), 1.6); A(d, 'M10,15.4 Q32,21 54,15.4', sw=1, stroke=P['metal_d'])
        for x in (20, 32, 44): L(d, x, 8.6, x + 1, 12, P['metal_ll'], .9, .7)
    elif k == 'kul':
        G(d, [(3, 9), (16, 4), (29, 6), (26, 16), (29, 27), (10, 28), (3, 20)], _M(d), 2.2); G(d, [(61, 8), (48, 4), (35, 6), (38, 16), (35, 27), (54, 28), (61, 21)], _ML(d), 2.2)
        G(d, [(29, 6), (35, 6), (38, 16), (35, 27), (29, 27), (26, 16)], '#120c10', 1.2)
        for y in (11, 16.4, 22): Lit(d, poly([(30.4, y), (32, y - 1.8), (33.8, y), (32, y + 1.8)], g, sw=.5))
        Gl(d, 32, 16, 9, g, .6); _pl(d, [(8, 22), (13, 18), (12, 13)], g, .9)
    elif k == 'orgu':
        _black(d, W, C); wh = P['weapon']
        for i in range(6): R(d, 7 + i * 8.6, 6.6, 6.6, 6.6, wh, sw=.8)
        for i in range(6):
            hot = i == 3
            d.add(rect(9.4 + i * 8.6, 18, 6.6, 6.6, 'none', sw=.9, stroke=g if hot else P['metal_ll'], extra='stroke-dasharray="1.6 1.4"'))
            if hot: Lit(d, rect(11.4 + i * 8.6, 20, 2.6, 2.6, g, sw=0)); Gl(d, 12.7 + i * 8.6, 21.3, 6, g, .6)
    else:
        A(d, plate_d(2, 3, 60, 26, st, 5), _M(d), 2.3); R(d, 5.6, 6.6, 31, 18.8, '#17110e', sw=1.3)
        R(d, 8, 9.6, 9, 8, P['cargo_d'], sw=.9); R(d, 9.6, 18.4, 8, 5.6, P['cargo_d'], sw=.9); Dot(d, 22, 20.6, 1, g, .45)
        G(d, [(24, 5.4), (58.6, 5.4), (58.6, 26.6), (24, 26.6)], _ML(d), 1.7)
        for i in range(4):
            for j in range(3):
                x, y = 29 + i * 7.6 + (j % 2) * 3, 9.6 + j * 6.4; L(d, x - 1.4, y - 1, x + 1.4, y + 1, P['metal'], .9); L(d, x - 1.4, y + 1, x + 1.4, y - 1, P['metal'], .9)
        R(d, 25.6, 12.6, 2.6, 6.8, P['metal_d'], rx=1, sw=.8); R(d, 45, 9, 11.6, 11.6, _cl(d, P['cargo']), sw=1.3); L(d, 45, 14.8, 56.6, 14.8, INK, .8)
    damage(d, 412, [(4, 4, W - 8, C - 8)], holes=0)
    return tier_trim(d, 3)

def own_tractor(st):
    """Çekici ışın (+x): Kehribar at nalı mıknatıslı vinç, Mavi küçülen halkalar, Korsan zincirli kanca, Orun vantuzlu dokunaç, Kül kor düğümlü boynuzlar, Sayıcılar küçülen kareler."""
    W = 2 * C; d = Doc(W, C); k = st.key; g = _cc(st, GOLD)
    if k == 'mavi':
        R(d, 8, 13, 32, 6, _WH(d), rx=3, sw=1.5); O(d, 11, 16, 8, _WH(d), 2); A(d, 'M4,17 Q11,20.6 18,17', sw=1.5, stroke=st.p1); gloss(d, 6.6, 11, 4, 4)
        Lit(d, line(19, 16, 60, 16, g, 1.1, .8))
        for i, x in enumerate((30, 41, 51)): Ering(d, x, 16, 3 - i * .5, 11.6 - i * 2.8, P['armor_l'], 1.6); Dot(d, x, 16 - (11.6 - i * 2.8), .8, g, .5)
        Gl(d, 56, 16, 7, g, .5)
    elif k == 'korsan':
        _scrap(d, 28, C, seed=423)
        R(d, 6, 7, 16, 18, _ML(d), rx=2, sw=1.7)
        for y in (10, 13.4, 16.8, 20.2): L(d, 6.6, y, 21.4, y + 1, P['metal_d'], 1.1)
        Bar(d, 22, 16, 27, 16, P['metal_d'], 2); Bar(d, 14, 7, 14, 3.6, P['cargo_l'], 1.6); Bar(d, 14, 3.6, 19, 3.6, P['cargo_l'], 1.6)
        for i in range(6): d.add(circ(28.6 + i * 3.3, 16 + (i % 2) * .8, 1.5, 'none', sw=1.1, stroke=P['metal_ll']))
        for a in (-38, 0, 38):
            T = _rot(47, 16, a); A(d, f'M{f(T(0, 0)[0])},{f(T(0, 0)[1])} Q{f(T(9, -4)[0])},{f(T(9, -4)[1])} {f(T(13, 0)[0])},{f(T(13, 0)[1])}', sw=3.4); A(d, f'M{f(T(0, 0)[0])},{f(T(0, 0)[1])} Q{f(T(9, -4)[0])},{f(T(9, -4)[1])} {f(T(13, 0)[0])},{f(T(13, 0)[1])}', sw=1.6, stroke=P['metal_ll'])
        O(d, 47, 16, 2.6, P['weapon'], 1)
    elif k == 'orun':
        E(d, 10, 16, 8, 9.4, _M(d), 2.2)
        q = 'M16,16 C30,5 44,27 54,14 C58,8.6 50,4.6 48.6,11'
        Tube(d, q, P['metal_ll'], 3)
        for (x, y) in ((24, 12.4), (31, 15), (38, 19), (45.6, 19.4), (52, 15.6)): Lit(d, circ(x, y, 1.1, g, sw=.5)); Gl(d, x, y, 3, g, .5)
        E(d, 10, 16, 3.4, 4, _WP(d), 1.1)
    elif k == 'kul':
        G(d, [(3, 8), (14, 5), (20, 11), (20, 21), (14, 27), (3, 24)], _M(d), 2.2)
        for sg in (-1, 1):
            G(d, [(14, 16 + sg * 4), (30, 16 + sg * 12), (48, 16 + sg * 12.6), (59, 16 + sg * 7), (48, 16 + sg * 8.4), (30, 16 + sg * 7)], (_ML(d), _M(d))[sg > 0], 1.8)
            _pl(d, [(59, 16 + sg * 7), (54, 16 + sg * 3.4), (56, 16 + sg * 1.4), (51, 16)], g, 1)
        Lit(d, poly([(47, 16), (51, 12.6), (55, 16), (51, 19.4)], g, sw=.8)); Gl(d, 51, 16, 9, g, .7)
    elif k == 'orgu':
        wh = P['weapon']
        for (x, s_) in ((4, 24), (25, 17), (41, 11)): R(d, x, 16 - s_ / 2.0, s_ * .78, s_, P['metal'], sw=2); R(d, x + 2.4, 16 - s_ / 2.0 + 2.4, s_ * .78 - 4.8, s_ - 4.8, 'none', sw=1.1, stroke=wh)
        Lit(d, rect(53.4, 13.4, 5.2, 5.2, g, sw=.8)); Gl(d, 56, 16, 7, g, .7)
        for x in (22, 38, 50): d.emit.append(rect(x, 15.4, 2, 1.2, g, sw=0, extra='opacity="0.7"'))
    else:
        O(d, 12, 16, 10, _ML(d), 2.1); O(d, 12, 16, 6.4, P['metal_d'], 1.1)
        for r_ in (4.8, 3.2): d.add(circ(12, 16, r_, 'none', sw=1, stroke=COPPER))
        R(d, 21, 13, 23, 6, _M(d), sw=1.5)
        for x in range(24, 43, 4): L(d, x, 13.4, x + 3, 18.6, INK, .7, .6)
        G(d, [(42, 4.6), (59, 4.6), (59, 11), (49, 11), (49, 21), (59, 21), (59, 27.4), (42, 27.4)], _cl(d, P['weapon']), 2)
        R(d, 55, 4.6, 4, 6.4, P['cream'], sw=1); R(d, 55, 21, 4, 6.4, P['cream'], sw=1)
        for y in (13, 16, 19): L(d, 42.6, y, 48.4, y, COPPER, 1.2)
        for i, x in enumerate((57, 60)): d.emit.append(path(f'M{x},11.6 Q{x + 2.6},16 {x},20.4', 'none', sw=1, stroke=g, extra=f'opacity="{.9 - i * .35}"'))
        Gl(d, 58, 16, 6, g, .5)
    damage(d, 423, [(4, 4, W - 8, C - 8)], holes=0)
    return tier_trim(d, 2)

def own_living_hull(st):
    """Benzersiz eşya (ırktan bağımsız): üst üste binen canlı pullar, aralarında ışıyan dikişler."""
    W = 2 * C; d = Doc(W, C); gl = '#c8ffa0'
    R(d, 2.4, 3, 59.2, 26, _cl(d, '#3f7a25'), rx=9, sw=2.4)
    cid = d.clip('<rect x="3.6" y="4.2" width="56.8" height="23.6" rx="8"/>'); s = []
    for j in range(4):
        for i in range(9):
            x, y = 3 + i * 7.6 + (j % 2) * 3.8, 5 + j * 6.2
            s.append(path(f'M{f(x - 4.2)},{f(y)} Q{f(x)},{f(y + 8.4)} {f(x + 4.2)},{f(y)} Z', _cl(d, ('#5fa83a', '#4f9632', '#6fb84a')[(i + j) % 3]), sw=1))
    d.add(f'<g clip-path="url(#{cid})">' + ''.join(s) + '</g>')
    for (x, y) in ((14.4, 13), (33.4, 19.4), (48.6, 13), (25.8, 7), (56, 19.4)):
        d.emit.append(path(f'M{f(x - 3.4)},{f(y + 2.2)} Q{f(x)},{f(y + 6.4)} {f(x + 3.4)},{f(y + 2.2)}', 'none', sw=1.1, stroke=gl, extra='opacity="0.85"')); Gl(d, x, y + 4, 5, gl, .4)
    damage(d, 427, [(4, 4, W - 8, C - 8)], holes=0)
    return tier_trim(d, 5, True)

PARTS.update({'archaeology_kit': own_archaeology, 'probe_launcher': own_probe, 'research_lab': lambda st: own_lab(st, 1, 1, 410), 'analysis_lab': lambda st: own_lab(st, 2, 4, 409),
              'smuggler_hold': own_smuggler, 'tractor_beam': own_tractor, 'living_hull': own_living_hull})


# ---------------------------------------------------------------- büyük modüller
def _rocks(d, x, y, w, h, n, seed, glow=None):
    rnd = random.Random(seed)
    for _ in range(n):
        cx, cy, r_ = rnd.uniform(x + 3, x + w - 3), rnd.uniform(y + 3, y + h - 3), rnd.uniform(2.2, 4.2)
        p_ = [(cx + math.cos(a) * r_ * rnd.uniform(.7, 1.1), cy + math.sin(a) * r_ * rnd.uniform(.7, 1.1)) for a in [i * math.tau / 5 for i in range(5)]]
        col = rnd.choice(['#b07a4a', '#6fd3e0', '#c87a3a', '#9a8f84', '#8a6a4a'])
        d.add(poly(p_, col, sw=1.1))
        if glow and col == '#6fd3e0': d.emit.append(circ(cx, cy, r_ * .4, glow, sw=0, extra='opacity="0.6"'))
def _cell(d, x, y, r_, g, lvl):
    O(d, x, y, r_, _ML(d), 1.9); O(d, x, y, r_ * .7, P['metal_d'], 1.1)
    Lit(d, path(_arc(x, y, r_ * .7, -90, -90 + 359 * lvl), 'none', sw=2.2, stroke=g)); O(d, x, y, r_ * .3, _M(d), .9); Dot(d, x, y, 1.1, g, .5)

def own_capacitor(st, wc, tier, seed):
    """Kondansatör 1×2 / 2×2: batarya ailesinin küçükleri (Kehribar silindir + bara, Mavi cam tüp, Korsan akü, Orun kristal, Kül dikili taş, Sayıcılar abaküs)."""
    W, H = wc * C, 2 * C; d = Doc(W, H); k = st.key; big = wc == 2
    g = {'kehribar': '#9ff0ff', 'mavi': '#9ff0ff', 'korsan': '#ffd27a'}.get(k, P['weapon_l'] if k != 'orgu' else P['accent'])
    if k == 'mavi':
        R(d, 3, 3, W - 6, H - 6, _WH(d), rx=12, sw=2.3)
        for i, x in enumerate((16,) if not big else (19, 45)):
            lvl = (.8, .5)[i]
            R(d, x - 6.5, 9, 13, 46, '#122030', rx=6.5, sw=1.8); Lit(d, rect(x - 5, 10.4 + 43.2 * (1 - lvl), 10, 43.2 * lvl, g, rx=5, sw=0, extra='opacity="0.88"'))
            d.add(line(x - 3, 13 + 43 * (1 - lvl), x - 3, 50, '#ffffff', 1, .6)); Gl(d, x, 34, 14, g, .4)
            R(d, x - 8, 5.4, 16, 7, _M(d), rx=2.4, sw=1.5); R(d, x - 8, 51.6, 16, 7, _M(d), rx=2.4, sw=1.5); R(d, x - 6.8, 30, 13.6, 2.2, _WH(d), sw=.7)
    elif k == 'korsan':
        _scrap(d, W, H, seed=seed)
        bats = ((5, 8, 22, 20, P['metal_l'], -4), (6, 35, 21, 22, P['weapon'], 4)) + (((33, 9, 25, 19, P['cargo_l'], 5), (35, 36, 23, 22, P['metal_ll'], -5)) if big else ())
        tm = []
        for (x, y, w, h, col, rot) in bats:
            s = rect(x, y, w, h, _cl(d, col), rx=1.5, sw=1.7) + rect(x + 2.4, y + h - 5.4, (w - 4.8) * (.35 + ((x + y) % 5) / 9.0), 3, g, sw=.5)
            s += rect(x + 2.4, y + 1.8, 3.6, 3.4, P['cream'], sw=.8) + rect(x + w - 6, y + 1.8, 3.6, 3.4, P['weapon_l'], sw=.8)
            for q in range(3): s += circ(x + w * (.3 + q * .2), y + h * .45, 1.3, P['metal_d'], sw=.6)
            d.add(f'<g transform="rotate({rot} {x + w / 2} {y + h / 2})">{s}</g>'); tm.append(((x + 4.2, y + 3.4), (x + w - 4.2, y + 3.4)))
        prs = [(tm[0][1], tm[1][1], P['weapon_l'])] + ([(tm[0][1], tm[2][0], '#0d0907'), (tm[2][1], tm[3][1], P['weapon_l']), (tm[1][1], tm[3][0], '#0d0907')] if big else [(tm[0][0], tm[1][0], '#0d0907')])
        for (a, b, col) in prs: Tube(d, f'M{f(a[0])},{f(a[1])} Q{f((a[0] + b[0]) / 2 + 5)},{f((a[1] + b[1]) / 2 - 2)} {f(b[0])},{f(b[1])}', col, 1.6)
        sx, sy = tm[0][1]; Lit(d, poly([_cs(i * 36, 4.4 if i % 2 == 0 else 1.8, sx, sy) for i in range(10)], g, sw=.7)); Gl(d, sx, sy, 8, g, .8)
    elif k == 'orun':
        E(d, W / 2.0, 32, W / 2.0 - 2.5, 29.5, _M(d), 2.4); E(d, W / 2.0, 33, W / 2.0 - 6.5, 24.6, P['panel'], 1.4)
        cr = ((-90, 36, 5), (-122, 22, 4), (-58, 22, 4)) if not big else ((-90, 25, 5.4), (-30, 20, 4.4), (30, 23, 5), (90, 20, 4.4), (150, 23, 5), (210, 20, 4.4))
        ox, oy = (16, 54) if not big else (32, 33)
        for j, (a, ln, w) in enumerate(cr):
            T = _rot(ox, oy, a); G(d, [T(3, -w), T(ln * .72, -w * 1.1), T(ln, 0), T(ln * .72, w * 1.1), T(3, w)], _WP(d), 1.6)
            d.emit.append(poly([T(5, 0), T(ln * .66, -w * .5), T(ln * .92, 0)], g, sw=0, extra=f'opacity="{(.9, .5, .7)[j % 3]}"')); d.add(poly([T(5, 0), T(ln * .66, -w * .5), T(ln * .92, 0)], '#ffffff', sw=0, extra='opacity="0.28"'))
        O(d, ox, oy, 5, g, 1.3); d.emit.append(circ(ox, oy, 4, '#ffffff', sw=0, extra='opacity="0.8"')); Gl(d, ox, oy - (14 if not big else 0), 20, g, .5)
    elif k == 'kul':
        _slab(d, W, H); rnd = random.Random(seed)
        obs = ((16, 34),) if not big else ((19, 36), (46, 32))
        if big:
            for rep in range(2):
                pts_ = [(19 + 27 * q / 5.0, 14 - 4 * q / 5.0 + (rnd.uniform(-4, 4) if 0 < q < 5 else 0)) for q in range(6)]
                _pl(d, pts_, INK, 2.8, emit=False); _pl(d, pts_, g, 1.2)
        for i, (x, y) in enumerate(obs):
            G(d, [(x - 8, y + 21), (x - 6.4, y - 8), (x - 1, y - 23), (x + 5, y - 12), (x + 8.4, y + 21)], (_ML(d), d.cel(P['metal_ll'], P['armor_l'], P['metal_l']))[i], 2)
            cr = [(x - 1, y + 16), (x + 1.4, y + 6), (x - 2, y - 2), (x + .6, y - 12)]; _pl(d, cr, INK, 2.8, emit=False); _pl(d, cr, g, 1.3)
            Dot(d, x - 1, y - 22.6, 1.8, g, .8); Gl(d, x, y, 13, g, .4)
    elif k == 'orgu':
        _black(d, W, H); wh = P['weapon']; n_ = 3 if not big else 7
        for r_ in range(6):
            y = 10.4 + r_ * 8.7; cnt = ((2, 3, 1, 3, 2, 1) if not big else (5, 7, 4, 6, 3, 5))[r_]; L(d, 6, y, W - 6, y, P['metal_ll'], 1)
            for i in range(n_):
                x = 6.6 + i * 6.8 if i < cnt else W - 6.6 - (n_ - i) * 6.8 + (0 if big else 0)
                s = rect(x, y - 3.2, 5.4, 6.4, g if i == cnt - 1 else (wh if i < cnt else P['metal_l']), sw=.8); d.add(s)
                if i == cnt - 1: d.emit.append(s); Gl(d, x + 2.7, y, 6, g, .55)
    else:
        A(d, plate_d(2, 3, W - 4, 58, st, 6), _M(d), 2.4)
        xs = (16,) if not big else (17, 47)
        for x in xs:
            Bar(d, x, 8, x, 56, COPPER, 2.8)
            for j, y in enumerate((20, 45)): _cell(d, x, y, 10.6, g, (.9, .55, .7, .35)[(j + (x > 20)) % 4]); Gl(d, x, y, 12, g, .35)
            R(d, x - 3.4, 5, 6.8, 4.6, P['metal_d'], sw=1)
        if big:
            Bar(d, 17, 32.5, 47, 32.5, COPPER, 2.8); A(d, plate_d(25.4, 24, 13.2, 17, st, 3), _cl(d, st.p2), 1.6); R(d, 30.6, 27, 2.8, 8, '#1a1310', sw=.7)
            Bar(d, 32, 28.6, 32, 32.6, P['cream'], 1.8); O(d, 32, 28.2, 1.9, P['weapon'], .8); _hz(d, 26.6, 36.6, 10.8, 3, st, step=3)
        else:
            _hz(d, 4.4, 30.6, 6, 3.6, st, step=3); _hz(d, 21.6, 30.6, 6, 3.6, st, step=3)
    damage(d, seed, [(4, 4, W - 8, H - 8)], holes=1 if big else 0)
    return tier_trim(d, tier)

def own_drill(st):
    """Ağır matkap (+x): Kehribar tünel açıcı koni kafa, Mavi üç çatallı odaklı ışın, Korsan dev daire testere, Orun dişli çeneler, Kül obsidyen kama, Sayıcılar dönen kare burgu."""
    W = 2 * C; d = Doc(W, W); k = st.key; g = _cc(st, P['mining_glow']); cy = 32.0
    if k == 'mavi':
        for (x2, y2) in ((57, 15), (61, 32), (57, 49)):
            G(d, [(28, cy - 3), (x2, y2 - 1.6), (x2 + 1, y2 + 1.6), (28, cy + 3)], _ML(d), 1.5)
        Lit(d, line(30, cy, 62, cy, g, 1.6)); R(d, 3, 12, 30, 40, _WH(d), rx=14, sw=2.4); A(d, 'M5,42 Q18,50 31,42', sw=2, stroke=st.p1)
        O(d, 20, cy, 9, _M(d), 1.7); O(d, 20, cy, 6.4, _MN(d), 1.2); gloss(d, 15.6, cy - 4.4, 3.4, 3.4)
        Ering(d, 42, cy, 3, 13, g, 1.3, 0, lit=True); Ering(d, 52, cy, 2.4, 8, g, 1.3, 0, lit=True); Gl(d, 58, cy, 9, g, .7); Gl(d, 20, cy, 10, g, .4)
    elif k == 'korsan':
        G(d, [(3, 12), (20, 9), (30, 14), (31, 51), (18, 56), (4, 52)], _M(d), 2.4); R(d, 7, 16, 16, 12, _MD(d), rx=1, sw=1.4)
        for x in (9.6, 13.6, 17.6): L(d, x, 17, x, 27, P['metal_ll'], 1.1)
        Tube(d, 'M10,44 V57 H22', P['metal_l'], 2.6); R(d, 22, cy - 3.4, 22, 6.8, _ML(d), sw=1.6)
        teeth = []
        for i in range(16): teeth += [_cs(i * 22.5, 16.4, 44, cy), _cs(i * 22.5 + 8, 21, 44, cy)]
        G(d, teeth, _ML(d), 1.6); O(d, 44, cy, 12.6, _M(d), 1.2); O(d, 44, cy, 5.6, P['weapon'], 1.4); O(d, 44, cy, 1.8, P['metal_ll'], .7)
        for a in (30, 150, 270): L(d, *_cs(a, 6.6, 44, cy), *_cs(a, 11.6, 44, cy), INK, 1)
        for (x, y) in ((61, 27), (62.4, 33), (60, 38.6)): d.emit.append(circ(x, y, .9, '#ffd27a', sw=0))
        Gl(d, 61, cy, 6, '#ffd27a', .6)
    elif k == 'orun':
        for sg in (-1, 1):
            jaw = [(18, cy + sg * 14), (40, cy + sg * 25), (57, cy + sg * 13), (61, cy + sg * 2.4), (50, cy + sg * 9), (38, cy + sg * 10.6), (24, cy + sg * 4.6)]
            G(d, jaw, (_ML(d), _M(d))[sg > 0], 2)
            for x in (30, 37, 44, 51): G(d, [(x - 2, cy + sg * (9.6 - (x - 30) * .04)), (x, cy + sg * 4.4), (x + 2, cy + sg * (9.4 - (x - 30) * .04))], P['cream'], .9)
        E(d, 14, cy, 11.6, 17, _M(d), 2.4); E(d, 17, cy, 5.4, 7, _MN(d), 1.3); d.add(circ(15.4, cy - 2.4, 1.2, '#ffffff', sw=0)); Gl(d, 17, cy, 10, g, .5)
        Lit(d, _ell(30, cy, 2.6, 1.6, g, .6)); Gl(d, 30, cy, 5, g, .6)
    elif k == 'kul':
        G(d, [(3, 12), (11, 10), (12, 26), (4, 27)], _M(d), 1.8); G(d, [(3, 37), (12, 38), (11, 54), (4, 52)], _M(d), 1.8)
        G(d, [(9, 13), (34, 17), (61.6, cy), (34, 47), (9, 51), (15, cy)], _ML(d), 2.5); G(d, [(15, cy), (61.6, cy), (34, 47), (9, 51)], _M(d), 1.2)
        for pts_ in ([(17, 24), (30, 26), (41, 28), (52, 30.6)], [(18, 41), (30, 39), (42, 36.6)]): _pl(d, pts_, INK, 2.6, emit=False); _pl(d, pts_, g, 1.2)
        Gl(d, 54, cy, 9, g, .6); Dot(d, 60.6, cy, 1, '#ffffff', .6)
    elif k == 'orgu':
        _black(d, W, W)
        for i in range(6):
            r_ = 27 - i * 4.6; G(d, _ngon(33, cy, r_, 4, 45 + i * 15), P['weapon'] if i % 2 == 0 else P['metal'], 1.3)
        Lit(d, rect(31, cy - 2, 4, 4, g, sw=0)); Gl(d, 33, cy, 10, g, .7)
    else:
        for y in (4, 54): R(d, 8, y, 26, 6, _ML(d), rx=2, sw=1.6); R(d, 34, y + 1.6, 15, 2.8, P['metal_ll'], sw=.9); R(d, 48, y + .4, 3.6, 5.2, P['metal_d'], sw=.9)
        cone = [(30, 12), (46, 16), (61.4, cy), (46, 48), (30, 52)]
        G(d, cone, _ML(d), 2.5)
        for i in range(5):
            x = 32.6 + i * 5.6; hh = 19 - i * 3.9; L(d, x, cy - hh, x + 4.4, cy + hh, INK, 1.6); L(d, x + 1.3, cy - hh + 1.6, x + 5, cy + hh - 2.6, P['metal_ll'], .8, .7)
        for i in range(4):
            x = 34 + i * 6.4; hh = 17.4 - i * 4.2
            for sg in (-1, 1): G(d, [(x, cy + sg * hh), (x + 2.4, cy + sg * (hh + 3.4)), (x + 4.4, cy + sg * (hh - 1.2))], _MN(d), .9)
        A(d, plate_d(3, 10, 28, 44, st, 8), _M(d), 2.5); _hz(d, 5, 12, 4, 40, st)
        O(d, 19, cy, 8.6, _MD(d), 1.7); O(d, 19, cy, 5.4, _MN(d), 1.2); Dot(d, 19, cy, 1.6, '#ffffff', .6); Gl(d, 19, cy, 10, g, .5)
        for a in range(0, 360, 60): L(d, *_cs(a, 6, 19, cy), *_cs(a, 8.4, 19, cy), P['metal_ll'], 1)
        rivets(d, [(12, 14), (27, 14), (12, 50), (27, 50)], r=.9)
    damage(d, 401, [(4, 8, 30, W - 16)], holes=1)
    return tier_trim(d, 3)

def own_refinery(st):
    """Rafineri: Kehribar pota + besleme oluğu + damıtma tankları, Mavi santrifüj ayırıcı, Korsan varil ocağı, Orun sindirim kesesi, Kül lav havuzu ve kalıplar, Sayıcılar ayıklama satırları."""
    W = 2 * C; d = Doc(W, W); k = st.key; g = _cc(st, ORNG); hot = '#ff9a3a' if k not in ('kul', 'orgu') else g
    if k == 'mavi':
        R(d, 3, 3, 58, 58, _WH(d), rx=18, sw=2.4); O(d, 32, 32, 23, _M(d), 1.9); O(d, 32, 32, 19, '#18222e', 1.5)
        for i, a in enumerate(range(0, 360, 60)):
            x, y = _cs(a, 13, 32, 32); col = hot if i % 2 == 0 else '#7fb8ff'
            E(d, x, y, 5.4, 3.2, _cl(d, col), 1.1, rot=a); d.emit.append(_ell(x, y, 3.4, 1.8, col, 0, a, extra='opacity="0.8"'))
        O(d, 32, 32, 5.6, hot, 1.3); d.emit.append(circ(32, 32, 4.4, '#ffe0a0', sw=0)); Gl(d, 32, 32, 18, hot, .5)
        A(d, 'M8,46 Q14,58 30,59', sw=2, stroke=st.p1); A(d, 'M56,18 Q50,6 34,5', sw=2, stroke=st.p1)
    elif k == 'korsan':
        _scrap(d, W, W, seed=403)
        Tube(d, 'M33,24 H47 V7', P['metal_l'], 3.6); d.add(circ(47, 5, 3, 'none', sw=1, stroke=P['metal_ll'], extra='opacity="0.6"'))
        Lit(d, poly([(11, 56), (14, 45), (18, 51), (22, 42), (26, 51), (30, 45), (33, 56)], hot, sw=1)); Gl(d, 22, 50, 12, hot, .7)
        R(d, 10, 15, 24, 28, _cl(d, P['weapon_d']), rx=2, sw=2); R(d, 9.4, 21, 25.2, 2.6, P['metal_d'], sw=.7); R(d, 9.4, 35, 25.2, 2.6, P['metal_d'], sw=.7)
        E(d, 22, 16, 11, 3.6, '#2a1a12', 1.2); d.emit.append(_ell(22, 16, 9, 2.4, hot, 0)); d.add(_ell(22, 16, 9, 2.4, hot, 0)); Gl(d, 22, 15, 10, hot, .6)
        G(d, [(41, 36), (58, 35), (55, 55), (43, 55)], _M(d), 1.8); _rocks(d, 42, 30, 15, 10, 5, 403)
        rivets(d, [(6.4, 8), (57.6, 8.6)], r=1)
    elif k == 'orun':
        E(d, 32, 32, 29.5, 28.6, _M(d), 2.5); E(d, 32, 33, 23, 20, _cl(d, '#8a4a8a'), 1.8); d.add(_ell(32, 33, 20, 17, '#d8a0d8', 0, extra='opacity="0.22"'))
        _rocks(d, 18, 22, 28, 22, 6, 403)
        for (q, x, y) in (('M22,50 Q20,55 22,58', 22, 58.6), ('M42,50 Q44,55 42,58', 42, 58.6)): Tube(d, q, P['metal_ll'], 1.8); Lit(d, _ell(x, y, 1.4, 2, hot, .5)); Gl(d, x, y, 4, hot, .6)
        for a in (200, 250, 290, 340): Tube(d, f'M{f(_cs(a, 20, 32, 33)[0])},{f(_cs(a, 17, 32, 33)[1])} L{f(_cs(a, 27, 32, 32)[0])},{f(_cs(a, 26, 32, 32)[1])}', P['metal_ll'], 1.2)
        Gl(d, 32, 34, 18, hot, .3)
    elif k == 'kul':
        _slab(d, W, W)
        pool = [(8, 10), (24, 7), (33, 14), (30, 26), (17, 30), (7, 23)]
        G(d, pool, '#120c10', 1.8); s = poly([(11, 12.6), (23, 10), (29.6, 15), (27.6, 23.6), (17, 27), (10, 21.6)], g, sw=0); d.add(s); d.emit.append(s); Gl(d, 19, 18, 16, P['ember'], .6)
        for i, (mx, my) in enumerate(((38, 14), (40, 32), (22, 46))):
            pts_ = [(26, 22), ((26 + mx) / 2.0 + 2, (22 + my) / 2.0 - 2), (mx + 2, my + 4)]; _pl(d, pts_, INK, 3, emit=False); _pl(d, pts_, g, 1.5)
            R(d, mx, my, 17, 9, '#120c10', sw=1.5); Lit(d, rect(mx + 1.6, my + 1.6, 13.8 * (1, .7, .4)[i], 5.8, g, sw=0))
    elif k == 'orgu':
        _black(d, W, W); wh = P['weapon']; rnd = random.Random(403)
        for i in range(4):
            for j in range(5): R(d, 6.6 + i * 5.6, 8 + j * 9.6, 4.4, 7.6, rnd.choice([wh, P['metal_ll'], '#a8524c', wh]), sw=0)
        A(d, 'M30,32 H35 M33,29.6 L35.6,32 L33,34.4', sw=1.2, stroke=wh)
        for j, col in enumerate((wh, P['metal_ll'], g)):
            for i in range((4, 3, 2)[j]):
                s = rect(39 + i * 5, 10 + j * 17, 4, 10, col, sw=0); d.add(s)
                if j == 2: d.emit.append(s)
        Gl(d, 43, 49, 9, g, .6)
    else:
        A(d, plate_d(3, 3, 58, 58, st, 9), _M(d), 2.5)
        G(d, [(6, 6), (27, 6), (23, 17), (11, 17)], _ML(d), 1.6); _hz(d, 8.6, 7.4, 16, 3, st, step=3); _rocks(d, 10, 9, 13, 7, 3, 9)
        Tube(d, 'M39,38 H50 V53', P['metal_ll'], 2.8)
        _tank(d, 43, 7, 7.4, 24, st); _tank(d, 52, 7, 7.4, 24, st)
        O(d, 24, 37, 15.6, _MD(d), 2); O(d, 24, 37, 12, '#2a1a12', 1.4); s = circ(24, 37, 10, hot, sw=0); d.add(s); d.emit.append(s)
        d.emit.append(circ(22, 35, 5, '#ffe0a0', sw=0, extra='opacity="0.8"')); d.add(circ(22, 35, 5, '#ffe0a0', sw=0, extra='opacity="0.6"')); Gl(d, 24, 37, 20, '#ff7a2a', .7)
        for a in (40, 160, 280): R(d, *_cs(a, 15.6, 22.6, 35.6), 2.8, 2.8, P['metal_ll'], sw=.8)
        d.add(circ(50, 46, 5, 'none', sw=3.4)); d.add(circ(50, 46, 5, 'none', sw=1.6, stroke=P['weapon']))
        for a in (0, 60, 120): L(d, *_cs(a, 5, 50, 46), *_cs(a + 180, 5, 50, 46), P['weapon'], 1.1)
        rivets(d, [(6.4, 56), (57.6, 56), (36, 6.4)], r=.9)
    damage(d, 403, [(6, 6, W - 12, W - 12)], holes=1)
    return tier_trim(d, 3)

def own_ore_hold(st):
    """Cevher ambarı 3×2: Kehribar iki tekne + bant, Mavi pencereli silo kapsülleri, Korsan taşan hurda teknesi, Orun şişkin keseler, Kül taş çukurlar, Sayıcılar ayıklanmış sütunlar."""
    W, H = 3 * C, 2 * C; d = Doc(W, H); k = st.key; g = _cc(st, '#6fd3e0')
    if k == 'mavi':
        R(d, 3, 3, 90, 58, _WH(d), rx=14, sw=2.4)
        for i, x in enumerate((11, 38, 65)):
            lvl = (.8, .45, .65)[i]
            R(d, x, 8, 20, 48, _CG(d), rx=10, sw=1.9); R(d, x + 6, 14, 8, 36, '#18222e', rx=4, sw=1.1)
            R(d, x + 7, 15 + 34 * (1 - lvl), 6, 34 * lvl, ('#b07a4a', '#6fd3e0', '#c87a3a')[i], rx=3, sw=0)
            if i == 1: d.emit.append(rect(x + 7, 15 + 34 * (1 - lvl), 6, 34 * lvl, '#6fd3e0', rx=3, sw=0, extra='opacity="0.6"'))
            R(d, x, 28, 20, 2.4, st.p1, sw=.6); R(d, x + 5, 4.6, 10, 5, _M(d), rx=2, sw=1.2)
    elif k == 'korsan':
        _scrap(d, W, H, seed=404)
        G(d, [(8, 13), (85, 9), (79, 54), (14, 57)], _cl(d, P['weapon_d']), 2.2); G(d, [(13, 17), (80, 14), (75, 50), (18, 52)], '#17110e', 1.3)
        _rocks(d, 15, 16, 62, 34, 24, 404, g); _rocks(d, 60, 5, 26, 12, 4, 405)
        Bar(d, 30, 60, 62, 40, P['cargo_l'], 2); G(d, [(60, 36), (70, 34), (71, 44), (63, 45)], _ML(d), 1.3)
        G(d, [(4, 44), (20, 47), (17, 60), (4, 58)], _cl(d, P['cargo_l']), 1.4); rivets(d, [(10, 15), (83, 12), (77, 52), (16, 54)], r=1)
    elif k == 'orun':
        E(d, 48, 32, 45, 29, _M(d), 2.5)
        Tube(d, 'M22,32 H74', P['metal_ll'], 1.6)
        for i, x in enumerate((22, 48, 74)):
            E(d, x, 32, 12.6, 18, P['panel'], 1.8); _rocks(d, x - 8, 32 - 10 + i * 3, 16, 22 - i * 3, 6 - i, 404 + i, g)
            d.add(_ell(x, 32, 11.4, 16.6, P['cargo_l'], 0, extra='opacity="0.4"')); d.add(path(f'M{x - 8},{24} Q{x - 6},{15} {x + 3},{15.6}', 'none', sw=1.2, stroke='#ffffff', extra='opacity="0.45" stroke-linecap="round"'))
    elif k == 'kul':
        _slab(d, W, H)
        for i, (x, y, rx_, ry_) in enumerate(((20, 22, 13, 11), (50, 40, 15, 13), (76, 20, 12, 10))):
            E(d, x, y, rx_, ry_, '#120c10', 1.8)
            for j in range(4 + i):
                a = j * 87 + i * 31; cx, cy = _cs(a, rx_ * .46, x, y); T = _rot(cx, cy, a * 1.7)
                s = poly([T(-3.4, 0), T(0, -1.8), T(4, 0), T(0, 1.8)], g if j % 2 == 0 else P['metal_ll'], sw=.8); d.add(s)
                if j % 2 == 0: d.emit.append(s)
            Gl(d, x, y, rx_ * 1.2, g, .4)
        _pl(d, [(8, 50), (16, 54), (26, 52)], g, 1.1); _pl(d, [(70, 50), (80, 46), (88, 50)], g, 1.1)
    elif k == 'orgu':
        _black(d, W, H); wh = P['weapon']
        for i in range(12):
            col = (wh, P['metal_ll'], '#a8524c')[i // 4]; hgt = (3, 5, 4, 6, 2, 4, 5, 3, 6, 4, 2, 5)[i]
            for j in range(6):
                x, y = 7 + i * 7, 49.6 - j * 8.4
                if j < hgt: R(d, x, y, 5.6, 6.6, col, sw=0)
                else: d.add(rect(x, y, 5.6, 6.6, 'none', sw=.5, stroke=P['metal_l']))
            if i in (3, 7): L(d, 13.3 + i * 7, 7, 13.3 + i * 7, 57, P['metal_l'], .8)
        Lit(d, rect(7 + 8 * 7, 49.6 - 5 * 8.4, 5.6, 6.6, P['accent'], sw=0)); Gl(d, 66, 11, 8, P['accent'], .6)
    else:
        A(d, plate_d(2, 3, 92, 58, st, 8), _M(d), 2.5)
        R(d, 42, 5.6, 12, 52.8, '#17110e', sw=1.3)
        for y in range(9, 56, 6): A(d, f'M44,{y + 3} L48,{y} L52,{y + 3}', sw=1, stroke=P['metal_l'])
        _rocks(d, 43, 10, 10, 40, 4, 77)
        for x in (6, 56):
            R(d, x, 8, 34, 48, '#2a221a', sw=1.4); _rocks(d, x + 1, 10, 32, 44, 22, 404 + x, g)
            d.add(rect(x, 8, 34, 48, 'none', sw=4.4)); d.add(rect(x, 8, 34, 48, 'none', sw=2.2, stroke=P['metal_l']))
            for (cx, cy) in ((x, 8), (x + 34, 8), (x, 56), (x + 34, 56)): R(d, cx - 2.2, cy - 2.2, 4.4, 4.4, st.p1, sw=.8)
    damage(d, 404, [(6, 6, W - 12, H - 12)], holes=1)
    return tier_trim(d, 2)

PARTS.update({'capacitor': lambda st: own_capacitor(st, 1, 2, 414), 'capacitor_large': lambda st: own_capacitor(st, 2, 3, 415),
              'drill_heavy': own_drill, 'refinery': own_refinery, 'ore_hold': own_ore_hold})


def own_repair_bay(st):
    """Onarım atölyesi: Kehribar kaynak kollu tezgâh + alet panosu, Mavi üç kollu onarım beşiği, Korsan hurda yığını + şaloma, Orun iyileştiren koza, Kül örs, Sayıcılar hücre değişimi."""
    W = 2 * C; d = Doc(W, W); k = st.key; g = _cc(st, GREEN)
    if k == 'mavi':
        R(d, 3, 3, 58, 58, _WH(d), rx=18, sw=2.4); O(d, 32, 32, 22, '#18222e', 1.6)
        d.add(circ(32, 32, 19, 'none', sw=1.2, stroke=st.p1))
        for a in (90, 210, 330):
            b, e = _cs(a, 21, 32, 32), _cs(a + 14, 9, 32, 32); Bar(d, b[0], b[1], e[0], e[1], P['armor_l'], 1.8); O(d, b[0], b[1], 3, _M(d), 1.2); Dot(d, e[0], e[1], 1.1, g, .6)
        G(d, _ngon(32, 32, 6.4, 6), _ML(d), 1.4); L(d, 28, 30, 35, 34.6, INK, .9)
        for a in range(0, 360, 40): d.emit.append(circ(*_cs(a + 10, 12 + (a % 3), 32, 32), .7, g, sw=0, extra='opacity="0.8"'))
        Gl(d, 32, 32, 14, g, .4)
    elif k == 'korsan':
        _scrap(d, W, W, seed=413)
        for (pts_, fl) in (([(8, 40), (24, 34), (30, 46), (20, 56), (9, 54)], _ML(d)), ([(22, 44), (40, 40), (44, 54), (28, 58)], _M(d)), ([(36, 34), (52, 36), (56, 50), (42, 48)], _cl(d, P['weapon_d'])), ([(14, 30), (30, 28), (27, 38), (15, 39)], _cl(d, '#e0a23a'))):
            G(d, pts_, fl, 1.5)
        rivets(d, [(12, 44), (26, 50), (48, 42), (38, 52)], r=.8)
        Bar(d, 8, 10, 30, 22, P['metal_ll'], 2.6); R(d, 5, 7, 8, 6, P['weapon'], rx=1, sw=1.1)
        s = poly([(30, 22), (40, 23.6), (46, 27.6), (38, 26.6)], '#bfe0ff', sw=.8); Lit(d, s); Gl(d, 40, 25, 8, '#9fd8ff', .7)
        d.add(circ(49, 14, 6.4, 'none', sw=5.4)); d.add(circ(49, 14, 6.4, 'none', sw=3.4, stroke=P['cream']))
        Bar(d, 44, 28, 56, 22, P['cargo_l'], 1.8); R(d, 53, 17.6, 6.4, 7, P['metal_ll'], sw=1.1, extra='transform="rotate(-27 56 21)"'); Dot(d, 10, 26, 1.1, g, .5)
    elif k == 'orun':
        E(d, 32, 32, 29.5, 28.6, _M(d), 2.5)
        for (q, x, y) in (('M8,14 Q16,16 22,24', 22, 24), ('M56,14 Q48,16 42,24', 42, 24), ('M8,50 Q16,48 22,41', 22, 41), ('M56,50 Q48,48 42,41', 42, 41)):
            Tube(d, q, P['metal_ll'], 1.6); Dot(d, x, y, 1, g, .6)
        E(d, 32, 32, 13.6, 19, _cl(d, '#5fa83a'), 2)
        for i in range(6):
            y = 17 + i * 5.6; w = 13.2 * math.sin(math.radians(18 + i * 28.8))
            s = path(f'M{f(32 - w)},{f(y)} Q32,{f(y + 3.4)} {f(32 + w)},{f(y)}', 'none', sw=1, stroke='#d8ffa0'); d.add(s); d.emit.append(s)
        Gl(d, 32, 32, 18, g, .45)
    elif k == 'kul':
        _slab(d, W, W)
        G(d, [(14, 36), (50, 34), (54, 42), (44, 46), (46, 56), (20, 57), (22, 46), (11, 43)], _ML(d), 2.2)
        cr = [(18, 39), (26, 41), (33, 38.6), (41, 41), (49, 38.6)]; _pl(d, cr, INK, 3, emit=False); _pl(d, cr, g, 1.5)
        for x in (24, 32, 40): L(d, x, 37, x + .6, 43, INK, 1.3)
        G(d, [(24, 8), (44, 6), (47, 20), (38, 26), (26, 24), (21, 16)], _M(d), 2.2); Bar(d, 36, 24, 52, 30, P['metal_ll'], 2.2)
        Gl(d, 33, 40, 14, g, .5); Dot(d, 34, 31, 1, '#ffffff', .6)
    elif k == 'orgu':
        _black(d, W, W); wh = P['weapon']
        for i in range(4):
            for j in range(4):
                x, y = 8 + i * 12.4, 8 + j * 12.4
                if (i, j) == (2, 1): d.add(rect(x, y, 10.4, 10.4, P['panel'], sw=.8, stroke=P['metal_ll'], extra='stroke-dasharray="2 1.6"')); continue
                R(d, x, y, 10.4, 10.4, wh, sw=1)
        x, y = 8 + 2 * 12.4 + 5, 8 + 12.4 - 6
        R(d, x, y, 10.4, 10.4, wh, sw=1.4); Lit(d, rect(x - 2, y - 2, 14.4, 14.4, 'none', sw=1.4, stroke=g)); Gl(d, x + 5.2, y + 5.2, 11, g, .6)
        A(d, f'M{x + 2},{y + 14.6} l-2.4,2.6', sw=1.2, stroke=g)
    else:
        A(d, plate_d(3, 3, 58, 58, st, 9), _M(d), 2.5)
        R(d, 6, 6, 30, 19, '#2a2622', rx=1, sw=1.2)
        Bar(d, 9, 10, 19, 20, P['metal_ll'], 1.6); O(d, 9, 10, 2.2, 'none', 1.4, stroke=P['metal_ll']); Bar(d, 23, 9, 23, 21, P['cargo_l'], 1.5); R(d, 20.4, 8, 5.4, 4, P['metal_ll'], sw=.9)
        A(d, 'M29,10 V20 M29,10 H33 M29,15 H32', sw=1.5, stroke=P['metal_ll'])
        R(d, 6, 33, 36, 24, _cl(d, P['cargo']), sw=1.7); R(d, 9, 37, 8, 7, _ML(d), sw=1.1); R(d, 18.6, 37, 3, 7, _ML(d), sw=1); L(d, 6, 46, 9, 40.6, P['metal_d'], 1.4)
        G(d, [(22, 43), (38, 41), (40, 53), (24, 54)], _ML(d), 1.5); L(d, 27, 44, 30.4, 52.6, INK, .9)
        O(d, 49, 13, 6.4, _ML(d), 1.7); Bar(d, 49, 13, 35, 24, st.p1, 3.2); Bar(d, 35, 24, 31.6, 44, st.p1, 2.6); O(d, 35, 24, 2.8, P['metal_d'], 1.1); O(d, 49, 13, 2.6, P['metal_d'], 1)
        s = poly([_cs(i * 36, 4.6 if i % 2 == 0 else 1.8, 31, 47) for i in range(10)], '#ffffff', sw=.6); Lit(d, s); Gl(d, 31, 47, 9, g, .8)
        for i in range(3): R(d, 45, 40 + i * 5, 13, 3.6, _ML(d), sw=1)
        d.add(rect(46, 30, 5, 5, P['cream'], sw=.8)); d.add(rect(47.6, 31, 1.8, 3, '#3aa860', sw=0)); d.add(rect(47, 31.6, 3, 1.8, '#3aa860', sw=0))
    damage(d, 413, [(6, 6, W - 12, W - 12)], holes=1)
    return tier_trim(d, 3)

def own_fabricator(st):
    """Üretici: Kehribar pres + bant (külçe → levha → dişli), Mavi katman katman basan halka, Korsan parçalama tezgâhı, Orun örü memesi, Kül döküm kalıpları, Sayıcılar kare birleştirici."""
    W = 2 * C; d = Doc(W, W); k = st.key; g = _cc(st, ORNG)
    if k == 'mavi':
        R(d, 3, 3, 58, 58, _WH(d), rx=18, sw=2.4); O(d, 32, 34, 21, '#18222e', 1.6)
        for i in range(6):
            w = 12 * math.sin(math.radians(25 + i * 26)); y = 46 - i * 3.4
            s = _ell(32, y, w, 2.4, g, .7) if i < 4 else _ell(32, y, w, 2.4, 'none', 0, extra=f'stroke="{g}" stroke-width="0.8" stroke-dasharray="1.6 1.6"'); d.add(s)
            if i < 4: d.emit.append(s)
        Gl(d, 32, 40, 14, g, .5)
        A(d, _arc(32, 34, 21, 200, 340), sw=4.6); A(d, _arc(32, 34, 21, 200, 340), sw=2.4, stroke=P['armor_l'])
        Bar(d, 32, 13, 32, 28, P['armor_l'], 2.2); R(d, 28.6, 9, 6.8, 6, st.p1, rx=1.6, sw=1.2); Dot(d, 32, 29.6, 1.2, '#ffffff', .7)
    elif k == 'korsan':
        _scrap(d, W, W, seed=416)
        R(d, 6, 36, 14, 20, _ML(d), sw=1.6); R(d, 4, 44, 4, 4, P['metal_d'], sw=1); R(d, 20, 42, 6, 8, P['metal_d'], sw=1.1)
        G(d, [(16, 22), (34, 18), (37, 31), (19, 35)], _cl(d, '#e0a23a'), 1.6); G(d, [(40, 17), (56, 14), (58, 26), (43, 30)], _cl(d, '#e0a23a'), 1.6)
        d.add(line(22, 21.6, 24.6, 33, INK, 2.4)); d.add(line(47, 16.6, 49.6, 28, INK, 2.4))
        teeth = []
        for i in range(12): teeth += [_cs(i * 30, 8, 39, 37), _cs(i * 30 + 11, 11, 39, 37)]
        G(d, teeth, _ML(d), 1.4); O(d, 39, 37, 3, P['weapon'], 1); Bar(d, 39, 37, 54, 52, P['metal_l'], 2.6)
        for (x, y) in ((37, 24.6), (40.6, 22), (35.6, 20.6), (42, 26)): d.emit.append(circ(x, y, .9, '#ffd27a', sw=0)); d.add(circ(x, y, .9, '#ffd27a', sw=0))
        Gl(d, 39, 24, 8, g, .7); R(d, 44, 46, 13, 10, _cl(d, P['cargo']), sw=1.3)
    elif k == 'orun':
        E(d, 32, 32, 29.5, 28.6, _M(d), 2.5); E(d, 32, 34, 23, 21, P['panel'], 1.5)
        for i in range(7):
            x = 17 + i * 5; s = line(32 + (i - 3) * 1.2, 15, x, 40 + abs(i - 3) * 1.4, '#d8fff4', .8, .8); d.add(s); d.emit.append(s)
        E(d, 32, 12.6, 9, 6.6, _ML(d), 1.9); E(d, 32, 14.6, 3.4, 2, _WP(d), 1)
        A(d, 'M15,42 Q32,34 49,42 Q46,54 32,55 Q18,54 15,42 Z', _cl(d, P['armor']), 1.8)
        for x in (22, 27, 32, 37, 42): A(d, f'M{x},{40 + abs(x - 32) * .14} Q{x + 1},{47} {x},{54 - abs(x - 32) * .2}', sw=.8, stroke=P['metal_d'])
        d.add(path('M34,38.6 Q42,39.6 49,42 Q46,54 36,55', 'none', sw=1.2, stroke='#d8fff4', extra='stroke-dasharray="2 1.6" opacity="0.8"')); Gl(d, 32, 30, 14, P['window'], .3)
    elif k == 'kul':
        _slab(d, W, W)
        O(d, 32, 13, 9, '#120c10', 1.8); s = circ(32, 13, 6.4, g, sw=0); d.add(s); d.emit.append(s); Gl(d, 32, 13, 12, P['ember'], .7)
        for i, x in enumerate((8, 25, 42)):
            pts_ = [(32, 20), (x + 7 + (32 - x - 7) * .4, 27), (x + 7, 34)]; _pl(d, pts_, INK, 3, emit=False); _pl(d, pts_, g, 1.5)
            G(d, [(x, 34), (x + 14, 34), (x + 12.6, 55), (x + 1.4, 55)], '#120c10', 1.6)
            h_ = (16, 10, 4)[i]; Lit(d, rect(x + 2.6, 53 - h_, 8.8, h_, g, sw=0)); Gl(d, x + 7, 48, 8, g, .4)
    elif k == 'orgu':
        _black(d, W, W); wh = P['weapon']; q = 8.4
        d.add(rect(15, 15, q * 4, q * 4, 'none', sw=1, stroke=P['metal_ll'], extra='stroke-dasharray="2 2"'))
        for (i, j) in ((0, 3), (1, 3), (2, 3), (0, 2), (3, 3), (3, 2), (0, 1)): R(d, 15 + i * q, 15 + j * q, q, q, wh, sw=1)
        for (i, j) in ((1, 0), (2, 0), (3, 0), (2, 1)):
            s = rect(15 + i * q, 15 + j * q - 9, q, q, wh, sw=1); d.add(s)
        Lit(d, path(f'M{15 + q - 2},{15 - 11} H{15 + 4 * q + 2} V{15 + q - 7} H{15 + 3 * q + 2} V{15 + 2 * q - 7} H{15 + 2 * q - 2} V{15 + q - 7} H{15 + q - 2} Z', 'none', sw=1.2, stroke=g)); Gl(d, 40, 12, 12, g, .5)
    else:
        A(d, plate_d(3, 3, 58, 58, st, 9), _M(d), 2.5)
        R(d, 5, 37, 54, 17, '#17110e', sw=1.4)
        for x in range(8, 58, 5): L(d, x, 38, x, 53, P['metal'], 1, .7)
        s = rect(8, 41, 10, 8.6, '#ff9a3a', rx=1, sw=1); Lit(d, s); Gl(d, 13, 45, 8, '#ff7a2a', .6)
        R(d, 24, 40, 12, 10.6, _ML(d), sw=1.2)
        gear = []
        for i in range(8): gear += [_cs(i * 45 - 10, 7.6, 48, 45.4), _cs(i * 45 + 10, 7.6, 48, 45.4), _cs(i * 45 + 14, 5.6, 48, 45.4), _cs(i * 45 + 31, 5.6, 48, 45.4)]
        G(d, gear, _ML(d), 1.2); O(d, 48, 45.4, 2.2, '#17110e', .8)
        for x in (15, 49): R(d, x - 2.4, 6, 4.8, 31, P['metal_d'], sw=1.2)
        R(d, 10, 6, 44, 9, _ML(d), rx=1, sw=1.8); _hz(d, 12, 8, 40, 3.4, st)
        R(d, 27, 15, 10, 13, P['metal_ll'], sw=1.2); R(d, 21, 26, 22, 9.6, _cl(d, st.p1), rx=1, sw=1.7); L(d, 23, 33, 41, 33, INK, 1)
        for (x, y) in ((22, 38.6), (40, 39), (19, 36)): d.emit.append(circ(x, y, .8, '#ffd27a', sw=0))
        rivets(d, [(6.6, 6.6), (57.4, 6.6)], r=.9)
    damage(d, 416, [(6, 6, W - 12, W - 12)], holes=1)
    return tier_trim(d, 3)

def own_magazine(st):
    """Cephanelik: Kehribar beşikte dört füze, Mavi döner tambur, Korsan sandık + eğri roket yığını, Orun tohum kabuğu, Kül kıymık rafı, Sayıcılar sayım ızgarası."""
    W = 2 * C; d = Doc(W, W); k = st.key; wl = P['weapon_l']
    if k == 'mavi':
        R(d, 3, 3, 58, 58, _WH(d), rx=18, sw=2.4); O(d, 32, 32, 25, _M(d), 1.9); O(d, 32, 32, 21.6, '#18222e', 1.4)
        for i, a in enumerate(range(0, 360, 60)):
            x, y = _cs(a, 14, 32, 32)
            if i == 4: d.add(circ(x, y, 5.6, 'none', sw=1, stroke=P['metal_ll'], extra='stroke-dasharray="2 1.6"')); continue
            O(d, x, y, 5.8, _WP(d), 1.4); O(d, x, y, 2.2, P['cream'], .7)
        O(d, 32, 32, 6, _WH(d), 1.7); O(d, 32, 32, 2.6, st.p1, 1); Dot(d, 32, 8.6, 1.2, wl, .6)
    elif k == 'korsan':
        _scrap(d, W, W, seed=417)
        R(d, 6, 33, 31, 24, _cl(d, P['cargo']), sw=1.8); A(d, 'M7.6,34.6 L35.4,55.4 M35.4,34.6 L7.6,55.4', sw=1.1, extra='opacity="0.6"'); R(d, 14, 41, 15, 8, P['cream'], sw=.9); L(d, 16.6, 45, 26.4, 45, P['weapon'], 1.8)
        for (x, y, ln, rot, col) in ((10, 10, 34, 8, P['metal_ll']), (14, 18, 30, -6, P['weapon']), (30, 24, 26, 20, P['metal_l']), (38, 40, 20, -30, P['cargo_l']), (40, 50, 18, 6, P['metal_ll'])):
            s = rect(x, y - 2.6, ln, 5.2, _cl(d, col), rx=1, sw=1.2) + poly([(x + ln, y - 2.6), (x + ln + 5, y), (x + ln, y + 2.6)], P['weapon'], sw=1) + poly([(x, y - 2.6), (x - 2.4, y - 5), (x + 4, y - 2.6)], P['metal_d'], sw=.7) + poly([(x, y + 2.6), (x - 2.4, y + 5), (x + 4, y + 2.6)], P['metal_d'], sw=.7)
            d.add(f'<g transform="rotate({rot} {x + ln / 2} {y})">{s}</g>')
        Dot(d, 57, 8, 1.3, P['ember'])
    elif k == 'orun':
        E(d, 32, 32, 28.6, 29.5, _M(d), 2.5); E(d, 32, 32, 22.6, 24, P['panel'], 1.5); L(d, 32, 8.6, 32, 55.4, P['metal_ll'], 1.2)
        for j, (y, xs) in enumerate(((17, (21, 43)), (27, (16, 27, 37, 48)), (38, (16, 27, 37, 48)), (48.6, (21, 43)))):
            for x in xs:
                if (j, x) == (2, 37): continue
                E(d, x, y, 4.4, 4, _WP(d), 1.2, rot=20 if x < 32 else -20); d.emit.append(circ(x + (1.4 if x < 32 else -1.4), y - 1, .9, wl, sw=0))
        Gl(d, 32, 32, 18, wl, .25)
    elif k == 'kul':
        _slab(d, W, W)
        for x in (12, 46): R(d, x, 7, 5, 50, P['metal_d'], sw=1.4)
        for i, y in enumerate((12, 22, 32, 42, 52)):
            ln = 40 - (i % 2) * 5
            G(d, [(8, y - 2.8), (8 + ln * .7, y - 3.4), (8 + ln, y), (8 + ln * .7, y + 3.4), (8, y + 2.8)], (_ML(d), d.cel(P['metal_ll'], P['armor_l'], P['metal_l']))[i % 2], 1.4)
            Lit(d, line(8.6, y, 13.6, y, wl, 1.8)); Gl(d, 10, y, 4, P['ember'], .6)
    elif k == 'orgu':
        _black(d, W, W); wh = P['weapon']
        for i in range(4):
            for j in range(4):
                x, y = 8 + i * 12.4, 8 + j * 12.4
                if (i, j) in ((3, 0), (2, 3)): d.add(rect(x, y, 10.4, 10.4, 'none', sw=.8, stroke=P['metal_ll'])); continue
                R(d, x, y, 7.4, 10.4, wh, sw=1); s = rect(x + 7.4, y + 2, 3, 6.4, P['accent'], sw=.7); d.add(s); d.emit.append(s)
    else:
        A(d, plate_d(3, 3, 58, 58, st, 9), _M(d), 2.5)
        for x in (14, 38): R(d, x, 6, 3.4, 52, P['metal_d'], sw=1.1)
        for i, y in enumerate((14, 26, 38, 50)):
            R(d, 9, y - 3.6, 37, 7.2, _ML(d), rx=1, sw=1.4); G(d, [(46, y - 3.6), (54.4, y), (46, y + 3.6)], _WP(d), 1.3)
            G(d, [(9, y - 3.6), (6, y - 5.6), (13, y - 3.6)], P['metal_d'], .8); G(d, [(9, y + 3.6), (6, y + 5.6), (13, y + 3.6)], P['metal_d'], .8)
            R(d, 22, y - 3.6, 2.6, 7.2, st.p1, sw=.6); R(d, 28, y - 1.4, 8, 2.8, P['cream'], sw=.5); d.emit.append(circ(51, y, .8, wl, sw=0))
        _hz(d, 56, 7, 3.4, 50, st, step=4); rivets(d, [(6.4, 6.4), (6.4, 57.6)], r=.9)
    damage(d, 417, [(6, 6, W - 12, W - 12)], holes=1)
    return tier_trim(d, 2)

def own_quarters(st):
    """Kamara: Kehribar ranzalar + dolaplar, Mavi uyku kapsülleri, Korsan hamak + sandık masa, Orun yuvalar, Kül ocaklı oyuklar, Sayıcılar şarj yuvaları."""
    W = 2 * C; d = Doc(W, W); k = st.key
    if k == 'mavi':
        R(d, 3, 3, 58, 58, _WH(d), rx=18, sw=2.4); O(d, 32, 32, 24, '#22303e', 1.5)
        for a in (-90, 30, 150):
            x, y = _cs(a, 14, 32, 32); E(d, x, y, 10.6, 6, _WH(d), 1.5, rot=a + 90); T = _rot(x, y, a + 90)
            d.add(_ell(T(1.6, 0)[0], T(1.6, 0)[1], 6.6, 4, st.p1, .8, a + 90)); d.add(_ell(T(-6.4, 0)[0], T(-6.4, 0)[1], 2.4, 3, P['cream'], .7, a + 90))
        O(d, 32, 32, 4.4, _cl(d, st.p1), 1.2); Dot(d, 32, 32, 1, '#bfe6ff', .5)
    elif k == 'korsan':
        _scrap(d, W, W, seed=418); G(d, [(7, 9), (57, 8), (57, 56), (8, 56)], '#2a1f19', 1.4)
        G(d, [(30, 36), (54, 34), (55, 52), (31, 54)], _cl(d, P['weapon_d']), 1.2); A(d, 'M33,39 L52,37.6 M33.6,50.6 L52.4,49.6', sw=.9, stroke=P['accent'], extra='opacity="0.7"')
        for (y, col) in ((15, P['cargo_l']), (27, P['accent'])):
            A(d, f'M8,{y - 2} Q32,{y + 9} 56,{y - 3}', sw=8.4); A(d, f'M8,{y - 2} Q32,{y + 9} 56,{y - 3}', sw=6, stroke=col); A(d, f'M8,{y - 2} Q32,{y + 9} 56,{y - 3}', sw=.8, extra='stroke-dasharray="3 2" opacity="0.5"')
            O(d, 8, y - 2, 1.6, P['metal_ll'], .8); O(d, 56, y - 3, 1.6, P['metal_ll'], .8)
        R(d, 10, 38, 14, 13, _cl(d, P['cargo']), sw=1.4); R(d, 13, 40.6, 3.4, 7, _cl(d, '#3f6a4a'), rx=1.4, sw=.8); O(d, 20, 46, 1.8, P['cream'], .6); Dot(d, 12.6, 54, 1.1, '#ffb060', .6)
    elif k == 'orun':
        E(d, 32, 32, 29.5, 28.6, _M(d), 2.5)
        for (x, y) in ((20, 20), (44, 20), (20, 44), (44, 44)):
            O(d, x, y, 10.4, P['panel'], 1.6)
            for r_ in (8, 5.6): d.add(circ(x, y, r_, 'none', sw=1.1, stroke=P['cargo_l'], extra='opacity="0.8"'))
            E(d, x, y, 4.6, 2.8, _ML(d), 1, rot=(x + y) * 3); d.emit.append(circ(x + 2, y - .6, .7, P['window'], sw=0))
        O(d, 32, 32, 3, _WP(d), 1.1); Gl(d, 32, 32, 6, P['weapon_l'], .5)
    elif k == 'kul':
        _slab(d, W, W); g = P['weapon_l']
        for (x, y) in ((8, 8), (38, 8), (8, 42)):
            G(d, [(x, y + 2), (x + 17, y), (x + 18, y + 13), (x + 1, y + 14)], '#120c10', 1.6); G(d, [(x + 3, y + 4), (x + 15, y + 3), (x + 15.6, y + 11), (x + 3.6, y + 11.6)], _ML(d), 1); G(d, [(x + 3, y + 4), (x + 7, y + 3.6), (x + 7.4, y + 11.4), (x + 3.6, y + 11.6)], P['metal_ll'], .6)
        O(d, 44, 46, 8.6, '#120c10', 1.8); s = poly([(40, 49), (42, 43), (44.6, 46.6), (47, 41.6), (48.6, 49)], g, sw=0); d.add(s); d.emit.append(s); Gl(d, 44, 46, 13, P['ember'], .7)
        _pl(d, [(28, 28), (32, 32), (30, 37)], g, 1)
    elif k == 'orgu':
        _black(d, W, W); wh = P['weapon']
        for i in range(2):
            for j in range(2):
                x, y = 8 + i * 25, 8 + j * 25; hot = (i, j) == (0, 1)
                R(d, x, y, 23, 23, P['panel'], sw=1.2, stroke=wh); R(d, x + 7, y + 4, 9, 11, wh, sw=.9); R(d, x + 9.4, y + 6, 4.2, 3, P['metal'], sw=0)
                s = rect(x + 4, y + 18, 15 * (.4 if hot else 1), 2.4, P['accent'] if hot else wh, sw=0); d.add(s)
                if hot: d.emit.append(s)
    else:
        A(d, plate_d(3, 3, 58, 58, st, 9), _M(d), 2.5); R(d, 6, 6, 52, 52, '#3a322a', rx=1, sw=1.2)
        for (x, y) in ((8, 8), (8, 23), (33, 8), (33, 23)):
            R(d, x, y, 23, 12, _cl(d, P['metal_l']), rx=1, sw=1.2); R(d, x + 7, y + 1.4, 14.6, 9.2, _cl(d, st.p1), rx=1, sw=.8); R(d, x + 1.6, y + 2.6, 4.6, 6.8, P['cream'], rx=1, sw=.7)
        for i in range(4):
            R(d, 8 + i * 7.6, 42, 6.6, 14, _ML(d), sw=1); L(d, 9.6 + i * 7.6, 45, 13 + i * 7.6, 45, INK, .8); L(d, 9.6 + i * 7.6, 47, 13 + i * 7.6, 47, INK, .8); d.add(circ(13 + i * 7.6, 51, .7, INK, sw=0))
        O(d, 48, 48, 7.4, _cl(d, P['cargo']), 1.5); O(d, 46, 46.4, 1.8, P['cream'], .7); R(d, 49, 48.6, 4, 2.6, P['cream'], sw=.6); Dot(d, 56, 39, .9, '#ffd27a', .4)
    damage(d, 418, [(6, 6, W - 12, W - 12)], holes=1)
    return d

PARTS.update({'repair_bay': own_repair_bay, 'fabricator': own_fabricator, 'missile_magazine': own_magazine, 'quarters': own_quarters})


# ================================================================ 6. BÖLÜM: ORTAK KALAN SİLAH / ARAÇ ve Kehribar ikincilleri
def own_mining_laser(st):
    """Kazı lazeri (+x): Kehribar bobinli kesici + yakut kafa, Mavi kristal çubuk, Korsan tüplü şaloma, Orun hortum, Kül kıymık demeti, Sayıcılar basamaklı iğne."""
    W = 2 * C; d = Doc(W, C); k = st.key; g = P['mining_glow'] if k != 'orgu' else P['accent']
    if k == 'mavi':
        R(d, 3, 8, 24, 16, _WH(d), rx=8, sw=2.2); A(d, 'M5,18 Q15,23 25,18', sw=1.5, stroke=st.p1)
        G(d, [(22, 12.4), (56, 14.6), (61, 16), (56, 17.4), (22, 19.6)], _MN(d), 1.5); d.emit.append(poly([(24, 15), (56, 15.4), (60, 16), (56, 16.6), (24, 17)], g, sw=0, extra='opacity="0.8"'))
        for x in (32, 44): Ering(d, x, 16, 1.8, 6.4 - (x - 32) * .14, P['armor_l'], 1.4)
        O(d, 13, 15.4, 4, _MN(d), 1.2); Gl(d, 60, 16, 7, g, .8)
    elif k == 'korsan':
        _scrap(d, 30, C, seed=71)
        for y, col in ((10.6, P['weapon']), (20.6, P['metal_ll'])):
            R(d, 5, y - 4, 21, 8, _cl(d, col), rx=4, sw=1.4); R(d, 25.6, y - 1.6, 3.4, 3.2, P['metal_d'], sw=.8)
        Bar(d, 13, 5, 14, 27, P['accent'], 1.4)
        Tube(d, 'M29,10.6 Q36,10.6 38,15 M29,20.6 Q36,20.6 38,17', P['metal_ll'], 1.3)
        R(d, 37, 13.4, 16, 5.2, _ML(d), sw=1.3); G(d, [(53, 12.6), (58, 14.6), (58, 17.4), (53, 19.4)], _MN(d), 1.2)
        Lit(d, poly([(58, 14.8), (63, 16), (58, 17.2)], g, sw=0)); Gl(d, 60, 16, 7, g, .8)
    elif k == 'orun':
        E(d, 12, 16, 9.4, 10.6, _M(d), 2.2); E(d, 13, 16, 4, 4.6, _MN(d), 1.2)
        for i in range(6):
            x = 20 + i * 6.4; r_ = 6 - i * .8; E(d, x + 3, 16, 4.4, r_, (_ML(d), _M(d))[i % 2], 1.3)
        G(d, [(56, 13.6), (62, 16), (56, 18.4)], _MN(d), 1.1); d.emit.append(circ(61, 16, 1.2, '#ffffff', sw=0)); Gl(d, 60, 16, 7, g, .8)
        for (x, y) in ((27, 8.6), (40, 22.4)): Dot(d, x, y, 1, g, .5)
    elif k == 'kul':
        G(d, [(3, 8), (16, 5), (22, 11), (22, 21), (16, 27), (3, 24)], _M(d), 2.2)
        for (y0, y1, ln) in ((9, 14, 50), (23, 18, 46)): G(d, [(14, y0), (14 + ln * .6, y0 + (y1 - y0) * .5), (14 + ln, 16), (16, y1)], (_ML(d), _M(d))[y0 > 16], 1.6)
        s = poly([(18, 14.6), (58, 15.6), (62, 16), (58, 16.4), (18, 17.4)], g, sw=0); d.add(poly([(17, 13.8), (58, 15), (63, 16), (58, 17), (17, 18.2)], '#120c10', sw=.9)); Lit(d, s); Gl(d, 58, 16, 8, g, .8); Gl(d, 30, 16, 8, P['ember'], .4)
    elif k == 'orgu':
        _black(d, 24, C); R(d, 7, 9, 10, 14, P['weapon'], sw=1.2); Lit(d, rect(10, 13.6, 4, 4.8, g, sw=0))
        for i, (x, h) in enumerate(((21, 12), (31, 9), (40, 6.4), (48, 4.4))): R(d, x, 16 - h / 2.0, 9.6 - i, h, P['weapon'], sw=1.2)
        Lit(d, rect(55, 14.8, 6.4, 2.4, g, sw=.6)); Gl(d, 59, 16, 7, g, .8)
    else:
        A(d, plate_d(2, 5, 22, 22, st, 6), _M(d), 2.4); _hz(d, 4.4, 7.4, 4, 17.2, st, step=3); R(d, 11, 10, 9, 12, _cl(d, st.p2), rx=1, sw=1.1); Dot(d, 15.5, 16, 1.4, g, .6)
        R(d, 22, 11, 27, 10, _MN(d), rx=1, sw=1.8)
        for x in range(25, 48, 4): d.add(line(x, 10, x + 2.4, 22, INK, 2.6)); d.add(line(x, 10, x + 2.4, 22, COPPER, 1.2))
        G(d, [(48, 7.6), (60, 10.6), (60, 21.4), (48, 24.4)], _ML(d), 1.9); O(d, 57.6, 16, 3.4, '#140f0d', 1.1); Lit(d, circ(57.6, 16, 2.2, g, sw=0)); d.emit.append(circ(57.6, 16, 1, '#ffffff', sw=0)); Gl(d, 58, 16, 8, g, .85)
        Tube(d, 'M12,26.6 Q30,31 46,24.6', P['metal_ll'], 1.2)
    damage(d, 71, [(20, 6, 30, 20)], holes=0)
    return d

def own_ion_cannon(st):
    """İyon topu (+x): Kehribar yalıtkan diskli sargılı namlu, Mavi küre + yüzen halkalar, Korsan cam kavanoz bobini, Orun yılanbalığı, Kül fırtına yarığı, Sayıcılar plaka dizisi."""
    W = 2 * C; d = Doc(W, C); k = st.key; g = _cc(st, '#9ad8ff'); gd = _cc(st, '#5ac8ff')
    if k == 'mavi':
        Lit(d, line(20, 16, 60, 16, g, 1.2)); O(d, 13, 16, 10, _WH(d), 2.2); O(d, 13, 16, 6, _glass(d), 1.3); gloss(d, 7.6, 10, 4.4, 4.4); Gl(d, 13, 16, 8, gd, .5)
        for i, x in enumerate((29, 39, 48, 56)): Ering(d, x, 16, 2.2 - i * .3, 9 - i * 1.8, P['armor_l'], 1.5); d.emit.append(circ(x, 16, 1, g, sw=0))
        Gl(d, 60, 16, 7, gd, .8)
    elif k == 'korsan':
        _scrap(d, 28, C, seed=93)
        R(d, 6, 8, 15, 17, _glass(d, '#2a4a6a', '#9ad8ff', '#16283a'), rx=3, sw=1.6); R(d, 8, 5.4, 11, 3.6, P['metal_ll'], sw=1); L(d, 13.5, 9, 13.5, 21, P['metal_ll'], 1.4); Gl(d, 13.5, 16, 8, gd, .5)
        q = 'M22,16 ' + ' '.join(f'q2.2,{-7 if i % 2 == 0 else 7} 4.4,0' for i in range(7))
        Tube(d, q, COPPER, 1.5); R(d, 22, 14.6, 31, 2.8, P['metal_d'], sw=.9)
        for sg in (-1, 1): G(d, [(52, 16 + sg * 1.6), (61, 16 + sg * 6), (62, 16 + sg * 4), (55, 16 + sg * .6)], _ML(d), 1.1)
        Lit(d, path('M58,12 L59.6,15 L57.6,16.4 L59.6,20', 'none', sw=1, stroke=g)); Gl(d, 59, 16, 6, gd, .8); Bar(d, 9, 26, 20, 25.4, P['accent'], 1.2)
    elif k == 'orun':
        q = 'M6,18 C16,6 26,26 36,15 C42,9 50,13 56,16'
        Tube(d, q, _tone(P['metal_l'], 1.0), 6.4); A(d, q, sw=1.2, stroke=P['metal_ll'], extra='opacity="0.7"')
        for (x, y) in ((12, 13), (21, 17.6), (30, 19), (38, 13.6), (47, 12.6)): Lit(d, circ(x, y, 1.2, g, sw=.5)); Gl(d, x, y, 3.4, gd, .5)
        E(d, 8, 17.4, 5.6, 6, _M(d), 2); G(d, [(55, 14), (62, 12), (58, 16), (62, 20), (55, 18)], _WP(d), 1.1); Gl(d, 60, 16, 6, gd, .7)
    elif k == 'kul':
        G(d, [(3, 9), (15, 5), (21, 11), (21, 21), (15, 27), (3, 23)], _M(d), 2.2)
        G(d, [(12, 6), (40, 8), (61, 13), (40, 13.4), (14, 13)], _ML(d), 1.7); G(d, [(12, 26), (40, 24), (58, 19), (40, 18.6), (14, 19)], _M(d), 1.7)
        for x in range(18, 56, 7): _pl(d, [(x, 13.2), (x + 2, 15.4), (x - .6, 16.6), (x + 1.4, 18.8)], g, 1)
        Gl(d, 40, 16, 12, gd, .5); Dot(d, 60, 16, 1.2, '#ffffff', .7)
    elif k == 'orgu':
        _black(d, 22, C); R(d, 7, 10, 9, 12, P['weapon'], sw=1.2); Lit(d, rect(9.6, 14, 3.8, 4, g, sw=0))
        R(d, 19, 14.6, 41, 2.8, P['weapon'], sw=1)
        for i, x in enumerate(range(24, 58, 6)): R(d, x, 16 - (9 - i * .8), 2.6, 18 - i * 1.6, P['weapon'], sw=.9); d.emit.append(rect(x + 2.9, 15.2, 2.6, 1.6, g, sw=0, extra='opacity="0.7"'))
        Gl(d, 59, 16, 6, g, .7)
    else:
        A(d, plate_d(2, 5, 24, 22, st, 6), _M(d), 2.4); O(d, 13, 16, 6.6, _cl(d, '#3a78b8'), 1.5); d.emit.append(circ(13, 16, 3.4, g, sw=0, extra='opacity="0.7"')); Gl(d, 13, 16, 8, gd, .6)
        R(d, 22, 12, 34, 8, _ML(d), sw=1.7)
        for x in range(25, 52, 3): L(d, x, 12.4, x, 19.6, COPPER, 1.2)
        for x in (28, 38, 48): R(d, x - 1.4, 7.6, 2.8, 16.8, P['cream'], rx=1.2, sw=.9); d.emit.append(rect(x + 1.6, 13, 1.6, 6, g, sw=0, extra='opacity="0.6"'))
        for sg in (-1, 1): G(d, [(55, 16 + sg * 4), (62, 16 + sg * 7), (62, 16 + sg * 4.6), (57, 16 + sg * 1.6)], P['metal_ll'], 1)
        d.emit.append(circ(60, 16, 1.6, '#e0f6ff', sw=0)); Gl(d, 60, 16, 8, gd, .9); rivets(d, [(5.6, 8.6), (5.6, 23.4)], r=.8)
    damage(d, 93, [(4, 6, 50, 20)], holes=0)
    return d

def own_repair_beam(st):
    """Onarım ışını (+x): Kehribar mafsallı çanak + artı kutusu, Mavi hale halkası, Korsan püskürtme tabancası + yama, Orun çiçekli dokunaç, Kül dağlama kıymığı, Sayıcılar artı imleci."""
    W = 2 * C; d = Doc(W, C); k = st.key; g = _cc(st, '#8ae8a8'); gd = _cc(st, '#6af090')
    if k == 'mavi':
        R(d, 4, 10, 20, 12, _WH(d), rx=6, sw=2); R(d, 20, 14.4, 22, 3.2, _WH(d), rx=1.6, sw=1.2); O(d, 12, 16, 3, _cl(d, '#3aa860'), 1)
        Ering(d, 48, 16, 4, 11.6, P['armor_l'], 2.2); Ering(d, 48, 16, 2.4, 7, g, 1, 0, lit=True); Lit(d, circ(48, 16, 1.8, '#ffffff', sw=.5)); Gl(d, 50, 16, 10, gd, .7)
    elif k == 'korsan':
        _scrap(d, 26, C, seed=99)
        G(d, [(6, 8), (18, 7), (19, 16), (7, 17)], _cl(d, '#e0a23a'), 1.2); G(d, [(10, 16), (22, 15), (22.6, 25), (11, 25.6)], _ML(d), 1.2); rivets(d, [(8, 9.6), (17, 9), (12.6, 23.6), (20.6, 17)], r=.7)
        R(d, 26, 12.6, 22, 6.8, _ML(d), rx=1, sw=1.5); G(d, [(30, 19.4), (36, 19.4), (34, 27), (29, 26)], _cl(d, P['cargo_l']), 1.2); O(d, 33, 8.6, 4.4, _cl(d, '#3aa860'), 1.2)
        G(d, [(48, 11.6), (55, 9.6), (55, 22.4), (48, 20.4)], P['metal_ll'], 1.2)
        for i, (x, y) in enumerate(((57.6, 12), (60, 16), (57.6, 20), (61.6, 13.4), (61.6, 18.6))): d.emit.append(circ(x, y, .9, g, sw=0)); d.add(circ(x, y, .9, g, sw=0))
        Gl(d, 59, 16, 6, gd, .6)
    elif k == 'orun':
        E(d, 10, 16, 8, 9.4, _M(d), 2.2); Tube(d, 'M16,16 C26,8 34,24 46,16', P['metal_ll'], 2.6)
        for a in (-70, -35, 0, 35, 70):
            T = _rot(48, 16, a); G(d, [T(0, -2.4), T(8, -3.4), T(12.6, 0), T(8, 3.4), T(0, 2.4)], _cl(d, '#4ab870'), 1.1)
        Lit(d, circ(49.6, 16, 2.6, g, sw=.7)); d.emit.append(circ(49.6, 16, 1.2, '#ffffff', sw=0)); Gl(d, 52, 16, 10, gd, .7)
    elif k == 'kul':
        G(d, [(3, 8), (15, 5), (21, 11), (21, 21), (15, 27), (3, 24)], _M(d), 2.2)
        G(d, [(15, 10), (44, 12.6), (60, 16), (44, 19.4), (15, 22), (20, 16)], _ML(d), 1.9); L(d, 20, 16, 58, 16, P['metal_d'], .9)
        cr = [(24, 16), (32, 14.4), (40, 17), (50, 15.6)]; _pl(d, cr, g, 1.3); Lit(d, poly([(55, 16), (58, 14.2), (61.6, 16), (58, 17.8)], '#ffffff', sw=.6)); Gl(d, 58, 16, 8, gd, .8)
    elif k == 'orgu':
        _black(d, 24, C); wh = P['weapon']; R(d, 9, 13.8, 10, 4.4, wh, sw=0); R(d, 11.8, 11, 4.4, 10, wh, sw=0)
        R(d, 24, 14.6, 20, 2.8, wh, sw=1)
        for (sx, sy) in ((1, 1), (1, -1)): A(d, f'M48,{16 + sy * 10} H58 V{16 + sy * 4}', sw=3.4); A(d, f'M48,{16 + sy * 10} H58 V{16 + sy * 4}', sw=1.6, stroke=wh)
        Lit(d, rect(49, 15, 6, 2, g, sw=0)); Lit(d, rect(51, 13, 2, 6, g, sw=0)); Gl(d, 52, 16, 8, g, .7)
    else:
        A(d, plate_d(2, 4, 26, 24, st, 6), _M(d), 2.4); R(d, 7, 9, 14, 14, P['cream'], rx=2, sw=1.3); d.add(rect(12, 11, 4, 10, '#3aa860', sw=0)); d.add(rect(9, 14, 10, 4, '#3aa860', sw=0))
        Bar(d, 26, 20, 36, 11, st.p1, 2.6); Bar(d, 36, 11, 46, 16, st.p1, 2.4); O(d, 36, 11, 2.6, P['metal_d'], 1.1); O(d, 26, 20, 2.6, P['metal_d'], 1.1)
        A(d, 'M46,5.6 C57,8 60.6,12 60.6,16 C60.6,20 57,24 46,26.4 C50,20 50,12 46,5.6 Z', _cl(d, '#4ab870'), 1.9)
        Lit(d, circ(53.6, 16, 2.2, '#eaffef', sw=.5)); Gl(d, 54, 16, 10, gd, .8); Tube(d, 'M22,26 Q34,30.6 44,22', P['metal_ll'], 1.1)
    damage(d, 99, [(4, 6, 40, 20)], holes=0)
    return d

def kb_pd(st):
    """Kehribar nokta savunma 1×1: tamburlu üç namlu + küçük arama çanağı."""
    d = Doc(C, C); wl = P['weapon_l']
    A(d, plate_d(2, 3, 22, 26, st, 6), _M(d), 2.3); _hz(d, 20, 6, 2.6, 20, st, step=3)
    R(d, 15, 10.6, 6, 10.8, _MD(d), rx=1, sw=1.1)
    for y in (12.4, 16, 19.6): R(d, 20, y - 1.2, 10, 2.4, _ML(d), sw=.9); d.emit.append(circ(29.6, y, .8, wl, sw=0))
    R(d, 26, 11, 1.8, 10, P['metal_d'], sw=.7)
    O(d, 11.4, 16, 7, _ML(d), 1.7); O(d, 11.4, 16, 4.4, P['metal_d'], 1)
    for a in range(0, 360, 60): L(d, *_cs(a, 1.8, 11.4, 16), *_cs(a, 4.2, 11.4, 16), P['metal_ll'], .8)
    E(d, 7, 6.6, 3.6, 2.4, _ML(d), 1, rot=-30); Dot(d, 8.6, 5.4, .8, '#ffd060', .5); rivets(d, [(5, 26), (17.6, 26)], r=.7)
    damage(d, 89, [(4, 4, C - 8, C - 8)], holes=0)
    return d

def kb_torpedo(st):
    """Kehribar torpido kovanı 3×1: açık beşikte tek kalın torpido (bilezik, şablon yazı, kırmızı başlık), arkada itme pistonu, kelepçeler."""
    W = 3 * C; d = Doc(W, C); wl = P['weapon_l']
    A(d, plate_d(2, 3, W - 6, 26, st, 6), _M(d), 2.5); R(d, 17, 7, 71, 18, '#1d1714', rx=1, sw=1.4)
    R(d, 5, 9, 10, 14, _ML(d), rx=1, sw=1.5); R(d, 15, 13.6, 9, 4.8, P['metal_ll'], sw=1); _hz(d, 5.6, 5, 9, 2.6, st, step=3)
    R(d, 24, 10.4, 50, 11.2, _cl(d, P['metal_ll']), rx=2, sw=1.7)
    G(d, [(74, 10.4), (84, 11.6), (91, 16), (84, 20.4), (74, 21.6)], _WP(d), 1.7); d.emit.append(circ(88, 16, 1, wl, sw=0))
    for x in (30, 68): R(d, x, 10.4, 2.6, 11.2, st.p1, sw=.6)
    R(d, 40, 13.4, 16, 5.2, P['cream'], sw=.6)
    for i in range(4): L(d, 42.6 + i * 3.4, 14.6, 42.6 + i * 3.4, 17.4, INK, 1)
    G(d, [(24, 10.4), (20, 7.4), (28, 10.4)], P['metal_d'], .9); G(d, [(24, 21.6), (20, 24.6), (28, 21.6)], P['metal_d'], .9)
    for x in (35, 60): R(d, x, 6, 4, 4.6, _ML(d), sw=1); R(d, x, 21.4, 4, 4.6, _ML(d), sw=1)
    for x in (22, 46, 70): d.emit.append(circ(x, 26.6, .9, '#ffd27a', sw=0)); d.add(circ(x, 26.6, .9, '#ffd27a', sw=.4))
    rivets(d, [(5, 26), (88.6, 5.6)], r=.8)
    damage(d, 97, [(6, 4, W - 12, C - 8)], holes=1)
    return d


# ---------------------------------------------------------------- Kehribar engine2 ailesi + türe özel üç motor
_P0 = dict(P)
def _as(key, fn):
    """Çizimi her ırk için belirli bir ırkın paletiyle üretir (türe özel motor: o türün teknolojisi)."""
    def g_(st):
        save = dict(P); P.clear(); P.update(_P0)
        if key == 'orgu': P.update(P_ORGU)
        P.update(getattr(STYLES[key], 'partpal', {}))
        try: return fn(STYLES[key])
        finally: P.clear(); P.update(save)
    return g_

def kb_engine2(st, wc, hc, ramp, glow, kind, bells, tier, unique, seed):
    """Kehribar ikincil motorlar, tür başına ayrı makine: çan + turbopompa + tank (bell), ızgaralı iyon iticisi (ion), gimbal halkası (vector),
    dilimli art yakıcı (petal), bakır çemberli manyetik lüle + tambur (coil), kafesli küre (sphere), rezonans halkası (ring)."""
    W, H = wc * C, hc * C; d = Doc(W, H); mn = float(min(W, H)); s = max(.5, mn / 64.0); bx = W * .42; bh = H / float(bells); ink = 1.2 + s
    tone = _cl(d, ramp[0]); bw = W - bx
    A(d, plate_d(bx - 2, 3, bw, H - 6, st, mn * .14), _M(d), 1.4 + s)
    if min(wc, hc) >= 2: _hz(d, W - 7, H * .16, 3, H * .68, st, step=4)
    for b in range(bells):
        y0 = b * bh; cy = y0 + bh / 2.0
        if kind == 'ion':
            R(d, 2, y0 + bh * .1, bx + 1, bh * .8, _MD(d), rx=1, sw=ink); R(d, 4.4, y0 + bh * .17, bx - 4, bh * .66, '#10202a', sw=.9)
            n = max(2, int(bh * .66 / (4.4 * s)))
            for i in range(1, n): d.emit.append(line(5, y0 + bh * .17 + bh * .66 * i / n, bx - .4, y0 + bh * .17 + bh * .66 * i / n, glow, .9 * s + .3, .9))
            for i in range(1, 3): L(d, 4.4 + (bx - 4) * i / 3.0, y0 + bh * .17, 4.4 + (bx - 4) * i / 3.0, y0 + bh * .83, P['metal_l'], .8)
            d.emit.append(f'<ellipse cx="5" cy="{f(cy)}" rx="{f(bx * .6)}" ry="{f(bh * .4)}" fill="{d.glow(glow, .6)}"/>')
            R(d, bx - 1, cy - 2.4 * s, 5 * s, 4.8 * s, P['metal_ll'], sw=.9)
        elif kind == 'petal':
            m = bh * .06; n = 6; ty0, ty1 = cy - bh * .2, cy + bh * .2
            for q in range(n):
                G(d, [(bx + 2, ty0 + (ty1 - ty0) * q / n), (3, y0 + m + (bh - 2 * m) * q / n), (3, y0 + m + (bh - 2 * m) * (q + 1) / n), (bx + 2, ty0 + (ty1 - ty0) * (q + 1) / n)], (_ML(d), _M(d))[q % 2], .8 + s * .6)
            x = bx * .56; hh = bh * .3; Lit(d, line(x, cy - hh, x, cy + hh, glow, 1.4 * s + .4)); R(d, bx * .8, y0 + bh * .16, bx * .16, bh * .68, tone, sw=ink * .7)
            for i in range(4): d.add(circ(bx * .88, y0 + bh * (.26 + i * .16), 1.1 * s, INK, sw=0))
            d.emit.append(_ell(4, cy, 2.4 * s + 1, bh * .4, glow, 0, extra='opacity="0.9"')); d.emit.append(f'<ellipse cx="6" cy="{f(cy)}" rx="{f(bx * .5)}" ry="{f(bh * .44)}" fill="{d.glow(glow, .75)}"/>')
        elif kind in ('coil', 'sphere'):
            hm, ht = bh * .42, bh * .16
            d.emit.append(poly([(bx, cy - ht * .6), (3, cy - hm * .8), (3, cy + hm * .8), (bx, cy + ht * .6)], glow, sw=0, extra='opacity="0.5"'))
            d.emit.append(f'<ellipse cx="6" cy="{f(cy)}" rx="{f(bx * .5)}" ry="{f(hm)}" fill="{d.glow(glow, .7)}"/>')
            for sg in (-1, 1): Bar(d, bx + 1, cy + sg * ht, 3, cy + sg * hm, P['metal_ll'], 1.2 * s + .6)
            for t in (.2, .5, .8):
                x = bx - (bx - 3) * t; ry = ht + (hm - ht) * t
                Ering(d, x, cy, 1.6 * s + .6, ry + 1.6, COPPER, 1.6 * s + .6); d.emit.append(_ell(x, cy, 1.2 * s + .4, ry, 'none', 0, extra=f'stroke="{glow}" stroke-width="{f(.8 * s)}" opacity="0.7"'))
        elif kind == 'vector':
            _bell(d, bx + 3, 2.6, cy, bh * .1, bh * .25, ribs=(.5,), fl=glow, em=glow)
            for up in (True, False): _jet(d, W * .5, 1.5 if up else H - 8, W * .26, 6.5, up, glow, s)
        else:
            _bell(d, bx + 3, 2.6, cy, bh * .11, bh * .43, ribs=(.3, .62), fl=glow, em=glow)
    cx, cy = bx + bw * .44, H / 2.0
    if kind in ('bell', 'vector'):
        if mn > 40:
            for b in range(bells): _spiral(d, bx + bw * .26, b * bh + bh / 2.0, min(bh * .19, bw * .2))
            tw = bw * .3; R(d, W - 9 - tw, 7, tw, H - 14, tone, rx=tw / 2.0, sw=ink); R(d, W - 9 - tw, H * .32, tw, 2.6, P['cream'], sw=.6); d.add(line(W - 9 - tw * .74, 12, W - 9 - tw * .74, H * .28, '#ffffff', 1.4, .5))
            Tube(d, f'M{f(bx + bw * .26 + min(bh * .19, bw * .2))},{f(bh / 2.0)} H{f(W - 9 - tw)}', COPPER, 1.6 * s)
        else:
            O(d, bx + bw * .5, cy, bw * .3, tone, 1.4); O(d, bx + bw * .5, cy, bw * .12, P['metal_d'], .8)
    elif kind == 'ion':
        R(d, bx + bw * .22, 6, bw * .62, H - 12, tone, rx=1, sw=ink)
        for i in range(int((H - 16) / 4.4)): L(d, bx + bw * .26, 9 + i * 4.4, bx + bw * .8, 9 + i * 4.4, ramp[1], 1.1)
        Dot(d, bx + bw * .53, H - 9, 1.2, glow, .5)
    elif kind == 'petal':
        for y in (H * .3, H * .7): R(d, bx + bw * .16, y - H * .1, bw * .62, H * .2, tone, rx=H * .1, sw=ink); d.add(line(bx + bw * .26, y - H * .05, bx + bw * .6, y - H * .05, '#ffffff', 1.2, .5))
        Tube(d, f'M{f(bx + bw * .46)},{f(H * .4)} V{f(H * .6)}', COPPER, 1.6 * s); O(d, bx + bw * .46, cy, 2.6 * s, P['metal_d'], 1)
    elif kind == 'coil':
        r_ = min(H * .3, bw * .36)
        O(d, cx, cy, r_, tone, ink + .4); rivets(d, [_cs(a, r_ * .82, cx, cy) for a in range(0, 360, 45)], r=.7 + s * .3)
        O(d, cx, cy, r_ * .5, '#10180c', 1.3); Lit(d, circ(cx, cy, r_ * .36, glow, sw=0)); d.emit.append(circ(cx, cy, r_ * .16, '#ffffff', sw=0)); Gl(d, cx, cy, r_ * 1.2, glow, .6)
        for b in range(bells): Bar(d, bx + 1, b * bh + bh / 2.0, cx - r_ * (.9 if bells == 1 else .6), cy + (0 if bells == 1 else (b - .5) * r_), COPPER, 1.8 * s)
    elif kind == 'sphere':
        r_ = min(H * .26, bw * .34)
        for a in (45, 135, 225, 315): Bar(d, *_cs(a, r_ * .7, cx, cy), *_cs(a, r_ * 1.5, cx, cy), P['metal_ll'], 2.2 * s)
        O(d, cx, cy, r_ + 2.4, P['metal_d'], ink); O(d, cx, cy, r_, d.radial('#ffffff', ramp[1], ramp[2]), 1.3); d.emit.append(circ(cx, cy, r_ * .9, glow, sw=0, extra='opacity="0.9"')); Gl(d, cx, cy, r_ * 2, glow, .8)
        d.add(circ(cx, cy, r_ + 2.4, 'none', sw=1, stroke=ramp[0], extra='stroke-dasharray="3 3"'))
    elif kind == 'ring':
        r_ = mn * .27; d.add(circ(cx, cy, r_, 'none', sw=4 * s + 1.6)); d.add(circ(cx, cy, r_, 'none', sw=2.6 * s + .4, stroke=ramp[0]))
        d.emit.append(circ(cx, cy, r_, 'none', sw=1.2 * s + .2, stroke=glow)); Gl(d, cx, cy, r_ * .7, glow, .6)
        for a in (0, 90, 180, 270): R(d, _cs(a, r_, cx, cy)[0] - 2 * s, _cs(a, r_, cx, cy)[1] - 2 * s, 4 * s, 4 * s, P['metal_ll'], sw=.8)
    damage(d, seed, [(bx, 5, W - bx - 4, H - 10)], holes=1 if wc * hc > 2 else 0)
    return tier_trim(d, tier, unique)

def sp_mavi(st):
    """Mavi türüne özel motor: bir hale halkasının içinden geçen ikiz ince lüle, kürede yakıt."""
    W = 2 * C; d = Doc(W, W); gl = '#a8d8ff'
    R(d, 27, 5, 33, 54, _WH(d), rx=16, sw=2.5); A(d, 'M29,44 Q44,54 58,44', sw=2.2, stroke=st.p1)
    for cy in (19, 45):
        A(d, f'M32,{cy - 6} C20,{cy - 11.6} 7,{cy - 10} 4,{cy} C7,{cy + 10} 20,{cy + 11.6} 32,{cy + 6} Z', _ML(d), 2.1)
        E(d, 7, cy, 2.6, 8.4, '#10161e', 1.1); d.emit.append(_ell(7, cy, 2.2, 7.6, gl, 0, extra='opacity="0.92"')); d.emit.append(f'<ellipse cx="6" cy="{cy}" rx="12" ry="11" fill="{d.glow("#4ab0ff", .8)}"/>')
    Ering(d, 18, 32, 4.4, 28.6, P['armor_l'], 2.2); d.emit.append(_ell(18, 32, 4.4, 28.6, 'none', 0, extra=f'stroke="{gl}" stroke-width="0.9" opacity="0.8"'))
    O(d, 45, 30, 11, _cl(d, '#3f7fd0'), 1.9); gloss(d, 38.6, 23.6, 5, 5); Dot(d, 45, 49, 1.2, gl, .5); Dot(d, 51, 12, 1, gl, .5)
    damage(d, 311, [(28, 6, 30, 52)], holes=1)
    return tier_trim(d, 3)

def sp_orun(st):
    """Orun türüne özel motor: kabuk soğandan çıkan üç kristal yaprak, ortada ışıyan öz."""
    W = 2 * C; d = Doc(W, W); gl = '#7fffd8'; cr = d.cel('#3fae98', '#b8fff0', '#2a7d6d')
    d.emit.append(f'<ellipse cx="14" cy="32" rx="18" ry="24" fill="{d.glow(gl, .7)}"/>')
    for a in (-34, 0, 34):
        T = _rot(38, 32, 180 + a); pt = [T(0, -5.4), T(22, -7), T(34, 0), T(22, 7), T(0, 5.4)]
        G(d, pt, cr, 1.9); d.emit.append(poly([T(4, 0), T(21, -3.4), T(31, 0), T(21, 3.4)], gl, sw=0, extra='opacity="0.6"')); d.add(line(*T(4, 0), *T(30, 0), '#ffffff', .8, .6))
    E(d, 44, 32, 17, 27, _M(d), 2.5)
    for q in ('M34,14 Q44,8 54,14', 'M32,50 Q44,57 56,50'): A(d, q, sw=1, stroke=P['metal_ll'], extra='opacity="0.7"')
    O(d, 41, 32, 7.6, '#0f2a28', 1.6); Lit(d, circ(41, 32, 5.4, gl, sw=0)); d.emit.append(circ(41, 32, 2.4, '#ffffff', sw=0)); Gl(d, 41, 32, 12, gl, .6)
    for (x, y) in ((50, 18), (53, 32), (50, 46)): Dot(d, x, y, 1.1, P['weapon_l'], .5)
    damage(d, 312, [(30, 8, 28, 48)], holes=1)
    return tier_trim(d, 4)

def sp_kul(st):
    """Kül türüne özel motor: bazalt blokta üç kor yarığı, ağzı çevreleyen sivri taç."""
    W = 2 * C; d = Doc(W, W); gl = '#ff8ac0'
    for (y, sg) in ((6, 1), (58, -1)): G(d, [(26, y), (6, y + sg * 5), (22, y + sg * 9), (30, y + sg * 8)], _ML(d), 1.7)
    G(d, [(24, 8), (52, 5), (61, 14), (61, 50), (54, 59), (24, 56), (20, 32)], _M(d), 2.6); G(d, [(52, 5), (61, 14), (61, 50), (54, 59), (50, 44), (51, 18)], P['metal_d'], 1.1)
    for cy in (17, 32, 47):
        G(d, [(34, cy - 4.6), (3, cy - 2.4), (3, cy + 2.4), (34, cy + 4.6), (40, cy)], '#120c10', 1.3)
        d.emit.append(poly([(33, cy - 3), (4, cy - 1.6), (4, cy + 1.6), (33, cy + 3), (37, cy)], gl, sw=0, extra='opacity="0.92"')); d.emit.append(f'<ellipse cx="8" cy="{cy}" rx="13" ry="6.4" fill="{d.glow("#ff5a7a", .8)}"/>')
    _pl(d, [(42, 12), (46, 22), (43, 30), (48, 40), (44, 52)], gl, 1.2); _pl(d, [(46, 22), (54, 25)], gl, 1); _pl(d, [(48, 40), (56, 38)], gl, 1)
    damage(d, 313, [(26, 8, 32, 48)], holes=1)
    return tier_trim(d, 4)

_prev_e2 = _G.engine2
def own_engine2(st, wc, hc, ramp, glow, kind='bell', bells=1, tier=1, unique=False, seed=300):
    if kind == 'smooth' and not unique: return _as('mavi', sp_mavi)(st)
    if kind == 'crystal': return _as('orun', sp_orun)(st)
    if kind == 'cowl': return _as('kul', sp_kul)(st)
    if st.key == 'kehribar' and kind != 'smooth': return kb_engine2(st, wc, hc, ramp, glow, kind, bells, tier, unique, seed)
    return _prev_e2(st, wc, hc, ramp, glow, kind, bells, tier, unique, seed)
_G.engine2 = own_engine2

_pd = _or_kb('point_defense', kb_pd)
PARTS.update({
    'mining_laser': own_mining_laser, 'mining_laser_t2': variant(own_mining_laser, 2, R_GREEN, 'mining'), 'mining_laser_t4': variant(own_mining_laser, 4, R_PINK, 'mining', extra=_stripe('#ffd45a')),
    'ion_cannon': own_ion_cannon, 'repair_beam': own_repair_beam, 'repair_beam_t4': variant(own_repair_beam, 4, R_VIOLET), 'nanite_beam': variant(own_repair_beam, 5, R_GREEN, unique=True),
    'point_defense': _pd, 'pd_heavy': variant(_pd, 3, R_BLUE), 'torpedo_launcher': _or_kb('torpedo_launcher', kb_torpedo),
})

import racekin  # v0.68: kalan ortak parçalar ırk başına
