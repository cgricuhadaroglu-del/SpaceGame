"""Render + son işlem (2. tur). Süper örnekleme S kat: geçişler yüksek çözünürlükte, mürekkep orada çizilir,
sonra @2x'e blok ortalamayla küçültülür, @1x ondan."""
import glob
import math
import os
import time

import bpy
import numpy as np
from PIL import Image, ImageFilter

import lib2

CELL = 32
PAD = 8 / CELL


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.use_denoising = False
    sc.cycles.max_bounces = 3
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w')
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[1].default_value = 0.25
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.5, 0.52, 0.6, 1)
    sc.world = w
    lib2.DAMAGE_NODES.clear()
    return sc


def camera(sc, W, H, S):
    wu, hu = W + 2 * PAD, H + 2 * PAD
    cd = bpy.data.cameras.new('cam')
    cd.type = 'ORTHO'
    cd.ortho_scale = max(wu, hu)
    cd.clip_end = 100
    cam = bpy.data.objects.new('cam', cd)
    cam.location = (0, 0, 30)
    bpy.context.collection.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x = round(wu * CELL) * S
    sc.render.resolution_y = round(hu * CELL) * S
    sc.render.resolution_percentage = 100


def lights():
    sun = bpy.data.lights.new('sun', 'SUN')
    sun.energy = 3.0
    sun.angle = math.radians(6)
    o = bpy.data.objects.new('sun', sun)
    o.rotation_euler = (math.radians(48), 0, math.radians(135))
    bpy.context.collection.objects.link(o)


def passes_setup(sc, tmp, samples):
    sc.cycles.samples = samples
    vl = sc.view_layers[0]
    vl.use_pass_diffuse_color = True
    vl.use_pass_glossy_color = True
    vl.use_pass_normal = True
    vl.use_pass_emit = True
    vl.use_pass_ambient_occlusion = True
    vl.use_pass_z = True
    sc.world.light_settings.distance = 0.5
    tree = bpy.data.node_groups.new('comp', 'CompositorNodeTree')
    sc.compositing_node_group = tree
    rl = tree.nodes.new('CompositorNodeRLayers')
    fo = tree.nodes.new('CompositorNodeOutputFile')
    fo.directory = tmp
    fo.file_name = ''
    fo.format.media_type = 'IMAGE'
    fo.format.file_format = 'OPEN_EXR'
    fo.format.color_mode = 'RGBA'
    fo.format.color_depth = '32'
    fo.file_output_items.clear()
    for name in ('Image', 'Alpha', 'Normal', 'Diffuse Color', 'Glossy Color', 'Emission', 'Ambient Occlusion', 'Depth'):
        fo.file_output_items.new('RGBA', name.replace(' ', ''))
        tree.links.new(rl.outputs[name], fo.inputs[len(fo.file_output_items) - 1])


def load_exr(path):
    img = bpy.data.images.load(path)
    w, h = img.size
    a = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1].copy()
    bpy.data.images.remove(img)
    return a


def grab(tmp):
    out = {}
    for f in glob.glob(os.path.join(tmp, '*.exr')):
        out[os.path.basename(f).split('.')[0].rstrip('0123456789')] = load_exr(f)
        os.remove(f)
    return out


def srgb(x):
    x = np.clip(x, 0, 1)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - 0.055)


def down(a, k):
    h, w = a.shape[:2]
    return a.reshape(h // k, k, w // k, k, *a.shape[2:]).mean(axis=(1, 3))


def dilate(m, r=1):
    out = m.copy()
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            out = np.maximum(out, np.roll(np.roll(m, dy, 0), dx, 1))
    return out


def ink_mask(n, z, alpha, S, nthr=0.45, zthr=0.06):
    """Mürekkep: normal kırığı (panel/parça kenarı) + derinlik basamağı (üst üste binen katman)."""
    g = np.zeros(n.shape[:2], np.float32)
    zg = np.zeros_like(g)
    zz = np.where(alpha > 0.5, z, z[alpha > 0.5].max() if (alpha > 0.5).any() else 0)
    for dy, dx in ((0, 1), (1, 0)):
        a = np.roll(np.roll(n, dy, 0), dx, 1)
        g = np.maximum(g, np.linalg.norm(a - n, axis=2))
        zg = np.maximum(zg, np.abs(np.roll(np.roll(zz, dy, 0), dx, 1) - zz))
    m = np.clip((g - nthr) / 0.3, 0, 1)
    m = np.maximum(m, np.clip((zg - zthr) / 0.05, 0, 1))
    m *= alpha > 0.5
    return dilate(m, max(1, S // 3))


def save(rgba, path):
    Image.fromarray((np.clip(rgba, 0, 1) * 255 + 0.5).astype('uint8'), 'RGBA').save(path)


def premul_down(rgb, a, k):
    """Alfa ile ağırlıklı küçültme (kenarda koyu hale olmasın)."""
    pa = down(rgb * a[..., None], k)
    aa = down(a, k)
    return pa / np.maximum(aa[..., None], 1e-6), aa


def finalize(p, S, base, dmg_p=None):
    a = np.clip(p['Alpha'][..., 0], 0, 1)
    n = p['Normal'][..., :3]
    z = p['Depth'][..., 0]
    ink = ink_mask(n, z, a, S)
    INK = np.array([0x1e, 0x1a, 0x17]) / 255

    def albedo(pp):
        rgb = pp['DiffuseColor'][..., :3] + 0.35 * pp['GlossyColor'][..., :3]
        ao = pp['AmbientOcclusion'][..., :1]
        c = srgb(rgb * (0.62 + 0.38 * ao))
        return c * (1 - 0.8 * ink[..., None]) + INK * 0.8 * ink[..., None]

    def out(rgb, aa, suffix, also1=True, sharpen=True):
        r2, a2 = premul_down(rgb, aa, S)
        save(np.dstack([r2, a2]), base + suffix + '@2x.png')
        if also1:
            r1, a1 = premul_down(r2, a2, 2)
            im = Image.fromarray((np.clip(np.dstack([r1, a1]), 0, 1) * 255 + 0.5).astype('uint8'), 'RGBA')
            if sharpen:
                rgbim = im.convert('RGB').filter(ImageFilter.UnsharpMask(radius=0.8, percent=60, threshold=1))
                rgbim.putalpha(im.getchannel('A'))
                im = rgbim
            im.save(base + suffix + '@1x.png')

    out(albedo(p), a, '')
    # normal
    nn = n.copy()
    nn[a < 0.01] = (0, 0, 1)
    n2 = down(nn, S)
    n2 /= np.maximum(np.linalg.norm(n2, axis=2, keepdims=True), 1e-6)
    a2 = down(a, S)
    save(np.dstack([n2 * 0.5 + 0.5, a2]), base + '_n@2x.png')
    n1 = down(n2, 2)
    n1 /= np.maximum(np.linalg.norm(n1, axis=2, keepdims=True), 1e-6)
    save(np.dstack([n1 * 0.5 + 0.5, down(a2, 2)]), base + '_n@1x.png')
    # emisyon
    e = p['Emission'][..., :3]
    em = e.max(axis=2)
    ea = np.clip(em * 1.5, 0, 1) * a
    out(srgb(e / np.maximum(em[..., None], 1e-6)), ea, '_emit', sharpen=False)
    # önizleme (Blender ışığı)
    out(srgb(p['Image'][..., :3]), a, '_lit', also1=False)
    if dmg_p is not None:
        out(albedo(dmg_p), a, '_dmg')


def render(model_fn, base, S=3, samples=64):
    sc = reset()
    W, H = model_fn()
    lights()
    camera(sc, W, H, S)
    tmp = base + '_tmp'
    os.makedirs(tmp, exist_ok=True)
    os.makedirs(os.path.dirname(base), exist_ok=True)
    passes_setup(sc, tmp, samples)
    t = time.time()
    bpy.ops.render.render(write_still=False)
    t1 = time.time() - t
    p = grab(tmp)
    for v in lib2.DAMAGE_NODES:
        v.outputs[0].default_value = 1.0
    sc.cycles.samples = max(16, samples // 2)
    t = time.time()
    bpy.ops.render.render(write_still=False)
    t2 = time.time() - t
    d = grab(tmp)
    os.rmdir(tmp)
    finalize(p, S, base, d)
    return t1, t2
