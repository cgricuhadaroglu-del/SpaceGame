# -*- coding: utf-8 -*-
"""Büyük gemi parçaları + taret simgeleri + ikincil motor/savunma parçaları: ırka göre BİÇİM (v0.57).

gen.py bu dosyayı sonunda yükler (ayrı çalıştırılmaz). İçerik:
  - ırk yapı taşları: rbase (taban levhası), rnozzle (lüle), rbarrel (namlu), rcore (çekirdek), rhead (taret kafası),
    rbay (hangar ağzı). Her biri altı ırkta ayrı biçim çizer, her boyutta kullanılır.
  - 15 büyük parça (MinClass): var olan çizimin büyütülmüşü değil, kendi boyutuna göre yerleşim.
  - taret ailesi: kafa ve namlu uçuşta kodla çizilen kafayla (ShipView.Turret.cs) aynı biçim.
  - engine2 ailesi (iyon, füzyon, plazma...), nokta savunma, torpido, hangar: Kehribar dışındaki ırklarda ayrı biçim.
Silahlar +x'e bakar, motorun ağzı solda. Renkler P[...] paletinden gelir (kademe varyantlarının renk değişimi çalışsın).
"""
import sys, math, random
_G = sys.modules['__main__'] if hasattr(sys.modules.get('__main__'), 'PARTS') else __import__('gen')
globals().update({k_: v_ for k_, v_ in vars(_G).items() if not k_.startswith('__')})


# ---------------------------------------------------------------- küçük yardımcılar
def _pl(d, points, col, sw, emit=True):
    s = f'<polyline points="{pts(points)}" fill="none" stroke="{col}" stroke-width="{f(float(sw))}" stroke-linecap="round" stroke-linejoin="round"/>'
    d.add(s)
    if emit: d.emit.append(s)

def _ngon(cx, cy, r, n, a0=0.0):
    return [(cx + math.cos(math.radians(a0 + i * 360.0 / n)) * r, cy + math.sin(math.radians(a0 + i * 360.0 / n)) * r) for i in range(n)]

def _rot(cx, cy, a):
    ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
    return lambda u, v: (cx + ca * u - sa * v, cy + sa * u + ca * v)

def _glowdot(d, x, y, r, col, a=.8):
    d.emit.append(circ(x, y, r * .5, col, sw=0)); d.emit.append(circ(x, y, r * 1.8, d.glow(col, a), sw=0))

def _lamp(d, x, y, r, col):
    d.add(circ(x, y, r + .8, INK, sw=0)); d.add(circ(x, y, r, col, sw=0)); _glowdot(d, x, y, r * 1.6, col, .6)

def _P1(d, st): return d.cel(st.p1, st.p1l, st.p1d)


# ---------------------------------------------------------------- ırk yapı taşları
def rbase(d, st, x, y, w, h, fill=None, sw=2.5, seed=1, deco=True):
    """Taban levhası. kehribar pahlı + perçin, mavi yuvarlak seramik, korsan çentikli yamalı sac,
    orun kabuk, kül kırık bazalt, sayıcılar çerçeveli kare."""
    k = st.key; fill = fill or _M(d); m = min(w, h)
    if k == 'mavi':
        d.add(rect(x, y, w, h, fill, rx=m * .3, sw=sw))
        if deco: d.add(rect(x + m * .08, y + m * .08, w - m * .16, h - m * .16, 'none', rx=m * .24, sw=max(.9, sw * .4), stroke=P['metal_ll'], extra='opacity="0.6"'))
    elif k == 'korsan':
        rnd = random.Random(seed * 7 + int(w) * 3 + int(h)); j = m * .06
        corners = [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]; out = []
        for i in range(4):
            (ax, ay), (bx, by) = corners[i], corners[(i + 1) % 4]
            ln = math.hypot(bx - ax, by - ay); n = max(2, int(round(ln / (m * .5))))
            nx_, ny_ = (by - ay) / ln, -(bx - ax) / ln     # dışa bakan
            for q in range(n):
                t = q / n; ins = rnd.uniform(.2, 1.0) * j * (1.6 if q == 0 else 1)
                out.append((ax + (bx - ax) * t - nx_ * ins + (bx - ax) / ln * (j if q == 0 else 0), ay + (by - ay) * t - ny_ * ins + (by - ay) / ln * (j if q == 0 else 0)))
        d.add(poly(out, fill, sw=sw))
        if deco:
            px, py, pw, ph = x + w * .52, y + h * .58, w * .36, h * .3
            d.add(poly([(px, py + 1), (px + pw, py - 1), (px + pw - 1, py + ph), (px + 2, py + ph - 2)], _ML(d), sw=sw * .6))
            rivets(d, [(px + 3, py + 4), (px + pw - 3, py + 3), (px + pw - 4, py + ph - 3), (px + 5, py + ph - 5)], r=max(.8, m * .012))
    elif k == 'orun':
        a, b = w * .5, h * .5; cx, cy = x + a, y + b; q = .82
        d.add(path(f'M{f(cx)},{f(y)} C{f(cx + a * q)},{f(y)} {f(x + w)},{f(cy - b * q)} {f(x + w)},{f(cy)} C{f(x + w)},{f(cy + b * q)} {f(cx + a * q)},{f(y + h)} {f(cx)},{f(y + h)} '
                    f'C{f(cx - a * q)},{f(y + h)} {f(x)},{f(cy + b * q)} {f(x)},{f(cy)} C{f(x)},{f(cy - b * q)} {f(cx - a * q)},{f(y)} {f(cx)},{f(y)} Z', fill, sw=sw))
        if deco:
            for t in (.2, .8):
                yy = y + h * t; bend = h * (.09 if t < .5 else -.09)
                d.add(path(f'M{f(x + w * .16)},{f(yy)} Q{f(cx)},{f(yy - bend)} {f(x + w * .84)},{f(yy)}', 'none', sw=max(.9, sw * .45), stroke=P['metal_ll'], extra='opacity="0.7"'))
    elif k == 'kul':
        c1, c2 = m * .24, m * .1
        d.add(poly([(x + c1, y), (x + w - c2, y), (x + w, y + c2 * 1.8), (x + w, y + h - c1), (x + w - c1, y + h), (x + c2, y + h), (x, y + h - c2 * 1.8), (x, y + c1)], fill, sw=sw))
        if deco:
            d.add(poly([(x + w - c2, y), (x + w, y + c2 * 1.8), (x + w, y + h - c1), (x + w - c1 * .5, y + h - c1 * 1.3), (x + w - c2 * 2.2, y + c2 * 2.5)], P['metal_d'], sw=sw * .5))
            _pl(d, [(x + w * .08, y + h * .78), (x + w * .2, y + h * .86), (x + w * .3, y + h * .8), (x + w * .42, y + h * .92)], P['accent'], max(1.1, m * .02))
    elif k == 'orgu':
        d.add(rect(x, y, w, h, fill, sw=sw))
        if deco:
            d.add(rect(x + m * .07, y + m * .07, w - m * .14, h - m * .14, 'none', sw=max(.9, sw * .45), stroke=P['metal_ll']))
            q = max(3, m * .07)
            for (cx, cy) in ((x, y), (x + w - q, y), (x, y + h - q), (x + w - q, y + h - q)):
                d.add(rect(cx, cy, q, q, P['armor'], sw=sw * .4))
    else:
        d.add(path(plate_d(x, y, w, h, st, m * .2), fill, sw=sw))
        if deco:
            o = m * .09
            rivets(d, [(x + o, y + o * 1.6), (x + w - o, y + o * 1.6), (x + o, y + h - o * 1.6), (x + w - o, y + h - o * 1.6)], r=max(.9, m * .018))


def rnozzle(d, st, x, y, w, h, glow=None, s=1.0, ion=False):
    """Lüle: ağız solda (x), sağ kenar (x+w) gövdeye oturur."""
    k = st.key; g = glow or P['flame']; cy = y + h / 2; e = P['ember'] if glow is None else glow
    def fl(shape):
        d.add(poly(shape, '#140f0d', sw=1.2 * s)); d.emit.append(poly(shape, g, sw=0, extra='opacity="0.92"'))
    def halo(cx, cy_, rx, ry):
        d.emit.append(f'<ellipse cx="{f(cx)}" cy="{f(cy_)}" rx="{f(rx)}" ry="{f(ry)}" fill="{d.glow(e, .8)}"/>')
    if k == 'mavi':
        d.add(rect(x + w * .3, cy - h * .3, w * .72, h * .6, _M(d), rx=h * .18, sw=2 * s))
        d.add(_ell(x + w * .66, cy, w * .07, h * .36, st.p1, 1.5 * s))
        d.add(_ell(x + w * .3, cy, w * .28, h * .5, _ML(d), 2.4 * s))
        d.add(_ell(x + w * .27, cy, w * .17, h * .38, '#10161e', 1.2 * s))
        d.emit.append(_ell(x + w * .27, cy, w * .15, h * .36, g, 0, extra='opacity="0.92"'))
        halo(x + w * .2, cy, w * .5, h * .5)
    elif k == 'korsan':
        rows = ((0, .30, .0), (.35, .34, .3), (.72, .28, .12)) if h >= 30 * s else ((0, .46, .0), (.54, .46, .25))
        for (fy, fh, fx) in rows:
            x0, y0, hh = x + w * fx, y + h * fy, h * fh
            d.add(rect(x0, y0, x + w + 2 - x0, hh, _ML(d), rx=1, sw=2 * s))
            d.add(rect(x0, y0 - 1.2 * s, w * .16, hh + 2.4 * s, P['metal_d'], sw=1.6 * s))
            d.add(rect(x0 + (x + w - x0) * .55, y0 - .8 * s, w * .08, hh + 1.6 * s, P['weapon'], sw=1.1 * s))
            fl([(x0 + .6 * s, y0 + hh * .15), (x0 + w * .1, y0 + hh * .15), (x0 + w * .1, y0 + hh * .85), (x0 + .6 * s, y0 + hh * .85)])
            halo(x0 + 1, y0 + hh / 2, w * .22, hh * .75)
    elif k == 'orun':
        arm = [(x + w + 1, y + h * .14), (x + w * .55, y + h * .03), (x + w * .14, y), (x, y + h * .07), (x + w * .3, y + h * .17), (x + w * .6, y + h * .3), (x + w + 1, y + h * .42)]
        d.add(poly(arm, _ML(d), sw=2.2 * s)); d.add(poly([(px, 2 * cy - py) for px, py in arm], _M(d), sw=2.2 * s))
        fl([(x + w * .3, y + h * .3), (x + w * .72, y + h * .34), (x + w * .84, cy), (x + w * .72, y + h * .66), (x + w * .3, y + h * .7), (x + w * .14, cy)])
        halo(x + w * .4, cy, w * .45, h * .34)
        mid = [(x + w, cy - h * .075), (x + w * .45, cy - h * .04), (x + w * .04, cy), (x + w * .45, cy + h * .04), (x + w, cy + h * .075)]
        d.add(poly(mid, P['weapon_l'], sw=1.5 * s)); d.emit.append(poly(mid, P['weapon_l'], sw=0, extra='opacity="0.8"'))
    elif k == 'kul':
        hood = [(x + w + 1, y), (x + w * .32, y + h * .03), (x + w * .07, y + h * .15), (x, y + h * .3), (x, y + h * .7), (x + w * .07, y + h * .85), (x + w * .32, y + h * .97), (x + w + 1, y + h)]
        d.add(poly(hood, _M(d), sw=2.5 * s))
        d.add(poly([(x + w + 1, y), (x + w * .8, y + h * .06), (x + w * .8, y + h * .94), (x + w + 1, y + h)], _MD(d), sw=1.4 * s))
        n = 4 if h >= 34 * s else 3
        for i in range(n):
            yy = y + h * (.16 + .68 * i / n)
            fl([(x + w * .1, yy + h * .015), (x + w * .68, yy), (x + w * .68, yy + h * .115), (x + w * .1, yy + h * .095)])
        halo(x + w * .3, cy, w * .5, h * .48)
    elif k == 'orgu':
        for y0 in (y, y + h * .8):
            d.add(rect(x, y0, w * .9, h * .2, P['weapon'], sw=2 * s)); d.add(rect(x, y0 + h * .07, w * .7, h * .06, P['panel'], sw=0))
        fl([(x + w * .44, cy - h * .2), (x + w * .8, cy), (x + w * .44, cy + h * .2), (x + w * .08, cy)])
        halo(x + w * .44, cy, w * .5, h * .34)
        d.add(rect(x + w * .86, y, w * .14 + 1, h, _M(d), sw=2 * s))
    else:
        bell = [(x + w + 1, y + h * .3), (x + w * .58, y + h * .2), (x, y + h * .02), (x, y + h * .98), (x + w * .58, y + h * .8), (x + w + 1, y + h * .7)]
        d.add(poly(bell, d.cel(P['metal_d'], P['metal'], '#363331'), sw=2.5 * s))
        for t in (.18, .36, .54):
            dy = h * (.02 + (.2 - .02) * t / .58)
            d.add(line(x + w * t, y + dy + 1, x + w * t, y + h - dy - 1, P['metal_l'], 1.2 * s))
        d.add(rect(x + w * .7, y + h * .24, w * .1, h * .52, st.p1, sw=1.2 * s))
        fl([(x + .8, y + h * .1), (x + w * .14, y + h * .15), (x + w * .14, y + h * .85), (x + .8, y + h * .9)])
        halo(x + w * .1, cy, w * .36, h * .46)
    if ion:
        for t in (.34, .5, .66):
            d.add(line(x + 1, y + h * t, x + w * .34, y + h * t, '#10161e', 1.6 * s))


def rbarrel(d, st, x, cy, L, wd, s=1.0):
    """Namlu: x'ten x+L'ye, kalınlık wd. Biçimler uçuşta kodla çizilen taret namlusuyla aynı dil."""
    k = st.key
    if k == 'mavi':
        for sg in (-1, 1):
            d.add(rect(x, cy + sg * wd * .42 - wd * .17, L, wd * .34, _ML(d), rx=wd * .17, sw=1.6 * s))
        gl = line(x + 1, cy, x + L - 2, cy, P['weapon_l'], max(1.1, wd * .2))
        d.add(gl); d.emit.append(gl)
        for t in (.34, .68):
            d.add(rect(x + L * t - wd * .1, cy - wd * .72, wd * .2, wd * 1.44, P['metal_d'], sw=1.1 * s))
        _glowdot(d, x + L - 2, cy, wd * .45, P['weapon_l'], .7)
    elif k == 'korsan':
        d.add(rect(x, cy - wd * .5, L, wd, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2 * s))
        d.add(line(x + 2, cy - wd * .2, x + L - wd, cy - wd * .2, P['metal_ll'], max(.9, wd * .12), .7))
        d.add(rect(x + L - wd * .9, cy - wd * .72, wd * .9, wd * 1.44, P['metal_d'], sw=1.7 * s))
        d.add(rect(x + L * .42, cy - wd * .62, wd * .42, wd * 1.24, P['weapon'], sw=1.2 * s))
        d.add(poly([(x + L * .12, cy - wd * .5), (x + L * .3, cy - wd * .85), (x + L * .34, cy - wd * .5)], P['metal_d'], sw=1.2 * s))
    elif k == 'orun':
        horn = [(x, cy - wd * .75), (x + L * .5, cy - wd * .3), (x + L, cy + wd * .12), (x + L * .52, cy + wd * .72), (x, cy + wd * .75)]
        d.add(poly(horn, _ML(d), sw=2 * s))
        d.add(line(x + L * .04, cy - wd * .4, x + L * .5, cy - wd * .08, P['metal_ll'], max(.9, wd * .12), .8))
        for t in (.14, .28, .42):
            d.add(line(x + L * t, cy - wd * (.7 - .8 * t), x + L * t + wd * .12, cy + wd * (.7 - .2 * t), P['metal_d'], max(.8, 1.1 * s), .7))
        tip = [(x + L * .72, cy - wd * .2), (x + L, cy + wd * .12), (x + L * .74, cy + wd * .5)]
        d.add(poly(tip, P['weapon_l'], sw=1.2 * s)); d.emit.append(poly(tip, P['weapon_l'], sw=0, extra='opacity="0.85"'))
        _glowdot(d, x + L - 2, cy + wd * .12, wd * .5, P['weapon_l'], .7)
    elif k == 'kul':
        maw = [(x, cy - wd * .42), (x + L * .88, cy - wd), (x + L, cy - wd * .8), (x + L, cy + wd * .8), (x + L * .88, cy + wd), (x, cy + wd * .42)]
        d.add(poly(maw, _MD(d), sw=2.2 * s))
        d.add(line(x + L * .05, cy - wd * .25, x + L * .85, cy - wd * .75, P['metal_l'], max(.9, wd * .1), .8))
        d.add(poly([(x + L * .5, cy - wd * .25), (x + L * .97, cy - wd * .68), (x + L * .97, cy + wd * .68), (x + L * .5, cy + wd * .25)], '#120d10', sw=1.1 * s))
        gl = line(x + L * .93, cy - wd * .55, x + L * .93, cy + wd * .55, P['weapon_l'], max(1.3, wd * .16))
        d.add(gl); d.emit.append(gl); _glowdot(d, x + L * .9, cy, wd * .7, P['ember'], .6)
    elif k == 'orgu':
        d.add(rect(x, cy - wd * .24, L, wd * .48, P['weapon'], sw=1.8 * s))
        for i, t in enumerate((.26, .48, .7)):
            hh = wd * (1.15 - .28 * i)
            d.add(rect(x + L * t - wd * .16, cy - hh, wd * .32, hh * 2, P['weapon'] if i % 2 == 0 else P['panel'], sw=1.4 * s))
        tip = rect(x + L - wd * .5, cy - wd * .2, wd * .5, wd * .4, P['accent'], sw=0)
        d.add(tip); d.emit.append(tip); _glowdot(d, x + L - 1, cy, wd * .4, P['accent'], .7)
    else:
        d.add(rect(x, cy - wd * .5, L, wd, _ML(d), rx=wd * .12, sw=2 * s))
        d.add(line(x + 2, cy - wd * .2, x + L - wd, cy - wd * .2, P['metal_ll'], max(.9, wd * .13), .8))
        d.add(rect(x + L * .28, cy - wd * .64, wd * .34, wd * 1.28, P['metal_d'], sw=1.3 * s))
        bx = x + L - wd * 1.15
        d.add(rect(bx, cy - wd * .66, wd * 1.15, wd * 1.32, d.cel(P['metal'], P['metal_l'], P['metal_d']), rx=wd * .12, sw=1.8 * s))
        for t in (.3, .65):
            d.add(line(bx + wd * 1.15 * t, cy - wd * .5, bx + wd * 1.15 * t, cy + wd * .5, INK, max(1, wd * .14)))


def rcore(d, st, cx, cy, r, RC=None, RG=None, s=1.0):
    """Çekirdek: r dış yarıçap. Reaktör parçasının (v0.54) ırk biçimleri, her boyuta."""
    k = st.key; RC = RC or P['reactor']; RG = RG or P['reactor_glow']
    def orb(rr, ox=cx, oy=cy):
        d.add(circ(ox, oy, rr, RC, sw=2.2 * s)); d.add(circ(ox, oy, rr * .55, RG, sw=1.5 * s))
        d.add(path(f'M{f(ox - rr * .7)},{f(oy - rr * .1)} Q{f(ox - rr * .6)},{f(oy - rr * .7)} {f(ox)},{f(oy - rr * .75)}', 'none', sw=1.8 * s, stroke='#ffffff', extra='opacity="0.5"'))
        d.emit.append(circ(ox, oy, rr * .55, '#ffffff', sw=0, extra='opacity="0.9"')); d.emit.append(circ(ox, oy, rr * .95, RG, sw=0, extra='opacity="0.45"'))
        d.emit.append(circ(ox, oy, rr * 1.8, d.glow(RG, .7), sw=0))
    if k == 'mavi':
        d.add(circ(cx, cy, r, _AR(d), sw=2.5 * s)); d.add(circ(cx, cy, r * .76, P['panel'], sw=2 * s))
        for rot in (-32, 32):
            d.add(f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(r * .93)}" ry="{f(r * .31)}" fill="none" stroke="{INK}" stroke-width="{f(5 * s)}" transform="rotate({rot} {f(cx)} {f(cy)})"/>')
            d.add(f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(r * .93)}" ry="{f(r * .31)}" fill="none" stroke="{st.p1}" stroke-width="{f(2.6 * s)}" transform="rotate({rot} {f(cx)} {f(cy)})"/>')
        orb(r * .48)
    elif k == 'korsan':
        d.add(rect(cx - r * .9, cy - r * .62, r * 1.8, r * 1.24, _M(d), rx=r * .34, sw=2.5 * s))
        for t in (-.62, -.09, .44):
            d.add(rect(cx + r * t, cy - r * .68, r * .18, r * 1.36, _P1(d, st), sw=1.6 * s))
        slit = [(cx - r * .4, cy - r * .18), (cx + r * .4, cy - r * .25), (cx + r * .43, cy + r * .22), (cx - r * .42, cy + r * .25)]
        d.add(poly(slit, '#140d08', sw=1.8 * s)); d.emit.append(poly(slit, RG, sw=0, extra='opacity="0.9"'))
        d.add(line(cx - r * .14, cy - r * .22, cx - r * .16, cy + r * .24, INK, 2 * s)); d.add(line(cx + r * .16, cy - r * .22, cx + r * .18, cy + r * .24, INK, 2 * s))
        d.add(rect(cx + r * .42, cy - r, r * .34, r * .5, _ML(d), sw=1.8 * s)); d.add(rect(cx + r * .38, cy - r * 1.02, r * .42, r * .16, P['metal_d'], sw=1.4 * s))
        d.emit.append(f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(r * .8)}" ry="{f(r * .5)}" fill="{d.glow(RG, .7)}"/>')
    elif k == 'orun':
        for j in range(6):
            T = _rot(cx, cy, j * 60 + 30); u = r / 30.5
            d.add(poly([T(8 * u, -8.5 * u), T(22 * u, -7 * u), T(30.5 * u, 0), T(22 * u, 7 * u), T(8 * u, 8.5 * u)], _M(d) if j % 2 == 0 else _ML(d), sw=2.2 * s))
            a_, b_ = T(11 * u, 0), T(27 * u, 0); d.add(line(a_[0], a_[1], b_[0], b_[1], P['metal_ll'], 1.4 * s))
        d.add(circ(cx, cy, r * .47, P['panel'], sw=2.2 * s))
        hexp = _ngon(cx, cy, r * .38, 6)
        d.add(poly(hexp, RC, sw=2 * s))
        for q in hexp: d.add(line(cx, cy, q[0], q[1], RG, 1.2 * s, .8))
        star = [(cx + math.cos(math.radians(i * 45)) * r * (.3 if i % 2 == 0 else .13), cy + math.sin(math.radians(i * 45)) * r * (.3 if i % 2 == 0 else .13)) for i in range(8)]
        d.add(poly(star, RG, sw=1.4 * s)); d.emit.append(poly(star, '#ffffff', sw=0, extra='opacity="0.9"')); d.emit.append(poly(hexp, RG, sw=0, extra='opacity="0.5"'))
        d.emit.append(circ(cx, cy, r * .72, d.glow(RG, .7), sw=0))
    elif k == 'kul':
        d.add(circ(cx, cy, r * .57, P['panel'], sw=2 * s)); orb(r * .37)
        for j in range(3):
            T = _rot(cx, cy, j * 120 - 20); u = r / 30.0
            d.add(poly([T(10 * u, -18 * u), T(24 * u, -17 * u), T(30 * u, -4 * u), T(27 * u, 12 * u), T(17 * u, 22 * u), T(21 * u, 9 * u), T(19 * u, -3 * u), T(13 * u, -9 * u)], _ML(d), sw=2.4 * s))
            _pl(d, [T(24 * u, -12 * u), T(26 * u, -2 * u), T(23 * u, 9 * u)], P['accent'], 2.0 * s)
    elif k == 'orgu':
        d.add(rect(cx - r, cy - r, 2 * r, 2 * r, _M(d), sw=2.5 * s)); d.add(rect(cx - r * .83, cy - r * .83, r * 1.66, r * 1.66, P['panel'], sw=1.4 * s))
        d.add(poly(_ngon(cx, cy, r * .9, 4), P['armor'], sw=2.4 * s)); d.add(poly(_ngon(cx, cy, r * .59, 4), P['panel'], sw=1.6 * s))
        d.add(rect(cx - r * .28, cy - r * .28, r * .56, r * .56, RC, sw=2 * s)); d.add(rect(cx - r * .14, cy - r * .14, r * .28, r * .28, RG, sw=1.2 * s))
        d.emit.append(rect(cx - r * .14, cy - r * .14, r * .28, r * .28, '#ffffff', sw=0)); d.emit.append(rect(cx - r * .28, cy - r * .28, r * .56, r * .56, RG, sw=0, extra='opacity="0.6"'))
        d.emit.append(circ(cx, cy, r * .8, d.glow(RG, .7), sw=0))
    else:
        for a in (45, 135, 225, 315):
            T = _rot(cx, cy, a)
            d.add(poly([T(r * .58, -r * .2), T(r * 1.05, -r * .17), T(r * 1.05, r * .17), T(r * .58, r * .2)], P['metal_d'], sw=1.8 * s))
            for u in (.7, .83, .96):
                a_, b_ = T(r * u, -r * .13), T(r * u, r * .13); d.add(line(a_[0], a_[1], b_[0], b_[1], P['metal_l'], 1.2 * s))
        octo = _ngon(cx, cy, r * .76, 8, 22.5)
        d.add(poly(octo, _P1(d, st), sw=2.5 * s)); d.add(poly(_ngon(cx, cy, r * .55, 8, 22.5), P['metal_d'], sw=1.8 * s))
        orb(r * .4)
        for q in octo: d.add(circ(cx + (q[0] - cx) * .86, cy + (q[1] - cy) * .86, 1.5 * s, INK, sw=0))


def rhead(d, st, cx, cy, r, s=1.0):
    """Taret kafası, +x'e bakar. ShipView.Turret.cs DrawTurretHead ile aynı biçimler."""
    k = st.key; hot = '#ffe08a'
    def L2(pts_): return [(cx + u * r, cy + v * r) for u, v in pts_]
    if k == 'mavi':
        d.add(circ(cx, cy, r, d.cel(P['armor_d'], P['armor'], P['metal_d']), sw=2.2 * s)); d.add(circ(cx, cy, r * .76, _AR(d), sw=1.2 * s))
        d.add(circ(cx, cy, r * .46, 'none', sw=1.1 * s, stroke=P['armor_d']))
        a0, a1 = math.radians(115), math.radians(245)
        d.add(path(f'M{f(cx + math.cos(a0) * r * .86)},{f(cy + math.sin(a0) * r * .86)} A{f(r * .86)},{f(r * .86)} 0 0 1 {f(cx + math.cos(a1) * r * .86)},{f(cy + math.sin(a1) * r * .86)}', 'none', sw=max(1.6, r * .2), stroke=P['weapon']))
        d.add(circ(cx, cy, max(1.3, r * .2), P['weapon_l'], sw=1 * s)); _glowdot(d, cx, cy, max(1.3, r * .22), P['weapon_l'], .7)
    elif k == 'korsan':
        lump = [(cx + math.cos(math.radians((i + .5) * 45)) * r * (.88 + .26 * ((i * .618) % 1)) * (1.15 if 2 <= i <= 5 else 1), cy + math.sin(math.radians((i + .5) * 45)) * r * (.88 + .26 * ((i * .618) % 1))) for i in range(8)]
        d.add(poly(lump, _MD(d), sw=2.2 * s))
        d.add(poly([(cx + (px - cx) * .74, cy + (py - cy) * .74) for px, py in lump], d.cel(P['armor'], P['armor_l'], P['armor_d']), sw=1.2 * s))
        for sg in (-1, 1):
            d.add(line(cx - r * .38, cy - sg * r * .38, cx + r * .38, cy + sg * r * .38, P['weapon'], max(1.6, r * .2)))
        d.add(line(cx - r * .66, cy - r * .5, cx - r * .66, cy + r * .5, INK, max(1.6, r * .16)))
        rivets(d, [(cx + r * .45, cy - r * .1), (cx - r * .1, cy + r * .5)], r=max(.7, r * .07))
    elif k == 'orun':
        d.add(_ell(cx - r * .05, cy, r * 1.08, r, d.cel(P['armor_d'], P['armor'], P['metal_d']), 2.2 * s)); d.add(_ell(cx - r * .04, cy, r * .8, r * .74, _AR(d), 1.2 * s))
        d.add(path(f'M{f(cx + r * .35)},{f(cy + r * .36)} A{f(r * .5)},{f(r * .5)} 0 1 1 {f(cx - r * .06)},{f(cy - r * .5)}', 'none', sw=1.3 * s, stroke=P['armor_l']))
        d.add(path(f'M{f(cx - r * .15)},{f(cy + r * .2)} A{f(r * .26)},{f(r * .26)} 0 1 1 {f(cx + r * .25)},{f(cy - r * .08)}', 'none', sw=1.2 * s, stroke=P['armor_l']))
        d.add(circ(cx - r * .3, cy, max(1.4, r * .2), INK, sw=0)); d.add(circ(cx - r * .3, cy, max(1, r * .14), P['weapon_l'], sw=0)); _glowdot(d, cx - r * .3, cy, max(1.2, r * .2), P['weapon_l'], .7)
    elif k == 'kul':
        wedge = [(1.15, 0), (.35, .85), (-.9, .7), (-1.1, 0), (-.9, -.7), (.35, -.85)]
        d.add(poly(L2(wedge), _MD(d), sw=2.2 * s)); d.add(poly(L2([(u * .74, v * .74) for u, v in wedge]), _ML(d), sw=1.2 * s))
        _pl(d, L2([(-.7, -.15), (-.2, .15), (.1, -.1), (.6, 0)]), P['weapon_l'], max(1.4, r * .13))
    elif k == 'orgu':
        d.add(rect(cx - r * .9, cy - r * .9, r * 1.8, r * 1.8, P['weapon'], sw=2.2 * s)); d.add(rect(cx - r * .66, cy - r * .66, r * 1.32, r * 1.32, P['panel'], sw=1.2 * s))
        q = max(1.3, r * .2); eye = rect(cx - q, cy - q, 2 * q, 2 * q, P['accent'], sw=0)
        d.add(eye); d.emit.append(eye); _glowdot(d, cx, cy, q * 1.2, P['accent'], .7)
    else:
        octo = [(px if px > cx else cx + (px - cx) * 1.15, py) for px, py in _ngon(cx, cy, r, 8, 22.5)]
        d.add(poly(octo, d.cel(P['armor_d'], P['armor'], P['metal_d']), sw=2.2 * s))
        d.add(poly([(cx + (px - cx) * .74, cy + (py - cy) * .74) for px, py in octo], _AR(d), sw=1.2 * s))
        d.add(line(cx - r * .64, cy - r * .5, cx - r * .64, cy + r * .5, INK, r * .3 + 1.6)); d.add(line(cx - r * .64, cy - r * .46, cx - r * .64, cy + r * .46, P['weapon'], r * .3, cap='butt'))
        d.add(line(cx + r * .2, cy - r * .3, cx + r * .2, cy + r * .3, INK, max(1.6, r * .16)))
        d.add(circ(cx - r * .12, cy, max(1, r * .1), hot, sw=0)); _glowdot(d, cx - r * .12, cy, max(1.2, r * .16), '#ffb347', .55)


def rbay(d, st, x, y, w, h, drones=1, s=1.0):
    """Hangar ağzı: ırka göre biçimli karanlık yuva, iniş şeritleri, içerde dronlar."""
    k = st.key; cx, cy = x + w / 2, y + h / 2
    if k == 'mavi': shape = f'<rect x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(h)}" rx="{f(min(w, h) * .46)}"/>'
    elif k == 'korsan': shape = f'<polygon points="{pts([(x + 2, y + 3), (x + w * .3, y), (x + w * .42, y + h * .09), (x + w * .7, y + 1), (x + w, y + 5), (x + w - 3, y + h * .55), (x + w, y + h - 2), (x + w * .6, y + h), (x + w * .5, y + h * .9), (x + w * .2, y + h - 1), (x, y + h * .8), (x + 4, y + h * .45)])}"/>'
    elif k == 'orun': shape = f'<path d="M{f(x)},{f(cy)} C{f(x + w * .2)},{f(y - h * .12)} {f(x + w * .8)},{f(y - h * .12)} {f(x + w)},{f(cy)} C{f(x + w * .8)},{f(y + h * 1.12)} {f(x + w * .2)},{f(y + h * 1.12)} {f(x)},{f(cy)} Z"/>'
    elif k == 'kul': shape = f'<polygon points="{pts([(x, cy), (x + w * .24, y), (x + w * .8, y), (x + w, cy - h * .1), (x + w * .9, y + h), (x + w * .2, y + h)])}"/>'
    elif k == 'orgu': shape = f'<rect x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(h)}"/>'
    else: shape = f'<path d="{plate_d(x, y, w, h, st, min(w, h) * .14)}"/>'
    d.add(shape[:-2] + f' fill="#1d1a19" stroke="{INK}" stroke-width="{f(2.2 * s)}" stroke-linejoin="round"/>')
    cid = d.clip(shape)
    g = [f'<g clip-path="url(#{cid})">']
    if k == 'orgu':
        step = max(8, w / 6)
        i = 0; xx = x
        while xx < x + w:
            yy = y; j = 0
            while yy < y + h:
                if (i + j) % 2 == 0: g.append(rect(xx, yy, step, step, P['metal_ll'], sw=0, extra='opacity="0.6"'))
                yy += step; j += 1
            xx += step; i += 1
    else:
        step = max(7, w / 6)
        for i in range(-3, int(w / step) + 2):
            g.append(line(x + i * step, y, x + i * step + h * .28, y + h, st.p1, 3 * s, .5, cap='butt'))
    g.append(rect(x, y, w, h * .16, '#000000', sw=0, extra='opacity="0.35"'))
    g.append('</g>'); d.add(''.join(g))
    d.add(line(x + w * .1, cy, x + w * .92, cy, P['metal_l'], 1.6 * s, .9))
    n = drones; dl = min(w * .3, h * .7) if n == 1 else min(w * .2, h * .22)
    for i in range(n):
        if n == 1: dx, dy = cx - dl * .2, cy
        else: dx, dy = x + w * (.3 + .42 * (i % 2)) , y + h * (i + 1) / (n + 1)
        if k == 'orgu': shp = [(dx - dl * .5, dy), (dx, dy - dl * .5), (dx + dl * .5, dy), (dx, dy + dl * .5)]
        elif k in ('orun', 'mavi'): shp = None
        else: shp = [(dx - dl * .5, dy - dl * .42), (dx + dl * .55, dy), (dx - dl * .5, dy + dl * .42), (dx - dl * .25, dy)]
        if shp: d.add(poly(shp, _ML(d), sw=1.5 * s))
        else: d.add(_ell(dx, dy, dl * .55, dl * .32, _ML(d), 1.5 * s)); d.add(_ell(dx + dl * .2, dy, dl * .2, dl * .14, P['window'], 1 * s))
        d.emit.append(circ(dx - dl * .42, dy, max(.9, dl * .08), P['flame'], sw=0))


def _jet(d, x, y, w, h, up, col, s=1.0):
    """Manevra jeti: küçük yan lüle (yukarı ya da aşağı püskürtür)."""
    d.add(rect(x, y, w, h, P['metal_d'], rx=1.5 * s, sw=1.5 * s))
    yy = y + (h * .08 if up else h * .5)
    d.emit.append(rect(x + w * .1, yy, w * .8, h * .42, col, sw=0, extra='opacity="0.9"'))
    d.emit.append(f'<ellipse cx="{f(x + w / 2)}" cy="{f(y if up else y + h)}" rx="{f(w * .6)}" ry="{f(h * .9)}" fill="{d.glow(col, .6)}"/>')


# ================================================================ TARETLER (palet simgesi = uçuştaki kafa)
def turret_n(st, n, seed=81):
    """n hücrelik taret: taban levhası, yatak halkası, ırkın namlusu ve kafası. 1 hafif, 2 orta, 3 ağır."""
    W = n * C; d = Doc(W, W); k = st.key; s = (.75, 1, 1.25)[n - 1]
    c = W / 2; cx = c - (2 if n == 1 else 0)
    rbase(d, st, 2 + n, 2 + n, W - 4 - 2 * n, W - 4 - 2 * n, sw=2 + .3 * n, seed=seed, deco=n > 1)
    rr = W * .345
    d.add(circ(cx, c, rr, P['metal_d'], sw=1.4 + .4 * n))
    for a in range(0, 360, 30 if n < 3 else 20):
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        d.add(line(cx + ca * rr * .86, c + sa * rr * .86, cx + ca * rr, c + sa * rr, INK, 1 + .15 * n, .8))
    dr = W * .25; x1 = W - 1.5 - .5 * n
    twin = n >= 2 and k in ('kehribar', 'mavi', 'korsan')
    bw = W * (.1 if n >= 2 else .15)
    if twin:
        for i, sg in enumerate((-1, 1)):
            x0 = cx + dr * .45
            if k == 'korsan':
                rbarrel(d, st, x0, c + sg * dr * .42, (x1 - x0) * (1.0 if i == 0 else .74), bw * (.8 if i == 0 else 1.25), s)
            else:
                rbarrel(d, st, x0, c + sg * dr * .44, x1 - x0, bw, s)
    else:
        x0 = cx + dr * .35
        if n >= 2 and k == 'orun':
            for sg in (-1, 1):
                d.add(poly([(cx - dr * .1, c + sg * dr * .62), (cx + dr * 1.15, c + sg * dr * .98), (cx + dr * .4, c + sg * dr * .5)], _M(d), sw=1.6 * s))
        rbarrel(d, st, x0, c, x1 - x0, bw * (1.7 if n >= 2 else 1.0) * (.62 if k == 'kul' else 1), s)
    rhead(d, st, cx, c, dr, s)
    damage(d, seed, [(W * .12, W * .12, W * .76, W * .76)], holes=n - 1)
    return d


def turret_siege(st):
    """Kuşatma tareti 4×4: zırhlı kale. Üç namlu (ortadaki uzun), yanlarda mühimmat sandıkları, arkada mesafe ölçer kulakları."""
    W = 4 * C; d = Doc(W, W); c = W / 2; k = st.key
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=91)
    for y in (11, W - 29):                      # mühimmat sandıkları + besleme kemeri
        d.add(rect(11, y, 30, 18, _P1(d, st), rx=3 if st.rounded else 0, sw=2))
        for x in (19, 26, 33): d.add(line(x, y + 3, x, y + 15, st.p1d, 1.4))
        d.add(path(f'M41,{y + 9} Q{52},{y + 9} {54},{c + (-22 if y < c else 22)}', 'none', sw=5)); d.add(path(f'M41,{y + 9} Q{52},{y + 9} {54},{c + (-22 if y < c else 22)}', 'none', sw=2.6, stroke=P['metal_l']))
    d.add(circ(c - 4, c, 47, P['metal_d'], sw=3))
    for a in range(0, 360, 15):
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        d.add(line(c - 4 + ca * 42, c + sa * 42, c - 4 + ca * 47, c + sa * 47, INK, 1.5, .8))
    d.add(circ(c - 4, c, 39, _M(d), sw=2))
    hx = c - 8
    for sg in (-1, 1):                          # mesafe ölçer kulakları
        d.add(rect(hx - 10, c + sg * 37 - 5, 20, 10, _ML(d), rx=2, sw=1.8)); _lamp(d, hx + 6, c + sg * 37, 2, P['window'])
    if k in ('orun', 'kul', 'orgu'):
        for sg in (-1, 1): rbarrel(d, st, hx + 14, c + sg * 22, 50, 9 if k != 'kul' else 6, 1.2)
        rbarrel(d, st, hx + 12, c, W - 4 - hx - 12, 20 if k != 'kul' else 13, 1.5)
    else:
        for sg in (-1, 1): rbarrel(d, st, hx + 14, c + sg * 19, 52, 11, 1.3)
        rbarrel(d, st, hx + 14, c, W - 3 - hx - 14, 14, 1.4)
    d.add(poly([(hx + 20, c - 31), (hx + 31, c - 24), (hx + 31, c + 24), (hx + 20, c + 31)], d.cel(P['armor'], P['armor_l'], P['armor_d']), sw=2.2))   # namlu kalkanı
    rhead(d, st, hx, c, 29, 1.5)
    rivets(d, [(10, 46), (10, 82), (W - 10, 12), (W - 10, W - 12)], r=1.8)
    damage(d, 91, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 5)


def pd_race(st):
    """Nokta savunma 1×1 (Kehribar dışı): ırkın küçük kafası + üç ince namlu + algılayıcı."""
    d = Doc(C, C)
    rbase(d, st, 2, 2, C - 4, C - 4, sw=2.2, seed=89, deco=False)
    for y in (12.5, 16, 19.5):
        d.add(rect(17, y - 1.2, 12, 2.4, P['metal_d'] if st.key != 'orgu' else P['weapon'], sw=.9))
        d.emit.append(circ(28.5, y, .9, P['weapon_l'], sw=0))
    rhead(d, st, 13, 16, 7, .7)
    d.add(path('M5,8 A6,6 0 0 1 11,4', 'none', sw=1.6)); d.emit.append(circ(5.5, 5.5, 1.1, P['weapon_l'], sw=0))
    damage(d, 89, [(4, 4, C - 8, C - 8)], holes=0)
    return d


def pd_battery(st):
    """Nokta savunma bataryası 2×2: iki çok namlulu kafa, ortada izleme radarı, arkada soğutma."""
    W = 2 * C; d = Doc(W, W)
    rbase(d, st, 3, 3, W - 6, W - 6, seed=95)
    d.add(rect(7, 22, 9, 20, P['metal_d'], rx=1.5, sw=1.5))
    for y in (26, 30, 34, 38): d.add(line(8.5, y, 14.5, y, P['metal_l'], 1.1))
    for cy in (18, 46):
        d.add(circ(27, cy, 11.5, P['metal_d'], sw=1.8))
        for y in (cy - 5, cy, cy + 5):
            d.add(rect(31, y - 1.6, 28, 3.2, _ML(d), sw=1.1))
            d.add(rect(50, y - 2.3, 3, 4.6, P['metal_d'], sw=.8))
            d.emit.append(circ(58.5, y, 1.2, P['weapon_l'], sw=0))
        d.emit.append(f'<ellipse cx="58" cy="{cy}" rx="5" ry="9" fill="{d.glow(P["weapon_l"], .5)}"/>')
        rhead(d, st, 26, cy, 9, .85)
    d.add(circ(44, 32, 5.5, _MD(d), sw=1.6)); d.add(path('M39.5,28 A6.5,6.5 0 0 1 48.5,28', 'none', sw=1.5, stroke=P['metal_ll']))
    _lamp(d, 44, 32, 2, '#ffd060')
    damage(d, 95, [(8, 8, W - 16, W - 16)], holes=1)
    return tier_trim(d, 4)


# ================================================================ BÜYÜK MOTORLAR
def big_thruster(st, n):
    """Büyük itici 2×2 / ana gemi iticisi 3×3: yönlendirilebilir lüle + yan manevra jetleri (çevik büyük gemi)."""
    W = n * C; d = Doc(W, W); g = P['flame']
    if n == 2:
        rbase(d, st, W * .36, 8, W * .62, W - 16, seed=31)
        rnozzle(d, st, 2, W * .22, W * .4, W * .56)
        d.add(circ(W * .64, W / 2, 11, P['metal_d'], sw=2)); d.add(circ(W * .64, W / 2, 7.2, _P1(d, st), sw=1.6))
        d.add(line(W * .64 - 7, W / 2, W * .64 + 7, W / 2, INK, 1.4)); d.add(circ(W * .64, W / 2, 2.4, INK, sw=0))
        for up in (True, False): _jet(d, W * .5, 2 if up else W - 9, W * .3, 7, up, g)
        tier = 3
    else:
        rbase(d, st, W * .37, 7, W * .61, W - 14, sw=2.8, seed=32)
        for y0 in (7, W * .54):
            rnozzle(d, st, 2, y0, W * .38, W * .46 - 7, s=1.15)
        d.add(rect(W * .43, W * .43, W * .5, W * .14, _P1(d, st), rx=3 if st.rounded else 0, sw=2))
        for x in range(4): d.add(line(W * .5 + x * 9, W * .45, W * .5 + x * 9, W * .55, st.p1d, 1.6))
        for cy in (W * .26, W * .74):
            d.add(circ(W * .66, cy, 12, P['metal_d'], sw=2.2)); d.add(circ(W * .66, cy, 8, _ML(d), sw=1.6))
            d.add(line(W * .66 - 8, cy, W * .66 + 8, cy, INK, 1.4)); d.add(line(W * .66, cy - 8, W * .66, cy + 8, INK, 1.4)); d.add(circ(W * .66, cy, 2.6, st.p1, sw=1))
        for up in (True, False):
            for x in (W * .44, W * .72): _jet(d, x, 1.5 if up else W - 9.5, W * .2, 8, up, g, 1.1)
        tier = 4
    damage(d, 30 + n, [(W * .4, 10, W * .5, W - 20)], holes=n - 1)
    return tier_trim(d, tier)


def engine_colossus(st):
    """Dev sürücü 5×5: ortada dev ana lüle, iki yardımcı lüle, füzyon odası, bobinler, yakıt hatları."""
    W = 5 * C; d = Doc(W, W); c = W / 2
    rbase(d, st, W * .39, 5, W * .59, W - 10, sw=3.2, seed=33)
    for y0 in (9, W - 27):                                           # yakıt tankları
        d.add(rect(W * .52, y0, W * .42, 18, _P1(d, st), rx=9 if st.rounded else 3, sw=2.2))
        for x in (W * .62, W * .74, W * .86): d.add(rect(x, y0, 4, 18, st.p1d, sw=0))
    for y0 in (4, W - 4 - W * .19):
        rnozzle(d, st, W * .14, y0, W * .28, W * .19, s=1.2)
    rnozzle(d, st, 2, W * .22, W * .44, W * .56, s=1.9)
    for i, x in enumerate((W * .49, W * .545, W * .60)):               # manyetik bobinler
        hh = W * (.27 - .025 * i)
        d.add(line(x, c - hh, x, c + hh, INK, 7.5)); d.add(line(x, c - hh + 1, x, c + hh - 1, st.p1, 4.2, cap='butt'))
        d.emit.append(line(x, c - hh * .7, x, c + hh * .7, P['flame'], 1.5, .7))
    rcore(d, st, W * .79, c, W * .15, s=1.3)
    for sg in (-1, 1):                                               # yakıt hatları: tanktan odaya
        d.add(path(f'M{f(W * .79)},{f(c + sg * W * .39)} L{f(W * .79)},{f(c + sg * W * .17)}', 'none', sw=7)); d.add(path(f'M{f(W * .79)},{f(c + sg * W * .39)} L{f(W * .79)},{f(c + sg * W * .17)}', 'none', sw=3.6, stroke=P['metal_l']))
        d.add(rect(W * .655, c + sg * W * .3 - 5, 10, 10, P['metal_d'], sw=1.6)); _lamp(d, W * .655 + 5, c + sg * W * .3, 2.2, P['flame'])
    rivets(d, [(W * .44, 14), (W * .44, W - 14), (W - 9, 34), (W - 9, W - 34), (W - 9, c)], r=2)
    damage(d, 33, [(W * .42, 12, W * .5, W - 24)], holes=3)
    return tier_trim(d, 5)


# ================================================================ BÜYÜK SİLAHLAR
def siege_cannon(st):
    """Kuşatma topu 4×2: zırhlı kama bloğu, iki geri tepme silindiri, sınıfına yakışır tek uzun namlu."""
    W, H = 4 * C, 2 * C; d = Doc(W, H); cy = H / 2; k = st.key
    rbase(d, st, 2, 5, 52, H - 10, sw=2.8, seed=41)
    d.add(rect(8, cy - 13, 14, 26, _P1(d, st), rx=3 if st.rounded else 0, sw=1.8))
    for y in (cy - 7, cy, cy + 7): d.add(line(10, y, 20, y, st.p1d, 1.4))
    for sg in (-1, 1):
        d.add(rect(34, cy + sg * 20 - 4.5, 40, 9, _ML(d), rx=4, sw=1.8)); d.add(rect(60, cy + sg * 20 - 2.2, 26, 4.4, P['metal_ll'], rx=2, sw=1.2))
    wd = {'kul': 13, 'orun': 20, 'orgu': 18}.get(k, 17)
    rbarrel(d, st, 46, cy, W - 3 - 46, wd, 1.4)
    d.add(poly([(42, cy - 25), (56, cy - 18), (56, cy + 18), (42, cy + 25), (36, cy)], d.cel(P['armor'], P['armor_l'], P['armor_d']), sw=2.2))
    d.add(line(46, cy - 14, 46, cy + 14, P['armor_d'], 1.4)); d.add(rect(48, cy - 4, 5, 8, P['weapon'], sw=1.1))
    _lamp(d, 28, cy, 2.4, '#ffd27a')
    damage(d, 41, [(6, 8, 60, H - 16)], holes=1)
    return tier_trim(d, 4)


def spinal_lance(st):
    """Omurga mızrağı 6×2: arkada kondansatör bataryası, gövde boyunca odak rayı ve üç odak halkası."""
    W, H = 6 * C, 2 * C; d = Doc(W, H); cy = H / 2; k = st.key; wl = P['weapon_l']
    rbase(d, st, 2, 4, 58, H - 8, sw=2.8, seed=43)
    for i in range(3):
        x = 8 + i * 15
        d.add(rect(x, 11, 11, H - 22, P['metal_d'], rx=2 if st.rounded else 0, sw=1.6))
        bar = rect(x + 3, 15 + i * 3, 5, H - 30 - i * 6, wl, sw=0)
        d.add(bar); d.emit.append(bar)
    d.emit.append(f'<ellipse cx="30" cy="{f(cy)}" rx="26" ry="20" fill="{d.glow(wl, .5)}"/>')
    for sg in (-1, 1):
        d.add(rect(54, cy + sg * 21 - 3.5, 96, 7, _M(d), rx=2, sw=1.8))
        for x in (70, 100, 130): d.add(rect(x, cy + sg * 21 - 4.5, 5, 9, P['metal_d'], sw=1))
    wd = {'kul': 12, 'orun': 20, 'orgu': 17, 'mavi': 17}.get(k, 14)
    rbarrel(d, st, 50, cy, W - 3 - 50, wd, 1.4)
    for i, x in enumerate((76, 108, 140)):
        ry = 25 - i * 2.5
        d.add(_ell(x, cy, 4.5, ry, 'none', 0, extra=f'stroke="{INK}" stroke-width="6.5"')); d.add(_ell(x, cy, 4.5, ry, 'none', 0, extra=f'stroke="{st.p1}" stroke-width="3.4"'))
        d.emit.append(_ell(x, cy, 4.5, ry, 'none', 0, extra=f'stroke="{wl}" stroke-width="1.3" opacity="0.8"'))
        d.emit.append(circ(x, cy, 10, d.glow(wl, .5), sw=0))
    _hot(d, W - 6, cy, 12, wl, .9)
    damage(d, 43, [(6, 8, 110, H - 16)], holes=2)
    return tier_trim(d, 5)


def missile_silo(st):
    """Füze silosu 3×3: dikey fırlatma kuyuları (3×3), bir kısmının kapağı açık, yanda dolum rayı."""
    W = 3 * C; d = Doc(W, W); k = st.key
    rbase(d, st, 3, 3, W - 6, W - 6, sw=2.8, seed=51)
    d.add(rect(8, 12, 9, W - 24, _P1(d, st), rx=2 if st.rounded else 0, sw=1.6))
    for y in range(18, W - 16, 9): d.add(line(9.5, y, 15.5, y, st.p1d, 1.4))
    tipc = '#d9583a' if k != 'orgu' else P['accent']
    for i in range(3):
        for j in range(3):
            cx, cy = 32 + i * 24, 20 + j * 28; r = 9.5; open_ = (i * 2 + j) % 3 == 0
            if k == 'korsan': cx += ((i * 5 + j * 3) % 3 - 1) * 1.5; cy += ((i + j * 2) % 3 - 1) * 1.5; r += ((i + j) % 2) * 1.5 - .5
            if k == 'mavi': sh = lambda fill, q=1.0, sw=1.8: _ell(cx, cy, r * 1.1 * q, r * .92 * q, fill, sw)
            elif k == 'orun': sh = lambda fill, q=1.0, sw=1.8: _ell(cx, cy, r * 1.15 * q, r * .8 * q, fill, sw, rot=(-25 + 25 * j))
            elif k == 'kul': sh = lambda fill, q=1.0, sw=1.8: poly(_ngon(cx, cy, r * 1.12 * q, 6, 30 * ((i + j) % 2)), fill, sw=sw)
            elif k == 'orgu': sh = lambda fill, q=1.0, sw=1.8: rect(cx - r * q, cy - r * q, 2 * r * q, 2 * r * q, fill, sw=sw)
            elif k == 'korsan' and (i + j) % 2: sh = lambda fill, q=1.0, sw=1.8: rect(cx - r * q, cy - r * q, 2 * r * q, 2 * r * q, fill, rx=2, sw=sw)
            else: sh = lambda fill, q=1.0, sw=1.8: circ(cx, cy, r * q, fill, sw=sw)
            d.add(sh(P['metal_d'], 1.18, 2))
            if open_:
                d.add(sh('#120f0e', 1.0, 1.4)); d.add(sh(P['metal_l'], .66, 1.2)); d.add(sh(tipc, .4, 1))
                d.emit.append(sh(tipc, .3, 0)); d.emit.append(circ(cx, cy, r * 1.3, d.glow(tipc, .45), sw=0))
            else:
                d.add(sh(_ML(d), 1.0, 1.4))
                d.add(line(cx - r * .75, cy, cx + r * .75, cy, INK, 1.2)); d.add(rect(cx - 2, cy - r * .72, 4, 3, P['weapon'], sw=.8))
    damage(d, 51, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


# ================================================================ BÜYÜK REAKTÖRLER
def reactor_capital(st):
    """Ana reaktör 4×4: ırkın çekirdeği büyük ve tek, dört yardımcı hücre kalın hatlarla bağlı."""
    W = 4 * C; d = Doc(W, W); c = W / 2; RG = P['reactor_glow']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=61)
    for (sx, sy) in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        x, y = c + sx * 42, c + sy * 42
        d.add(line(c + sx * 22, c + sy * 22, x, y, INK, 9)); d.add(line(c + sx * 22, c + sy * 22, x, y, P['metal_l'], 5.4)); d.emit.append(line(c + sx * 22, c + sy * 22, x, y, RG, 1.4, .7))
        d.add(circ(x, y, 12, _M(d), sw=2.2)); d.add(circ(x, y, 7, P['reactor'], sw=1.6)); d.add(circ(x, y, 3.6, RG, sw=1))
        d.emit.append(circ(x, y, 3.4, '#ffffff', sw=0)); d.emit.append(circ(x, y, 13, d.glow(RG, .6), sw=0))
    for (x, y, w, h) in ((c - 9, 7, 18, 9), (c - 9, W - 16, 18, 9), (7, c - 9, 9, 18), (W - 16, c - 9, 9, 18)):   # soğutma ızgaraları
        d.add(rect(x, y, w, h, P['metal_d'], sw=1.5))
        for q in (.3, .5, .7):
            if w > h: d.add(line(x + w * q, y + 2, x + w * q, y + h - 2, P['metal_l'], 1.1))
            else: d.add(line(x + 2, y + h * q, x + w - 2, y + h * q, P['metal_l'], 1.1))
    rcore(d, st, c, c, 36, s=1.35)
    damage(d, 61, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 4)


def reactor_core(st):
    """Çekirdek reaktör 5×5: dev çekirdek, çevresinde sekiz tutma direği ve çift halka, dört ana güç hattı."""
    W = 5 * C; d = Doc(W, W); c = W / 2; RG = P['reactor_glow']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3.2, seed=63)
    for a in (0, 90, 180, 270):                                       # ana güç hatları kenara
        T = _rot(c, c, a)
        d.add(poly([T(52, -9), T(W / 2 - 5, -9), T(W / 2 - 5, 9), T(52, 9)], P['metal_d'], sw=2))
        a_, b_ = T(54, 0), T(W / 2 - 7, 0)
        gl = line(a_[0], a_[1], b_[0], b_[1], RG, 3.2); d.add(gl); d.emit.append(gl)
        for u in (60, 68): p_, q_ = T(u, -9), T(u, 9); d.add(line(p_[0], p_[1], q_[0], q_[1], INK, 1.4))
    d.add(circ(c, c, 64, 'none', sw=11)); d.add(circ(c, c, 64, 'none', sw=7, stroke=P['metal']))
    d.add(circ(c, c, 64, 'none', sw=1.6, stroke=st.p1)); d.emit.append(circ(c, c, 64, 'none', sw=1.2, stroke=RG, extra='opacity="0.6"'))
    for a in range(22, 360, 45):                                      # tutma direkleri
        T = _rot(c, c, a)
        d.add(poly([T(46, -6), T(70, -8), T(73, 0), T(70, 8), T(46, 6)], _ML(d), sw=2))
        p_ = T(66, 0); _lamp(d, p_[0], p_[1], 2.2, RG)
    d.add(circ(c, c, 49, P['panel'], sw=2.4))
    rcore(d, st, c, c, 45, s=1.6)
    for (sx, sy) in ((-1, -1), (1, -1), (-1, 1), (1, 1)):             # köşe havalandırma
        x, y = c + sx * 62, c + sy * 62
        d.add(rect(x - 8, y - 8, 16, 16, P['metal_d'], rx=4 if st.rounded else 0, sw=1.6))
        for q in (-3.5, 0, 3.5): d.add(line(x - 5, y + q, x + 5, y + q, P['metal_l'], 1.2))
    damage(d, 63, [(16, 16, W - 32, W - 32)], holes=3)
    return tier_trim(d, 5)


# ================================================================ BÜYÜK DESTEK PARÇALARI
def shield_capital(st):
    """Ana kalkan 3×3: ortada ırkın yayıcısı, dört köşede içe bakan yansıtıcı dişler."""
    W = 3 * C; d = Doc(W, W); c = W / 2; k = st.key; SG = P['shield_glow']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=2.8, seed=71)
    for a in (45, 135, 225, 315):
        T = _rot(c, c, a)
        d.add(poly([T(52, -7), T(36, -4), T(30, 0), T(36, 4), T(52, 7)], _ML(d), sw=1.8))
        p_ = T(33, 0); _lamp(d, p_[0], p_[1], 1.8, SG)
        a_, b_ = T(29, 0), T(22, 0); d.emit.append(line(a_[0], a_[1], b_[0], b_[1], SG, 1.6, .7))
    r = 27
    d.add(circ(c, c, r + 4, P['metal_d'], sw=2.2))
    if k == 'mavi':
        d.add(circ(c, c, r, _M(d), sw=2)); d.add(circ(c, c, r * .74, _SH(d), sw=2)); gloss(d, c - r * .5, c - r * .5, r * .5, r * .5)
        d.add(circ(c, c, r * .36, SG, sw=1.4))
    elif k == 'korsan':
        d.add(poly([(c + math.cos(math.radians(i * 40)) * r * (.82 + .2 * ((i * .618) % 1)), c + math.sin(math.radians(i * 40)) * r * (.82 + .2 * ((i * .618) % 1))) for i in range(9)], _SH(d), sw=2.2))
        for a in (20, 140, 260):
            T = _rot(c, c, a); p_, q_ = T(6, 0), T(r * .86, 0); d.add(line(p_[0], p_[1], q_[0], q_[1], INK, 2))
        d.add(circ(c, c, r * .32, SG, sw=1.6)); rivets(d, [(c - 14, c - 10), (c + 12, c + 13), (c + 15, c - 12)], r=1.3)
    elif k == 'orun':
        for j in range(5):
            T = _rot(c, c, j * 72 - 90)
            d.add(poly([T(5, -8), T(18, -10), T(r, 0), T(18, 10), T(5, 8)], _SH(d), sw=2))
            p_, q_ = T(8, 0), T(r - 5, 0); d.add(line(p_[0], p_[1], q_[0], q_[1], SG, 1.2, .8))
        d.add(circ(c, c, r * .3, SG, sw=1.6))
    elif k == 'kul':
        d.add(circ(c, c, r * .5, P['panel'], sw=1.8)); d.add(circ(c, c, r * .34, SG, sw=1.6))
        for j in range(3):
            T = _rot(c, c, j * 120 - 90); u = r / 30.0
            d.add(poly([T(10 * u, -18 * u), T(24 * u, -17 * u), T(30 * u, -4 * u), T(27 * u, 12 * u), T(17 * u, 22 * u), T(21 * u, 9 * u), T(19 * u, -3 * u), T(13 * u, -9 * u)], _SH(d), sw=2.2))
    elif k == 'orgu':
        d.add(rect(c - r * .86, c - r * .86, r * 1.72, r * 1.72, _M(d), sw=2)); d.add(poly(_ngon(c, c, r * .82, 4), _SH(d), sw=2.2))
        d.add(poly(_ngon(c, c, r * .5, 4), P['panel'], sw=1.4)); d.add(rect(c - 5, c - 5, 10, 10, SG, sw=1.4))
    else:
        d.add(poly(_ngon(c, c, r, 6), _SH(d), sw=2.4)); d.add(poly(_ngon(c, c, r * .62, 6), P['shield_d'], sw=1.6))
        for q in _ngon(c, c, r, 6): d.add(line(c + (q[0] - c) * .62, c + (q[1] - c) * .62, q[0], q[1], INK, 1.3))
        d.add(circ(c, c, r * .34, SG, sw=1.6))
    d.emit.append(circ(c, c, r * .3, '#ffffff', sw=0, extra='opacity="0.9"')); d.emit.append(circ(c, c, r * .7, SG, sw=0, extra='opacity="0.35"')); d.emit.append(circ(c, c, r * 1.5, d.glow(SG, .7), sw=0))
    damage(d, 71, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


def _crate(d, st, x, y, w, h, i):
    """Ambar yükü, ırka göre: sandık, kapsül tank, ağ altında yığın, kese, altıgen taş göz, küp ızgara."""
    k = st.key; cx, cy = x + w / 2, y + h / 2
    if k == 'mavi':
        for q in range(2):
            yy = y + q * h * .52
            d.add(rect(x, yy, w, h * .46, _CG(d), rx=h * .23, sw=2)); d.add(rect(x + w * .44, yy, w * .12, h * .46, st.p1, sw=1.2))
            d.add(line(x + w * .12, yy + h * .1, x + w * .36, yy + h * .1, '#ffffff', 1.4, .5))
    elif k == 'korsan':
        d.add(poly([(x + 2, y + h * .3), (x + w * .45, y), (x + w, y + h * .2), (x + w - 3, y + h), (x, y + h - 2)], _CG(d), sw=2))
        d.add(rect(x + w * .1, y + h * .45, w * .4, h * .42, P['cargo_l'], sw=1.5)); d.add(rect(x + w * .52, y + h * .32, w * .36, h * .3, P['metal'], sw=1.5))
        for t in (.25, .5, .75):
            d.add(line(x + w * t, y + 2, x + w * t - 6, y + h - 2, P['accent'], 1, .6)); d.add(line(x + 2, y + h * t, x + w - 2, y + h * t + 4, P['accent'], 1, .6))
    elif k == 'orun':
        for (ux, uy, ur) in ((.3, .32, .3), (.7, .36, .26), (.45, .72, .28), (.78, .76, .18)):
            d.add(_ell(x + w * ux, y + h * uy, w * ur, h * ur * .9, _CG(d), 1.8, rot=20 * (ux - .5) * 4))
            d.add(_ell(x + w * ux - w * ur * .3, y + h * uy - h * ur * .3, w * ur * .3, h * ur * .18, P['cargo_l'], 0, rot=-30, extra='opacity="0.8"'))
        d.emit.append(circ(x + w * .45, y + h * .72, 2.2, P['window'], sw=0))
    elif k == 'kul':
        r = min(w, h) * .27
        for (ux, uy) in ((.27, .28), (.73, .28), (.5, .68)):
            hx = _ngon(x + w * ux, y + h * uy + (2 if uy > .5 else 0), r, 6, 30)
            d.add(poly(hx, d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=1.8)); d.add(poly(_ngon(x + w * ux, y + h * uy + (2 if uy > .5 else 0), r * .5, 6, 30), P['cargo_d'], sw=1.1))
        _pl(d, [(x + w * .1, y + h * .8), (x + w * .22, y + h * .9), (x + w * .3, y + h * .84)], P['accent'], 1.4)
    elif k == 'orgu':
        q = w / 3
        for a in range(3):
            for b in range(3):
                d.add(rect(x + a * q, y + b * h / 3, q - 1.5, h / 3 - 1.5, P['armor'] if (a + b + i) % 2 == 0 else P['cargo_l'], sw=1.4))
        d.add(rect(cx - 3, cy - 3, 5, 5, P['accent'], sw=0)); d.emit.append(rect(cx - 3, cy - 3, 5, 5, P['accent'], sw=0))
    else:
        d.add(rect(x, y, w, h, _CG(d), rx=2, sw=2.2))
        d.add(line(x + 2, y + 2, x + w - 2, y + h - 2, P['cargo_d'], 2)); d.add(line(x + w - 2, y + 2, x + 2, y + h - 2, P['cargo_d'], 2))
        d.add(rect(x + w * .14, y + h * .14, w * .72, h * .72, 'none', sw=1.4, stroke=P['cargo_d']))
        d.add(rect(x + w * .3, y + h * .38, w * .4, h * .24, st.p1 if i % 2 == 0 else P['cream'], sw=1.2))
        rivets(d, [(x + 4, y + 4), (x + w - 4, y + 4), (x + 4, y + h - 4), (x + w - 4, y + h - 4)], r=1.1)


def cargo_hold_capital(st):
    """Ana ambar 4×4: dört yük gözü, ortada vinç köprüsü ve arabası, kenarda bağlama halkaları."""
    W = 4 * C; d = Doc(W, W); c = W / 2
    rbase(d, st, 2, 2, W - 4, W - 4, fill=_MD(d), sw=3, seed=73, deco=False)
    d.add(rect(8, 8, W - 16, W - 16, P['panel'], rx=6 if st.rounded else 0, sw=1.8))
    for i, (x, y) in enumerate(((12, 12), (70, 12), (12, 70), (70, 70))):
        _crate(d, st, x, y, 46, 46, i)
    d.add(rect(c - 4, 5, 8, W - 10, _ML(d), sw=1.8))
    for y in range(12, W - 8, 10): d.add(line(c - 4, y, c + 4, y, P['metal_d'], 1.2))
    d.add(rect(5, c - 3, W - 10, 6, _ML(d), sw=1.6))
    d.add(rect(c - 12, c - 10, 24, 20, _P1(d, st), rx=4 if st.rounded else 0, sw=2)); d.add(circ(c, c, 5, P['metal_d'], sw=1.4)); d.add(circ(c, c, 1.8, INK, sw=0))
    for (x, y) in ((c - 8, c - 7), (c + 8, c - 7), (c - 8, c + 7), (c + 8, c + 7)): d.emit.append(circ(x, y, 1.3, '#ffd27a', sw=0))
    damage(d, 73, [(12, 12, W - 24, W - 24)], holes=2)
    return tier_trim(d, 4)


def hangar_race(st):
    """Hangar 2×2 (Kehribar dışı): ırkın ağız biçimi, içerde tek dron."""
    W = 2 * C; d = Doc(W, W)
    rbase(d, st, 2, 2, W - 4, W - 4, sw=2.6, seed=101, deco=False)
    rbay(d, st, 8, 14, 48, 40, drones=1)
    d.add(rect(11, 4, 42, 6, st.p2, rx=2 if st.rounded else 0, sw=1.5))
    for x in (18, 32, 46): d.emit.append(circ(x, 7, 1.6, P['window'], sw=0))
    d.emit.append(rect(54, 31, 4, 4, '#ffd27a', sw=0))
    damage(d, 101, [(6, 6, W - 12, W - 12)], holes=1)
    return d


def hangar_capital(st):
    """Ana hangar 4×4: geniş ağız, içerde dört dron, yanda kontrol kulesi, üstte yaklaşma ışıkları, kapı dişleri."""
    W = 4 * C; d = Doc(W, W)
    rbase(d, st, 2, 2, W - 4, W - 4, sw=3, seed=103, deco=False)
    rbay(d, st, 9, 24, 90, 92, drones=4, s=1.3)
    for y in (24, 116):                                    # kapı dişleri
        for x in range(14, 94, 14): d.add(rect(x, y - 3, 8, 6, P['metal_d'], sw=1.2))
    d.add(rect(9, 6, 90, 11, st.p2, rx=3 if st.rounded else 0, sw=1.8))
    for i, x in enumerate(range(17, 98, 11)):
        col = P['window'] if i % 2 == 0 else '#ffd27a'
        d.add(circ(x, 11.5, 2, INK, sw=0)); d.emit.append(circ(x, 11.5, 1.7, col, sw=0)); d.emit.append(circ(x, 11.5, 5, d.glow(col, .5), sw=0))
    d.add(rect(104, 28, 18, 84, _ML(d), rx=4 if st.rounded else 0, sw=2))         # kontrol kulesi
    d.add(rect(107, 34, 12, 30, _WN(d), rx=2, sw=1.5)); d.emit.append(rect(108, 35, 10, 28, P['window'], sw=0, extra='opacity="0.6"'))
    for y in (44, 54): d.add(line(107, y, 119, y, INK, 1.2))
    d.add(rect(107, 70, 12, 14, _P1(d, st), sw=1.3)); d.add(circ(113, 98, 6, P['metal_d'], sw=1.5)); d.add(path('M108,94 A7,7 0 0 1 118,94', 'none', sw=1.5, stroke=P['metal_ll']))
    _lamp(d, 113, 98, 2, '#ffd27a')
    damage(d, 103, [(12, 26, 84, 84)], holes=2)
    return tier_trim(d, 5)


def capacitor_bank(st):
    """Kondansatör bataryası 3×3: altı hücre (ırka göre biçim), solda ana bara, hücreler arası köprüler."""
    W = 3 * C; d = Doc(W, W); k = st.key
    g = {'kehribar': '#9ff0ff', 'mavi': '#9ff0ff'}.get(k, P['weapon_l'] if k != 'orgu' else P['accent'])
    rbase(d, st, 3, 3, W - 6, W - 6, sw=2.8, seed=75)
    d.add(rect(8, 10, 9, W - 20, _P1(d, st), rx=2 if st.rounded else 0, sw=1.8))
    for r_ in range(3):
        cy = 22 + r_ * 26
        d.add(line(17, cy, 86, cy, INK, 5)); d.add(line(17, cy, 86, cy, P['metal_l'], 2.6))
        for q in range(2):
            x, w, h = 24 + q * 33, 28, 19; y = cy - h / 2; lvl = (.9, .6, .35)[(r_ + q) % 3]
            if k == 'mavi':
                d.add(rect(x, y, w, h, _ML(d), rx=h / 2, sw=2)); bar = rect(x + 5, cy - 2.5, (w - 10) * lvl, 5, g, rx=2.5, sw=0)
            elif k == 'korsan':
                hh = h * (1.0 if (r_ + q) % 2 else .78); d.add(rect(x + q * 2, cy - hh / 2, w - 3, hh, _M(d), rx=2, sw=2))
                d.add(rect(x + q * 2 + 3, cy - hh / 2 - 2, 5, hh + 4, P['weapon'], sw=1.2)); bar = rect(x + q * 2 + 11, cy - 2.5, (w - 17) * lvl, 5, g, sw=0)
            elif k == 'orun':
                shard = [(x, cy), (x + w * .3, y), (x + w, cy - 2), (x + w * .6, y + h), (x + w * .2, y + h - 2)]
                d.add(poly(shard, d.cel(P['weapon'], P['weapon_l'], P['weapon_d']), sw=1.8)); bar = poly([(x + w * .2, cy), (x + w * .4, cy - 4), (x + w * .2 + w * .7 * lvl, cy - 1), (x + w * .5, cy + 4)], g, sw=0, extra='opacity="0.85"')
            elif k == 'kul':
                d.add(poly([(x, y + 3), (x + w * .7, y), (x + w, y + h * .4), (x + w - 3, y + h), (x + 4, y + h)], _ML(d), sw=2)); bar = poly([(x + 5, cy - 2), (x + 5 + (w - 9) * lvl, cy - 3.5), (x + 5 + (w - 9) * lvl, cy + 2), (x + 5, cy + 3)], g, sw=0)
            elif k == 'orgu':
                d.add(rect(x, y, w, h, P['weapon'], sw=2)); n = int(round(lvl * 4))
                bar = ''.join(rect(x + 3 + i * 6.2, cy - 2.6, 5.2, 5.2, g if i < n else P['panel'], sw=0) for i in range(4))
                d.add(bar); bar = ''.join(rect(x + 3 + i * 6.2, cy - 2.6, 5.2, 5.2, g, sw=0) for i in range(n))
            else:
                d.add(rect(x, y, w, h, _ML(d), rx=3, sw=2)); d.add(rect(x + 3, y - 1.5, 4, h + 3, P['metal_d'], sw=1.1)); d.add(rect(x + w - 7, y - 1.5, 4, h + 3, P['metal_d'], sw=1.1))
                d.add(rect(x + 9, cy - 3.5, w - 18, 7, '#10202a', rx=1.5, sw=1)); bar = rect(x + 10, cy - 2.5, (w - 20) * lvl, 5, g, sw=0)
            if k != 'orgu': d.add(bar)
            d.emit.append(bar); d.emit.append(circ(x + w / 2, cy, 12, d.glow(g, .4), sw=0))
    for cy in (22, 48, 74): _lamp(d, 12.5, cy, 1.8, g)
    damage(d, 75, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


def armor_bulkhead(st):
    """Zırh bloğu 3×3: tek parça ağır perde. Irkın zırh dili büyük ölçekte; derzlerde yeşil nanit damarı (onarım)."""
    W = 3 * C; d = Doc(W, W); k = st.key; c = W / 2; nan = '#9be06a'
    def vein(points): _pl(d, points, nan, 1.5)
    if k == 'mavi':
        d.add(rect(2, 2, W - 4, W - 4, d.cel(P['armor_d'], P['armor'], P['metal_d']), rx=16, sw=2.8))
        for r_ in range(2, -1, -1):
            for q in range(3):
                x, y = 6 + q * 28 + (r_ % 2) * 0, 6 + r_ * 27
                d.add(path(f'M{x},{y + 4} Q{x},{y} {x + 4},{y} H{x + 24} Q{x + 28},{y} {x + 28},{y + 4} V{y + 22} Q{x + 14},{y + 34} {x},{y + 22} Z', _AR(d), sw=1.8))
                d.add(line(x + 5, y + 4, x + 20, y + 4, '#ffffff', 1.3, .5))
        vein([(8, c + 6), (30, c + 12), (c, c + 6), (66, c + 12), (88, c + 6)])
    elif k == 'korsan':
        rbase(d, st, 2, 2, W - 4, W - 4, fill=d.cel(P['armor_d'], P['armor'], P['metal_d']), sw=2.8, seed=77, deco=False)
        for (pp, tone) in (([(8, 9), (50, 6), (47, 44), (10, 40)], _AR(d)), ([(52, 10), (88, 12), (86, 52), (55, 47)], _ML(d)), ([(9, 46), (44, 49), (48, 88), (12, 86)], _M(d)), ([(52, 54), (87, 57), (84, 87), (50, 85)], _AR(d))):
            d.add(poly(pp, tone, sw=2)); rivets(d, [(px + (4 if px < (pp[0][0] + pp[1][0]) / 2 else -4), py + (4 if py < (pp[0][1] + pp[3][1]) / 2 else -4)) for px, py in pp], r=1.3)
        d.add(poly([(40, 40), (58, 38), (60, 56), (42, 58)], P['weapon'], sw=1.8)); d.add(line(43, 42, 57, 55, INK, 1.6)); d.add(line(57, 41, 44, 56, INK, 1.6))
        vein([(48, 8), (50, 38)]); vein([(46, 60), (49, 86)])
    elif k == 'orun':
        rbase(d, st, 2, 2, W - 4, W - 4, fill=d.cel(P['armor_d'], P['armor'], P['metal_d']), sw=2.8, seed=77, deco=False)
        cid = d.clip('<circle cx="48" cy="48" r="43"/>'); g = [f'<g clip-path="url(#{cid})">']
        for r_ in range(4, -1, -1):
            for q in range(-1, 5):
                x = q * 22 + (11 if r_ % 2 else 0); y = 8 + r_ * 19
                g.append(path(f'M{x},{y} Q{x},{y + 22} {x + 11},{y + 25} Q{x + 22},{y + 22} {x + 22},{y} Z', _AR(d), sw=1.6))
                g.append(path(f'M{x + 4},{y + 5} Q{x + 5},{y + 17} {x + 11},{y + 20}', 'none', sw=1.1, stroke=P['armor_l']))
        g.append('</g>'); d.add(''.join(g))
        vein([(20, 30), (34, 40), (48, 34), (62, 40), (76, 30)])
    elif k == 'kul':
        rbase(d, st, 2, 2, W - 4, W - 4, fill=_AR(d), sw=2.8, seed=77, deco=False)
        for pp in ([(10, 22), (40, 8), (52, 34), (30, 50), (8, 44)], [(56, 10), (86, 20), (84, 52), (58, 44)], [(12, 52), (34, 56), (44, 86), (20, 88), (8, 72)], [(52, 54), (82, 60), (78, 86), (50, 88), (42, 62)]):
            d.add(poly(pp, d.cel(P['armor_l'], P['metal_ll'], P['armor']), sw=1.8))
        for cr in ([(8, 48), (30, 52), (40, 60), (50, 46), (56, 46), (86, 56)], [(46, 6), (54, 34), (50, 46)], [(40, 60), (47, 88)]):
            _pl(d, cr, P['accent'], 2.2)
        d.emit.append(circ(c, c, 26, d.glow(P['accent'], .4), sw=0))
        vein([(60, 46), (72, 40), (80, 30)])
    elif k == 'orgu':
        d.add(rect(2, 2, W - 4, W - 4, _M(d), sw=2.8))
        for a in range(4):
            for b in range(4):
                d.add(rect(8 + a * 20.4, 8 + b * 20.4, 18.6, 18.6, P['armor'] if (a + b) % 2 == 0 else P['panel'], sw=1.5))
        e = rect(c - 6, c - 6, 12, 12, P['accent'], sw=1.4); d.add(e); d.emit.append(rect(c - 5, c - 5, 10, 10, P['accent'], sw=0))
        for (x, y) in ((27.5, 27.5), (68.5, 68.5)): q = rect(x - 2, y - 2, 4, 4, nan, sw=0); d.add(q); d.emit.append(q)
    else:
        d.add(path(plate_d(2, 2, W - 4, W - 4, st, 18), d.cel(P['armor_d'], P['armor'], P['metal_d']), sw=2.8))
        d.add(path(plate_d(9, 9, W - 18, W - 18, st, 15), _AR(d), sw=2.2))
        d.add(rect(9, c - 7, W - 18, 14, d.cel(P['armor_l'], '#e6dfd2', P['armor']), sw=1.8))
        d.add(rect(c - 7, 9, 14, W - 18, d.cel(P['armor_l'], '#e6dfd2', P['armor']), sw=1.8))
        stripes(d, f'<path d="{plate_d(9, 9, W - 18, W - 18, st, 15)}"/>', 9, W - 22, W - 18, 13, st.p1, INK, step=7)
        d.add(poly(_ngon(c, c, 13, 8, 22.5), P['armor_d'], sw=2)); d.add(poly(_ngon(c, c, 8, 8, 22.5), _AR(d), sw=1.4))
        rivets(d, [(16, 18), (W - 16, 18), (34, 18), (W - 34, 18), (16, 36), (W - 16, 36), (16, 62), (W - 16, 62), (c, c)], r=1.9)
        vein([(14, c + 9), (c - 9, c + 9), (c - 9, 14)]); vein([(W - 14, c - 9), (c + 9, c - 9), (c + 9, W - 26)])
    damage(d, 77, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


# ================================================================ İKİNCİL MOTORLAR (engine2 ailesi) + TORPİDO
_engine2_base = engine2
def engine2_race(st, wc, hc, ramp, glow, kind='bell', bells=1, tier=1, unique=False, seed=300):
    """engine2 ailesi: Kehribar ve türe özel üç motor (smooth/crystal/cowl) eski çizimde kalır;
    öteki ırklarda gövde ırkın levhası, lüle ırkın lülesi. Tür imzası (bobin, küre, halka, yan jet, ızgara) üstüne gelir."""
    if st.key == 'kehribar' or kind in ('smooth', 'crystal', 'cowl'):
        return _engine2_base(st, wc, hc, ramp, glow, kind, bells, tier, unique, seed)
    W, H = wc * C, hc * C; d = Doc(W, H); s = min(1.3, max(.7, min(W, H) / 64.0))
    bx = W * (.40 if kind != 'petal' else .5)
    rbase(d, st, bx - 2, 3, W - bx, H - 6, sw=2.5 * s, seed=seed, deco=min(wc, hc) > 1)
    # tür rengi kuşağı + soğutma olukları
    bw_ = (W - bx) * .34; x0 = W - 5 * s - bw_
    d.add(rect(x0, H * .16, bw_, H * .68, ramp[0], rx=3 if st.rounded else 0, sw=1.5 * s))
    for q in range(max(2, int(bw_ / 5))):
        x = x0 + 2.5 + q * (bw_ - 5) / max(1, int(bw_ / 5) - 1); d.add(line(x, H * .2, x, H * .8, ramp[1], 1.1 * s))
    bh = H / bells
    for b in range(bells):
        y0 = b * bh; m = bh * .07
        rnozzle(d, st, 1.5, y0 + m, bx + 1, bh - 2 * m, glow=glow, s=s, ion=(kind == 'ion'))
        cy = y0 + bh / 2
        if kind in ('coil', 'sphere'):
            for q in range(3 if wc >= 3 else 2):
                x = bx * (.62 + .17 * q); hh = bh * (.36 - .03 * q)
                d.add(line(x, cy - hh, x, cy + hh, INK, 4.4 * s)); d.add(line(x, cy - hh + 1, x, cy + hh - 1, ramp[0], 2.4 * s, cap='butt'))
                d.emit.append(line(x, cy - hh * .7, x, cy + hh * .7, glow, 1.1 * s, .7))
        if kind == 'petal':
            for q in range(1, 4):
                yy = y0 + m + (bh - 2 * m) * q / 4
                d.add(line(bx * .5, yy, bx, yy, INK, 1.2 * s, .7))
            d.add(rect(bx * .78, y0 + bh * .1, bx * .12, bh * .8, ramp[0], sw=1.3 * s))
    if kind == 'sphere':
        cx, cy, r = bx + (W - bx) * .33, H * .5, min(W, H) * .15
        d.add(circ(cx, cy, r + 3, P['metal_d'], sw=2)); d.add(circ(cx, cy, r, d.radial('#ffffff', ramp[1], ramp[2]), sw=1.6))
        d.emit.append(circ(cx, cy, r * .9, glow, sw=0, extra='opacity="0.9"')); d.emit.append(circ(cx, cy, r * 2.2, d.glow(glow, .8), sw=0))
    if kind == 'vector':
        for up in (True, False): _jet(d, W * .52, 1.5 if up else H - 8, W * .26, 6.5, up, glow, s)
    if kind == 'ring':
        cx, cy, r = bx + (W - bx) * .45, H * .5, min(W, H) * .27
        d.add(circ(cx, cy, r, 'none', sw=6 * s)); d.add(circ(cx, cy, r, 'none', sw=3.2 * s, stroke=ramp[0]))
        d.emit.append(circ(cx, cy, r, 'none', sw=1.6 * s, stroke=glow)); d.emit.append(circ(cx, cy, r * .5, d.glow(glow, .7), sw=0))
    damage(d, seed, [(bx, 5, W - bx - 4, H - 10)], holes=1 if wc * hc > 2 else 0)
    return tier_trim(d, tier, unique)


def torpedo_race(st):
    """Torpido kovanı 3×1 (Kehribar dışı): ırka göre tüp ve başlık."""
    k = st.key; W = 3 * C; d = Doc(W, C); tipc = '#c8402a'
    if k == 'mavi':
        d.add(_ell(14, 16, 12, 13, _M(d), 2.5)); d.add(_ell(12, 16, 5, 7, _WP(d), 1.6))
        for y in (9.5, 22.5):
            d.add(rect(16, y - 5, 68, 10, _ML(d), rx=5, sw=2)); d.add(line(24, y - 2.4, 66, y - 2.4, '#ffffff', 1.2, .5))
            d.add(path(f'M76,{y - 5} L84,{y - 5} C91,{y - 5} 94,{y} 94,{y} C94,{y} 91,{y + 5} 84,{y + 5} L76,{y + 5} Z', P['weapon'], sw=1.8))
            d.add(_ell(50, y, 2.2, 5, st.p1, 1.2)); d.emit.append(circ(91, y, 1.5, P['weapon_l'], sw=0))
    elif k == 'korsan':
        d.add(poly([(2, 4), (18, 2), (22, 16), (18, 30), (3, 28), (6, 16)], _M(d), sw=2.5))
        for i, (y, x1, hh) in enumerate(((7, 86, 7.5), (16.5, 94, 9), (26, 80, 7))):
            d.add(rect(14, y - hh / 2, x1 - 24, hh, _ML(d) if i % 2 else _M(d), sw=1.8))
            d.add(poly([(x1 - 10, y - hh / 2), (x1, y), (x1 - 10, y + hh / 2)], tipc if i != 1 else P['weapon'], sw=1.6))
            d.add(rect(14 + (x1 - 24) * .5, y - hh / 2 - 1, 4, hh + 2, P['weapon'], sw=1))
        for x in (30, 60): d.add(rect(x, 2, 4, 28, P['metal_d'], sw=1.6))
        rivets(d, [(32, 5), (32, 27), (62, 5), (62, 27)], r=1)
    elif k == 'orun':
        d.add(path('M3,16 C6,3 20,3 26,10 C28,14 28,18 26,22 C20,29 6,29 3,16 Z', _M(d), sw=2.5))
        for (y, rot) in ((9.5, -3), (22.5, 3)):
            d.add(_ell(52, y, 34, 5.4, _ML(d), 2, rot)); d.add(line(26, y, 74, y, P['metal_d'], 1.2, .8))
            tip = [(78, y - 3.6), (94, y + rot * .5), (78, y + 3.6)]
            d.add(poly(tip, P['weapon_l'], sw=1.4)); d.emit.append(poly(tip, P['weapon_l'], sw=0, extra='opacity="0.85"')); _glowdot(d, 90, y + rot * .5, 3, P['weapon_l'], .6)
        gem = [(9, 16), (14, 10), (19, 16), (14, 22)]
        d.add(poly(gem, _WP(d), sw=1.5)); d.emit.append(poly(gem, P['weapon_l'], sw=0, extra='opacity="0.6"'))
    elif k == 'kul':
        d.add(poly([(2, 5), (40, 2), (46, 9), (36, 16), (46, 23), (40, 30), (2, 27)], _MD(d), sw=2.5))
        shard = [(10, 8), (60, 9), (94, 16), (60, 23), (10, 24)]
        d.add(poly(shard, _M(d), sw=2.2)); d.add(poly([(10, 8), (60, 9), (94, 16), (58, 14), (12, 13)], P['metal_l'], sw=0, extra='opacity="0.6"'))
        _pl(d, [(16, 17), (30, 19), (44, 15), (60, 18), (78, 15), (90, 16)], P['weapon_l'], 2)
        _hot(d, 90, 16, 7, P['ember'], .7); d.add(rect(5, 13.5, 10, 5, P['weapon'], sw=1.3))
    else:
        d.add(rect(2, 3, 18, 26, _M(d), sw=2.5)); e = rect(7, 12, 8, 8, P['accent'], sw=1.4); d.add(e); d.emit.append(rect(8, 13, 6, 6, P['accent'], sw=0))
        for y in (9.5, 22.5):
            d.add(rect(20, y - 5.5, 64, 11, P['weapon'], sw=2))
            for i, x in enumerate((30, 44, 58)): d.add(rect(x, y - 5.5, 5, 11, P['panel'], sw=1))
            d.add(rect(84, y - 4, 6, 8, P['panel'], sw=1.4)); t = rect(90, y - 2.5, 4.5, 5, P['accent'], sw=1); d.add(t); d.emit.append(t)
    damage(d, 97, [(6, 4, W - 12, C - 8)], holes=1)
    return d


# ================================================================ kayıt
_old = {n_: PARTS[n_] for n_ in ('point_defense', 'torpedo_launcher', 'hangar')}
def _or_old(name, fn):
    return lambda st: _old[name](st) if st.key == 'kehribar' else fn(st)

_G.engine2 = engine2_race           # E1(...) lambdaları engine2'yi çağrı anında arar
part_pd2 = _or_old('point_defense', pd_race)
part_hangar2 = _or_old('hangar', hangar_race)
part_turret1 = lambda st: turret_n(st, 1, 83)
part_turret2 = lambda st: turret_n(st, 2, 81)
part_turret3 = lambda st: turret_n(st, 3, 87)
PARTS.update({
    'turret': part_turret2, 'turret_light': part_turret1, 'turret_heavy': part_turret3,
    'turret_light_t3': variant(part_turret1, 3, R_BLUE), 'turret_t4': variant(part_turret2, 4, R_VIOLET),
    'turret_plasma': variant(part_turret3, 4, R_GREEN), 'turret_nova': variant(part_turret3, 5, R_GOLD),
    'hoard_cannon': variant(part_turret2, 5, R_GOLD, unique=True), 'reef_turret': variant(part_turret2, 4, R_TEAL, unique=True),
    'storm_turret': variant(part_turret2, 5, R_BLUE, unique=True),
    'orgu_lance': variant(part_turret2, 4, R_WHITE, also=[('metal', ('#24262a', '#141518', '#3c4046'))]),
    'point_defense': part_pd2, 'pd_heavy': variant(part_pd2, 3, R_BLUE),
    'torpedo_launcher': _or_old('torpedo_launcher', torpedo_race),
    'hangar': part_hangar2, 'hive_hangar': variant(part_hangar2, 5, R_ORANGE, unique=True), 'swarm_bay': variant(part_hangar2, 5, R_TEAL, unique=True),
    # büyük parçalar (MinClass): kendi çizimleri
    'thruster_large': lambda st: big_thruster(st, 2), 'thruster_capital': lambda st: big_thruster(st, 3), 'engine_colossus': engine_colossus,
    'siege_cannon': siege_cannon, 'spinal_lance': spinal_lance, 'turret_siege': turret_siege, 'missile_silo': missile_silo, 'pd_battery': pd_battery,
    'reactor_capital': reactor_capital, 'reactor_core': reactor_core, 'shield_capital': shield_capital,
    'cargo_hold_capital': cargo_hold_capital, 'hangar_capital': hangar_capital, 'capacitor_bank': capacitor_bank, 'armor_bulkhead': armor_bulkhead,
})

import racebig  # v0.59: büyük parçalarda ırk başına ayrı kompozisyon

import racearms  # v0.61: silah ve motor aileleri

import raceown  # v0.67: ortak kalan parçaların ırk başına kendi tasarımı
