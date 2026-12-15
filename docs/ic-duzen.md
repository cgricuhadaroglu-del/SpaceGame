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

## v0.63: iç odalar ve anlamlı animasyon (15.12)

İstek: gemi içi elemanların çizimi yetersiz, daha ayrıntılı olsun; yalnız bazı parçalara anlamlı animasyon (reaktör iyi, her şey hareket ederse disko olur).

Kod: `game/scripts/ShipView.Interior.cs`. `RoomOf(PartDef)` parçayı oda türüne çevirir; oda olan parça yakın zumda simge sprite'ı yerine kodla çizilir (`DrawRoomPart`, önbellekli katman, parça yerel çerçevesinde `Pen` ile). Palet simgesi, uzak görünüm (LOD) ve enkaz sprite'ta kalır. Yeni doku yok.

| Parça | Önce | Şimdi |
|---|---|---|
| Köprü, amiral köprüsü | ok simgesi | pruva camı, üç ekranlı konsol, kaptan koltuğu, yan istasyonlar; amiralde harita masası |
| Ambar (3 boy) | dört sandık simgesi | yuva yuva sandık, konteyner, varil; sayı gerçek yük doluluğundan; büyük ambarda tavan vinci |
| Cevher ambarı | düz kahverengi | hazne, doluluk kadar cevher parçası, taşıma bandı |
| Cephanelik | kırmızı noktalar | raflarda füzeler, sayı kalan füze/mermi oranından |
| Kaçakçı bölmesi | kutu | kaydırılmış sahte zemin, gizli sandıklar |
| Kondansatör (3 boy) | parlak çubuklar | bakır bara, silindir hücreler, şarj penceresi |
| Rafineri | iki halka | huni, pota, tanklar, borular, külçe teknesi |
| Üretici | sarı küre | ızgaralı tabla, iş parçası, köprü rayı, makaralar, kovan kasası |
| Onarım atölyesi | yeşil artı | tezgâh, yedek levhalar, beşikte dronlar, kaynak tüpleri |
| İkmal, çözücü, pazar bağlantısı, kazı takımı | simge | raflar; kristal kaidesi; borsa masası; kazı masası |
| Laboratuvar (2 boy) | renkli küreler | tezgâh, numune tüpleri, numune kabini, ekranlı konsol |
| Kamara | düz zemin + dikdörtgen yatak | halı, yastık/battaniyeli ranzalar, masa, tabure, dolap |
| Koridor | düz ızgara | baklava sac, duvar dibi boru hattı, zemin ışığı |

Dokunulmayanlar: reaktör (beğenildi, referans), kalkan, tarayıcı, hangar, radyatör, motor ve silah sprite'ları.

Animasyon kararı (yalnız bir durumu anlatan hareket):
- Kondansatör: pencereler gerçek şarj kadar dolu; dolan hücre nabız atar, aşırı yükte renk sarıya döner.
- Rafineri: pota yalnız ambarda cevher varken kızarır.
- Üretici: köprü yalnız alaşım varken tablayı tarar, yoksa park eder.
- Onarım atölyesi: kaynak kıvılcımı yalnız gövde hasarlıyken, aralıklı.
- Laboratuvar: ekranda yavaş ölçüm izi, numune kabininde sakin ışık.
- Amiral köprüsü: harita masasında yavaş tarama.
- Motor: gazla ısınan lüle tarafı ve soğutma kanadı titreşimi (soğuk teknolojide mavi).
- Kalkan jeneratörü: nabız kalkan doluluğuna bağlı, kalkan çökünce sönük.
- Sabit kalanlar: ambar, cephanelik, ikmal, küçük konsollar, kamara, koridor, zırh.
- Durum lambası: sağlam parçada sabit ve soluk; yalnız hasarlı parçada yanıp söner. Etkisiz gemide hiçbir parça canlı değil.

Bulutta: `-- --autopilot --interior-demo[=ırk][:x,y,genişlik] --clean` (`MainInteriorDemo.cs`). HDR'li bulut karesinde kodla çizilen yüzeyler soluk çıkar; `--no-hdr` ile bak.

Bilinen eksikler: oda yerleşimleri tek boya göre yazıldı (rafineri, üretici, onarım 2×2; çözücü, pazar 1×1; kazı 2×1), veri başka boy verirse taşar. Üretici/rafineri etkinliği oyuncu gemisinin yüküne bakar, sim'deki gerçek üretim anına bağlı değil. Oda paleti ırk şerit rengini alır ama eşya biçimi ırka göre değişmez. Kare hızı kalabalık sahnede ölçülmedi. Windows'ta elle denenmedi.


## v0.65: ışıksız oda katmanı, kalan odalar, ırk eşyası, kapılar (15.12)

İstek: "Gemi içi elemanların çizimlerini de detaylandıralım. Gemi yakınlaşınca yaşıyor olmalı. Koridor kapılarını gözle görünür hâle getirelim."

Katmanlar (`ShipView._Ready`): `Rooms` (önbellekli, `DrawRooms`) ve `RoomLife` (her kare, `DrawInteriorLive`) ışıktan etkilenmez (`LightMode.Unshaded`). Oda, kamara ve koridor artık ana çizimde değil bu katmanda; ana çizim altına yalnız koyu zemin koyar. Sonuç: oda tonu sahne ışığına ve HDR 2B'ye bağlı değil, `Lit` 0,86. Çatı kapanırken katman solar (`SyncRoomLayers`). Ana çizimdeki is, hücre hasarı ve amblem oda katmanının altında kalır (odanın kendi hasar lekesi var).

Yeni odalar (`ShipView.InteriorLife.cs`, hepsi parça boyuna göre parametrik): tarayıcı/karıştırıcı (`Room.Sensor`: çanak kaidesi, dalga kılavuzu, konsol), kalkan jeneratörü (`Room.Shield`: sekiz bobin, çekirdek, soğutma hatları), hangar (`Room.Hangar`: pist, beşikte dronlar), radyatör (`Room.Radiator`: kanat paketi, sıcak/soğuk hat), onarım/çekici ışın (`Room.Beam`), sonda (`Room.Probe`). Reaktör ve motor sprite'ta kaldı (reaktör beğenildiği için, motor dış donanım olduğu için).

Irk eşyası (`Pen.Race`, `Box/Screen/Seat/Tank/FloorBase`): Kehribar pahlı çelik; Mavi kapsül gövde ve oval ekran; korsan yamalı, perçinli, çatlak ekran, sandık tabure; Orun oval kabuk, ışıyan kese, yuva, damarlı zemin; Kül bazalt blok, kor damarı, taş kürsü; Sayıcılar keskin kutu, kırmızı nokta ekran, koltuk yerine şarj yuvası. Koridor her ırkta aynı.

Tek boylu odalar (rafineri, üretici, onarım 2×2; çözücü, pazar 1×1; kazı 2×1) başka boyda parça gelirse `RoomXf` ile ölçeklenir, taşmaz.

Canlılık (kural aynı: yalnız durum anlatan hareket):
- Tarayıcı çanağı yavaş döner (tarıyor); karıştırıcı dönmez.
- Kalkan çekirdeği doluluk kadar parlar, yeniden dolarken bobinler sırayla yanar, çökünce sönük.
- Radyatör kanatları gemi ısısı kadar kızarır.
- Hangar pist ışıkları yalnız dron kalkış döngüsünde koşar.
- Koltuklarda oturan tayfa (`DrawSitters`): sabit durur, 10-16 saniyede bir başını çevirir. Köprü hep dolu, diğer odalar yaklaşık üçte iki. Sayıcılar'da şarj yuvasında gövde.
- Kamarada uyuyan tayfa sabit. Her odada sabit tavan ışığı havuzu.

Kapılar (`ShipView.Doors.cs`): yer = tayfa yolunun parça sınırını geçtiği kenar (`Interior.Report.Doors`, kural aynı), aynı odanın aynı yüzünde tek kapı, yol geçmeyen odaya tek kapı (yalnız görüntü). Koridorun odaya değen her kenarı artık kapı değil duvar. Çerçeve (eşik, söve, sarı çentikli eşik levhası) `Rooms` katmanında; kanatlar ve durum ışığı `RoomLife` katmanında. Kapalı buz mavisi, tayfa 0,85 kare yaklaşınca yeşil ve kanatlar sövelere kayar, kilitli kırmızı (komşu parçada yangın, yakında gövde yırtığı, yok olmuş parça, etkisiz gemi). Işık yanıp sönmez. Zırh kapısı parçası aynı dilde, tam kare.

Bulutta: `-- --autopilot --interior-demo[=ırk][:x,y,genişlik] --clean --no-hdr`; gösterimde kapılar sırayla açılır ve birkaçı kilitli görünür (`ShipView.DoorDemo`).

Bilinen eksikler: tayfa yolu kapısız kenardan da geçebilir (sim yolu kare bazlı, kapı yalnız görüntü; tek kapı kuralı okunurluk için). Tayfa geçerken açılma yalnız gösterim kipinde görüldü, gerçek tayfayla izlenmedi. Koltuktaki tayfa sim'deki tayfa sayısına bağlı değil. Koridor ırka göre değişmiyor. HDR'li bulut karesi (Compatibility) bütün sahneyi soluk gösteriyor; odalar artık geminin geri kalanıyla aynı tonda ama Windows (Forward+) görüntüsü doğrulanmadı. Kare hızı ölçülmedi.

## v0.72: küçük gövde kuralı ve "İç düzeni tamamla" düğmesi (15.12)

- Düğme v0.46'da bağlanmıştı ama üç kusuru vardı: küçük gövdede hiçbir şey yapmıyordu, kapı açtığında parça sayısı değişmediği için "eklenecek bir şey yok" diyordu, kariyerde geniş zırhı kapı için bölerken alınamayan parçaları sessizce atıyordu (zırh kaybı). `EditorUi.Furnish` artık oda/koridor/kapı sayar, depo ve tersaneyi sayıyla denetler (`Lacking`), kapı alınamıyorsa zırha dokunmayan düzene düşer ve nedenini söyler (`EDITOR_FURNISH_FULL/STOCK/NONE`).
- **Ranza bölmesi** (`parts/bunk.json`, 1×2, `quarters` etiketi, 3 tayfa, çizimi kodla: `ShipView.Interior.RoomBunk`). 30 kareden küçük gövdede (`InteriorFit.Small`) 2×2 oda yerine ranza aranır; 10 kareden küçük gövdede (dron boyu) aranmaz. Koridor tavanı küçük gövdede karenin altıda biri.
- **Tek ranzada köprü de evdir** (`Interior.HomeRule`): toplam yatak bir odadan (6) azsa köprü ev sayılmaya devam eder; ranza müdahaleyi düşürmez. Ranza müdahaleyi yine de düşürüyorsa `Furnish` koymaz.
- 2×2 boş yeri olmayan ve hiç odası olmayan orta gövde de bir ranza alır (yük gemileri, madenci).
- **Tayfasız gövde** (dron, kule, yuva, Örgü): oda yok; boş kare yol üstündeyse bakım koridoru çekilir. Hazır dron ve önleyicide boş kare yok, kulede boş kareler yol üstünde değil: bu üçü değişmedi.
- Ranza alan hazır gemiler: ash_shade, pirate_raider, pirate_sniper, pirate_bomber, bulk_freighter, deep_miner, heavy_hauler, mining_barge; orgu_igne iki bakım koridoru. `light_scout` dosyası değişmedi (test sabit kare kullanıyor), `heavy_frigate` değişmedi (ranza yükseltme planının güç payını bozuyordu).
- Bulutta: `res://scenes/Editor.tscn -- --editor-demo --editor-furnish [--editor-ship=<id>] --no-hdr` düğmeye iki kez basar, SELFTEST satırı basar.
