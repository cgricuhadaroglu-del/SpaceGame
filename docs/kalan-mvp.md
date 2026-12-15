# Kalan MVP işleri (v0.10 itibarıyla yazıldı, 12.12; 1-6. tur sonrası durum en altta)

Kaynak: GDD "Kapsam riski" tablosu ve "Tur sonu süzmesi → MVP ve demo" listesi (karar 462–463, onaylı). Her satır: GDD'nin MVP'de istediği → kodda şu an olan → kalan iş. Öncelik: **A** = çekirdek döngüyü ("kaz → sat → gemi al → riskli bölgeye aç", 30–60 dk) kanıtlamak için şart, **B** = demo için şart, **C** = demo öncesi cila.

## Oynanış

| # | GDD MVP | Şu an | Kalan | Öncelik |
|---|---|---|---|---|
| 1 | En çok 5 gemilik otomatik filo; görevler kaz/koru/saldır; 2 politika (risk, geri çekilme eşiği) | Tek gemi | Gemi satın alma (tersane), filo gemisi, görevler, politikalar, filo paneli | A |
| 2 | Savaş komutları: kendi gemi + grup seçimi/emir (346), geri çekilme emri (316–317) | Kendi gemi, sağ tık hedef | Grup emri, geri çekil | A (filoyla) |
| 3 | 12–15 kaynak, 2–3 kısa üretim zinciri; 1 asteroit kuşağı + 1 gaz bulutu | 4 mal, asteroit, 5 istasyon türü | 8–11 yeni mal, zincirler (istasyon girdisi→çıktısı), gaz bulutu kazısı | A |
| 4 | Lojistik: istasyonda ikmal (yakıt, mermi), filolar ikmale döner | Yok | Mermili silahlarda mermi, istasyonda ikmal; yakıt (varsayım: yok, kapı atlaması bedava) | B |
| 5 | Subaylar + basit mürettebat rolleri; maaş ve moral (342–343) | Yok | Mürettebat havuzu (istasyon), gemi başına mürettebat sayısı, maaş, ödenmezse moral/firar | B |
| 6 | Diplomasi: 2 büyük + 2 küçük güç; aralarında tavır, ittifak/düşmanlık zinciri, kapı açma-kapama | 2 cumhuriyet + korsan, oyuncu itibarı | 2 küçük güç, güçler arası ilişki tablosu, "birine yardım diğerini etkiler", kapı kapatma olayı, aranma (410) | B |
| 7 | 2 uzaylı türü (1 ortak, 1 gizem/tehdit), tek temas olayı, nadir kaynak bölgesi | Yok | Tür verisi, 1 temas sahnesi, nadir bölge | B |
| 8 | Macera: sis altında harita (var), 8–10 üretilmiş olay kartı | Sis var | Olay kartı sistemi + 8–10 kart | B |
| 9 | Gemi ele geçirme: yalnız korsan, etkisiz bırak + filoya kat/sat (408–409) | Yok | Etkisiz bırakma, ele geçirme, filoya/satışa | B |
| 10 | Rehberli açılış görevi (400), bağlamsal ipuçları (392), öncelikli bildirimler (391) | Yardım satırları, toast | Görev zinciri + ipucu sistemi | B |
| 11 | Tarama: modül + süre (364) | Yok | Tarama modülü, sistem/gezegen taraması | C |
| 12 | Madencilik: lazer + parçacık toplama + basit kargo seçimi (365) | Lazer, doğrudan ambara | Kopan parçacıkların toplanması | C |
| 13 | Eşik otomasyonu (345) | Yok | Filoyla birlikte: "ambar dolunca sat", "can %X altında dön" | B (filoyla) |
| 14 | Tek başlangıç senaryosu, kaçış kapsülü, temel gemi her dost istasyonda | Kapsül + yeni gemi var | Temel gemi "ücretsiz" kuralı kodda bedelsiz; yeni gemi bedeli (328) yok | C |
| 15 | Silah 5–6, 2 zırh türü; gövde 6–8 | 3 silah (top, lazer, taret), 1 zırh, 2 gövde | 2–3 silah (füze vb.), 1 zırh türü, 4–6 gövde | B |

## Görsel ve arayüz

| # | GDD MVP | Şu an | Kalan | Öncelik |
|---|---|---|---|---|
| 16 | Ana menü: canlı galaksi arka planı + logo + son gemi (361, 459) | Doğrudan oyun açılıyor, Esc menüsü | Ana menü sahnesi | B |
| 17 | Tuş atama (383), UI ölçeği (var) | Tuşlar kodda sabit | Eylem tabanlı giriş + atama ekranı | B |
| 18 | Orta düzey erişilebilirlik: renk körü paletleri + yüksek kontrast (305, 395), sarsıntı kapatma (428) | Yok | Ayarlar + uygulama | B |
| 19 | Kamera sarsıntısı + kırmızı kenar (428) | Yok | Efekt + ayar | C |
| 20 | Zoom'a göre etiketler (452), kısa UI geçişleri (451) | Kısmen | Cila | C |
| 21 | 6–8 gövde ailesi, ortak hasar katmanı | 2 gövde, hasar katmanı var | 4–6 gövde çizimi | B |

## Ses

| # | GDD MVP | Şu an | Kalan | Öncelik |
|---|---|---|---|---|
| 22 | Temel müzik seti + katmanlı savaş müziği (443–445), kanal mikseri (402), stilize SFX (296) | **Hiç ses yok** | Ses altyapısı (veri tabanlı ses kimlikleri, kanallar), yer tutucu SFX, mikser ayarı; müzik sonra (YZ müzik lisans kontrolü, 446) | A (altyapı) |

## Yayın / teknik

| # | GDD MVP | Şu an | Kalan | Öncelik |
|---|---|---|---|---|
| 23 | Steam Cloud + otomatik yedek (394), kayıt sürümleme (376) | Kayıt sürümlü, yerel | Steam entegrasyonu (GodotSteam) demo öncesi | C |
| 24 | İsteğe bağlı çökme raporu (380), oyun içi geri bildirim (379) | Yok | Demo öncesi | C |
| 25 | TR + EN (373) | Tüm metinler iki dilde | Kontrol: eksik anahtar testi | C |

## Kapsam planıyla çelişen / dikkat

- **Galaksi 24 sistem** varsayılanı GDD'nin 20–30 aralığında; yeni oyun ekranındaki 40 seçeneği MVP'nin üstünde (zararsız, deneme için).
- **Ansiklopedi** GDD'de 1.0'a yazılmıştı (kodeks kartları, 460), dikey dilimden sonra MVP-1'e erken girdi. Kart sanatı mevcut sprite'lardan otomatik, GDD'nin MVP önerisiyle uyumlu.
- **Korsan avı + teslimat sözleşmeleri** GDD'de "görev şablonları" (323) olarak 1.0 tablosundaydı; basit hali MVP'ye alındı.
- **Kaybedilen kargo enkazda kalır** (330) uygulandı; GDD MVP satırı "kargo kaybı" diyordu, yani daha yumuşak. Kart gerekirse kapatılabilir.

## Üstlenilen görevler, 1. tur (12.12; kullanıcı: "en az 10 görev") — HEPSİ BİTTİ (v0.11)

1. Filo: tersane, en çok 5 gemi, kaz/koru/saldır görevleri, risk ve geri çekilme politikası (#1, #2, #13)
2. Mermi ve istasyonda ikmal (#4)
3. Ses altyapısı, yer tutucu efektler, kanal mikseri (#22)
4. Kamera sarsıntısı ve kırmızı kenar, kapatılabilir (#19)
5. Erişilebilirlik: renk körü dostu dost/düşman işaretleri, yüksek kontrast (#18)
6. Tuş atama ekranı (#17)
7. Yeni mallar ve kısa üretim zincirleri (#3)
8. Mürettebat: işe alım, maaş, moral (#5)
9. Diplomasi: güçler arası ilişki ve aranma (#6)
10. Olay kartları, 8-10 adet (#8)
11. Korsan gemisi ele geçirme (#9)
12. TR/EN eksik metin testi (#25)

## Üstlenilen görevler, 2. tur (12.12; kullanıcı: "işin bitince bir 10 görev daha al", 17:27Z "20 görev daha al" → 20 göreve çıktı) — HEPSİ BİTTİ (v0.12, 178 test)

13. Grup emri ve geri çekilme: filoya tek tuşla "hepsi geri çekil / hepsi bana katıl", eşik otomasyonu (#2, #13)
14. Yeni silahlar ve zırh: füze rampası, şarapnel topu, reaktif zırh (#15)
15. İki yeni gövde: korvet ve yük gemisi, iki şekil dilinde çizim (#21)
16. Rehberli açılış görevi: adım adım hedef + haritada işaret (#10, karar 400/403)
17. Bağlamsal ipuçları: ilk kez olan durumlarda kısa ipucu, kapatılabilir (#10, karar 392)
18. Ana menü: canlı arka plan, logo, son gemi; Devam / Yeni oyun / Ayarlar / Çıkış (#16)
19. İki küçük güç: galakside birkaç sistem, ilişki tablosunda yer (#6)
20. Uzaylı türleri: 2 tür verisi, 1 temas olayı, nadir kaynak bölgesi (#7)
21. Tarama: tarama modülü + süre, sistem taraması gizli enkaz/kaynak gösterir (#11)
22. Madencilikte kopan parçaların toplanması (#12)
23. Gemi kaybı bedeli ve dost istasyonda bedava temel gemi kuralı (#14, karar 328/465)
24. Zoom'a göre etiketler ve kısa arayüz geçişleri (#20, karar 451/452)
25. Savaş sonrası kısa özet paneli (karar 390)
26. Kariyer özeti ekranı (karar 401)
27. Galaksi haritasında rota planlama (seçilen sisteme en kısa kapı yolu, hedef işareti; karar 403)
28. Yüklemede "sen yokken" kısa özeti (karar 344)
29. Dönen otomatik yedek kayıtlar (karar 394)
30. Fotoğraf modu: arayüzü gizle, serbest kamera, ekran görüntüsü (karar 333)
31. Şablon dosyası içe/dışa aktarma + gemi kartı görseli (karar 338/396)
32. Gemi adı, boya ve amblem (karar 370)

## 2. tur: uygulama notları ve varsayımlar (v0.12)

Her görev ayrı commit ve test; görsel kontrol bulutta (ekran görüntüleri indirmeler/sanat/oyun-*.png).

- **13 Grup emri:** R hepsi geri çekil, V hepsi bana katıl; eşik otomasyonu = "ambar dolunca istasyonda sat", "can eşiğinde dön" (filo panelinde). Kural düzenleyici yok (karar: sonra).
- **14 Silahlar:** füze rampası (güdümlü, patlayıcı), şarapnel topu (saçma), reaktif zırh (patlayıcıya dayanıklı). Patlayıcı çarpanları kalkan 0,6 / zırh 1,4 / gövde 1,2 (varsayım, denge testi gerek).
- **15 Gövdeler:** korvet 8×5, yük gemisi 11×6; artık 5 gövde (GDD MVP 6–8 → 1–3 eksik). İki şekil dilinde çizildi.
- **16 Rehber:** 6 adım (ayrıl, 5 kaz, 5 sat, sözleşme al, sistem değiştir, korsan yen), adım başı 50 ¢, sonda 300 ¢; atlanabilir. Her yeni oyunda açılır.
- **17 İpuçları:** 12 bağlamsal ipucu, ayarlardan kapatılır, görülenler hatırlanır.
- **18 Ana menü:** canlı (duraklı) dünya arka planı, logo, son gemi satırı. Logo yer tutucu yazı.
- **19 Küçük güçler:** Serbest Liman Birliği ve Derin Maden Loncası; büyük güçlerden sonra, başkentlerine yakın 1–2 sistem. Cumhuriyet kurallarıyla çalışırlar (varsayım). Üretici değişti: **aynı seed'de başlangıç sistemi ve istasyonlar farklı olabilir, eski kayıtlar farklı açılır.**
- **20 Uzaylılar:** Orun (ortak, durak + takas), Ash (gizem, yalnız iz ve olay); nadir bölge cumhuriyetlerden uzak sahipsiz bir sistemde, boşluk kırığı malı. Olay metinleri sade (karar 371).
- **21 Tarama:** Z basılı tut, yavaşken; tarayıcı parçası 8 sn, parçasız köprü algılayıcısıyla 24 sn (varsayım: temel gemiye parça eklemedik, ShipBuilder testleri ve mürettebat sayısı bozulmasın diye). Tarama 2 kapı ötesini haritaya ekler, sisteme göre sabit %60 zula şansı, veri 120 ¢.
- **22 Kopan parçalar:** her 5 birim kazıda kayanın yanına 2 birimlik parça savrulur, 45 sn durur, yanından geçince toplanır; cevherde %30 kristal şansı.
- **23 Gemi kaybı:** kapsül en yakın DOST istasyona (korsan sistemi ve seni geri çeviren cumhuriyet sayılmaz). Fiyatın yarısı paran varsa aynı gemi otomatik yeniden yapılır, yoksa bedava temel gemi. Tayfanın dörtte biri kaybolur (kurtarma görevi, karar 329, sonra). Varsayım: otomatik yeniden yapımı kapatma seçeneği yok.
- **24 Etiketler/geçişler:** yazılar her yakınlıkta aynı boyda; ortadan itibaren maden alanı malları, uzakta sistem adı. Paneller 0,15 sn solup büyüyerek açılır (sarsıntı kapalıysa yalnız solma). Bildirimler artık üst üste binmiyor, alt alta diziliyor.
- **25 Savaş özeti:** korsan 90 m içine girince başlar, 5 sn sakinlikte biter; süre, yok edilen, verilen/alınan hasar, mermi, ödül, kayıp parça/filo. Yakından geçen ve hiç hasar olmayan karşılaşmada kart çıkmaz.
- **26 Kariyer:** Esc > Kariyer; 17 sayaç + ün unvanı (Çaylak → Kapıların efsanesi, puan formülü varsayım). Sayaçlar kayıtta.
- **27 Rota:** haritada sisteme tıkla > Rota çiz; yalnız gezilmiş sistemlerin kapılarından geçer, sıradaki kapıya ekran oku, varınca kalkar. Otomatik pilot yok (karar 336).
- **28 Kaldığın yer:** yüklemede kart: konum, gemi, kredi/borç, sözleşmeler, rota, aranma, son iki olay, oynanan süre.
- **29 Yedekler:** user://saves/backups; elle kayıt her seferinde, otomatik en çok 10 dk'da bir, türüne göre 5 yedek; Esc > Yedekler'den yüklenir. Steam Cloud yayında.
- **30 Fotoğraf modu:** F10; arayüz gizli, oyun duraklı, WASD/tekerlek, Enter/Boşluk ile user://screenshots altına PNG.
- **31 Paylaşım:** atölyede Dışa aktar (user://exports/<ad>.uzay-ship.json + gemi kartı PNG), İçe aktar (dosya seçici). Bilinmeyen parça/gövde ve NPC gövdeleri reddedilir. Windows dosya seçicisi bulutta denenemedi.
- **32 Kişiselleştirme:** istasyon > Hizmetler'in en altında ad, 8 boya, 8 amblem; ücretsiz. Boya gövdeyi renklendirir, oyuncu halkası boya renginde, ad geminin altında.

Genel varsayımlar: sesler betikle üretilmiş yer tutucu; yardım satırları varsayılan tuşları gösterir (atama değişse de); ana menüdeki dünya duraklı.

## Kalan işler (v0.12 sonrası)

Kodda kalan MVP işleri (öneri sırası):
1. **Elle oynama ve denge:** hiçbir şey Windows'ta elle denenmedi. Uçuş hissi, korsan zorluğu, fiyatlar, yeni silah çarpanları, gemi kaybı bedeli.
2. 1–3 gövde daha (GDD 6–8) ve gövde başına uygun hazır tasarımlar.
3. Subaylar (portreli kilit karakterler, karar 300/430) — mürettebat şu an yalnız sayı.
4. Kapı kapatma olayı ve "ittifak zinciri" (diplomasi #6'nın kalan kısmı).
5. Kurtarma görevi: kaybolan tayfa/subay (karar 329).
6. Steam: GodotSteam, Steam Cloud, başarımlar (50–80, karar 332), isteğe bağlı çökme raporu, oyun içi geri bildirim.
7. Gerçek müzik/ses (YZ lisans kontrolü, karar 446–447) ve dış sanatçıdan portre/anahtar görsel (karar 431/461).
8. Demo paketi: küçük galaksi, ilk tür, demo kaydının tam sürüme geçmesi (karar 375–376).
9. Oyuncu başlangıç gemisinin şekil dili kararı (açık kart: Kehribar önerildi).


## Üstlenilen görevler, 3. tur (12.12 18:57Z; kullanıcı: "gayet güzel gidiyor 20 görev daha al ve devam") — HEPSİ BİTTİ (v0.13, 214 test)

33. Zorluk: hazır ayarlar + özel çarpanlar (karar 334/393)
34. Başlangıç senaryoları: tüccar, madenci, paralı asker (karar 339)
35. Fırkateyn gövdesi (ağır savaş) + hazır tasarım
36. Madenci gövdesi + hazır tasarım
37. Subaylar: 3 rol (pilot, topçu, mühendis), istasyonda işe alım, etki, maaş
38. Subay portreleri (yer tutucu, çizim üretici)
39. Kurtarma görevi: gemi kaybında kaybolan tayfa (karar 329)
40. Kapı kapatma olayı (diplomasi)
41. İttifak zinciri: bir güce yardım, müttefiklerini sevindirir, rakiplerini kızdırır
42. Başarımlar: 25 başarım + liste ekranı (karar 332)
43. Bildirim geçmişi paneli (karar 391)
44. Hasara göre duman ve kıvılcım (karar 455)
45. Sönen motor izi (karar 454)
46. Bulutsu: görsel + hafif etki (karar 458)
47. Atlama/yükleme sırasında ipucu (karar 397)
48. Oyun içi geri bildirim formu (karar 379)
49. İsteğe bağlı çökme raporu, yalnız yerel dosya (karar 380)
50. Demo modu: küçük galaksi, sınırlar (karar 375)
51. Denge raporu aracı (başsız simülasyon, sayılar)
52. Bilinen fiyatlar tablosu (son görülen istasyon fiyatları)

## 3. tur: uygulama notları ve varsayımlar (v0.13)

- **33 Zorluk:** Kolay / Normal / Zor + Özel (5 çarpan: düşman hasarı, korsan sıklığı, gelir, yeniden yapım payı, başlangıç kredisi). Sayılar tahmin; denge raporunda tablo var.
- **34 Senaryolar:** Genç pilot (rehberli), Tüccar (yük gemisi, ×2,5 kredi, teslimat sözleşmesi), Madenci (maden gemisi, ×0,5 kredi), Paralı asker (korvet, av sözleşmesi). Rehberli görev yalnız Genç pilotta.
- **35-36 Gövdeler:** Fırkateyn 10×6 (ağır savaş, `heavy_frigate`), Madenci 9×7 (`deep_miner`, 2 kazı lazeri + tarayıcı). Üç şekil dilinde sanat (Kehribar, Mavi, Korsan). İkisi de tersanede satılır.
- **37-38 Subaylar:** Rol başına bir subay; seviye 1-3, seviye başına %6 etki (pilot itki/dönüş, topçu hasar, mühendis kalkan yenilenmesi ×2 ve onarım indirimi). İşe alma 500 ¢ × seviye, maaş 8 ¢ × seviye/gün. İstasyonda günde 2 aday; nadir bölgede biri Orun. Portreler koddan çizilen yer tutucu (12 çeşit); dış sanatçının portreleri gelince aynı numaralarla PNG'ye geçilecek.
- **39 Kurtarma:** Gemi kaybında her subay %50 olasılıkla kapsülde kalır, kaybedilen tayfanın yarısı da. Sinyal süresiz bekler (karar 360: katı süre yok). Yanında yavaşlayınca herkes döner; rolü dolu subay teşekkür parası bırakıp ayrılır.
- **40 Kapı mühürleme:** Olay kartı; yalnız en az 2 kapılı cumhuriyet sisteminde, 5 dakika, ilişkisi en kötü komşuya giden kapı (dönüş kapısı da). Sahibiyle 40+ itibar geçiş izni verir. Hızlı atlama kapalı kapıdan geçmez.
- **41 İttifak zinciri:** Yardımın yarısı ilişki oranıyla dostlara eklenir (önceden yalnız rakiplerden düşüyordu). Tek halka.
- **42 Başarımlar:** 25 başarım, Steam adı ACH_<KİMLİK>. Liste Esc > Başarımlar. Steam bağlantısı (GodotSteam) henüz yok.
- **43 Bildirimler:** N tuşu; oturumluk 60 satır, kayda girmez. Önemliler (kayıp, olay, başarım, mühür, kurtarma) turuncu işaretli.
- **44-45 Parçacıklar:** Gövde %65 altı duman, %35 altı kıvılcım, kopan parça yerinden tüter; motor izi turuncudan maviye söner. VFX kalite ayarı henüz yok (üst sınır 1600 parçacık).
- **46 Bulutsu:** Sistemlerin ~%33'ü (başlangıç hariç). İyon: kalkan dolmaz. Toz: hız %25 düşer, korsanlar yarı menzilden fark eder. Haritada renkli sis.
- **47 İpuçları:** Atlama ekranında 18 ipucu sırayla.
- **48-49 Raporlar:** Geri bildirim formu ve hata raporu yalnız yerel dosya (user://reports, Windows'ta %APPDATA%/Godot/app_userdata/Uzay/reports). Hata raporu ayarı varsayılan kapalı (Ayarlar > Erişilebilirlik). Hiçbir şey ağa gitmez.
- **50 Demo:** "Windows Demo" export ön ayarı (özellik etiketi demo). 12 sistem, 4 gemi (kaşif, maden gemisi, yük gemisi, korvet), 2 senaryo. Demo kaydı tam sürümde sınırsız devam eder.
- **51 Denge raporu:** `dotnet run --project tools/Uzay.Balance` → docs/denge-raporu.md. İlk bulgular aşağıda.
- **52 Fiyat defteri:** Kenetliyken 5 sn'de bir istasyon fiyatları yazılır; İstasyon > Fiyat defteri sekmesi + Mallar sekmesinde "bilinen en iyi satış" sütunu.

### Denge raporundan ilk bulgular (karar senin, değiştirmedim)
- Başlangıç gemisi (hafif kaşif) yapay zekâ düellosunda tek korsan akıncısına 10'da 10 yeniliyor (akıncının gövdesi daha kalın: 235'e 185). Elle oynayan oyuncu kaçabilir ama ilk savaş sert olabilir.
- Derin madenci savaşta korvet kadar güçlü (2 top + zırh). Madenci kimliği için topları azaltmak düşünülebilir.
- Kazı hızlı: bir lazer saniyede 1,5 birim, kaşifin ambarı 7 sn'de doluyor. Kazı geliri ambar boyutu ve yol süresiyle sınırlı.
- En kârlı ticaret: makine ve kaçak mal (20 birimde ~4.700-4.900 ¢), en zayıf: buz ve gaz (~110 ¢).

## Kalan işler (v0.13 sonrası)

1. **Elle oynama ve denge:** hâlâ hiçbir şey Windows'ta elle denenmedi. Denge raporundaki bulgular karar bekliyor.
2. Steam: GodotSteam, Steam Cloud, başarımların Steam'e bağlanması, mağaza sayfası.
3. VFX kalite ayarı (karar 398) ve parçacık sınırının ayara bağlanması.
4. Gerçek müzik/ses (YZ lisans kontrolü, karar 446-447) ve dış sanatçıdan portre/anahtar görsel (karar 431/461).
5. Kalan gövdeler (GDD 6-8 MVP; şu an 6 oyuncu gövdesi) ve ikinci tür.
6. Kurtarma için korsanların sinyali bulması / süre (şu an süresiz, güvenli).
7. Oyuncu başlangıç gemisinin şekil dili kararı (açık kart: Kehribar önerildi).

## Üstlenilen görevler, 4. tur (13.12 06:06Z; kullanıcı: "Bir 20 görev daha devam edelim") — HEPSİ BİTTİ (v0.14, 247 test)

53. Denge: Hafif Kaşif'e zırh plakası (artık 1 akıncıyı 10'da 7 yeniyor, 2 akıncıya yeniliyor). Denge aracında oyuncu gemisi %25'te etkisiz kalmıyordu → düzeltildi.
54. Denge: Derin Madenci'nin topu kaldırıldı (DPS 60 → 30; 3 akıncıya 10'da 5).
55. Denge: madencilik lazeri 1,5 → 1,0 birim/sn.
56. Efekt kalitesi ayarı (düşük/orta/yüksek; parçacık oranı ve üst sınır) (karar 398).
57. Kurtarma sinyali korunuyor: sisteme girince sinyalin yanında 1-3 korsan (bir kez).
58-60. Kadim parçalar: 5 yazıtlı kapı + kalıntılar, 8 parçalık dizi, "Sessiz Kapı" (5. parçada haritada görünür, 8'de uyanır), 2 mega yapı (Kırık Halka: kazı ×1,5; Güneş Kafesi: kalkan dolumu ×1,5), "Kadim parçalar" sayfası (kararlar 350, 356, 357).
61. Tehlike bölgeleri: radyasyon (kalkan, sonra gövde aşınır; %15 altına indirmez), manyetik fırtına (dönen itme) (karar 314/366).
62-63. Savunma kuleleri (istasyon başına en çok 3) ve istasyon baskınları: yakındaysan savunursun (120 sn), uzaktaysan kule sayısına göre otomatik sonuç (kararlar 320, 369).
64. Casusluk: bilgi (sistemi aç + fiyatlar) ve sabotaj (bir malın stoğu %10'a); yakalanırsa itibar −15 (kararlar 358-359).
65. Miras: her kariyerin en iyi puanı user://legacy.json'da; yeni oyunda isteğe bağlı başlangıç kredisi + itibar (karar 352).
66. Takvim (yıl 412'den, 100 günlük yıl) ve sözleşmelerde acele teslim primi +%25 (karar 360).
67. Başarımlar 25 → 50 (karar 332).
68. Ansiklopedi: gövde ve tayfa kartları (84 kart) (karar 335).
69. Eğitim rehberi: portreli liman şefi Derya Tan (karar 298).
70. İstasyon seviyeleri: ticaretle büyür (4 seviye), üretim hızlanır, görünümü değişir (halka, iskele kolları, fener) (karar 322).
71. Platform katmanı: IPlatform + NullPlatform + GodotSteam bağdaştırıcısı; başarım/istatistik eşitleme; docs/steam/ tabloları (karar 353, 394).
72. 500 birim performans ölçümü + uzamsal ızgara (docs/performans.md).

## 4. tur: uygulama notları ve varsayımlar (v0.14)

- Denge değişiklikleri (53-55) makul varsayımla yapıldı; denge-raporu.md yeniden üretildi. Kullanıcı elle oynayınca yeniden bakılmalı.
- Kadim parçalar: sayılar (okuma 4 sn, menzil 16, kalıntı ödülü 500 × gelir çarpanı, kalıntı olasılığı %18) varsayım. Ana hedefin tam açıklaması (karar 350) hâlâ yazılmadı; "uyanmış kapı" şimdilik yalnız başarım ve görsel.
- Tehlikeler: sistemlerin %25'inde; uyarı yok (karar 314), yalnız HUD satırı. Radyasyon gövdeyi %15'in altına indirmez (öldürücü değil, varsayım).
- Kuleler: fiyat 1500 × (n+1); otomatik savunma şansı 0,3 + 0,2 × kule (en çok 0,9); kayıp baskında stoğun %30'u gider. Kule kurulum/yıkım görseli basit.
- Casusluk: bilgi 600 ¢ (%15 yakalanma), sabotaj 1200 ¢ (%35); bir gün (300 sn) sürer; aynı anda 2 görev. Ajan kaybı ayrı birim değil (varsayım).
- Miras: kredi = 2 × en iyi puan (en çok 2000), itibar = puan/100 (en çok 10). Unvan/tasarım aktarımı yok.
- Takvim: 1 gün = 300 sn gerçek zaman (hız çarpanıyla). Geç teslim yine ödenir, yalnız prim kaçar (karar 360: katı süre yok).
- İstasyon seviyeleri: eşikler 150/500/1200 birim ticaret; seviye başına üretim +%25. Seviyeler küçülmez. Uzak sistemlerin özet adımında büyüme yok (yalnız oyuncu ticareti büyütür).
- Steam: GodotSteam eklentisi depoya eklenmedi (App ID yok). Eklenti kurulunca "Steam" tekili bulunur ve otomatik bağlanır. Steam Cloud için kod yok: Steamworks'te Auto-Cloud, kök "WinAppDataRoaming", yol "Godot/app_userdata/Uzay/saves" ve legacy.json olarak ayarlanacak. Başarım/istatistik adları docs/steam/*.csv.
- Performans: ölçüm yalnız simülasyon; çizim (Godot) ölçülmedi. 500 gemi ≈ 0,8 ms/kare.

## Kalan işler (v0.14 sonrası)

1. **Elle oynama:** hâlâ hiçbir şey Windows'ta elle denenmedi. Bu turdaki denge değişiklikleri dahil her şey ilk oyun notlarını bekliyor.
2. Steam: App ID, GodotSteam eklentisinin kurulması, Steamworks'e başarım/istatistik girişi, Auto-Cloud ayarı, mağaza sayfası (oyun adı kararı gerekli, karar 232/405).
3. Ana hedefin ve 2-3 sonun içeriği (kararlar 350-351): kadim parçalar zemini hazır, hikâye metni yok.
4. Gerçek müzik/ses ve dış sanatçıdan portre/anahtar görsel (kararlar 431, 446, 461).
5. Kalan gövdeler ve ikinci tür; başarımlar 50'den GDD hedefi 50-80'e (yeterli, isteğe bağlı).
6. Çizim performansı: 500 birimde Godot tarafı (MultiMesh) ölçülmeli.
7. Oyuncu başlangıç gemisinin şekil dili kararı (açık kart: Kehribar önerildi).

## Üstlenilen görevler, 5. tur (13.12 07:00Z; kullanıcı: "Bir 20 daha"; 07:16Z oyun notu: "gemiler çabuk ölüyor, sanat basit") — HEPSİ BİTTİ (v0.15, 262 test)

73. Rol tabanlı korsan YZ (karar 337): kuşatıcı, dalıcı, nişancı; odak ateşi (menzildeki en hasarlı hedef).
74. İki yeni korsan gemisi (Korsan Balyozu, Korsan Mızrakçısı); tehlike 2'de %25, 3+'te %45 karışım.
75. Muhrip gövdesi (12×5, 3 şekil dili) + Akın Muhribi tersanede.
76. Orun şekil dili (kristal dikenler) ve Orun bölgesinde Orun gemileri (karar 419).
77-80. Ana hedef zinciri (karar 350-351): Sessiz Kapı uyanınca Orun karakolu → Kül izi → kapıda karar. Üç son: mühürle (10 boşluk kırığı), Orun'a bırak (+30 Orun itibarı), aç (90 sn kapıyı tut). Son ekranı, kariyer satırı, 4 yeni başarım (54). Kül gölgeleri: uyanıştan sonra Sessiz Kapı'ya 2 atlama içindeki sistemlerde 240 sn'de bir baskın; enkaz bırakmaz, çift ödül.
81-82. Savaş dayanıklılığı (oyuncu notu): bütün mermi hasarı ×0,35 (combat.json damageScale), kalkan dolumu da aynı katla; keşif gövdesi 60 → 90. Denge raporuna yenilgide dayanma süresi eklendi.
83. Orun boşluk mızrağı: yalnız Orun karakolunda, Orun güveni 10 ister; güven orada ticaretle artar.
84. Müzikte üç yoğunluk: ortam, gerilim (düşman 260 birim içinde, baskın, kapı tutma), savaş.
85. Çizgi roman yazı logosu (Uzay + Kadim Kapılar, tools/artgen/logo.py), ana menüde.
86-87. Steam kapsül taslakları ve altyazılı mağaza görselleri (indirmeler/steam-kapsul, indirmeler/magaza-gorselleri); --clean bayrağı.
88. Mağaza sayfası taslağı (docs/steam/magaza.md): TR/EN açıklama, etiketler, gereksinim, YZ açıklaması.
89. Ekran dışı kırpma + --stress=N çizim testi (docs/performans.md).
90. Eski sürüm ve demo kaydı uyum testleri; 8 yeni yükleme ipucu (26).
91. Sanat yükseltme planı (Claude Doc: https://claude.ai/artifact/5i2LzP4pPUNf5dPwSQk2Qq).

## 5. tur: uygulama notları ve varsayımlar (v0.15)

- Hasar katı 0,35 seçildi: denge aracında savaşlar ~2-3 kat uzadı (keşif 1 akıncıyı ~10 sn'de yener, 2 akıncıya ~11 sn dayanır). Elle oyunla yeniden bakılmalı; tek sayı combat.json'da.
- Korsan rolleri tasarımdan türetilir (menzil ≥ 60 nişancı; gövde ≥ 150 ya da menzil < 30 dalıcı). Denge aracında oyuncu gemisi rol taktiği kullanmaz (kuşatıcı).
- Olay ve baskın korsanları hâlâ yalnız akıncı; çeşitler yalnız normal korsan çıkışında ve yuvada.
- Hikâye: Orun'un portresi yok (karar 434: kendi ifade dili, çizilecek); ObjectivePanel'de yalnız söz gösterilir. Son seçilince oyun serbest devam eder; kapı tutma kayıtta sürmez (yüklenince yeniden denenir).
- Kül gölgeleri keşif gövdesi + Kül stili; ayrı gövde yok.
- Mağaza görselleri bugünkü sanatla çekildi: sanat turu sonrası yeniden üretilmeli (betikler hazır). Kapsül boyutları yüklemeden önce Steamworks belgesinden doğrulanmalı.
- Çizim performansı bulutta yazılım çiziciyle ölçüldü, temsil etmez.
- Çeviri tuzağı düzeltildi: önceki paketlerde bazı yeni metinler ham anahtar olarak görünebiliyordu (eski .translation dosyaları); v0.14 paketi 13.12 07:05Z'de yeniden üretildi, v0.15 temiz.

## Kalan işler (v0.15 sonrası)

1. **Sanat turu** (oyuncu notu): plan belgesindeki 6 adım; önce arayüz sadeleştirme + başlangıç gemisi stil örneği (açık kart: şekil dili).
2. Elle oyun notları: yeni hasar katı, korsan rolleri, hikâye zinciri.
3. Steam: App ID, GodotSteam, Steamworks başarım/istatistik girişi, mağaza sayfası (ad kararı).
4. Gerçek müzik/ses (karar 446 lisans kontrolü), dış sanatçı (portre, anahtar görsel).
5. Çizim performansı gerçek ekran kartında; gerekirse MultiMesh.

## Üstlenilen görevler, 6. tur (13.12 08:21Z; kullanıcı: "mekaniklerle ilgili 20 madde daha"; sanat bekliyor, yalnız silah efektleri; keşif, filo ve keyifli büyük savaş öncelikli) — HEPSİ BİTTİ (v0.16, 281 test)

93. Güç dağılımı (E): dengeli / silah / kalkan / motor (GDD: basit savaş enerji dağılımı).
94. Korsan teslim olması (gövde %45 altı, bir kez zar), fidye (O), esirler: cumhuriyete teslim, tayfaya katma, serbest bırakma (I paneli).
95. Filo odak ateşi (U): filo oyuncunun hedefine saldırır.
96. Sahada onarım kiti (H, "repair_kit" malı; fabrika üretir, başlangıçta 2).
97. Korsan akın filoları (tehlike 1+ sistemde 6-10 dk'da bir, 4 + 2 × tehlike gemi) ve cumhuriyet devriyeleri (AiKind.Patrol, dost).
98. Kaptan seviyesi (kariyerden türetilir; satış +%1, onarım -%2 / seviye; 3. ve 6. seviyede filo sınırı +1).
99. Subay deneyimi: pilot uçarak, topçu isabetle, mühendis kalkan dolumu ve kitle yükselir (400 / 1200).
100. Filo dizilişleri: kama, sıra, halka (filo paneli).
101. Filo görevi: ticaret rotası (sistem içi en kârlı alış-satış, kredinin en çok %40'ı).
102. Filo görevi: istasyonu koru (110 birim).
103. Filo komutanı subayı: filo sınırı 1 + seviye, filo hasarı/kalkanı subay bonusu kadar.
104. Keşif emri: filo gemisi gezilmemiş komşuya gider, 90 sn + tehlike × 30 sn sonra rapor getirir (tehlike 2+ sistemde kayıp riski).
105. Kayıp filo gemisi haritada kırmızı çarpı (10 gün).
106. Amiral gemisini değiştir (istasyonda, filo paneli); özel tasarım kayıtta korunur.
107-108. Sensör taraması (Q, 30 sn): gizli sinyaller (depo, veri önbelleği, terk edilmiş gemi, pusu).
109. İstasyonda yıldız haritası (350 ¢) ve söylenti (90 ¢, haritada "?").
110-111. Araştırma: puan keşiften; 10 teknoloji, 2 çağ (I: kaptan paneli). Parçacık topu, füze, reaktif zırh 2. çağda.
112. Konvoy koruma sözleşmesi (aynı sistemde, pusulu).
113-115. Silah efektleri: namlu ateşi, lazer halesi, kinetik iz, füze alevi + kıvrımlı iz + kalıcı duman, kalkan dalgası (isabet tarafı), şok halkası, kıvılcım çizgileri.
116. Büyük savaş okunabilirliği: taraf renkli can/kalkan çubukları, odak ateşi çizgileri, HUD'da dost/düşman sayısı; efektlerde ekran dışı kırpma.

## 6. tur: uygulama notları ve varsayımlar (v0.16)

- Sanat yükseltmesi kullanıcı kararıyla bekliyor (08:21Z); yalnız silah efektleri yapıldı (08:23Z: "mermi, lazer, roket iyi görünmeli, gemi hep 2. sırada").
- Teslim olma: dalıcı (Brawler) hiç, diğerleri %30, yalnız kalmışsa +%35. Fidye gemi değerinin %20'si. Esir başına 60 ¢ ödül, tayfaya katınca kişi başı moral -3.
- Akın filoları yalnız tehlike 1+ sistemde; korsan sisteminde devriye gelmez. Devriyenin düşürdüğü korsanın ödülü de oyuncuya yazılır (varsayım).
- Filo sınırı artık değişken: 5 + kaptan (en çok 2) + araştırma (en çok 2) + komutan (2-4). En çok ~13 gemi; büyük filo savaşları için. Denge elle oynanınca bakılmalı.
- Ticaret görevi yalnız bulunulan sistemde çalışır (filo sistemler arası ayrı yaşamaz).
- Keşif gemisi oyuncu sistemi değiştirse de oyuncunun yanına döner. Keşfe yalnız tersane/korsan tasarımları çıkar (özel tasarım kayıtta adla kurulamaz).
- Araştırma listesi kodda (World/Research.cs); mod desteği gelince veri dosyasına taşınmalı. 2. çağ parçaları yalnız dükkân satışında kilitli; tersane gemilerindekiler etkilenmez.
- Yıldız haritası yalnız cumhuriyet istasyonlarında; istasyonun cumhuriyetine ait 2 kapı içindeki sistemleri "gezilmiş" yapar.
- Galaksi üreticisi: onarım kiti `extraMarket` ile eklendi, rastgele akış değişmedi (eski seed'ler aynı galaksiyi üretir).
- Yeni tuşlar: E güç, Q sensör, H onarım kiti, U odak ateşi, O fidye, I kaptan paneli (hepsi yeniden atanabilir).

## Kalan işler (v0.16 sonrası)

1. **Elle oynama:** yeni savaş ve filo mekanikleri (akın sıklığı, teslim olasılığı, filo sınırı, odak ateşi) oyuncu notu bekliyor.
2. Filonun sistemler arası yaşaması (ayrı görev gruplarının başka sistemde çalışması) ve filo komutanının ayrı filo yönetmesi (GDD: subay filo komutanları).
3. Sanat turu (bekliyor; plan belgesi hazır), gerçek müzik/ses, dış sanatçı.
4. Steam: App ID, GodotSteam, mağaza sayfası (ad kararı).
5. Çizim performansı gerçek ekran kartında.

## 7. tur (görev 117-136, v0.17, 13.12)

Kullanıcı yönü: mekanik ağırlıklı; gemi boyutları ileride çok küçük de çok büyük de olabilir (docs/gemi-olcegi.md). Başlangıç gemileri Kehribar şekil dili (kullanıcı kararı 09:03Z; zaten varsayılan çizim).

Yapılanlar (kurallar World/Round7.cs, durum MechState'te, arayüz MainRound7.cs + FleetUi/TradePanel/BattleCard/GalaxyMap):
- 117 Gemi ölçeği notu. 118 Gövde boyut sınıfı (hücre: S <30, M <60, L <100, XL <200, XXL) ve tersane sınırı (istasyon seviyesi 1-2: L, 3: XL, 4: XXL). 119 Kamera yakınlığı oyuncu gemisinin yarıçapına göre ölçeklenir.
- 120 Görev grupları: kontrol grubu haritadaki rota hedefine gönderilir (kazı / devriye / bekle), atlama başına 60 sn yol, dakikalık gelir; geri çağrılır. Filo sınırı ve gider uzaktaki gemileri de sayar.
- 121 Uzak savaş otomatik çözümü (can ve ateş gücü oranı; kayıplar canı az olandan; yenilgide %40 kaçar). 122 30 sn uyarı, J ile oraya atlama (kapıda olmak gerekmez, atlama başına zaman geçer).
- 123-124 Kontrol grupları: Ctrl+1-3 seç, Ctrl+Shift+1-3 imleç yanındakileri ata, filo panelinde grup düğmesi; sağ tık: düşman üstünde saldır, boşlukta git (aralık gemi yarıçapından).
- 125 Kıdem: 3/8/15 leşte rütbe, rütbe başına hasar ve kalkan +%6; kayıtta kalır. 126 Kapıdan kaçış (Shift+R): grup en yakın kapıdan komşu sisteme çıkar, orada bekleyen grup olur; moral gemi başına -3.
- 127 Gezegen taraması (gezegen yanında Z): belirlenimci yatak (tür + zenginlik 0-3). 128 Gezegen verisi satışı (cumhuriyet tam, diğerleri %60, cumhuriyet itibarı). 129 Keşif sözleşmesi (2 gezegen tara).
- 130 Acil güç (Y): 8 sn hasar ×1.4, itki ve kalkan ×1.3; 5 sn aşırı ısınma (hasar ×0.7); 35 sn bekleme.
- 131 Diziliş bonusları (yerindeki eskortlar): kama hasar +%10, sıra kalkan +%25, halka amiral kalkanı gemi başına +%6 (en çok %30).
- 132 Akın lideri (altın halka, hasar +%25, yaşarken akın +%10). 133 Moral: lider düşerse ya da %60 kayıpta kalanlar %35 teslim olur, diğerleri kaçar (320 birimde sistemden çıkar).
- 134 Savaş özeti gemi başına leş ve hasar, en iyi gemi. 135 Filo bakımı (tersane sekmesi, 300 birimdeki gemiler). 136 Filo gideri günde fiyatın %0,4'ü (en az 4 ¢), maaş faturasına eklenir.

Varsayımlar (oynayınca ayarlanmalı): görev grubu gelir katsayıları (kazı 22 ¢/birim/dk, devriye 40 ¢/gemi/dk), uzak saldırı sıklığı 4-7 dk, kıdem bonusu, gider oranı, moral eşikleri.

Kalan: görev grubu haritada çizim (şimdilik bilgi satırı), seçim kutusuyla grup atama, XL/XXL gövde içeriği (henüz yok), taşıyıcı + avcı kanatları (gemi-olcegi.md açık soru).

## 8. tur (görev 137-166, v0.18, 13.12)

Kullanıcı yönü: 30 görev, mekanik ağırlıklı; gemi yapımı ve oyun içi düğmeler çok kullanıcı dostu olmalı; sabit silah / taret ayrımı önemli; gemiler Warhammer evrenindeki gibi devasa da çok küçük de olabilmeli, büyük filo kurulabilmeli (docs/gemi-olcegi.md v0.18 bölümü).

Kurallar World/Round8.cs, editör araçları Ships/DesignTools.cs, arayüz MainRound8.cs + EditorScreen/FleetUi/BattleOverlay/WorldDecor.
- 137-138 Atış: silah boyutu (hafif/orta/ağır) × hedef boyutu hasar çarpanı; küçük hızlı gemi büyük silahtan kaçabilir (en çok %50). Alt sisteme nişan (Tab: her yer / silahlar / motorlar).
- 139-143 Yeni parçalar: hafif ve ağır taret, nokta savunma (füze/torpido vurur), iyon topu (kalkan boşaltır, motoru yavaşlatır), torpido kovanı, onarım ışını, dron hangarı (dronlar filo sınırına sayılmaz).
- 144-146 Korsan YZ: hedef seçimi silah boyutuna göre, grup lideri hedefini paylaşır, kaçan korsan sağlam arkadaşına toplanır.
- 147-148 Ezeli düşman: ilk akını kaptan yönetir, %25 canda kaçar ve seviye atlayarak döner (en çok 2 kez), ölünce 1500 ¢.
- 149 Anomaliler (çekim kuyusu, iyon fırtınası, sinyal yankısı): Z ile incele; araştırma, kredi ya da bilinmeyen sistem ipucu.
- 150 Keşif primi (ilk girişte 50 + 40 × tehlike ¢) ve keşif yüzdesi. 151 Maden karakolu (5: taranmış gezegende kur, günlük gelir, korsan baskını).
- 152-154 Savaş gücü göstergesi, hurda toplama filo emri, otomatik keşif (5 sisteme kadar zincir).
- 155-161 Editör: geri al/yinele (Ctrl+Z/Y + düğme), ayna yerleşimi (M), yarım hücre ızgarası (G), rol etiketli hazır şablonlar, her hatanın altında nasıl düzeltileceği, parça ipucunda sabit/taret ve silah boyutu, ilk açılışta rehber (F1), "Eksikleri tamamla".
- 162-165 Oyun içi: altta tıklanabilir eylem çubuğu (tuş etiketli, ipuçlu, gri düğmede nedeni yazar), net hata bildirimleri (yanaşmadan ticaret, kapı dışında atlama vb.), F1 tüm tuşlar ekranı, sol üstteki uzun yardım satırları tek satıra indi.
- Gemi ölçeği önceliği (coordinator 10:05Z): avcı, ağır kruvazör, filo taşıyıcısı, zırhlı; büyük motor/reaktör; komuta puanı; 5 alt filo + rollere göre grupla; yarıçapa göre diziliş; tersane sınıfı atölyede de.
- 166 v0.18 paket.

Varsayımlar: komuta puanları (S1/M2/L3/XL5/XXL8, başlangıç 12), dev gemi fiyatları (kruvazör 14.000, taşıyıcı 18.000, zırhlı 36.000 ¢ gövde), anomali ödülleri, karakol gelirleri, ezeli düşman bonusu.

Kalan: dev gemide uzak yakınlıkta tek sprite (LOD), dronlara ayrı hedef emri, seçim kutusuyla grup atama, büyük gemi parçalarının kopması (MVP kapalı).

## 9. tur (görev 167-196, v0.19, 13.12)

Kullanıcı yönü: 30 görev daha; mekanik ağırlıklı (keşif, filo, eğlenceli büyük savaş, kullanım kolaylığı), sanat az.

Kurallar World/Round9.cs (+ Round8 karakol seviyesi, Warbands.LaunchAt), arayüz MainRound9.cs + GalaxyMap/FleetUi/WorldDecor/EditorScreen/CombatFx/BattleOverlay.
- 167-170 Filo komutu: Alt+sürükle kutu seçimi (etkin gruba, yoksa 5. gruba), grup duruşu (serbest / saldırgan / savunma / ateş kes; Alt+1-5 ya da filo paneli), duruş HUD satırı.
- 171-173 Terk edilmiş dev gemiler (tehlikeli sistemlerde; yanında taramayı basılı tut: yer ve para varsa fiyatın %25'ine %35 gövdeyle filoya katılır, yoksa kredi + 2 silah parçası). Korsan başkenti: tehlike 3+ akınlarını bazen ağır kruvazör yönetir.
- 174, 183 Saha ikmali: büyük ambarlı dost gemi (taşıyıcı, yük gemisi) 30 birimde cephane doldurur; kendi karakolunun yanında cephane + gövde onarımı.
- 175 Uzak zumda 30+ parçalı gemide ayrıntı (taret namluları) çizilmez.
- 176 Karakol seviyesi (5 kendi karakolunun yanında: seviye 2-3, gelir +%60/seviye, baskın şansı düşer).
- 177-181 Keşif: uzun menzilli tarayıcı parçası (komşu sistemleri haritaya işler, enkaz menzili ×1.6), kadim kapılar (yankı anomalisi bazen 3+ atlama öteye gizli kapı açar; turkuaz hat, kodeks kartı), harita işaretleri (karakol + seviye, enkaz, görev grubu, söylenti halkası) ve bilgi paneli satırları.
- 182 Cepheler: cumhuriyet sistemlerinde akın ile cumhuriyet filosu çarpışır; akın kırılınca 450 ¢ + itibar.
- 184-189 Kullanım: atölyede Shift+tık çoklu seçim, Ctrl+A/C/V, Delete; "Test savaşı" (F6, geçici dünya, kayıt yok); filo paneli düğme ipuçları; günlük "yalnız önemliler" süzgeci; ayarlarda eylem çubuğunu gizle; ilk kez ipuçları (7 konu).
- 190 Güç kesintisi: reaktör yetmezse silah ve kalkan oranla yavaşlar (eskiden sessiz kalıyordu); uyarı + HUD.
- 191-194 Savaş hissi: iyon (mavi küre + elektrik arkı), torpido (kalın gövde, iki aşamalı patlama), nokta savunma izli mermi, onarım ışınında akan nabız; patlama boyutu gemi yarıçapına göre, XL/XXL'de zincirleme ikincil patlamalar; sarsıntı boyuta göre; 3+ silahlı gemide ilk yaylım kademeli.
- 195 Denge raporu bölüm 6: karma filo × akın tablosu (docs/denge-raporu.md).
- 196 v0.19 paket, 4 yeni yükleme ipucu (toplam 41).

Varsayımlar: enkaz olasılığı (%8 + %5 × tehlike), onarım payı %25, cephe şansı %18 ve ödülü, ikmal hızı (%10/sn), karakol seviye çarpanı, kadim kapı şansı (yankının %50'si).

Kalan: kutu seçiminde sürükleme sırasında gemi vurgusu, dronlara ayrı hedef emri, büyük gemi parçalarının kopması (MVP kapalı), kariyer ekranına enkaz/cephe sayaçları.

## 10. tur (görev 197-226, v0.20, 13.12)

Kullanıcı yönü (11:01Z): 9. tur bitince 30 görev daha; ara özet yok, sonunda toplu özet.

Kurallar World/Round10.cs, arayüz MainRound10.cs + TradePanel/FleetUi/EditorScreen/BattleCard/ShipFx/WorldDecor/GalaxyMap.
- 197-199 Filo komutu: Shift+sağ tık ara nokta sırası (normal git emri sırayı siler), duraklatınca ya da grup seçiliyken emir çizgileri, grup başına çekilme eşiği.
- 200-202 Tersane: XL (90 sn) ve XXL (180 sn) gemiler siparişle yapılır, hazır olunca o sistemde filoya katılır; atölyede kaydedilen kendi tasarımların tersanede satılır; filo gemisine yeniden donatım (eski gemi %60 sayılır, grup/leş korunur).
- 203 Filo listesi sıralama (numara, boyut, hasar, grup). 213 Taşıyıcı dron kanatlarını geri çağır / kaldır. 214 Torpido ve füzeler kademeli atışa girmez: salvo halinde çıkar.
- 204-205 Reaktör yok olunca alan hasarı (zincir en çok 2), ağır silahta %12 kritik (iki kat parça hasarı).
- 206-212 Hedef paneli (sınıf, gövde/kalkan, sabit silah/taret sayısı, hız), fareyle gemi ipucu, sağda savaş akışı, savaş özetinde hasar türü dağılımı + kritik sayısı, XL/XXL patlamasında kısa ağır çekim (ayar), büyük gemide uzun mavi motor izi.
- 208 Mini harita (sağ alt; ayarla kapanır). 223 Tıklanabilir duraklat ve hız düğmeleri. 225 Ekran dışı tehdit okları (boyutla büyür). 224 Filo gemisi %25 altına inince uyarı.
- 215-219 Keşif: her 3 yankı taramasında kadim depo (nadir parça + 800 ¢), kayıp koloni gemisi (Z basılı tut: kredi, 2 tayfa, moral, itibar), harita loncası unvanları (%10/25/50/75), keşif gemisi vardığı sistemin enkazını da raporlar, kadim kapıdan ilk geçişte kadim önbellek.
- 220-222 Atölye: parça arama kutusu, mevcut gemiye göre fark satırı, "Atış açıları" (sabit silah konisi turuncu, taret dairesi mavi).
- 226 v0.20 paket, 4 yeni yükleme ipucu (toplam 45).

Varsayımlar: inşa süreleri, donatım değer payı %60, kritik oranı %12, reaktör patlama hasarı (30 × parça alanı), unvan ödülleri (500 × sıra), kayıp koloni olasılığı %7.

Kalan: sipariş edilen kendi tasarımın XL/XXL olanı anında teslim (sipariş yalnız hazır tasarımlarda), mini haritaya tıklayıp kamera kaydırma, dronlara ayrı hedef emri.

## 11. tur (görev 227-251, v0.21, 13.12)
- Kurallar World/Round11.cs: ECM (parça başına +%15 kaçınma, en çok %25), hedef önceliği (en yakın / en zayıf / en tehlikeli / büyük gemi / dron), "Yanında kal" koruma emri, sonda (180¢, uzak sistemi tarar), gezgin tüccar (%12, 1.6 kat fiyat, nadir parça), hasar kontrolü (%2/sn), otomatik geri çekilme (%30), takviye akını, otomatik ikmal, seyir defteri (en çok 80 kayıt, 0-3 yıldız), solucan delikleri (çekim anomalilerinin %30'u).
- Diziliş 3 kol (+%8 kaçınma), 4 dağınık (sıçrama hasarı %60). Gemiye ad verme, savaş sayacı.
- Arayüz MainRound11.cs: orta tuşla kaydırma, Home kamera, mini harita tık, Ctrl+sayı iki kez = odak, T ile tüccardan alım.

## Tier ve teknoloji (kullanıcı 11:42Z)
- Her silah/parça/gövde T1-T5; 28 teknoloji, 5 çağ, çağ başına 3 teknoloji gerekir. Kilitler: Fleet.Buy, YardOrders, Economy.BuyPart, editör (kariyerde). ResearchAll kum havuzu ve test savaşında kilidi kaldırır.
- Puan: keşif/tarama + yatırım (istasyonda 250¢×çağ = 5 puan) + araştırma laboratuvarı parçası (dakikada 1 puan).
- 12 yeni parça (cannon_t2/t3, laser_t2/t3, missile_t3, plasma_t4, turret_plasma, turret_nova, shield_t4, armor_nanite, reactor_fusion, research_lab). Gövde tierları: keşif/korvet/önleyici/taşıyıcı/madenci T1, fırkateyn/yük/muhrip T2, kruvazör T3, uçak gemisi T4, zırhlı T5.
- Araştırma paneli F2 (5 sütun). Dükkân/tersane/editörde tier rozeti ve kilit nedeni.
- Varsayım: Orun parçaları güven VEYA araştırmayla alınır. shield_generator T1 (madenci gemisi alınabilsin diye).

## Benzersiz olaylar (kullanıcı 11:42Z)
- World/Uniques.cs: 10 olay, her tohumda bir kez: Sessiz Leviathan, Saat İstasyonu, Kayıp Amiral, Kristal Kuyruklu Yıldız, Yıldız Yiyen, Fısıltı Kalıntısı, Korsan Hazinesi, Boşluk Balinası, Kadim Tersane, Kapı Bekçisi.
- Her biri tara / savaş / teslim et / yolculuk adımlarından oluşan görev zinciri, sonunda unvan + benzersiz parça (8 parça, satılmaz, kilitsiz).
- Haritada yıldız işareti, mini harita noktası, ansiklopedide "Benzersiz" kategorisi, kaptan panelinde unvanlar.

## 12. tur (görev 252-276, v0.22, 13.12)
- World/Round12.cs: yıldız rengi kalkanı etkiler (mavi 1.2, beyaz 1.1, turuncu 0.95, kırmızı 0.85), nokta savunma dronları da vurur, torpido sıçrama hasarı, asteroitler mermiyi keser, as serisi (bir savaşta 3 leş = moral +4), kayıp filo gemisinin enkazı kurtarılır (değerin %25'i + en pahalı parça), rütbe yuvaları.
- Galaksi haritasında Tehlike kipi (renkli rotalar). Filo panelinde "Role göre diz".
- Atölye: tekerlek tutulan parçayı döndürür (Ctrl+tekerlek yakınlaştırır), maliyet dökümü satırı.
- 10 yeni başarım (toplam 64), ipuçları 46-51. 389 test.

## Kalan işler (v0.22 sonrası)
- Kariyer özetine yeni sayaçlar (benzersiz olay, sonda, solucan deliği, as, enkaz, araştırma yatırımı) eklenmedi.
- Tier dengesi yalnız DPS sırasıyla kontrol edildi; T4-T5 fiyat/güç oyun testinde ayarlanmalı.
- Benzersiz olay ödül parçaları yer tutucu sanatla (mevcut parça çizimleri yeniden kullanılıyor).

## 13-14. tur (görev 277-326, v0.24, 13.12)
- Kurallar World/Round13.cs:
  - Upgrades: aynı biçim/türde bir üst kademeye yükseltme zincirleri (top, lazer, füze, ağır taret, reaktör, kalkan, zırh); bedel fiyat farkı + %15. Tersanede tek gemi ya da "Hepsini yükselt".
  - ResearchQueue: araştırma sırası (puan yetince otomatik), ilham (benzersiz olay ve her ikinci anomali bir teknolojiyi %30 ucuzlatır), tersine mühendislik (araştırılmamış parçayı sök, %25 indirim), dost cumhuriyetten (itibar ≥ 40) krediyle teknoloji alımı, "alınabilir" bildirimi.
  - Korsanlar çağla güçlenir (çağ başına +%10 hasar, +%15 dayanıklılık); seçkin korsan (turuncu halka, ×1.25 hasar, ×1.4 dayanıklılık) üst kademe parça düşürür. Akınlar çağla büyür. Düşman düşürmek araştırma puanı verir.
  - Savaş: arkadan vuruş +%15, baskı (ağır ateş altındaki gemi yavaş ateş eder), ray topu zırha +%30, plazma yanığı (kalkan inikken gövdeye), nova zinciri (ikinci hedefe %35), akıllı sürü füzesi hedef değiştirir.
  - Abilities: filo emirleri 6 yaylım (+%30 hasar, 8 sn, t_tactics), 7 kalkan duvarı (+%50 kalkan, t_shields), 8 kaçınma (+%15 sıyırma, t_command).
  - Üst kademe parça onarımı kademe başına %10 pahalı.
- 5 yeni benzersiz olay (toplam 15): Donmuş Filo, Siren Bulutu, Fırtına Ocağı, Sürüklenen Dev, Zaman Yarığı. Eski kayıtlarda eksik olaylar eski yerleri bozmadan yerleşir.
- Denge: cannon_t3 60×1.0, laser_t3 6/sn, plasma_t4 48×2, void_lance 36×3.2 (7500¢), missile_t3 0.7/sn, turret_plasma 40×1.6, turret_nova 70×1.3; benzersiz silahlar mağaza T5'in altında kalmasın diye güçlendirildi. Rapor bölüm 7 kademe tablosu.
- Arayüz: araştırma kartlarında sıra/satın al/inceleme/ilham ve filo emri, tersanede yükseltme, eylem çubuğunda 6/7/8, seçkin ve yanık işaretleri, nova şimşeği, editörde kademe süzgeci + "yalnız kullanılabilir", dükkânda kıyas ipucu, kariyer özetinde 12 yeni sayaç. 70 başarım, 56 ipucu. Demo: --tier-demo. 399 test.
- Yapılmadı: mermi görselinin kademeye göre büyümesi; yükseltme sonrası güç açığı yalnız ipucunda uyarılıyor.

## 15-16. tur (görev 327-376, v0.26, 13.12)
- Silah görseli kademeyle büyür: mermi, namlu ateşi ve isabet kademe başına %18 iri; T3+ kademe renginde hale, T4+ kıvılcım kuyruğu (Projectile.Tier, CombatFx.Tiers). Kalkan çöküşü kırık halka efekti ve sesi.
- Güç: yükseltme planı güç güvenli (güç açığı doğuracak değişimler bekletilir, tersanede "artan güç önce → sonra" ve uyarı); HUD'da güçsüz gemiler listelenir; atölyede güç açığının etkisi yazılır; atölyede U ile parça yükseltme.
- World/Round15.cs: kalkan çöküşü (2 sn +%10 hasar), korsan karşı uyumu (2. çağdan sonra kalkan ağır filoya kinetik, zırh ağır filoya enerji silahlı çeşit), seçkin nitelikleri (zırhlı/keskin/hızlı) ve cumhuriyet ödülü (çağ × 300 ¢ + itibar), ön hat dizilişi (amiral gemisi %25'e kadar az hasar), hedef işaretleme (odak ateşi + uzun menzilli tarayıcı = +%10), aegis kalkanı (dolum gecikmesi yarı).
- 4 yeni teknoloji (toplam 32): hasar kontrol ekipleri, sertleştirilmiş gövde, yan hedefleme, sürü dronları.
- Mk II hazır tasarımlar (araştırmayla açılır): ağır fırkateyn, akın muhribi, ağır kruvazör, zırhlı. Üretim: `dotnet run --project tools/Uzay.Balance -- --mk-designs` (yükseltme zincirinden, güç güvenli).
- 5 yeni benzersiz olay (toplam 20) ve ödül parçaları: Hayalet Konvoy, Kovan Ay, Ayna Dünya, Graviton Enkazı, Hayalet Sinyal.
- Arayüz: tersane kademeye göre sıralı, filo satırında kademe rozeti, hedef panelinde seçkin niteliği ve çağ gücü, HUD'da çağ ve araştırma puanı, araştırma ağacında arama. 73 başarım, 61 ipucu. Denge raporu bölüm 8 (çağ ölçeği). Demo: --mk-demo. 412 test.

## Tur 17-18 (görev 377-426) — v0.28

- Parçalar ve zincirler (377-381): turret_t4, turret_light_t3, pd_heavy, flak_t3, shield_t2, armor_wide_t4, engine_medium_t3; teknolojilere bağlı, dükkân türlerine dağıtıldı, Upgrades zincirlerinde.
- Teknolojiler (382-383): t_gimbal (2. çağ, sabit silah ±20°), t_servos (3. çağ, taret dönüşü ×1,5). Toplam 34.
- Filo doktrini (384-386): Dengeli/Saldırı/Savunma/Çevik, yalnız limanda değişir; filo panelinde düğme, HUD satırı.
- Dron kipi (387-388): avcı (küçüklere +%20) / bombacı (orta+ gemilere +%60, küçüklere −%40).
- Onarım ışını kalkanı da doldurur (389); seçkin korsan %50 gövdenin altında bir kez 2 takviye çağırır (390); cumhuriyet devriyeleri çağla güçlenir (391).
- Haritalama (392-393): %25/50/75/100 tarama eşiği araştırma + kredi; her yeni yıldız türünün ilk taraması +5 araştırma.
- Korsan armadası (394-397): 3. çağdan sonra her çağda bir kez bir cumhuriyet sistemine yürür (15 dk). Haritada kırmızı nabız, HUD geri sayımı. Yetişirsen seçkin amiralli büyük akın; kazanınca kredi + 30 araştırma + itibar; yetişemezsen pazar stokları %40 düşer.
- 5 yeni benzersiz olay (398-402), toplam 25: derelict_dock→nanite_beam, singing_reef→reef_turret, colony_ark→ark_reactor (+unvan), twin_pulsar→pulsar_lance, corsair_king→corsair_engine (+unvan).
- Editör (403-404): sabit/taret sayısı ve DPS özeti; "Gücü dengele" reaktörleri zincirde yükseltir, yetmezse reaktör ekler. Eksikleri tamamla motoru temel kademeden seçer.
- Arayüz (405-408): filo panelinde yükseltilebilir gemi sayısı; eylem çubuğu filo emri ipuçları (etki, bekleme, teknoloji; eksik TIP_ABILITY_* anahtarları düzeltildi); savaş özeti seçkin/ödül/araştırma satırları.
- Mk II (409-410): interceptor_mk2, fleet_carrier_mk2 (diğer Mk II'ler yeni zincirlerle yeniden üretildi).
- Denge raporu bölüm 9 (421): taret/sabit hücre başına DPS. BULGU: T2, T4, T5 taretler sabitin ~%20'si; sonraki turda taret dengesi.
- Başarım 77 (armada_breaker, half_charted, full_map, legend_master), ipucu 66, demo `--armada-demo`, testler 424, perf 500 birim 1,12 ms.

## Tur 19-20 (görev 427-476) — v0.30

- Taret dengesi (427-429): turret 12×3, turret_heavy 50×2,2, turret_t4 26×4, turret_plasma 80×2,5, turret_nova 105×3. Hücre başına taret/sabit oranı artık 0,50-0,94 (önce 0,18-0,24).
- Yeni teknolojiler (430-436), toplam 38: t_supply (supply_bay: 2 sn'de bir yakın dostlara 3 mermi), t_tractor (tractor_beam: ganimet 30 birimden), t_drone_wings (hangar başına +1 dron), t_rapid_repair (onarım ışını ×1,5).
- Savaş ivmesi (437-439): bizim leşimiz başına +%2 hasar, en çok 5, 10 sn leşsiz kalınca sıfırlanır; HUD satırı.
- Armada (440-443): ilk dalganın %60'ı düşünce ikinci dalga (4+çağ); iki dalgalı zaferde ödül ×1,5; cumhuriyet armağanı (çağa uygun açık parça envantere).
- Derin uzay işaretçisi (444-448): tuş 9 / eylem çubuğu; taranmış sistemde 1500 kr, en çok 10; 2 atlama ötesi haritada belirir, o sistemde akınlar 1,5 kat seyrek, işaretçi başına dakikada 0,5 araştırma; haritada camgöbeği elmas.
- 5 yeni benzersiz olay (452-456), toplam 30: ice_cathedral→frost_lance, drone_graveyard→swarm_bay, smuggler_vault→vault_plating (kaçak yük teslimi), dead_titan→titan_reactor, star_choir→choir_array (+unvan).
- Editör (457): atış açısı kapsaması (%; taret var mı, yalnız sabit mi).
- Denge raporu bölüm 10 (465): savaş çarpanları özeti. Bölüm 8: Mk II kruvazör filosu 5. çağda da kayıpsız kazanıyor; fırkateyn/muhrip Mk II 5. çağda 3/4.
- Başarım 80 (beacon_keeper, unstoppable, quartermaster), ipucu 71, demo `--carrier-demo`, testler 432, perf 500 birim 1,28 ms.
- Kalan: doktrinin filo sınamasında ölçülmesi (Balance düzeneği oyuncu filosu yerine korsan AI kullanıyor), işaretçiler arası hızlı yolculuk, ikmal gemisi hazır tasarımı.

## Tur 21-24 (görev 477-576) — v0.34

- Doktrin ölçümü (477-482): çarpanlar tek yerde (Round21.ApplyDoctrine), Balance bölüm 11 doktrin sınaması. HATA DÜZELTMESİ: EvadeBonus hiçbir yerde okunmuyordu (kaçınma manevrası ve Çevik doktrin etkisizdi) → Round21.DefenseFactor: gelen hasar × (1 − sıyırma), kalkan ayaktayken ÷ kalkan çarpanı. Savunma: kalkan ×1,25 (hasar cezası kalktı); Çevik: sıyırma +0,10.
- Yeni kademeler (483-485): laser_t4 (t_lances), missile_t5 (t_swarm_missiles), shield_t3 (t_shield_matrix), armor_t5 (t_titan). Zincirler uzadı, dükkânlara eklendi. Toplam 42 teknoloji.
- İşaretçiler arası atlama (486-488): iki işaretçi arası, 300 kr, 2 dk bekleme, savaşta olmaz; haritada düğme + nedenli ipucu.
- Komuta menzili (489-491): amiral gemisine 150+yarıçap içindeki filo +%5 hasar; savaşta soluk kesikli halka, HUD'da menzil dışı sayısı.
- Savaş ağası (492-494): 4. çağdan sonra seçkinlerin %20'si; zırhlı+keskin, kırmızı üçüncü halka, üç kat ödül.
- Keşif görevi (502-505): görev grubu "keşif" ile dakikada bir en yakın taranmamış sistemi tarar.
- Yıldız etkileri (506-510): beyaz yıldız kalkan dolumu −%15, mavi yıldız enerji silahı +%10, kırmızı cüce algılayıcı −%10; HUD satırı.
- Dretnot (520): hull_dreadnought 40×14, t_dreadnought, gen.py çizimi (5 şekil dili). Hazır "dreadnought" tasarımı.
- Otomatik tasarım (521-526): DesignTools.AutoFill (gunship/carrier/supply/tank; motor itki hedefi, güç ve kütle güvenli), atölyede "Otomatik doldur" menüsü, Balance `--auto-designs` → supply_tender, escort_carrier, dreadnought.
- Tarama verisi satışı (551-553): cumhuriyet istasyonunda (kaptan paneli) taranmış sistem başına 120 kr + itibar.
- 5 yeni benzersiz olay (556-560), toplam 35: lost_lighthouse→beacon_core, warlord_throne→warlord_cannon, phoenix_nest→phoenix_plating, tidal_moon→tide_shield, comet_race→comet_drive.
- Başarım 85, ipucu 77, demo `--dread-demo`, testler 450, perf 500 birim 1,09 ms.
- Kalan: Otomatik doldur envanter adedini saymıyor (sandbox dışı kariyerde fazla parça yerleştirebilir, kayıtta eksik parça uyarısı çıkar); doktrin sınaması kalkansız önleyici ağırlıklı, kalkanlı filoyla da ölçülmeli; dretnot için ayrı komuta puanı sınıfı (şimdi zırhlı ile aynı, 8).

## Tur 25-26 (görev 577-626) — v0.36

Öncelik: son soru-cevap turunun zayıf alanları (Q513-Q539) + Cosmoteer kararları C1-C10.

- Oyuncu üs ağı (577-588, karar 469-470, 513-516, 533-537): 2. çağdan itibaren, taranmış sistemde, istasyondan uzakta; 12.000 kr + 10 alaşım + 6 makine, 2 gün yapım, sistem başına 2. Roller ticaret/askerî/araştırma/madencilik; 8 modül (pazar, rafineri, laboratuvar, habitat, taret, hangar, tersane, depo; en çok 6). 3 atlama içindeki her üs +%10 (en çok +%30). Günlük gelir − bakım − %10 vergi (cumhuriyet sisteminde, kendi cumhuriyetin yoksa). Vali (+%15, haftalık karar olayı). Tersane/depo modülü yakındaki filoyu onarır ve mermi doldurur. Baskın uyarısı: 150 sn içinde yetişirsen savaş, yoksa savunma gücüyle kendiliğinden çözülür (kaybedilirse 3 gün gelir yok).
- Koloniler (589-593, karar 471, 518-520): t_colonization (2. çağ), taranmış yaşanabilir gezegen (okyanus 10, kaya 6, çöl 4, buz 3 bin nüfus tavanı), 15.000 kr + 20 yiyecek + 10 su. Günde nüfus +0,2; kredi, araştırma, itibar. Sorunlar: salgın (nüfus azalır), kıtlık (getiri yarı), saldırı; ödeyerek çöz ya da 5 günde kendiliğinden geçer.
- Kendi cumhuriyetin (594-598, karar 521-523): 2 üs + 1 koloni + 100.000 kr + bir cumhuriyette 60 itibar → 50.000 kr tören (fanfar). Politikalar ticaret/askerî/bilim (20 günde bir, 10.000 kr). Destek filosu: 4 gemi, 3 gün bekleme (askerîde yarısı). Karar olayları: şenlik, kaçakçı, mülteci.
- Diplomasi (599-600, 610, karar 524-526): 70 itibarda 20.000 kr ittifak; 50 altında bozulur. Müttefik sistemde devriye iki kat hızlı, müttefik sistemler haritada açılır. Elçi portresi + tutuma göre diyalog. Haritada "İlişkiler" katmanı: tutum renkleri, bağlı üsler arası kesikli altın hat, üs (altın kare) ve koloni (yeşil nokta) işaretleri.
- İmparatorluk paneli (601-602): 0 tuşu / eylem çubuğu; sekmeler Üsler, Koloniler, Cumhuriyet, Diplomasi, Tasarım siparişleri. Her devre dışı düğmenin nedeni yazıyor.
- Sesler (603-609, karar 527-530): World/SoundPick (test edilebilir). Silah sesi türe göre (top, lazer, ışın, plazma, füze, ağır), kademe başına perde −0,06 ve ses +0,08. Patlama boyut sınıfına göre küçük/büyük/dev; amiral gemisi, yuva, savaş ağası özel an (uzaktan da duyulur). Yakın öncelik: karede en yakın 6 atış tek tek, gerisi uzak savaş uğultusu döngüsüne. 7 yeni ses (audiogen `--round25`).
- Cosmoteer C1 yerleşim (611-612): reaktöre değen silah %10 hızlı dolar; radyatöre değen silah %30 az, motora değen %20 fazla ısınır.
- Cosmoteer C4 ısı (613-615): gemi başına ısı; tavanda silahlar yarı hızda (yarıya inene kadar). radiator (T1), radiator_large (t_thermal, 3. çağ). Aşırı yük Ctrl+Y (oyuncu + filo): atış ×1,25, ısı ×1,8. HUD ısı satırı. Hazır tasarımların hiçbiri 30 sn'den önce ısınmaz (test).
- Cosmoteer C10 (616-617): editörde tasarım analizi (güç, itki, zırh, kalkan, ısı, komşuluk, mermi) + ısı satırı; yumuşak başlangıç (1. çağda başlangıç sistemi ve komşusuna akın yok, korsan aralığı ×1,5).
- Cosmoteer C6 (618-619): 3. çağdan cumhuriyet istasyonlarında tasarım siparişi (gunship/interceptor/tank koşulları); teslim = ödül + lisans. Telif tavanlı: lisans başına günde 150, toplam 400, en çok 3 lisans, 20 gün.
- Cosmoteer C2/C9 (620-622): editörde "Arena" menüsü (başsız anında dövüş, rapor penceresi; korsan, fırkateyn, kruvazör, zırhlı, ayna); "Düello klasörü" (user://duels) içindeki dışa aktarılmış tasarımlar rakip olur, bozuk dosya nedeniyle listelenir.
- Cosmoteer C5 / karar 464 (623-624): 120 gemi üstünde oyuncudan 450 birim ötedeki gemiler 3 karede bir düşünür (son emri sürdürür). 220 gemi testi; perf 500 birim 0,84 ms (önce 1,09).
- Başarım 93, ipucu 83, 44 teknoloji, demo `--empire-demo [--map-relations|--empire-diplo]`, `--heat-demo`, editör `--editor-heavy --editor-arena`. Denge raporu bölüm 12 (ısı) ve 13 (arena). Testler 489.
- Kalan: üs ve koloni için haritadan "yetiş" düğmesi (şimdilik rota elle), C3 kategori hedefleme zaten Tab ile var (alt sistem), C7 veri tabanlı parça varyantları ve C8 topluluk işleri bu turda yok; battleship_mk2 ve dretnot ısı uyarısı veriyor (radyatörlü Mk III tasarımları sonraki tur).


## Tur 27-30 (görev 627-726) — v0.40, 13.12.2026

Kaynak: Cosmoteer kararları C7, C8, C11, C12, C13 + açık kalanlar + kullanıcının ilk elle oynama notları (17:56Z, 18:03Z).

- **C11 mürettebat lojistiği** (World/Round27.cs `Logistics`): silahın mermisi/enerjisi kaynaktan mürettebatla taşınır. Yol gemi ızgarasında (koridor 0,4, boş 1, dolu 1,6). Koşucu = hücre/6 + köprü 2 + oda 6. Yakın gemide 4 atışlık tampon tam simüle; uzak/kalabalık (SimLod) gemide tasarım başına önbellekli soyut çarpan. Yeni parçalar `corridor` (1x1) ve `quarters` (2x2).
- **C12 hasar derinliği** (`DamageControl`): yangın (türe göre şans, komşuya sıçrar, parçayı yakar), gövde yırtılması (hava kaçar, ekip yamar), 5 sn sessizlikte onarım. Görseller ShipView `DrawCrew` (alev, duman, yırtık, koşucu noktaları). Bildirim + HUD.
- 500 gemi: 0,82 ms/kare (önce 0,84).
- **C13 serbest gövde** (Ships/CustomHull.cs): şablondan başla, H ile çiz; hücre %40-150, en çok %40 (≥6 hücre) daha geniş/uzun, tek parça. Değerler hücre oranıyla, fiyat +%15. Blueprint.Shape kayda girer. Karo çizim (düz/köşe pahlı/kenar). SINIR: sprite gövdeler oyulamaz, çizilmiş gövde karo ile çizilir.
- **C7 varyantlar** (Data/Variants.cs + game/data/variants.json): hardened, light, longrange, overcharged (+relic). `<temel>@<varyant>` kimlik. t_variants (çağ 2), t_overcharge (çağ 3). İstasyonda dönüşüm (PartRefit), anomaliden %30 kalıntı. Editörde varyant süzgeci.
- **C8** sürüm kanalı + Neler yeni (changelog.json), plan docs/steam/topluluk-plani.md.
- Açık kalanlar: saldırı altındaki üse otomatik rota + panel düğmesi; radyatörlü Mk III (heavy_cruiser_mk3, battleship_mk3, dreadnought_mk3).
- **Oynama notları**: atölye sağ paneli ekran dışına taşıyordu → kaydırmalı, sarmalı, ekrana göre genişlik, otomatik zum; eylem çubuğu dar ekranda iki satır (1366x768 ve 1920x1080 denendi). Görev izleyici (F4, tıkla rota). Hile konsolu (F8; kredi, mal, parça, teknoloji, filo, savaş, onar, tanrı, harita, itibar; kayıt hileli → başarım yok). Teknoloji eğrisi: çağ 3/4/5 en erken 20/60/140. gün (1,7/5/11,7 saat), maliyet ×1,6/×2,5/×4, çağdan çıkmak 3/5/6/6 teknoloji, yatırım günde 3 ve fiyatı çağın karesi. Denge raporu bölüm 14: T5'e tahmini 12-36 saat (puan geliri varsayım).
- 46 teknoloji, 98 başarım, 89 ipucu, 516 test.

Kalan / sıradaki: Cosmoteer GAP MVP 7 işi (ateş modları, tasarıma kayıtlı savaş duruşu, kondansatör, algılayıcı menzili, parça yeniden kurma, terk edilmiş gemi, bütçeli arena), sonra GAP 1.0 listesi. Araştırma puanı gelirini oynanışta ölç (rapordaki tempo varsayım).

## v0.44 (tek sürüm, 13.12.2026 akşam): tur 31-35 + iyileştirme + sanat turu

Yapıldı: kamplar ve av filoları (her sistemde, lider adı, selam seçimi), füze/algılayıcı/ateş modu/kondansatör, adlı ve gemide görünen tayfa,
Cosmoteer GAP işleri, uzay öğeleri, sol el tuşları, kare kare editör, sıkı ekonomi, çağa göre görev sayısı, 36 yeni parça + 104 parça çizimi,
RoleGear, RaceKit, 5 benzersiz gemi, savaş taktik katmanı (World/Tactics.cs), Sayıcılar (stil id "orgu"), galaksi 40/100/200,
sanat turu (Glow, arka plan, yıldız/gezegen/kapı animasyonu, bölge havası, PortraitArt, kaptan kimlik kartı), denge raporu bölüm 15-16.

Özellik dondurma (kullanıcı 13.12 20:38Z): yeni sistem eklenmez; aşağıdakiler DONDURULDU, yapılmadı:
- galaksi haritasında kamp sayısı ve kaçan filo işareti, uzay öğesi ikonları
- editörde savaş duruşu seçici (STANCE_* metinleri hazır, arayüz yok)
- user://mods yükleme kancası (Mods kuralları var, oyun açılışına bağlı değil)
- hedef penceresi, Hane başına harabe motifi
- Sayıcılar için ayrı ses imzası, dron sürüsü ve nanit onarım (hikâye belgesindeki tarif)

Bilinen zayıflıklar: Sayıcı gemilerinin iç güvertesi soluk; "fısıltı" (Kül) portresi basit; filo, ticaret, imparatorluk ve ansiklopedi
panelleri yalnız yeni portrelerden yararlandı, düzenleri elden geçmedi; 200 sistemde harita yerleşimi elle oynanarak denenmedi;
Windows paketi bulutta üretildi, Windows'ta çalıştırılıp denenmedi.

## v0.72: ilk saat akışı ve boş kalan bağlantılar (15.12)

Kısa ölçüm (`--measure 120 1,2,3,4 100`, ilk 2 saat, 4 tohum) ve ayrıntılı döküm (`--verbose`) ile bulunanlar. Ölçüm oyuncusu gemisini hiç yükseltmez ve 75 birimdeki her korsana saldırır; ortalamalar tohumdan tohuma çok oynar (ölüm sayısı aynı kurallarla 6 ile 30 arası çıktı). Bu yüzden ortalamaya değil bulunan yapısal sorunlara göre düzeltildi.

| Bulgu | Düzeltme |
|---|---|
| Korumalı başlangıç komşusunda 2 + 3 gemilik iki kamp ve 3 başıboş korsan; başlangıç gemisi bir akıncıyı yener, ikiyle yazı tura (`--team light_scout:1 pirate_raider:2`) | Korumalı bölgede kamp 2 gemi, başıboş korsan tek (`SoftStart.MaxPirates`) |
| Kamp büyüklüğü başlangıca uzaklıkla artıyordu: ana görev 30. dakikada başlangıç gemisini 6-7 akıncı + kruvazör liderli kamplara gönderiyordu | `Camps.EraCap`: ilk çağ 4 (lider yok), ikinci 7, sonra 14 |
| Örgü sistemi ilk çağda kamp başına 9 iğne + düğüm; kapsül aynı sisteme indiği için 25 saniyede bir ölüm, art arda 40-50 kez | İlk çağda sürü kamp kadar; yeni gemiyle aynı sistemde 3 dk dolmadan yine düşülürse kapsül başka dost sisteme (`ShipLoss.StreakWindow`, `Destination(avoidHere)`) |
| Silahı ve motoru kalmamış korsan (can %25 üstünde) sürüklenip gidiyor, "savaş" 80 dakika sürüyordu | `HullDamage.Helpless`: etkisiz kalır (ele geçirilebilir); Kül gemisi dağılır |

Ölçüm oyuncusu: kurtarma (enkaz toplama), keşif (gezegen taraması) ve konvoy işlerini oynar; `UZAY_JOBS=1` bırakma nedenini de sayar (`neden:tehlikeli/uzak/bayat/8dk/hedef yok`), `UZAY_OLDBOT=1` eski botu verir. Aynı sistemde iki kez düşünce orayı ve oradan geçen yolu bırakır. Son koşuda (yeni bot, 4 tohum, 2 saat): keşif 14 alındı 4 bitti, kurtarma 10/2, konvoy 9/7, sinyal 23/8, haritalama 19/7, teslimat 21/14. Bırakılan saha işlerinin çoğu "hedef sistem bota göre tehlikeli" (düşman gücü botun 3 katı); bot gemi yükseltmediği için bu oran insan oyuncuyu göstermez.

Açık kalanlar (düzeltilmedi):
- İki tek silahlı gemi (bot ve bir akıncı) 28 birimde birbirinin çevresinde dönüp 40 dakika isabet ettiremedi (2654 sn'lik "savaş"). Korsan yapay zekâsının sabit silahla nişan alması ya da tek motorla dönmesi sorunu; nedeni ayrıştırılmadı.
- Yeni botla ana görev adımı eski bota göre geride kaldı (iki kez düşülen sistemden geçen yolu bırakma kuralı hikâyeyi de bekletiyor). Bot sınırı; oyun kuralı değil.
- Oyun SONRASI sözleşme payı ve akın dalgası yine ölçülmedi (uzun ölçüm koşulmadı).
- Korsan 1v1: gemileri sınıfının ~%60 fiyatında, düelloda kaybediyor; dokunulmadı (kalabalık gelmeleri bekleniyor).
- Kül savaş gemisi: iki motoru zırha çevirmek denendi, düello puanı düzelmedi (2 → 1, gürültü içinde); geri alındı.
