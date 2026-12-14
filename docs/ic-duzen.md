# Gemi içi düzen (Cosmoteer mantığı, v0.45, 14.12)

Kullanıcı isteği: "Hepsini Cosmoteer baz alarak düzeltir misin" (gemi yapımındaki eksikler).

## Kurallar (Uzay.Sim)
- `Logistics.Costs`: koridor 0,4 · kapı 1 · boş zemin 1 · parça içi 1,6 · **kapısız zırh geçilmez** (-2) · gövde dışı -1.
- Zırhın kestiği silah `Logistics.Info.Blocked` sayılır; mesafesi (genişlik+yükseklik) × 1,5 cezalı olur (tayfa dışarıdan dolaşır).
- `Logistics.WalkFactor`: fiziksel tayfa hücre maliyetinin tersiyle yürür (koridorda 2,5×, parça içinde 0,6×).
- `Logistics.QuartersCrewOf`: yaşam odası tayfası alanla büyür (2×2 = 6, 3×3 `quarters_large` = 13).
- `Interior.For(design)`: yaşam odasından (yoksa köprüden) her parçaya yürüme mesafesi → müdahale çarpanı 0,5-1,3.
  `DamageControl` yangın söndürme, yırtık yamama ve sessiz onarımı bu çarpanla yapar.
- `Interior.Routes` (kaynak→silah tayfa yolları) ve `Interior.Doors` (yolların iki oda arasından geçtiği kenarlar; silah/motor/zırh oda sayılmaz).
- `Interior.OpenDoors(bp, cat)`: kesik her silaha zırhtan en kısa geçit; zırh hücreleri `door` olur (geniş zırh bölünür).
- `DesignAnalysis`: ANALYSIS_CREW_BLOCKED (kırmızı), ANALYSIS_QUARTERS_FAR, ANALYSIS_NO_QUARTERS.
- Arena: teslim olma zarı kapalı. `BudgetArena.Tiers(d)`: bütçe basamakları tasarım fiyatının 1/2/3/5 katı.

## Arayüz
- Atölye: "Tayfa yolları" katmanı (varsayılan açık), "Kapı aç" düğmesi, savaş duruşu satırı (tasarımla kaydolur), Arena menüsünde bütçeli düello, istatistikte tayfa satırı.
- Otomatik doldurma sonunda kapı açar.
- ShipView: kapılar her tasarımda, Zırh Kapısı parçası (tayfa geçerken açılır), beslenmeyen silahta yanıp sönen şarjör rozeti.
- Mod yükleyici: `user://mods/<ad>/{parts,hulls,ships,sprites}`; `GameData.ModReport`, `ShipArt.ModSprites`.

## Demo bayrakları
- `res://scenes/Editor.tscn -- --editor-demo --editor-ship=<id>` (tasarımı yükle, hayalet yok), `--editor-budget`.
- `-- --autopilot --crew-demo --clean --starve` (beslenmeyen silah rozeti).

## Hazır tasarımlar
`dotnet run --project tools/Uzay.Balance -- --open-doors /tmp/doors` kesik silahlı hazır gemileri listeler ve yeni parça listesini yazar.
v0.45'te dreadnought, dreadnought_mk3, escort_carrier, supply_tender, unique_kor kapı aldı. `InteriorTests.StockDesigns_HaveNoWalledGuns` bunu korur.

## Hazır gemilerde tayfa yolu ve yaşam odası (14.12, ikinci tur)
Eski eksik: 40 hazır tasarımın 37'sinde yaşam odası da koridor da yoktu; üç gemide (devriye korveti, korsan kabadayısı, Filiz) köprü
zırhla çevriliydi, tayfa evinden 3-9 parçaya ulaşamıyordu.
- `InteriorFit.Furnish(bp, cat)` (src/Uzay.Sim/World/InteriorFit.cs) var olan parçalara dokunmadan yalnız BOŞ gövde hücresine ekler:
  yaşam odası (30+ hücre 1, 110+ hücre 2, 260+ hücre 3; en uzak istasyona yürüyüşü en çok kısaltan boş 2×2 yere), kapı (ikmal yolu ve
  ev yolu zırhla kesiliyorsa), koridor (evden her silaha, reaktöre, kalkana, motora, köprüye en kısa yolun boş hücreleri; tavan gövdenin 1/4'ü).
- `InteriorFit.Audit` denetim satırı verir; `dotnet run --project tools/Uzay.Balance -- --fit-interiors [--write]` tabloyu basar, `--write` dosyaları günceller.
- Sonuç: 29 tasarım değişti. Yaşam odası olan tasarım 3 → 18, koridoru olan 3 → 29, evden ulaşılamayan parça 20 → 0, ortalama müdahale
  çarpanı en düşük 0,59 → 1,04. Fiyat artışı çoğunda %1-7 (korsan kabadayısı %22: 930 ¢), kütle artışı %1-4.
- Bilerek dokunulmayanlar: 30 hücreden küçük gövdeler (keşifçi, avcı, Kül Gölgesi, korsan akıncısı/keskin nişancısı, Örgü İğnesi: her yer
  köprüye bir adım), robot Sayıcılar (Örgü gemileri: koridor var, yaşam odası yok), dron, savunma kulesi, korsan yuvası.
  Ağır firkateyn, vurucu muhrip ve yük/maden gemilerinde boş 2×2 yer yok: tayfa köprüde yaşar, koridor eklendi.
- Test: `InteriorTests.StockDesigns_CrewReachesEverything_AndHasQuartersAndCorridors` (her hazır tasarım: kesik silah yok, evden her
  istasyona yol var, ikmal çarpanı ≥ 0,99, müdahale ≥ 1,0, yer varsa oda ve koridor var, tasarım geçerli) ve
  `Furnish_AddsQuartersCorridorsAndHomeDoor_WithoutTouchingExistingParts`.

## Bilinen eksikler
- Yaşam odası olan gemilerde "ev" artık köprü değil oda sayıldığı için birkaç gemide en uzak silaha yürüyüş uzadı (dretnot 9,5 → 20,3 hücre,
  Sur 6,9 → 17,3); ortalama müdahale yine de arttı. Atölyede "İç düzeni tamamla" düğmesi yok (kural hazır, arayüze bağlanmadı).
- Arena düelloları kısa (birkaç saniye): mevcut hasar ölçeği ve 70 birimlik başlangıç aralığı; ayrı denge işi.
