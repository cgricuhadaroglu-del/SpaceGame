"""El çizimi çizgi roman yazı logosu (görev 85, karar 450; kapsül: karar 449).
Harfler Inter Display Black (SIL OFL) dış hatlarından alınır, sonra elle çizilmiş görünüm için her harf ayrı
döndürülür/kaydırılır, kalın mürekkep kontur + kaydırılmış gölge + iki tonlu dolgu + parlama çizgisi eklenir.
Çıktı: art/source/logo/logo_<ad>.svg. PNG: dotnet run --project tools/Uzay.ArtTool -- render art/source/logo <çıktı>
Kullanım: python3 tools/artgen/logo.py  (fonttools gerekir)
"""
import math, os, random
from fontTools.ttLib import TTFont
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen

FONT = '/usr/share/fonts/opentype/inter/InterDisplay-Black.otf'
OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'art', 'source', 'logo')
INK = '#2a1d14'

def glyph_path(font, ch, scale, dx, dy, rot, cx):
    gs = font.getGlyphSet(); cmap = font.getBestCmap()
    name = cmap[ord(ch)]
    pen = SVGPathPen(gs)
    c, s = math.cos(rot), math.sin(rot)
    # font y yukarı → svg y aşağı; harf merkezi etrafında döndür
    t = (scale * c, -scale * s * -1, scale * s, -scale * c, dx, dy)
    t = (scale * c, scale * s, scale * s * -1 * -1, -scale * c, dx, dy)
    tp = TransformPen(pen, (scale * c, scale * s, scale * s, -scale * c, dx - cx * scale * c, dy - cx * scale * s))
    gs[name].draw(tp)
    return pen.getCommands(), gs[name].width

def word(font, text, size, x0, y0, seed, tracking=-0.02):
    rnd = random.Random(seed)
    upm = font['head'].unitsPerEm
    sc = size / upm
    paths, x = [], x0
    for ch in text:
        if ch == ' ':
            x += size * 0.28; continue
        rot = math.radians(rnd.uniform(-4.5, 4.5))
        jy = rnd.uniform(-size * 0.04, size * 0.04)
        s2 = sc * rnd.uniform(0.96, 1.05)
        gs = font.getGlyphSet(); w = gs[font.getBestCmap()[ord(ch)]].width
        cx = w / 2
        d, _ = glyph_path(font, ch, s2, x + cx * s2, y0 + jy, rot, cx)
        paths.append(d)
        x += w * s2 + size * tracking
    return paths, x

def logo(name, lines, colors, W, H, ring=False):
    font = TTFont(FONT)
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">',
           '<defs>',
           f'<linearGradient id="fill" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{colors[0]}"/><stop offset="0.55" stop-color="{colors[1]}"/><stop offset="0.56" stop-color="{colors[2]}"/><stop offset="1" stop-color="{colors[3]}"/></linearGradient>',
           '</defs>']
    groups = []
    for (text, size, y, seed) in lines:
        # önce genişliği ölç, sonra ortala
        _, w = word(font, text, size, 0, 0, seed)
        p, _ = word(font, text, size, (W - w) / 2, y, seed)
        groups.append(p)
    if ring:  # kapı halkası: yazının arkasında kalın yay + işaretler
        cx, cy, r = W / 2, H * 0.6, W * 0.33
        out.append(f'<path d="M{cx - r},{cy} A{r},{r} 0 0 1 {cx + r},{cy}" fill="none" stroke="{INK}" stroke-width="34" stroke-linecap="round"/>')
        out.append(f'<path d="M{cx - r},{cy} A{r},{r} 0 0 1 {cx + r},{cy}" fill="none" stroke="#5a5048" stroke-width="22" stroke-linecap="round"/>')
        rnd = random.Random(5)
        for i in range(14):
            a = math.pi + math.pi * (i + 0.5) / 14
            x, y = cx + math.cos(a) * r, cy + math.sin(a) * r
            out.append(f'<path d="M{x - 5:.1f},{y:.1f} l6,-6 l4,8" fill="none" stroke="#7fe0c8" stroke-width="3" stroke-linecap="round" opacity="0.9"/>')
    for p in groups:  # gölge
        out.append(f'<g transform="translate(10,12)" fill="{INK}" stroke="{INK}" stroke-width="22" stroke-linejoin="round">' + ''.join(f'<path d="{d}"/>' for d in p) + '</g>')
    for p in groups:  # mürekkep kontur
        out.append(f'<g fill="{INK}" stroke="{INK}" stroke-width="18" stroke-linejoin="round">' + ''.join(f'<path d="{d}"/>' for d in p) + '</g>')
    for p in groups:  # dolgu + parlama
        out.append('<g fill="url(#fill)">' + ''.join(f'<path d="{d}"/>' for d in p) + '</g>')
        out.append(f'<g fill="none" stroke="{colors[4]}" stroke-width="3" opacity="0.75" transform="translate(-2,-3)">' + ''.join(f'<path d="{d}"/>' for d in p) + '</g>')
    out.append('</svg>')
    os.makedirs(OUT, exist_ok=True)
    open(os.path.join(OUT, f'logo_{name}.svg'), 'w').write('\n'.join(out))
    print('yazıldı:', name)

AMBER = ('#ffe7a0', '#f2b440', '#d98a22', '#a85f14', '#fff6d8')
if __name__ == '__main__':
    logo('uzay', [('UZAY', 260, 300, 3)], AMBER, 1200, 420)
    logo('kadim_kapilar', [('KADİM', 170, 230, 7), ('KAPILAR', 200, 440, 11)], AMBER, 1200, 520, ring=True)
