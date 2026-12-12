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
