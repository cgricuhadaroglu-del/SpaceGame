# Karar kapsaması: tasarım kararları (Q1-Q467) ve kodun durumu

13.12.2026, kod sürümü v0.30 (+ yürüyen 21. tur). Yalnız okuma ile çıkarıldı; oyun elle oynanmadı, yani "Yapıldı" = kodda var ve testli, "iyi hissettiriyor" demek değil.

**Kaynaklar:** proje belleğindeki yoğunlaştırılmış karar kaydı (Q1-Q462 + 463-467), GDD "Karar kaydı" sekmesi özetleri, `docs/kalan-mvp.md` tur listeleri, `src/Uzay.Sim` ve `game/scripts` taraması.

**Yöntem:** ~470 karar, oyunda karşılığı olan 193 özellik satırına toplandı (aynı şeyi söyleyen kararlar tek satır). Süreç ve iş kararları (fiyat, ad, demo/EA, DLC, sanatçı bütçesi, pazarlama tonu, soru turu yönleri) sayıya katılmadı: bunların kodda karşılığı yok. Durum: **Yapıldı** / **Kısmen** / **Yok**. Kapsam sütunu GDD'nin onaylı MVP / 1.0 / Sonra planına göre (tahminim; bazı satırlarda GDD'nin MVP notunu kullandım). Puan = (Yapıldı + Kısmen/2) / satır.

## Özet

| | Satır | Yapıldı | Kısmen | Yok | Puan |
|---|---|---|---|---|---|
| **Tüm kararlar** | 193 | %60 | %22 | %19 (36 satır) | **%70** |
| **Yalnız MVP satırları** | 172 | %66 | %23 | %10 (18 satır) | **%78** |

| Konu grubu | Satır | Yapıldı | Kısmen | Yok | Puan |
|---|---|---|---|---|---|
| Çekirdek oynanış, kayıt, zorluk | 13 | 12 | 1 | 0 | %96 |
| Savaş | 15 | 12 | 2 | 1 | %87 |
| Gemi yapımı ve atölye | 14 | 11 | 2 | 1 | %86 |
| Galaksi ve keşif | 17 | 13 | 3 | 1 | %85 |
| Filo ve otomasyon | 12 | 8 | 3 | 1 | %79 |
| Arayüz ve kullanım | 19 | 13 | 4 | 2 | %79 |
| Sanat ve görsel | 21 | 11 | 7 | 3 | %69 |
| Türler, kaptan, mürettebat, araştırma | 13 | 6 | 5 | 2 | %65 |
| Teknik, platform, yayın hazırlığı | 13 | 6 | 5 | 2 | %65 |
| Hikâye ve anlatı | 8 | 4 | 2 | 2 | %63 |
| Ekonomi, madencilik, ticaret | 16 | 8 | 3 | 5 | %59 |
| Diplomasi ve siyaset | 14 | 5 | 4 | 5 | %50 |
| Ses ve müzik | 8 | 3 | 1 | 4 | %44 |
| İstasyonlar, koloniler, oyuncu gücü | 10 | 3 | 0 | 7 | %30 |

**Genel tablo:** kaptan + filo + savaş + keşif ekseni neredeyse tamam, hatta MVP'yi aştı (5 çağ, 38 teknoloji, 15 gövde, S-XXL gemiler, 30 benzersiz olay; GDD MVP'si 2 çağ ve 6-8 gövde diyordu). Geride kalan taraf oyunun "kaptandan amirale" ilerlemesinin 2. ve 3. aşaması: oyuncunun kendi istasyon ağı, koloniler, kendi cumhuriyeti ve canlı bir siyaset (güçlerin kendi aralarında savaşması, toprak değişimi).

## MVP'ye göre en önemli boşluklar (öncelik sırasıyla)

1. **Elle oynama hiç yapılmadı.** Bütün "Yapıldı" satırları otomatik testli ama denge ve his doğrulanmadı. Her şeyden önce gelir.
2. **Oyuncunun istasyon ağı (Q25, 26, 30, 32, 319).** GDD'nin ilerleme omurgası; şu an yalnız maden karakolları var. MVP'nin en büyük eksik sistemi.
3. **Koloniler ve nüfus grupları (Q57, 58, 321, 367, 368).** MVP'de "basit koloniler" vardı; kodda hiç yok.
4. **Gerçek ses ve müzik (Q443-446).** Altyapı ve katmanlı müzik var, sesler betikle üretilmiş yer tutucu. Lisans kontrolü bekliyor.
5. **Portreler ve diyalog sistemi (Q84, 85, 272, 273, 430, 180).** Portreler koddan çizilen yer tutucu, genel portreli diyalog yok; ilk temas sahnesi yalnız olay kartı.
6. **Ekonominin ikinci katmanı (Q56, 276, 277, 104).** Yatak tükenmesi bulunamadı, ticaret trend grafiği ve üretim akış ekranı yok, oyuncunun üretim kuralı yok.
7. **Diplomasi görünürlüğü (Q48, 274, 275, 39-40).** Haritada ilişki ve ekonomi/siyaset kipleri yok; diplomasi eylemleri dağınık (izin, teknoloji alımı).
8. **Steam bağlantısı (Q332, 353, 394, 232).** Kod hazır; App ID, GodotSteam eklentisi ve oyun adı kararı bekliyor (kod dışı karar).
9. **Kaptan oluşturma ve subay derinliği (Q131, 291, 46, 47).** Senaryo seçimi var; portre/ad seçimi, yetenek ağacı ve bağ yok.
10. **Sanat son görünümü (Q416, 430, 461).** Kullanıcı kararıyla bekliyor; dış sanatçı da dikey dilimden sonra.

## 1.0'a kalan büyük işler (MVP dışı)

Kendi cumhuriyetin ve politikaları (Q30-31), YZ güçlerin büyümesi ve kendi aralarında savaşı (Q125-126), toprak değişimi ve yıkılan güçler (Q105-106, 175), değişen liderler (Q93), fiyat şokları ve tüketim ekonomisi (Q114-115, 189, 192), mod yükleyici (Q124, 399), çarpışma/parça kopması (Q82), korsan dışı gemi ele geçirme (Q119), dil bariyeri (Q179), sabit elçiler (Q102). Sonraya bırakılanlar: kural editörü (Q163-165, karar 464), Steam Atölyesi (Q158), yaşlanma/varis (Q186-188).

## Kapsamı aşan / kararla çelişen yerler

- **Teknoloji 5 çağ, 38 teknoloji, T1-T5 tier** (GDD MVP: 2 çağ). Kullanıcı isteğiyle (13.12 11:42Z); denge yükü arttı.
- **Tersine mühendislik eklendi** (Q150 "geri mühendislik yok" diyordu). Kullanıcıya sorulmadan girdi; tutulacaksa karar kaydına eklenmeli.
- **Yakıt yok** (Q69-70 yakıt + mermi diyordu). Varsayım: kapı atlaması bedava. Karar gerekiyor.
- **Parça yükseltme** 1.0'dan MVP'ye erken geldi (Q156).
- **Benzersiz olaylar, gemi ölçeği S-XXL, komuta puanı**: GDD'de yoktu, kullanıcı 13.12'de istedi; karar kaydına numaralı olarak işlenmeli.

## Ayrıntı tablosu

### Çekirdek oynanış, kayıt, zorluk

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 2, 97 | Duraklatmalı gerçek zaman, hız 0,5x-10x | MVP | Yapıldı | Hız düğmeleri, duraklat |
| 16 | Hafif atalet uçuş | MVP | Yapıldı | Flight/FlightModel |
| 61 | Akıllı katmanlı kamera | MVP | Yapıldı | CameraRig, gemi yarıçapına göre |
| 96 | Savaşta tam duraklatma | MVP | Yapıldı |  |
| 122, 382, 383 | Klavye+fare, tam tuş atama | MVP | Yapıldı | Keybinds |
| 34, 207, 394 | Oto + elle kayıt, döner yedekler | MVP | Yapıldı | Backups, 5 yedek |
| 344 | Kapalıyken dünya durur, yüklemede özet | MVP | Yapıldı | Recap |
| 51, 334, 393 | Zorluk: hazır + özel çarpanlar | MVP | Yapıldı | Difficulty |
| 154, 339 | 3-4 başlangıç senaryosu | MVP | Yapıldı | 4 senaryo |
| 52, 298, 392, 400 | Rehberli açılış, NPC rehber, bağlamsal ipuçları | MVP | Yapıldı | Tutorial, Derya Tan, Tips |
| 54, 360 | Takvim + olay kartları, katı süre yok | MVP | Yapıldı | Calendar, Events |
| 55 | Olay sıklığı ayarlanabilir | MVP | Kısmen | Korsan sıklığı çarpanı var, olay kartı sıklığı ayarı yok |
| 7, 98, 99, 201 | Sonsuz kum havuzu, final sonrası oyun sürer | MVP | Yapıldı | Son ekranı sonrası serbest devam |

### Savaş

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 17, 60 | Karma silahlar, 10+ silah | MVP | Yapıldı | Tier T1-T5, 40+ silah parçası |
| 18, 429 | Modül/parça hasarı | MVP | Yapıldı |  |
| 348 | Kalkan → zırh → gövde, tür çarpanları | MVP | Yapıldı |  |
| 66, 93(oyun) | Enerji dağılımı (silah/kalkan/motor) | MVP | Yapıldı | Power.cs, E tuşu |
| 347 | Otomatik nişan + elle hedef | MVP | Yapıldı | Alt sisteme nişan da var |
| 95 | Savaş HUD'unda modül durumu | MVP | Kısmen | Hedef paneli, can/kalkan çubukları; modül modül anlık gösterim yok |
| 346 | Kendi gemi + grup emirleri | MVP | Yapıldı | Kontrol grupları, kutu seçimi |
| 337 | Rol tabanlı düşman YZ | MVP | Yapıldı | Kuşatıcı/dalıcı/nişancı + karşı uyum |
| 316, 317 | Geri çekilme emri, hasar kalır + moral düşer | MVP | Yapıldı |  |
| 349 | Kaynak bitince performans düşer, acil seçenek | MVP | Yapıldı | Güç kesintisi, acil güç |
| 167, 390 | Savaş sonrası kısa özet | MVP | Yapıldı | BattleCard |
| 107, 108, 117 | Uzak savaş hesaplı çözüm + oraya atlama | MVP | Yapıldı | Round7 uzak savaş, J |
| 118-120, 408, 409 | Korsan ele geçirme, fidye, esirler, filoya katma | MVP | Yapıldı | Prize.cs |
| 119, 410 | Korsan dışı gemileri ele geçirme (barışta = aranma) | 1.0 | Kısmen | Yalnız korsan; cumhuriyet gemisi ele geçirilemiyor |
| 82 | Çarpışma + kopan büyük parçalar | 1.0 | Yok | MVP kapalı kararı; asteroit mermiyi kesiyor |

### Gemi yapımı ve atölye

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 19, 20, 467 | Serbest yerleşim + soketler | MVP | Yapıldı | Editör, yarım hücre ızgarası |
| 89 | Destek kuralı (parça gövdeye bağlı) | MVP | Yapıldı |  |
| 65, 340 | Enerji/kütle bütçesi, boyut sınıfı + tersane sınırı | MVP | Yapıldı | SizeClass S-XXL, Shipyard.MaxClass |
| 90, 282 | Sürükle-bırak + canlı istatistik | MVP | Yapıldı | Kıyas, DPS, atış açısı kapsaması |
| 283, 456 | Geçersiz yerleşim kırmızı/yeşil + ipucu | MVP | Yapıldı | Her hatanın altında çözüm |
| 248, 457 | Test sahnesi / test savaşı | MVP | Yapıldı | F6 |
| 21 | Tasarımlar şablon olarak tersanede üretilir | MVP | Yapıldı | Kendi tasarımların tersanede, XL/XXL sipariş |
| 281 | Envanter süzgeç + favori | MVP | Kısmen | Arama ve tier süzgeci var, favori yok |
| 284 | Tasarım galerisi + etiket | MVP | Kısmen | Rol etiketli şablonlar var, etiketli galeri yok |
| 338, 396 | Dosya içe/dışa aktarma + gemi kartı | MVP | Yapıldı |  |
| 64 | Gemi sınıfı yok, rol etiketi | MVP | Yapıldı | Role, AutoByRole |
| 203, 370 | Ad, boya, amblem | MVP | Yapıldı | Livery |
| 156 | Parça yükseltme | 1.0 | Yapıldı | Upgrades zincirleri (erken geldi) |
| 158 | Steam Atölyesi paylaşımı | Sonra | Yok | Karar: sonra |

### Filo ve otomasyon

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 14, 68, 323 | Otomatik filo görevleri (kaz/koru/ticaret/keşif) | MVP | Yapıldı | FleetOrder + görev grupları |
| 67, 103 | Subay filo komutanı | MVP | Yapıldı | OfficerRole.Commander |
| 161, 162 | Kontrol grupları, hazır dizilişler | MVP | Yapıldı | 5 grup, 5 diziliş |
| 345 | Basit eşik otomasyonu | MVP | Yapıldı | Ambar dolunca sat, can eşiğinde dön |
| 163-165 | Alan emirleri + kural editörü | Sonra | Yok | Karar 464: sonraya |
| 160 | Genel bakış / komuta paneli | MVP | Kısmen | Filo paneli var, tüm varlıkları gösteren genel panel yok |
| 69, 70 | Filo ikmali: yakıt + mermi | MVP | Kısmen | Mermi ve saha ikmali var; yakıt yok (kapı atlaması bedava, varsayım) |
| 324 | Kayıp otomatik gemi: bildirim + harita işareti | MVP | Yapıldı |  |
| 133 | Amiral gemisi değişimi istasyonda | MVP | Yapıldı |  |
| 312 | Filo gemisinde rol işareti | MVP | Kısmen | Rolle gruplama var, gemi üstünde rol ikonu belirsiz |
| 166 | ~500 aktif birim tam sim | MVP | Yapıldı | 500 birim 1,28 ms (yalnız sim) |
| — | Filolar sistemler arası ayrı çalışır | MVP | Yapıldı | Görev grupları, uzak savaş |

### Ekonomi, madencilik, ticaret

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 22 | Madencilik elle → otomatik | MVP | Yapıldı | Filo kazı görevi |
| 71, 251 | Modüle bağlı farklı kazı yöntemleri | MVP | Kısmen | Kazı lazeri; gaz bulutu kazısı/farklı yöntem efekti yok |
| 365 | Lazer + parçacık toplama + kargo kararı | MVP | Yapıldı |  |
| 23, 113 | Kaynak zinciri (MVP 12-15 kaynak, 2-3 zincir) | MVP | Yapıldı | 33 mal, kısa zincirler; 1.0 hedefi 30+ derin zincir değil |
| 24 | Yerel arz-talep + olay fiyatları | MVP | Yapıldı |  |
| 59 | Tek para | MVP | Yapıldı |  |
| 72 | Kargo modülleri | MVP | Yapıldı |  |
| 79, 191 | Ticaret rotaları + NPC ticaret simi | MVP | Kısmen | NPC tüccarlar + filo ticaret görevi; sistemler arası NPC akışı basit |
| 143, 412 | Yasak mal + devriye taraması | MVP | Yapıldı | Contraband, Law |
| 145 | Riskli gizli kaçakçılık rotaları | 1.0 | Yok |  |
| 342, 343 | Maaş, ödenmezse moral + firar | MVP | Yapıldı |  |
| 56 | Yataklar tükenir, yavaş yenilenir | MVP | Yok | Kodda bulunamadı |
| 189, 192 | Bölgesel fiyat şokları, rota güvenliği fiyatı etkiler | 1.0 | Yok |  |
| 114, 115 | Tüketim (gıda/su), yaşam desteği | 1.0 | Yok | Koloniye bağlı |
| 104 | İstasyon üretimi eşik kurallarıyla | MVP | Kısmen | NPC istasyonları üretir; oyuncunun kuralı yok |
| 276, 277 | Ticaret trend grafiği, üretim akış diyagramı | MVP | Yok | Fiyat defteri var, grafik yok |

### İstasyonlar, koloniler, oyuncu gücü

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 30, 32 | İlerleme: kaptan → istasyon ağı → cumhuriyet | MVP | Yok | Oyunun büyük omurgası; şu an kaptan + filo aşaması var |
| 25, 26, 227 | Oyuncunun modüler istasyon ağı | MVP | Yok | Yalnız maden karakolları (5, seviyeli) |
| 322, 70(iş) | İstasyon seviyeleri, görünüm değişir | MVP | Yapıldı | 4 seviye, ticaretle büyür |
| 183, 369 | Savunma yapıları (kule) | MVP | Yapıldı | İstasyon başına 3 kule |
| 116, 117, 320 | İstasyon baskınları: yakınsan savun, değilse oto | MVP | Yapıldı |  |
| 57, 58, 367, 368 | Koloniler + nüfus grupları | MVP | Yok |  |
| 321, 263 | Koloni görseli (gezegen + yörünge yapıları) | MVP | Yok |  |
| 30, 31, 204 | Oyuncu cumhuriyeti + politikalar + adı/sembolü | 1.0 | Yok |  |
| 319 | İstasyon/koloni yönetimi listesi | MVP | Yok |  |
| 137, 138 | Menüyle iniş, yüzey kaynağı | 1.0 | Yok | Gezegen taraması + veri satışı var |

### Galaksi ve keşif

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 6, 153, 354 | Prosedürel galaksi: seed + boyut + yoğunluk | MVP | Yapıldı |  |
| 197 | Varsayılan 300-500 sistem (MVP 20-30) | MVP | Yapıldı | MVP: 24 sistem, en çok 40 |
| 198, 199 | Sabit çekirdek + prosedürel geri kalan | MVP | Kısmen | Başkentler sabit kurallı; elle çekirdek harita yok |
| 28, 29 | Atlama kapıları, cumhuriyet kontrolü, kapı kapatma | MVP | Yapıldı | GateClosure |
| 27, 327 | Kademeli keşif, sis, belirsiz ipuçları | MVP | Yapıldı | Söylenti, sinyal |
| 184, 185, 336 | Rota + kapı ağıyla hızlı seyahat, otopilot yok | MVP | Yapıldı |  |
| 355 | Yakın tam / uzak özet sim | MVP | Yapıldı |  |
| 362, 363 | 3-8 gezegen, tip + rastgele özellik | MVP | Kısmen | 3-8 gezegen var; rastgele özellik yalnız tarama zenginliği |
| 136, 314 | 3-4 uzay tehlikesi | MVP | Yapıldı | Radyasyon, manyetik fırtına, bulutsu türleri |
| 196, 267 | Yıldız türü ve bulutsu etkileri | MVP | Yapıldı |  |
| 140, 356, 357 | Kalıntılar, kadim parçalar, sabit mega yapılar | MVP | Yapıldı | 2 mega yapı, 8 parça |
| 364 | Tarama: modül + süre | MVP | Yapıldı | Sistem, gezegen, sensör taraması |
| 121, 335 | Keşifle açılan ansiklopedi | MVP | Yapıldı |  |
| 141 | Keşfedilenlere ad verme | 1.0 | Yok | Yalnız gemiye ad |
| 83, 181, 182, 330 | Enkaz kalır, kurtarılır, kayıp kargo enkazda | MVP | Yapıldı | Salvage, wrecks |
| 146 | Savaş sisi + gizlenme/EW | 1.0 | Kısmen | ECM ve toz bulutu; tam gizlenme yok |
| — | Benzersiz olaylar + ödül parçaları (kullanıcı 13.12) | MVP | Yapıldı | 30 olay |

### Diplomasi ve siyaset

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 91 | 2 büyük + 2 küçük güç | MVP | Yapıldı |  |
| 13, 41 | Güçler arası ilişki + zincirleme etki | MVP | Yapıldı |  |
| 111, 112 | Güç başına itibar + genel ün | MVP | Yapıldı |  |
| 49, 358, 359 | Casusluk: bilgi + sabotaj | MVP | Yapıldı | Espionage |
| 144, 410 | Aranma, ceza | MVP | Yapıldı |  |
| 48 | Kademeli diplomasi eylemleri | MVP | Kısmen | Geçiş izni, teknoloji alımı; elçi/antlaşma ekranı yok |
| 127, 128 | Taraf tutma, paralı askerlik sözleşmeleri | MVP | Kısmen | Sözleşmeler, cepheler; cumhuriyetler arası savaşta taraf yok |
| 73 | Korsanlar liderli, diplomasili fraksiyon | MVP | Kısmen | Teslim/fidye, liderler; korsanla anlaşma yok |
| 93 | Değişen liderler | 1.0 | Yok |  |
| 125, 126 | YZ güçler büyür, birbirleriyle savaşır | 1.0 | Yok | Yalnız korsan-cumhuriyet cepheleri |
| 105, 106, 175 | Toprak sahipliği değişir, yıkılan güç | 1.0 | Yok |  |
| 129 | Vasal/koruma anlaşması | 1.0 | Yok |  |
| 274, 275 | Haritada ilişki ağı | MVP | Yok | Harita tehlike kipi var, ilişki kipi yok |
| 150 | Teknoloji satın al/çal | MVP | Kısmen | Satın alma var; çalma yok (tersine müh. eklendi) |

### Türler, kaptan, mürettebat, araştırma

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 36, 76 | MVP 2 tür (1 ortak, 1 gizem) | MVP | Yapıldı | Orun, Ash |
| 180 | Tür başına ilk temas sahnesi | MVP | Kısmen | Temas olayı var, sahne/portre yok |
| 179 | Dil bariyeri | 1.0 | Yok |  |
| 77, 78 | Tür kuralları veri tabanlı ortak altyapı | MVP | Kısmen | Species.cs kodda; veri dosyası yok |
| 44, 45 | Subaylar + mürettebat rolleri | MVP | Yapıldı | 4 rol |
| 46, 47, 286 | Subay seviye + yetenek ağacı + bağ/moral | MVP | Kısmen | Seviye/deneyim var; ağaç ve bağ yok |
| 341 | Mürettebat havuzu türe/bölgeye göre | MVP | Kısmen | İstasyon havuzu; Orun adayı nadir bölgede |
| 329 | Kurtarma görevi | MVP | Yapıldı |  |
| 132 | Kaptan seviyesi + pasif bonus | MVP | Yapıldı |  |
| 131, 291 | Kaptan oluşturma: portre + ad + geçmiş | MVP | Kısmen | Senaryo seçimi var; portre/ad seçimi yok |
| 186-188 | Yaşlanma + varis | Sonra | Yok | MVP kapalı kararı |
| 328, 465 | Gemi kaybı: kapsül, bedel, temel gemi | MVP | Yapıldı |  |
| 148, 151, 152 | Teknoloji çağları + laboratuvar + araştırma | MVP | Yapıldı | 38 teknoloji, 5 çağ (MVP 2 çağdı) |

### Hikâye ve anlatı

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 350 | Ana hedef kademeli açılır | MVP | Yapıldı | Story.cs, Sessiz Kapı |
| 351 | 2-3 son | MVP | Yapıldı | 3 son |
| 84, 85, 272 | Portreli, seçimli diyaloglar | MVP | Kısmen | Yalnız ana hikâye seçim ekranı; genel diyalog sistemi yok |
| 273 | Harf harf yazı + tür sesleri | MVP | Yok |  |
| 86, 87 | Sistemik yan görevler + elle zincirler | MVP | Yapıldı | Sözleşmeler + benzersiz olay zincirleri |
| 102 | Sabit elçiler | 1.0 | Yok |  |
| 202, 352 | Miras aktarımı | MVP | Yapıldı | legacy.json |
| 174 | Birkaç kalıcı büyük seçim, önce uyarı | MVP | Kısmen | Yalnız son seçimi |

### Arayüz ve kullanım

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 39, 40, 387 | Katmanlı harita kipleri (ekonomi/siyaset/filo) | MVP | Kısmen | Tehlike kipi + işaretler; ekonomi/siyaset kipi yok |
| 243, 209, 331 | HUD ölçek/taşıma, UI ölçeği, ultrawide | MVP | Kısmen | UI ölçeği var; panel taşıma yok |
| 159, 271, 391 | Öncelikli bildirimler + geçmiş | MVP | Yapıldı |  |
| 253, 452 | Zoom'a göre etiketler | MVP | Yapıldı |  |
| 254, 403 | Seçim halkası, rota, harita hedef işareti | MVP | Yapıldı |  |
| 255 | Menzil/tehdit tuşla | MVP | Kısmen | Ekran dışı tehdit okları; menzil gösterimi editörde |
| 262 | Yüzen hasar sayıları | MVP | Yok |  |
| 389 | Savaş göstergeleri aç/kapa | MVP | Yapıldı |  |
| 169, 305, 395 | Orta erişilebilirlik | MVP | Yapıldı | Renk körü işaretler, kontrast, sarsıntı kapatma |
| 168, 333 | Fotoğraf modu | MVP | Yapıldı | F10 |
| 401 | Kariyer özeti | MVP | Yapıldı |  |
| 231, 361, 459 | Canlı ana menü + logo + son gemi | MVP | Yapıldı |  |
| 397 | Yükleme ekranında ipucu | MVP | Yapıldı | 71 ipucu |
| 110, 398 | Ayarlar + VFX kalitesi | MVP | Yapıldı |  |
| 402 | Kanal mikseri | MVP | Yapıldı |  |
| 290 | Kısa atlanabilir intro | MVP | Yok |  |
| 287, 438 | Teknoloji ağacı arayüzü | MVP | Yapıldı | F2 |
| 288 | Ansiklopedi kitap görünümü | MVP | Kısmen | Kodeks ekranı; kitap görünümü değil |
| — | Eylem çubuğu, F1 yardım, geri al (kullanıcı 13.12) | MVP | Yapıldı |  |

### Sanat ve görsel

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| 246, 302, 414, 415, 453 | Vektör kaynak → betikle PNG, normal, emisyon | MVP | Yapıldı | tools/artgen, ArtTool |
| 216, 429 | Parça başına hasar sprite'ı | MVP | Yapıldı |  |
| 218, 308, 427 | Silah efektleri (kullanıcı önceliği) | MVP | Yapıldı | Tier'e göre büyüyen mermiler |
| 220, 454, 455 | Motor izi, duman, kıvılcım | MVP | Yapıldı |  |
| 240, 428 | Sarsıntı + kırmızı kenar, kapatılabilir | MVP | Yapıldı |  |
| 225, 421 | Paralaks arka plan, yıldız rengi | MVP | Yapıldı |  |
| 265, 266, 436 | Kısa atlanabilir atlama sekansı | MVP | Yapıldı |  |
| 242, 418, 419 | Cumhuriyet/tür şekil dili | MVP | Yapıldı | Kehribar, Mavi, Korsan, Orun, Kül |
| 306 | Gövde aileleri (MVP 6-8) | MVP | Yapıldı | 15 gövde, S-XXL |
| 386 | Patlama parçalanır + enkaz | MVP | Yapıldı |  |
| 413, 417 | Normal map + yıldız ışığı, kontur shader | MVP | Kısmen | Kontur shader ve haritalar var; oyunda ışıklandırma sınırlı |
| 249, 422 | Katmanlı gezegen + dönen bulut | MVP | Kısmen |  |
| 264, 435 | Kapı aktif/pasif + halka animasyonu | MVP | Kısmen |  |
| 278, 424, 437 | El çizimi mal/arayüz ikonları | MVP | Kısmen | 25 ikon; üst çubuğa bağlı değil |
| 384, 385 | İtici + parça animasyonları (tween) | MVP | Kısmen |  |
| 416, 211 | Sıcak boyalı çizgi roman palet (son görünüm) | MVP | Kısmen | Sanat turu kullanıcı kararıyla bekliyor |
| 430, 300 | Yarım beden çizgi roman portreler | MVP | Yok | Koddan çizilen yer tutucu portreler |
| 420 | İstasyon iç portresi | MVP | Yok |  |
| 460 | Resimli kodeks kartları | MVP | Kısmen | Sprite'lardan otomatik |
| 449, 450 | Logo + kapsül taslağı | MVP | Yapıldı |  |
| 234, 461 | Dış sanatçı: portre + anahtar görsel | MVP | Yok | Bütçe/sanatçı yok |

### Ses ve müzik

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| — | Ses altyapısı + yer tutucu efektler | MVP | Yapıldı | AudioDirector, 37 betikle üretilmiş dosya |
| 41, 294, 445 | Katmanlı savaş müziği yoğunluğu | MVP | Yapıldı | Ortam/gerilim/savaş |
| 297 | Kaptan sessiz, metin | MVP | Yapıldı |  |
| 443, 446 | Gerçek müzik ve SFX (YZ + elle düzenleme) | MVP | Yok | Lisans kontrolü bekliyor |
| 293, 444 | Güç/tür müzik motifleri | MVP | Yok |  |
| 295 | Konuma göre ortam sesi | MVP | Yok |  |
| 258 | Türe özel motor sesi | MVP | Yok |  |
| 244, 296 | UI sesleri, stilize SFX | MVP | Kısmen | Yer tutucu |

### Teknik, platform, yayın hazırlığı

| Karar | Konu | Kapsam | Durum | Not |
|---|---|---|---|---|
| — | Godot 4.7 + C#, Windows (210) | MVP | Yapıldı |  |
| 43, 373 | TR + EN | MVP | Yapıldı | Eksik anahtar testi |
| 332 | Steam başarımları 50-80 | MVP | Kısmen | 80 başarım tanımlı; Steam'e bağlı değil (App ID yok) |
| 394, 206 | Steam Cloud | MVP | Kısmen | Kod hazır, Steamworks ayarı yok |
| 353 | Steam istatistikleri | MVP | Kısmen | Tablo var, bağlantı yok |
| 380 | İsteğe bağlı çökme raporu | MVP | Yapıldı | Yerel dosya |
| 379 | Oyun içi geri bildirim | MVP | Yapıldı | Yerel dosya |
| 375, 376 | Demo modu + kaydın tam sürümde sürmesi | MVP | Yapıldı |  |
| 124, 399 | Veri/sanat modları | 1.0 | Yok | Veri JSON'da ama mod yükleyici yok |
| 381 | Orta donanım performansı | MVP | Kısmen | Gerçek ekran kartında ölçülmedi |
| 208 | Konsol/hile başarımları kapatır | 1.0 | Yok |  |
| 439 | Git + LFS | MVP | Yapıldı | Yerel depo, uzak yok |
| 232, 448, 447 | Mağaza sayfası taslağı + YZ açıklaması | MVP | Kısmen | Taslak var; ad ve App ID yok |
