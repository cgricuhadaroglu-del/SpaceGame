# -*- coding: utf-8 -*-
"""v0.61 silah ve motor aileleri: gatling, keskin nişancı, saçma, darbe lazeri, kalkan bozucu, ısıl mızrak,
plazma püskürtücü, roket salvosu, gatling tareti; darbe / nükleer / iyon dizisi / füzyon meşalesi / çekim motoru.

raceparts.py bu dosyayı sonunda yükler. Her parça ırkın yapı taşlarından (rbase, rnozzle, rbarrel, rhead) kurulur,
üstüne ailenin İMZASI gelir (namlu demeti, dürbün, huni ağız, kondansatör halkaları, çatal, soğutma kanadı, tank, tüp ızgarası;
sürgü kapak, reaktör kabı, dörtlü ızgara, bobin mızrağı, halka yayıcı). Silahlar +x'e bakar, motorun ağzı solda.
"""
import sys, math
_G = sys.modules['__main__'] if hasattr(sys.modules.get('__main__'), 'PARTS') else __import__('gen')
globals().update({k_: v_ for k_, v_ in vars(_G).items() if not k_.startswith('__')})
import raceparts as _rp
globals().update({k_: v_ for k_, v_ in vars(_rp).items() if not k_.startswith('__')})


def _em(d, s): d.add(s); d.emit.append(s)

def _gun_base(d, st, w=24, seed=1):
    rbase(d, st, 2, 3, w, C - 6, sw=2.2, seed=seed, deco=False)


# ================================================================ SİLAHLAR
def gatling(st):
    """Üç ince namlu demeti, ağızda bilezik, kuyrukta tambur."""
    d = Doc(2 * C, C); _gun_base(d, st, 22, 611)
    for y in (9.5, 16, 22.5):
        rbarrel(d, st, 20, y, 40, 3.6, .6)
    for x in (34, 52):
        d.add(rect(x, 5.5, 4, 21, P['metal_d'], rx=1, sw=1.5))
    d.add(circ(13, 16, 8.5, _MD(d), sw=2))
    for a in range(0, 360, 60):
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        d.add(circ(13 + ca * 5, 16 + sa * 5, 1.5, '#15120f', sw=0))
    d.add(circ(13, 16, 1.8, P['weapon_l'], sw=.8)); d.emit.append(circ(13, 16, 1.4, P['weapon_l'], sw=0))
    damage(d, 611, [(4, 5, 54, 22)], holes=1)
    return d


def sniper(st):
    """3×1: çok uzun tek namlu, üstünde dürbün, ağızda fren, iki destek bileziği."""
    W = 3 * C; d = Doc(W, C); _gun_base(d, st, 24, 613)
    rbarrel(d, st, 22, 18, W - 26, 5.2, .8)
    for x in (48, 70):
        d.add(rect(x, 13, 3.5, 10, P['metal_d'], rx=1, sw=1.3))
    d.add(rect(W - 9, 12.5, 7, 11, P['metal_d'], sw=1.6))
    for x in (W - 7.5, W - 4.5): d.add(line(x, 14, x, 22, INK, 1))
    # dürbün
    d.add(rect(12, 5, 26, 6.5, _ML(d), rx=3, sw=1.6))
    d.add(rect(8, 4, 6, 8.5, P['metal_d'], rx=2, sw=1.4))
    _em(d, circ(38, 8.2, 2.2, P['weapon_l'], sw=1)); d.emit.append(circ(38, 8.2, 5, d.glow(P['weapon_l'], .6), sw=0))
    d.add(line(20, 11.5, 20, 15, INK, 1.6)); d.add(line(32, 11.5, 32, 15, INK, 1.6))
    damage(d, 613, [(4, 5, W - 10, 22)], holes=1)
    return d


def scatter(st):
    """Kısa kalın namlu, huni gibi açılan ağız, ağızda saçma delikleri."""
    d = Doc(2 * C, C); _gun_base(d, st, 24, 615)
    rbarrel(d, st, 22, 16, 22, 11, .9)
    bell = [(40, 8.5), (60, 3), (62, 5), (62, 27), (60, 29), (40, 23.5)]
    d.add(poly(bell, _M(d), sw=2.2))
    d.add(poly([(56, 5.5), (61, 4.5), (61, 27.5), (56, 26.5)], '#15120f', sw=1))
    for y in (9, 13.5, 18.5, 23):
        d.add(circ(58.6, y, 1.3, P['metal_l'], sw=0))
    d.add(rect(41, 6.5, 3.5, 19, P['weapon'], sw=1.3))
    d.add(rect(8, 11, 10, 10, _WP(d), rx=1.5, sw=1.5))
    damage(d, 615, [(4, 5, 54, 22)], holes=1)
    return d


def pulse_laser(st):
    """Orta namlu, üstünde üç kondansatör halkası (sırayla dolan ışıklar)."""
    d = Doc(2 * C, C); _gun_base(d, st, 22, 617)
    rbarrel(d, st, 20, 16, 40, 6, .8)
    for i, x in enumerate((28, 38, 48)):
        d.add(_ell(x, 16, 3.2, 10.5 - i * 1.2, P['metal_d'], 1.6))
        d.add(_ell(x, 16, 1.4, 8 - i * 1.2, P['weapon_l'], 0)); d.emit.append(_ell(x, 16, 1.2, 7.4 - i * 1.2, P['weapon_l'], 0, extra='opacity="0.9"'))
    d.add(rect(6, 10, 12, 12, _WP(d), rx=2, sw=1.5))
    _em(d, rect(8.5, 14.5, 7, 3, P['weapon_l'], sw=0))
    d.emit.append(circ(60, 16, 4.5, d.glow(P['weapon_l'], .7), sw=0))
    damage(d, 617, [(4, 5, 54, 22)], holes=1)
    return d


def disruptor(st):
    """Çatal: iki uzun diş, aralarında asılı ışıyan halka."""
    d = Doc(2 * C, C); _gun_base(d, st, 24, 619)
    for sg in (-1, 1):
        y = 16 + sg * 9
        d.add(poly([(20, y - 2.6), (58, y - 1.6 * sg - 1.2), (62, y - 3.4 * sg), (58, y - 1.6 * sg + 1.6), (20, y + 2.6)], _ML(d), sw=1.8))
        d.add(rect(30, y - 3.4, 4, 6.8, P['metal_d'], sw=1.2)); d.add(rect(44, y - 3.2, 4, 6.4, P['metal_d'], sw=1.2))
    ring = circ(46, 16, 5.2, 'none', sw=2.4, stroke=P['weapon_l'])
    d.add(circ(46, 16, 5.2, 'none', sw=4)); _em(d, ring)
    d.emit.append(circ(46, 16, 9, d.glow(P['weapon_l'], .7), sw=0))
    _em(d, line(24, 16, 38, 16, P['weapon_l'], 1.6, .9))
    d.add(circ(14, 16, 6.5, _WP(d), sw=1.8)); _em(d, circ(14, 16, 2.4, P['weapon_l'], sw=0))
    damage(d, 619, [(4, 5, 54, 22)], holes=1)
    return d


def thermal_lance(st):
    """Kalın kısa namlu, soğutma kanatları, akkor ağız."""
    d = Doc(2 * C, C); _gun_base(d, st, 22, 621)
    rbarrel(d, st, 20, 16, 36, 9, .9)
    for x in (26, 31, 36, 41, 46):
        d.add(rect(x, 4.5, 2.4, 23, P['metal_d'], sw=1.1))
        d.emit.append(line(x + 1.2, 12, x + 1.2, 20, P['weapon_l'], 1, .55))
    tip = [(53, 9), (62, 12), (62, 20), (53, 23)]
    d.add(poly(tip, P['weapon'], sw=1.8)); d.emit.append(poly([(56, 12), (61.5, 13.5), (61.5, 18.5), (56, 20)], P['weapon_l'], sw=0, extra='opacity="0.95"'))
    d.emit.append(circ(60, 16, 7, d.glow(P['weapon_l'], .8), sw=0))
    d.add(rect(6, 9, 11, 14, _WP(d), rx=2, sw=1.5))
    damage(d, 621, [(4, 5, 54, 22)], holes=1)
    return d


def plasma_thrower(st):
    """Yakıt tankı, kısa konik lüle, ağızda pilot alevi."""
    d = Doc(2 * C, C); _gun_base(d, st, 20, 623)
    d.add(_ell(24, 16, 16, 10.5, _M(d), 2.2))
    d.add(_ell(24, 16, 9, 5.5, _WP(d), 1.5)); d.emit.append(_ell(24, 16, 6, 3.2, P['weapon_l'], 0, extra='opacity="0.75"'))
    for x in (13, 35): d.add(line(x, 7.5, x, 24.5, INK, 1.4, .8))
    d.add(rect(38, 12.5, 12, 7, _ML(d), sw=1.7))
    cone = [(48, 11), (61, 6.5), (62, 9), (62, 23), (61, 25.5), (48, 21)]
    d.add(poly(cone, P['metal_d'], sw=2))
    d.add(poly([(57, 9), (61.5, 8), (61.5, 24), (57, 23)], '#120f14', sw=.8))
    d.emit.append(poly([(58, 11), (61.5, 10), (61.5, 22), (58, 21)], P['weapon_l'], sw=0, extra='opacity="0.9"'))
    d.emit.append(circ(60, 16, 7, d.glow(P['weapon_l'], .7), sw=0))
    d.add(path('M30,6 C38,2 46,4 50,12', 'none', sw=1.6))
    damage(d, 623, [(4, 5, 54, 22)], holes=1)
    return d


def rocket_salvo(st):
    """Altı tüplük kovan: iki sıra üç tüp, kırmızı başlıklar, arkada kumanda kutusu."""
    d = Doc(2 * C, C); rbase(d, st, 2, 2, 60, C - 4, sw=2.3, seed=625, deco=False)
    tipc = '#c8402a'
    for i, y in enumerate((7.5, 16, 24.5)):
        for j, (x0, x1) in enumerate(((16, 36), (39, 59))):
            d.add(rect(x0, y - 3.3, x1 - x0, 6.6, _ML(d) if (i + j) % 2 else _M(d), rx=1.2, sw=1.4))
            d.add(poly([(x1 - 4, y - 3.3), (x1 + 2.5, y), (x1 - 4, y + 3.3)], tipc, sw=1.2))
            d.add(line(x0 + 3, y - 1.4, x1 - 7, y - 1.4, P['metal_ll'], .9, .6))
    d.add(rect(5, 8, 9, 16, P['metal_d'], rx=1.5, sw=1.6))
    for y in (12, 16, 20): _em(d, circ(9.5, y, 1.1, P['weapon_l'], sw=0))
    damage(d, 625, [(6, 5, 52, 22)], holes=1)
    return d


def turret_gatling(st):
    """2×2 taret: yatak halkası, üç ince namlu demeti, ırkın kafası."""
    W = 2 * C; d = Doc(W, W); c = W / 2
    rbase(d, st, 4, 4, W - 8, W - 8, sw=2.6, seed=627, deco=True)
    rr = W * .345
    d.add(circ(c, c, rr, P['metal_d'], sw=2.2))
    for a in range(0, 360, 30):
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        d.add(line(c + ca * rr * .86, c + sa * rr * .86, c + ca * rr, c + sa * rr, INK, 1.3, .8))
    for y in (-6.5, 0, 6.5):
        rbarrel(d, st, c + 6, c + y, W - 3 - (c + 6), 3.8, .7)
    d.add(rect(c + 14, c - 11, 4, 22, P['metal_d'], rx=1, sw=1.5)); d.add(rect(W - 9, c - 10, 3.5, 20, P['metal_d'], rx=1, sw=1.4))
    rhead(d, st, c, c, W * .25, 1)
    damage(d, 627, [(W * .12, W * .12, W * .76, W * .76)], holes=1)
    return d


# ================================================================ MOTORLAR
def _engine(st, wc, hc, sig, ramp, glow, tier, seed, nozzles=1, nh=1.0, bx_=.42):
    W, H = wc * C, hc * C; d = Doc(W, H); s = min(1.3, max(.7, min(W, H) / 64.0)); bx = W * bx_
    if sig != 'grav':
        rbase(d, st, bx - 2, 3, W - bx, H - 6, sw=2.5 * s, seed=seed, deco=True)
        bh = H / nozzles
        for b in range(nozzles):
            hh = bh * nh; y0 = b * bh + (bh - hh) / 2; m = hh * .07
            rnozzle(d, st, 1.5, y0 + m, bx + 1, hh - 2 * m, glow=glow, s=s, ion=(sig == 'array'))
    cx = bx + (W - bx) * .5; cy = H / 2
    if sig == 'pulse':
        # sürgü kapaklar (lüle boğazında dikey çıtalar) + üstte ve altta yanma kabı
        for q in range(4):
            x = bx * (.5 + .13 * q)
            d.add(rect(x, H * .2, 2.6 * s, H * .6, P['metal_d'], sw=1.1 * s))
        for yy in (H * .2, H * .8):
            d.add(circ(cx, yy, H * .12, d.cel(ramp[0], ramp[2], ramp[1]), sw=1.8 * s))
            d.emit.append(circ(cx, yy, H * .045, glow, sw=0, extra='opacity="0.9"'))
        d.add(rect(cx - H * .05, H * .3, H * .1, H * .4, P['metal_d'], sw=1.3 * s))
        d.add(line(bx + 2, cy, cx - H * .05, cy, INK, 3 * s)); d.add(line(bx + 2, cy, cx - H * .05, cy, ramp[0], 1.4 * s, cap='butt'))
    elif sig == 'nuclear':
        # reaktör kabı: halkalı silindir, üstünde ışıyan üç dilim; iki yanında soğutma kanatları
        r = W * .2
        for q in range(5):
            y = H * (.14 + .18 * q)
            for sg in (-1, 1):
                x0 = cx + sg * (W - bx) * .28
                d.add(line(x0, y, x0 + sg * (W - bx) * .16, y, INK, 3 * s)); d.add(line(x0, y, x0 + sg * (W - bx) * .16, y, ramp[2], 1.3 * s, cap='butt'))
        d.add(circ(cx, cy, r + 3.5, P['metal_d'], sw=2.2 * s)); d.add(circ(cx, cy, r, d.cel(ramp[0], ramp[2], ramp[1]), sw=1.6 * s))
        for a in (90, 210, 330):
            pts_ = [(cx, cy)] + [(cx + math.cos(math.radians(a + t)) * r * .82, cy + math.sin(math.radians(a + t)) * r * .82) for t in (-28, -14, 0, 14, 28)]
            d.add(poly(pts_, '#15120f', sw=.8)); d.emit.append(poly(pts_, glow, sw=0, extra='opacity="0.85"'))
        d.add(circ(cx, cy, r * .22, P['metal_d'], sw=1.2)); d.emit.append(circ(cx, cy, r * 1.5, d.glow(glow, .5), sw=0))
        for yy in (H * .12, H * .88):
            d.add(rect(bx + 3, yy - 3, W - bx - 10, 6, ramp[1], rx=2, sw=1.4 * s))
    elif sig == 'array':
        # ortak besleme rayı + her lüleye giden hat
        d.add(rect(cx - 3, H * .1, 6, H * .8, ramp[0], rx=2, sw=1.5 * s))
        for b in range(nozzles):
            y = (b + .5) * H / nozzles
            d.add(line(bx + 1, y, cx - 3, y, INK, 2.6 * s)); d.add(line(bx + 1, y, cx - 3, y, ramp[2], 1.1 * s, cap='butt'))
            d.emit.append(circ(cx, y, 1.6 * s, glow, sw=0)); d.emit.append(circ(cx, y, 4 * s, d.glow(glow, .6), sw=0))
    elif sig == 'torch':
        # bobin mızrağı: dar lüleyi saran beş bobin + iki destek kolu
        for q in range(5):
            x = bx * (.2 + .17 * q); hh = H * (.2 + .012 * q)
            d.add(line(x, cy - hh, x, cy + hh, INK, 4.6 * s)); d.add(line(x, cy - hh + 1, x, cy + hh - 1, ramp[0], 2.6 * s, cap='butt'))
            d.emit.append(line(x, cy - hh * .6, x, cy + hh * .6, glow, 1.1 * s, .8))
        for sg in (-1, 1):
            d.add(poly([(bx + 2, cy + sg * H * .4), (bx * .35, cy + sg * H * .26), (bx * .35, cy + sg * H * .2), (bx + 2, cy + sg * H * .28)], P['metal_d'], sw=1.4 * s))
        d.add(circ(cx, cy, H * .13, d.radial('#ffffff', ramp[2], ramp[0]), sw=1.6 * s)); d.emit.append(circ(cx, cy, H * .11, glow, sw=0, extra='opacity="0.9"'))
        d.emit.append(circ(cx, cy, H * .28, d.glow(glow, .7), sw=0))
    elif sig == 'grav':
        # lüle yok: tam taban, iç içe halkalar, ortada koyu çekirdek, sola açık yay (itme yönü)
        rbase(d, st, 3, 3, W - 6, H - 6, sw=2.6 * s, seed=seed, deco=False)
        gx, gy = W * .5, H * .5
        for i, r in enumerate((H * .37, H * .27, H * .17)):
            d.add(circ(gx, gy, r, 'none', sw=5.2 * s - i)); d.add(circ(gx, gy, r, 'none', sw=2.6 * s - i * .5, stroke=ramp[i % 3]))
            d.emit.append(circ(gx, gy, r, 'none', sw=1.2 * s, stroke=glow, extra=f'opacity="{.5 + .2 * i}"'))
        d.add(circ(gx, gy, H * .09, '#0d0a14', sw=1.5)); d.emit.append(circ(gx, gy, H * .2, d.glow(glow, .8), sw=0))
        for a in (45, 135, 225, 315):
            ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
            d.add(rect(gx + ca * H * .46 - 3.5, gy + sa * H * .46 - 3.5, 7, 7, P['metal_d'], rx=1.5, sw=1.4))
        d.add(path(f'M{f(W * .2)},{f(H * .2)} A{f(H * .44)},{f(H * .44)} 0 0 0 {f(W * .2)},{f(H * .8)}', 'none', sw=1.6 * s, stroke=glow))
        d.emit.append(path(f'M{f(W * .2)},{f(H * .2)} A{f(H * .44)},{f(H * .44)} 0 0 0 {f(W * .2)},{f(H * .8)}', 'none', sw=1.3 * s, stroke=glow))
    damage(d, seed, [(bx if sig != 'grav' else 6, 5, W - (bx if sig != 'grav' else 6) - 4, H - 10)], holes=1)
    return tier_trim(d, tier)


PARTS.update({
    'gatling': variant(gatling, 2), 'gatling_t4': variant(gatling, 4, R_GOLD),
    'turret_gatling': variant(turret_gatling, 3),
    'sniper_cannon': variant(sniper, 2), 'sniper_t4': variant(sniper, 4, R_CYAN),
    'scatter_cannon': scatter, 'scatter_t3': variant(scatter, 3, R_ORANGE),
    'pulse_laser': variant(pulse_laser, 2, R_TEAL), 'pulse_laser_t4': variant(pulse_laser, 4, R_CYAN),
    'disruptor': variant(disruptor, 2, R_VIOLET),
    'thermal_lance': variant(thermal_lance, 3, R_ORANGE),
    'plasma_thrower': variant(plasma_thrower, 3, R_BLUE),
    'rocket_salvo': variant(rocket_salvo, 2),
    'engine_pulse': lambda st: _engine(st, 2, 2, 'pulse', R_ORANGE, '#ffb04a', 2, 631),
    'engine_nuclear': lambda st: _engine(st, 2, 3, 'nuclear', R_GREEN, '#ffd8ec', 3, 633, nh=.62, bx_=.4),
    'engine_ion_array': lambda st: _engine(st, 2, 2, 'array', R_BLUE, '#7fd0ff', 3, 635, nozzles=4),
    'engine_torch': lambda st: _engine(st, 2, 2, 'torch', R_CYAN, '#c8f8ff', 4, 637, nh=.46, bx_=.56),
    'engine_grav': lambda st: _engine(st, 2, 2, 'grav', R_VIOLET, '#b89aff', 5, 639),
})
