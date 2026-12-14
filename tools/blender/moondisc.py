"""Ay diskleri: equirect albedo + normal -> ortografik disk (albedo RGBA + normal, A = ışıma). Disk yarıçapı karenin %97'si.
Kullanım: python moondisc.py <equirect_klasörü> <çıktı_klasörü>"""
import sys, os, math, numpy as np
from PIL import Image
SRC = {'crater': 'moon_0', 'ice': 'moon_1', 'volcanic': 'moon_2', 'dust': 'planet_rock_2'}
def disc(base, S, lon0, tilt):
    A = np.asarray(Image.open(base + '.jpg').convert('RGB'), np.float32) / 255
    Nn = np.asarray(Image.open(base + '_n.png').convert('RGB'), np.float32) / 255
    E = np.asarray(Image.open(base + '_emit.jpg').convert('L'), np.float32) / 255 if os.path.exists(base + '_emit.jpg') else None
    K = 3; T = S * K
    yy, xx = np.mgrid[0:T, 0:T]; x = ((xx + .5) / T * 2 - 1) / 0.97; y = -((yy + .5) / T * 2 - 1) / 0.97
    r2 = x * x + y * y; m = (r2 < 1).astype(np.float32); z = np.sqrt(np.clip(1 - r2, 0, 1))
    ct, st = math.cos(tilt), math.sin(tilt); y1 = ct * y + st * z; z1 = -st * y + ct * z
    c, s = math.cos(lon0), math.sin(lon0); bx = c * x + s * z1; bz = -s * x + c * z1; by = y1
    u = (np.arctan2(bx, bz) / (2 * math.pi) + .5) % 1; v = .5 - np.arcsin(np.clip(by, -1, 1)) / math.pi
    def samp(Tx): h, w = Tx.shape[:2]; return Tx[np.clip((v * h).astype(int), 0, h - 1), np.clip((u * w).astype(int), 0, w - 1)]
    a = samp(A); n = samp(Nn); nx = n[..., 0] * 2 - 1; ny = n[..., 1] * 2 - 1
    b = np.stack([bx, by, bz], -1); east = np.stack([bz, 0 * bx, -bx], -1); east /= np.maximum(np.linalg.norm(east, axis=-1, keepdims=True), 1e-5); north = np.cross(b, east)
    nb = b + east * nx[..., None] * 0.8 + north * ny[..., None] * 0.8
    # gövde -> görünüm uzayı (ters dönüşler)
    vx = c * nb[..., 0] - s * nb[..., 2]; vz1 = s * nb[..., 0] + c * nb[..., 2]; vy1 = nb[..., 1]
    vy = ct * vy1 - st * vz1; vz = st * vy1 + ct * vz1
    nv = np.stack([vx, -vy, vz], -1); nv /= np.maximum(np.linalg.norm(nv, axis=-1, keepdims=True), 1e-6); nv[m < .5] = (0, 0, 1)
    em = samp(E) if E is not None else np.zeros_like(m)
    def down(t): return t.reshape(S, K, S, K, -1).mean((1, 3))
    al = down(m[..., None]); col = down(a * m[..., None]) / np.maximum(al, 1e-5)
    n2 = down(nv); n2 /= np.maximum(np.linalg.norm(n2, axis=-1, keepdims=True), 1e-6)
    e2 = down((em * m)[..., None])
    return (np.dstack([col, al]) * 255 + .5).astype(np.uint8), (np.dstack([n2 * .5 + .5, np.clip(e2 * 1.6, 0, 1)]) * 255 + .5).astype(np.uint8)
src, out = sys.argv[1], sys.argv[2]; os.makedirs(out, exist_ok=True)
for kind, name in SRC.items():
    for i in range(3):
        a, n = disc(f'{src}/{name}', 256, 0.4 + i * 2.1, (-0.35, 0.25, 0.6)[i])
        Image.fromarray(a).save(f'{out}/moon_{kind}_{i}.png', optimize=True); Image.fromarray(n).save(f'{out}/moon_{kind}_{i}_n.png', optimize=True)
print('ay diskleri tamam')
