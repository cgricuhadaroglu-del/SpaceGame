"""Uzay Blender sprite hattı, 2. tur: sert yüzey detay kütüphanesi.

- MB (mesh builder): bir malzeme için yüzlerce küçük katı parçayı (plaka, perçin, ızgara, boru dirseği) TEK mesh'te toplar;
  bevel modifier her katıya ayrı uygulanır. Nesne sayısı az kalır, render hızlı.
- Malzemeler: boya + Random Per Island ton farkı + kenar aşınması (Bevel düğümü) + oyuklarda kir (AO düğümü) +
  ince çizik bump + isteğe bağlı hasar (is/yanık) maskesi.
- panelize(): dikdörtgen bölgeyi özyinelemeli plakalara böler, her yaprağa rastgele detay koyar (ızgara, kapak,
  perçin sırası, kutu kümesi, menfez, ışıklı pencere).
"""
import math
import random

import bpy
import bmesh
from mathutils import Matrix, Vector

# ------------------------------------------------------------------ renk

def hexc(h, a=1.0):
    h = h.lstrip('#')
    srgb = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb]
    return (*lin, a)


DAMAGE_NODES = []

# ------------------------------------------------------------------ malzemeler

def _n(nt, kind, **inputs):
    n = nt.nodes.new(kind)
    for k, v in inputs.items():
        n.inputs[k].default_value = v
    return n


def _math(nt, op, a, b=None, clamp=False):
    n = nt.nodes.new('ShaderNodeMath')
    n.operation = op
    n.use_clamp = clamp
    for i, v in enumerate((a, b)):
        if v is None:
            continue
        if isinstance(v, (int, float)):
            n.inputs[i].default_value = v
        else:
            nt.links.new(v, n.inputs[i])
    return n.outputs[0]


def _mix(nt, fac, a, b, blend='MIX'):
    n = nt.nodes.new('ShaderNodeMix')
    n.data_type = 'RGBA'
    n.blend_type = blend
    for sock, v in (('Factor', fac), ('A', a), ('B', b)):
        if isinstance(v, (int, float)):
            n.inputs[sock].default_value = v
        elif isinstance(v, tuple):
            n.inputs[sock].default_value = v
        else:
            nt.links.new(v, n.inputs[sock])
    return n.outputs['Result']


def hs_mat(name, base, *, var=0.06, wear='#c9c2b8', wear_amt=1.0, grime='#2a221c', grime_amt=0.55,
           rough=0.55, metal=0.3, scratch=0.06, noise_scale=4.0, emit=None, emit_str=0.0, dmg=True):
    """Sert yüzey malzemesi: boyalı metal / kemik / kabuk için ortak."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    tc = nt.nodes.new('ShaderNodeTexCoord')
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    lp = nt.nodes.new('ShaderNodeLightPath')  # (yer tutucu, ileride)

    # 1) taban + plaka başına ton farkı (Random Per Island) + büyük ölçek leke
    col = hexc(base)
    rpi = geo.outputs['Random Per Island']
    tone = _math(nt, 'MULTIPLY_ADD', rpi, var * 2)
    tone.node.inputs[2].default_value = 1 - var
    nz = _n(nt, 'ShaderNodeTexNoise', Scale=noise_scale, Detail=6.0, Roughness=0.6)
    nt.links.new(tc.outputs['Object'], nz.inputs['Vector'])
    blot = _math(nt, 'MULTIPLY_ADD', nz.outputs['Fac'], 0.25)
    blot.node.inputs[2].default_value = 0.87
    k = _math(nt, 'MULTIPLY', tone, blot)
    c = _mix(nt, 1.0, col, k, 'MULTIPLY')  # col * k

    # 2) kenar aşınması: bevel normali ile gerçek normal arası fark -> dış kenar
    if wear_amt > 0:
        bev = _n(nt, 'ShaderNodeBevel', Radius=0.035)
        bev.samples = 6
        dot = nt.nodes.new('ShaderNodeVectorMath')
        dot.operation = 'DOT_PRODUCT'
        nt.links.new(bev.outputs['Normal'], dot.inputs[0])
        nt.links.new(geo.outputs['Normal'], dot.inputs[1])
        edge = _math(nt, 'SUBTRACT', 1.0, dot.outputs['Value'])
        wn = _n(nt, 'ShaderNodeTexNoise', Scale=28.0, Detail=8.0)
        nt.links.new(tc.outputs['Object'], wn.inputs['Vector'])
        e2 = _math(nt, 'MULTIPLY', edge, 10.0)
        e3 = _math(nt, 'SUBTRACT', e2, _math(nt, 'MULTIPLY', wn.outputs['Fac'], 0.9))
        wf = _math(nt, 'MULTIPLY', _math(nt, 'SUBTRACT', e3, 0.15, clamp=True), 2.0 * wear_amt, clamp=True)
        c = _mix(nt, wf, c, hexc(wear))

    # 3) çizikler: uzatılmış gürültü
    if scratch > 0:
        mp = nt.nodes.new('ShaderNodeMapping')
        mp.inputs['Scale'].default_value = (40.0, 2.0, 40.0)
        nt.links.new(tc.outputs['Object'], mp.inputs['Vector'])
        sn = _n(nt, 'ShaderNodeTexNoise', Scale=3.0, Detail=10.0)
        nt.links.new(mp.outputs['Vector'], sn.inputs['Vector'])
        sf = _math(nt, 'MULTIPLY', _math(nt, 'SUBTRACT', sn.outputs['Fac'], 0.66, clamp=True), 6.0 * scratch, clamp=True)
        c = _mix(nt, sf, c, hexc(wear))

    # 4) oyuk kiri: AO düğümü
    if grime_amt > 0:
        ao = nt.nodes.new('ShaderNodeAmbientOcclusion')
        ao.samples = 8
        ao.inputs['Distance'].default_value = 0.25
        gn = _n(nt, 'ShaderNodeTexNoise', Scale=9.0, Detail=4.0)
        nt.links.new(tc.outputs['Object'], gn.inputs['Vector'])
        occ = _math(nt, 'SUBTRACT', 1.0, ao.outputs['AO'])
        gf = _math(nt, 'MULTIPLY', _math(nt, 'MULTIPLY', occ, _math(nt, 'ADD', gn.outputs['Fac'], 0.5)), grime_amt * 2.2, clamp=True)
        c = _mix(nt, gf, c, hexc(grime))

    if dmg:
        c = add_damage(nt, tc, c)
    nt.links.new(c, b.inputs['Base Color'])

    # ince bump: çizik + mikro gürültü (normal pass'e girer, oyunda ışık yakalar)
    bump = nt.nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = 0.08
    bump.inputs['Distance'].default_value = 0.02
    mn = _n(nt, 'ShaderNodeTexNoise', Scale=60.0, Detail=4.0)
    nt.links.new(tc.outputs['Object'], mn.inputs['Vector'])
    nt.links.new(mn.outputs['Fac'], bump.inputs['Height'])
    nt.links.new(bump.outputs['Normal'], b.inputs['Normal'])

    if emit:
        b.inputs['Emission Color'].default_value = hexc(emit)
        b.inputs['Emission Strength'].default_value = emit_str
    return m


def glow_mat(name, color, strength=4.0, base='#202428'):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = hexc(base)
    b.inputs['Roughness'].default_value = 0.3
    b.inputs['Emission Color'].default_value = hexc(color)
    b.inputs['Emission Strength'].default_value = strength
    return m


def glass_mat(name, tint='#1c3a4c', glow='#9fd8ff', strength=0.6):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = 0.05
    b.inputs['Metallic'].default_value = 0.0
    # cam: kenara doğru açılan ton (fresnel benzeri: normal.z)
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(geo.outputs['Normal'], sep.inputs[0])
    c = _mix(nt, _math(nt, 'SUBTRACT', 1.0, sep.outputs['Z']), hexc(tint), hexc('#6aa8c8'))
    nt.links.new(c, b.inputs['Base Color'])
    b.inputs['Emission Color'].default_value = hexc(glow)
    b.inputs['Emission Strength'].default_value = strength
    return m


def crystal_mat(name, base, glow, strength=1.2):
    """Kıymık kristal: gövde rengi + içten kor (yüzey eğimine göre: kenarlar sönük, sırt parlak)."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = 0.12
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(geo.outputs['Normal'], sep.inputs[0])
    up = _math(nt, 'POWER', _math(nt, 'ABSOLUTE', sep.outputs['Z']), 3.0)
    c = _mix(nt, up, hexc(base), hexc(glow))
    nt.links.new(c, b.inputs['Base Color'])
    b.inputs['Emission Color'].default_value = hexc(glow)
    nt.links.new(_math(nt, 'MULTIPLY', up, strength), b.inputs['Emission Strength'])
    return m


def add_damage(nt, tc, color_out):
    v = nt.nodes.new('ShaderNodeValue')
    v.name = 'dmg'
    v.outputs[0].default_value = 0.0
    DAMAGE_NODES.append(v)
    nz = _n(nt, 'ShaderNodeTexNoise', Scale=0.9, Detail=10.0, Roughness=0.65)
    nt.links.new(tc.outputs['Object'], nz.inputs['Vector'])
    f = _math(nt, 'MULTIPLY', _math(nt, 'SUBTRACT', nz.outputs['Fac'], 0.55, clamp=True), 7.0, clamp=True)
    f = _math(nt, 'MULTIPLY', f, v.outputs[0])
    burn = _mix(nt, _math(nt, 'MULTIPLY', f, 0.5), hexc('#2a1a12'), hexc('#7a3a1a'))
    return _mix(nt, f, color_out, burn)


# ------------------------------------------------------------------ geometri: tek mesh'te çok katı

def rot2(x, y, a):
    c, s = math.cos(a), math.sin(a)
    return x * c - y * s, x * s + y * c


class MB:
    def __init__(self, name, mat, bevel=0.04, seg=2, smooth_curved=True):
        self.name, self.mat, self.bevel, self.seg = name, mat, bevel, seg
        self.bm = bmesh.new()
        self.smooth_curved = smooth_curved

    # --- katılar
    def prism(self, pts, z0, z1, ox=0.0, oy=0.0, rot=0.0):
        pts = [rot2(x, y, rot) for x, y in pts]
        pts = [(x + ox, y + oy) for x, y in pts]
        area = sum(pts[i - 1][0] * pts[i][1] - pts[i][0] * pts[i - 1][1] for i in range(len(pts)))
        if area < 0:
            pts = pts[::-1]
        bm = self.bm
        bot = [bm.verts.new((x, y, z0)) for x, y in pts]
        top = [bm.verts.new((x, y, z1)) for x, y in pts]
        bm.faces.new(bot[::-1])
        bm.faces.new(top)
        n = len(pts)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((bot[i], bot[j], top[j], top[i]))
        return self

    def box(self, cx, cy, sx, sy, z0, z1, rot=0.0):
        return self.prism([(-sx / 2, -sy / 2), (sx / 2, -sy / 2), (sx / 2, sy / 2), (-sx / 2, sy / 2)], z0, z1, cx, cy, rot)

    def cbox(self, cx, cy, sx, sy, z0, z1, c, rot=0.0):
        """Pahlı kutu."""
        return self.prism(chamfer_rect(sx, sy, c), z0, z1, cx, cy, rot)

    def _smooth_new(self, verts):
        if not self.smooth_curved:
            return
        fs = set()
        for v in verts:
            fs.update(v.link_faces)
        for f in fs:
            f.normal_update()
            f.smooth = abs(f.normal.z) < 0.7

    def cyl(self, cx, cy, r, z0, z1, n=20, r2=None, mat=None):
        M = Matrix.Translation((cx, cy, (z0 + z1) / 2))
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=n, radius1=r,
                                    radius2=r if r2 is None else r2, depth=z1 - z0, matrix=M)
        self._smooth_new(res['verts'])
        return self

    def tube(self, a, b, r, n=12, r2=None):
        """a->b yönünde silindir (namlu, kol, boru)."""
        a, b = Vector(a), Vector(b)
        d = b - a
        q = Vector((0, 0, 1)).rotation_difference(d.normalized())
        M = Matrix.Translation(a + d / 2) @ q.to_matrix().to_4x4()
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=n, radius1=r,
                                    radius2=r if r2 is None else r2, depth=d.length, matrix=M)
        for v in res['verts']:
            for f in v.link_faces:
                f.smooth = True
        return self

    def sphere(self, cx, cy, cz, r, sx=1.0, sy=1.0, sz=1.0, rot=0.0, u=24, v=12):
        M = Matrix.Translation((cx, cy, cz)) @ Matrix.Rotation(rot, 4, 'Z') @ Matrix.Diagonal((sx, sy, sz, 1))
        res = bmesh.ops.create_uvsphere(self.bm, u_segments=u, v_segments=v, radius=r, matrix=M)
        for vv in res['verts']:
            for f in vv.link_faces:
                f.smooth = True
        return self

    def shard(self, base, tip, r, n=6, twist=0.0):
        """Kristal kıymığı: altıgen taban, sivri uç, ortada hafif şişkin."""
        base, tip = Vector(base), Vector(tip)
        d = tip - base
        q = Vector((0, 0, 1)).rotation_difference(d.normalized())
        R = q.to_matrix()
        bm = self.bm
        rings = []
        for t, rr in ((0.0, r), (0.35, r * 1.15)):
            ring = []
            for i in range(n):
                a = 2 * math.pi * i / n + twist
                p = R @ Vector((rr * math.cos(a), rr * math.sin(a), 0)) + base + d * t
                ring.append(bm.verts.new(p))
            rings.append(ring)
        apex = bm.verts.new(tip)
        bm.faces.new(rings[0][::-1])
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((rings[0][i], rings[0][j], rings[1][j], rings[1][i]))
            bm.faces.new((rings[1][i], rings[1][j], apex))
        return self

    def ring(self, cx, cy, r_out, r_in, z0, z1, n=32):
        """Düz halka (taret yatağı, kapı halkası)."""
        bm = self.bm
        def circ(r, z):
            return [bm.verts.new((cx + r * math.cos(2 * math.pi * i / n), cy + r * math.sin(2 * math.pi * i / n), z)) for i in range(n)]
        ob, it, ot, ib = circ(r_out, z0), circ(r_in, z1), circ(r_out, z1), circ(r_in, z0)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((ot[i], ot[j], it[j], it[i]))      # üst
            f = bm.faces.new((ob[i], ob[j], ot[j], ot[i]))  # dış
            f.smooth = True
            f = bm.faces.new((it[i], it[j], ib[j], ib[i]))  # iç
            f.smooth = True
            bm.faces.new((ib[i], ib[j], ob[j], ob[i]))      # alt
        return self

    def torus(self, cx, cy, cz, R, r, nu=96, nv=16, sz=1.0):
        bm = self.bm
        grid = []
        for i in range(nu):
            a = 2 * math.pi * i / nu
            row = []
            for j in range(nv):
                b = 2 * math.pi * j / nv
                rr = R + r * math.cos(b)
                row.append(bm.verts.new((cx + rr * math.cos(a), cy + rr * math.sin(a), cz + r * math.sin(b) * sz)))
            grid.append(row)
        for i in range(nu):
            for j in range(nv):
                f = bm.faces.new((grid[i][j], grid[(i + 1) % nu][j], grid[(i + 1) % nu][(j + 1) % nv], grid[i][(j + 1) % nv]))
                f.smooth = True
        return self

    def finish(self):
        me = bpy.data.meshes.new(self.name)
        self.bm.normal_update()
        self.bm.to_mesh(me)
        self.bm.free()
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.collection.objects.link(ob)
        ob.data.materials.append(self.mat)
        if self.bevel > 0:
            md = ob.modifiers.new('bev', 'BEVEL')
            md.width = self.bevel
            md.segments = self.seg
            md.limit_method = 'ANGLE'
            md.angle_limit = math.radians(40)
            md.use_clamp_overlap = True
        return ob


def chamfer_rect(w, h, c, cx=0.0, cy=0.0):
    c = min(c, w / 2 - 1e-3, h / 2 - 1e-3)
    x0, x1, y0, y1 = cx - w / 2, cx + w / 2, cy - h / 2, cy + h / 2
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]


def inside(poly, x, y):
    n = len(poly)
    ins = False
    j = n - 1
    for i in range(n):
        xi, yi = poly[i]
        xj, yj = poly[j]
        if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi + 1e-12) + xi:
            ins = not ins
        j = i
    return ins


def inset_poly(poly, d):
    """Basit içe kaydırma (dışbükey çokgenler için): her köşeyi ağırlık merkezine doğru açıortayla taşı."""
    n = len(poly)
    out = []
    for i in range(n):
        p0, p1, p2 = Vector(poly[i - 1]), Vector(poly[i]), Vector(poly[(i + 1) % n])
        e1 = (p1 - p0).normalized()
        e2 = (p2 - p1).normalized()
        n1 = Vector((-e1.y, e1.x))
        n2 = Vector((-e2.y, e2.x))
        bis = (n1 + n2).normalized()
        cosh = max(0.3, bis.dot(n1))
        # çokgen saat yönü tersine ise iç taraf sol (n) tarafı
        q = p1 + bis * (d / cosh)
        out.append((q.x, q.y))
    return out


def pipe(name, pts, r, mat, res=4):
    cu = bpy.data.curves.new(name, 'CURVE')
    cu.dimensions = '3D'
    cu.bevel_depth = r
    cu.bevel_resolution = res
    cu.use_fill_caps = True
    sp = cu.splines.new('BEZIER')
    sp.bezier_points.add(len(pts) - 1)
    for bp, p in zip(sp.bezier_points, pts):
        bp.co = p
        bp.handle_left_type = bp.handle_right_type = 'AUTO'
    ob = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(ob)
    ob.data.materials.append(mat)
    return ob


def tapered(name, pts, r0, r1, mat, res=4):
    """Uca doğru incelen kıvrık (kaburga, dokunaç)."""
    ob = pipe(name, pts, r0, mat, res)
    sp = ob.data.splines[0]
    n = len(sp.bezier_points)
    for i, bp in enumerate(sp.bezier_points):
        bp.radius = 1.0 + (r1 / r0 - 1.0) * i / max(1, n - 1)
    return ob


# ------------------------------------------------------------------ panel üretici

class Kit:
    """Bir geminin malzeme kümesi ve yapı kovaları (her kova = tek mesh)."""

    def __init__(self, mats, seed=1):
        self.m = mats
        self.rng = random.Random(seed)
        self.b = {}

    def mb(self, key, bevel=0.03, seg=2):
        if key not in self.b:
            self.b[key] = MB(key, self.m[key], bevel, seg)
        return self.b[key]

    def finish(self):
        for v in self.b.values():
            v.finish()


def rivets(kit, key, x0, y0, x1, y1, z, step=0.22, r=0.035, edges='tblr'):
    mb = kit.mb(key, 0.0)
    def row(ax, ay, bx, by):
        L = math.hypot(bx - ax, by - ay)
        n = max(2, int(L / step))
        for i in range(n + 1):
            t = i / n
            mb.cyl(ax + (bx - ax) * t, ay + (by - ay) * t, r, z, z + 0.03, n=8)
    if 'b' in edges: row(x0, y0, x1, y0)
    if 't' in edges: row(x0, y1, x1, y1)
    if 'l' in edges: row(x0, y0, x0, y1)
    if 'r' in edges: row(x1, y0, x1, y1)


def detail_leaf(kit, x0, y0, x1, y1, z, keys):
    """Bir yaprak plakaya detay: (plate, dark, metal, glow, accent) kova anahtarları."""
    rng = kit.rng
    w, h = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    plate, dark, metal, glow, accent = keys
    top = z + rng.choice((0.04, 0.06, 0.08, 0.1, 0.14))
    kit.mb(plate, 0.025).cbox(cx, cy, w - 0.06, h - 0.06, z, top, min(w, h) * 0.12)
    r = rng.random()
    if w * h < 0.12:
        return top
    if r < 0.18 and w > 0.5 and h > 0.35:
        # menfez ızgarası
        gw, gh = w * 0.6, h * 0.5
        kit.mb(dark, 0.01).box(cx, cy, gw, gh, top - 0.03, top + 0.005)
        horiz = gw > gh
        n = max(3, int((gw if horiz else gh) / 0.09))
        for i in range(n):
            t = (i + 0.5) / n
            if horiz:
                kit.mb(metal, 0.006, 1).box(cx - gw / 2 + gw * t, cy, 0.035, gh * 0.92, top - 0.03, top + 0.02)
            else:
                kit.mb(metal, 0.006, 1).box(cx, cy - gh / 2 + gh * t, gw * 0.92, 0.035, top - 0.03, top + 0.02)
    elif r < 0.32 and min(w, h) > 0.4:
        # yuvarlak kapak + kol
        rr = min(w, h) * 0.3
        kit.mb(dark, 0.01).cyl(cx, cy, rr, top - 0.02, top + 0.01, 24)
        kit.mb(metal, 0.01).ring(cx, cy, rr, rr * 0.82, top, top + 0.035, 24)
        kit.mb(metal, 0.005, 1).box(cx, cy, rr * 1.1, rr * 0.18, top + 0.01, top + 0.05)
    elif r < 0.46:
        # kutu kümesi (greeble)
        for _ in range(rng.randint(2, 5)):
            bw, bh = rng.uniform(0.1, w * 0.45), rng.uniform(0.08, h * 0.45)
            bx, by = rng.uniform(x0 + bw / 2 + 0.05, x1 - bw / 2 - 0.05), rng.uniform(y0 + bh / 2 + 0.05, y1 - bh / 2 - 0.05)
            kit.mb(rng.choice((metal, dark, plate)), 0.012).box(bx, by, bw, bh, top, top + rng.uniform(0.04, 0.12))
    elif r < 0.58:
        # perçinli ağır plaka
        kit.mb(plate, 0.02).cbox(cx, cy, w * 0.78, h * 0.78, top, top + 0.05, min(w, h) * 0.1)
        rivets(kit, 'rivet', x0 + 0.08, y0 + 0.08, x1 - 0.08, y1 - 0.08, top, step=0.2)
    elif r < 0.68 and glow and (w > 0.6 or h > 0.6):
        # ışıklı pencere sırası
        horiz = w > h
        n = max(2, int((w if horiz else h) / 0.22))
        for i in range(n):
            t = (i + 0.5) / n
            px = x0 + w * t if horiz else cx
            py = cy if horiz else y0 + h * t
            kit.mb(glow, 0.005, 1).box(px, py, 0.09 if horiz else 0.14, 0.14 if horiz else 0.09, top - 0.01, top + 0.012)
            kit.mb(dark, 0.005, 1).box(px, py, 0.13 if horiz else 0.18, 0.18 if horiz else 0.13, top - 0.02, top + 0.005)
    elif r < 0.78 and accent:
        # boya bandı
        if w > h:
            kit.mb(accent, 0.01).box(cx, cy, w * 0.86, h * 0.22, top, top + 0.02)
        else:
            kit.mb(accent, 0.01).box(cx, cy, w * 0.22, h * 0.86, top, top + 0.02)
    else:
        # sade plaka: iç basamak (panel çizgisi) + köşe perçinleri
        kit.mb(plate, 0.015).cbox(cx, cy, w * 0.72, h * 0.72, top, top + 0.03, min(w, h) * 0.08)
        for sx in (-1, 1):
            for sy in (-1, 1):
                kit.mb('rivet', 0.0).cyl(cx + sx * (w / 2 - 0.1), cy + sy * (h / 2 - 0.1), 0.035, top, top + 0.03, 8)
    return top


def panelize(kit, poly, x0, y0, x1, y1, z, keys, depth=3, min_size=0.55, gap=0.0):
    """Bölgeyi özyinelemeli böl; köşeleri çokgen içinde kalan yapraklara plaka + detay koy."""
    rng = kit.rng
    w, h = x1 - x0, y1 - y0
    if depth == 0 or (w < min_size * 2 and h < min_size * 2):
        corners = ((x0, y0), (x1, y0), (x1, y1), (x0, y1))
        if all(inside(poly, *c) for c in corners):
            detail_leaf(kit, x0 + gap, y0 + gap, x1 - gap, y1 - gap, z, keys)
        else:
            # kenarda kalan yaprağı küçült, sığarsa koy
            sx0, sy0, sx1, sy1 = x0 + w * 0.2, y0 + h * 0.2, x1 - w * 0.2, y1 - h * 0.2
            if all(inside(poly, *c) for c in ((sx0, sy0), (sx1, sy0), (sx1, sy1), (sx0, sy1))):
                detail_leaf(kit, sx0, sy0, sx1, sy1, z, keys)
        return
    if w >= h:
        t = rng.uniform(0.35, 0.65)
        xm = x0 + w * t
        panelize(kit, poly, x0, y0, xm, y1, z, keys, depth - 1, min_size, gap)
        panelize(kit, poly, xm, y0, x1, y1, z, keys, depth - 1, min_size, gap)
    else:
        t = rng.uniform(0.35, 0.65)
        ym = y0 + h * t
        panelize(kit, poly, x0, y0, x1, ym, z, keys, depth - 1, min_size, gap)
        panelize(kit, poly, x0, ym, x1, y1, z, keys, depth - 1, min_size, gap)


def mount(kit, cx, cy, r, z, plate='dark', metal='metal', bolts=8):
    """Boş silah yuvası: zırhlı halka + cıvatalar + iç çukur."""
    kit.mb(metal, 0.02).ring(cx, cy, r, r * 0.72, z, z + 0.08, 32)
    kit.mb(plate, 0.01).cyl(cx, cy, r * 0.72, z - 0.04, z + 0.02, 32)
    kit.mb(metal, 0.01).ring(cx, cy, r * 0.45, r * 0.3, z + 0.02, z + 0.05, 24)
    for i in range(bolts):
        a = 2 * math.pi * (i + 0.5) / bolts
        kit.mb('rivet', 0.0).cyl(cx + r * 0.86 * math.cos(a), cy + r * 0.86 * math.sin(a), r * 0.06, z + 0.08, z + 0.11, 8)


def turret(kit, cx, cy, r, z, ang=0.0, barrels=2, body='paint1', metal='metal', dark='dark'):
    """Vitrin için taret: yatak, pahlı gövde, namlular (namlu yönü ang)."""
    kit.mb(metal, 0.02).cyl(cx, cy, r * 0.8, z, z + 0.12, 28)
    pts = [(-r * 0.7, -r * 0.62), (r * 0.45, -r * 0.62), (r * 0.8, -r * 0.3), (r * 0.8, r * 0.3), (r * 0.45, r * 0.62), (-r * 0.7, r * 0.62), (-r * 0.85, r * 0.35), (-r * 0.85, -r * 0.35)]
    kit.mb(body, 0.035, 2).prism(pts, z + 0.12, z + 0.34, cx, cy, ang)
    kit.mb(dark, 0.01).prism([(x * 0.6, y * 0.6) for x, y in pts], z + 0.34, z + 0.38, cx, cy, ang)
    for i in range(barrels):
        off = (i - (barrels - 1) / 2) * r * 0.36
        bx, by = rot2(r * 0.7, off, ang)
        ex, ey = rot2(r * 2.1, off, ang)
        kit.mb(metal, 0.0).tube((cx + bx, cy + by, z + 0.25), (cx + ex, cy + ey, z + 0.25), r * 0.09, 12)
        mx, my = rot2(r * 2.05, off, ang)
        kit.mb(dark, 0.0).tube((cx + mx, cy + my, z + 0.25), (cx + ex + (ex - bx) * 0.04, cy + ey + (ey - by) * 0.04, z + 0.25), r * 0.12, 12)
    # gözetleme kubbesi
    ox, oy = rot2(-r * 0.3, r * 0.3, ang)
    kit.mb('glass', 0.0).sphere(cx + ox, cy + oy, z + 0.36, r * 0.14, sz=0.6)


def nozzle(kit, cx, cy, r, z, length=0.5, dark='dark', metal='metal', glow='engine'):
    """Kıça bakan motor memesi (-X), içi ışıklı."""
    a = (cx, cy, z)
    b = (cx - length, cy, z)
    kit.mb(metal, 0.0).tube(a, b, r * 0.85, 24, r2=r)
    kit.mb(dark, 0.0).tube((cx - length * 0.6, cy, z), (cx - length - 0.01, cy, z), r * 0.88, 24)
    kit.mb(glow, 0.0).tube((cx - length * 0.7, cy, z), (cx - length - 0.02, cy, z), r * 0.7, 24)
    for i in range(8):
        ang = 2 * math.pi * i / 8
        kit.mb(metal, 0.0).box(cx - length * 0.35, cy + math.cos(ang) * r * 0.95, length * 0.5, 0.03, z + math.sin(ang) * r * 0.9 - 0.015, z + math.sin(ang) * r * 0.9 + 0.015)
