"""Asteroitler: gerçek 3B yer değiştirmeli kaya modelleri, üstten ortografik render -> sprite + normal.
Kullanım: python asteroidlib.py <çıktı_klasörü>   (8 biçim; asteroid_<i>.png RGBA albedo, asteroid_<i>_n.png normal + A = cevher damarı)
Albedo nötr gri-kahve: oyun maden rengine göre boyar. Disk, karenin %86'sını doldurur (AsteroidArt ile aynı)."""
import bpy, bmesh, sys, os, math, random, time
import numpy as np
from mathutils import Vector, noise as mnoise
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import render2, atlas

N = 8; TILE = 256; SS = 3; SMP = int(os.environ.get('SMP', 32))


def rock_mat():
    m = bpy.data.materials.new('rock'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial'); bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
    geo = nt.nodes.new('ShaderNodeTexCoord')
    n1 = nt.nodes.new('ShaderNodeTexNoise'); n1.inputs['Scale'].default_value = 1.6; n1.inputs['Detail'].default_value = 6; n1.inputs['Roughness'].default_value = 0.6
    n2 = nt.nodes.new('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value = 14; n2.inputs['Detail'].default_value = 5; n2.inputs['Roughness'].default_value = 0.7
    r1 = nt.nodes.new('ShaderNodeValToRGB'); e = r1.color_ramp.elements
    e[0].position = 0.3; e[0].color = (0.055, 0.05, 0.047, 1); e[1].position = 0.7; e[1].color = (0.21, 0.19, 0.17, 1)
    mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 0.55
    r2 = nt.nodes.new('ShaderNodeValToRGB'); r2.color_ramp.elements[0].color = (0.45, 0.45, 0.45, 1); r2.color_ramp.elements[1].color = (1.5, 1.5, 1.5, 1)
    # cevher damarı: ince sırt gürültüsü (emisyon geçişine maske olarak yazılır)
    n3 = nt.nodes.new('ShaderNodeTexNoise'); n3.inputs['Scale'].default_value = 2.3; n3.inputs['Detail'].default_value = 3; n3.inputs['Distortion'].default_value = 0.8
    ab = nt.nodes.new('ShaderNodeMath'); ab.operation = 'SUBTRACT'; ab.inputs[1].default_value = 0.5
    ab2 = nt.nodes.new('ShaderNodeMath'); ab2.operation = 'ABSOLUTE'
    vr = nt.nodes.new('ShaderNodeMapRange'); vr.interpolation_type = 'SMOOTHSTEP'; vr.inputs[1].default_value = 0.022; vr.inputs[2].default_value = 0.004
    n4 = nt.nodes.new('ShaderNodeTexNoise'); n4.inputs['Scale'].default_value = 1.1
    vm = nt.nodes.new('ShaderNodeMapRange'); vm.interpolation_type = 'SMOOTHSTEP'; vm.inputs[1].default_value = 0.48; vm.inputs[2].default_value = 0.6
    mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'
    bump = nt.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = 0.35; bump.inputs['Distance'].default_value = 0.05
    L = nt.links.new
    for n in (n1, n2, n3, n4): L(geo.outputs['Object'], n.inputs['Vector'])
    L(n1.outputs[0], r1.inputs[0]); L(n2.outputs[0], r2.inputs[0]); L(r1.outputs[0], mx.inputs[6]); L(r2.outputs[0], mx.inputs[7])
    L(mx.outputs[2], bsdf.inputs['Base Color']); L(n2.outputs[0], bump.inputs['Height']); L(bump.outputs[0], bsdf.inputs['Normal'])
    L(n3.outputs[0], ab.inputs[0]); L(ab.outputs[0], ab2.inputs[0]); L(ab2.outputs[0], vr.inputs[0]); L(n4.outputs[0], vm.inputs[0])
    L(vr.outputs[0], mul.inputs[0]); L(vm.outputs[0], mul.inputs[1])
    L(mul.outputs[0], bsdf.inputs['Emission Strength']); bsdf.inputs['Emission Color'].default_value = (1, 1, 1, 1)
    bsdf.inputs['Roughness'].default_value = 0.9
    L(bsdf.outputs[0], out.inputs['Surface'])
    return m


def make(i, mat, cx, cy):
    rng = random.Random(4242 + i * 17)
    me = bpy.data.meshes.new(f'a{i}'); bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=6, radius=1.0)
    sx, sy, sz = 1.0, rng.uniform(0.6, 0.92), rng.uniform(0.5, 0.8)
    lumps = [(Vector([rng.gauss(0, 1) for _ in range(3)]).normalized(), rng.uniform(0.35, 0.8), rng.uniform(-0.28, 0.3)) for _ in range(rng.randint(5, 9))]
    crat = [(Vector([rng.gauss(0, 1) for _ in range(3)]).normalized(), 0.07 + 0.3 * rng.random() ** 2.2) for _ in range(rng.randint(14, 26))]
    ofs = Vector((rng.uniform(0, 50), rng.uniform(0, 50), rng.uniform(0, 50)))
    for v in bm.verts:
        d = v.co.normalized(); r = 1.0
        for c, s, a in lumps:
            r += a * math.exp(-((d - c).length / s) ** 2)
        r += 0.22 * (mnoise.fractal(d * 1.7 + ofs, 1.0, 2.0, 5) )
        fac = mnoise.cell(d * 3.1 + ofs)                               # kırık yüzeyler: hücre başına düzlem kesiği
        cn = Vector(mnoise.cell_vector(d * 3.1 + ofs)) - Vector((0.5, 0.5, 0.5))
        if fac > 0.55 and cn.length > 0.1:
            cn.normalize(); r = min(r, 0.93 / max(d.dot(cn), 0.25)) if d.dot(cn) > 0.3 else r
        for c, cr in crat:
            x = (d - c).length / cr
            if x < 1.6:
                r += cr * (-0.42 * max(1 - x * x, 0) + 0.16 * math.exp(-((x - 1) / 0.2) ** 2))
        r += 0.035 * mnoise.fractal(d * 9.0 + ofs, 1.0, 2.0, 4)
        v.co = Vector((d.x * r * sx, d.y * r * sy, d.z * r * sz))
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(f'a{i}', me); bpy.context.collection.objects.link(ob)
    ob.rotation_euler = (rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4), rng.uniform(0, 6.28))
    bpy.context.view_layer.update()
    ext = max(max(abs((ob.matrix_world @ v.co).x), abs((ob.matrix_world @ v.co).y)) for v in me.vertices)
    k = 0.86 / ext
    ob.scale = (k, k, k); ob.location = (cx, cy, 0)
    for p in me.polygons: p.use_smooth = True
    me.materials.append(mat)


def main(out):
    os.makedirs(out, exist_ok=True)
    sc = render2.reset()
    mat = rock_mat()
    for i in range(N): make(i, mat, (i % 4) * 2 - 3, 1 - (i // 4) * 2)
    cd = bpy.data.cameras.new('cam'); cd.type = 'ORTHO'; cd.ortho_scale = 8
    cam = bpy.data.objects.new('cam', cd); cam.location = (0, 0, 30); bpy.context.collection.objects.link(cam); sc.camera = cam
    sc.render.resolution_x = 4 * TILE * SS; sc.render.resolution_y = 2 * TILE * SS
    render2.lights()
    tmp = os.path.join(out, '_tmp'); os.makedirs(tmp, exist_ok=True)
    render2.passes_setup(sc, tmp, SMP)
    t = time.time(); bpy.ops.render.render(write_still=False); dt = time.time() - t
    p = atlas.grab(tmp); os.rmdir(tmp)
    from PIL import Image
    a = np.clip(p['Alpha'][..., 0], 0, 1)
    rgb = render2.srgb(p['DiffuseColor'][..., :3] * (0.72 + 0.28 * p['AmbientOcclusion'][..., :1]))
    rgb2, a2 = render2.premul_down(rgb, a, SS)
    n = p['Normal'][..., :3].copy(); n[a < 0.01] = (0, 0, 1)
    n2 = render2.down(n, SS); n2 /= np.maximum(np.linalg.norm(n2, axis=2, keepdims=True), 1e-6)
    vein = render2.down(np.clip(p['Emission'][..., :1], 0, 1) * a[..., None], SS)[..., 0]
    for i in range(N):
        sl = (slice((i // 4) * TILE, (i // 4 + 1) * TILE), slice((i % 4) * TILE, (i % 4 + 1) * TILE))
        Image.fromarray((np.dstack([rgb2[sl], a2[sl]]).clip(0, 1) * 255 + 0.5).astype(np.uint8)).save(f'{out}/asteroid_{i}.png', optimize=True)
        nn = np.dstack([n2[sl][..., 0] * 0.5 + 0.5, -n2[sl][..., 1] * 0.5 + 0.5, n2[sl][..., 2] * 0.5 + 0.5, vein[sl]])
        Image.fromarray((nn.clip(0, 1) * 255 + 0.5).astype(np.uint8)).save(f'{out}/asteroid_{i}_n.png', optimize=True)
    print(f'asteroitler: {N} biçim, render {dt:.0f} sn', flush=True)


if __name__ == '__main__':
    main(sys.argv[1])
