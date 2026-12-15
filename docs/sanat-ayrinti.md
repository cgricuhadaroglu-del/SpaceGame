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

# İstasyonlar ve ikincil parçalar (v0.55, 15.12)

Kullanıcı isteği: "Gemi çizimlerini de iyileştir, istasyonlar çok basit görünüyor."

## İstasyon
Eskiden yeni sanat açıkken istasyon tek bir Blender sprite'ıydı (272 px, hep Kehribar paleti, hangi ırkın sisteminde olursa olsun aynı).
Artık o sprite yalnız ÇEKİRDEK; çevresine kodla katman eklenir (`WorldDecor.Stations.cs`, `WorldDecor.StationRace.cs`):

- Çekirdek ırk rengine çalışma anında boyanır (`RaceTinted`: sıcak tonlar ırk tonuna, sonuç önbellekte; yeni dosya yok).
- Ortak katmanlar: yanaşma kolları, pistler ve rıhtımdaki gemiler, kol boyunca konteynerler ve gidip gelen taşıyıcı (`DrawArmCargo`),
  yaşam halkası (seviye 2+, seviye 4'te ikinci halka), iskele (büyüyen seviye), güneş paneli, radyatör, tarayan çanak, mekik trafiği.
- Irk imzası (`DrawRaceBack` / `DrawRaceFront`):

| Irk | Arka katman | Ön katman (hareket) |
|---|---|---|
| Kehribar | payandalı depo tankları | sırayla yanan sarı fenerler |
| Mavi Birlik | ince yörünge halkası, kapsül bölmeler | halkada gezen ışık düğümleri |
| Korsan | düzensiz kollar, kaynaklı hurda levhaları, mahmuzlar, zincirli kaya | titrek uyarı lambaları |
| Orun | yapraklar, nabız atan keseler | süzülen sporlar |
| Kül | bazalt dikenler, kor çatlağı, dönen kor halkası | savrulan korlar |
| Sayıcılar | daire yerine kare küp çerçevesi, çevrede sayan kırmızı hücre | tarama çizgisi |

Yapı yanaşma halkasının dışına taşar (yaklaşık 1,7 r); yanaşma mesafesi ve çarpışma değişmedi.
Görsel kontrol: `-- --autopilot --station-level=N [--station-close] --station-style=mavi|korsan|orun|kul|orgu|kehribar --no-hdr`.

## Gemi
- Dönen taret kafası ve namlusu ırka göre (`ShipView.Turret.cs`, `DrawTurretHead`): kehribar sekizgen + frenli ikiz namlu, mavi kubbe +
  ışıklı ray, korsan eğri kafa + boyu farklı çifte namlu, orun kabuk + kristal uçlu boynuz, kül kama + kor ağzı, sayıcılar kare + kılçıklı iğne.
- Çatı işaretleri ırka göre (`RoofReactor`, `RoofBridge`): reaktör ve köprü uzak zumda da ırkın biçimini taşır.
- `gen.py` "İKİNCİL PARÇALAR" bölümü: kalkan, füze, köprü, kargo ve mızrak her ırkta ayrı biçim (`_race_shield/_missile/_bridge/_cargo/_lance`).
  Kehribar eski çizimi korur; mızrak eskiden her ırkta Orun çizimiydi, artık Orun dışındakiler kendi biçiminde. Kademe varyantları devralır
  (105 çizim değişti, v0.54 yöntemiyle yalnız değişenler `detail.py`den geçti).

| Irk | Kalkan | Füze | Köprü | Kargo | Mızrak |
|---|---|---|---|---|---|
| Kehribar | (eski) altıgen yayıcı | (eski) dört tüp | (eski) köşeli cam | (eski) dört sandık | kondansatör + bilezikli namlu |
| Mavi Birlik | halka içinde kubbe | üç kapsül tüp | damla kanopi | iki kapsül tank | çatal + ışık yayı |
| Korsan | hurda çanak, kondansatörler | beş farklı roket | mazgallı zırhlı kule | ağ altında yığın | zıpkın |
| Orun | beş yapraklı çiçek | tohum keseleri | göz | zar içinde keseler | (eski) kristal mızrak |
| Kül | üç pençe, kor | iki kor kıymığı | kama, kor yarıkları | altıgen taş gözler | obsidyen bıçak |
| Sayıcılar | kare içinde baklava | sekiz gözlü kutu | vizör çizgisi | küp ızgarası | basamaklı kareler |

## Dürüst not
- İstasyon çekirdeği hâlâ aynı Blender sprite'ı (yalnız boyandı); maden, dökümhane, çiftlik gibi türlerde çekirdek küçük kaldığı için yapı
  daha çok kodla çizilen katmanlardan okunuyor. Kül ve Sayıcılar istasyonu oyunda henüz hiçbir sistemde çıkmıyor (galaksi verisinde yalnız
  kehribar, mavi, korsan sahipli sistem var; Orun "alien" türü istasyonla gelir); bunlar yalnız `--station-style` ile görüldü.
- Bulutta yalnız "frontier" türü istasyon altı ırkta, seviye 2-4'te görüntülendi; öteki yedi tür tek tek bakılmadı.
- Taret parça çizimi (SVG) değişmedi; ırk farkı uçuşta kodla çizilen kafadan gelir, atölye paletindeki simge eski hâlinde.
- `engine2` ailesi (iyon, füzyon...), nokta savunma, torpido, hangar hâlâ ortak biçimde.
- Yalnız görüntü kodu ve sanat değişti; oyun kuralları (`Uzay.Sim`) değişmediği için testler yeniden koşulmadı. Derleme 0 hata.
