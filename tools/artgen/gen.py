#!/usr/bin/env python3
"""Uzay vektör sanat üreticisi (v2).

Stil rehberi v2'ye (docs/stil-rehberi.md) göre SVG kaynakları yazar:
  art/source/{hulls,parts}/        oyunda kullanılan varsayılan şekil dili
  art/source/variants/<stil>/...   karşılaştırma için öbür cumhuriyetin şekil dili
  art/source/{stations,planets,gates,icons}/
Çıkan SVG'ler Inkscape ile elle düzenlenebilir; üretici yeniden çalışırsa üzerine yazar,
o yüzden elle düzenlenen dosyayı `KORU` listesine ekleyin.

Kullanım (depo kökünden):  python3 tools/artgen/gen.py [--default kehribar|mavi]
Sonra:  dotnet run --project tools/Uzay.ArtTool -- export
"""
import math, os, random, sys, zlib

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
C = 32            # @2x: bir hücre 32 px
INK = '#1e1a17'
KORU = set()      # elle düzenlenmiş, üzerine yazılmayacak dosyalar (ör. 'parts/bridge')

# ---------------------------------------------------------------- palet (stil rehberi)
P = dict(
    hull='#8a7f72', hull_d='#6a6158', hull_l='#a79c8e', hull_ll='#c2b8a9', panel='#4a423a',
    metal='#6e6a66', metal_d='#4b4845', metal_l='#8f8a84', metal_ll='#b0aaa2',
    reactor='#7f9a3a', reactor_glow='#d8ff7a', weapon='#b5473a', weapon_d='#8a3329', weapon_l='#d46a55',
    shield='#3f93a8', shield_d='#2c6b7c', shield_glow='#9ff0ff',
    armor='#a39a8c', armor_d='#7d7569', armor_l='#c4bcae',
    cargo='#8c6a45', cargo_d='#6b4f33', cargo_l='#ad8a5f',
    mining='#7b52b0', mining_d='#5a3a85', mining_glow='#e3b8ff',
    window='#9fd8ff', window_d='#4f8fb8', flame='#ffb347', ember='#ff7a2a', soot='#2a2420',
    accent='#f2d16b', cream='#efe6d2',
)

class Style:
    """Cumhuriyet şekil dili (karar 418): boya bölgeleri + köşe dili."""
    def __init__(self, key, name, p1, p1d, p1l, p2, p2d, trim, rounded):
        self.key, self.name = key, name
        self.p1, self.p1d, self.p1l = p1, p1d, p1l      # ana boya
        self.p2, self.p2d = p2, p2d                     # ikinci boya
        self.trim = trim                                # şerit/ayrıntı
        self.rounded = rounded

KEHRIBAR = Style('kehribar', 'Kehribar Cumhuriyeti', '#e0a23a', '#b67a22', '#f3c66c', '#5a3a2a', '#3d271c', '#efe6d2', False)
MAVI = Style('mavi', 'Mavi Birlik', '#4a90d9', '#2f66a6', '#8cc0f0', '#e8e4da', '#bfb9ad', '#1f3f66', True)
KORSAN = Style('korsan', 'Korsanlar', '#c0392b', '#8a2a20', '#e0604a', '#2a2420', '#1a1512', '#d9c9a8', False)
# Orun (görev 76, karar 419: türe özgü malzeme/şekil dili): yuvarlak kabuk + kenarlarda ışıyan kristal dikenler, deniz yeşili/mor.
ORUN = Style('orun', 'Orun', '#3fae98', '#2a7d6d', '#7fe0c8', '#6a4a9a', '#4a3270', '#d8fff4', True)
ORUN.crystal = ('#6a4a9a', '#9a7ad0', '#4a3270', '#b89aff', '#7fe0c8', '#d8fff4', '#3fae98')
# Kül (görev 79): gizem türü; kül grisi kabuk, kırmızımsı-pembe kor kristaller. Yalnız gövdeler kullanılır.
KUL = Style('kul', 'Kül', '#4a4448', '#2e2a2d', '#6a6268', '#c05a8a', '#8a3a62', '#e8b8cf', True)
KUL.crystal = ('#3a3038', '#5a4a56', '#241c22', '#ff6aa8', '#c05a8a', '#ffd0e6', '#8a3a62')
# Örgü (v0.44, yapay zekâ ağı): grafit gövde, soğuk beyaz-camgöbeği ışık, köşeli ve simetrik. Parçalar için genel palet de değişir (P_ORGU).
ORGU = Style('orgu', 'Sayıcılar', '#e6e6e0', '#a8a8a2', '#ffffff', '#16171a', '#0c0d0f', '#e03a2e', False)
P_ORGU = dict(
    hull='#e0e0da', hull_d='#a8a8a2', hull_l='#f4f4f0', hull_ll='#ffffff', panel='#141518',
    metal='#24262a', metal_d='#141518', metal_l='#3c4046', metal_ll='#5a6068',
    reactor='#8a2a24', reactor_glow='#ff6a58', weapon='#d8d8d2', weapon_d='#9a9a94', weapon_l='#ffffff',
    shield='#b8b8b4', shield_d='#7c7c78', shield_glow='#ffe0dc',
    armor='#e0e0da', armor_d='#a8a8a2', armor_l='#f8f8f4', cargo='#2c2e33', cargo_d='#1a1c20', cargo_l='#44484e',
    mining='#b03a30', mining_d='#7a2620', mining_glow='#ffb0a8',
    window='#ff6a58', window_d='#a02a22', flame='#ffffff', ember='#ff6a58', accent='#e03a2e', cream='#f0f0ec',
)
# ---- ırk gövde malzemesi (sanat turu v0.44, 3. bölüm): her ırkın kabuğu ayrı malzeme ve değer aralığı.
# Kehribar: sıcak pirinç-bej çelik. Mavi: soğuk beyaz seramik. Korsan: paslı koyu demir, yamalı. Orun: canlı deniz kabuğu.
# Kül: kömür karası, kor çatlaklı. Sayıcılar: beyaz-siyah dama.
KEHRIBAR.hullpal = dict(hull='#8f7f68', hull_d='#6b5d4b', hull_l='#ad9c82', hull_ll='#cbbb9f', panel='#4a3d2e')
MAVI.hullpal = dict(hull='#aebccb', hull_d='#7f8ea0', hull_l='#d3dde8', hull_ll='#eef3f8', panel='#5a6c82')
KORSAN.hullpal = dict(hull='#4f3d35', hull_d='#33261f', hull_l='#6b5247', hull_ll='#7d6254', panel='#1c1411', metal_d='#241a16')
KORSAN.jag = True
ORUN.hullpal = dict(hull='#2c6b66', hull_d='#1c4a49', hull_l='#3f8f86', hull_ll='#59ab9f', panel='#143836')
KUL.hullpal = dict(hull='#353034', hull_d='#211d21', hull_l='#423c41', hull_ll='#4d464b', panel='#141114', metal_d='#1a161a')

# ---- ırk parça malzemesi (sanat turu v0.44, 4. bölüm): silah, motor, reaktör ve gövde parçaları ırkın metalinde ve ışığında.
KEHRIBAR.partpal = dict(metal='#766a58', metal_d='#4f4638', metal_l='#9a8c74', metal_ll='#bdae94', accent='#f2c45a')
MAVI.partpal = dict(metal='#93a3b6', metal_d='#67778b', metal_l='#bccad8', metal_ll='#e4ecf4', panel='#4a5c72',
    weapon='#3f7fd0', weapon_d='#2a5a9a', weapon_l='#7fb8ff', flame='#bff0ff', ember='#4ab0ff', reactor='#3f93a8', reactor_glow='#9ff0ff',
    armor='#c3cfdb', armor_d='#93a3b6', armor_l='#eef3f8', cargo='#5f7fa8', cargo_d='#3f5f88', cargo_l='#86a6cc', accent='#bfe6ff', soot='#1c2430')
KORSAN.partpal = dict(metal='#4d3d34', metal_d='#2c211b', metal_l='#6b5444', metal_ll='#876c58', panel='#1c1411',
    weapon='#a8281e', weapon_d='#6e1a14', weapon_l='#d4503c', flame='#ff9a3a', ember='#e0401a', reactor='#8a5a1a', reactor_glow='#ffb84a',
    armor='#5d4a3e', armor_d='#3a2c25', armor_l='#7a6352', cargo='#4a3a2a', cargo_d='#2e2218', cargo_l='#665038', accent='#d9c9a8',
    shield='#7a3a30', shield_d='#4e241e', shield_glow='#ff9a7a', window='#ffb060', window_d='#a85a20')
ORUN.partpal = dict(metal='#2f6f68', metal_d='#1c4a49', metal_l='#3f8f86', metal_ll='#62b4a6', panel='#143836',
    weapon='#8a5ad0', weapon_d='#5f3a9a', weapon_l='#c09aff', flame='#d8fff4', ember='#7fe0c8', reactor='#6a4a9a', reactor_glow='#d8b8ff',
    armor='#3f8f86', armor_d='#2a6a64', armor_l='#62b4a6', cargo='#3a5a7a', cargo_d='#263e58', cargo_l='#54789c', accent='#b89aff',
    shield='#6a4a9a', shield_d='#4a3270', shield_glow='#d8b8ff', window='#b8fff0', window_d='#3fae98', mining='#3fae98', mining_d='#2a7d6d', mining_glow='#d8fff4')
KUL.partpal = dict(metal='#383237', metal_d='#201c20', metal_l='#4c444a', metal_ll='#62585f', panel='#141114',
    weapon='#c05a8a', weapon_d='#8a3a62', weapon_l='#ff8ab8', flame='#ffb0c8', ember='#ff5a7a', reactor='#8a3a3a', reactor_glow='#ff8a6a',
    armor='#423c41', armor_d='#2a252a', armor_l='#5a5158', cargo='#3a3038', cargo_d='#241c22', cargo_l='#544650', accent='#ff9ac0',
    shield='#8a3a62', shield_d='#5a2440', shield_glow='#ffb8d8', window='#ff8ab0', window_d='#8a3a62', mining='#c05a8a', mining_d='#8a3a62', mining_glow='#ffd0e6')

def jagged(outline, cx, cy, seed):
    """Korsan silueti: köşeler düzensiz kayar, kenarların ortasına çentik ya da diş eklenir (hurdadan kaynak)."""
    rnd = random.Random(seed * 13 + 5)
    out = []
    n = len(outline)
    for i, (x, y) in enumerate(outline):
        k = 1 + rnd.uniform(-0.035, 0.02)
        px, py = cx + (x - cx) * k, cy + (y - cy) * k
        out.append((px, py))
        nx_, ny_ = outline[(i + 1) % n]
        ln = math.hypot(nx_ - x, ny_ - y)
        if ln > 60 and abs(x - nx_) > 30:   # uzun yatay kenar: çentik
            t = rnd.uniform(0.35, 0.65); w = min(14, ln * 0.12)
            mx, my = x + (nx_ - x) * t, y + (ny_ - y) * t
            ux, uy = (nx_ - x) / ln, (ny_ - y) / ln
            depth = rnd.choice([9, 12, -6])
            ix, iy = (cx - mx), (cy - my); il = math.hypot(ix, iy) or 1; ix, iy = ix / il * depth, iy / il * depth
            out += [(mx - ux * w, my - uy * w), (mx - ux * w * .5 + ix, my - uy * w * .5 + iy), (mx + ux * w * .5 + ix, my + uy * w * .5 + iy), (mx + ux * w, my + uy * w)]
    return out

def dress(d, st, seed):
    """Irk imzası yüzey işçiliği: gövde iç plakasına kırpılmış doku + ışıyan ayrıntı."""
    inner = getattr(d, 'inner_path', None)
    if inner is None: return
    W, H = d.w, d.h; cy = H / 2; cx = W / 2
    rnd = random.Random(seed * 31 + 7)
    ic = d.clip(f'<path d="{inner}"/>')
    g = [f'<g clip-path="url(#{ic})">']; e = [f'<g clip-path="url(#{ic})">']
    k = st.key
    if k == 'kehribar':
        # pirinç omurga rayı + iki yanda perçinli takviye kuşağı
        g.append(rect(W * .16, cy - 3, W * .6, 6, d.cel('#c8922f', '#f0c668', '#8f6418'), rx=1, sw=1.4))
        for yy in (H * .26, H * .74):
            g.append(line(W * .18, yy, W * .74, yy, '#5a4630', 2.2, .7))
        for i in range(int(W * .56 // 26)):
            g.append(circ(W * .19 + i * 26, cy, 1.6, '#3d2a16', sw=0))
    elif k == 'mavi':
        # seramik: geniş yumuşak paneller, omurgada cam şerit ve pencere sırası
        g.append(rect(W * .2, cy - 5, W * .52, 10, d.cel('#2f66a6', '#4a90d9', '#1f3f66'), rx=5, sw=1.6))
        n = max(3, int(W * .5 // 22))
        for i in range(n):
            x = W * .22 + i * (W * .48 / max(1, n - 1))
            g.append(rect(x - 4, cy - 2.5, 8, 5, '#bfe6ff', rx=2.5, sw=0))
            e.append(rect(x - 4, cy - 2.5, 8, 5, '#9fe0ff', rx=2.5, sw=0))
        for yy in (H * .24, H * .76):
            g.append(f'<path d="M{f(W*.2)},{f(yy)} Q{f(cx)},{f(yy + (6 if yy < cy else -6))} {f(W*.78)},{f(yy)}" fill="none" stroke="#ffffff" stroke-width="2" opacity="0.55"/>')
    elif k == 'korsan':
        # yamalar: farklı tonda kaynaklı saclar, kırmızı savaş boyası, burunda diş sırası
        tones = [('#5d4a3e', '#3a2c25'), ('#3f302a', '#261c18'), ('#6a4a3a', '#42291f'), ('#4a4440', '#2c2826')]
        for _ in range(max(3, int(W * H / 9000))):
            pw, ph = rnd.uniform(W * .1, W * .2), rnd.uniform(H * .14, H * .26)
            px, py = rnd.uniform(W * .14, W * .78 - pw), rnd.uniform(H * .14, H * .86 - ph)
            a = rnd.uniform(-9, 9); t = rnd.choice(tones)
            g.append(f'<g transform="rotate({f(a)} {f(px + pw/2)} {f(py + ph/2)})">' + rect(px, py, pw, ph, t[0], rx=1, sw=1.8, stroke=t[1])
                     + ''.join(circ(px + 3 + (pw - 6) * u, py + (3 if j == 0 else ph - 3), 1.1, '#1a1210', sw=0) for u in (0, .33, .66, 1) for j in (0, 1)) + '</g>')
        for i in range(2):
            x0 = W * (.3 + .22 * i) + rnd.uniform(-8, 8)
            g.append(f'<polygon points="{pts([(x0, H*.12), (x0 + 12, H*.12), (x0 - 22, H*.88), (x0 - 34, H*.88)])}" fill="#b02a20" opacity="0.85"/>')
        tx = W * .8
        for i in range(-3, 4):
            yy = cy + i * H * .07
            g.append(poly([(tx, yy - H * .03), (tx + 15, yy), (tx, yy + H * .03)], '#d9c9a8', sw=1.2))
    elif k == 'orun':
        # canlı kabuk: omurgadan kenara kaburgalar, omurga boyunca biyolüminesan damar
        n = max(4, int(W // 34))
        for i in range(n):
            x = W * .16 + i * (W * .62 / (n - 1))
            for sgn in (-1, 1):
                g.append(f'<path d="M{f(x)},{f(cy)} Q{f(x - 10)},{f(cy + sgn * H * .22)} {f(x - 26)},{f(cy + sgn * H * .46)}" fill="none" stroke="#143836" stroke-width="2.2" opacity="0.8"/>')
                g.append(f'<path d="M{f(x + 3)},{f(cy)} Q{f(x - 7)},{f(cy + sgn * H * .22)} {f(x - 23)},{f(cy + sgn * H * .46)}" fill="none" stroke="#7fe0c8" stroke-width="1" opacity="0.45"/>')
        vein = f'M{f(W*.14)},{f(cy)} ' + ' '.join(f'L{f(W*.14 + i * W * .66 / 12)},{f(cy + (1.5 if i % 2 else -1.5))}' for i in range(1, 13))
        g.append(f'<path d="{vein}" fill="none" stroke="#9af0dc" stroke-width="1.6" stroke-linejoin="round"/>')
        e.append(f'<path d="{vein}" fill="none" stroke="#7fe0c8" stroke-width="4" stroke-linejoin="round" opacity="0.7"/>')
        for i in range(n):
            x = W * .16 + i * (W * .62 / (n - 1))
            e.append(circ(x, cy, 4.5, d.glow('#b89aff', .9), sw=0))
    elif k == 'kul':
        # kömür kabuk: kor çatlakları (içten yanan), kül lekeleri
        for _ in range(max(2, int(W * H / 14000))):
            x, y = rnd.uniform(W * .16, W * .78), rnd.uniform(H * .18, H * .82)
            a = rnd.uniform(0, math.tau); pp = [(x, y)]
            for _j in range(rnd.randint(3, 5)):
                a += rnd.uniform(-.9, .9); L = rnd.uniform(10, 22)
                pp.append((pp[-1][0] + math.cos(a) * L, pp[-1][1] + math.sin(a) * L))
            g.append(f'<polyline points="{pts(pp)}" fill="none" stroke="#120d10" stroke-width="3.2" stroke-linejoin="round" stroke-linecap="round"/>')
            g.append(f'<polyline points="{pts(pp)}" fill="none" stroke="#ffb070" stroke-width="1.2" stroke-linejoin="round" stroke-linecap="round"/>')
            e.append(f'<polyline points="{pts(pp)}" fill="none" stroke="#ff5a4a" stroke-width="2.6" stroke-linejoin="round" stroke-linecap="round" opacity="0.85"/>')
        for _ in range(6):
            g.append(f'<ellipse cx="{f(rnd.uniform(W*.15, W*.8))}" cy="{f(rnd.uniform(H*.2, H*.8))}" rx="{f(rnd.uniform(8, 20))}" ry="{f(rnd.uniform(4, 9))}" fill="#8a8088" opacity="0.14"/>')
    elif k == 'orgu':
        # dama: iç plaka siyah-beyaz kareler, omurgada kırmızı tarama çizgisi
        # sanat turu 7: kenarda yarım kalan kareler taşmış görünüyordu. Yalnız tamamen içeride kalan kareler boyanır,
        # her kare 1.5 px içe çekilir (karo derzi) ve omurgaya hizalı ızgaraya oturur.
        # 14.12: küçük gövdede (kaşif, iğne) C'lik kareler iç çokgene sığmıyor, dama seyrek kalıyordu: yarım kare
        q = C if min(W, H) >= 4 * C else C / 2
        ip = getattr(d, 'inner_pts', None)
        def inside(x, y):
            if ip is None: return True
            c_ = False; n_ = len(ip)
            for i in range(n_):
                (ax, ay), (bx, by) = ip[i], ip[(i + 1) % n_]
                if (ay > y) != (by > y) and x < ax + (y - ay) * (bx - ax) / (by - ay): c_ = not c_
            return c_
        oy = cy - q * round(cy / q)
        for iy in range(-1, int(H // q) + 2):
            for ix in range(int(W // q) + 1):
                x, y = ix * q, oy + iy * q
                if (ix + iy) % 2: continue
                m = 1
                if all(inside(px, py) for px, py in ((x - m, y - m), (x + q + m, y - m), (x - m, y + q + m), (x + q + m, y + q + m))):
                    g.append(rect(x + 1, y + 1, q - 2, q - 2, '#16171a', rx=1, sw=0))
        g.append(line(W * .1, cy, W * .9, cy, '#e03a2e', 2.4, 1, cap='butt'))
        e.append(line(W * .1, cy, W * .9, cy, '#ff5a48', 4, .9, cap='butt'))
    g.append('</g>'); e.append('</g>')
    d.add(''.join(g))
    if len(e) > 2: d.emit.append(''.join(e))

STYLES = {'kehribar': KEHRIBAR, 'mavi': MAVI, 'korsan': KORSAN, 'orun': ORUN, 'kul': KUL, 'orgu': ORGU}

# ---------------------------------------------------------------- SVG yardımcıları
def f(v):
    return f'{v:.1f}'.rstrip('0').rstrip('.') if isinstance(v, float) else str(v)

def pts(points):
    return ' '.join(f'{f(float(x))},{f(float(y))}' for x, y in points)

class Doc:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.defs, self.body, self.emit, self.dmg = [], [], [], []
        self.grads = set()
        self._n = 0

    def uid(self, p='c'):
        self._n += 1
        return f'{p}{self._n}'

    def cel(self, base, light, dark, vertical=True, hi=0.24, lo=0.74):
        """Sert duraklı geçiş: üstte açık şerit, altta gölge şeridi (boyalı çizgi roman, karar 416)."""
        key = (base, light, dark, vertical, hi, lo)
        gid = 'g' + str(zlib.crc32(repr(key).encode()) % 10**8)
        if gid not in self.grads:
            self.grads.add(gid)
            x2, y2 = ('0', '1') if vertical else ('1', '0')
            self.defs.append(
                f'<linearGradient id="{gid}" x1="0" y1="0" x2="{x2}" y2="{y2}">'
                f'<stop offset="0" stop-color="{light}"/><stop offset="{hi}" stop-color="{light}"/>'
                f'<stop offset="{hi}" stop-color="{base}"/><stop offset="{lo}" stop-color="{base}"/>'
                f'<stop offset="{lo}" stop-color="{dark}"/><stop offset="1" stop-color="{dark}"/></linearGradient>')
        return f'url(#{gid})'

    def radial(self, inner, outer, mid=None, fx=0.5, fy=0.5):
        gid = self.uid('r')
        stops = f'<stop offset="0" stop-color="{inner}"/>'
        if mid: stops += f'<stop offset="0.5" stop-color="{mid}"/>'
        stops += f'<stop offset="1" stop-color="{outer}"/>'
        self.defs.append(f'<radialGradient id="{gid}" cx="0.5" cy="0.5" r="0.5" fx="{fx}" fy="{fy}">{stops}</radialGradient>')
        return f'url(#{gid})'

    def glow(self, color, a0=1.0):
        gid = self.uid('e')
        self.defs.append(f'<radialGradient id="{gid}" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="{color}" stop-opacity="{a0}"/>'
                         f'<stop offset="0.45" stop-color="{color}" stop-opacity="{a0*0.6}"/><stop offset="1" stop-color="{color}" stop-opacity="0"/></radialGradient>')
        return f'url(#{gid})'

    def clip(self, inner):
        cid = self.uid('k')
        self.defs.append(f'<clipPath id="{cid}">{inner}</clipPath>')
        return cid

    def add(self, s): self.body.append(s)

    def render(self):
        out = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" viewBox="0 0 {self.w} {self.h}">']
        if self.defs: out.append('<defs>' + ''.join(self.defs) + '</defs>')
        out.append('<g id="art">'); out += self.body; out.append('</g>')
        if self.emit: out.append('<g id="emit">'); out += self.emit; out.append('</g>')
        if self.dmg: out.append('<g id="dmg">'); out += self.dmg; out.append('</g>')
        out.append('</svg>')
        return '\n'.join(out) + '\n'

def path(d, fill, sw=2.5, stroke=INK, extra=''):
    return f'<path d="{d}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round" {extra}/>'

def poly(points, fill, sw=2.5, stroke=INK, extra=''):
    return f'<polygon points="{pts(points)}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round" {extra}/>'

def line(x1, y1, x2, y2, stroke=INK, sw=1.5, op=1.0, cap='round'):
    return f'<line x1="{f(float(x1))}" y1="{f(float(y1))}" x2="{f(float(x2))}" y2="{f(float(y2))}" stroke="{stroke}" stroke-width="{sw}" stroke-linecap="{cap}" opacity="{op}"/>'

def circ(cx, cy, r, fill, sw=2.0, stroke=INK, extra=''):
    s = f' stroke="{stroke}" stroke-width="{sw}"' if sw else ''
    return f'<circle cx="{f(float(cx))}" cy="{f(float(cy))}" r="{f(float(r))}" fill="{fill}"{s} {extra}/>'

def rect(x, y, w, h, fill, rx=0, sw=2.0, stroke=INK, extra=''):
    s = f' stroke="{stroke}" stroke-width="{sw}"' if sw else ''
    return f'<rect x="{f(float(x))}" y="{f(float(y))}" width="{f(float(w))}" height="{f(float(h))}" rx="{f(float(rx))}" fill="{fill}"{s} stroke-linejoin="round" {extra}/>'

def plate_d(x, y, w, h, st, k=None):
    """Plaka biçimi: Mavi yuvarlak köşe, Kehribar pah kırılmış köşe."""
    k = k if k is not None else min(w, h) * 0.28
    if st.rounded:
        r = k
        return (f'M{f(x+r)},{f(y)} H{f(x+w-r)} Q{f(x+w)},{f(y)} {f(x+w)},{f(y+r)} V{f(y+h-r)} Q{f(x+w)},{f(y+h)} {f(x+w-r)},{f(y+h)} '
                f'H{f(x+r)} Q{f(x)},{f(y+h)} {f(x)},{f(y+h-r)} V{f(y+r)} Q{f(x)},{f(y)} {f(x+r)},{f(y)} Z')
    c = k * 0.8
    return (f'M{f(x+c)},{f(y)} H{f(x+w-c)} L{f(x+w)},{f(y+c)} V{f(y+h-c)} L{f(x+w-c)},{f(y+h)} '
            f'H{f(x+c)} L{f(x)},{f(y+h-c)} V{f(y+c)} Z')

def rivets(d, points, r=1.5, fill=None):
    fill = fill or P['metal_ll']
    for x, y in points:
        d.add(circ(x, y, r + 0.6, INK, sw=0))
        d.add(circ(x - 0.3, y - 0.3, r * 0.8, fill, sw=0))

def stripes(d, clip_inner, x, y, w, h, c1, c2, step=8, angle=45):
    """Uyarı şeridi (Kehribar imzası)."""
    cid = d.clip(clip_inner)
    rid = d.clip(f'<rect x="{f(float(x))}" y="{f(float(y))}" width="{f(float(w))}" height="{f(float(h))}"/>')
    s = [f'<g clip-path="url(#{cid})"><g clip-path="url(#{rid})">', rect(x, y, w, h, c1, sw=0)]
    span = int(w + h) + step * 2
    for i in range(-span, span, step * 2):
        s.append(f'<polygon points="{pts([(x+i, y+h), (x+i+step, y+h), (x+i+step+h, y), (x+i+h, y)])}" fill="{c2}"/>')
    s.append('</g></g>')
    d.add(''.join(s))

def gloss(d, x, y, w, h, op=0.55):
    """Cam/kubbe parlaması."""
    d.add(f'<path d="M{f(x)},{f(y+h)} Q{f(x)},{f(y)} {f(x+w)},{f(y)}" fill="none" stroke="#ffffff" stroke-width="2.2" stroke-linecap="round" opacity="{op}"/>')

def damage(d, seed, areas, holes=1):
    """Hasar katmanı: kurum lekesi, çatlak, kopuk plaka, kor noktaları (karar 429)."""
    rnd = random.Random(seed)
    g = d.radial(P['soot'], P['soot'] + '00') if False else None
    for (x, y, w, h) in areas:
        cx, cy = rnd.uniform(x + w * .3, x + w * .7), rnd.uniform(y + h * .3, y + h * .7)
        r = min(w, h) * rnd.uniform(.28, .4)
        sid = d.uid('s')
        d.defs.append(f'<radialGradient id="{sid}"><stop offset="0" stop-color="{P["soot"]}" stop-opacity="0.95"/>'
                      f'<stop offset="0.6" stop-color="{P["soot"]}" stop-opacity="0.6"/><stop offset="1" stop-color="{P["soot"]}" stop-opacity="0"/></radialGradient>')
        d.dmg.append(f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(r*1.4)}" ry="{f(r)}" fill="url(#{sid})"/>')
        if holes > 0:
            hp = [(cx + math.cos(a) * r * rnd.uniform(.35, .6), cy + math.sin(a) * r * rnd.uniform(.35, .6)) for a in [i * math.tau / 7 for i in range(7)]]
            d.dmg.append(poly(hp, '#120f0d', sw=1.6, stroke='#3a302a'))
            d.dmg.append(circ(cx + rnd.uniform(-2, 2), cy + rnd.uniform(-2, 2), 1.8, P['ember'], sw=0))
            holes -= 1
        for _ in range(3):
            a = rnd.uniform(0, math.tau); L = r * rnd.uniform(1.0, 1.8)
            p = [(cx, cy)]
            for k in range(3):
                a += rnd.uniform(-.6, .6)
                p.append((p[-1][0] + math.cos(a) * L / 3, p[-1][1] + math.sin(a) * L / 3))
            d.dmg.append(f'<polyline points="{pts(p)}" fill="none" stroke="{INK}" stroke-width="1.4" stroke-linecap="round"/>')
        for _ in range(2):
            d.dmg.append(circ(cx + rnd.uniform(-r, r), cy + rnd.uniform(-r, r), rnd.uniform(.8, 1.4), P['flame'], sw=0))

# ================================================================ GÖVDELER
ALIEN_SILHOUETTE = ('korsan', 'orun', 'kul', 'orgu')

def hull_scout(st):
    W, H = 7 * C, 5 * C
    if st.key in ALIEN_SILHOUETTE:   # sanat turu 7: uzaylı ırklar en küçük gövdede de kendi siluetini alır
        cy = H / 2
        outline = [(8, 56), (42, 22), (94, 6), (152, 6), (192, 38), (220, cy), (192, 122), (152, 154), (94, 154), (42, 138), (8, 104)]
        return generic_hull(st, W, H, outline, 11, 146, [(cy - 26, 52)], [64, 96, 128, 160], [(150, 12, '#ff5a4a'), (150, 148, '#6aff8a')])
    d = Doc(W, H); cy = H / 2
    if st.rounded:
        outer = (f'M8,{cy} C8,38 56,6 116,6 C168,6 204,40 220,{cy} C204,120 168,154 116,154 C56,154 8,122 8,{cy} Z')
        inner = (f'M30,{cy} C30,50 68,24 116,24 C156,24 184,50 198,{cy} C184,110 156,136 116,136 C68,136 30,110 30,{cy} Z')
    else:
        outer = f'M8,56 L42,22 L94,6 L152,6 L192,38 L220,{cy} L192,122 L152,154 L94,154 L42,138 L8,104 Z'
        inner = f'M30,62 L54,38 L98,24 L146,24 L178,48 L198,{cy} L178,112 L146,136 L98,136 L54,122 L30,98 Z'
    d.add(path(outer, d.cel(P['hull'], P['hull_l'], P['hull_d']), sw=3))
    oc = d.clip(f'<path d="{outer}"/>')
    g = [f'<g clip-path="url(#{oc})">']
    if st.rounded:
        # ön kalkan: yumuşak yay sınırlı boya, arkada açık renk kuşak + ince mavi şerit
        g.append(path(f'M150,-4 C132,40 132,120 150,164 L230,164 L230,-4 Z', d.cel(st.p1, st.p1l, st.p1d), sw=2.2))
        g.append(path(f'M156,-4 C140,40 140,120 156,164', 'none', sw=2.4, stroke=st.p2))
        g.append(path(f'M-4,-4 L40,-4 C26,40 26,120 40,164 L-4,164 Z', d.cel(st.p2, '#ffffff', st.p2d), sw=2.2))
        g.append(path(f'M33,-4 C20,40 20,120 33,164', 'none', sw=2.4, stroke=st.p1))
    else:
        # ön kalkan: köşeli boya, koyu pah şeridi
        g.append(poly([(146, -4), (230, -4), (230, 164), (146, 164), (164, 80)], d.cel(st.p1, st.p1l, st.p1d), sw=2.2))
        g.append(poly([(146, -4), (156, -4), (174, 80), (156, 164), (146, 164), (164, 80)], st.p2, sw=1.5))
    g.append('</g>')
    d.add(''.join(g))
    if not st.rounded:
        stripes(d, f'<path d="{outer}"/>', 0, 0, 24, H, st.p1, st.p2, step=7)
        d.add(line(24, 36, 24, 124, INK, 2))
    # iç güverte plakası
    d.add(path(inner, d.cel(P['hull_l'], P['hull_ll'], P['hull']), sw=2)); d.inner_path = inner; d.outer_path = outer
    # panel çizgileri
    ic = d.clip(f'<path d="{inner}"/>')
    pl = [f'<g clip-path="url(#{ic})" opacity="0.65">']
    for x in (64, 96, 128, 160):
        pl.append(line(x, 0, x, H, P['panel'], 1.4))
    pl.append(line(0, cy - 30, W, cy - 30, P['panel'], 1.2))
    pl.append(line(0, cy + 30, W, cy + 30, P['panel'], 1.2))
    pl.append('</g>')
    d.add(''.join(pl))
    # burun
    if st.rounded:
        d.add(path(f'M196,{cy-20} C208,{cy-14} 216,{cy-6} 220,{cy} C216,{cy+6} 208,{cy+14} 196,{cy+20} C200,{cy+8} 200,{cy-8} 196,{cy-20} Z', st.p1, sw=2))
    else:
        d.add(poly([(192, cy - 22), (220, cy), (192, cy + 22), (200, cy)], st.p1, sw=2))
    # kıç motor yuvası
    d.add(rect(6, cy - 26, 18, 52, P['metal_d'], rx=6 if st.rounded else 2, sw=2))
    for i in range(4):
        d.add(line(9, cy - 18 + i * 12, 21, cy - 18 + i * 12, INK, 2, .8))
    # perçin ve havalandırma
    rv = [(46 + i * 24, 30 + abs(i - 3) * 4) for i in range(7)] + [(46 + i * 24, 130 - abs(i - 3) * 4) for i in range(7)]
    rivets(d, rv)
    # seyir lambaları
    d.emit.append(circ(150, 12, 3, '#ff5a4a', sw=0)); d.emit.append(circ(150, 148, 3, '#6aff8a', sw=0))
    d.emit.append(circ(150, 12, 7, d.glow('#ff5a4a', .7), sw=0)); d.emit.append(circ(150, 148, 7, d.glow('#6aff8a', .7), sw=0))
    d.add(circ(150, 12, 3, '#7a2a22', sw=1.2)); d.add(circ(150, 148, 3, '#2a6a3a', sw=1.2))
    damage(d, 11, [(40, 30, 60, 40), (120, 90, 60, 40)])
    return d

def hull_hauler(st):
    W, H = 9 * C, 7 * C
    if st.key in ALIEN_SILHOUETTE:
        cy = H / 2
        outline = [(6, 30), (30, 6), (240, 6), (282, 46), (282, 178), (240, 218), (30, 218), (6, 194)]
        d = generic_hull(st, W, H, outline, 21, 236, [(cy - 52, 30), (cy + 22, 30)], [60, 100, 140, 180, 220], [(240, 14, '#ff5a4a'), (240, 210, '#6aff8a'), (20, 14, '#ffd27a'), (20, 210, '#ffd27a')])
        for x in range(70, 220, 50):   # yük gövdesi: iki yanda kasa sırası
            for y0 in (cy - 70, cy + 44):
                d.add(rect(x, y0, 34, 26, d.cel(st.p2, st.trim, st.p2d), rx=8 if st.rounded and st.key != 'orgu' else 1, sw=1.8))
                d.add(line(x + 4, y0 + 13, x + 30, y0 + 13, st.p2d, 1.4))
        return d
    d = Doc(W, H); cy = H / 2
    if st.rounded:
        outer = f'M42,6 L214,6 C258,6 284,52 284,{cy} C284,172 258,218 214,218 L42,218 C20,218 6,202 6,180 L6,44 C6,22 20,6 42,6 Z'
    else:
        outer = f'M6,30 L30,6 L240,6 L282,46 L282,178 L240,218 L30,218 L6,194 Z'
    d.add(path(outer, d.cel(P['hull'], P['hull_l'], P['hull_d']), sw=3))
    d.inner_path = outer; dress(d, st, 9)
    oc = d.clip(f'<path d="{outer}"/>')
    # gövde kaburgaları
    g = [f'<g clip-path="url(#{oc})">']
    for x in range(32, 256, 32):
        if st.rounded:
            g.append(f'<path d="M{x},0 C{x+10},60 {x+10},164 {x},224" fill="none" stroke="{P["panel"]}" stroke-width="1.6" opacity="0.7"/>')
        else:
            g.append(line(x, 0, x, H, P['panel'], 1.6, .7))
    g.append('</g>')
    d.add(''.join(g))
    # üst/alt boya kuşağı
    if st.rounded:
        d.add(path(f'M24,10 L214,10 C240,10 258,24 270,44 L24,44 Z', st.p1, sw=2))
        d.add(path(f'M24,214 L214,214 C240,214 258,200 270,180 L24,180 Z', st.p1, sw=2))
        d.add(path('M24,44 L270,44', 'none', sw=3, stroke=st.p2))
        d.add(path('M24,180 L270,180', 'none', sw=3, stroke=st.p2))
    else:
        band1 = f'<polygon points="{pts([(26,10),(238,10),(270,40),(26,40)])}"/>'
        band2 = f'<polygon points="{pts([(26,214),(238,214),(270,184),(26,184)])}"/>'
        stripes(d, band1, 20, 8, 260, 34, st.p1, st.p2, step=9)
        stripes(d, band2, 20, 182, 260, 34, st.p1, st.p2, step=9)
        d.add(poly([(26, 10), (238, 10), (270, 40), (26, 40)], 'none', sw=2))
        d.add(poly([(26, 214), (238, 214), (270, 184), (26, 184)], 'none', sw=2))
    # omurga (orta güverte)
    spine = plate_d(30, cy - 70, 220, 140, st, 22)
    d.add(path(spine, d.cel(P['hull_l'], P['hull_ll'], P['hull']), sw=2))
    for x in (90, 150, 210):
        d.add(line(x, cy - 68, x, cy + 68, P['panel'], 1.3, .6))
    # yan kapaklar ve perçinler
    rv = [(x, 24) for x in range(40, 240, 20)] + [(x, 200) for x in range(40, 240, 20)]
    rivets(d, rv)
    # burun burnu
    if st.rounded:
        d.add(path(f'M252,{cy-46} C276,{cy-30} 280,{cy+30} 252,{cy+46} C262,{cy+18} 262,{cy-18} 252,{cy-46} Z', st.p1, sw=2))
    else:
        d.add(poly([(250, cy - 50), (280, cy - 26), (280, cy + 26), (250, cy + 50), (260, cy)], st.p1, sw=2))
    # kıç: motor yuvaları
    for yy in (cy - 52, cy + 22):
        d.add(rect(4, yy, 20, 30, P['metal_d'], rx=6 if st.rounded else 2, sw=2))
    # ışıklar (emit)
    for (x, y, c) in [(240, 14, '#ff5a4a'), (240, 210, '#6aff8a'), (20, 14, '#ffd27a'), (20, 210, '#ffd27a')]:
        d.add(circ(x, y, 3, INK, sw=0))
        d.emit.append(circ(x, y, 3, c, sw=0)); d.emit.append(circ(x, y, 8, d.glow(c, .6), sw=0))
    # pencere sırası
    for x in range(60, 230, 24):
        d.add(rect(x, cy - 80 + 2, 10, 5, P['window_d'], rx=2, sw=1.2))
        d.emit.append(rect(x + 1, cy - 77, 8, 3, '#cfeeff', rx=1.5, sw=0))
    damage(d, 21, [(40, 40, 80, 60), (150, 120, 90, 60), (200, 30, 50, 40)], holes=2)
    return d

# ================================================================ PARÇALAR
def part_bridge(st):
    _r = _race_bridge(st)
    if _r is not None: return _r
    W, H = 2 * C, C
    d = Doc(W, H)
    body = plate_d(2, 3, 58, 26, st, 9)
    d.add(path(body, d.cel(P['hull_l'], P['hull_ll'], P['hull_d']), sw=2.5))
    d.add(rect(4, 12, 16, 8, st.p1, rx=3 if st.rounded else 0, sw=1.5))
    if st.rounded:
        canopy = 'M26,7 C44,7 60,10 61,16 C60,22 44,25 26,25 C22,20 22,12 26,7 Z'
        d.add(path(canopy, d.cel(P['window'], '#e2f6ff', P['window_d'], hi=.3, lo=.7), sw=2.2))
        gloss(d, 30, 9, 16, 4)
        d.emit.append(path(canopy, '#bfeaff', sw=0, extra='opacity="0.28"'))
    else:
        canopy = [(26, 7), (50, 7), (61, 16), (50, 25), (26, 25), (30, 16)]
        d.add(poly(canopy, d.cel(P['window'], '#e2f6ff', P['window_d'], hi=.3, lo=.7), sw=2.2))
        d.add(line(50, 7, 44, 16, INK, 1.4)); d.add(line(44, 16, 50, 25, INK, 1.4)); d.add(line(30, 16, 44, 16, INK, 1.4))
        d.add(line(32, 10, 44, 10, '#ffffff', 2, .6))
        d.emit.append(poly(canopy, '#bfeaff', sw=0, extra='opacity="0.28"'))
    d.add(circ(12, 6.5, 2, INK, sw=0)); d.emit.append(circ(12, 6.5, 2, '#ffd27a', sw=0)); d.emit.append(circ(12, 6.5, 5, d.glow('#ffd27a', .6), sw=0))
    rivets(d, [(7, 26), (17, 26)], r=1.2)
    damage(d, 41, [(20, 4, 40, 24)], holes=0)
    return d

def part_mining_laser(st):
    W, H = 2 * C, C
    d = Doc(W, H)
    base = plate_d(2, 4, 24, 24, st, 7)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    d.add(rect(5, 8, 5, 16, P['accent'], sw=1.3))
    d.add(rect(5, 8, 5, 16, 'none', sw=0))
    # bobinli gövde
    d.add(rect(20, 9, 26, 14, d.cel(P['mining'], '#9a76cf', P['mining_d']), rx=4 if st.rounded else 1, sw=2.2))
    for x in range(24, 46, 5):
        d.add(line(x, 9.5, x, 22.5, P['mining_d'], 2))
    # çatal uç
    d.add(poly([(46, 8), (60, 11), (56, 14), (46, 13)], P['metal_l'], sw=1.8))
    d.add(poly([(46, 24), (60, 21), (56, 18), (46, 19)], P['metal_l'], sw=1.8))
    d.add(circ(52, 16, 3, P['mining_glow'], sw=1.4))
    d.emit.append(circ(52, 16, 2.6, '#ffffff', sw=0)); d.emit.append(circ(52, 16, 9, d.glow('#c98cff', .9), sw=0))
    for x in range(26, 46, 5):
        d.emit.append(line(x, 11, x, 21, '#d6a8ff', 1, .5))
    damage(d, 71, [(20, 6, 30, 20)], holes=0)
    return d

def part_turret(st):
    W, H = 2 * C, 2 * C
    d = Doc(W, H)
    base = plate_d(4, 4, 56, 56, st, 14)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    rivets(d, [(10, 10), (54, 10), (10, 54), (54, 54)])
    d.add(circ(32, 32, 22, P['metal_d'], sw=2.2))
    for a in range(0, 360, 30):
        r0, r1 = 19, 22
        d.add(line(32 + math.cos(math.radians(a)) * r0, 32 + math.sin(math.radians(a)) * r0,
                   32 + math.cos(math.radians(a)) * r1, 32 + math.sin(math.radians(a)) * r1, INK, 1.2, .8))
    # baş + ikiz namlu (sağa)
    d.add(rect(36, 22, 26, 6, d.cel(P['metal_l'], P['metal_ll'], P['metal']), rx=1.5, sw=2))
    d.add(rect(36, 36, 26, 6, d.cel(P['metal_l'], P['metal_ll'], P['metal']), rx=1.5, sw=2))
    # v0.52: kafa zırh çeliği (eskiden tümü kırmızıydı, gemi "kırmızı benek" yığını gibi okunuyordu); silah rengi yalnız arka kuşakta
    hd = d.cel(P['armor'], P['armor_l'], P['armor_d'])
    wp = d.cel(P['weapon'], P['weapon_l'], P['weapon_d'])
    d.add(rect(40, 19, 6, 26, P['metal_d'], rx=1, sw=1.8))          # namlu kalkanı
    if st.rounded:
        d.add(circ(32, 32, 16, hd, sw=2.2))
        d.add(path('M22,19.5 A16,16 0 0 0 22,44.5 Z', wp, sw=1.6))
        d.add(circ(32, 32, 9.5, 'none', sw=1.1, stroke=P['armor_d']))
    else:
        d.add(poly([(20, 22), (36, 18), (46, 26), (46, 38), (36, 46), (20, 42), (16, 32)], hd, sw=2.2))
        d.add(poly([(20, 22), (25, 20.8), (25, 43.2), (20, 42), (16, 32)], wp, sw=1.6))
        d.add(line(36, 18.8, 36, 45.2, P['armor_d'], 1.1, .9))
        d.add(line(25, 26, 45, 26, P['armor_d'], 1.0, .7)); d.add(line(25, 38, 45, 38, P['armor_d'], 1.0, .7))
    d.add(rect(27, 28.5, 8, 7, P['metal_d'], rx=1.5, sw=1.3))       # nişan kapağı
    d.add(rect(37.5, 30, 6, 4, st.p1, rx=1, sw=1.1))                # ırk boyası işareti
    rivets(d, [(29, 23), (29, 41), (42, 23), (42, 41)], r=0.9)
    d.add(circ(31, 32, 1.8, INK, sw=0))
    d.emit.append(circ(31, 32, 1.6, '#ffe08a', sw=0)); d.emit.append(circ(31, 32, 4.5, d.glow('#ffb347', .55), sw=0))
    damage(d, 81, [(8, 8, 48, 48)], holes=1)
    return d

def part_cargo(st):
    _r = _race_cargo(st)
    if _r is not None: return _r
    W, H = 2 * C, 2 * C
    d = Doc(W, H)
    frame = plate_d(2, 2, 60, 60, st, 10)
    d.add(path(frame, P['metal_d'], sw=2.5))
    for (x, y) in [(6, 6), (34, 6), (6, 34), (34, 34)]:
        box = plate_d(x, y, 24, 24, st, 4)
        d.add(path(box, d.cel(P['cargo'], P['cargo_l'], P['cargo_d']), sw=2))
        d.add(line(x + 3, y + 3, x + 21, y + 21, P['cargo_d'], 2))
        d.add(line(x + 21, y + 3, x + 3, y + 21, P['cargo_d'], 2))
        d.add(rect(x + 2, y + 9, 20, 6, st.p1, sw=1.2))
    rivets(d, [(32, 4), (32, 60), (4, 32), (60, 32)])
    damage(d, 91, [(6, 6, 52, 52)], holes=1)
    return d

def part_shield(st):
    _r = _race_shield(st)
    if _r is not None: return _r
    W, H = 2 * C, 2 * C
    d = Doc(W, H)
    base = plate_d(3, 3, 58, 58, st, 14)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    # dört yayıcı ayak
    for (x, y) in [(10, 10), (54, 10), (10, 54), (54, 54)]:
        d.add(circ(x, y, 4.5, P['shield_d'], sw=1.8))
        d.emit.append(circ(x, y, 2.2, '#cffbff', sw=0))
    d.add(circ(32, 32, 21, P['metal_d'], sw=2.2))
    if st.rounded:
        d.add(circ(32, 32, 17, d.cel(P['shield'], '#6fc0d2', P['shield_d']), sw=2.4))
    else:
        hexp = [(32 + math.cos(math.radians(a)) * 18, 32 + math.sin(math.radians(a)) * 18) for a in range(30, 390, 60)]
        d.add(poly(hexp, d.cel(P['shield'], '#6fc0d2', P['shield_d']), sw=2.4))
    d.add(circ(32, 32, 9, P['shield_glow'], sw=1.8))
    d.add(circ(32, 32, 13, 'none', sw=1.2, stroke=P['shield_d']))
    gloss(d, 22, 20, 10, 8, .6)
    d.emit.append(circ(32, 32, 8, '#e8ffff', sw=0)); d.emit.append(circ(32, 32, 22, d.glow('#7fe8ff', .7), sw=0))
    d.add(rect(28, 56, 8, 4, st.p1, sw=1.2))
    damage(d, 121, [(10, 10, 44, 44)], holes=1)
    return d

def hull_nest(st=None):
    """Korsan yuvası: oyulmuş asteroit + yamalı hurda plakalar (korsan boyası)."""
    st = KORSAN
    W = H = 9 * C
    d = Doc(W, H); c = W / 2
    rnd = random.Random(909)
    rock = []
    for i in range(16):
        a = i * math.tau / 16
        r = 138 * (0.9 + 0.1 * rnd.random()) if i % 2 else 142
        rock.append((c + math.cos(a) * r, c + math.sin(a) * r))
    d.add(poly(rock, d.cel('#6e655b', '#8a7f74', '#4e463e'), sw=3))
    rc = d.clip(f'<polygon points="{pts(rock)}"/>')
    g = [f'<g clip-path="url(#{rc})">']
    for _ in range(14):  # kraterler
        x, y, r = rnd.uniform(10, W - 10), rnd.uniform(10, H - 10), rnd.uniform(6, 16)
        g.append(circ(x, y, r, '#5a5148', sw=1.5, extra='opacity="0.8"'))
        g.append(circ(x + r * .25, y + r * .25, r * .6, '#433c35', sw=0, extra='opacity="0.7"'))
    g.append('</g>')
    d.add(''.join(g))
    # yamalı hurda plakalar
    plates = [(30, 60, 80, 40, -8), (170, 40, 90, 36, 6), (40, 190, 96, 44, 5), (160, 200, 100, 40, -6), (100, 110, 90, 70, 0)]
    for (x, y, w, h, rot) in plates:
        tr = f'transform="rotate({rot} {x + w / 2} {y + h / 2})"'
        d.add(f'<g {tr}>' + path(plate_d(x, y, w, h, st, 6), d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.4) + '</g>')
        d.add(f'<g {tr}>' + ''.join(circ(px, py, 1.6, P['metal_ll'], sw=0.8) for px, py in
                                     [(x + 5, y + 5), (x + w - 5, y + 5), (x + 5, y + h - 5), (x + w - 5, y + h - 5)]) + '</g>')
    stripes(d, f'<polygon points="{pts(rock)}"/>', 0, c - 10, 40, 20, st.p1, st.p2, step=6)
    stripes(d, f'<polygon points="{pts(rock)}"/>', W - 40, c - 10, 40, 20, st.p1, st.p2, step=6)
    # hangar ağzı (önde, sağda) + kızıl iç ışık
    d.add(path(f'M{W-60},{c-28} L{W-14},{c-36} L{W-14},{c+36} L{W-60},{c+28} Z', '#1a1412', sw=2.6))
    d.emit.append(path(f'M{W-56},{c-22} L{W-18},{c-28} L{W-18},{c+28} L{W-56},{c+22} Z', '#ff5a3a', sw=0, extra='opacity="0.45"'))
    d.emit.append(f'<ellipse cx="{W-36}" cy="{c}" rx="40" ry="34" fill="{d.glow("#ff4a2a", .5)}"/>')
    # antenler ve kızıl uyarı ışıkları
    for (x, y) in [(c, 10), (c, H - 10), (22, 60), (22, H - 60), (W - 30, 40), (W - 30, H - 40)]:
        d.add(circ(x, y, 4, P['metal_d'], sw=1.6))
        d.emit.append(circ(x, y, 3, '#ff3a2a', sw=0)); d.emit.append(circ(x, y, 10, d.glow('#ff3a2a', .7), sw=0))
    # kafatası benzeri korsan işareti (boyalı)
    d.add(circ(64, c, 14, st.trim, sw=2)); d.add(circ(59, c - 3, 3.5, INK, sw=0)); d.add(circ(69, c - 3, 3.5, INK, sw=0))
    d.add(rect(58, c + 6, 12, 6, st.trim, sw=1.5))
    damage(d, 919, [(40, 40, 90, 90), (160, 150, 90, 90), (60, 170, 80, 60)], holes=3)
    return d

def part_missile_rack(st):
    _r = _race_missile(st)
    if _r is not None: return _r
    W, H = 2 * C, C
    d = Doc(W, H)
    base = plate_d(2, 3, 60, 26, st, 8)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    # dört füze tüpü, uçları kırmızı başlık
    for i, y in enumerate((7, 13, 19, 25)):
        tube = f'M14,{y-2.6} L50,{y-2.6} L50,{y+2.6} L14,{y+2.6} Z'
        d.add(path(tube, d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=1.6))
        if st.rounded:
            d.add(path(f'M50,{y-2.6} C56,{y-2.6} 58,{y} 58,{y} C58,{y} 56,{y+2.6} 50,{y+2.6} Z', '#d9583a', sw=1.4))
        else:
            d.add(poly([(50, y - 2.6), (58, y), (50, y + 2.6)], '#d9583a', sw=1.4))
        d.emit.append(circ(12, y, 1.6, '#ffd27a', sw=0))
    d.add(rect(4, 6, 8, 20, st.p1, rx=2 if st.rounded else 0, sw=1.5))
    rivets(d, [(7, 4.5), (7, 27.5)], r=1.1)
    damage(d, 71, [(4, 4, 56, 24)], holes=0)
    return d

def part_flak(st):
    W, H = 2 * C, C
    d = Doc(W, H)
    base = plate_d(2, 4, 24, 24, st, 7)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    d.add(circ(14, 16, 8, d.cel(P['weapon'], P['weapon_l'], P['weapon_d']), sw=2))
    # kısa, geniş, çok ağızlı namlu kümesi
    d.add(rect(22, 7, 22, 18, d.cel(P['metal_l'], P['metal_ll'], P['metal']), rx=3 if st.rounded else 1, sw=2.2))
    for y in (10, 16, 22):
        d.add(rect(44, y - 2.5, 14, 5, d.cel(P['metal'], P['metal_l'], P['metal_d']), rx=2, sw=1.6))
        d.add(circ(58, y, 1.8, INK, sw=0))
    d.add(rect(24, 15, 18, 2, st.p1, sw=0))
    rivets(d, [(6, 8), (6, 24)], r=1.2)
    damage(d, 81, [(4, 4, 40, 24)], holes=0)
    return d

def part_scanner(st):
    W, H = C, C
    d = Doc(W, H)
    base = plate_d(2, 2, C - 4, C - 4, st, 7)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    rivets(d, [(6, 6), (C - 6, 6), (6, C - 6), (C - 6, C - 6)])
    # çanak anten + tarama yayı
    d.add(circ(16, 16, 10, d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=2))
    d.add(path('M8,16 A8,8 0 0 1 24,16', 'none', sw=1.6))
    d.add(line(16, 16, 23, 9, P['metal_d'], 2))
    d.add(circ(23, 9, 2.4, '#7ae0c8', sw=1.2))
    d.emit.append(circ(23, 9, 2, '#e8fff8', sw=0)); d.emit.append(circ(23, 9, 7, d.glow('#5ad8b8', .8), sw=0))
    d.emit.append(path('M10,12 A9,9 0 0 1 20,8', 'none', sw=1.4, stroke='#9af0d8', extra='opacity="0.7"'))
    damage(d, 91, [(4, 4, C - 8, C - 8)], holes=0)
    return d

def part_void_lance(st):
    """Orun boşluk mızrağı (görev 83): yuvarlak taban, mor kristal namlu, deniz yeşili çekirdek."""
    _r = _race_lance(st)
    if _r is not None: return _r
    W, H = 2 * C, C
    d = Doc(W, H)
    base = plate_d(2, 6, 26, 20, st, 9)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    d.add(circ(14, 16, 7, d.cel('#3fae98', '#7fe0c8', '#2a7d6d'), sw=1.8))
    d.emit.append(circ(14, 16, 5, d.glow('#7fe0c8', .8), sw=0))
    lance = [(24, 11), (50, 13), (62, 16), (50, 19), (24, 21)]
    d.add(poly(lance, d.cel('#6a4a9a', '#9a7ad0', '#4a3270'), sw=2))
    d.add(line(26, 16, 58, 16, '#d8c8ff', 1.2, .8))
    d.emit.append(poly(lance, d.glow('#b89aff', .45), sw=0))
    d.emit.append(circ(60, 16, 4, '#f0e8ff', sw=0)); d.emit.append(circ(60, 16, 10, d.glow('#b89aff', .8), sw=0))
    damage(d, 67, [(4, 6, 28, 20)], holes=0)
    return d


# ---------------------------------------------------------------- 8. tur parçaları (görev 137-143)
def part_turret_light(st):
    """Hafif taret 1×1: küçük döner kafa, tek ince namlu."""
    d = Doc(C, C)
    base = plate_d(2, 2, C - 4, C - 4, st, 7)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.2))
    d.add(circ(14, 16, 9, P['metal_d'], sw=1.6))
    d.add(rect(16, 14, 14, 4, d.cel(P['metal_l'], P['metal_ll'], P['metal']), rx=1, sw=1.5))
    d.add(circ(14, 16, 6.5, d.cel(P['armor'], P['armor_l'], P['armor_d']), sw=1.7))
    d.add(path('M10.2,10.7 A6.5,6.5 0 0 0 10.2,21.3 Z', d.cel(P['weapon'], P['weapon_l'], P['weapon_d']), sw=1.2))
    d.add(rect(17.5, 12.5, 3, 7, P['metal_d'], rx=.8, sw=1.1))
    d.add(circ(14.5, 16, 1.5, INK, sw=0))
    d.emit.append(circ(14.5, 16, 1.2, '#ffe08a', sw=0))
    damage(d, 83, [(4, 4, C - 8, C - 8)], holes=0)
    return d

def part_turret_heavy(st):
    """Ağır taret 3×3: geniş sekizgen taban, büyük kafa, ikiz kalın namlu."""
    W = 3 * C
    d = Doc(W, W)
    c = W / 2
    base = plate_d(4, 4, W - 8, W - 8, st, 22)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=3))
    rivets(d, [(12, 12), (W - 12, 12), (12, W - 12), (W - 12, W - 12), (c, 9), (c, W - 9)], r=1.8)
    d.add(circ(c, c, 34, P['metal_d'], sw=2.6))
    for a in range(0, 360, 20):
        r0, r1 = 30, 34
        d.add(line(c + math.cos(math.radians(a)) * r0, c + math.sin(math.radians(a)) * r0,
                   c + math.cos(math.radians(a)) * r1, c + math.sin(math.radians(a)) * r1, INK, 1.4, .8))
    for y in (c - 11, c + 11):
        d.add(rect(c + 8, y - 6, 44, 12, d.cel(P['metal_l'], P['metal_ll'], P['metal']), rx=2, sw=2.4))
        d.add(rect(c + 30, y - 7, 5, 14, P['metal_d'], sw=1.4))
        d.add(rect(W - 10, y - 8, 8, 16, d.cel(P['metal'], P['metal_l'], P['metal_d']), rx=2, sw=2))
    hd = d.cel(P['armor'], P['armor_l'], P['armor_d'])
    wp = d.cel(P['weapon'], P['weapon_l'], P['weapon_d'])
    d.add(rect(c + 14, c - 21, 8, 42, P['metal_d'], rx=1.5, sw=2))   # namlu kalkanı
    if st.rounded:
        d.add(circ(c, c, 25, hd, sw=2.8))
        d.add(path(f'M{f(c-14)},{f(c-20.7)} A25,25 0 0 0 {f(c-14)},{f(c+20.7)} Z', wp, sw=1.8))
        d.add(circ(c, c, 15, 'none', sw=1.2, stroke=P['armor_d']))
    else:
        d.add(poly([(c - 22, c - 16), (c, c - 26), (c + 18, c - 18), (c + 22, c), (c + 18, c + 18), (c, c + 26), (c - 22, c + 16), (c - 26, c)], hd, sw=2.8))
        d.add(poly([(c - 22, c - 16), (c - 13, c - 20), (c - 13, c + 20), (c - 22, c + 16), (c - 26, c)], wp, sw=1.8))
        d.add(line(c, c - 25, c, c + 25, P['armor_d'], 1.2, .9))
        d.add(line(c - 13, c - 9, c + 20, c - 9, P['armor_d'], 1.1, .7)); d.add(line(c - 13, c + 9, c + 20, c + 9, P['armor_d'], 1.1, .7))
    d.add(rect(c - 9, c - 6, 13, 12, P['metal_d'], rx=2.5, sw=1.6))  # komuta kapağı
    d.add(rect(c + 7, c - 3.5, 9, 7, st.p1, rx=1.5, sw=1.3))
    d.add(rect(c - 8, c - 19, 7, 5, P['metal'], rx=1, sw=1.1)); d.add(rect(c - 8, c + 14, 7, 5, P['metal'], rx=1, sw=1.1))  # havalandırma
    rivets(d, [(c - 4, c - 15), (c - 4, c + 15), (c + 12, c - 14), (c + 12, c + 14)], r=1.2)
    d.add(circ(c - 3, c, 3, INK, sw=0))
    d.emit.append(circ(c - 3, c, 2.6, '#ffe08a', sw=0)); d.emit.append(circ(c - 3, c, 7, d.glow('#ffb347', .55), sw=0))
    damage(d, 87, [(10, 10, W - 20, W - 20)], holes=2)
    return d

def part_point_defense(st):
    """Nokta savunma 1×1: radar kulakçığı + kısa çok namlulu döner kafa."""
    d = Doc(C, C)
    base = plate_d(2, 2, C - 4, C - 4, st, 7)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.2))
    d.add(circ(16, 16, 8.5, d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=1.8))
    for y in (13, 16, 19):
        d.add(rect(20, y - 1.2, 9, 2.4, P['metal_d'], sw=0.9))
    d.add(circ(14, 16, 4, '#e0c060', sw=1.4))
    d.add(path('M5,8 A6,6 0 0 1 11,4', 'none', sw=1.6))
    d.emit.append(circ(14, 16, 2.4, '#fff2b0', sw=0)); d.emit.append(circ(14, 16, 7, d.glow('#ffd060', .5), sw=0))
    damage(d, 89, [(4, 4, C - 8, C - 8)], holes=0)
    return d

def part_ion_cannon(st):
    """İyon topu 2×1: mavi bobinli namlu, uçta camgöbeği parıltı."""
    d = Doc(2 * C, C)
    base = plate_d(2, 5, 26, 22, st, 7)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    d.add(circ(14, 16, 7, d.cel('#3a78b8', '#6aa8e8', '#24507e'), sw=1.8))
    d.add(rect(22, 10, 30, 12, d.cel(P['metal_l'], P['metal_ll'], P['metal']), rx=4 if st.rounded else 1, sw=2.2))
    for x in range(26, 50, 5):
        d.add(rect(x, 9, 3, 14, '#3a78b8', sw=1))
        d.emit.append(rect(x + .5, 11, 2, 10, '#9ad8ff', sw=0, extra='opacity="0.6"'))
    d.add(poly([(52, 9), (61, 12), (61, 20), (52, 23)], d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2))
    d.emit.append(circ(58, 16, 3, '#e0f6ff', sw=0)); d.emit.append(circ(58, 16, 10, d.glow('#5ac8ff', .9), sw=0))
    d.emit.append(circ(14, 16, 5, d.glow('#6ab8ff', .7), sw=0))
    damage(d, 93, [(4, 6, 50, 20)], holes=0)
    return d

def part_torpedo_launcher(st):
    """Torpido kovanı 3×1: iki uzun tüp, kalın kırmızı başlıklı torpidolar."""
    W = 3 * C
    d = Doc(W, C)
    base = plate_d(2, 2, W - 4, C - 4, st, 9)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.6))
    d.add(rect(5, 6, 12, 20, st.p1, rx=3 if st.rounded else 0, sw=1.6))
    for y in (10, 22):
        d.add(rect(18, y - 4.5, 62, 9, d.cel(P['metal_l'], P['metal_ll'], P['metal']), rx=4.5 if st.rounded else 1, sw=2))
        if st.rounded:
            d.add(path(f'M80,{y-4.5} C88,{y-4.5} 92,{y} 92,{y} C92,{y} 88,{y+4.5} 80,{y+4.5} Z', '#c8402a', sw=1.8))
        else:
            d.add(poly([(80, y - 4.5), (92, y), (80, y + 4.5)], '#c8402a', sw=1.8))
        for x in (34, 50, 66):
            d.add(line(x, y - 4.5, x, y + 4.5, P['metal_d'], 1.4))
        d.emit.append(circ(15, y, 1.8, '#ffd27a', sw=0))
    rivets(d, [(24, 16), (44, 16), (64, 16)], r=1.3)
    damage(d, 97, [(6, 4, W - 12, C - 8)], holes=1)
    return d

def part_repair_beam(st):
    """Onarım ışını 2×1: yeşil yayıcı çanak, gövdede beyaz artı işareti."""
    d = Doc(2 * C, C)
    base = plate_d(2, 4, 30, 24, st, 8)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    d.add(rect(8, 10, 12, 12, '#e8e2d4', rx=2, sw=1.4))
    d.add(rect(12, 11.5, 4, 9, '#3aa860', sw=0)); d.add(rect(9.5, 14, 9, 4, '#3aa860', sw=0))
    d.add(rect(30, 12, 14, 8, d.cel(P['metal_l'], P['metal_ll'], P['metal']), rx=2, sw=2))
    d.add(path('M44,6 C56,8 60,12 60,16 C60,20 56,24 44,26 C48,20 48,12 44,6 Z', d.cel('#4ab870', '#8ae8a8', '#2a7a48'), sw=2))
    d.emit.append(circ(52, 16, 3, '#eaffef', sw=0)); d.emit.append(circ(52, 16, 10, d.glow('#6af090', .8), sw=0))
    damage(d, 99, [(4, 6, 40, 20)], holes=0)
    return d

def part_hangar(st):
    """Dron hangarı 2×2: çerçeve, açılır kapak şeritleri, fırlatma rayı, içerde küçük dron."""
    W = 2 * C
    d = Doc(W, W)
    frame = plate_d(2, 2, W - 4, W - 4, st, 10)
    d.add(path(frame, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.6))
    bay = plate_d(9, 12, 46, 40, st, 6)
    d.add(path(bay, '#2a2624', sw=2))
    cid = d.clip(f'<path d="{bay}"/>')
    d.add(f'<g clip-path="url(#{cid})">' + ''.join(line(9 + i * 8, 12, 9 + i * 8 + 10, 52, st.p1, 3, .55) for i in range(-2, 7)) + '</g>')
    d.add(line(14, 32, 56, 32, P['metal_l'], 2))
    d.add(poly([(24, 26), (40, 32), (24, 38), (28, 32)], d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=1.6))
    d.add(rect(9, 4, 46, 6, st.p2, rx=2, sw=1.5))
    for x in (16, 32, 48):
        d.emit.append(circ(x, 7, 1.6, '#9fe8ff', sw=0))
    d.emit.append(rect(54, 30, 4, 4, '#ffd27a', sw=0))
    rivets(d, [(6, 58), (58, 58)], r=1.3)
    damage(d, 101, [(6, 6, W - 12, W - 12)], holes=1)
    return d


def part_scanner_long(st):
    """Uzun menzilli tarayıcı 2×1: iki çanak + uzun anten direği."""
    d = Doc(2 * C, C)
    base = plate_d(2, 4, 60, 24, st, 8)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    d.add(rect(10, 14, 44, 4, P['metal_d'], sw=1.2))
    for x in (16, 44):
        d.add(circ(x, 16, 9, d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=2))
        d.add(path(f'M{x-7},16 A7,7 0 0 1 {x+7},16', 'none', sw=1.5))
        d.add(circ(x + 5, 10, 2.2, '#7ae0c8', sw=1.1))
        d.emit.append(circ(x + 5, 10, 6, d.glow('#5ad8b8', .8), sw=0))
    d.add(line(30, 16, 60, 16, P['metal_l'], 2))
    d.emit.append(circ(60, 16, 3, '#e8fff8', sw=0)); d.emit.append(circ(60, 16, 9, d.glow('#5ad8b8', .7), sw=0))
    damage(d, 117, [(4, 6, 56, 20)], holes=0)
    return d

def part_ecm_suite(st):
    """ECM paketi 1×1: üç kısa anten + yanıp sönen mor karıştırıcı göz."""
    d = Doc(C, C)
    base = plate_d(3, 3, 26, 26, st, 6)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    d.add(circ(16, 17, 7, d.cel(P['metal_d'], P['metal'], P['metal_d']), sw=1.8))
    for x0, x1 in ((9, 6), (16, 16), (23, 26)):
        d.add(line(x0, 12, x1, 4, P['metal_l'], 1.6))
        d.add(circ(x1, 4, 1.6, '#d8b0ff', sw=1))
        d.emit.append(circ(x1, 4, 4, d.glow('#b070ff', .7), sw=0))
    d.add(circ(16, 17, 3.2, '#c890ff', sw=1.2))
    d.emit.append(circ(16, 17, 9, d.glow('#a060ff', .8), sw=0))
    damage(d, 121, [(4, 4, 24, 24)], holes=0)
    return d

# ================================================================ ANA PARÇALAR: ırka göre BİÇİM (v0.54)
# Top, lazer, motor, zırh, reaktör her ırkta ayrı siluet taşır (yalnız köşe dili ve renk değil).
# Kehribar: ağır sanayi (kutu, namlu freni, soğutma kanadı). Mavi: akıcı (ray, halka, küre). Korsan: hurda (eğri, çift, dikenli).
# Orun: canlı (boynuz, kristal, yaprak). Kül: kor taşı (çene, ağız, pençe). Sayıcılar: saf geometri (iğne, kama, kare, baklava).
# Silahlar +x'e bakar, motorun ağzı solda. Çizim hücre kutusunun dışına taşmaz. Kademe varyantları bu biçimleri devralır.
def _M(d): return d.cel(P['metal'], P['metal_l'], P['metal_d'])
def _ML(d): return d.cel(P['metal_l'], P['metal_ll'], P['metal'])
def _MD(d): return d.cel(P['metal_d'], P['metal'], P['panel'])
def _WP(d): return d.cel(P['weapon'], P['weapon_l'], P['weapon_d'])
def _AR(d): return d.cel(P['armor'], P['armor_l'], P['armor_d'])
def _flip(points, H): return [(x, H - y) for x, y in points]
def _hot(d, x, y, r, col, a=.8):
    d.emit.append(circ(x, y, r * .45, '#ffffff', sw=0, extra='opacity="0.85"')); d.emit.append(circ(x, y, r, d.glow(col, a), sw=0))
def _spike(d, pts_, fill=None):
    d.add(poly(pts_, fill or P['metal_d'], sw=1.6))

def part_cannon(st):
    W, H = 2 * C, C
    d = Doc(W, H); k = st.key
    if k == 'mavi':
        # ray topu: damla gövde + iki ince ray, arada ışıyan hat
        for y0 in (7, 20):
            d.add(rect(22, y0, 39, 5, _ML(d), rx=2.5, sw=2))
        d.add(rect(26, 13.5, 32, 5, P['panel'], sw=0))
        d.add(line(27, 16, 58, 16, P['weapon_l'], 2.2))
        d.emit.append(line(27, 16, 58, 16, P['weapon_l'], 3, .9)); _hot(d, 58, 16, 6, P['weapon_l'], .7)
        for x in (36, 48):
            d.add(rect(x, 5, 4, 22, _WP(d), rx=2, sw=1.6))
        d.add(f'<ellipse cx="15" cy="16" rx="13" ry="12" fill="{_M(d)}" stroke="{INK}" stroke-width="2.5"/>')
        d.add(f'<ellipse cx="14" cy="16" rx="7" ry="6.5" fill="{_WP(d)}" stroke="{INK}" stroke-width="1.8"/>')
        gloss(d, 6, 7, 10, 6, .5)
    elif k == 'korsan':
        # hurda çifte: uzun ince üst namlu + kısa kalın alt namlu, dikenli kızak
        base = [(2, 7), (9, 1), (15, 6), (24, 4), (27, 12), (25, 21), (27, 29), (16, 27), (9, 31), (3, 25), (5, 16)]
        d.add(poly(base, _M(d), sw=2.5))
        d.add(rect(20, 5, 42, 7, _ML(d), rx=1, sw=2.2))
        d.add(rect(57, 3.5, 5, 10, P['metal_d'], sw=1.6))
        d.add(rect(20, 16, 28, 11, _M(d), rx=1, sw=2.2))
        d.add(rect(44, 14.5, 6, 14, P['metal_d'], sw=1.8))
        for x in (28, 37):
            d.add(rect(x, 4, 3.5, 24, P['weapon'], sw=1.4))
        d.add(poly([(6, 10), (16, 9), (18, 20), (8, 22)], _WP(d), sw=1.6))
        d.add(line(8, 12, 16, 19, INK, 1.6)); d.add(line(16, 11, 9, 20, INK, 1.6))
        rivets(d, [(22, 8), (22, 24)], r=1.2)
    elif k == 'orun':
        # boynuz: kabuk soğan + öne kıvrılan sivri diş, ucu kristal
        tusk = 'M16,5 C32,1 50,6 62,14 C50,17 36,24 20,27 Z'
        d.add(path(tusk, _ML(d), sw=2.4))
        d.add(path('M24,9 C36,8 48,10 57,14', 'none', sw=1.4, stroke=P['metal_ll']))
        for (x, y1, y2) in ((30, 5, 23), (40, 6, 20), (49, 8, 17)):
            d.add(line(x, y1, x - 3, y2, P['metal_d'], 1.5))
        tip = [(50, 9), (62, 14), (51, 17)]
        d.add(poly(tip, P['weapon_l'], sw=1.6)); d.emit.append(poly(tip, P['weapon_l'], sw=0)); _hot(d, 57, 14, 7, P['weapon_l'], .7)
        d.add(circ(14, 17, 12, _M(d), sw=2.5))
        d.add(path('M5,17 C8,9 18,7 23,13', 'none', sw=1.6, stroke=P['metal_ll']))
        gem = [(10, 17), (15, 11), (20, 17), (15, 23)]
        d.add(poly(gem, _WP(d), sw=1.6)); d.emit.append(poly(gem, P['weapon_l'], sw=0, extra='opacity="0.7"'))
    elif k == 'kul':
        # kor ağzı: kısa gövde, öne doğru açılan geniş ağız, içinde kor
        d.add(poly([(20, 10), (60, 2), (62, 6), (62, 26), (60, 30), (20, 22)], _M(d), sw=2.5))
        mouth = [(50, 7), (60, 5), (60, 27), (50, 25)]
        d.add(poly(mouth, '#120d10', sw=1.6)); d.emit.append(poly(mouth, P['ember'], sw=0, extra='opacity="0.9"')); _hot(d, 56, 16, 10, P['ember'], .8)
        for x, a in ((30, 8.3), (40, 6.3)):
            d.add(line(x, a, x, 32 - a, P['weapon'], 3))
        d.add(poly([(2, 9), (10, 4), (22, 6), (24, 16), (22, 26), (10, 28), (2, 23)], _MD(d), sw=2.5))
        crack = [(6, 14), (11, 17), (14, 13), (19, 18)]
        d.add(f'<polyline points="{pts(crack)}" fill="none" stroke="{P["weapon_l"]}" stroke-width="1.8" stroke-linecap="round"/>')
        d.emit.append(f'<polyline points="{pts(crack)}" fill="none" stroke="{P["weapon_l"]}" stroke-width="1.6" stroke-linecap="round"/>')
    elif k == 'orgu':
        # iğne: kare blok + tek ince omurga + küçülen üç çapraz kanat (kılçık)
        d.add(rect(24, 13, 38, 6, P['weapon'], sw=1.8))
        for x, h in ((32, 24), (43, 17), (53, 11)):
            d.add(rect(x, 16 - h / 2, 4, h, P['weapon'], sw=1.6))
        d.add(rect(3, 5, 22, 22, _M(d), sw=2.5))
        d.add(rect(8, 10, 12, 12, P['weapon'], sw=1.6))
        d.add(rect(12, 14, 4, 4, P['accent'], sw=0)); d.emit.append(rect(12, 14, 4, 4, P['accent'], sw=0)); _hot(d, 14, 16, 6, P['accent'], .6)
        d.add(rect(57.5, 14.5, 3, 3, P['accent'], sw=0)); d.emit.append(rect(57.5, 14.5, 3, 3, P['accent'], sw=0))
    else:
        # kehribar: ağır top. Pahlı kama, kalın namlu, yarıklı geniş namlu freni
        d.add(rect(22, 8.5, 30, 15, _ML(d), rx=1, sw=2.3))
        d.add(rect(36, 7, 5, 18, P['metal_d'], sw=1.4))
        d.add(rect(49, 4, 13, 24, _M(d), rx=1, sw=2.4))
        for x in (53, 57.5):
            d.add(rect(x, 7, 2.2, 18, P['panel'], sw=0))
        d.add(rect(28, 11.5, 7, 3, st.p1, sw=0)); d.add(rect(42, 11.5, 6, 3, st.p1, sw=0))
        base = plate_d(2, 3, 25, 26, st, 8)
        d.add(path(base, _M(d), sw=2.5))
        d.add(poly([(7, 8), (20, 8), (23, 16), (20, 24), (7, 24)], _WP(d), sw=1.8))
        d.add(circ(13, 16, 3.2, P['metal_d'], sw=1.5))
        rivets(d, [(5.5, 6.5), (5.5, 25.5)], r=1.2)
    damage(d, 51, [(4, 4, 26, 24)], holes=0)
    return d

def part_laser(st):
    W, H = 2 * C, C
    d = Doc(W, H); k = st.key
    if k == 'mavi':
        # iğne: küçük yuvarlak taban, sivrilen ince iğne, iki odak halkası, uçta ışık topu
        d.add(poly([(18, 12.5), (58, 14.8), (58, 17.2), (18, 19.5)], _ML(d), sw=2))
        for x, rx, ry in ((32, 3.2, 12.5), (45, 2.6, 8.5)):
            d.add(f'<ellipse cx="{x}" cy="16" rx="{rx}" ry="{ry}" fill="{_WP(d)}" stroke="{INK}" stroke-width="1.8"/>')
            d.emit.append(f'<ellipse cx="{x}" cy="16" rx="{rx * .4}" ry="{ry * .8}" fill="{P["weapon_l"]}" opacity="0.55"/>')
        d.add(circ(58, 16, 4, P['weapon_l'], sw=1.6)); _hot(d, 58, 16, 9, P['weapon_l'], .85)
        d.add(circ(12, 16, 10.5, _M(d), sw=2.5)); d.add(circ(12, 16, 5, _WP(d), sw=1.6)); gloss(d, 5, 8, 8, 5, .5)
    elif k == 'korsan':
        # kıskaç: açık bobinli çubuk, ucunda çalıntı kristali tutan iki eğri pençe
        d.add(rect(20, 13.5, 30, 5, P['metal_d'], sw=1.8))
        coil = [(22 + i * 3.6, 9.5 if i % 2 == 0 else 22.5) for i in range(8)]
        d.add(f'<polyline points="{pts(coil)}" fill="none" stroke="{INK}" stroke-width="4.2" stroke-linejoin="round"/>')
        d.add(f'<polyline points="{pts(coil)}" fill="none" stroke="{P["weapon"]}" stroke-width="2.2" stroke-linejoin="round"/>')
        up = [(44, 12), (50, 3), (61, 4), (62, 9), (56, 9), (52, 14)]
        d.add(poly(up, _ML(d), sw=2.2)); d.add(poly(_flip(up, 32), _M(d), sw=2.2))
        gem = [(52, 16), (57, 12), (62, 16), (57, 20)]
        d.add(poly(gem, P['weapon_l'], sw=1.6)); d.emit.append(poly(gem, P['weapon_l'], sw=0)); _hot(d, 57, 16, 8, P['weapon_l'], .8)
        base = [(2, 8), (8, 2), (15, 6), (23, 5), (25, 14), (23, 26), (14, 25), (9, 30), (3, 24), (5, 16)]
        d.add(poly(base, _M(d), sw=2.5))
        d.add(rect(8, 10, 9, 11, P['weapon'], sw=1.6)); d.add(line(9, 11, 16, 20, INK, 1.5))
        rivets(d, [(20, 9), (20, 22)], r=1.2)
    elif k == 'orun':
        # kristal üç dişli: kabuk tabandan öne uzanan üç kristal, ortadaki en uzun
        side = [(10, 4), (44, 3), (20, 12)]
        d.add(poly(side, _WP(d), sw=2)); d.add(poly(_flip(side, 32), _WP(d), sw=2))
        mid = [(14, 9), (62, 16), (14, 23)]
        d.add(poly(mid, P['weapon_l'], sw=2.2)); d.add(line(16, 16, 58, 16, '#ffffff', 1.4, .7))
        d.add(line(22, 11.5, 30, 20, P['weapon'], 1.2)); d.add(line(36, 13.5, 42, 18.5, P['weapon'], 1.2))
        d.emit.append(poly(mid, P['weapon_l'], sw=0, extra='opacity="0.75"')); _hot(d, 54, 16, 9, P['weapon_l'], .8)
        d.emit.append(poly(side, P['weapon'], sw=0, extra='opacity="0.4"')); d.emit.append(poly(_flip(side, 32), P['weapon'], sw=0, extra='opacity="0.4"'))
        shell = 'M4,2 C18,2 22,10 22,16 C22,22 18,30 4,30 C1,22 1,10 4,2 Z'
        d.add(path(shell, _M(d), sw=2.5))
        for yy in (9, 16, 23):
            d.add(path(f'M5,{yy} Q13,{yy - 3} 20,{yy}', 'none', sw=1.4, stroke=P['metal_ll']))
    elif k == 'kul':
        # açık çene: iki taş çene arasında kor çubuğu
        jaw = [(3, 3), (38, 2), (61, 10), (46, 11.5), (24, 10.5), (12, 14), (3, 13)]
        d.add(rect(12, 13.5, 44, 5, P['weapon'], sw=1.6))
        d.emit.append(rect(12, 14, 44, 4, P['weapon_l'], sw=0, extra='opacity="0.9"'))
        d.emit.append(f'<ellipse cx="38" cy="16" rx="26" ry="8" fill="{d.glow(P["ember"], .7)}"/>')
        d.add(poly(jaw, _M(d), sw=2.4)); d.add(poly(_flip(jaw, 32), _MD(d), sw=2.4))
        for x in (30, 40, 50):
            yy = 10.6 + (x - 24) * 0.02
            d.add(poly([(x - 2, yy), (x + 2, yy), (x, yy + 3.2)], P['metal_ll'], sw=1))
            d.add(poly([(x + 3, 32 - yy), (x + 7, 32 - yy), (x + 5, 32 - yy - 3.2)], P['metal_ll'], sw=1))
        d.add(poly([(2, 10), (11, 12), (11, 20), (2, 22)], P['panel'], sw=2))
    elif k == 'orgu':
        # kama: kare blok + öne sivrilen uzun üçgen, içi oyuk, ortasında kırmızı hat
        tri = [(22, 5), (62, 16), (22, 27)]
        d.add(poly(tri, P['weapon'], sw=2.4))
        d.add(poly([(27, 11), (50, 16), (27, 21)], P['panel'], sw=1.4))
        d.add(line(28, 16, 60, 16, P['accent'], 1.8)); d.emit.append(line(28, 16, 61, 16, P['accent'], 2.2)); _hot(d, 60, 16, 7, P['accent'], .8)
        d.add(rect(3, 5, 20, 22, _M(d), sw=2.5))
        for yy in (9, 14.5, 20):
            d.add(rect(7, yy, 12, 3, P['weapon'], sw=0))
    else:
        # kehribar: kutu gövde, tüpten taşan üç uzun soğutma kanadı, köşeli mercek başlığı
        d.add(rect(22, 11, 30, 10, _ML(d), sw=2.2))
        for x in (27, 34.5, 42):
            d.add(rect(x, 3.5, 4.5, 25, _WP(d), sw=1.8))
        hood = [(49, 7), (58, 9), (62, 13), (62, 19), (58, 23), (49, 25)]
        d.add(poly(hood, _M(d), sw=2.3))
        d.add(rect(55, 12, 5, 8, P['weapon_l'], sw=1.4)); d.emit.append(rect(55.5, 12.5, 4, 7, P['weapon_l'], sw=0)); _hot(d, 59, 16, 8, P['weapon_l'], .8)
        base = plate_d(2, 4, 23, 24, st, 7)
        d.add(path(base, _M(d), sw=2.5))
        d.add(rect(6, 9, 6, 14, P['weapon'], sw=1.5)); d.emit.append(rect(7, 10, 4, 12, P['weapon_l'], sw=0, extra='opacity="0.6"'))
        d.add(rect(15, 9, 5, 14, st.p1, sw=1.4))
    damage(d, 61, [(4, 6, 28, 20)], holes=0)
    return d

def part_engine(st, n):
    W, H = n * C, n * C
    d = Doc(W, H); k = st.key
    s = W / 64.0
    sw = 1.7 if n == 1 else 2.5
    def S(v): return v * s
    def SP(p): return [(x * s, y * s) for x, y in p]
    def R(x, y, w, h, fill, rx=0, w_=None): return rect(S(x), S(y), S(w), S(h), fill, rx=S(rx), sw=sw * .8 if w_ is None else w_)
    def E(cx, cy, rx, ry, fill, w_=None): return f'<ellipse cx="{f(S(cx))}" cy="{f(S(cy))}" rx="{f(S(rx))}" ry="{f(S(ry))}" fill="{fill}" stroke="{INK}" stroke-width="{sw * .8 if w_ is None else w_}"/>'
    def flame(shape_pts=None, ell=None):
        if shape_pts: d.add(poly(SP(shape_pts), '#140f0d', sw=sw * .5)); d.emit.append(poly(SP(shape_pts), P['flame'], sw=0, extra='opacity="0.92"'))
        if ell:
            cx, cy, rx, ry = ell
            d.emit.append(f'<ellipse cx="{f(S(cx))}" cy="{f(S(cy))}" rx="{f(S(rx))}" ry="{f(S(ry))}" fill="{d.glow(P["ember"], .8)}"/>')
    if k == 'mavi':
        # akıcı motor kabini: damla gövde, iki süpürme kanat, arkada halka lüle
        fin = [(34, 18), (40, 5), (58, 2), (61, 7), (52, 16)]
        d.add(poly(SP(fin), d.cel(st.p1, st.p1l, st.p1d), sw=sw * .8)); d.add(poly(SP(_flip(fin, 64)), d.cel(st.p1, st.p1l, st.p1d), sw=sw * .8))
        d.add(E(40, 32, 22, 17, _M(d), sw))
        d.add(path(f'M{f(S(24))},{f(S(26))} Q{f(S(40))},{f(S(15))} {f(S(56))},{f(S(26))}', 'none', sw=sw * .6, stroke=P['metal_ll']))
        d.add(R(34, 29, 22, 6, st.p1, rx=3))
        d.add(E(11, 32, 9, 27, _ML(d), sw))
        d.add(E(10, 32, 5, 20, '#10161e', sw * .5))
        d.emit.append(f'<ellipse cx="{f(S(10))}" cy="{f(S(32))}" rx="{f(S(4.4))}" ry="{f(S(19))}" fill="{P["flame"]}" opacity="0.92"/>')
        flame(ell=(9, 32, 10, 26))
    elif k == 'korsan':
        # hurda demeti: boyu ve kalınlığı farklı üç egzoz borusu, dikenli kaynak plakası
        body = [(30, 5), (40, 2), (47, 7), (58, 4), (62, 14), (59, 30), (62, 48), (57, 61), (44, 57), (38, 62), (31, 56), (33, 30)]
        d.add(poly(SP(body), _M(d), sw=sw))
        d.add(poly(SP([(40, 14), (56, 12), (55, 50), (41, 52)]), d.cel(st.p1, st.p1l, st.p1d), sw=sw * .7))
        d.add(line(S(42), S(16), S(54), S(48), INK, sw * .7)); d.add(line(S(54), S(15), S(43), S(49), INK, sw * .7))
        for (x0, y0, hh) in ((2, 5, 13), (12, 23, 17), (20, 45, 14)):
            d.add(R(x0, y0, 36 - x0, hh, _ML(d), rx=1, w_=sw * .9))
            d.add(R(x0, y0 - 1.5, 6, hh + 3, P['metal_d'], w_=sw * .7))
            d.add(R(x0 + (36 - x0) * .55, y0 - 1, 3, hh + 2, P['weapon'], w_=sw * .5))
            flame(shape_pts=[(x0 + .5, y0 + 2), (x0 + 3.5, y0 + 2), (x0 + 3.5, y0 + hh - 2), (x0 + .5, y0 + hh - 2)], ell=(x0 + 1, y0 + hh / 2, 7, hh * .75))
    elif k == 'orun':
        # mürekkep balığı: soğan gövde, arkaya süzülen üç sivri kol, aralarında ışıyan ağız
        arm = [(36, 12), (22, 3), (8, 1), (1, 5), (12, 10), (22, 18), (28, 26)]
        d.add(poly(SP(arm), _ML(d), sw=sw * .9)); d.add(poly(SP(_flip(arm, 64)), _M(d), sw=sw * .9))
        flame(shape_pts=[(12, 20), (24, 22), (27, 32), (24, 42), (12, 44), (6, 32)], ell=(14, 32, 14, 20))
        midarm = [(30, 27), (14, 29), (2, 32), (14, 35), (30, 37)]
        d.add(poly(SP(midarm), P['weapon_l'], sw=sw * .7)); d.emit.append(poly(SP(midarm), P['weapon_l'], sw=0, extra='opacity="0.8"'))
        d.add(path(f'M{f(S(28))},{f(S(32))} C{f(S(28))},{f(S(12))} {f(S(44))},{f(S(6))} {f(S(54))},{f(S(10))} C{f(S(64))},{f(S(16))} {f(S(64))},{f(S(48))} {f(S(54))},{f(S(54))} C{f(S(44))},{f(S(58))} {f(S(28))},{f(S(52))} {f(S(28))},{f(S(32))} Z', _M(d), sw=sw))
        for yy in (20, 32, 44):
            d.add(path(f'M{f(S(33))},{f(S(yy))} Q{f(S(46))},{f(S(yy - 6))} {f(S(59))},{f(S(yy))}', 'none', sw=sw * .55, stroke=P['metal_ll']))
        gem = [(40, 32), (47, 25), (54, 32), (47, 39)]
        d.add(poly(SP(gem), _WP(d), sw=sw * .7)); d.emit.append(poly(SP(gem), P['weapon_l'], sw=0, extra='opacity="0.6"'))
    elif k == 'kul':
        # kukuleta: köşeli taş kabuk, arkada lüle yerine dört yatay kor yarığı
        hood = [(62, 9), (34, 2), (8, 10), (3, 20), (3, 44), (8, 54), (34, 62), (62, 55)]
        d.add(poly(SP(hood), _M(d), sw=sw))
        d.add(poly(SP([(62, 9), (34, 2), (30, 14), (30, 50), (34, 62), (62, 55)]), _MD(d), sw=sw * .7))
        for yy in (13, 24, 35, 46):
            slit = [(6, yy), (24, yy - 1.5), (24, yy + 6.5), (6, yy + 5)]
            flame(shape_pts=slit)
        flame(ell=(12, 32, 15, 28))
        crack = SP([(36, 20), (44, 27), (41, 34), (50, 40), (47, 47)])
        d.add(f'<polyline points="{pts(crack)}" fill="none" stroke="{P["weapon_l"]}" stroke-width="{sw * .7}" stroke-linecap="round"/>')
        d.emit.append(f'<polyline points="{pts(crack)}" fill="none" stroke="{P["weapon_l"]}" stroke-width="{sw * .6}" stroke-linecap="round"/>')
    elif k == 'orgu':
        # çatal: kare blok, arkaya uzanan iki düz diş, aralarında asılı ışıyan baklava
        for y0 in (6, 46):
            d.add(R(3, y0, 30, 12, P['weapon'], w_=sw * .9))
            d.add(R(3, y0 + 4, 24, 4, P['panel'], w_=0))
        dia = [(16, 20), (27, 32), (16, 44), (5, 32)]
        d.add(poly(SP(dia), '#1a0d0c', sw=sw * .7)); d.emit.append(poly(SP(dia), P['flame'], sw=0, extra='opacity="0.92"')); flame(ell=(16, 32, 15, 18))
        d.add(R(30, 4, 32, 56, _M(d), w_=sw))
        d.add(R(37, 11, 18, 42, P['weapon'], w_=sw * .7))
        d.add(R(43, 28, 6, 8, P['accent'], w_=0)); d.emit.append(R(43, 28, 6, 8, P['accent'], w_=0))
    else:
        # kehribar: roket. Geniş yivli çan, kutu gövde, üstte ve altta yakıt tankı
        for y0 in (2, 51):
            d.add(R(28, y0, 32, 11, d.cel(st.p1, st.p1l, st.p1d), rx=5, w_=sw * .9))
            d.add(R(40, y0, 3, 11, st.p1d, w_=0))
        body = plate_d(S(24), S(11), S(38), S(42), st, S(8))
        d.add(path(body, _M(d), sw=sw))
        d.add(R(42, 17, 15, 30, P['metal_d'], w_=sw * .7))
        for kk in range(3):
            d.add(line(S(46 + kk * 4), S(20), S(46 + kk * 4), S(44), P['metal_l'], sw * .5))
        bell = [(28, 20), (16, 14), (2, 3), (2, 61), (16, 50), (28, 44)]
        d.add(poly(SP(bell), d.cel(P['metal_d'], P['metal'], '#363331'), sw=sw))
        for x in (8, 14, 20):
            t = (x - 2) / 26.0; y1 = 3 + t * 17; y2 = 61 - t * 17
            d.add(line(S(x), S(y1 + 1), S(x), S(y2 - 1), P['metal_l'], sw * .5))
        flame(shape_pts=[(2.5, 8), (8, 13), (8, 51), (2.5, 56)], ell=(6, 32, 10, 26))
        d.add(R(24, 26, 8, 12, st.p1, w_=sw * .6))
    damage(d, 100 + n, [(S(20), S(10), S(40), S(44))], holes=1 if n > 1 else 0)
    return d

def part_armor(st, n):
    W, H = n * C, C
    d = Doc(W, H); k = st.key
    for i in range(n):
        x = i * C
        def X(p): return [(x + a, b) for a, b in (p if i % 2 == 0 else [(32 - a_, b_) for a_, b_ in p])]
        if k == 'mavi':
            # üst üste binen iki yuvarlak seramik kiremit
            d.add(rect(x + 2, 2, 28, 28, _AR(d), rx=9, sw=2.5))
            sh = f'M{x+2},{11} Q{x+2},{2} {x+11},{2} H{x+17} Q{x+25},{16} {x+17},{30} H{x+11} Q{x+2},{30} {x+2},{21} Z'
            d.add(path(sh, d.cel(P['armor_l'], '#ffffff', P['armor']), sw=2))
            d.add(path(f'M{x+7},{9} Q{x+12},{5} {x+17},{8}', 'none', sw=1.8, stroke='#ffffff'))
            d.add(circ(x + 25, 16, 2.2, st.p1, sw=1.2))
        elif k == 'korsan':
            # yamalı hurda sac: köşesi kopuk, çentikli levha + eğri kaynaklı yama + diken
            pl = [(3, 4), (20, 2), (22, 6), (27, 3), (30, 11), (28, 16), (30, 28), (17, 30), (13, 27), (4, 29), (2, 15)]
            d.add(poly(X(pl), _AR(d), sw=2.5))
            patch = [(8, 9), (21, 7), (23, 19), (10, 22)]
            d.add(poly(X(patch), d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=1.8))
            for (a, b) in ((10, 11), (20, 10), (21, 18), (12, 20)):
                px = x + a if i % 2 == 0 else x + 32 - a
                d.add(circ(px, b, 1.3, INK, sw=0))
            sp = [(18, 23), (27, 26), (19, 28)]
            d.add(poly(X(sp), P['weapon'], sw=1.5))
        elif k == 'orun':
            # kabuk pulları: üst üste binen üç kavisli pul
            d.add(rect(x + 2, 2, 28, 28, P['armor_d'], rx=8, sw=2.5))
            for (cx, cy, r) in ((x + 11, 11, 9.5), (x + 22, 14, 9), (x + 14, 22, 9.5)):
                d.add(circ(cx, cy, r, _AR(d), sw=1.9))
                d.add(path(f'M{f(cx - r * .6)},{f(cy - r * .2)} Q{f(float(cx))},{f(cy - r * .9)} {f(cx + r * .6)},{f(cy - r * .2)}', 'none', sw=1.4, stroke=P['armor_l']))
            g = [(x + 24, 23), (x + 27, 26), (x + 24, 29), (x + 21, 26)]
            d.add(poly(g, P['accent'], sw=1.2)); d.emit.append(poly(g, P['accent'], sw=0, extra='opacity="0.7"'))
        elif k == 'kul':
            # yontulmuş kor taşı: yüzeyli kaya, içinden geçen ışıyan çatlak
            rock = [(4, 6), (15, 2), (27, 4), (30, 14), (28, 27), (16, 30), (5, 27), (2, 16)]
            d.add(poly(X(rock), _AR(d), sw=2.5))
            for a, b in (((15, 2), (13, 14)), ((30, 14), (13, 14)), ((16, 30), (13, 14)), ((2, 16), (13, 14))):
                (x1, y1), (x2, y2) = X([a, b]); d.add(line(x1, y1, x2, y2, P['armor_d'], 1.4))
            d.add(poly(X([(15, 2), (27, 4), (30, 14), (13, 14)]), P['armor_l'], sw=0, extra='opacity="0.35"'))
            cr = X([(6, 22), (12, 18), (17, 22), (22, 15), (27, 18)])
            d.add(f'<polyline points="{pts(cr)}" fill="none" stroke="{INK}" stroke-width="3.2" stroke-linecap="round" stroke-linejoin="round"/>')
            d.add(f'<polyline points="{pts(cr)}" fill="none" stroke="{P["accent"]}" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"/>')
            d.emit.append(f'<polyline points="{pts(cr)}" fill="none" stroke="{P["accent"]}" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/>')
        elif k == 'orgu':
            # dama: keskin kare, dört çeyrek (iki açık, iki grafit), ortada kırmızı nokta
            d.add(rect(x + 2, 2, 28, 28, P['armor'], sw=2.5))
            a0 = 0 if i % 2 == 0 else 14
            d.add(rect(x + 2 + a0, 2, 14, 14, P['panel'], sw=1.2)); d.add(rect(x + 16 - a0, 16, 14, 14, P['panel'], sw=1.2))
            d.add(rect(x + 13, 13, 6, 6, P['accent'], sw=1.4)); d.emit.append(rect(x + 14, 14, 4, 4, P['accent'], sw=0))
        else:
            # kehribar: pahlı kalın levha, ortada yükseltilmiş sırt, uyarı şeridi, köşe perçinleri
            dd = plate_d(x + 2, 2, C - 4, C - 4, st, 8)
            d.add(path(dd, _AR(d), sw=2.5))
            cid = d.clip(f'<path d="{dd}"/>')
            d.add(f'<g clip-path="url(#{cid})">' + line(x + 2, 30, x + 30, 2, st.p1, 5) + line(x - 5, 30, x + 23, 2, P['armor_d'], 1.2) + '</g>')
            d.add(rect(x + 11, 6, 10, 20, d.cel(P['armor_l'], '#ffffff', P['armor']), sw=1.8))
            d.add(line(x + 16, 9, x + 16, 23, P['armor_d'], 1.3))
            rivets(d, [(x + 6.5, 6.5), (x + C - 6.5, 6.5), (x + 6.5, C - 6.5), (x + C - 6.5, C - 6.5)], r=1.3)
    damage(d, 30 + n, [(4, 4, W - 8, H - 8)], holes=0)
    return d

def part_reactor(st):
    W, H = 2 * C, 2 * C
    d = Doc(W, H); k = st.key
    RG, RC = P['reactor_glow'], P['reactor']
    def core(r, cx=32, cy=32):
        d.add(circ(cx, cy, r, RC, sw=2.2)); d.add(circ(cx, cy, r * .55, RG, sw=1.5))
        d.add(path(f'M{f(cx - r * .7)},{f(cy - r * .1)} Q{f(cx - r * .6)},{f(cy - r * .7)} {f(cx)},{f(cy - r * .75)}', 'none', sw=1.8, stroke='#ffffff', extra='opacity="0.5"'))
        d.emit.append(circ(cx, cy, r * .55, '#ffffff', sw=0, extra='opacity="0.9"')); d.emit.append(circ(cx, cy, r * .95, RG, sw=0, extra='opacity="0.45"'))
        d.emit.append(circ(cx, cy, r * 1.7, d.glow(RG, .7), sw=0))
    if k == 'mavi':
        # halkadaki küre: köşesiz, seramik dış halka, iki yörünge yayı, ortada ışıyan küre
        d.add(circ(32, 32, 29, _AR(d), sw=2.5))
        d.add(circ(32, 32, 22, P['panel'], sw=2))
        for rot in (-32, 32):
            d.add(f'<ellipse cx="32" cy="32" rx="27" ry="9" fill="none" stroke="{INK}" stroke-width="5" transform="rotate({rot} 32 32)"/>')
            d.add(f'<ellipse cx="32" cy="32" rx="27" ry="9" fill="none" stroke="{st.p1}" stroke-width="2.6" transform="rotate({rot} 32 32)"/>')
        core(14)
        for a in (90, 270):
            d.add(circ(32 + math.cos(math.radians(a)) * 25.5, 32 + math.sin(math.radians(a)) * 25.5, 2, st.p1d, sw=1.2))
    elif k == 'korsan':
        # zincirli varil: yatık kazan, üç kuşak, yana çıkan baca, eğri kaynak plakası
        base = [(4, 8), (16, 3), (30, 6), (47, 2), (60, 9), (57, 30), (61, 52), (50, 60), (33, 57), (17, 61), (4, 54), (7, 31)]
        d.add(poly(base, _MD(d), sw=2.5))
        d.add(rect(44, 3, 11, 16, _ML(d), sw=2)); d.add(rect(42.5, 2, 14, 5, P['metal_d'], sw=1.6))
        d.add(rect(7, 15, 50, 36, _M(d), rx=10, sw=2.5))
        for x in (14, 29.5, 45):
            d.add(rect(x, 13.5, 5, 39, d.cel(st.p1, st.p1l, st.p1d), sw=1.6))
        slit = [(21, 27), (43, 25), (44, 38), (20, 39)]
        d.add(poly(slit, '#140d08', sw=1.8)); d.emit.append(poly(slit, RG, sw=0, extra='opacity="0.9"'))
        d.add(line(27, 26, 26, 39, INK, 2)); d.add(line(37, 26, 38, 39, INK, 2))
        d.emit.append(f'<ellipse cx="32" cy="32" rx="22" ry="14" fill="{d.glow(RG, .7)}"/>')
        d.add(line(8, 52, 20, 58, P['metal_ll'], 2)); rivets(d, [(10, 10), (56, 55)], r=1.4)
    elif k == 'orun':
        # kristal çiçeği: altı sivri yaprak, ortada ışıyan kristal kümesi
        for j in range(6):
            a = math.radians(j * 60 + 30); ca, sa = math.cos(a), math.sin(a)
            def T(u, v): return (32 + ca * u - sa * v, 32 + sa * u + ca * v)
            leaf = [T(8, -8.5), T(22, -7), T(30.5, 0), T(22, 7), T(8, 8.5)]
            d.add(poly(leaf, _M(d) if j % 2 == 0 else _ML(d), sw=2.2))
            p1_, p2_ = T(11, 0), T(27, 0); d.add(line(p1_[0], p1_[1], p2_[0], p2_[1], P['metal_ll'], 1.4))
        d.add(circ(32, 32, 14.5, P['panel'], sw=2.2))
        hexp = [(32 + math.cos(math.radians(a)) * 11.5, 32 + math.sin(math.radians(a)) * 11.5) for a in range(0, 360, 60)]
        d.add(poly(hexp, RC, sw=2))
        for q in hexp: d.add(line(32, 32, q[0], q[1], RG, 1.2, .8))
        star = [(32, 23), (35, 29), (41, 32), (35, 35), (32, 41), (29, 35), (23, 32), (29, 29)]
        d.add(poly(star, RG, sw=1.4)); d.emit.append(poly(star, '#ffffff', sw=0, extra='opacity="0.9"')); d.emit.append(poly(hexp, RG, sw=0, extra='opacity="0.5"'))
        d.emit.append(circ(32, 32, 22, d.glow(RG, .7), sw=0))
    elif k == 'kul':
        # pençe: kor küresini saran üç eğri taş diş (üç kollu sarmal)
        d.add(circ(32, 32, 17, P['panel'], sw=2))
        core(11)
        for j in range(3):
            a = math.radians(j * 120 - 20); ca, sa = math.cos(a), math.sin(a)
            def T(u, v): return (32 + ca * u - sa * v, 32 + sa * u + ca * v)
            claw = [T(10, -18), T(24, -17), T(30, -4), T(27, 12), T(17, 22), T(21, 9), T(19, -3), T(13, -9)]
            d.add(poly(claw, d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=2.4))
            e1, e2, e3 = T(24, -12), T(26, -2), T(23, 9)
            d.add(f'<polyline points="{pts([e1, e2, e3])}" fill="none" stroke="{P["accent"]}" stroke-width="2.2" stroke-linecap="round"/>')
            d.emit.append(f'<polyline points="{pts([e1, e2, e3])}" fill="none" stroke="{P["accent"]}" stroke-width="1.4" stroke-linecap="round"/>')
    elif k == 'orgu':
        # kare içinde baklava: grafit çerçeve, açık baklava, ortada kırmızı kare
        d.add(rect(3, 3, 58, 58, _M(d), sw=2.5))
        d.add(rect(8, 8, 48, 48, P['panel'], sw=1.4))
        dia = [(32, 6), (58, 32), (32, 58), (6, 32)]
        d.add(poly(dia, P['armor'], sw=2.4))
        d.add(poly([(32, 15), (49, 32), (32, 49), (15, 32)], P['panel'], sw=1.6))
        d.add(rect(24, 24, 16, 16, RC, sw=2)); d.add(rect(28, 28, 8, 8, RG, sw=1.2))
        d.emit.append(rect(28, 28, 8, 8, '#ffffff', sw=0)); d.emit.append(rect(24, 24, 16, 16, RG, sw=0, extra='opacity="0.6"')); d.emit.append(circ(32, 32, 24, d.glow(RG, .7), sw=0))
        for (cx, cy) in ((8, 8), (56, 8), (8, 56), (56, 56)):
            d.add(rect(cx - 2.5, cy - 2.5, 5, 5, P['armor'], sw=1))
    else:
        # kehribar: kazan. Pahlı taban, sekizgen ocak, çaprazlarda dört kalın soğutma kanadı, altta uyarı şeridi
        base = plate_d(3, 3, 58, 58, st, 14)
        d.add(path(base, _M(d), sw=2.5))
        for a in (45, 135, 225, 315):
            ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
            def T(u, v): return (32 + ca * u - sa * v, 32 + sa * u + ca * v)
            d.add(poly([T(17, -6), T(31, -5), T(31, 5), T(17, 6)], P['metal_d'], sw=1.8))
            for u in (21, 25, 29):
                p1_, p2_ = T(u, -4), T(u, 4); d.add(line(p1_[0], p1_[1], p2_[0], p2_[1], P['metal_l'], 1.2))
        octo = [(32 + math.cos(math.radians(a)) * 22, 32 + math.sin(math.radians(a)) * 22) for a in range(22, 382, 45)]
        d.add(poly(octo, d.cel(st.p1, st.p1l, st.p1d), sw=2.5))
        octo2 = [(32 + math.cos(math.radians(a)) * 16, 32 + math.sin(math.radians(a)) * 16) for a in range(22, 382, 45)]
        d.add(poly(octo2, P['metal_d'], sw=1.8))
        core(11.5)
        for q in octo:
            d.add(circ(32 + (q[0] - 32) * .86, 32 + (q[1] - 32) * .86, 1.5, INK, sw=0))
    damage(d, 111, [(10, 10, 44, 44)], holes=1)
    return d

def part_armor_reactive(st):
    """Reaktif zırh: ırkın zırh levhası + ortada 2x2 patlayıcı tuğla."""
    d = part_armor(st, 1)
    for (x, y) in [(9, 9), (17, 9), (9, 17), (17, 17)]:
        d.add(rect(x, y, 6.5, 6.5, d.cel(P['metal_l'], P['metal_ll'], P['metal']), rx=2 if st.rounded else 0, sw=1.4))
        d.add(circ(x + 3.25, y + 3.25, 1.3, '#d9583a', sw=0))
    return d

def part_reactor_large(st):
    """Büyük reaktör 3×3: ırkın reaktör biçimi büyütülmüş + köşelerde dört yardımcı çekirdek."""
    d = resize(part_reactor(st), 3 * C, 3 * C)
    W = 3 * C
    for (x, y) in ((11, 11), (W - 11, 11), (11, W - 11), (W - 11, W - 11)):
        d.add(circ(x, y, 7, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2)); d.add(circ(x, y, 3.6, P['reactor_glow'], sw=1.4))
        d.emit.append(circ(x, y, 3, P['reactor_glow'], sw=0)); d.emit.append(circ(x, y, 9, d.glow(P['reactor_glow'], .6), sw=0))
    return d

PARTS = {
    'scanner': part_scanner,
    'ecm_suite': part_ecm_suite,
    'armor_plate': lambda st: part_armor(st, 1),
    'armor_plate_wide': lambda st: part_armor(st, 2),
    'bridge': part_bridge, 'cannon': part_cannon, 'laser': part_laser, 'mining_laser': part_mining_laser,
    'turret': part_turret, 'cargo_bay': part_cargo,
    'engine_small': lambda st: part_engine(st, 1), 'engine_medium': lambda st: part_engine(st, 2),
    'reactor_small': part_reactor, 'shield_generator': part_shield,
    'missile_rack': part_missile_rack, 'flak_cannon': part_flak, 'armor_reactive': part_armor_reactive,
    'void_lance': part_void_lance,
    'turret_light': part_turret_light, 'turret_heavy': part_turret_heavy, 'point_defense': part_point_defense,
    'ion_cannon': part_ion_cannon, 'torpedo_launcher': part_torpedo_launcher, 'repair_beam': part_repair_beam, 'hangar': part_hangar,
    'engine_large': lambda st: part_engine(st, 3), 'reactor_large': part_reactor_large,
    'scanner_long': part_scanner_long,
}


# ================================================================ İKİNCİL PARÇALAR: ırka göre BİÇİM (v0.55)
# Kalkan, füze, köprü, kargo ve mızrak da artık her ırkta ayrı siluet. Kehribar (ve mızrakta Orun) eski çizimi korur.
# Renkler P[...] paletinden gelir ki kademe varyantlarının renk değişimi (variant → swap) çalışsın.
def _ell(cx, cy, rx, ry, fill, sw=2.0, rot=0, extra=''):
    tr = f' transform="rotate({f(rot)} {f(cx)} {f(cy)})"' if rot else ''
    st_ = f'stroke="{INK}" stroke-width="{sw}"' if sw else ''
    return f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(rx)}" ry="{f(ry)}" fill="{fill}" {st_}{tr} {extra}/>'
P0_SHIELD, P0_WINDOW = '#3f93a8', '#9fd8ff'
def _SH(d): return d.cel(P['shield'], '#6fc0d2' if P['shield'] == P0_SHIELD else P['shield_glow'], P['shield_d'])
def _CG(d): return d.cel(P['cargo'], P['cargo_l'], P['cargo_d'])
def _WN(d): return d.cel(P['window'], '#e2f6ff' if P['window'] == P0_WINDOW else P['window'], P['window_d'], hi=.3, lo=.7)

def _race_shield(st):
    k = st.key
    if k not in ('mavi', 'korsan', 'orun', 'kul', 'orgu'): return None
    W = H = 2 * C; d = Doc(W, H); c = 32
    if k == 'mavi':
        # halka içinde kubbe: dört yörünge düğümü
        d.add(circ(c, c, 29, _M(d), sw=2.5))
        d.add(circ(c, c, 23, P['panel'], sw=1.8))
        d.add(circ(c, c, 19, _SH(d), sw=2.2))
        d.add(circ(c, c, 10, P['shield_glow'], sw=1.8))
        d.add(f'<path d="M18,26 A16,16 0 0 1 38,17" fill="none" stroke="#ffffff" stroke-width="2.2" stroke-linecap="round" opacity="0.6"/>')
        for a in (45, 135, 225, 315):
            x, y = c + math.cos(math.radians(a)) * 26, c + math.sin(math.radians(a)) * 26
            d.add(circ(x, y, 4.2, _ML(d), sw=1.6)); d.emit.append(circ(x, y, 2, P['shield_glow'], sw=0))
        d.emit.append(circ(c, c, 9, '#ffffff', sw=0, extra='opacity="0.9"')); d.emit.append(circ(c, c, 24, d.glow(P['shield_glow'], .7), sw=0))
    elif k == 'korsan':
        # hurda yayıcı: eğri levha, üç kondansatör, yamuk çanak, kablolar
        d.add(poly([(3, 6), (30, 2), (60, 5), (62, 34), (58, 60), (28, 62), (4, 58), (2, 30)], _M(d), sw=2.5))
        for i, y in enumerate((9, 24, 39)):
            d.add(rect(6 + i * 1.5, y, 14, 12, _MD(d), rx=1, sw=1.8)); d.add(rect(8 + i * 1.5, y + 3, 10, 3, P['shield'], sw=1))
            d.add(line(20 + i * 1.5, y + 6, 30, 32, INK, 2.4)); d.add(line(20 + i * 1.5, y + 6, 30, 32, P['accent'], 1))
        d.add(_ell(41, 32, 18, 21, P['metal_d'], 2.2, -12))
        d.add(_ell(41, 32, 14, 17, _SH(d), 2, -12))
        d.add(_ell(41, 32, 6, 7, P['shield_glow'], 1.6, -12))
        d.add(line(29, 18, 53, 46, INK, 2)); d.add(line(28, 44, 52, 20, INK, 1.4, .7))
        rivets(d, [(8, 56), (56, 9), (55, 55), (30, 6)], r=1.4)
        d.emit.append(_ell(41, 32, 5, 6, '#ffffff', 0, -12, 'opacity="0.8"')); d.emit.append(circ(41, 32, 20, d.glow(P['shield_glow'], .6), sw=0))
    elif k == 'orun':
        # beş yapraklı çiçek, ortada inci
        d.add(circ(c, c, 12, _M(d), sw=2.2))
        for i in range(5):
            a = -90 + i * 72
            x, y = c + math.cos(math.radians(a)) * 17, c + math.sin(math.radians(a)) * 17
            d.add(_ell(x, y, 13, 8.5, _SH(d), 2.2, a))
            d.add(line(c + math.cos(math.radians(a)) * 9, c + math.sin(math.radians(a)) * 9, c + math.cos(math.radians(a)) * 26, c + math.sin(math.radians(a)) * 26, P['shield_glow'], 1.4, .8))
            d.emit.append(line(c + math.cos(math.radians(a)) * 9, c + math.sin(math.radians(a)) * 9, c + math.cos(math.radians(a)) * 26, c + math.sin(math.radians(a)) * 26, P['shield_glow'], 1.2, .7))
        d.add(circ(c, c, 9, P['shield_glow'], sw=2)); d.add(circ(29, 29, 3, '#ffffff', sw=0, extra='opacity="0.7"'))
        d.emit.append(circ(c, c, 8, '#ffffff', sw=0, extra='opacity="0.85"')); d.emit.append(circ(c, c, 24, d.glow(P['shield_glow'], .7), sw=0))
    elif k == 'kul':
        # altıgen kaya taban, içe bakan üç pençe, ortada kor
        hexp = [(c + math.cos(math.radians(a)) * 29, c + math.sin(math.radians(a)) * 29) for a in range(0, 360, 60)]
        d.add(poly(hexp, _MD(d), sw=2.5))
        d.add(circ(c, c, 12, '#120d10', sw=1.6))
        for i in range(3):
            a = math.radians(-90 + i * 120)
            tip = (c + math.cos(a) * 7, c + math.sin(a) * 7)
            b1 = (c + math.cos(a - .55) * 27, c + math.sin(a - .55) * 27); b2 = (c + math.cos(a + .55) * 27, c + math.sin(a + .55) * 27)
            d.add(poly([b1, tip, b2], _M(d), sw=2.2))
            m = (c + math.cos(a) * 20, c + math.sin(a) * 20)
            d.add(line(m[0], m[1], tip[0], tip[1], P['shield_glow'], 1.6)); d.emit.append(line(m[0], m[1], tip[0], tip[1], P['shield_glow'], 1.6, .9))
        d.add(circ(c, c, 6, P['shield'], sw=1.6))
        d.emit.append(circ(c, c, 5, P['shield_glow'], sw=0)); d.emit.append(circ(c, c, 20, d.glow(P['shield_glow'], .75), sw=0))
    else:
        # sayıcılar: kare çerçeve içinde baklava, köşe küpleri
        d.add(rect(3, 3, 58, 58, _M(d), sw=2.5))
        d.add(rect(9, 9, 46, 46, P['panel'], sw=1.8))
        d.add(poly([(c, 11), (53, c), (c, 53), (11, c)], _SH(d), sw=2.2))
        d.add(poly([(c, 21), (43, c), (c, 43), (21, c)], P['panel'], sw=1.6))
        d.add(rect(27, 27, 10, 10, P['accent'], sw=1.4))
        for (x, y) in ((4, 4), (52, 4), (4, 52), (52, 52)):
            d.add(rect(x, y, 8, 8, P['shield'], sw=1.6))
        d.emit.append(rect(28, 28, 8, 8, P['accent'], sw=0)); d.emit.append(circ(c, c, 18, d.glow(P['accent'], .6), sw=0))
    damage(d, 121, [(10, 10, 44, 44)], holes=1)
    return d

def _race_missile(st):
    k = st.key
    if k not in ('mavi', 'korsan', 'orun', 'kul', 'orgu'): return None
    W, H = 2 * C, C; d = Doc(W, H)
    tipc = '#d9583a'
    if k == 'mavi':
        # üç kapsül tüp, kademeli; damla gövde
        d.add(_ell(13, 16, 11, 13, _M(d), 2.5))
        for i, (y, x1) in enumerate(((7.5, 56), (16, 61), (24.5, 56))):
            d.add(rect(16, y - 3.6, x1 - 22, 7.2, _ML(d), rx=3.6, sw=1.8))
            d.add(path(f'M{x1-8},{y-3.6} L{x1-4},{y-3.6} A3.6,3.6 0 0 1 {x1-4},{y+3.6} L{x1-8},{y+3.6} Z', P['weapon'], sw=1.5))
            d.add(line(22, y - 1.6, x1 - 12, y - 1.6, '#ffffff', 1.1, .5))
            d.emit.append(circ(x1 - 3, y, 1.4, P['weapon_l'], sw=0))
        d.add(_ell(12, 16, 5, 6.5, _WP(d), 1.6))
    elif k == 'korsan':
        # boyu farklı beş roket, iki kuşakla bağlı
        d.add(poly([(2, 4), (14, 2), (17, 16), (14, 30), (3, 28), (5, 16)], _M(d), sw=2.5))
        for i, (y, x1) in enumerate(((5, 50), (10.5, 61), (16, 54), (21.5, 59), (27, 47))):
            d.add(rect(11, y - 2.3, x1 - 17, 4.6, _ML(d) if i % 2 else _M(d), sw=1.5))
            d.add(poly([(x1 - 6, y - 2.3), (x1, y), (x1 - 6, y + 2.3)], tipc if i % 2 else P['weapon'], sw=1.3))
            d.add(poly([(11, y - 2.3), (8, y - 3.4), (8, y + 3.4), (11, y + 2.3)], P['metal_d'], sw=1.1))
        for x in (22, 38):
            d.add(rect(x, 2, 4, 28, P['metal_d'], sw=1.6)); d.add(rect(x + 1, 3, 2, 26, P['weapon'], sw=0))
        rivets(d, [(24, 4.5), (24, 27.5), (40, 4.5), (40, 27.5)], r=1)
    elif k == 'orun':
        # üç tohum kesesi, kristal uç
        d.add(path('M3,16 C6,4 16,3 20,10 C22,14 22,18 20,22 C16,29 6,28 3,16 Z', _M(d), sw=2.5))
        for (y, x1, rot) in ((7.5, 54, -6), (16, 60, 0), (24.5, 54, 6)):
            cx = (18 + x1) / 2
            d.add(_ell(cx, y, (x1 - 18) / 2, 4.2, _ML(d), 1.8, rot))
            d.add(line(22, y, x1 - 10, y, P['metal_d'], 1.1, .8))
            tip = [(x1 - 8, y - 2.6), (x1 + 1, y + rot * .12), (x1 - 8, y + 2.6)]
            d.add(poly(tip, P['weapon_l'], sw=1.3)); d.emit.append(poly(tip, P['weapon_l'], sw=0, extra='opacity="0.8"'))
        gem = [(8, 16), (12, 11), (16, 16), (12, 21)]
        d.add(poly(gem, _WP(d), sw=1.5)); d.emit.append(poly(gem, P['weapon_l'], sw=0, extra='opacity="0.6"'))
    elif k == 'kul':
        # kaya beşikte iki büyük kor kıymığı
        d.add(poly([(2, 5), (30, 2), (34, 9), (26, 16), (34, 23), (30, 30), (2, 27)], _MD(d), sw=2.5))
        for y in (9, 23):
            shard = [(12, y - 5), (44, y - 3.5), (62, y), (44, y + 3.5), (12, y + 5)]
            d.add(poly(shard, _M(d), sw=2))
            crack = [(16, y - 1), (28, y + 1.5), (40, y - 1), (56, y)]
            d.add(f'<polyline points="{pts(crack)}" fill="none" stroke="{P["weapon_l"]}" stroke-width="1.8" stroke-linecap="round"/>')
            d.emit.append(f'<polyline points="{pts(crack)}" fill="none" stroke="{P["weapon_l"]}" stroke-width="1.6" stroke-linecap="round"/>')
            _hot(d, 59, y, 5, P['ember'], .7)
        d.add(rect(5, 13.5, 14, 5, P['weapon'], sw=1.3))
    else:
        # sayıcılar: iki sıra dört gözlü kutu fırlatıcı
        d.add(rect(2, 3, 16, 26, _M(d), sw=2.5))
        d.add(rect(6, 12, 8, 8, P['accent'], sw=1.4)); d.emit.append(rect(7, 13, 6, 6, P['accent'], sw=0))
        d.add(rect(18, 3, 44, 26, P['weapon'], sw=2.3))
        for r_ in range(2):
            for q in range(4):
                x, y = 21 + q * 10.2, 5.5 + r_ * 11.5
                d.add(rect(x, y, 8, 9.5, P['panel'], sw=1.3))
                d.add(rect(x + 2.6, y + 3.3, 2.8, 2.8, P['accent'] if (r_ + q) % 2 == 0 else P['weapon'], sw=0))
                if (r_ + q) % 2 == 0: d.emit.append(rect(x + 2.6, y + 3.3, 2.8, 2.8, P['accent'], sw=0))
    damage(d, 71, [(4, 4, 56, 24)], holes=0)
    return d

def _race_bridge(st):
    k = st.key
    if k not in ('mavi', 'korsan', 'orun', 'kul', 'orgu'): return None
    W, H = 2 * C, C; d = Doc(W, H)
    HL = d.cel(P['hull_l'], P['hull_ll'], P['hull_d']) if k == 'orgu' else _ML(d) if k == 'mavi' else _M(d)   # köprü kabuğu ırkın metalinde
    if k == 'mavi':
        # damla gövde, geniş kanopi, yanlarda kanatçık
        d.add(path('M3,16 C3,6 16,3 34,3 C50,3 62,9 62,16 C62,23 50,29 34,29 C16,29 3,26 3,16 Z', HL, sw=2.5))
        canopy = 'M24,7 C42,6 57,10 58,16 C57,22 42,26 24,25 C19,20 19,12 24,7 Z'
        d.add(path(canopy, _WN(d), sw=2.2))
        d.add(path('M28,10 C38,9 47,10 53,13', 'none', sw=2, stroke='#ffffff', extra='opacity="0.6" stroke-linecap="round"'))
        d.add(path('M33,7.5 C31,13 31,19 33,24.5', 'none', sw=1.3)); d.add(path('M45,8.5 C44,13 44,19 45,23.5', 'none', sw=1.3))
        d.add(_ell(11, 16, 5, 8, st.p1, 1.6))
        d.emit.append(path(canopy, '#bfeaff', sw=0, extra='opacity="0.28"')); d.emit.append(circ(11, 16, 2, P['accent'], sw=0))
    elif k == 'korsan':
        # zırhlı kule: eğri levha, üç mazgal, önde mahmuz
        d.add(poly([(2, 5), (20, 2), (46, 4), (56, 9), (62, 16), (56, 23), (46, 28), (20, 30), (3, 27), (5, 16)], HL, sw=2.5))
        d.add(poly([(24, 6), (46, 7), (53, 16), (46, 25), (24, 26)], _MD(d), sw=2))
        for y in (9.5, 14.5, 19.5):
            d.add(rect(30, y, 15, 3, P['window'], sw=1.2)); d.emit.append(rect(30, y, 15, 3, P['window'], sw=0, extra='opacity="0.75"'))
        d.add(poly([(53, 12), (62, 16), (53, 20)], P['metal_d'], sw=1.6))
        d.add(rect(7, 9, 12, 14, st.p1, sw=1.6)); d.add(line(8, 10, 18, 22, INK, 1.8)); d.add(line(18, 10, 8, 22, INK, 1.8))
        rivets(d, [(22, 5), (22, 27), (48, 6.5), (48, 25.5)], r=1.2)
    elif k == 'orun':
        # kabuk + göz: bebeği yarık pencere
        d.add(path('M2,16 C4,5 22,2 40,4 C54,6 62,11 62,16 C62,21 54,26 40,28 C22,30 4,27 2,16 Z', HL, sw=2.5))
        for x in (10, 17, 24):
            d.add(path(f'M{x},{6 + (24 - x) * .12} C{x - 3},12 {x - 3},20 {x},{26 - (24 - x) * .12}', 'none', sw=1.3, stroke=P['hull_d']))
        eye = 'M28,16 C34,7 50,7 58,16 C50,25 34,25 28,16 Z'
        d.add(path(eye, _WN(d), sw=2.2))
        d.add(_ell(44, 16, 2.6, 7, INK, 0))
        d.add(path('M33,13 C38,9.5 46,9.5 51,12', 'none', sw=1.6, stroke='#ffffff', extra='opacity="0.6" stroke-linecap="round"'))
        d.emit.append(path(eye, P['window'], sw=0, extra='opacity="0.35"')); _hot(d, 12, 16, 4, P['accent'], .6)
    elif k == 'kul':
        # kama: koyu kaya, iki eğik kor yarığı
        d.add(poly([(2, 6), (22, 3), (50, 8), (62, 16), (50, 24), (22, 29), (2, 26), (7, 16)], HL, sw=2.5))
        d.add(poly([(22, 3), (50, 8), (62, 16), (30, 16)], P['hull_ll'], sw=1.2, extra='opacity="0.35"'))
        for sgn in (-1, 1):
            slit = [(30, 16 + sgn * 9.5), (52, 16 + sgn * 4.5), (54, 16 + sgn * 2), (30, 16 + sgn * 5.5)]
            d.add(poly(slit, P['window'], sw=1.6)); d.emit.append(poly(slit, P['window'], sw=0, extra='opacity="0.85"'))
        crack = [(9, 12), (14, 17), (19, 14), (24, 19)]
        d.add(f'<polyline points="{pts(crack)}" fill="none" stroke="{P["window"]}" stroke-width="1.6" stroke-linecap="round"/>')
        d.emit.append(f'<polyline points="{pts(crack)}" fill="none" stroke="{P["window"]}" stroke-width="1.4" stroke-linecap="round"/>')
        _hot(d, 44, 16, 6, P['window'], .45)
    else:
        # sayıcılar: beyaz blok, siyah kuşak, kırmızı vizör çizgisi
        d.add(rect(2, 3, 60, 26, HL, sw=2.5))
        d.add(rect(26, 3, 28, 26, P['panel'], sw=1.8))
        d.add(rect(44, 6, 5, 20, P['window'], sw=1.2)); d.emit.append(rect(44, 6, 5, 20, P['window'], sw=0)); _hot(d, 46.5, 16, 8, P['window'], .5)
        for i in range(3):
            d.add(rect(30 + i * 4.3, 7 + (i % 2) * 9, 3.6, 9, P['hull'], sw=0))
        for (x, y) in ((6, 7), (15, 7), (6, 17), (15, 17)):
            d.add(rect(x, y, 7, 8, P['panel'] if (x + y) % 2 else P['hull_d'], sw=1.2))
    damage(d, 41, [(20, 4, 40, 24)], holes=0)
    return d

def _race_cargo(st):
    k = st.key
    if k not in ('mavi', 'korsan', 'orun', 'kul', 'orgu'): return None
    W = H = 2 * C; d = Doc(W, H)
    if k == 'mavi':
        # iki yatay kapsül tank, kuşaklı
        d.add(rect(2, 2, 60, 60, P['metal_d'], rx=12, sw=2.5))
        for y in (6, 34):
            d.add(rect(6, y, 52, 24, _CG(d), rx=12, sw=2.2))
            for x in (20, 32, 44):
                d.add(rect(x - 1.5, y, 3, 24, P['cargo_d'], sw=0))
            d.add(line(13, y + 5, 51, y + 5, '#ffffff', 2, .45))
            d.add(rect(26, y + 9, 12, 6, st.p1, rx=3, sw=1.3))
    elif k == 'korsan':
        # ağ altında gelişigüzel sandık yığını
        d.add(poly([(3, 5), (60, 2), (62, 58), (5, 62)], P['metal_d'], sw=2.5))
        for (x, y, w, h, c_) in ((6, 7, 26, 20, 'cargo'), (34, 6, 24, 15, 'cargo_l'), (36, 23, 22, 18, 'cargo'), (7, 29, 17, 28, 'cargo_l'), (26, 43, 32, 15, 'cargo'), (26, 29, 9, 12, 'cargo_d')):
            d.add(rect(x, y, w, h, P[c_], sw=1.8)); d.add(line(x + 2, y + h / 2, x + w - 2, y + h / 2, P['cargo_d'], 1.6))
        d.add(rect(40, 27, 12, 8, st.p1, sw=1.2)); d.add(line(41, 28, 51, 34, INK, 1.4)); d.add(line(51, 28, 41, 34, INK, 1.4))
        for i in range(-3, 5):
            d.add(line(4 + i * 14, 4, 4 + i * 14 + 56, 60, P['accent'], 1.1, .55)); d.add(line(60 - i * 14, 4, 60 - i * 14 - 56, 60, P['accent'], 1.1, .55))
        rivets(d, [(6, 8), (58, 6), (59, 56), (8, 58)], r=1.4)
    elif k == 'orun':
        # zar içinde dört kese
        d.add(path('M32,2 C52,2 62,12 62,32 C62,52 52,62 32,62 C12,62 2,52 2,32 C2,12 12,2 32,2 Z', P['metal_d'], sw=2.5))
        for (x, y, r_) in ((20, 20, 13), (45, 19, 11), (19, 45, 11), (43, 43, 14)):
            d.add(circ(x, y, r_, _CG(d), sw=2))
            d.add(circ(x - r_ * .3, y - r_ * .3, r_ * .3, '#ffffff', sw=0, extra='opacity="0.35"'))
            d.add(path(f'M{x - r_ * .7},{y + r_ * .2} C{x - r_ * .2},{y + r_ * .7} {x + r_ * .4},{y + r_ * .6} {x + r_ * .7},{y + r_ * .1}', 'none', sw=1.2, stroke=P['cargo_d']))
            d.emit.append(circ(x, y, 2, P['accent'], sw=0, extra='opacity="0.8"'))
        d.add(circ(32, 32, 4, st.p1, sw=1.4))
    elif k == 'kul':
        # üç altıgen taş göz, derzleri ışır
        d.add(poly([(2, 10), (22, 2), (54, 4), (62, 24), (58, 54), (34, 62), (8, 56)], _MD(d), sw=2.5))
        for (x, y, r_) in ((21, 21, 15), (45, 30, 13), (25, 46, 12)):
            hx = [(x + math.cos(math.radians(a)) * r_, y + math.sin(math.radians(a)) * r_) for a in range(0, 360, 60)]
            d.add(poly(hx, _CG(d), sw=2)); 
            hx2 = [(x + math.cos(math.radians(a)) * r_ * .5, y + math.sin(math.radians(a)) * r_ * .5) for a in range(0, 360, 60)]
            d.add(poly(hx2, P['cargo_d'], sw=1.3))
            d.add(line(hx[0][0], hx[0][1], hx2[0][0], hx2[0][1], P['accent'], 1.4)); d.add(line(hx[3][0], hx[3][1], hx2[3][0], hx2[3][1], P['accent'], 1.4))
            d.emit.append(line(hx[0][0], hx[0][1], hx2[0][0], hx2[0][1], P['accent'], 1.3, .9)); d.emit.append(line(hx[3][0], hx[3][1], hx2[3][0], hx2[3][1], P['accent'], 1.3, .9))
    else:
        # sayıcılar: üçe üç küp ızgarası
        d.add(rect(2, 2, 60, 60, P['metal_d'], sw=2.5))
        for r_ in range(3):
            for q in range(3):
                x, y = 6 + q * 18, 6 + r_ * 18
                d.add(rect(x, y, 16, 16, _CG(d) if (r_ + q) % 2 else P['hull_l'], sw=1.8))
                d.add(rect(x + 5, y + 5, 6, 6, P['panel'] if (r_ + q) % 2 == 0 else P['cargo_l'], sw=1))
        d.add(rect(29, 29, 6, 6, P['accent'], sw=0)); d.emit.append(rect(29, 29, 6, 6, P['accent'], sw=0))
    damage(d, 91, [(6, 6, 52, 52)], holes=1)
    return d

def _race_lance(st):
    k = st.key
    if k == 'orun': return None
    W, H = 2 * C, C; d = Doc(W, H)
    if k == 'mavi':
        # çatal: birbirine yaklaşan iki uzun diş, arada ışık yayı; küre gövde
        for sgn in (-1, 1):
            d.add(poly([(18, 16 + sgn * 11), (46, 16 + sgn * 6), (62, 16 + sgn * 2.2), (46, 16 + sgn * 2.6), (18, 16 + sgn * 5)], _ML(d), sw=1.9))
        d.add(line(24, 16, 58, 16, P['weapon_l'], 2)); d.emit.append(line(24, 16, 58, 16, P['weapon_l'], 2.6, .9))
        for x in (34, 46):
            d.add(_ell(x, 16, 2, 8.5 - (x - 34) * .22, 'none', 0, 0, f'stroke="{P["weapon"]}" stroke-width="1.8"'))
        d.add(circ(13, 16, 11.5, _M(d), sw=2.5)); d.add(circ(13, 16, 6, _WP(d), sw=1.7)); gloss(d, 6, 8, 9, 5, .5)
        _hot(d, 60, 16, 7, P['weapon_l'], .8); _hot(d, 13, 16, 5, P['weapon_l'], .5)
    elif k == 'korsan':
        # zıpkın: çengelli uç, makaralı zincir
        d.add(poly([(2, 6), (12, 2), (24, 6), (26, 16), (24, 27), (12, 30), (3, 25)], _M(d), sw=2.5))
        d.add(circ(13, 16, 8, _MD(d), sw=1.8)); d.add(circ(13, 16, 3, P['weapon'], sw=1.4))
        for a in range(0, 360, 60):
            d.add(line(13 + math.cos(math.radians(a)) * 4, 16 + math.sin(math.radians(a)) * 4, 13 + math.cos(math.radians(a)) * 7.5, 16 + math.sin(math.radians(a)) * 7.5, INK, 1.3))
        d.add(rect(22, 13, 28, 6, _ML(d), sw=2))
        for x in (28, 36):
            d.add(rect(x, 11.5, 3, 9, P['weapon'], sw=1.2))
        d.add(poly([(46, 12), (62, 16), (46, 20), (50, 16)], _ML(d), sw=1.9))
        d.add(poly([(48, 12.5), (41, 6), (45, 13)], P['metal_d'], sw=1.4)); d.add(poly([(48, 19.5), (41, 26), (45, 19)], P['metal_d'], sw=1.4))
        _hot(d, 60, 16, 5, P['ember'], .6)
    elif k == 'kul':
        # obsidyen bıçak: geniş dipten sivrilen kıymık, boydan boya kor çatlağı
        d.add(poly([(2, 7), (16, 3), (24, 8), (24, 24), (16, 29), (2, 25), (6, 16)], _MD(d), sw=2.5))
        blade = [(16, 6), (40, 9), (62, 16), (40, 23), (16, 26), (21, 16)]
        d.add(poly(blade, _M(d), sw=2.2))
        d.add(poly([(16, 6), (40, 9), (62, 16), (21, 16)], P['metal_l'], sw=0, extra='opacity="0.5"'))
        crack = [(22, 16), (31, 13.5), (40, 17.5), (49, 15), (60, 16)]
        d.add(f'<polyline points="{pts(crack)}" fill="none" stroke="{P["weapon_l"]}" stroke-width="2" stroke-linecap="round"/>')
        d.emit.append(f'<polyline points="{pts(crack)}" fill="none" stroke="{P["weapon_l"]}" stroke-width="1.8" stroke-linecap="round"/>')
        _hot(d, 60, 16, 7, P['weapon_l'], .8); _hot(d, 11, 16, 5, P['ember'], .6)
    elif k == 'orgu':
        # basamaklı: küçülen dört kare bir hat üstünde, kırmızı uç
        d.add(rect(20, 14, 40, 4, P['panel'], sw=1.4))
        for (x, s_) in ((3, 24), (27, 16), (43, 11), (54, 7)):
            d.add(rect(x, 16 - s_ / 2, s_ if x == 3 else s_ * .8, s_, _M(d) if x == 3 else P['weapon'], sw=2 if x == 3 else 1.6))
        d.add(rect(9, 10, 12, 12, P['weapon'], sw=1.5)); d.add(rect(13, 14, 4, 4, P['accent'], sw=0)); d.emit.append(rect(13, 14, 4, 4, P['accent'], sw=0))
        d.add(rect(59, 14, 3.5, 4, P['accent'], sw=0)); d.emit.append(rect(59, 14, 3.5, 4, P['accent'], sw=0)); _hot(d, 60, 16, 6, P['accent'], .7)
    else:
        # kehribar: sanayi mızrağı. Kondansatör kutusu, uzun sivrilen namlu, üç odak bileziği
        base = plate_d(2, 4, 24, 24, st, 7)
        d.add(path(base, _M(d), sw=2.5))
        d.add(rect(6, 9, 15, 14, _WP(d), rx=1, sw=1.7))
        for y in (12.5, 16, 19.5):
            d.add(line(8, y, 19, y, P['weapon_d'], 1.4))
        d.add(poly([(24, 10.5), (50, 12.5), (62, 16), (50, 19.5), (24, 21.5)], _ML(d), sw=2.1))
        for x, h in ((31, 15), (40, 12.5), (48, 10)):
            d.add(rect(x, 16 - h / 2, 3.4, h, _M(d), sw=1.5))
        d.add(line(26, 16, 58, 16, P['ember'], 1.4, .9)); d.emit.append(line(26, 16, 58, 16, P['ember'], 1.6, .8))
        d.add(rect(34.5, 11, 5, 2.4, st.p1, sw=0))
        rivets(d, [(5, 7), (5, 25)], r=1.2)
        _hot(d, 60, 16, 7, P['ember'], .8)
    damage(d, 67, [(4, 6, 28, 20)], holes=0)
    return d

def smooth_d(points):
    """Kapalı Catmull-Rom → kübik Bezier (Mavi yuvarlak şekil dili)."""
    n = len(points); out = [f'M{f(points[0][0])},{f(points[0][1])}']
    for i in range(n):
        p0, p1, p2, p3 = points[(i - 1) % n], points[i], points[(i + 1) % n], points[(i + 2) % n]
        c1 = (p1[0] + (p2[0] - p0[0]) / 6, p1[1] + (p2[1] - p0[1]) / 6)
        c2 = (p2[0] - (p3[0] - p1[0]) / 6, p2[1] - (p3[1] - p1[1]) / 6)
        out.append(f'C{f(c1[0])},{f(c1[1])} {f(c2[0])},{f(c2[1])} {f(p2[0])},{f(p2[1])}')
    return ' '.join(out) + ' Z'

def inset(points, cx, cy, k):
    return [(cx + (x - cx) * k, cy + (y - cy) * k) for x, y in points]

def reshape(outline, st, seed):
    """Irk silueti (kullanıcı 14.12: uzaylı gemileri şekil olarak da farklı olsun). Sınır kutusu aynı kalır (parça ızgarası
    değişmez), ama burun, kıç ve kenar ritmi ırka göre baştan kurulur:
    Orun = çatal burunlu, dalgalı kenarlı kabuk; Kül = iğne burun, üç parçaya kırılmış kıç, çentikli kıymık;
    Sayıcılar = yalnız dik açı, basamaklı burun ve mazgallı kenar; Korsan = yana kaymış mahmuz ve ısırık."""
    xs = [p[0] for p in outline]; ys = [p[1] for p in outline]
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    L = x1 - x0; cy = (y0 + y1) / 2; hh = (y1 - y0) / 2; c = C * 0.5
    rnd = random.Random(seed * 31 + 7)
    def mirror(top):   # üst yarı (kıçtan buruna) → kapalı çevre
        return top + [(x, 2 * cy - y) for x, y in reversed(top)]
    k = st.key
    if k == 'orun':
        lobes = max(2, round(L / (2.4 * C)))
        a, b = x0 + 1.1 * c, x1 - 2.6 * c
        top = [(x0 + 0.9 * c, cy - 0.12 * hh), (x0, cy - 0.5 * hh), (x0 + 0.5 * c, y0 + 0.45 * c)]
        for i in range(lobes):
            u0 = a + (b - a) * i / lobes; u1 = a + (b - a) * (i + 1) / lobes
            top += [((u0 + u1) / 2, y0), (u1, y0 + 0.55 * c)]
        top += [(x1 - 1.2 * c, y0 + 0.5 * hh), (x1, cy - 0.5 * hh), (x1 - 0.5 * c, cy - 0.26 * hh), (x1 - 1.9 * c, cy - 0.1 * hh)]
        return mirror(top)
    if k == 'kul':
        nt = x0 + L * rnd.uniform(0.3, 0.42); nb = x0 + L * rnd.uniform(0.55, 0.68)
        top = [(x0 + 0.5 * c, cy - 0.1 * hh), (x0 + 2.0 * c, cy - 0.3 * hh), (x0, y0 + 0.5 * hh), (x0 + 1.6 * c, y0 + 0.3 * hh), (x0 + 0.5 * c, y0),
               (nt - 0.8 * c, y0), (nt, y0 + 0.75 * c), (nt + 0.5 * c, y0),
               (x1 - 3.4 * c, y0), (x1 - 2.6 * c, y0 + 0.5 * hh), (x1, cy)]
        bot = [(x0 + 0.5 * c, cy - 0.1 * hh), (x0 + 2.0 * c, cy - 0.3 * hh), (x0 + 0.4 * c, y0 + 0.45 * hh), (x0 + 1.8 * c, y0 + 0.25 * hh), (x0 + 1.0 * c, y0),
               (nb - 0.5 * c, y0), (nb, y0 + 0.75 * c), (nb + 0.8 * c, y0),
               (x1 - 4.4 * c, y0), (x1 - 3.0 * c, y0 + 0.62 * hh)]
        return top + [(x, 2 * cy - y) for x, y in reversed(bot)]
    if k == 'orgu':
        s = 0.8 * c
        top = [(x0, cy - 0.3 * hh), (x0, y0 + 0.5 * c), (x0 + 1.2 * c, y0 + 0.5 * c), (x0 + 1.2 * c, y0)]
        n = max(1, int((L - 7 * c) / (3 * C)))
        for i in range(n):   # mazgal: dikdörtgen çentikler
            u = x0 + 2.6 * c + (L - 7.5 * c) * (i + 0.5) / n
            top += [(u - 0.5 * c, y0), (u - 0.5 * c, y0 + 0.4 * c), (u + 0.5 * c, y0 + 0.4 * c), (u + 0.5 * c, y0)]
        for j in range(3):   # basamaklı burun
            top += [(x1 - (3 - j) * s, y0 + j * 0.27 * hh), (x1 - (3 - j) * s, y0 + (j + 1) * 0.27 * hh)]
        top += [(x1, y0 + 0.81 * hh)]
        out = mirror(top)
        # kıç ortasında dikdörtgen yarık
        return [(x0 + 1.0 * c, cy - 0.3 * hh)] + out + [(x0 + 1.0 * c, cy + 0.3 * hh)]
    if k == 'korsan':
        out = []
        for (x, y) in outline:
            if x >= x1 - 1: out += [(x - 1.6 * c, cy - 0.62 * hh), (x, cy - 0.34 * hh), (x - 1.3 * c, cy - 0.12 * hh), (x - 0.6 * c, cy + 0.3 * hh)]   # yana kaymış mahmuz
            else: out.append((x, y))
        # alt kenarda ısırık (patlamış bölme)
        bx = x0 + L * rnd.uniform(0.45, 0.6)
        res = []
        n = len(out)
        for i, (x, y) in enumerate(out):
            res.append((x, y))
            nx_, ny_ = out[(i + 1) % n]
            if y > cy + hh * 0.9 and ny_ > cy + hh * 0.9 and min(x, nx_) < bx < max(x, nx_):
                res += [(bx + 1.2 * c, y1), (bx + 0.7 * c, y1 - 0.8 * c), (bx, y1 - 0.45 * c), (bx - 0.6 * c, y1 - 0.9 * c), (bx - 1.1 * c, y1)]
        return res
    return outline

def generic_hull(st, W, H, outline, seed, band_x, engines, panel_xs, lights):
    """Ortak gövde çizimi: dış kabuk, boya kuşağı, iç güverte, panel çizgileri, motor yuvaları, ışıklar, hasar."""
    d = Doc(W, H); cy = H / 2; cx = W / 2
    base_outline = outline
    outline = reshape(outline, st, seed)
    if getattr(st, 'jag', False): outline = jagged(outline, cx, cy, seed)
    sharp = st.key in ('kul', 'orgu')
    outer = smooth_d(outline) if st.rounded and not sharp else 'M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in outline) + ' Z'
    inner_pts = inset(outline, cx, cy, 0.82)
    inner = smooth_d(inner_pts) if st.rounded and not sharp else 'M' + ' L'.join(f'{f(x)},{f(y)}' for x, y in inner_pts) + ' Z'
    d.add(path(outer, d.cel(P['hull'], P['hull_l'], P['hull_d']), sw=3))
    oc = d.clip(f'<path d="{outer}"/>')
    g = [f'<g clip-path="url(#{oc})">']
    if st.rounded:
        g.append(path(f'M{band_x},-4 C{band_x-18},{H*.3} {band_x-18},{H*.7} {band_x},{H+4} L{W+8},{H+4} L{W+8},-4 Z', d.cel(st.p1, st.p1l, st.p1d), sw=2.2))
        g.append(path(f'M{band_x+6},-4 C{band_x-10},{H*.3} {band_x-10},{H*.7} {band_x+6},{H+4}', 'none', sw=2.4, stroke=st.p2))
    else:
        g.append(poly([(band_x, -4), (W + 8, -4), (W + 8, H + 4), (band_x, H + 4), (band_x + 18, cy)], d.cel(st.p1, st.p1l, st.p1d), sw=2.2))
        g.append(poly([(band_x, -4), (band_x + 10, -4), (band_x + 28, cy), (band_x + 10, H + 4), (band_x, H + 4), (band_x + 18, cy)], st.p2, sw=1.5))
    g.append('</g>')
    d.add(''.join(g))
    if not st.rounded:
        stripes(d, f'<path d="{outer}"/>', 0, 0, 22, H, st.p1, st.p2, step=7)
    d.add(path(inner, d.cel(P['hull_l'], P['hull_ll'], P['hull']), sw=2)); d.inner_path = inner; d.outer_path = outer; d.inner_pts = inner_pts
    ic = d.clip(f'<path d="{inner}"/>')
    pl = [f'<g clip-path="url(#{ic})" opacity="0.65">']
    for x in panel_xs:
        pl.append(line(x, 0, x, H, P['panel'], 1.4))
    pl.append(line(0, cy - H * 0.2, W, cy - H * 0.2, P['panel'], 1.2))
    pl.append(line(0, cy + H * 0.2, W, cy + H * 0.2, P['panel'], 1.2))
    pl.append('</g>')
    d.add(''.join(pl))
    dress(d, st, seed)
    for (ey, eh) in engines:
        d.add(rect(5, ey, 18, eh, P['metal_d'], rx=6 if st.rounded else 2, sw=2))
        for i in range(int(eh // 12)):
            d.add(line(8, ey + 8 + i * 12, 20, ey + 8 + i * 12, INK, 2, .8))
    rnd = random.Random(seed)
    rv = [(x, rnd.choice([H * 0.18, H * 0.82])) for x in panel_xs]
    rivets(d, rv)
    for (x, y, c) in lights:
        d.add(circ(x, y, 3, INK, sw=0))
        d.emit.append(circ(x, y, 3, c, sw=0)); d.emit.append(circ(x, y, 7, d.glow(c, .7), sw=0))
    if getattr(st, 'crystal', False):
        crystal_spines(d, base_outline, cx, cy, seed, st.crystal)
    damage(d, seed, [(W * .2, H * .2, W * .25, H * .3), (W * .55, H * .5, W * .25, H * .3)])
    return d

def crystal_spines(d, outline, cx, cy, seed, cc=('#6a4a9a', '#9a7ad0', '#4a3270', '#b89aff', '#7fe0c8', '#d8fff4', '#3fae98')):
    """Orun: dış kabuk köşelerinden içe doğru büyüyen ışıyan kristal dikenler (gövde sınırı içinde kalır)."""
    rnd = random.Random(seed * 7)
    for i, (x, y) in enumerate(outline):
        k = 0.24 + rnd.random() * 0.12
        tx, ty = x + (cx - x) * k, y + (cy - y) * k
        nx, ny = -(ty - y), (tx - x)
        ln = math.hypot(nx, ny) or 1; nx, ny = nx / ln * 8, ny / ln * 8
        bx, by = x + (cx - x) * 0.04, y + (cy - y) * 0.04
        pts = [(bx + nx, by + ny), (tx, ty), (bx - nx, by - ny)]
        d.add(poly(pts, d.cel(cc[0], cc[1], cc[2]), sw=1.6))
        d.emit.append(poly(pts, d.glow(cc[3], .55), sw=0))
    # gövde ortasında çekirdek kristal
    d.add(poly([(cx - 14, cy), (cx, cy - 9), (cx + 14, cy), (cx, cy + 9)], d.cel(cc[4], cc[5], cc[6]), sw=1.8))
    d.emit.append(circ(cx, cy, 10, d.glow(cc[4], .7), sw=0))

def hull_corvette(st):
    W, H = 8 * C, 5 * C; cy = H / 2
    outline = [(10, 40), (40, 8), (150, 6), (200, 34), (252, cy), (200, 126), (150, 154), (40, 152), (10, 120)]
    return generic_hull(st, W, H, outline, 61, 168, [(cy - 46, 40), (cy + 6, 40)], [56, 88, 120, 152], [(146, 14, '#ff5a4a'), (146, 146, '#6aff8a'), (236, cy, '#ffd27a')])

def hull_freighter(st):
    W, H = 11 * C, 6 * C; cy = H / 2
    outline = [(8, 20), (30, 6), (318, 6), (344, 22), (348, cy), (344, 170), (318, 186), (30, 186), (8, 172)]
    return generic_hull(st, W, H, outline, 73, 290, [(24, 56), (cy + 12, 56)], [70, 110, 150, 190, 230, 270], [(300, 12, '#ff5a4a'), (300, 180, '#6aff8a'), (20, 12, '#ffd27a'), (20, 180, '#ffd27a')])

def hull_frigate(st):
    """Ağır savaş fırkateyni: sivri burun, kalın omuz zırhı, iki büyük motor yuvası."""
    W, H = 10 * C, 6 * C; cy = H / 2
    outline = [(8, 50), (36, 30), (64, 6), (250, 6), (290, 34), (316, cy), (290, 158), (250, 186), (64, 186), (36, 162), (8, 142)]
    d = generic_hull(st, W, H, outline, 83, 214, [(cy - 58, 50), (cy + 8, 50)], [60, 100, 140, 180, 220], [(250, 14, '#ff5a4a'), (250, 178, '#6aff8a'), (300, cy, '#ffd27a'), (70, 14, '#ffd27a'), (70, 178, '#ffd27a')])
    # omuz zırhı şeritleri
    for y0 in (12, H - 24):
        d.add(rect(96, y0, 120, 12, d.cel(P['metal'], P['metal_l'], P['metal_d']), rx=6 if st.rounded else 1, sw=2))
    return d

def hull_miner(st):
    """Derin madenci: geniş kutu gövde, önde iki kazı çatalı, yan cevher kasaları."""
    W, H = 9 * C, 7 * C; cy = H / 2
    outline = [(6, 36), (30, 8), (230, 8), (282, 22), (282, 74), (252, 86), (252, 138), (282, 150), (282, 202), (230, 216), (30, 216), (6, 188)]
    d = generic_hull(st, W, H, outline, 97, 196, [(24, 60), (cy + 18, 60)], [64, 104, 144, 184], [(236, 16, '#ff5a4a'), (236, 208, '#6aff8a'), (262, cy, '#c98cff')])
    for y0 in (40, H - 72):
        d.add(rect(120, y0, 56, 32, d.cel(P['cargo'], P['cargo_l'], P['cargo_d']), rx=8 if st.rounded else 2, sw=2))
        d.add(line(120, y0 + 16, 176, y0 + 16, P['cargo_d'], 1.6))
    return d

def hull_tower(st):
    """Savunma kulesi (görev 63): sekizgen platform, dört destek kolu, ortada taret yatağı ve anten."""
    W = H = 5 * C; c = W / 2
    k = 14
    outline = [(k, 6), (W - k, 6), (W - 6, k), (W - 6, H - k), (W - k, H - 6), (k, H - 6), (6, H - k), (6, k)]
    d = generic_hull(st, W, H, outline, 131, 104, [], [48, 80, 112], [(c, 12, '#ffd27a'), (c, H - 12, '#ffd27a'), (12, c, '#6aff8a'), (W - 12, c, '#ff5a4a')])
    # dört destek kolu (çapraz)
    for (x0, y0, x1, y1) in [(26, 26, 58, 58), (W - 26, 26, W - 58, 58), (26, H - 26, 58, H - 58), (W - 26, H - 26, W - 58, H - 58)]:
        d.add(line(x0, y0, x1, y1, INK, 9)); d.add(line(x0, y0, x1, y1, P['metal'], 5))
        d.add(circ(x0, y0, 6, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2))
    # taret yatağı: iki halka + boyalı taç
    d.add(circ(c, c, 30, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.6))
    d.add(circ(c, c, 22, d.cel(st.p1, st.p1l, st.p1d), sw=2.2))
    for i in range(8):
        a = i * math.tau / 8
        d.add(circ(c + math.cos(a) * 26, c + math.sin(a) * 26, 1.8, P['metal_ll'], sw=0.8))
    d.add(circ(c, c, 9, st.p2, sw=2))
    d.emit.append(circ(c, c, 4, '#ffe7a8', sw=0)); d.emit.append(circ(c, c, 12, d.glow('#ffcf6a', .6), sw=0))
    return d

def hull_destroyer(st):
    """Muhrip (görev 75): uzun ok gövde, önde mızrak burun, iki yanda kanatçık, sırtta füze yuvaları."""
    W, H = 12 * C, 5 * C; cy = H / 2
    outline = [(8, 46), (44, 20), (70, 4), (300, 4), (340, 24), (382, cy), (340, 136), (300, 156), (70, 156), (44, 140), (8, 114)]
    d = generic_hull(st, W, H, outline, 149, 236, [(cy - 46, 38), (cy + 8, 38)], [70, 110, 150, 190, 230, 270], [(300, 12, '#ff5a4a'), (300, 148, '#6aff8a'), (368, cy, '#ffd27a'), (80, 12, '#ffd27a'), (80, 148, '#ffd27a')])
    # sırt omurgası + kanatçıklar
    d.add(rect(110, cy - 5, 200, 10, d.cel(P['metal'], P['metal_l'], P['metal_d']), rx=5 if st.rounded else 1, sw=2))
    for y0, y1 in ((4, -10), (H - 4, H + 10)):
        d.add(poly([(150, y0), (190, y1 if y1 > 0 else 0), (230, y0)], d.cel(st.p1, st.p1l, st.p1d), sw=2))
    return d


# ---------------------------------------------------------------- gemi ölçeği (13.12: çok küçükten devasaya)
def hull_interceptor(st):
    """Avcı (S, 5×3): sivri ok, tek pilot."""
    W, H = 5 * C, 3 * C; cy = H / 2
    outline = [(6, 34), (30, 6), (112, 10), (156, cy), (112, 86), (30, 90), (6, 62)]
    return generic_hull(st, W, H, outline, 211, 92, [(cy - 14, 28)], [50, 80], [(140, cy, '#ffd27a'), (40, 12, '#ff5a4a'), (40, 84, '#6aff8a')])

def hull_cruiser(st):
    """Ağır kruvazör (XL, 20×8): uzun zırhlı gövde, sırtta taret yatakları."""
    W, H = 20 * C, 8 * C; cy = H / 2
    outline = [(4, 72), (64, 32), (128, 4), (576, 4), (608, 32), (636, 100), (636, 156), (608, 224), (576, 252), (128, 252), (64, 224), (4, 184)]
    d = generic_hull(st, W, H, outline, 223, 470, [(cy - 58, 50), (cy + 8, 50)], list(range(100, 560, 46)),
                     [(600, 40, '#ff5a4a'), (600, 216, '#6aff8a'), (620, cy, '#ffd27a'), (140, 14, '#ffd27a'), (140, 242, '#ffd27a')])
    d.add(rect(150, cy - 8, 380, 16, d.cel(P['metal'], P['metal_l'], P['metal_d']), rx=8 if st.rounded else 2, sw=2.2))
    for x in (210, 330, 450):
        d.add(circ(x, cy, 22, 'none', sw=2, stroke=P['panel']))
    return d

def hull_carrier(st):
    """Filo taşıyıcısı (XL, 22×9): geniş uçuş güvertesi, iniş şeritleri."""
    W, H = 22 * C, 9 * C; cy = H / 2
    outline = [(4, 40), (36, 4), (668, 4), (700, 40), (700, 248), (668, 284), (36, 284), (4, 248)]
    d = generic_hull(st, W, H, outline, 227, 560, [(cy - 70, 56), (cy + 14, 56)], list(range(90, 640, 50)),
                     [(690, 30, '#ff5a4a'), (690, 258, '#6aff8a'), (100, 12, '#ffd27a'), (100, 276, '#ffd27a')])
    for y in (60, H - 60):
        d.add(line(120, y, 640, y, '#e8d8a0', 3, .5))
        for x in range(140, 640, 40):
            d.add(line(x, y - 8, x + 16, y - 8, '#e8d8a0', 2, .4))
    return d

def hull_battleship(st):
    """Zırhlı (XXL, 30×12): devasa amiral gemisi, kat kat zırh kuşakları, köprü kulesi."""
    W, H = 30 * C, 12 * C; cy = H / 2
    outline = [(4, 100), (70, 68), (132, 36), (196, 4), (680, 4), (800, 36), (900, 68), (956, 150), (956, 234), (900, 316), (800, 348), (680, 380),
               (196, 380), (132, 348), (70, 316), (4, 284)]
    d = generic_hull(st, W, H, outline, 239, 720, [(cy - 90, 56), (cy - 28, 56), (cy + 34, 56)], list(range(120, 900, 52)),
                     [(930, 160, '#ff5a4a'), (930, 224, '#6aff8a'), (950, cy, '#ffd27a'), (210, 14, '#ffd27a'), (210, 370, '#ffd27a'), (660, 14, '#ffd27a'), (660, 370, '#ffd27a')])
    for y in (cy - 70, cy + 70):
        d.add(rect(180, y - 6, 620, 12, d.cel(P['metal'], P['metal_l'], P['metal_d']), rx=6 if st.rounded else 1, sw=2))
    d.add(rect(150, cy - 12, 700, 24, d.cel(st.p1, st.p1l, st.p1d), rx=12 if st.rounded else 2, sw=2.4))
    return d

def hull_dreadnought(st):
    """Dretnot (XXL+, 40×14, görev 520): katmanlı zırh kuşakları, iki köprü kulesi, uzun omurga."""
    W, H = 40 * C, 14 * C; cy = H / 2
    outline = [(4, 130), (60, 100), (120, 60), (200, 4), (900, 4), (1040, 40), (1160, 92), (1276, 190), (1276, 258), (1160, 356), (1040, 408), (900, 444),
               (200, 444), (120, 388), (60, 348), (4, 318)]
    d = generic_hull(st, W, H, outline, 251, 980, [(cy - 110, 60), (cy - 40, 60), (cy + 20, 60), (cy + 80, 60)], list(range(140, 1180, 56)),
                     [(1250, 200, '#ff5a4a'), (1250, 248, '#6aff8a'), (1270, cy, '#ffd27a'), (220, 14, '#ffd27a'), (220, 434, '#ffd27a'), (880, 14, '#ffd27a'), (880, 434, '#ffd27a')])
    for y in (cy - 120, cy - 60, cy + 60, cy + 120):
        d.add(rect(200, y - 6, 860, 12, d.cel(P['metal'], P['metal_l'], P['metal_d']), rx=6 if st.rounded else 1, sw=2))
    d.add(rect(170, cy - 14, 960, 28, d.cel(st.p1, st.p1l, st.p1d), rx=14 if st.rounded else 2, sw=2.6))
    for x in (420, 760):
        d.add(rect(x, cy - 34, 70, 68, d.cel(P['metal'], P['metal_l'], P['metal_d']), rx=10 if st.rounded else 2, sw=2.4))
        d.add(circ(x + 35, cy, 12, st.p2, sw=2))
        d.emit.append(circ(x + 35, cy, 5, '#ffe7a8', sw=0)); d.emit.append(circ(x + 35, cy, 16, d.glow('#ffcf6a', .6), sw=0))
    return d

HULLS = {'hull_dreadnought': hull_dreadnought, 'hull_scout': hull_scout, 'hull_hauler': hull_hauler, 'hull_corvette': hull_corvette, 'hull_freighter': hull_freighter,
         'hull_frigate': hull_frigate, 'hull_miner': hull_miner, 'hull_tower': hull_tower, 'hull_destroyer': hull_destroyer,
         'hull_interceptor': hull_interceptor, 'hull_cruiser': hull_cruiser, 'hull_carrier': hull_carrier, 'hull_battleship': hull_battleship}

# ================================================================ İSTASYONLAR (256 px, yukarıdan)
def station_base(d, st, R=128):
    c = R
    return c

def ring_segments(d, c, r, w, n, fill, gap=0.18, sw=2.2):
    for i in range(n):
        a0 = i * math.tau / n + gap / 2; a1 = (i + 1) * math.tau / n - gap / 2
        ro, ri = r + w / 2, r - w / 2
        p = (f'M{f(c+math.cos(a0)*ro)},{f(c+math.sin(a0)*ro)} A{f(ro)},{f(ro)} 0 0 1 {f(c+math.cos(a1)*ro)},{f(c+math.sin(a1)*ro)} '
             f'L{f(c+math.cos(a1)*ri)},{f(c+math.sin(a1)*ri)} A{f(ri)},{f(ri)} 0 0 0 {f(c+math.cos(a0)*ri)},{f(c+math.sin(a0)*ri)} Z')
        d.add(path(p, fill, sw=sw))

def arm(d, c, a, r0, r1, w, fill):
    ca, sa = math.cos(a), math.sin(a)
    q = [(c + ca * r0 - sa * w, c + sa * r0 + ca * w), (c + ca * r1 - sa * w, c + sa * r1 + ca * w),
         (c + ca * r1 + sa * w, c + sa * r1 - ca * w), (c + ca * r0 + sa * w, c + sa * r0 - ca * w)]
    d.add(poly(q, fill, sw=2))

def window_dots(d, c, r, n, col='#ffd27a', off=0.0):
    for i in range(n):
        a = off + i * math.tau / n
        x, y = c + math.cos(a) * r, c + math.sin(a) * r
        d.add(circ(x, y, 2.2, '#2a2420', sw=0))
        d.emit.append(circ(x, y, 2, col, sw=0))

def station(kind):
    S = 256; d = Doc(S, S); c = S / 2
    st = KEHRIBAR
    hullf = d.cel(P['hull'], P['hull_l'], P['hull_d'])
    metf = d.cel(P['metal'], P['metal_l'], P['metal_d'])
    if kind == 'trade':
        # büyük ticaret halkası, 6 rıhtım kolu, konteyner kümeleri
        for i in range(6):
            arm(d, c, i * math.tau / 6, 40, 118, 7, metf)
            a = i * math.tau / 6; x, y = c + math.cos(a) * 112, c + math.sin(a) * 112
            d.add(circ(x, y, 9, d.cel(st.p1, st.p1l, st.p1d), sw=2))
            d.emit.append(circ(x, y, 3, '#9fffb0', sw=0)); d.emit.append(circ(x, y, 9, d.glow('#6aff8a', .6), sw=0))
        ring_segments(d, c, 82, 20, 12, hullf)
        for i in range(12):
            a = (i + .5) * math.tau / 12
            x, y = c + math.cos(a) * 82, c + math.sin(a) * 82
            d.add(rect(x - 5, y - 5, 10, 10, d.cel(P['cargo'], P['cargo_l'], P['cargo_d']), sw=1.5, extra=f'transform="rotate({f(math.degrees(a))} {f(x)} {f(y)})"'))
        d.add(circ(c, c, 44, hullf, sw=3))
        d.add(circ(c, c, 30, d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=2.4))
        d.add(circ(c, c, 14, P['accent'], sw=2))
        window_dots(d, c, 37, 16)
        d.emit.append(circ(c, c, 12, d.glow('#ffe08a', .7), sw=0))
    elif kind == 'mining':
        # kaba kafes gövde, iki sondaj kolu, cevher siloları
        body = [(c - 60, c - 30), (c - 30, c - 60), (c + 30, c - 60), (c + 60, c - 30), (c + 60, c + 30), (c + 30, c + 60), (c - 30, c + 60), (c - 60, c + 30)]
        d.add(poly(body, hullf, sw=3))
        for k in (-1, 1):
            d.add(rect(c - 8 + k * 0, c + k * 64 - 8 if k > 0 else c - 120, 16, 56, metf, sw=2))
            ty = c + 120 if k > 0 else c - 120
            d.add(poly([(c - 14, ty - k * 4), (c + 14, ty - k * 4), (c, ty + k * 10)], P['metal_d'], sw=2))
        stripes(d, f'<polygon points="{pts(body)}"/>', c - 60, c - 8, 120, 16, st.p1, st.p2, step=7)
        d.add(poly(body, 'none', sw=3))
        for (x, y) in [(c - 30, c - 30), (c + 30, c - 30), (c - 30, c + 30), (c + 30, c + 30)]:
            d.add(circ(x, y, 17, d.cel(P['cargo'], P['cargo_l'], P['cargo_d']), sw=2.2))
            d.add(circ(x, y, 8, P['cargo_d'], sw=1.5))
        for i in range(3):
            arm(d, c, math.pi * (i - 1) * 0.25, 60, 104, 5, metf)
            a = math.pi * (i - 1) * 0.25
            d.add(circ(c + math.cos(a) * 106, c + math.sin(a) * 106, 7, P['mining'], sw=2))
            d.emit.append(circ(c + math.cos(a) * 106, c + math.sin(a) * 106, 8, d.glow('#c98cff', .7), sw=0))
        d.add(circ(c, c, 12, P['metal_d'], sw=2)); d.emit.append(circ(c, c, 4, '#ffd27a', sw=0))
        window_dots(d, c, 50, 10, off=.3)
    elif kind == 'forge':
        # dökümhane: kalın gövde, iki baca, kızgın eriyik kanalı
        body = plate_d(c - 70, c - 54, 140, 108, st, 20)
        d.add(path(body, hullf, sw=3))
        d.add(path(plate_d(c - 52, c - 36, 104, 72, st, 12), P['metal_d'], sw=2.2))
        d.add(rect(c - 46, c - 8, 92, 16, '#3a1a10', rx=3, sw=2))
        d.emit.append(rect(c - 44, c - 6, 88, 12, '#ff8a2a', rx=3, sw=0))
        d.emit.append(f'<ellipse cx="{c}" cy="{c}" rx="60" ry="22" fill="{d.glow("#ff6a1a", .6)}"/>')
        for x in (c - 40, c + 40):
            for y in (c - 76, c + 76):
                d.add(circ(x, y, 16, metf, sw=2.4)); d.add(circ(x, y, 9, '#1a1412', sw=1.6))
                d.emit.append(circ(x, y, 7, '#ff9a3a', sw=0)); d.emit.append(circ(x, y, 16, d.glow('#ff7a2a', .6), sw=0))
        for x in range(int(c - 66), int(c + 70), 22):
            d.add(rect(x, c - 52, 10, 8, st.p1, sw=1.3)); d.add(rect(x, c + 44, 10, 8, st.p1, sw=1.3))
        arm(d, c, 0, 70, 116, 8, metf); arm(d, c, math.pi, 70, 116, 8, metf)
        for a in (0, math.pi):
            d.add(circ(c + math.cos(a) * 114, c, 9, d.cel(st.p1, st.p1l, st.p1d), sw=2))
            d.emit.append(circ(c + math.cos(a) * 114, c, 3, '#9fffb0', sw=0))
    elif kind == 'farm':
        # dönen tarım halkası: yeşil seralar
        for i in range(4):
            arm(d, c, i * math.tau / 4 + math.pi / 4, 30, 92, 6, metf)
        ring_segments(d, c, 96, 28, 8, hullf)
        for i in range(8):
            a0 = i * math.tau / 8 + .2; a1 = (i + 1) * math.tau / 8 - .2
            ro, ri = 104, 88
            p = (f'M{f(c+math.cos(a0)*ro)},{f(c+math.sin(a0)*ro)} A{ro},{ro} 0 0 1 {f(c+math.cos(a1)*ro)},{f(c+math.sin(a1)*ro)} '
                 f'L{f(c+math.cos(a1)*ri)},{f(c+math.sin(a1)*ri)} A{ri},{ri} 0 0 0 {f(c+math.cos(a0)*ri)},{f(c+math.sin(a0)*ri)} Z')
            d.add(path(p, d.cel('#6f9a3a', '#9cc65a', '#4f7228'), sw=1.6))
            d.emit.append(path(p, '#c8ff8a', sw=0, extra='opacity="0.25"'))
        d.add(circ(c, c, 34, hullf, sw=3))
        d.add(circ(c, c, 22, d.cel(P['window'], '#e2f6ff', P['window_d']), sw=2.2))
        gloss(d, c - 14, c - 16, 14, 10)
        d.emit.append(circ(c, c, 20, '#d8f6ff', sw=0, extra='opacity="0.35"'))
        window_dots(d, c, 28, 10, col='#e8ffd0')
    elif kind == 'alien':
        # Orun durağı: kabuk/deniz kabuğu spirali, organik kollar, camgöbeği ışık keseleri (insan yapısı değil)
        shell = '#7ab8a8'; shell_l = '#b8e6d8'; shell_d = '#3e7a6c'
        for i in range(7):
            a = i * math.tau / 7 + 0.3
            r0, r1 = 40, 96 + (i % 3) * 10
            x1, y1 = c + math.cos(a) * r1, c + math.sin(a) * r1
            cx1, cy1 = c + math.cos(a + 0.5) * (r0 + r1) * 0.55, c + math.sin(a + 0.5) * (r0 + r1) * 0.55
            d.add(path(f'M{f(c+math.cos(a)*r0)},{f(c+math.sin(a)*r0)} Q{f(cx1)},{f(cy1)} {f(x1)},{f(y1)}', 'none', sw=12, stroke=INK))
            d.add(path(f'M{f(c+math.cos(a)*r0)},{f(c+math.sin(a)*r0)} Q{f(cx1)},{f(cy1)} {f(x1)},{f(y1)}', 'none', sw=7, stroke=shell_d))
            d.add(circ(x1, y1, 11, d.cel('#5ac8b0', '#c8fff0', '#2e7a6a'), sw=2.2))
            d.emit.append(circ(x1, y1, 7, '#c8fff0', sw=0)); d.emit.append(circ(x1, y1, 16, d.glow('#5ac8b0', .7), sw=0))
        # spiral kabuk gövde
        pts_ = []
        for k in range(60):
            t = k / 59 * math.tau * 1.6
            r = 18 + 30 * k / 59
            pts_.append((c + math.cos(t) * r, c + math.sin(t) * r))
        d.add(circ(c, c, 50, d.cel(shell, shell_l, shell_d), sw=3))
        d.add(f'<polyline points="{pts(pts_)}" fill="none" stroke="{shell_d}" stroke-width="5" stroke-linecap="round"/>')
        d.add(f'<polyline points="{pts(pts_)}" fill="none" stroke="{INK}" stroke-width="1.6" stroke-linecap="round" opacity="0.7"/>')
        d.add(circ(c, c, 14, d.cel('#5ac8b0', '#e0fff8', '#2e7a6a'), sw=2.2))
        d.emit.append(circ(c, c, 12, '#d8fff4', sw=0)); d.emit.append(circ(c, c, 30, d.glow('#5ac8b0', .6), sw=0))
    elif kind == 'refinery':
        # rafineri: dört küresel gaz tankı, boru halkası, alev bacası
        ring_segments(d, c, 70, 10, 10, metf, gap=.1)
        for i in range(4):
            a = i * math.tau / 4 + math.pi / 4
            x, y = c + math.cos(a) * 66, c + math.sin(a) * 66
            arm(d, c, a, 20, 50, 6, metf)
            d.add(circ(x, y, 30, d.cel('#d8c49a', '#f4e6c4', '#9a8458'), sw=2.8))
            d.add(line(x - 26, y, x + 26, y, st.p1, 3))
            gloss(d, x - 10, y - 12, 10, 7)
        d.add(circ(c, c, 26, hullf, sw=3))
        d.add(rect(c - 6, c - 118, 12, 92, metf, sw=2))
        d.emit.append(f'<ellipse cx="{c}" cy="{c - 120}" rx="10" ry="16" fill="{d.glow("#ffb04a", .8)}"/>')
        d.emit.append(circ(c, c - 120, 5, '#fff0b0', sw=0))
        window_dots(d, c, 18, 6)
    elif kind == 'factory':
        # fabrika: dikdörtgen bloklar, taşıyıcı bant, çatı ışıkları
        blocks = [(c - 80, c - 60, 70, 50), (c + 10, c - 60, 70, 50), (c - 80, c + 10, 70, 50), (c + 10, c + 10, 70, 50)]
        for (x, y, w, h) in blocks:
            d.add(path(plate_d(x, y, w, h, st, 8), hullf, sw=2.6))
            for k in range(3):
                d.add(rect(x + 8 + k * 20, y + 8, 12, 8, d.cel(P['window'], '#e2f6ff', P['window_d']), sw=1.2))
                d.emit.append(rect(x + 9 + k * 20, y + 9, 10, 6, '#d8f6ff', sw=0, extra='opacity="0.5"'))
            d.add(rect(x + 6, y + h - 12, w - 12, 6, st.p1, sw=1.2))
        d.add(rect(c - 10, c - 110, 20, 220, metf, sw=2.2))
        for y in range(int(c - 104), int(c + 104), 12):
            d.add(rect(c - 7, y, 14, 7, P['cargo'], sw=1))
        d.add(rect(c - 110, c - 8, 220, 16, metf, sw=2.2))
        d.add(circ(c, c, 16, d.cel(st.p1, st.p1l, st.p1d), sw=2.4))
        d.emit.append(circ(c, c, 5, '#9fffb0', sw=0))
    else:  # frontier
        # küçük modüler karakol: çapraz modüller, anten, tek rıhtım
        d.add(rect(c - 72, c + 57, 144, 6, P['metal_d'], sw=1.8))
        mods = [(c - 22, c - 22, 44, 44), (c + 26, c - 14, 40, 28), (c - 66, c - 14, 40, 28), (c - 14, c - 66, 28, 40), (c - 14, c + 26, 28, 40)]
        for (x, y, w, h) in mods[1:]:
            d.add(path(plate_d(x, y, w, h, st, 8), hullf, sw=2.4))
            d.add(rect(x + 4, y + h / 2 - 3, w - 8, 6, st.p1, sw=1.2))
        d.add(path(plate_d(*mods[0], st, 10), d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=3))
        d.add(circ(c, c, 10, P['accent'], sw=2))
        arm(d, c, -math.pi / 4, 30, 100, 3, P['metal_d'])
        d.add(circ(c + 72, c - 72, 10, P['metal_l'], sw=2)); d.add(circ(c + 72, c - 72, 3, INK, sw=0))
        d.emit.append(circ(c + 72, c - 72, 3, '#ff5a4a', sw=0)); d.emit.append(circ(c + 72, c - 72, 9, d.glow('#ff5a4a', .7), sw=0))
        # güneş panelleri
        for k in (-1, 1):
            x0 = c + k * 70
            d.add(rect(x0 - 10 if k > 0 else x0 - 30, c + 50, 40, 22, d.cel(P['shield_d'], P['shield'], '#1f4a56'), sw=2))
            d.add(line(x0 + (10 if k > 0 else -10), c + 50, x0 + (10 if k > 0 else -10), c + 72, INK, 1.2))
        window_dots(d, c, 16, 6)
    damage(d, zlib.crc32(kind.encode()) % 1000, [(c - 60, c - 60, 120, 120)], holes=1)
    return d

# ================================================================ GEZEGENLER (192 px, ışık +X yönünden)
def planet(kind):
    S = 192; d = Doc(S, S); c = S / 2; R = 88
    pal = {
        'rock':   ('#8a7f74', '#a99f92', '#5e554c', '#6e655b'),
        'ice':    ('#bfe3ff', '#eaf7ff', '#7fa8c8', '#9fc8e6'),
        'gas':    ('#d9a36a', '#f0c48c', '#a8723e', '#c48650'),
        'ocean':  ('#3f7ec9', '#6aa6e6', '#244f86', '#5fae6a'),
        'lava':   ('#4a2a22', '#6a3a2a', '#2a1612', '#ff6a2a'),
        'desert': ('#d8b46a', '#ecd090', '#a8823e', '#c49a50'),
    }[kind]
    base, light, dark, det = pal
    disk = f'<circle cx="{c}" cy="{c}" r="{R}"/>'
    cid = d.clip(disk)
    d.add(circ(c, c, R, base, sw=0))
    rnd = random.Random(kind)
    g = [f'<g clip-path="url(#{cid})">']
    if kind == 'gas':
        y = c - R
        cols = [light, base, det, base, light, det, base, dark]
        i = 0
        while y < c + R:
            h = rnd.uniform(10, 26)
            wob = rnd.uniform(3, 7)
            g.append(f'<path d="M0,{f(y)} Q{f(c/2)},{f(y-wob)} {c},{f(y)} T{S},{f(y)} L{S},{f(y+h)} Q{f(c*1.5)},{f(y+h+wob)} {c},{f(y+h)} T0,{f(y+h)} Z" fill="{cols[i%len(cols)]}"/>')
            y += h; i += 1
        g.append(f'<ellipse cx="{c-24}" cy="{c+26}" rx="18" ry="10" fill="{dark}" stroke="{INK}" stroke-width="1.5"/>')
        g.append(f'<ellipse cx="{c-24}" cy="{c+26}" rx="10" ry="5" fill="{det}"/>')
    elif kind in ('ocean',):
        for _ in range(6):
            x, y = rnd.uniform(c - R, c + R), rnd.uniform(c - R, c + R); r = rnd.uniform(14, 30)
            blob = [(x + math.cos(a) * r * rnd.uniform(.6, 1.2), y + math.sin(a) * r * rnd.uniform(.6, 1.2)) for a in [k * math.tau / 9 for k in range(9)]]
            g.append(poly(blob, det, sw=1.6))
            g.append(poly([(px + 3, py + 3) for px, py in blob[:5]], '#3f8a4a', sw=0))
        for _ in range(5):
            y = rnd.uniform(c - R, c + R)
            g.append(f'<path d="M{f(rnd.uniform(0,c))},{f(y)} q30,-8 60,0 t50,0" fill="none" stroke="#ffffff" stroke-width="5" stroke-linecap="round" opacity="0.7"/>')
    elif kind == 'lava':
        for _ in range(7):
            x, y = rnd.uniform(c - R, c + R), rnd.uniform(c - R, c + R)
            p = [(x, y)]
            for k in range(4):
                p.append((p[-1][0] + rnd.uniform(-26, 26), p[-1][1] + rnd.uniform(-26, 26)))
            g.append(f'<polyline points="{pts(p)}" fill="none" stroke="#2a1612" stroke-width="7" stroke-linecap="round" stroke-linejoin="round"/>')
            g.append(f'<polyline points="{pts(p)}" fill="none" stroke="{det}" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/>')
            d.emit.append(f'<polyline points="{pts(p)}" fill="none" stroke="#ffb347" stroke-width="3" stroke-linecap="round" stroke-linejoin="round" clip-path="url(#{cid})"/>')
    else:
        n = 9 if kind != 'ice' else 5
        for _ in range(n):
            x, y = rnd.uniform(c - R, c + R), rnd.uniform(c - R, c + R); r = rnd.uniform(5, 16)
            if kind == 'ice':
                g.append(f'<path d="M{f(x-r*2)},{f(y)} L{f(x+r*2)},{f(y+rnd.uniform(-8,8))}" stroke="{dark}" stroke-width="2" opacity="0.7"/>')
            else:
                g.append(circ(x, y, r, det, sw=1.5, extra='opacity="0.9"'))
                g.append(circ(x + r * .25, y + r * .25, r * .6, dark, sw=0, extra='opacity="0.6"'))
        if kind == 'ice':
            g.append(f'<ellipse cx="{c}" cy="{c-R}" rx="{R*.8}" ry="26" fill="#ffffff"/>')
            g.append(f'<ellipse cx="{c}" cy="{c+R}" rx="{R*.7}" ry="22" fill="#ffffff"/>')
        if kind == 'desert':
            for _ in range(4):
                y = rnd.uniform(c - R * .7, c + R * .7)
                g.append(f'<path d="M0,{f(y)} q40,-10 80,0 t80,0 t80,0" fill="none" stroke="{light}" stroke-width="4" opacity="0.8"/>')
    # cel gölge: ışık sağdan (+X); sol yarı karanlık hilal
    g.append(f'<path d="M{c},{c-R} A{R},{R} 0 0 0 {c},{c+R} A{R*0.62},{R} 0 0 1 {c},{c-R} Z" fill="{INK}" opacity="0.45"/>')
    g.append(f'<path d="M{c+R*0.35},{c-R*0.94} A{R},{R} 0 0 1 {c+R*0.35},{c+R*0.94} A{R*0.88},{R} 0 0 0 {c+R*0.35},{c-R*0.94} Z" fill="{light}" opacity="0.55"/>')
    g.append('</g>')
    d.add(''.join(g))
    d.add(circ(c, c, R, 'none', sw=3.5))
    if kind in ('ocean', 'ice', 'gas'):
        d.add(circ(c, c, R + 4, 'none', sw=4, stroke={'ocean': '#8fd0ff', 'ice': '#e8f8ff', 'gas': '#f6d8a8'}[kind], extra='opacity="0.45"'))
    if kind == 'lava':
        d.emit.append(circ(c, c, R + 6, d.glow('#ff5a1a', .25), sw=0))
    return d

# ================================================================ KAPI (320 px; dönen sahip renkli parçalar kodda)
def gate():
    S = 320; d = Doc(S, S); c = S / 2
    metf = d.cel(P['metal'], P['metal_l'], P['metal_d'])
    # dört direk
    for i in range(4):
        a = i * math.tau / 4 + math.pi / 4
        ca, sa = math.cos(a), math.sin(a)
        base = [(c + ca * 120 - sa * 16, c + sa * 120 + ca * 16), (c + ca * 156 - sa * 10, c + sa * 156 + ca * 10),
                (c + ca * 156 + sa * 10, c + sa * 156 - ca * 10), (c + ca * 120 + sa * 16, c + sa * 120 - ca * 16)]
        d.add(poly(base, metf, sw=2.5))
        x, y = c + ca * 148, c + sa * 148
        d.add(circ(x, y, 7, P['accent'], sw=2))
        d.emit.append(circ(x, y, 4, '#fff2b0', sw=0)); d.emit.append(circ(x, y, 12, d.glow('#ffd27a', .7), sw=0))
    # ana halka: kalın taş-metal, kadim oymalar
    ring_segments(d, c, 122, 34, 16, d.cel('#7a7068', '#9a9088', '#544c45'), gap=0.05, sw=2.4)
    for i in range(16):
        a = (i + .5) * math.tau / 16
        x, y = c + math.cos(a) * 122, c + math.sin(a) * 122
        d.add(f'<path d="M{f(x-5)},{f(y)} L{f(x)},{f(y-5)} L{f(x+5)},{f(y)} L{f(x)},{f(y+5)} Z" fill="#3a332e" transform="rotate({f(math.degrees(a))} {f(x)} {f(y)})"/>')
        d.emit.append(f'<path d="M{f(x-3)},{f(y)} L{f(x)},{f(y-3)} L{f(x+3)},{f(y)} L{f(x)},{f(y+3)} Z" fill="#8ff0ff" opacity="0.7" transform="rotate({f(math.degrees(a))} {f(x)} {f(y)})"/>')
    d.add(circ(c, c, 104, 'none', sw=3))
    d.add(circ(c, c, 140, 'none', sw=3))
    return d

# ================================================================ İKONLAR (96 px)
SLATE = ('#283040', '#36404f', '#191e27')   # v0.70: koyu cam arayüz teması (UiTheme) ile aynı soğuk zemin
SLATE_INK = '#0d1118'
UI_BLUE, UI_TEAL = '#5cadf7', '#61d6c7'

def icon_frame(d, col, dark):
    """Koyu cam disk + grup renginde halka (v0.70; eskiden tümü renkli diskti)."""
    d.add(circ(48, 48, 42, d.cel(*SLATE, hi=0.0, lo=0.62), sw=3, stroke=SLATE_INK))
    d.add(circ(48, 48, 37.5, 'none', sw=4, stroke=col))
    d.add(circ(48, 48, 34.5, 'none', sw=1.2, stroke='#ffffff', extra='opacity="0.16"'))

def icon(kind, name):
    d = Doc(96, 96)
    if kind == 'goods':
        cols = {'iron_ore': ('#a0603a', '#6e3e22'), 'crystal': ('#8a62c8', '#5a3a8a'), 'food': ('#6f9a3a', '#4a6a22'), 'alloy': ('#5a87a8', '#355a75'),
                # karar 437: grup rengi — ham madde kahve/turuncu, işlenmiş mavi-gri, ileri ürün altın, yaşam yeşil
                'copper_ore': ('#a0603a', '#6e3e22'), 'ice': ('#4a8ab0', '#2e5a78'), 'gas': ('#b08a3a', '#7a5e22'),
                'water': ('#3a7ab0', '#22507a'), 'fuel': ('#5a87a8', '#355a75'), 'electronics': ('#c09a3a', '#86691f'),
                'machinery': ('#c09a3a', '#86691f'), 'medicine': ('#6f9a3a', '#4a6a22'), 'contraband': ('#7a3a8a', '#4a2058'), 'void_shard': ('#2e6a7a', '#1a3e48')}
        icon_frame(d, *cols[name])
        if name == 'iron_ore':
            for (x, y, r) in [(40, 54, 18), (60, 44, 14), (54, 64, 11)]:
                blob = [(x + math.cos(a) * r * (.8 + .25 * ((k * 7) % 3) / 2), y + math.sin(a) * r * (.8 + .25 * ((k * 5) % 3) / 2)) for k, a in enumerate([k * math.tau / 7 for k in range(7)])]
                d.add(poly(blob, d.cel('#8a7f74', '#b0a496', '#5e554c'), sw=2.5))
                d.add(circ(x - 3, y - 2, r * .28, '#c46a3a', sw=1.5)); d.add(circ(x + r * .35, y + 3, r * .18, '#c46a3a', sw=1.2))
        elif name == 'crystal':
            for (x, h, w, col) in [(36, 40, 14, '#b48cf0'), (50, 50, 16, '#d8b8ff'), (63, 34, 12, '#9a6ae0')]:
                p = [(x, 72 - h), (x + w / 2, 72 - h + 10), (x + w / 2, 72), (x - w / 2, 72), (x - w / 2, 72 - h + 10)]
                d.add(poly(p, d.cel(col, '#f0e0ff', '#6a3aa8', vertical=False, hi=.3, lo=.7), sw=2.4))
                d.add(line(x, 72 - h + 2, x, 70, '#ffffff', 1.4, .6))
            d.emit.append(circ(50, 48, 26, d.glow('#e3b8ff', .5), sw=0))
        elif name == 'food':
            d.add(rect(26, 40, 44, 32, d.cel(P['cargo'], P['cargo_l'], P['cargo_d']), rx=3, sw=2.5))
            d.add(line(26, 52, 70, 52, P['cargo_d'], 2))
            d.add(path('M48,40 C40,26 30,24 26,26 C30,36 40,40 48,40 Z', '#9cc65a', sw=2.2))
            d.add(path('M48,40 C54,24 64,20 70,22 C66,34 56,40 48,40 Z', '#7ab040', sw=2.2))
            d.add(rect(34, 58, 28, 8, P['cream'], rx=2, sw=1.6))
        elif name == 'copper_ore':
            for (x, y, r) in [(42, 52, 17), (60, 60, 12), (58, 40, 10)]:
                blob = [(x + math.cos(a) * r * (.85 + .2 * ((k * 3) % 3) / 2), y + math.sin(a) * r * (.85 + .2 * ((k * 5) % 3) / 2)) for k, a in enumerate([k * math.tau / 7 for k in range(7)])]
                d.add(poly(blob, d.cel('#8a7f74', '#b0a496', '#5e554c'), sw=2.5))
                d.add(circ(x - 2, y - 3, r * .3, '#e08a3a', sw=1.4)); d.add(circ(x + r * .3, y + 4, r * .2, '#4ab08a', sw=1.2))
        elif name == 'ice':
            p = [(30, 66), (34, 36), (48, 26), (64, 34), (68, 62), (52, 72)]
            d.add(poly(p, d.cel('#cfe8f6', '#ffffff', '#8ab8d6'), sw=2.6))
            d.add(line(40, 40, 46, 60, '#ffffff', 2, .8)); d.add(line(54, 34, 58, 52, '#ffffff', 1.6, .6))
        elif name == 'gas':
            for (x, y, r, c) in [(38, 56, 16, '#e8c070'), (56, 50, 18, '#f0d48a'), (48, 38, 13, '#ffe3a0')]:
                d.add(circ(x, y, r, d.cel(c, '#fff4d0', '#b08a3a'), sw=2.2))
            d.emit.append(circ(50, 48, 22, d.glow('#ffe0a0', .35), sw=0))
        elif name == 'water':
            d.add(rect(32, 34, 32, 40, d.cel('#9cc8e8', '#e0f2ff', '#4a8ab0'), rx=5, sw=2.5))
            d.add(rect(40, 24, 16, 12, P['cream'], rx=2, sw=2))
            d.add(path('M48,44 C42,54 42,60 48,62 C54,60 54,54 48,44 Z', '#3a7ab0', sw=1.8))
        elif name == 'fuel':
            d.add(rect(34, 28, 28, 46, d.cel('#d9583a', '#f08a6a', '#8a2e1a'), rx=4, sw=2.5))
            d.add(rect(34, 40, 28, 10, '#f0d48a', sw=1.8))
            d.add(rect(42, 20, 12, 9, '#7a8a96', rx=2, sw=1.8))
            d.emit.append(rect(36, 42, 24, 6, d.glow('#ffd070', .5), sw=0))
        elif name == 'electronics':
            d.add(rect(26, 30, 44, 36, d.cel('#3a8a5a', '#5ab07a', '#22583a'), rx=3, sw=2.5))
            d.add(rect(40, 40, 16, 16, '#2a2a2a', rx=1, sw=1.8))
            for k in range(4):
                d.add(line(30, 36 + k * 8, 40, 36 + k * 8, '#f0d48a', 1.6)); d.add(line(56, 36 + k * 8, 66, 36 + k * 8, '#f0d48a', 1.6))
            d.emit.append(circ(48, 48, 4, d.glow('#9cffb0', .7), sw=0))
        elif name == 'machinery':
            pts = []
            for k in range(16):
                a = k * math.tau / 16; r = 26 if k % 2 == 0 else 20
                pts.append((48 + math.cos(a) * r, 48 + math.sin(a) * r))
            d.add(poly(pts, d.cel('#b8c4cc', '#e6eef2', '#7a8a96'), sw=2.5))
            d.add(circ(48, 48, 8, '#5a87a8', sw=2.2))
        elif name == 'medicine':
            d.add(rect(28, 34, 40, 34, d.cel(P['cream'], '#ffffff', '#c8b898'), rx=4, sw=2.5))
            d.add(rect(43, 39, 10, 24, '#d9583a', sw=1.6)); d.add(rect(36, 46, 24, 10, '#d9583a', sw=1.6))
        elif name == 'void_shard':
            for (x, y, h, a) in [(40, 60, 34, -0.35), (56, 58, 40, 0.25), (48, 66, 22, 0.0)]:
                ca, sa = math.cos(a), math.sin(a)
                q = [(x + sa * h, y - ca * h), (x + ca * 6, y + sa * 6), (x - sa * 4, y + ca * 4), (x - ca * 6, y - sa * 6)]
                d.add(poly(q, d.cel('#2a3a44', '#7ad8d0', '#101a20', vertical=False, hi=.3, lo=.7), sw=2.2))
            d.emit.append(circ(48, 46, 20, d.glow('#5ac8b0', .55), sw=0))
        elif name == 'contraband':
            # kilitli kara kutu + uyarı şeridi (karar 412 kaçak mal)
            d.add(rect(26, 36, 44, 34, d.cel('#4a4048', '#6a5e66', '#2a2228'), rx=3, sw=2.5))
            for k in range(4):
                x0 = 28 + k * 11
                d.add(poly([(x0, 46), (x0 + 6, 46), (x0 + 2, 54), (x0 - 4, 54)], '#e0a23a', sw=0))
            d.add(rect(26, 46, 44, 8, 'none', sw=1.8))
            d.add(path('M42,36 L42,30 C42,24 54,24 54,30 L54,36', 'none', sw=3))
            d.add(rect(44, 58, 8, 7, '#d9583a', rx=1, sw=1.5))
            d.emit.append(circ(48, 61, 5, d.glow('#ff7a5a', .6), sw=0))
        else:  # alloy
            for (x, y) in [(28, 56), (50, 56), (39, 40)]:
                p = [(x, y), (x + 20, y), (x + 17, y - 12), (x + 3, y - 12)]
                d.add(poly([(px, py + 8) for px, py in p], d.cel('#b8c4cc', '#e6eef2', '#7a8a96'), sw=2.4))
            d.add(line(34, 36, 54, 36, '#ffffff', 1.6, .7))
    elif kind == 'station':
        cols = {'mining': '#8a62c8', 'forge': '#d9583a', 'farm': '#6f9a3a', 'trade': '#e0a23a', 'frontier': '#7a8a96', 'outpost': '#e0a23a', 'refinery': '#d8b46a', 'factory': '#5a87a8', 'alien': '#5ac8b0'}
        col = cols[name]
        icon_frame(d, '#55627a', '#241f1c')
        d.add(circ(48, 48, 22, 'none', sw=7, stroke=INK)); d.add(circ(48, 48, 22, 'none', sw=4, stroke=P['metal_l']))
        d.add(circ(48, 48, 11, col, sw=2.4))
        sym = {
            'mining': '<path d="M40,56 L56,40 M50,36 L60,46" stroke="#1e1a17" stroke-width="4" stroke-linecap="round"/>',
            'forge': '<path d="M42,54 C40,46 48,44 48,38 C52,44 56,46 54,54 Z" fill="#ffd27a" stroke="#1e1a17" stroke-width="2"/>',
            'farm': '<path d="M48,56 C42,50 42,42 48,38 C54,42 54,50 48,56 Z" fill="#c8ff8a" stroke="#1e1a17" stroke-width="2"/>',
            'trade': '<path d="M41,44 H55 M51,40 L55,44 L51,48 M55,52 H41 M45,48 L41,52 L45,56" fill="none" stroke="#1e1a17" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"/>',
            'frontier': '<path d="M44,56 V38 L56,42 L44,46" fill="#efe6d2" stroke="#1e1a17" stroke-width="2.2" stroke-linejoin="round"/>',
        }.get(name, '')
        for i in range(4):
            a = i * math.tau / 4 + math.pi / 4
            d.add(circ(48 + math.cos(a) * 30, 48 + math.sin(a) * 30, 5, col, sw=2))
        d.add(sym)
    elif kind == 'planet':
        pc = {'rock': '#8a7f74', 'ice': '#bfe3ff', 'gas': '#d9a36a', 'ocean': '#3f7ec9', 'lava': '#d9583a', 'desert': '#d8b46a'}[name]
        d.add(circ(48, 48, 34, d.cel(pc, '#ffffff', INK, vertical=False, hi=0.0, lo=0.62), sw=0))
        d.add(circ(48, 48, 34, pc, sw=0, extra='opacity="0.75"'))
        d.add(f'<path d="M48,14 A34,34 0 0 0 48,82 A20,34 0 0 1 48,14 Z" fill="{INK}" opacity="0.4"/>')
        if name == 'gas':
            d.add(f'<ellipse cx="48" cy="48" rx="46" ry="12" fill="none" stroke="#f6d8a8" stroke-width="4" transform="rotate(-20 48 48)"/>')
        d.add(circ(48, 48, 34, 'none', sw=3.5))
    elif kind == 'ui':
        d.add(rect(6, 6, 84, 84, d.cel(*SLATE), rx=18, sw=3, stroke=SLATE_INK))
        d.add(rect(10, 10, 76, 76, 'none', rx=14, sw=1.2, stroke='#ffffff', extra='opacity="0.12"'))
        Y, Ld = '#f5c75c', '#e6ebf2'   # kehribar yalnız enerji/kredi (UiTheme.Energy)
        if name == 'credits':
            d.add(circ(48, 48, 26, d.cel(Y, '#fff0b0', '#c09a3a'), sw=3)); d.add(circ(48, 48, 19, 'none', sw=1.8, stroke='#8a6a22'))
            d.add(poly([(48, 32), (52, 44), (64, 48), (52, 52), (48, 64), (44, 52), (32, 48), (44, 44)], '#8a6a22', sw=2.2))
        elif name == 'cargo':
            d.add(rect(24, 32, 48, 36, d.cel(P['cargo'], P['cargo_l'], P['cargo_d']), rx=3, sw=3))
            d.add(line(24, 44, 72, 44, INK, 2)); d.add(rect(42, 40, 12, 8, Ld, sw=2))
        elif name == 'shield':
            d.add(path('M48,20 L72,28 C72,50 64,66 48,76 C32,66 24,50 24,28 Z', d.cel(P['shield'], '#7fd0e0', P['shield_d']), sw=3))
            d.add(path('M48,30 L62,35 C62,50 57,60 48,66 Z', P['shield_glow'], sw=0, extra='opacity="0.7"'))
        elif name == 'hull':
            d.add(path(plate_d(22, 26, 52, 44, MAVI, 10), d.cel(P['hull'], P['hull_l'], P['hull_d']), sw=3))
            rivets(d, [(30, 34), (66, 34), (30, 62), (66, 62)], r=2.2)
            d.add(line(36, 48, 60, 48, P['panel'], 3))
        elif name == 'power':
            d.add(poly([(54, 18), (30, 52), (46, 52), (40, 78), (66, 42), (50, 42)], Y, sw=3))
        elif name == 'map':
            d.add(poly([(20, 28), (38, 22), (58, 28), (76, 22), (76, 70), (58, 76), (38, 70), (20, 76)], Ld, sw=3))
            d.add(line(38, 22, 38, 70, INK, 2)); d.add(line(58, 28, 58, 76, INK, 2))
            d.add('<path d="M28,62 L44,44 L54,52 L68,34" fill="none" stroke="#b5473a" stroke-width="3" stroke-dasharray="4 4" stroke-linecap="round"/>')
        elif name == 'workshop':
            d.add(circ(56, 52, 16, d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=3))
            for a in range(0, 360, 45):
                x, y = 56 + math.cos(math.radians(a)) * 19, 52 + math.sin(math.radians(a)) * 19
                d.add(circ(x, y, 4, P['metal_l'], sw=2))
            d.add(circ(56, 52, 6, '#283040', sw=2))
            d.add(path('M24,72 L46,50 C42,42 46,30 56,28 L50,36 L54,42 L62,40 C62,50 52,56 46,54 L30,76 Z', UI_BLUE, sw=2.6))
        elif name == 'trade':
            d.add('<path d="M24,38 H66 M58,30 L68,38 L58,46" fill="none" stroke="#1e1a17" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/>')
            d.add('<path d="M24,38 H66 M58,30 L68,38 L58,46" fill="none" stroke="#5cadf7" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/>')
            d.add('<path d="M72,60 H30 M38,52 L28,60 L38,68" fill="none" stroke="#1e1a17" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/>')
            d.add('<path d="M72,60 H30 M38,52 L28,60 L38,68" fill="none" stroke="#61d6c7" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/>')
        elif name == 'jump':
            d.add(circ(48, 48, 24, 'none', sw=11, stroke=INK)); d.add(circ(48, 48, 24, 'none', sw=7, stroke=P['metal_l']))
            for i in range(6):
                a = i * math.tau / 6
                d.add(circ(48 + math.cos(a) * 24, 48 + math.sin(a) * 24, 3, '#8ff0ff', sw=1.4))
            d.add(circ(48, 48, 15, '#8ff0ff', sw=0, extra='opacity="0.35"'))
            d.add(poly([(40, 40), (58, 48), (40, 56), (44, 48)], Ld, sw=2.4))
        elif name == 'danger':
            d.add(poly([(48, 18), (78, 72), (18, 72)], P['weapon'], sw=3.4))
            d.add(rect(45, 36, 6, 20, Ld, rx=2, sw=1.8)); d.add(circ(48, 63, 3.5, Ld, sw=1.8))
    return d

ICONS = [('goods', g) for g in ('iron_ore', 'crystal', 'food', 'alloy', 'copper_ore', 'ice', 'gas', 'water', 'fuel', 'electronics', 'machinery', 'medicine', 'contraband', 'void_shard')] + \
        [('station', s) for s in ('mining', 'forge', 'farm', 'trade', 'frontier', 'refinery', 'factory', 'alien')] + \
        [('planet', p) for p in ('rock', 'ice', 'gas', 'ocean', 'lava', 'desert')] + \
        [('ui', u) for u in ('credits', 'cargo', 'shield', 'hull', 'power', 'map', 'workshop', 'trade', 'jump', 'danger')]

# ================================================================ yazma
# ================================================================ v0.44 SANAT TURU: her parçaya kendi çizimi
# Renk üçlüleri (taban, koyu, açık)
R_GREEN = ('#5fa83a', '#3f7a25', '#9be06a'); R_BLUE = ('#3f7fd0', '#2a5a9a', '#7fb8ff'); R_VIOLET = ('#8a5ad0', '#5f3a9a', '#c09aff')
R_GOLD = ('#d8a83a', '#a07a20', '#ffe08a'); R_CYAN = ('#3fb8c8', '#2a8290', '#9ff0ff'); R_PINK = ('#d05a9a', '#9a3a6e', '#ff9ad0')
R_ORANGE = ('#e07a2a', '#a8551a', '#ffb060'); R_WHITE = ('#d8d8e0', '#a0a0b0', '#ffffff'); R_TEAL = ('#3fae98', '#2a7d6d', '#7fe0c8')
R_ASH = ('#5a5258', '#3a3438', '#8a8088'); R_RED = ('#b5473a', '#8a3329', '#d46a55'); R_STEEL = ('#6e6a66', '#4b4845', '#8f8a84')
TIER_COL = {1: '#b8b0a4', 2: '#7fd66a', 3: '#5ab8ff', 4: '#b88aff', 5: '#ffd45a'}

def recolor(d, mapping):
    """Çizimdeki renkleri değiştirir (kademe/benzersiz varyant): mapping {eski_hex: yeni_hex}."""
    def rep(s):
        for a, b in mapping.items(): s = s.replace(a, b)
        return s
    d.defs = [rep(s) for s in d.defs]; d.body = [rep(s) for s in d.body]; d.emit = [rep(s) for s in d.emit]
    return d

def swap(key, ramp):
    """Palet anahtarının (weapon, reactor...) üç tonunu yeni renk üçlüsüne eşler."""
    m = {}
    for suf, col in (('', ramp[0]), ('_d', ramp[1]), ('_l', ramp[2]), ('_glow', ramp[2])):
        if key + suf in P: m[P[key + suf]] = col
    return m

def resize(d, W, H):
    """Çizimi yeni hücre boyutuna ölçekler (taban çizim başka boydaysa)."""
    if d.w == W and d.h == H: return d
    sx, sy = W / d.w, H / d.h
    n = Doc(W, H); n.defs = d.defs; n.grads = d.grads; n._n = d._n + 500
    g = f'<g transform="scale({sx:.4f},{sy:.4f})">'
    n.body = [g] + d.body + ['</g>']
    n.emit = ([g] + d.emit + ['</g>']) if d.emit else []
    n.dmg = ([g] + d.dmg + ['</g>']) if d.dmg else []
    return n

def tier_trim(d, tier, unique=False):
    """Kademe imzası: sağ alt köşede kademe sayısı kadar ışıklı nokta; T3+ ince kademe çerçevesi; benzersizde altın köşe parantezleri."""
    W, H = d.w, d.h; col = TIER_COL.get(tier, TIER_COL[1])
    if tier >= 2:
        for k in range(tier):
            x = W - 5 - k * 4.2; y = H - 4.2
            d.add(circ(x, y, 1.9, INK, sw=0)); d.add(circ(x, y, 1.2, col, sw=0))
            d.emit.append(circ(x, y, 1.1, col, sw=0)); d.emit.append(circ(x, y, 3.2, d.glow(col, .6), sw=0))
    if tier >= 3:
        d.add(rect(3.2, 3.2, W - 6.4, H - 6.4, 'none', rx=3, sw=1.1, stroke=col, extra='opacity="0.55"'))
    if unique:
        g = '#ffd45a'; L = min(W, H) * 0.22
        for (x, y, sx, sy) in ((2, 2, 1, 1), (W - 2, 2, -1, 1), (2, H - 2, 1, -1), (W - 2, H - 2, -1, -1)):
            pth = f'M{f(x + sx * L)},{f(float(y))} L{f(float(x))},{f(float(y))} L{f(float(x))},{f(y + sy * L)}'
            d.add(path(pth, 'none', sw=3.4)); d.add(path(pth, 'none', sw=1.8, stroke=g))
            d.emit.append(path(pth, 'none', sw=1.4, stroke=g, extra='opacity="0.8"'))
    return d

def variant(base, tier, ramp=None, key='weapon', unique=False, size=None, extra=None, also=None):
    def fn(st):
        d = base(st)
        if ramp: recolor(d, swap(key, ramp))
        if also:
            for k2, r2 in also: recolor(d, swap(k2, r2))
        if size: d = resize(d, size[0] * C, size[1] * C)
        if extra: extra(d, st)
        return tier_trim(d, tier, unique)
    return fn

# ---------------------------------------------------------------- motorlar (çan solda, gövde sağda)
def engine2(st, wc, hc, ramp, glow, kind='bell', bells=1, tier=1, unique=False, seed=300):
    W, H = wc * C, hc * C
    d = Doc(W, H)
    bx = W * 0.36  # gövde başlangıcı
    body = plate_d(bx, 3, W - bx - 2, H - 6, st, min(W, H) * 0.16)
    d.add(path(body, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    # boya bandı + soğutma olukları
    d.add(rect(W * 0.62, 6, W * 0.26, H - 12, ramp[0], rx=3 if st.rounded else 0, sw=1.6))
    nfin = max(2, int(W * 0.26 / 5))
    for k in range(nfin):
        x = W * 0.62 + 3 + k * (W * 0.26 - 6) / max(1, nfin - 1)
        d.add(line(x, 8, x, H - 8, ramp[1], 1.2))
    bh = H / bells
    for b in range(bells):
        y0 = b * bh; cy = y0 + bh / 2; m = bh * 0.06
        if kind == 'ion':
            # ızgara yayıcı: çan yok, üç ışıklı yarık
            d.add(rect(2, y0 + m + 2, bx + 2, bh - 2 * m - 4, d.cel(P['metal_d'], P['metal'], '#363331'), rx=2, sw=2.2))
            for k in range(3):
                yy = y0 + bh * (0.25 + 0.25 * k)
                d.add(rect(4, yy - 1.8, bx - 4, 3.6, '#10202a', rx=1.5, sw=1))
                d.emit.append(rect(4.5, yy - 1.2, bx - 5, 2.4, glow, rx=1.2, sw=0, extra='opacity="0.95"'))
            d.emit.append(f'<ellipse cx="{f(4.0)}" cy="{f(cy)}" rx="{f(8.0)}" ry="{f(bh * .42)}" fill="{d.glow(glow, .7)}"/>')
            continue
        if kind == 'crystal':
            # Orun: çan yerine ışıyan kristal çatal
            for s in (-1, 1):
                tip = (3, cy + s * bh * 0.12)
                pts3 = [(bx + 2, cy + s * bh * 0.40), tip, (bx + 2, cy + s * bh * 0.10)]
                d.add(poly(pts3, ramp[0], sw=2)); d.add(poly([(bx, cy + s * bh * 0.30), tip, (bx, cy + s * bh * 0.2)], ramp[2], sw=0))
                d.emit.append(poly(pts3, glow, sw=0, extra='opacity="0.55"'))
            d.emit.append(circ(bx * 0.5, cy, bh * 0.12, '#ffffff', sw=0)); d.emit.append(circ(bx * 0.5, cy, bh * 0.4, d.glow(glow, .85), sw=0))
            continue
        top, bot = y0 + bh * 0.24, y0 + bh * 0.76
        if kind == 'petal':
            # art yakıcı: uzun, dilimli, açılan nozul
            bell = f'M{f(bx + 3)},{f(top)} L{f(3.0)},{f(y0 + m + 1)} L{f(3.0)},{f(y0 + bh - m - 1)} L{f(bx + 3)},{f(bot)} Z'
        elif kind == 'cowl':
            # Kül: kapalı davlumbaz, dar ağız
            bell = f'M{f(bx + 3)},{f(y0 + m)} L{f(bx * .45)},{f(y0 + m)} Q{f(2.0)},{f(cy)} {f(bx * .45)},{f(y0 + bh - m)} L{f(bx + 3)},{f(y0 + bh - m)} Z'
        elif kind == 'smooth':
            bell = f'M{f(bx + 3)},{f(top - 2)} C{f(bx * .5)},{f(y0 + m)} {f(2.0)},{f(y0 + bh * .2)} {f(3.0)},{f(cy)} C{f(2.0)},{f(y0 + bh * .8)} {f(bx * .5)},{f(y0 + bh - m)} {f(bx + 3)},{f(bot + 2)} Z'
        else:
            bell = f'M{f(bx + 3)},{f(top)} L{f(4.0)},{f(y0 + m)} Q{f(0.0)},{f(cy)} {f(4.0)},{f(y0 + bh - m)} L{f(bx + 3)},{f(bot)} Z'
        d.add(path(bell, d.cel(P['metal_d'], P['metal'], '#363331'), sw=2.5))
        if kind == 'petal':
            for k in range(1, 5):
                yy = y0 + m + (bh - 2 * m) * k / 5
                d.add(line(4, yy, bx + 2, top + (bot - top) * k / 5, '#2a2624', 1.2))
            d.add(line(bx * .55, y0 + bh * .12, bx * .55, y0 + bh * .88, ramp[0], 2.2))
        mw = bx * (0.30 if kind != 'cowl' else 0.18)
        mouth = f'M{f(5.0)},{f(y0 + bh * .18)} Q{f(1.5)},{f(cy)} {f(5.0)},{f(y0 + bh * .82)} L{f(5 + mw)},{f(y0 + bh * .70)} Q{f(3 + mw)},{f(cy)} {f(5 + mw)},{f(y0 + bh * .30)} Z'
        d.add(path(mouth, '#1a1412', sw=1.2))
        d.emit.append(path(mouth, glow, sw=0, extra='opacity="0.95"'))
        d.emit.append(f'<ellipse cx="{f(7.0)}" cy="{f(cy)}" rx="{f(bx * .45)}" ry="{f(bh * .36)}" fill="{d.glow(glow, .75)}"/>')
        if kind in ('coil', 'sphere'):
            # manyetik halkalar (füzyon/plazma)
            for k in range(3 if wc >= 3 else 2):
                x = bx * (0.42 + 0.2 * k)
                d.add(line(x, y0 + bh * (0.14 + 0.03 * k), x, y0 + bh * (0.86 - 0.03 * k), INK, 4.2)); d.add(line(x, y0 + bh * (0.15 + 0.03 * k), x, y0 + bh * (0.85 - 0.03 * k), ramp[0], 2.4))
                d.emit.append(line(x, y0 + bh * .2, x, y0 + bh * .8, glow, 1.2, .7))
    if kind == 'sphere':
        # karşımadde: gövdede ışıyan tutma küresi
        cx, cy, r = W * 0.5, H * 0.5, min(W, H) * 0.17
        d.add(circ(cx, cy, r + 3, P['metal_d'], sw=2)); d.add(circ(cx, cy, r, d.radial('#ffffff', ramp[1], ramp[2]), sw=1.6))
        d.emit.append(circ(cx, cy, r * .9, glow, sw=0, extra='opacity="0.9"')); d.emit.append(circ(cx, cy, r * 2.2, d.glow(glow, .8), sw=0))
    if kind == 'vector':
        # manevra iticisi: üstte ve altta iki küçük yan nozul
        for s in (0, 1):
            y = 2 if s == 0 else H - 9
            d.add(rect(W * .5, y, W * .22, 7, P['metal_d'], rx=1.5, sw=1.5))
            d.emit.append(rect(W * .52, y + (0 if s == 0 else 4), W * .18, 3, glow, sw=0, extra='opacity="0.9"'))
    if kind == 'ring':
        # sıçrama sürücüsü: altın halka
        cx, cy, r = W * 0.56, H * 0.5, min(W, H) * 0.30
        d.add(circ(cx, cy, r, 'none', sw=6)); d.add(circ(cx, cy, r, 'none', sw=3.2, stroke=ramp[0]))
        d.emit.append(circ(cx, cy, r, 'none', sw=1.6, stroke=glow)); d.emit.append(circ(cx, cy, r * .5, d.glow(glow, .7), sw=0))
    for yy in (H * 0.3, H * 0.7):
        d.add(rect(bx + 2, yy - 2.5, W * 0.14, 5, P['metal_d'], sw=1.3))
    rivets(d, [(bx + 5, 7), (bx + 5, H - 7), (W - 6, 7), (W - 6, H - 7)], r=1.1 if min(wc, hc) == 1 else 1.5)
    damage(d, seed, [(bx, 5, W - bx - 4, H - 10)], holes=1 if wc * hc > 2 else 0)
    return tier_trim(d, tier, unique)

# ---------------------------------------------------------------- rol modülleri
def module(st, wc, hc, ramp, motif, tier=1, unique=False, seed=400):
    W, H = wc * C, hc * C
    d = Doc(W, H)
    base = plate_d(2, 2, W - 4, H - 4, st, min(W, H) * 0.2)
    d.add(path(base, d.cel(P['metal'], P['metal_l'], P['metal_d']), sw=2.5))
    ix, iy, iw, ih = 6, 6, W - 12, H - 12
    cx, cy = W / 2, H / 2; m = min(iw, ih)
    g = ramp[2]
    def panel(fill=None):
        d.add(rect(ix, iy, iw, ih, fill or d.cel(ramp[0], ramp[2], ramp[1]), rx=3 if st.rounded else 1, sw=1.8))
    if motif == 'drill':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        # sağa bakan konik matkap ucu + sarmal oluklar
        tip = [(W - 3, cy), (W * .42, cy - ih * .42), (W * .42, cy + ih * .42)]
        d.add(poly(tip, d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=2.4))
        for k in range(1, 6):
            x = W * .42 + (W * .55) * k / 6; hh = ih * .42 * (1 - k / 6)
            d.add(line(x, cy - hh, x + 5, cy + hh, INK, 1.6))
        d.add(rect(ix + 1, cy - ih * .3, W * .3, ih * .6, ramp[0], rx=2, sw=1.8))
        d.add(circ(ix + W * .15, cy, m * .12, ramp[2], sw=1.4)); d.emit.append(circ(ix + W * .15, cy, m * .1, '#ffffff', sw=0)); d.emit.append(circ(ix + W * .15, cy, m * .3, d.glow(g, .8), sw=0))
    elif motif == 'refinery':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        for k, (tx, ty) in enumerate(((W * .3, H * .32), (W * .3, H * .68))):
            d.add(circ(tx, ty, m * .2, d.cel(ramp[0], ramp[2], ramp[1]), sw=2)); d.add(circ(tx, ty, m * .08, P['metal_d'], sw=1.2))
        d.add(path(f'M{f(W * .3 + m * .2)},{f(H * .32)} H{f(W * .62)} V{f(H * .68)} H{f(W * .3 + m * .2)}', 'none', sw=4)); d.add(path(f'M{f(W * .3 + m * .2)},{f(H * .32)} H{f(W * .62)} V{f(H * .68)} H{f(W * .3 + m * .2)}', 'none', sw=2, stroke=P['metal_l']))
        d.add(rect(W * .62, H * .3, W * .24, H * .4, '#2a1a12', rx=2, sw=1.8))
        d.emit.append(rect(W * .64, H * .34, W * .2, H * .32, '#ff9a3a', rx=2, sw=0)); d.emit.append(circ(W * .74, cy, m * .34, d.glow('#ff7a2a', .8), sw=0))
    elif motif == 'ore':
        panel(d.cel(P['cargo'], P['cargo_l'], P['cargo_d']))
        rnd = random.Random(seed)
        for k in range(int(wc * hc * 2.5)):
            x = rnd.uniform(ix + 6, ix + iw - 6); y = rnd.uniform(iy + 6, iy + ih - 6); r = rnd.uniform(2.5, 4.5)
            ptsr = [(x + math.cos(a) * r * rnd.uniform(.7, 1.1), y + math.sin(a) * r * rnd.uniform(.7, 1.1)) for a in [i * math.tau / 5 for i in range(5)]]
            d.add(poly(ptsr, rnd.choice(['#b07a4a', '#6fd3e0', '#c87a3a', '#9a8f84']), sw=1.2))
        for k in range(1, wc):
            d.add(line(ix + iw * k / wc, iy, ix + iw * k / wc, iy + ih, P['cargo_d'], 2.2))
        d.add(rect(ix, iy, iw, ih, 'none', rx=1, sw=2.2))
    elif motif == 'archaeology':
        panel()
        # altın yazıt tableti + fırça
        d.add(rect(cx - m * .28, cy - m * .3, m * .56, m * .6, '#3a2f22', rx=2, sw=1.8))
        for k in range(3):
            yy = cy - m * .18 + k * m * .18
            d.add(line(cx - m * .18, yy, cx + m * .18 - (k % 2) * m * .1, yy, '#ffd45a', 1.6)); d.emit.append(line(cx - m * .18, yy, cx + m * .18 - (k % 2) * m * .1, yy, '#ffe08a', 1.2, .9))
        d.emit.append(circ(cx, cy, m * .5, d.glow('#ffd45a', .5), sw=0))
        if wc > 1:
            d.add(line(ix + 4, iy + ih - 4, ix + iw * .28, iy + 5, P['cargo_l'], 2.6)); d.add(circ(ix + iw * .28, iy + 5, 2.4, P['cream'], sw=1.2))
    elif motif in ('survey', 'prospect'):
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        d.add(circ(cx, cy, m * .36, d.cel(P['metal_l'], P['metal_ll'], P['metal']), sw=2))
        for k in (1, 2, 3):
            d.add(circ(cx, cy, m * .36 * k / 3.4, 'none', sw=1.2, stroke=ramp[1])); d.emit.append(circ(cx, cy, m * .36 * k / 3.4, 'none', sw=.9, stroke=g, extra='opacity="0.8"'))
        if motif == 'prospect':
            # elmas biçimli cevher işareti
            dm = [(cx, cy - m * .16), (cx + m * .12, cy), (cx, cy + m * .16), (cx - m * .12, cy)]
            d.add(poly(dm, ramp[0], sw=1.4)); d.emit.append(poly(dm, g, sw=0, extra='opacity="0.8"'))
        else:
            d.add(line(cx, cy, cx + m * .3, cy - m * .2, INK, 2.2)); d.emit.append(line(cx, cy, cx + m * .3, cy - m * .2, g, 1.2, .9)); d.emit.append(circ(cx, cy, 2, '#ffffff', sw=0))
        d.emit.append(circ(cx, cy, m * .5, d.glow(g, .45), sw=0))
    elif motif == 'probe':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        for k in range(2):
            y = iy + ih * (0.28 + 0.44 * k)
            d.add(rect(ix + 3, y - ih * .14, iw * .62, ih * .28, '#1a1612', rx=3, sw=1.6))
            d.add(circ(ix + iw * .68, y, ih * .13, ramp[0], sw=1.5)); d.add(line(ix + iw * .68, y, ix + iw * .9, y, INK, 1.4)); d.add(circ(ix + iw * .9, y, 1.6, ramp[2], sw=.8))
            d.emit.append(circ(ix + iw * .9, y, 1.4, g, sw=0)); d.emit.append(circ(ix + iw * .9, y, 4.5, d.glow(g, .7), sw=0))
    elif motif == 'xeno':
        panel()
        hx = [(cx + math.cos(a) * m * .32, cy + math.sin(a) * m * .32) for a in [i * math.tau / 6 for i in range(6)]]
        d.add(poly(hx, '#1c2230', sw=1.8))
        gly = f'M{f(cx - m * .14)},{f(cy - m * .12)} L{f(cx + m * .1)},{f(cy - m * .16)} L{f(cx - m * .04)},{f(cy + m * .02)} L{f(cx + m * .14)},{f(cy + m * .14)}'
        d.add(path(gly, 'none', sw=2, stroke=ramp[2])); d.emit.append(path(gly, 'none', sw=1.5, stroke=g)); d.emit.append(circ(cx, cy, m * .4, d.glow(g, .6), sw=0))
    elif motif == 'lab':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        cols = ['#7fe0c8', '#ffb347', '#c09aff', '#ff9ad0']
        n = 2 if wc * hc <= 2 else 4
        for k in range(n):
            x = ix + iw * (0.25 + 0.5 * (k % 2)); y = iy + ih * (0.5 if n == 2 else (0.28 + 0.44 * (k // 2)))
            r = m * (0.2 if n == 2 else 0.15)
            d.add(circ(x, y, r, '#1a2026', sw=1.8)); d.add(circ(x, y, r * .7, cols[k], sw=1))
            d.emit.append(circ(x, y, r * .6, cols[k], sw=0, extra='opacity="0.9"')); d.emit.append(circ(x, y, r * 1.8, d.glow(cols[k], .6), sw=0))
    elif motif == 'market':
        panel()
        d.add(circ(cx, cy, m * .28, '#ffd45a', sw=2)); d.add(circ(cx, cy, m * .18, '#d8a83a', sw=1.2))
        d.add(line(cx, cy - m * .1, cx, cy + m * .1, INK, 1.8))
        d.emit.append(circ(cx, cy, m * .26, '#ffe08a', sw=0, extra='opacity="0.35"')); d.emit.append(circ(cx, cy, m * .5, d.glow('#ffd45a', .5), sw=0))
        d.add(line(cx + m * .2, cy - m * .2, cx + m * .38, cy - m * .38, P['metal_ll'], 1.8)); d.add(circ(cx + m * .38, cy - m * .38, 1.8, '#7fe0c8', sw=.8))
    elif motif == 'smuggler':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        d.add(rect(ix + 4, iy + 4, iw - 8, ih - 8, 'none', rx=2, sw=1.4, stroke=P['metal_l'], extra='stroke-dasharray="4 3"'))
        d.add(circ(cx, cy, m * .12, '#2a2420', sw=1.4)); d.emit.append(circ(cx, cy, m * .06, '#c05a8a', sw=0)); d.emit.append(circ(cx, cy, m * .3, d.glow('#c05a8a', .4), sw=0))
    elif motif == 'repairbay':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        d.add(line(ix + 4, iy + 6, ix + iw - 4, iy + 6, P['accent'], 4)); d.add(line(ix + 4, iy + 6, ix + iw - 4, iy + 6, INK, 1))
        d.add(line(cx, iy + 6, cx, cy, P['metal_ll'], 3)); d.add(circ(cx, cy, m * .1, P['metal_l'], sw=1.4))
        d.add(line(cx - m * .22, cy + m * .2, cx + m * .22, cy + m * .2, '#9be06a', 4)); d.add(line(cx, cy + m * .02, cx, cy + m * .38, '#9be06a', 4))
        d.emit.append(line(cx - m * .22, cy + m * .2, cx + m * .22, cy + m * .2, '#c8ffa0', 2, .9)); d.emit.append(line(cx, cy + m * .02, cx, cy + m * .38, '#c8ffa0', 2, .9)); d.emit.append(circ(cx, cy + m * .2, m * .4, d.glow('#7fd66a', .5), sw=0))
    elif motif == 'capacitor':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        n = max(3, int(max(iw, ih) / 9)); vert = ih >= iw
        for k in range(n):
            if vert:
                y = iy + 3 + k * (ih - 6) / n; hh = (ih - 6) / n - 2.5
                d.add(rect(ix + 3, y, iw - 6, hh, '#10202a', rx=1.5, sw=1.2)); d.emit.append(rect(ix + 4, y + .8, (iw - 8) * (0.5 + 0.5 * ((k * 7) % 3) / 2), hh - 1.6, g, rx=1, sw=0, extra='opacity="0.9"'))
            else:
                x = ix + 3 + k * (iw - 6) / n; ww = (iw - 6) / n - 2.5
                d.add(rect(x, iy + 3, ww, ih - 6, '#10202a', rx=1.5, sw=1.2)); d.emit.append(rect(x + .8, iy + 4, ww - 1.6, ih - 8, g, rx=1, sw=0, extra='opacity="0.9"'))
        d.emit.append(circ(cx, cy, m * .7, d.glow(g, .35), sw=0))
    elif motif == 'fabricator':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        d.add(rect(ix + 3, iy + ih * .55, iw - 6, ih * .35, '#1a1612', rx=2, sw=1.5))
        d.add(line(ix + 3, iy + ih * .22, ix + iw - 3, iy + ih * .22, P['metal_ll'], 3.4)); d.add(rect(cx - 4, iy + ih * .16, 8, ih * .3, ramp[0], rx=1, sw=1.5))
        d.add(poly([(cx - 3, iy + ih * .46), (cx + 3, iy + ih * .46), (cx, iy + ih * .58)], P['metal_l'], sw=1.2))
        d.emit.append(circ(cx, iy + ih * .62, 2.2, '#ffffff', sw=0)); d.emit.append(circ(cx, iy + ih * .62, m * .3, d.glow('#ffb347', .9), sw=0))
        d.add(rect(cx - m * .16, iy + ih * .64, m * .32, ih * .16, P['metal_l'], sw=1.2))
    elif motif == 'magazine':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        nx, ny = max(2, int(iw / 11)), max(2, int(ih / 11))
        for a in range(nx):
            for b in range(ny):
                x = ix + iw * (a + .5) / nx; y = iy + ih * (b + .5) / ny
                d.add(circ(x, y, 4, '#1a1612', sw=1.2)); d.add(circ(x, y, 2.6, ramp[0], sw=.8)); d.add(circ(x - .6, y - .6, 1, ramp[2], sw=0))
    elif motif == 'quarters':
        panel(d.cel(P['cargo'], P['cargo_l'], P['cargo_d']))
        for a in range(2):
            for b in range(2):
                x = ix + iw * (0.08 + 0.5 * a); y = iy + ih * (0.1 + 0.48 * b)
                d.add(rect(x, y, iw * .36, ih * .32, P['cream'], rx=2, sw=1.4)); d.add(rect(x, y, iw * .12, ih * .32, st.p1, rx=2, sw=1))
        d.emit.append(circ(cx, cy, 2.2, '#ffe9b0', sw=0)); d.emit.append(circ(cx, cy, m * .5, d.glow('#ffd98a', .45), sw=0))
    elif motif == 'corridor':
        # yürüme yolu: açık zemin, ok şeritleri, yan korkuluk
        d.body = []
        d.add(rect(1, 1, W - 2, H - 2, d.cel('#8f8a84', '#a8a29a', '#77726c'), rx=2, sw=2))
        for k in range(3):
            x = W * (0.25 + 0.25 * k)
            d.add(path(f'M{f(x - 3)},{f(H * .3)} L{f(x + 3)},{f(cy)} L{f(x - 3)},{f(H * .7)}', 'none', sw=1.8, stroke=P['accent']))
        d.add(line(3, 4, W - 3, 4, P['metal_d'], 1.6)); d.add(line(3, H - 4, W - 3, H - 4, P['metal_d'], 1.6))
        d.emit.append(circ(cx, cy, 1.4, '#ffe9b0', sw=0, extra='opacity="0.5"'))
    elif motif == 'supply':
        panel(d.cel(P['cargo'], P['cargo_l'], P['cargo_d']))
        d.add(line(cx - m * .22, cy, cx + m * .22, cy, '#9be06a', 4.4)); d.add(line(cx, cy - m * .22, cx, cy + m * .22, '#9be06a', 4.4))
        d.emit.append(circ(cx, cy, m * .4, d.glow('#7fd66a', .5), sw=0))
    elif motif == 'radiator':
        d.body = []
        d.add(rect(2, 2, W - 4, H - 4, '#2a2624', rx=2, sw=2.2))
        n = max(4, int(W / 5))
        for k in range(n):
            x = 5 + k * (W - 10) / (n - 1)
            d.add(line(x, 4.5, x, H - 4.5, P['metal_ll'], 2)); d.emit.append(line(x, 6, x, H - 6, '#ff7a2a', 1, .55))
        d.emit.append(f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(W * .5)}" ry="{f(H * .5)}" fill="{d.glow("#ff7a2a", .35)}"/>')
    elif motif == 'tractor':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        d.add(rect(ix + 2, cy - ih * .28, iw * .4, ih * .56, ramp[0], rx=2, sw=1.6))
        for s in (-1, 1):
            d.add(poly([(ix + iw * .42, cy + s * ih * .3), (ix + iw - 2, cy + s * ih * .42), (ix + iw - 6, cy + s * ih * .12), (ix + iw * .42, cy + s * ih * .1)], P['metal_l'], sw=1.6))
        d.emit.append(line(ix + iw * .5, cy, ix + iw - 2, cy, g, 2.4, .9)); d.emit.append(circ(ix + iw * .8, cy, ih * .5, d.glow(g, .6), sw=0))
    elif motif == 'rocketpod':
        panel(d.cel(P['metal_d'], P['metal'], '#363331'))
        for a in range(2):
            for b in range(2):
                x = ix + iw * (0.28 + 0.44 * a); y = iy + ih * (0.28 + 0.44 * b)
                d.add(circ(x, y, m * .17, '#1a1612', sw=1.5)); d.add(circ(x, y, m * .1, ramp[0], sw=1)); d.add(circ(x - 1, y - 1, m * .04, ramp[2], sw=0))
    elif motif == 'cloak':
        panel(d.cel('#3a3438', '#5a5258', '#241c22'))
        for k in range(3):
            r = m * (0.14 + 0.1 * k); a0 = k * 1.9
            x1, y1 = cx + math.cos(a0) * r, cy + math.sin(a0) * r; x2, y2 = cx + math.cos(a0 + 3.6) * r, cy + math.sin(a0 + 3.6) * r
            pth = f'M{f(x1)},{f(y1)} A{f(r)},{f(r)} 0 1 1 {f(x2)},{f(y2)}'
            d.add(path(pth, 'none', sw=2, stroke=ramp[2])); d.emit.append(path(pth, 'none', sw=1.2, stroke=g, extra='opacity="0.8"'))
        d.emit.append(circ(cx, cy, m * .5, d.glow(g, .4), sw=0))
    elif motif == 'living':
        d.body = []
        d.add(path(plate_d(2, 2, W - 4, H - 4, st, min(W, H) * .3), d.cel(ramp[0], ramp[2], ramp[1]), sw=2.5))
        rnd = random.Random(seed)
        for k in range(4 * wc):
            x = rnd.uniform(8, W - 8); y = rnd.uniform(7, H - 7)
            pth = f'M{f(x)},{f(y)} q{f(rnd.uniform(-6, 6))},{f(rnd.uniform(-5, 5))} {f(rnd.uniform(-9, 9))},{f(rnd.uniform(-7, 7))}'
            d.add(path(pth, 'none', sw=1.6, stroke=ramp[1])); d.emit.append(path(pth, 'none', sw=1, stroke='#c8ffa0', extra='opacity="0.7"'))
    else:
        panel()
    if motif not in ('corridor', 'radiator', 'living'):
        rivets(d, [(5, 5), (W - 5, 5), (5, H - 5), (W - 5, H - 5)], r=1.1)
    damage(d, seed, [(4, 4, W - 8, H - 8)], holes=1 if wc * hc >= 4 else 0)
    return tier_trim(d, tier, unique)

def kor_cannon(st):
    """Kor topu (Ocak Hanesi): 3x2, kısa kalın namlu, içinde kor."""
    W, H = 3 * C, 2 * C; d = Doc(W, H); cy = H / 2
    d.add(path(plate_d(2, 4, W * .5, H - 8, st, 10), d.cel('#8a7a4a', '#c8b070', '#5a4e2e'), sw=2.5))
    d.add(rect(W * .4, cy - 15, W * .5, 30, d.cel(P['metal_l'], P['metal_ll'], P['metal']), rx=4, sw=2.4))
    for x in (W * .5, W * .62, W * .74):
        d.add(rect(x, cy - 17, 5, 34, '#d8a83a', sw=1.4))
    d.add(circ(W - 9, cy, 11, '#2a1a12', sw=2.4)); d.add(circ(W - 9, cy, 7, '#ff7a2a', sw=1.2))
    d.emit.append(circ(W - 9, cy, 6, '#ffe0a0', sw=0)); d.emit.append(circ(W - 9, cy, 20, d.glow('#ff7a2a', .9), sw=0))
    d.add(circ(W * .2, cy, 10, '#3a2f22', sw=2)); d.emit.append(circ(W * .2, cy, 6, '#ffb347', sw=0)); d.emit.append(circ(W * .2, cy, 16, d.glow('#ffb347', .7), sw=0))
    rivets(d, [(7, 9), (7, H - 9), (W * .46, 9), (W * .46, H - 9)])
    damage(d, 777, [(6, 6, W * .5, H - 12)], holes=1)
    return tier_trim(d, 5, True)

def _stripe(color):
    def ex(d, st):
        d.add(line(d.w * .12, d.h - 6.5, d.w * .5, d.h - 6.5, INK, 3.4)); d.add(line(d.w * .12, d.h - 6.5, d.w * .5, d.h - 6.5, color, 2))
    return ex

E1 = lambda **k: (lambda st: engine2(st, **k))
M1 = lambda **k: (lambda st: module(st, **k))
PARTS.update({
    # --- motorlar
    'engine_ion': E1(wc=1, hc=2, ramp=R_BLUE, glow='#7fd0ff', kind='ion', bells=2, tier=2, seed=301),
    'engine_vector': E1(wc=1, hc=1, ramp=R_GREEN, glow='#ffd98a', kind='vector', tier=2, seed=302),
    'engine_heavy': E1(wc=2, hc=3, ramp=R_STEEL, glow='#ff9a3a', kind='bell', bells=2, tier=2, seed=303),
    'engine_afterburner': E1(wc=2, hc=2, ramp=R_ORANGE, glow='#ffc060', kind='petal', tier=3, seed=304),
    'engine_small_t3': E1(wc=1, hc=1, ramp=R_BLUE, glow='#7fe0ff', kind='bell', tier=3, seed=305),
    'engine_medium_t3': E1(wc=2, hc=2, ramp=R_BLUE, glow='#7fe0ff', kind='bell', tier=3, seed=306),
    'engine_fusion': E1(wc=3, hc=3, ramp=R_CYAN, glow='#c8f8ff', kind='coil', tier=4, seed=307),
    'engine_plasma': E1(wc=2, hc=2, ramp=R_VIOLET, glow='#d0a8ff', kind='coil', tier=4, seed=308),
    'engine_antimatter': E1(wc=2, hc=2, ramp=R_PINK, glow='#ffb0e0', kind='sphere', tier=5, seed=309),
    'engine_titan': E1(wc=4, hc=4, ramp=R_GOLD, glow='#fff0b0', kind='coil', bells=2, tier=5, seed=310),
    'engine_mavi': E1(wc=2, hc=2, ramp=R_BLUE, glow='#a8d8ff', kind='smooth', tier=3, seed=311),
    'engine_orun': E1(wc=2, hc=2, ramp=R_TEAL, glow='#7fffd8', kind='crystal', tier=4, seed=312),
    'engine_kul': E1(wc=2, hc=2, ramp=R_ASH, glow='#ff8ac0', kind='cowl', tier=4, seed=313),
    'skip_drive': E1(wc=2, hc=2, ramp=R_GOLD, glow='#fff0b0', kind='ring', tier=5, unique=True, seed=314),
    'solar_sail': E1(wc=2, hc=2, ramp=R_GOLD, glow='#fff8d0', kind='ion', bells=1, tier=3, unique=True, seed=315),
    'drift_engine': E1(wc=2, hc=2, ramp=R_CYAN, glow='#a0ffe8', kind='smooth', tier=4, unique=True, seed=316),
    'comet_drive': E1(wc=3, hc=3, ramp=R_WHITE, glow='#d8f0ff', kind='petal', tier=5, unique=True, seed=317),
    'corsair_engine': E1(wc=2, hc=2, ramp=R_RED, glow='#ff7a5a', kind='petal', tier=5, unique=True, seed=318),
    # --- rol modülleri
    'drill_heavy': M1(wc=2, hc=2, ramp=R_VIOLET, motif='drill', tier=3, seed=401),
    'prospector': M1(wc=1, hc=1, ramp=R_VIOLET, motif='prospect', tier=2, seed=402),
    'refinery': M1(wc=2, hc=2, ramp=R_ORANGE, motif='refinery', tier=3, seed=403),
    'ore_hold': M1(wc=3, hc=2, ramp=R_ORANGE, motif='ore', tier=2, seed=404),
    'archaeology_kit': M1(wc=2, hc=1, ramp=R_GOLD, motif='archaeology', tier=2, seed=405),
    'survey_scanner': M1(wc=1, hc=1, ramp=R_BLUE, motif='survey', tier=2, seed=406),
    'probe_launcher': M1(wc=2, hc=1, ramp=R_CYAN, motif='probe', tier=3, seed=407),
    'xeno_decoder': M1(wc=1, hc=1, ramp=R_TEAL, motif='xeno', tier=3, seed=408),
    'analysis_lab': M1(wc=2, hc=2, ramp=R_CYAN, motif='lab', tier=4, seed=409),
    'research_lab': M1(wc=2, hc=1, ramp=R_CYAN, motif='lab', tier=1, seed=410),
    'market_link': M1(wc=1, hc=1, ramp=R_GOLD, motif='market', tier=2, seed=411),
    'smuggler_hold': M1(wc=2, hc=1, ramp=R_ASH, motif='smuggler', tier=3, seed=412),
    'repair_bay': M1(wc=2, hc=2, ramp=R_GREEN, motif='repairbay', tier=3, seed=413),
    'capacitor': M1(wc=1, hc=2, ramp=R_CYAN, motif='capacitor', tier=2, seed=414),
    'capacitor_large': M1(wc=2, hc=2, ramp=R_CYAN, motif='capacitor', tier=3, seed=415),
    'fabricator': M1(wc=2, hc=2, ramp=R_ORANGE, motif='fabricator', tier=3, seed=416),
    'missile_magazine': M1(wc=2, hc=2, ramp=R_RED, motif='magazine', tier=2, seed=417),
    'quarters': M1(wc=2, hc=2, ramp=R_STEEL, motif='quarters', tier=1, seed=418),
    'corridor': M1(wc=1, hc=1, ramp=R_STEEL, motif='corridor', tier=1, seed=419),
    'supply_bay': M1(wc=1, hc=1, ramp=R_GREEN, motif='supply', tier=2, seed=420),
    'radiator': M1(wc=1, hc=1, ramp=R_ORANGE, motif='radiator', tier=1, seed=421),
    'radiator_large': M1(wc=2, hc=1, ramp=R_ORANGE, motif='radiator', tier=3, seed=422),
    'tractor_beam': M1(wc=2, hc=1, ramp=R_GOLD, motif='tractor', tier=2, seed=423),
    'rocket_pod': M1(wc=1, hc=1, ramp=R_RED, motif='rocketpod', tier=1, seed=424),
    'dust_cloak': M1(wc=1, hc=1, ramp=R_ASH, motif='cloak', tier=5, unique=True, seed=425),
    'phase_cloak': M1(wc=1, hc=1, ramp=R_VIOLET, motif='cloak', tier=5, unique=True, seed=426),
    'living_hull': M1(wc=2, hc=1, ramp=R_GREEN, motif='living', tier=5, unique=True, seed=427),
    'cargo_bay_t3': variant(part_cargo, 3, R_BLUE, 'cargo'),
    'kor_cannon': kor_cannon,
    # --- kademe varyantları: aynı silah ailesi, kademe rengi ve işaretleri
    'mining_laser_t2': variant(part_mining_laser, 2, R_GREEN, 'mining'),
    'mining_laser_t4': variant(part_mining_laser, 4, R_PINK, 'mining', extra=_stripe('#ffd45a')),
    'cannon_t2': variant(part_cannon, 2, R_ORANGE, extra=_stripe('#7fd66a')),
    'cannon_t3': variant(part_cannon, 3, R_BLUE, extra=_stripe('#5ab8ff')),
    'flak_t3': variant(part_flak, 3, R_BLUE),
    'laser_t2': variant(part_laser, 2, R_GREEN), 'laser_t3': variant(part_laser, 3, R_BLUE), 'laser_t4': variant(part_laser, 4, R_VIOLET),
    'missile_t3': variant(part_missile_rack, 3, R_BLUE), 'missile_t4': variant(part_missile_rack, 4, R_VIOLET), 'missile_t5': variant(part_missile_rack, 5, R_GOLD),
    'plasma_t4': variant(part_void_lance, 4, R_GREEN, 'mining', also=[('weapon', R_GREEN)]),
    'pd_heavy': variant(part_point_defense, 3, R_BLUE),
    'turret_light_t3': variant(part_turret_light, 3, R_BLUE), 'turret_t4': variant(part_turret, 4, R_VIOLET),
    'turret_plasma': variant(part_turret_heavy, 4, R_GREEN), 'turret_nova': variant(part_turret_heavy, 5, R_GOLD),
    'armor_nanite': variant(part_armor_reactive, 3, R_GREEN, 'armor'), 'armor_t5': variant(part_armor_reactive, 5, R_GOLD, 'armor'),
    'armor_wide_t4': variant(lambda st: part_armor(st, 2), 4, R_VIOLET, 'armor'),
    'shield_t2': variant(part_shield, 2, R_GREEN, 'shield'), 'shield_t3': variant(part_shield, 3, R_BLUE, 'shield'), 'shield_t4': variant(part_shield, 4, R_VIOLET, 'shield'),
    'reactor_fusion': variant(part_reactor_large, 4, R_CYAN, 'reactor'),
    'repair_beam_t4': variant(part_repair_beam, 4, R_VIOLET),
    # --- benzersiz parçalar: altın köşeli, kendi rengi
    'admiral_bridge': variant(part_bridge, 5, R_GOLD, unique=True, size=(2, 1)),
    'ancient_core': variant(part_reactor, 5, R_GOLD, 'reactor', unique=True, size=(2, 2)),
    'ark_reactor': variant(part_reactor, 4, R_CYAN, 'reactor', unique=True, size=(2, 1)),
    'chrono_reactor': variant(part_reactor, 5, R_VIOLET, 'reactor', unique=True, size=(2, 2)),
    'titan_reactor': variant(part_reactor_large, 5, R_ORANGE, 'reactor', unique=True),
    'beacon_core': variant(part_scanner_long, 4, R_GOLD, unique=True), 'choir_array': variant(part_scanner_long, 5, R_TEAL, unique=True),
    'whisper_array': variant(part_scanner_long, 5, R_ASH, unique=True), 'siren_beacon': variant(part_ecm_suite, 4, R_PINK, unique=True),
    'comet_armor': variant(lambda st: part_armor(st, 1), 5, R_WHITE, 'armor', unique=True),
    'titan_plate': variant(lambda st: part_armor(st, 2), 5, R_ORANGE, 'armor', unique=True),
    'phoenix_plating': variant(part_armor_reactive, 5, R_ORANGE, 'armor', unique=True), 'vault_plating': variant(part_armor_reactive, 5, R_STEEL, 'armor', unique=True),
    'eater_shield': variant(part_shield, 5, R_PINK, 'shield', unique=True), 'mirror_shield': variant(part_shield, 5, R_WHITE, 'shield', unique=True),
    'tide_shield': variant(part_shield, 5, R_BLUE, 'shield', unique=True), 'shield_projector': variant(part_shield, 5, R_GOLD, 'shield', unique=True),
    'frost_lance': variant(part_cannon, 4, R_CYAN, unique=True), 'graviton_cannon': variant(part_cannon, 5, R_VIOLET, unique=True),
    'warlord_cannon': variant(part_cannon, 5, R_RED, unique=True, extra=_stripe('#ffd45a')),
    'hoard_cannon': variant(part_turret, 5, R_GOLD, unique=True), 'reef_turret': variant(part_turret, 4, R_TEAL, unique=True), 'storm_turret': variant(part_turret, 5, R_BLUE, unique=True),
    'leviathan_maw': variant(part_void_lance, 5, R_RED, 'mining', unique=True), 'warden_lance': variant(part_void_lance, 5, R_GOLD, 'mining', unique=True),
    'pulsar_lance': variant(part_laser, 5, R_CYAN, unique=True, size=(3, 1)),
    'nanite_beam': variant(part_repair_beam, 5, R_GREEN, unique=True),
    'mavi_beam': variant(part_laser, 3, R_BLUE, also=[('metal', ('#c8ccd4', '#9aa0aa', '#e8ecf2'))]),
    'orun_chime': variant(part_void_lance, 4, R_TEAL, 'mining', also=[('weapon', R_TEAL)]),
    'kul_dust': variant(part_flak, 4, R_ASH, also=[('metal', ('#5a5258', '#3a3438', '#8a8088'))]),
    # Örgü (robot ağı): grafit gövde, soğuk beyaz ışık
    'orgu_pulse': variant(part_cannon, 2, R_WHITE, size=(1, 1), also=[('metal', ('#24262a', '#141518', '#3c4046'))]),
    'orgu_lance': variant(part_turret, 4, R_WHITE, also=[('metal', ('#24262a', '#141518', '#3c4046'))]),
    'engine_orgu': E1(wc=1, hc=1, ramp=('#e0e0da', '#a8a8a2', '#ffffff'), glow='#ff6a58', kind='ring', tier=3, seed=401),
    'hive_hangar': variant(part_hangar, 5, R_ORANGE, unique=True), 'swarm_bay': variant(part_hangar, 5, R_TEAL, unique=True),
})

import raceparts  # v0.57: büyük parçalar, taret simgeleri, ikincil motorlar (ırka göre biçim)

def write(rel, doc):
    key = rel[:-4] if rel.endswith('.svg') else rel
    if key in KORU:
        print('  korundu:', rel); return
    p = os.path.join(ROOT, 'art', 'source', rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, 'w', encoding='utf-8') as fh:
        fh.write(doc.render())

def main():
    default = 'kehribar'
    if '--default' in sys.argv:
        default = sys.argv[sys.argv.index('--default') + 1]
    n = 0
    P0 = dict(P)
    for key, st in STYLES.items():
        P.clear(); P.update(P0)
        if key == 'orgu': P.update(P_ORGU)
        P.update(getattr(st, 'hullpal', {}))
        base = '' if key == default else f'variants/{key}/'
        if '--only-icons' in sys.argv: break
        for hid, fn in HULLS.items():
            if '--only-hulls' in sys.argv and '--hull' in sys.argv and hid != sys.argv[sys.argv.index('--hull') + 1]: continue
            if '--only-parts' in sys.argv: continue
            d = fn(st)
            if hid == 'hull_scout' and key not in ALIEN_SILHOUETTE: dress(d, st, 5)
            if getattr(st, 'crystal', False) and hid in ('hull_scout', 'hull_hauler') and key not in ALIEN_SILHOUETTE:
                w, h = d.w, d.h  # özel çizimli gövdeler: basit eşkenar dörtgen çevreden dikenler
                crystal_spines(d, [(w * .1, h * .3), (w * .3, h * .08), (w * .7, h * .08), (w * .92, h * .5), (w * .7, h * .92), (w * .3, h * .92), (w * .1, h * .7), (w * .05, h * .5)], w / 2, h / 2, 5, st.crystal)
            write(f'{base}hulls/{hid}.svg', d); n += 1
        P.clear(); P.update(P0)
        if key == 'orgu': P.update(P_ORGU)
        if '--only-hulls' in sys.argv: continue
        P.update(getattr(st, 'partpal', {}))
        for pid, fn in PARTS.items():
            write(f'{base}parts/{pid}.svg', fn(st)); n += 1
    P.clear(); P.update(P0)
    if '--only-hulls' in sys.argv or '--only-parts' in sys.argv: print(n, 'SVG yazıldı'); return
    if '--only-icons' in sys.argv:
        for kind, name in ICONS: write(f'icons/{kind}_{name}.svg', icon(kind, name))
        print('ikonlar yazıldı'); return
    write('hulls/hull_nest.svg', hull_nest()); n += 1
    for k in ('trade', 'mining', 'forge', 'farm', 'frontier', 'refinery', 'factory', 'alien'):
        write(f'stations/station_{k}.svg', station(k)); n += 1
    for k in ('rock', 'ice', 'gas', 'ocean', 'lava', 'desert'):
        write(f'planets/planet_{k}.svg', planet(k)); n += 1
    write('gates/gate_ring.svg', gate()); n += 1
    for kind, name in ICONS:
        write(f'icons/{kind}_{name}.svg', icon(kind, name)); n += 1
    print(f'{n} SVG yazıldı (varsayılan şekil dili: {default}).')

if __name__ == '__main__':
    main()
