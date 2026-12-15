# Gemi sanatı ayrıntı turu (v0.52, 15.12)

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
