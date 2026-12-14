"""Enkaz parçaları, 2. tur: yırtık/bükük sac, açık iskelet, kopuk boru-kablo, is ve dar kızgın kenar.
Kullanım: python wrecklib.py [id ...]   (ortam: S, SMP, OUT5B)
Çıktı: <OUT5B>/wrecks/wreck_NN@2x.png, _n@2x, _emit@2x
"""
import math
import os
import random
import sys

import bpy
import bmesh

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lib2
import partlib
from lib2 import MB, glass_mat, glow_mat, hs_mat, pipe, tapered
from partlib import M

pi = math.pi
OUT = os.environ.get('OUT5B', '/tmp/bl/out5b')
RES = float(os.environ.get('WRES', 0.03))


# ------------------------------------------------------------------ gürültü / sdf

def _h(ix, iy, s):
    n = (ix * 374761393 + iy * 668265263 + s * 1442695041) & 0xffffffff
    n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff
    return ((n ^ (n >> 16)) & 0xffff) / 65535.0


def vn(x, y, s=0):
    ix, iy = math.floor(x), math.floor(y)
    fx, fy = x - ix, y - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a, b, c, d = _h(ix, iy, s), _h(ix + 1, iy, s), _h(ix, iy + 1, s), _h(ix + 1, iy + 1, s)
    return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy


def fbm(x, y, s=0, o=3):
    v, a, t = 0.0, 0.5, 0.0
    for i in range(o):
        v += a * vn(x, y, s + i * 17)
        t += a
        x, y, a = x * 2.03, y * 2.03, a * 0.5
    return v / t * 2 - 1  # -1..1


def sd_poly(pts):
    n = len(pts)

    def f(x, y):
        d = 1e9
        ins = False
        j = n - 1
        for i in range(n):
            ax, ay = pts[i]
            bx, by = pts[j]
            ex, ey = bx - ax, by - ay
            wx, wy = x - ax, y - ay
            t = max(0.0, min(1.0, (wx * ex + wy * ey) / (ex * ex + ey * ey + 1e-12)))
            dx, dy = wx - ex * t, wy - ey * t
            d = min(d, dx * dx + dy * dy)
            if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay + 1e-12) + ax:
                ins = not ins
            j = i
        d = math.sqrt(d)
        return -d if ins else d
    return f


def sd_circle(cx, cy, r):
    return lambda x, y: math.hypot(x - cx, y - cy) - r


def sd_ring(cx, cy, r0, r1):
    return lambda x, y: max(r0 - math.hypot(x - cx, y - cy), math.hypot(x - cx, y - cy) - r1)


def sd_box(cx, cy, sx, sy, a=0.0):
    ca, sa = math.cos(-a), math.sin(-a)

    def f(x, y):
        px, py = x - cx, y - cy
        qx, qy = abs(px * ca - py * sa) - sx / 2, abs(px * sa + py * ca) - sy / 2
        return math.hypot(max(qx, 0), max(qy, 0)) + min(max(qx, qy), 0)
    return f


def torn(sd, seed, amp=0.09, f=5.0, holes=(), bites=()):
    """sd'yi pürüzlü yırtık kenara çevirir; holes: (x,y,r) isabet delikleri; bites: sd fonksiyonları (koparılmış bölge)."""
    def g(x, y):
        d = sd(x, y) + amp * 2.2 * fbm(x * 1.3, y * 1.3, seed + 3, 2) + amp * fbm(x * f, y * f, seed) + amp * 0.5 * fbm(x * f * 3.1, y * f * 3.1, seed + 5, 2)
        for hx, hy, r in holes:
            a = math.atan2(y - hy, x - hx)
            rr = r * (1 + 0.28 * math.sin(a * 5 + hx * 9) + 0.18 * math.sin(a * 9 + hy * 7))
            d = max(d, rr - math.hypot(x - hx, y - hy))
        for b in bites:
            d = max(d, -(b(x, y) + amp * 1.2 * fbm(x * f * 1.3, y * f * 1.3, seed + 31)))
        return d
    return g


# ------------------------------------------------------------------ malzeme

def mats():
    m = {}
    m['soot'] = M('w2_soot', lambda: hs_mat('w2_soot', '#2b2420', var=0.3, wear='#5a4e44', wear_amt=0.5, grime='#070606', grime_amt=1.8, rough=0.95, metal=0.1, dmg=False))
    m['burnt'] = M('w2_burnt', lambda: hs_mat('w2_burnt', '#6a5a4a', var=0.3, wear='#a8957c', wear_amt=0.9, grime='#0e0b09', grime_amt=2.2, rough=0.85, metal=0.3, dmg=False))
    m['steel'] = M('w2_steel', lambda: hs_mat('w2_steel', '#7c746a', var=0.2, wear='#b8ac9c', wear_amt=1.2, grime='#141110', grime_amt=1.8, rough=0.6, metal=0.7, dmg=False))
    m['rib'] = M('w2_rib', lambda: hs_mat('w2_rib', '#4a423b', var=0.2, wear='#8c8072', wear_amt=1.0, grime='#0a0908', grime_amt=1.6, rough=0.7, metal=0.6, dmg=False))
    m['paint'] = M('w2_paint', lambda: hs_mat('w2_paint', '#a87a30', var=0.3, wear='#d0ac6a', wear_amt=1.4, grime='#15100c', grime_amt=2.6, rough=0.8, metal=0.2, dmg=False))
    m['paintw'] = M('w2_paintw', lambda: hs_mat('w2_paintw', '#a8a090', var=0.3, wear='#b8b0a0', wear_amt=1.0, grime='#15100c', grime_amt=2.6, rough=0.8, metal=0.1, dmg=False))
    m['paintr'] = M('w2_paintr', lambda: hs_mat('w2_paintr', '#8e4028', var=0.3, wear='#a86a4a', wear_amt=1.0, grime='#15100c', grime_amt=2.6, rough=0.8, metal=0.1, dmg=False))
    m['cargo'] = M('w2_cargo', lambda: hs_mat('w2_cargo', '#3e6a78', var=0.3, wear='#6a8a92', wear_amt=1.0, grime='#0e0b09', grime_amt=2.4, rough=0.8, metal=0.2, dmg=False))
    m['dark'] = M('w2_dark', lambda: hs_mat('w2_dark', '#0d0b0a', var=0.1, wear='#2a2420', wear_amt=0.3, grime_amt=0.4, rough=0.95, metal=0.0, dmg=False))
    m['cable'] = M('w2_cable', lambda: hs_mat('w2_cable', '#15120f', var=0.2, wear='#5a4a3a', wear_amt=0.4, grime_amt=0.6, rough=0.8, metal=0.0, dmg=False))
    m['copper'] = M('w2_copper', lambda: hs_mat('w2_copper', '#7a4a2a', var=0.25, wear='#c88a5a', wear_amt=1.2, grime='#141110', grime_amt=1.6, rough=0.5, metal=0.8, dmg=False))
    m['hot'] = M('w2_hot', lambda: glow_mat('w2_hot', '#ff5a10', 3.5, '#4a1406'))
    m['hot2'] = M('w2_hot2', lambda: glow_mat('w2_hot2', '#ffb040', 6.0, '#6a2a08'))
    m['ember'] = M('w2_ember', lambda: glow_mat('w2_ember', '#8a1c08', 0.8, '#2a0c06'))
    m['glass'] = M('w2_glass', lambda: glass_mat('w2_glass', '#1c2a32', '#5a8aa0', 0.25))
    return m


class W:
    """Bir enkaz parçası kurucu: sac katmanları + MB kovaları."""

    def __init__(self, seed):
        self.m = mats()
        self.rng = random.Random(seed)
        self.seed = seed
        self.b = {}

    def mb(self, key, bev=0.015):
        k = '%s@%g' % (key, bev)
        if k not in self.b:
            self.b[k] = MB('w_' + k, self.m[key], bev, 2)
        return self.b[k]

    def finish(self):
        for v in self.b.values():
            v.finish()

    # --- sac: ızgaradan yırtık levha
    def sheet(self, sd, zf, box, thick=0.045, base='burnt', soot=0.55, paint=None, paint_sd=None, paint_amt=0.5,
              hot=0.45, hot_sd=None, lines=None, res=None):
        """sd<0 içi. zf(x,y,d)->z. soot: is oranı (0-1). paint: malzeme adı, paint_sd bölgesi.
        hot: kızgın kenar olasılık eşiği (0 kapalı), hot_sd: yalnız bu bölgede. lines(x,y)->bool panel dikişi."""
        res = res or RES
        x0, y0, x1, y1 = box
        nx, ny = int((x1 - x0) / res) + 1, int((y1 - y0) / res) + 1
        sd_c = {}

        def D(i, j):
            k = (i, j)
            if k not in sd_c:
                sd_c[k] = sd(x0 + i * res, y0 + j * res)
            return sd_c[k]
        bms = {}
        vcache = {}

        def bm_of(key):
            if key not in bms:
                bms[key] = bmesh.new()
            return bms[key]

        def vert(key, i, j, dz):
            k = (key, i, j, dz)
            v = vcache.get(k)
            if v is None:
                x, y = x0 + i * res, y0 + j * res
                v = bm_of(key).verts.new((x, y, zf(x, y, D(i, j)) + dz))
                vcache[k] = v
            return v
        s = self.seed
        for i in range(nx - 1):
            for j in range(ny - 1):
                d = (D(i, j) + D(i + 1, j) + D(i, j + 1) + D(i + 1, j + 1)) / 4
                if d >= 0:
                    continue
                x, y = x0 + (i + 0.5) * res, y0 + (j + 0.5) * res
                edge = max(0.0, 1 + d / 0.22)  # kenara yakınlık 0..1
                sn = fbm(x * 2.2, y * 2.2, s + 40) * 0.5 + 0.5
                key = 'soot' if sn + edge * 0.3 > 1 - soot + 0.42 else base
                if d < -0.06 and abs(fbm(x * 1.9, y * 1.9, s + 90, 2)) < 0.022:
                    key = 'dark'  # kırışık/çatlak hattı
                if lines and lines(x, y) and fbm(x * 0.9, y * 0.9, s + 95, 2) > -0.12:
                    key = 'dark'
                bm_of(key).faces.new([vert(key, i, j, 0), vert(key, i + 1, j, 0), vert(key, i + 1, j + 1, 0), vert(key, i, j + 1, 0)])
                if paint and d < -0.05 and key != 'dark' and (paint_sd is None or paint_sd(x, y) < 0):
                    pn = fbm(x * 3.0, y * 3.0, s + 60) * 0.5 + 0.5 - edge * 0.3 + 0.25 * fbm(x * 11, y * 11, s + 61, 2)
                    if pn > 1 - paint_amt:
                        pk = 'P' + paint
                        bm_of(pk).faces.new([vert(pk, i, j, 0.014), vert(pk, i + 1, j, 0.014), vert(pk, i + 1, j + 1, 0.014), vert(pk, i, j + 1, 0.014)])
                if hot and d > -res * 1.3 and (hot_sd is None or hot_sd(x, y) < 0):
                    hn = fbm(x * 1.6, y * 1.6, s + 80) * 0.5 + 0.5
                    if hn > 1 - hot * 0.6:
                        hk = 'Hhot2' if hn > 1 - hot * 0.25 else 'Hhot'
                        bm_of(hk).faces.new([vert(hk, i, j, 0.03), vert(hk, i + 1, j, 0.03), vert(hk, i + 1, j + 1, 0.03), vert(hk, i, j + 1, 0.03)])
        for key, bm in bms.items():
            mk = key[1:] if key[0] in 'PH' else key
            me = bpy.data.meshes.new('sh_' + key)
            bm.normal_update()
            bm.to_mesh(me)
            bm.free()
            for p in me.polygons:
                p.use_smooth = True
            ob = bpy.data.objects.new('sh_' + key, me)
            bpy.context.collection.objects.link(ob)
            ob.data.materials.append(self.m[mk])
            if key[0] != 'H':
                md = ob.modifiers.new('sol', 'SOLIDIFY')
                md.thickness = thick if key[0] != 'P' else 0.012
                md.offset = -1

    # --- yardımcılar
    def cable(self, p0, a, L, n=1, key='cable', r=0.018, sag=0.25, z=0.12):
        for k in range(n):
            aa = a + self.rng.uniform(-0.5, 0.5)
            ll = L * self.rng.uniform(0.6, 1.1)
            s = self.rng.choice((-1, 1)) * sag * self.rng.uniform(0.4, 1)
            ox, oy = -math.sin(a) * (k - (n - 1) / 2) * 0.05, math.cos(a) * (k - (n - 1) / 2) * 0.05
            pts = []
            for t in (0, 0.35, 0.7, 1.0):
                px = p0[0] + ox + math.cos(aa) * ll * t - math.sin(aa) * s * math.sin(t * pi * 0.9) * ll
                py = p0[1] + oy + math.sin(aa) * ll * t + math.cos(aa) * s * math.sin(t * pi * 0.9) * ll
                pts.append((px, py, z + 0.05 * math.sin(t * 5 + k)))
            pipe('cb', pts, r, self.m[key], 3)
            if key == 'cable' and self.rng.random() < 0.6:  # sıyrılmış bakır uç
                e, q = pts[-1], pts[-2]
                dx, dy = e[0] - q[0], e[1] - q[1]
                dl = math.hypot(dx, dy) or 1
                pipe('cu', [e, (e[0] + dx / dl * 0.07, e[1] + dy / dl * 0.07, e[2])], r * 0.6, self.m['copper'], 2)

    def tube(self, pts, r, key='rib', z=None):
        if z is not None:
            pts = [(p[0], p[1], z) for p in pts]
        return pipe('tb', pts, r, self.m[key], 4)

    def snapped(self, p0, a, L, r=0.04, key='steel', z=0.14, bend=0.5):
        """Kopmuş, ucu bükülmüş boru/kiriş."""
        a2 = a + self.rng.uniform(-bend, bend)
        p1 = (p0[0] + math.cos(a) * L * 0.6, p0[1] + math.sin(a) * L * 0.6, z + 0.03)
        p2 = (p1[0] + math.cos(a2) * L * 0.4, p1[1] + math.sin(a2) * L * 0.4, z + self.rng.uniform(-0.04, 0.1))
        pipe('sn', [(p0[0], p0[1], z), p1, p2], r, self.m[key], 4)
        return p2

    def glowdot(self, x, y, z, r=0.035, key='hot'):
        self.mb(key, 0.0).sphere(x, y, z, r, u=8, v=5)

    def debris(self, w, h, n, keep=None):
        """Parçanın çevresinde küçük kıvrık kırıntılar."""
        for i in range(n):
            a = self.rng.uniform(0, 2 * pi)
            x = (w / 2 - 0.22) * math.cos(a) * self.rng.uniform(0.8, 1.0)
            y = (h / 2 - 0.22) * math.sin(a) * self.rng.uniform(0.8, 1.0)
            if keep and keep(x, y) < 0.06:
                continue
            r = self.rng.uniform(0.04, 0.1)
            k = self.rng.randint(4, 6)
            pts = [(r * self.rng.uniform(0.4, 1.3) * math.cos(j * 2 * pi / k + a), r * self.rng.uniform(0.4, 1.3) * math.sin(j * 2 * pi / k + a)) for j in range(k)]
            self.mb(self.rng.choice(('soot', 'burnt', 'steel')), 0.006).prism(pts, 0.06, 0.06 + self.rng.uniform(0.02, 0.06), ox=x, oy=y)


def crumple(seed, base=0.2, amp=0.1, f=1.6, curl=0.16, dents=()):
    """Buruşuk sac yükseklik işlevi; kenarlar yukarı kıvrılır, dents: (x,y,r,derinlik)."""
    def zf(x, y, d):
        z = base + amp * fbm(x * f, y * f, seed + 7) + amp * 0.35 * fbm(x * f * 3.3, y * f * 3.3, seed + 9, 2)
        e = max(0.0, 1 + d / 0.2)
        z += curl * e * e * (0.4 + 0.6 * (fbm(x * 2.5, y * 2.5, seed + 11) * 0.5 + 0.5))
        for dx, dy, r, dep in dents:
            q = ((x - dx) ** 2 + (y - dy) ** 2) / (r * r)
            z -= dep * math.exp(-q * 2.0)
        return z
    return zf


def grid_lines(step, ox=0.0, oy=0.0, wd=0.03, a=0.0):
    ca, sa = math.cos(-a), math.sin(-a)

    def f(x, y):
        u, v = x * ca - y * sa, x * sa + y * ca
        return ((u - ox) % step) < wd or ((v - oy) % step) < wd
    return f


# ------------------------------------------------------------------ parçalar

def w01_nose(seed=501, w=3, h=2):
    """Burun zırhı: sivri kama, ortadan yarılmış, ucu ezik."""
    def f():
        k = W(seed)
        tip = [(-1.2, -0.72), (0.2, -0.78), (1.25, -0.12), (1.3, 0.1), (0.35, 0.74), (-1.15, 0.62), (-0.9, 0.0)]
        crack = sd_poly([(-1.3, -0.12), (0.2, -0.06), (0.75, 0.02), (0.2, 0.1), (-1.3, 0.2)])
        back = sd_box(-1.35, 0.35, 0.7, 0.5, 0.3)
        sd = torn(sd_poly(tip), seed, 0.07, 4.5, holes=((0.35, -0.38, 0.11), (-0.35, 0.42, 0.08), (0.62, 0.3, 0.06)), bites=(crack, back))
        # altta kaburgalar: yarıktan görünür
        for i in range(5):
            x = -0.95 + i * 0.38
            k.tube([(x, -0.5, 0.1), (x + 0.04, 0.0, 0.14), (x - 0.03, 0.5, 0.1)], 0.035, 'rib')
        k.tube([(-1.15, 0.03, 0.12), (0.0, 0.0, 0.14), (0.95, 0.0, 0.1)], 0.05, 'steel')
        zf = crumple(seed, 0.2, 0.05, 1.4, 0.2, dents=((0.95, 0.0, 0.4, 0.1), (0.35, -0.38, 0.25, 0.06)))
        k.sheet(sd, zf, (-1.4, -0.9, 1.4, 0.9), paint='paint', paint_sd=sd_box(0.55, 0.0, 1.3, 1.4), paint_amt=0.5,
                lines=grid_lines(0.62, 0.1, 0.33, 0.028), hot=0.4, hot_sd=sd_box(-0.3, 0.05, 2.2, 0.5))
        k.cable((-0.9, 0.3), 2.6, 0.45, 2)
        k.snapped((-1.0, -0.2), pi + 0.2, 0.3, 0.03)
        k.debris(w, h, 4, sd)
        k.finish()
    return f


def w02_keel(seed=502, w=4, h=2):
    """Omurga kirişi: bükülmüş kafes kiriş, bir ucunda güverte sacı artığı, sarkık kablolar."""
    def f():
        k = W(seed)
        A, B, C = (-1.7, -0.35), (0.1, 0.12), (1.7, -0.3)
        for s in (-1, 1):
            o = 0.2 * s
            k.tube([(A[0], A[1] + o, 0.2), (-0.8, -0.1 + o * 1.1, 0.24), (B[0], B[1] + o, 0.2), (0.9, 0.0 + o * 0.8, 0.22), (C[0] - (0.25 if s > 0 else 0), C[1] + o * 0.6, 0.16)], 0.055, 'steel')
        n = 9
        for i in range(n):
            t0, t1 = i / n, (i + 1) / n
            if i in (5,):
                continue  # kopmuş çapraz
            px = lambda t: A[0] + (C[0] - A[0]) * t
            py = lambda t: (A[1] + (B[1] - A[1]) * t * 2) if t < 0.5 else (B[1] + (C[1] - B[1]) * (t - 0.5) * 2)
            s = 1 if i % 2 else -1
            k.tube([(px(t0), py(t0) + 0.2 * s, 0.2), (px(t1), py(t1) - 0.2 * s, 0.2)], 0.028, 'rib')
        # bağlantı bloğu (ezilmiş)
        sdb = torn(sd_box(B[0], B[1], 0.55, 0.62, 0.15), seed + 1, 0.05, 6)
        k.sheet(sdb, crumple(seed + 1, 0.27, 0.05, 2.5, 0.08), (-0.4, -0.4, 0.6, 0.6), base='burnt', soot=0.5, paint='paint', paint_amt=0.45, hot=0.0)
        # güverte artığı
        sdd = torn(sd_poly([(-1.75, 0.05), (-0.75, 0.2), (-0.55, 0.75), (-1.5, 0.78)]), seed + 2, 0.08, 5, holes=((-1.15, 0.5, 0.09),))
        k.sheet(sdd, crumple(seed + 2, 0.24, 0.06, 2.0, 0.18), (-1.85, -0.1, -0.4, 0.9), soot=0.6, paint='paintw', paint_amt=0.35, lines=grid_lines(0.4, 0.1, 0.1, 0.028, 0.15), hot=0.5)
        for p, a in ((C, -0.3), ((C[0], C[1] + 0.12), 0.4), (A, pi), ((A[0], A[1] + 0.2), pi - 0.4)):
            e = k.snapped(p, a, 0.2, 0.04, 'steel', 0.19, 0.9)
            k.glowdot(e[0], e[1], e[2] + 0.02, 0.03)
        k.cable((0.9, 0.1), -1.2, 0.6, 3)
        k.cable((-0.6, -0.25), -1.9, 0.4, 2)
        k.debris(w, h, 4)
        k.finish()
    return f


def w03_engine(seed=503, w=3, h=3):
    """Motor bloğu: çatlamış çan, parçalanmış gövde kabuğu, kopuk yakıt hatları."""
    def f():
        k = W(seed)
        # çan (yarısı kopmuş halka)
        bite = sd_poly([(-1.5, 0.1), (-0.2, 0.25), (-1.4, 1.4)])
        sdr = torn(sd_ring(-0.55, 0.0, 0.42, 0.78), seed, 0.05, 5, bites=(bite, sd_box(-0.9, -0.75, 0.25, 0.5, 0.5)))
        def zr(x, y, d):
            r = math.hypot(x + 0.55, y)
            return 0.12 + (r - 0.42) * 0.55 + 0.04 * fbm(x * 3, y * 3, seed)
        k.sheet(sdr, zr, (-1.4, -0.85, 0.3, 0.85), base='steel', soot=0.7, hot=0.5)
        k.mb('dark', 0.0).cyl(-0.55, 0.0, 0.44, 0.04, 0.1, 18)
        k.mb('ember', 0.0).cyl(-0.55, 0.0, 0.2, 0.1, 0.13, 10)
        for a in (0.4, 1.3, 2.4, 3.6, 4.6, 5.5):
            k.tube([(-0.55 + 0.22 * math.cos(a), 0.22 * math.sin(a), 0.11), (-0.55 + 0.42 * math.cos(a), 0.42 * math.sin(a), 0.12)], 0.022, 'rib')
        # blok
        k.mb('rib', 0.03).cbox(0.45, 0.0, 0.9, 1.0, 0.08, 0.3, 0.12)
        k.mb('steel', 0.02).cyl(0.2, 0.0, 0.36, 0.3, 0.36, 12)
        # yırtık kaporta
        sdc = torn(sd_poly([(-0.05, -0.75), (1.0, -0.85), (1.2, -0.1), (1.05, 0.9), (0.3, 0.75), (0.5, 0.1)]), seed + 3, 0.09, 4.5,
                   holes=((0.85, 0.45, 0.12), (0.8, -0.5, 0.07)), bites=(sd_box(0.35, -0.15, 0.5, 0.55, 0.2),))
        k.sheet(sdc, crumple(seed + 3, 0.38, 0.07, 1.8, 0.2, dents=((0.9, 0.0, 0.4, 0.08),)), (-0.2, -1.0, 1.35, 1.05),
                paint='paint', paint_sd=sd_box(0.95, -0.4, 0.5, 0.8), paint_amt=0.45, lines=grid_lines(0.5, 0.2, 0.25, 0.028), hot=0.4)
        # yakıt hatları
        k.tube([(0.2, 0.55, 0.22), (-0.1, 0.9, 0.25), (-0.55, 1.05, 0.2)], 0.045, 'copper')
        e = k.snapped((0.3, -0.6, ), -2.2, 0.5, 0.04, 'copper', 0.22)
        k.glowdot(e[0], e[1], e[2], 0.03, 'hot')
        k.cable((0.9, 0.85), 1.3, 0.35, 2)
        k.debris(w, h, 5)
        k.finish()
    return f


def w04_ribs(seed=504, w=4, h=3):
    """İskelet: omurga + kaburgalar, bazıları kırık; üstünde asılı deri parçaları."""
    def f():
        k = W(seed)
        k.tube([(-1.7, -0.1, 0.2), (-0.6, 0.08, 0.24), (0.5, -0.05, 0.22), (1.7, 0.2, 0.18)], 0.075, 'steel')
        k.tube([(-1.5, -0.22, 0.14), (0.4, -0.2, 0.16), (1.5, 0.02, 0.14)], 0.03, 'rib')
        xs = [-1.4, -0.85, -0.3, 0.3, 0.85, 1.4]
        for i, x in enumerate(xs):
            y0 = -0.1 + 0.2 * (x + 1.7) / 3.4 * 0.8
            for s in (-1, 1):
                L = (1.1, 1.2, 1.15, 1.2, 1.0, 0.8)[i]
                if (i, s) in ((1, 1), (4, -1)):
                    L *= 0.4  # kırık kaburga
                elif (i, s) == (3, 1):
                    L *= 0.65
                bend = k.rng.uniform(-0.15, 0.15)
                pts = [(x, y0, 0.22), (x + bend * 0.5, y0 + s * L * 0.5, 0.3), (x + bend + (0.12 if L < 0.8 else 0), y0 + s * L, 0.16)]
                tapered('rb', pts, 0.048, 0.028, k.m['rib'])
                if L < 0.8:
                    k.glowdot(pts[-1][0], pts[-1][1], 0.18, 0.03)
        # deri parçaları
        sd1 = torn(sd_poly([(-1.6, 0.25), (-0.1, 0.4), (0.1, 1.2), (-1.3, 1.15)]), seed + 1, 0.1, 4, holes=((-0.75, 0.75, 0.13),), bites=(sd_box(-0.85, 0.2, 0.35, 0.5),))
        k.sheet(sd1, crumple(seed + 1, 0.34, 0.07, 1.6, 0.16), (-1.8, 0.1, 0.3, 1.35), paint='paint', paint_amt=0.4, lines=grid_lines(0.55, 0.1, 0.02, 0.028), hot=0.35)
        sd2 = torn(sd_poly([(0.5, -1.2), (1.5, -1.0), (1.6, -0.2), (0.9, -0.35), (0.6, -0.6)]), seed + 2, 0.09, 5, holes=((1.2, -0.7, 0.08),))
        k.sheet(sd2, crumple(seed + 2, 0.32, 0.08, 2.0, 0.2), (0.3, -1.35, 1.8, 0.0), paint='paintw', paint_amt=0.3, hot=0.45)
        k.cable((0.0, 0.0), -1.5, 0.7, 3)
        k.cable((-1.0, 0.0), -1.7, 0.45, 2)
        k.debris(w, h, 5)
        k.finish()
    return f


def w05_wing(seed=505, w=4, h=2):
    """Kanat/sponson: üçgen yüzey, bir yarısı soyulmuş, iç kirişler açıkta, kurşun delikleri."""
    def f():
        k = W(seed)
        out = [(-1.75, -0.7), (0.9, -0.75), (1.75, -0.35), (1.6, -0.05), (-0.2, 0.75), (-1.7, 0.6)]
        # iç kirişler
        for i in range(6):
            x = -1.5 + i * 0.5
            yt = 0.55 - max(0, x + 0.2) * 0.42
            k.tube([(x, -0.62, 0.12), (x + 0.03, yt, 0.12)], 0.03, 'rib')
        k.tube([(-1.65, -0.3, 0.13), (1.4, -0.35, 0.13)], 0.05, 'steel')
        k.tube([(-1.65, 0.3, 0.13), (0.4, 0.28, 0.13)], 0.04, 'steel')
        peel = sd_poly([(-0.6, -0.05), (0.3, -1.0), (2.0, -1.0), (2.0, 0.3), (0.5, 0.6)])
        sd = torn(sd_poly(out), seed, 0.07, 5, holes=((-1.1, 0.2, 0.09), (-0.8, -0.35, 0.06), (-1.35, -0.3, 0.05), (-0.45, 0.35, 0.07)), bites=(peel,))
        k.sheet(sd, crumple(seed, 0.2, 0.05, 1.5, 0.22), (-1.9, -0.9, 1.9, 0.9), paint='paintr', paint_sd=sd_box(-1.2, 0.0, 0.5, 2), paint_amt=0.6,
                lines=grid_lines(0.7, 0.2, 0.3, 0.028), hot=0.45)
        # soyulmuş, geriye kıvrılmış dil
        sdt = torn(sd_poly([(0.7, -0.72), (1.7, -0.4), (1.55, -0.1), (0.9, -0.25)]), seed + 4, 0.06, 6)
        def zt(x, y, d):
            return 0.2 + (x - 0.7) * 0.12 + 0.05 * fbm(x * 3, y * 3, seed)
        k.sheet(sdt, zt, (0.5, -0.9, 1.9, 0.1), base='steel', soot=0.5, hot=0.3)
        k.cable((0.4, 0.1), 0.3, 0.5, 2)
        e = k.snapped((0.45, 0.28), 0.1, 0.35, 0.035, 'steel', 0.13, 0.8)
        k.glowdot(e[0], e[1], e[2], 0.028)
        k.debris(w, h, 4, sd)
        k.finish()
    return f


def w06_turret(seed=506, w=2, h=2):
    """Taret kaidesi: yatak halkası, yarım zırh kabuğu, kırık namlu kütüğü."""
    def f():
        k = W(seed)
        k.mb('rib', 0.02).ring(0, 0, 0.68, 0.5, 0.06, 0.16, 20)
        for i in range(14):
            a = i * 2 * pi / 14
            if i in (3, 4, 9):
                continue
            k.mb('steel', 0.008).cyl(0.59 * math.cos(a), 0.59 * math.sin(a), 0.035, 0.16, 0.19, 6)
        k.mb('dark', 0.0).cyl(0, 0, 0.5, 0.03, 0.07, 18)
        k.tube([(-0.3, -0.25, 0.1), (0.1, 0.0, 0.12), (0.3, 0.3, 0.1)], 0.03, 'copper')
        k.mb('ember', 0.0).cyl(0.08, -0.1, 0.1, 0.07, 0.09, 8)
        sd = torn(sd_poly([(-0.62, -0.55), (0.2, -0.66), (0.6, -0.2), (0.35, 0.15), (-0.1, -0.05), (-0.5, 0.3), (-0.72, 0.0)]), seed, 0.06, 6, holes=((-0.3, -0.3, 0.07),))
        def zf(x, y, d):
            return 0.3 - 0.12 * (x * x + y * y) + 0.04 * fbm(x * 3, y * 3, seed) + 0.12 * max(0, 1 + d / 0.15) ** 2
        k.sheet(sd, zf, (-0.85, -0.8, 0.8, 0.5), paint='paint', paint_amt=0.45, hot=0.45)
        # namlu kütüğü, bükük
        k.tube([(0.2, -0.3, 0.3), (0.55, -0.42, 0.3), (0.78, -0.62, 0.24)], 0.06, 'steel')
        k.glowdot(0.8, -0.64, 0.24, 0.045, 'hot')
        k.cable((-0.2, 0.5), 1.8, 0.3, 2)
        k.debris(w, h, 3)
        k.finish()
    return f


def w07_deck(seed=507, w=3, h=2):
    """Güverte dilimi: ortasında patlama deliği, yapraklar yukarı kıvrık; altta döşeme kirişleri."""
    def f():
        k = W(seed)
        for i in range(7):
            x = -1.2 + i * 0.4
            k.tube([(x, -0.7, 0.1), (x, 0.7, 0.1)], 0.028, 'rib')
        for y in (-0.4, 0.3):
            k.tube([(-1.3, y, 0.09), (1.3, y, 0.09)], 0.04, 'steel')
        out = [(-1.25, -0.72), (1.2, -0.78), (1.3, 0.2), (0.8, 0.75), (-1.1, 0.7), (-1.3, 0.1)]
        hx, hy = 0.15, -0.05
        sd = torn(sd_poly(out), seed, 0.06, 5, holes=((hx, hy, 0.38), (-0.85, 0.4, 0.07)), bites=(sd_box(1.2, 0.65, 0.6, 0.5, 0.6), sd_poly([(-1.5, -0.9), (-0.6, -0.9), (-0.9, -0.45), (-1.5, -0.2)]), sd_poly([(0.5, -0.9), (0.9, -0.5), (1.4, -0.9)])))
        def zf(x, y, d):
            r = math.hypot(x - hx, y - hy)
            pet = 0.3 * math.exp(-((r - 0.42) / 0.16) ** 2) * (0.6 + 0.4 * math.sin(math.atan2(y - hy, x - hx) * 6 + 1))
            return 0.2 + pet + 0.04 * fbm(x * 2, y * 2, seed) + 0.1 * max(0, 1 + d / 0.15) ** 2 * (r > 0.7)
        k.sheet(sd, zf, (-1.4, -0.9, 1.4, 0.9), paint='paintw', paint_sd=sd_box(-0.7, -0.45, 1.0, 0.16), paint_amt=0.8,
                lines=grid_lines(0.45, 0.05, 0.12, 0.03), hot=0.6, hot_sd=sd_circle(hx, hy, 0.75), soot=0.6)
        k.mb('ember', 0.0).cyl(hx, hy, 0.1, 0.05, 0.07, 8)
        k.cable((hx + 0.1, hy), 0.9, 0.3, 2, z=0.1)
        k.snapped((hx - 0.2, hy - 0.1), 3.6, 0.22, 0.03, 'copper', 0.1)
        k.debris(w, h, 4, sd)
        k.finish()
    return f


def w08_reactor(seed=508, w=3, h=3):
    """Reaktör kabuğu: kubbe dilimi, ışınsal kaburgalar, içte sönmekte olan çekirdek."""
    def f():
        k = W(seed)
        R = 1.15
        k.mb('dark', 0.0).cyl(0, 0, 0.75, 0.03, 0.06, 20)
        k.mb('rib', 0.02).ring(0, 0, 0.5, 0.36, 0.06, 0.16, 16)
        k.mb('ember', 0.0).cyl(0, 0, 0.3, 0.06, 0.1, 12)
        k.mb('hot', 0.0).cyl(0.08, -0.05, 0.1, 0.1, 0.12, 8)
        for i in range(8):
            a = i * pi / 4 + 0.2
            if i in (2, 5):
                e = k.snapped((0.5 * math.cos(a), 0.5 * math.sin(a)), a, 0.3, 0.035, 'steel', 0.14, 0.7)
                continue
            k.tube([(0.5 * math.cos(a), 0.5 * math.sin(a), 0.14), (0.8 * math.cos(a), 0.8 * math.sin(a), 0.3), (1.1 * math.cos(a), 1.1 * math.sin(a), 0.14)], 0.035, 'steel')
        gone = sd_poly([(0.0, 0.0), (1.6, -0.9), (1.6, 1.0), (0.3, 1.5), (-0.3, 0.6)])
        gone2 = sd_poly([(0.0, 0.0), (-1.5, -0.2), (-1.4, -0.9)])
        sd = torn(sd_ring(0, 0, 0.3, R), seed, 0.08, 4.5, holes=((-0.55, 0.55, 0.1), (-0.3, -0.8, 0.07)), bites=(gone, gone2))
        def zf(x, y, d):
            r = math.hypot(x, y)
            return 0.14 + 0.36 * math.sin(min(1, max(0, (r - 0.25) / (R - 0.25))) * pi) + 0.04 * fbm(x * 2.5, y * 2.5, seed)
        k.sheet(sd, zf, (-1.3, -1.3, 1.3, 1.3), base='steel', soot=0.55, paint='paintw', paint_sd=sd_ring(0, 0, 0.6, 0.85), paint_amt=0.5,
                lines=lambda x, y: (math.atan2(y, x) % (pi / 6)) < 0.035 / max(0.3, math.hypot(x, y)), hot=0.5)
        k.tube([(0.5, 0.6, 0.12), (0.95, 0.85, 0.14), (1.2, 0.6, 0.1)], 0.04, 'copper')
        k.cable((0.6, -0.3), -0.5, 0.5, 3)
        k.debris(w, h, 5)
        k.finish()
    return f


def w09_cage(seed=509, w=2, h=2):
    """Konteyner kafesi: çarpılmış çerçeve, içinde ezilmiş konteyner."""
    def f():
        k = W(seed)
        c = [(-0.68, -0.6), (0.6, -0.72), (0.74, 0.5), (-0.5, 0.7)]
        for i in range(4):
            a, b = c[i], c[(i + 1) % 4]
            if i == 2:
                m_ = ((a[0] + b[0]) / 2 + 0.1, (a[1] + b[1]) / 2 - 0.22)
                k.tube([(a[0], a[1], 0.2), (m_[0], m_[1], 0.26), (m_[0] - 0.2, m_[1] + 0.05, 0.2)], 0.045, 'steel')
                k.glowdot(m_[0] - 0.22, m_[1] + 0.05, 0.2, 0.03)
                continue
            k.tube([(a[0], a[1], 0.2), ((a[0] + b[0]) / 2 + k.rng.uniform(-0.06, 0.06), (a[1] + b[1]) / 2 + k.rng.uniform(-0.06, 0.06), 0.24), (b[0], b[1], 0.2)], 0.045, 'steel')
        k.tube([(c[0][0], c[0][1], 0.2), (0.05, 0.0, 0.3), (c[2][0], c[2][1], 0.2)], 0.03, 'rib')
        k.tube([(c[1][0], c[1][1], 0.2), (0.2, -0.2, 0.26)], 0.03, 'rib')
        sd = torn(sd_box(-0.05, -0.02, 0.95, 0.7, 0.25), seed, 0.06, 6, holes=((0.15, 0.1, 0.09),), bites=(sd_box(-0.55, 0.3, 0.3, 0.35, 0.8),))
        rid = lambda x, y: ((x * 0.97 + y * 0.25) % 0.16) < 0.03
        k.sheet(sd, crumple(seed, 0.14, 0.06, 2.4, 0.06, dents=((0.0, -0.1, 0.35, 0.07),)), (-0.8, -0.7, 0.75, 0.65), base='burnt', soot=0.45,
                paint='cargo', paint_amt=0.7, lines=rid, hot=0.3)
        k.cable((0.4, 0.3), 0.8, 0.3, 2)
        k.debris(w, h, 4)
        k.finish()
    return f


def w10_hullside(seed=510, w=4, h=3):
    """Gövde yan duvarı: lombar sırası, çapraz yırtık; yırtıkta kaburga + boyuna kirişler."""
    def f():
        k = W(seed)
        for i in range(9):
            x = -1.6 + i * 0.4
            k.tube([(x, -1.1, 0.1), (x + 0.02, 1.1, 0.1)], 0.028, 'rib')
        for y in (-0.7, 0.0, 0.7):
            k.tube([(-1.75, y, 0.12), (1.75, y + 0.03, 0.12)], 0.038, 'steel')
        out = [(-1.75, -1.15), (1.5, -1.2), (1.8, -0.3), (1.7, 1.1), (0.2, 1.2), (-1.7, 1.0)]
        rip = sd_poly([(-2.0, 0.25), (-0.4, 0.05), (0.5, -0.5), (2.0, -1.05), (2.0, -0.55), (0.6, 0.0), (-0.3, 0.55), (-2.0, 0.8)])
        wins = [(-1.2 + i * 0.5, 0.82, 0.075) for i in range(5)]
        sd = torn(sd_poly(out), seed, 0.08, 4.5, holes=wins + [(0.9, 0.3, 0.12), (-0.9, -0.6, 0.08), (1.2, 0.65, 0.06)], bites=(rip, sd_box(-1.8, -1.2, 0.8, 0.6, 0.5), sd_poly([(1.0, 1.4), (1.2, 0.75), (2.0, 0.5), (2.0, 1.4)]), sd_poly([(-0.6, 1.4), (-0.3, 0.95), (0.1, 1.4)])))
        k.sheet(sd, crumple(seed, 0.22, 0.06, 1.3, 0.24, dents=((0.9, 0.3, 0.5, 0.08),)), (-1.9, -1.35, 1.9, 1.35),
                paint='paint', paint_sd=sd_box(0.0, -0.95, 4.0, 0.32), paint_amt=0.65, lines=grid_lines(0.8, 0.3, 0.5, 0.028), hot=0.4, hot_sd=rip.__call__ and (lambda x, y: rip(x, y) - 0.2))
        for i in (0, 2, 3):
            k.mb('glass', 0.0).cyl(wins[i][0], wins[i][1], 0.07, 0.16, 0.18, 8)
        k.cable((-0.2, 0.25), -0.4, 0.6, 3)
        k.cable((0.9, -0.5), 2.6, 0.5, 2)
        e = k.snapped((0.1, -0.15), 0.9, 0.4, 0.04, 'copper', 0.14)
        k.glowdot(e[0], e[1], e[2], 0.03)
        k.debris(w, h, 6, sd)
        k.finish()
    return f


def w11_twist(seed=511, w=2, h=2):
    """Burkulmuş sac şeridi + boru demeti."""
    def f():
        k = W(seed)
        sd = torn(sd_poly([(-0.75, -0.35), (-0.1, -0.6), (0.7, -0.25), (0.55, 0.1), (0.0, -0.1), (-0.45, 0.25), (-0.7, 0.1)]), seed, 0.06, 6, holes=((-0.35, -0.2, 0.06),))
        def zf(x, y, d):
            return 0.2 + 0.16 * math.sin(x * 3.2 + y * 1.5) + 0.04 * fbm(x * 3, y * 3, seed) + 0.1 * max(0, 1 + d / 0.14) ** 2
        k.sheet(sd, zf, (-0.9, -0.8, 0.85, 0.4), paint='paintr', paint_amt=0.5, hot=0.5)
        for i in range(4):
            o = i * 0.085
            pts = [(-0.6 + o * 0.3, 0.72 - o, 0.14), (-0.1, 0.5 - o * 0.9, 0.2), (0.35, 0.55 - o * 1.1, 0.16), (0.62 + k.rng.uniform(-0.08, 0.1), 0.3 - o * 0.6 + k.rng.uniform(-0.1, 0.1), 0.12)]
            k.tube(pts, 0.032, ('copper', 'steel', 'rib', 'steel')[i])
        k.mb('rib', 0.01).box(-0.12, 0.38, 0.1, 0.42, 0.12, 0.26, 0.15)
        k.glowdot(0.64, 0.28, 0.13, 0.03)
        k.cable((-0.5, 0.5), 2.8, 0.3, 2)
        k.debris(w, h, 4)
        k.finish()
    return f


def w12_bridge(seed=512, w=3, h=2):
    """Köprü/kokpit artığı: kanopi çerçevesi, kırık cam, konsol bloğu."""
    def f():
        k = W(seed)
        # taban sac
        sd = torn(sd_poly([(-1.2, -0.6), (0.3, -0.75), (1.25, -0.2), (1.1, 0.35), (0.2, 0.7), (-1.1, 0.55)]), seed, 0.07, 5,
                  holes=((-0.7, 0.2, 0.08),), bites=(sd_poly([(0.1, -0.35), (0.95, -0.1), (0.85, 0.25), (0.1, 0.4)]), sd_box(-1.3, -0.4, 0.5, 0.5, 0.4)))
        k.sheet(sd, crumple(seed, 0.14, 0.04, 1.6, 0.14), (-1.4, -0.9, 1.4, 0.9), paint='paint', paint_sd=sd_box(-0.7, 0.0, 0.5, 2), paint_amt=0.5,
                lines=grid_lines(0.5, 0.2, 0.25, 0.028), hot=0.35)
        k.mb('dark', 0.0).prism([(0.1, -0.35), (0.95, -0.1), (0.85, 0.25), (0.1, 0.4)], 0.04, 0.08)
        # kanopi çerçevesi
        fr = [(0.05, -0.42), (0.6, -0.36), (1.05, -0.1), (0.95, 0.3), (0.5, 0.45), (0.05, 0.46)]
        for i in range(len(fr) - 1):
            if i == 3:
                continue
            a, b = fr[i], fr[i + 1]
            k.tube([(a[0], a[1], 0.26), (b[0], b[1], 0.26)], 0.035, 'steel')
        k.tube([(0.05, 0.02, 0.26), (0.55, 0.05, 0.34), (1.0, 0.1, 0.26)], 0.03, 'steel')
        e = k.snapped(fr[3], 2.2, 0.25, 0.03, 'steel', 0.26, 0.8)
        # kırık camlar
        for pts in ([(0.15, -0.32), (0.5, -0.28), (0.4, -0.05), (0.2, -0.1)], [(0.6, 0.1), (0.9, 0.12), (0.8, 0.26)], [(0.2, 0.15), (0.42, 0.12), (0.3, 0.36)]):
            k.mb('glass', 0.0).prism(pts, 0.22, 0.235)
        # konsol + koltuk
        k.mb('rib', 0.02).cbox(-0.25, 0.0, 0.3, 0.7, 0.16, 0.3, 0.06, 0.1)
        k.mb('ember', 0.0).box(-0.22, 0.15, 0.12, 0.1, 0.3, 0.31, 0.1)
        k.mb('soot', 0.03).cbox(0.45, -0.02, 0.22, 0.22, 0.08, 0.16, 0.06, 0.3)
        k.cable((-0.4, -0.3), -2.2, 0.4, 3)
        k.cable((-0.1, 0.4), 1.9, 0.3, 2)
        k.debris(w, h, 4, sd)
        k.finish()
    return f


WRECKS = [
    ('wreck_01', 3, 2, w01_nose()), ('wreck_02', 4, 2, w02_keel()), ('wreck_03', 3, 3, w03_engine()), ('wreck_04', 4, 3, w04_ribs()),
    ('wreck_05', 4, 2, w05_wing()), ('wreck_06', 2, 2, w06_turret()), ('wreck_07', 3, 2, w07_deck()), ('wreck_08', 3, 3, w08_reactor()),
    ('wreck_09', 2, 2, w09_cage()), ('wreck_10', 4, 3, w10_hullside()), ('wreck_11', 2, 2, w11_twist()), ('wreck_12', 3, 2, w12_bridge()),
]


def main():
    import atlas
    ids = sys.argv[1:]
    bl = [b for b in WRECKS if not ids or b[0] in ids]
    out = os.path.join(OUT, 'wrecks')
    os.makedirs(out, exist_ok=True)
    dt, n, area = atlas.render_sheet(bl, out)
    print('[wrecks] %d model, %.0f hücre, %.0f sn' % (n, area, dt), flush=True)
    for f in os.listdir(out):
        p = os.path.join(out, f)
        if os.path.isfile(p) and ('@2x' not in f or '_dmg@' in f):
            os.remove(p)


if __name__ == '__main__':
    main()
