# Uzay: ana görev sonrası ölçümü

## 20. Ana görev sonrası: boşluk ölçümü

Üreten: `--postgame 45 15 1,2,3,4 200 45` (2026-12-14 06:15). 4 oyun, 200 sistem, Normal zorluk, 60 Hz.
Ölçüm oyuncusu bölüm 17'deki bot + görev izleyicisinde görünen yan hikâyeyi, söylentiyi ve bilinen benzersiz olayı kovalar (12 dk ilerlemezse 45 dk bırakır).
Ana görevde bir adımda 45 dk takılırsa adım ölçüm aracınca tamamlanır (seçimde ilk uygun seçenek, son mühür). Ardından 15 saat daha oynanır.
VARSAYIM: bot gemi yükseltmediği için çağına uygun güç ölçüm aracınca verilir (2. çağ ağır firkateyn + 2 eşlik, 3. çağ ağır kruvazör + 5, 4. çağ zırhlı + 8, 5. çağ ve ana hikâye sonrası zırhlı + 8-12); amiral gemisi kaybedilirse yeniden verilir, eşlikler yalnız çağ değişiminde tamamlanır. Bedeli ödenmez (bakım ve maaş işler), bu yüzden «filo gemisi» harcaması eksik görünür.
Sistem sayımında «tek seferlik içerik» = açılabilir yan hikâye çapası/hedefi, bitmemiş benzersiz olay, okunmamış kadim yer, bitmemiş sinyal. «Boş sistem» = tek seferlik içerik yok VE istasyon yok (sözleşme alınamaz). Kamp (yeniden doğar) ve görülecek yer (6 günde bir yenilenir) tekrarlayan dolgu olarak ayrı sayılır.

| Seed | Ana hikâye bitti (sa) | Doğal adım | Zorla tamamlanan | Yan yay bitti (ana sonu → sonra) | Benzersiz olay (ana sonu → sonra) | Sözleşme (ana sonu → sonra) |
|---:|---:|---:|---:|---|---|---|
| 1 | 18.0 | 41 | 18 | 12 → 13 / 44 | 4 → 4 / 35 | 41 → 49 |
| 2 | 17.2 | 42 | 17 | 8 → 14 / 44 | 5 → 6 / 35 | 28 → 29 |
| 3 | 15.3 | 45 | 13 | 10 → 12 / 44 | 5 → 7 / 35 | 8 → 38 |
| 4 | 15.1 | 44 | 16 | 12 → 12 / 44 | 8 → 8 / 35 | 4 → 5 |

Yan yay türleri (bitti: ana sonu → ölçüm sonu, toplam; ortalama):

| Tür | Toplam | Ana hikâye bitince biten | Ölçüm sonunda biten | Kalan |
|---|---:|---:|---:|---:|
| alien | 5 | 0.0 | 0.0 | 5.0 |
| ancient | 5 | 0.0 | 0.0 | 5.0 |
| side | 10 | 4.3 | 5.0 | 5.0 |
| tale | 16 | 6.3 | 7.0 | 9.0 |
| tale (ana sonrası) | 8 | 0.0 | 0.8 | 7.3 |

Zorla tamamlanan ana adımlar (bot o adımı oynayamadı; ölçüm hatası değil, hangi adım türlerinin bota zor geldiğini gösterir): seed 1: m2_refugees, m3_chime, m3_trust, m3_voyage, m3_vault, m3_night, m3_parley, m3_herald, m3_warmth, m3_dream, m4_forge, m4_raven_spared, m4_lastnight, m4_wake, m4_orun, m4_trace, m4_lastkeeper, m4_choice; seed 2: m1_read, m3_chime, m3_trust, m3_voyage, m3_split, m3_gift, m3_night, m3_parley, m3_herald, m3_warmth, m3_dream, m4_forge, m4_council, m4_orun, m4_trace, m4_lastkeeper, m4_choice; seed 3: m1_read, m2_refugees, m3_chime, m3_trust, m3_listen, m3_night, m3_parley, m3_herald, m4_forge, m4_lastnight, m4_orun, m4_trace, m4_choice; seed 4: m2_refugees, m3_chime, m3_trust, m3_listen, m3_night, m3_parley, m3_herald, m3_warmth, m3_dream, m4_forge, m4_raven_spared, m4_lastnight, m4_wake, m4_orun, m4_trace, m4_choice

Ana hikâye bittikten sonra açık hedef (izleyicideki yan hikâye + söylenti + bilinen benzersiz olay; sözleşme ayrı), dakika payı:

| Seed | Ölçülen dk | Hikâyesiz dk (yan/söylenti/olay yok) | Yalnız sözleşmeyle geçen dk | Hiç hedef yok dk | Hedeften vazgeçme (12 dk ilerleme yok) | Vazgeçme (yol tehlikeli) | Gemi kaybı (ana hikâye / sonrası) |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 900 | 0 (%0) | 0 (%0) | 0 (%0) | 13 | 551 | 340 / 21 |
| 2 | 900 | 0 (%0) | 0 (%0) | 0 (%0) | 23 | 505 | 314 / 34 |
| 3 | 900 | 0 (%0) | 0 (%0) | 0 (%0) | 24 | 405 | 209 / 22 |
| 4 | 900 | 0 (%0) | 0 (%0) | 0 (%0) | 28 | 597 | 215 / 6 |

Açık hedef sayısı, ana hikâye sonrası saat (ortalama: toplam / yan / söylenti / olay / sözleşme):

| Saat | Toplam | Yan hikâye | Söylenti | Benzersiz olay | Sözleşme |
|---:|---:|---:|---:|---:|---:|
| 0.5 | 37.8 | 15.3 | 1.5 | 17.0 | 4.0 |
| 1.0 | 38.0 | 15.8 | 1.5 | 17.0 | 3.8 |
| 2.0 | 38.5 | 16.3 | 1.5 | 17.3 | 3.5 |
| 3.0 | 38.3 | 16.0 | 1.3 | 17.3 | 3.8 |
| 4.0 | 38.3 | 16.0 | 1.3 | 17.3 | 3.8 |
| 5.0 | 38.5 | 16.3 | 1.3 | 17.3 | 3.8 |
| 6.0 | 38.8 | 16.3 | 1.3 | 17.5 | 3.8 |
| 7.0 | 38.8 | 16.3 | 1.3 | 17.5 | 3.8 |
| 8.0 | 38.8 | 16.3 | 1.3 | 17.5 | 3.8 |
| 9.0 | 38.8 | 16.3 | 1.3 | 17.5 | 3.8 |
| 10.0 | 38.8 | 16.3 | 1.3 | 17.5 | 3.8 |
| 11.0 | 38.8 | 16.3 | 1.3 | 17.5 | 3.8 |
| 12.0 | 38.8 | 16.3 | 1.3 | 17.5 | 3.8 |
| 13.0 | 38.8 | 16.3 | 1.3 | 17.5 | 3.8 |
| 14.0 | 38.3 | 16.0 | 1.3 | 17.3 | 3.8 |
| 15.0 | 38.3 | 16.0 | 1.3 | 17.3 | 3.8 |

Sistem sayımı (ortalama; ana hikâye bitince → ölçüm sonunda):

| Ölçü | Ana hikâye bitince | Ölçüm sonunda |
|---|---:|---:|
| Ziyaret edilen sistem | 146.3 | 153.8 |
| İstasyonlu sistem (sözleşme alınabilir) | 173.8 | 173.8 |
| Açılabilir yan hikâye (çapa ya da hedef) | 28.5 | 26.5 |
| Kilitli yan hikâye (çağ/ana sonrası/aile şartı) | 8.0 | 8.5 |
| Bitmemiş benzersiz olay | 29.5 | 28.8 |
| Okunmamış kadim yer | 38.3 | 37.8 |
| Bitmemiş sinyal | 130.0 | 130.0 |
| Tek seferlik içeriği olan sistem | 158.5 | 158.3 |
| Aktif kamp (tekrarlar) | 197.5 | 199.5 |
| Görülecek yer açık (6 günde yenilenir) | 198.0 | 199.8 |
| **BOŞ sistem** (tek seferlik yok, istasyon yok) | 4.0 | 4.0 |
|   bunların ziyaret edilmiş olanı | 3.0 | 3.0 |
|   bunların yalnız kamp/görülecek yer dolgusu olanı | 4.0 | 4.0 |

İstasyonsuz ve tek seferlik içeriksiz sistem payı (ölçüm sonu): %2. İstasyonlu sistem de sayılırsa «sözleşme dışında yapacak bir şey yok» olan sistem: 41.8 (%21).

Tükenme eğrisi: ilk kez girilen sistemlerde tek seferlik içerik bulunma oranı, o ana kadar ziyaret edilen sistem sayısına göre (tüm oyun boyunca):

| Ziyaret edilen sistem | İlk girişte içerik bulunan % | Örnek |
|---|---:|---:|
| 1-20 | %79 | 76 |
| 21-40 | %79 | 80 |
| 41-60 | %80 | 80 |
| 61-80 | %79 | 80 |
| 81-100 | %84 | 80 |
| 101-130 | %84 | 120 |
| 131-160 | %85 | 91 |
| 161-201 | %100 | 4 |

Ana hikâye sonrası sistem girişi: 834 giriş, tek seferlik içerik bulunan %87; bunların ilk ziyareti 8, içerik bulunan %87.

Gelir ve harcama (saat başına, ortalama; ana hikâye boyunca → sonrası):

| Kalem | Ana hikâye boyunca / sa | Ana hikâye sonrası / sa |
|---|---:|---:|
| ana görev ödemesi | -854 | 0 |
| araştırma yatırımı | -838 | -67 |
| filo gemisi | -8658 | -3160 |
| maaş/bakım/ceza (−) | -1577 | -1002 |
| mühimmat | -968 | -963 |
| onarım | -1557 | -632 |
| satış | 1045 | 803 |
| sözleşme | 309 | 152 |
| teminat | -142 | -51 |
| ödül/olay (+) | 13270 | 5053 |

| Ölçü | Ana hikâye bitince | Ölçüm sonunda |
|---|---:|---:|
| Kasa (¢) | 4587 | 5007 |
| Öğrenilen teknoloji / toplam | 38.8 / 67 | 42.8 / 67 |
| Harcanmamış araştırma puanı | 39 | 61 |
| Çağ | 4.0 | – |
| Filo gemisi (komuta tavanı) | 0.5 (28.0) | 0.3 |
| Ambardaki ödül parçası | 139.8 | 195.0 |
| Korsan leşi | 1422 | 2051 |

Ana hikâye sonrası biten yan yaylar: seed 1: t_chisel; seed 2: t_tags, t_chisel, t_experiment, t_horizon, deepwell, lighthouse; seed 3: t_chisel, deepwell; seed 4: yok

Simülasyon: 1306 sn gerçek süre / oyun.

Okuma notu (14.12): bot ana hikâyeyi 15-18 saatte bitirdi (tasarım hedefi ~30 sa; 13-18 adım araçla tamamlandı) ve yan içeriğin %24'ünü tüketti, kadim zincir ve uzaylı yaylarının hiçbirini bitiremedi. Kalan içerik sayıları bu yüzden üst sınır. Hedefsiz dakika 0: izleyicide ortalama 38 açık kalem var ve 15 saatte kısalmıyor (yol tehlikeli vazgeçmeleri oyun başına 405-597). Ana hikâye sonrasına özel içerik yalnız 8 yol hikâyesi (17 adım); tek seferlik içerik bitince geriye kamp (10 günde yeniden doğar), görülecek yer (6 günde yenilenir) ve sözleşme (gelirin %2,5'i) kalır. Tam boş sistem 4/200, yalnız sözleşme + dolgu sunan 42/200. Özet ve öneriler: https://claude.ai/artifact/Q8CfY4jrfHp8KrFrfjutKk

