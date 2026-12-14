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

## Bilinen eksikler
- Hazır gemilerin çoğunda koridor ve yaşam odası yok (tayfa köprüde yaşar); iç düzen çalışır ama örnek tasarım olarak zayıf.
- Arena düelloları kısa (birkaç saniye): mevcut hasar ölçeği ve 70 birimlik başlangıç aralığı; ayrı denge işi.
