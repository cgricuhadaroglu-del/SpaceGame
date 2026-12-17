# Uzay: mimari (tüm proje haritası)

## A246 kontrol ve veri akışı

- Güvertede DeckLife, RackLedger, ProductionCycle ve HazardLight gemiden okur. Görevli konumlarını ve stokları yalnız simülasyon değiştirir. BattleTimeline gerçek isabetlerin sırasını korur. WreckSplit görsel enkazı böler.
- RouteAtlas seçili haritayı aynı tasarımın kapı ve lojistik verisinden kurar. En kısa tayfa yolunu yaşam alanları arasından seçer. Gösterilen yol süresine iş ve bekleme süresi eklenmez. Atölyedeki güç dengesi ve saniyelik hasar tasarımın ShipStats değerleridir.
- YardCycle simülasyon saatini kullanır. Drydock yalnız uygun yuvada görünür. LocalProduction yalnız yanaşılmış istasyon için bağımsız bir kopyada üretimi ilerletir. Gerçek alış ve satış aynı fiyat kurallarını kullanır.
- FleetTactics aynı hedefe yönelik karar, koruma ve geri çekilme durumlarını üretir. LastWatch ana hikâyenin mevcut sayaçlarını kullanarak aşamayı, çıkış sistemini ve olay türünü saklar. Olay dinleyicisi yeni bir rastgele sayı tüketmez.


- `CourierArt`, `DeckHatch` ve `Stowage` fiziksel personel, kapı ve stok verilerini sunar. `WeaponMotion` ve `Ordnance` silah ailelerini atış durumundan hareket ettirir.
- `BattleTimeline` isabet türünü korur. `Breach` gemi başına en çok 12 sıcak nokta tutar. `DeathShards` ve `Wreckage` kopma anında kalan hücreleri ve soğumayı işler.
- `WorkshopBatch` hareketin tamamını denetler. `WorkshopSelection` tek işlemle geri alınabilen değişikliği uygular. `Yard` gerçek tedarik yollarını sayar.
- `FleetTactics` savaşan iki tarafı yerel ölçekte değerlendirir. Hedef bulma ve silah denetimi gemide kalır. `WingOrders` mevcut oyuncu komutlarını çağırır.
- `TradeDesk` kayıtlı uzak fiyatlarla rota önerir. `Economy` hem fiyat önizlemesi hem gerçekleşen toplamı hesaplar. Aynı limanda anında alıp satarak kazanç sağlanmaması için primli satış katsayısının tavanı o limanın en düşük alış katsayısıdır. `RelationsDesk` tahmini itibarı `Reputation.TradeDelta` ile okur. Bu ekler kayıt şemasını değiştirmez.

## A246 filo performansı

`SpatialGrid` dolu hücrelerin sınırını ve hücrede tek bir taraf bulunup bulunmadığını saklar. Seyrek bölgelerde aday sırasını aynı tutmak için dolu hücre listesini gerektiğinde sıralar. Hedef seçimi ve isabet kararı simülasyonda kalır. `BattleTimeline` yalnız çizim olaylarını süreleri dolunca temizler. Patlamanın dönen köşesini de kapsayan ekran denetimi hasar hesabını etkilemez.

`SkyCoverage` sabit yıldız dokularının alfa kanalını bir kez tarar. `SkySheets` kaynak UV koordinatlarını koruyarak görünür kareleri tek ağda toplar. Süzme payı sekiz pikseldir. Yoğun ve küçük gösterilen dokular tam çizilir. `--full-star-sheets` karşılaştırma için seçimi kapatır.

`SpatialGrid` boş hücreleri atlar. Tasarımın sabit değerleri gemi başına tekrar hesaplanmaz. Sorgu ve hedef sırası, gerçek ekip gereksinimi ve hasar geçişleri simülasyon testlerindedir.

`Fleet` kalabalık görünümünü 22 görünür gemiden itibaren açar ve sayı 16 altına düşünce kapatır. `ShipCache.GateEntry` görüntü ölçeği güncellendikten sonra aynı anahtarlı en az iki uygun gemi için ortak dış gövdeyi hazırlayabilir. Sınırlar 36 kayıt ve 4.194.304 doku pikselidir. 120 kare kullanılmayan gövdeler atılır. Kaplamalar geminin hasarını, kullanıcı boyasını veya iç görünümünü örtemez. `DeepSky` her görünümün sabit uzak katmanlarını ayrı tutar. Kamera hareketi, çözünürlük veya renk değişikliği geçerli görüntüyü hemen iptal eder.

## A246 arayüzü

`BridgeMenu` ve `Hangar` aynı medeniyet profillerini ve oyun içindeki gemi planlarını kullanır. `CultureDeck` güverte donanımlarını mevcut odalara yerleştirir. `Workshop` editörün var olan denetimlerini gruplar. `WorkshopInspector` seçim ve yerleştirme sonuçlarını alt satıra yansıtır.

`ConsoleLayout` gösterge aralığını ekran genişliği ile sol ve sağ panellere göre hesaplar. `FlightConsole` gemi verisini görsel hücrelere dönüştürür. `Instruments` ve `Radar216` paket içinde bu katmanları kullanır. Radar merkezini ve ölçeğini konum seçimiyle paylaşır. Bağlantılar `Source/Upgrade/Program.cs` içinde çalışma zamanı doğrulandıktan sonra kurulur.

## Gezegen ve medeniyet katmanları

`PlanetScene` uçuşta ve sistem haritasında görünür cisimleri günceller. Uzak görünümde uyduları gizler. `OrbitLight` yıldızın haritadaki yönünü gezegenin ekvator düzlemine yansıtır. Derinlik verisi olmayan iki boyutlu sistem için bu bir görsel varsayımdır. Bakış doğrultusundaki örtülme ile ışık doğrultusundaki tutulma bağımsız hesaplanır. `planet_light.gdshader` yüzey, atmosfer ve gölge katmanlarını hücre maskeleriyle örnekler. Kaynak her iki derlemeye gömülüdür.

`FleetIdentity` gemi planı ve kaplama tercihinden altı parça ailesinden birini seçer. `CivicPort` sekiz istasyonun mevcut yuvalarına aynı aileden merkez ve kol kaplamalarını yerleştirir. `Hangar` ve uçuş ortak çizim yollarını kullanır. `SurveyFlight` yalnız istenen otomatik pilot oturumuna kamera ve önizleme ayarı verir.

## Madencilik

`Chart.Belts` 40 birim komşulukla birbirine bağlı, rezervi kalan asteroitleri toplar. İşaretçi, en bol kaynağın kuşak merkezine en yakın etkin kayasına bağlanır. `AsteroidGrid` kazılabilecek son hücreyi belirler. `RockSurface` kalan hücreleri, damar birleşimlerini ve dış kenarları aynı diziden oluşturur. `BoreEmitter` ışınları etkin lazerlerin ağızlarından bu noktaya taşır.

`ExtractionTrail` simülasyondaki akışı, kırılmayı, zengin parçanın ayrılmasını ve ambar aktarımını en fazla iki saniye ve 192 olay boyunca saklar. Bu görüntü geçmişi sistem değişince temizlenir. Kayıt biçimine veya ekonomiye eklenmez. `MiningArt` başarılı işlemleri simülasyon saatine göre gösterir. Madencilik deneme uçuşları yalnızca açıkça seçilen otomatik pilot kipinde başlar.

## Gökyüzü

`SkyMotion.Project` kamera merkezini her katmanın kendi tekrar aralığına indirger. Girdi dünya pikselidir. Doku kaydırması işaretli kamera koordinatlarında da kesintisiz kalır. Yakınlaştırma ve ekran yüksekliği yalnızca kare ölçeğini belirler. Sistem anahtarı galaksi tohumunun 31 katı ile sistem kimliğinin toplamıdır. Görüntü için simülasyonun rastgele sayı dizisi tüketilmez.

`DeepSky` uçuşta üç yıldız, üç gaz ve bir yakın toz katmanını sıralar. Dar görünümde öndeki parlak gaz ve toz çizilmez. `StellarArt` yıldız türünü, `NebulaArt` iyon, toz ve sis ayrımını okur. Görsel hareketin saati simülasyon saniyesi ve son adımın ara değeridir. Işınım, görüş ve bulutsu etkileri Sim katmanında hesaplanmaya devam eder.

`Chart.cs` simülasyondaki konumları aynı ölçek ve ötelemeyle haritaya taşır. Bölge ipuçları istasyon ve kapı seçimini engellemez. `SkyTour.cs` sadece iki test bayrağı birlikte verildiğinde gözlem kamerasını başlatır.

## İstasyonlar

`StructureGrid` üzerindeki yan yana iki kilit hücresi, arka bağlantı ve açık yaklaşma yolu aynı iskeleye ait olmalıdır. `game/scripts/PortLayout.cs` bu çiftleri değişmez plana göre önbelleğe alır. Dökümhanenin kuzeyinde iki farklı iskele bulunur. Madendeki iki tekli kilit oynanışta kalır, geniş vinç takılmaz. Görsel merkez çiftin orta noktasıdır. `Station.TryDock` ve seviye eşikleri değişmez.

`StationTraffic` konumları yerel +X dışarıyı gösterecek şekilde döndürür. Hücre adımı 64 birimdir. İstasyon büyüse de ziyaretçi gövdesinin boyu sabit kalır. Kargo yuvası ve motor bağlantısı gövdenin 160 × 96 planındaki konumlardan hesaplanır. `PortCycle` simülasyon zamanını kullanır. `HoistCycle` ve `DroneCycle` yalnızca tam kilitli evrede ilerler. Kıskaç çözülmeden önce vinç çekilir ve dron yuvaya döner.

`StationIndustry` üretim kollarını, tarayıcıları ve türbinleri planın gerçek bağlantılarına oturtur. Efekt kalitesi ziyaretçi sayısını belirler. Düşük kalitede veya sarsıntı ve parlama azaltıldığında kaynak ışığı yumuşar. Filo hangarında aynı çizimler kapalı servis kapılarıyla sabit görünür.

## Gemi içi yaşam

`Roster` ve `Logistics` tayfanın yolunu, varışını, görevini ve yükünü yönetir. `DeckLife` bu değerleri değiştirmeden kamara bakışını, bilek ekranını, koridorda karşılaşmayı ve bakım sırasında kullanılacak konumu hesaplar. `Crew` gölge, kişi ve yük katmanlarını aynı konumdan çizer. `CourierArt` el ve taşınan nesne için aynı tutuş noktasını kullanır.

`Habitat` köprü ve kamaralarda güç ile görev göstergelerini, `Stowage` depolardaki hazır miktarı ve yükleme kızağını, `Maintenance` ise çalışma süresi ile parça sağlığına göre servis takımını yönetir. Bir adımlık görev yenilemesi sırasında geçici duruş korunur. Sipariş değişince bu duruş bırakılır. Bu görsel durum kaydedilmez.

`ShipView.DrawInteriorLive` kapı kanatları için `ShipView.SimTime` değerini kullanır. Windows paketinde aynı saat `Upgrade.LinkDeckClock` ile bağlanır. `DeckDemo` yalnızca seçilen otomatik güverte uçuşunda çalışır.

## Savaş efektleri

`CombatLayer`, her simülasyon adımında `CombatFx.Sync` üzerinden olayları okur. Ses ve gövde aydınlatması aynı olay listesini kullanmaya devam eder. `BattleTimeline` en fazla 80 görsel olay tutar. Büyük patlamalar ve gemi kaybı, küçük darbelere göre önceliklidir. İsabetin plaka üzerindeki konumu gemi koordinatında, serbest parçaların konumu dünya koordinatında izlenir. Onarılan ve ayrılan yüzeylerin izleri silinir.

`BlastArt` ve `BallisticArt` patlamaları ve atış ailelerini, `ShieldWave` kalkanın darbe ve yeniden oluşma evrelerini, `FireArt` yanan bölmeleri gösterir. `DeathShards` önceki adımın gövde planından yalnız kalan hücreleri toplar. Geçici gruplar ek çarpışma, hasar veya ganimet üretmez. Kalıcı enkaz mevcut kayıt biçimini kullanır.

## Makine hareketleri

`MachineDrive` itki ve ısıdan aldığı yükü birinci dereceden bir gecikmeyle izler. Mil açısı geçen simülasyon zamanı boyunca hesaplanır. Her geminin görsel durumu ayrı tutulur, gemi bellekten çıkınca otomatik bırakılır. Duraklatmada zaman ilerlemez. Güç kaybında mil durur. `Machinery.cs` sağlam hücrelere ait katmanları güvertede tayfanın altına, kapalı görünümde zırhın üzerine yerleştirir. İki görünüm arasında aynı parça bir kez çizilir.

`Nozzle.cs` motor yönünü ve gazı, `WeaponMotion.cs` son atışla soğuma süresini, `ProductionMotion.cs` üretim emrinin teslimatlarını ve iş süresini okur. `CourierArt.cs` tayfanın görev ve yüküne göre kol, el ve adım konumlarını seçer. `Wreckage.cs` ayrılan bölümlerde hücrelerin modül içindeki özgün yerlerini kullanır. Kalıcı enkaz kayıtları eski hücre planını taşımadığından bu kayıtlar için üç parçalı enkaz görünümü kullanılır.

## A246 yüzeyleri

`FleetIdentity` standart plakayı medeniyete özgü bağlantı yuvasıyla değiştirir. `HullRelief` aynı tasarıma ait parça yerleşimlerini paylaşır, hasarı anlık gövdeden denetler. Üç hücrelik taşıyıcı, iki hücrelik hava girişi ve tek hücrelik kapak tüm destekler sağlamsa görünür. Hücrede özel bir zırh malzemesi seçildiyse medeniyetin varsayılanından önceliklidir.

`HullRelief` plaka bağlantılarını taşıyıcı hücrelerle eşler. `EngineCasing` büyük ve küçük motorun kapaklarını, pompa ve ısı kanallarını ayrı katmanlardan okur. Dört motor ve altı zırh katmanı da hücre planıdır. Yüzey verisi ile kenar farkları iki örneklemeyle okunur. Boya, hareketli makine ve hasar katmanları mevcut gemi durumuyla çizilir.

`tools/a246/Source/Hooks/HullLighting.cs` gemi planını, hücre hasarını ve anlık gemi dönüşümünü okur. `grid/surfaces.json` malzeme katsayılarını, `grid/hull_light.gdshader` ise kaynak renklerin ışığa tepkisini tanımlar. Bu katman simülasyona yazmaz. Ayrıntılı testler [A246 derleme kılavuzunda](../tools/a246/README.md) yer alır.

Aynı klasördeki `ArmorState.cs` görsel hasar kademelerini, sağlam komşuluğu ve hasarın gösterileceği hücreyi hesaplar. `ArmorFinish.cs` gemi üzerindeki son boya katmanının üstüne bağlantıları ve hasar izlerini yerleştirir. `Access.cs` görünür geminin kademesi değiştiğinde çizimi yeniler. `CombatLight.cs` etkin simülasyondaki savaş olaylarını gemi kimliğine göre gruplar ve gövdeye göre yerel konuma dönüştürür. Geçici ışıklar simülasyon saatiyle söner. Bu veriler kayıt dosyasına eklenmez.

## Windows dağıtımı A246

Windows dağıtımı `tools/a246/grid_build.py` ile hazırlanır. `tools/a246/Source/Upgrade/Program.cs` temel derlemeye `SpaceNext` bağlantılarını ekler. `tools/a246/Source/Hooks` içindeki sınıflar Windows arayüzünü sağlar. `tools/a246/grid` altındaki çizimler, `game/locale/strings.csv` dosyasındaki GRID_ satırları ve planlar dağıtımın Grid klasörüne gider. Oyuncu kılavuzu `tools/a246/GRID.txt` dosyasıdır.

- Gemi düzeni, kapılar, hücre stokları ve üretim sırası birlikte çalışır. Simülasyonda `World/RoomStores.cs`, `World/Manufacturing.cs` ve `World/Round33.cs` içinde taşıma işlerini izleyebilirsin. İlgili arayüz `Hooks/Watch.cs` içindedir.
- A246 için `src/Uzay.Sim/World/EchoLog.cs` görev evrelerini yönetir. `MainStoryState.Echo` ilerlemeyi taşır. `QuestLog` etkin hedefi listeler. `Hooks/Logbook.cs`, `Chart.cs` ve `World.cs` günlük ve seyir bilgisini gösterir.
- `World/SkillTree.cs` puanları ve emirleri yönetir. `MechState.CommandSkills` ve her `CrewMember.Skills` ayrı kaydedilir. `Hooks/Talents.cs` seçilen kişinin ağacını gösterir. İki yeni durum da var olan kayıt nesnelerinde başlangıç değerleriyle oluşturulur. A246 dünya üretim sürümünü değiştirmez.

[Görev planı](astra/a246-gorev-plani.md) · [Beceri kararları](astra/a246-beceriler.md) · [Gemi sanatı ve derleme](../tools/a246/README.md)

## Temel Godot projesi

16.12.2026, kod sürümü **v0.72** (`game/scripts/Main.cs` içinde `Main.Version`). Bu belge kodu okuyan biri (Astra ya da insan) için projenin
nasıl kurulduğunu, verinin nereden nereye aktığını ve bir şeyi değiştirmek için hangi dosyaya gidileceğini anlatır.
Kurallar ayrı belgede: `docs/astra-kurallari.md`. Oyun tasarımı: `docs/GDD.md`.

Belgedeki her yol depoda var (16.12'de denetlendi). Bir yol bulamazsan belge eskimiştir: `git log -- <yol>` ile ne olduğuna bak, tahminle yeni yol uydurma.

---

## 1. Tek cümlede

Oyun **iki katmandır**: oyun kuralları motor bilmeyen saf C# kitaplığında (`src/Uzay.Sim`), Godot projesi (`game/`) yalnız bu kitaplığı
çalıştırır, sonucu ekrana çizer, sesi çalar ve oyuncunun tuşlarını kitaplığa iletir. Bütün içerik (parça, gövde, gemi, galaksi, ekonomi,
hikâye, metin) **veri dosyasıdır** (`game/data/*.json`, `game/locale/strings.csv`); görseller **hazır dosyadır** (`game/assets/`).

```
            game/data/*.json  ──(GameData.Load)──►  GameCatalog, EconomyDef, GalaxyDef ...
                                                         │
 oyuncu tuşu ─► Main (Godot) ─► Ship.Control ─► Simulation.Update(dt) ─► SimClock: 60 sabit adım/sn
                   ▲                                     │
                   │                                     ▼
                   └──── ShipView / WorldDecor / HUD ◄── durum (gemiler, mermiler, Events) + Clock.Alpha (ara değer)
                              │
                              └─► PlanetScene / CivicPort / FleetIdentity ─► Grid
```

---

## 2. Klasörler

| Yol | Ne | Kural |
|---|---|---|
| `Uzay.sln` | C# çözümü: `Uzay.Sim`, `Uzay.Sim.Tests`, `Uzay` (Godot), `Uzay.ArtTool`, `Uzay.Balance` | `Uzay.ShipGen` çözümde değil, kendi başına çalışır |
| `src/Uzay.Sim/` | Oyun kuralları (simülasyon çekirdeği) | **Godot'a referans vermez.** `TreatWarningsAsErrors` açık: tek uyarı derlemeyi kırar |
| `tests/Uzay.Sim.Tests/` | xUnit testleri; gerçek `game/data` dosyalarını yükler (`TestData.cs`) | Kural değişirse test de değişir |
| `game/` | Godot 4.7.2 .NET projesi (`game/project.godot`, `game/Uzay.csproj`) | İnce katman: kural yazılmaz |
| `game/scripts/` | Godot C# betikleri (çizim, arayüz, girdi, ses) | Sınıf adı = dosya adı; büyük sınıflar `partial` ile parçalı |
| `game/scenes/` | İki sahne: `Main.tscn` (oyun, açılış sahnesi) ve `Editor.tscn` (atölye) | |
| `game/data/` | Tüm oyun verisi (JSON) | Testler bu dosyaları okur |
| `game/locale/strings.csv` | Oyuncuya görünen her metin, `keys,en,tr` | Kodda düz metin yazılmaz |
| `game/assets/` | Görsel, ses, yazı tipi dosyaları | Görseller Astra'nın işi; kurallar `docs/astra/gorsel-sozlesmesi.md` |
| `game/shaders/` | Godot gölgelendiricileri (ışık, kontur, boya dokusu, duman, arka plan, gezegen) | Bkz. bölüm 9 |
| `art/source/` | Eski SVG kaynakları (betikle üretilmiş yer tutucular) | DONDURULDU: yeni iş girmez |
| `tools/` | Araçlar (sanat, denge ölçümü, gemi üretici, hikâye, paket) | Sanat üreten araçlar DONDURULDU (bkz. bölüm 10) |
| `tools/astra/astra.py` | Astra teslim paketi (kur/denetle/uygula), görsel denetimi, varlık listesi | Çizim üretmez |
| `tools/astra/hikaye.py` | `docs/hikaye-veri.md` hikâye tablosunu üretir | Yalnız okur |
| `docs/` | Belgeler | Bu belge, GDD, Astra kuralları ve tur notları |

---

## 3. Simülasyon çekirdeği: `src/Uzay.Sim`

### 3.1 Saat ve adım

- `src/Uzay.Sim/SimClock.cs`: sabit adımlı saat. `TicksPerSecond = 60`, `StepSeconds = 1/60`. Hızlar `AllowedSpeeds = { 0.5, 1.0, 2.0, 4.0 }`.
  Duraklatma `Paused`. Tek karede en çok `MaxStepsPerFrame = 16` adım. `Alpha` = iki adım arasındaki oran; çizim bununla ara değer alır.
- `src/Uzay.Sim/Simulation.cs`: dünyanın tamamı. `Update(double realDeltaSeconds)` saati ilerletir ve her adımda `Step(tick)` koşar.
  Önemli üyeler: `Clock`, `Galaxy`, `CurrentSystem`, `PlayerShip`, `Spawn(...)`, `Jump(gate)`, `Events` (o karedeki savaş olayları:
  atış, vuruş, patlama; görüntü katmanı efektleri bundan üretir), `Credits`, `Inventory`, `Reputation`, `Contracts`, `Officers`.
- Belirlenimcilik: aynı tohum + aynı girdi = aynı sonuç. Rastgelelik `System.Random(seed)` ile, kare süresine bağlı değil.
  **Kural kodunda `DateTime.Now`, `Guid`, kare süresi ya da Godot rastgeleliği kullanma.**

### 3.2 Alt klasörler

| Klasör | Ne var | Başlıca dosyalar |
|---|---|---|
| `Data/` | Veri kayıtlarının C# karşılıkları ve okuyucu | `PartDef.cs` (parça; `Category`, `Width`, `Height`, `Sprite`, `Art => Sprite ?? Id`, `Shape`, silah alanları), `HullDef.cs` (gövde, `layout`), `Blueprint.cs` (hazır gemi: gövde + parça yerleşimi, `Race`, `Role`, `Look`), `GameCatalog.cs` (`AddPartJson`, `AddHullJson`, `Parse<T>`, `ToJson`), `EconomyDef.cs`, `GalaxyDef.cs` (`FactionKind { None, Republic, Pirate, Closed }`), `Variants.cs` |
| `Ships/` | Gemi tasarımı kuralları | `ShipBuilder.cs` (`CheckPlacement`: destek/çakışma), `ShipDesign.cs`, `CustomHull.cs` (kare kare gövde), `CellShapes.cs` (biçimli kare: kama/üçgen/pah/yuvarlak), `PlacementSnapper.cs`, `Workbench.cs` (tersane kuralı), `DesignTools.cs`, `BlueprintShare.cs`, `BuildSettings.cs` |
| `Flight/` | Uçuş | `Ship.cs` (canlı gemi durumu), `FlightModel.cs`, `FlightPerformance.cs`, `FlightSettings.cs` (`game/data/flight.json`), `ShipControl.cs` |
| `Combat/` | Savaş | `Arsenal.cs` (silah aileleri, dönen namlu, darbe, menzil hasarı, zırh direnci), `CombatModel.cs`, `HullCells.cs` (kare kare gövde canı, `HullDamage.Apply/Fate`), `Projectile.cs`, `CombatSettings.cs` (`game/data/combat.json`) |
| `AI/` | Yapay zekâ | `PirateAi.cs`, `TraderAi.cs`, `FleetAi.cs` |
| `World/` | Dünya sistemleri (~100 dosya) | Galaksi, ekonomi, istasyon, filo, tayfa, hikâye, kayıt... Tablo aşağıda |
| `Platform/` | Steam gibi platform soyutlaması | `Platform.cs` (`PlatformSync`, yoksa boş platform) |

### 3.3 `World/` içinde ne nerede

Dosya adı çoğu zaman sistemin adıdır. **Dikkat:** `Round7.cs` … `Round36.cs` dosyaları geliştirme turlarında yazılmış ve **birden çok
sınıf** taşır. Bir sınıfı bulmak için dosya adına değil koda bak:

```
grep -rn "class Logistics" src/Uzay.Sim     # sınıf hangi dosyada
```

| Konu | Dosya → sınıflar |
|---|---|
| Galaksi | `Galaxy.cs` (`Galaxy`, `StarSystem`; `Seed`, `GeneratorVersion`, `WorldRev`), `GalaxyGenerator.cs` (`Generate`, `CurrentRev = 2`, `PlaceElders`), `GateClosure.cs`, `Route.cs`, `Nebulae.cs`, `Hazards.cs`, `Moons.cs`, `SystemTraits.cs`, `Round35.cs` (`Celestials`) |
| Ekonomi | `Economy.cs`, `Station.cs`, `StationGrowth.cs`, `PriceBook.cs`, `PriceTrend.cs`, `Deposits.cs`, `Contracts.cs`, `Law.cs` (yasak mal, tarama), `Salvage.cs` |
| Taraflar | `Reputation.cs`, `Espionage.cs`, `Elders.cs` (Kül kapalı güç, Sayıcılar tersane kilidi), `Warbands.cs`, `KeeperHouses.cs`, `Round9.cs` (`Fronts`, `PirateCapitals`, `AncientGates`) |
| Gemi ve filo | `Fleet.cs`, `Command.cs`, `Tactics.cs`, `Prize.cs` (ele geçirme), `ShipLoss.cs`, `RaceKit.cs` (ırk gemisi seçimi), `Round7.cs` (`Shipyard`, `TaskGroups`, `Morale`...), `Round26.cs` (`Heat`, `Arena`, `SoftStart`, `SimLod`) |
| Gemi içi ve tayfa | `Interior.cs`, `InteriorFit.cs`, `Doors.cs`, `Crew.cs`, `Round27.cs` (`Logistics`, `DamageControl`), `Round33.cs` (`Roster`, `CrewMember`) |
| Kaptan, subay | `Captain.cs`, `Officers.cs` (`OfficerRole { Pilot, Gunner, Engineer, Commander }`), `Training.cs`, `Legacy.cs` |
| Araştırma | `Research.cs` (`MaxEra = 5`), `TechWeb.cs` (`game/data/techweb.json`) |
| Hikâye ve olay | `MainStory.cs` (`StoryBook`), `Story.cs`, `Events.cs`, `Uniques.cs`, `Lore.cs`, `Signals.cs`, `Rescue.cs`, `Tutorial.cs`, `Tips.cs` |
| Üs, koloni, cumhuriyet | `Round25.cs` (`BaseState`, `ColonyState`, `SiteAlert`, `ModuleDef`), `Defense.cs` |
| Oyun ayarı | `Difficulty.cs` (`DIFF_EASY/NORMAL/HARD`), `Scenarios.cs`, `DemoMode.cs`, `Cheats.cs`, `Achievements.cs`, `Career.cs` |
| Kayıt | `SaveGame.cs` (`SaveGame` kaydı, `SaveSystem.Capture/Restore`), `Backups.cs` |
| Modlar | `Round34.cs` (`Mods`, `ModReport`): `user://mods/<mod>/{hulls,parts,ships}/*.json` + sprite |

---

## 4. Veri: `game/data`

| Dosya / klasör | İçerik | C# karşılığı |
|---|---|---|
| `parts/*.json` | Her parça bir dosya (185 dosya). Zorunlu: `id`, `category`, `width`, `height`, `mass`, `hp`, `price`. İsteğe bağlı `sprite` (başka parçanın çizimini kullan), `shape`, `tags` | `PartDef` |
| `variants.json` | Parça varyantları (`<temel>@<varyant>`: hardened, light...). Dosya `//` yorum satırıyla başlar, düz JSON okuyucuyla açılmaz | `Variants` |
| `hulls/*.json` | Hazır gövde şablonları (15). `layout` satırları: `#` dolu kare, `.` boş, `a`..`p` biçimli kare | `HullDef` |
| `ships/*.json` | Hazır gemiler (81): gövde + parça yerleşimi. Irk gemileri `<ırk>_<sınıf>.json` | `Blueprint` |
| `flight.json`, `combat.json`, `editor.json` | Uçuş, savaş, atölye sabitleri | `FlightSettings`, `CombatSettings`, `BuildSettings` |
| `economy.json` | Mallar (15), istasyon şablonları, alanlar, başlangıç, korsan/tüccar ayarları, 4 senaryo, 12 olay türü | `EconomyDef` |
| `galaxy.json` | Galaksi üretimi: `generatorVersion`, `systemCount` (24), yıldız (5) ve gezegen (6) türleri, taraflar (8), istasyon arketipleri (8), alan türleri (5), türler | `GalaxyDef` |
| `techweb.json` | Doktrin ağı: 7 dal, 49 düğüm | `TechWeb` |
| `story/main.json`, `story/side.json` | Ana hikâye ve yan hikâyeler | `StoryBook` |
| `audio.json` | Ses kimliği → dosya, ses düzeyi, kanal | Godot `AudioDirector.cs` |
| `changelog.json` | Sürüm kanalı + "Neler yeni" | `ChangelogFile` |

Yükleme sırası (`game/scripts/GameData.cs`, `GameData.Load`): parçalar → varyantlar → gövdeler → gemiler → flight/combat/editor/economy/galaxy →
hikâye → doktrin ağı → sürüm notu → oyuncunun kayıtlı şablonları (`user://blueprints`) → modlar (`user://mods`). Dosyalar ad sırasıyla okunur.

---

## 5. Godot katmanı: `game/scripts`

### 5.1 Akış

1. `game/project.godot` açılış sahnesi `res://scenes/Main.tscn` → `Main.cs` (`public partial class Main : Node2D`).
2. `Main._Ready` ayarları yükler (`Settings.LoadAndApply`), sahne düğümlerini bağlar; veri `_data = Session.Data ??= GameData.Load()`
   ile bir kez okunur. Dünya `Session.Sim` içinde yoksa kurulur (yeni oyun / kayıttan).
3. `Main._Process(delta)`: girdi → `_sim.Update(...)` → görünüm düğümleri (`ShipView`, `WorldDecor`, HUD) durumu okur ve çizer.
4. Atölyeye geçiş: `Editor.tscn` (`EditorScreen.cs`). Dünya `Session.Sim` içinde yaşadığı için sahne değişince kaybolmaz (`Session.cs`).

`Main` 24 dosyaya bölünmüş `partial` sınıftır: `Main.cs`, `MainHud.cs`, `MainGfx.cs`, `MainCheats.cs`, `MainFilm.cs`, `MainStoryUi.cs`,
`MainUiDemo.cs`, `MainArsenalDemo.cs`, `MainCellDemo.cs`, `MainInteriorDemo.cs` ve `MainRound<N>.cs` dosyaları.

### 5.2 Dosya grupları

| Grup | Dosyalar |
|---|---|
| Oturum, veri, ayar | `Session.cs`, `GameData.cs`, `Settings.cs` (`user://settings.cfg`; `NewArt`, `PanelLook`, kalite), `Keybinds.cs`, `SaveService.cs` (`user://saves/{auto,manual}.json`, yedekler `user://saves/backups`), `LegacyStore.cs`, `CrashReporter.cs` |
| Gemi çizimi | `ShipView.cs` + `ShipView.*.cs` (Damage, Doors, Fire, GunCuts, Interior, InteriorLife, Materials, RaceForm, RaceMarks, Shapes, Turret), `ShipArt.cs` (dosya bulucu), `HullPieceLayer.cs`, `ShipFx.cs`, `ShipCard.cs` |
| Dünya çizimi | `WorldDecor.cs` + `WorldDecor.*.cs` (StationKind, StationKindOrganic, StationRace, Stations, Wrecks), `WorldDecorLore.cs`, `Background.cs`, `PlanetScene.cs`, `OrbitLight.cs`, `CivicPort.cs` |
| Efekt | `CombatFx.cs`, `EngineFx.cs`, `SmokeFx.cs`, `GpuFx.cs`, `Glow.cs`, `Gfx.cs`, `DamageFlash.cs`, `JumpSequence.cs`, `UiFx.cs` |
| Kamera | `CameraRig.cs` |
| Arayüz | `UiTheme.cs` (renk, yazı tipi, panel stili), `Paper.cs`, `HudBar.cs`, `TradePanel.cs`, `FleetUi.cs`, `CrewPanel.cs`, `CaptainPanel.cs`, `EmpirePanel.cs`, `ResearchPanel.cs`, `CodexScreen.cs`, `GalaxyMap.cs`, `PauseMenu.cs`, `TitleScreen.cs`, `NotificationLog.cs`, `QuestTracker.cs`, `ObjectivePanel.cs`, `EventCard.cs`, `BattleCard.cs`, `BattleOverlay.cs`, `TipCard.cs`, `StoryUi.cs`, `Sparkline.cs`, `PartNames.cs` |
| Portre | `PortraitArt.cs` (kodla çizilen yer tutucu portre), `PortraitView.cs` |
| Atölye | `EditorScreen.cs` (çekirdek), `EditorTools.cs` (fare/klavye), `EditorUi.cs` (palet, araç çubuğu, istatistik), `EditorOverlay.cs`, `EditorSkin.cs` (renkler), `WorkshopTable.cs` |
| Ses | `AudioDirector.cs` (`game/data/audio.json`) |
| Platform | `GodotSteamPlatform.cs` |
| Birim | `Convert.cs`: `Units.PixelsPerUnit = 16` (1 kare = 1 dünya birimi = 16 piksel) |

### 5.3 Çizim katmanları (gemi)

`ShipView` (bkz. `ShipView.cs` başı) bir gemiyi birkaç katmanda çizer: gövde + parçalar (ana `_Draw`, ışıklı, önbellekli), `Rooms`
(oda/kamara/koridor, ışıksız), `RoomLife` (oda canlılığı), `Guns` (geri tepen namlu dilimleri). Sprite'ın normal haritası `CanvasTexture`
ile ışık alır; ışık katmanı (`_emit`) üstüne toplanarak parlar; konturu ve boya dokusunu `game/shaders/ship_outline.gdshader` +
`game/shaders/paint.gdshaderinc` ekler.

---

## 6. Görsel dosyaları nasıl yükleniyor

Bu bölüm kısa özet; ayrıntı ve tam liste `docs/astra/gorsel-sozlesmesi.md`.

- **Parça ve gövde:** `ShipArt.Part(id, ırk)`, `ShipArt.Hull(id, ırk)` (`game/scripts/ShipArt.cs`). Arama sırası: önce ırk klasörü
  `variants/<ırk>/`, yoksa varsayılan. Her biri için: parçada `sprites_hd` → (`Settings.NewArt` açıksa) `sprites_bl` → `sprites`.
  Gövdede `sprites_bl` (NewArt açıksa) → `sprites`. Yüklenen: `<ad>@2x.png` (ana), `<ad>_n@2x.png` (normal), `<ad>_emit@2x.png` (ışık),
  `<ad>_dmg@2x.png` (hasar). Ana dosya yoksa `null` döner ve çizen kod yer tutucu kutu çizer.
- Görsel, oyun içinde **kendi alanına gerilerek** çizilir: alan = parça/gövde dikdörtgeni + her yanda `ShipArt.PadPx = 4` dünya pikseli.
  Bu yüzden en-boy oranı doğru olmalı; çözünürlük kalite belirler.
- **İstasyon, kapı, enkaz:** `ShipArt.World("stations"|"gates"|"wrecks", ad)`. **İkon:** `ShipArt.Icon(ad)` yalnız `@1x` okur.
  **Kaplama dokusu:** `ShipArt.Tile("plate"|"ceramic"|"organic"|"deck")`.
- Gezegenler ve uydular için `pr_terra_*`, `pr_clime_*`, `pr_limb_*` katmanları kullanılır. Asteroitler `RockSurface` üzerinden hücrelerden kurulur.
- **Logo:** `TitleScreen.cs` → `sprites/ui/logo_uzay.png`. **Yazı tipi:** `UiTheme.cs` → `assets/fonts/*.ttf`.
- **Mod sprite:** `user://mods/*/sprites/<id>.png` (`ShipArt.ModSprites`).
- Önbellek: `ShipArt.Clear()` önbelleği boşaltır (oyunda dosya yenileme için).

---

## 7. Kayıt sistemi ve uyum

- Dosya: `user://saves/auto.json`, `user://saves/manual.json` (Windows: `%APPDATA%/Godot/app_userdata/Uzay/saves`), yedekler `user://saves/backups`.
- `src/Uzay.Sim/World/SaveGame.cs`: kayıt **dünyanın tamamını değil, tohumu ve değişen durumu** tutar. Yüklerken dünya aynı tohumla
  yeniden üretilir, sonra kayıttaki değişiklikler uygulanır (`SaveSystem.Restore`).
- Uyum kontrolleri (`Restore` içinde): `SimInfo.SaveFormatVersion` (şu an 2; `src/Uzay.Sim/SimInfo.cs`), `Seed`, `GeneratorVersion`
  (`game/data/galaxy.json` → `generatorVersion`, şu an 1), `WorldRev` (`GalaxyGenerator.CurrentRev`, şu an 2), `SystemCount`.
- **Kural (çok önemli):**
  - Galaksi üretimini değiştiren her şey (sistem yerleşimi, istasyon, gezegen, taraf yerleşimi) eski kayıtları bozar.
  - Küçük, geriye uyumlu dünya düzeltmesi: `GalaxyGenerator.CurrentRev` bir artır ve yeni davranışı `rev >= <yeni sayı>` koşuluna bağla.
    Böylece eski kayıt kendi `WorldRev` değeriyle eski dünyayı kurar.
  - Büyük değişiklik: `galaxy.json` içindeki `generatorVersion` artar; eski kayıtlar bilerek reddedilir. Bunu kullanıcıya sormadan yapma.
  - Kayda yeni alan eklerken `SaveGame` kaydına varsayılan değerli alan ekle (eski dosyada alan yoksa varsayılan kullanılır).
    Alan silme ya da yeniden adlandırma eski kayıtları bozar.
- Oyuncunun gemisi şablonuyla birlikte gömülür (`ShipSave`); veri değişip şablon kurulamazsa temel gemi verilir.
- Görsel dosyalar kayda girmez: görsel değiştirmek kayıt uyumunu etkilemez.

---

## 8. Metin ve dil

- `game/locale/strings.csv`: ilk satır `keys,en,tr`. Her metin bir anahtar (ör. `GAME_TITLE`). Kodda `Tr("ANAHTAR")`.
- Godot bu CSV'yi `game/locale/strings.en.translation` ve `strings.tr.translation` dosyalarına çevirir (içe aktarma sırasında).
  CSV'ye satır ekledikten sonra Godot içe aktarması yapılmazsa yeni metin oyunda anahtar adıyla görünür.
- Test: `tests/Uzay.Sim.Tests/LocaleTests.cs` eksik/boş çeviriyi yakalar.

---

## 9. Gölgelendiriciler: `game/shaders`

| Dosya | İş |
|---|---|
| `ship_outline.gdshader`, `ship_paint.gdshader`, `paint.gdshaderinc` | Gemi konturu ve boya dokusu (`--no-paint` kapatır) |
| `deep_space.gdshader`, `nebula_bg.gdshader` | Arka plan uzayı ve bulutsu |
| `planet_weather.gdshader`, `atmosphere.gdshader`, `star_surface.gdshader`, `moon_surface.gdshader` | Gezegen, atmosfer, yıldız, ay |
| `gate_vortex.gdshader`, `jump_tunnel.gdshader` | Kapı girdabı, atlama tüneli |
| `smoke.gdshader` | Duman (`SmokeFx.cs` tek duman sistemi) |
| `postfx.gdshader` | Ekran sonrası efekt |

Gölgelendiriciler **efekttir** (ışık, kontur, duman). Yeni kural: gölgelendirici bir nesnenin görüntüsünü **üretmez**; Astra'nın
dosyasını ışıklandırır ya da üstüne efekt ekler (bkz. `docs/astra-kurallari.md`).

---

## 10. Araçlar: `tools`

| Araç | Durum | Not |
|---|---|---|
| `tools/astra/astra.py` | KULLAN | `liste` (varlık listesi), `kontrol <klasör> [--kopyala]`, `paket <çıkış>`, `teslim <paket> [--uygula]` (`docs/astra/teslim-bicimi.md`) |
| `tools/astra/hikaye.py` | KULLAN | `docs/hikaye-veri.md` yeniden üretir |
| `tools/github-gonder.sh` | KULLAN | Yerel `main` → GitHub `main` (zorla gönderme yok) |
| `tools/paket-sikistir.py` | KULLAN | Yeni doku eklenince `.import` sıkıştırma ayarı |
| `tools/Uzay.Balance` | KULLAN | Denge ölçümü (`dotnet run --project tools/Uzay.Balance -- --race-table --duels`) |
| `tools/windows-surum.sh`, `tools/demo-surum.sh`, `tools/kurulum/` | KULLAN | Windows paketi ve demo kurulumu |
| `tools/storygen` | KULLAN (metin) | Hikâye verisi üreticisi; görsel değil |
| `tools/artgen/*.py` | DONDURULDU | Betikle sanat üretimi. Çalıştırma: depodaki PNG'lerin üstüne yazar |
| `tools/blender/` | DONDURULDU | Blender ile görsel üretimi |
| `tools/Uzay.ArtTool` | DONDURULDU (çizim) | SVG → PNG. Yalnız eski SVG yer tutucular için |
| `tools/Uzay.ShipGen` | DONDURULDU | Irk gemisi JSON üreticisi. Çalıştırma: 36 hazır gemiyi yeniden yazar |
| `tools/audiogen` | DONDURULDU | Betikle yer tutucu ses |

---

## 11. Derleme, test, çalıştırma

Depo kökünden (gerekenler: .NET 8 SDK; oyunu açmak için Godot 4.7.2 .NET):

```
dotnet build src/Uzay.Sim/Uzay.Sim.csproj          # yalnız çekirdek
dotnet test Uzay.sln                                # tüm testler (Godot gerekmez)
dotnet test Uzay.sln --filter "FullyQualifiedName~SaveTests"   # tek test sınıfı
dotnet build game/Uzay.csproj                       # Godot katmanının C# derlemesi
```

Godot ile (komut satırı, `godot` = Godot 4.7.2 mono çalıştırılabiliri):

```
godot --headless --path game --import                                   # içe aktarma (yeni dosya/CSV sonrası)
godot --path game                                                        # oyunu aç
godot --path game -- --autopilot                                         # kendi kendine oynayan kontrol koşusu
godot --path game res://scenes/Editor.tscn -- --editor-demo              # atölye gösterimi
```

`--` sonrasındaki bayraklar oyunun kendi bayraklarıdır (`OS.GetCmdlineUserArgs`), Godot'a değil. Kendi görüntüsünü almak için
`CLAUDE.md` içindeki `--write-movie` satırına bak. Son tam koşu (v0.72): testlerin hepsi geçti (proje belleğinde 753).

---

## 12. Bir değişiklik için nereye gidilir (hızlı tablo)

| İstek | Dosya |
|---|---|
| Parça değerini değiştir | `game/data/parts/<id>.json` (+ testler: `dotnet test`) |
| Yeni parça | yeni `game/data/parts/<id>.json` + `strings.csv` adı + Astra çizimi (`docs/astra/gorsel-sozlesmesi.md`) |
| Gemi parçası çizimini değiştir | yalnız dosya: `game/assets/sprites_hd/parts/<çizim>@2x.png` (kod yok) |
| Savaş kuralı | `src/Uzay.Sim/Combat/` + test |
| Galaksi üretimi | `src/Uzay.Sim/World/GalaxyGenerator.cs` + `WorldRev` kuralı (bölüm 7) |
| Yeni metin | `game/locale/strings.csv` (en + tr) |
| Arayüz rengi | `game/scripts/UiTheme.cs` (kehribar sabiti yazma: `CLAUDE.md` 15.12 notu) |
| Tuş | `game/scripts/Keybinds.cs` |
| Kayıt alanı | `src/Uzay.Sim/World/SaveGame.cs` (+ `SaveTests`) |
