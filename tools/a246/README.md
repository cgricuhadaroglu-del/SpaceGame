# A246 · Windows derlemesi

Depo kökünde .NET 8 SDK ve Python 3.10 veya üstünü kullan. Girdiler açılmış ve doğrulanmış Windows çalışma zamanı ve Mono.Cecil 0.11.6 kitaplığıdır. Örnekte çıktı klasörü ile aynı adlı ZIP henüz oluşturulmamış olmalıdır.

```sh
dotnet test Uzay.sln
python3 -m unittest discover -s tools/a246/Tests
python3 tools/a246/grid_build.py ../girdi/Windows-x64 ../lib/Mono.Cecil.dll ../cikti/SpaceGame-A246-Win64 --jit
```

Bu dağıtımın girdi dosyası olan `Uzay.dll` için SHA-256 değeri `dc761e8b79f19953deda3e44848930c4eef08334c828201658b1a4aa38d3c4dc`. Araç çalışma zamanını doğrular ve mevcut bağlantıları korur. Simülasyonu ve oyun katmanını yeniden derler. Grid klasörünü baştan kurar, sürüm notunu, ekonomi ve galaksi verisini ve Çekirdek planını PCK kopyasına yazar ve diğer girdilerin sağlama değerlerini kontrol eder. Son adımda Windows x64 arşivi ile klasör içeriğini karşılaştırır. Girdi klasörüne yazmaz.

## A246 kabulü

Paketlenmiş oyunda `--autopilot` ile çalışan senaryolarda aşağıdaki seçenekler kullanılabilir. Ayrı bir kayıt dizini kullan.

- `--services-demo=6 --prices-demo --trade-trial --case-buy` ile satın alma düğmesini ve bakiye farkını doğrula.
- `--pilot-demo --pilot-factory --pilot-ship=cinder --case-press --clean` ile Köz’de iki partiyi ve iki kutuyu bekle.
- `--main-story --map-demo --chart-demo --guide-step=1` ile seçili ana görev adımını göster. 1–73 aralığı geçerlidir. Yalnız harita örneği okunur ve oyuncunun asıl adımı korunur.
- `--supply-demo --aisle=cell --clean --zoom=0` ile yük alışını ve lazerde teslimi izle. Diğer yakın plan seçenekleri `shell` ve `rocket` değerleridir.


Sanat ve oynanış komutlarını [görsel denetim tablosunda](../../docs/astra/a246-gorsel-referanslar.md) bulabilirsin. İzole Linux denemesinde paketle aynı Grid, PCK ve oyun kitaplıklarını kullan. `--gameplay` ile zamanlama oturumu çalışmaz. `--tactics-only` filo denemesindeki zaman dizisini kapatır. İkmal denemesinde `--routes=energy`, `--routes=ordnance`, `--routes=crew` ve `--routes=all` değerleri geçerlidir.

```sh
python3 tools/a246/Tests/acceptance.py "$ENGINE" "$PACK" "$RESULTS" --jobs 3 --gameplay
```

## İsteğe bağlı ayrı ölçüm

Windows paketini açtığın klasörde isteğe bağlı filo denetimini çalıştır.

```powershell
powershell.exe -NoProfile -File .\WinCheck.ps1
```

Dört ayrı 1920 × 1080 oturumunda 10, 25, 50 ve 100 gemi bulunur. Her oturum 36 kare ısınma ve 96 kare ölçüm içerir. Sabit simülasyon adımı zaman ölçümünü değiştirmez. CSV gerçek FPS, 95. yüzdelik kare süresi, kare başına ayrılan yönetilen bellek ve eş zamanlı mermi tepe sayısını gösterir. Belgeler altına benzersiz adla yazılır. Klasör tanımsızsa oyun dizini kullanılır. Eksik veya tekrarlanan ölçüm, yanlış çözünürlük ve çıkış hatası reddedilir. Windows hedefi ortalama 60 FPS. Linux yazılım çiziminin sonucu bu hedefi doğrulamaz.

Karşılaştırılabilir tek kareler için Godot seçeneklerini çift tireden önce, uçuş seçeneklerini sonra ver.

```text
Uzay.exe --fixed-fps 24 --quit-after 72 -- --autopilot --no-hdr --clean --culture-tour --culture=kehribar --hull-close --surface-close --still-at=30,68
```

Godot, çizim bittiğinde seçilen kareleri kullanıcı veri klasörüne PNG olarak yazar. Bir oturumda 1 ile 18.000 arasında en fazla 12 kare seçilebilir. Aynı numaralı karenin üzerine yazılır. Bu özellik otomatik denemeyle sınırlıdır. Performans ölçümünde kapalı tut. Gökyüzünün boşluk elemesini tek başına karşılaştırmak için aynı uçuşa `--full-star-sheets` ekle.

## Arayüzü doğrulama

```sh
dotnet test tests/Uzay.Sim.Tests/Uzay.Sim.Tests.csproj --filter FullyQualifiedName~ConsoleLayoutTests
godot --headless --script "$PWD/tools/a246/Tests/art_check.gd" -- "$PWD/../cikti/SpaceGame-A246-Win64/Grid"
```

Açılmış pakette ana menüden Poyraz’ı aç ve bir motoru döndür. Geçerli ve dolu yerleşimlerin alt çubukta farklı gösterildiğini denetle. Deneme uçuşuna geç, geri dön ve planı karşılaştır. Radarın üzerinde mesafe ölç, komutları genişlet ve dar ekranda sağ alt köşeyi kontrol et.

```text
Uzay.exe -- --autopilot --title-demo --hangar --culture=orun --show-deck
Uzay.exe -- --autopilot --title-demo --studio199 --deck200 --design200=poyraz --show-hull
Uzay.exe -- --autopilot --pilot-demo --pilot-battle --pilot-exterior
```

## Gezegenler ve medeniyetler

Filo hangarında Medeniyetler sekmesini aç. Her kruvazörde dış kabuk ile güverte arasında geçiş yap. İstasyonu göster ve Kruvazörü göster ile seçimin korunduğunu doğrula. Uçuş örnekleri için açılmış Windows klasöründe şu komutları ayrı ayrı kullan.

```sh
Uzay.exe -- --autopilot --orbit-tour --planet-kind=gas --perf-log
Uzay.exe -- --autopilot --orbit-tour --eclipse --orbit-fast --perf-log
Uzay.exe -- --autopilot --title-demo --hangar --culture=orun --show-port
Uzay.exe -- --autopilot --culture-tour --culture=mavi --perf-log
```

Gezegen anahtarları `ocean`, `ice`, `desert`, `rock`, `lava` ve `gas`. `--transit` disk önünden geçen bir uyduyu, `--eclipse` yüzeyde gölgeyi tercih eder. `--orbit-fast` simülasyonu dört kat hızlandırır. Medeniyet anahtarları `mavi`, `kehribar`, `korsan`, `orun`, `kul` ve `orgu`. `--hull-close` gemiye, `--civic-close` istasyona odaklanır. İnceleme uçuşunda başlangıç limanı seçilen mimariyle gösterilir. Olaylar ve yeni trafik kapatılır. Bu ayarlar yalnız otomatik pilotla açılan inceleme oturumları içindir.

`OrbitLightTests` ışık yönü, gölge, örtülme, senkron dönüş ve saat sürekliliğini sınar. `test_survey.py` iki dildeki adları, kruvazörleri, port parçalarını ve galaksideki tüm yüzey türlerini karşılaştırır. `art_check.gd` ile yüzeylerin sağ ve sol kenarlarını ve dört yönü denetle.

## Madencilik denetimi

`dotnet test tests/Uzay.Sim.Tests/Uzay.Sim.Tests.csproj --filter FullyQualifiedName~ExtractionTests` ile kazı ve toplama olaylarını denetle. Normal oyunda Madenler üzerinden bir kuşak işaretle, uçuşta menzile gir ve F tuşunu basılı tut.

Aşağıdaki denemeler otomatik pilot içindir. Yakın çekim bir madencilik gemisiyle başlar. Kırılma denemesi kısmen kazılmış bir kaya kullanır. Lazer, kalan rezerv ve toplama hesabı simülasyonda çalışır.

| Komut | Beklenen |
|---|---|
| `Uzay.exe -- --autopilot --map-demo --chart-demo --chart-belt --nav-selftest` | Yatak hedeflenir ve harita kapanır. |
| `Uzay.exe -- --autopilot --mine-tour --mine-close --ore-kind=copper_ore --clean` | Bakır damarları kazıyla birlikte kısalır. |
| `Uzay.exe -- --autopilot --mine-tour --mine-close --mine-break --ore-kind=crystal --clean` | Son kristal hücresinde lazer kesilir ve toz dağılır. |
| `Uzay.exe -- --autopilot --mine-tour --mine-collect --ore-kind=iron_ore --perf-log` | Zengin parça kopar ve yaklaşınca yük artar. |

## Gökyüzü denetimi

`dotnet test tests/Uzay.Sim.Tests/Uzay.Sim.Tests.csproj --filter FullyQualifiedName~SkyMotionTests` komutu katman sırasını, negatif koordinatları, yakınlaştırmayı ve sistemler arasında geçişi sınar.

Normal uçuşta Tab ile haritayı aç. Sistem haritasında işaretçinin altındaki bölgeyi büyüt, sürükle ve çift tıkla. İyon ve toz alanları yalnız gerçekten bulundukları sistemlerde görünür. Sis ve radyasyon alanları ayrı etkilere sahiptir.

| Komut | Denetim |
|---|---|
| `Uzay.exe -- --autopilot --autolog` | İstasyondan ayrılan geminin arkasındaki yıldızları ve gaz katmanlarını karşılaştır. |
| `Uzay.exe -- --autopilot --sky-tour --clean` | Başlangıç yıldızını ve en yakın gezegeni izle. |
| `Uzay.exe -- --autopilot --sky-tour --sky-blue --clean` | Mavi yıldızda leke ve plazma halkalarını izle. |
| `Uzay.exe -- --autopilot --sky-tour --sky-red --sky-reverse --clean` | Kırmızı yıldızdan uzaklaşırken isim ve radyasyon sınırını denetle. |
| `Uzay.exe -- --autopilot --sky-tour --sky-nebula --clean` | Toz bulutsusuna yaklaş. |
| `Uzay.exe -- --autopilot --sky-tour --sky-nebula --sky-ion --chart-demo` | Tab ile iyon bulutsusunu ve sisin kesişimini incele. |

Kayıt seçenekleri otomatik test dünyasında uygun bir sistem seçer. Kamera gerçek koordinatları takip eder. `--sky-reverse` yalnız kameranın yolunu tersine çevirir. Normal uçuşa sistem geçişi veya otomatik kamera eklenmez.

## İstasyon denetimi

`dotnet test tests/Uzay.Sim.Tests/Uzay.Sim.Tests.csproj --filter "FullyQualifiedName~PortLayoutTests|FullyQualifiedName~PortCycleTests|FullyQualifiedName~DroneCycleTests|FullyQualifiedName~HoistCycleTests"` komutuyla kilit çiftlerini, yükün bağlı olduğu parçayı, dron hareketlerini ve hız bağımsızlığını denetle.

`Uzay.exe -- --autopilot --clean --station-level=1 --port-tour --perf-log` ile Sınır Karakolu’nu izle. Bu deneme uçuşunda oyuncu gemisi yaklaşma yolunun dışında bekler. Kamera gerçek kilit çiftini ve gemiyle aynı servis saatini takip eder. Ticari envantere yük eklenmez.

| Ek seçenek | Kontrol |
|---|---|
| `--station-kind=factory --freighter --berth-close` | Konteyner önce gemide, sonra vinçte ve son olarak iskelede. |
| `--station-kind=trade --service-watch --port-half` | Motor bağlantısındaki kaynak ucu ve dronun geri dönüşü. |
| `--station-kind=mining --tug --berth-close` | Römorkörü ikinci yaklaşmasında, 15–22. saniyelerde izle. |
| `--station-kind=forge --plant-tour` | Isı ve pres hareketi. Tür için frontier, trade, mining, refinery, farm, factory ve alien da geçerli. |
| `--port-wide` | Üç ziyaretçi ve açık yaklaşma şeritleri. |
| `--port-survey` | Genel plandan seçilen kilit çiftine geçiş. |

Yüksek efekt kalitesinde üç, orta kalitede iki, düşük kalitede bir ziyaretçi görünür. Tür ve seviye denemesini gerçek sistemdeki istasyon türleriyle karşılaştır. Normal oynanış için tüm deneme seçeneklerini kaldır.

## Güverte denetimi

`dotnet test tests/Uzay.Sim.Tests/Uzay.Sim.Tests.csproj -m:1 --filter FullyQualifiedName~DeckLifeTests` ile 17 örneği çalıştır. Hareketler normal mürettebat emirleri ile çalışır. Yalnızca test uçuşları talep, hasar ve kamera için önceden belirlenmiş girdiler kullanır.

Aşağıdaki seçeneklerden birini `Uzay.exe -- --autopilot --pilot-demo --clean --perf-log` komutuna ekle. Bu altı uçuş Poyraz ile yarım hızda başlar. Süreler kayıt süresidir. `[Deck]` satırlarını takip et.

| Seçenek | Oyun içinde denetlenecek davranış |
|---|---|
| `--pilot-watch` | Kamarada bilek ekranı, köprüde durum ışıkları, 5. ve 8. saniyede topçuların çıkışı |
| `--pilot-shift` | Kamaradan kapılara ve lazer konsoluna gidiş, görevin ardından dönüş |
| `--pilot-cells` | Reaktör kızağı, eldeki yeşil hücre, lazer teslimatı ve yeniden dolan tampon |
| `--pilot-shells` | Mühimmat rafı, kapı geçişi, namlu arkasındaki mandallar ve teslimat sayısı |
| `--pilot-service` | Kargo bölmesinde tek teknisyen, açık servis kapağı ve kapanan tepsi |
| `--pilot-repair` | Reaktör ve kalkanın ortak onarımı, aynı parçadaki iki aletin konumu ve onarım sonu |

## Savaş efektleri ve makine hareketleri

`BattleTimelineTests` sekiz denetim içerir. Bir plakayı tahrip et, onar, yeniden hasar ver ve eski sıcak izin görünmediğini doğrula. Aynı karede çok sayıda olay oluştuğunda büyük patlamaların korunmasını, sahne geçişinde izlerin temizlenmesini ve duraklatmanın olayları tekrarlamamasını denetle.

`dotnet test tests/Uzay.Sim.Tests/Uzay.Sim.Tests.csproj -m:1` ile simülasyonu ve `MachineDriveTests` grubunu çalıştır. Bu grup duraklatmayı, güç kaybını, yükle birlikte hızlanmayı, yeniden yüklemeyi ve 15, 24, 60, 144 kare/sn ölçümlerini karşılaştırır.

Aşağıdaki seçenekleri `Uzay.exe -- --autopilot --pilot-demo --clean --perf-log` komutunun sonuna ekle. Test uçuşları ayrı bir dünyada başlar. Görüntü değişiklikleri kayıt biçimine veya savaş dengesine dokunmaz.

| Seçenek | Kontrol |
|---|---|
| `--pilot-shield` | Kalkan üç ayrı darbe alır. Sıfır yükte kırılmayı ve enerji geri geldiğinde yeniden oluşumu izle. |
| `--pilot-tour --pilot-exterior --pilot-salvo --pilot-melt` | Yakın çekimde üstte enerji, altta kinetik hasar uygula. Yalnızca enerji isabeti sıcak iz bırakır. |
| `--pilot-fire` | Üç bölmede kontrollü yangın başlat. `[FireDrill]` ile aktif, söndürülen ve söndürme yapılan adımları karşılaştır. |
| `--pilot-doom` | Mühimmat, reaktör, gövde ayrılması ve son patlamayı izle. `[Shards]` ile kalan hücrelerden oluşturulan geçici parçaları denetle. |
| `--pilot-machines --pilot-exterior` | Sabit Poyraz’da egzoz çıkmadan fan, panjur ve piston çalışır. Boşluk ile duraklatıldığında `[Machine]` satırındaki zaman ve mil konumu sabit kalır. Dış görünüm parametresini kaldırarak reaktör kontaklarını incele. |
| `--pilot-run --pilot-exterior` | İtki artarken ve kesilirken motoru izle. Yük azalınca reaktör kademeli yavaşlar. |
| `--pilot-range --pilot-exterior` | Yarım hızda sabit menzil. Atış saati, geri tepme, kovan ve lazer dolumu için `[Range]` kayıtlarını kullan. |
| `--pilot-tour` | Güvertede yürüyüş, mühimmat ve enerji taşıma, topçu konsolu. Teslimatlar `allServed=True` ile tamamlanır. |
| `--pilot-factory --pilot-ship=cinder` | Depodan rafineriye ve imalata dört gerçek emir gönderir. Son `[Factory]` satırında iki alaşım, iki elektronik ve sıfır bekleyen emir beklenir. `--pilot-exterior` ekleyerek üstteki gezer köprüyü izle. |
| `--pilot-break --pilot-exterior` | Kontrollü bağlantı kesme testi. Yarım hızda 2., 6. ve 10. saniyelerde `[Break]` sırasıyla 4, 4 ve 27 hücrenin ayrıldığını bildirir. Parçaların bağlantı, dönüş ve sürüklenmesini simülasyon hesaplar. |

Her hareketli parça ayrı bir hücre planıdır. `grid_build.py` sürgüyü top yuvasına, tayfa ve üretim parçalarını kendi bağlantı ölçülerine göre doğrular. Çizimleri döndürürken en ve boy aynı oranda ölçeklenir.

## Zırh ve salvo testi

`ArmorState` mevcut hücre ve parça canlarını okur. Yüzde 96 ve üzeri sağlam, yüzde 70 üstü hafif, yüzde 35 üstü orta, kalan pozitif can ağır iz kullanır. Sıfır cana inen gövde hücresi çizilmez. Parçası bozulan sağlam bir karede taşıyıcı yapı kalabilir. Birden fazla kare kaplayan donanımın izi en zayıf bağlı kareye oturur. Aynı kademedeki değişiklikler çizim önbelleğini geçersiz kılmaz.

`pr_lock` iki plaka arasındaki kilittir. `pr_scuff` ile `pr_abrade` aşınma, `pr_scar` ile `pr_rift` üçer hasar kademesi, `pr_torn` kopan hücreye bakan kırık kenardır. Biçimli plakalardaki izleri hücrenin dolu kısmına sığdır. Aşınma ve yarık çeşidi yerel ızgara konumuna göre seçilir. Savaş ışığının rengi ve süresi silah ve olay türünden gelir.

```powershell
.\Uzay.exe -- --autopilot --pilot-demo --pilot-salvo --pilot-exterior --clean --perf-log
```

Yalnızca test uçuşunda yarı hızla, 24 saniye boyunca çalıştır. İkinci saniyede kalkanı, 4, 8 ve 12. saniyelerdeki hasarı, 16. saniyede kopan hücreyi, 21. saniyede tersane onarımının test amaçlı çağrıldığını kontrol et. Kayıtta `lost=1` ardından `restored=True` ve `stamp=0 missing=0` görünür. Yakın çekim için `--pilot-tour` ekle. `--pilot-run` ve `--pilot-battle` ayrı senaryolardır. Bu test kariyer kaydı kullanmaz.

## Yüzeylerin ışığa tepkisi

`grid/surfaces.json` her malzeme için sırasıyla bağıl yükseklik, pürüzlülük ve metalik yansıma katsayılarını tutar. Değerler sıfırdan büyük ve en fazla birdir. Gövde planındaki her hücre, altındaki parçanın özelliklerini alır. Açık uzayın yüksekliği sıfırdır. `HullLighting.cs` bu tabloyu plan değiştiğinde veya hasar bir parçayı ya da hücreyi devreden çıkardığında yeniler. Katmanların saydamlığı ve görüntünün dış sınırı kaynak çizimlerden gelir.

`grid/hull_light.gdshader` gelen rengi değiştirir. Yüksek modülün arkasındaki dar temas gölgesi ile yıldız yönünde örneklenen gölge ayrı hesaplanır. Oyun kamerası hareket ederken hücre koordinatlarını geminin güncel dönüşümüyle eşleştir. Hangar önizlemelerinde ışık sol üstte sabittir. Filodaki bütün gemiler aynı aydınlatma hesabını kullanır. Kalabalık sahnelerde oyuncu ve hedef dışındaki küçük gemilerde ek gölge örnekleri ve yerel yansımalar azaltılır.

Gemi başına aynı anda en fazla altı savaş ışığı ve on donanım ışığı kullanılır. Savaş ışıkları isabeti, kalkanı, namluyu, parça kaybını ve yangını izler. İlk üçü reaktörlere, en fazla ikisi kalkanlara, kalanlar motorlara ayrılır. Ayrılmış hücrede ışık kalmamalıdır. İsabet ve namlu ışığında kısa süreli parlama, oyuncunun düşük parlama tercihine uymalıdır. `pr_sill` yalnızca görsel alt kenardır. Üçgen ve yuvarlak uçlarda kendi saydam katmanları kullanılır.

Grafik ekranı açıkken gerçek çizim testi için şu komutu çalıştır.

```sh
godot --rendering-method gl_compatibility --script "$PWD/tools/a246/Tests/lighting_check.gd" -- "$PWD/../cikti/SpaceGame-A246-Win64/Grid"
```

Windows'ta `Uzay.exe -- --autopilot --pilot-demo --pilot-run --pilot-exterior --perf-log --clean` ile motor ve ışık kontrolünü başlat. Bu test normal itki ve yön komutlarını simülasyona verir. 17 saniye içinde gemi bir dönüş tamamlar. Motor yansımasını itki varken ve kesildiğinde kontrol et. Farklı bir gövde için `--pilot-ship=crescent` ekle.

## Harita ve korsan arşivi

Arşiv, oyun kataloğundaki on bir planı `ShipBuilder` ile doğrular. Korsan gövde, köprü, motor, silah ve reaktör yuvaları çatışmada da aynı ölçüleri kullanır. Taretlerin yönü, mürettebat ve hasar simülasyon verilerinden gelir. İstasyonun kök `use` satırları yapı ızgarasını tanımlar. Dekoratif alt gruplar iskele koordinatlarını değiştirmemeli.

Galaksi ekranında `LinkMap` yalnızca çizim çağrılarını değiştirir. Sistem haritasında seyir hedefini gerçek konumdan hesapla. Bir işaret kalabalıktan uzaklaştırıldığında çizginin başladığı konum değişmemeli. Erişim durumunu `GateClosure` üzerinden oku.

## Filo hangarı

Ana menüdeki hangar 12 planı doğrudan `fleet.json` dosyasından yükler. Atölye ile uçuş aynı ekipman, zırh ve boya katmanlarını paylaşır. Ortak katmanlar arasında maden lazeri, savunma topu, üretim odaları ve köşe zırhları var. `DeckPlan.Finish` plan adından bağımsız olarak kayıt ve paylaşım sırasında korunur. İşaretlenmemiş eski kayıtlara otomatik kaplama atanmaz.

`FleetFinishTests` ile Python denetimleri planları önceki yerleşimlerle karşılaştırır. Ayrıca oda erişimini, ikmali, kaydetme ve yeniden yüklemeyi sınar. `PoyrazTests` pilot geminin dört silahını da denetler.

Uçuşta yakın görünümde **F11** tuşunu basılı tutarak dış kaplamayı göster. Tuş bırakıldığında olağan yakınlık kuralı devreye girer. Atölyede bunun için **Dış kaplama** düğmesini kullan.

## Görseller

**Çember, halka ve yuvarlatılmış yüzeyler serbesttir.** Bunları farklı boylarda kareler ve kareyi köşegeninden ikiye bölen dik ikizkenar üçgenlerle kur. Geçit, kalkan, yörünge, gezegen ve reaktörlerde bu görünümü koru. Hazır resim, doğrudan çember veya elips çizimi ve serbest eğri kullanma.

- Yalnız kare ve aynı karenin köşegenden kesilmiş yarısı olan dik ikizkenar üçgen kullanılabilir. Hazır çizim veya eski atlas kullanma. Geometri denetimi, görseli oluşturan bütün katmanları kapsar.
- `grid` ve `grid/interior` altındaki kaynakları elle düzenle. `.tiles` dosyalarında başlık kimlik ve piksel boyutunu belirtir. Nokta boş hücre, diğer her karakter `hardware.xml` içindeki bir modüldür. `5 6 7 8` zırhın, `k l n q` boyanın sol üst, sağ üst, sağ alt ve sol alt köşeli yarım karelerini gösterir.
- `plans.json` on iki geminin hücrelerini tanımlar. `livery.json` zemin boyasını, `markings.json` ikinci katmanın desenlerini içerir. Kayıt sırası sütun, satır, desen adı, saat yönünde çeyrek dönüş sayısı ve palet sırasıdır. Derleyici boş hücreleri ve aynı konuma yazılan ikinci deseni reddeder.
- `inlays.xml` ortak ekipman parçalarını barındırır. `details.xml` bu parçaları oda, gövde veya simgenin yerel koordinatlarına yerleştirir. `fittings.xml` aile bağlantılarını, `badges.xml` varyant işaretlerini tanımlar.
- SVG içinde düz renkli bir satır yazılabilir. `tilebook.py` bunu karelere ayırır. Bir yarım kareyi `<polygon points="0,0 8,0 0,8"/>` biçiminde tanımla. Üç farklı köşe 0,25 birimlik yerel ızgaraya oturmalı. Öteleme, eş oranlı ölçek, yansıma ve 90° katlarıyla dönüş desteklenir. Eğriler, harici resimler, diğer çokgenler ve esnetme derlemeyi durdurur.
- 16×16 istasyon ve 32×32 kapı planları simülasyona da gömülür. Plan değişirse simülasyon ve paketi birlikte derle. `airlock_frame`, `airlock_panels` ve `airlock_lamps` katmanlarını atölye, tayfa ekranı ve uçuş ortak kullanır.
- Paketleme eski görsel atlaslarını PCK kopyasından çıkarır. Ses ve yazı tipi kayıtları korunur. Uygulama imzaları ve simge sıra numaraları sabittir.

Hareket sırasında da en ve boy aynı oranda değişir. Motor alevi, mermi, darbe ve hasar katmanlarını tek eksende uzatma. Lazer için uçlar arasına tam sayıda modül yerleştir. `GridRuns` rota, duvar, seçim ve durum göstergelerini karelere ayırır. Her kare aynı köşegeni paylaşan iki eş üçgenden oluşur.

## Oyun içi kontrol

Serbest atölyede Kapılar sekmesini aç. Ortak duvarda kapı ekle, kaldır ve geri al. Yolu dene ile iki nokta seç. F5 ile uçuşa geçip B ile döndüğünde kapının kaldığını doğrula. Kariyer kaydını yükledikten sonra gemi konumu ile krediyi karşılaştır.

Paketleme sonrası Godot 4.7.2 ile depo kökünden şu denetimi çalıştır. Betik, Grid çizimlerini yükler, dört yönde döndürür ve 573 katmanın birbirinden farklı olduğunu doğrular.

```sh
godot --headless --script "$PWD/tools/a246/Tests/art_check.gd" -- "$PWD/../cikti/SpaceGame-A246-Win64/Grid"
```

Windows paketinde aşağıdaki senaryoları ayrı ayrı başlatabilirsin. Bunlar yalnızca görsel kontrol ve test içindir.

| Komut | Kontrol |
|---|---|
| `Uzay.exe -- --autopilot --title-demo --hangar --inspect=korsan_cruiser` | Arşivde kruvazörü aç. İç görünüm için `--show-deck` ekle. |
| `Uzay.exe -- --autopilot --title-demo --hangar --facility=trade` | Ticaret merkezinin hücrelerini ve dört iskelesini incele. |
| `Uzay.exe -- --autopilot --station-level=1 --clean --port-tour` | İstasyon çevresinde kuryeyi izle. Yük gemisi için `--freighter`, römorkör için `--tug` ekle. |
| `Uzay.exe -- --autopilot --map-demo --gate-demo --chart-demo --chart-locked` | Kapalı geçidin kilidini, bilgi panelini ve kırmızı rotayı karşılaştır. |
| `Uzay.exe -- --autopilot --pilot-demo --pilot-battle --pilot-opponent=korsan_corvette --pilot-exterior --clean` | Poyraz ve korsan korvetinin gerçek silahlarını ve hasarını izle. |
| `Uzay.exe -- --autopilot --title-demo --hangar` | 12 geminin dış kaplamasını gösterir. Güverte için `--show-deck` ekle. |
| `Uzay.exe -- --autopilot --pilot-demo --pilot-ship=fork --pilot-tour --clean` | Torna’nın güvertesini kamera ile tara. Diğer planlar için `plans.json` içindeki plan kodunu kullan. |
| `Uzay.exe -- --autopilot --pilot-demo --pilot-tour --clean` | Kamera güverteyi tarar. Deneme sahnesinde dört silahın stoğu azaltılır ve ikmal için gerçek tayfa yürür. Dördüne de yük geldiğinde günlükte `allServed=True` görünür. |
| `Uzay.exe -- --autopilot --pilot-demo --pilot-exterior --clean` | Yakın çekimde dış kaplamayı ve modül yönlerini incele. |
| `Uzay.exe -- --autopilot --pilot-demo --pilot-battle --clean` | İki korsana karşı normal hasar ve ikmal kurallarıyla otomatik uçuşu izle. Bu testte stoklara müdahale edilmez. |
| `Uzay.exe -- --autopilot --supply-demo --clean --zoom=0` | Üç koridorda mermi, enerji hücresi ve füze taşıyan tayfayı izle. Test silah stoklarını azaltarak talep oluşturur. Normal ikmal sistemi her teslimatı kaydeder. |
| `Uzay.exe -- --autopilot --map-demo --gate-demo --chart-demo` | Sistem haritasındaki kırmızı geçit ile sağdaki listede bulunan simgeyi karşılaştır. |
| `Uzay.exe -- --autopilot --jump-demo --zoom=2` | Şarj, atlama ve yeni sisteme varışı kontrol et. |
| `Uzay.exe -- --autopilot --station-level=1 --zoom2=1 --clean` | Yaklaşma ve yanaşma sırasında araçların motor izlerini izle. |
| `Uzay.exe -- --autopilot --hulk-demo --wreck-demo --station-level=1 --zoom2=1 --clean` | Büyük ve küçük enkaz parçalarını, kırık yüzeylerdeki ısıyı ve soğumayı incele. |

[Görsel kararların kaynakları ve oyun içinde kontrol listesi](../../docs/astra/a246-gorsel-referanslar.md)

## A246 çatışma ve görüntü sınaması

Windows paketinin klasöründe PowerShell ile aşağıdaki denemeyi çalıştır. 1920 × 1080 pencereyi gösterebilen bir ekran kullan. Çıktılar benzersiz bir geçici klasöre yazılır. Dört deneme de iki karşıt grubu aynı düzende başlatır.

```powershell
$dir = Join-Path $env:TEMP ("Uzay-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $dir | Out-Null
foreach ($n in 10,25,50,100) {
    $log = Join-Path $dir "filo-$n.log"
    $options = "--log-file `"$log`" --rendering-method gl_compatibility --resolution 1920x1080 --windowed --disable-vsync --fixed-fps 60 --quit-after 139 -- --capture-frames=138 --no-hdr --win=1920x1080 --autopilot --fleet-trial=$n --perf-log"
    $run = Start-Process -FilePath .\Uzay.exe -ArgumentList $options -Wait -PassThru
    if ($run.ExitCode -ne 0) { throw $log }
}
Write-Output $dir
```

Aynı PowerShell oturumunda kaynak depo köküne geçip `python tools/a246/Tests/fleet_report.py "$dir\filo"` çalıştır. 36 kare ısınmadan sonraki 96 gerçek kare aralığı için hız, en yavaş yüzde beşin sınırı, yönetilen bellek tahsisi ve son bellek ölçümü raporlanır. `--fixed-fps 60` yalnız simülasyonun zaman adımını belirler. Araç, gerçek hızı monoton saatten hesaplar. Sonuçları farklı donanımlarda ayrı değerlendir.

- Hareketli kamerada kontrol için oyun seçeneklerine `--fleet-pass` ekle. Bu kaydı sabit kamera ölçümünden ayrı tut.
- Önbellekleri ayırarak karşılaştırmak için `--no-hull-cache` veya `--no-sky-cache` ekle.
- Kruvazör yakın planı için `Uzay.exe -- --autopilot --culture-tour --culture=kehribar --hull-close --surface-close --clean` çalıştır. Diğer gövdeler için mavi, korsan, orun, kul ve orgu değerlerini dene.
- Motorları yakından izlemek için `Uzay.exe -- --autopilot --pilot-demo --pilot-tour --pilot-exterior --clean` kullan.

## Deneme sahneleri

Aşağıdaki seçenekleri Windows paketindeki `Uzay.exe -- --autopilot --perf-log` komutuna ekle. Sahne başlatma ve kontrollü hasar komutları yalnız deneme oturumları içindir.

| Seçenek | Beklenen sonuç |
| --- | --- |
| `--supply-demo --aisle=rocket --clean --zoom=0` | Füze taşıyıcısını izle. Diğer seçimler shell, cell ve deck. |
| `--pilot-demo --pilot-range --pilot-exterior --armory=mixed --battery=bow --clean` | Raylı top ve füze. Port ile üst batarya, standard ile lazer ve top. |
| `--pilot-demo --pilot-salvo --pilot-tour --pilot-melt --pilot-exterior` | Bölgesel hasar ve tam onarım |
| `--pilot-demo --pilot-doom --clean` | Kopma, patlama ve ayrı ayrı dönen parçalar |
| `--title-demo --studio199 --deck200 --design200=poyraz --show-deck --feed-map` | Yavaş ve ortak ikmal yolları |
| `--fleet-trial=100 --fleet-pass --maneuvers --clean` | İki kanat, merkez ve toplanma görevleri |
| `--warband-demo` | Dört refakatçiyle oyuncu komutları |
| `--services-demo=6 --prices-demo --trade-trial` | Uzak fiyat kaydı, miktar seçimi ve rota |
| `--services-demo=7 --prices-demo --wanted` | İtibar önizlemesi, yerel ceza ve engelli ticaret |

## Paketlenmiş oyun için kabul denetimi

Linux üzerinde Godot 4.7.2 .NET çalıştırıcısının yanında paketteki Grid klasörü bulunmalı. Çalışma dizininde paketteki Uzay.pck ile aynı dosyayı kullan. Godot’un .NET yükleme klasöründe Uzay, Uzay.Sim ve SpaceNext kitaplıkları dağıtımdaki dosyalarla eşleşmeli. GodotSharp ve çalışma zamanı yapılandırması Linux çalıştırıcısına uygun olmalı.

    python3 tools/a246/Tests/acceptance.py "$GODOT" /tam/yol/Uzay.pck /tmp/uzay-kabul --jobs 2

Betik her senaryoya ayrı geçici XDG dizinleri verir. Günlükleri üçüncü parametredeki klasöre kaydeder. Motor hatası, kaynak sızıntısı, eksik durum veya tutarsız kayıt halinde çıkış kodu sıfırdan farklıdır. Tekrar için örneğin `--case jump --case rejected` ekle. Kapı dışında başlayan deneme eski yanlış olumlu sonucu sınar. Gemiye geçiş yetkisi vermez.

Otomatik çekimde `--quit-after` değerini hedef kare sayısından bir fazla ver. Oyun seçeneklerine `--autopilot --capture-frames=N` ekle. İlk N kare görüntü ve sesi içerir. Son ek geçişte ses çalarlar bırakılır. Atölyeye dönen deneme, uçuş sahnesini ve ona ait ses yöneticisini kapatır. Bu senaryonun tamamlanma işareti düzenleyiciye geri dönmesidir.

## Alıcı ve filo denemeleri

Oyunda `--autopilot` seçeneğiyle `--echo-trial --echo-scan` ilk dinlemeyi, `--echo-trial` dört kanalı, `--echo-trial --echo-home` ise teslim seçimini açar. Bu seçenekler yalnızca deneme profiline yöneliktir. Normal oyunda dosyaya önceki dört kararla ulaşılır. İlk ve üçüncü kanalın arşive verildiği örnekte yalnız ilkini ayarla. Kilitleme üçüncü kanalı işaret etmeli. İkisini de ayarladıktan sonra kilitle ve hedefi denetle.

Filo denemesinde `--maneuvers` ekranı iki taraf için kanat, merkez, toplanma, kuşatma ve baskı sayılarını canlı gösterir. Standart hız karşılaştırmasında bunu kapat. Ayrı simülasyon iş yüklerini Release derlemesinde `UZAY_BENCH=1` ortam değişkeniyle `dotnet test tests/Uzay.Sim.Tests -c Release --filter FullyQualifiedName~MeasureDeckAndSalvo --logger "console;verbosity=detailed"` üzerinden çalıştır. Bu süreler yalnız seçilen işlemleri kapsar.

## Kayıt kapanışında isabet

Kafa kafaya çarpışmanın son sesleri için iki denetim var. Ekransız menzil senaryosunda `[Field]` kalkan isabetini doğrular. Görüntüye bağlı `[Battle]` satırları için ayrıca gerçek bir film kaydet. Godot 4.7.2 .NET çalıştırıcısına `--write-movie filo.avi --fixed-fps 24 --quit-after 228 -- --autopilot --capture-frames=227 --perf-log --warband-demo --no-hdr --win=1280x720` ver. Ctrl ve Shift basılıyken yaklaşık 29, 62, 87, 117 ve 142. karelerde sırasıyla U, I, U, I ve P gönder. Standart çıktıyı ve hataları tek günlükte birleştir. Kabul komutuna `--wing-movie filo.log` ekle. Denetim dört refakatçinin çağrılmasını, kapanış işaretinden sonraki isabeti ve açık kaynak kalmamasını gerektirir. İlgili isabet oluşmamışsa kayıt kanıt sayılmaz.
