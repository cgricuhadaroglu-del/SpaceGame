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

# Büyük parçalar, taret simgesi, ikincil motorlar, istasyon türleri (v0.58, 15.12)

Kullanıcı notu: büyük parçalar var olan çizimin büyütülmüşüydü; taretin atölye simgesi eskiydi; iyon/füzyon motoru, nokta savunma,
torpido, hangar ortak biçimdeydi; istasyonlar yalnız "sınır karakolu" türüyle görülmüştü.

## Parçalar (`tools/artgen/raceparts.py`, gen.py sonunda yüklenir)
- Irk yapı taşları: `rbase` (taban levhası), `rnozzle` (lüle), `rbarrel` (namlu), `rcore` (çekirdek), `rhead` (taret kafası), `rbay` (hangar ağzı).
  Her biri altı ırkta ayrı biçim çizer ve her boyutta kullanılır.
- 15 büyük parça (MinClass) kendi çizimini aldı, veri kaydındaki `sprite` yönlendirmesi kaldırıldı (15 parça × 6 ırk = 90 çizim):
  büyük itici (yönlenen lüle + yan jetler), ana gemi iticisi (iki lüle, dört jet), dev sürücü (dev ana lüle, iki yardımcı, bobinler, füzyon odası),
  kuşatma topu (kama bloğu, geri tepme silindirleri, uzun namlu), omurga mızrağı (kondansatör bataryası, odak rayı, üç halka),
  kuşatma tareti (üç namlu, mühimmat sandıkları), füze silosu (3×3 kuyu, bazıları açık), nokta savunma bataryası (iki kafa + radar),
  ana reaktör (çekirdek + dört yardımcı hücre), çekirdek reaktör (sekiz direk, çift halka), ana kalkan, ana ambar (dört yük gözü + vinç),
  ana hangar (dört dron, kule), kondansatör bataryası (altı hücre), zırh bloğu.
- Taret ailesi (`turret_n`): palet simgesindeki kafa ve namlu artık uçuşta kodla çizilen kafayla (`ShipView.Turret.cs`) aynı biçim, Kehribar dahil.
- `engine2` ailesi (iyon, vektör, ağır, art yakıcı, füzyon, plazma, karşımadde, titan, sıçrama...), nokta savunma, torpido, hangar:
  Kehribar dışındaki beş ırkta ayrı biçim (`engine2_race`, `pd_race`, `torpedo_race`, `hangar_race`). Kehribar ve türe özel üç motor
  (`engine_mavi/orun/kul`) eski çizimde kaldı.
- Üretim v0.54 yöntemiyle: yalnız değişen 261 SVG'nin ham çıktısı `detail.py`den geçti.

## İstasyon türleri (`WorldDecor.StationKind.cs`)
Sekiz tür tek tek görüntülendi (`--station-kind=<tür>` yeni bayrak). Bulgu: hepsi aynı dış yapıyı paylaşıyordu (altı kol + halka + panel),
yalnız çekirdek değişiyordu. Artık `PlanFor` kol/halka/panel/radyatör sayısını türe göre verir, `DrawKindBack/Front` tür imzasını çizer:

| Tür | Dış yapı |
|---|---|
| ticaret | tam tekerlek + kollar arasında konteyner sahaları |
| maden | halkasız; kıskaçla tutulan kaya, cevher bandı, kesme lazeri |
| dökümhane | panel yok; uzun kızgın radyatörler, pota, eriyik oluğu, cüruf kıvılcımı |
| çiftlik | halka yerine sera kubbeleri |
| karakol | sekizgen sur, köşe burçları (tarayan namlu), radar süpürgesi |
| rafineri | küre tank kümeleri, borular, yanan baca |
| fabrika | tersane kızağı, kaplaması ilerleyen gemi iskeleti, gezer vinç |
| uzaylı | organik (ırk katmanı) |

## Dürüst not
- Büyük parçalar yapı taşlarından kurulur: ırk farkı biçimde (lüle, namlu, çekirdek, levha), parça farkı yerleşimde. Her ırk için elle ayrı kompozisyon değil.
- Uçuşta taret sprite'ının sabit namlusu dönen kod kafasının altında kalmaya devam ediyor (eskiden de öyleydi).
- İstasyon türleri seviye 3'te Kehribar dilinde, seviye 4'te birkaç ırk/tür çiftinde (Kül: karakol, dökümhane, rafineri; Sayıcılar: çiftlik, ticaret;
  Korsan: rafineri; Mavi: fabrika) görüntülendi; 8 tür × 6 ırk × 4 seviyenin tamamı değil. Orun dilinde tür imzası çizilmez (organik yapı).
- `--station-close` yalnız oyuncuyu yaklaştırır, kamera zumunu değiştirmez; pencere/bant gibi yakın ayrıntılar büyütülerek incelenmedi.
- Kül ve Sayıcılar istasyonlarının oyunda çıkması bu işin kapsamında değil (galaksi tarafı).


# Büyük parçalarda ırk başına kompozisyon, Orun tür imzası, taret tabanı (v0.59, 15.12)

Kullanıcı notu (v0.58 raporundaki eksikler): "Bunları da düzeltelim."

## Büyük parçalar (`tools/artgen/racebig.py`, raceparts.py sonunda yüklenir)
v0.58'de büyük parçalar ortak ırk yapı taşlarından aynı yerleşimle kuruluyordu. Artık on parça (kuşatma topu, omurga mızrağı,
kuşatma tareti, dev sürücü, büyük itici, ana gemi iticisi, ana reaktör, çekirdek reaktör, ana hangar, füze silosu) Kehribar
dışındaki beş ırkta elle ayrı kompozisyon (50 çizim). Kehribar v0.58 yerleşimini korur (sanayi düzeni).

| Parça | Mavi | Korsan | Orun | Kül | Sayıcılar |
|---|---|---|---|---|---|
| Kuşatma topu | ray topu, üç kondansatör küresi | bantla bağlı üç uyumsuz namlu | sarmal kabuktan çıkan kristal mızrak | dişli çene, kor boğaz | iç içe küçülen kare kesitler |
| Omurga mızrağı | halka hızlandırıcı | kafes kiriş + çalıntı kafa | omurga ve kaburgalar | havada duran kırık çiftleri | sıra sıra kapı çerçeveleri |
| Kuşatma tareti | kubbe + çift ray | yamuk kaynaklı kule | deniz şakayığı | krater + üç diş | kare kule, iki namlu çifti |
| Dev sürücü / iticiler | tek dev çan + halka | uyumsuz lüle demeti | denizanası çanı | kor yarıklı yekpare taş | dama düzeninde hücre dizisi |
| Ana reaktör | atom (eğik yörüngeler) | kazan + baca | tohum kesesi, inci salkımı | lav gölü (krater) | 3×3 küp matrisi |
| Çekirdek reaktör | tokamak | zincirli üç çalıntı çekirdek | sarmal kabuk | kor güneş + kırıklar | çetele ve abaküs |
| Ana hangar | iris kapı | açık hurda güverte + vinç | kuluçka peteği | dişli mağara ağzı | dokuz hücreli depo matrisi |
| Füze silosu | döner silo | eğik fırlatma rayları | ayçiçeği sarmalı keseler | bazalt sütunları | 4×4 dama ızgara |

Üretim v0.54 yöntemiyle: yalnız değişen 50 SVG'nin ham çıktısı `detail.py`den geçti.

## İstasyonlar
- `WorldDecor.StationKindOrganic.cs`: Orun dilinde tür imzası (eskiden hiç çizilmiyordu). Ticaret kese salkımı, maden kayayı saran
  dokunaç, dökümhane kor soğan, çiftlik nilüfer yaprağı, karakol diken çemberi + gözcü sap, rafineri sıvı kesesi, fabrika gemi kozası.
- `KTank` ve `KDome` ırka göre biçim: Sayıcılarda küp tank ve kare ekim tavası, Külde altıgen bazalt tank ve kor yatağı.
- Tarama: `-- --autopilot --no-hdr --clean --station-grid=<seviye>[:çeyrek]` tek karede 6 ırk (satır) × 8 tür (sütun) çizer;
  çeyrek 1..4 levhanın dörtte birini (4 tür × 3 ırk) yakından gösterir.
- `--station-close` artık en yakın zum kademesine geçer.

## Taret
Uçuşta taret parçasının sabit namlulu sprite'ı çizilmez; yerine `ShipView.DrawTurretBase` (ırka göre levha + yatak halkası) ve
üstünde dönen kod kafası. Sprite atölye paletinde, uzak görünümde (LOD) ve enkazda kullanılır.

## Bilinen sınırlar (dürüst not)
- Ana kalkan, ana ambar, kondansatör bataryası, nokta savunma bataryası v0.58 yerleşiminde (yalnız iç öğe ırka göre); zırh bloğu
  zaten ırk başına ayrıydı. Kehribar'ın on büyük parçası değişmedi.
- İstasyon taraması: seviye 4 bütün levha (48 çift), seviye 2 ve 1 birer çeyrek görüldü; seviye 3 ve öteki çeyrekler görülmedi.
- Kehribar, Mavi, Korsan tür imzaları aynı yapıyı ırk rengi ve ırk katmanıyla çizer; ırka özel biçim yalnız tank ve serada (Kül, Sayıcılar) ve Orun'da.
- Taret tabanı düz renk (normal haritası yok); sprite tabanına göre daha sade.

## v0.67: ortak kalan parçaların ırk başına kendi tasarımı (15.12)

İstek: "Çoğu parça hâlâ ortak... her parça kendine ait bir tasarım gibi durmuyor." Bu turda ortak yapı taşından (çerçeve + simge,
lüle + levha) kurulu 78 parça kimliği yeniden çizildi (328 çizim, 6 ırk). Kaynak: `tools/artgen/raceown.py` (raceparts.py sonunda yüklenir,
önceki kayıtların üstüne yazar). Kural: her parça işlevini anlatan kendi makinesi, ırkın malzeme diliyle (Kehribar sanayi/köşeli/uyarı şeridi,
Mavi yuvarlak/cam/halka, Korsan yamalı/eğik/hurda, Orun organik/tohum/dokunaç, Kül sivri/kor çatlağı, Sayıcılar kare/ızgara).

| Küme | Parçalar | Kapsam |
|---|---|---|
| Algılama, ısı | scanner, survey_scanner, scanner_long (+ beacon_core, choir_array, whisper_array), ecm_suite (+ siren_beacon), radiator, radiator_large | altı ırk ayrı |
| Hangar | hangar (+ hive_hangar, swarm_bay), hangar_capital (Kehribar) | altı ırk ayrı |
| Büyük gemi | shield_capital, cargo_hold_capital, capacitor_bank, pd_battery | altı ırk ayrı |
| Kehribar büyükler | siege_cannon, spinal_lance, turret_siege, engine_colossus, thruster_large, thruster_capital, reactor_capital, reactor_core, hangar_capital, missile_silo | yalnız Kehribar (ötekiler v0.59 racebig) |
| Görev modülleri | prospector, xeno_decoder, market_link, supply_bay, archaeology_kit, probe_launcher, research_lab, analysis_lab, smuggler_hold, tractor_beam, capacitor, capacitor_large, drill_heavy, refinery, ore_hold, repair_bay, fabricator, missile_magazine, quarters, rocket_pod | altı ırk ayrı |
| Işın silahları | mining_laser (+ t2, t4), ion_cannon, repair_beam (+ t4, nanite_beam) | altı ırk ayrı |
| Kehribar ikinciller | point_defense, pd_heavy, torpedo_launcher, engine2 ailesi (tür başına ayrı makine: çan, iyon, vektör, yaprak, bobin, küre, halka) | yalnız Kehribar |
| Türe özel motorlar | engine_mavi, engine_orun, engine_kul | tek tasarım, hangi gemide olursa olsun kendi ırkının paletinde (`_as`) |
| Tekil | dust_cloak, phase_cloak, living_hull | ırktan bağımsız tek tasarım |

Yöntem: eski ve yeni üretici çıktısı /tmp'de karşılaştırıldı, yalnız değişen 328 SVG depoya alındı, `ArtTool hd` ile yalnız onlar
çizildi ve `detail.py`den bir kez geçti. Yeni SVG dosyası yok; yeni PNG yalnız altı `rocket_pod_emit` (eskiden ışık katmanı yoktu).
Işık halesi `raceown.Gl` içinde kısık tutulur (ışık katmanı oyunda toplanarak biner, büyük hale çizimi boğar).
Kehribar kuşatma topunun namlusu eski bantta bırakıldı (`ShipView.GunCuts` satırı değişmedi).

Bilinen sınırlar (dürüst not):
- `flak_cannon` yeniden çizilmedi (GunCuts'ta "aynı kesim" satırı var, biçim değişirse namlu kayması bozulur).
- Kehribar dışı beş ırkın `engine2` ailesi, nokta savunması ve torpidosu v0.58 yapı taşlarında (ırk lülesi + gövde + tür işareti).
- racearms silah/motor aileleri (v0.61), koridor, drift_engine, kor_cannon ve öteki tekiller ellenmedi.
- Türe özel üç motor ve üç tekil parça ırka göre değişmez (bilerek: yabancı teknoloji olarak okunur).
- Kamara, laboratuvar, ambar gibi odalar yakın zumda kodla çizilir; bu çizimler palette, uzak zumda ve enkazda görünür.
- Eski düşük çözünürlük yedeği `game/assets/sprites/parts` yenilenmedi.
- Oyun içinde bakılmadı: çizimler işlenmiş PNG'lerden levha olarak karşılaştırıldı (indirmeler/sanat/v067-*.jpg). Test koşulmadı (Sim değişmedi).

## v0.68: kalan ortak parçalar ırk başına (15.12)

İstek: "Hâlâ ortak kalanlar: Kehribar dışı beş ırkın ikincil motorları, nokta savunması ve torpidosu, v0.61 silah ve motor aileleri,
uçaksavar topu, koridor, pelerinler ve canlı gövde... Elle çizim hissi." Kaynak: `tools/artgen/racekin.py` (raceown.py sonunda yüklenir,
önceki kayıtların üstüne yazar). Bu dosyada `rbase/rnozzle/rbarrel` yapı taşları kullanılmaz; her çizim ırkın malzeme diliyle elle kurulur:
Kehribar pahlı çelik + uyarı şeridi + perçin, Mavi beyaz seramik + cam + ince halka, Korsan yamalı sac + boru + halat/tel,
Orun kabuk + kristal + damar, Kül bazalt + kor çatlağı + diken, Sayıcılar siyah kutu + beyaz blok + kırmızı kare.

| Küme | Parçalar | Kapsam |
|---|---|---|
| İkincil motorlar | engine_ion, engine_vector, engine_heavy, engine_afterburner, engine_small_t3, engine_medium_t3, engine_fusion, engine_plasma, engine_antimatter, engine_titan, engine_orgu, skip_drive, solar_sail, comet_drive, corsair_engine, drift_engine | beş ırk yeni (`_e2_<ırk>`: ırk gövdesi + türe göre lüle + türe göre makine); Kehribar v0.67 çizimi |
| Savunma | point_defense, pd_heavy, torpedo_launcher | beş ırk yeni; Kehribar v0.67 |
| Uçaksavar | flak_cannon, flak_t3, kul_dust | altı ırk yeni |
| Silah aileleri | gatling (+t4), sniper_cannon (+t4), scatter_cannon (+t3), pulse_laser (+t4), disruptor, thermal_lance, plasma_thrower, rocket_salvo | altı ırk yeni |
| Motor aileleri | engine_pulse, engine_nuclear, engine_ion_array, engine_torch, engine_grav | altı ırk yeni (teknoloji makinesi ırk başına ayrı; çekim motoru tam karo) |
| Öteki | corridor, dust_cloak, phase_cloak, living_hull | altı ırk yeni |

Toplam 45 parça kimliği, 240 çizim. Yeni SVG yok; yeni PNG yalnız dört `flak_cannon_emit`, üç eski ışık katmanı silindi.

Namlu kesimi: geri tepen silahların namlu bandı `racekin.CUTS` içinde belge biriminde yazılı; çizimler bu banda göre kuruldu.
Uçaksavar, gatling ve ısıl mızrak eski `GunCuts` satırına uyar (tablo değişmedi); saçma ve keskin nişancı satırları altı ırkta
tek kesime (x = 24) çevrildi. `python3 tools/artgen/racekin.py --cuts` satırları basar, `guncuts.py` levhası ile bakıldı.

Bilinen sınırlar (dürüst not):
- Motor ailelerinde ve ikincil motorlarda ırk gövdesi ve lüle türü aynı ırk işlevinden gelir (`_e2_<ırk>`): on altı ikincil motor
  ırk içinde ortak gövde dilini paylaşır, fark lüle türü ve makinededir. Parça başına sıfırdan ayrı siluet değil.
- Silahlarda gövde levhası `Hs` ırk malzemesidir (altı biçim); namlu, mekanizma ve imza parçaya özel.
- Kehribar: ikincil motorlar, nokta savunma, torpido v0.67'deki gibi; v0.61 motor ailelerinde Kehribar `kb_engine2` gövdesi üstüne yeni makine.
  Kehribar `drift_engine` eski ortak çizimde kaldı.
- `turret_gatling` simgesi (v0.61, ırk kafası + taban) ve `kor_cannon` (altı ırkta tek çizim) ellenmedi; türe özel üç motor bilerek tek tasarım.
- Sayıcılar'da kademe rengi beyaz blokları boyar (darbe lazeri camgöbeği, bozucu mor, ısıl mızrak turuncu): ırk beyazı bu parçalarda azalır.
- Koridor simgesi yalnız palette ve uzak zumda görünür (yakında koridor kodla çizilir).
- Vektör üretimi: çizgi ve dolgu yine düz renk + sert geçiş; boyanmış illüstrasyon dokusu değil. Fark kompozisyon ve ayrıntıda.
## v0.69 (15.12): uzay arka planı (derin uzay shader'ı), halka gölgesi

Kullanıcı notu: "Gezegen, nebula ve uzay arka planı bu turlarda hiç ele alınmadı." Gözden geçirme sonucu: gezegenler (v0.44 kalite turu),
yıldız ve oyun içi bulutsu bölgesi yakın zumda iyi durumdaydı; asıl zayıf yer genel arka plandı (neredeyse siyah zemin, eşit serpilmiş
tek tip yıldız, zor seçilen soluk leke; uzak zumda ekran boş). Yeni doku EKLENMEDİ, her şey kodla.

- `game/shaders/deep_space.gdshader` (yeni; `Background.UpdateNebula` artık bunu kullanır, `nebula_bg` yalnız oyun içi bulutsu bölgesinde):
  tek tam ekran dörtgende üç derinlik. (1) Gökada şeridi: shader'da üretilen yıldız tozu (kırmızı cüceden mavi deve renk, şeritte sık,
  dışında seyrek), ılık çekirdek parıltısı, yıldızları da örten koyu toz yolları; kamerayla çok az kayar (0,004). (2) Uzak, geniş, soluk
  bulutsu (0,012). (3) Yakın lifli bulutsu (0,035): iki palet rengi + sıcak vurgu rengi (`col_c`), sırt gürültüsünden ince teller, parlak
  düğümler, önünde koyu toz. Bölge maskesi gerçek karanlık boşluk bırakır. Şerit yönü, yoğunluk, palet sistem tohumundan; bölge havası
  (Mood) paleti ve vurguyu belirler, makine bölgesinde şerit kısılır.
- `Background.cs`: yıldız tayfı ağırlıklı (`PickStar`: çoğu soluk turuncu/kırmızı, azı parlak mavi-beyaz), parlak yıldıza geniş hale;
  sistem başına 2-4 uzak gökada ve yıldız kümesi (`DrawSmudges`, en yavaş katman). Shader açıkken (kalite ≥ orta) eski disk tozu ve şerit
  yıldızları çizilmez; düşük kalitede eski çizim aynen durur.
- `WorldDecor.DrawRing`: gezegenin gölgesi halkaya düşer (yıldızın tersi yönde, halkacık başına tek koyu yay).

Sınırlar (dürüst not): shader eskisinden ağır (tam ekranda ~50 gürültü örneği; orta kalitede oktav 3'e iner); kare hızı yalnız bulutta
yazılım çiziciyle görüldü, gerçek ekran kartında ve 4K'da ölçülmedi. Parlaklık `--no-hdr` Compatibility görüntüsüne göre ayarlandı;
Forward+ ve HDR açıkken daha parlak ya da soluk çıkabilir (`Background.UpdateNebula` içindeki `brightness`). Gezegen yüzeylerine, aylara,
yıldıza ve oyun içi bulutsu bölgesine dokunulmadı; buz ve kaya gezegenleri hâlâ eski dokuyla. Halka gölgesi keskin kenarlı ve eğik
halkada geniş görünür (yaklaşık hesap). Uzak gökadalar basit ışık lekesi, sarmal kol yok.

## v0.70 (15.12): boya geçişi, kalan ortak parçalar, logo ve ikonlar

İstek: "Çizim hâlâ vektör ve düz renk; kalan ortak noktalar; arayüz ve marka yeni koyu temaya oturmadı."

### Boya geçişi
- `tools/artgen/paint.py` (yeni): işlenmiş çizimlere (detail.py / hulldetail.py çıktısı) boya dokusu katar. Kuwahara süzgeci (boya lekesi),
  yönü yama yama değişen fırça izi, renk sıcaklığı (açık ışık rengine, gölge tamamlayıcı tona), pigment dalgası, kesik kenar vurgusu,
  oynayan çizgi kalınlığı, kâğıt greni, en çok ~1 px el titremesi (kenarda sıfır; renk, hasar, normal ve ışıma katmanına aynı uygulanır).
  Irk malzemesi: Kehribar is ve çizik, Mavi sır + net parlama lekesi, Korsan pas ve akıntı, Orun damar ağı + ıslak nokta,
  Kül bazalt taneciği + çatlak + kor sıcaklığı, Sayıcılar 8 px panel ızgarası (en az doku).
- Uygulama: `sprites_hd` içindeki bütün parça çizimleri (6 ırk) ve `sprites_bl` gövde seti yerinde boyandı; yeni dosya yok.
  GİRDİ boyanmamış klasördür, aynı klasöre iki kez uygulanmaz: tümünü yeniden boyamak için girdi `git 82fdd0ca` (boya öncesi) sürümüdür.
  Tek parça yeniden çizilince sıra: `ArtTool hd` → `detail.py` → `paint.py` (hepsi /tmp kopyasında), sonucu `sprites_hd`ye kopyala.
- Oyun içi: `shaders/paint.gdshaderinc` (fırça izi + pigment + gren, gemi yerel uzayında, doku yok; uzak zumda `fwidth` ile söner).
  `ship_outline.gdshader` (çatı, kare gövde, parçalar) ve yeni `ship_paint.gdshader` (ışıksız oda katmanı) kullanır. Güç ırka göre
  `ShipView.PaintK`; düşük kalitede kapalı. Önce/sonra için `--no-paint`.

### Kalan ortak parçalar (`racekin.py`)
- İkincil motorlar: `_e2var` lüle türüne göre gövde silueti (ikiz kapsül, basamaklı, kafes, hazne); bloklar ırk malzemesinde (`Hs`).
  Çan lüleli ve 30 birimden küçük motorlar ırkın düz gövdesinde kalır.
- Silah gövde levhası: `Hs(form=)` aile başına biçim (0 düz, 1 basamaklı, 2 yanaklı).
- Ray topu `cannon_t3`: altı ırkta kendi çizimi (`kin_rail`; eskiden topun mavi şeritli kopyası). `GunCuts` yeni "rail" satırı.
- Kor topu: beş ırkta ırk malzemesinde (`kin_kor`); Kehribar özgün çizimde. Kehribar `drift_engine`: ikiz iyon lüleli kendi makinesi.
- Toplam 112 çizim değişti. Dokunulmayan: `turret_gatling` (ırk kafası + taban zaten ayrı), nokta savunma (v0.67-0.68 çizimi).

### Logo ve ikonlar
- `logo.py`: Barlow Semi Condensed Bold (depodaki arayüz yazı tipi), buz beyazı → mavi iki ton, lacivert mürekkep, elle tarama,
  kapı halkası yayı, titreme süzgeci. PNG `rsvg-convert` ile (ArtTool süzgeç bilmez). Açılış ekranı (boot splash) aynı logo, koyu zemin.
- İkonlar (`gen.py --only-icons`): 38 ikon koyu cam çerçevede; mal ikonlarında grup rengi diskten halkaya indi, arayüz ikonlarında
  kehribar yalnız kredi ve enerji. `icon.svg` kapı halkası + gemi oku. `HudBar` zemin rengi tema jetonu. Haritada megayapı adı
  sistem adının ve keşif yıldızlarının altına alındı.

Sınırlar (dürüst not):
- Uçuşta orta zumda boya farkı küçük: geminin çoğu kodla çiziliyor, shader dokusu ±%10 dolayında ton oynatır. Belirgin fark atölye
  paletinde ve yakın zumda. Bu, elle boyanmış illüstrasyon değil; süzgeçle yaklaştırılmış bir dokudur.
- Boya shader'ı yalnız bulutta (`--no-hdr`, yazılım çizici) görüldü; gerçek ekran kartında kare hızı ve Forward+ HDR tonu ölçülmedi.
- Kuwahara ince ayrıntıyı (cıvata, derz) yumuşatır; ince farkın %45'i geri bindirilir ama parçalar biraz daha az keskin.
- Gövde döşeme dokuları (`sprites_bl/tiles`), istasyon, enkaz, gezegen ve eski düşük çözünürlük yedeği (`sprites/parts`) boyanmadı.
- Yükleme ekranı diye ayrı bir ekran yok (oyun tek sahnede açılır); yalnız motorun açılış görüntüsü değişti, ipuçlu yükleme ekranı yapılmadı.
  Açılış ayar adları (`boot_splash/*`) Godot 4.7'de dışa aktarılmış sürümde denenmedi.
- Harita katmanlarının düzeni değişmedi; yalnız etiket çakışması ve sıcak metin rengi düzeltildi.
