#!/usr/bin/env python3
"""Sanat önizleme levhaları (PNG). Önce ArtTool export + variants render çalışmalı.
Kullanım: python3 tools/artgen/preview.py <varyant-png-klasörü> <çıktı-klasörü>
"""
import json, math, os, sys, random
from PIL import Image, ImageDraw, ImageFont, ImageChops, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SPR = os.path.join(ROOT, 'game', 'assets', 'sprites')
VAR = sys.argv[1] if len(sys.argv) > 1 else '/tmp/variants'
OUT = sys.argv[2] if len(sys.argv) > 2 else '/tmp/onizleme'
os.makedirs(OUT, exist_ok=True)
FB = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
FR = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
def font(sz, bold=True): return ImageFont.truetype(FB if bold else FR, sz)
PAPER = (236, 226, 204, 255); INK = (30, 26, 23, 255); SPACE = (18, 20, 28, 255)
STYLE_DIRS = {'kehribar': SPR, 'mavi': os.path.join(SPR, 'variants', 'mavi'), 'korsan': os.path.join(SPR, 'variants', 'korsan')}
STYLE_NAMES = {'kehribar': 'Kehribar Cumhuriyeti  (köşeli, pahlı, uyarı şeritli)', 'mavi': 'Mavi Birlik  (yuvarlak, akıcı yaylar, beyaz kuşak)', 'korsan': 'Korsanlar  (köşeli, kan kırmızısı + is siyahı şerit)'}
PART_TR = {'armor_plate': 'Zırh plakası', 'armor_plate_wide': 'Geniş zırh', 'bridge': 'Köprü', 'cannon': 'Top', 'laser': 'Lazer',
           'mining_laser': 'Kazı lazeri', 'turret': 'Taret', 'cargo_bay': 'Kargo bölmesi', 'engine_small': 'Küçük motor',
           'engine_medium': 'Orta motor', 'reactor_small': 'Küçük reaktör', 'shield_generator': 'Kalkan üreteci'}

def load(kind, id, style='kehribar', suffix=''):
    base = STYLE_DIRS[style] if kind in ('hulls', 'parts') else SPR
    p = os.path.join(base, kind, f'{id}{suffix}@2x.png')
    return Image.open(p).convert('RGBA') if os.path.exists(p) else None

def add_emit(img, emit, strength=1.0):
    """Işık katmanını ekleyerek bindir (oyundaki EmitView gibi)."""
    if emit is None: return img
    e = emit.copy()
    a = e.getchannel('A').point(lambda v: int(v * strength))
    rgb = Image.composite(e.convert('RGB'), Image.new('RGB', e.size, (0, 0, 0)), a)
    glow = rgb.filter(ImageFilter.GaussianBlur(4))
    base = img.convert('RGB')
    out = ImageChops.add(ImageChops.add(base, rgb), glow)
    out = out.convert('RGBA'); out.putalpha(ImageChops.lighter(img.getchannel('A'), a))
    return out

def outline(img, px=3, color=INK):
    """Kontur shader'ının önizlemesi."""
    a = img.getchannel('A').filter(ImageFilter.MaxFilter(px * 2 + 1))
    o = Image.new('RGBA', img.size, color); o.putalpha(a)
    o.alpha_composite(img)
    return o

def lit(kind, id, style='kehribar', dmg=False):
    im = load(kind, id, style, '_dmg' if dmg else '') or load(kind, id, style)
    return add_emit(im, load(kind, id, style, '_emit'), 0.7)

def scaled(im, s): return im.resize((int(im.width * s), int(im.height * s)), Image.LANCZOS)

def stars(img, n=500, seed=1):
    d = ImageDraw.Draw(img); r = random.Random(seed)
    for _ in range(n):
        x, y = r.randrange(img.width), r.randrange(img.height); b = r.randint(80, 230)
        d.point((x, y), fill=(b, b, min(255, b + 20), 255))
    return img

def title(d, x, y, text, sub=None, col=INK):
    d.text((x, y), text, font=font(34), fill=col)
    if sub: d.text((x, y + 44), sub, font=font(18, False), fill=col)

def compose_ship(design, style, dmg_parts=()):
    with open(os.path.join(ROOT, 'game', 'data', 'ships', design + '.json')) as fh: sd = json.load(fh)
    with open(os.path.join(ROOT, 'game', 'data', 'hulls', sd['hull'] + '.json')) as fh: hd = json.load(fh)
    hull = lit('hulls', sd['hull'], style)
    canvas = Image.new('RGBA', hull.size, (0, 0, 0, 0)); canvas.alpha_composite(hull)
    for i, p in enumerate(sd['parts']):
        with open(os.path.join(ROOT, 'game', 'data', 'parts', p['part'] + '.json')) as fh: pd = json.load(fh)
        w, h = pd.get('width', 1), pd.get('height', 1)
        im = lit('parts', p['part'], style, dmg=i in dmg_parts)
        rot = p.get('rot', 0)
        if rot: im = im.rotate(-rot, expand=True)
        x = int((p['x'] - (w if rot % 180 == 0 else h) / 2) * 32); y = int((p['y'] - (h if rot % 180 == 0 else w) / 2) * 32)
        canvas.alpha_composite(im, (x, y))
    return outline(canvas, 3)

# ------------------------------------------------------------ 1: parçalar
def sheet_parts():
    parts = list(PART_TR)
    S = 3
    W, H = 1900, 260 + 4 * 230 + 30
    img = Image.new('RGBA', (W, H), PAPER); d = ImageDraw.Draw(img)
    title(d, 40, 30, 'Uzay · Parça levhası (stil rehberi v2)', 'Sol: Kehribar Cumhuriyeti  ·  Sağ: Mavi Birlik  ·  3× büyütme, ışık katmanı açık, kontur shader önizlemesi')
    for col, style in enumerate(('kehribar', 'mavi')):
        x0 = 40 + col * 940
        d.rounded_rectangle((x0 - 10, 120, x0 + 910, H - 30), 18, outline=INK, width=3, fill=(SPACE if False else (44, 46, 56, 255)))
        d.text((x0 + 10, 132), STYLE_NAMES[style], font=font(22), fill=(240, 230, 210, 255))
        for i, pid in enumerate(parts):
            r, c = divmod(i, 3)
            cx, cy = x0 + 20 + c * 300, 190 + r * 230
            im = outline(scaled(lit('parts', pid, style), S), 6)
            img.alpha_composite(im, (cx + (270 - im.width) // 2, cy + (190 - im.height) // 2))
            d.text((cx + 10, cy + 186), PART_TR[pid], font=font(18), fill=(240, 230, 210, 255))
    img.save(os.path.join(OUT, 'sanat-1-parcalar.png'))

# ------------------------------------------------------------ 2: gemiler
def sheet_ships():
    W, H = 1900, 1700
    img = stars(Image.new('RGBA', (W, H), SPACE), 1300, 2); d = ImageDraw.Draw(img)
    title(d, 40, 30, 'Uzay · Gemi bileşimleri', 'Oyundaki tasarım kayıtları (data/ships) ile birleştirildi. Kehribar · Mavi Birlik · Korsanlar · Sağda hasarlı hâl', (240, 230, 210, 255))
    for row, style in enumerate(('kehribar', 'mavi', 'korsan')):
        y0 = 140 + row * 520
        d.text((40, y0), STYLE_NAMES[style], font=font(24), fill=(240, 230, 210, 255))
        x = 40
        for design, s in (('heavy_hauler', 1.5), ('light_scout', 1.5), ('pirate_raider', 1.5)):
            im = scaled(compose_ship(design, style), s)
            img.alpha_composite(im, (x, y0 + 50 + (420 - im.height) // 2)); x += im.width + 40
        im = scaled(compose_ship('heavy_hauler', style, dmg_parts=range(0, 20, 2)), 1.0)
        img.alpha_composite(im, (x + 10, y0 + 50 + (420 - im.height) // 2))
    img.save(os.path.join(OUT, 'sanat-2-gemiler.png'))

# ------------------------------------------------------------ 3: istasyon, gezegen, kapı
def sheet_world():
    W, H = 1900, 1240
    img = stars(Image.new('RGBA', (W, H), SPACE), 1200, 3); d = ImageDraw.Draw(img)
    title(d, 40, 30, 'Uzay · İstasyonlar, gezegenler, kapı', 'İstasyon türleri: ticaret, maden, dökümhane, tarım, sınır karakolu · Gezegenler ışığı sağdan alır, oyunda yıldıza döner', (240, 230, 210, 255))
    names = {'trade': 'Ticaret', 'mining': 'Maden', 'forge': 'Dökümhane', 'farm': 'Tarım', 'frontier': 'Sınır karakolu'}
    for i, k in enumerate(names):
        im = outline(scaled(lit('stations', f'station_{k}'), 1.25), 4)
        x = 40 + i * 370
        img.alpha_composite(im, (x, 130))
        d.text((x + 100, 470), names[k], font=font(22), fill=(240, 230, 210, 255))
    pn = {'rock': 'Kaya', 'ice': 'Buz', 'gas': 'Gaz devi', 'ocean': 'Okyanus', 'lava': 'Lav', 'desert': 'Çöl'}
    for i, k in enumerate(pn):
        im = lit('planets', f'planet_{k}')
        x = 40 + i * 300
        img.alpha_composite(im, (x, 540))
        d.text((x + 70, 760), pn[k], font=font(22), fill=(240, 230, 210, 255))
    # kapı: çerçeve + kodda dönen sahip rengi parçaların önizlemesi
    g = lit('gates', 'gate_ring')
    for j, (col, lab) in enumerate((((224, 162, 58), 'Kapı · Kehribar'), ((74, 144, 217), 'Kapı · Mavi Birlik'))):
        gi = g.copy(); gd = ImageDraw.Draw(gi)
        c = gi.width / 2
        for s in range(8):
            a0 = s * 45 + 10 + j * 12
            gd.arc((c - 132, c - 132, c + 132, c + 132), a0, a0 + 24, fill=col + (255,), width=10)
        gi = scaled(gi, 1.05)
        x, y = (1520, 860) if j == 0 else (1140, 860)
        gi = scaled(gi, 0.95)
        img.alpha_composite(gi, (x, y))
        d.text((x + 90, y + gi.height - 10), lab, font=font(20), fill=(240, 230, 210, 255))
    # istasyon emit karşılaştırması: gece/hasar
    im = outline(scaled(lit('stations', 'station_trade', dmg=True), 1.0), 4)
    img.alpha_composite(im, (60, 860)); d.text((80, 1130), 'Ticaret istasyonu · hasarlı katman', font=font(20), fill=(240, 230, 210, 255))
    im = outline(scaled(lit('stations', 'station_forge', dmg=True), 1.0), 4)
    img.alpha_composite(im, (480, 860)); d.text((500, 1130), 'Dökümhane · hasarlı katman', font=font(20), fill=(240, 230, 210, 255))
    img.save(os.path.join(OUT, 'sanat-3-istasyon-gezegen-kapi.png'))

# ------------------------------------------------------------ 4: ikonlar
def sheet_icons():
    groups = [('Mallar (karar 437: grup rengi + özel ikon)', [f'goods_{g}' for g in ('iron_ore', 'crystal', 'food', 'alloy')],
               ['Demir cevheri', 'Kristal', 'Gıda', 'Alaşım']),
              ('İstasyon türleri', [f'station_{s}' for s in ('trade', 'mining', 'forge', 'farm', 'frontier')],
               ['Ticaret', 'Maden', 'Dökümhane', 'Tarım', 'Sınır']),
              ('Gezegen türleri', [f'planet_{p}' for p in ('rock', 'ice', 'gas', 'ocean', 'lava', 'desert')],
               ['Kaya', 'Buz', 'Gaz', 'Okyanus', 'Lav', 'Çöl']),
              ('Arayüz (karar 424: elle çizim + renk kodu)', [f'ui_{u}' for u in ('credits', 'cargo', 'shield', 'hull', 'power', 'map', 'workshop', 'trade', 'jump', 'danger')],
               ['Kredi', 'Kargo', 'Kalkan', 'Gövde', 'Güç', 'Harita', 'Atölye', 'Ticaret', 'Atlama', 'Tehlike'])]
    W, H = 1900, 1260
    img = Image.new('RGBA', (W, H), PAPER); d = ImageDraw.Draw(img)
    title(d, 40, 30, 'Uzay · İkon seti v1', 'Her ikon 96 px kaynak; oyunda 48 px (@1x) ve 24 px küçültmesi sağ altta')
    y = 130
    for gi, (name, ids, labels) in enumerate(groups):
        dark = gi % 2 == 1
        bg = (44, 46, 56, 255) if dark else (226, 214, 188, 255)
        tc = (240, 230, 210, 255) if dark else INK
        d.rounded_rectangle((30, y, W - 30, y + 260), 16, fill=bg, outline=INK, width=3)
        d.text((50, y + 12), name, font=font(22), fill=tc)
        for i, (iid, lab) in enumerate(zip(ids, labels)):
            x = 60 + i * 180
            im = add_emit(load('icons', iid), load('icons', iid, suffix='_emit'))
            img.alpha_composite(scaled(im, 1.2), (x, y + 50))
            sm = scaled(im, 0.5); img.alpha_composite(sm, (x + 115, y + 160))
            sm2 = scaled(im, 0.25); img.alpha_composite(sm2, (x + 120, y + 120))
            d.text((x + 10, y + 215), lab, font=font(18), fill=tc)
        y += 280
    img.save(os.path.join(OUT, 'sanat-4-ikonlar.png'))

# ------------------------------------------------------------ eski / yeni kıyas
def sheet_before_after(old_dir):
    if not old_dir or not os.path.isdir(old_dir): return
    W, H = 1300, 560
    img = stars(Image.new('RGBA', (W, H), SPACE), 400, 5); d = ImageDraw.Draw(img)
    title(d, 40, 24, 'Önce / sonra', 'Sol: yer tutucu (dilim) · Sağ: v2 çizim', (240, 230, 210, 255))
    for j, base in enumerate((old_dir, SPR)):
        x = 40 + j * 640
        h = Image.open(os.path.join(base, 'hulls', 'hull_hauler@2x.png')).convert('RGBA')
        img.alpha_composite(outline(scaled(h, 1.3), 4), (x, 120))
        px = x + 420
        for k, pid in enumerate(('turret', 'engine_medium', 'reactor_small')):
            p = Image.open(os.path.join(base, 'parts', f'{pid}@2x.png')).convert('RGBA')
            img.alpha_composite(outline(scaled(p, 1.8), 4), (px, 120 + k * 130))
    img.save(os.path.join(OUT, 'sanat-0-once-sonra.png'))

if __name__ == '__main__':
    sheet_parts(); sheet_ships(); sheet_world(); sheet_icons()
    sheet_before_after(os.environ.get('ESKI_SPRITE'))
    print('Önizlemeler:', OUT)
