# -*- coding: utf-8 -*-
"""v0.68: ortak kalan son parçaların ırk başına kendi çizimi.

raceown.py bu dosyayı sonunda yükler; buradaki kayıtlar öncekilerin üstüne yazar.
  1. bölüm  ikincil motorlar (engine2 ailesi) Mavi, Korsan, Orun, Kül, Sayıcılar: ırk başına ayrı gövde, tür başına ayrı lüle ve makine
  2. bölüm  nokta savunma + torpido (beş ırk), uçaksavar (altı ırk)
  3. bölüm  v0.61 silah aileleri (altı ırk)
  4. bölüm  v0.61 motor aileleri (altı ırk)
  5. bölüm  koridor, pelerinler, canlı gövde, süzülme motoru (altı ırk)
Yapı taşı (rbase/rnozzle/rbarrel) KULLANILMAZ: her çizim ırkın malzeme diliyle elle kurulur.
Kehribar pahlı çelik + uyarı şeridi + perçin; Mavi beyaz seramik + cam + ince halka; Korsan yamalı sac + boru + kaynak;
Orun kabuk + kristal + damar; Kül bazalt + kor çatlağı + diken; Sayıcılar siyah kutu + beyaz blok + kırmızı kare.
Silahlar +x'e bakar, motorun ağzı solda. Geri tepen silahların namlu bandı CUTS tablosunda (belge birimi);
`python3 tools/artgen/racekin.py --cuts` ShipView.GunCuts.cs satırlarını basar.
"""
import sys, math, random
_G = sys.modules['__main__'] if hasattr(sys.modules.get('__main__'), 'PARTS') else __import__('gen')
globals().update({k_: v_ for k_, v_ in vars(_G).items() if not k_.startswith('__')})
import raceparts as _rp
globals().update({k_: v_ for k_, v_ in vars(_rp).items() if not k_.startswith('__')})
_ro = sys.modules.get('raceown')
globals().update({k_: v_ for k_, v_ in vars(_ro).items() if not k_.startswith('__')})

DARK = '#10141a'
def Pd(fmt, *v): return fmt.format(*[f(float(x)) for x in v])
def Hal(d, cx, cy, rx, ry, col, a=.7): d.emit.append(f'<ellipse cx="{f(float(cx))}" cy="{f(float(cy))}" rx="{f(float(rx))}" ry="{f(float(ry))}" fill="{d.glow(col, round(a * .6, 3))}"/>')
def Mouth(d, p, col, op=.92, sw=1.1): G(d, p, '#140f0d', sw); d.emit.append(poly(p, col, sw=0, extra=f'opacity="{op}"'))
def EM(d, cx, cy, rx, ry, col, op=.92): E(d, cx, cy, rx, ry, DARK, 1.1); d.emit.append(_ell(cx, cy, rx * .86, ry * .92, col, 0, extra=f'opacity="{op}"'))
def LR(d, x, y, w, h, col, op=.95, rx=0): d.add(rect(x, y, w, h, col, rx=rx, sw=0)); d.emit.append(rect(x, y, w, h, col, rx=rx, sw=0, extra=f'opacity="{op}"'))
def LL(d, x1, y1, x2, y2, col, w=1.2, op=.9): s_ = line(x1, y1, x2, y2, col, w, op); d.add(s_); d.emit.append(s_)
def LP(d, p, col, op=.9, sw=1.0): d.add(poly(p, col, sw=sw)); d.emit.append(poly(p, col, sw=0, extra=f'opacity="{op}"'))
def LO(d, x, y, r, col, op=.9): d.add(circ(x, y, r, col, sw=0)); d.emit.append(circ(x, y, r, col, sw=0, extra=f'opacity="{op}"'))
def CoilRing(d, x, cy, rx, ry, ramp, s):
    Ering(d, x, cy, rx, ry, ramp[0], .8 + s * .8); d.emit.append(_ell(x, cy, rx, ry, 'none', 0, extra=f'stroke="{ramp[2]}" stroke-width="{f(.4 * s + .3)}" opacity="0.6"'))
def Bolt(d, pts_, r=.8): rivets(d, pts_, r=r)
def _orc(d): return d.cel('#3fae98', '#b8fff0', '#2a7d6d')          # Orun kristali
def _KL(d): return d.cel(P['metal_ll'], _tone(P['metal_ll'], 1.3), P['metal_l'])            # Kül: açık obsidyen (koyu zeminde okunur)
def _wh(d): return d.cel(P['weapon'], P['weapon_l'], P['weapon_d'])


# ================================================================ 1. İKİNCİL MOTORLAR
# Her ırk işlevi: gövde (sağda) + lüle başına tür biçimi (solda) + gövdede tür makinesi. sig = gövde makinesi, kind = lüle.
# v0.70: tür başına gövde biçimi. Eskiden on altı ikincil motor ırk içinde tek gövde levhasını paylaşıyordu; artık lüle türü
# gövdenin siluetini de belirler (ırk malzemesi aynı kalır: bloklar Hs ile çizilir). 0 = ırkın düz gövdesi (çan lüle, küçük motor).
_E2VAR = {'ion': 1, 'petal': 2, 'ring': 2, 'coil': 3, 'sphere': 4}
def _e2var(d, st, W, H, bx, sig, s):
    bw = W - bx; mn = min(bw, H); v = _E2VAR.get(sig, 0)
    if v == 0 or mn < 30: return False
    x, w, sw, sd = bx - 2.0, bw - 1.0, 1.7 + s, int(W * 3 + H)
    if v == 1:      # ikiz kapsül + omurga
        Hs(d, st, x + w * .14, H * .22, w * .64, H * .56, sd, sw - .4)
        Hs(d, st, x, 3, w, H * .40 - 3, sd + 1, sw); Hs(d, st, x, H * .60, w, H * .40 - 3, sd + 2, sw)
        R(d, x + w * .3, H * .40 - 1, w * .34, H * .20 + 2, P['metal_d'], sw=1)
    elif v == 2:    # basamaklı: geniş ön blok, dar arka kuyruk, yan kulaklar
        Hs(d, st, x + w * .46, H * .22, w * .54, H * .56, sd, sw)
        for y in (3.0, H - 3 - H * .13): Hs(d, st, x + w * .5, y, w * .34, H * .13, sd + 3, sw - .6)
        Hs(d, st, x, 3, w * .66, H - 6, sd + 1, sw)
    elif v == 3:    # kafes: çekirdek blok + üst/alt ray + dikmeler
        rh = max(4.0, H * .1)
        for i in range(3):
            xx = x + w * (.14 + .3 * i)
            R(d, xx, 3 + rh - 1, max(2.4, w * .06), H - 6 - 2 * rh + 2, P['metal_d'], sw=1)
        Hs(d, st, x, 3, w, rh, sd, sw - .5); Hs(d, st, x, H - 3 - rh, w, rh, sd + 1, sw - .5)
        Hs(d, st, x + w * .07, H * .19, w * .84, H * .62, sd + 2, sw)
    else:           # hazne: dört köşe kulağı + büyük çekirdek
        q = mn * .26
        for (xx, yy) in ((x, 3), (x + w - q, 3), (x, H - 3 - q), (x + w - q, H - 3 - q)): Hs(d, st, xx, yy, q, q, sd + 5, sw - .5)
        Hs(d, st, x + w * .07, H * .09, w * .86, H * .82, sd, sw)
    return True

def _e2_mavi(d, st, W, H, bx, bells, kind, sig, ramp, glow, s):
    bw = W - bx; bh = H / float(bells); tone = _cl(d, ramp[0]); mn = min(bw, H); ink = 1.2 + s; x0, x1 = 2.0, bx + 1.0; w = x1 - x0
    if not _e2var(d, st, W, H, bx, sig, s):
        R(d, bx - 1, 3, bw - 1.5, H - 6, _WH(d), rx=mn * .32, sw=ink + .4)
        A(d, Pd('M{},{} Q{},{} {},{}', bx + bw * .14, H * .84, bx + bw * .5, H * .97, bx + bw * .84, H * .84), sw=.8 + s, stroke=st.p1)
    for b in range(bells):
        cy = b * bh + bh / 2.0
        def tear(xl, hm, ht, fill):
            A(d, Pd('M{},{} C{},{} {},{} {},{} C{},{} {},{} {},{} Z', x1 + 1, cy - ht, x1 - w * .4, cy - hm * 1.2, xl + w * .12, cy - hm, xl, cy, xl + w * .12, cy + hm, x1 - w * .4, cy + hm * 1.2, x1 + 1, cy + ht), fill, ink)
        if kind == 'ion':       # mercek: seramik çanakta iç içe üç ışık halkası
            E(d, x0 + w * .62, cy, w * .46, bh * .43, _WH(d), ink)
            E(d, x0 + w * .5, cy, w * .4, bh * .36, DARK, .9)
            for k in (.34, .22, .1):
                d.emit.append(_ell(x0 + w * .5, cy, w * k * 1.1, bh * k, 'none', 0, extra=f'stroke="{glow}" stroke-width="{f(.8 * s + .5)}" opacity="0.9"'))
            d.emit.append(circ(x0 + w * .5, cy, .8 + s, '#ffffff', sw=0)); Hal(d, x0 + w * .4, cy, w * .7, bh * .46, glow, .6)
        elif kind == 'petal':   # iris: ağza doğru büyüyen üç ince halka
            tear(x0 + w * .34, bh * .26, bh * .17, _ML(d)); Hal(d, x0 + w * .3, cy, w * .5, bh * .46, glow, .8)
            d.emit.append(_ell(x0 + w * .36, cy, w * .07, bh * .22, glow, 0, extra='opacity="0.95"'))
            for i, (t, k) in enumerate(((.52, .28), (.33, .35), (.14, .42))):
                Ering(d, x0 + w * t, cy, w * .075, bh * k, (P['armor_l'], ramp[0], P['armor_l'])[i], .9 + s, lit=(i == 1))
        else:                   # damla lüle
            hm = bh * (.25 if kind == 'vector' else .36)
            tear(x0 + 1, hm, bh * .17, _ML(d)); EM(d, x0 + w * .16, cy, w * .09, hm * .78, glow); Hal(d, x0 + w * .12, cy, w * .4, hm * 1.2, glow, .8)
            A(d, Pd('M{},{} Q{},{} {},{}', x0 + w * .3, cy - hm * .62, x0 + w * .6, cy - hm * .84, x1 - 2, cy - bh * .14), sw=.9, stroke='#ffffff', extra='opacity="0.6"')
            if kind in ('coil', 'sphere'):
                for t, k in ((.36, .98), (.56, .9), (.76, .78))[:3 if kind == 'coil' else 2]:
                    CoilRing(d, x0 + w * t, cy, w * .055, hm * k * 1.2, ramp, s)
            elif kind == 'bell': Ering(d, x0 + w * .58, cy, w * .07, hm * 1.24, P['armor_l'], .9 + s * .7)
    cx, cy = bx + bw * .5, H / 2.0
    if sig == 'bell':
        n = 1 if H < 80 else 2
        for i in range(n):
            y = H * (.5 if n == 1 else (.3, .7)[i]); r = min(bw * .27, H * .19 / n * 1.3)
            O(d, cx, y, r, _cl(d, ramp[0]), ink); gloss(d, cx - r * .6, y - r * .6, r * .5, r * .5); Dot(d, cx + r + 2.4 * s, y, .7 + s * .4, glow, .5) if bw > 24 else None
    elif sig == 'ion':
        n = max(2, int(H / 13))
        for i in range(n): R(d, bx + bw * .26, 7 + (H - 14) * i / n + 1, bw * .44, (H - 14) / n - 2.4, tone, rx=2, sw=1)
        LL(d, bx + bw * .8, H * .16, bx + bw * .8, H * .7, glow, .9, .8)
    elif sig == 'vector':
        O(d, cx, cy, mn * .2, _cl(d, ramp[0]), 1.3); O(d, cx, cy, mn * .08, P['armor_l'], .8)
        for y in (3.4, H - 3.4): E(d, cx, y, bw * .22, 2.4, _ML(d), 1); d.emit.append(_ell(cx, y, bw * .16, 1.2, glow, 0, extra='opacity="0.95"'))
    elif sig == 'petal':
        for y in (H * .3, H * .66): R(d, bx + bw * .2, y - H * .09, bw * .56, H * .18, tone, rx=H * .09, sw=ink); d.add(line(bx + bw * .3, y - H * .045, bx + bw * .62, y - H * .045, '#ffffff', 1.2, .55))
        Dot(d, cx, H * .48, 1 + s * .3, glow, .5)
    elif sig == 'coil':
        r = min(bw * .3, H * .26)
        Ering(d, cx, cy, r, r, ramp[0], 2 + s * 1.6); O(d, cx, cy, r * .46, DARK, 1.1); LO(d, cx, cy, r * .3, glow); d.emit.append(circ(cx, cy, r * .13, '#ffffff', sw=0)); Gl(d, cx, cy, r * 1.3, glow, .6)
        for a in (45, 135, 225, 315): O(d, *_cs(a, r, cx, cy), 1 + s * .6, P['armor_l'], .8)
    elif sig == 'sphere':
        r = min(bw * .3, H * .24)
        O(d, cx, cy, r, d.radial('#ffffff', ramp[1], ramp[2]), ink); d.emit.append(circ(cx, cy, r * .86, glow, sw=0, extra='opacity="0.85"')); Gl(d, cx, cy, r * 1.9, glow, .8)
        Ering(d, cx, cy, r * 1.3, r * .4, P['armor_l'], .9 + s * .6, rot=-28); gloss(d, cx - r * .6, cy - r * .62, r * .5, r * .5)
    elif sig == 'ring':
        r = mn * .3
        Ering(d, cx, cy, r, r, P['armor_l'], 1.4 + s * 1.4); d.emit.append(circ(cx, cy, r, 'none', sw=.8 + s * .5, stroke=glow, extra='opacity="0.9"')); Gl(d, cx, cy, r * .9, glow, .5)
        for a in (0, 120, 240): O(d, *_cs(a + 30, r, cx, cy), 1.2 + s * .8, _cl(d, ramp[0]), .9)
        O(d, cx, cy, r * .2, _cl(d, ramp[0]), 1)


def _e2_korsan(d, st, W, H, bx, bells, kind, sig, ramp, glow, s):
    bw = W - bx; bh = H / float(bells); tone = _cl(d, ramp[0]); mn = min(bw, H); ink = 1.2 + s; x0, x1 = 2.0, bx + 1.0; w = x1 - x0
    rnd = random.Random(int(W * 7 + H * 3 + bells)); j = lambda k=1.0: rnd.uniform(-1, 1) * k * s
    if not _e2var(d, st, W, H, bx, sig, s):
        G(d, [(bx - 2 + j(), 4 + j()), (bx + bw * .5, 3 + j()), (W - 3 + j(), 5 + j()), (W - 2.6 + j(), H * .5), (W - 3.4 + j(), H - 5 + j()), (bx + bw * .46, H - 3 + j()), (bx - 1.6 + j(), H - 4.4 + j())], _M(d), ink + .5)
        G(d, [(bx + bw * .5, 3.6), (W - 4, 5.6), (W - 4.4, H * .36), (bx + bw * .56, H * .3)], _ML(d), 1); Bolt(d, [(bx + bw * .58, 6.4), (W - 6.6, 8), (W - 6.6, H * .3)], .6 + s * .2)
    for b in range(bells):
        cy = b * bh + bh / 2.0
        if kind == 'ion':       # hurda ızgara: eğri çubuklu kafes
            G(d, [(x0 + w * .16, cy - bh * .4), (x1 + 1, cy - bh * .36), (x1 + 1, cy + bh * .38), (x0 + w * .1, cy + bh * .4)], P['metal_d'], ink)
            n = max(3, int(bh * .7 / (4.2 * s)))
            for i in range(n):
                y = cy - bh * .3 + bh * .62 * i / (n - 1); LL(d, x0 + w * (.22 + .1 * (i % 2)), y, x1 - 1.6, y + j(.4), glow, .8 * s + .4, .9)
            for t in (.42, .7): L(d, x0 + w * t + j(.6), cy - bh * .38, x0 + w * t + j(.6), cy + bh * .38, P['metal_l'], .9 + s * .4)
            Hal(d, x0 + w * .3, cy, w * .6, bh * .42, glow, .6)
        elif kind == 'petal':   # boyları tutmayan dört kanat
            Hal(d, x0 + w * .4, cy, w * .6, bh * .46, glow, .8)
            LR(d, x0 + w * .52, cy - bh * .26, 1.4 * s + .6, bh * .52, glow)
            for q, ln in enumerate((.08, .26, .02, .2)):
                ya, yb = cy - bh * .3 + bh * .15 * q, cy - bh * .44 + bh * .22 * q
                G(d, [(x1 + 1, ya), (x0 + w * ln, yb), (x0 + w * ln, yb + bh * .2), (x1 + 1, ya + bh * .15)], (_ML(d), _M(d), _WP(d), _M(d))[q], ink * .8)
                L(d, x0 + w * (ln + .14), yb + bh * .05, x1 - 2, ya + bh * .04, P['metal_ll'], .7, .6)
            R(d, x0 + w * .74, cy - bh * .4, w * .1, bh * .8, P['metal_d'], sw=1); Bolt(d, [(x0 + w * .79, cy - bh * .3), (x0 + w * .79, cy + bh * .3)], .5 + s * .2)
        else:                   # soba borusu + yanına kaynaklı ince boru
            hh = bh * (.2 if kind == 'vector' else .24)
            R(d, x0 + w * .1, cy - hh - bh * .06, w * .92, hh * 2, _ML(d), sw=ink); L(d, x0 + w * .2, cy - hh * .56 - bh * .06, x1 - 2, cy - hh * .56 - bh * .06, P['metal_ll'], .9, .6)
            R(d, x0, cy - hh * 1.34 - bh * .06, w * .2, hh * 2.68, P['metal_d'], sw=ink); Mouth(d, [(x0 + .8, cy - hh - bh * .06), (x0 + w * .12, cy - hh - bh * .06), (x0 + w * .12, cy + hh - bh * .06), (x0 + .8, cy + hh - bh * .06)], glow)
            Hal(d, x0 + 2, cy - bh * .06, w * .32, hh * 1.5, glow, .8); R(d, x0 + w * .52, cy - hh * 1.14 - bh * .06, w * .1, hh * 2.28, _WP(d), sw=1)
            if kind != 'vector':
                R(d, x0 + w * .34, cy + bh * .25, w * .7, bh * .13, _M(d), sw=ink * .8); R(d, x0 + w * .28, cy + bh * .225, w * .1, bh * .18, P['metal_d'], sw=1)
                d.emit.append(rect(x0 + w * .29, cy + bh * .26, w * .05, bh * .11, glow, sw=0, extra='opacity="0.9"'))
            if kind in ('coil', 'sphere'):
                for i in range(4 if kind == 'coil' else 2):
                    x = x0 + w * (.24 + .075 * i); Bar(d, x, cy - hh - bh * .06, x + w * .05, cy + hh - bh * .06, COPPER, 1 + s * .7)
                Tube(d, Pd('M{},{} Q{},{} {},{}', x0 + w * .3, cy - hh - bh * .06, x0 + w * .6, cy - bh * .5, x1, cy - bh * .3), ramp[0], .9 + s * .5)
    cx, cy = bx + bw * .5, H / 2.0
    if sig == 'bell':           # yağ varili, çapraz kayış
        tw, th = bw * .42, H * .52
        R(d, cx - tw * .4, cy - th * .42, tw, th, tone, rx=2, sw=ink)
        for t in (.25, .7): R(d, cx - tw * .4 - .8, cy - th * .42 + th * t, tw + 1.6, 2 * s + .6, P['metal_d'], sw=.7)
        L(d, cx - tw * .4, cy + th * .58, cx + tw * .6, cy - th * .42, P['accent'], 1 + s * .4, .8)
    elif sig == 'ion':          # akü yığını + atlama kablosu
        n = max(2, int(H / 15))
        for i in range(n): R(d, bx + bw * .28 + j(.8), 8 + (H - 16) * i / n, bw * .42, (H - 16) / n - 2.6, tone if i % 2 == 0 else _ML(d), sw=1.1); Dot(d, bx + bw * .62, 8 + (H - 16) * (i + .5) / n - 1.3, .6 + s * .3, glow, .4)
        Tube(d, Pd('M{},{} Q{},{} {},{}', bx + bw * .34, 9, bx + bw * .12, H * .5, bx + bw * .34, H - 9), P['weapon'], .8 + s * .4)
    elif sig == 'vector':
        O(d, cx, cy, mn * .19, tone, 1.3); Bolt(d, [_cs(a, mn * .13, cx, cy) for a in (20, 140, 260)], .5)
        for y, sg in ((2.4, 1), (H - 2.4, -1)): R(d, cx - bw * .14 + sg, y - 2 if sg > 0 else y - 4.4, bw * .3, 6.4, P['metal_d'], sw=1.1); d.emit.append(rect(cx - bw * .1 + sg, y - 1.6 if sg > 0 else y - .6, bw * .22, 2.2, glow, sw=0))
    elif sig == 'petal':        # iki bidon + çapraz gergi
        for i, y in enumerate((H * .31, H * .68)): R(d, bx + bw * .22 + i * 2 * s, y - H * .11, bw * .5, H * .2, tone, rx=1.5, sw=ink); R(d, bx + bw * .22 + i * 2 * s + bw * .34, y - H * .13, bw * .1, H * .05, P['metal_d'], sw=.8)
        L(d, bx + bw * .24, H * .2, bx + bw * .74, H * .8, P['metal_ll'], .9 + s * .3, .8); L(d, bx + bw * .74, H * .2, bx + bw * .24, H * .8, P['metal_ll'], .9 + s * .3, .8)
    elif sig == 'coil':         # cıvatalı flanş, ortada çıplak kor
        r = min(bw * .32, H * .27)
        G(d, _ngon(cx, cy, r, 7, 12), tone, ink); Bolt(d, _ngon(cx, cy, r * .78, 7, 12), .6 + s * .3); O(d, cx, cy, r * .5, '#160f0c', 1.2); LO(d, cx, cy, r * .34, glow); Gl(d, cx, cy, r * 1.3, glow, .6)
        G(d, [(cx + r * .2, cy + r * .5), (cx + r * 1.05, cy + r * .4), (cx + r * .95, cy + r * 1.1), (cx + r * .3, cy + r * 1.05)], _ML(d), 1)
    elif sig == 'sphere':       # kafese alınmış küre, zincir
        r = min(bw * .28, H * .23)
        O(d, cx, cy, r, d.radial('#ffffff', ramp[1], ramp[2]), ink); d.emit.append(circ(cx, cy, r * .86, glow, sw=0, extra='opacity="0.85"')); Gl(d, cx, cy, r * 1.9, glow, .8)
        for a in (-50, 0, 55): T = _rot(cx, cy, a); Bar(d, *T(-r * 1.25, 0), *T(r * 1.25, 0), P['metal_l'], 1 + s * .7)
        Ering(d, cx, cy, r * 1.25, r * 1.25, P['metal_d'], 1 + s * .8); Bolt(d, [_cs(a, r * 1.25, cx, cy) for a in (40, 130, 220, 310)], .6 + s * .3)
    elif sig == 'ring':         # parçalardan çatılmış çember
        r = mn * .3
        d.add(circ(cx, cy, r, 'none', sw=3.4 * s + 2.2)); d.add(circ(cx, cy, r, 'none', sw=2.2 * s + .8, stroke=ramp[0], extra=f'stroke-dasharray="{f(r * .62)} {f(r * .16)}"'))
        d.emit.append(circ(cx, cy, r, 'none', sw=.8 * s + .4, stroke=glow, extra=f'opacity="0.85" stroke-dasharray="{f(r * .62)} {f(r * .16)}"')); Gl(d, cx, cy, r * .8, glow, .5)
        Bolt(d, [_cs(a, r, cx, cy) for a in (10, 100, 190, 280)], .7 + s * .4); G(d, [(cx - r * .3, cy - r * .2), (cx + r * .3, cy - r * .3), (cx + r * .24, cy + r * .3), (cx - r * .26, cy + r * .24)], _WP(d), 1)


def _e2_orun(d, st, W, H, bx, bells, kind, sig, ramp, glow, s):
    bw = W - bx; bh = H / float(bells); tone = _cl(d, ramp[0]); mn = min(bw, H); ink = 1.2 + s; x0, x1 = 2.0, bx + 3.0; w = x1 - x0; cr = _orc(d); wl = P['weapon_l']
    if not _e2var(d, st, W, H, bx, sig, s):
        E(d, bx + bw * .48, H / 2.0, bw * .52, H * .47, _M(d), ink + .5)
        for t in (.2, .8):
            A(d, Pd('M{},{} Q{},{} {},{}', bx + bw * .16, H * t, bx + bw * .5, H * (t - (.09 if t < .5 else -.09)), bx + bw * .84, H * t), sw=.8 + s * .3, stroke=P['metal_ll'], extra='opacity="0.7"')
    for b in range(bells):
        cy = b * bh + bh / 2.0
        if kind == 'ion':       # solungaç: yaprak üstünde üç ışıklı yarık
            A(d, Pd('M{},{} C{},{} {},{} {},{} C{},{} {},{} {},{} Z', x1, cy - bh * .3, x0 + w * .5, cy - bh * .5, x0 + w * .1, cy - bh * .3, x0, cy, x0 + w * .1, cy + bh * .3, x0 + w * .5, cy + bh * .5, x1, cy + bh * .3), _ML(d), ink)
            for k in (-.22, 0, .22):
                q = Pd('M{},{} Q{},{} {},{}', x0 + w * .24, cy + bh * k, x0 + w * .5, cy + bh * (k - .07), x1 - w * .16, cy + bh * k)
                A(d, q, sw=1.8 * s + 1.2); d.emit.append(path(q, 'none', sw=1 * s + .5, stroke=glow, extra='opacity="0.95" stroke-linecap="round"'))
            Hal(d, x0 + w * .4, cy, w * .6, bh * .44, glow, .6)
        elif kind == 'petal':   # beş kristal yaprak yelpazesi
            Hal(d, x0 + w * .4, cy, w * .7, bh * .5, glow, .8)
            for a in (-42, 42, -21, 21, 0):
                T = _rot(x1 + w * .06, cy, 180 + a); ln = w * (1.0 if a == 0 else .94 if abs(a) < 30 else .78); hw = bh * .075
                G(d, [T(0, -hw), T(ln * .6, -hw * 1.3), T(ln, 0), T(ln * .6, hw * 1.3), T(0, hw)], cr, ink * .8)
                d.emit.append(poly([T(ln * .12, 0), T(ln * .58, -hw * .6), T(ln * .92, 0), T(ln * .58, hw * .6)], glow, sw=0, extra='opacity="0.55"')); d.add(line(*T(ln * .1, 0), *T(ln * .9, 0), '#ffffff', .7, .6))
        else:                   # tomurcuk: iki kabuk yaprak arasında ışıyan kristal
            hm = bh * (.3 if kind == 'vector' else .42); ht = bh * .2
            for sg in (-1, 1):
                A(d, Pd('M{},{} C{},{} {},{} {},{} C{},{} {},{} {},{} Z', x1, cy + sg * ht, x1 - w * .4, cy + sg * hm * 1.2, x0 + w * .2, cy + sg * hm, x0, cy + sg * hm * .3, x0 + w * .3, cy + sg * hm * .34, x0 + w * .62, cy + sg * ht * .3, x1, cy + sg * 1), _ML(d) if sg < 0 else _M(d), ink)
            sp = [(x1 - w * .06, cy - ht * .5), (x0 + w * .12, cy), (x1 - w * .06, cy + ht * .5)]
            LP(d, sp, glow, .95, 1); Hal(d, x0 + w * .4, cy, w * .5, hm * .8, glow, .8)
            if kind in ('coil', 'sphere'):
                for t, k in ((.5, .7), (.72, .62), (.3, .74))[:3 if kind == 'coil' else 2]: CoilRing(d, x0 + w * t, cy, w * .05, hm * k * 1.2, ramp, s)
    cx, cy = bx + bw * .5, H / 2.0
    if sig == 'bell':           # öz kesesi + damar
        r = min(bw * .27, H * .2)
        E(d, cx, cy, r, r * (1.5 if H > 80 else 1.15), tone, ink); gloss(d, cx - r * .6, cy - r * .7, r * .5, r * .5)
        A(d, Pd('M{},{} Q{},{} {},{}', cx, cy + r * 1.2, cx + r * .7, cy + r * 1.6, cx + r * 1.1, cy + r * 1.3), sw=.9, stroke=wl)
    elif sig == 'ion':
        n = max(3, int(H / 10))
        for i in range(n): Dot(d, cx + math.sin(i * 1.7) * bw * .1, 7 + (H - 14) * (i + .5) / n, 1 + s * .5, glow if i % 2 else ramp[2], .5)
    elif sig == 'vector':
        O(d, cx, cy, mn * .18, tone, 1.2)
        for sg in (-1, 1): G(d, [(cx - bw * .14, cy + sg * H * .3), (cx + bw * .04, cy + sg * H * .49), (cx + bw * .16, cy + sg * H * .3)], cr, 1); d.emit.append(circ(cx + bw * .04, cy + sg * H * .44, 1.1, glow, sw=0))
    elif sig == 'petal':        # iki tohum kesesi
        for y, rt in ((H * .32, -16), (H * .68, 16)): E(d, cx, y, bw * .28, H * .1, tone, ink, rot=rt); d.add(line(cx - bw * .14, y - H * .04, cx + bw * .1, y - H * .05, '#ffffff', 1, .5))
        LP(d, [(cx, cy - 3 * s), (cx + 2.4 * s, cy), (cx, cy + 3 * s), (cx - 2.4 * s, cy)], wl, .8, .8)
    elif sig == 'coil':         # sarmal kabuk
        r = min(bw * .32, H * .27)
        O(d, cx, cy, r, tone, ink)
        for k in (.72, .44): d.add(path(Pd('M{},{} A{},{} 0 1 1 {},{}', cx + r * k, cy, r * k, r * k, cx, cy - r * k), 'none', sw=1 + s * .4, stroke=ramp[1]))
        O(d, cx, cy, r * .26, '#0f2a28', 1); LO(d, cx, cy, r * .16, glow); Gl(d, cx, cy, r * 1.1, glow, .6)
    elif sig == 'sphere':       # üç pençede inci
        r = min(bw * .27, H * .22)
        for a in (90, 210, 330): T = _rot(cx, cy, a); G(d, [T(r * 1.5, -r * .34), T(r * .5, 0), T(r * 1.5, r * .34)], cr, 1.1)
        O(d, cx, cy, r, d.radial('#ffffff', ramp[1], ramp[2]), ink); d.emit.append(circ(cx, cy, r * .86, glow, sw=0, extra='opacity="0.85"')); Gl(d, cx, cy, r * 1.9, glow, .8); gloss(d, cx - r * .6, cy - r * .62, r * .5, r * .5)
    elif sig == 'ring':         # sekiz kristalden taç
        r = mn * .3
        for a in range(0, 360, 45): T = _rot(cx, cy, a); LP(d, [T(r * .72, 0), T(r, -r * .15), T(r * 1.3, 0), T(r, r * .15)], ramp[2] if a % 90 else glow, .6, 1)
        O(d, cx, cy, r * .36, tone, 1.1); LO(d, cx, cy, r * .16, '#ffffff', .8); Gl(d, cx, cy, r, glow, .6)


def _e2_kul(d, st, W, H, bx, bells, kind, sig, ramp, glow, s):
    bw = W - bx; bh = H / float(bells); tone = _cl(d, ramp[0]); mn = min(bw, H); ink = 1.2 + s; x0, x1 = 2.0, bx + 1.0; w = x1 - x0; wl = P['weapon_l']
    if not _e2var(d, st, W, H, bx, sig, s):
        G(d, [(bx + bw * .16, 3), (W - 5, 3), (W - 2.4, H * .24), (W - 2.4, H - 7), (W - 7, H - 3), (bx + 1, H - 3), (bx - 2, H * .76), (bx - 2, H * .2)], _M(d), ink + .5)
        G(d, [(W - 5, 3), (W - 2.4, H * .24), (W - 2.4, H - 7), (W - 2.4 - bw * .14, H * .66), (W - 5 - bw * .1, H * .26)], P['metal_d'], 1)
    for b in range(bells):
        cy = b * bh + bh / 2.0
        if kind == 'ion':       # tarak: taş yüzde ince kor yarıkları
            G(d, [(x0 + w * .3, cy - bh * .42), (x1 + 1, cy - bh * .4), (x1 + 1, cy + bh * .4), (x0 + w * .3, cy + bh * .42), (x0 + w * .12, cy)], _MD(d), ink)
            n = max(3, int(bh * .7 / (4.6 * s)))
            for i in range(n):
                y = cy - bh * .3 + bh * .6 * i / (n - 1); d.emit.append(poly([(x0 + w * .2, y), (x1 - 2, y - .9 * s), (x1 - 2, y + .9 * s)], glow, sw=0)); d.add(poly([(x0 + w * .2, y), (x1 - 2, y - .9 * s), (x1 - 2, y + .9 * s)], glow, sw=.6))
            Hal(d, x0 + w * .4, cy, w * .6, bh * .42, glow, .6)
        elif kind == 'petal':   # diken tacı, aralarında kor
            Hal(d, x0 + w * .5, cy, w * .7, bh * .48, glow, .8)
            for a in (-36, 36, -18, 18, 0):
                T = _rot(x1 + w * .1, cy, 180 + a); ln = w * (1.04 if a == 0 else .9 if abs(a) < 30 else .72)
                G(d, [T(0, -bh * .1), T(ln * .5, -bh * .07), T(ln, 0), T(ln * .5, bh * .05), T(0, bh * .1)], _ML(d) if a <= 0 else _M(d), ink * .8)
            for a in (-27, -9, 9, 27): T = _rot(x1 + w * .1, cy, 180 + a); LL(d, *T(w * .2, 0), *T(w * .62, 0), glow, .8 * s + .4)
        else:                   # iki obsidyen diş arasında kor yarığı
            hm = bh * (.3 if kind == 'vector' else .43)
            G(d, [(x1 + 1, cy - hm), (x0 + w * .3, cy - hm * .8), (x0, cy - hm * .2), (x0 + w * .5, cy - hm * .26), (x1 + 1, cy - hm * .3)], _ML(d), ink)
            G(d, [(x1 + 1, cy + hm), (x0 + w * .36, cy + hm * .84), (x0 + w * .06, cy + hm * .24), (x0 + w * .5, cy + hm * .26), (x1 + 1, cy + hm * .3)], _M(d), ink)
            Mouth(d, [(x1, cy - hm * .26), (x0 + w * .2, cy - hm * .1), (x0 + w * .12, cy), (x0 + w * .2, cy + hm * .1), (x1, cy + hm * .26)], glow); Hal(d, x0 + w * .3, cy, w * .5, hm * .8, glow, .8)
            if kind in ('coil', 'sphere'):
                for t in ((.44, .64, .84) if kind == 'coil' else (.5, .76)):
                    x = x0 + w * t; p_ = [(x + w * .07, cy - hm * 1.02), (x - w * .03, cy), (x + w * .07, cy + hm * 1.02)]
                    d.add(f'<polyline points="{pts(p_)}" fill="none" stroke="{INK}" stroke-width="{f(2.6 * s + 1.4)}" stroke-linejoin="miter"/>'); _pl(d, p_, ramp[0], 1 * s + .5, emit=False); d.emit.append(f'<polyline points="{pts(p_)}" fill="none" stroke="{ramp[2]}" stroke-width="{f(.5 * s + .3)}" opacity="0.6"/>')
    cx, cy = bx + bw * .46, H / 2.0
    if sig == 'bell':           # kor hücresi
        r = min(bw * .25, H * .2); hh = r * (1.7 if H > 80 else 1.2)
        LP(d, [(cx, cy - hh), (cx + r, cy), (cx, cy + hh), (cx - r, cy)], ramp[0], .35, ink); L(d, cx, cy - hh * .7, cx, cy + hh * .7, wl, .9); _pl(d, [(cx + r * .9, cy + hh * .5), (cx + r * 1.4, cy + hh * .8), (cx + r * 1.2, cy + hh * 1.1)], wl, .9)
    elif sig == 'ion':
        n = max(3, int(H / 11))
        for i in range(n): y = 8 + (H - 16) * (i + .5) / n; LP(d, [(cx, y - 2.4 * s), (cx + 2.2 * s, y), (cx, y + 2.4 * s), (cx - 2.2 * s, y)], glow if i % 2 else ramp[2], .7, .8)
    elif sig == 'vector':
        LP(d, _ngon(cx, cy, mn * .17, 5, -90), ramp[0], .3, 1.1)
        for sg in (-1, 1): G(d, [(cx - bw * .16, cy + sg * H * .32), (cx, cy + sg * H * .5), (cx + bw * .1, cy + sg * H * .32)], _ML(d), 1); d.emit.append(circ(cx, cy + sg * H * .43, 1.1, glow, sw=0))
    elif sig == 'petal':        # iki eğik kor yarığı
        for y in (H * .32, H * .66): Mouth(d, [(bx + bw * .18, y + H * .05), (bx + bw * .66, y - H * .07), (bx + bw * .72, y - H * .02), (bx + bw * .24, y + H * .09)], glow, .8)
        _pl(d, [(cx - bw * .1, H * .44), (cx, H * .5), (cx - bw * .06, H * .56)], wl, .9)
    elif sig == 'coil':         # iç içe altıgen taş halkalar
        r = min(bw * .34, H * .28)
        G(d, _ngon(cx, cy, r, 6, 0), tone, ink); G(d, _ngon(cx, cy, r * .62, 6, 30), P['metal_d'], 1.1); LP(d, _ngon(cx, cy, r * .32, 6, 0), glow, .9, .8); Gl(d, cx, cy, r * 1.2, glow, .6)
    elif sig == 'sphere':       # üç kırık arasında kor küre
        r = min(bw * .27, H * .22)
        O(d, cx, cy, r, d.radial('#ffffff', ramp[1], ramp[2]), ink); d.emit.append(circ(cx, cy, r * .86, glow, sw=0, extra='opacity="0.85"')); Gl(d, cx, cy, r * 1.9, glow, .8)
        for a in (80, 200, 320): T = _rot(cx, cy, a); G(d, [T(r * .7, -r * .5), T(r * 1.7, -r * .12), T(r * 1.5, r * .4), T(r * .8, r * .44)], _ML(d), 1.1)
    elif sig == 'ring':         # kırık taş halka, kor aralıkları
        r = mn * .3
        d.add(circ(cx, cy, r, 'none', sw=2.2 * s + .6, stroke=glow)); d.emit.append(circ(cx, cy, r, 'none', sw=1.2 * s + .4, stroke=glow, extra='opacity="0.9"')); Gl(d, cx, cy, r * .9, glow, .5)
        for a in (0, 72, 144, 216, 288): T = _rot(cx, cy, a + 14); G(d, [T(r * .8, -r * .44), T(r * 1.22, -r * .34), T(r * 1.2, r * .36), T(r * .78, r * .4)], (_M(d), _ML(d))[a % 144 == 0], 1.1)
        LP(d, _ngon(cx, cy, r * .26, 4, 0), ramp[0], .5, 1)


def _e2_orgu(d, st, W, H, bx, bells, kind, sig, ramp, glow, s):
    bw = W - bx; bh = H / float(bells); mn = min(bw, H); ink = 1.2 + s; x0, x1 = 2.0, bx + 1.0; w = x1 - x0; wh = P['weapon']; red = P['accent']
    q = max(2.6, mn * .09)
    if not _e2var(d, st, W, H, bx, sig, s):
        R(d, bx - 2, 3, bw - 1, H - 6, P['metal'], sw=ink + .5)
        for (x, y) in ((bx - 2, 3), (W - 3 - q, 3), (bx - 2, H - 3 - q), (W - 3 - q, H - 3 - q)): R(d, x, y, q, q, wh, sw=.8)
    for b in range(bells):
        cy = b * bh + bh / 2.0
        if kind == 'ion':       # piksel ızgara yayıcı
            R(d, x0 + w * .1, cy - bh * .42, w * .94, bh * .84, P['panel'], sw=ink)
            ny = max(3, int(bh * .74 / (4.4 * s))); nx = max(2, int(w * .74 / (4.4 * s))); cw_, ch_ = w * .78 / nx, bh * .76 / ny
            for i in range(nx):
                for k in range(ny):
                    LR(d, x0 + w * .16 + i * cw_ + .5, cy - bh * .38 + k * ch_ + .5, cw_ - 1.2, ch_ - 1.2, glow if (i + k) % 3 else '#ffffff', .9)
            Hal(d, x0 + w * .4, cy, w * .6, bh * .42, glow, .5)
        elif kind == 'petal':   # basamaklı kule: sola doğru büyüyen üç kat
            for i, (t, k) in enumerate(((.68, .2), (.38, .31), (.06, .42))):
                R(d, x0 + w * t, cy - bh * k, w * .3, bh * k * 2, wh if i % 2 == 0 else P['metal_l'], sw=ink * .8)
                LR(d, x0 + w * t + w * .08, cy - bh * k * .6, 1 + s * .8, bh * k * 1.2, glow)
            Hal(d, x0 + w * .3, cy, w * .6, bh * .46, glow, .7)
        else:                   # kare kanal: iki beyaz ray arasında kırmızı çekirdek
            a = bh * (.26 if kind == 'vector' else .38)
            R(d, x0 + w * .3, cy - a, w * .74, a * 2, P['panel'], sw=ink)
            for sg in (-1, 1): R(d, x0, cy + sg * a - a * .16, w * .96, a * .32, wh, sw=ink * .8); R(d, x0 + w * .1, cy + sg * a - a * .05, w * .5, a * .1, P['panel'], sw=0)
            LR(d, x0 + w * .36, cy - a * .46, w * .34, a * .92, glow); Hal(d, x0 + w * .4, cy, w * .5, a, glow, .7)
            if kind in ('coil', 'sphere'):
                for t in ((.2, .44, .68) if kind == 'coil' else (.3, .62)): R(d, x0 + w * t, cy - a * 1.2, 1.6 + s * 1.4, a * 2.4, ramp[0], sw=.9); d.emit.append(rect(x0 + w * t + .5, cy - a * .9, .6 + s * .6, a * 1.8, ramp[2], sw=0, extra='opacity="0.8"'))
    cx, cy = bx + bw * .5 - .5, H / 2.0
    if sig == 'bell':           # beyaz blok, kırmızı göz
        aw, ah = bw * .26, min(H * .3, bw * .5)
        R(d, cx - aw, cy - ah, aw * 2, ah * 2, wh, sw=ink); R(d, cx - aw * .6, cy - ah * .6, aw * 1.2, aw * 1.2, ramp[0], sw=1); LR(d, cx - aw * .26, cy - ah * .6 + aw * .34, aw * .52, aw * .52, red)
        for i in range(max(1, int(ah / 6))): L(d, cx - aw * .6, cy + ah * .9 - i * 3.2 * s, cx + aw * .6, cy + ah * .9 - i * 3.2 * s, P['panel'], .9)
    elif sig == 'ion':
        n = max(2, int(H / 12))
        for i in range(n):
            for k in range(2): R(d, bx + bw * (.2 + .3 * k), 8 + (H - 16) * i / n, bw * .22, (H - 16) / n - 2.4, wh if (i + k) % 2 else ramp[0], sw=.9)
    elif sig == 'vector':
        R(d, cx - mn * .17, cy - mn * .17, mn * .34, mn * .34, ramp[0], sw=1.1); LR(d, cx - 1.4, cy - 1.4, 2.8, 2.8, red)
        for y in (3, H - 7.4): R(d, cx - bw * .2, y, bw * .4, 4.4, wh, sw=1); LR(d, cx - bw * .12, y + 1.2, bw * .24, 2, glow)
    elif sig == 'petal':
        for y in (H * .3, H * .66): R(d, bx + bw * .16, y - H * .08, bw * .6, H * .16, wh, sw=ink * .8); R(d, bx + bw * .16, y - H * .02, bw * .6, H * .04, ramp[0], sw=0)
        LR(d, cx - 1.6 * s, cy - 1.6 * s, 3.2 * s, 3.2 * s, red)
    elif sig == 'coil':         # iç içe kare çerçeveler
        r = min(bw * .3, H * .26)
        for i, k in enumerate((1.0, .66)): R(d, cx - r * k, cy - r * k, r * 2 * k, r * 2 * k, (wh, ramp[0])[i], sw=ink * (1 - i * .3))
        R(d, cx - r * .36, cy - r * .36, r * .72, r * .72, P['panel'], sw=1); LR(d, cx - r * .2, cy - r * .2, r * .4, r * .4, glow); Gl(d, cx, cy, r * 1.1, glow, .6)
    elif sig == 'sphere':       # kare çerçevede köşesi üstüne dönmüş küp
        r = min(bw * .3, H * .25)
        R(d, cx - r, cy - r, r * 2, r * 2, P['panel'], sw=ink); dm = _ngon(cx, cy, r * .92, 4, 0)
        G(d, dm, d.radial('#ffffff', ramp[1], ramp[2]), 1.2); d.emit.append(poly(_ngon(cx, cy, r * .8, 4, 0), glow, sw=0, extra='opacity="0.85"')); Gl(d, cx, cy, r * 1.8, glow, .8)
        for (x, y) in ((cx - r, cy - r), (cx + r, cy - r), (cx - r, cy + r), (cx + r, cy + r)): R(d, x - q * .4, y - q * .4, q * .8, q * .8, wh, sw=.8)
    elif sig == 'ring':         # kare halka
        r = mn * .3
        d.add(rect(cx - r, cy - r, r * 2, r * 2, 'none', sw=3 * s + 2.2)); d.add(rect(cx - r, cy - r, r * 2, r * 2, 'none', sw=1.8 * s + .9, stroke=ramp[0]))
        d.emit.append(rect(cx - r, cy - r, r * 2, r * 2, 'none', sw=.7 * s + .4, stroke=glow, extra='opacity="0.9"')); Gl(d, cx, cy, r * .9, glow, .5)
        for (x, y) in ((cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)): R(d, x - 1.2 - s, y - 1.2 - s, 2.4 + 2 * s, 2.4 + 2 * s, wh, sw=.8)
        LR(d, cx - r * .2, cy - r * .2, r * .4, r * .4, red)


_E2 = {'mavi': _e2_mavi, 'korsan': _e2_korsan, 'orun': _e2_orun, 'kul': _e2_kul, 'orgu': _e2_orgu}
_prev_e2k = _G.engine2
def kin_engine2(st, wc, hc, ramp, glow, kind='bell', bells=1, tier=1, unique=False, seed=300):
    drift = kind == 'smooth' and unique
    if drift and st.key == 'kehribar':   # v0.70: Kehribar sürüklenme motoru kendi makinesinde (ikiz iyon lüle); eskiden ortak 'smooth' çizimi
        return _prev_e2k(st, wc, hc, ramp, glow, 'ion', 2, tier, unique, seed)
    if st.key not in _E2 or kind in ('crystal', 'cowl') or (kind == 'smooth' and not unique):
        return _prev_e2k(st, wc, hc, ramp, glow, kind, bells, tier, unique, seed)
    W, H = wc * C, hc * C; d = Doc(W, H); s = max(.5, min(W, H) / 64.0)
    nz, sig = ('ion', 'ring') if drift else (('bell' if kind == 'ring' else kind), kind)
    _E2[st.key](d, st, W, H, W * (.5 if kind == 'petal' else .42), 2 if drift else bells, nz, sig, ramp, glow, s)
    damage(d, seed, [(W * .42, 5, W * .58 - 4, H - 10)], holes=1 if wc * hc > 2 else 0)
    return tier_trim(d, tier, unique)
_G.engine2 = kin_engine2


# ================================================================ 2. NOKTA SAVUNMA, TORPİDO, UÇAKSAVAR
def _kscrap(d, x, y, w, h, seed, sw=2.2):
    rnd = random.Random(seed); j = lambda: rnd.uniform(-1.1, 1.1)
    G(d, [(x + j(), y + 1.4 + j()), (x + w * .46, y + j()), (x + w + j(), y + 1.6 + j()), (x + w - .6 + j(), y + h - 1.4 + j()), (x + w * .52, y + h + j()), (x + .8 + j(), y + h - 1 + j())], _M(d), sw)
def _kslab(d, x, y, w, h, sw=2.2):
    G(d, [(x + w * .2, y), (x + w - 2.6, y), (x + w, y + h * .24), (x + w, y + h - 4.6), (x + w - 4.6, y + h), (x + 2, y + h), (x, y + h * .74), (x, y + h * .24)], _M(d), sw)
    G(d, [(x + w - 2.6, y), (x + w, y + h * .24), (x + w, y + h - 4.6), (x + w - 3.6, y + h * .64), (x + w - 5, y + h * .28)], P['metal_d'], .9)

def kin_pd(st):
    """Nokta savunma 1×1. Mavi: cam gözlü seramik kubbe + ikiz ince ray. Korsan: boyu tutmayan iki kesik boru + mermi sandığı.
    Orun: inci gözlü tomurcuk + üç kristal iğne. Kül: kor gözlü taş + üç diken. Sayıcılar: köşesi üstüne dönük beyaz kare + piksel yayıcı."""
    k = st.key; d = Doc(C, C); wl = P['weapon_l']
    if k == 'mavi':
        R(d, 2.6, 4, 22, 24, _WH(d), rx=9, sw=2.2)
        for y in (12.4, 19.6): R(d, 17, y - 1.2, 13, 2.4, _ML(d), rx=1.2, sw=.9); d.emit.append(circ(29.4, y, .8, wl, sw=0))
        LL(d, 19, 16, 28.4, 16, wl, .8, .8); R(d, 23.4, 10.4, 1.6, 11.2, P['metal_d'], sw=.7)
        O(d, 12, 16, 7.4, _glass(d), 1.7); O(d, 12, 16, 3, DARK, .9); LO(d, 12, 16, 1.5, '#ffffff'); gloss(d, 7.4, 11, 4, 4)
        Ering(d, 6.4, 7, 3, 1.3, P['armor_l'], .8, rot=-35); Dot(d, 20, 25.4, .7, wl, .5)
    elif k == 'korsan':
        _kscrap(d, 2.4, 4, 22, 24, 891)
        R(d, 14, 9, 16.4, 4.6, _ML(d), sw=1.2); R(d, 14, 17.8, 12.4, 5, _M(d), sw=1.2); R(d, 28, 8.2, 2.6, 6.2, P['metal_d'], sw=.9); R(d, 24.4, 17, 2.4, 6.6, P['metal_d'], sw=.9)
        d.emit.append(rect(29.6, 10, 1, 2.6, wl, sw=0)); d.emit.append(rect(26, 19, 1, 2.6, wl, sw=0))
        R(d, 19.4, 8, 2.2, 15.6, _WP(d), sw=.8); R(d, 4, 8.6, 10.4, 15, _MD(d), sw=1.5)
        for y in (12, 15.2, 18.4): L(d, 5.6, y, 12.8, y, BRASS, 1.3)
        Dot(d, 6.4, 6.4, .9, '#ffb060', .5); Bolt(d, [(5, 25.6), (22, 25.4)], .6)
    elif k == 'orun':
        cr = _orc(d); E(d, 12, 16, 10, 12.4, _M(d), 2.2)
        for a in (-20, 20, 0): T = _rot(12, 16, a); G(d, [T(7, -1.9), T(13, -1.2), T(18.6, 0), T(13, 1.2), T(7, 1.9)], cr, 1); d.emit.append(poly([T(14.6, -.7), T(18.4, 0), T(14.6, .7)], wl, sw=0))
        A(d, 'M4.6,10 Q12,5 19.4,10', sw=.9, stroke=P['metal_ll'], extra='opacity="0.7"')
        O(d, 10.6, 16, 5, d.radial('#ffffff', P['weapon'], wl), 1.5); d.emit.append(circ(10.6, 16, 3.4, wl, sw=0, extra='opacity="0.7"')); O(d, 10.6, 16, 1.5, DARK, 0); Gl(d, 10.6, 16, 7, wl, .5)
    elif k == 'kul':
        _kslab(d, 2.6, 4, 21, 24)
        for y, x in ((10.4, 28), (16, 30.4), (21.6, 27)): G(d, [(15, y - 2.3), (x, y), (15, y + 2.3)], _ML(d), 1.1); d.emit.append(line(x - 5, y, x - .6, y, wl, .9))
        Mouth(d, [(5, 16), (10, 12.4), (15, 16), (10, 19.6)], wl); L(d, 10, 13.4, 10, 18.6, INK, 1.2); Gl(d, 10, 16, 6, wl, .5)
        _pl(d, [(6, 24), (10, 25.6), (13, 23.6), (17, 25)], P['accent'], .8)
    else:
        wh = P['weapon']; R(d, 3, 3, 26, 26, P['metal'], sw=2.2)
        for y in (9.6, 13.9, 18.2, 22.5): LR(d, 22.6, y - 1.4, 2.8, 2.8, wl if y in (9.6, 22.5) else P['accent']); R(d, 26.4, y - .9, 3.4, 1.8, wh, sw=.6)
        G(d, _ngon(12.4, 16, 8.6, 4, 0), wh, 1.6); R(d, 9.6, 13.2, 5.6, 5.6, P['panel'], sw=.9); LR(d, 11.2, 14.8, 2.4, 2.4, P['accent'])
        for (x, y) in ((3, 3), (3, 25.4)): R(d, x, y, 3.6, 3.6, wh, sw=.7)
    damage(d, 89, [(4, 4, C - 8, C - 8)], holes=0)
    return d


def kin_torpedo(st):
    """Torpido kovanı 3×1. Mavi: iki hale halkasından geçen tek seramik torpido. Korsan: iki kaynaklı tüp + üstüne halatla bağlı çıplak roket.
    Orun: yarılmış kabuk içinde ışıyan kristal tohum. Kül: dişlerin kavradığı obsidyen mızrak. Sayıcılar: siyah rayda beş küp + kırmızı uç."""
    k = st.key; W = 3 * C; d = Doc(W, C); wl = P['weapon_l']
    if k == 'mavi':
        R(d, 3, 5, 26, 22, _WH(d), rx=9, sw=2.4); O(d, 14, 16, 6, _glass(d), 1.6); gloss(d, 10.4, 12.2, 3.4, 3.4)
        for y in (6.6, 25.4): R(d, 22, y - 1.3, 62, 2.6, _ML(d), rx=1.3, sw=1.1)
        A(d, 'M30,10.6 H70 C82,10.6 90,13.6 93,16 C90,18.4 82,21.4 70,21.4 H30 Z', _WH(d), 2)
        A(d, 'M72,10.8 C83,11 90,14 93,16 C90,18 83,21 72,21.2 Z', _glass(d), 1.4); d.emit.append(circ(89, 16, 1.2, wl, sw=0)); Gl(d, 89, 16, 5, wl, .5)
        L(d, 34, 13.4, 66, 13.4, '#ffffff', 1.1, .6); G(d, [(30, 10.6), (25, 6.4), (36, 10.6)], st.p1, 1); G(d, [(30, 21.4), (25, 25.6), (36, 21.4)], st.p1, 1)
        for x in (46, 64): Ering(d, x, 16, 2.4, 11, P['armor_l'], 1.3); d.emit.append(_ell(x, 16, 2.4, 11, 'none', 0, extra=f'stroke="{wl}" stroke-width="0.7" opacity="0.7"'))
    elif k == 'korsan':
        _kscrap(d, 2.4, 4, 22, 24, 971, 2.4)
        for i, (y, x1, hh) in enumerate(((22.6, 84, 8), (13.4, 92, 8.6))):
            R(d, 16, y - hh / 2, x1 - 26, hh, (_M(d), _ML(d))[i], sw=1.8); G(d, [(x1 - 10, y - hh / 2), (x1, y), (x1 - 10, y + hh / 2)], _WP(d), 1.6)
            L(d, 20, y - hh * .22, x1 - 14, y - hh * .22, P['metal_ll'], .9, .6); R(d, 16 + (x1 - 26) * .46, y - hh / 2 - .8, 3.6, hh + 1.6, P['metal_d'], sw=.9)
        R(d, 30, 3.6, 40, 5.6, _cl(d, P['cream']), rx=1, sw=1.5); G(d, [(70, 3.6), (79, 6.4), (70, 9.2)], '#c8402a', 1.3); G(d, [(30, 3.6), (26, 2), (26, 10.8), (30, 9.2)], P['metal_d'], 1)
        for x in (38, 58): L(d, x, 2.6, x + 1.6, 17, P['accent'], 1.5); L(d, x + 2.4, 2.6, x + 4, 17, P['accent'], 1.1, .7)
        Dot(d, 25, 6.4, .9, '#ffb060', .6); R(d, 6, 9.6, 9, 12.8, _MD(d), sw=1.4); L(d, 8, 13, 13, 13, wl, 1.2); L(d, 8, 16.6, 13, 16.6, wl, 1.2); Bolt(d, [(5, 25.4), (21, 6), (21, 26)], .7)
    elif k == 'orun':
        cr = _orc(d)
        A(d, 'M3,16 C6,3 22,2 30,8 C50,3 76,5 90,12 L84,13.6 C66,8.6 44,8.6 28,13 Z', _ML(d), 2.2); A(d, 'M3,16 C6,29 22,30 30,24 C50,29 76,27 90,20 L84,18.4 C66,23.4 44,23.4 28,19 Z', _M(d), 2.2)
        G(d, [(28, 16), (40, 12.6), (78, 13.4), (94, 16), (78, 18.6), (40, 19.4)], cr, 1.5); d.emit.append(poly([(34, 16), (42, 14.2), (76, 14.6), (90, 16), (76, 17.4), (42, 17.8)], wl, sw=0, extra='opacity="0.6"'))
        L(d, 36, 16, 88, 16, '#ffffff', .8, .7); Gl(d, 90, 16, 5, wl, .6)
        for x in (44, 58, 72): A(d, f'M{x},9.6 Q{x + 2},12 {x},13.4', sw=.9, stroke=P['metal_d']); A(d, f'M{x},22.4 Q{x + 2},20 {x},18.6', sw=.9, stroke=P['metal_d'])
        gem = [(9, 16), (14, 10.6), (19, 16), (14, 21.4)]; G(d, gem, _WP(d), 1.4); d.emit.append(poly(gem, wl, sw=0, extra='opacity="0.55"'))
    elif k == 'kul':
        G(d, [(2.4, 5), (30, 3), (36, 9), (28, 16), (36, 23), (30, 29), (2.4, 27)], _MD(d), 2.4)
        for sg in (-1, 1): G(d, [(24, 16 + sg * 12.6), (58, 16 + sg * 11), (66, 16 + sg * 6.4), (52, 16 + sg * 7.6), (30, 16 + sg * 8)], _M(d), 1.6)
        G(d, [(12, 9.6), (62, 10.4), (94, 16), (62, 21.6), (12, 22.4)], _M(d), 2); G(d, [(12, 9.6), (62, 10.4), (94, 16), (60, 14.4), (14, 14)], P['metal_l'], 0, extra='opacity="0.55"')
        _pl(d, [(18, 17.4), (30, 19), (44, 15.6), (60, 18), (76, 15.4), (90, 16)], wl, 1.6); Gl(d, 89, 16, 6, P['ember'], .6)
        R(d, 5, 13.4, 9, 5.2, _WP(d), sw=1.2); d.emit.append(rect(6.4, 14.8, 6.2, 2.4, wl, sw=0))
    else:
        wh = P['weapon']; R(d, 2.4, 3, 20, 26, P['metal'], sw=2.4); R(d, 20, 12, 72, 8, P['panel'], sw=1.6)
        for i in range(5): R(d, 26 + i * 12, 8.4, 9.4, 15.2, wh if i % 2 == 0 else P['metal_l'], sw=1.4); R(d, 28.6 + i * 12, 14.4, 4.2, 3.2, P['panel'], sw=0)
        LR(d, 86, 11.6, 7.6, 8.8, P['accent']); d.add(rect(86, 11.6, 7.6, 8.8, 'none', sw=1.2)); Gl(d, 90, 16, 6, P['accent'], .5)
        for y in (5, 24.4): R(d, 24, y, 60, 2.6, wh, sw=.8)
        R(d, 6.4, 8, 10, 16, wh, sw=1.3)
        for i in range(3):
            for q in range(2): LR(d, 8.2 + q * 3.6, 10 + i * 4.4, 2.6, 2.8, P['accent'] if (i + q) % 2 else P['panel'], .8)
    damage(d, 97, [(6, 4, W - 12, C - 8)], holes=1)
    return d


def kin_flak(st):
    """Uçaksavar 2×1 (namlu bandı x 44..61, y 5..27: GunCuts 'flak' satırı). Kehribar: şeritli mermi tamburu + bloklu üç kısa namlu.
    Mavi: cam kubbe + üç ince halkalı tüp. Korsan: kırmızı tambur + boyu tutmayan üç testere kesiği boru. Orun: inci + üç kristal diken.
    Kül: kor ağızlı taş + üç obsidyen kütük. Sayıcılar: beyaz kare + kırmızı uçlu üç beyaz çubuk."""
    k = st.key; d = Doc(2 * C, C); wl = P['weapon_l']; ys = (9.4, 16, 22.6)
    if k == 'mavi':
        R(d, 2.6, 4, 42, 24, _WH(d), rx=10, sw=2.4); A(d, 'M10,24.6 Q24,29 38,24.6', sw=1.4, stroke=st.p1)
        O(d, 14.6, 15, 8.4, _glass(d), 1.9); gloss(d, 9.4, 9.6, 4.6, 4.6); O(d, 14.6, 15, 2.6, P['armor_l'], .9)
        R(d, 27, 7, 15, 18, _ML(d), rx=4, sw=1.6); LL(d, 30, 16, 40, 16, wl, 1, .8)
        for y in ys: R(d, 44, y - 2, 16.4, 4, _WH(d), rx=2, sw=1.3); R(d, 55, y - 2.9, 2.4, 5.8, st.p1, rx=1, sw=.8); d.add(circ(60, y, 1.1, DARK, sw=0))
    elif k == 'korsan':
        _kscrap(d, 2.4, 4, 41, 24, 811, 2.4); G(d, [(24, 5.4), (41, 6.4), (40.6, 15), (26, 13.6)], _ML(d), 1); Bolt(d, [(27, 7.6), (38.6, 8.4)], .6)
        O(d, 13.6, 16, 8.6, _WP(d), 2); O(d, 13.6, 16, 3.4, P['metal_d'], 1.1)
        for a in range(0, 360, 72): L(d, *_cs(a, 4.4, 13.6, 16), *_cs(a, 7.8, 13.6, 16), P['weapon_d'], 1.1)
        R(d, 26, 15.6, 16, 10, _MD(d), sw=1.5); L(d, 28, 19, 40, 19, BRASS, 1.3); L(d, 28, 22.4, 40, 22.4, BRASS, 1.3)
        for y, x in zip(ys, (58, 61, 55.4)): R(d, 44, y - 2.5, x - 44, 5, _ML(d) if x > 56 else _M(d), sw=1.4); G(d, [(x - 3.4, y - 3.2), (x, y - 2.6), (x - .8, y + 3), (x - 3.4, y + 3.2)], P['metal_d'], .9); d.add(circ(x - 1.4, y, 1.2, '#0c0908', sw=0))
        R(d, 47.6, 5.4, 2.6, 21.2, _WP(d), sw=.9)
    elif k == 'orun':
        cr = _orc(d); E(d, 22, 16, 20, 12.6, _M(d), 2.4); A(d, 'M8,10 Q22,4.6 36,10', sw=1, stroke=P['metal_ll'], extra='opacity="0.7"')
        O(d, 14, 16, 7.4, d.radial('#ffffff', P['weapon'], wl), 1.8); d.emit.append(circ(14, 16, 5, wl, sw=0, extra='opacity="0.6"')); gloss(d, 9.6, 11.4, 4, 4)
        for (x, y) in ((27, 11), (31, 16), (27, 21)): Dot(d, x, y, .9, wl, .4)
        E(d, 40, 16, 5, 10.6, _ML(d), 1.6)
        for y in ys: G(d, [(44, y - 2.5), (53, y - 1.8), (61, y), (53, y + 1.8), (44, y + 2.5)], cr, 1.2); d.add(line(46, y, 59, y, '#ffffff', .7, .6)); d.emit.append(circ(59.4, y, .9, wl, sw=0))
    elif k == 'kul':
        _kslab(d, 2.6, 4, 41, 24, 2.4)
        Mouth(d, [(7, 16), (14, 9.6), (23, 16), (14, 22.4)], wl); L(d, 14, 11.4, 14, 20.6, INK, 1.4); Gl(d, 14, 16, 9, wl, .5)
        _pl(d, [(24, 9), (29, 11.6), (33, 8.6), (38, 10.4)], P['accent'], .9); G(d, [(28, 13), (42, 12.4), (42, 26), (30, 25.4), (26, 19)], _MD(d), 1.5)
        for y in ys: G(d, [(44, y - 2.8), (57, y - 2.4), (61, y - .6), (61, y + 1.4), (57, y + 2.6), (44, y + 2.8)], _ML(d), 1.3); d.emit.append(line(52, y, 60, y, wl, .9, .9)); d.add(line(52, y, 60, y, '#120c10', 1.4))
    elif k == 'orgu':
        wh = P['weapon']; R(d, 3, 3, 40, 26, P['metal'], sw=2.4); R(d, 6.6, 7.6, 16.8, 16.8, wh, sw=1.6); R(d, 10.4, 11.4, 9.2, 9.2, P['panel'], sw=1); LR(d, 13, 14, 4, 4, P['accent'])
        for i in range(3): R(d, 27, 7.6 + i * 6, 12, 4.4, P['metal_l'], sw=.9); LR(d, 29, 9 + i * 6, 2, 1.6, wl, .8)
        for y in ys: R(d, 44, y - 2.2, 13.6, 4.4, wh, sw=1.2); R(d, 49, y - 2.9, 2.4, 5.8, P['panel'], sw=.7); LR(d, 57.6, y - 1.5, 3.2, 3, P['accent'])
    else:
        A(d, plate_d(2, 4, 41, 24, st, 6), _M(d), 2.5); _hz(d, 4.6, 6.4, 2.6, 19.2, st, step=3)
        O(d, 16.6, 16, 8.6, _WP(d), 2); O(d, 16.6, 16, 5.4, P['metal_d'], 1.1); O(d, 16.6, 16, 1.6, P['metal_ll'], .8)
        for a in range(0, 360, 45): d.add(circ(*_cs(a, 3.5, 16.6, 16), .8, BRASS, sw=0))
        R(d, 27, 6.6, 16, 18.8, _ML(d), rx=1, sw=1.9); R(d, 29.4, 14.6, 11.4, 2.8, st.p1, sw=.6); Tube(d, 'M22,9 Q26,5.6 30,8.4', BRASS, 1.2); Bolt(d, [(29.6, 9), (40.4, 9), (29.6, 23), (40.4, 23)], .6)
        for y in ys:
            R(d, 44, y - 2.3, 12, 4.6, _M(d), sw=1.4); R(d, 54, y - 3, 6.6, 6, _MD(d), rx=1, sw=1.2)
            for x in (56, 58.4): L(d, x, y - 1.8, x, y + 1.8, INK, .9)
    damage(d, 81, [(4, 4, 40, 24)], holes=0)
    return d


def _not_kb(name, fn):
    old = PARTS[name]
    return lambda st: old(st) if st.key == 'kehribar' else fn(st)
_pdk = _not_kb('point_defense', kin_pd)
_tpk = _not_kb('torpedo_launcher', kin_torpedo)
PARTS.update({
    'point_defense': _pdk, 'pd_heavy': variant(_pdk, 3, R_BLUE), 'torpedo_launcher': _tpk,
    'flak_cannon': kin_flak, 'flak_t3': variant(kin_flak, 3, R_BLUE),
    'kul_dust': variant(kin_flak, 4, R_ASH, also=[('metal', ('#5a5258', '#3a3438', '#8a8088'))]),
})


# ================================================================ 3. SİLAH AİLELERİ (v0.61), altı ırk
def Hs(d, st, x, y, w, h, seed=1, sw=2.3, form=0):
    """Silah gövdesi: ırkın malzemesinde levha. v0.70: form silah ailesine göre silueti değiştirir (eskiden ırk başına tek biçimdi):
    0 düz blok, 1 basamaklı (arka blok + dar ön yaka), 2 yanaklı (dar gövde + arkada üst/alt kulak)."""
    if form == 1 and w > 12:
        _hs0(d, st, x + w * .58, y + h * .17, w * .42, h * .66, seed + 1, sw - .5); _hs0(d, st, x, y, w * .7, h, seed, sw); return
    if form == 2 and w > 12:
        for yy in (y, y + h * .7): _hs0(d, st, x, yy, w * .5, h * .3, seed + 2, sw - .5)
        _hs0(d, st, x + w * .04, y + h * .13, w * .96, h * .74, seed, sw); return
    _hs0(d, st, x, y, w, h, seed, sw)

def _hs0(d, st, x, y, w, h, seed=1, sw=2.3):
    k = st.key
    if k == 'mavi': R(d, x, y, w, h, _WH(d), rx=min(w, h) * .36, sw=sw)
    elif k == 'korsan': _kscrap(d, x, y, w, h, seed, sw)
    elif k == 'orun': E(d, x + w / 2.0, y + h / 2.0, w * .5, h * .52, _M(d), sw)
    elif k == 'kul': _kslab(d, x, y, w, h, sw)
    elif k == 'orgu': R(d, x, y, w, h, P['metal'], sw=sw)
    else: A(d, plate_d(x, y, w, h, st, min(w, h) * .22), _M(d), sw)

# Geri tepen namlu bandı, belge birimi (x0, x1, y0, y1): ShipView.GunCuts.cs ile aynı olmalı (--cuts basar).
CUTS = {'flak': (2, (43.6, 60.8, 5, 27)), 'gatling': (2, (20.8, 64, 5.9, 24.6)), 'scatter': (2, (24, 63.2, .6, 31.4)),
        'sniper': (3, (24, 96.2, 11.7, 23.7)), 'thermal': (2, (19.2, 72, 4, 25.6))}

def kin_gatling(st):
    """Gatling 2×1 (namlu demeti x 21.., y 6..24,5). Kehribar: altı delikli tambur + kelepçeli üç çelik namlu + fişek oluğu.
    Mavi: iki mavi bilezikte dört ince ray. Korsan: boyu ve kalınlığı tutmayan üç boru, tel sargı, çevirme kolu. Orun: asma halkayla bağlı üç kristal tüy.
    Kül: taş bilezikte üç obsidyen iğne. Sayıcılar: siyah boğumlu üç beyaz çubuk, kırmızı uç."""
    k = st.key; d = Doc(2 * C, C); wl = P['weapon_l']; ys = (9.6, 16, 22.4)
    Hs(d, st, 2.4, 4, 18.4, 24, 611)
    if k == 'mavi':
        for y in (8.2, 13.4, 18.6, 23.2): R(d, 21, y - 1.1, 41, 2.2, _WH(d), rx=1.1, sw=1)
        LL(d, 22, 16, 60, 16, wl, .9, .8)
        for x in (36, 53): Ering(d, x, 16, 1.4, 6.8, st.p1, 1.1)
        d.emit.append(circ(62, 16, .9, wl, sw=0)); O(d, 11.6, 16, 6.6, _glass(d), 1.7); gloss(d, 7.6, 11.6, 3.6, 3.6); O(d, 11.6, 16, 2, P['armor_l'], .8)
    elif k == 'korsan':
        for y, x1, hh in ((9.4, 60, 3.6), (16, 63.4, 4.4), (22.2, 56, 3.2)): R(d, 21, y - hh / 2, x1 - 21, hh, _ML(d) if hh > 4 else _M(d), sw=1.2); R(d, x1 - 2.6, y - hh / 2 - .7, 2.6, hh + 1.4, P['metal_d'], sw=.8)
        for x in (31, 32.6, 34.2, 47): L(d, x, 7, x + 1, 24.2, COPPER if x < 40 else P['weapon'], 1.2)
        O(d, 11, 13.6, 5.6, _MD(d), 1.5); Bar(d, 11, 13.6, 15.6, 8.6, P['metal_ll'], 1.3); O(d, 15.6, 8.6, 1.5, _WP(d), .8)
        R(d, 5, 20, 12, 6.4, _MD(d), sw=1.2); L(d, 6.6, 22.2, 15.4, 22.2, BRASS, 1.2); L(d, 6.6, 24.4, 15.4, 24.4, BRASS, 1.2)
    elif k == 'orun':
        cr = _orc(d)
        for y in ys: G(d, [(21, y - 2), (48, y - 1.5), (63, y), (48, y + 1.5), (21, y + 2)], cr, 1.1); d.add(line(24, y, 60, y, '#ffffff', .7, .6)); d.emit.append(poly([(52, y - .9), (62.4, y), (52, y + .9)], wl, sw=0))
        Ering(d, 33, 16, 1.6, 6.8, P['weapon'], 1.2); Ering(d, 45, 16, 1.2, 6.2, P['weapon'], 1)
        O(d, 11.6, 16, 5.6, d.radial('#ffffff', P['weapon'], wl), 1.5); d.emit.append(circ(11.6, 16, 3.6, wl, sw=0, extra='opacity="0.6"')); A(d, 'M5,9.6 Q11.6,5 18.4,9.6', sw=.9, stroke=P['metal_ll'], extra='opacity="0.7"')
    elif k == 'kul':
        for y in ys: G(d, [(21, y - 2.2), (56, y - 1.2), (63.4, y), (56, y + 1.2), (21, y + 2.2)], _KL(d), 1.1); d.emit.append(line(40, y, 62, y, wl, .7, .9)); d.add(line(40, y, 62, y, wl, .7))
        for x in (30, 46): p_ = [(x + 2, 6.8), (x - 1.4, 16), (x + 2, 24.2)]; d.add(f'<polyline points="{pts(p_)}" fill="none" stroke="{INK}" stroke-width="3.6"/>'); d.add(f'<polyline points="{pts(p_)}" fill="none" stroke="{P["metal_ll"]}" stroke-width="1.6"/>')
        Mouth(d, [(5.6, 16), (11, 11.6), (16.4, 16), (11, 20.4)], wl); L(d, 11, 12.8, 11, 19.2, INK, 1.2); Gl(d, 11, 16, 6, wl, .5)
    elif k == 'orgu':
        wh = P['weapon']
        for y in ys:
            R(d, 21, y - 1.5, 39, 3, wh, sw=1)
            for x in (31, 46): R(d, x, y - 2.3, 4, 4.6, P['panel'], sw=.8)
            LR(d, 60, y - 1.5, 3.4, 3, P['accent'])
        R(d, 5.4, 8.6, 12, 14.8, wh, sw=1.4)
        for i in range(3):
            for q in range(2): R(d, 7.4 + q * 4.6, 10.6 + i * 4.2, 3.2, 2.6, P['panel'], sw=0)
        LR(d, 7.4, 10.6, 3.2, 2.6, P['accent'])
    else:
        for y in ys: R(d, 21, y - 1.8, 42, 3.6, _ML(d), rx=.6, sw=1.2); d.add(line(23, y - .7, 58, y - .7, P['metal_ll'], .7, .7)); d.add(circ(62.4, y, .9, '#15120f', sw=0))
        for x in (34, 52): R(d, x, 6.4, 3.6, 18, P['metal_d'], rx=.8, sw=1.2); Bolt(d, [(x + 1.8, 12.8), (x + 1.8, 19.2)], .5)
        O(d, 12, 14, 7.2, _MD(d), 1.9)
        for a in range(0, 360, 60): d.add(circ(*_cs(a, 4.4, 12, 14), 1.3, '#15120f', sw=0))
        O(d, 12, 14, 1.4, P['metal_ll'], .7); _hz(d, 4.6, 23.4, 14, 2.6, st, step=3); Tube(d, 'M4.6,8 Q3.4,16 6,21.6', BRASS, 1.3)
    damage(d, 611, [(4, 5, 54, 22)], holes=1)
    return d


def kin_sniper(st):
    """Keskin nişancı 3×1 (namlu x 24.., y 12..23,7; dürbün üstte sabit). Kehribar: bilezikli uzun çelik namlu + yarıklı fren + pirinç dürbün.
    Mavi: aralarında ışık hattı olan ikiz ray + cam dürbün baloncuğu. Korsan: bantlı ek borular + teneke susturucu + eğik çubuk nişangâh.
    Orun: sarmal boynuz + sapın ucunda inci göz. Kül: kor damarlı obsidyen mızrak + yarık göz. Sayıcılar: siyah boğumlu ince beyaz ray + piksel nişangâh."""
    k = st.key; W = 3 * C; d = Doc(W, C); wl = P['weapon_l']
    Hs(d, st, 2.4, 4.6, 21, 23.6, 613, form=1)
    if k == 'mavi':
        for y in (14.8, 21): R(d, 24, y - 1.2, 70, 2.4, _WH(d), rx=1.2, sw=1)
        LL(d, 25, 17.9, 92, 17.9, wl, 1, .85)
        for x in (42, 62, 82): R(d, x, 12.6, 2.2, 10.6, st.p1, rx=1, sw=.8)
        d.emit.append(circ(94, 17.9, 1.1, wl, sw=0)); Gl(d, 94, 17.9, 4, wl, .5)
        E(d, 22, 7.6, 13, 3.6, _glass(d), 1.5); A(d, 'M12,6.6 Q22,4 32,6.6', sw=.9, stroke='#ffffff', extra='opacity="0.7"'); LO(d, 35.4, 7.6, 1.1, wl); O(d, 12, 18, 4, _glass(d), 1.3)
    elif k == 'korsan':
        R(d, 24, 15.4, 34, 5, _ML(d), sw=1.4); R(d, 56, 14.6, 28, 6.2, _M(d), sw=1.4); R(d, 80, 13, 14.6, 9.6, _MD(d), sw=1.5)
        for x in (83.6, 87.2, 90.8): L(d, x, 14.4, x, 21.2, '#0c0908', 1.1)
        for x in (40, 55, 57.4): R(d, x, 14.2, 2, 7.4, P['cream'], sw=.6)
        R(d, 68, 13.8, 2.6, 8, _WP(d), sw=.8)
        R(d, 9, 5.6, 25, 5.2, _MD(d), rx=1, sw=1.4); R(d, 32, 5, 4, 6.4, _ML(d), sw=1); LO(d, 37, 8.2, 1.2, wl); L(d, 16, 6.6, 26, 9.6, P['metal_ll'], .7, .7)
        L(d, 14, 10.8, 14, 13.6, INK, 1.8); L(d, 28, 10.8, 29, 14.6, INK, 1.8); Bolt(d, [(6, 25), (19, 25.4)], .7)
    elif k == 'orun':
        cr = _orc(d)
        G(d, [(24, 13.6), (60, 15), (86, 16.8), (95.4, 17.9), (86, 19.2), (60, 21), (24, 22.6)], _ML(d), 1.6)
        for x in range(29, 84, 6): L(d, x, 14.4 + (x - 24) * .04, x + 3.4, 22 - (x - 24) * .05, P['metal_d'], .9, .8)
        LP(d, [(84, 16.8), (95.4, 17.9), (84, 19.2)], wl, .9, .9); Gl(d, 93, 17.9, 4, wl, .5)
        A(d, 'M12,12 Q13,6.6 22,6.4 Q30,6.4 34,8', sw=2.6); A(d, 'M12,12 Q13,6.6 22,6.4 Q30,6.4 34,8', sw=1.2, stroke=P['metal_ll'])
        O(d, 36, 8.2, 3.2, d.radial('#ffffff', P['weapon'], wl), 1.2); d.emit.append(circ(36, 8.2, 2, wl, sw=0, extra='opacity="0.7"')); gem = [(8, 18), (12.6, 13.6), (17.2, 18), (12.6, 22.4)]; G(d, gem, cr, 1.1)
    elif k == 'kul':
        G(d, [(24, 12.6), (70, 14.4), (95.6, 17.9), (70, 21.4), (24, 23.2)], _M(d), 1.8); G(d, [(24, 12.6), (70, 14.4), (95.6, 17.9), (68, 16.8), (26, 16.2)], P['metal_l'], 0, extra='opacity="0.5"')
        _pl(d, [(28, 19), (40, 20), (52, 17.4), (64, 19), (78, 17.2), (93, 17.9)], wl, 1.2); Gl(d, 93, 17.9, 4, P['ember'], .5)
        G(d, [(10, 10.6), (16, 4.6), (34, 5.6), (38, 8.6), (32, 11)], _ML(d), 1.4); Mouth(d, [(20, 8), (27, 6.6), (34.6, 8.2), (27, 9.6)], wl, .9, .8)
        Mouth(d, [(6.6, 18.4), (11.6, 14.6), (16.6, 18.4), (11.6, 22.2)], wl); L(d, 11.6, 15.8, 11.6, 21, INK, 1.1)
    elif k == 'orgu':
        wh = P['weapon']; R(d, 24, 16.6, 66, 2.6, wh, sw=1)
        for x in (34, 46, 58, 70, 82): R(d, x, 14.4, 4.6, 7, P['panel'] if x != 58 else wh, sw=.9)
        LR(d, 90, 15.6, 5, 4.6, P['accent']); Gl(d, 93, 17.9, 4, P['accent'], .4)
        R(d, 8, 5.6, 28, 4.4, wh, sw=1.2); LR(d, 32.4, 6.6, 2.6, 2.4, P['accent']); R(d, 12, 5.6, 3, 4.4, P['panel'], sw=0); R(d, 22, 5.6, 3, 4.4, P['panel'], sw=0)
        R(d, 6, 13.6, 13, 10.6, wh, sw=1.3); R(d, 8.6, 16.2, 7.8, 5.4, P['panel'], sw=0); LR(d, 11, 17.6, 3, 2.6, P['accent'])
    else:
        R(d, 24, 15.2, 64, 5.4, _ML(d), rx=.8, sw=1.5); d.add(line(26, 16.8, 84, 16.8, P['metal_ll'], .8, .7))
        for x in (44, 66): R(d, x, 13, 3.6, 9.8, P['metal_d'], rx=.8, sw=1.2)
        R(d, 86, 12.6, 9, 10.6, _MD(d), rx=.8, sw=1.5)
        for x in (88.4, 91.4): L(d, x, 14.2, x, 21.6, '#15120f', 1.1)
        R(d, 12, 5, 24, 5.6, _cl(d, BRASS), rx=2.6, sw=1.5); R(d, 8, 4.2, 5.6, 7.2, P['metal_d'], rx=1.6, sw=1.2); LO(d, 37.4, 7.8, 1.6, wl); Gl(d, 37.4, 7.8, 4, wl, .5)
        L(d, 18, 10.6, 18, 13.4, INK, 1.8); L(d, 30, 10.6, 30, 14.6, INK, 1.8); _hz(d, 4.6, 23.6, 16, 2.6, st, step=3); Bar(d, 13, 16, 18.6, 20.6, P['metal_ll'], 1.4); O(d, 18.6, 20.6, 1.5, _WP(d), .8)
    damage(d, 613, [(4, 5, W - 10, 22)], holes=1)
    return d


def kin_scatter(st):
    """Saçma topu 2×1 (kesim x 24). Kehribar: kısa kalın boyun + delikli huni, ısı kalkanı kayışı. Mavi: seramik yakada yelpaze açan beş ince tüp.
    Korsan: kayışla bağlı beş kesik boru (ördek ayağı). Orun: açılmış beş kristal yapraklı çiçek. Kül: dişli iki çene, kor boğaz. Sayıcılar: basamakla genişleyen üç sıra kare ağız."""
    k = st.key; d = Doc(2 * C, C); wl = P['weapon_l']
    Hs(d, st, 2.4, 4, 21.4, 24, 615, form=2)
    if k == 'mavi':
        for a in (-26, 26, -13, 13, 0):
            T = _rot(22, 16, a); G(d, [T(2, -1.5), T(37, -1.9), T(37, 1.9), T(2, 1.5)], _WH(d), 1); d.add(circ(*T(37.4, 0), 1.1, DARK, sw=0))
        A(d, 'M52,2.6 Q57.6,16 52,29.4', sw=3.4); A(d, 'M52,2.6 Q57.6,16 52,29.4', sw=1.6, stroke=st.p1)
        E(d, 27.4, 16, 3.4, 8.6, _ML(d), 1.4); O(d, 12.6, 16, 6, _glass(d), 1.6); gloss(d, 9, 12.2, 3.4, 3.4)
    elif k == 'korsan':
        for y, x1, hh in ((5.6, 57, 4.6), (10.6, 62, 5), (16.4, 59, 5.6), (22.2, 63, 4.6), (27, 55, 4.4)):
            R(d, 24, y - hh / 2, x1 - 24, hh, _ML(d) if hh > 4.8 else _M(d), sw=1.2); d.add(rect(x1 - 2, y - hh / 2 + .9, 1.6, hh - 1.8, '#0c0908', sw=0))
        R(d, 34, 2.4, 3.4, 27.4, _WP(d), sw=1); R(d, 47, 3.6, 2.4, 25, P['metal_d'], sw=.8); Bolt(d, [(35.7, 6), (35.7, 26)], .6)
        R(d, 6, 9, 13, 14, _MD(d), sw=1.4); L(d, 8, 13, 17, 13, BRASS, 1.3); L(d, 8, 16.4, 17, 16.4, BRASS, 1.3); L(d, 8, 19.8, 17, 19.8, '#c8402a', 1.3)
    elif k == 'orun':
        cr = _orc(d); Hal(d, 34, 16, 14, 12, wl, .6)
        for a in (-52, 52, -26, 26, 0):
            T = _rot(25, 16, a); ln = 37 if a == 0 else 33 if abs(a) < 30 else 25
            G(d, [T(0, -2.4), T(ln * .55, -4.2), T(ln, 0), T(ln * .55, 4.2), T(0, 2.4)], cr, 1.2); d.add(line(*T(3, 0), *T(ln - 3, 0), '#ffffff', .7, .6)); d.emit.append(poly([T(4, 0), T(ln * .5, -1.6), T(ln * .8, 0), T(ln * .5, 1.6)], wl, sw=0, extra='opacity="0.5"'))
        O(d, 13, 16, 6, d.radial('#ffffff', P['weapon'], wl), 1.6); d.emit.append(circ(13, 16, 4, wl, sw=0, extra='opacity="0.6"'))
    elif k == 'kul':
        Hal(d, 38, 16, 16, 9, wl, .7); G(d, [(24, 11), (60, 13.4), (60, 18.6), (24, 21)], '#120c10', 1); d.emit.append(poly([(26, 13), (58, 14.4), (58, 17.6), (26, 19)], wl, sw=0, extra='opacity="0.85"'))
        for sg in (-1, 1):
            G(d, [(24, 16 + sg * 5), (24, 16 + sg * 12), (46, 16 + sg * 14.6), (62.6, 16 + sg * 9), (60, 16 + sg * 3.4)], _ML(d) if sg < 0 else _M(d), 1.6)
            for x in (32, 40, 48, 55): G(d, [(x - 2.4, 16 + sg * 4.6), (x + .6, 16 + sg * .8), (x + 2.4, 16 + sg * 4.2)], P['metal_ll'], .7)
        Mouth(d, [(6.6, 16), (12.6, 11), (18.6, 16), (12.6, 21)], wl); L(d, 12.6, 12.4, 12.6, 19.6, INK, 1.2)
    elif k == 'orgu':
        wh = P['weapon']; R(d, 24, 9.6, 12, 12.8, P['panel'], sw=1.4); R(d, 36, 6, 12, 20, P['metal_l'], sw=1.4); R(d, 48, 2.4, 14.6, 27.2, wh, sw=1.6)
        for i in range(4):
            for q in range(2): R(d, 50.4 + q * 6, 4.8 + i * 6.2, 4.2, 4.2, P['panel'], sw=0)
        LR(d, 40, 14, 4, 4, P['accent']); R(d, 6.4, 9.4, 12, 13.2, wh, sw=1.3); R(d, 9, 12, 6.8, 8, P['panel'], sw=0)
    else:
        R(d, 24, 10.4, 18, 11.2, _ML(d), sw=1.7); G(d, [(40, 8.6), (60, 2.6), (62.4, 4.6), (62.4, 27.4), (60, 29.4), (40, 23.4)], _M(d), 2)
        G(d, [(56.4, 5.4), (61.4, 4.2), (61.4, 27.8), (56.4, 26.6)], '#15120f', .9)
        for y in (8.4, 13.4, 18.6, 23.6): d.add(circ(58.8, y, 1.3, P['metal_l'], sw=0))
        R(d, 41.4, 6.6, 3.4, 18.8, _WP(d), sw=1.1); R(d, 29, 9, 3, 14, P['metal_d'], sw=.9); L(d, 46, 9, 55, 6.4, P['metal_ll'], .8, .7)
        R(d, 7, 10, 11.6, 12, _WP(d), rx=1.2, sw=1.4); _hz(d, 5, 5.4, 16, 2.6, st, step=3); Bolt(d, [(6, 25.4), (20.4, 25.4)], .7)
    damage(d, 615, [(4, 5, 54, 22)], holes=1)
    return d


def kin_pulse(st):
    """Darbe lazeri 2×1. Kehribar: üç bakır kondansatör sargısı + doluluk lambaları. Mavi: ince rayda küçülen üç cam mercek.
    Korsan: el feneri namlusu + üstüne bantlanmış üç kavanoz kondansatör. Orun: sapta büyüyen üç kristal boğum. Kül: ileri bakan üç kor köşebent.
    Sayıcılar: rayda küçülen üç beyaz kare çerçeve."""
    k = st.key; d = Doc(2 * C, C); wl = P['weapon_l']
    Hs(d, st, 2.4, 4, 20, 24, 617, form=1)
    if k == 'mavi':
        R(d, 22, 15, 40, 2, _ML(d), rx=1, sw=.9); LL(d, 23, 16, 61, 16, wl, .7, .8)
        for i, x in enumerate((30, 42, 53)):
            ry = 10.6 - i * 2; E(d, x, 16, 2.6, ry, _glass(d), 1.4); d.emit.append(_ell(x, 16, 1.4, ry * .8, wl, 0, extra='opacity="0.75"')); A(d, Pd('M{},{} Q{},{} {},{}', x - 1.4, 16 - ry * .7, x - 2.2, 16, x - 1.4, 16 + ry * .7), sw=.7, stroke='#ffffff', extra='opacity="0.7"')
        LO(d, 61.4, 16, 1.4, '#ffffff'); Gl(d, 61, 16, 5, wl, .6); O(d, 12, 16, 6, _glass(d), 1.6); LO(d, 12, 16, 2, wl, .8)
    elif k == 'korsan':
        R(d, 22, 15.6, 30, 8, _ML(d), sw=1.5); G(d, [(50, 14.4), (61, 12), (62.6, 13.4), (62.6, 25.8), (61, 27.2), (50, 24.8)], _MD(d), 1.5); LR(d, 59.6, 14.6, 2.2, 10, wl); Gl(d, 61, 19.6, 6, wl, .5)
        for i, x in enumerate((25, 34, 43)):
            R(d, x, 5, 6.4, 9.6, '#243038', rx=1, sw=1.2); LR(d, x + 1.4, 12.6 - (i + 1) * 2, 3.6, (i + 1) * 2, wl, .85); R(d, x - .6, 4, 7.6, 2.2, P['metal_d'], sw=.7)
        L(d, 23, 11.6, 51, 12.6, P['cream'], 1.4, .9); Tube(d, 'M18,9 Q21,5 25,7', P['weapon'], 1); R(d, 6, 11, 11, 11, _MD(d), sw=1.3); Dot(d, 11.4, 16.4, 1.4, wl, .5)
    elif k == 'orun':
        cr = _orc(d); A(d, 'M21,17 Q40,13 62,16', sw=3.2); A(d, 'M21,17 Q40,13 62,16', sw=1.5, stroke=P['metal_ll'])
        for i, (x, y) in enumerate(((29, 15.6), (41, 14.8), (53, 15.2))):
            r = 4.4 + i * 1.5; p_ = [(x - r * .7, y), (x, y - r), (x + r * .7, y), (x, y + r)]
            G(d, p_, cr, 1.2); d.emit.append(poly(p_, wl, sw=0, extra=f'opacity="{.35 + i * .2}"')); L(d, x, y - r * .7, x, y + r * .7, '#ffffff', .7, .7)
        LP(d, [(58, 14.4), (63.4, 16), (58, 17.6)], wl, .9, .8); Gl(d, 53, 15.2, 8, wl, .5); O(d, 12.4, 16, 5.4, d.radial('#ffffff', P['weapon'], wl), 1.5); d.emit.append(circ(12.4, 16, 3.4, wl, sw=0, extra='opacity="0.6"'))
    elif k == 'kul':
        G(d, [(21, 13.4), (56, 14.6), (63, 16), (56, 17.4), (21, 18.6)], _MD(d), 1.4)
        for i, x in enumerate((28, 39, 50)):
            p_ = [(x, 6 + i * 1.6), (x + 6, 16), (x, 26 - i * 1.6)]
            d.add(f'<polyline points="{pts(p_)}" fill="none" stroke="{INK}" stroke-width="5"/>'); d.add(f'<polyline points="{pts(p_)}" fill="none" stroke="{P["metal_l"]}" stroke-width="2.8"/>'); _pl(d, p_, wl, .9)
        Gl(d, 56, 16, 6, wl, .5); Mouth(d, [(6, 16), (12, 11), (18, 16), (12, 21)], wl); L(d, 12, 12.4, 12, 19.6, INK, 1.2)
    elif k == 'orgu':
        wh = P['weapon']; R(d, 22, 15, 40, 2, wh, sw=.8)
        for i, x in enumerate((30, 42, 53)):
            a = 9.6 - i * 2.2; d.add(rect(x - 2, 16 - a, 4, a * 2, 'none', sw=3.2)); d.add(rect(x - 2, 16 - a, 4, a * 2, 'none', sw=1.5, stroke=wh)); LR(d, x - 1, 15, 2, 2, wl)
        LR(d, 59.6, 14, 4, 4, P['accent']); Gl(d, 61, 16, 5, P['accent'], .5); R(d, 6, 9.6, 12, 12.8, wh, sw=1.3); R(d, 8.6, 12.2, 6.8, 7.6, P['panel'], sw=0); LR(d, 10.6, 14.6, 2.8, 2.8, wl)
    else:
        R(d, 22, 12.4, 36, 7.2, _ML(d), rx=.8, sw=1.6); R(d, 56, 10.4, 6.6, 11.2, _MD(d), rx=1, sw=1.4); LR(d, 60.4, 12.6, 1.8, 6.8, wl); Gl(d, 61, 16, 5, wl, .6)
        for i, x in enumerate((27, 37, 47)):
            for q in range(3): Bar(d, x + q * 2.2, 10.6, x + q * 2.2, 21.4, COPPER, 1.1)
            Dot(d, x + 2.2, 25.4, .9, wl, .3 + i * .15)
        Tube(d, 'M20,8 H50', BRASS, 1); R(d, 6.6, 10, 11, 12, _WP(d), rx=1.4, sw=1.4); LR(d, 8.6, 14.6, 7, 2.8, wl); _hz(d, 5, 5, 14, 2.4, st, step=3)
    damage(d, 617, [(4, 5, 54, 22)], holes=1)
    return d


def kin_disruptor(st):
    """Kalkan bozucu 2×1. Kehribar: porselen izolatörlü iki sanayi çatalı + bobin. Mavi: yumuşak diyapazon + asılı hale. Korsan: dişli iki akü maşası, arada kıvılcım.
    Orun: iki hilal boynuz arasında inci. Kül: iki diş arasında kor kırığı. Sayıcılar: iki beyaz çubuk arasında çerçeveli kırmızı kare."""
    k = st.key; d = Doc(2 * C, C); wl = P['weapon_l']
    Hs(d, st, 2.4, 4, 21, 24, 619, form=2)
    if k == 'mavi':
        for sg in (-1, 1): A(d, Pd('M{},{} C{},{} {},{} {},{} L{},{} C{},{} {},{} {},{} Z', 20, 16 + sg * 3, 26, 16 + sg * 13, 44, 16 + sg * 12, 62, 16 + sg * 9, 62, 16 + sg * 6.6, 46, 16 + sg * 9, 30, 16 + sg * 9.6, 24, 16 + sg * 2), _WH(d), 1.6)
        Ering(d, 46, 16, 5.4, 5.4, P['armor_l'], 1.4); d.emit.append(circ(46, 16, 5.4, 'none', sw=1.2, stroke=wl, extra='opacity="0.9"')); LO(d, 46, 16, 1.6, '#ffffff'); Gl(d, 46, 16, 9, wl, .7)
        O(d, 12.6, 16, 6, _glass(d), 1.6); LO(d, 12.6, 16, 2.2, wl, .8); gloss(d, 9, 12.2, 3.4, 3.4)
    elif k == 'korsan':
        for sg, x1 in ((-1, 62), (1, 58)):
            y = 16 + sg * 9; G(d, [(21, y - 2.6), (x1, y - 2 + sg), (x1, y + 2 + sg), (21, y + 2.6)], _ML(d) if sg < 0 else _M(d), 1.5)
            for x in range(38, x1 - 2, 5): G(d, [(x, y - sg * 2.4), (x + 2, y - sg * 5.6), (x + 4, y - sg * 2.4)], P['metal_ll'], .8)
            R(d, 26, y - 3.4, 8, 6.8, _WP(d) if sg < 0 else '#243038', rx=1, sw=1)
        _pl(d, [(40, 12), (44, 17), (48, 13.6), (52, 19), (56, 15)], wl, 1.3); Gl(d, 48, 16, 8, wl, .6)
        R(d, 6, 9.6, 12, 12.8, _MD(d), sw=1.4); R(d, 8, 7.6, 2.6, 2.4, P['weapon'], sw=.6); R(d, 13.4, 7.6, 2.6, 2.4, P['metal_ll'], sw=.6); Tube(d, 'M9.4,7.6 Q14,2 26,6.4', P['weapon'], .9); Tube(d, 'M14.6,22.6 Q18,29 26,25.6', '#243038', .9)
    elif k == 'orun':
        for sg in (-1, 1): A(d, Pd('M{},{} C{},{} {},{} {},{} C{},{} {},{} {},{} Z', 20, 16 + sg * 2, 28, 16 + sg * 17, 52, 16 + sg * 14, 62, 16 + sg * 3.6, 52, 16 + sg * 9, 34, 16 + sg * 9.6, 24, 16 + sg * 1), _ML(d) if sg < 0 else _M(d), 1.6)
        O(d, 45, 16, 4.6, d.radial('#ffffff', P['weapon'], wl), 1.3); d.emit.append(circ(45, 16, 3.6, wl, sw=0, extra='opacity="0.8"')); Gl(d, 45, 16, 9, wl, .7)
        for (x, y) in ((33, 8.6), (43, 6.6), (53, 9.4), (33, 23.4), (43, 25.4), (53, 22.6)): d.emit.append(circ(x, y, .8, wl, sw=0)); d.add(circ(x, y, .8, wl, sw=.3))
        gem = [(8, 16), (13, 10.6), (18, 16), (13, 21.4)]; G(d, gem, _orc(d), 1.3); d.emit.append(poly(gem, wl, sw=0, extra='opacity="0.4"'))
    elif k == 'kul':
        for sg in (-1, 1): G(d, [(21, 16 + sg * 3), (24, 16 + sg * 12.6), (44, 16 + sg * 11.6), (63, 16 + sg * 4.6), (46, 16 + sg * 7), (28, 16 + sg * 6)], _ML(d) if sg < 0 else _M(d), 1.6)
        sh = [(38, 16), (44, 12.4), (52, 16), (45, 19.6)]; LP(d, sh, wl, .9, 1.1); Gl(d, 45, 16, 9, wl, .7)
        _pl(d, [(30, 9.4), (36, 10.6), (40, 8.6)], wl, .8); _pl(d, [(30, 22.6), (36, 21.4), (41, 23.4)], wl, .8); Mouth(d, [(6.6, 16), (12.6, 11), (18.6, 16), (12.6, 21)], wl); L(d, 12.6, 12.4, 12.6, 19.6, INK, 1.2)
    elif k == 'orgu':
        wh = P['weapon']
        for y in (5, 23.6): R(d, 21, y, 41, 3.4, wh, sw=1.1); R(d, 34, y - .6, 3, 4.6, P['panel'], sw=.7); R(d, 50, y - .6, 3, 4.6, P['panel'], sw=.7)
        d.add(rect(40.6, 10.6, 10.8, 10.8, 'none', sw=3)); d.add(rect(40.6, 10.6, 10.8, 10.8, 'none', sw=1.4, stroke=wh)); LR(d, 43.6, 13.6, 4.8, 4.8, wl); Gl(d, 46, 16, 9, wl, .6)
        LL(d, 23, 16, 39, 16, wl, .8, .7); R(d, 6.4, 9.6, 12, 12.8, wh, sw=1.3); LR(d, 10.4, 13.6, 4, 4.8, P['accent'])
    else:
        for sg in (-1, 1):
            y = 16 + sg * 9; R(d, 21, y - 2.4, 40, 4.8, _ML(d), rx=.8, sw=1.5); G(d, [(59, y - 2.4), (63, y - sg * 3.4 - 1), (63, y - sg * 3.4 + 1.6), (59, y + 2.4)], P['metal_d'], 1)
            for x in (30, 44): R(d, x, y - 3.6, 5, 7.2, _cl(d, P['cream']), rx=1.4, sw=1); L(d, x + 2.5, y - 3.6, x + 2.5, y + 3.6, P['metal_d'], .7)
        d.add(circ(46, 16, 4.8, 'none', sw=3.6)); Lit(d, circ(46, 16, 4.8, 'none', sw=2, stroke=wl)); Gl(d, 46, 16, 9, wl, .7); LL(d, 26, 16, 39, 16, wl, 1.2, .8)
        for q in range(4): Bar(d, 8.6 + q * 2.6, 9.6, 8.6 + q * 2.6, 22.4, COPPER, 1.3)
        _hz(d, 5, 24.4, 15, 2.4, st, step=3)
    damage(d, 619, [(4, 5, 54, 22)], holes=1)
    return d


def kin_thermal(st):
    """Isıl mızrak 2×1 (namlu x 19,2.., y 4..25,6). Kehribar: kalın namlu + beş soğutma levhası + akkor ağız. Mavi: seramik tüpte üç akkor cam halka + mercek.
    Korsan: kaynak hamlacı borusu + araba ızgarası radyatör. Orun: iki yana yapraklanan mercan sap + kristal uç. Kül: kor çatlaklı sütun, eriyik uç.
    Sayıcılar: simetrik altı ince beyaz kanat + kırmızı uç bloğu."""
    k = st.key; d = Doc(2 * C, C); wl = P['weapon_l']
    Hs(d, st, 2.4, 4.6, 16.6, 23, 621)
    if k == 'mavi':
        R(d, 19.4, 11.4, 38, 9.2, _WH(d), rx=4.6, sw=1.6); L(d, 23, 13.6, 52, 13.6, '#ffffff', 1, .6)
        for x in (29, 38, 47): Ering(d, x, 16, 1.8, 7.6, P['armor_l'], 1.2); d.emit.append(_ell(x, 16, 1.8, 7.6, 'none', 0, extra=f'stroke="{wl}" stroke-width="1.1" opacity="0.8"'))
        E(d, 58.6, 16, 3.4, 6.4, _glass(d, P['weapon'], wl, P['weapon_d']), 1.4); d.emit.append(_ell(58.6, 16, 2.4, 5, wl, 0, extra='opacity="0.9"')); Gl(d, 59, 16, 7, wl, .7); O(d, 10.6, 16, 5, _glass(d), 1.5)
    elif k == 'korsan':
        R(d, 19.4, 12.6, 36, 6.8, _ML(d), sw=1.5); R(d, 27, 5.4, 20, 19.6, _MD(d), sw=1.4)
        for x in range(29, 46, 3): L(d, x, 6.6, x, 23.8, P['metal_l'], 1.1); d.emit.append(line(x, 12, x, 20, wl, .6, .45))
        G(d, [(53, 11), (62, 13), (63.4, 16), (62, 19), (53, 21)], '#1c2630', 1.4); LP(d, [(57, 13.6), (62.6, 16), (57, 18.4)], wl, .95, .7); Gl(d, 60, 16, 7, wl, .8)
        R(d, 49, 10.6, 2.6, 10.8, _WP(d), sw=.8); Tube(d, 'M14,8 Q20,3.4 27,7', COPPER, 1.1); R(d, 5.6, 10, 9.6, 12, '#243038', rx=3, sw=1.4); R(d, 8.4, 8, 4, 2.4, BRASS, sw=.7)
    elif k == 'orun':
        cr = _orc(d); A(d, 'M19.4,16 H56', sw=5.6); A(d, 'M19.4,16 H56', sw=3.2, stroke=P['metal_l'])
        for i, x in enumerate(range(24, 52, 5)):
            sg = 1 if i % 2 else -1
            A(d, Pd('M{},{} Q{},{} {},{} Q{},{} {},{} Z', x, 16 + sg * 1.4, x + 1, 16 + sg * 8, x + 6, 16 + sg * 9.4, x + 5, 16 + sg * 4, x + 3.4, 16 + sg * 1.4), _ML(d), 1.1); d.emit.append(line(x + 2, 16 + sg * 3, x + 4.6, 16 + sg * 7.6, wl, .7, .6))
        G(d, [(52, 12.6), (63.6, 16), (52, 19.4)], cr, 1.3); d.emit.append(poly([(54, 14.2), (62.6, 16), (54, 17.8)], wl, sw=0, extra='opacity="0.9"')); Gl(d, 59, 16, 7, wl, .8); O(d, 10.6, 16, 4.6, d.radial('#ffffff', P['weapon'], wl), 1.4)
    elif k == 'kul':
        G(d, [(19.4, 8.6), (52, 9.6), (63.4, 16), (52, 22.4), (19.4, 23.4)], _M(d), 1.9); G(d, [(19.4, 8.6), (52, 9.6), (63.4, 16), (50, 13.4), (21, 13)], P['metal_l'], 0, extra='opacity="0.5"')
        _pl(d, [(22, 17), (29, 19.6), (35, 15.4), (42, 18.6), (48, 14.6), (55, 17), (62, 16)], wl, 1.5)
        for (x, y, dx, dy) in ((29, 19.6, 2, 3), (35, 15.4, 2, -4), (42, 18.6, 3, 2.6), (48, 14.6, 2, -3)): _pl(d, [(x, y), (x + dx, y + dy)], wl, .9)
        LP(d, [(56, 13.4), (63.4, 16), (56, 18.6)], wl, .9, .7); Gl(d, 60, 16, 7, wl, .8); Mouth(d, [(5.6, 16), (10.6, 11.6), (15.6, 16), (10.6, 20.4)], wl)
    elif k == 'orgu':
        wh = P['weapon']; R(d, 19.4, 14.4, 38, 3.2, P['metal_l'], sw=1)
        for i, x in enumerate((24, 29.6, 35.2, 40.8, 46.4, 52)):
            hh = 10.4 - abs(i - 2.5) * 1.6; R(d, x, 16 - hh, 2.4, hh * 2, wh, sw=.9); d.emit.append(rect(x + .7, 16 - hh * .5, 1, hh, wl, sw=0, extra='opacity="0.5"'))
        LR(d, 57, 12.4, 6.4, 7.2, P['accent']); d.add(rect(57, 12.4, 6.4, 7.2, 'none', sw=1.1)); Gl(d, 60, 16, 7, P['accent'], .7); R(d, 5.6, 10, 10, 12, wh, sw=1.3); R(d, 8, 12.4, 5.2, 7.2, P['panel'], sw=0)
    else:
        R(d, 19.4, 11.4, 34, 9.2, _ML(d), rx=.8, sw=1.7)
        for x in (25, 30, 35, 40, 45): R(d, x, 4.6, 2.4, 20.6, P['metal_d'], sw=1); d.emit.append(line(x + 1.2, 12, x + 1.2, 20, wl, .9, .5))
        G(d, [(52, 9.4), (61.6, 12.4), (63, 16), (61.6, 19.6), (52, 22.6)], _WP(d), 1.7); d.emit.append(poly([(56, 12.4), (62, 14), (62, 18), (56, 19.6)], wl, sw=0, extra='opacity="0.95"')); Gl(d, 60, 16, 7, wl, .8)
        R(d, 5.6, 9.6, 10.6, 12.8, _WP(d), rx=1.6, sw=1.4); Bolt(d, [(5.4, 25.6), (16, 25.6)], .6); Tube(d, 'M11,9.6 Q13,5.4 19.6,6', COPPER, 1.1)
    damage(d, 621, [(4, 5, 54, 22)], holes=1)
    return d


def kin_thrower(st):
    """Plazma püskürtücü 2×1. Kehribar: kuşaklı krem tank + vana çarkı + konik lüle. Mavi: cam küre tank + ince borazan. Korsan: iki bidon + hortum + ağzı yanık boru.
    Orun: ışıyan kese + zambak ağız. Kül: altıgen kor küpü + çene ağız. Sayıcılar: çekirdekli küp tank + basamaklı kare ağız."""
    k = st.key; d = Doc(2 * C, C); wl = P['weapon_l']
    if k == 'mavi':
        Hs(d, st, 2.4, 5, 34, 22, 623, form=2); O(d, 20, 16, 9.6, _glass(d, P['weapon'], wl, P['weapon_d']), 1.9); d.emit.append(circ(20, 16, 6.6, wl, sw=0, extra='opacity="0.6"')); gloss(d, 14, 9.6, 5, 5)
        Ering(d, 20, 16, 12, 3.4, P['armor_l'], 1.1, rot=-20)
        A(d, 'M34,13.6 H46 C54,13 58,9 62,5.6 V26.4 C58,23 54,19 46,18.4 H34 Z', _WH(d), 1.7); E(d, 61, 16, 1.8, 9.6, DARK, 1); d.emit.append(_ell(61, 16, 1.2, 8.6, wl, 0, extra='opacity="0.9"')); Gl(d, 60, 16, 7, wl, .7)
    elif k == 'korsan':
        Hs(d, st, 2.4, 4, 36, 24, 623, form=2)
        for i, y in enumerate((6, 17)): R(d, 6 + i * 2, y, 20, 9.4, _WP(d) if i == 0 else _cl(d, '#2f5a8a'), rx=1.4, sw=1.4); R(d, 22 + i * 2, y - 1.4, 3.4, 2.4, P['metal_d'], sw=.7); L(d, 9 + i * 2, y + 3, 22 + i * 2, y + 3, '#ffffff', .8, .35)
        Tube(d, 'M26,10 Q34,8 34,15 Q34,19 40,17', '#243038', 1.6)
        R(d, 38, 12.6, 16, 7.6, _ML(d), sw=1.5); G(d, [(52, 10), (62, 7.4), (63, 9), (63, 24), (62, 25.4), (52, 23)], '#1c1410', 1.6); LR(d, 59.6, 10.6, 2.6, 12, wl); Gl(d, 60, 16.4, 7, wl, .7)
        R(d, 44, 11.4, 2.4, 10, P['cream'], sw=.6); Dot(d, 48, 9, .8, '#ffb060', .5)
    elif k == 'orun':
        E(d, 20, 16, 17, 12, _M(d), 2.2); E(d, 20, 16, 10.6, 7.4, P['weapon_d'], 1.4); d.emit.append(_ell(20, 16, 8.6, 5.6, wl, 0, extra='opacity="0.75"')); gloss(d, 12, 11, 6, 3.4); Gl(d, 20, 16, 11, wl, .5)
        A(d, 'M36,14 Q46,13.6 50,11 Q57,5 63,4 Q59,10 59,16 Q59,22 63,28 Q57,27 50,21 Q46,18.4 36,18 Z', _ML(d), 1.7)
        LP(d, [(53, 13.4), (60, 16), (53, 18.6)], wl, .9, .7); Gl(d, 58, 16, 7, wl, .7)
        for q in ('M8,9 Q20,3.6 32,9', 'M8,23 Q20,28.4 32,23'): A(d, q, sw=.9, stroke=P['metal_ll'], extra='opacity="0.7"')
    elif k == 'kul':
        Hs(d, st, 2.4, 4, 36, 24, 623, form=2); G(d, _ngon(19, 16, 10, 6, 0), _MD(d), 1.7); LP(d, _ngon(19, 16, 6, 6, 0), wl, .8, .9); G(d, _ngon(19, 16, 2.6, 6, 30), '#120c10', .7); Gl(d, 19, 16, 10, wl, .5)
        for sg in (-1, 1): G(d, [(38, 16 + sg * 2.4), (40, 16 + sg * 8), (54, 16 + sg * 12.6), (63.4, 16 + sg * 7.4), (56, 16 + sg * 3)], _ML(d) if sg < 0 else _M(d), 1.5)
        LP(d, [(40, 14.4), (58, 14), (60, 16), (58, 18), (40, 17.6)], wl, .9, .7); Gl(d, 58, 16, 7, wl, .7); _pl(d, [(29, 9), (33, 11), (36, 8.6)], P['accent'], .8)
    elif k == 'orgu':
        wh = P['weapon']; Hs(d, st, 3, 3, 34, 26, 623, form=2); R(d, 8, 7, 18, 18, wh, sw=1.6); R(d, 11.6, 10.6, 10.8, 10.8, P['panel'], sw=1); LR(d, 14.4, 13.4, 5.2, 5.2, wl); Gl(d, 17, 16, 8, wl, .5)
        for i, (x, a) in enumerate(((37, 3.6), (45, 6.4), (53, 9.6))): R(d, x, 16 - a, 8.6, a * 2, wh if i % 2 == 0 else P['metal_l'], sw=1.3)
        R(d, 59.6, 7.6, 3.4, 16.8, P['panel'], sw=.8); LR(d, 60.4, 9, 1.8, 14, wl); Gl(d, 60, 16, 7, wl, .6); LR(d, 29, 22, 2.6, 2.6, P['accent'])
    else:
        Hs(d, st, 2.4, 4, 36, 24, 623, form=2); R(d, 6.6, 8.4, 26, 15.2, _cl(d, P['cream']), rx=7.6, sw=1.9); R(d, 14, 8.4, 3, 15.2, st.p1, sw=.7); R(d, 26, 8.4, 1.6, 15.2, P['metal_d'], sw=0); d.add(line(10, 11.4, 27, 11.4, '#ffffff', 1.4, .6))
        O(d, 21, 16, 3.6, _WP(d), 1.2); d.emit.append(circ(21, 16, 2.2, wl, sw=0, extra='opacity="0.8"'))
        R(d, 36, 12.6, 13, 6.8, _ML(d), sw=1.6); O(d, 42, 8, 3.2, 'none', 1.6, stroke=P['weapon']); L(d, 42, 8, 42, 12.6, INK, 1.6)
        G(d, [(48, 11), (61, 6.6), (62.6, 9), (62.6, 23), (61, 25.4), (48, 21)], _MD(d), 1.9); G(d, [(57.4, 9), (61.6, 8), (61.6, 24), (57.4, 23)], '#120f14', .8)
        d.emit.append(poly([(58, 11), (61.4, 10), (61.4, 22), (58, 21)], wl, sw=0, extra='opacity="0.9"')); Gl(d, 60, 16, 7, wl, .7); _hz(d, 5, 4.6, 12, 2.4, st, step=3); Bolt(d, [(34.6, 6.4), (34.6, 25.6)], .6)
    damage(d, 623, [(4, 5, 54, 22)], holes=1)
    return d


def kin_salvo(st):
    """Roket salvosu 2×1, altı roket. Kehribar: iki sıra üç tüplük sandık + kumanda kutusu. Mavi: rayda kademeli altı ince ok. Korsan: halatla bağlı altı uyumsuz roket.
    Orun: petekte altı tohum oku. Kül: diş gibi dizili altı obsidyen kıymık. Sayıcılar: siyah çerçevede altı beyaz küp, kırmızı uç."""
    k = st.key; d = Doc(2 * C, C); wl = P['weapon_l']; tipc = '#c8402a'; ys = (7.6, 16, 24.4)
    if k == 'mavi':
        Hs(d, st, 2.4, 4, 16, 24, 625, form=1); O(d, 10.4, 16, 5, _glass(d), 1.5)
        for y in (4, 12.2, 20.6): R(d, 16, y + 3, 44, 1.4, _ML(d), sw=.7)
        for i, y in enumerate(ys):
            for x0 in ((18, 39) if i != 1 else (22, 43)):
                A(d, Pd('M{},{} H{} Q{},{} {},{} Q{},{} {},{} H{} Z', x0, y - 2.6, x0 + 11, x0 + 17, y - 2.4, x0 + 19.6, y, x0 + 17, y + 2.4, x0 + 11, y + 2.6, x0), _WH(d), 1.2)
                A(d, Pd('M{},{} Q{},{} {},{} Q{},{} {},{} Z', x0 + 12, y - 2.5, x0 + 17, y - 2.3, x0 + 19.6, y, x0 + 17, y + 2.3, x0 + 12, y + 2.5), st.p1, .8); G(d, [(x0, y - 2.6), (x0 - 2.4, y - 4.2), (x0 + 3, y - 2.6)], st.p1, .7)
    elif k == 'korsan':
        Hs(d, st, 2.4, 4, 14, 24, 625, form=1)
        spec = ((6.6, 14, 58, _ML, tipc), (6.6, 36, 62, _M, P['cream']), (15.6, 16, 62.6, _M, tipc), (15.8, 40, 57, _ML, tipc), (24.6, 14, 55, _ML, P['cream']), (25, 38, 63, _M, tipc))
        for i, (y, xa, xb, fl_, tc) in enumerate(spec[::2] + spec[1::2]):
            hh = 3 + (i % 3) * .3; R(d, xa, y - hh, xb - xa - 5, hh * 2, fl_(d), sw=1.2); G(d, [(xb - 5, y - hh), (xb, y), (xb - 5, y + hh)], tc, 1.1); G(d, [(xa, y - hh), (xa - 2, y - hh - 1.4), (xa + 3, y - hh)], P['metal_d'], .7)
        for x in (26, 28, 46): L(d, x, 2.6, x + 1.4, 29.4, P['accent'], 1.3)
        R(d, 5, 10, 8.6, 12, _MD(d), sw=1.3); Dot(d, 9.4, 13.4, .9, wl, .5); Dot(d, 9.4, 18.6, .9, '#ffb060', .5)
    elif k == 'orun':
        cr = _orc(d); E(d, 31, 16, 28.6, 13.4, _M(d), 2.3)
        for i, y in enumerate(ys):
            for x0 in ((12, 34) if i != 1 else (17, 39)):
                E(d, x0 + 8, y, 9.6, 3.4, '#143836', 1); G(d, [(x0 + 1, y - 1.9), (x0 + 12, y - 2.2), (x0 + 20.6, y), (x0 + 12, y + 2.2), (x0 + 1, y + 1.9)], cr, 1); d.emit.append(poly([(x0 + 14, y - 1), (x0 + 20, y), (x0 + 14, y + 1)], wl, sw=0)); d.add(line(x0 + 3, y, x0 + 18, y, '#ffffff', .6, .6))
    elif k == 'kul':
        Hs(d, st, 2.4, 4, 20, 24, 625, form=1); Mouth(d, [(6, 16), (11, 11.6), (16, 16), (11, 20.4)], wl)
        for i, y in enumerate(ys):
            for x0 in ((20, 40) if i != 1 else (23, 43)):
                G(d, [(x0, y - 3), (x0 + 12, y - 2.6), (x0 + 20, y), (x0 + 12, y + 2.6), (x0, y + 3)], _KL(d) if x0 > 30 else _ML(d), 1.2); d.emit.append(line(x0 + 10, y, x0 + 19, y, wl, .9, .9)); d.add(line(x0 + 10, y, x0 + 19, y, wl, .8))
        _pl(d, [(22, 11.6), (30, 12.4), (36, 11.2)], P['accent'], .7)
    elif k == 'orgu':
        wh = P['weapon']; R(d, 3, 3, 58, 26, P['metal'], sw=2.3)
        for y in ys:
            for x0 in (18, 39): R(d, x0, y - 3, 15, 6, wh, sw=1.1); R(d, x0 + 4, y - 3, 2.6, 6, P['panel'], sw=0); LR(d, x0 + 15, y - 2, 3.6, 4, P['accent'])
        R(d, 6, 8, 8.6, 16, wh, sw=1.2)
        for i in range(3): LR(d, 8.6, 10.4 + i * 4.4, 3.4, 2.6, wl if i else P['accent'], .8)
    else:
        A(d, plate_d(2, 2.6, 60, 26.8, st, 5), _M(d), 2.4); R(d, 15, 4.4, 45, 23.2, '#1d1714', rx=1, sw=1.2)
        for i, y in enumerate(ys):
            for j_, (x0, x1) in enumerate(((16.4, 36), (38.6, 58.4))):
                R(d, x0, y - 3.2, x1 - x0 - 3, 6.4, _ML(d) if (i + j_) % 2 else _cl(d, P['cream']), rx=1, sw=1.2); G(d, [(x1 - 4, y - 3.2), (x1 + 1.6, y), (x1 - 4, y + 3.2)], tipc, 1.1); R(d, x0 + 5, y - 3.2, 1.8, 6.4, st.p1, sw=0)
        R(d, 37, 4.4, 1.6, 23.2, P['metal_d'], sw=.7); R(d, 4.6, 8, 9, 16, _MD(d), rx=1.2, sw=1.5)
        for y in (12, 16, 20): Dot(d, 9, y, .9, wl, .4)
        _hz(d, 4.6, 4.6, 9, 2.2, st, step=3)
    damage(d, 625, [(6, 5, 52, 22)], holes=1)
    return d


PARTS.update({
    'gatling': variant(kin_gatling, 2), 'gatling_t4': variant(kin_gatling, 4, R_GOLD),
    'sniper_cannon': variant(kin_sniper, 2), 'sniper_t4': variant(kin_sniper, 4, R_CYAN),
    'scatter_cannon': kin_scatter, 'scatter_t3': variant(kin_scatter, 3, R_ORANGE),
    'pulse_laser': variant(kin_pulse, 2, R_TEAL), 'pulse_laser_t4': variant(kin_pulse, 4, R_CYAN),
    'disruptor': variant(kin_disruptor, 2, R_VIOLET), 'thermal_lance': variant(kin_thermal, 3, R_ORANGE),
    'plasma_thrower': variant(kin_thrower, 3, R_BLUE), 'rocket_salvo': variant(kin_salvo, 2),
})


# ================================================================ 4. MOTOR AİLELERİ (v0.61), altı ırk
# Gövde ve lüle 1. bölümdeki ırk çizimi (Kehribar'da kb_engine2); üstüne teknolojinin makinesi ırk başına ayrı çizilir.
_LV = (.95, .5, .14)
def _sig_pulse(d, st, bx, W, H, ramp, glow):
    """Darbe motoru: sırayla ateşleyen üç yanma odası (biri parlak, biri sönerken, biri karanlık)."""
    k = st.key; bw = W - bx; cx = bx + bw * .5; tone = _cl(d, ramp[0]); ys = (H * .24, H * .5, H * .76)
    def lit(shape, i): d.emit.append(shape.replace('/>', f' opacity="{_LV[i]}"/>'))
    if k == 'mavi':
        Ering(d, cx, H / 2.0, 9.6, H * .38, P['armor_l'], 1.2)
        for i, y in enumerate(ys): O(d, cx, y, 6.4, _glass(d, ramp[0], ramp[2], ramp[1]), 1.6); lit(circ(cx, y, 4.4, glow, sw=0), i); gloss(d, cx - 4, y - 4, 3, 3)
    elif k == 'korsan':
        for i, (y, w_, h_) in enumerate(((ys[0], 15, 11), (ys[1] + 1, 12, 13), (ys[2], 16, 10))):
            R(d, cx - w_ / 2 + i, y - h_ / 2, w_, h_, tone if i != 1 else _ML(d), rx=1.2, sw=1.5); R(d, cx - w_ / 2 + i - 1, y - h_ / 2, w_ + 2, 2.2, P['metal_d'], sw=.7)
            d.add(rect(cx - 3 + i, y - 1.4, 6, 3.6, '#160f0c', sw=.8)); lit(rect(cx - 2.4 + i, y - .9, 4.8, 2.6, glow, sw=0), i); Bar(d, bx + 1, y, cx - w_ / 2 + i, y + (i - 1), P['metal_ll'], 1.2)
        O(d, W - 9, H * .5, 4, _MD(d), 1.3); Bar(d, W - 9, H * .5, W - 6.4, H * .5 - 3, P['weapon'], 1.1)
    elif k == 'orun':
        A(d, Pd('M{},{} Q{},{} {},{} Q{},{} {},{}', cx + 7, ys[0], cx + 12, H * .37, cx + 6, ys[1], cx + 12, H * .63, cx + 7, ys[2]), sw=1.2, stroke=P['weapon_l'])
        for i, y in enumerate(ys): E(d, cx - 1, y, 7.6, 5.6, tone, 1.5, rot=(-14, 0, 14)[i]); lit(_ell(cx - 1, y, 5, 3.4, glow, 0), i); d.add(line(cx - 5, y - 2.6, cx, y - 3.6, '#ffffff', .9, .55))
    elif k == 'kul':
        for i, y in enumerate(ys):
            G(d, _ngon(cx - 1, y, 7.4, 5, i * 31), tone, 1.5); p_ = _ngon(cx - 1, y, 4.2, 5, i * 31 + 36); G(d, p_, '#120c10', .8); lit(poly(p_, glow, sw=0), i)
        _pl(d, [(cx + 6, ys[0] + 3), (cx + 10, H * .38), (cx + 7, ys[1])], P['weapon_l'], .9)
    elif k == 'orgu':
        wh = P['weapon']
        for i, y in enumerate(ys): R(d, cx - 8, y - 6, 16, 12, wh, sw=1.5); R(d, cx - 5, y - 3.4, 10, 6.8, P['panel'], sw=.8); lit(rect(cx - 3.6, y - 2.2, 7.2, 4.4, glow, sw=0), i); R(d, cx + 8, y - 1, 4, 2, ramp[0], sw=.6)
    else:
        R(d, cx - 8, H * .1, 16, H * .8, tone, rx=2.4, sw=1.9); R(d, cx - 9.4, H * .1, 18.8, 3.4, P['metal_d'], sw=.9); R(d, cx - 9.4, H * .9 - 3.4, 18.8, 3.4, P['metal_d'], sw=.9)
        for i, y in enumerate(ys):
            O(d, cx, y, 4.6, '#160f0c', 1.3); lit(circ(cx, y, 3.6, glow, sw=0), i); Bar(d, bx + 2, y, cx - 8, y, P['metal_ll'], 1.5); Bolt(d, [(cx - 5.6, y - 6.4), (cx + 5.6, y - 6.4)], .6)

def _sig_nuclear(d, st, bx, W, H, ramp, glow):
    """Nükleer motor: reaktör kabı."""
    k = st.key; bw = W - bx; cx = bx + bw * .5; cy = H / 2.0; tone = _cl(d, ramp[0]); r = 12.6
    if k == 'mavi':
        Ering(d, cx, cy, r + 4, r + 4, P['armor_l'], 1.4); O(d, cx, cy, r, _glass(d, ramp[0], ramp[2], ramp[1]), 1.9)
        for x in (-5.4, 0, 5.4): R(d, cx + x - 1.5, cy - 7 + abs(x) * .3, 3, 14 - abs(x) * .6, DARK, rx=1.5, sw=.8); d.emit.append(rect(cx + x - .9, cy - 6 + abs(x) * .3, 1.8, 12 - abs(x) * .6, glow, rx=.9, sw=0, extra='opacity="0.9"'))
        gloss(d, cx - 8.6, cy - 8.6, 6, 6); Gl(d, cx, cy, r * 1.5, glow, .5)
        for y in (H * .16, H * .84): E(d, cx, y, 8, 3, _ML(d), 1.2); Dot(d, cx, y, .9, glow, .4)
    elif k == 'korsan':
        R(d, cx - 10, cy - 17, 20, 34, tone, rx=2, sw=1.9)
        for y in (-11, 9): R(d, cx - 11, cy + y, 22, 2.6, P['metal_d'], sw=.8)
        for a in (90, 210, 330): d.add(circ(*_cs(a, 4.4, cx, cy - 1), 2.2, P['cream'], sw=.6))
        d.add(circ(cx, cy - 1, 1.2, P['cream'], sw=0)); _pl(d, [(cx - 8, cy + 14), (cx - 3, cy + 11.6), (cx + 1, cy + 15), (cx + 6, cy + 12.4)], glow, 1.3); Gl(d, cx, cy + 13, 8, glow, .5)
        for (x1, y1, x2, y2) in ((bx + 3, H * .18, cx - 10, cy - 14), (W - 5, H * .2, cx + 10, cy - 14), (bx + 3, H * .82, cx - 10, cy + 14), (W - 5, H * .8, cx + 10, cy + 14)): d.add(line(x1, y1, x2, y2, P['metal_ll'], 1.5, 1, 'butt').replace('/>', ' stroke-dasharray="2.4 1.6"/>'))
    elif k == 'orun':
        E(d, cx, cy, 11, 21, tone, 1.9); A(d, Pd('M{},{} Q{},{} {},{}', cx - 7, cy - 14, cx, cy - 19, cx + 7, cy - 14), sw=.9, stroke='#ffffff', extra='opacity="0.5"')
        for y in (-11, 0, 11): O(d, cx + (2 if y == 0 else -1.6), cy + y, 4, '#0f2a28', 1); LO(d, cx + (2 if y == 0 else -1.6), cy + y, 2.6, glow, .9)
        Gl(d, cx, cy, 16, glow, .5)
        for sg in (-1, 1): A(d, Pd('M{},{} Q{},{} {},{}', cx + sg * 11, cy, cx + sg * 15, cy + 12, cx + sg * 12, cy + 26), sw=1, stroke=P['weapon_l'])
    elif k == 'kul':
        G(d, [(cx - 4, cy - 23), (cx + 6, cy - 21), (cx + 11, cy - 6), (cx + 9, cy + 18), (cx + 2, cy + 24), (cx - 8, cy + 19), (cx - 11, cy - 4)], tone, 1.9)
        for y in (-12, 0, 12): Mouth(d, [(cx - 6, cy + y + 1), (cx, cy + y - 2.4), (cx + 6, cy + y + .4), (cx, cy + y + 2.6)], glow, .92, .9)
        Gl(d, cx, cy, 16, glow, .5); _pl(d, [(cx + 9, cy + 18), (cx + 13, cy + 24), (cx + 11, cy + 30)], P['weapon_l'], .9)
    elif k == 'orgu':
        wh = P['weapon']; R(d, cx - 11.4, cy - 18, 22.8, 36, P['panel'], sw=1.8)
        for i in range(3):
            for q in range(5):
                on = (i + q * 2) % 4 == 0; x, y = cx - 9.4 + i * 6.6, cy - 16 + q * 6.6
                R(d, x, y, 5.4, 5.4, ramp[0] if on else wh, sw=.8)
                if on: d.emit.append(rect(x + 1, y + 1, 3.4, 3.4, glow, sw=0, extra='opacity="0.9"'))
        Gl(d, cx, cy, 14, glow, .4)
    else:
        for q in range(5):
            y = H * (.16 + .17 * q)
            for sg in (-1, 1): Bar(d, cx + sg * (r + 4), y, cx + sg * (r + 6.4), y, ramp[2], 1.1)
        O(d, cx, cy, r + 3.4, P['metal_d'], 2.1); O(d, cx, cy, r, tone, 1.5); Bolt(d, [_cs(a, r + 1.7, cx, cy) for a in range(15, 360, 45)], .6)
        for a in (90, 210, 330):
            p_ = [(cx, cy)] + [_cs(a + t, r * .8, cx, cy) for t in (-28, -14, 0, 14, 28)]; G(d, p_, '#15120f', .8); d.emit.append(poly(p_, glow, sw=0, extra='opacity="0.85"'))
        O(d, cx, cy, r * .22, P['metal_d'], 1.1); Gl(d, cx, cy, r * 1.4, glow, .5)
        for y in (H * .1, H * .9): R(d, cx - 9, y - 2.6, 18, 5.2, _cl(d, ramp[1]), rx=2, sw=1.3)

def _sig_array(d, st, bx, W, H, ramp, glow):
    """İyon dizisi: dört lüleyi besleyen ortak hat."""
    k = st.key; bw = W - bx; cx = bx + bw * .5; cy = H / 2.0; ys = [(b + .5) * H / 4.0 for b in range(4)]; tone = _cl(d, ramp[0])
    if k == 'mavi':
        LL(d, cx, H * .1, cx, H * .9, glow, .9, .7)
        for y in ys: A(d, Pd('M{},{} Q{},{} {},{}', bx + 1, y, cx - 6, y, cx, y + (cy - y) * .2), sw=1, stroke=st.p1); O(d, cx, y + (cy - y) * .2, 3.6, _glass(d), 1.2); LO(d, cx, y + (cy - y) * .2, 1.4, glow)
        R(d, cx + 7, H * .2, 6, H * .6, tone, rx=3, sw=1.3)
    elif k == 'korsan':
        R(d, cx + 2, cy - 11, 12, 22, tone, rx=1, sw=1.7); R(d, cx + 4, cy - 13.4, 3, 2.4, P['weapon'], sw=.6); R(d, cx + 9, cy - 13.4, 3, 2.4, P['metal_ll'], sw=.6); L(d, cx + 4, cy - 4, cx + 12, cy - 4, P['metal_d'], 1); L(d, cx + 4, cy + 3, cx + 12, cy + 3, P['metal_d'], 1)
        for i, y in enumerate(ys): Tube(d, Pd('M{},{} Q{},{} {},{}', bx + 1, y, cx - 4, y + (4 if i % 2 else -4), cx + 2, cy - 7 + i * 4.6), (P['weapon'], '#243038', COPPER, P['cream'])[i], 1.1); Dot(d, bx + 3, y, .8, glow, .4)
    elif k == 'orun':
        for y in ys: q = Pd('M{},{} Q{},{} {},{}', bx + 2, y, cx - 2, y, cx + 4, cy); A(d, q, sw=2.6); A(d, q, sw=1.1, stroke=P['weapon_l']); d.emit.append(path(q, 'none', sw=.6, stroke=glow, extra='opacity="0.6"'))
        O(d, cx + 5, cy, 7, d.radial('#ffffff', ramp[2], ramp[0]), 1.6); d.emit.append(circ(cx + 5, cy, 5, glow, sw=0, extra='opacity="0.7"')); gloss(d, cx + 1, cy - 4.6, 3.6, 3.6); Gl(d, cx + 5, cy, 11, glow, .5)
    elif k == 'kul':
        for i, y in enumerate(ys): _pl(d, [(bx + 2, y), (bx + bw * .22, y + (2.4 if i % 2 else -2.4)), (cx - 2, y + (cy - y) * .5), (cx + 4, cy)], glow, 1)
        LP(d, [(cx + 4, cy - 9), (cx + 10, cy), (cx + 4, cy + 9), (cx - 1, cy)], ramp[0], .5, 1.4); L(d, cx + 4, cy - 6, cx + 4, cy + 6, glow, .9); Gl(d, cx + 4, cy, 10, glow, .5)
    elif k == 'orgu':
        wh = P['weapon']
        for i, y in enumerate(ys):
            xm = cx - 6 + (i % 2) * 3; yt = cy - 4.5 + i * 3
            for (x1, y1, x2, y2) in ((bx + 1, y, xm, y), (xm, y, xm, yt), (xm, yt, cx + 2, yt)): LL(d, x1, y1, x2, y2, glow, .9, .85)
        R(d, cx + 2, cy - 8, 12, 16, wh, sw=1.5); R(d, cx + 4.6, cy - 5.4, 6.8, 10.8, P['panel'], sw=.7); LR(d, cx + 6.4, cy - 1.6, 3.2, 3.2, P['accent'])
    else:
        Bar(d, cx - 5, H * .1, cx - 5, H * .9, COPPER, 2.4)
        for y in ys: Bar(d, bx + 1, y, cx - 5, y, COPPER, 1.5); Dot(d, cx - 5, y, 1.1, glow, .5)

def _sig_torch(d, st, bx, W, H, ramp, glow):
    """Füzyon meşalesi: küçük, çok parlak tek yanma noktası ve onu besleyen düzenek."""
    k = st.key; bw = W - bx; cx = bx + bw * .46; cy = H / 2.0; tone = _cl(d, ramp[0])
    def core(x, y, r): O(d, x, y, r, d.radial('#ffffff', ramp[2], ramp[0]), 1.4); d.emit.append(circ(x, y, r * .8, glow, sw=0, extra='opacity="0.95"')); d.emit.append(circ(x, y, r * .4, '#ffffff', sw=0)); Gl(d, x, y, r * 2.6, glow, .8)
    if k == 'mavi':
        for i, x in enumerate((cx + 9, cx + 2, cx - 4)): E(d, x, cy, 2.4, 14 - i * 3.6, _glass(d), 1.3); d.emit.append(_ell(x, cy, 1.2, 10 - i * 3, glow, 0, extra=f'opacity="{.3 + i * .25}"'))
        core(cx - 9, cy, 3); LL(d, cx - 6, cy, cx + 12, cy, glow, .7, .7)
    elif k == 'korsan':
        R(d, cx - 2, cy + 6, 17, 9.6, tone, rx=4.6, sw=1.6); R(d, cx + 14, cy + 9, 3, 3.6, BRASS, sw=.7); Tube(d, Pd('M{},{} Q{},{} {},{}', cx - 2, cy + 10, cx - 9, cy + 9, cx - 7, cy + 2), COPPER, 1.2)
        G(d, [(cx - 3, cy - 14), (cx + 12, cy - 12), (cx + 11, cy - 4), (cx - 2, cy - 5)], '#160f0c', 1.2); core(cx - 7, cy - 1, 3.4)
        Bar(d, cx + 3, cy - 9, cx - 3, cy - 3, P['metal_ll'], 1.3); Bolt(d, [(cx + 10, cy - 10)], .6)
    elif k == 'orun':
        cr = _orc(d); pr = [(cx - 9, cy), (cx + 6, cy - 11), (cx + 6, cy + 11)]
        for (x, y) in ((cx + 13, cy - 10), (cx + 14, cy), (cx + 13, cy + 10)): LL(d, cx + 6, cy + (y - cy) * .5, x, y, (glow, ramp[2], P['weapon_l'])[int((y - cy) / 10) + 1], .9, .8)
        G(d, pr, cr, 1.5); d.emit.append(poly([(cx - 6, cy), (cx + 4, cy - 7.6), (cx + 4, cy + 7.6)], glow, sw=0, extra='opacity="0.5"')); L(d, cx - 7, cy, cx + 5, cy, '#ffffff', .8, .7); core(cx - 9, cy, 2.4)
    elif k == 'kul':
        LP(d, [(cx - 12, cy), (cx + 2, cy - 3.6), (cx + 14, cy), (cx + 2, cy + 3.6)], glow, .9, 1.3); Gl(d, cx - 8, cy, 9, glow, .8)
        for sg in (-1, 1): G(d, [(cx - 4, cy + sg * 7), (cx + 12, cy + sg * 6), (cx + 15, cy + sg * 14), (cx + 2, cy + sg * 16)], _ML(d) if sg < 0 else tone, 1.4)
    elif k == 'orgu':
        wh = P['weapon']
        for y in (cy - 14, cy + 9.6): R(d, cx - 6, y, 20, 4.4, wh, sw=1.1); R(d, cx + 2, y, 3, 4.4, ramp[0], sw=0)
        G(d, _ngon(cx + 2, cy, 7.6, 4, 0), P['panel'], 1.5); LP(d, _ngon(cx + 2, cy, 4.4, 4, 0), glow, .95, .7); d.emit.append(poly(_ngon(cx + 2, cy, 2, 4, 0), '#ffffff', sw=0)); Gl(d, cx + 2, cy, 12, glow, .8); LL(d, cx - 10, cy, cx - 6, cy, glow, 1, .9)
    else:
        for sg in (-1, 1): Tube(d, Pd('M{},{} Q{},{} {},{}', cx + 13, cy + sg * 17, cx + 4, cy + sg * 15, cx - 1, cy + sg * 3), COPPER, 1.7); R(d, cx + 9, cy + sg * 17 - 3.4, 8, 6.8, tone, rx=1.4, sw=1.2)
        O(d, cx - 3, cy, 7.4, P['metal_d'], 1.8); Bolt(d, [_cs(a, 5.8, cx - 3, cy) for a in range(0, 360, 60)], .5); core(cx - 3, cy, 3.6)

def _grav(d, st, W, H, ramp, glow, seed):
    """Çekim motoru 2×2: lüle yok; ırkın kendi halka düzeni, ortada karanlık çekirdek."""
    k = st.key; c = W / 2.0; void = '#0d0a14'
    if k == 'mavi':
        R(d, 3, 3, W - 6, H - 6, _WH(d), rx=17, sw=2.6); O(d, c, c, 8, d.radial('#2a2440', void), 1.5)
        for rt in (0, 60, 120): Ering(d, c, c, 24, 8.6, P['armor_l'], 1.3, rot=rt); d.emit.append(f'<ellipse cx="{c}" cy="{c}" rx="24" ry="8.6" fill="none" stroke="{glow}" stroke-width="0.9" opacity="0.8" transform="rotate({rt} {c} {c})"/>')
        for a in (30, 150, 270): O(d, *_cs(a, 23.4, c, c), 2.2, _cl(d, ramp[0]), .9)
        Gl(d, c, c, 16, glow, .6)
    elif k == 'korsan':
        _kscrap(d, 3, 3, W - 6, H - 6, seed, 2.6); G(d, [(34, 5), (58, 6.6), (57.4, 24), (38, 21)], _ML(d), 1); Bolt(d, [(38, 8), (54.6, 9.4), (54, 20.6)], .8)
        for (x, y) in ((8, 8), (56, 56), (8, 56)): d.add(line(x, y, c + (x - c) * .46, c + (y - c) * .46, P['metal_ll'], 1.8, 1, 'butt').replace('/>', ' stroke-dasharray="2.6 1.8"/>'))
        for (ox, oy, r_, w_) in ((-2, 1, 21, 3.4), (2.4, -1.6, 13.6, 2.6)):
            d.add(circ(c + ox, c + oy, r_, 'none', sw=w_ + 2.4)); d.add(circ(c + ox, c + oy, r_, 'none', sw=w_, stroke=ramp[0], extra=f'stroke-dasharray="{f(r_ * .9)} {f(r_ * .14)}"')); d.emit.append(circ(c + ox, c + oy, r_, 'none', sw=.9, stroke=glow, extra='opacity="0.7"'))
        O(d, c + 1, c, 6.4, void, 1.5); Gl(d, c, c, 15, glow, .6); _pl(d, [(c - 4, c + 9), (c - 1, c + 12), (c + 3, c + 9.6)], '#ffb060', .9)
    elif k == 'orun':
        E(d, c, c, 29, 28.6, _M(d), 2.6); cr = _orc(d)
        for i, r_ in enumerate((23, 17, 11.4)):
            q = Pd('M{},{} A{},{} 0 1 1 {},{}', c + r_, c + i * 1.4, r_, r_, c - i * 2, c - r_ + i); A(d, q, sw=3.6 - i * .5); A(d, q, sw=1.8 - i * .3, stroke=ramp[i % 3]); d.emit.append(path(q, 'none', sw=.8, stroke=glow, extra=f'opacity="{.5 + i * .2}"'))
        O(d, c - 1, c + 1, 6.6, void, 1.4); gloss(d, c - 5, c - 3, 3, 3, .35); Gl(d, c, c, 15, glow, .6)
        for a in (20, 80, 140, 200, 260, 320): Dot(d, *_cs(a, 26, c, c), .8, glow, .4)
        G(d, [(c + 20, c + 16), (c + 27, c + 24), (c + 18, c + 22)], cr, 1)
    elif k == 'kul':
        _kslab(d, 3, 3, W - 6, H - 6, 2.6)
        for i, (r_, a0) in enumerate(((23, 0), (16, 30), (9.6, 0))):
            p_ = _ngon(c, c, r_, 6, a0); d.add(poly(p_, 'none', sw=4.6 - i)); d.add(poly(p_, 'none', sw=2.4 - i * .4, stroke=(P['metal_ll'], ramp[0], P['metal_l'])[i], extra=f'stroke-dasharray="{f(r_ * .8)} {f(r_ * .2)}"'))
            d.emit.append(poly(p_, 'none', sw=.9, stroke=glow, extra=f'opacity="{.45 + i * .2}"'))
        G(d, _ngon(c, c, 5.4, 6, 30), void, 1.2); Gl(d, c, c, 15, glow, .7); _pl(d, [(8, 50), (14, 54), (19, 51), (25, 57)], P['accent'], .9)
    elif k == 'orgu':
        wh = P['weapon']; R(d, 3, 3, W - 6, H - 6, P['metal'], sw=2.6)
        d.add(rect(9, 9, 46, 46, 'none', sw=5)); d.add(rect(9, 9, 46, 46, 'none', sw=2.6, stroke=wh)); p_ = _ngon(c, c, 20, 4, 0)
        d.add(poly(p_, 'none', sw=4.4)); d.add(poly(p_, 'none', sw=2.2, stroke=ramp[0])); d.emit.append(poly(p_, 'none', sw=1, stroke=glow, extra='opacity="0.8"'))
        R(d, c - 8, c - 8, 16, 16, void, sw=1.6); d.emit.append(rect(c - 8, c - 8, 16, 16, 'none', sw=1, stroke=glow, extra='opacity="0.8"')); Gl(d, c, c, 14, glow, .6)
        for (x, y) in ((9, 9), (55, 9), (9, 55), (55, 55)): R(d, x - 3, y - 3, 6, 6, wh, sw=1)
        LR(d, c - 1.6, c - 1.6, 3.2, 3.2, P['accent'])
    else:
        A(d, plate_d(3, 3, W - 6, H - 6, st, 10), _M(d), 2.6); _hz(d, 6, 6.4, 3, 20, st, step=4)
        for i, r_ in enumerate((23.6, 17, 10.6)):
            d.add(circ(c, c, r_, 'none', sw=5.4 - i)); d.add(circ(c, c, r_, 'none', sw=2.8 - i * .5, stroke=ramp[i % 3])); d.emit.append(circ(c, c, r_, 'none', sw=1, stroke=glow, extra=f'opacity="{.45 + .2 * i}"'))
        for a in (45, 135, 225, 315): T = _rot(*_cs(a, 23.6, c, c), a); G(d, [T(-3.6, -4), T(3.6, -4), T(3.6, 4), T(-3.6, 4)], _MD(d), 1.2)
        for a in (0, 180): Bar(d, *_cs(a, 10.6, c, c), *_cs(a, 17, c, c), P['metal_ll'], 1.6)
        for a in (90, 270): Bar(d, *_cs(a, 17, c, c), *_cs(a, 23.6, c, c), P['metal_ll'], 1.6)
        O(d, c, c, 5.6, void, 1.5); Gl(d, c, c, 14, glow, .7); Bolt(d, [(8, 56), (56, 8), (56, 56)], .9)

_TECH = {'pulse': ('petal', .5, 1, _sig_pulse), 'nuclear': ('bell', .42, 1, _sig_nuclear), 'array': ('ion', .42, 4, _sig_array), 'torch': ('coil', .5, 1, _sig_torch)}
def kin_engine(st, tech, wc, hc, ramp, glow, tier, seed):
    W, H = wc * C, hc * C
    if tech == 'grav':
        d = Doc(W, H); _grav(d, st, W, H, ramp, glow, seed); damage(d, seed, [(6, 5, W - 10, H - 10)], holes=1)
        return tier_trim(d, tier)
    nz, bxr, bells, sig = _TECH[tech]
    if st.key == 'kehribar':
        d = kb_engine2(st, wc, hc, ramp, glow, 'ion' if tech == 'array' else 'petal' if tech == 'pulse' else 'coil' if tech == 'torch' else 'smooth', bells, 1, False, seed); bx = W * .42
        if tech in ('pulse', 'array', 'torch'): R(d, bx + 3, 6, W - bx - 12, H - 12, _M(d), rx=1, sw=0)     # tür makinesinin yerini temizle
    else:
        d = Doc(W, H); bx = W * bxr; _E2[st.key](d, st, W, H, bx, bells, nz, None, ramp, glow, max(.5, min(W, H) / 64.0)); damage(d, seed, [(bx, 5, W - bx - 4, H - 10)], holes=1)
    sig(d, st, bx, W, H, ramp, glow)
    return tier_trim(d, tier)

PARTS.update({
    'engine_pulse': lambda st: kin_engine(st, 'pulse', 2, 2, R_ORANGE, '#ffb04a', 2, 631),
    'engine_nuclear': lambda st: kin_engine(st, 'nuclear', 2, 3, R_GREEN, '#ffd8ec', 3, 633),
    'engine_ion_array': lambda st: kin_engine(st, 'array', 2, 2, R_BLUE, '#7fd0ff', 3, 635),
    'engine_torch': lambda st: kin_engine(st, 'torch', 2, 2, R_CYAN, '#c8f8ff', 4, 637),
    'engine_grav': lambda st: kin_engine(st, 'grav', 2, 2, R_VIOLET, '#b89aff', 5, 639),
})


# ================================================================ 5. KORİDOR, PELERİNLER, CANLI GÖVDE
def kin_corridor(st):
    """Koridor 1×1 (palet ve uzak görünüm simgesi; yakında koridor kodla çizilir). Kehribar: ızgara sac + uyarı kenarı. Mavi: beyaz zemin + ışık şeridi.
    Korsan: yamalı tahta/sac. Orun: kaburgalı zar tünel. Kül: taş yol + kor çizgisi. Sayıcılar: dama karo."""
    k = st.key; d = Doc(C, C)
    if k == 'mavi':
        R(d, 2, 2, 28, 28, _WH(d), rx=5, sw=2.2); R(d, 2, 11, 28, 10, P['armor_l'], sw=0); LL(d, 4, 16, 28, 16, P['window'], 1.4, .8)
        for x in (9, 16, 23): R(d, x - .5, 5, 1, 4, st.p1, rx=.5, sw=0); R(d, x - .5, 23, 1, 4, st.p1, rx=.5, sw=0)
    elif k == 'korsan':
        _kscrap(d, 2, 2, 28, 28, 4191, 2.2)
        for i, y in enumerate((9, 16, 23)): L(d, 3, y + (i - 1) * .6, 29, y - (i - 1) * .4, P['metal_d'], 1)
        G(d, [(15, 9.6), (27, 10), (26.6, 22.6), (16, 22)], _ML(d), .9); Bolt(d, [(17, 11.6), (25, 12), (24.6, 20.6), (17.6, 20.4)], .5); L(d, 5, 5, 11, 6, P['weapon'], 1.4, .8)
    elif k == 'orun':
        R(d, 2, 2, 28, 28, _M(d), rx=9, sw=2.2); R(d, 2, 9.6, 28, 12.8, P['metal_d'], sw=0)
        for x in (7, 13, 19, 25): A(d, f'M{x},4 Q{x + 2.6},16 {x},28', sw=1, stroke=P['metal_ll'], extra='opacity="0.75"')
        for x in (10, 16, 22): d.emit.append(circ(x, 16, .9, P['window'], sw=0)); d.add(circ(x, 16, .9, P['window'], sw=.3))
    elif k == 'kul':
        _kslab(d, 2, 2, 28, 28, 2.2); G(d, [(2.6, 10.6), (29.4, 9.6), (29.4, 22), (2.6, 21.4)], P['metal_d'], .8)
        _pl(d, [(3, 16.4), (9, 15), (14, 17.4), (20, 15.4), (25, 17), (29, 15.8)], P['weapon_l'], 1); L(d, 11, 10.4, 12, 21.4, INK, .8, .7); L(d, 22, 10, 21, 21.6, INK, .8, .7)
    elif k == 'orgu':
        wh = P['weapon']; R(d, 2, 2, 28, 28, P['metal'], sw=2.2)
        for i in range(4):
            for q in range(2): R(d, 4 + i * 6.2, 9.6 + q * 6.4, 5.6, 5.8, wh if (i + q) % 2 else P['metal_l'], sw=.6)
        LR(d, 14.8, 4.4, 2.4, 2.4, P['accent'], .8); LR(d, 14.8, 25.2, 2.4, 2.4, P['accent'], .8)
    else:
        A(d, plate_d(2, 2, 28, 28, st, 5), _M(d), 2.2); R(d, 3.4, 9.6, 25.2, 12.8, _MD(d), sw=1)
        for x in range(6, 28, 3): L(d, x, 10.4, x, 21.6, P['metal_l'], .8, .8)
        _hz(d, 4.6, 5, 22.8, 2.4, st, step=3); _hz(d, 4.6, 24.6, 22.8, 2.4, st, step=3)
    damage(d, 419, [(4, 4, C - 8, C - 8)], holes=0)
    return tier_trim(d, 1)


def kin_cloak(st, dust):
    """Pelerinler 1×1 (benzersiz). Toz: ırkın toz kaynağı + dönen kül girdabı. Faz: ırkın biçimi üç kez kaymış hayalet olarak, ortada mor kristal."""
    k = st.key; d = Doc(C, C)
    if dust:
        ash = ('#8a8088', '#d8d0d4', '#6a6268')
        if k == 'mavi': R(d, 3, 3, 26, 26, _WH(d), rx=10, sw=2.2); O(d, 16, 16, 9.4, '#2a2e36', 1.5)
        elif k == 'korsan': _kscrap(d, 3, 3, 26, 26, 4251, 2.2); G(d, _ngon(16, 16, 10, 7, 10), '#241c18', 1.5); Bolt(d, _ngon(16, 16, 11.4, 7, 10)[::2], .5)
        elif k == 'orun': E(d, 16, 16, 13.4, 13, _M(d), 2.2); O(d, 16, 16, 9, '#143836', 1.4)
        elif k == 'kul': _kslab(d, 3, 3, 26, 26, 2.2); G(d, _ngon(16, 16, 9.6, 6, 0), '#141114', 1.4)
        elif k == 'orgu': R(d, 3, 3, 26, 26, P['metal'], sw=2.2); R(d, 7, 7, 18, 18, '#0c0d0f', sw=1.4)
        else: A(d, plate_d(3, 3, 26, 26, st, 6), _M(d), 2.2); O(d, 16, 16, 9.6, '#2a2628', 1.6); Bolt(d, [(6.4, 6.4), (25.6, 6.4), (6.4, 25.6), (25.6, 25.6)], .6)
        for arm in range(3):
            for i in range(8):
                a = arm * 120 + i * 27; r_ = 2 + i * .95; x, y = _cs(a, r_, 16, 16); sz = .45 + i * .06
                if k == 'orgu': d.add(rect(x - sz, y - sz, sz * 2, sz * 2, ash[i % 3], sw=0, extra=f'opacity="{f(1 - i * .08)}"'))
                elif k == 'kul': d.add(poly([(x - sz * 1.4, y), (x, y - sz), (x + sz * 1.4, y), (x, y + sz)], (P['weapon_l'], ash[1], ash[0])[i % 3], sw=0, extra=f'opacity="{f(1 - i * .08)}"'))
                else: d.add(circ(x, y, sz, (ash + ((P['window'],) if k in ('mavi', 'orun') else ()))[i % (4 if k in ('mavi', 'orun') else 3)], sw=0, extra=f'opacity="{f(1 - i * .08)}"'))
        O(d, 16, 16, 2, '#0d0b0c', .9); d.emit.append(circ(16, 16, 1, '#e8d8e0', sw=0)); Gl(d, 16, 16, 8, '#b8a8b0', .4)
    else:
        vio = '#c09aff'
        def shp(dx, fill, sw, stroke, op):
            ex = f'opacity="{op}"'; x, y = 8 + dx, 8 + dx * .6
            if k == 'mavi': return circ(x + 8, y + 8, 8.6, fill, sw=sw, stroke=stroke, extra=ex)
            if k == 'korsan': return poly([(x, y + 1), (x + 9, y - .6), (x + 16.6, y + 1.6), (x + 15.6, y + 15), (x + 7, y + 16.6), (x + .6, y + 14.6)], fill, sw=sw, stroke=stroke, extra=ex)
            if k == 'orun': return _ell(x + 8, y + 8, 7, 9.4, fill, sw, extra=ex).replace(f'stroke="{INK}"', f'stroke="{stroke}"')
            if k == 'kul': return poly([(x + 3, y - 1), (x + 14, y), (x + 17, y + 8), (x + 12, y + 17), (x + 2, y + 15), (x - 1, y + 6)], fill, sw=sw, stroke=stroke, extra=ex)
            if k == 'orgu': return rect(x, y, 16, 16, fill, sw=sw, stroke=stroke, extra=ex)
            return path(plate_d(x, y, 16, 16, st, 4.6), fill, sw=sw, stroke=stroke, extra=ex)
        for i, (dx, op) in enumerate(((-4.4, .3), (-2.2, .55), (0, 1))):
            if i < 2: s_ = shp(dx, 'none', 1.1, vio, op); d.add(s_); d.emit.append(s_)
            else: d.add(shp(dx, {'mavi': _WH(d), 'orgu': P['metal'], 'orun': _M(d)}.get(k, _M(d)), 1.7, INK, 1))
        cr = [(16, 10.4), (20, 16), (16, 21.6), (12, 16)] if k != 'orgu' else [(12.4, 12.4), (19.6, 12.4), (19.6, 19.6), (12.4, 19.6)]
        G(d, cr, d.cel('#8a5ad0', '#e0c8ff', '#5f3a9a'), 1.2); d.emit.append(poly(cr, vio, sw=0, extra='opacity="0.8"')); L(d, 16, 11.6, 16, 20.4, '#ffffff', .7, .6); Gl(d, 16, 16, 10, vio, .6)
        if k == 'kul': _pl(d, [(20, 20), (23, 22.6), (22, 25)], P['weapon_l'], .8)
        if k == 'kehribar': Bolt(d, [(10.4, 10.4), (21.6, 21.6)], .5)
    damage(d, 425, [(4, 4, C - 8, C - 8)], holes=0)
    return tier_trim(d, 5, True)


def kin_living(st):
    """Canlı gövde 2×1 (benzersiz): ırkın kendi levhasını saran canlı doku. Kehribar: perçinli sacı yarı örten pullar. Mavi: seramikte yosun damarları ve kabarcıklar.
    Korsan: zımbalanmış deri yamalar. Orun: yaprak pullu canlı kabuk. Kül: kor dikişli sivri pullar. Sayıcılar: kare kare büyüyen yeşil hücreler."""
    k = st.key; W = 2 * C; d = Doc(W, C); gl = '#c8ffa0'; gr = ('#5fa83a', '#4f9632', '#6fb84a'); s = []
    Hs(d, st, 2.4, 3, 59.2, 26, 4271, 2.4)
    edge = {'kehribar': 30, 'mavi': 64, 'korsan': 64, 'orun': 64, 'kul': 64, 'orgu': 64}[k]
    cid = d.clip({'mavi': '<rect x="3.8" y="4.4" width="56.4" height="23.2" rx="8.6"/>', 'orun': '<ellipse cx="32" cy="16" rx="28.4" ry="12.4"/>'}.get(k, f'<rect x="{4 if k != "kehribar" else 26}" y="4.6" width="{56 if k != "kehribar" else 34}" height="22.8"/>'))
    if k == 'mavi':
        rnd = random.Random(4271)
        for _ in range(26): x, y = rnd.uniform(6, 58), rnd.uniform(6, 26); s.append(circ(x, y, rnd.uniform(1.6, 4), _cl(d, gr[_ % 3]), sw=.9))
        for q in ('M4,20 Q18,10 30,18 Q44,26 60,12', 'M10,5 Q20,14 34,8 Q46,3 56,9'): d.emit.append(path(q, 'none', sw=1, stroke=gl, extra='opacity="0.7"'))
    elif k == 'korsan':
        for i, (x, y, w_, h_) in enumerate(((5, 5, 19, 12), (26, 4.6, 16, 10), (44, 6, 15, 13), (8, 17, 15, 10), (25, 15.6, 20, 11.6), (46, 19.6, 13, 8))):
            s.append(poly([(x, y + 1), (x + w_, y), (x + w_ - 1, y + h_), (x + 1, y + h_ - 1)], _cl(d, gr[i % 3]), sw=1.1))
            for t in (.25, .5, .75): s.append(line(x + w_ * t, y - 1, x + w_ * t, y + 1.6, P['metal_ll'], .9))
        for q in ((24, 6, 25, 15), (43, 7, 44.6, 18)): d.emit.append(line(*q, gl, .8, .7))
    elif k == 'kul':
        for j in range(4):
            for i in range(10): x, y = 3 + i * 6.6 + (j % 2) * 3.3, 4 + j * 6; s.append(poly([(x - 3.6, y), (x + 3.6, y), (x, y + 8)], _cl(d, ('#3f5a2a', '#35502a', '#4a6a30')[(i + j) % 3]), sw=.9))
        gl = P['weapon_l']
    elif k == 'orgu':
        rnd = random.Random(4272)
        for i in range(11):
            for j in range(4):
                if rnd.random() < .78 - abs(i - 5) * .06: s.append(rect(4.6 + i * 5, 5 + j * 5.6, 4.4, 5, gr[(i * 3 + j) % 3], sw=.7))
    else:
        lf = k == 'orun'
        for j in range(4):
            for i in range(9):
                x, y = 3 + i * 7.6 + (j % 2) * 3.8, 5 + j * 6.2
                s.append(path(f'M{f(x - 4.2)},{f(y)} Q{f(x)},{f(y + (11 if lf else 8.4))} {f(x + 4.2)},{f(y)} Z', _cl(d, (('#3fae98', '#2f9a86', '#59c2a8') if lf else gr)[(i + j) % 3]), sw=1))
                if lf: s.append(line(x, y + 1, x, y + 4.6, '#d8fff4', .6, .6))
    d.add(f'<g clip-path="url(#{cid})">' + ''.join(s) + '</g>')
    if k == 'kehribar': A(d, 'M26,4.6 Q22,10 26,16 Q30,22 26,27.4', sw=1.6); Bolt(d, [(7, 7), (20, 7), (7, 25), (20, 25)], .8); _hz(d, 5, 14.6, 17, 2.6, st, step=3)
    for (x, y) in ((14.4, 13), (33.4, 19.4), (48.6, 13), (40, 7), (56, 19.4))[(2 if k == 'kehribar' else 0):]:
        d.emit.append(path(f'M{f(x - 3.4)},{f(y + 2.2)} Q{f(x)},{f(y + 6.4)} {f(x + 3.4)},{f(y + 2.2)}', 'none', sw=1.1, stroke=gl, extra='opacity="0.85"')); Gl(d, x, y + 4, 5, gl, .4)
    damage(d, 427, [(4, 4, W - 8, C - 8)], holes=0)
    return tier_trim(d, 5, True)


PARTS.update({'corridor': kin_corridor, 'dust_cloak': lambda st: kin_cloak(st, True), 'phase_cloak': lambda st: kin_cloak(st, False), 'living_hull': kin_living})


# ================================================================ 6. v0.70: RAY TOPU, KOR TOPU, KEHRİBAR SÜRÜKLENME MOTORU
# Ray topu (cannon_t3) eskiden topun mavi şeritli kademe kopyasıydı. Artık kendi çizimi: ırk gövdesi + iki ray + arada ışıyan hat.
# Namlu bandı x 26.4..63.2, y 4..28 (belge birimi) = GunCuts "rail" satırı (altı ırkta aynı kesim).
RAILC = '#8fd8ff'
def kin_rail(st):
    W, H = 2 * C, C; d = Doc(W, H); k = st.key; cy = 16.0
    # raylar (kesimin sağında kalır: geri teper)
    if k == 'mavi':
        for y in (6.4, 20.8): R(d, 27, y, 35, 4.8, _WH(d), rx=2.4, sw=1.8)
        for x in (35, 46, 57): E(d, x, cy, 1.9, 10.6, _glass(d), 1.3)
    elif k == 'korsan':
        R(d, 27, 5.6, 35.4, 5.6, _M(d), sw=2); R(d, 27, 20.4, 28, 6.4, _ML(d), sw=2); R(d, 53, 19.6, 4.4, 8, P['metal_d'], sw=1.4)
        for x in (33, 43.6): R(d, x, 4.6, 3.4, 23, P['weapon'], sw=1.3)
        A(d, 'M30,12 Q38,16 31,20', sw=1.1, stroke=st.p1); Bolt(d, [(29.4, 8.4), (59, 8.4), (29.4, 23.6)], .8)
    elif k == 'orun':
        A(d, 'M27,5 C40,3.4 54,6 63,11.4 C52,12 40,12.6 27,12.4 Z', _ML(d), 2); A(d, 'M27,27 C40,28.6 54,26 63,20.6 C52,20 40,19.4 27,19.6 Z', _ML(d), 2)
        for x in (36, 47): G(d, [(x, 12.4), (x + 2.4, cy), (x, 19.6), (x - 2.4, cy)], _orc(d), 1.1)
    elif k == 'kul':
        G(d, [(27, 5), (58, 4), (63, 8.6), (60, 12.4), (27, 12)], _M(d), 2); G(d, [(27, 27), (58, 28), (63, 23.4), (60, 19.6), (27, 20)], _M(d), 2)
        for x in (35, 45, 55): G(d, [(x, 4.6), (x + 3, 4.6), (x + 1.6, 12), (x - 1.2, 12)], P['metal_d'], 1); G(d, [(x, 27.4), (x + 3, 27.4), (x + 1.6, 20), (x - 1.2, 20)], P['metal_d'], 1)
    elif k == 'orgu':
        for y in (6, 21.2):
            R(d, 27, y, 35.4, 4.8, P['metal'], sw=1.6)
            for i in range(5): R(d, 29 + i * 6.8, y + 1.1, 4.2, 2.6, P['weapon'] if i < 4 else P['accent'], sw=.6)
        for x in (38, 52): R(d, x, 5, 2.6, 22, P['metal_d'], sw=1)
    else:
        for y in (5.6, 20.6): R(d, 27, y, 35.6, 5.8, _ML(d), rx=1, sw=2)
        for x in (33, 43, 53): R(d, x, 4.4, 3.6, 23.2, _MD(d), rx=1, sw=1.5); Bolt(d, [(x + 1.8, 7), (x + 1.8, 25)], .7)
        _hz(d, 57.6, 5.6, 5, 5.8, st, step=2); _hz(d, 57.6, 20.6, 5, 5.8, st, step=2)
    LL(d, 28, cy, 60.6, cy, RAILC, 1.8, .95); d.emit.append(line(28, cy, 60.6, cy, '#ffffff', .7, .9))
    for x in (34.6, 44.6, 54.6): d.emit.append(_ell(x, cy, 1.2, 3.4, RAILC, 0, extra='opacity="0.8"'))
    Gl(d, 60, cy, 6, RAILC, .7)
    # kama ve kondansatör (sabit)
    Hs(d, st, 2.4, 4, 22.6, 24, 631, form=(2 if k in ('kehribar', 'kul') else 0))
    if k == 'mavi': O(d, 13.6, cy, 6.4, _glass(d), 1.6); LO(d, 13.6, cy, 2.6, RAILC); gloss(d, 9, 10, 5, 4)
    elif k == 'korsan': R(d, 7, 9.6, 12, 12.8, P['weapon'], sw=1.5); LR(d, 9.4, 12, 7.2, 3, RAILC); LR(d, 9.4, 17, 7.2, 3, RAILC); A(d, 'M19,12 Q24,9 26,13', sw=1, stroke=st.p1)
    elif k == 'orun': G(d, [(7.6, cy), (13.6, 9), (19.6, cy), (13.6, 23)], _orc(d), 1.5); LP(d, [(10.6, cy), (13.6, 12.6), (16.6, cy), (13.6, 19.4)], RAILC, .85, .7)
    elif k == 'kul': G(d, [(8, cy), (14, 10), (20, cy), (14, 22)], '#120d10', 1.3); LP(d, [(10.4, cy), (14, 12.4), (17.6, cy), (14, 19.6)], RAILC, .9, .7)
    elif k == 'orgu': R(d, 7.4, 9.6, 12.8, 12.8, P['weapon'], sw=1.4); R(d, 10.2, 12.4, 7.2, 7.2, P['panel'], sw=.9); LR(d, 12, 14.2, 3.6, 3.6, RAILC)
    else:
        R(d, 7, 9, 13, 14, _MD(d), rx=1.6, sw=1.6)
        for y in (11.4, 15, 18.6): LR(d, 9, y, 9, 2, RAILC, .9)
        Bolt(d, [(5.4, 7), (5.4, 25), (22, 7), (22, 25)], .8)
    Gl(d, 13.6, cy, 7, RAILC, .5)
    damage(d, 631, [(4, 5, 20, 22)], holes=0)
    return tier_trim(d, 3, False)

# Kor topu (Ocak Hanesi, 3x2): eskiden altı ırkta tek (Kehribar) çizimdi. Beş ırk için gövde ve namlu ırkın malzemesinde;
# kor kimliği (turuncu çekirdek + ağız) ortak. Namlu bandı x 42.4..96, y 12..51 = GunCuts "kor".
def kin_kor(st):
    W, H = 3 * C, 2 * C; d = Doc(W, H); k = st.key; cy = H / 2.0; em, eml = '#ff7a2a', '#ffe0a0'
    Hs(d, st, 43, 16, 46, 32, 641, 2.3)                               # namlu (kayar)
    for i, x in enumerate((50, 61, 72)):
        if k == 'mavi': E(d, x + 2, cy, 2.6, 17.4, _glass(d, '#e08a3a', '#ffd8a0', '#9a4a1a'), 1.3)
        elif k == 'orun': G(d, [(x, cy - 17), (x + 5, cy - 12), (x + 5, cy + 12), (x, cy + 17)], _orc(d), 1.2)
        elif k == 'orgu': R(d, x, cy - 15, 4.4, 30, P['weapon'] if i != 1 else P['accent'], sw=.9)
        elif k == 'kul': G(d, [(x, cy - 15), (x + 4.4, cy - 17), (x + 3, cy + 17), (x - 1, cy + 15)], P['metal_d'], 1.1); LL(d, x + 1.6, cy - 12, x + 1.6, cy + 12, em, .9, .85)
        else: R(d, x, cy - 16.6, 4.6, 33.2, P['weapon'], sw=1.3)
    O(d, 86.4, cy, 10.4, '#2a1a12', 2.2); O(d, 86.4, cy, 6.8, em, 1.1); d.emit.append(circ(86.4, cy, 5.8, eml, sw=0)); Gl(d, 86.4, cy, 20, em, .9)
    Hs(d, st, 2.4, 4, 39.4, 56, 643, 2.5, form=2)                     # kama (sabit)
    if k == 'orgu': R(d, 9, 21, 22, 22, P['weapon'], sw=1.6); R(d, 13, 25, 14, 14, '#2a1a12', sw=1); LR(d, 16.4, 28.4, 7.2, 7.2, em)
    elif k == 'kul': G(d, _ngon(20, cy, 11.4, 6, 0), '#120d10', 1.6); LP(d, _ngon(20, cy, 7, 6, 0), em, .9, .8); A(d, 'M8,12 L14,22 L10,30', sw=1, stroke=em)
    elif k == 'orun': E(d, 20, cy, 10.4, 12.4, _orc(d), 1.7); LO(d, 20, cy, 5.6, em); gloss(d, 13, 23, 7, 6)
    else: O(d, 20, cy, 10.6, '#3a2f22', 2); LO(d, 20, cy, 6.2, '#ffb347'); (gloss(d, 12, 22, 8, 6) if k == 'mavi' else Bolt(d, [(8, 10), (8, H - 10), (33, 10), (33, H - 10)], .9))
    Gl(d, 20, cy, 15, '#ffb347', .6)
    damage(d, 777, [(6, 6, 34, H - 12)], holes=1)
    return tier_trim(d, 5, True)

PARTS.update({'cannon_t3': kin_rail, 'kor_cannon': _not_kb('kor_cannon', kin_kor)})


def _cuts():
    """ShipView.GunCuts.cs için satırlar: belge birimi → dolgulu doku oranı (2 px/birim, 16 px dolgu)."""
    for fam, (wc, (x0, x1, y0, y1)) in CUTS.items():
        w = wc * 64 + 32.0
        print(f'["{fam}"] = Same(new({(16 + 2 * x0) / w:.3f}f, {min(1.0, (16 + 2 * x1) / w):.2f}f, {(16 + 2 * y0) / 96:.2f}f, {(16 + 2 * y1) / 96:.2f}f)),')
if '--cuts' in sys.argv and __name__ == '__main__': _cuts()
