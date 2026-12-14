"""Hero modeller (2. tur)."""
import math
import random

from lib2 import (Kit, MB, chamfer_rect, crystal_mat, glass_mat, glow_mat, hs_mat, inset_poly, mount, nozzle,
                  panelize, pipe, rivets, rot2, tapered, turret)

VITRIN = {'on': False}   # True: silah yuvalarına taret koy (yalnız vitrin görüntüsü)


def kehribar_mats():
    return {
        'hull_d': hs_mat('hull_d', '#4a433d', wear='#8a8076', grime_amt=0.6),
        'hull': hs_mat('hull', '#857868', wear='#cfc5b6', grime_amt=0.55),
        'plate': hs_mat('plate', '#988a78', var=0.1, wear='#d6cbbb', grime_amt=0.55),
        'dark': hs_mat('dark', '#35302c', wear='#6a625a', grime_amt=0.2, metal=0.5),
        'metal': hs_mat('metal', '#77716b', wear='#c8c2ba', metal=0.8, rough=0.35, grime_amt=0.35),
        'rivet': hs_mat('rivet', '#5c5650', wear_amt=0, grime_amt=0, scratch=0, metal=0.8, dmg=False),
        'paint1': hs_mat('paint1', '#dc962c', var=0.05, wear='#e9dccb', wear_amt=1.3, grime_amt=0.45),
        'paint2': hs_mat('paint2', '#5a3a2a', wear='#a08a78', grime_amt=0.3),
        'stripe_y': hs_mat('stripe_y', '#e8b838', wear='#f2ead8', grime_amt=0.3),
        'stripe_k': hs_mat('stripe_k', '#1e1a17', wear_amt=0.3, grime_amt=0),
        'glow': glow_mat('glow', '#9fd8ff', 3.0, '#2a3a44'),
        'warm': glow_mat('warm', '#ffd27a', 3.0, '#443a2a'),
        'engine': glow_mat('engine', '#ffb35a', 6.0, '#5a3a1a'),
        'red': glow_mat('red', '#ff4a3a', 8.0),
        'green': glow_mat('green', '#5aff7a', 8.0),
        'glass': glass_mat('glass'),
    }


def warning_stripes(kit, x0, y0, x1, y1, z, n=6):
    """Çapraz uyarı şeridi: gerçek geometri (eğik paralelkenarlar, dikdörtgene kırpılmış)."""
    kit.mb('stripe_k', 0.0).box((x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0, z, z + 0.02)
    w = (x1 - x0) / n
    sh = (y1 - y0) * 0.8
    i = -int(math.ceil(sh / w)) - 1
    while x0 + i * w < x1:
        xa = x0 + i * w
        cl = lambda x: min(max(x, x0), x1)
        a0, a1 = cl(xa), cl(xa + w * 0.5)
        b0, b1 = cl(xa + sh), cl(xa + w * 0.5 + sh)
        if a1 - a0 > 0.005 or b1 - b0 > 0.005:
            pts = [(a0, y0), (a1, y0), (b1, y1), (b0, y1)]
            # yozlaşmış kenarları tek noktaya indir
            uniq = []
            for q in pts:
                if not uniq or abs(uniq[-1][0] - q[0]) + abs(uniq[-1][1] - q[1]) > 1e-4:
                    uniq.append(q)
            if len(uniq) >= 3:
                kit.mb('stripe_y', 0.0).prism(uniq, z + 0.005, z + 0.025)
        i += 1


def frigate_kehribar():
    """Kehribar fırkateyni 10x6 (hero). Pahlı zırh gövde, katmanlı plakalar, köprü kulesi, iki motor nasel."""
    W, H = 10, 6
    kit = Kit(kehribar_mats(), seed=7)
    outline = chamfer_rect(W - 0.08, H - 0.08, 1.92)
    # 0) alt gövde (koyu)
    kit.mb('hull_d', 0.08, 3).prism(outline, 0.0, 0.3)
    # 1) yan zırh etekleri: üst ve alt kenarda bölümlü plakalar, aralarda ince boşluk
    for sgn in (-1, 1):
        xs = [-2.95, -1.75, -0.55, 0.65, 1.85, 2.95]
        for i in range(len(xs) - 1):
            a, b = xs[i] + 0.03, xs[i + 1] - 0.03
            kit.mb('hull', 0.05, 2).prism([(a, sgn * 2.94), (b, sgn * 2.94), (b, sgn * 2.3), (a, sgn * 2.3)][::sgn], 0.3, 0.52)
            # eteğe pencere sırası
            for k in range(3):
                px = a + (b - a) * (k + 0.5) / 3
                kit.mb('dark', 0.005, 1).box(px, sgn * 2.62, 0.2, 0.12, 0.5, 0.535)
                kit.mb('glow' if (i + k) % 4 else 'warm', 0.0).box(px, sgn * 2.62, 0.14, 0.07, 0.52, 0.54)
        # pahlı köşe zırhları
        for xs_, pts in ((1, [(2.98, sgn * 2.94), (3.1, sgn * 2.94), (4.88, sgn * 1.12), (4.3, sgn * 1.12), (2.98, sgn * 2.35)]),
                         (-1, [(-2.98, sgn * 2.94), (-3.1, sgn * 2.94), (-4.4, sgn * 1.64), (-3.9, sgn * 1.6), (-2.98, sgn * 2.35)])):
            P = pts if sgn > 0 else pts[::-1]
            kit.mb('paint1' if xs_ > 0 else 'hull', 0.05, 2).prism(P, 0.3, 0.56)
    # 2) güverte ve panel ızgarası
    deck = chamfer_rect(7.2, 4.5, 1.25, cx=-0.35)
    kit.mb('hull_d', 0.04, 2).prism(deck, 0.3, 0.42)
    keys = ('plate', 'dark', 'metal', 'glow', 'paint2')
    panelize(kit, deck, -3.95, -2.25, 1.6, -0.5, 0.42, keys, depth=4, min_size=0.45)
    panelize(kit, deck, -3.95, 0.5, 1.6, 2.25, 0.42, keys, depth=4, min_size=0.45)
    # 3) omurga: boya şeridi + iki yanında kanal boruları
    kit.mb('paint1', 0.04, 2).cbox(-1.05, 0, 5.6, 0.62, 0.42, 0.74, 0.12)
    kit.mb('dark', 0.01).box(-1.05, 0, 5.3, 0.16, 0.74, 0.76)
    for i in range(9):
        kit.mb('metal', 0.008, 1).box(-3.6 + i * 0.64, 0, 0.12, 0.5, 0.74, 0.79)
    for sgn in (-1, 1):
        pipe('conduit', [(-4.1, sgn * 0.42, 0.56), (-1.0, sgn * 0.42, 0.56), (1.7, sgn * 0.42, 0.56), (2.1, sgn * 0.6, 0.6)], 0.06, kit.m['metal'])
        pipe('conduit2', [(-4.0, sgn * 0.52, 0.5), (1.5, sgn * 0.52, 0.5)], 0.035, kit.m['dark'])
    warning_stripes(kit, -4.0, -0.28, -3.3, 0.28, 0.76, 5)
    # 4) burun zırhı: iki katman kehribar chevron
    nose_out = [(3.2, -2.3), (4.93, -0.95), (4.93, 0.95), (3.2, 2.3), (2.65, 2.3), (4.15, 0.85), (4.15, -0.85), (2.65, -2.3)]
    kit.mb('paint1', 0.06, 3).prism(nose_out, 0.3, 0.72)
    nose_in = [(2.9, -1.75), (3.95, -0.7), (3.95, 0.7), (2.9, 1.75), (2.55, 1.75), (3.5, 0.62), (3.5, -0.62), (2.55, -1.75)]
    kit.mb('hull', 0.04, 2).prism(nose_in, 0.3, 0.64)
    rivets(kit, 'rivet', 3.25, -0.5, 4.75, 0.5, 0.72, step=0.25, edges='r')
    # sensör kubbesi burunda
    kit.mb('dark', 0.01).cyl(4.55, 0, 0.22, 0.6, 0.75, 20)
    kit.mb('glass', 0.0).sphere(4.55, 0, 0.75, 0.16, sz=0.6)
    # 5) köprü kulesi (basamaklı)
    kit.mb('hull_d', 0.05, 2).cbox(2.25, 0, 1.9, 2.0, 0.42, 0.78, 0.45)
    kit.mb('paint2', 0.05, 2).cbox(2.3, 0, 1.55, 1.55, 0.78, 1.05, 0.38)
    kit.mb('hull', 0.04, 2).cbox(2.35, 0, 1.15, 1.1, 1.05, 1.24, 0.3)
    kit.mb('glass', 0.02).prism([(2.62, -0.42), (2.95, -0.22), (2.95, 0.22), (2.62, 0.42), (2.45, 0.3), (2.45, -0.3)], 1.24, 1.34)
    for i in range(6):   # köprü pencere bandı (ön yüzde)
        y = -0.55 + i * 0.22
        kit.mb('glow', 0.0).box(3.0, y, 0.05, 0.12, 0.9, 1.0)
    kit.mb('metal', 0.0).tube((1.95, 0.25, 1.24), (1.95, 0.25, 1.75), 0.025, 8)
    kit.mb('metal', 0.01).cyl(1.95, -0.3, 0.2, 1.24, 1.3, 20)
    kit.mb('metal', 0.0).sphere(1.95, -0.3, 1.32, 0.18, sz=0.35)
    kit.mb('glow', 0.0).sphere(1.95, -0.3, 1.38, 0.05)
    # 6) silah yuvaları (parça gelince taret oturur)
    for x, y in ((-2.2, 1.45), (-2.2, -1.45), (0.6, 1.45), (0.6, -1.45)):
        mount(kit, x, y, 0.42, 0.62)
        if VITRIN['on']:
            turret(kit, x, y, 0.42, 0.62, ang=0.0)
    # 7) kıç: iki motor naseli, ısı kanatçıkları, memeler
    for sgn in (-1, 1):
        y = sgn * 1.3
        kit.mb('hull_d', 0.05, 2).cbox(-4.25, y, 1.35, 1.7, 0.2, 0.72, 0.25)
        kit.mb('metal', 0.03).cbox(-4.25, y, 1.0, 1.35, 0.72, 0.8, 0.18)
        for k in range(5):
            kit.mb('dark', 0.006, 1).box(-4.25, y - 0.5 + k * 0.25, 0.9, 0.08, 0.8, 0.88)
        for k, dy in enumerate((-0.45, 0.45)):
            nozzle(kit, -4.88, y + dy, 0.28, 0.45, 0.32)
    kit.mb('dark', 0.03).cbox(-4.5, 0, 0.9, 0.9, 0.2, 0.6, 0.2)
    for k in range(3):
        kit.mb('metal', 0.008, 1).box(-4.5, -0.3 + k * 0.3, 0.75, 0.1, 0.6, 0.66)
    # seyir ışıkları
    kit.mb('red', 0.0).sphere(3.25, 2.42, 0.62, 0.08)
    kit.mb('green', 0.0).sphere(3.25, -2.42, 0.62, 0.08)
    kit.mb('warm', 0.0).sphere(-4.9, 0.0, 0.62, 0.07)
    kit.finish()
    return W, H


# ====================================================================== Kül

def ash_mat(name, base, wear, crack_glow='#ff5aa0', crack=1.0, crack_scale=0.7):
    """Kül kabuğu: hs_mat + kıvrımlı kor çatlakları (emisyon), çatlak kenarı koyu."""
    import lib2
    m = hs_mat(name, base, var=0.08, wear=wear, wear_amt=0.8, grime='#140d12', grime_amt=0.7, metal=0.0,
               rough=0.8, scratch=0.0, noise_scale=6.0)
    if crack <= 0:
        return m
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    tc = nt.nodes.new('ShaderNodeTexCoord')
    nz = lib2._n(nt, 'ShaderNodeTexNoise', Scale=2.5, Detail=6.0)
    nt.links.new(tc.outputs['Object'], nz.inputs['Vector'])
    warp = nt.nodes.new('ShaderNodeVectorMath')
    warp.operation = 'MULTIPLY_ADD'
    nt.links.new(nz.outputs['Color'], warp.inputs[0])
    warp.inputs[1].default_value = (0.5, 0.5, 0.5)
    nt.links.new(tc.outputs['Object'], warp.inputs[2])
    vor = nt.nodes.new('ShaderNodeTexVoronoi')
    vor.feature = 'DISTANCE_TO_EDGE'
    vor.inputs['Scale'].default_value = crack_scale
    nt.links.new(warp.outputs[0], vor.inputs['Vector'])
    # çatlak maskesi: kenara çok yakın = 1; ayrıca ikinci gürültüyle yer yer kesik
    c1 = lib2._math(nt, 'LESS_THAN', vor.outputs['Distance'], 0.014)
    gate = lib2._n(nt, 'ShaderNodeTexNoise', Scale=1.2, Detail=2.0)
    nt.links.new(tc.outputs['Object'], gate.inputs['Vector'])
    g2 = lib2._math(nt, 'GREATER_THAN', gate.outputs['Fac'], 0.53)
    cm = lib2._math(nt, 'MULTIPLY', c1, g2)
    # kenar halesi (koyu yanık)
    halo = lib2._math(nt, 'MULTIPLY', lib2._math(nt, 'LESS_THAN', vor.outputs['Distance'], 0.06), g2)
    base_in = b.inputs['Base Color'].links[0].from_socket
    dark = lib2._mix(nt, lib2._math(nt, 'MULTIPLY', halo, 0.6), base_in, lib2.hexc('#120a0e'))
    col = lib2._mix(nt, cm, dark, lib2.hexc('#ff9ac8'))
    nt.links.new(col, b.inputs['Base Color'])
    b.inputs['Emission Color'].default_value = lib2.hexc(crack_glow)
    nt.links.new(lib2._math(nt, 'MULTIPLY', cm, 5.0 * crack), b.inputs['Emission Strength'])
    return m


def kul_mats():
    return {
        'core': glow_mat('core', '#ff3a8a', 0.35, '#3a0f26'),
        'under': ash_mat('under', '#1e191d', '#3a3238', crack=0),
        'shell': ash_mat('shell', '#3e373d', '#8a7e86', crack=0.8),
        'shell2': ash_mat('shell2', '#544a52', '#a89aa4', crack=0.5, crack_scale=1.1),
        'bone': ash_mat('bone', '#8a7f78', '#cfc4b8', crack=0),
        'dark': ash_mat('dark', '#221c21', '#4a4048', crack=0),
        'crystal': crystal_mat('crystal', '#5a1f46', '#ff6ab0', 1.4),
        'crystal_hot': crystal_mat('crystal_hot', '#8a2f66', '#ffc0e0', 3.0),
        'maw': glow_mat('maw', '#ff4a9a', 6.0, '#3a0a1e'),
        'rivet': hs_mat('rivet', '#3a3238', wear_amt=0, grime_amt=0, scratch=0, dmg=False),
    }


def frigate_kul():
    """Kül fırkateyni 10x6 (hero): öne bakan ok biçimli, kat kat binen obsidyen-kül kabuk plakaları (kanat uçları geriye
    iğne gibi uzar), aralarından sızan kor, sırtta ve burunda kıymık kristal salkımları, yanlarda kemik dikenler,
    kıçta üç kor ağız. Bilerek hafif asimetrik."""
    W, H = 10, 6
    rng = random.Random(313)
    kit = Kit(kul_mats(), seed=313)

    def hw(x):   # gövde yarı genişliği (burun sivri, kıç dolgun)
        t = (x + 0.6) / 4.6
        return max(0.0, 2.45 * (1 - abs(t) ** 2.0) ** 0.6) if abs(t) < 1 else 0.0

    # 1) kor alt katman (plaka aralarından görünür) + koyu alt kabuk
    xs_ = [-4.4 + 8.4 * i / 24 for i in range(25)]
    core = [(x, hw(x) * 0.8) for x in xs_] + [(x, -hw(x) * 0.8) for x in xs_[::-1]]
    kit.mb('core', 0.0).prism(core, 0.02, 0.14)
    kit.mb('under', 0.05, 2).prism([(x * 1.0, y * 1.08) for x, y in core], 0.0, 0.1)

    def chevron(x, w, depth, wing):
        """Ok ucu plaka: ön uç x+depth, kanat uçları geriye ve dışa iğne gibi."""
        return [(x + depth, 0.0), (x + depth * 0.2, w * 0.92), (x - depth * 0.5 - wing, w + wing * 0.45),
                (x - depth * 0.35, w * 0.55), (x - depth * 0.55, 0.0),
                (x - depth * 0.35, -w * 0.55), (x - depth * 0.5 - wing, -w - wing * 0.45), (x + depth * 0.2, -w * 0.92)]

    # 2) kabuk: kıçtan buruna 7 ok plaka; her biri iki kat (dış kabuk + iç sırt), öndeki üste biner
    xs = [-3.7, -2.65, -1.6, -0.55, 0.5, 1.55, 2.6]
    for i, x in enumerate(xs):
        w = hw(x) * 0.95
        z0 = 0.12 + i * 0.06
        wing = 0.35 + 0.25 * (1 - abs(i - 3) / 3)
        key = 'shell' if i % 2 == 0 else 'shell2'
        outer = chevron(x, w, 0.75, wing)
        kit.mb(key, 0.05, 2).prism(outer, z0, z0 + 0.2)
        inner = [(px * 0.97 + x * 0.03, py * 0.62) for px, py in chevron(x, w, 0.62, wing * 0.4)]
        kit.mb('shell2' if key == 'shell' else 'shell', 0.04, 2).prism(inner, z0 + 0.2, z0 + 0.3)
        # orta sırt kemiği
        kit.mb('bone', 0.03, 2).prism([(x + 0.62, 0), (x + 0.1, 0.13), (x - 0.35, 0.09), (x - 0.42, 0), (x - 0.35, -0.09), (x + 0.1, -0.13)], z0 + 0.3, z0 + 0.38)
        # plaka arka kenarında küçük kemik dişleri (geriye)
        for sgn in (-1, 1):
            for k in range(2):
                yy = sgn * w * (0.6 + 0.25 * k)
                kit.mb('bone', 0.0).shard((x - 0.2, yy, z0 + 0.2), (x - 0.62 - 0.1 * k, yy * 1.08, z0 + 0.16), 0.05, 5)
    # 3) burun: uzun kristal mızrak + salkım
    kit.mb('crystal_hot', 0.0).shard((3.2, 0.0, 0.6), (4.98, 0.05, 0.75), 0.26, 6, 0.3)
    for k in range(8):
        a = rng.choice((-1, 1)) * rng.uniform(0.25, 0.9)
        L = rng.uniform(0.5, 1.05)
        bx = 3.35 + rng.uniform(-0.2, 0.2)
        by = rng.uniform(-0.2, 0.2)
        tip = (min(4.9, bx + L * math.cos(a)), by + L * math.sin(a), 0.55 + rng.uniform(0.0, 0.3))
        kit.mb('crystal', 0.0).shard((bx, by, 0.5), tip, rng.uniform(0.08, 0.14), 6, rng.random())
    # 4) yan kemik dikenleri: gövde kenarından geriye-dışa (kanat uçlarının arasında)
    for sgn in (-1, 1):
        for i, x in enumerate((-3.15, -2.1, -1.05, 0.0, 1.05, 2.1)):
            if sgn < 0 and i == 2:
                continue  # asimetri: kırık diken
            w = hw(x)
            L = 0.55 + 0.35 * (1 - abs(i - 2.5) / 2.5)
            kit.mb('bone', 0.0).shard((x, sgn * w * 0.85, 0.18), (x - L * 0.9, sgn * min(2.98, w + L * 0.55), 0.12), 0.09, 5)
    # 5) sırt kristal salkımları (dikiş yerlerinden çıkar, asimetrik)
    for (cx, cy, n, big) in ((-1.15, 0.8, 9, True), (1.1, -0.75, 7, True), (-3.0, -0.6, 5, False)):
        for k in range(n):
            a = rng.uniform(0, 2 * math.pi)
            L = rng.uniform(0.55, 1.1) * (1.35 if big else 1.0)
            kit.mb('crystal_hot' if k == 0 else 'crystal', 0.0).shard(
                (cx + rng.uniform(-0.1, 0.1), cy + rng.uniform(-0.1, 0.1), 0.5),
                (cx + L * math.cos(a) * 0.7 - 0.25, cy + L * math.sin(a) * 0.7, 0.7 + L * 0.8), rng.uniform(0.11, 0.19), 6, rng.random())
    # 6) kıç: üç kor ağız, her biri kemik diş tacıyla çevrili
    for y in (-1.05, 0.05, 1.1):
        kit.mb('dark', 0.03).cyl(-4.2, y, 0.34, 0.05, 0.24, 20)
        kit.mb('maw', 0.0).sphere(-4.28, y, 0.2, 0.24, sz=0.35)
        for k in range(7):
            a = math.pi / 2 + math.pi * k / 6
            bx, by = -4.2 + 0.3 * math.cos(a), y + 0.3 * math.sin(a)
            kit.mb('bone', 0.0).shard((bx, by, 0.2), (bx + 0.28 * math.cos(a), by + 0.28 * math.sin(a), 0.16), 0.05, 5)
    kit.finish()
    return W, H


# ====================================================================== Dretnot

def dreadnought():
    """Kehribar dretnotu 40x14 (hero): kat kat zırh kuşakları, iki basamaklı köprü kulesi, merkez hendekte boru demeti,
    altı çift ağır silah yuvası, yan hangar ağızları, radyatör dizileri, altı büyük meme."""
    W, H = 40, 14
    kit = Kit(kehribar_mats(), seed=40)
    rng = kit.rng
    outline = [(-14, 7), (10, 7), (16, 6), (19, 4.1), (20, 3), (20, -3), (19, -4.1), (16, -6), (10, -7), (-14, -7),
               (-17, -6), (-19, -5), (-20, -4), (-20, 4), (-19, 5), (-17, 6)]
    outline = [(x * 0.995, y * 0.99) for x, y in outline]
    kit.mb('hull_d', 0.12, 3).prism(outline, 0.0, 0.5)
    # 1) dış zırh kuşağı: kenar boyunca bölümlü plakalar (iki katman)
    belt = inset_poly(outline, 0.0)
    belt_in = inset_poly(outline, 1.25)
    n = len(belt)
    for i in range(n):
        p0, p1 = belt[i], belt[(i + 1) % n]
        q0, q1 = belt_in[i], belt_in[(i + 1) % n]
        L = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
        segs = max(1, int(L / 2.2))
        for k in range(segs):
            t0, t1 = k / segs + 0.006, (k + 1) / segs - 0.006
            lerp = lambda a, b, t: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
            quad = [lerp(p0, p1, t0), lerp(p0, p1, t1), lerp(q0, q1, t1), lerp(q0, q1, t0)]
            key = 'paint1' if (p0[0] > 15 and p1[0] > 15) else ('hull' if k % 3 else 'plate')
            kit.mb(key, 0.06, 2).prism(quad, 0.5, 0.82)
            # kuşak üstü pencere/lamba sırası
            if key != 'paint1' and rng.random() < 0.7:
                mx, my = lerp(lerp(p0, p1, (t0 + t1) / 2), lerp(q0, q1, (t0 + t1) / 2), 0.55)
                ang = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
                for j in range(-2, 3):
                    ox, oy = rot2(j * 0.32, 0, ang)
                    kit.mb('dark', 0.005, 1).box(mx + ox, my + oy, 0.22, 0.14, 0.8, 0.835, ang)
                    kit.mb('glow' if rng.random() < 0.8 else 'warm', 0.0).box(mx + ox, my + oy, 0.15, 0.08, 0.82, 0.845, ang)
    # 2) iç güverte + panel ızgarası (merkez hendeğin iki yanı)
    deck = inset_poly(outline, 1.3)
    kit.mb('hull_d', 0.05, 2).prism(deck, 0.5, 0.66)
    keys = ('plate', 'dark', 'metal', 'glow', 'paint2')
    # renk bölgeleme: dört enine bölüm, plaka tonu ve vurgu boyası dönüşümlü (değer hiyerarşisi)
    zones = ((-17.5, -9.2, 'hull', 'paint1'), (-9.2, -1.0, 'plate', 'paint2'), (-1.0, 7.4, 'hull', 'paint2'), (7.4, 15.5, 'plate', 'paint1'))
    for (xa, xb, pk, ak) in zones:
        for (y0, y1) in ((-5.6, -1.1), (1.1, 5.6)):
            panelize(kit, deck, xa, y0, xb, y1, 0.66, (pk, 'dark', 'metal', 'glow', ak), depth=5, min_size=0.7)
    # bölüm sınırlarında kehribar enine kuşaklar
    for xb in (-9.2, 7.4):
        for sgn in (-1, 1):
            kit.mb('paint1', 0.03, 2).box(xb, sgn * 3.35, 0.34, 4.5, 0.66, 0.92)
            rivets(kit, 'rivet', xb - 0.1, sgn * 3.35 - 2.1, xb + 0.1, sgn * 3.35 + 2.1, 0.92, step=0.35, edges='l')
    # 3) merkez hendek: koyu kanal, boru demeti, köprü kirişleri
    kit.mb('dark', 0.03).box(-1.5, 0, 33.5, 2.0, 0.5, 0.6)
    for j, y in enumerate((-0.65, -0.3, 0.05, 0.4, 0.7)):
        r = 0.13 if j % 2 == 0 else 0.09
        pipe('trunk', [(-18.0, y, 0.72), (-6, y, 0.72), (6, y, 0.72), (14.5, y, 0.72)], r, kit.m['metal' if j % 2 == 0 else 'paint2'])
    for x in range(-17, 15, 3):
        kit.mb('hull', 0.03).cbox(x + 0.5, 0, 0.45, 2.25, 0.6, 0.95, 0.08)
        rivets(kit, 'rivet', x + 0.3, -1.05, x + 0.7, 1.05, 0.95, step=0.3, edges='lr')
    # 4) silah yuvaları: altı çift ağır + burunda iki
    for x in (-13.2, -6.6, -3.2, 1.2, 4.6, 10.6):
        for s in (-1, 1):
            y = s * 3.6
            kit.mb('hull', 0.05, 2).cbox(x, y, 2.3, 2.3, 0.66, 0.9, 0.5)
            mount(kit, x, y, 0.95, 0.9)
            if VITRIN['on']:
                turret(kit, x, y, 0.95, 0.9, ang=0.0, barrels=3)
    for s in (-1, 1):
        mount(kit, 17.2, s * 1.6, 0.6, 0.82)
        if VITRIN['on']:
            turret(kit, 17.2, s * 1.6, 0.6, 0.82, ang=0.0)
    # 5) burun: kat kat kehribar zırh chevron + koç
    for k, (sh, z1, key) in enumerate(((0.0, 1.0, 'paint1'), (0.75, 1.15, 'hull'), (1.5, 1.3, 'paint1'))):
        pts = [(15.4 - sh, -5.2 + sh * 0.9), (19.6 - sh, -2.3 + sh * 0.35), (19.6 - sh, 2.3 - sh * 0.35), (15.4 - sh, 5.2 - sh * 0.9),
               (14.6 - sh, 5.2 - sh * 0.9), (18.3 - sh, 2.0 - sh * 0.3), (18.3 - sh, -2.0 + sh * 0.3), (14.6 - sh, -5.2 + sh * 0.9)]
        kit.mb(key, 0.07, 3).prism(pts, 0.5, z1)
    warning_stripes(kit, 14.0, -0.5, 16.0, 0.5, 1.0, 6)
    kit.mb('dark', 0.02).cyl(19.0, 0, 0.45, 0.8, 1.1, 24)
    kit.mb('glass', 0.0).sphere(19.0, 0, 1.1, 0.34, sz=0.5)
    # 6) iki basamaklı köprü kulesi
    for bx, big in ((6.5, True), (-9.5, False)):
        s = 1.0 if big else 0.75
        kit.mb('hull_d', 0.08, 2).cbox(bx, 0, 4.6 * s, 4.2 * s, 0.6, 1.2, 1.0 * s)
        kit.mb('paint2', 0.07, 2).cbox(bx + 0.2, 0, 3.6 * s, 3.2 * s, 1.2, 1.6, 0.8 * s)
        kit.mb('hull', 0.06, 2).cbox(bx + 0.35, 0, 2.6 * s, 2.2 * s, 1.6, 1.95, 0.6 * s)
        kit.mb('plate', 0.04, 2).cbox(bx + 0.45, 0, 1.6 * s, 1.3 * s, 1.95, 2.15, 0.35 * s)
        # pencere bantları her basamağın ön ve yan yüzünde
        for lvl, (hw_, hh, z) in enumerate(((2.3 * s, 2.1 * s, 1.5), (1.8 * s, 1.6 * s, 1.85))):
            for j in range(int(8 * s)):
                y = -hh * 0.75 + j * (hh * 1.5) / max(1, int(8 * s) - 1)
                kit.mb('glow', 0.0).box(bx + 0.2 + hw_ - 0.02 + lvl * 0.15, y, 0.06, 0.13, z - 0.15, z - 0.05)
        kit.mb('glass', 0.02).prism([(bx + 0.9 * s, -0.45 * s), (bx + 1.25 * s, -0.25 * s), (bx + 1.25 * s, 0.25 * s), (bx + 0.9 * s, 0.45 * s), (bx + 0.6 * s, 0.3 * s), (bx + 0.6 * s, -0.3 * s)], 2.15, 2.25)
        # anten ve radar
        kit.mb('metal', 0.0).tube((bx - 0.4 * s, 0.45, 2.15), (bx - 0.4 * s, 0.45, 3.0), 0.04, 8)
        kit.mb('metal', 0.01).cyl(bx - 0.3 * s, -0.5 * s, 0.38 * s, 2.15, 2.22, 24)
        kit.mb('metal', 0.0).sphere(bx - 0.3 * s, -0.5 * s, 2.26, 0.32 * s, sz=0.3)
        kit.mb('red', 0.0).sphere(bx - 0.4 * s, 0.45, 3.0, 0.07)
    # 7) yan hangar ağızları (orta bölüm)
    for s in (-1, 1):
        for x in (-1.0, 1.6):
            y = s * 6.05
            kit.mb('dark', 0.01).box(x, y, 2.0, 0.7, 0.55, 0.84)
            for k in range(5):
                kit.mb('warm' if k % 2 else 'glow', 0.0).box(x - 0.8 + k * 0.4, y - s * 0.3, 0.12, 0.06, 0.84, 0.86)
            warning_stripes(kit, x - 1.0, y + (0.35 if s > 0 else -0.6), x + 1.0, y + (0.6 if s > 0 else -0.35), 0.82, 8)
    # 8) radyatör dizileri (kıç yarısında)
    for s in (-1, 1):
        for x in (-16.5, -15.2):
            kit.mb('dark', 0.02).box(x, s * 3.6, 1.0, 2.6, 0.66, 0.8)
            for k in range(9):
                kit.mb('metal', 0.006, 1).box(x, s * 3.6 - 1.15 + k * 0.29, 0.9, 0.07, 0.8, 0.98)
    # 9) kıç: motor bloğu + altı büyük meme
    kit.mb('hull_d', 0.08, 2).cbox(-18.8, 0, 2.6, 8.6, 0.3, 1.1, 0.6)
    kit.mb('metal', 0.05).cbox(-18.6, 0, 2.0, 7.6, 1.1, 1.2, 0.4)
    for k in range(12):
        kit.mb('dark', 0.006, 1).box(-18.6, -3.4 + k * 0.62, 1.8, 0.14, 1.2, 1.28)
    for y in (-3.1, -1.85, -0.6, 0.6, 1.85, 3.1):
        nozzle(kit, -19.4, y, 0.55, 0.65, 0.7)
    for s in (-1, 1):
        kit.mb('red' if s > 0 else 'green', 0.0).sphere(15.8, s * 6.0, 0.86, 0.13)
    kit.finish()
    return W, H


# ====================================================================== İstasyon

def station_trade():
    """Ticaret istasyonu 8x8 (hero): çok katlı merkez, 16 bölümlü yaşam halkası, kafes kollar, güneş panelleri,
    yanaşma kolları ve konteynerler."""
    W, H = 8, 8
    m = kehribar_mats()
    m['solar'] = hs_mat('solar', '#1f3550', var=0.12, wear='#4a6a8a', wear_amt=0.4, grime_amt=0.2, metal=0.6, rough=0.2)
    m['cargo_a'] = hs_mat('cargo_a', '#8c5a35', var=0.1, wear='#c8a07a')
    m['cargo_b'] = hs_mat('cargo_b', '#3a6a7a', var=0.1, wear='#8ab0b8')
    m['cargo_c'] = hs_mat('cargo_c', '#9a8a3a', var=0.1, wear='#d8cc8a')
    kit = Kit(m, seed=88)
    rng = kit.rng
    # 1) yaşam halkası: 16 bölüm, her biri pahlı modül + çatı plakası + pencere sırası
    R = 3.2
    N = 16
    for i in range(N):
        a = 2 * math.pi * (i + 0.5) / N
        cx, cy = R * math.cos(a), R * math.sin(a)
        seg = 2 * math.pi * R / N
        kit.mb('hull', 0.06, 2).cbox(cx, cy, seg * 0.86, 0.78, 0.2, 0.6, 0.12, rot=a + math.pi / 2)
        kit.mb('plate', 0.03).cbox(cx, cy, seg * 0.62, 0.44, 0.6, 0.7, 0.08, rot=a + math.pi / 2)
        if i % 2:
            for k in range(4):
                vx, vy = rot2((k - 1.5) * 0.1, 0, a + math.pi / 2)
                kit.mb('dark', 0.004, 1).box(cx + vx, cy + vy, 0.05, 0.26, 0.7, 0.73, a + math.pi / 2)
        else:
            kit.mb('metal', 0.01).cyl(cx, cy, 0.1, 0.7, 0.76, 16)
        for s in (-1, 1):
            ox, oy = rot2(0, s * 0.33, a + math.pi / 2)
            for k in range(3):
                kx, ky = rot2((k - 1) * seg * 0.22, 0, a + math.pi / 2)
                kit.mb('glow' if rng.random() < 0.75 else 'warm', 0.0).box(cx + ox + kx, cy + oy + ky, 0.13, 0.06, 0.56, 0.64, a + math.pi / 2)
        # bölüm birleşim kelepçesi
        b = a + math.pi / N
        kit.mb('paint1' if i % 4 == 0 else 'metal', 0.03).cbox(R * math.cos(b), R * math.sin(b), 0.2, 0.92, 0.15, 0.66, 0.05, rot=b + math.pi / 2)
    kit.mb('dark', 0.0).torus(0, 0, 0.3, R, 0.18, nu=96, nv=12, sz=0.6)
    # 2) kafes kollar (4, çapraz) + boru
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        for s in (-1, 1):
            ox, oy = rot2(0, s * 0.16, a)
            kit.mb('metal', 0.0).tube((1.3 * math.cos(a) + ox, 1.3 * math.sin(a) + oy, 0.4), (2.85 * math.cos(a) + ox, 2.85 * math.sin(a) + oy, 0.4), 0.05, 10)
        for k in range(7):
            d = 1.35 + k * 0.24
            p, q = rot2(d, -0.16, a), rot2(d + 0.24, 0.16 if k % 2 == 0 else -0.16, a)
            q2 = rot2(d + 0.24, -0.16 if k % 2 == 0 else 0.16, a)
            kit.mb('metal', 0.0).tube((p[0], p[1], 0.4), (q[0], q[1], 0.4), 0.025, 6)
        pipe('feed', [(1.2 * math.cos(a), 1.2 * math.sin(a), 0.5), (2.0 * math.cos(a), 2.0 * math.sin(a), 0.52), (2.85 * math.cos(a), 2.85 * math.sin(a), 0.5)], 0.045, kit.m['paint1'])
    # 3) güneş panelleri: dört ana eksen arasında halkanın içinde, ızgaralı
    for i in range(4):
        a = i * math.pi / 2
        cx, cy = 2.05 * math.cos(a), 2.05 * math.sin(a)
        kit.mb('metal', 0.0).tube((1.25 * math.cos(a), 1.25 * math.sin(a), 0.3), (2.85 * math.cos(a), 2.85 * math.sin(a), 0.3), 0.04, 8)
        for s in (-1, 1):
            for k in range(3):
                d = 1.6 + k * 0.42
                px, py = rot2(d, s * 0.42, a)
                kit.mb('solar', 0.015).box(px, py, 0.36, 0.55, 0.26, 0.31, a)
                kit.mb('metal', 0.0).box(px, py, 0.36, 0.025, 0.31, 0.33, a)
                kit.mb('metal', 0.0).box(px, py, 0.025, 0.55, 0.31, 0.33, a)
    # 4) yanaşma kolları (ana eksenler, halkanın dışı) + kenet + ışık
    for i in range(4):
        a = i * math.pi / 2
        cx, cy = 3.72 * math.cos(a), 3.72 * math.sin(a)
        kit.mb('paint1', 0.05, 2).cbox(cx, cy, 0.62, 0.5, 0.2, 0.62, 0.1, rot=a)
        ex, ey = 3.98 * math.cos(a), 3.98 * math.sin(a)
        kit.mb('dark', 0.02).cbox(ex, ey, 0.12, 0.62, 0.25, 0.58, 0.04, rot=a)
        lx, ly = rot2(3.9, 0.36, a)
        kit.mb('green', 0.0).sphere(lx, ly, 0.6, 0.06)
        lx, ly = rot2(3.9, -0.36, a)
        kit.mb('red', 0.0).sphere(lx, ly, 0.6, 0.06)
    # konteyner yığınları (kollar boyunca, halkanın içinde)
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        for k, d in enumerate((1.6, 2.1, 2.55)):
            for s in (-1, 1):
                px, py = rot2(d, s * 0.38, a)
                key = rng.choice(('cargo_a', 'cargo_b', 'cargo_c'))
                kit.mb(key, 0.02).box(px, py, 0.4, 0.26, 0.3, 0.52, a)
                kit.mb('dark', 0.0).box(px, py, 0.4, 0.03, 0.52, 0.53, a)
    # 5) merkez: üç kat sekizgen, pencere bantları, kubbe ve kaburgaları, anten direği, çanak
    kit.mb('hull_d', 0.08, 3).prism(chamfer_rect(2.8, 2.8, 0.82), 0.0, 0.8)
    kit.mb('paint1', 0.05, 2).prism(chamfer_rect(2.4, 2.4, 0.7), 0.8, 0.98)
    kit.mb('hull', 0.05, 2).prism(chamfer_rect(1.95, 1.95, 0.57), 0.98, 1.2)
    for i in range(8):
        a = i * math.pi / 4 + math.pi / 8
        for k in range(3):
            px, py = rot2(1.21, (k - 1) * 0.2, a)
            kit.mb('glow', 0.0).box(px, py, 0.05, 0.1, 0.9, 0.96, a)
        rx, ry = rot2(1.32, 0, a)
        kit.mb('metal', 0.02).box(rx, ry, 0.2, 0.3, 0.6, 0.86, a)
    kit.mb('glass', 0.0).sphere(0, 0, 1.2, 0.72, sz=0.5, u=48, v=16)
    for i in range(8):
        a = i * math.pi / 4
        pts = [(0.72 * math.cos(a) * t, 0.72 * math.sin(a) * t, 1.2 + 0.36 * math.sqrt(max(0, 1 - t * t))) for t in (1.0, 0.7, 0.35, 0.0)]
        pipe('rib', pts, 0.035, kit.m['metal'])
    kit.mb('metal', 0.02).cyl(0, 0, 0.14, 1.5, 1.62, 16)
    kit.mb('metal', 0.0).tube((0, 0, 1.6), (0, 0, 2.4), 0.03, 8)
    kit.mb('warm', 0.0).sphere(0, 0, 2.4, 0.06)
    # çanak anten (merkezin yanında)
    kit.mb('metal', 0.0).tube((0.95, -0.95, 1.0), (1.15, -1.15, 1.3), 0.04, 8)
    kit.mb('plate', 0.0).sphere(1.15, -1.15, 1.32, 0.32, sz=0.25)
    kit.mb('dark', 0.0).sphere(1.15, -1.15, 1.37, 0.06)
    kit.finish()
    return W, H
