# Irka özel gövde ve gemiler (v0.57, 15.12)

Kullanıcı notu (v0.56 sonrası): "farklı ırklar zayıf kaldı: yeni gemiler ırka göre yalnız renk ve kaplama değiştiriyor, ırka özel gövde
biçimi ya da gemi yok" ve "Kül ve Sayıcılar istasyonu oyunda hiçbir sistemde çıkmıyor".

## Gemiler

6 ırk × 6 sınıf = 36 hazır gemi: `game/data/ships/<ırk>_<sınıf>.json`. Irk: `kehribar, mavi, korsan, orun, kul, orgu` (Sayıcılar).
Sınıf: `hauler` (M), `corvette` (M), `frigate` (L), `cruiser` (XL), `battleship` (XXL ~300 kare), `dreadnought` (XXL ~460 kare).
Şablonda `race`, `role` ve `look` (= ırk) alanları dolu: gemi kimin elinde olursa olsun kendi ırkının kaplamasıyla çizilir.

| Irk | Siluet kuralı | Köşe biçimi | Donanım |
|---|---|---|---|
| Kehribar | motor bloğu, bel çentiği, yan çıkıntılar, kama burun | gövdede pah, burunda dik üçgen | top, füze, kuşatma topu, ağır zırh (tam kaplama) |
| Mavi | damla gövde, kıçta ince kanatçık | yalnız yuvarlak | ışın, çok taret, çok kalkan, ince zırh |
| Korsan | asimetrik: üstte öne taşan silah kolu, altta geride motor kolu, ısırıklar | karışık, bazı köşeler çıplak | roket, füze, torpido, art yakıcı, yamalı zırh |
| Orun | buruna açılan hilal, iki boynuz | yalnız yuvarlak | çan mızrağı, boşluk mızrağı, rezonans motoru |
| Kül | ok ucu, kırlangıç kuyruk, büyük gemide boyuna yarık | dik üçgen + üçgen uç | toz saçan, faz motoru, az zırh az kalkan; gövdede kor çatlağı çizimi |
| Sayıcılar | köprülerle bağlı küp kümesi | yok (düz kare) | ray darbesi, ray tareti, sessiz motor; tayfasız (köprü düğümleri) |

Kül'ün kor çatlağı kodla çizilir: `game/scripts/ShipView.RaceMarks.cs` (`DrawEmberCracks`, yalnız `race == "kul"` gemilerde).
Irk gövdeli Kül ve korsan gemisinde eski süzülen bıçak / eklenti kanat (`ShipView.RaceForm.cs`) çizilmez; Orun dokunaçları ve Sayıcı küpleri kalır.

## Üretici

`tools/Uzay.ShipGen` (depoda, bu kez scratch değil). Depo kökünde:

```
dotnet run --project tools/Uzay.ShipGen            # 36 dosyayı yeniden yazar
dotnet run --project tools/Uzay.ShipGen -- --dry --show kul   # yazmadan, siluetleri basarak
dotnet run --project tools/Uzay.ShipGen -- --ref   # var olan hazır gemilerin aynı sayıları (karşılaştırma)
```

- `Silhouette.cs`: ırk başına siluet işlevi (u = kıç→burun, v = üst→alt), hedef kare sayısına en yakın boy, köşeleri biçimlendirme.
- `Kits.cs`: ırk × sınıf donanım tablosu.
- `Fitter.cs`: motor (kıç), köprü, reaktör, yaşam odaları / köprü düğümleri, sabit silah (burun), kalkan, taret (kenar), ekler → güç dengesi →
  `InteriorFit.Furnish` → zırh → kütle ve ikmal düzeltmesi → ısı (radyatör).
- `Program.cs`: `InteriorTests` ile aynı ölçütlerle denetler; biri tutmazsa dosya yazılmaz ve çıkış kodu 1.

Belirleyici: aynı kod aynı dosyaları verir. Siluet ya da tablo değişince yeniden çalıştır ve testleri koş.

## Oyunda nerede çıkar

`Simulation.RaceShips` ayrı listedir (ortak tersane listesi `ShipyardDesigns` değişmedi). Seçim `World/RaceKit.cs`:

- `RaceKit.For(sim, tasarım, üslup)`: devriye, akın karşılama filosu, büyük savaş savunması, çatışma muhafızı. Orun, Kül, Sayıcılar HEP kendi
  gemisine döner; Kehribar ve Mavi'de karo gövdeli v0.56 gemileri hep, resimli gövdeli ortak tasarımların kimliğe göre sabit yarısı döner
  (ırka boyanmış Blender gövdeleri de görünmeye devam eder).
- Korsan: akın lideri kruvazörü, kamp lideri, büyük savaş armadasının ağırları ve hafiflerinin yarısı korsan ırk gemisi; korsan
  bölgesinde (tehlike 2+) her beşinci sıradan korsan çıkışı `korsan_corvette`.
- Yük gemisi trafiği: kadim ırk sisteminde hep, cumhuriyette iki gemiden biri ırkın `hauler` gemisi.
- Tersane: `RaceKit.Yard`: yanaşılan sistemin sahibinin ırk gemileri (nadir bölgede Orun). Benzersiz parçalı gemi (bütün Sayıcı gemileri)
  satılmaz. Korsan gemisi satılmaz (korsanın istasyonu yok); ele geçirilebilir.
- Kimlikle arama (`Fleet.FindDesign`, görev grupları, keşif) ırk gemilerini de bulur; filo kaydı şablonu gömer.

## Kül ve Sayıcılar sistemleri

`galaxy.json` iki yeni taraf: `ash` (üslup `kul`, v0.60'tan beri `kind: Closed`) ve `tally` (üslup `orgu`, `kind: Republic`), ikisi de `elder: true`.
Kuralları aşağıda "v0.60" bölümünde.
`GalaxyGenerator.PlaceElders`: galaksi kurulduktan SONRA, ayrı rastgele akışla; her biri sahipsiz sınırdan başlangıca ve ötekine en uzak
bir başkent + büyük galakside en çok 3 komşu sistem alır (24 sistemde 1-2, 200 sistemde 4). Başkentte en az 2, ötekilerde en az 1 istasyon
(`s<id>_e<k>`). Var olan sistem, kapı ve istasyonlar değişmez. 12 sistemden küçük galakside çalışmaz.

Kayıt uyumu: `Galaxy.WorldRev` / `SaveGame.WorldRev` (0 = v0.56 ve öncesi, 1 = kadim bölgeler var, 2 = Kül istasyonlarının pazarı boş). `GeneratorVersion` ARTIRILMADI.
Eski kayıt yüklenirken dünya `Generate(..., rev: save.WorldRev)` ile kurulur: eski kayıtta kadim sistem yoktur, kayıt bozulmaz.
Yeni dünya adımı eklerken `GalaxyGenerator.CurrentRev` artırılır ve adım `rev >= N` koşuluna bağlanır.

## Bulutta görüntü

```
-- --autopilot --no-hdr --zoom2=3 --race-fleet=frigate,cruiser:40:28          # altı ırk yan yana
-- --autopilot --no-hdr --race-fleet=corvette:18:14:kul,orun:2                 # roller:aralıkX:aralıkY:ırklar:sütun
-- --autopilot --no-hdr --zoom2=2 --elder-demo=ash    (ya da tally)            # kadim sistem: istasyon + kendi gemileri
```

## Bilinen sınırlar (dürüst not)

- Denge ÖLÇÜLMEDİ. Sayılar aynı sınıftaki ortak gemilerle aynı mertebede (`--ref` ile karşılaştırıldı) ama savaşta denenmedi;
  ırk gemileri T4-T5 parça taşıdığı için bazıları (Orun, Kül korveti) erken oyunda ortak korvetten güçlü ve pahalı.
- Parça yerleşimi kurallı ama otomatik: iç düzen geçerli (ikmal, müdahale, ısı testleri geçiyor), elle tasarlanmış kadar derli toplu değil.
- Küçük sınıflarda (korvet, yük gemisi ~55 kare) siluet farkı büyüklere göre zayıf; Kehribar ile Mavi korveti uzaktan en çok renkle ayrılır.
- Kül ve Sayıcılar "cumhuriyet" kurallarıyla işler (pazar, itibar, devriye, kanun). Hikâyedeki "Kül'ü kimse görmedi" ve düşman Kül / Sayıcı
  kamplarıyla çelişki var; hikâye metni ve ilişkiler bu turda değiştirilmedi. Kendi istasyon türleri yok, ortak türlerden gelir.
- Kadim sistemler eskiden sahipsiz sınırdı: korsan kampları ve tehlike düzeyi (orta) yerinde kalır.
- Eski kayıtlarda Kül ve Sayıcılar sistemi çıkmaz (bilerek); ırk gemileri eski kayıtta da devriyelerde çıkar.
- Windows'ta elle denenmedi; bulutta görüntü ve 733 testle doğrulandı.

## v0.60 (15.12): küçük sınıf siluetleri, derli toplu yerleşim, kadim güçlerin kendi kuralları

Kullanıcı notu (v0.57 raporundaki üç eksik): küçük sınıflarda siluet farkı zayıf; parça yerleşimi otomatik ve dağınık; Kül ve Sayıcılar
cumhuriyet gibi işliyor (hikâyedeki "Kül'ü kimse görmedi" ile çelişki) ve Sayıcı gemisi alınamıyor.

### Küçük sınıf siluetleri

~55 karede kural tabanlı siluet ırkı taşımıyordu (Kehribar kutu, Mavi hap). `Silhouette.Hand`: Kehribar ve Mavi'nin yük gemisi ve
korveti ELLE çizildi ('#' düz kare, 'o' ırkın köşe biçimine dönecek köşe, '.' boş; üst-alt simetrik çizilmeli):

| Gemi | Siluet |
|---|---|
| Kehribar korvet | tam enli motor bloğu, bel çentiği, iki yanda silah çıkıntısı, uzun kama burun (çekiç) |
| Kehribar yük gemisi | omurgaya dizili kare konteyner blokları, önde küt kabin (tarak) |
| Mavi korvet | ince damla gövde, kıçta tek payandayla bağlı iki motor kanatçığı |
| Mavi yük gemisi | iki yuvarlak ambar kamburu olan dolgun gövde |

Korsan, Orun, Kül ve Sayıcılar küçük sınıfta zaten ayırt ediliyordu (asimetri, hilal, ok ucu, küp kümesi); onlar kural tabanlı kaldı.

### Yerleşim (Fitter)

Simetrik gövdede (korsan ve Sayıcı yük gemisi dışında hepsi) her parça ya eksenin iki yanına yansımış ÇİFT ya da tam EKSENE konur:

- `PlacePair` / `PlaceAxis`; eksene oturmayan tek parça (`PlaceOrphan`) üst yarıya konur, karşısındaki eş yer aynı ayak izli sıradaki
  tek parçaya ayrılır (kalkan ile sığa birbirinin aynası olur); eş çıkmazsa oraya küçük ambar konur.
- Motor yalnız kıça açık yere (`Stern`: arkasında en çok iki gövde karesi, orası egzoz boşluğu kalır); sığmayan büyük motorun yerine
  aynı ailenin küçüğü (`Smaller`). Reaktör motorların önünde eksende; boyu eksene oturmuyorsa bir küçüğünden çift (`Reactor`).
- Köprü eksende öne yakın (gerekirse 90° döner), yaşam odaları eksenin iki yanında boya yayılı, sabit silah burunda (ilk tür en önde),
  taretler iki bordada karşılıklı ve eşit aralıklı (büyükler önce), nokta savunma baş ve kıç omuzlarda, yük gemisinde ambar silahtan önce.
- `InteriorFit.Furnish` koridoru en kısa yoldan tek yana döşer: karşı yandaki boş kareye de aynısı döşenir. Zırh, radyatör ve kütle
  için sökme de çift çift yapılır. Müdahale süresi tutmazsa üretici bir yaşam odası (Sayıcıda köprü düğümü) ekleyip yeniden dener.
- `dotnet run --project tools/Uzay.ShipGen -- --dry --layout` yerleşimi metin olarak basar (E motor, G silah, T taret, S kalkan,
  R reaktör, B köprü, Q yaşam, : koridor, a zırh, C ambar).

Sınır: tam simetri değil. `Furnish` kapıları ve ilk koridor seçimi, güç dengesi için sonradan eklenen tek reaktör, eşi çıkmayan tek
parçalar küçük farklar bırakır. Bazı gemilerde boş iç kare kalır. Güç yüzünden yük gemilerinin çoğu silahsız çıktı (ambar öncelikli).
Sayılar v0.57 ile aynı mertebede ama birebir aynı değil; denge yine ölçülmedi.

### Kül: kapalı güç (`FactionKind.Closed`, `World/Elders.cs`)

Seçim (benim kararım, en az hasarlı yol): hikâye metni Kül'ü kapıların öte yanındaki aç yarı olarak anlatıyor, ama bu yanda da izleri
var (kadim kayıtlar, Kül'ün beklediği benzersiz yerler). Kül sistemleri "çitin sızdırdığı yerler" oldu:

- Pazar, yanaşma, tersane, tayfa, sözleşme, itibar, kanun, tüccar YOK. `Simulation.DockedStation` kapalı sistemde hep null;
  rev 2 dünyada istasyonlarının pazarı, parçası, üretimi boş.
- Sisteme girince 3-4 nöbetçi (Kül'ün kendi korvet, firkateyn, kruvazörü; taraf `Story.AshFaction`, yani gölgelerle aynı): herkese
  saldırır. Akın sonrası gelen "devriye" de Kül nöbetçisidir. Bildirim `TOAST_ASH_HOLD`.
- Galaksi haritasında oyuncu girene kadar SAHİPSİZ görünür (`GalaxyMap.Shown`); girince ansiklopedi kartı açılır. Böylece
  "Kimse görmedi" doğru kalır: cumhuriyetler orayı bilmez, ilk gören oyuncudur.
- Hikâye ve sözleşmeler kapalı sisteme göndermez (`MainStory.Pick`, yay çapaları, pazarı boş olduğu için teslimat); kayıptan sonra
  oraya dönülmez (`ShipLoss.Friendly`).
- Kül gemisi satılmaz ve ele geçirilemez (gölgeler gibi, `Prize`): bilerek.
- Değişen metin yalnız `CODEX_FACTION_ASH_TEXT` (v0.57'de benim yazdığım kart; "az ticaret yapar" diyordu). Hikâye adımları,
  `CODEX_SPECIES_ASH_TEXT` ("Kimse görmedi") ve storygen çıktısı DEĞİŞMEDİ.

### Sayıcılar: cumhuriyet türünde kalır, gemisini itibarla verir

Hikâye Sayıcıları zaten ticaret yapan bir makine korosu olarak anlatıyor ("yalnızca kanıtla takas", konsey sahnesi, ödüller), bu yüzden
pazar ve devriyeleri yerinde. Yeni kural: Sayıcı gemileri yalnız Sayıcı tersanesinde listelenir ve itibar 40 ("Dost") olunca satılır
(`Elders.YardLocked`, `Elders.TallyShipRep`; arayüzde `YARD_TALLY_LOCKED`). İtibar onların istasyonlarında ticaret, sözleşme ve
Sayıcı zinciriyle kazanılır. Alınan gemi benzersiz parçalarıyla gelir (atölyede sökülüp başka gemiye takılabilir).

### Bu turun sınırları (dürüst not)

- Kül nöbetçisinin dengesi ölçülmedi: T4-T5 donanımlı korvet + firkateyn (+ başkentte kruvazör) erken oyunda ölümcül. Kül sistemleri
  başlangıçtan en uzak kıyıda, ama uyarı yalnız girince çıkan bildirim.
- Kül sistemlerinde eskiden kalan korsan kampları duruyor: korsanlarla Kül nöbetçileri birbirine de saldırır.
- v0.57-0.58 kaydı (rev 1) yüklenince Kül sistemleri yine kapalıdır (yanaşılmaz, nöbetçi çıkar) ama istasyon pazar verisi kayıtta durur;
  fiyat defterinde eski Kül pazarı satırı görünebilir.
- "Açık kapı" sonundan sonra Kül'le ilişki değişmiyor (hikâye "ne istedikleri belli değil" diyor); kapalı kalıyorlar.
- Sayıcı gemisi için ayrı görev ödülü ya da ele geçirme yolu eklenmedi; tek yol itibar + para.
- Windows'ta elle denenmedi; bulutta görüntü ve 735 testle doğrulandı.

## v0.66 (15.12): on küçük gemi elle çizildi ve elle yerleştirildi

Kullanıcı notu: "Küçük gemilerde farklılık zayıf. Korvet ve yük gemisinde yalnız Kehribar ve Mavi elle çizildi, öteki ırklar şablondan."

### Siluetler (`Silhouette.Hand`)

Korsan, Orun, Kül ve Sayıcılar'ın korveti ve yük gemisi de elle çizildi (8 yeni siluet). Sayıcılar'da `Hand` artık `Lattice`'ten önce bakılır.

| Gemi | Siluet |
|---|---|
| Korsan korvet | satır (balta): üstte öne uzanan roket kolu, altta geride sarkan art yakıcı bölmesi |
| Korsan yük gemisi | kaçık ambar sandığı, üstte öne kaymış kabin, altta yandan asılı motor bölmesi, yama dişi |
| Orun korvet | ince orak: iki uzun boynuz öne uzanır, arada derin oyuk, oyuğun dibinde köprü |
| Orun yük gemisi | tombul tohum, burunda sığ yarık |
| Kül korvet | iğne gövde, geriye yatık kanat, kanat ucunda motor, kırlangıç kuyruk |
| Kül yük gemisi | çatal: kıçta birleşen iki bıçak, arada öne açık uzun yarık |
| Sayıcı korvet | diyapazon: kıç küpü, orta küp, iki yanda öne uzanan ikişer küp |
| Sayıcı yük gemisi | halka dizilmiş dört yük küpü, önde komuta levhası |

### Elle yerleşim (`Silhouette.Layouts`, `Fitter.PlaceHand`)

Küçük sınıfta otomatik yerleştirici dağınık kalıyor ve güç yetmediği için yük gemilerinin silahını söküyordu. Artık on geminin
(dört ırkın korvet + yük gemisi, ayrıca Kehribar ve Mavi yük gemisi) ana parçaları ızgarada ELLE yazılır: harf = parçanın kapladığı
kareler, yanındaki açıklama "harf=parça" (sonunda `^` = 90° dönük). Boş bırakılan karelere koridor, kapı, zırh ve radyatör eskisi gibi
otomatik gelir; güç, ısı, kütle ve iç düzen denetimleri aynen çalışır. Bu gemilerin donanımı `Kits` tablosundan DEĞİL açıklamadan gelir
(`Kits` yalnız zırh türü, zırh oranı ve yedek reaktör için okunur). Kehribar ve Mavi korveti otomatik yerleşimde kaldı.

Yeni gemi elle yazılırken: ızgara siluetle aynı boyda olmalı; simetrik gövdede üst-alt aynı yazılmalı; en az bir iki kare boş bırak
(koridor kuralı); motorun arkasındaki kareler egzoz boşluğu olarak kendiliğinden kapanır. `--dry --layout <ırk>` ile metin olarak bak.

Yük gemisi silahları: Kehribar 2 hafif taret, Mavi 4 hafif taret + kalkan, Korsan 2 roket + 2 hafif taret, Orun 2 çan mızrağı,
Kül 2 toz saçan, Sayıcılar 4 ray darbesi. Hepsinde hasar/sn > 0.

### Bu turun sınırları (dürüst not)

- Denge ölçülmedi. Sayılar değişti: Kehribar yük gemisi zırhı azaldı (can 1126 → 744, karşılığında 2 taret ve 4 ambar);
  Sayıcı korveti kalkanını yitirdi (tek sayılı gövde ekseninde 2×2 kalkana yer yok), karşılığında ikinci mızrak tareti aldı;
  Korsan korveti 4 roket + top + kaçakçı bölmesi taşıyor; Kül korvetine iki sığa eklendi.
- Mavi yük gemisi 3 yerine 2 ambar taşıyor (iki reaktör + kalkan yer aldı); Kül yük gemisi 2 ambar.
- Korsan gemileri bilerek asimetrik (ırk imzası); orada "simetrik yerleşim" yok, derli toplu blok düzeni var.
- Orun korvetinde yaşam odası boynuzlarda çift, yük gemisinde tek; Mavi yük gemisinde yaşam odası ile kalkan birbirinin aynası.
- Kehribar ve Mavi korveti bu turda değişmedi. Firkateyn ve üstü kural tabanlı kaldı (orada siluet zaten ayırt ediliyor).
- Yalnız bulut görüntüsü ve 745 testle doğrulandı; Windows'ta elle denenmedi.
- Sayıcı ırk gövdeli gemilerde süzülen küpler (`ShipView.RaceForm`) artık çizilmez: küp kümesi gövdenin yanında başıboş beyaz kare gibi duruyordu (kullanıcı notu). Ortak gövdeli Sayıcı gemilerinde durur.

## v0.69 (15.12): firkateyn ve üstü 24 gemi elle çizildi

Kullanıcı notu: "Firkateyn ve üstü gemiler hâlâ kural tabanlı üretim, elle çizilmiş siluet yalnız korvet ve yük gemisinde. Büyük gemiler
küçüklerden daha az karakterli kalabilir."

### Siluetler (`tools/Uzay.ShipGen/BigShips.cs`)

Altı ırkın firkateyn, kruvazör, savaş gemisi ve dretnotu artık kural (`Silhouette.Mask`, `Lattice`) yerine elle çizilmiş ızgaradan gelir.
Simetrik ırklarda yalnız ÜST YARI yazılır (ilk satır dış kenar, son satır eksene bitişik) ve aynalanır: boy hep çift olur, 2×2 parça
eksene oturur. Korsan aynalanmaz, tam ızgara yazılır. Her ırk korvetindeki imzayı büyütür (aile benzerliği):

| Irk | Firkateyn | Kruvazör | Savaş gemisi | Dretnot |
|---|---|---|---|---|
| Kehribar (çekiç) | burunda ikinci çekiç başı, kıçta motor yarığı | iki motor kulesi, büyük yan batarya, ön omuz | hisar, iki kat çıkıntı, çatal koçbaşı | tarak gibi üç çift çıkıntı, basamaklı motor koyu, çatal koçbaşı |
| Mavi (damla + kanatçık) | uzun damla, sırt yüzgeci | "kuğu": ince boyun, ayrı baş diski | üç gövde (payandalı yan gövdeler) + baş diski | üç gövde büyür, sekiz karelik baş diski |
| Korsan (kaynaklı, asimetrik) | balta + karına asılı çalıntı bölme | iki uyumsuz gövde tek kaynakla | üç gövde: silah kolu, ana gövde, motor gövdesi | "hurda kale": çatal kol, iki ayrı motor gövdesi, asılı bölmeler |
| Orun (hilal) | orak + oyuktan uzanan dil | çift hilal (iç boynuz çifti) | içe kıvrılan kıskaç + sapla bağlı tohum kesesi | kıskaç + iç boynuz + tohum kesesi, çatal kuyruk |
| Kül (iğne + kanat) | iki kademeli kanat | çift delta, ön bıçak, kor yarığı | "üç dişli": iğne + önü açık yarıkla ayrılmış iki bıçak | "beş bıçak": iğne, iç bıçaklar, dış kanatlar |
| Sayıcılar (küp kafes) | diyapazon: dörtlük küpler, üçlük çatal dişi | üç küplük omurga, öne taşan yan sıralar | altılık omurga, beşlik yan küpler, kademeli diş | üç katlı kafes (dörtlük, beşlik, altılık küpler) |

### Yerleşim: elle çapa + otomatik simetrik dolgu

Büyük gemide bütün parçaları elle yazmak yerine karma yol seçildi (benim kararım): gövde satırına yazılan harf o parçanın sol üst karesini
ÇAPALAR (`Legend`: "harf=parça", `^` = 90° dönük; `Axis` satırı = tam eksene ortalanan parça). Simetrik gemide eşi kendiliğinden
karşıya konur. Çapalanan parça sayısı `Kits` tablosundan düşülür; kalan donanım, koridor, zırh ve radyatör `Fitter.Auto` ile eskisi gibi
simetrik gelir. Bu turda çapalananlar: Kehribar savaş gemisi ve dretnotunda koçbaşı kollarındaki kuşatma topları; Mavi firkateyninde sırt
taretleri, dretnotunda yan gövde motorları ve füzyon motorları; Orun savaş gemisi ve dretnotunda boynuz ve kıskaçlardaki yaşam odaları
(müdahale süresi) ile kıskaç reaktörü (ikmal); Sayıcı savaş gemisi ve dretnotunda dış küplerdeki köprü düğümleri. Öteki 16 gemide
siluet elle, yerleşim tümüyle otomatik.

Yeni gemi çizerken: `--dry --layout <ırk>` ile metin dökümüne bak; "müdahale" hatası = evler (yaşam odası, Sayıcılarda köprü) uzak
uçlara çapalanmalı; "ikmal" = uçtaki silahın yanına reaktör/cephanelik; "koridor N" = gövde donanıma göre fazla boş (kareyi azalt ya da
dolgu parça çapala). Motor bloğunun dış köşesini 'o' yaparsan 5×5 motor sığmaz.

### Değişen sayılar (önce → sonra)

| Gemi | Boyut | Kare | Hasar/sn | Can | Kalkan | İvme | Fiyat |
|---|---|---|---|---|---|---|---|
| kehribar_frigate | 15x7 → 16x8 | 77 → 96 | 111 → 111 | 1655 → 1956 | 0 → 0 | 14.6 → 12.2 | 17923 → 21409 |
| kehribar_cruiser | 21x10 → 21x10 | 144 → 158 | 422 → 422 | 3592 → 4006 | 240 → 240 | 11.0 → 11.4 | 48245 → 51652 |
| kehribar_battleship | 29x14 → 32x14 | 302 → 310 | 1860 → 1860 | 9247 → 9631 | 300 → 300 | 13.0 → 12.8 | 194737 → 197659 |
| kehribar_dreadnought | 36x17 → 38x16 | 450 → 452 | 3720 → 3615 | 11144 → 11662 | 840 → 1260 | 18.2 → 17.9 | 308376 → 335408 |
| mavi_frigate | 17x7 → 17x10 | 85 → 92 | 394 → 394 | 1491 → 1697 | 0 → 0 | 13.3 → 12.1 | 30980 → 32895 |
| mavi_cruiser | 25x10 → 26x12 | 176 → 178 | 680 → 680 | 4768 → 5256 | 360 → 360 | 8.1 → 7.9 | 87229 → 90803 |
| mavi_battleship | 35x14 → 34x16 | 312 → 326 | 1436 → 1436 | 7915 → 8953 | 840 → 840 | 9.9 → 9.5 | 188319 → 192691 |
| mavi_dreadnought | 42x17 → 44x16 | 472 → 428 | 2906 → 2906 | 11168 → 11277 | 1680 → 1680 | 14.8 → 11.9 | 347920 → 335330 |
| korsan_frigate | 14x8 → 18x7 | 74 → 79 | 86 → 122 | 1407 → 1354 | 0 → 0 | 17.4 → 16.6 | 19755 → 20843 |
| korsan_cruiser | 22x12 → 26x12 | 165 → 163 | 366 → 366 | 3058 → 3278 | 95 → 95 | 11.3 → 10.3 | 52900 → 53697 |
| korsan_battleship | 29x16 → 33x16 | 296 → 301 | 904 → 904 | 5443 → 6140 | 240 → 240 | 9.9 → 8.4 | 111407 → 113215 |
| korsan_dreadnought | 36x20 → 42x19 | 447 → 464 | 1545 → 1545 | 7967 → 8494 | 360 → 360 | 14.5 → 13.2 | 206862 → 208711 |
| orun_frigate | 12x10 → 15x10 | 84 → 92 | 400 → 400 | 1916 → 2426 | 0 → 0 | 11.7 → 10.4 | 42672 → 47551 |
| orun_cruiser | 16x13 → 19x12 | 147 → 148 | 838 → 838 | 4077 → 3793 | 300 → 300 | 13.0 → 12.7 | 106469 → 105827 |
| orun_battleship | 24x18 → 28x18 | 286 → 302 | 1469 → 1469 | 7452 → 9466 | 600 → 600 | 11.9 → 10.7 | 193499 → 210278 |
| orun_dreadnought | 31x23 → 35x24 | 458 → 470 | 2403 → 2403 | 10666 → 14466 | 1260 → 1260 | 13.8 → 12.2 | 309440 → 337356 |
| kul_frigate | 19x10 → 22x10 | 90 → 90 | 270 → 270 | 1743 → 1450 | 95 → 95 | 22.0 → 23.2 | 48550 → 46785 |
| kul_cruiser | 27x14 → 30x14 | 160 → 184 | 700 → 700 | 3610 → 4423 | 120 → 120 | 20.3 → 17.5 | 99287 → 107481 |
| kul_battleship | 36x19 → 39x20 | 290 → 310 | 1523 → 1523 | 6534 → 6853 | 300 → 300 | 17.1 → 16.0 | 183192 → 187727 |
| kul_dreadnought | 46x24 → 47x24 | 470 → 454 | 2193 → 2193 | 10723 → 9378 | 450 → 450 | 18.6 → 19.1 | 289965 → 274151 |
| orgu_frigate | 14x14 → 13x14 | 88 → 94 | 130 → 130 | 1876 → 1990 | 240 → 240 | 22.7 → 22.2 | 65452 → 66163 |
| orgu_cruiser | 19x14 → 18x14 | 146 → 146 | 237 → 237 | 3262 → 3512 | 360 → 360 | 23.4 → 22.4 | 116054 → 118554 |
| orgu_battleship | 27x20 → 27x18 | 306 → 296 | 804 → 804 | 7570 → 7277 | 600 → 600 | 18.5 → 18.8 | 233266 → 229810 |
| orgu_dreadnought | 34x20 → 33x28 | 424 → 478 | 1394 → 1394 | 9242 → 10825 | 1260 → 1260 | 20.8 → 18.6 | 339962 → 358103 |

Hasar/sn 24 gemiden 22'sinde aynı (donanım tablosu değişmedi); Korsan firkateyni arttı (86 → 122, yeni kolda silaha yer açıldı),
Kehribar dretnotu azıcık düştü (bir top sığmadı). Can ve fiyat gövde karesi ve zırh kenarı kadar oynadı (en çok Orun: uzun boynuzlar
daha çok zırh kenarı demek, dretnot canı 10666 → 14466).

### Bu turun sınırları (dürüst not)

- Denge ölçülmedi. İvme düşenler: Mavi dretnotu (14,8 → 11,9; 5×5 motor çift boylu eksene oturmuyor, yerine 4×4 + füzyon çifti),
  Kül kruvazörü (20,3 → 17,5), Kehribar firkateyni (14,6 → 12,2; gövde 77 → 96 kare).
- Kehribar dretnotunda güç fazlası büyük (150): otomatik denge çekirdek reaktörü çift koyuyor; eskiden de böyleydi, dokunulmadı.
- Elle olan siluet; parça yerleşiminin çoğu hâlâ otomatik. Küçük gemilerdeki gibi her parçası elle yazılmış büyük gemi yok.
- İnce kollar (Kül iğnesi, Mavi payandası, Korsan kaynağı) kare kare hasarda zayıf noktadır: kol koparsa ucundaki parçalar enkaz olur.
  Bu ırk karakterine uyuyor ama savaşta denenmedi.
- Yalnız bulut görüntüsü ve 745 testle doğrulandı; Windows'ta elle denenmedi.

## v0.70 (15.12): kalan 16 büyük gemide çapalar

v0.69'da yerleşimi tümüyle otomatik kalan 16 gemide (Kehribar firkateyn/kruvazör, Mavi kruvazör/savaş gemisi, Korsan dört sınıf, Orun
firkateyn/kruvazör, Kül dört sınıf, Sayıcılar firkateyn/kruvazör) ana donanım artık `BigShips.cs` satırlarında çapalı. Çapalar önceki
otomatik yerleşimden çıkarıldı (elle düzenlenebilir başlangıç), dört gemide elle değiştirildi: Mavi kruvazör ve savaş gemisinde baş
diski köprü + uzun menzil tarayıcı oldu (reaktörler boyna alındı), Orun kruvazörde motorlar kıçta dikey üçlü, Kül kruvazörde taret ön
bıçağa taşındı. Biçimli kareye oturan parçalar ve iticiler çapalanmaz (Fitter koyar). Çapa hatası artık engelleyen kareyi söyler.

Sayılar (denge işi başka turda; yalnız rapor): çoğu gemide fark %1 altında. En büyük değişimler: Korsan savaş gemisi can 6140 → 5679,
ivme 8,4 → 7,8; Korsan firkateyn can 1354 → 1257; Sayıcılar firkateyn can 1990 → 1840; Kül dretnot dps 2193 → 2393; Orun kruvazör fiyat
105827 → 105527. 745 test geçiyor.

Dürüst not: 12 gemide çapalar eski otomatik sonucu sabitler, görünüm değişmedi; tasarım kararıyla elle değişen dört gemidir. Kehribar
firkateynde yan çıkıntıya taret denendi, güç dengesi tareti söktüğü için geri alındı.
