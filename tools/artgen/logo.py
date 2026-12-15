"""El çizimi çizgi roman yazı logosu (görev 85, karar 450; kapsül: karar 449).
Harfler Inter Display Black (SIL OFL) dış hatlarından alınır, sonra elle çizilmiş görünüm için her harf ayrı
döndürülür/kaydırılır, kalın mürekkep kontur + kaydırılmış gölge + iki tonlu dolgu + parlama çizgisi eklenir.
Çıktı: art/source/logo/logo_<ad>.svg. PNG (v0.70, süzgeçli): rsvg-convert -w 1216 art/source/logo/logo_uzay.svg -o game/assets/sprites/ui/logo_uzay.png
Kullanım: python3 tools/artgen/logo.py  (fonttools gerekir)
"""
import math, os, random
from fontTools.ttLib import TTFont
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen

# v0.70: oyun arayüzünün yazı tipi (Barlow Semi Condensed Bold, SIL OFL, depoda)
FONT = os.path.join(os.path.dirname(__file__), '..', '..', 'game', 'assets', 'fonts', 'BarlowSemiCondensed-Bold.ttf')
OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'art', 'source', 'logo')
INK = '#0a111d'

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
    """v0.70: koyu cam arayüz temasına (UiTheme) uygun soğuk logo. Buz beyazı → mavi iki tonlu çizgi roman dolgusu,
    lacivert mürekkep, sert kaydırılmış gölge, elle taranmış gölge çizgileri, arkada kapı halkası yayı; bütün çizim
    hafif bir titreme süzgecinden geçer (rsvg-convert ile PNG'ye çevrilir; ArtTool süzgeç bilmez)."""
    font = TTFont(FONT)
    rnd = random.Random(len(name) * 7 + 1)
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">',
           '<defs>',
           f'<linearGradient id="fill" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{colors[0]}"/><stop offset="0.56" stop-color="{colors[1]}"/><stop offset="0.57" stop-color="{colors[2]}"/><stop offset="1" stop-color="{colors[3]}"/></linearGradient>',
           '<filter id="wob" x="-5%" y="-5%" width="110%" height="110%"><feTurbulence type="fractalNoise" baseFrequency="0.018" numOctaves="2" seed="4"/><feDisplacementMap in="SourceGraphic" scale="7" xChannelSelector="R" yChannelSelector="G"/></filter>',
           '<filter id="rough" x="-5%" y="-5%" width="110%" height="110%"><feTurbulence type="fractalNoise" baseFrequency="0.09" numOctaves="2" seed="9"/><feDisplacementMap in="SourceGraphic" scale="3.5" xChannelSelector="R" yChannelSelector="G"/></filter>',
           '</defs>', '<g filter="url(#wob)">']
    groups = []
    for (text, size, y, seed) in lines:
        _, w = word(font, text, size, 0, 0, seed)
        p, _ = word(font, text, size, (W - w) / 2, y, seed)
        groups.append(p)
    allp = ''.join(f'<path d="{d}"/>' for p in groups for d in p)
    out.append(f'<clipPath id="lt">{allp}</clipPath>')
    # kapı halkası: yazının arkasında, elle çekilmiş iki yay + işaret çentikleri
    cx, cy, r = W / 2, H * (0.62 if ring else 0.70), W * (0.33 if ring else 0.40)
    arc = f'M{cx - r:.0f},{cy:.0f} A{r:.0f},{r * 0.55:.0f} 0 0 1 {cx + r:.0f},{cy:.0f}'
    out.append(f'<g filter="url(#rough)"><path d="{arc}" fill="none" stroke="{INK}" stroke-width="26" stroke-linecap="round"/>'
               f'<path d="{arc}" fill="none" stroke="#3a4659" stroke-width="16" stroke-linecap="round"/>'
               f'<path d="{arc}" fill="none" stroke="#6f819c" stroke-width="3" stroke-linecap="round" transform="translate(0,-5)" opacity="0.8"/>')
    for i in range(13):
        a = math.pi + math.pi * (i + 0.5) / 13
        x, y = cx + math.cos(a) * r, cy + math.sin(a) * r * 0.55
        out.append(f'<path d="M{x - 6:.1f},{y + 1:.1f} l6,-7 l6,7" fill="none" stroke="{colors[5]}" stroke-width="3.2" stroke-linecap="round" opacity="0.95"/>')
    out.append('</g>')
    out.append(f'<g transform="translate(11,13)" fill="#06203f" stroke="#06203f" stroke-width="22" stroke-linejoin="round" filter="url(#rough)">{allp}</g>')   # gölge
    out.append(f'<g fill="{INK}" stroke="{INK}" stroke-width="19" stroke-linejoin="round" filter="url(#rough)">{allp}</g>')                               # mürekkep
    out.append(f'<g fill="url(#fill)">{allp}</g>')
    # elle tarama: alt bantta eğik, düzensiz fırça çizgileri (harflerin içine kırpılır)
    hatch = []
    ys = [y for (_, _, y, _) in lines]; sizes = [sz for (_, sz, _, _) in lines]
    for (y0, sz) in zip(ys, sizes):
        x = -40.0
        while x < W + 40:
            x += rnd.uniform(9, 17)
            y1 = y0 - sz * 0.02 + rnd.uniform(-6, 6); ln = sz * rnd.uniform(0.16, 0.30)
            hatch.append(f'<path d="M{x:.1f},{y1:.1f} q{-ln * 0.25:.1f},{-ln * 0.5:.1f} {-ln * 0.42 + rnd.uniform(-3, 3):.1f},{-ln:.1f}" stroke-width="{rnd.uniform(2.2, 4.6):.1f}"/>')
    out.append(f'<g clip-path="url(#lt)" fill="none" stroke="{colors[3]}" stroke-linecap="round" opacity="0.55">{"".join(hatch)}</g>')
    # üst kenarda kuru fırça parlaması
    out.append(f'<g clip-path="url(#lt)"><g fill="none" stroke="{colors[4]}" stroke-width="5" opacity="0.9" transform="translate(4,6)" filter="url(#rough)">{allp}</g></g>')
    out.append('</g>')
    # yıldız kıvılcımı (son harfin üst köşesi)
    sx, sy = W * 0.80, min(ys) - max(sizes) * 0.70
    for (k, rr, op) in ((1.0, 34, 1.0), (0.5, 20, 0.8)):
        px, py = sx + (0 if k == 1.0 else 46), sy + (0 if k == 1.0 else 34)
        out.append(f'<path d="M{px},{py - rr} Q{px + 3},{py - 3} {px + rr},{py} Q{px + 3},{py + 3} {px},{py + rr} Q{px - 3},{py + 3} {px - rr},{py} Q{px - 3},{py - 3} {px},{py - rr} Z" fill="#ffffff" stroke="{colors[5]}" stroke-width="2.5" opacity="{op}"/>')
    out.append('</svg>')
    os.makedirs(OUT, exist_ok=True)
    open(os.path.join(OUT, f'logo_{name}.svg'), 'w').write('\n'.join(out))
    print('yazıldı:', name)

# buz beyazı, açık mavi, vurgu mavisi (UiTheme.Accent), koyu mavi, parlama, turkuaz işaret (UiTheme.Info)
COOL = ('#f6fbff', '#c4e3ff', '#5cadf7', '#2a64ad', '#ffffff', '#61d6c7')
if __name__ == '__main__':
    logo('uzay', [('UZAY', 300, 318, 3)], COOL, 1200, 420)
    logo('kadim_kapilar', [('KADİM', 190, 232, 7), ('KAPILAR', 220, 446, 11)], COOL, 1200, 520, ring=True)
