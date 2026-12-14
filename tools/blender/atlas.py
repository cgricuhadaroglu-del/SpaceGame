"""Toplu (atlas) render: birçok parçayı tek sahnede yan yana kurar, tek seferde render eder, sonra dilimler.
Kullanım: atlas.py <çıktı_kökü> <stil> [kimlik ...]   (kimlik verilmezse tüm parçalar)
Ortam: S (süper örnekleme, varsayılan 3), SMP (örnek, 48), DATA (game/data/parts yolu), SHEET (levha başına hücre, 420)
Çıktı: <kök>/parts/<id>@2x.png ... (kehribar) ya da <kök>/variants/<stil>/parts/...
"""
import json
import math
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from PIL import Image, ImageFilter

import lib2
import partlib
import render2

CELL, PAD = 32, 0.25
S = int(os.environ.get('S', 3))
SMP = int(os.environ.get('SMP', 48))
DATA = os.environ.get('DATA', '/mnt/project-files/Uzay/game/data/parts')
SHEET = float(os.environ.get('SHEET', 420))
GAP = 0.5


def sizes():
    out = {}
    for f in os.listdir(DATA):
        if f.endswith('.json'):
            d = json.load(open(os.path.join(DATA, f)))
            out[d['id']] = (d['width'], d['height'])
    return out


def pack(items, maxw=24.0):
    """items: [(id, w, h)] -> [(id, w, h, cx, cy)], toplam (W, H). Raf yerleşimi."""
    items = sorted(items, key=lambda t: (-t[2], -t[1], t[0]))
    out, x, y, rowh, W = [], 0.0, 0.0, 0.0, 0.0
    for pid, w, h in items:
        bw, bh = w + 2 * PAD + GAP, h + 2 * PAD + GAP
        if x + bw > maxw and x > 0:
            x, y, rowh = 0.0, y + rowh, 0.0
        out.append((pid, w, h, x + bw / 2, y + bh / 2))
        x += bw
        rowh = max(rowh, bh)
        W = max(W, x)
    return out, W, y + rowh


def load_exr(path):
    img = bpy.data.images.load(path)
    w, h = img.size
    a = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    bpy.data.images.remove(img)
    return a.reshape(h, w, 4)[::-1]


def grab(tmp):
    out = {}
    for f in os.listdir(tmp):
        if f.endswith('.exr'):
            out[f.split('.')[0].rstrip('0123456789')] = load_exr(os.path.join(tmp, f))
            os.remove(os.path.join(tmp, f))
    return out


def grade(rgb):
    """Sıcak boyalı ton: doygunluk + hafif sıcak kayma + orta tonları aç."""
    lum = (rgb * np.array([0.2126, 0.7152, 0.0722])).sum(axis=2, keepdims=True)
    c = lum + (rgb - lum) * 1.18
    c = c * np.array([1.04, 1.0, 0.94])
    return np.clip(c, 0, 1) ** 0.92


def value_noise(h, w, rng, octaves=(6, 12, 24, 48)):
    out = np.zeros((h, w), np.float32)
    amp = 1.0
    tot = 0.0
    for o in octaves:
        g = rng.random((max(2, h // o + 2), max(2, w // o + 2))).astype(np.float32)
        im = Image.fromarray((g * 255).astype('uint8')).resize((w, h), Image.BICUBIC)
        out += np.asarray(im, np.float32) / 255 * amp
        tot += amp
        amp *= 0.55
    return out / tot


def damage2d(rgb, a, seed):
    """Hasarlı hal (2B): is lekesi, kenarında kor izi, birkaç çatlak. Blender'da ikinci render gerektirmez."""
    rng = np.random.default_rng(seed)
    h, w = a.shape
    n = value_noise(h, w, rng, (5, 10, 20))
    m = np.clip((n - 0.5) / 0.1, 0, 1)
    edge = np.clip(1 - np.abs(n - 0.52) / 0.03, 0, 1) * 0.6
    burn = np.array([0.10, 0.075, 0.06])
    ember = np.array([0.85, 0.36, 0.12])
    out = rgb * (1 - 0.82 * m[..., None]) + burn * 0.82 * m[..., None]
    out = out * (1 - edge[..., None]) + ember * edge[..., None]
    # çatlaklar
    im = Image.fromarray((np.clip(out, 0, 1) * 255).astype('uint8'))
    from PIL import ImageDraw
    d = ImageDraw.Draw(im)
    for _ in range(max(2, (h * w) // 2500)):
        x, y = rng.uniform(4, w - 4), rng.uniform(4, h - 4)
        ang = rng.uniform(0, 6.28)
        pts = [(x, y)]
        for _ in range(rng.integers(3, 7)):
            ang += rng.uniform(-0.9, 0.9)
            x += math.cos(ang) * rng.uniform(3, 8)
            y += math.sin(ang) * rng.uniform(3, 8)
            pts.append((x, y))
        d.line(pts, fill=(20, 14, 12), width=1)
    return np.asarray(im, np.float32) / 255


def save_set(base, rgb2, a2, n2, em2, ea2, seed):
    """@2x dizileri al, @1x'leri türet, hepsini yaz."""
    os.makedirs(os.path.dirname(base), exist_ok=True)

    def wr(arr_rgb, arr_a, suffix, sharpen=False):
        render2.save(np.dstack([arr_rgb, arr_a]), base + suffix + '@2x.png')
        r1, a1 = render2.premul_down(arr_rgb, arr_a, 2)
        im = Image.fromarray((np.clip(np.dstack([r1, a1]), 0, 1) * 255 + 0.5).astype('uint8'), 'RGBA')
        if sharpen:
            rgbim = im.convert('RGB').filter(ImageFilter.UnsharpMask(radius=0.8, percent=70, threshold=1))
            rgbim.putalpha(im.getchannel('A'))
            im = rgbim
        im.save(base + suffix + '@1x.png')

    wr(rgb2, a2, '', True)
    wr(damage2d(rgb2, a2, seed), a2, '_dmg', True)
    wr(em2, ea2, '_emit')
    render2.save(np.dstack([n2 * 0.5 + 0.5, a2]), base + '_n@2x.png')
    n1 = render2.down(n2, 2)
    n1 /= np.maximum(np.linalg.norm(n1, axis=2, keepdims=True), 1e-6)
    render2.save(np.dstack([n1 * 0.5 + 0.5, render2.down(a2, 2)]), base + '_n@1x.png')


def post_sheet(p, placed, W, H, outdir, prefix=''):
    """Levhayı @2x'e indir, her parçayı kes."""
    a = np.clip(p['Alpha'][..., 0], 0, 1)
    n = p['Normal'][..., :3]
    ink = render2.ink_mask(n, p['Depth'][..., 0], a, S)
    INK = np.array([0x1e, 0x1a, 0x17]) / 255
    rgb = p['DiffuseColor'][..., :3] + 0.35 * p['GlossyColor'][..., :3]
    c = grade(render2.srgb(rgb * (0.6 + 0.4 * p['AmbientOcclusion'][..., :1])))
    c = c * (1 - 0.85 * ink[..., None]) + INK * 0.85 * ink[..., None]
    rgb2, a2 = render2.premul_down(c, a, S)
    nn = n.copy()
    nn[a < 0.01] = (0, 0, 1)
    n2 = render2.down(nn, S)
    n2 /= np.maximum(np.linalg.norm(n2, axis=2, keepdims=True), 1e-6)
    e = p['Emission'][..., :3]
    em = e.max(axis=2)
    ea = np.clip(em * 1.5, 0, 1) * a
    em2, ea2 = render2.premul_down(render2.srgb(e / np.maximum(em[..., None], 1e-6)), ea, S)
    Hpx = rgb2.shape[0]
    for pid, w, h, cx, cy in placed:
        x0 = round((cx - w / 2 - PAD) * CELL)
        x1 = round((cx + w / 2 + PAD) * CELL)
        y1 = Hpx - round((cy - h / 2 - PAD) * CELL)
        y0 = Hpx - round((cy + h / 2 + PAD) * CELL)
        sl = (slice(y0, y1), slice(x0, x1))
        save_set(os.path.join(outdir, prefix + pid), rgb2[sl], a2[sl], n2[sl], em2[sl], ea2[sl], abs(hash(pid)) % 100000)


def render_sheet(builders, outdir, prefix=''):
    """builders: [(id, w, h, build_fn)] ; build_fn() sahneye orijinde model kurar."""
    placed, W, H = pack([(b[0], b[1], b[2]) for b in builders])
    fn = {b[0]: b[3] for b in builders}
    W = math.ceil(W * 4) / 4
    H = math.ceil(H * 4) / 4
    sc = render2.reset()
    partlib.MATS.clear()
    for pid, w, h, cx, cy in placed:
        before = set(bpy.data.objects)
        fn[pid]()
        for ob in set(bpy.data.objects) - before:
            ob.location.x += cx - W / 2
            ob.location.y += cy - H / 2
    # kamera
    cd = bpy.data.cameras.new('cam')
    cd.type = 'ORTHO'
    cd.ortho_scale = max(W, H)
    cam = bpy.data.objects.new('cam', cd)
    cam.location = (0, 0, 30)
    bpy.context.collection.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x = round(W * CELL) * S
    sc.render.resolution_y = round(H * CELL) * S
    render2.lights()
    tmp = os.path.join(outdir, '_tmp')
    os.makedirs(tmp, exist_ok=True)
    render2.passes_setup(sc, tmp, SMP)
    t = time.time()
    bpy.ops.render.render(write_still=False)
    dt = time.time() - t
    p = grab(tmp)
    os.rmdir(tmp)
    post_sheet(p, placed, W, H, outdir, prefix)
    return dt, len(placed), W * H


def part_builder(style, pid, w, h):
    fnp = partlib.PARTS[pid]

    def build():
        kit = partlib.make_kit(style, fnp[1])
        fnp[0](kit, w, h, fnp[1])
        kit.finish()
    return build


def main():
    out, style_key = sys.argv[1], sys.argv[2]
    ids = sys.argv[3:]
    sz = sizes()
    style = partlib.STYLES[style_key]
    ids = ids or sorted(i for i in partlib.PARTS if i in sz)
    missing = sorted(set(sz) - set(partlib.PARTS))
    outdir = os.path.join(out, 'parts') if style_key == 'kehribar' else os.path.join(out, 'variants', style_key, 'parts')
    # levhalara böl
    sheets, cur, area = [], [], 0.0
    for pid in sorted(ids, key=lambda i: -sz[i][0] * sz[i][1]):
        w, h = sz[pid]
        a = (w + 1) * (h + 1)
        if cur and area + a > SHEET:
            sheets.append(cur)
            cur, area = [], 0.0
        cur.append((pid, w, h, part_builder(style, pid, w, h)))
        area += a
    if cur:
        sheets.append(cur)
    tot = 0.0
    for i, sh in enumerate(sheets):
        dt, n, ar = render_sheet(sh, outdir)
        tot += dt
        print(f'[{style_key}] levha {i + 1}/{len(sheets)}: {n} parça, {ar:.0f} hücre, {dt:.0f} sn', flush=True)
    print(f'[{style_key}] toplam render {tot:.0f} sn; tabloda olmayan kimlikler: {missing}', flush=True)


if __name__ == '__main__':
    main()
