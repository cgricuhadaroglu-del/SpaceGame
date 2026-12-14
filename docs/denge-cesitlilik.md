# Uzay: iyileştirme sonrası ölçüm

## 21. İyileştirme sonrası: sistem çeşitliliği ve oyun sonrası (14.12)

Kullanıcı isteği (14.12 06:28Z): bölüm 20'deki dört boşluk kapatılsın, her yıldız sistemi ayrı olsun. Yapılanlar: sistem karakteri (24 tür, iki atlama içinde tekrar etmez) ve adlı yerler, başka içeriği olmayan sisteme garantili sinyal + 3 yeni sinyal türü, izleyicide önerilen hedef/tehlike/tahmini ödül, akın dalgası + bölge yatıştırma + büyüyen sözleşme ödülü, oyun sonrası zinciri «Gri İz». Aynı ölçüm aynı tohumlarla yeniden koşuldu (`--postgame 45 15 1,2,3,4 200 45`), çeşitlilik `--variety 1,2,3,4 200` ile ölçüldü.

### Önce / sonra

| Ölçü | Önce (bölüm 20) | Sonra |
|---|---:|---:|
| Boş sistem (tek seferlik içerik yok, istasyon yok) | 4,0 | 0 |
| Yalnız sözleşme + dolgu olan sistem (eski tanım, adlı yer sayılmadan) | 41,8 | 6,5 |
| İlk girişte içerik bulunan sistem oranı | %79-85 | %100 |
| Komşusuyla aynı içerik profilini taşıyan sistem (4 tohum toplamı, 800 sistem) | 29 | 6 |
| Ayrı içerik profili (200 sistemde, tohum ortalaması) | 137 | 174 |
| Hiçbir şeyi olmayan sistem, yeni oyunda (4 tohum toplamı) | 15 | 0 |
| Sinyalsiz sistem (tohum ortalaması) | 70 | 17 |
| Sinyal türü | 4 | 7 |
| Oyun sonrası hedefsiz dakika (900 dk'da) | 0 | 0 |
| Oyun sonrası ödül/olay geliri (¢/sa) | 5053 | 7318 |
| Oyun sonrası sözleşme geliri (¢/sa) | 152 | 184 |
| Oyun sonrası filo gemisi harcaması (¢/sa) | 3160 | 5280 |
| Kasa, ölçüm sonunda (¢) | 5007 | 2703 |

Okuma notu:
- Boş sistem kalmadı ve komşu sistemler artık aynı içerik profilini taşımıyor (kalan 6 sistemin hepsi 4. tohumda). Tam imza (karakter + adlı yer türleri + yıldız + gezegen sayısı dahil) 200 sistemde 200 ayrı.
- «İlk girişte içerik %100» sayısı adlı yerleri de sayar; eski tanımla bile yalnız sözleşme + dolgu kalan sistem 42'den 6,5'e indi.
- Sözleşme payı YÜKSELMEDİ: sözleşme başına ödül arttı ama bot oyun sonrasında oyun başına yalnız 0-16 sözleşme bitirdi, ödül/olay geliri de büyüdü; pay yine yaklaşık %2. Bu ölçüm sözleşme ödülü artışının oyuncuya yetip yetmediğini göstermiyor.
- Akın dalgası oyun sonrasını sertleştirdi: filo harcaması arttı, kasa ölçüm sonunda düştü (5007 → 2703). Dalga adımı (12 gün) ve tavanı (6) Aftermath.cs sabitleri; elle oynayışta ağır gelirse ilk bakılacak yer.
- Bot «Gri İz» zincirini ve kadim zincirleri BİTİREMEDİ (epilogue 0/1, ancient 0/5): bot teslimat, bekleme, bölge yatıştırma, adlı yer haritalama adımlarını oynamıyor ve önerilen hedefi izlemiyor. Zincirin oynanabilirliği testle (yerleşme, izleyicide görünme, her adımda savaşsız yol) doğrulandı, baştan sona oynanarak değil.
- Açık hedef sayısı 38'den 33'e indi ama hâlâ kısalmıyor; öncelik artık izleyicideki «önerilen hedef» satırıyla veriliyor (bot bunu kullanmaz).

### Çeşitlilik, önce (commit fe6de6cb)

Sistem karakteri: yok (eski sürüm). 200 sistem, yeni oyun.

| Tohum | Ayrı içerik profili | Komşusuyla aynı profil | Sinyalsiz sistem | Hiçbir şeyi olmayan | Ayrı tam imza | Komşusuyla aynı tam imza | Sinyal türü |
|---|---|---|---|---|---|---|---|
| 1 | 135 | 8 (%4) | 69 | 5 | 199 | 0 (%0) | 4 |
| 2 | 135 | 8 (%4) | 70 | 5 | 197 | 0 (%0) | 4 |
| 3 | 138 | 4 (%2) | 71 | 2 | 200 | 0 (%0) | 4 |
| 4 | 140 | 9 (%5) | 70 | 3 | 197 | 0 (%0) | 4 |

### Çeşitlilik, sonra

Sistem karakteri: var. 200 sistem, yeni oyun.

| Tohum | Ayrı içerik profili | Komşusuyla aynı profil | Sinyalsiz sistem | Hiçbir şeyi olmayan | Ayrı tam imza | Komşusuyla aynı tam imza | Sinyal türü |
|---|---|---|---|---|---|---|---|
| 1 | 175 | 0 (%0) | 14 | 0 | 200 | 0 (%0) | 7 |
| 2 | 176 | 0 (%0) | 18 | 0 | 200 | 0 (%0) | 7 |
| 3 | 174 | 0 (%0) | 23 | 0 | 200 | 0 (%0) | 7 |
| 4 | 172 | 6 (%3) | 14 | 0 | 200 | 0 (%0) | 7 |

### Aynı ölçümün yeniden koşusu (ayrıntı)

Üreten: `--postgame 45 15 1,2,3,4 200 45` (2026-12-14 07:12). 4 oyun, 200 sistem, Normal zorluk, 60 Hz.
Ölçüm oyuncusu bölüm 17'deki bot + görev izleyicisinde görünen yan hikâyeyi, söylentiyi ve bilinen benzersiz olayı kovalar (12 dk ilerlemezse 45 dk bırakır).
Ana görevde bir adımda 45 dk takılırsa adım ölçüm aracınca tamamlanır (seçimde ilk uygun seçenek, son mühür). Ardından 15 saat daha oynanır.
VARSAYIM: bot gemi yükseltmediği için çağına uygun güç ölçüm aracınca verilir (2. çağ ağır firkateyn + 2 eşlik, 3. çağ ağır kruvazör + 5, 4. çağ zırhlı + 8, 5. çağ ve ana hikâye sonrası zırhlı + 8-12); amiral gemisi kaybedilirse yeniden verilir, eşlikler yalnız çağ değişiminde tamamlanır. Bedeli ödenmez (bakım ve maaş işler), bu yüzden «filo gemisi» harcaması eksik görünür.
Sistem sayımında «tek seferlik içerik» = açılabilir yan hikâye çapası/hedefi, bitmemiş benzersiz olay, okunmamış kadim yer, bitmemiş sinyal. «Boş sistem» = tek seferlik içerik yok VE istasyon yok (sözleşme alınamaz). Kamp (yeniden doğar) ve görülecek yer (6 günde bir yenilenir) tekrarlayan dolgu olarak ayrı sayılır.

| Seed | Ana hikâye bitti (sa) | Doğal adım | Zorla tamamlanan | Yan yay bitti (ana sonu → sonra) | Benzersiz olay (ana sonu → sonra) | Sözleşme (ana sonu → sonra) |
|---:|---:|---:|---:|---|---|---|
| 1 | 16.3 | 42 | 15 | 7 → 11 / 45 | 4 → 11 / 35 | 33 → 36 |
| 2 | 16.7 | 39 | 19 | 6 → 9 / 45 | 4 → 9 / 35 | 20 → 23 |
| 3 | 13.4 | 51 | 10 | 5 → 7 / 45 | 7 → 11 / 35 | 2 → 18 |
| 4 | 14.8 | 47 | 13 | 11 → 11 / 45 | 8 → 8 / 35 | 28 → 28 |

Yan yay türleri (bitti: ana sonu → ölçüm sonu, toplam; ortalama):

| Tür | Toplam | Ana hikâye bitince biten | Ölçüm sonunda biten | Kalan |
|---|---:|---:|---:|---:|
| alien | 5 | 0.0 | 0.3 | 4.8 |
| ancient | 5 | 0.0 | 0.0 | 5.0 |
| epilogue (ana sonrası) | 1 | 0.0 | 0.0 | 1.0 |
| side | 10 | 3.3 | 3.8 | 6.3 |
| tale | 16 | 4.0 | 4.8 | 11.3 |
| tale (ana sonrası) | 8 | 0.0 | 0.8 | 7.3 |

Zorla tamamlanan ana adımlar (bot o adımı oynayamadı; ölçüm hatası değil, hangi adım türlerinin bota zor geldiğini gösterir): seed 1: m2_refugees, m3_chime, m3_trust, m3_listen, m3_split, m3_after_vela, m3_herald, m3_dream, m4_forge, m4_lastnight, m4_wake, m4_orun, m4_trace, m4_lastkeeper, m4_choice; seed 2: m2_refugees, m3_chime, m3_trust, m3_listen, m3_voyage, m3_split, m3_border, m3_spark, m3_after_vela, m3_night, m3_herald, m3_warmth, m4_forge, m4_lastnight, m4_wake, m4_orun, m4_trace, m4_lastkeeper, m4_choice; seed 3: m2_refugees, m3_chime, m3_trust, m3_listen, m3_tally, m3_night, m3_parley, m3_herald, m4_forge, m4_choice; seed 4: m3_chime, m3_trust, m3_listen, m3_split, m3_tally, m3_after_vela, m3_night, m3_herald, m4_forge, m4_raven_spared, m4_storm, m4_lastnight, m4_choice

Ana hikâye bittikten sonra açık hedef (izleyicideki yan hikâye + söylenti + bilinen benzersiz olay; sözleşme ayrı), dakika payı:

| Seed | Ölçülen dk | Hikâyesiz dk (yan/söylenti/olay yok) | Yalnız sözleşmeyle geçen dk | Hiç hedef yok dk | Hedeften vazgeçme (12 dk ilerleme yok) | Vazgeçme (yol tehlikeli) | Gemi kaybı (ana hikâye / sonrası) |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 900 | 0 (%0) | 0 (%0) | 0 (%0) | 46 | 427 | 267 / 29 |
| 2 | 900 | 0 (%0) | 0 (%0) | 0 (%0) | 22 | 296 | 486 / 23 |
| 3 | 900 | 0 (%0) | 0 (%0) | 0 (%0) | 34 | 343 | 185 / 10 |
| 4 | 900 | 0 (%0) | 0 (%0) | 0 (%0) | 8 | 463 | 161 / 12 |

Açık hedef sayısı, ana hikâye sonrası saat (ortalama: toplam / yan / söylenti / olay / sözleşme):

| Saat | Toplam | Yan hikâye | Söylenti | Benzersiz olay | Sözleşme |
|---:|---:|---:|---:|---:|---:|
| 0.5 | 33.0 | 14.5 | 2.3 | 13.0 | 3.3 |
| 1.0 | 33.0 | 14.8 | 2.0 | 13.0 | 3.3 |
| 2.0 | 33.5 | 15.5 | 1.5 | 13.3 | 3.3 |
| 3.0 | 33.3 | 15.3 | 1.5 | 13.3 | 3.3 |
| 4.0 | 33.3 | 15.3 | 1.5 | 13.3 | 3.3 |
| 5.0 | 33.3 | 15.3 | 1.5 | 13.3 | 3.3 |
| 6.0 | 32.8 | 15.5 | 1.3 | 12.8 | 3.3 |
| 7.0 | 32.8 | 15.5 | 1.3 | 12.8 | 3.3 |
| 8.0 | 32.8 | 15.3 | 1.3 | 12.8 | 3.5 |
| 9.0 | 33.0 | 15.3 | 1.3 | 13.0 | 3.5 |
| 10.0 | 32.5 | 15.0 | 1.3 | 13.0 | 3.3 |
| 11.0 | 32.3 | 15.3 | 1.3 | 12.8 | 3.0 |
| 12.0 | 31.8 | 15.0 | 1.3 | 12.5 | 3.0 |
| 13.0 | 31.8 | 15.0 | 1.3 | 12.5 | 3.0 |
| 14.0 | 32.0 | 15.0 | 1.3 | 12.5 | 3.3 |
| 15.0 | 32.3 | 15.0 | 1.3 | 12.5 | 3.5 |

Sistem sayımı (ortalama; ana hikâye bitince → ölçüm sonunda):

| Ölçü | Ana hikâye bitince | Ölçüm sonunda |
|---|---:|---:|
| Ziyaret edilen sistem | 117.8 | 133.3 |
| İstasyonlu sistem (sözleşme alınabilir) | 173.8 | 173.8 |
| Açılabilir yan hikâye (çapa ya da hedef) | 32.5 | 28.8 |
| Kilitli yan hikâye (çağ/ana sonrası/aile şartı) | 8.3 | 9.5 |
| Bitmemiş benzersiz olay | 29.3 | 25.3 |
| Okunmamış kadim yer | 38.5 | 36.8 |
| Bitmemiş sinyal | 182.0 | 182.0 |
| Tek seferlik içeriği olan sistem | 199.8 | 199.3 |
| Aktif kamp (tekrarlar) | 196.8 | 199.8 |
| Görülecek yer açık (6 günde yenilenir) | 198.5 | 199.3 |
| **BOŞ sistem** (tek seferlik yok, istasyon yok) | 0.0 | 0.0 |
|   bunların ziyaret edilmiş olanı | 0.0 | 0.0 |
| Haritalanmamış adlı yeri olan sistem (14.12) | 190.0 | 186.5 |
| Eski tanımla tek seferlik içerikli sistem (adlı yer sayılmadan) | 195.8 | 193.5 |
| Eski tanımla BOŞ sistem (adlı yer sayılmadan) | 0.0 | 0.0 |
| Eski tanımla yalnız sözleşme + dolgu | 4.3 | 6.5 |
|   bunların yalnız kamp/görülecek yer dolgusu olanı | 0.0 | 0.0 |

İstasyonsuz ve tek seferlik içeriksiz sistem payı (ölçüm sonu): %0. İstasyonlu sistem de sayılırsa «sözleşme dışında yapacak bir şey yok» olan sistem: 0.8 (%0).

Tükenme eğrisi: ilk kez girilen sistemlerde tek seferlik içerik bulunma oranı, o ana kadar ziyaret edilen sistem sayısına göre (tüm oyun boyunca):

| Ziyaret edilen sistem | İlk girişte içerik bulunan % | Örnek |
|---|---:|---:|
| 1-20 | %100 | 76 |
| 21-40 | %100 | 80 |
| 41-60 | %100 | 80 |
| 61-80 | %100 | 80 |
| 81-100 | %100 | 80 |
| 101-130 | %100 | 113 |
| 131-160 | %100 | 20 |

Ana hikâye sonrası sistem girişi: 245 giriş, tek seferlik içerik bulunan %99; bunların ilk ziyareti 16, içerik bulunan %100.

Gelir ve harcama (saat başına, ortalama; ana hikâye boyunca → sonrası):

| Kalem | Ana hikâye boyunca / sa | Ana hikâye sonrası / sa |
|---|---:|---:|
| ana görev ödemesi | -1015 | 0 |
| araştırma yatırımı | -590 | -67 |
| filo gemisi | -7143 | -5280 |
| maaş/bakım/ceza (−) | -1740 | -1375 |
| mühimmat | -569 | -1185 |
| onarım | -1341 | -895 |
| satış | 811 | 1197 |
| sözleşme | 494 | 184 |
| teminat | -161 | -31 |
| ödül/olay (+) | 11393 | 7318 |

| Ölçü | Ana hikâye bitince | Ölçüm sonunda |
|---|---:|---:|
| Kasa (¢) | 4530 | 2703 |
| Öğrenilen teknoloji / toplam | 37.0 / 67 | 43.5 / 67 |
| Harcanmamış araştırma puanı | 59 | 64 |
| Çağ | 4.0 | – |
| Filo gemisi (komuta tavanı) | 2.0 (28.0) | 2.5 |
| Ambardaki ödül parçası | 114.8 | 162.5 |
| Korsan leşi | 1129 | 1831 |

Ana hikâye sonrası biten yan yaylar: seed 1: lastcargo, lighthouse, al_slow, t_smuggler; seed 2: t_rogue_ai, t_hollow_moon, t_duel; seed 3: t_casino, t_famine; seed 4: yok

Simülasyon: 1508 sn gerçek süre / oyun.
