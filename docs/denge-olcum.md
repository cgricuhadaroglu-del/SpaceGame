# Uzay: ölçüm turu

## 17. Ölçüm turu: ilk saatler (ölçüm oyuncusu)

Üreten: `dotnet run -c Release --project tools/Uzay.Balance -- --measure 120` (2026-12-14 03:45). 5 oyun, seed 1, 2, 3, 4, 5, 100 sistem, Normal zorluk, 60 Hz.
Oyuncu kurallı bir yapay zekâ: kazar ve en iyi fiyata satar, yakın teslimat ve av sözleşmesi alır, 75 birimdeki korsanla dövüşür (gövde %30 altında kaçar),
ana görevin hedef sistemine ve noktasına gider (bir adımda 8 dk takılırsa 8 dk kazanca döner), seçimlerde ilk uygun seçeneği alır, yeni sistemi tarar,
6 dk sonra komşu sisteme geçer (düşman gücü kendisinin 3 katını aşan sistemden hemen geri döner), istasyonda onarır, maaş öder, en ucuz açık teknolojiyi öğrenir, kenarda para varsa araştırmaya yatırır ve filo gemisi alır.
Gemi yükseltmesi, doktrin ağı, subay, üs, koloni, anomali ve kadim yer okuması YAPMAZ. Sayılar insan hissi değil, kuralların izin verdiği tempo.

Ortalama (tüm oyunlar), 15 dakikada bir:

| Dakika | Kredi | Kredi + filo değeri | Araştırma puanı (toplam) | Teknoloji | Çağ | Filo gemisi | Komuta puanı | Leş | Kayıp | Sistem | Sözleşme | Ana görev adımı |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 0 | 400 | 400 | 0 | 0.0 | 1.0 | 0.0 | 0.0/12.0 | 0.0 | 0.0 | 1.0 | 0.0 | 0.0 |
| 15 | 3153 | 3633 | 46 | 3.0 | 1.0 | 0.2 | 0.2/16.8 | 17.2 | 1.8 | 16.8 | 2.6 | 4.8 |
| 30 | 3921 | 4881 | 90 | 4.6 | 1.2 | 0.4 | 0.4/19.2 | 30.4 | 2.8 | 25.0 | 5.2 | 7.4 |
| 45 | 2738 | 5138 | 113 | 4.6 | 1.2 | 1.0 | 1.0/19.2 | 38.4 | 4.2 | 27.6 | 7.8 | 8.2 |
| 60 | 3119 | 4079 | 141 | 5.0 | 1.4 | 0.4 | 0.4/20.8 | 47.6 | 6.6 | 30.4 | 9.4 | 8.4 |
| 75 | 3381 | 4341 | 159 | 5.0 | 1.6 | 0.4 | 0.4/20.8 | 56.6 | 9.4 | 34.6 | 9.4 | 8.6 |
| 90 | 3487 | 4447 | 175 | 7.0 | 1.6 | 0.4 | 0.4/20.8 | 65.0 | 11.6 | 38.6 | 9.4 | 9.8 |
| 105 | 3058 | 4498 | 180 | 7.2 | 1.6 | 0.6 | 0.6/20.8 | 69.8 | 12.2 | 41.8 | 9.4 | 9.8 |
| 120 | 3229 | 4189 | 184 | 7.4 | 1.6 | 0.4 | 0.4/20.8 | 70.8 | 13.4 | 42.0 | 9.4 | 11.2 |

Para akışı (saat başına, ortalama). Kalemler ölçüm oyuncusunun kasa defterinden; «ödül/olay» ve «maaş/bakım/ceza» istasyon dışında kendiliğinden olan değişimler (av ödülü, olay, günlük gider):

| Kalem | Değer |
|---|---:|
| araştırma yatırımı / saat | -3150 |
| filo gemisi / saat | -2400 |
| maaş/bakım/ceza (−) / saat | -650 |
| onarım / saat | -618 |
| satış / saat | 1294 |
| sözleşme / saat | 1649 |
| teminat / saat | -1117 |
| ödül/olay (+) / saat | 6287 |
| Kasa artışı / saat | 1415 |
| Satın alınan filo gemisi (toplam) | 2.0 |
| Girip geri dönülen sistem (düşman gücü 3 katından fazla) | 38.6 |

Savaş süresi (oyunun savaş izleyicisi; 5 sn sakinlikte biter):

| Savaş sayısı | Saatte | Ortalama sn | Medyan sn | En uzun sn | 60 sn üstü | 10 dk üstü | Oyuncu düştü |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 186 | 18.6 | 24 | 18 | 218 | 11 | 0 | 67 |

Öğrenilen teknolojiler (ilk oyun, dakika): t_sensors 10, t_kits 11, t_scout_drive 13, t_logistics 16, t_tactics 21

Ana görev: seed 1: hikâye açık, son adım `m1_table`; seed 2: hikâye açık, son adım `m2_outfit`; seed 3: hikâye açık, son adım `m2_shardrain`; seed 4: hikâye açık, son adım `m2_route`; seed 5: hikâye açık, son adım `m1_read`

Simülasyon hızı: 16 sn gerçek süre / oyun (458× gerçek zaman).

## 19. Filo büyüklüğü takvimi

Kullanıcı kararı (14.12): motor 200+ gemiyi kaldırır, ama oyuncunun tek başına 200 gemiye ulaşması çok zor olmalı.
Komuta puanı en çok: taban 12, kaptan seviyesi 2×4, araştırma 2×4, komuta doktrini 4×4, filo komutanı 10, 4 grup komutanı 20, kendi cumhuriyeti 16 = 90; sonrası tersaneli her üs +4.
Gemi başı bakım 30 gemiden sonra artar (90 gemide 2 kat, 200 gemide 3,8 kat). Hesap iyimser: tüm para gemiye gider, kayıp ve onarım yok.

interceptor (2400 ¢, günlük bakım 17 ¢, 1 komuta puanı), ölçülen erken oyun geliri: saatte 6965 ¢

| Gemi | Gerekli komuta puanı | Saatlik bakım | Ulaşma süresi |
|---:|---:|---:|---|
| 10 | 10 | 2040 ¢ | 4 saat |
| 30 | 30 | 6120 ¢ | 23 saat |
| 60 | 60 | 18360 ¢ | ulaşılamaz (bakım geliri aşar) |
| 100 | 100 + 3 tersaneli üs | 44200 ¢ | ulaşılamaz (bakım geliri aşar) |
| 150 | 150 + 15 tersaneli üs | 91800 ¢ | ulaşılamaz (bakım geliri aşar) |
| 200 | 200 + 28 tersaneli üs | 156400 ¢ | ulaşılamaz (bakım geliri aşar) |

200 gemiyi yalnız ayakta tutmak saatte 156400 ¢ gelir ister (ölçülen erken oyun gelirinin 22.5 katı).

interceptor (2400 ¢, günlük bakım 17 ¢, 1 komuta puanı), geç oyun geliri (TAHMİN: ölçülenin 5 katı): saatte 34823 ¢

| Gemi | Gerekli komuta puanı | Saatlik bakım | Ulaşma süresi |
|---:|---:|---:|---|
| 10 | 10 | 2040 ¢ | 1 saat |
| 30 | 30 | 6120 ¢ | 3 saat |
| 60 | 60 | 18360 ¢ | 6 saat |
| 100 | 100 + 3 tersaneli üs | 44200 ¢ | ulaşılamaz (bakım geliri aşar) |
| 150 | 150 + 15 tersaneli üs | 91800 ¢ | ulaşılamaz (bakım geliri aşar) |
| 200 | 200 + 28 tersaneli üs | 156400 ¢ | ulaşılamaz (bakım geliri aşar) |

200 gemiyi yalnız ayakta tutmak saatte 156400 ¢ gelir ister (ölçülen erken oyun gelirinin 22.5 katı).

heavy_frigate (9870 ¢, günlük bakım 69 ¢, 2 komuta puanı), geç oyun geliri (TAHMİN), orta gemi: saatte 34823 ¢

| Gemi | Gerekli komuta puanı | Saatlik bakım | Ulaşma süresi |
|---:|---:|---:|---|
| 10 | 20 | 8280 ¢ | 4 saat |
| 30 | 60 | 24840 ¢ | 14 saat |
| 60 | 120 + 8 tersaneli üs | 74520 ¢ | ulaşılamaz (bakım geliri aşar) |
| 100 | 200 + 28 tersaneli üs | 179400 ¢ | ulaşılamaz (bakım geliri aşar) |
| 150 | 300 + 53 tersaneli üs | 372600 ¢ | ulaşılamaz (bakım geliri aşar) |
| 200 | 400 + 78 tersaneli üs | 634800 ¢ | ulaşılamaz (bakım geliri aşar) |

200 gemiyi yalnız ayakta tutmak saatte 634800 ¢ gelir ister (ölçülen erken oyun gelirinin 91.1 katı).

