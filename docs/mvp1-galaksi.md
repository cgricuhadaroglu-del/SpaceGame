# MVP-1 kilometre taşı: galaksi ve kapılar (plan)

Dikey dilim tek sistemdi. MVP-1, MVP kapsamındaki "galaksi üreticisinin çıkardığı 20–30 sistemlik dilim" hedefinin ilk parçası: oyuncu artık sistemden sisteme kapıyla geçer.

## Hangi kararlar

Karar 28 (sistemler atlama geçitleriyle bağlı, galaksi bir çizge), 185 ve 336 (sistemler arası seyahat yalnız kapı ağıyla; keşfedilmiş kapılar arası atlama, otopilot yok), 264–266 ve 435–436 (kapı görünümü, aktif/pasif durum, dönen halka; 2–3 sn atlanabilir atlama sekansı), 327 (keşfedilmemiş yerler sis + belirsiz ipucu), 354 (seed, galaksi boyutu, yıldız yoğunluğu), 355 (yakın sistem tam, uzak sistem özet simülasyon), 362–363 (sistem başına 3–8 gezegen/ay, tür + rastgele özellik), 105 ve 35 (her sistemin bir sahibi, sahip rengi), 387–388 (stilize harita, katmanlı modlar, renkli bölgeler), 226 ve 269 (yıldız türüne göre renk ve sembol).

## Kapsam

1. **Galaksi üreticisi (Uzay.Sim, testli).** Seed → 24 sistem (ayarla 12–40), harita konumları, yıldız türü, adı, sahibi (2 cumhuriyet yer tutucusu, korsan bölgesi, sahipsiz sınır), tehlike düzeyi, 3–8 gezegen, 0–3 istasyon (arketiplerden pazar), 0–2 asteroit alanı. Kapı ağı: hep bağlı, sistem başına en çok 4 kapı, kesişen kapı hattı yok. Başlangıç sistemi dilimdeki el yapımı sistem (iki istasyon, iki taş alanı).
2. **Çok sistemli dünya.** Etkin sistem tam simüle edilir; diğer sistemlerin istasyon stokları saniyede bir özet adımla ilerler. Kapıya yavaş gir, J ile atla: karşı sistemin dönüş kapısında çıkarsın. Korsan sıklığı sistemin tehlikesine bağlı. Gemi kaybında son kenetlendiğin istasyonda yeniden başlarsın.
3. **Keşif.** Gittiğin sistem "keşfedildi", ona komşu sistemler "duyuldu" (haritada soluk, adı ve sahibi bilinmez, "?" ipucu).
4. **Galaksi haritası (M).** Stilize sistem simgeleri (yıldız türüne göre renk ve şekil), kapı hatları, sahip bölgesi rengi, sis, oyuncu konumu. İki katman: siyaset (sahipler) ve ekonomi (istasyon türleri). Bir kapıdayken keşfedilmiş bir sisteme tıklayıp **hızlı atlama** (yol boyunca her atlama oyun zamanı harcar).
5. **Görsel.** Sistemde yıldız (türüne göre renk, parıltı), gezegen yörüngeleri, kapı (dönen halka, aktif/pasif), atlama sekansı (2,5 sn, Boşluk/Esc ile atlanır).
6. **Kayıt sürüm 2.** Seed + değişen durum. Sürüm 1 (dilim) kayıtları açılmaz, yeni oyun başlar.

## Bitti sayılır

- Aynı seed hep aynı galaksiyi verir; farklı seed farklı galaksi (testli).
- Her sistemden her sisteme kapıyla gidilebilir (testli).
- Oyuncu en az 5 sistem gezip birinde kazıp başkasında satabiliyor; kayıt/yükleme sonrası her şey yerinde.
- Bulutta otomatik pilot: kapıdan atlar, haritayı açar, hızlı atlama yapar, hatasız.
- Windows exe güncel.

## Bu kilometre taşına girmeyenler

Yeni oyun ekranında seed/boyut seçimi (veri dosyasında ayarlanır, menü sonra), cumhuriyetlerin gerçek davranışı ve kapı kapatma (karar 29), NPC trafiği (karar 313), gezegen etkileşimi, harita görev işaretleri, rota planlama (karar 184), korsan yuvaları, gerçek yıldız/kapı/istasyon sanatı.

## Riskler

- **Ekonomi dengesi:** çok istasyonla fiyat farkları ya çok büyük (sıkıcı kolay para) ya çok küçük çıkabilir. Arketip değerleri veri dosyasında; deneme notunla ayarlanacak.
- **Harita okunurluğu:** 24 sistemde sorun yok, 100+ sistemde etiket ve hat karmaşası. Etiketler yakınlaşmaya göre kademeli (karar 452) sonra.
- **Kayıt uyumu:** galaksi seed'den yeniden üretildiği için üretici değişirse eski kayıtlar bozulur. Önlem: üretici sürüm numarası kayda yazılır; değişirse uyarı.
- **Özet simülasyonun sapması:** uzak sistemlerde yalnız stok akışı var; korsan, savaş yok. Yeterli mi, oynayınca görülecek.

## Süre (tahmin)

Claude yazar, sen denersin: kod tarafı 2–4 çalışma oturumu. Senin deneme ve ayar turların dahil, günde ~3 saat tempoyla 1–2 hafta (tahmin, ilk deneme notlarına göre değişir).

---

## Durum (12.12, ilk uygulama bitti)

Yapılanlar: kapsamın 1-6. maddeleri. 88 otomatik test geçti (10'u galaksi: aynı seed aynı galaksi, 12/24/40 sistemde ağ bağlı ve kesişmesiz, sahiplik kuralları, kapıdan atlama, hızlı atlama, istasyonsuz sistemde yeniden doğma, sistemler arası kayıt).

### Nasıl oynanır

| Tuş | Ne yapar |
|---|---|
| M | Galaksi haritası. Siyaset / Ekonomi düğmeleri katman değiştirir. Sisteme tıkla: ayrıntı |
| Kapının içinde yavaşla, J | Kapıdan atla (Boşluk/Esc sekansı geçer) |
| Kapıdayken M → sistem seç → Hızlı atla | Gittiğin sistemlere çok atlamalı yolculuk; her atlama ~20 sn oyun zamanı |

### Varsayımlar (değiştirilebilir)

1. Yeni oyunda seed rastgele; seed/boyut seçimi için yeni oyun ekranı sonra. Galaksi 24 sistem (`galaxy.json`).
2. Cumhuriyet adları yer tutucu: **Mavi Birlik** ve **Kehribar Cumhuriyeti**. Korsan bölgesinde istasyon yok, taş zengin, korsan sık.
3. Keşfedilmemiş sistemin adı ve içeriği bilinmez; kapı etiketi "→ ?" gösterir. Haritada yalnız gittiğin sistemlerin kapı hatları görünür.
4. Kapıdan geçmek için kapının içinde hız ≤ 8. Atlama ücretsiz ve yakıtsız (yakıt, karar 69, sonra).
5. Hızlı atlama yalnız gittiğin sistemler üzerinden; yol boyunca korsan yok, sadece zaman geçer.
6. Gemi kaybında: o sistemde istasyon varsa en yakını (karar 328), yoksa son kenetlendiğin istasyon.
7. Uzak sistemlerde yalnız istasyon stokları akar (saniyede bir özet adım). NPC trafiği ve korsan yok.
8. Dilim (sürüm 1) kayıtları açılmaz; yeni oyun başlar ve uyarı çıkar.
9. Yıldız türü haritada şekilden de okunur: sarı daire, turuncu karo, kırmızı üçgen, beyaz kare, mavi altıgen.

### Bulutta görülen

Otomatik pilotla: başlangıçtan kapıya uçtu, iki keşfedilmemiş sisteme atladı, haritayı açtı, hızlı atlamayla eve döndü, ekonomi katmanı göründü. Kayıt: `indirmeler/galaksi-denemesi.gif`. Elle oynanış hissi görülmedi.

---

## Durum 2 (12.12, ikinci tur): NPC trafiği + sanat bağlantıları

Kullanıcı: "Devam edelim, yorumlar sonra." Kapsam dışı listesindeki **NPC trafiği (karar 313)** ilk hali eklendi; sanat turunun açık kalan iki işi bağlandı.

### Ne var
- **Tüccarlar** (`AI/TraderAi.cs`, `Simulation.StepTraffic`): cumhuriyet sisteminde en çok 4, sahipsiz sistemde 2, korsan bölgesinde 0. Sefer ekonomiden seçilir: fazlası olan istasyondan ihtiyacı olana mal taşır; ya da kapıdan gelip en çok ihtiyaç duyulan malı getirir (ithalat), ya da fazlayı alıp kapıdan çıkar (ihracat); istasyonsuz sistemde kapıdan kapıya geçer. Teslimde istasyon stoğu artar, kalkışta azalır: oyuncunun fiyatları trafikten etkilenir.
- Tüccar savaşmaz; 40 m içinde düşman görürse tam gazla hedefine kaçar (silahı varsa ateş eder). **Korsanlar en yakın düşmana saldırdığı için tüccarlara da saldırır.** Oyuncunun otomatik nişanı tüccarı hedeflemez (aynı taraf).
- Sisteme girince yolda olan 1–2 tüccar hazır gelir (boş sistem hissi olmasın).
- **Şekil dili seçimi:** gemi sahibine göre çizim. Mavi Birlik sisteminde tüccarlar Mavi, Kehribar'da Kehribar; sahipsiz sistemde ikisinden rastgele; korsanlar yeni **korsan boyası** (kırmızı + is siyahı şerit). Oyuncu gemisi şimdilik Kehribar (karar kartı açık).
- **Üst bilgi çubuğu:** ekranın üst ortasında ikonlu kredi, kargo, gövde, kalkan, güç, sistem tehlikesi; dolu kargo, düşük gövde, güç açığı turuncu yanar. Ayrıntılı metin paneli sağda kalır.
- Veri: `economy.json` → `traderShips`, `maxTraders`, `trafficInterval`, `traderCargo`; `galaxy.json` → taraf başına `artStyle`.
- 91 test (3 yeni: trafik sahibe göre, tüccar teslim eder, korsan tüccarı hedefler).

### Varsayımlar (değiştirilebilir)
1. Tüccar gemileri oyuncunun şablonlarıyla aynı (ağır yük gemisi, hafif keşif). Ayrı NPC şablonları sonra.
2. Tüccar kaydedilmez; kayıt yüklenince ve sisteme girince yeniden çıkar.
3. Tüccarı korumanın ödülü ya da ona saldırmanın cezası yok (karar 410'daki aranma sistemi sonra).
4. Uzak sistemlerde trafik yok, yalnız stok akışı (özet simülasyon değişmedi).
5. Tüccarlar istasyonların içinden geçebilir (çarpışma yok).

---

## Durum 3 (12.12, üçüncü tur): yeni oyun ekranı + korsan yuvası

### Yeni oyun ekranı (karar 354)
Esc → Yeni oyun: **seed** (sayı ya da kelime; aynı seed aynı galaksi, "Rastgele" düğmesi), **galaksi boyutu** (Küçük 16 / Orta 24 / Büyük 40 sistem), **yıldız yoğunluğu** (Seyrek / Olağan / Sık: sistemler arası harita mesafesi). Kayıt boyutu ve yoğunluğu hatırlar; yüklemede galaksi aynı ayarlarla yeniden üretilir. İlk açılışta kayıt yoksa galaxy.json varsayılanlarıyla başlar.

### Korsan yuvası
- Korsan bölgesindeki her sistemde bir yuva: oyulmuş asteroit üzerine hurda plakalar, 4 taret, kalkan, 600 gövde (`data/ships/pirate_nest.json`, `hulls/hull_nest.json`). Yuva yerleşimi ayrı rastgele akışla yapılır, aynı seed'in galaksisi değişmez (eski kayıtlar açılır).
- Oyuncu yuvaya 220 m'den yakınsa 20 sn'de bir akıncı çıkarır (sistemin korsan sınırı +1). Taretler menzildeki düşmana ateş eder; yuva kıpırdamaz.
- Yok edilince: **1.500 ¢ ödül**, sistemin tehlikesi bir düşer (akıncı daha seyrek), haritada işaret soluklaşır, kayıtta kalıcı. Yuva yeniden kurulmaz (şimdilik).
- Haritada ziyaret edilmiş korsan sistemlerinde kırmızı uyarı işareti; bilgi panelinde "Korsan yuvası: etkin / yok edildi". Yakına gelince ekranda uyarı yazısı.

### Varsayımlar (değiştirilebilir)
1. Yuva bilerek zor: başlangıç keşif gemisi taret menzilinde birkaç saniyede düşer. Ağır yük gemisi + kalkan + ek silahla, ya da menzil dışından yıpratarak alınması hedefleniyor. Deneme notuna göre can/taret sayısı ayarlanır.
2. Korsan sisteminde istasyon olmadığı için gemi kaybında son kenetlenilen istasyona dönülür (karar 328 kuralı aynen).
3. Yuva ele geçirilemez, üs kurulamaz; yeniden kurulma ve yuva baskını görevleri sonra.
4. Seed kelime olarak yazılırsa sayıya çevrilir (aynı kelime hep aynı galaksi).

---

## Durum 4 (12.12, 1 saatlik tur): itibar, onarım, teslimat sözleşmeleri

İstasyon panelinde iki yeni sekme: **Sözleşmeler** ve **Hizmetler**.

### İtibar (ilişki sisteminin temeli)
- Her cumhuriyetle -100..100 itibar; kademeler: Düşman (< -30), Tarafsız, Tanınan (10+), Dost (40+), Müttefik (75+).
- Kazanç: korsan avı (+2 sistem sahibine; sahipsiz/korsan sistemde iki cumhuriyete +1), yuva yıkımı (+20 ikisine), ticaret (işlem değerinin 1/400'ü, işlem başına en çok 3), sözleşme teslimi (+3 + atlama sayısı).
- Etki: o cumhuriyetin sistemindeki istasyonlarda alışta indirim, satışta prim; 100 itibar = %10. Haritada sistem bilgisinde ve Hizmetler sekmesinde görünür. Kayıtta saklanır.
- **Şimdilik itibar düşüren eylem yok** (tüccarlar oyuncuyla aynı tarafta, vurulamıyor). Aranma (karar 410) ve düşmanlık etkisi, gemi ele geçirme ve kaçak mal gelince.

### Onarım (karar 318'in basit hali)
- Hizmetler → "Tümünü onar": gövde puanı başına 2 ¢ + hasarlı/kopmuş parçalar fiyatlarının %30'u (hasar oranıyla). Modül seçerek, malzeme ve süreyle onarım sonra.

### Teslimat sözleşmeleri (karar 323 görev şablonlarının ilki)
- Her istasyon 2 teklif sunar: 1–3 atlama uzaktaki, o malın ihtiyacı olan bir istasyona 3–10 birim mal. Ödül = mal değerinin %35'i + atlama başına 90 ¢.
- Kabulde mal ambara yüklenir, değeri **teminat** alınır; teslimde teminat + ödül ödenir, hedef istasyonun stoğu artar. Mal satılır ya da kaybedilirse teminat yanar. En çok 3 etkin sözleşme. "Bırak" ile vazgeçilir (teminat yanar, mal sende kalır).
- Galaksi haritasında hedef sistem sarı yanıp sönen halka + kargo ikonuyla işaretli (karar 403); sisteme varınca bildirim.
- Teklifler kaydedilmez; sisteme her girişte istasyon yeni teklif hazırlar. Kabul edilmiş sözleşmeler kayıtta kalır.

### Varsayımlar (değiştirilebilir)
1. Sözleşmelerin süresi yok (karar 360: katı son tarih yok).
2. Teminat = taban fiyat × miktar; ödül oranları veri dosyasına taşınabilir, şimdilik kodda sabit (`Contracts.cs`).
3. Onarım anında olur, istasyon türü fark etmez.

102 otomatik test (5 yeni).

## Durum 5 (12.12, aynı 1 saatlik tur devamı): ansiklopedi, korsan avı, enkaz

### Ansiklopedi (karar 335, 460) — **K** tuşu
- Soldaki listede kategoriler: Taraflar, Yerler, Yıldızlar, Gezegenler, İstasyonlar, Mallar, Gemi parçaları (şu an 38 kart). Sağda büyük çizim, başlık, kısa düz metin (karar 371).
- Kartlar keşfettikçe açılır: sisteme girince sahibi/yıldızı/gezegenleri/istasyon türleri/kapı/yuva/asteroit; ambara giren mal; gemide ya da depoda olan parça; ilk korsan düşünce korsanlar. Açılmamış kart "???" ve kararmış silüet.
- Parça kartları veriden üretilir (boyut, kütle, can, fiyat, silah ve enerji değerleri). Açılan kartlar kayıtta.
- Hata düzeltme: dil ayarı artık ekranlar kurulmadan önce uygulanıyor (harita ve ansiklopedi başlıkları Türkçede İngilizce kalıyordu).

### Korsan avı sözleşmesi (karar 323 ikinci şablon)
- Cumhuriyet istasyonları, 0–2 atlama içinde tehlikesi ≥ 1 olan bir sistem için av verir: 2–4 korsan (tehlikeye göre). Ödül korsan başına 160 ¢ + atlama başına 80 ¢; teminat yok.
- Hedef sistemde düşen korsan sayılır (yuva 2 sayılır). Bitince ödül **herhangi bir istasyonda** "Ödülü al" ile; itibar avı veren cumhuriyete (+2 + korsan sayısı).
- Haritada hedef halkası tehlike ikonuyla, sistem bilgisinde "korsan avı 1/3"; sisteme varınca bildirim.

### Enkaz ve ganimet (karar 326, 330)
- Düşen gemi enkaz bırakır: oyuncunun ambarı (15 dk durur, amber halka), tüccarın taşıdığı mal, korsanın ganimeti (%55 cevher, %25 kristal, %12 alaşım, %8 boş; 3 dk durur, mavi halka).
- Üstünden geçince ambar yettiği kadar toplanır, kalanı enkazda bekler (karar 326 "ambar sınırı"). Bildirim: "Toplandı: 3 Kristal".
- Korsanlar oyuncu enkazının 10 birim yakınındaysa saniyede 0,5 birim yağmalar (karar 330).
- Enkazlar kayıtta, her sistemde ayrı. Ölünce gelen yazı artık "Kargon enkazda kaldı" diyor.

### Hata düzeltme
- Korsan yuvası gövdesi atölyenin gövde listesinde görünüyordu (bedava 600 canlı gövde). Gövdelere `npcOnly` eklendi.

### Varsayımlar (değiştirilebilir)
1. Ansiklopedi metinleri kısa ve kurudur; adlar yer tutucudur (Mavi Birlik / Kehribar Cumhuriyeti).
2. Av ödülü herhangi bir istasyonda alınır (geri dönmek zorunlu değil). İstenirse yalnız veren istasyon yapılır.
3. Geliştirici tuşu P ile çağrılan korsan da ava sayılır (P çıkış sürümünde kapanacak).
4. Enkaz ömürleri ve yağma hızı kodda sabit (`Salvage.cs`).

107 otomatik test (5 yeni). Görsel kontrol bayrakları: `--codex-demo=<kart>`, `--wreck-demo`, `--services-demo=2 --accept-hunt`.
