# Gemi sanatı ayrıntı turu (v0.53, 15.12)

Kullanıcı notu: "Gemi sanatını detaylandıralım. Daha güzel olsun."

## Ne değişti
- **Gövdeler** (`game/assets/sprites_bl/{hulls,variants/*/hulls}`, 6 ırk × 15 gövde): Blender çizimlerinin silueti ve renk bölgeleri
  korundu; üstüne kare ızgarasına oturan kaplama işlendi (hücre sınırı derzi, ara derz, bakım kapağı, havalandırma ızgarası, perçin,
  panel başına ton farkı, fırçalanmış doku, kenar soyulması, siluette koyu kontur + iç kenar ışığı + ortam kapanması). Normal haritasına
  derzler eklendi, ışıma haritası hale kazandı. 170 kareye kadar gövdeler 64 px/hücre (iki kat), daha büyükler 32 px/hücre kaldı.
  Derzler hücre sınırında olduğu için kare kare hasar kesimi (`ShipView.Damage.cs`) levha çizgisinden geçer.
- **Kaplama dokuları** (`game/assets/sprites_bl/tiles/`): `plate` (çelik levha), `ceramic` (seramik karo), `organic` (kabuk), `deck`
  (iç güverte ızgarası). 512 px = 8 hücre, kenarları sarar, normal haritalı, nötr gri (ırk rengi çarpılır).
  `ShipView.DrawTileHull` (kare kare çizilen gövde) ve `DrawRoof` (uzak görünüm çatı levhaları) bu dokudan keser.
- **Parçalar** (`game/assets/sprites_hd`, 810 çizim): siyah kontur yerine komşu rengin koyusu, biçim başına pah, büyük yüzeylerde iç
  panel derzi ve cıvata, fırçalanmış doku, yıpranma, ışıyan yerlerin çevreye vuran ışığı, ayrıntılı normal haritası.
- **Taretler**: `gen.py` içinde `part_turret`, `part_turret_light`, `part_turret_heavy` kafaları zırh çeliği (silah rengi yalnız arka
  kuşak); oyunda dönen kafa `ShipView.DrawLive` içinde yeniden çizildi (ırka göre köşeli/yuvarlak, geniş tarette ikiz namlu).

## Yeniden üretim
```
# parçalar (ham çıktı ayrı klasöre; depo kopyasında çalıştırın)
python3 tools/artgen/gen.py --only-parts
dotnet run --project tools/Uzay.ArtTool -- hd                 # ham 64 px/hücre → game/assets/sprites_hd
python3 tools/artgen/detail.py <ham sprites_hd> game/assets/sprites_hd
# gövdeler (ham = işlenmemiş Blender seti, git 91823a35 ve öncesi)
python3 tools/artgen/hulldetail.py <ham sprites_bl> game/assets/sprites_bl
# kaplama dokuları
python3 tools/artgen/platesheet.py
```
Gerekenler: `pip install numpy pillow opencv-python-headless`. Araçlar ham girdi bekler; işlenmiş klasöre ikinci kez uygulanmaz.

## Bilinen sınırlar (dürüst not)
- Parçaların biçimi (SVG kaynağı) taretler dışında aynı; işlem yüzey ve ışığı zenginleştirir, yeni tasarım değildir.
- Gövde `_dmg` (enkaz/ganimet görüntüsü) dosyaları eski hâliyle duruyor.
- Editör paletindeki taret simgesi sabit namluyu gösterir; dönen kafa yalnız uçuşta çizilir.
- Depo ve paket büyüdü (gövde seti yaklaşık 30 MB arttı).

# Ana parçaların biçimi (v0.54, 15.12)

Kullanıcı isteği: en çok kullanılan parçalar (top, lazer, motor, zırh, reaktör) biçim olarak yeniden çizilsin; her ırkta ayırt edilir siluet.

`tools/artgen/gen.py` içinde `part_cannon`, `part_laser`, `part_engine`, `part_armor`, `part_reactor` artık `st.key` ile ırka göre ayrı çizer
(bölüm başlığı "ANA PARÇALAR: ırka göre BİÇİM"). `part_armor_reactive` ırkın zırh levhasını, `part_reactor_large` ırkın reaktörünü taban alır.

| Irk | Top | Lazer | Motor | Zırh | Reaktör |
|---|---|---|---|---|---|
| Kehribar | kalın namlu, yarıklı fren | taşan soğutma kanatları | yivli çan + iki yakıt tankı | pahlı levha, sırt, uyarı şeridi | sekizgen kazan, dört kanat |
| Mavi Birlik | iki raylı ray topu | halkalı iğne | damla kabin + halka lüle + kanat | üst üste seramik kiremit | halkadaki küre, yörünge yayları |
| Korsan | boyu farklı çifte namlu | bobin + kıskaç | üç farklı egzoz borusu | yamalı çentikli sac | kuşaklı varil, baca |
| Orun | kıvrık boynuz, kristal uç | kristal üç dişli | mürekkep balığı kolları | kabuk pulları | altı yapraklı kristal çiçek |
| Kül | öne açılan kor ağzı | açık çene, kor çubuğu | kukuleta + dört kor yarığı | çatlağı ışıyan kaya | kor küresini saran üç pençe |
| Sayıcılar | iğne + üç çapraz kanat | oyuk kama | çatal + asılı baklava | dama | kare içinde baklava |

Kademe ve benzersiz varyantlar (`cannon_t2/t3`, `laser_t2..t4`, `armor_t5`, `armor_nanite`, `reactor_fusion`, `ancient_core` vb., 33 parça × 6 ırk)
aynı biçimi devralır. Yeniden üretimde yalnız değişen parçalar işlendi: `gen.py --only-parts` → /tmp kopyasında `ArtTool hd` → değişen
ham dosyalar ayrı klasöre → `detail.py <o klasör> game/assets/sprites_hd`.

Dürüst not: tek tek parçalarda fark oyun ölçeğinde (hücre ~14 px) açık okunuyor. Dolu bir gemide en çok motor ve reaktör fark ediyor;
top ve lazer hazır gemilerde az kullanıldığı için (çoğu taret ve mızrak taşıyor) orada az görünür. Taret, füze, kalkan, köprü, kargo ve
`engine2` ailesi (iyon, füzyon...) hâlâ eski ortak biçimde. Uzak zumda reaktör çatının altında kalır (çatı işareti kodla, ırktan bağımsız).
