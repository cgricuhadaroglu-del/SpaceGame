# -*- coding: utf-8 -*-
"""Büyük parçalar: ırk başına ELLE AYRI KOMPOZİSYON (v0.59). raceparts.py sonunda yüklenir.

v0.58'de büyük parçalar ortak yapı taşlarından (rbase/rnozzle/rbarrel/rcore) aynı yerleşimle kuruluyordu:
ırk farkı biçimde, parça farkı yerleşimdeydi. Burada her ırk parçayı kendi mantığıyla kurar:
  mavi    : enerji ve yörünge. Ray topu, halka hızlandırıcı, tokamak, iris kapılı hangar, döner silo.
  korsan  : hurdadan toplama. Bantla bağlı uyumsuz namlular, kafes kiriş, kazan reaktör, eğik raylar.
  orun    : büyüyen kabuk + kristal. Sarmal kabuk, omurga ve kaburgalar, denizanası çanı, kuluçka gözleri.
  kül     : kırık bazalt + kor. Çene, havada duran kırıklar, krater, lav gölü, bazalt sütunları.
  sayıcılar: küp ve ızgara. İç içe kare kesitler, kapı çerçeveleri, hücre dizisi, çetele ve abaküs.
Kehribar v0.58 yerleşimini (sanayi düzeni) korur. Silah +x'e bakar, motorun ağzı solda.
"""
import sys, math, random
_G = sys.modules['__main__'] if hasattr(sys.modules.get('__main__'), 'PARTS') else __import__('gen')
globals().update({k_: v_ for k_, v_ in vars(_G).items() if not k_.startswith('__')})
_R = sys.modules['raceparts']
globals().update({k_: v_ for k_, v_ in vars(_R).items() if not k_.startswith('__')})


# ---------------------------------------------------------------- yardımcılar
def _e(d, s): d.add(s); d.emit.append(s)
def _gl(d, x, y, r, col, a=.6): d.emit.append(circ(x, y, r, d.glow(col, a), sw=0))
def _gle(d, x, y, rx, ry, col, a=.6): d.emit.append(f'<ellipse cx="{f(float(x))}" cy="{f(float(y))}" rx="{f(float(rx))}" ry="{f(float(ry))}" fill="{d.glow(col, a)}"/>')
def _oring(d, cx, cy, rx, ry, col, w=2.6, rot=0):
    d.add(_ell(cx, cy, rx, ry, 'none', 0, rot, extra=f'stroke="{INK}" stroke-width="{f(w + 3.0)}"'))
    d.add(_ell(cx, cy, rx, ry, 'none', 0, rot, extra=f'stroke="{col}" stroke-width="{f(float(w))}"'))
def _ring(d, cx, cy, r, col, w): d.add(circ(cx, cy, r, 'none', sw=w + 3.2)); d.add(circ(cx, cy, r, 'none', sw=w, stroke=col))
def _pln(d, points, col, w, op=1.0):
    d.add(f'<polyline points="{pts(points)}" fill="none" stroke="{col}" stroke-width="{f(float(w))}" stroke-linecap="round" stroke-linejoin="round" opacity="{op}"/>')
def _tube(d, points, col, w):
    _pln(d, points, INK, w + 3); _pln(d, points, col, w)
def _sm(points, closed=True):
    n = len(points); out = f'M{f(float(points[0][0]))},{f(float(points[0][1]))} '
    for i in range(n if closed else n - 1):
        p0 = points[(i - 1) % n] if (closed or i > 0) else points[0]; p1 = points[i]; p2 = points[(i + 1) % n]
        p3 = points[(i + 2) % n] if (closed or i + 2 < n) else points[-1]
        c1 = (p1[0] + (p2[0] - p0[0]) / 6.0, p1[1] + (p2[1] - p0[1]) / 6.0); c2 = (p2[0] - (p3[0] - p1[0]) / 6.0, p2[1] - (p3[1] - p1[1]) / 6.0)
        out += f'C{f(c1[0])},{f(c1[1])} {f(c2[0])},{f(c2[1])} {f(float(p2[0]))},{f(float(p2[1]))} '
    return out + ('Z' if closed else '')
def _I(u, v): return (u, v)
def _leaf(cx, cy, ang, L, wd, x0=0.0):
    T = _rot(cx, cy, ang); b = T(x0, 0); t = T(L, 0); s1 = T(x0 + (L - x0) * .45, -wd); s2 = T(x0 + (L - x0) * .45, wd)
    return f'M{f(b[0])},{f(b[1])} Q{f(s1[0])},{f(s1[1])} {f(t[0])},{f(t[1])} Q{f(s2[0])},{f(s2[1])} {f(b[0])},{f(b[1])} Z'
def _cry(d, T, x0, x1, w, sw=2.0):
    """Kristal mızrak: T yerel eksen (x ileri). Ucu ışır."""
    m = x0 + (x1 - x0) * .68
    d.add(poly([T(x0, -w / 2), T(m, -w * .34), T(x1, 0), T(m, w * .34), T(x0, w / 2)], _WP(d), sw=sw))
    d.add(poly([T(x0, -w / 2), T(m, -w * .34), T(x1, 0), T(x0, 0)], P['weapon_l'], sw=0, extra='opacity="0.45"'))
    a_, b_ = T(x0 + 2, 0), T(x1 - 2, 0); d.add(line(a_[0], a_[1], b_[0], b_[1], INK, 1.0, .6))
    tip = [T(m, -w * .3), T(x1, 0), T(m, w * .3), T(m - (x1 - x0) * .12, 0)]
    d.emit.append(poly(tip, P['weapon_l'], sw=0, extra='opacity="0.85"')); p_ = T(x1 - 3, 0); _gl(d, p_[0], p_[1], w * .9, P['weapon_l'], .6)
def _orb(d, cx, cy, rr, s=1.0, RC=None, RG=None):
    RC = RC or P['reactor']; RG = RG or P['reactor_glow']
    d.add(circ(cx, cy, rr, RC, sw=2.2 * s)); d.add(circ(cx, cy, rr * .55, RG, sw=1.5 * s))
    d.emit.append(circ(cx, cy, rr * .55, '#ffffff', sw=0, extra='opacity="0.9"')); d.emit.append(circ(cx, cy, rr * .95, RG, sw=0, extra='opacity="0.45"'))
    _gl(d, cx, cy, rr * 1.9, RG, .7)
def _grp(d, tr, body, emit=()):
    d.add(f'<g transform="{tr}">' + ''.join(body) + '</g>')
    if emit: d.emit.append(f'<g transform="{tr}">' + ''.join(emit) + '</g>')
def _tone(d, i): return (_M, _ML, _MD)[i % 3](d)
def _mouth(d, x, y0, y1, w, fl):
    """Motor ağzı ışığı (solda dikey şerit)."""
    d.emit.append(rect(x, y0, w, y1 - y0, fl, sw=0, extra='opacity="0.92"')); _gle(d, x, (y0 + y1) / 2, w * 4 + 6, (y1 - y0) * .62, P['ember'], .7)


# ================================================================ MAVİ BİRLİK: enerji ve yörünge
def mv_siege(st):
    """Ray topu: üç kondansatör küresi, iki uzun seramik ray, aralarında plazma, köprü halkaları."""
    W, H = 128, 64; d = Doc(W, H); cy = 32; g = P['weapon_l']
    d.add(rect(3, 7, 46, 50, _M(d), rx=22, sw=2.8)); d.add(rect(8, 12, 36, 40, 'none', rx=17, sw=1, stroke=P['metal_ll'], extra='opacity="0.6"'))
    for (x, y, r) in ((16, 21, 8.5), (16, 43, 8.5), (33, 32, 10.5)):
        d.add(circ(x, y, r, _ML(d), sw=2)); d.add(circ(x, y, r * .58, st.p1, sw=1.3)); _e(d, circ(x, y, r * .28, g, sw=0)); _gl(d, x, y, r * 1.6, g, .5)
    for sg in (-1, 1):
        y = cy + sg * 14
        d.add(path(f'M42,{y - 5} H114 Q125,{y - 5} 125,{y} Q125,{y + 5} 114,{y + 5} H42 Z', _ML(d), sw=2.2))
        d.add(line(48, y - 2.4, 110, y - 2.4, '#ffffff', 1.2, .5)); d.add(line(48, y + 2.6, 112, y + 2.6, P['metal_d'], 1.0, .6))
    _e(d, line(46, cy, 121, cy, g, 2.6)); _gle(d, 84, cy, 44, 10, g, .55)
    for i, x in enumerate((60, 82, 104)):
        _oring(d, x, cy, 3.6, 22 - i * 1.5, st.p1 if i % 2 == 0 else P['metal_ll'])
    _hot(d, 122, cy, 9, g, .8)
    damage(d, 41, [(6, 10, 60, H - 20)], holes=1)
    return tier_trim(d, 4)


def mv_lance(st):
    """Halka hızlandırıcı: arkada kaynak küresi, ince ışın tüpü, küçülerek dizilen beş simit, uçta mercek."""
    W, H = 192, 64; d = Doc(W, H); cy = 32; g = P['weapon_l']
    d.add(rect(40, cy - 3.5, 146, 7, _ML(d), rx=3.5, sw=1.8)); _e(d, line(44, cy, 184, cy, g, 1.6))
    d.add(circ(23, cy, 20, _M(d), sw=2.8)); d.add(circ(23, cy, 14, P['panel'], sw=1.6))
    for rot in (-35, 35): d.add(_ell(23, cy, 17, 6, 'none', 0, rot, extra=f'stroke="{st.p1}" stroke-width="2.2"'))
    _e(d, circ(23, cy, 6, g, sw=0)); d.emit.append(circ(23, cy, 3, '#ffffff', sw=0)); _gl(d, 23, cy, 22, g, .6)
    for i, x in enumerate((60, 86, 112, 138, 162)):
        ry = 27 - i * 3.6
        _oring(d, x, cy, 5, ry, P['metal_ll'], 3.4); d.emit.append(_ell(x, cy, 5, ry, 'none', 0, extra=f'stroke="{g}" stroke-width="1.2" opacity="0.8"'))
        for sg in (-1, 1): d.add(circ(x, cy + sg * ry, 3.2, st.p1, sw=1.3))
        _gl(d, x, cy, 9, g, .5)
    d.add(_ell(185, cy, 4.5, 9, _WN(d), 1.6)); _hot(d, 187, cy, 11, g, .9)
    damage(d, 43, [(6, 8, 110, H - 16)], holes=2)
    return tier_trim(d, 5)


def mv_turret_siege(st):
    """Kubbe: yörünge rayında üç algılayıcı küre, tek yuvarlak kalkandan çıkan uzun çift ray + iki kısa yan namlu."""
    W = 128; d = Doc(W, W); c = 64; g = P['weapon_l']; cx = 48
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=91)
    _ring(d, cx, c, 43, P['metal_d'], 4)
    for a in (115, 180, 245):
        x, y = cx + math.cos(math.radians(a)) * 43, c + math.sin(math.radians(a)) * 43
        d.add(circ(x, y, 7, _ML(d), sw=1.8)); _lamp(d, x, y, 2.4, P['window'])
    for sg in (-1, 1):
        y = c + sg * 21
        d.add(rect(66, y - 4.5, 42, 9, _M(d), rx=4.5, sw=2)); d.add(rect(92, y - 6, 6, 12, st.p1, rx=2, sw=1.3))
        _e(d, line(70, y, 105, y, g, 1.4)); _gl(d, 107, y, 7, g, .6)
    for sg in (-1, 1):
        d.add(rect(70, c + sg * 7 - 4.5, 55, 9, _ML(d), rx=4.5, sw=2.2)); d.add(line(78, c + sg * 7 - 1.8, 120, c + sg * 7 - 1.8, '#ffffff', 1.1, .5))
    _e(d, line(74, c, 123, c, g, 2.8)); _gle(d, 100, c, 28, 9, g, .55)
    for x in (94, 112): _oring(d, x, c, 3, 14, st.p1, 2.2)
    d.add(circ(cx, c, 33, d.cel(P['armor_d'], P['armor'], P['metal_d']), sw=2.6)); d.add(circ(cx, c, 25, _AR(d), sw=1.4))
    gloss(d, cx - 18, c - 18, 16, 16)
    d.add(path(f'M{cx - 23},{c + 10} A25,25 0 0 0 {cx - 2},{c + 25}', 'none', sw=3.2, stroke=st.p1))
    d.add(circ(74, c, 16, P['metal_d'], sw=2.2)); d.add(circ(74, c, 10, st.p1, sw=1.5)); d.add(circ(74, c, 4, P['metal_ll'], sw=1))
    d.add(circ(cx - 6, c, 8, P['weapon'], sw=1.6)); _e(d, circ(cx - 6, c, 4.4, g, sw=0)); _gl(d, cx - 6, c, 14, g, .6)
    damage(d, 91, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 5)


def mv_colossus(st):
    """Tek dev çan, arkasında hızlandırıcı halka ve çekirdek, iki küre yakıt tankı."""
    W = 160; d = Doc(W, W); c = 80; fl = P['flame']
    d.add(rect(64, 6, 92, 148, _M(d), rx=38, sw=3.2)); d.add(rect(71, 13, 78, 134, 'none', rx=32, sw=1.1, stroke=P['metal_ll'], extra='opacity="0.6"'))
    for sg in (-1, 1):
        y = c + sg * 52
        _tube(d, [(128, y - sg * 14), (122, c + sg * 36)], P['metal_l'], 3.4)
        d.add(circ(128, y, 17, _ML(d), sw=2.2)); d.add(_ell(128, y, 17, 5, 'none', 0, extra=f'stroke="{st.p1}" stroke-width="2.4"')); gloss(d, 117, y - 11, 9, 8)
    _ring(d, 108, c, 40, P['metal_ll'], 7)
    for a in range(0, 360, 30):
        d.add(circ(108 + math.cos(math.radians(a)) * 40, c + math.sin(math.radians(a)) * 40, 4.4, st.p1, sw=1.3))
    d.emit.append(circ(108, c, 40, 'none', sw=1.6, stroke=fl, extra='opacity="0.7"'))
    rcore(d, st, 108, c, 25, s=1.3)
    d.add(path(f'M72,{c - 32} C52,{c - 38} 32,{c - 62} 14,{c - 71} L14,{c + 71} C32,{c + 62} 52,{c + 38} 72,{c + 32} Z', _ML(d), sw=3))
    for (x, ry) in ((34, 57), (52, 42)):
        d.add(_ell(x, c, 3, ry, 'none', 0, extra=f'stroke="{st.p1}" stroke-width="2.2"'))
    d.add(path(f'M24,{c - 58} C40,{c - 50} 56,{c - 34} 66,{c - 28}', 'none', sw=1.6, stroke='#ffffff', extra='opacity="0.5"'))
    d.add(_ell(15, c, 11, 71, P['metal_d'], 2.6)); d.add(_ell(14, c, 7.5, 63, '#10161e', 1.2))
    d.emit.append(_ell(14, c, 6.5, 61, fl, 0, extra='opacity="0.92"')); _gle(d, 12, c, 34, 74, P['ember'], .75)
    damage(d, 33, [(70, 12, 80, W - 24)], holes=3)
    return tier_trim(d, 5)


def mv_thruster(st, n):
    """Küresel mafsallı çan: lüle bir kürenin üstünde döner; 3×3'te iki yardımcı çan ve halka."""
    W = n * C; d = Doc(W, W); c = W / 2; fl = P['flame']
    d.add(rect(W * .42, W * .09, W * .55, W * .82, _M(d), rx=W * .24, sw=2.6))
    if n == 3:
        for y0 in (5, W - 5 - 17): rnozzle(d, st, W * .2, y0, W * .3, 17, s=.9)
        _ring(d, W * .62, c, W * .3, P['metal_ll'], 3.2)
    d.add(path(f'M{f(W * .52)},{f(c - W * .13)} C{f(W * .36)},{f(c - W * .16)} {f(W * .2)},{f(c - W * .3)} {f(W * .08)},{f(c - W * .34)} L{f(W * .08)},{f(c + W * .34)} '
                f'C{f(W * .2)},{f(c + W * .3)} {f(W * .36)},{f(c + W * .16)} {f(W * .52)},{f(c + W * .13)} Z', _ML(d), sw=2.4))
    d.add(_ell(W * .26, c, 2.2, W * .265, 'none', 0, extra=f'stroke="{st.p1}" stroke-width="1.8"'))
    d.add(_ell(W * .09, c, W * .055, W * .34, P['metal_d'], 2)); d.add(_ell(W * .085, c, W * .035, W * .3, '#10161e', 1))
    d.emit.append(_ell(W * .085, c, W * .03, W * .29, fl, 0, extra='opacity="0.92"')); _gle(d, W * .07, c, W * .2, W * .36, P['ember'], .75)
    d.add(circ(W * .62, c, W * .2, P['metal_d'], sw=2)); d.add(circ(W * .62, c, W * .155, _ML(d), sw=1.6))
    d.add(_ell(W * .62, c, W * .155, W * .05, 'none', 0, extra=f'stroke="{st.p1}" stroke-width="2"')); gloss(d, W * .53, c - W * .1, W * .08, W * .07)
    for up in (True, False): _jet(d, W * .56, 1.5 if up else W - 8, W * .24, 6.5, up, fl, .8 + .15 * n)
    damage(d, 30 + n, [(W * .44, 10, W * .5, W - 20)], holes=n - 1)
    return tier_trim(d, 3 if n == 2 else 4)


def mv_reactor_capital(st):
    """Atom: eğik iki yörünge, uçlarında dört uydu hücre, ortada büyük küre."""
    W = 128; d = Doc(W, W); c = 64; RG = P['reactor_glow']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=61)
    for rot in (-32, 32):
        _oring(d, c, c, 56, 26, P['metal_ll'], 4.4, rot); d.emit.append(_ell(c, c, 56, 26, 'none', 0, rot, extra=f'stroke="{RG}" stroke-width="1.3" opacity="0.7"'))
        T = _rot(c, c, rot)
        for u in (-56, 56):
            x, y = T(u, 0)
            d.add(circ(x, y, 11.5, _M(d), sw=2.2)); d.add(circ(x, y, 7, P['reactor'], sw=1.5)); d.add(circ(x, y, 3.6, RG, sw=1))
            d.emit.append(circ(x, y, 3.4, '#ffffff', sw=0)); _gl(d, x, y, 13, RG, .6)
    d.add(circ(c, c, 35, P['metal_d'], sw=2.4))
    rcore(d, st, c, c, 32, s=1.35)
    damage(d, 61, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 4)


def mv_reactor_core(st):
    """Tokamak: bobin dilimli dış simit, içinde ışıyan plazma halkası, ortada sakin küre."""
    W = 160; d = Doc(W, W); c = 80; RG = P['reactor_glow']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3.2, seed=63)
    _ring(d, c, c, 65, P['metal'], 14)
    for i in range(16):
        T = _rot(c, c, i * 22.5)
        d.add(poly([T(56, -6), T(75, -7.5), T(75, 7.5), T(56, 6)], st.p1 if i % 2 == 0 else _ML(d), sw=1.8))
    d.add(circ(c, c, 46, 'none', sw=13)); d.add(circ(c, c, 46, 'none', sw=9, stroke='#10161e'))
    _e(d, circ(c, c, 46, 'none', sw=5, stroke=RG)); d.emit.append(circ(c, c, 46, 'none', sw=1.8, stroke='#ffffff', extra='opacity="0.9"'))
    _gl(d, c, c, 64, RG, .5)
    d.add(circ(c, c, 36, _M(d), sw=2.4)); d.add(circ(c, c, 28, P['panel'], sw=1.6))
    for a in (45, 135, 225, 315):
        T = _rot(c, c, a); a_, b_ = T(28, 0), T(40, 0); d.add(line(a_[0], a_[1], b_[0], b_[1], INK, 6)); d.add(line(a_[0], a_[1], b_[0], b_[1], P['metal_ll'], 3))
    _orb(d, c, c, 19, 1.4); gloss(d, c - 12, c - 12, 10, 10)
    damage(d, 63, [(16, 16, W - 32, W - 32)], holes=3)
    return tier_trim(d, 5)


def mv_hangar(st):
    """İris kapılı yuvarlak hangar: sekiz bıçak yarı açık, içerde üç dron, çevrede yaklaşma ışıkları."""
    W = 128; d = Doc(W, W); cx, cy, R = 58, 66, 49
    rbase(d, st, 2, 2, W - 4, W - 4, sw=3, seed=103, deco=False)
    d.add(circ(cx, cy, R + 6, _ML(d), sw=2.4)); d.add(circ(cx, cy, R, '#1d1a19', sw=2))
    for a in (90, 210, 330):
        x, y = cx + math.cos(math.radians(a)) * 19, cy + math.sin(math.radians(a)) * 19
        d.add(_ell(x, y, 10, 6, _ML(d), 1.5, a + 90)); d.add(_ell(x, y, 4, 2.6, P['window'], 1, a + 90))
        d.emit.append(circ(x, y, 1.6, P['flame'], sw=0))
    d.add(circ(cx, cy, 5, st.p1, sw=1.4)); d.emit.append(circ(cx, cy, 2.4, P['window'], sw=0))
    for i in range(8):
        T = _rot(cx, cy, i * 45); q = math.radians(22.5)
        blade = [T(R * math.cos(-q), R * math.sin(-q)), T(R * math.cos(q), R * math.sin(q)), T(R * .62 * math.cos(q * 2.2), R * .62 * math.sin(q * 2.2))]
        d.add(poly(blade, _M(d) if i % 2 else st.p1, sw=1.8))
    d.add(circ(cx, cy, R, 'none', sw=2))
    for a in range(0, 360, 30):
        x, y = cx + math.cos(math.radians(a)) * (R + 3), cy + math.sin(math.radians(a)) * (R + 3); col = P['window'] if (a // 30) % 2 == 0 else '#ffd27a'
        d.add(circ(x, y, 1.9, INK, sw=0)); d.emit.append(circ(x, y, 1.5, col, sw=0)); _gl(d, x, y, 4.5, col, .5)
    d.add(_ell(116, 64, 7.5, 27, _ML(d), 2)); d.add(_ell(116, 60, 4, 13, _WN(d), 1.3)); d.emit.append(_ell(116, 60, 3, 11, P['window'], 0, extra='opacity="0.6"'))
    _lamp(d, 116, 82, 2, '#ffd27a')
    damage(d, 103, [(12, 22, 84, 84)], holes=2)
    return tier_trim(d, 5)


def mv_silo(st):
    """Döner silo: sekiz kapsül bir çember üstünde, ortada döndürme göbeği."""
    W = 96; d = Doc(W, W); c = 48; tipc = '#d9583a'
    rbase(d, st, 3, 3, W - 6, W - 6, sw=2.8, seed=51)
    _ring(d, c, c, 29, P['metal_d'], 3)
    for i in range(8):
        a = math.radians(i * 45 + 22.5); x, y = c + math.cos(a) * 29, c + math.sin(a) * 29; r = 9.2
        d.add(circ(x, y, r * 1.16, P['metal_d'], sw=2))
        if i % 3 == 0:
            d.add(circ(x, y, r, '#120f0e', sw=1.4)); d.add(circ(x, y, r * .66, P['metal_l'], sw=1.2)); d.add(circ(x, y, r * .4, tipc, sw=1))
            d.emit.append(circ(x, y, r * .3, tipc, sw=0)); _gl(d, x, y, r * 1.3, tipc, .45)
        else:
            d.add(circ(x, y, r, _ML(d), sw=1.4)); d.add(line(x - math.sin(a) * r * .7, y + math.cos(a) * r * .7, x + math.sin(a) * r * .7, y - math.cos(a) * r * .7, INK, 1.2))
            d.add(circ(x, y, 1.8, st.p1, sw=.8))
    d.add(circ(c, c, 13, _M(d), sw=2.2)); d.add(circ(c, c, 8, st.p1, sw=1.5))
    d.add(path(f'M{c - 5},{c + 2} A5.4,5.4 0 1 1 {c + 3},{c + 4.4}', 'none', sw=1.4)); _lamp(d, c, c, 1.8, P['window'])
    damage(d, 51, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


# ================================================================ KORSANLAR: hurdadan toplama
def _kcone(d, x, y, w, h, style, fl, s=1.0):
    """Uyumsuz lüle: 0 çan, 1 boru + flanş, 2 kare kanal. Ağız solda."""
    if style == 0:
        bell = [(x + w, y + h * .3), (x + w * .5, y + h * .2), (x, y), (x, y + h), (x + w * .5, y + h * .8), (x + w, y + h * .7)]
        d.add(poly(bell, d.cel(P['metal_d'], P['metal'], '#363331'), sw=2.3 * s))
        for t in (.2, .4):
            dy = h * .2 * t / .5; d.add(line(x + w * t, y + dy + 1, x + w * t, y + h - dy - 1, P['metal_l'], 1.2 * s))
        d.add(poly([(x + w * .1, y + h * .06), (x + w * .3, y + h * .12), (x + w * .28, y + h * .34), (x + w * .1, y + h * .3)], P['weapon'], sw=1.2 * s))
        _mouth(d, x + 1, y + h * .08, y + h * .92, max(2.5, w * .07), fl)
    elif style == 1:
        d.add(rect(x + w * .1, y + h * .16, w * .9, h * .68, _ML(d), sw=2 * s)); d.add(line(x + w * .2, y + h * .3, x + w * .9, y + h * .3, P['metal_ll'], 1.1, .7))
        d.add(rect(x, y, w * .14, h, P['metal_d'], sw=1.8 * s)); d.add(rect(x + w * .52, y + h * .1, w * .1, h * .8, P['weapon'], sw=1.3 * s))
        _mouth(d, x + .8, y + h * .2, y + h * .8, max(2.2, w * .06), fl)
    else:
        d.add(rect(x, y + h * .06, w, h * .88, _M(d), sw=2 * s))
        for t in (.3, .5, .7): d.add(line(x + 2, y + h * t, x + w * .6, y + h * t, INK, 1.4 * s))
        d.add(rect(x + w * .66, y, w * .16, h, P['metal_d'], sw=1.5 * s)); rivets(d, [(x + w * .9, y + h * .2), (x + w * .9, y + h * .8)], r=1.1 * s)
        _mouth(d, x + .8, y + h * .12, y + h * .88, max(2.2, w * .07), fl)


def ks_siege(st):
    """Üç uyumsuz namlu çelik bantla birbirine bağlı; kaynaklı kalkan, yanda mühimmat tamburu."""
    W, H = 128, 64; d = Doc(W, H)
    d.add(poly([(3, 12), (22, 6), (44, 10), (48, 30), (44, 56), (20, 59), (4, 52), (7, 32)], _M(d), sw=2.8))
    d.add(rect(30, 2.5, 7, 9, P['metal_d'], sw=1.5)); d.emit.append(circ(33.5, 3, 1.6, P['flame'], sw=0))
    d.add(rect(8, 12, 20, 12, _ML(d), sw=1.6)); rivets(d, [(11, 15), (25, 15), (11, 21), (25, 21)], r=1)
    d.add(circ(19, 43, 12.5, P['metal_d'], sw=2)); d.add(circ(19, 43, 8.5, _P1(d, st), sw=1.5))
    for a in range(0, 360, 60): d.add(circ(19 + math.cos(math.radians(a)) * 5.2, 43 + math.sin(math.radians(a)) * 5.2, 1.7, INK, sw=0))
    for i, (y, x1, w) in enumerate(((19, 124, 11), (33, 112, 14), (48, 94, 8))):
        d.add(rect(36, y - w / 2, x1 - 36, w, _tone(d, i + 1), sw=2)); d.add(line(40, y - w * .22, x1 - 12, y - w * .22, P['metal_ll'], 1, .7))
        d.add(rect(x1 - 9, y - w * .68, 9, w * 1.36, P['metal_d'], sw=1.6)); d.add(rect(x1 - 2.6, y - w * .3, 2.6, w * .6, '#140d08', sw=0))
    for (x, y0, y1) in ((62, 11, 42), (88, 11, 42), (74, 24, 54)):
        d.add(rect(x, y0, 5, y1 - y0, P['weapon'], sw=1.4)); rivets(d, [(x + 2.5, y0 + 2.5), (x + 2.5, y1 - 2.5)], r=.9)
    d.add(poly([(38, 5), (54, 12), (52, 53), (40, 59), (34, 34)], d.cel(P['armor'], P['armor_l'], P['armor_d']), sw=2.2))
    d.add(poly([(40, 22), (53, 24), (52.6, 31), (38, 29)], st.p1, sw=1.2)); rivets(d, [(42, 11), (49, 49), (40, 52)], r=1.2)
    d.add(line(44, 36, 49, 46, INK, 1.3))
    damage(d, 41, [(6, 8, 60, H - 16)], holes=1)
    return tier_trim(d, 4)


def ks_lance(st):
    """Sökülmüş kafes kiriş üstünde çalıntı yayıcı kafa; arkada egzozlu jeneratör, sarkan kablolar."""
    W, H = 192, 64; d = Doc(W, H); cy = 32; g = P['weapon_l']
    for (y, tone) in ((15, 1), (45, 0)): d.add(rect(44, y, 124, 6, _tone(d, tone), sw=1.8))
    zz = [(50 + i * 14.5, 20 if i % 2 == 0 else 46) for i in range(9)]
    _pln(d, zz, INK, 3.6); _pln(d, zz, P['metal_l'], 1.7)
    d.add(rect(46, cy - 5, 110, 9, P['metal_d'], sw=1.8))
    for x in (68, 98, 128): d.add(rect(x, cy - 8, 7, 15, P['weapon'], sw=1.3)); d.emit.append(rect(x + 2.5, cy - 5, 2, 9, g, sw=0, extra='opacity="0.8"'))
    d.add(path('M46,11 Q100,-2 158,13', 'none', sw=3)); d.add(path('M46,11 Q100,-2 158,13', 'none', sw=1.3, stroke=P['accent']))
    d.add(path('M48,54 Q82,66 120,52', 'none', sw=2.6)); d.add(path('M48,54 Q82,66 120,52', 'none', sw=1.1, stroke=st.p1))
    d.add(poly([(110, 13), (126, 12), (125, 23), (111, 22)], _ML(d), sw=1.5)); rivets(d, [(113, 15.5), (123, 15), (113, 20), (123, 20)], r=.9)
    d.add(poly([(3, 11), (46, 7), (50, 30), (47, 57), (5, 54)], _M(d), sw=2.8))
    for i in range(3):
        d.add(rect(9 + i * 12, 2, 7, 9, P['metal_d'], sw=1.5)); d.emit.append(circ(12.5 + i * 12, 2.5, 1.5, P['flame'], sw=0))
    for y in (21, 31, 41):
        sl = [(12, y), (36, y - 1), (36, y + 5), (12, y + 6)]; d.add(poly(sl, '#140d08', sw=1.4)); d.emit.append(poly(sl, g, sw=0, extra='opacity="0.85"'))
    _gle(d, 24, 32, 24, 22, g, .45); d.add(rect(40, 14, 5, 38, _P1(d, st), sw=1.3))
    d.add(poly([(150, 14), (180, 18), (189, 31), (180, 46), (152, 50), (157, 32)], _WP(d), sw=2.4))
    d.add(poly([(158, 20), (171, 21), (170, 30), (159, 29)], _ML(d), sw=1.3)); rivets(d, [(156, 44), (176, 42), (176, 22)], r=1.1)
    d.add(circ(182, 31, 5.5, '#140d08', sw=1.6)); _e(d, circ(182, 31, 3.4, g, sw=0)); _hot(d, 185, 31, 11, g, .9)
    damage(d, 43, [(6, 8, 110, H - 16)], holes=2)
    return tier_trim(d, 5)


def ks_turret_siege(st):
    """Yamuk kaynaklı kule: iki kalın bir ince namlu, üst üste cıvatalı zırh sacları, arkada dikenler."""
    W = 128; d = Doc(W, W); cx, cy = 56, 66
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=91)
    d.add(rect(9, 9, 30, 19, _P1(d, st), sw=2))
    for x in (17, 24, 31): d.add(line(x, 12, x, 25, st.p1d, 1.4))
    d.add(path(f'M39,18 Q54,18 50,40', 'none', sw=5.5)); d.add(path(f'M39,18 Q54,18 50,40', 'none', sw=2.8, stroke=P['metal_l']))
    d.add(circ(cx, cy, 46, P['metal_d'], sw=3))
    for a in range(0, 360, 20):
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a)); d.add(line(cx + ca * 41, cy + sa * 41, cx + ca * 46, cy + sa * 46, INK, 1.5, .8))
    for i, (y, x1, w) in enumerate(((50, 125, 13), (72, 118, 16), (92, 104, 9))):
        d.add(rect(70, y - w / 2, x1 - 70, w, _ML(d) if i != 1 else d.cel(P['metal_l'], P['metal_ll'], P['metal_d']), sw=2.2)); d.add(line(74, y - w * .22, x1 - 12, y - w * .22, P['metal_ll'], 1, .7))
        d.add(rect(x1 - 10, y - w * .68, 10, w * 1.36, P['metal_d'], sw=1.7)); d.add(rect(x1 - 30, y - w * .6, 5, w * 1.2, P['weapon'], sw=1.2))
    for (a, L) in ((150, 50), (180, 54), (212, 48)):
        T = _rot(cx, cy, a); d.add(poly([T(30, -6), T(L, 0), T(30, 6)], P['metal_d'], sw=1.8))
    lump = [(cx + math.cos(math.radians(i * 40 + 10)) * (33 + 7 * ((i * .618) % 1)), cy + math.sin(math.radians(i * 40 + 10)) * (33 + 7 * ((i * .37 + .2) % 1))) for i in range(9)]
    d.add(poly(lump, _M(d), sw=2.8))
    for (pp, fill) in (([(30, 44), (58, 38), (62, 62), (34, 68)], d.cel(P['armor'], P['armor_l'], P['armor_d'])), ([(40, 70), (72, 66), (78, 90), (48, 96)], _ML(d)), ([(60, 40), (84, 46), (82, 66), (64, 62)], _MD(d))):
        d.add(poly(pp, fill, sw=2)); rivets(d, [(pp[0][0] + 4, pp[0][1] + 3), (pp[1][0] - 4, pp[1][1] + 4), (pp[2][0] - 4, pp[2][1] - 4), (pp[3][0] + 4, pp[3][1] - 3)], r=1.3)
    d.add(poly([(33, 52), (60, 47), (61, 54), (34, 59)], st.p1, sw=1.2))
    sl = [(66, 50), (80, 53), (79, 58), (66, 56)]; d.add(poly(sl, '#140d08', sw=1.4)); d.emit.append(poly(sl, '#ffe08a', sw=0, extra='opacity="0.9"')); _gl(d, 73, 54, 9, '#ffb347', .5)
    damage(d, 91, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 5)


def ks_colossus(st):
    """Dört uyumsuz lüle bir şasiye bağlanmış: çan, boru, kare kanal; yakıt varilleri, yılan borular, vana çarkı."""
    W = 160; d = Doc(W, W); fl = P['flame']
    rbase(d, st, 66, 5, 90, 150, sw=3.2, seed=33)
    cones = ((4, 6, 70, 32, 1), (30, 42, 44, 16, 2), (2, 62, 74, 56, 0), (18, 122, 56, 32, 2))
    for (x, y, w, h, s_) in cones:
        d.add(rect(x + w - 4, y + h * .25, 78 - (x + w - 4) + 6, h * .5, P['metal_d'], sw=1.8))
    for (x, y, w, h, s_) in cones: _kcone(d, x, y, w, h, s_, fl, 1.3)
    d.add(rect(92, 11, 54, 22, _P1(d, st), rx=5, sw=2.2))
    for x in (104, 118, 132): d.add(rect(x, 11, 4, 22, st.p1d, sw=0))
    d.add(rect(100, 40, 42, 15, _ML(d), rx=4, sw=2)); d.add(rect(108, 40, 4, 15, P['metal_d'], sw=0)); d.add(rect(128, 40, 4, 15, P['metal_d'], sw=0))
    d.add(rect(86, 120, 60, 26, _ML(d), rx=4, sw=2.2)); stripes(d, '<rect x="86" y="120" width="60" height="26" rx="4"/>', 120, 121, 24, 24, st.p1, INK, step=5)
    d.add(rect(78, 62, 38, 52, _MD(d), sw=2.2))
    for y in (70, 82, 94, 106): d.add(rect(82, y - 3, 30, 6, P['metal'], sw=1.2)); d.add(circ(108, y, 1.8, P['metal_ll'], sw=0))
    _tube(d, [(124, 33), (124, 38)], P['metal_l'], 3); _tube(d, [(138, 55), (138, 76), (120, 76)], P['metal_l'], 3.2)
    _tube(d, [(132, 120), (132, 102), (116, 102)], P['accent'], 2.6)
    d.add(circ(136, 90, 11, 'none', sw=5.4)); d.add(circ(136, 90, 11, 'none', sw=2.6, stroke=st.p1))
    for a in (0, 60, 120): T = _rot(136, 90, a); a_, b_ = T(-11, 0), T(11, 0); d.add(line(a_[0], a_[1], b_[0], b_[1], INK, 2))
    d.add(circ(136, 90, 3, P['metal_ll'], sw=1.2)); _lamp(d, 98, 62, 2.2, fl); _lamp(d, 148, 62, 2.2, '#ff5a3a')
    rivets(d, [(72, 14), (72, 146), (150, 104), (150, 114)], r=2)
    damage(d, 33, [(70, 12, 80, W - 24)], holes=3)
    return tier_trim(d, 5)


def ks_thruster(st, n):
    """İki ya da üç uyumsuz lüle + varil."""
    W = n * C; d = Doc(W, W); fl = P['flame']
    rbase(d, st, W * .42, 4, W * .55, W - 8, sw=2.6, seed=31 + n)
    cones = ((2, 4, 30, 27, 0), (8, 36, 24, 20, 1)) if n == 2 else ((2, 4, 40, 26, 1), (2, 33, 46, 37, 0), (14, 73, 32, 18, 2))
    for (x, y, w, h, s_) in cones: d.add(rect(x + w - 3, y + h * .25, W * .44 - (x + w - 3) + 5, h * .5, P['metal_d'], sw=1.6))
    for (x, y, w, h, s_) in cones: _kcone(d, x, y, w, h, s_, fl, .9 + .15 * n)
    d.add(rect(W * .56, W * .14, W * .34, W * .22, _P1(d, st), rx=3, sw=1.8)); d.add(rect(W * .66, W * .14, 3, W * .22, st.p1d, sw=0)); d.add(rect(W * .78, W * .14, 3, W * .22, st.p1d, sw=0))
    _tube(d, [(W * .72, W * .36), (W * .72, W * .6), (W * .5, W * .6)], P['metal_l'], 2.2)
    d.add(circ(W * .76, W * .74, W * .09, 'none', sw=4)); d.add(circ(W * .76, W * .74, W * .09, 'none', sw=2, stroke=st.p1)); d.add(circ(W * .76, W * .74, 1.8, INK, sw=0))
    for up in (True, False): _jet(d, W * .54, 1 if up else W - 7.5, W * .22, 6.5, up, fl, .8 + .15 * n)
    damage(d, 30 + n, [(W * .44, 10, W * .5, W - 20)], holes=n - 1)
    return tier_trim(d, 3 if n == 2 else 4)


def ks_reactor_capital(st):
    """Kazan: yatık basınç tankı, kızgın gözetleme yarıkları, iki baca, vana çarkı, göstergeler."""
    W = 128; d = Doc(W, W); RG = P['reactor_glow']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=61)
    for (x, h) in ((38, 24), (58, 17)):
        d.add(rect(x, 36 - h, 11, h + 4, _ML(d), sw=1.8)); d.add(rect(x - 2, 33 - h, 15, 5, P['metal_d'], sw=1.4))
        d.emit.append(rect(x + 2, 34 - h, 7, 2.4, RG, sw=0)); _gl(d, x + 5.5, 33 - h, 9, RG, .55)
    _tube(d, [(24, 92), (24, 110), (72, 110), (72, 94)], P['metal_l'], 3.4); _tube(d, [(86, 94), (86, 114), (112, 114), (112, 78)], P['accent'], 3)
    d.add(rect(11, 36, 106, 58, _ML(d), rx=27, sw=2.8)); d.add(line(30, 44, 98, 44, '#ffffff', 1.6, .45))
    for x in (33, 62, 91): d.add(rect(x, 34, 7, 62, _P1(d, st), sw=1.6)); rivets(d, [(x + 3.5, 39), (x + 3.5, 91)], r=1.2)
    for x in (43, 72):
        sl = [(x, 55), (x + 16, 54), (x + 16, 76), (x, 77)]
        d.add(poly(sl, '#140d08', sw=1.8)); d.emit.append(poly(sl, RG, sw=0, extra='opacity="0.9"'))
        for q in (5.3, 10.6): d.add(line(x + q, 55, x + q, 76, INK, 1.8))
    _gle(d, 64, 65, 44, 26, RG, .6)
    d.add(poly([(98, 64), (114, 60), (113, 82), (99, 84)], _M(d), sw=1.8)); rivets(d, [(101, 66), (111, 64), (110, 80), (101, 81)], r=1.1)
    d.add(circ(100, 110, 9, 'none', sw=5)); d.add(circ(100, 110, 9, 'none', sw=2.4, stroke=st.p1))
    for a in (0, 60, 120): T = _rot(100, 110, a); a_, b_ = T(-9, 0), T(9, 0); d.add(line(a_[0], a_[1], b_[0], b_[1], INK, 1.8))
    for (x, y, a) in ((20, 20, -40), (98, 20, 30)):
        d.add(circ(x, y, 7.5, P['cream'], sw=1.8)); d.add(line(x, y, x + math.cos(math.radians(a - 90)) * 5, y + math.sin(math.radians(a - 90)) * 5, '#c0392b', 1.5))
    d.add(rect(12, 104, 30, 12, P['metal_d'], sw=1.5))
    for i in range(4): d.emit.append(rect(15 + i * 6.5, 107.5, 4.5, 5, RG if i < 3 else '#ff5a3a', sw=0))
    damage(d, 61, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 4)


def ks_reactor_core(st):
    """Üç çalıntı çekirdek (küre, kutu, altıgen) bir kafeste zincirle birbirine bağlı."""
    W = 160; d = Doc(W, W); RG = P['reactor_glow']; RC = P['reactor']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3.2, seed=63)
    A, B, Cc = (50, 54), (112, 60), (84, 116)
    for (p_, q_) in ((A, B), (B, Cc), (Cc, A)):
        d.add(line(p_[0], p_[1], q_[0], q_[1], INK, 9)); d.add(line(p_[0], p_[1], q_[0], q_[1], P['metal_l'], 5.4)); _e(d, line(p_[0], p_[1], q_[0], q_[1], RG, 1.5, .8))
        mx, my = (p_[0] + q_[0]) / 2, (p_[1] + q_[1]) / 2; d.add(rect(mx - 5, my - 5, 10, 10, P['weapon'], sw=1.5))
    d.add(poly(_ngon(A[0], A[1], 32, 8, 22.5), _M(d), sw=2.6)); d.add(circ(A[0], A[1], 25, P['panel'], sw=1.6)); _orb(d, A[0], A[1], 20, 1.3)
    d.add(rect(88, 36, 48, 48, _ML(d), rx=3, sw=2.6)); rivets(d, [(93, 41), (131, 41), (93, 79), (131, 79)], r=1.5)
    sl = [(96, 52), (128, 50), (129, 70), (95, 72)]; d.add(poly(sl, '#140d08', sw=1.8)); d.emit.append(poly(sl, RG, sw=0, extra='opacity="0.9"'))
    for x in (106, 118): d.add(line(x, 51, x, 71, INK, 2))
    _gl(d, 112, 60, 30, RG, .6)
    d.add(poly(_ngon(Cc[0], Cc[1], 30, 6), _MD(d), sw=2.6)); d.add(poly(_ngon(Cc[0], Cc[1], 20, 6), RC, sw=2))
    star = [(Cc[0] + math.cos(math.radians(i * 60)) * (14 if i % 2 == 0 else 6), Cc[1] + math.sin(math.radians(i * 60)) * (14 if i % 2 == 0 else 6)) for i in range(6)]
    d.add(poly(star, RG, sw=1.2)); d.emit.append(poly(star, '#ffffff', sw=0, extra='opacity="0.9"')); _gl(d, Cc[0], Cc[1], 34, RG, .6)
    for x in (22, 138): d.add(rect(x - 3, 8, 6, 144, P['metal_d'], sw=1.6))
    for (x, y) in ((22, 30), (22, 130), (138, 100), (138, 20)): d.add(rect(x - 6, y - 4, 12, 8, st.p1, sw=1.4))
    d.add(rect(118, 106, 30, 38, _P1(d, st), rx=3, sw=2))
    for y in (116, 126, 136): d.add(line(121, y, 145, y, st.p1d, 1.6))
    d.add(rect(12, 132, 44, 14, P['metal_d'], sw=1.6))
    for i in range(5): d.emit.append(rect(15.5 + i * 8, 136, 5.5, 6, RG if i < 4 else '#ff5a3a', sw=0))
    damage(d, 63, [(16, 16, W - 32, W - 32)], holes=3)
    return tier_trim(d, 5)


def ks_hangar(st):
    """Açık hurda güverte: yırtık ağız, çapraz vinç kolu ve kanca, eğri park etmiş üç akıncı, baraka."""
    W = 128; d = Doc(W, W)
    rbase(d, st, 2, 2, W - 4, W - 4, sw=3, seed=103, deco=False)
    rbay(d, st, 7, 18, 96, 102, drones=0, s=1.3)
    for (x, y, a) in ((32, 46, -22), (70, 62, 14), (42, 94, 38)):
        T = _rot(x, y, a)
        d.add(poly([T(-12, -9), T(13, 0), T(-12, 9), T(-6, 0)], _ML(d), sw=1.8)); d.add(poly([T(-8, -5), T(2, -2), T(2, 2), T(-8, 5)], st.p1, sw=1))
        q_ = T(-10, 0); d.emit.append(circ(q_[0], q_[1], 1.8, P['flame'], sw=0)); _gl(d, q_[0], q_[1], 5, P['flame'], .5)
    d.add(line(118, 8, 62, 70, INK, 8)); d.add(line(118, 8, 62, 70, st.p1, 4.6))
    for t in (.2, .4, .6, .8): d.add(circ(118 - 56 * t, 8 + 62 * t, 1.5, INK, sw=0))
    d.add(line(62, 70, 66, 62, INK, 1.4)); d.add(path('M58,72 A5,5 0 1 0 66,74', 'none', sw=2.2, stroke=P['metal_ll']))
    d.add(f'<line x1="10" y1="34" x2="34" y2="12" stroke="{INK}" stroke-width="3.4" stroke-dasharray="4 2.4"/>')
    d.add(f'<line x1="10" y1="34" x2="34" y2="12" stroke="{P["metal_ll"]}" stroke-width="1.4" stroke-dasharray="4 2.4"/>')
    d.add(rect(102, 40, 20, 44, _ML(d), sw=2)); d.add(poly([(100, 40), (124, 36), (124, 42), (100, 46)], P['metal_d'], sw=1.5))
    d.add(rect(106, 52, 12, 9, _WN(d), sw=1.3)); d.emit.append(rect(107, 53, 10, 7, '#ffb060', sw=0, extra='opacity="0.7"')); rivets(d, [(105, 80), (119, 80)], r=1.1)
    d.add(rect(100, 96, 22, 22, P['metal_d'], sw=1.8)); stripes(d, '<rect x="100" y="96" width="22" height="22"/>', 100, 96, 22, 22, st.p1, INK, step=5)
    for i, x in enumerate((14, 26, 38, 50)): d.emit.append(circ(x, 10, 1.6, '#ffd27a' if i % 2 else '#ff5a3a', sw=0))
    damage(d, 103, [(12, 26, 84, 84)], holes=2)
    return tier_trim(d, 5)


def ks_silo(st):
    """Eğik fırlatma rayları: üç sıra, her biri başka açıda; raylarda yatan füzeler, bazı raylar boş."""
    W = 96; d = Doc(W, W); tipc = '#d9583a'
    rbase(d, st, 3, 3, W - 6, W - 6, sw=2.8, seed=51)
    for r_, (y, rot) in enumerate(((20, -5), (47, 4), (74, -3))):
        b = [rect(9, y - 11.5, 78, 23, P['metal_d'], sw=2), rect(12, y - 11.5, 5, 23, P['weapon'], sw=1.2), rect(70, y - 11.5, 4, 23, P['metal'], sw=1)]; e = []
        for j in range(3):
            yy = y - 7 + j * 7
            b.append(line(18, yy, 84, yy, INK, 1.2))
            if (r_ * 2 + j) % 4 == 3: continue
            x1 = 80 - ((r_ + j) % 2) * 6
            b.append(rect(22, yy - 2.5, x1 - 30, 5, _ML(d), sw=1.2)); b.append(poly([(x1 - 8, yy - 2.5), (x1, yy), (x1 - 8, yy + 2.5)], tipc, sw=1.1))
            b.append(poly([(22, yy - 4.4), (27, yy - 2.5), (22, yy - 2.5)], st.p1, sw=.8)); b.append(poly([(22, yy + 4.4), (27, yy + 2.5), (22, yy + 2.5)], st.p1, sw=.8))
            e.append(circ(x1 - 3, yy, 1.3, tipc, sw=0)); e.append(circ(21, yy, 1.2, P['flame'], sw=0))
        _grp(d, f'rotate({rot} 48 {y})', b, e)
    rivets(d, [(8, 8), (88, 8), (8, 88), (88, 88)], r=1.4)
    damage(d, 51, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


# ================================================================ ORUN: büyüyen kabuk + kristal
def _spiral(cx, cy, r0, k, t1, a0=0.0, step=.16):
    out = []; t = 0.0
    while t <= t1:
        r = r0 * math.exp(-k * t); out.append((cx + math.cos(t + a0) * r, cy + math.sin(t + a0) * r)); t += step
    return out


def or_siege(st):
    """Sarmal kabuktan büyüyen kristal mızrak; iki dokunaç mızrağı sarar."""
    W, H = 128, 64; d = Doc(W, H); cy = 32; g = P['weapon_l']
    for sg in (-1, 1):
        pth = f'M30,{cy + sg * 18} C58,{cy + sg * 36} 84,{cy + sg * 26} 102,{cy + sg * 11}'
        d.add(path(pth, 'none', sw=6.4)); d.add(path(pth, 'none', sw=3.6, stroke=P['metal_l']))
        for (x, y) in ((56, cy + sg * 27.5), (74, cy + sg * 25.5), (90, cy + sg * 19)): d.add(circ(x, y, 1.6, P['metal_d'], sw=0))
        d.add(circ(102, cy + sg * 11, 3.8, P['weapon'], sw=1.3)); d.emit.append(circ(102, cy + sg * 11, 2.2, g, sw=0)); _gl(d, 102, cy + sg * 11, 7, g, .55)
    for (a, L, w) in ((-9, 66, 9), (9, 66, 9)): _cry(d, _rot(42, cy, a), 2, L, w, 1.6)
    _cry(d, _rot(0, cy, 0), 40, 126, 19, 2.2)
    d.add(circ(28, cy, 25.5, _M(d), sw=2.8))
    sp = _spiral(28, cy, 23, .2, 11.5, a0=.4); _pln(d, sp, INK, 2); _pln(d, [(x - .6, y - .6) for x, y in sp[::2]], P['metal_ll'], .9, .6)
    for t in (0.4, 1.3, 2.2, 3.1, 4.0, 4.9, 5.8):
        r = 23 * math.exp(-.2 * t); a = t + .4
        d.add(line(28 + math.cos(a) * r, cy + math.sin(a) * r, 28 + math.cos(a) * r * .32, cy + math.sin(a) * r * .32, P['metal_d'], 1.2, .8))
    d.add(circ(28, cy, 4.2, P['weapon'], sw=1.3)); d.emit.append(circ(28, cy, 2.6, g, sw=0)); _gl(d, 28, cy, 10, g, .6)
    damage(d, 41, [(6, 8, 60, H - 16)], holes=1)
    return tier_trim(d, 4)


def or_lance(st):
    """Omurga: uzun kristal diken, boyunca kısalan kaburga çiftleri, arkada tohum soğanı."""
    W, H = 192, 64; d = Doc(W, H); cy = 32; g = P['weapon_l']
    for i, x in enumerate((58, 78, 98, 118, 138, 158)):
        L = 27 - i * 3.3
        for sg in (-1, 1):
            pth = f'M{x},{cy} Q{x + 2},{f(cy + sg * L * .75)} {x + 15},{f(cy + sg * L)}'
            d.add(path(pth, 'none', sw=5.2)); d.add(path(pth, 'none', sw=2.6, stroke=P['metal_l']))
            d.add(circ(x + 15, cy + sg * L, 2.8, P['weapon'], sw=1)); d.emit.append(circ(x + 15, cy + sg * L, 1.7, g, sw=0)); _gl(d, x + 15, cy + sg * L, 5, g, .5)
    _cry(d, _rot(0, cy, 0), 36, 190, 13, 2)
    for i, x in enumerate((58, 78, 98, 118, 138, 158)): d.add(_ell(x, cy, 4.2, 7.6 - i * .7, _ML(d), 1.4))
    d.add(_ell(24, cy, 21, 26, _M(d), 2.8)); d.add(_ell(22, cy, 13, 17.5, P['panel'], 1.6))
    for sg in (-1, 1): d.add(path(f'M6,{cy + sg * 6} Q22,{cy + sg * 30} 42,{cy + sg * 10}', 'none', sw=1.1, stroke=P['metal_ll'], extra='opacity="0.7"'))
    gem = [(12, cy), (22, cy - 11), (33, cy), (22, cy + 11)]
    d.add(poly(gem, _WP(d), sw=1.6)); d.emit.append(poly(gem, g, sw=0, extra='opacity="0.75"')); _gl(d, 22, cy, 20, g, .55)
    damage(d, 43, [(6, 8, 110, H - 16)], holes=2)
    return tier_trim(d, 5)


def or_turret_siege(st):
    """Deniz şakayığı: taç yaprakları çemberi, ortada soğan, üç kristal diken."""
    W = 128; d = Doc(W, W); cx, cy = 58, 64; g = P['weapon_l']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=91)
    for i in range(11):
        a = i * 360 / 11.0 + 16
        d.add(path(_leaf(cx, cy, a, 54, 12, 14), _M(d) if i % 2 else _ML(d), sw=2))
        T = _rot(cx, cy, a); a_, b_ = T(22, 0), T(46, 0); d.add(line(a_[0], a_[1], b_[0], b_[1], P['metal_ll'], 1.1, .7))
    for (ang, L, w) in ((-24, 60, 11), (24, 60, 11), (0, 68, 17)): _cry(d, _rot(cx, cy, ang), 14, L, w)
    d.add(circ(cx, cy, 28, d.cel(P['armor_d'], P['armor'], P['metal_d']), sw=2.6)); d.add(circ(cx, cy, 20, _AR(d), sw=1.3))
    sp = _spiral(cx, cy, 18, .22, 9, a0=2.5); _pln(d, sp, P['armor_d'], 1.5)
    d.add(circ(cx - 3, cy, 7, INK, sw=0)); d.add(circ(cx - 3, cy, 5, g, sw=0)); d.emit.append(circ(cx - 3, cy, 4.6, g, sw=0)); _gl(d, cx - 3, cy, 14, g, .65)
    damage(d, 91, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 5)


def _or_bell(d, st, W, fins, s):
    """Denizanası çanı (sağda) + sola açılan kristal yüzgeç ve alev dilleri."""
    c = W / 2.0; fl = P['flame']; u = W / 160.0; hx = W * .49
    n = len(fins)
    for i, (a, L) in enumerate(fins):
        T = _rot(hx, c, 180 + a)
        if i % 2 == 0: _cry(d, T, 4 * u, L * u, 13 * u * s, 1.8 * s)
        else:
            tg = [T(2 * u, -7 * u), T(L * u * .85, 0), T(2 * u, 7 * u)]
            d.add(poly(tg, '#141a1c', sw=1.2)); d.emit.append(poly(tg, fl, sw=0, extra='opacity="0.92"'))
    _gle(d, W * .2, c, W * .26, W * .44, P['ember'], .65)
    bell = [(W * .46, W * .06), (W * .7, W * .035), (W * .9, W * .19), (W * .975, c), (W * .9, W * .81), (W * .7, W * .965), (W * .46, W * .94), (W * .39, W * .73), (W * .43, c), (W * .39, W * .27)]
    d.add(path(_sm(bell), _M(d), sw=3 * s))
    inner = [(c + (x - c) * .82 + W * .07, c + (y - c) * .82) for x, y in bell]
    d.add(path(_sm(inner), 'none', sw=1.1, stroke=P['metal_ll'], extra='opacity="0.6"'))
    k = 7 if W > 100 else 5
    for q in range(k):
        y = W * (.13 + .74 * q / (k - 1)); x = W * (.415 + .03 * math.sin(q * math.pi / (k - 1)) * 0 + (.03 if q in (0, k - 1) else 0))
        d.add(circ(x, y, W * .045, _ML(d), sw=1.6 * s)); d.emit.append(circ(x, y, W * .014, P['window'], sw=0))
    return c


def or_colossus(st):
    """Denizanası: büyük çan, yedi kuyruk (kristal yüzgeç ve alev dili sırayla), çanın içinde yıldız kalp."""
    W = 160; d = Doc(W, W)
    c = _or_bell(d, st, W, ((-54, 58), (-36, 66), (-18, 72), (0, 76), (18, 72), (36, 66), (54, 58)), 1.2)
    for a in (-60, -30, 0, 30, 60):
        T = _rot(112, c, a); p_, q_ = T(28, 0), T(40, 0); d.add(line(p_[0], p_[1], q_[0], q_[1], P['metal_ll'], 1.4, .7))
        T2 = _rot(112, c, 180 + a * .6); p_, q_ = T2(28, 0), T2(36, 0); d.add(line(p_[0], p_[1], q_[0], q_[1], P['metal_ll'], 1.4, .7))
    rcore(d, st, 112, c, 27, s=1.3)
    for (x, y) in ((96, 22), (136, 44), (140, 116), (96, 138)): d.add(circ(x, y, 3.4, P['weapon'], sw=1.2)); d.emit.append(circ(x, y, 2, P['weapon_l'], sw=0)); _gl(d, x, y, 7, P['weapon_l'], .5)
    damage(d, 33, [(70, 12, 80, W - 24)], holes=3)
    return tier_trim(d, 5)


def or_thruster(st, n):
    W = n * C; d = Doc(W, W)
    fins = ((-40, 66), (0, 76), (40, 66)) if n == 2 else ((-50, 60), (-25, 70), (0, 76), (25, 70), (50, 60))
    c = _or_bell(d, st, W, fins, .8 + .12 * n)
    r = W * .15; cx = W * .7
    d.add(circ(cx, c, r * 1.25, P['panel'], sw=1.8)); gem = _ngon(cx, c, r, 4)
    d.add(poly(gem, _WP(d), sw=1.6)); d.emit.append(poly(gem, P['weapon_l'], sw=0, extra='opacity="0.7"')); _gl(d, cx, c, r * 1.8, P['weapon_l'], .55)
    damage(d, 30 + n, [(W * .44, 10, W * .5, W - 20)], holes=n - 1)
    return tier_trim(d, 3 if n == 2 else 4)


def or_reactor_capital(st):
    """Tohum kesesi: dört büyük çanak yaprak açılmış, arada dört küçük; ortada ışıyan inci salkımı."""
    W = 128; d = Doc(W, W); c = 64; RG = P['reactor_glow']; RC = P['reactor']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=61)
    for a in (45, 135, 225, 315):
        d.add(path(_leaf(c, c, a, 76, 27, 10), _M(d), sw=2.4)); T = _rot(c, c, a)
        a_, b_ = T(22, 0), T(68, 0); d.add(line(a_[0], a_[1], b_[0], b_[1], P['metal_ll'], 1.5, .8))
        for u in (34, 46, 58):
            for sg in (-1, 1): p_, q_ = T(u, 0), T(u + 7, sg * (16 - (u - 34) * .3)); d.add(line(p_[0], p_[1], q_[0], q_[1], P['metal_ll'], 1, .55))
    for a in (0, 90, 180, 270):
        d.add(path(_leaf(c, c, a, 50, 15, 10), _ML(d), sw=2)); T = _rot(c, c, a); p_ = T(42, 0); d.add(circ(p_[0], p_[1], 2.6, P['weapon'], sw=1)); d.emit.append(circ(p_[0], p_[1], 1.6, RG, sw=0))
    d.add(circ(c, c, 26, P['panel'], sw=2.2))
    for (x, y) in [(c, c)] + _ngon(c, c, 15.5, 6, 30):
        d.add(circ(x, y, 7.4, RC, sw=1.6)); d.add(circ(x, y, 4, RG, sw=1)); d.emit.append(circ(x, y, 3.8, '#ffffff', sw=0, extra='opacity="0.9"'))
        d.add(path(f'M{f(x - 5)},{f(y - 1)} Q{f(x - 4)},{f(y - 5)} {f(x)},{f(y - 5.4)}', 'none', sw=1.2, stroke='#ffffff', extra='opacity="0.5"'))
    d.emit.append(circ(c, c, 24, RG, sw=0, extra='opacity="0.4"')); _gl(d, c, c, 50, RG, .7)
    damage(d, 61, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 4)


def or_reactor_core(st):
    """Sarmal kabuk: odacıklar merkeze doğru gittikçe parlar, ortada kristal yıldız."""
    W = 160; d = Doc(W, W); c = 80; RG = P['reactor_glow']; RC = P['reactor']; K = .19; R0 = 70
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3.2, seed=63)
    d.add(circ(c, c, R0 + 1, _M(d), sw=3))
    shrink = math.exp(-K * 2 * math.pi)
    t = 0.0; i = 0
    while t < 3.6 * math.pi:
        r = R0 * math.exp(-K * t); tm = t + .26; rm = R0 * math.exp(-K * tm) * (1 + shrink) / 2; rr = r * (1 - shrink) * .33
        lit = min(1.0, t / (3.2 * math.pi))
        x, y = c + math.cos(tm) * rm, c + math.sin(tm) * rm
        d.add(circ(x, y, rr, RC, sw=0, extra=f'opacity="{f(.5 + .5 * lit)}"')); d.add(circ(x, y, rr * .5, RG, sw=0, extra=f'opacity="{f(.3 + .7 * lit)}"')); d.emit.append(circ(x, y, rr * .8, RG, sw=0, extra=f'opacity="{f(.25 + .7 * lit)}"'))
        d.add(line(c + math.cos(t) * r, c + math.sin(t) * r, c + math.cos(t) * r * shrink, c + math.sin(t) * r * shrink, INK, 1.8))
        t += .52; i += 1
    sp = _spiral(c, c, R0, K, 4 * math.pi, step=.12); _pln(d, sp, INK, 3.2); _pln(d, [(x - .8, y - .8) for x, y in sp[::2]], P['metal_ll'], 1.1, .6)
    for q in range(14):
        a = q * .45 + .1; d.add(line(c + math.cos(a) * (R0 - 1), c + math.sin(a) * (R0 - 1), c + math.cos(a) * (R0 - 6), c + math.sin(a) * (R0 - 6), st.p1d, 2, .8))
    star = [(c + math.cos(math.radians(i * 45)) * (11 if i % 2 == 0 else 4.6), c + math.sin(math.radians(i * 45)) * (11 if i % 2 == 0 else 4.6)) for i in range(8)]
    d.add(poly(star, RG, sw=1.4)); d.emit.append(poly(star, '#ffffff', sw=0, extra='opacity="0.9"')); _gl(d, c, c, 46, RG, .7)
    damage(d, 63, [(16, 16, W - 32, W - 32)], holes=3)
    return tier_trim(d, 5)


def or_hangar(st):
    """Kuluçka peteği: beş oval göz, her birinde zarın altında bir larva dron."""
    W = 128; d = Doc(W, W)
    rbase(d, st, 2, 2, W - 4, W - 4, sw=3, seed=103, deco=False)
    for pth in ('M14,64 Q36,52 58,64 Q80,76 114,64', 'M58,10 Q50,36 58,64 Q66,92 58,118'): d.add(path(pth, 'none', sw=1.4, stroke=P['metal_ll'], extra='opacity="0.55"'))
    pores = ((32, 32, 21, 15, -12), (88, 32, 21, 15, 12), (60, 64, 25, 17, 0), (32, 96, 21, 15, 12), (88, 96, 21, 15, -12))
    for i, (x, y, rx, ry, rot) in enumerate(pores):
        d.add(_ell(x, y, rx + 4.5, ry + 4.5, _ML(d), 2.2, rot)); d.add(_ell(x, y, rx, ry, '#141a1c', 1.6, rot))
        if i != 3:
            d.add(_ell(x - 2, y + 1, rx * .58, ry * .46, _M(d), 1.3, rot)); d.add(_ell(x - 4, y + 1, rx * .3, ry * .26, st.p1l, 0, rot, extra='opacity="0.7"'))
            d.emit.append(circ(x + rx * .32, y, 1.9, P['window'], sw=0)); _gl(d, x + rx * .32, y, 6, P['window'], .5)
        d.add(_ell(x, y, rx, ry, P['window'], 0, rot, extra='opacity="0.13"'))
        d.add(path(f'M{f(x - rx * .7)},{f(y - ry * .2)} Q{f(x - rx * .4)},{f(y - ry * .8)} {f(x + rx * .2)},{f(y - ry * .78)}', 'none', sw=1.5, stroke='#ffffff', extra='opacity="0.4"'))
    for (x, y) in ((60, 20), (60, 108), (12, 64), (114, 64), (112, 14), (14, 114)):
        d.add(circ(x, y, 3.6, P['weapon'], sw=1.2)); d.emit.append(circ(x, y, 2.1, P['weapon_l'], sw=0)); _gl(d, x, y, 7, P['weapon_l'], .5)
    damage(d, 103, [(12, 22, 84, 84)], holes=2)
    return tier_trim(d, 5)


def or_silo(st):
    """Spor yatağı: ayçiçeği sarmalında dizilmiş keseler, açık olanların içinde kristal uç."""
    W = 96; d = Doc(W, W); c = 48
    rbase(d, st, 3, 3, W - 6, W - 6, sw=2.8, seed=51)
    for i in range(12, -1, -1):
        a = math.radians(i * 137.5); r = 10.3 * math.sqrt(i); x, y = c + math.cos(a) * r, c + math.sin(a) * r; rr = 8.8 - i * .14
        d.add(circ(x, y, rr * 1.14, P['metal_d'], sw=1.8))
        if i % 4 == 1:
            d.add(circ(x, y, rr, '#12161a', sw=1.3)); gem = _ngon(x, y, rr * .62, 4, i * 30)
            d.add(poly(gem, _WP(d), sw=1.1)); d.emit.append(poly(gem, P['weapon_l'], sw=0, extra='opacity="0.8"')); _gl(d, x, y, rr * 1.3, P['weapon_l'], .5)
        else:
            d.add(circ(x, y, rr, _ML(d), sw=1.3))
            for q in range(3):
                T = _rot(x, y, q * 120 + i * 40); p_ = T(rr * .8, 0); d.add(line(x, y, p_[0], p_[1], INK, 1.1))
            d.add(path(f'M{f(x - rr * .6)},{f(y - rr * .1)} Q{f(x - rr * .5)},{f(y - rr * .6)} {f(x)},{f(y - rr * .66)}', 'none', sw=1.1, stroke='#ffffff', extra='opacity="0.45"'))
    damage(d, 51, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


# ================================================================ KÜL: kırık bazalt + kor
def _shard(d, points, tone=0, sw=2.0):
    d.add(poly(points, _tone(d, tone), sw=sw))
    n = len(points); a_, b_ = points[0], points[n // 2]; d.add(line(a_[0], a_[1], b_[0], b_[1], P['metal_ll'], .9, .45))


def ku_siege(st):
    """Çene: ileri açılan iki bazalt levha, dişler, aralarında kor boğaz."""
    W, H = 128, 64; d = Doc(W, H); cy = 32; g = P['weapon_l']
    thr = [(40, cy - 11), (108, cy - 5), (116, cy), (108, cy + 5), (40, cy + 11)]
    d.add(poly(thr, '#120d10', sw=1.6)); _e(d, poly([(44, cy - 7), (104, cy - 2.6), (104, cy + 2.6), (44, cy + 7)], g, sw=0, extra='opacity="0.9"'))
    d.emit.append(line(46, cy, 102, cy, '#ffffff', 1.6, .8)); _gle(d, 76, cy, 44, 13, P['ember'], .6)
    up = [(38, 6), (96, 4), (125, 16), (112, 22), (92, 20), (60, 25), (42, 23)]
    lo = [(x, H - y) for x, y in up]
    _shard(d, up, 1, 2.4); _shard(d, lo, 0, 2.4)
    d.add(poly([(96, 4), (125, 16), (112, 22), (100, 12)], P['metal_d'], sw=1.2)); d.add(poly([(96, 60), (125, 48), (112, 42), (100, 52)], P['metal_d'], sw=1.2))
    for i, x in enumerate((62, 74, 86, 98)):
        h = 5.5 - i * .6; y0 = 24.5 - i * 1.4
        d.add(poly([(x, y0), (x + 3.5, y0 + h), (x + 7, y0 - .6)], P['metal_ll'], sw=1)); d.add(poly([(x + 3, H - y0), (x + 6.5, H - y0 - h), (x + 10, H - y0 + .6)], P['metal_ll'], sw=1))
    _pl(d, [(48, 12), (62, 15), (72, 11), (88, 13)], P['accent'], 1.5); _pl(d, [(50, 53), (66, 49), (80, 54)], P['accent'], 1.5)
    d.add(poly([(2, 15), (18, 5), (40, 8), (50, 23), (46, 43), (38, 58), (14, 60), (4, 46)], _M(d), sw=2.8))
    d.add(poly([(18, 5), (40, 8), (34, 26), (14, 22)], P['metal_l'], sw=1.2)); d.add(poly([(14, 60), (38, 58), (30, 44), (10, 46)], P['metal_d'], sw=1.2))
    _pl(d, [(8, 40), (18, 33), (26, 37), (36, 29), (44, 32)], P['accent'], 2)
    d.add(circ(24, 21, 3.4, '#120d10', sw=0)); d.emit.append(circ(24, 21, 2.2, g, sw=0)); _gl(d, 24, 21, 7, g, .6)
    _hot(d, 112, cy, 9, g, .8)
    damage(d, 41, [(6, 8, 60, H - 16)], holes=1)
    return tier_trim(d, 4)


def ku_lance(st):
    """Ray yok: ışın, havada duran kırık çiftlerinin arasından geçer; kırıklar uca doğru küçülür."""
    W, H = 192, 64; d = Doc(W, H); cy = 32; g = P['weapon_l']
    d.add(line(44, cy, 186, cy, g, 1.4, .5)); d.emit.append(line(44, cy, 186, cy, g, 2.2, .9)); d.emit.append(line(44, cy, 186, cy, '#ffffff', .9, .8))
    for i, x in enumerate((56, 84, 110, 134, 156)):
        L = 23 - i * 2.4; hg = 21 - i * 2.8; gp = 5.5 - i * .5
        _shard(d, [(x, cy - gp), (x + L, cy - gp - 1), (x + L * .72, cy - gp - hg * .55), (x + L * .22, cy - gp - hg)], i, 1.9)
        _shard(d, [(x + 3, cy + gp), (x + L + 2, cy + gp + 1), (x + L * .5, cy + gp + hg), (x + L * .12, cy + gp + hg * .5)], i + 1, 1.9)
        _pl(d, [(x + L * .3, cy - gp - hg * .7), (x + L * .5, cy - gp - hg * .35), (x + L * .45, cy - gp - 1)], P['accent'], 1.2)
        _gl(d, x + L / 2, cy, 9 - i, g, .5)
    tip = [(168, cy - 5.5), (191, cy), (168, cy + 5.5), (162, cy)]
    d.add(poly(tip, _ML(d), sw=1.8)); d.emit.append(poly([(172, cy - 3), (189, cy), (172, cy + 3)], g, sw=0, extra='opacity="0.85"')); _hot(d, 186, cy, 10, g, .9)
    d.add(poly([(3, 12), (28, 4), (46, 17), (44, 47), (30, 60), (6, 54)], _M(d), sw=2.8))
    d.add(poly([(28, 4), (46, 17), (36, 26), (18, 18)], P['metal_l'], sw=1.2)); d.add(poly([(6, 54), (30, 60), (26, 44), (10, 42)], P['metal_d'], sw=1.2))
    sl = [(22, cy - 6), (44, cy - 3), (44, cy + 3), (22, cy + 6), (16, cy)]
    d.add(poly(sl, '#120d10', sw=1.5)); d.emit.append(poly(sl, g, sw=0, extra='opacity="0.9"')); _gl(d, 30, cy, 18, g, .6)
    _pl(d, [(8, 22), (16, 28), (12, 36), (20, 44)], P['accent'], 1.8)
    damage(d, 43, [(6, 8, 110, H - 16)], holes=2)
    return tier_trim(d, 5)


def ku_turret_siege(st):
    """Krater: kor çukurunun çevresinde sivri kırıklar, ileri uzanan üç diş."""
    W = 128; d = Doc(W, W); cx, cy = 58, 64; g = P['weapon_l']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=91)
    for (dy, x1, w) in ((-22, 112, 12), (22, 112, 12), (0, 125, 17)):
        y = cy + dy
        d.add(poly([(cx + 16, y - w / 2), (x1 - 16, y - w * .34), (x1, y), (x1 - 16, y + w * .34), (cx + 16, y + w / 2)], d.cel(P['metal_ll'], '#a89ca6', P['metal_l']), sw=2.4))
        _pl(d, [(cx + 24, y + 1), (cx + 34, y - 1.5), (x1 - 22, y + 1), (x1 - 6, y)], P['accent'], 1.6); _gl(d, x1 - 4, y, w * .7, g, .6)
    rnd = random.Random(917)
    for i in range(9):
        a = i * 40 + rnd.uniform(-6, 6); v = rnd.uniform(0, 9); T = _rot(cx, cy, a)
        if -30 < ((a + 180) % 360) - 180 < 30: v = -6
        _shard(d, [T(19, -13), T(44 + v, -4), T(40 + v, 8), T(21, 13)], i, 2.2)
    pit = [(cx + math.cos(math.radians(i * 36)) * (21 + 3 * ((i * .618) % 1)), cy + math.sin(math.radians(i * 36)) * (21 + 3 * ((i * .37) % 1))) for i in range(10)]
    d.add(poly(pit, '#120d10', sw=2.2))
    lava = [(cx + (x - cx) * .8, cy + (y - cy) * .8) for x, y in pit]
    d.add(poly(lava, d.radial('#ffffff', P['weapon_d'], g), sw=0)); d.emit.append(poly(lava, d.radial('#ffffff', g, g), sw=0, extra='opacity="0.95"'))
    for (x, y, r) in ((cx - 7, cy - 6, 4), (cx + 6, cy + 8, 3.2), (cx + 9, cy - 9, 2.4)): d.add(poly(_ngon(x, y, r, 5, x), '#2a1c22', sw=.8))
    _gl(d, cx, cy, 38, g, .7)
    damage(d, 91, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 5)


def _ku_engine(d, W, nsl, s):
    """Çatlak yekpare taş (sağda) + solda kor yarıklı davlumbaz; lav kanalları kalpten yarıklara kılçık gibi iner."""
    c = W / 2.0; fl = P['flame']; u = W / 160.0
    slab = [(64, 6), (120, 4), (152, 22), (156, 84), (148, 140), (112, 156), (62, 152), (56, 110), (60, 50)]
    d.add(poly([(x * u, y * u) for x, y in slab], _M(d), sw=3 * s))
    d.add(poly([(x * u, y * u) for x, y in ((120, 4), (152, 22), (156, 84), (128, 70), (112, 30))], P['metal_l'], sw=1.3))
    d.add(poly([(x * u, y * u) for x, y in ((62, 152), (112, 156), (148, 140), (120, 122), (80, 130))], P['metal_d'], sw=1.3))
    hood = [(66, 8), (26, 12), (8, 30), (4, 80), (8, 130), (26, 148), (66, 152)]
    d.add(poly([(x * u, y * u) for x, y in hood], _MD(d), sw=2.8 * s))
    d.add(poly([(x * u, y * u) for x, y in ((66, 8), (52, 12), (52, 148), (66, 152))], P['metal'], sw=1.3))
    span = 120.0 / nsl
    for i in range(nsl):
        y = (20 + i * span) * u; h = span * .62 * u; ins = (10 + abs(i - (nsl - 1) / 2.0) * (14.0 / nsl) * 1.2) * u
        sl = [(ins, y + h * .1), (50 * u, y), (50 * u, y + h), (ins, y + h * .9)]
        d.add(poly(sl, '#140f0d', sw=1.3 * s)); d.emit.append(poly(sl, fl, sw=0, extra='opacity="0.92"'))
        _pl(d, [(50 * u, y + h / 2), (62 * u, y + h / 2 + (c - y - h / 2) * .12)], P['accent'], 1.8 * s)
    _gle(d, 22 * u, c, 38 * u, 74 * u, P['ember'], .75)
    _pl(d, [(62 * u, 24 * u), (64 * u, 52 * u), (61 * u, 80 * u), (63 * u, 108 * u), (62 * u, 136 * u)], P['accent'], 2.6 * s)
    _pl(d, [(62 * u, c), (78 * u, c + 3 * u), (94 * u, c - 2 * u)], P['accent'], 2.8 * s)
    _pl(d, [(126 * u, 62 * u), (136 * u, 46 * u), (132 * u, 30 * u), (144 * u, 20 * u)], P['accent'], 1.8 * s)
    _pl(d, [(124 * u, 98 * u), (134 * u, 116 * u), (128 * u, 132 * u)], P['accent'], 1.8 * s)
    return c, u


def ku_colossus(st):
    W = 160; d = Doc(W, W)
    c, u = _ku_engine(d, W, 6, 1.2)
    d.add(poly(_ngon(112, c, 23, 7, 12), '#120d10', sw=2.4)); _orb(d, 112, c, 16, 1.3)
    for (pp) in ([(90, 20), (104, 14), (100, 30)], [(92, 138), (106, 146), (98, 128)]): _shard(d, pp, 1, 1.5)
    damage(d, 33, [(70, 12, 80, W - 24)], holes=3)
    return tier_trim(d, 5)


def ku_thruster(st, n):
    W = n * C; d = Doc(W, W)
    c, u = _ku_engine(d, W, 3 if n == 2 else 5, .8 + .12 * n)
    r = W * .11; d.add(poly(_ngon(W * .72, c, r * 1.4, 7, 12), '#120d10', sw=1.8)); _orb(d, W * .72, c, r, .8)
    damage(d, 30 + n, [(W * .44, 10, W * .5, W - 20)], holes=n - 1)
    return tier_trim(d, 3 if n == 2 else 4)


def _jag(cx, cy, n, r0, r1, seed, a0=0.0):
    rnd = random.Random(seed)
    return [(cx + math.cos(math.radians(a0 + i * 360.0 / n)) * (r0 + (r1 - r0) * rnd.random()), cy + math.sin(math.radians(a0 + i * 360.0 / n)) * (r0 + (r1 - r0) * rnd.random())) for i in range(n)]


def ku_reactor_capital(st):
    """Yanardağ ağzı: düzensiz krater, içinde lav gölü ve kabuk adacıkları, kenarlara akan dört lav ırmağı."""
    W = 128; d = Doc(W, W); c = 64; RG = P['reactor_glow']; RC = P['reactor']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=61, deco=False)
    rim = _jag(c, c, 13, 44, 54, 611)
    d.add(poly(rim, _ML(d), sw=2.6)); d.add(poly([(c + (x - c) * .82, c + (y - c) * .82) for x, y in rim], _M(d), sw=1.3))
    for i in range(0, 13, 2):
        x, y = rim[i]; d.add(line(c + (x - c) * .82, c + (y - c) * .82, x, y, INK, 1.2, .8))
    pool = _jag(c, c, 11, 27, 33, 613, 14)
    d.add(poly(pool, '#1a0d0a', sw=2.4)); lava = [(c + (x - c) * .9, c + (y - c) * .9) for x, y in pool]
    d.add(poly(lava, d.radial('#ffffff', RC, RG), sw=0)); d.emit.append(poly(lava, d.radial('#ffffff', RG, RG), sw=0, extra='opacity="0.95"'))
    for (x, y, r, a) in ((c - 12, c - 8, 7, 10), (c + 10, c + 11, 6, 40), (c + 13, c - 13, 4, 70), (c - 8, c + 15, 3.4, 20)):
        d.add(poly(_ngon(x, y, r, 5, a), '#2a1a16', sw=1))
    for cr in ([(c + 24, c - 14), (96, 42), (104, 26), (120, 12)], [(c - 26, c + 8), (30, 78), (22, 96), (8, 104)], [(c + 10, c + 27), (82, 100), (92, 108), (96, 122)], [(c - 14, c - 26), (44, 30), (34, 22), (30, 8)]):
        _pl(d, cr, INK, 5.4, emit=False); _pl(d, cr, RG, 2.6)
    _gl(d, c, c, 58, RG, .7)
    damage(d, 61, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 4)


def ku_reactor_core(st):
    """Kor güneş: ortada çıplak ateş topu, çevresinde havada duran beş büyük kırık, kopuk lav yayları."""
    W = 160; d = Doc(W, W); c = 80; RG = P['reactor_glow']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3.2, seed=63, deco=False)
    d.add(circ(c, c, 70, P['panel'], sw=2.4))
    for (a0, a1) in ((20, 80), (140, 190), (250, 320)):
        p0 = (c + math.cos(math.radians(a0)) * 63, c + math.sin(math.radians(a0)) * 63); p1 = (c + math.cos(math.radians(a1)) * 63, c + math.sin(math.radians(a1)) * 63)
        pth = f'M{f(p0[0])},{f(p0[1])} A63,63 0 0 1 {f(p1[0])},{f(p1[1])}'
        d.add(path(pth, 'none', sw=7)); _e(d, path(pth, 'none', sw=3.2, stroke=RG, extra='stroke-linecap="round"'))
    rnd = random.Random(631)
    for i in range(5):
        a = i * 72 + 8; v = rnd.uniform(-3, 6); T = _rot(c, c, a)
        _shard(d, [T(33, -17), T(56 + v, -12), T(66 + v, 3), T(55, 19), T(35, 13)], i, 2.6)
        d.add(poly([T(56 + v, -12), T(66 + v, 3), T(55, 19), T(52, 2)], P['metal_d'], sw=1.1))
        _pl(d, [T(38, -3), T(46, 3), T(53, -2), T(60 + v, 1)], P['accent'], 2)
    for i in range(7):
        a = rnd.uniform(0, 360); r = rnd.uniform(60, 68); x, y = c + math.cos(math.radians(a)) * r, c + math.sin(math.radians(a)) * r
        d.add(poly(_ngon(x, y, rnd.uniform(2.4, 4.4), 3, a), P['metal_l'], sw=1))
    d.add(circ(c, c, 28, '#1a0d0a', sw=2.4)); _orb(d, c, c, 24, 1.6)
    for a in range(0, 360, 45):
        T = _rot(c, c, a + 10); p_, q_ = T(25, 0), T(31, 0); d.emit.append(line(p_[0], p_[1], q_[0], q_[1], RG, 2.2, .8))
    damage(d, 63, [(16, 16, W - 32, W - 32)], holes=3)
    return tier_trim(d, 5)


def ku_hangar(st):
    """Mağara ağzı: sivri dişli karanlık oyuk, içerde kor kuyruklu kırık dronlar, altta lav dudağı."""
    W = 128; d = Doc(W, W); cx, cy, rx, ry = 62, 66, 51, 46
    rbase(d, st, 2, 2, W - 4, W - 4, sw=3, seed=103, deco=False)
    rnd = random.Random(1031)
    m = [(cx + math.cos(math.radians(i * 22.5)) * rx * rnd.uniform(.9, 1.04), cy + math.sin(math.radians(i * 22.5)) * ry * rnd.uniform(.9, 1.04)) for i in range(16)]
    d.add(poly(m, '#140f12', sw=2.6))
    for (x, y, a) in ((40, 54, -10), (76, 50, 12), (52, 84, 6), (86, 80, -14)):
        T = _rot(x, y, a)
        d.add(poly([T(-9, -6), T(11, 0), T(-9, 6), T(-4, 0)], _ML(d), sw=1.5)); tl = [T(-5, -2), T(-15, 0), T(-5, 2)]
        d.emit.append(poly(tl, P['flame'], sw=0, extra='opacity="0.9"')); q_ = T(-9, 0); _gl(d, q_[0], q_[1], 7, P['ember'], .55)
        q_ = T(5, 0); d.emit.append(circ(q_[0], q_[1], 1.3, P['weapon_l'], sw=0))
    def yt(x): return math.sqrt(max(0.0, 1 - ((x - cx) / rx) ** 2)) * ry
    for i, x in enumerate(range(22, 100, 11)):
        h = 11 + (i * 5) % 7; xm = x + 5.5
        d.add(poly([(x, cy - yt(xm) - 1), (xm + 1, cy - yt(xm) + h), (x + 11, cy - yt(xm) - 1)], _ML(d) if i % 2 else _M(d), sw=1.6))
        h = 9 + (i * 3) % 6
        d.add(poly([(x, cy + yt(xm) + 1), (xm - 1, cy + yt(xm) - h), (x + 11, cy + yt(xm) + 1)], _M(d) if i % 2 else _MD(d), sw=1.6))
    _pl(d, [(24, 98), (38, 108), (54, 112), (70, 113), (86, 108), (100, 98)], P['accent'], 2.4)
    _pl(d, [(108, 30), (116, 44), (112, 58), (120, 70)], P['accent'], 1.8)
    _gle(d, cx, 104, 40, 14, P['ember'], .5)
    for (x, y) in ((116, 16), (116, 110)): d.add(poly(_ngon(x, y, 5, 5, x), _ML(d), sw=1.3))
    damage(d, 103, [(12, 22, 84, 84)], holes=2)
    return tier_trim(d, 5)


def ku_silo(st):
    """Bazalt sütunları: altıgen sütun demeti, bazılarının tepesi açık ve içi kor."""
    W = 96; d = Doc(W, W); R = 11.0; tipc = P['ember']
    rbase(d, st, 2, 2, W - 4, W - 4, sw=2.8, seed=51, deco=False)
    for j in range(5):
        for i in range(4):
            x = 15 + j * R * 1.5; y = 14.5 + i * R * 1.732 + (j % 2) * R * .866; h = (i * 3 + j * 5) % 3
            d.add(poly(_ngon(x, y, R - .4, 6), (_MD, _M, _ML)[h](d), sw=1.8))
            if (i + 2 * j) % 5 == 0:
                d.add(poly(_ngon(x, y, R * .68, 6), '#120d10', sw=1.2)); core = _ngon(x, y, R * .42, 6)
                d.add(poly(core, tipc, sw=.8)); d.emit.append(poly(core, tipc, sw=0)); d.emit.append(circ(x, y, 1.8, '#ffffff', sw=0, extra='opacity="0.8"')); _gl(d, x, y, R * 1.3, tipc, .5)
            else:
                d.add(poly(_ngon(x - .6, y - .8, R * .62, 6), (P['metal'], P['metal_l'], P['metal_ll'])[h], sw=.9, extra='opacity="0.9"'))
    _pl(d, [(6, 60), (20, 66), (30, 60)], P['accent'], 1.5); _pl(d, [(60, 6), (66, 18), (78, 22)], P['accent'], 1.5)
    damage(d, 51, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


# ================================================================ SAYICILAR: küp ve ızgara
def _eye(d, x, y, q, red):
    d.add(rect(x - q - 1.5, y - q - 1.5, 2 * q + 3, 2 * q + 3, INK, sw=0)); _e(d, rect(x - q, y - q, 2 * q, 2 * q, red, sw=0)); _gl(d, x, y, q * 3, red, .65)
def _tally(d, x, y, n, h, col, vertical=False, gap=2.6):
    """Çetele: n çizgi, her beşincisi çapraz."""
    for q in range(n):
        o = q * gap + (q // 5) * gap * 1.2
        if q % 5 == 4:
            a_, b_ = (x + o - 4 * gap - 1, y + h * .8), (x + o - gap + 1, y + h * .2)
            if vertical: a_, b_ = (y + h * .8, x + o - 4 * gap - 1), (y + h * .2, x + o - gap + 1)
        else:
            a_, b_ = (x + o, y), (x + o, y + h)
            if vertical: a_, b_ = (y, x + o), (y + h, x + o)
        d.add(line(a_[0], a_[1], b_[0], b_[1], col, 1.3, cap='butt'))


def og_siege(st):
    """Teleskop: arkada göz küpü, ileri doğru küçülen iç içe kare kesitler, boydan boya kırmızı nişan çizgisi."""
    W, H = 128, 64; d = Doc(W, H); cy = 32; wh, bk, red = P['weapon'], P['panel'], P['accent']
    d.add(rect(3, 6, 38, 52, _M(d), sw=2.8)); d.add(rect(8, 11, 28, 42, bk, sw=1.2, stroke=P['metal_ll']))
    for (x, y) in ((10, 13), (29, 13), (10, 46), (29, 46)): d.add(rect(x, y, 5, 5, wh, sw=0))
    for i, (x, w, h) in enumerate(((40, 31, 44), (71, 26, 33), (97, 19, 22), (116, 9, 12))):
        fill, inv = (wh, bk) if i % 2 == 0 else (bk, wh)
        d.add(rect(x, cy - h / 2, w, h, fill, sw=2)); d.add(rect(x + 3, cy - h / 2 + 3, w - 6, h - 6, 'none', sw=1.1, stroke=inv))
        if w > 12: _tally(d, x + 6, cy - h / 2 + 6, min(5, int((w - 10) / 2.6)), 5, inv); _tally(d, x + 6, cy + h / 2 - 11, min(5, int((w - 10) / 2.6)), 5, inv)
    _e(d, line(42, cy, 124, cy, red, 1.6, cap='butt')); _eye(d, 22, cy, 5, red)
    _e(d, rect(123, cy - 3, 3.5, 6, red, sw=0)); _gl(d, 124, cy, 8, red, .7)
    damage(d, 41, [(6, 8, 60, H - 16)], holes=1)
    return tier_trim(d, 4)


def og_lance(st):
    """Kapılar: siyah bir çubuk üstünde sırayla dik ve çapraz kare çerçeveler, her kapıda kırmızı düğüm."""
    W, H = 192, 64; d = Doc(W, H); cy = 32; wh, bk, red = P['weapon'], P['panel'], P['accent']
    d.add(rect(30, cy - 3.5, 158, 7, bk, sw=1.6)); _e(d, line(34, cy, 186, cy, red, 1.3, cap='butt'))
    for i, x in enumerate((50, 74, 98, 122, 146, 168)):
        s = 26 - i * 3.2
        if i % 2 == 0:
            d.add(rect(x - 5, cy - s, 10, 2 * s, 'none', sw=6)); d.add(rect(x - 5, cy - s, 10, 2 * s, 'none', sw=3, stroke=wh))
            for sg in (-1, 1): _e(d, rect(x - 2, cy + sg * s - 2, 4, 4, red, sw=0))
        else:
            dm = _ngon(x, cy, s * .7, 4)
            d.add(poly(dm, 'none', sw=6)); d.add(poly(dm, 'none', sw=3, stroke=wh))
            for (px, py) in (dm[1], dm[3]): _e(d, rect(px - 2, py - 2, 4, 4, red, sw=0))
        _gl(d, x, cy, 7, red, .45)
    d.add(rect(3, 5, 25, 25, wh, sw=2.4)); d.add(rect(3, 34, 25, 25, bk, sw=2.4)); d.add(rect(9, 40, 13, 13, 'none', sw=1.1, stroke=wh))
    d.add(rect(9, 11, 13, 13, bk, sw=1)); _eye(d, 15.5, 17.5, 3, red); _e(d, rect(13, 44, 5, 5, wh, sw=0))
    d.add(rect(28, 20, 9, 24, _M(d), sw=1.8))
    _e(d, rect(185, cy - 5, 5, 10, red, sw=0)); d.add(rect(185, cy - 5, 5, 10, 'none', sw=1.2)); _hot(d, 188, cy, 11, red, .9)
    damage(d, 43, [(6, 8, 110, H - 16)], holes=2)
    return tier_trim(d, 5)


def og_turret_siege(st):
    """Kare kule: tam simetrik iki namlu çifti, damalı taban, ortada elmas içinde göz."""
    W = 128; d = Doc(W, W); wh, bk, red = P['weapon'], P['panel'], P['accent']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=91)
    d.add(rect(14, 22, 84, 84, bk, sw=2))
    for i in range(7):
        for j in range(7):
            if (i + j) % 2 == 0 and (i in (0, 6) or j in (0, 6)): d.add(rect(14 + i * 12, 22 + j * 12, 12, 12, wh, sw=0))
    d.add(rect(14, 22, 84, 84, 'none', sw=2))
    for y in (43, 53, 75, 85):
        d.add(rect(70, y - 3, 54, 6, wh, sw=1.6))
        for x in (88, 104): d.add(rect(x, y - 4.6, 6, 9.2, bk, sw=1))
        _e(d, rect(121, y - 2, 3, 4, red, sw=0)); _gl(d, 123, y, 5, red, .6)
    for y in (48, 80): d.add(rect(74, y - 9, 8, 18, _M(d), sw=1.5))
    d.add(rect(27, 35, 58, 58, wh, sw=2.4)); d.add(rect(34, 42, 44, 44, bk, sw=1.4)); d.add(poly(_ngon(56, 64, 19, 4), wh, sw=1.8)); d.add(poly(_ngon(56, 64, 12, 4), bk, sw=1))
    _eye(d, 56, 64, 4.6, red)
    _tally(d, 30, 96, 10, 6, wh)
    damage(d, 91, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 5)


def _og_cells(d, x0, y0, cols, rows, q, gap, fl, wh, bk):
    for i in range(cols):
        for j in range(rows):
            x, y = x0 + i * (q + gap), y0 + j * (q + gap); cx, cy = x + q / 2, y + q / 2
            if (i + j) % 2 == 0:
                d.add(rect(x, y, q, q, wh, sw=1.8)); d.add(rect(x + q * .14, y + q * .14, q * .72, q * .72, '#140f0d', sw=1))
                dm = _ngon(cx, cy, q * .3, 4); d.emit.append(poly(dm, fl, sw=0, extra='opacity="0.95"')); d.add(poly(dm, fl, sw=0)); _gl(d, cx, cy, q * .7, P['ember'], .6)
            else:
                d.add(rect(x, y, q, q, bk, sw=1.8)); d.add(rect(x + q * .3, y + q * .3, q * .4, q * .4, 'none', sw=1.1, stroke=wh))


def og_colossus(st):
    """Hücre dizisi: tek dev lüle yok, dama düzeninde on beş kare itki hücresi; arkada sayaç panosu ve göz."""
    W = 160; d = Doc(W, W); c = 80; wh, bk, red, fl = P['weapon'], P['panel'], P['accent'], P['flame']
    d.add(rect(98, 5, 58, 150, _M(d), sw=3.2)); d.add(rect(104, 11, 46, 138, bk, sw=1.2, stroke=P['metal_ll']))
    for j in range(5):
        yc = 7 + j * 29.6 + 13.5; d.add(line(94, yc, 112, yc, INK, 4.6, cap='butt')); d.add(line(94, yc, 112, yc, wh, 2.2, cap='butt'))
    d.add(line(112, 20, 112, 140, INK, 4.6)); d.add(line(112, 20, 112, 140, wh, 2.2))
    _og_cells(d, 5, 7, 3, 5, 27, 2.6, fl, wh, bk)
    d.add(rect(116, 62, 30, 36, wh, sw=2.2)); d.add(poly(_ngon(131, c, 13, 4), bk, sw=1.2)); _eye(d, 131, c, 4.4, red)
    for (y, n) in ((18, 15), (30, 10), (120, 15), (132, 5)): _tally(d, 118, y, min(n, 10), 7, wh)
    _e(d, rect(118, 140, 28, 3, red, sw=0))
    damage(d, 33, [(70, 12, 80, W - 24)], holes=3)
    return tier_trim(d, 5)


def og_thruster(st, n):
    W = n * C; d = Doc(W, W); c = W / 2; wh, bk, red, fl = P['weapon'], P['panel'], P['accent'], P['flame']
    bx = W * .66
    d.add(rect(bx, 3, W - bx - 3, W - 6, _M(d), sw=2.6)); d.add(rect(bx + 4, 7, W - bx - 11, W - 14, bk, sw=1, stroke=P['metal_ll']))
    rows = 3 if n == 2 else 4; q = (W - 6 - (rows - 1) * 2.0) / rows
    q = min(q, (bx - 4) / 2.0 - 1)
    y0 = (W - rows * q - (rows - 1) * 2.0) / 2
    _og_cells(d, 3, y0, 2, rows, q, 2.0, fl, wh, bk)
    _eye(d, bx + (W - bx - 3) / 2, c, 2.2 + n * .6, red)
    _tally(d, bx + 6, 11, 5 if n == 2 else 9, 5, wh); _tally(d, bx + 6, W - 16, 5 if n == 2 else 9, 5, wh)
    damage(d, 30 + n, [(W * .44, 10, W * .5, W - 20)], holes=n - 1)
    return tier_trim(d, 3 if n == 2 else 4)


def og_reactor_capital(st):
    """Matris: 3×3 küp, ortadaki kırmızı ve ışıyan; küpler arası dik açılı kırmızı yollar."""
    W = 128; d = Doc(W, W); c = 64; wh, bk, red = P['weapon'], P['panel'], P['accent']; RG, RC = P['reactor_glow'], P['reactor']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3, seed=61)
    d.add(rect(13, 13, 102, 102, bk, sw=2))
    for (a_, b_) in (((c, 18), (c, 110)), ((18, c), (110, c)), ((30, 30), (98, 30)), ((30, 98), (98, 98)), ((30, 30), (30, 98)), ((98, 30), (98, 98))):
        _e(d, line(a_[0], a_[1], b_[0], b_[1], RG, 2, .9, cap='butt'))
    for i in range(3):
        for j in range(3):
            x, y = 17 + i * 34, 17 + j * 34
            if i == 1 and j == 1: continue
            if (i + j) % 2 == 0:
                d.add(rect(x + 3, y + 3, 20, 20, wh, sw=2)); d.add(rect(x + 9, y + 9, 8, 8, bk, sw=0))
            else:
                d.add(rect(x + 1, y + 1, 24, 24, _M(d), sw=2)); d.add(rect(x + 7, y + 7, 12, 12, 'none', sw=1.2, stroke=wh)); _e(d, rect(x + 11, y + 11, 4, 4, RG, sw=0))
    d.add(poly(_ngon(c, c, 23, 4), wh, sw=2.4)); d.add(rect(c - 11, c - 11, 22, 22, RC, sw=2)); d.add(rect(c - 6, c - 6, 12, 12, RG, sw=1.2))
    d.emit.append(rect(c - 6, c - 6, 12, 12, '#ffffff', sw=0)); d.emit.append(rect(c - 11, c - 11, 22, 22, RG, sw=0, extra='opacity="0.6"')); _gl(d, c, c, 40, RG, .7)
    damage(d, 61, [(14, 14, W - 28, W - 28)], holes=2)
    return tier_trim(d, 4)


def og_reactor_core(st):
    """Sayaç: iç içe kare halkalar, dört kenarda çetele, dört abaküs teli, ortada elmas içinde kırmızı küp."""
    W = 160; d = Doc(W, W); c = 80; wh, bk, red = P['weapon'], P['panel'], P['accent']; RG, RC = P['reactor_glow'], P['reactor']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=3.2, seed=63)
    d.add(rect(13, 13, 134, 134, bk, sw=2.4))
    for y in (18, 134): _tally(d, 22, y, 30, 8, wh, gap=3.2)
    for x in (18, 134): _tally(d, 22, x, 30, 8, wh, vertical=True, gap=3.2)
    d.add(rect(32, 32, 96, 96, 'none', sw=8)); d.add(rect(32, 32, 96, 96, 'none', sw=4.6, stroke=wh))
    for k, (pos, beads) in enumerate(((44, (0, 1, 2, 6, 7)), (116, (0, 4, 5, 6, 7)))):
        d.add(line(40, pos, 120, pos, wh, 1.4, cap='butt')); d.add(line(pos, 40, pos, 120, wh, 1.4, cap='butt'))
        for q, b in enumerate(beads):
            col = red if q == 2 else wh
            for (x, y) in ((44 + b * 9.6, pos), (pos, 44 + (7 - b) * 9.6)):
                d.add(rect(x - 3.6, y - 3.6, 7.2, 7.2, col, sw=1.1))
                if col == red: d.emit.append(rect(x - 3, y - 3, 6, 6, red, sw=0))
    d.add(poly(_ngon(c, c, 36, 4), wh, sw=2.6)); d.add(poly(_ngon(c, c, 27, 4), bk, sw=1.4))
    d.add(rect(c - 13, c - 13, 26, 26, RC, sw=2.2)); d.add(rect(c - 7, c - 7, 14, 14, RG, sw=1.2))
    d.emit.append(rect(c - 7, c - 7, 14, 14, '#ffffff', sw=0)); d.emit.append(rect(c - 13, c - 13, 26, 26, RG, sw=0, extra='opacity="0.6"')); _gl(d, c, c, 52, RG, .7)
    for a in (0, 90, 180, 270): T = _rot(c, c, a); p_, q_ = T(36, 0), T(46, 0); _e(d, line(p_[0], p_[1], q_[0], q_[1], RG, 2.4, cap='butt'))
    damage(d, 63, [(16, 16, W - 32, W - 32)], holes=3)
    return tier_trim(d, 5)


def og_hangar(st):
    """Depo matrisi: açık ağız yok; dokuz kapalı hücre, her birinde bir elmas dron, yanda sayım şeridi."""
    W = 128; d = Doc(W, W); wh, bk, red = P['weapon'], P['panel'], P['accent']
    rbase(d, st, 2, 2, W - 4, W - 4, sw=3, seed=103, deco=False)
    d.add(rect(7, 7, 98, 114, bk, sw=2.2))
    for i in range(3):
        for j in range(3):
            x, y = 11 + i * 31.4, 11 + j * 36.6; cx, cy = x + 14, y + 16.5
            d.add(rect(x, y, 28, 33, '#1d1a19', sw=1.2)); d.add(rect(x, y, 28, 33, 'none', sw=1.5, stroke=wh))
            if (i, j) == (2, 1):
                _e(d, line(x + 3, cy, x + 25, cy, red, 1.6, cap='butt')); _gl(d, cx, cy, 12, red, .4); continue
            d.add(poly(_ngon(cx, cy, 10, 4), _ML(d), sw=1.6)); d.add(poly(_ngon(cx, cy, 4.4, 4), wh, sw=.8))
            _e(d, rect(cx - 1.5, cy - 1.5, 3, 3, red, sw=0)); d.add(line(x + 4, y + 29, x + 24, y + 29, wh, 1.2, .6, cap='butt'))
    d.add(rect(109, 7, 14, 114, _M(d), sw=2))
    for q in range(9):
        y = 12 + q * 12; col = red if q == 5 else wh
        d.add(rect(112, y, 8, 8, bk, sw=1));
        if q != 5 or True: _e(d, rect(113.5, y + 1.5, 5, 5, col, sw=0))
    damage(d, 103, [(12, 22, 84, 84)], holes=2)
    return tier_trim(d, 5)


def og_silo(st):
    """4×4 hücre ızgarası: dama düzeninde açık ve kapalı kuyular."""
    W = 96; d = Doc(W, W); wh, bk, red = P['weapon'], P['panel'], P['accent']
    rbase(d, st, 3, 3, W - 6, W - 6, sw=2.8, seed=51)
    d.add(rect(9, 9, 78, 78, bk, sw=2))
    for i in range(4):
        for j in range(4):
            x, y = 11.5 + i * 18.6, 11.5 + j * 18.6; q = 17
            if (i + j) % 2 == 0:
                d.add(rect(x, y, q, q, '#120f0e', sw=1.4, stroke=wh)); d.add(rect(x + 4, y + 4, q - 8, q - 8, P['metal_l'], sw=1))
                _e(d, rect(x + 6, y + 6, q - 12, q - 12, red, sw=0)); _gl(d, x + q / 2, y + q / 2, q * .7, red, .45)
            else:
                d.add(rect(x, y, q, q, wh, sw=1.4)); d.add(line(x + 2, y + q / 2, x + q - 2, y + q / 2, bk, 1.4, cap='butt')); d.add(rect(x + q / 2 - 2, y + 2, 4, 3, bk, sw=0))
    damage(d, 51, [(10, 10, W - 20, W - 20)], holes=2)
    return tier_trim(d, 4)


# ================================================================ kayıt: ırk → kompozisyon, yoksa v0.58 (Kehribar)
BIG = {
    'siege_cannon': dict(mavi=mv_siege, korsan=ks_siege, orun=or_siege, kul=ku_siege, orgu=og_siege),
    'spinal_lance': dict(mavi=mv_lance, korsan=ks_lance, orun=or_lance, kul=ku_lance, orgu=og_lance),
    'turret_siege': dict(mavi=mv_turret_siege, korsan=ks_turret_siege, orun=or_turret_siege, kul=ku_turret_siege, orgu=og_turret_siege),
    'engine_colossus': dict(mavi=mv_colossus, korsan=ks_colossus, orun=or_colossus, kul=ku_colossus, orgu=og_colossus),
    'thruster_large': dict(mavi=lambda st: mv_thruster(st, 2), korsan=lambda st: ks_thruster(st, 2), orun=lambda st: or_thruster(st, 2), kul=lambda st: ku_thruster(st, 2), orgu=lambda st: og_thruster(st, 2)),
    'thruster_capital': dict(mavi=lambda st: mv_thruster(st, 3), korsan=lambda st: ks_thruster(st, 3), orun=lambda st: or_thruster(st, 3), kul=lambda st: ku_thruster(st, 3), orgu=lambda st: og_thruster(st, 3)),
    'reactor_capital': dict(mavi=mv_reactor_capital, korsan=ks_reactor_capital, orun=or_reactor_capital, kul=ku_reactor_capital, orgu=og_reactor_capital),
    'reactor_core': dict(mavi=mv_reactor_core, korsan=ks_reactor_core, orun=or_reactor_core, kul=ku_reactor_core, orgu=og_reactor_core),
    'hangar_capital': dict(mavi=mv_hangar, korsan=ks_hangar, orun=or_hangar, kul=ku_hangar, orgu=og_hangar),
    'missile_silo': dict(mavi=mv_silo, korsan=ks_silo, orun=or_silo, kul=ku_silo, orgu=og_silo),
}

def _pick(name, table, base):
    return lambda st: table.get(st.key, base)(st)

for _n, _t in BIG.items():
    PARTS[_n] = _pick(_n, _t, PARTS[_n])
