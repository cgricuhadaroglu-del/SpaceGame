"""Uzay: Blender (bpy) ile prosedürel 3B model -> oyun sprite'ı denemesi.

Kullanım (bpy kurulu Python ya da `blender -b -P`):
    python sprites.py <çıktı_klasörü> [kimlik ...] [--samples N]

Kurallar (docs/stil-rehberi.md ile aynı):
  - 1 hücre = 1 Blender birimi = 32 px (@2x). Her çıktıya 8 px saydam pay (0.25 birim).
  - Burun +X (sağ), yukarıdan ortografik bakış (kamera -Z'ye bakar).
  - Çıktılar: <id>@2x.png (albedo, gölgesiz + hafif AO), <id>@1x.png, <id>_n@2x/@1x (OpenGL, Y+ yukarı),
    <id>_emit@2x/@1x, <id>_dmg@2x/@1x, ayrıca önizleme için <id>_lit@2x.png (Blender'ın ışıklı render'ı).
Işık oyunda yıldızdan gelir; o yüzden albedo'da güçlü gölge yok, hacmi normal map taşır.
"""
import math
import os
import sys

import bpy
import bmesh
from mathutils import Vector

CELL = 32
PAD = 8 / CELL


# ---------------------------------------------------------------- sahne / malzeme yardımcıları

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.use_denoising = False
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.look = 'None'
    w = bpy.data.worlds.new('w')
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[1].default_value = 0.0
    sc.world = w
    return sc


def hexc(h, a=1.0):
    h = h.lstrip('#')
    srgb = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb]
    return (*lin, a)


def mat(name, color, rough=0.6, metal=0.0, emit=None, emit_str=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = hexc(color)
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    if emit:
        b.inputs['Emission Color'].default_value = hexc(emit)
        b.inputs['Emission Strength'].default_value = emit_str
    return m


def noise_mat(name, c1, c2, scale=6.0, rough=0.7, dmg=True):
    """İki ton arası gürültü + isteğe bağlı hasar (is lekesi) karışımı. Hasar 'dmg' değer düğümüyle açılır."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = rough
    tc = nt.nodes.new('ShaderNodeTexCoord')
    nz = nt.nodes.new('ShaderNodeTexNoise')
    nz.inputs['Scale'].default_value = scale
    nz.inputs['Detail'].default_value = 4
    nt.links.new(tc.outputs['Object'], nz.inputs['Vector'])
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].color = hexc(c1)
    ramp.color_ramp.elements[1].color = hexc(c2)
    ramp.color_ramp.elements[0].position = 0.35
    ramp.color_ramp.elements[1].position = 0.65
    nt.links.new(nz.outputs['Fac'], ramp.inputs['Fac'])
    out = ramp.outputs['Color']
    if dmg:
        out = add_damage(nt, tc, out)
    nt.links.new(out, b.inputs['Base Color'])
    return m


DAMAGE_NODES = []


def add_damage(nt, tc, color_out):
    """Is/yanık lekesi: voronoi + gürültü maskesi, 'dmg' değeri 0 iken kapalı."""
    v = nt.nodes.new('ShaderNodeValue')
    v.name = 'dmg'
    v.outputs[0].default_value = 0.0
    DAMAGE_NODES.append(v)
    nz = nt.nodes.new('ShaderNodeTexNoise')
    nz.inputs['Scale'].default_value = 1.4
    nz.inputs['Detail'].default_value = 8
    nt.links.new(tc.outputs['Object'], nz.inputs['Vector'])
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].position = 0.52
    ramp.color_ramp.elements[1].position = 0.62
    nt.links.new(nz.outputs['Fac'], ramp.inputs['Fac'])
    mul = nt.nodes.new('ShaderNodeMath')
    mul.operation = 'MULTIPLY'
    nt.links.new(ramp.outputs['Color'], mul.inputs[0])
    nt.links.new(v.outputs[0], mul.inputs[1])
    mix = nt.nodes.new('ShaderNodeMix')
    mix.data_type = 'RGBA'
    mix.blend_type = 'MULTIPLY'
    nt.links.new(mul.outputs[0], mix.inputs['Factor'])
    nt.links.new(color_out, mix.inputs['A'])
    mix.inputs['B'].default_value = hexc('#1a1412')
    return mix.outputs['Result']


def stripe_mat(name, c1, c2, freq=4.0):
    """Çapraz uyarı şeridi (Kehribar imzası)."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = 0.5
    tc = nt.nodes.new('ShaderNodeTexCoord')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    nt.links.new(tc.outputs['Object'], sep.inputs[0])
    add = nt.nodes.new('ShaderNodeMath')
    add.operation = 'ADD'
    nt.links.new(sep.outputs[0], add.inputs[0])
    nt.links.new(sep.outputs[1], add.inputs[1])
    wave = nt.nodes.new('ShaderNodeMath')
    wave.operation = 'PINGPONG'
    m2 = nt.nodes.new('ShaderNodeMath')
    m2.operation = 'MULTIPLY'
    m2.inputs[1].default_value = freq
    nt.links.new(add.outputs[0], m2.inputs[0])
    nt.links.new(m2.outputs[0], wave.inputs[0])
    wave.inputs[1].default_value = 1.0
    gt = nt.nodes.new('ShaderNodeMath')
    gt.operation = 'GREATER_THAN'
    gt.inputs[1].default_value = 0.5
    nt.links.new(wave.outputs[0], gt.inputs[0])
    mix = nt.nodes.new('ShaderNodeMix')
    mix.data_type = 'RGBA'
    nt.links.new(gt.outputs[0], mix.inputs['Factor'])
    mix.inputs['A'].default_value = hexc(c1)
    mix.inputs['B'].default_value = hexc(c2)
    nt.links.new(mix.outputs['Result'], b.inputs['Base Color'])
    return m


def crack_mat(name, base1, base2, glow, strength=6.0):
    """Kül kabuğu: kül gürültüsü + voronoi kenarlarında kor çatlakları (emisyon)."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = 0.85
    tc = nt.nodes.new('ShaderNodeTexCoord')
    nz = nt.nodes.new('ShaderNodeTexNoise')
    nz.inputs['Scale'].default_value = 3.0
    nz.inputs['Detail'].default_value = 6
    nt.links.new(tc.outputs['Object'], nz.inputs['Vector'])
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].color = hexc(base1)
    ramp.color_ramp.elements[1].color = hexc(base2)
    nt.links.new(nz.outputs['Fac'], ramp.inputs['Fac'])
    vor = nt.nodes.new('ShaderNodeTexVoronoi')
    vor.feature = 'DISTANCE_TO_EDGE'
    vor.inputs['Scale'].default_value = 0.45
    vor.inputs['Randomness'].default_value = 1.0
    # kıvrımlı çatlak için koordinatı gürültüyle boz
    warp = nt.nodes.new('ShaderNodeVectorMath')
    warp.operation = 'ADD'
    nt.links.new(tc.outputs['Object'], warp.inputs[0])
    nt.links.new(nz.outputs['Color'], warp.inputs[1])
    nt.links.new(warp.outputs[0], vor.inputs['Vector'])
    cr = nt.nodes.new('ShaderNodeValToRGB')
    cr.color_ramp.elements[0].position = 0.0
    cr.color_ramp.elements[0].color = (1, 1, 1, 1)
    cr.color_ramp.elements[1].position = 0.018
    cr.color_ramp.elements[1].color = (0, 0, 0, 1)
    nt.links.new(vor.outputs['Distance'], cr.inputs['Fac'])
    out = add_damage(nt, tc, ramp.outputs['Color'])
    darken = nt.nodes.new('ShaderNodeMix')
    darken.data_type = 'RGBA'
    nt.links.new(cr.outputs['Color'], darken.inputs['Factor'])
    nt.links.new(out, darken.inputs['A'])
    darken.inputs['B'].default_value = hexc('#120a0e')
    nt.links.new(darken.outputs['Result'], b.inputs['Base Color'])
    b.inputs['Emission Color'].default_value = hexc(glow)
    sm = nt.nodes.new('ShaderNodeMath')
    sm.operation = 'MULTIPLY'
    sm.inputs[1].default_value = strength
    nt.links.new(cr.outputs['Color'], sm.inputs[0])
    nt.links.new(sm.outputs[0], b.inputs['Emission Strength'])
    return m


def link(obj, m):
    obj.data.materials.clear()
    obj.data.materials.append(m)
    return obj


def bevel(obj, w=0.06, seg=3, limit=True):
    md = obj.modifiers.new('bev', 'BEVEL')
    md.width = w
    md.segments = seg
    if limit:
        md.limit_method = 'ANGLE'
    md.harden_normals = False
    return obj


def smooth(obj):
    for p in obj.data.polygons:
        p.use_smooth = True
    return obj


def prism(name, pts, z0, z1, m=None):
    """2B çokgeni (x,y listesi) z0..z1 arası katı prizmaya çevirir."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bot = [bm.verts.new((x, y, z0)) for x, y in pts]
    top = [bm.verts.new((x, y, z1)) for x, y in pts]
    bm.faces.new(bot[::-1])
    bm.faces.new(top)
    n = len(pts)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((bot[i], bot[j], top[j], top[i]))
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    if m:
        link(ob, m)
    return ob


def box(name, cx, cy, sx, sy, z0, z1, m=None):
    """Merkezi nesne kökünde kutu (döndürme kendi merkezi etrafında olur)."""
    x0, x1, y0, y1 = -sx / 2, sx / 2, -sy / 2, sy / 2
    ob = prism(name, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], z0, z1, m)
    ob.location = (cx, cy, 0)
    return ob


def cyl(name, cx, cy, r, z0, z1, m=None, verts=32, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=z1 - z0,
                                        location=(cx, cy, (z0 + z1) / 2), rotation=rot)
    ob = bpy.context.active_object
    ob.name = name
    if m:
        link(ob, m)
    return ob


def sphere(name, cx, cy, cz, r, m=None, sz=1.0):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=(cx, cy, cz), segments=32, ring_count=16)
    ob = bpy.context.active_object
    ob.name = name
    ob.scale.z = sz
    smooth(ob)
    if m:
        link(ob, m)
    return ob


def cone(name, base, tip, r, m=None, verts=6):
    """base -> tip yönünde koni (kristal / diken)."""
    d = Vector(tip) - Vector(base)
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=0, depth=d.length,
                                    location=(Vector(base) + d / 2))
    ob = bpy.context.active_object
    ob.name = name
    ob.rotation_mode = 'QUATERNION'
    ob.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    if m:
        link(ob, m)
    return ob


def chamfer_rect(w, h, c, cx=0.0, cy=0.0):
    x0, x1, y0, y1 = cx - w / 2, cx + w / 2, cy - h / 2, cy + h / 2
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]


# ---------------------------------------------------------------- modeller

def model_frigate_kehribar():
    """Kehribar fırkateyni 10x6: pahlı plaka gövde, kehribar burun kalkanı, yan raylar, çapraz şerit."""
    W, H = 10, 6
    hull = noise_mat('hull', '#8a7f72', '#9a8f80', scale=3)
    hull_d = noise_mat('hull_d', '#5e564e', '#6a6158', scale=4)
    paint1 = noise_mat('paint1', '#d9902f', '#e8a83f', scale=2)
    paint2 = mat('paint2', '#5a3a2a', 0.55)
    metal = mat('metal', '#6e6a66', 0.35, 0.8)
    metal_d = mat('metal_d', '#3e3b38', 0.4, 0.7)
    glass = mat('glass', '#1f3a4a', 0.08, 0.0, '#9fd8ff', 2.0)
    lamp_g = mat('lg', '#2a3a2a', 0.3, 0, '#7dff8a', 8)
    lamp_r = mat('lr', '#3a2a2a', 0.3, 0, '#ff5a4a', 8)
    stripe = stripe_mat('stripe', '#1e1a17', '#e0a23a', 3.0)

    # ana plaka: layout ile aynı pahlı sekizgen, hafif yüksek orta kuşak
    base = prism('base', chamfer_rect(W - 0.1, H - 0.1, 1.95), 0, 0.35, hull_d)
    bevel(base, 0.08)
    deck = prism('deck', chamfer_rect(W - 1.2, H - 1.0, 1.6, cx=-0.1), 0.35, 0.55, hull)
    bevel(deck, 0.06)
    # panel bölmeleri: hafif oluklu kesikler için üstte ince plakalar
    for i, x in enumerate([-3.2, -1.6, 0.0, 1.6]):
        for y in (-1.1, 1.1):
            p = box(f'pl{i}{y}', x + 0.75, y, 1.45, 1.9, 0.55, 0.6, hull)
            bevel(p, 0.03, 2)
    # burun kalkanı (boya 1), köşeli
    nose = prism('nose', [(3.55, -2.2), (4.95, -0.9), (4.95, 0.9), (3.55, 2.2), (3.0, 2.2), (4.2, 0.8), (4.2, -0.8), (3.0, -2.2)],
                 0.2, 0.75, paint1)
    bevel(nose, 0.07)
    # köprü (boya 2) + kanopi
    br = prism('bridge', chamfer_rect(1.6, 1.4, 0.35, cx=2.3), 0.55, 0.95, paint2)
    bevel(br, 0.06)
    can = prism('canopy', chamfer_rect(0.8, 0.9, 0.25, cx=2.55), 0.95, 1.08, glass)
    bevel(can, 0.05)
    # omurga şeridi
    sp = box('spine', -0.8, 0, 6.0, 0.36, 0.55, 0.72, paint1)
    bevel(sp, 0.04)
    # yan raylar (parça yuvası görünümü)
    for y in (-2.62, 2.62):
        r = box('rail', 0.0, y, 4.0, 0.36, 0.35, 0.62, metal)
        bevel(r, 0.05)
    # kıç motor yuvaları
    for y in (-1.25, 1.25):
        e = box('eng', -4.75, y, 0.9, 1.6, 0.1, 0.7, metal_d)
        bevel(e, 0.06)
        for k in range(3):
            fin = box('fin', -4.85, y - 0.5 + k * 0.5, 0.7, 0.08, 0.7, 0.78, metal)
    # uyarı şeridi (kıç köşe)
    s = prism('stripe', [(-4.2, -0.35), (-3.5, -0.35), (-3.5, 0.35), (-4.2, 0.35)], 0.55, 0.62, stripe)
    # perçinler
    for x in (-3.4, -1.8, -0.2, 1.4):
        for y in (-2.05, 2.05):
            cyl('riv', x, y, 0.06, 0.55, 0.62, metal_d, 12)
    # ayrıntı: havalandırma ızgaraları, kapaklar, antenler (parça yuvası olmayan yerlerde)
    for x, y in ((-2.45, -1.1), (-0.85, 1.1), (0.75, -1.1)):
        g = box('grill', x, y, 0.9, 0.55, 0.6, 0.63, metal_d)
        for k in range(5):
            box('slat', x - 0.36 + k * 0.18, y, 0.07, 0.48, 0.6, 0.68, metal)
    for x, y in ((-2.45, 1.1), (0.75, 1.1), (-0.85, -1.1)):
        h = cyl('hatch', x, y, 0.32, 0.6, 0.66, hull_d, 8)
        bevel(h, 0.03)
        cyl('hatch_c', x, y, 0.1, 0.66, 0.7, paint2, 12)
    box('ant', 1.2, 0.6, 0.06, 0.06, 0.6, 1.2, metal)
    # seyir ışıkları
    sphere('lamp_r', 3.4, 2.35, 0.7, 0.1, lamp_r)
    sphere('lamp_g', 3.4, -2.35, 0.7, 0.1, lamp_g)
    sphere('lamp_w', 4.75, 0, 0.78, 0.08, mat('lw', '#444444', 0.3, 0, '#ffe7a0', 8))
    return W, H


def model_frigate_kul():
    """Kül fırkateyni 10x6: kemiksi/organik asimetrik kabuk, kor çatlakları, eğik kristal dikenler."""
    import random
    rnd = random.Random(313)
    W, H = 10, 6
    shell = crack_mat('shell', '#3a3438', '#5a5258', '#ff6aa8', 3.0)
    shell_d = noise_mat('shell_d', '#1c181b', '#2e2a2d', scale=5)
    crystal = mat('crystal', '#7a3a62', 0.2, 0.0, '#ff7ab8', 0.25)
    crystal_hot = mat('crystal_h', '#a04a78', 0.15, 0.0, '#ffb0d6', 1.5)
    # dış kabuk: uzunlamasına yumurtamsı, kenarı kemik gibi dalgalı
    pts = []
    n = 72
    for i in range(n):
        a = 2 * math.pi * i / n
        rx = 4.85 if math.cos(a) > 0 else 4.6
        ry = 2.9
        # burun sivri, kıç geniş: süperelips + dalga
        e = 2.6 if math.cos(a) < 0 else 1.6
        c, s = math.cos(a), math.sin(a)
        x = rx * math.copysign(abs(c) ** (2 / e), c)
        y = ry * math.copysign(abs(s) ** (2 / e), s)
        wob = 1 - 0.06 * (0.5 + 0.5 * math.sin(a * 9 + 1.3)) - 0.03 * rnd.random()
        pts.append((x * wob, y * wob))
    base = prism('base', pts, 0, 0.3, shell_d)
    bevel(base, 0.1, 3)
    # üst kabuk: sırt boyunca yükselen, displace ile organik tümsek
    top = prism('top', [(x * 0.86, y * 0.8) for x, y in pts], 0.3, 0.5, shell)
    sub = top.modifiers.new('sub', 'SUBSURF')
    sub.levels = 3
    sub.render_levels = 3
    tex = bpy.data.textures.new('dsp', 'VORONOI')
    tex.noise_scale = 0.9
    dsp = top.modifiers.new('dsp', 'DISPLACE')
    dsp.texture = tex
    dsp.strength = 0.25
    dsp.texture_coords = 'OBJECT'
    smooth(top)
    # sırt omurgası: ardışık kemik halkaları
    for i in range(7):
        x = -3.4 + i * 1.05
        r = 0.55 - abs(i - 3) * 0.05
        v = sphere(f'vert{i}', x, 0, 0.55, r, shell, sz=0.5)
        v.scale.x = 0.75
    # eğik kristal dikenler: iki yanda, kıça doğru yatık (ateş/yön hissi)
    for side in (-1, 1):
        for i in range(5):
            x = -3.0 + i * 1.5 + rnd.uniform(-0.2, 0.2)
            y = side * (2.0 - 0.15 * abs(i - 2))
            tip = (x - 1.0 - rnd.uniform(0, 0.4), y + side * (0.9 + rnd.uniform(0, 0.4)), 0.5)
            cone(f'sp{side}{i}', (x, y, 0.45), tip, 0.22 + rnd.uniform(0, 0.06), crystal, 5)
    # burunda kor kristal salkımı
    for k in range(4):
        a = rnd.uniform(-0.5, 0.5)
        cone(f'nc{k}', (3.9, 0, 0.5), (4.9, math.sin(a) * 0.9, 0.6 + rnd.uniform(0, 0.3)), 0.25, crystal_hot, 5)
    # kıç "solungaç" motor ağızları
    for y in (-1.3, 0, 1.3):
        o = sphere('maw', -4.25, y, 0.32, 0.38, mat('maw', '#1a0e14', 0.4, 0, '#ff4a90', 1.2), sz=0.5)
    return W, H


def model_station_trade():
    """Ticaret istasyonu 8x8: dönen halka, dört kol, kargo modülleri, merkez kubbe."""
    W, H = 8, 8
    hull = noise_mat('hull', '#8a7f72', '#9a8f80', scale=3)
    hull_d = noise_mat('hull_d', '#5e564e', '#6a6158', scale=4)
    paint1 = noise_mat('paint1', '#d9902f', '#e8a83f', scale=2)
    metal = mat('metal', '#6e6a66', 0.35, 0.8)
    glass = mat('glass', '#1f3a4a', 0.08, 0.0, '#9fd8ff', 2.0)
    cargo = noise_mat('cargo', '#8c6a45', '#6b4f33', scale=6)
    win = mat('win', '#202830', 0.2, 0, '#9fd8ff', 6)
    lamp = mat('lamp', '#333333', 0.3, 0, '#d8ff7a', 10)
    # dış halka (torus)
    bpy.ops.mesh.primitive_torus_add(major_radius=3.35, minor_radius=0.32, major_segments=96, minor_segments=24,
                                     location=(0, 0, 0.4))
    ring = bpy.context.active_object
    ring.scale.z = 0.6
    smooth(link(ring, hull))
    # halka üzerindeki pencere bandı
    for i in range(48):
        a = 2 * math.pi * i / 48
        if i % 6 in (0, 1):
            continue
        b = box('w', 3.35 * math.cos(a), 3.35 * math.sin(a), 0.14, 0.08, 0.55, 0.62, win)
        b.rotation_euler.z = a + math.pi / 2
    # kollar
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        arm = box('arm', 1.75 * math.cos(a), 1.75 * math.sin(a), 2.6, 0.34, 0.15, 0.45, metal)
        arm.rotation_euler.z = a
        bevel(arm, 0.04)
        # kargo kapları kolun iki yanında
        for k, d in enumerate((1.3, 2.1)):
            for s in (-1, 1):
                ox = d * math.cos(a) + s * 0.42 * math.cos(a + math.pi / 2)
                oy = d * math.sin(a) + s * 0.42 * math.sin(a + math.pi / 2)
                c = box('crate', ox, oy, 0.62, 0.42, 0.1, 0.55, cargo)
                c.rotation_euler.z = a
                bevel(c, 0.05)
    # yanaşma kolları (ana eksenlerde), uçta ışık
    for i in range(4):
        a = i * math.pi / 2
        d = box('dock', 3.85 * math.cos(a), 3.85 * math.sin(a), 0.7, 0.5, 0.2, 0.6, paint1)
        d.rotation_euler.z = a
        bevel(d, 0.06)
        sphere('lamp', 3.95 * math.cos(a), 3.95 * math.sin(a), 0.68, 0.1, lamp)
    # merkez: sekizgen gövde + boya kuşak + kubbe
    hub = prism('hub', chamfer_rect(2.6, 2.6, 0.75), 0, 0.75, hull_d)
    bevel(hub, 0.08)
    band = cyl('band', 0, 0, 1.08, 0.75, 0.9, paint1, 8)
    band.rotation_euler.z = math.pi / 8
    bevel(band, 0.04)
    dome = sphere('dome', 0, 0, 0.9, 0.78, glass, sz=0.55)
    for i in range(8):
        a = i * math.pi / 4 + math.pi / 8
        cyl('riv', 1.15 * math.cos(a), 1.15 * math.sin(a), 0.08, 0.75, 0.82, metal, 12)
    return W, H


MODELS = {
    'hull_frigate': model_frigate_kehribar,
    'kul/hull_frigate': model_frigate_kul,
    'station_trade': model_station_trade,
}


# ---------------------------------------------------------------- render

def setup_camera(sc, W, H, scale):
    wu, hu = W + 2 * PAD, H + 2 * PAD
    cam_d = bpy.data.cameras.new('cam')
    cam_d.type = 'ORTHO'
    cam_d.ortho_scale = max(wu, hu)
    cam = bpy.data.objects.new('cam', cam_d)
    cam.location = (0, 0, 20)
    bpy.context.collection.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x = round(wu * CELL * scale / 2)
    sc.render.resolution_y = round(hu * CELL * scale / 2)
    sc.render.resolution_percentage = 100


def setup_light():
    """Önizleme render'ı için 'yıldız' ışığı: sol üstten (oyunla aynı varsayılan yön) + zayıf dolgu."""
    sun = bpy.data.lights.new('sun', 'SUN')
    sun.energy = 3.2
    sun.angle = math.radians(8)
    o = bpy.data.objects.new('sun', sun)
    o.rotation_euler = (math.radians(50), 0, math.radians(135))
    bpy.context.collection.objects.link(o)
    fill = bpy.data.lights.new('fill', 'SUN')
    fill.energy = 0.6
    o2 = bpy.data.objects.new('fill', fill)
    o2.rotation_euler = (math.radians(25), 0, math.radians(-45))
    bpy.context.collection.objects.link(o2)


def setup_passes(sc, outdir, samples):
    """Ham geçişler EXR olarak (doğrusal); renk kodlaması sonra numpy ile yapılır (bkz. post())."""
    sc.cycles.samples = samples
    vl = sc.view_layers[0]
    vl.use_pass_diffuse_color = True
    vl.use_pass_glossy_color = True
    vl.use_pass_normal = True
    vl.use_pass_emit = True
    vl.use_pass_ambient_occlusion = True
    sc.world.light_settings.distance = 0.6
    tree = bpy.data.node_groups.new('comp', 'CompositorNodeTree')
    sc.compositing_node_group = tree
    rl = tree.nodes.new('CompositorNodeRLayers')
    fo = tree.nodes.new('CompositorNodeOutputFile')
    fo.directory = outdir
    fo.file_name = ''
    fo.format.media_type = 'IMAGE'
    fo.format.file_format = 'OPEN_EXR'
    fo.format.color_mode = 'RGBA'
    fo.format.color_depth = '32'
    fo.file_output_items.clear()
    for name in ('Image', 'Alpha', 'Normal', 'Diffuse Color', 'Glossy Color', 'Emission', 'Ambient Occlusion'):
        fo.file_output_items.new('RGBA', name.replace(' ', ''))
        tree.links.new(rl.outputs[name], fo.inputs[-1] if False else fo.inputs[len(fo.file_output_items) - 1])


def load_exr(path):
    import numpy as np
    img = bpy.data.images.load(path)
    w, h = img.size
    a = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1]
    bpy.data.images.remove(img)
    return a


def passes(tmp):
    import glob
    out = {}
    for f in glob.glob(os.path.join(tmp, '*.exr')):
        name = os.path.basename(f).split('.')[0].rstrip('0123456789')
        out[name] = load_exr(f)
        os.remove(f)
    return out


def srgb(x):
    import numpy as np
    x = np.clip(x, 0, 1)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)


def albedo(p):
    """(diffuse + 0.55*glossy renk) * (0.55 + 0.45*AO): gölgesiz ama hafif hacimli."""
    import numpy as np
    rgb = p['DiffuseColor'][..., :3] + 0.3 * p['GlossyColor'][..., :3]
    ao = p['AmbientOcclusion'][..., :1]
    out = srgb(rgb * (0.6 + 0.4 * ao))
    return ink(out, p['Normal'][..., :3], p['Alpha'][..., 0])


def ink(rgb, n, alpha, thresh=0.35, strength=0.85):
    """Çizgi roman mürekkebi: normal süreksizliklerinde (parça/panel sınırı) koyu çizgi (stil rehberi 2)."""
    import numpy as np
    pad = np.pad(n, ((1, 1), (1, 1), (0, 0)), mode='edge')
    g = np.zeros(n.shape[:2])
    for dy, dx in ((0, 1), (1, 0), (1, 1), (1, -1)):
        a = pad[1 + dy:1 + dy + n.shape[0], 1 + dx:1 + dx + n.shape[1]]
        b = pad[1 - dy:1 - dy + n.shape[0], 1 - dx:1 - dx + n.shape[1]]
        g = np.maximum(g, np.linalg.norm(a - b, axis=2))
    m = np.clip((g - thresh) / 0.4, 0, 1) * (alpha > 0.5)
    col = np.array([0x1e, 0x1a, 0x17]) / 255
    k = (m * strength)[..., None]
    return rgb * (1 - k) + col * k


def save(rgb, alpha, path, also_1x=True):
    import numpy as np
    from PIL import Image
    a = np.clip(alpha, 0, 1)
    img = np.dstack([np.clip(rgb, 0, 1), a])
    im = Image.fromarray((img * 255 + 0.5).astype('uint8'), 'RGBA')
    im.save(path + '@2x.png')
    if also_1x:
        # önce çarpılmış alfa ile küçült (kenarda koyu hale olmasın)
        pm = im.convert('RGBa').resize((im.width // 2, im.height // 2), Image.LANCZOS).convert('RGBA')
        pm.save(path + '@1x.png')


def render(key, outdir, samples=48):
    import time
    import numpy as np
    sc = reset()
    DAMAGE_NODES.clear()
    W, H = MODELS[key]()
    sub = 'stations' if key.startswith('station') else 'hulls'
    if '/' in key:
        style, ident = key.split('/')
        folder = os.path.join(outdir, 'variants', style, sub)
    else:
        ident = key
        folder = os.path.join(outdir, sub)
    os.makedirs(folder, exist_ok=True)
    tmp = os.path.join(outdir, '_tmp')
    os.makedirs(tmp, exist_ok=True)
    setup_light()
    setup_camera(sc, W, H, 2)
    base = os.path.join(folder, ident)
    times = {}

    setup_passes(sc, tmp, samples)
    t = time.time()
    bpy.ops.render.render(write_still=False)
    times['main'] = time.time() - t
    p = passes(tmp)
    alpha = p['Alpha'][..., 0]
    save(albedo(p), alpha, base)
    n = p['Normal'][..., :3]
    n = n / np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6)
    n[alpha < 0.01] = (0, 0, 1)
    save(n * 0.5 + 0.5, alpha, base + '_n')     # dünya XY = görüntü XY, Y+ yukarı (OpenGL)
    e = p['Emission'][..., :3]
    ea = np.clip(e.max(axis=2) * 2.0, 0, 1) * alpha
    save(srgb(e / np.maximum(e.max(axis=2, keepdims=True), 1e-6)), ea, base + '_emit')
    save(srgb(p['Image'][..., :3]), alpha, base + '_lit', also_1x=False)

    for v in DAMAGE_NODES:
        v.outputs[0].default_value = 1.0
    t = time.time()
    sc.cycles.samples = max(16, samples // 2)
    bpy.ops.render.render(write_still=False)
    times['dmg'] = time.time() - t
    p = passes(tmp)
    save(albedo(p), alpha, base + '_dmg')
    return folder, ident, times


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    samples = 48
    if '--samples' in args:
        i = args.index('--samples')
        samples = int(args[i + 1])
        del args[i:i + 2]
    outdir = args[0]
    keys = args[1:] or list(MODELS)
    for k in keys:
        folder, ident, t = render(k, outdir, samples)
        print(f'{k}: {folder}/{ident} render {t["main"]:.1f} sn, hasar {t["dmg"]:.1f} sn', flush=True)
