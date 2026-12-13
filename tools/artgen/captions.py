# Altyazılı mağaza ekran görüntüleri (görev 87, karar 448). Girdi: oyun kareleri; çıktı: 1920x1080, alt şeritte kısa başlık.
import sys, os
from PIL import Image, ImageDraw, ImageFont
F = '/usr/share/fonts/opentype/inter/InterDisplay-Black.otf'
F2 = '/usr/share/fonts/opentype/inter/Inter-SemiBold.otf'
SHOTS = [
    ('/tmp/x/sth.png', 'Kapıyı tut', 'Uyanan kapıdan Kül gölgeleri geçiyor. 90 saniye dayan.', 'Hold the gate', 'Ash shades pour through the waking gate. Last 90 seconds.'),
    ('/tmp/x/stc.png', 'Üç son, bir karar', 'Kadim parçaları topla, Sessiz Kapı\'nın kaderini sen seç.', 'Three endings, one choice', 'Gather the ancient fragments and decide the Silent Gate\'s fate.'),
    ('/tmp/x/mix.png', 'Rol tabanlı korsanlar', 'Dalıcı, nişancı, kuşatıcı: her korsan farklı dövüşür.', 'Pirates with roles', 'Brawlers, lancers and flankers each fight their own way.'),
    ('/tmp/x/lvl4.png', 'Ticaret istasyonları büyütür', 'Sattıkça istasyon büyür, daha hızlı üretir.', 'Trade grows stations', 'The more you trade, the bigger and faster a station gets.'),
    ('/tmp/x/ste.png', 'Düz, kısa hikâye', 'Uzun diyalog yok: birkaç kart, net seçimler.', 'A plain, short story', 'No long dialogue: a few cards and clear choices.'),
]
out = sys.argv[1] if len(sys.argv) > 1 else '.'
for i, (p, t_tr, s_tr, t_en, s_en) in enumerate(SHOTS, 1):
    if not os.path.exists(p): continue
    for lang, t, s in (('tr', t_tr, s_tr), ('en', t_en, s_en)):
        im = Image.open(p).convert('RGB').resize((1920, 1080), Image.LANCZOS)
        d = ImageDraw.Draw(im, 'RGBA')
        d.rectangle((0, 900, 1920, 1080), fill=(20, 14, 10, 215))
        d.rectangle((0, 900, 1920, 906), fill=(242, 180, 64, 255))
        d.text((60, 925), t, font=ImageFont.truetype(F, 64), fill=(255, 231, 160))
        d.text((62, 1005), s, font=ImageFont.truetype(F2, 36), fill=(239, 230, 210))
        im.save(os.path.join(out, f'{i:02d}_{lang}.png'))
print('tamam')
