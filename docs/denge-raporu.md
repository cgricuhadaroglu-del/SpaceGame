# Uzay: denge raporu

Üreten: tools/Uzay.Balance (seed 42, 2026-12-13 20:55). Sayılar oyunun verisinden ve kurallarından hesaplanır; tahmin değil, ama düellolar basit yapay zekâyla oynanır (oyuncu daha iyi ya da kötü uçabilir).

## 1. Gemiler

| Tasarım | Gövde | Fiyat ¢ | Gövde can | Kalkan | DPS | Son hız | İvme | Kargo | Enerji ± | Tayfa |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| ash_shade | scout | 2610 | 280 | 0 | 30.0 | 24.4 | 14.6 | 10 | +4 | 5 |
| battleship | battleship | 83800 | 5292 | 240 | 989.8 | 10.2 | 6.1 | 25 | +33 | 44 |
| battleship_mk2 | battleship | 191900 | 7222 | 600 | 2431.8 | 10.0 | 6.0 | 25 | +77 | 44 |
| battleship_mk3 | battleship | 196700 | 7462 | 600 | 2431.8 | 9.8 | 5.9 | 25 | +76.5 | 44 |
| bulk_freighter | freighter | 7550 | 860 | 60 | 36.0 | 15.2 | 9.1 | 110 | +9 | 7 |
| deep_miner | miner | 7340 | 817 | 60 | 30.0 | 16.8 | 10.1 | 50 | +3 | 10 |
| defense_tower | tower | 2750 | 535 | 60 | 72.0 | 4.5 | 2.7 | 0 | +2 | 6 |
| dreadnought | dreadnought | 307550 | 11118 | 1050 | 2642.4 | 15.9 | 9.5 | 35 | +53 | 37 |
| dreadnought_mk3 | dreadnought | 314550 | 11478 | 1050 | 2642.4 | 15.5 | 9.3 | 35 | +52 | 37 |
| drone_fighter | drone | 1400 | 112 | 0 | 30.0 | 25.0 | 15.0 | 0 | +7 | 4 |
| escort_carrier | cruiser | 46750 | 3870 | 150 | 28.0 | 16.8 | 10.1 | 15 | +30 | 10 |
| fleet_carrier | carrier | 43300 | 2729 | 120 | 72.0 | 15.0 | 9.0 | 70 | +7 | 16 |
| fleet_carrier_mk2 | carrier | 55300 | 3440 | 120 | 72.0 | 16.0 | 9.6 | 70 | +1 | 16 |
| heavy_cruiser | cruiser | 32120 | 2542 | 120 | 441.1 | 14.2 | 8.5 | 15 | +20 | 20 |
| heavy_cruiser_mk2 | cruiser | 57400 | 3440 | 210 | 713.1 | 14.1 | 8.5 | 15 | +1 | 20 |
| heavy_cruiser_mk3 | cruiser | 60900 | 3620 | 210 | 713.1 | 13.7 | 8.2 | 15 | +0.5 | 20 |
| heavy_frigate | frigate | 9870 | 946 | 60 | 126.6 | 15.5 | 9.3 | 6 | +1 | 11 |
| heavy_frigate_mk2 | frigate | 16490 | 951 | 95 | 118.4 | 20.6 | 12.4 | 6 | 0 | 11 |
| heavy_hauler | hauler | 6050 | 740 | 60 | 60.0 | 13.7 | 8.2 | 40 | +12 | 8 |
| interceptor | interceptor | 2400 | 194 | 0 | 45.0 | 17.0 | 10.2 | 2 | +6 | 5 |
| interceptor_mk2 | interceptor | 5090 | 199 | 0 | 94.0 | 16.2 | 9.7 | 2 | +3 | 5 |
| light_scout | scout | 2830 | 255 | 0 | 30.0 | 23.8 | 14.3 | 10 | +1 | 6 |
| mining_barge | hauler | 5950 | 730 | 60 | 0.0 | 13.7 | 8.2 | 40 | +8 | 8 |
| orgu_cekirdek | cruiser | 86751 | 2369 | 360 | 190.2 | 14.7 | 8.8 | 24 | +6 | 25 |
| orgu_dugum | frigate | 30446 | 653 | 120 | 76.8 | 24.4 | 14.6 | 9 | +3 | 12 |
| orgu_igne | interceptor | 7641 | 165 | 0 | 23.4 | 33.5 | 20.1 | 3 | +8 | 5 |
| patrol_corvette | corvette | 6870 | 483 | 60 | 35.8 | 17.8 | 10.7 | 8 | +11 | 9 |
| pirate_bomber | corvette | 6440 | 310 | 0 | 34.2 | 16.8 | 10.1 | 8 | +5 | 5 |
| pirate_brute | corvette | 4280 | 382 | 0 | 5.2 | 17.0 | 10.2 | 8 | +6 | 4 |
| pirate_raider | scout | 2260 | 265 | 0 | 30.0 | 12.8 | 7.7 | 10 | +9 | 4 |
| pirate_sniper | scout | 2450 | 223 | 0 | 15.3 | 13.5 | 8.1 | 10 | +9 | 4 |
| strike_destroyer | destroyer | 11240 | 991 | 60 | 156.6 | 14.5 | 8.7 | 6 | 0 | 13 |
| strike_destroyer_mk2 | destroyer | 16000 | 974 | 60 | 148.4 | 16.7 | 10.0 | 6 | 0 | 13 |
| supply_tender | frigate | 9890 | 657 | 95 | 15.0 | 15.8 | 9.5 | 6 | +10 | 8 |
| unique_filiz | frigate | 119341 | 2473 | 150 | 315.0 | 14.2 | 8.5 | 10 | +26 | 8 |
| unique_gri_kabuk | destroyer | 76437 | 1634 | 150 | 545.4 | 25.4 | 15.2 | 9 | +20 | 11 |
| unique_kor | cruiser | 152876 | 4443 | 300 | 1005.4 | 15.8 | 9.5 | 21 | +39 | 17 |
| unique_sur | carrier | 216624 | 7277 | 1440 | 1260.0 | 19.7 | 11.8 | 57 | +36 | 19 |
| unique_yolcu | corvette | 45331 | 717 | 150 | 230.4 | 42.2 | 25.3 | 10 | +47 | 6 |

## 2. Korsana karşı düello

Her tasarım pirate_raider akıncılarına karşı, açık uzayda, 120 sn sınırla 10 kez dövüşür (iki taraf da korsan yapay zekâsıyla uçar). K: kazandı, Y: yenildi, B: 120 sn içinde sonuç yok; parantezde kazanılan dövüşlerin ortalama süresi, † ile yenilgide ortalama dayanma süresi. Mermi hasarı katı (combat.json damageScale): 0.35.

| Tasarım | 1 akıncı | 2 akıncı | 3 akıncı |
|---|---|---|---|
| ash_shade | K10 Y0 B0 (9 sn) | K0 Y9 B1 †12 sn | K0 Y10 B0 †9 sn |
| battleship | K10 Y0 B0 (3 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (7 sn) |
| battleship_mk2 | K10 Y0 B0 (2 sn) | K10 Y0 B0 (4 sn) | K10 Y0 B0 (6 sn) |
| battleship_mk3 | K10 Y0 B0 (2 sn) | K10 Y0 B0 (4 sn) | K10 Y0 B0 (6 sn) |
| bulk_freighter | K10 Y0 B0 (9 sn) | K8 Y0 B2 (24 sn) | K0 Y7 B3 †36 sn |
| deep_miner | K10 Y0 B0 (10 sn) | K10 Y0 B0 (26 sn) | K0 Y10 B0 †21 sn |
| defense_tower | K10 Y0 B0 (7 sn) | K10 Y0 B0 (14 sn) | K0 Y10 B0 †26 sn |
| dreadnought | K10 Y0 B0 (2 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (6 sn) |
| dreadnought_mk3 | K10 Y0 B0 (2 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (6 sn) |
| drone_fighter | K0 Y1 B9 †8 sn | K0 Y8 B2 †10 sn | K0 Y9 B1 †8 sn |
| escort_carrier | K10 Y0 B0 (10 sn) | K10 Y0 B0 (24 sn) | K2 Y1 B7 (27 sn) †111 sn |
| fleet_carrier | K10 Y0 B0 (8 sn) | K10 Y0 B0 (15 sn) | K10 Y0 B0 (22 sn) |
| fleet_carrier_mk2 | K10 Y0 B0 (8 sn) | K10 Y0 B0 (15 sn) | K10 Y0 B0 (21 sn) |
| heavy_cruiser | K10 Y0 B0 (3 sn) | K10 Y0 B0 (6 sn) | K10 Y0 B0 (8 sn) |
| heavy_cruiser_mk2 | K10 Y0 B0 (2 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (7 sn) |
| heavy_cruiser_mk3 | K10 Y0 B0 (2 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (7 sn) |
| heavy_frigate | K10 Y0 B0 (4 sn) | K10 Y0 B0 (8 sn) | K10 Y0 B0 (13 sn) |
| heavy_frigate_mk2 | K10 Y0 B0 (3 sn) | K10 Y0 B0 (7 sn) | K10 Y0 B0 (11 sn) |
| heavy_hauler | K10 Y0 B0 (7 sn) | K10 Y0 B0 (19 sn) | K3 Y7 B0 (24 sn) †22 sn |
| interceptor | K6 Y0 B4 (8 sn) | K1 Y7 B2 (15 sn) †12 sn | K0 Y10 B0 †11 sn |
| interceptor_mk2 | K10 Y0 B0 (4 sn) | K10 Y0 B0 (9 sn) | K2 Y8 B0 (10 sn) †13 sn |
| light_scout | K10 Y0 B0 (9 sn) | K0 Y10 B0 †13 sn | K0 Y9 B1 †10 sn |
| mining_barge | K0 Y0 B10 | K0 Y10 B0 †23 sn | K0 Y10 B0 †18 sn |
| orgu_cekirdek | K10 Y0 B0 (2 sn) | K10 Y0 B0 (4 sn) | K10 Y0 B0 (6 sn) |
| orgu_dugum | K10 Y0 B0 (4 sn) | K10 Y0 B0 (9 sn) | K10 Y0 B0 (13 sn) |
| orgu_igne | K10 Y0 B0 (21 sn) | K0 Y5 B5 †19 sn | K0 Y6 B4 †12 sn |
| patrol_corvette | K10 Y0 B0 (6 sn) | K10 Y0 B0 (13 sn) | K9 Y0 B1 (21 sn) |
| pirate_bomber | K10 Y0 B0 (9 sn) | K4 Y2 B4 (23 sn) †20 sn | K0 Y10 B0 †15 sn |
| pirate_brute | K10 Y0 B0 (10 sn) | K0 Y5 B5 †17 sn | K0 Y10 B0 †14 sn |
| pirate_sniper | K3 Y7 B0 (10 sn) †12 sn | K0 Y10 B0 †10 sn | K0 Y10 B0 †7 sn |
| strike_destroyer | K10 Y0 B0 (3 sn) | K10 Y0 B0 (7 sn) | K10 Y0 B0 (12 sn) |
| strike_destroyer_mk2 | K10 Y0 B0 (3 sn) | K10 Y0 B0 (7 sn) | K10 Y0 B0 (10 sn) |
| supply_tender | K10 Y0 B0 (16 sn) | K1 Y9 B0 (32 sn) †35 sn | K0 Y10 B0 †22 sn |
| unique_filiz | K10 Y0 B0 (3 sn) | K10 Y0 B0 (6 sn) | K10 Y0 B0 (8 sn) |
| unique_gri_kabuk | K10 Y0 B0 (2 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (6 sn) |
| unique_kor | K10 Y0 B0 (2 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (7 sn) |
| unique_sur | K10 Y0 B0 (3 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (7 sn) |
| unique_yolcu | K10 Y0 B0 (2 sn) | K10 Y0 B0 (6 sn) | K10 Y0 B0 (8 sn) |

## 3. Ticaret makası

Galaksi: 24 sistem. Her mal için başlangıç stoklarıyla orta fiyat (itibar indirimi hariç) en düşük ve en yüksek istasyon, aradaki atlama sayısı ve 20 birimlik yükte brüt kâr.

| Mal | En ucuz | ¢ | En pahalı | ¢ | Atlama | 20 birim kâr ¢ |
|---|---|---:|---|---:|---:|---:|
| iron_ore | Fenra (s6_1) | 11 | Elvaul (s1_0) | 23 | 5 | 237 |
| crystal | Zenul (s20_1) | 28 | Doron (s5_1) | 57 | 1 | 587 |
| food | Iraum (s18_1) | 15 | Akan (s16_0) | 38 | 5 | 459 |
| alloy | Morar (station_forge) | 31 | Orul (s3_0) | 86 | 3 | 1085 |
| copper_ore | Doron (s5_0) | 20 | Fenra (s6_2) | 30 | 2 | 205 |
| ice | Fenra (s6_0) | 10 | Elvaul (s1_1) | 14 | 5 | 74 |
| gas | Elvaul (s1_1) | 14 | Selra (s12_0) | 18 | 3 | 71 |
| water | Orul (s3_alien) | 12 | Orul (s3_1) | 25 | 0 | 274 |
| fuel | Zenul (s20_1) | 31 | Iraeya (s23_0) | 51 | 3 | 404 |
| electronics | Nesia (s2_0) | 78 | Orul (s3_alien) | 134 | 4 | 1124 |
| machinery | Zenul (s20_1) | 150 | Yaris (s13_0) | 285 | 2 | 2700 |
| medicine | Fenra (s6_1) | 63 | Orul (s3_1) | 122 | 3 | 1180 |
| contraband | Yaris (s13_0) | 81 | Fenra (s6_1) | 209 | 3 | 2551 |
| repair_kit | Nesia (s2_0) | 83 | Orul (s3_1) | 95 | 4 | 230 |

## 4. Kazı geliri

Kazı lazeri olan tasarımlar: dakikada kazılan birim (tam tayfa, taş yanındayken), ambarın dolma süresi ve bir dolu ambarın demir cevheri ortalama fiyatıyla değeri. Gerçek gelir istasyona gidiş-dönüşle sınırlıdır.

| Tasarım | Birim/dk | Ambar dolar (dk) | Dolu ambar ¢ (demir) |
|---|---:|---:|---:|
| deep_miner | 120 | 0.4 | 871 |
| light_scout | 60 | 0.2 | 174 |
| mining_barge | 120 | 0.3 | 697 |

## 5. Zorluk ön ayarları

| Ön ayar | Düşman hasarı | Korsan sıklığı | Gelir | Yeniden yapım payı | Başlangıç kredisi |
|---|---:|---:|---:|---:|---:|
| DIFF_EASY | ×0.7 | ×0.7 | ×1.25 | %30 | 800 ¢ |
| DIFF_NORMAL | ×1 | ×1 | ×1 | %50 | 400 ¢ |
| DIFF_HARD | ×1.3 | ×1.35 | ×0.85 | %75 | 200 ¢ |

## 6. Filo savaşları (görev 195)

Her filo karışık korsan akınına (akıncı + kaba + nişancı, sırayla) karşı, 4 tekrar, en çok 180 sn. Filo puanı = komuta puanı (S1 M2 L3 XL5 XXL8). Kayıp = batan gemilerin fiyatı (ortalama).

| Filo | Puan | Fiyat | Akın | Kazanma | Ort. süre | Ort. kayıp |
|---|---:|---:|---:|---:|---:|---:|
| 6 hafif (2 korvet, 2 fırkateyn, 2 muhrip) | 12 | 55960 ¢ | 8 | 4/4 | 19 sn | 6870 ¢ |
| 6 hafif (2 korvet, 2 fırkateyn, 2 muhrip) | 12 | 55960 ¢ | 14 | 4/4 | 38 sn | 8588 ¢ |
| 6 hafif (2 korvet, 2 fırkateyn, 2 muhrip) | 12 | 55960 ¢ | 24 | 0/4 | 66 sn | 54243 ¢ |
| 8 önleyici | 8 | 19200 ¢ | 8 | 0/4 | 180 sn | 13800 ¢ |
| 8 önleyici | 8 | 19200 ¢ | 14 | 0/4 | 98 sn | 18000 ¢ |
| 8 önleyici | 8 | 19200 ¢ | 24 | 0/4 | 180 sn | 16200 ¢ |
| 2 ağır kruvazör + 4 önleyici | 14 | 73840 ¢ | 8 | 4/4 | 15 sn | 3000 ¢ |
| 2 ağır kruvazör + 4 önleyici | 14 | 73840 ¢ | 14 | 4/4 | 26 sn | 4800 ¢ |
| 2 ağır kruvazör + 4 önleyici | 14 | 73840 ¢ | 24 | 4/4 | 49 sn | 7800 ¢ |
| taşıyıcı + 2 muhrip + 4 önleyici | 13 | 75380 ¢ | 8 | 4/4 | 32 sn | 0 ¢ |
| taşıyıcı + 2 muhrip + 4 önleyici | 13 | 75380 ¢ | 14 | 2/4 | 120 sn | 7420 ¢ |
| taşıyıcı + 2 muhrip + 4 önleyici | 13 | 75380 ¢ | 24 | 4/4 | 129 sn | 15030 ¢ |
| zırhlı + 2 kruvazör + 8 önleyici | 26 | 167240 ¢ | 8 | 4/4 | 11 sn | 1800 ¢ |
| zırhlı + 2 kruvazör + 8 önleyici | 26 | 167240 ¢ | 14 | 4/4 | 17 sn | 5400 ¢ |
| zırhlı + 2 kruvazör + 8 önleyici | 26 | 167240 ¢ | 24 | 4/4 | 36 sn | 9600 ¢ |

## 8. Çağ ölçeği (görev 362)

Korsanlar oyuncunun çağıyla güçlenir. Aynı akın (14 korsan) farklı çağlarda; filo tasarımları hazır şablonlardan (Mk II = üst kademe silahlı). Oyuncunun teknoloji bonusları (filo hasarı vb.) bu sınamada yok; yalnız korsan ölçeği. 4 tekrar.

| Filo | Çağ | Kazanma | Ort. süre | Ort. kayıp |
|---|---:|---:|---:|---:|
| 2 ağır kruvazör + 4 önleyici | 1 | 4/4 | 26 sn | 4800 ¢ |
| 2 ağır kruvazör + 4 önleyici | 3 | 4/4 | 29 sn | 4200 ¢ |
| 2 ağır kruvazör + 4 önleyici | 5 | 4/4 | 38 sn | 5400 ¢ |
| 2 ağır kruvazör Mk II + 4 önleyici | 1 | 4/4 | 17 sn | 1200 ¢ |
| 2 ağır kruvazör Mk II + 4 önleyici | 3 | 4/4 | 19 sn | 600 ¢ |
| 2 ağır kruvazör Mk II + 4 önleyici | 5 | 4/4 | 21 sn | 1800 ¢ |
| 2 fırkateyn Mk II + 2 muhrip Mk II | 1 | 3/4 | 72 sn | 28368 ¢ |
| 2 fırkateyn Mk II + 2 muhrip Mk II | 3 | 1/4 | 143 sn | 44735 ¢ |
| 2 fırkateyn Mk II + 2 muhrip Mk II | 5 | 0/4 | 180 sn | 36368 ¢ |

## 7. Silah kademeleri (görev 278)

Ham DPS = hasar × atış hızı × saçma (damageScale ve isabet öncesi). Kalkan/zırh sütunları combat.json çarpanlarıyla. Benzersiz ödül parçaları ayrı işaretli.

| Parça | Kademe | Tür | Boyut | Fiyat | Ham DPS | Kalkana | Zırha | Güç | DPS / 1000 ¢ |
|---|---:|---|---|---:|---:|---:|---:|---:|---:|
| cannon | T1 | Kinetic | 2×1 sabit | 350 | 30.0 | 15.0 | 30.0 | 1 | 85.7 |
| cannon@hardened | T1 | Kinetic | 2×1 sabit | 455 | 30.0 | 15.0 | 30.0 | 1 | 65.9 |
| cannon@light | T1 | Kinetic | 2×1 sabit | 420 | 30.0 | 15.0 | 30.0 | 1 | 71.4 |
| cannon@longrange | T1 | Kinetic | 2×1 sabit | 455 | 27.0 | 13.5 | 27.0 | 1 | 59.3 |
| cannon@overcharged | T1 | Kinetic | 2×1 sabit | 490 | 37.5 | 18.8 | 37.5 | 1 | 76.5 |
| cannon@relic | T1 | Kinetic | 2×1 sabit | 1050 | 39.0 | 19.5 | 39.0 | 1 | 37.1 |
| laser | T1 | Energy | 2×1 sabit | 450 | 30.0 | 45.0 | 18.0 | 3 | 66.7 |
| laser@hardened | T1 | Energy | 2×1 sabit | 585 | 30.0 | 45.0 | 18.0 | 3 | 51.3 |
| laser@light | T1 | Energy | 2×1 sabit | 540 | 30.0 | 45.0 | 18.0 | 3 | 55.6 |
| laser@longrange | T1 | Energy | 2×1 sabit | 585 | 27.0 | 40.5 | 16.2 | 3 | 46.2 |
| laser@overcharged | T1 | Energy | 2×1 sabit | 630 | 37.5 | 56.3 | 22.5 | 4 | 59.5 |
| laser@relic | T1 | Energy | 2×1 sabit | 1350 | 39.0 | 58.5 | 23.4 | 3 | 28.9 |
| rocket_pod | T1 | Explosive | 1×1 sabit | 260 | 10.0 | 6.0 | 14.0 | 1 | 38.5 |
| rocket_pod@hardened | T1 | Explosive | 1×1 sabit | 338 | 10.0 | 6.0 | 14.0 | 1 | 29.6 |
| rocket_pod@light | T1 | Explosive | 1×1 sabit | 312 | 10.0 | 6.0 | 14.0 | 1 | 32.1 |
| rocket_pod@longrange | T1 | Explosive | 1×1 sabit | 338 | 9.0 | 5.4 | 12.6 | 1 | 26.6 |
| rocket_pod@overcharged | T1 | Explosive | 1×1 sabit | 364 | 12.5 | 7.5 | 17.5 | 1 | 34.3 |
| rocket_pod@relic | T1 | Explosive | 1×1 sabit | 780 | 13.0 | 7.8 | 18.2 | 1 | 16.7 |
| cannon_t2 | T2 | Kinetic | 2×1 sabit | 900 | 40.0 | 20.0 | 40.0 | 1 | 44.4 |
| cannon_t2@hardened | T2 | Kinetic | 2×1 sabit | 1170 | 40.0 | 20.0 | 40.0 | 1 | 34.2 |
| cannon_t2@light | T2 | Kinetic | 2×1 sabit | 1080 | 40.0 | 20.0 | 40.0 | 1 | 37.0 |
| cannon_t2@longrange | T2 | Kinetic | 2×1 sabit | 1170 | 36.0 | 18.0 | 36.0 | 1 | 30.8 |
| cannon_t2@overcharged | T2 | Kinetic | 2×1 sabit | 1260 | 50.0 | 25.0 | 50.0 | 1 | 39.7 |
| cannon_t2@relic | T2 | Kinetic | 2×1 sabit | 2700 | 52.0 | 26.0 | 52.0 | 1 | 19.3 |
| flak_cannon | T2 | Kinetic | 2×1 sabit | 420 | 31.2 | 15.6 | 31.2 | 1 | 74.3 |
| flak_cannon@hardened | T2 | Kinetic | 2×1 sabit | 546 | 31.2 | 15.6 | 31.2 | 1 | 57.1 |
| flak_cannon@light | T2 | Kinetic | 2×1 sabit | 504 | 31.2 | 15.6 | 31.2 | 1 | 61.9 |
| flak_cannon@longrange | T2 | Kinetic | 2×1 sabit | 546 | 28.1 | 14.0 | 28.1 | 1 | 51.4 |
| flak_cannon@overcharged | T2 | Kinetic | 2×1 sabit | 588 | 39.0 | 19.5 | 39.0 | 1 | 66.3 |
| flak_cannon@relic | T2 | Kinetic | 2×1 sabit | 1260 | 40.6 | 20.3 | 40.6 | 1 | 32.2 |
| laser_t2 | T2 | Energy | 2×1 sabit | 1000 | 48.0 | 72.0 | 28.8 | 4 | 48.0 |
| laser_t2@hardened | T2 | Energy | 2×1 sabit | 1300 | 48.0 | 72.0 | 28.8 | 4 | 36.9 |
| laser_t2@light | T2 | Energy | 2×1 sabit | 1200 | 48.0 | 72.0 | 28.8 | 4 | 40.0 |
| laser_t2@longrange | T2 | Energy | 2×1 sabit | 1300 | 43.2 | 64.8 | 25.9 | 4 | 33.2 |
| laser_t2@overcharged | T2 | Energy | 2×1 sabit | 1400 | 60.0 | 90.0 | 36.0 | 6 | 42.9 |
| laser_t2@relic | T2 | Energy | 2×1 sabit | 3000 | 62.4 | 93.6 | 37.4 | 4 | 20.8 |
| missile_rack | T2 | Explosive | 2×1 sabit | 620 | 15.3 | 9.2 | 21.4 | 1 | 24.7 |
| missile_rack@hardened | T2 | Explosive | 2×1 sabit | 806 | 15.3 | 9.2 | 21.4 | 1 | 19.0 |
| missile_rack@light | T2 | Explosive | 2×1 sabit | 744 | 15.3 | 9.2 | 21.4 | 1 | 20.6 |
| missile_rack@longrange | T2 | Explosive | 2×1 sabit | 806 | 13.8 | 8.3 | 19.3 | 1 | 17.1 |
| missile_rack@overcharged | T2 | Explosive | 2×1 sabit | 868 | 19.1 | 11.5 | 26.8 | 1 | 22.0 |
| missile_rack@relic | T2 | Explosive | 2×1 sabit | 1860 | 19.9 | 11.9 | 27.8 | 1 | 10.7 |
| orgu_pulse (benzersiz) | T2 | Kinetic | 1×1 sabit | 1800 | 11.7 | 5.9 | 11.7 | 2 | 6.5 |
| cannon_t3 | T3 | Kinetic | 2×1 sabit | 2200 | 60.0 | 30.0 | 60.0 | 3 | 27.3 |
| cannon_t3@hardened | T3 | Kinetic | 2×1 sabit | 2860 | 60.0 | 30.0 | 60.0 | 3 | 21.0 |
| cannon_t3@light | T3 | Kinetic | 2×1 sabit | 2640 | 60.0 | 30.0 | 60.0 | 3 | 22.7 |
| cannon_t3@longrange | T3 | Kinetic | 2×1 sabit | 2860 | 54.0 | 27.0 | 54.0 | 3 | 18.9 |
| cannon_t3@overcharged | T3 | Kinetic | 2×1 sabit | 3080 | 75.0 | 37.5 | 75.0 | 4 | 24.4 |
| cannon_t3@relic | T3 | Kinetic | 2×1 sabit | 6600 | 78.0 | 39.0 | 78.0 | 3 | 11.8 |
| flak_t3 | T3 | Kinetic | 2×1 sabit | 1300 | 63.0 | 31.5 | 63.0 | 1 | 48.5 |
| flak_t3@hardened | T3 | Kinetic | 2×1 sabit | 1690 | 63.0 | 31.5 | 63.0 | 1 | 37.3 |
| flak_t3@light | T3 | Kinetic | 2×1 sabit | 1560 | 63.0 | 31.5 | 63.0 | 1 | 40.4 |
| flak_t3@longrange | T3 | Kinetic | 2×1 sabit | 1690 | 56.7 | 28.4 | 56.7 | 1 | 33.6 |
| flak_t3@overcharged | T3 | Kinetic | 2×1 sabit | 1820 | 78.8 | 39.4 | 78.8 | 1 | 43.3 |
| flak_t3@relic | T3 | Kinetic | 2×1 sabit | 3900 | 81.9 | 41.0 | 81.9 | 1 | 21.0 |
| ion_cannon | T3 | Energy | 2×1 sabit | 700 | 11.2 | 16.8 | 6.7 | 3 | 16.0 |
| ion_cannon@hardened | T3 | Energy | 2×1 sabit | 910 | 11.2 | 16.8 | 6.7 | 3 | 12.3 |
| ion_cannon@light | T3 | Energy | 2×1 sabit | 840 | 11.2 | 16.8 | 6.7 | 3 | 13.3 |
| ion_cannon@longrange | T3 | Energy | 2×1 sabit | 910 | 10.1 | 15.1 | 6.0 | 3 | 11.1 |
| ion_cannon@overcharged | T3 | Energy | 2×1 sabit | 980 | 14.0 | 21.0 | 8.4 | 4 | 14.3 |
| ion_cannon@relic | T3 | Energy | 2×1 sabit | 2100 | 14.6 | 21.8 | 8.7 | 3 | 6.9 |
| laser_t3 | T3 | Energy | 2×1 sabit | 2300 | 66.0 | 99.0 | 39.6 | 6 | 28.7 |
| laser_t3@hardened | T3 | Energy | 2×1 sabit | 2990 | 66.0 | 99.0 | 39.6 | 6 | 22.1 |
| laser_t3@light | T3 | Energy | 2×1 sabit | 2760 | 66.0 | 99.0 | 39.6 | 6 | 23.9 |
| laser_t3@longrange | T3 | Energy | 2×1 sabit | 2990 | 59.4 | 89.1 | 35.6 | 6 | 19.9 |
| laser_t3@overcharged | T3 | Energy | 2×1 sabit | 3220 | 82.5 | 123.8 | 49.5 | 8 | 25.6 |
| laser_t3@relic | T3 | Energy | 2×1 sabit | 6900 | 85.8 | 128.7 | 51.5 | 6 | 12.4 |
| mavi_beam | T3 | Energy | 2×1 sabit | 1200 | 45.0 | 67.5 | 27.0 | 2 | 37.5 |
| mavi_beam@hardened | T3 | Energy | 2×1 sabit | 1560 | 45.0 | 67.5 | 27.0 | 2 | 28.8 |
| mavi_beam@light | T3 | Energy | 2×1 sabit | 1440 | 45.0 | 67.5 | 27.0 | 2 | 31.3 |
| mavi_beam@longrange | T3 | Energy | 2×1 sabit | 1560 | 40.5 | 60.8 | 24.3 | 2 | 26.0 |
| mavi_beam@overcharged | T3 | Energy | 2×1 sabit | 1680 | 56.3 | 84.4 | 33.8 | 2 | 33.5 |
| mavi_beam@relic | T3 | Energy | 2×1 sabit | 3600 | 58.5 | 87.8 | 35.1 | 2 | 16.3 |
| missile_t3 | T3 | Explosive | 2×1 sabit | 2400 | 44.8 | 26.9 | 62.7 | 1 | 18.7 |
| missile_t3@hardened | T3 | Explosive | 2×1 sabit | 3120 | 44.8 | 26.9 | 62.7 | 1 | 14.4 |
| missile_t3@light | T3 | Explosive | 2×1 sabit | 2880 | 44.8 | 26.9 | 62.7 | 1 | 15.6 |
| missile_t3@longrange | T3 | Explosive | 2×1 sabit | 3120 | 40.3 | 24.2 | 56.4 | 1 | 12.9 |
| missile_t3@overcharged | T3 | Explosive | 2×1 sabit | 3360 | 56.0 | 33.6 | 78.4 | 1 | 16.7 |
| missile_t3@relic | T3 | Explosive | 2×1 sabit | 7200 | 58.2 | 34.9 | 81.5 | 1 | 8.1 |
| torpedo_launcher | T3 | Explosive | 3×1 sabit | 1500 | 17.1 | 10.3 | 23.9 | 1 | 11.4 |
| torpedo_launcher@hardened | T3 | Explosive | 3×1 sabit | 1950 | 17.1 | 10.3 | 23.9 | 1 | 8.8 |
| torpedo_launcher@light | T3 | Explosive | 3×1 sabit | 1800 | 17.1 | 10.3 | 23.9 | 1 | 9.5 |
| torpedo_launcher@longrange | T3 | Explosive | 3×1 sabit | 1950 | 15.4 | 9.2 | 21.5 | 1 | 7.9 |
| torpedo_launcher@overcharged | T3 | Explosive | 3×1 sabit | 2100 | 21.4 | 12.8 | 29.9 | 1 | 10.2 |
| torpedo_launcher@relic | T3 | Explosive | 3×1 sabit | 4500 | 22.2 | 13.3 | 31.1 | 1 | 4.9 |
| frost_lance (benzersiz) | T4 | Kinetic | 2×1 sabit | 7500 | 88.0 | 44.0 | 88.0 | 4 | 11.7 |
| kul_dust | T4 | Energy | 2×1 sabit | 2600 | 77.0 | 115.5 | 46.2 | 2 | 29.6 |
| kul_dust@hardened | T4 | Energy | 2×1 sabit | 3380 | 77.0 | 115.5 | 46.2 | 2 | 22.8 |
| kul_dust@light | T4 | Energy | 2×1 sabit | 3120 | 77.0 | 115.5 | 46.2 | 2 | 24.7 |
| kul_dust@longrange | T4 | Energy | 2×1 sabit | 3380 | 69.3 | 104.0 | 41.6 | 2 | 20.5 |
| kul_dust@overcharged | T4 | Energy | 2×1 sabit | 3640 | 96.3 | 144.4 | 57.8 | 3 | 26.4 |
| laser_t4 | T4 | Energy | 2×1 sabit | 4200 | 97.5 | 146.3 | 58.5 | 7 | 23.2 |
| laser_t4@hardened | T4 | Energy | 2×1 sabit | 5460 | 97.5 | 146.3 | 58.5 | 7 | 17.9 |
| laser_t4@light | T4 | Energy | 2×1 sabit | 5040 | 97.5 | 146.3 | 58.5 | 7 | 19.3 |
| laser_t4@longrange | T4 | Energy | 2×1 sabit | 5460 | 87.8 | 131.6 | 52.7 | 7 | 16.1 |
| laser_t4@overcharged | T4 | Energy | 2×1 sabit | 5880 | 121.9 | 182.8 | 73.1 | 10 | 20.7 |
| missile_t4 | T4 | Explosive | 2×1 sabit | 3600 | 31.0 | 18.6 | 43.4 | 2 | 8.6 |
| missile_t4@hardened | T4 | Explosive | 2×1 sabit | 4680 | 31.0 | 18.6 | 43.4 | 2 | 6.6 |
| missile_t4@light | T4 | Explosive | 2×1 sabit | 4320 | 31.0 | 18.6 | 43.4 | 2 | 7.2 |
| missile_t4@longrange | T4 | Explosive | 2×1 sabit | 4680 | 27.9 | 16.7 | 39.1 | 2 | 6.0 |
| missile_t4@overcharged | T4 | Explosive | 2×1 sabit | 5040 | 38.8 | 23.3 | 54.3 | 3 | 7.7 |
| orun_chime | T4 | Energy | 2×1 sabit | 2800 | 48.0 | 72.0 | 28.8 | 2 | 17.1 |
| orun_chime@hardened | T4 | Energy | 2×1 sabit | 3640 | 48.0 | 72.0 | 28.8 | 2 | 13.2 |
| orun_chime@light | T4 | Energy | 2×1 sabit | 3360 | 48.0 | 72.0 | 28.8 | 2 | 14.3 |
| orun_chime@longrange | T4 | Energy | 2×1 sabit | 3640 | 43.2 | 64.8 | 25.9 | 2 | 11.9 |
| orun_chime@overcharged | T4 | Energy | 2×1 sabit | 3920 | 60.0 | 90.0 | 36.0 | 3 | 15.3 |
| plasma_t4 | T4 | Energy | 2×1 sabit | 4200 | 96.0 | 144.0 | 57.6 | 7 | 22.9 |
| plasma_t4@hardened | T4 | Energy | 2×1 sabit | 5460 | 96.0 | 144.0 | 57.6 | 7 | 17.6 |
| plasma_t4@light | T4 | Energy | 2×1 sabit | 5040 | 96.0 | 144.0 | 57.6 | 7 | 19.0 |
| plasma_t4@longrange | T4 | Energy | 2×1 sabit | 5460 | 86.4 | 129.6 | 51.8 | 7 | 15.8 |
| plasma_t4@overcharged | T4 | Energy | 2×1 sabit | 5880 | 120.0 | 180.0 | 72.0 | 10 | 20.4 |
| graviton_cannon (benzersiz) | T5 | Kinetic | 2×1 sabit | 9500 | 117.0 | 58.5 | 117.0 | 4 | 12.3 |
| kor_cannon (benzersiz) | T5 | Explosive | 3×2 sabit | 15000 | 57.2 | 34.3 | 80.1 | 10 | 3.8 |
| leviathan_maw (benzersiz) | T5 | Energy | 2×1 sabit | 8000 | 124.8 | 187.2 | 74.9 | 6 | 15.6 |
| missile_t5 | T5 | Explosive | 2×1 sabit | 6800 | 88.0 | 52.8 | 123.2 | 2 | 12.9 |
| pulsar_lance (benzersiz) | T5 | Energy | 3×1 sabit | 9500 | 102.0 | 153.0 | 61.2 | 9 | 10.7 |
| void_lance | T5 | Energy | 2×1 sabit | 7500 | 115.2 | 172.8 | 69.1 | 4 | 15.4 |
| warden_lance (benzersiz) | T5 | Energy | 2×1 sabit | 9000 | 128.0 | 192.0 | 76.8 | 5 | 14.2 |
| warlord_cannon (benzersiz) | T5 | Kinetic | 2×1 sabit | 9800 | 105.6 | 52.8 | 105.6 | 5 | 10.8 |
| turret_light | T1 | Kinetic | 1×1 taret | 320 | 15.0 | 7.5 | 15.0 | 1 | 46.9 |
| turret_light@hardened | T1 | Kinetic | 1×1 taret | 416 | 15.0 | 7.5 | 15.0 | 1 | 36.1 |
| turret_light@light | T1 | Kinetic | 1×1 taret | 384 | 15.0 | 7.5 | 15.0 | 1 | 39.1 |
| turret_light@longrange | T1 | Kinetic | 1×1 taret | 416 | 13.5 | 6.8 | 13.5 | 1 | 32.5 |
| turret_light@overcharged | T1 | Kinetic | 1×1 taret | 448 | 18.8 | 9.4 | 18.8 | 1 | 41.9 |
| turret_light@relic | T1 | Kinetic | 1×1 taret | 960 | 19.5 | 9.8 | 19.5 | 1 | 20.3 |
| turret | T2 | Kinetic | 2×2 taret | 550 | 36.0 | 18.0 | 36.0 | 2 | 65.5 |
| turret@hardened | T2 | Kinetic | 2×2 taret | 715 | 36.0 | 18.0 | 36.0 | 2 | 50.3 |
| turret@light | T2 | Kinetic | 2×2 taret | 660 | 36.0 | 18.0 | 36.0 | 2 | 54.5 |
| turret@longrange | T2 | Kinetic | 2×2 taret | 715 | 32.4 | 16.2 | 32.4 | 2 | 45.3 |
| turret@overcharged | T2 | Kinetic | 2×2 taret | 770 | 45.0 | 22.5 | 45.0 | 3 | 58.4 |
| turret@relic | T2 | Kinetic | 2×2 taret | 1650 | 46.8 | 23.4 | 46.8 | 2 | 28.4 |
| turret_heavy | T3 | Kinetic | 3×3 taret | 1400 | 110.0 | 55.0 | 110.0 | 4 | 78.6 |
| turret_heavy@hardened | T3 | Kinetic | 3×3 taret | 1820 | 110.0 | 55.0 | 110.0 | 4 | 60.4 |
| turret_heavy@light | T3 | Kinetic | 3×3 taret | 1680 | 110.0 | 55.0 | 110.0 | 4 | 65.5 |
| turret_heavy@longrange | T3 | Kinetic | 3×3 taret | 1820 | 99.0 | 49.5 | 99.0 | 4 | 54.4 |
| turret_heavy@overcharged | T3 | Kinetic | 3×3 taret | 1960 | 137.5 | 68.8 | 137.5 | 6 | 70.2 |
| turret_heavy@relic | T3 | Kinetic | 3×3 taret | 4200 | 143.0 | 71.5 | 143.0 | 4 | 34.0 |
| turret_light_t3 | T3 | Kinetic | 1×1 taret | 1100 | 28.0 | 14.0 | 28.0 | 1 | 25.5 |
| turret_light_t3@hardened | T3 | Kinetic | 1×1 taret | 1430 | 28.0 | 14.0 | 28.0 | 1 | 19.6 |
| turret_light_t3@light | T3 | Kinetic | 1×1 taret | 1320 | 28.0 | 14.0 | 28.0 | 1 | 21.2 |
| turret_light_t3@longrange | T3 | Kinetic | 1×1 taret | 1430 | 25.2 | 12.6 | 25.2 | 1 | 17.6 |
| turret_light_t3@overcharged | T3 | Kinetic | 1×1 taret | 1540 | 35.0 | 17.5 | 35.0 | 1 | 22.7 |
| turret_light_t3@relic | T3 | Kinetic | 1×1 taret | 3300 | 36.4 | 18.2 | 36.4 | 1 | 11.0 |
| hoard_cannon (benzersiz) | T4 | Kinetic | 2×2 taret | 6000 | 72.0 | 36.0 | 72.0 | 3 | 12.0 |
| orgu_lance (benzersiz) | T4 | Kinetic | 2×2 taret | 6400 | 30.0 | 15.0 | 30.0 | 6 | 4.7 |
| reef_turret (benzersiz) | T4 | Kinetic | 2×2 taret | 6500 | 70.0 | 35.0 | 70.0 | 3 | 10.8 |
| storm_turret (benzersiz) | T4 | Energy | 2×2 taret | 6500 | 61.6 | 92.4 | 37.0 | 5 | 9.5 |
| turret_plasma | T4 | Energy | 3×3 taret | 5200 | 200.0 | 300.0 | 120.0 | 8 | 38.5 |
| turret_plasma@hardened | T4 | Energy | 3×3 taret | 6760 | 200.0 | 300.0 | 120.0 | 8 | 29.6 |
| turret_plasma@light | T4 | Energy | 3×3 taret | 6240 | 200.0 | 300.0 | 120.0 | 8 | 32.1 |
| turret_plasma@longrange | T4 | Energy | 3×3 taret | 6760 | 180.0 | 270.0 | 108.0 | 8 | 26.6 |
| turret_plasma@overcharged | T4 | Energy | 3×3 taret | 7280 | 250.0 | 375.0 | 150.0 | 11 | 34.3 |
| turret_t4 | T4 | Energy | 2×2 taret | 3200 | 104.0 | 156.0 | 62.4 | 5 | 32.5 |
| turret_t4@hardened | T4 | Energy | 2×2 taret | 4160 | 104.0 | 156.0 | 62.4 | 5 | 25.0 |
| turret_t4@light | T4 | Energy | 2×2 taret | 3840 | 104.0 | 156.0 | 62.4 | 5 | 27.1 |
| turret_t4@longrange | T4 | Energy | 2×2 taret | 4160 | 93.6 | 140.4 | 56.2 | 5 | 22.5 |
| turret_t4@overcharged | T4 | Energy | 2×2 taret | 4480 | 130.0 | 195.0 | 78.0 | 7 | 29.0 |
| turret_nova | T5 | Energy | 3×3 taret | 9000 | 315.0 | 472.5 | 189.0 | 12 | 35.0 |

Kademe ortalamaları (benzersizler hariç):

- T1: 24 silah, ortalama ham DPS 22.8, ortalama fiyat 529 ¢
- T2: 30 silah, ortalama ham DPS 36.7, ortalama fiyat 1070 ¢
- T3: 54 silah, ortalama ham DPS 53.2, ortalama fiyat 2402 ¢
- T4: 35 silah, ortalama ham DPS 96.2, ortalama fiyat 4570 ¢
- T5: 3 silah, ortalama ham DPS 172.7, ortalama fiyat 7767 ¢

Çağ ölçeği: korsan hasarı çağ başına +%10, dayanıklılığı +%15; seçkin korsan ayrıca ×1,25 hasar, ×1,4 dayanıklılık (Round13).

## 9. Taret ve sabit silah karşılaştırması (görev 421)

Sabit silah gemiyle döner (±12°, t_gimbal ile ±20°); taret kendi döner (t_servos ile %50 hızlı). Hücre başına DPS yerleşim verimini, güç başına DPS reaktör yükünü gösterir. Benzersizler hariç.

| Kademe | Sabit: sayı | Sabit DPS/hücre | Sabit DPS/güç | Taret: sayı | Taret DPS/hücre | Taret DPS/güç | Taret/Sabit (hücre) |
|---:|---:|---:|---:|---:|---:|---:|---:|
| T1 | 18 | 14.3 | 17.1 | 6 | 16.1 | 15.2 | 1.13 |
| T2 | 24 | 18.1 | 25.0 | 6 | 9.7 | 18.3 | 0.54 |
| T3 | 42 | 23.1 | 27.5 | 12 | 21.6 | 28.2 | 0.93 |
| T4 | 25 | 36.0 | 20.3 | 10 | 24.8 | 22.0 | 0.69 |
| T5 | 2 | 50.8 | 36.4 | 1 | 35.0 | 26.3 | 0.69 |

Okuma: oran 1'in altındaysa taret aynı alana daha az hasar sığdırır; bunun karşılığı her yöne ateş edebilmesidir.

## 11. Doktrin sınaması (görev 477)

2 ağır kruvazör + 4 önleyici, 3. çağ, 16 korsana karşı, 6 tekrar. Doktrin çarpanları oyundaki işlevle aynı (Round21.ApplyDoctrine).

| Doktrin | Kazanma | Ort. süre | Ort. kayıp |
|---|---:|---:|---:|
| Dengeli | 5/6 | 58 sn | 3200 ¢ |
| Saldırı | 6/6 | 31 sn | 5200 ¢ |
| Savunma | 5/6 | 56 sn | 4400 ¢ |
| Çevik | 6/6 | 31 sn | 4000 ¢ |

## 10. Savaş çarpanları özeti (görev 465)

| Kural | Etki | Koşul |
|---|---|---|
| Doktrin: Saldırı | hasar ×1,10, kalkan ×0,90 | limanda seçilir |
| Doktrin: Savunma | kalkan ayaktayken gelen hasar ÷1,25 | limanda seçilir |
| Doktrin: Çevik | gelen hasar ×0,90 (sıyırma) | limanda seçilir |
| Dron avcı | küçüklere ×1.20 | hangar |
| Dron bombacı | orta+ ×1.60, küçük ×0.60 | hangar |
| Savaş ivmesi | leş başına +%2, en çok 5 | 10 sn içinde yeni leş |
| t_gimbal | sabit silah ±20° | 2. çağ |
| t_servos | taret dönüşü ×1.5 | 3. çağ |
| t_drone_wings | hangar başına +1 dron | 3. çağ |
| t_rapid_repair | onarım ışını ×1.5 (kalkana yarısı) | 4. çağ |
| Korsan armadası | ilk dalga 10+2×çağ, ikinci dalga 4+çağ (%40 kalınca) | 3. çağdan sonra çağ başına bir |

Yığılma örneği: Saldırı doktrini + tam ivme + yaylım ateşi = ×1,10 × 1,10 × 1,30 ≈ ×1,57 hasar.

## 12. Isı ve yerleşim (görev 612)

Tam ateşte ısı üretimi / soğutma. Isınma süresi dolunca silahlar yarı hızda ateşler (ısı yarıya inene kadar). Aşırı yük: atış ×1,25, ısı ×1,8.

| Tasarım | Üretim/sn | Soğutma/sn | Oran | Isınma | Aşırı yükte | Reaktör yanı silah | Analiz |
|---|---:|---:|---:|---:|---:|---:|---|
| light_scout | 1.0 | 7.5 | 0.13 | - | - | 1 | good |
| mining_barge | 0.0 | 12.9 | 0.00 | - | - | 0 | no_weapons |
| heavy_hauler | 1.8 | 12.9 | 0.14 | - | - | 0 | good |
| patrol_corvette | 2.1 | 8.8 | 0.24 | - | - | 3 | good |
| bulk_freighter | 1.1 | 13.3 | 0.08 | - | - | 0 | good |
| heavy_frigate | 4.4 | 11.2 | 0.39 | - | - | 5 | good |
| strike_destroyer | 5.1 | 11.8 | 0.43 | - | - | 2 | good |
| deep_miner | 0.9 | 12.9 | 0.07 | - | - | 0 | good |
| interceptor | 1.5 | 5.7 | 0.26 | - | - | 2 | good |
| heavy_cruiser | 13.8 | 25.3 | 0.54 | - | 92 sn | 3 | good |
| fleet_carrier | 2.2 | 31.9 | 0.07 | - | - | 0 | good |
| battleship | 30.3 | 50.5 | 0.60 | - | 58 sn | 4 | good |
| heavy_frigate_mk2 | 6.7 | 11.2 | 0.60 | - | 62 sn | 5 | good |
| strike_destroyer_mk2 | 6.9 | 11.8 | 0.58 | - | 70 sn | 2 | good |
| heavy_cruiser_mk2 | 22.3 | 25.3 | 0.88 | - | 21 sn | 3 | good |
| battleship_mk2 | 74.8 | 50.5 | 1.48 | 42 sn | 9 sn | 4 | heat |
| interceptor_mk2 | 3.1 | 5.7 | 0.55 | - | 100 sn | 2 | good |
| fleet_carrier_mk2 | 2.2 | 31.9 | 0.07 | - | - | 0 | good |
| supply_tender | 0.5 | 11.2 | 0.04 | - | - | 0 | good |
| escort_carrier | 0.8 | 25.3 | 0.03 | - | - | 0 | good |
| dreadnought | 79.3 | 79.0 | 1.00 | 5882 sn | 16 sn | 0 | heat |
| heavy_cruiser_mk3 | 19.4 | 73.3 | 0.26 | - | - | 3 | good |
| battleship_mk3 | 69.4 | 122.5 | 0.57 | - | 38 sn | 4 | good |
| dreadnought_mk3 | 79.3 | 175.0 | 0.45 | - | 571 sn | 0 | good |
| pirate_raider | 1.0 | 7.5 | 0.13 | - | - | 1 | good |
| pirate_brute | 1.0 | 8.8 | 0.12 | - | - | 1 | good |

## 13. Arena örnekleri (görev 620)

| A | B | Kazanan | Süre | A hasarı | B hasarı |
|---|---|---|---:|---:|---:|
| heavy_cruiser ×1 | pirate_raider ×3 | A | 10 sn | 614 | 22 |
| heavy_cruiser_mk2 ×1 | heavy_cruiser ×1 | A | 6 sn | 826 | 217 |
| battleship_mk2 ×1 | battleship ×1 | A | 3 sn | 1759 | 291 |
| interceptor_mk2 ×2 | strike_destroyer ×1 | B | 9 sn | 259 | 209 |

## 14. Teknoloji eğrisi ve T5'e ulaşma süresi

Kural: çağdan çıkmak için gereken teknoloji sayısı, çağ başına maliyet çarpanı ve en erken açılış günü (1 gün = 5 dk oyun). Takvim kilidi hile ve ResearchAll dışında aşılamaz; yatırım günde en çok 3 kez.

| Çağ | Çıkmak için | Maliyet ×| En erken gün | En erken saat | En ucuz yol (puan) |
|---:|---:|---:|---:|---:|---:|
| 1 | 3 | 1 | 0 | 0 | 32 (toplam 32) |
| 2 | 5 | 1 | 36 | 3 | 122 (toplam 154) |
| 3 | 6 | 1.6 | 108 | 9 | 419 (toplam 573) |
| 4 | 6 | 2.5 | 192 | 16 | 1050 (toplam 1623) |
| 5 | — | 4 | 270 | 22.5 | 480 (toplam 2103) |

İlk T5 silahına (Boşluk Mızrağı) en ucuz yol ve tahmini süre. Puan geliri ölçülmedi; üç oyuncu temposu VARSAYIMDIR (tarama, sinyal, harabe, anomali, laboratuvar, yatırım toplamı):

| Tempo (puan/saat) | Puanla süre | Takvim tabanı | T5 tahmini |
|---|---:|---:|---:|
| yavaş keşif (60) | 35.1 sa | 22.5 sa | 35.1 sa |
| orta (120) | 17.5 sa | 22.5 sa | 22.5 sa |
| yoğun araştırma (200) | 10.5 sa | 22.5 sa | 22.5 sa |

## 15. Silah ve motor açılış takvimi

Her çağda araştırmayla açılan silah ve motorlar ile o çağın en erken açıldığı oyun saati (1 gün = 5 dk). Benzersiz ve yalnız NPC parçaları sayılmaz. Saat, takvim kilidinin tabanıdır; araştırma puanı yetmezse daha geç olur.

| Çağ | En erken saat | Yeni silah | Yeni motor | Silahlar | Motorlar |
|---:|---:|---:|---:|---|---|
| başlangıç | 0 | 4 | 2 | cannon, laser, rocket_pod, turret_light | engine_medium, engine_small |
| 1 | 0 | 0 | 0 |  |  |
| 2 | 3 | 5 | 3 | cannon_t2, flak_cannon, laser_t2, missile_rack, turret | engine_heavy, engine_ion, engine_vector |
| 3 | 9 | 9 | 5 | cannon_t3, flak_t3, ion_cannon, laser_t3, mavi_beam, missile_t3, torpedo_launcher, turret_heavy, turret_light_t3 | engine_afterburner, engine_large, engine_mavi, engine_medium_t3, engine_small_t3 |
| 4 | 16 | 7 | 4 | kul_dust, laser_t4, missile_t4, orun_chime, plasma_t4, turret_plasma, turret_t4 | engine_fusion, engine_kul, engine_orun, engine_plasma |
| 5 | 22.5 | 3 | 2 | missile_t5, turret_nova, void_lance | engine_antimatter, engine_titan |

Toplam: 28 silah, 16 motor. Son çağın takvim tabanı 22.5 saat.

## 16. Galaksi boyutuna göre içerik yoğunluğu

Seed 42, oyun başı durumu. Kamp: sabit kamp + av filosu sayısı; kamp gemisi: başlangıçtaki toplam düşman gemisi; görülecek yer: enkaz alanı, çatışma, depo; uzay öğesi: kara delik, pulsar, kuyruklu yıldız vb. Sayıcı sistemi: robot ağının elindeki sistem. Üretim süresi tek çekirdekte ölçüldü.

| Sistem | Üretim ms | İstasyon | Kamp | Sistem başına kamp | Kamp gemisi | Görülecek yer | Uzay öğesi | Benzersiz olay | Sayıcı sistemi | Kampsız sistem |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 40 | 1 | 67 | 70 | 1.8 | 367 | 63 | 19 | 35 | 5 | 0 |
| 100 | 5 | 157 | 192 | 1.9 | 1068 | 165 | 45 | 35 | 19 | 0 |
| 200 | 19 | 323 | 342 | 1.7 | 2565 | 323 | 92 | 35 | 43 | 0 |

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

## 18. Büyük savaş ölçümü (armada + cumhuriyet savunması)

Üreten: `--measure-battles` (2026-12-14 03:45, 4 çekirdekli bulut makinesi, tek iş parçacığı, 60 Hz). Armada BigBattle.LaunchArmada ile kurulur; oyuncu amiral gemisi (3. çağ ağır kruvazör, 4-5. çağ zırhlı) + 12 gemilik filo.
Savaş, bir tarafın savaşabilir gemisi kalmayınca ya da 20 dk dolunca biter. Yalnız simülasyon; çizim maliyeti oyunda F3 ile görülür (bulutta GPU yok, FPS ölçülemedi).

| Çağ | Armada (dalgalar) | Savunma (ilk dalga) | Sahada en çok gemi | Savaşa giren toplam | Süre | Kazanan | Ort. ms/adım | %95 ms | En kötü ms | En çok mermi |
|---:|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 3 | 65 (20+18+15+12) | 12 | 56 | 118 | 4.2 dk | savunma | 0.28 | 1.01 | 26.71 | 209 |
| 4 | 140 (36+32+28+24+20) | 22 | 113 | 238 | 6.3 dk | savunma | 0.43 | 0.72 | 5.11 | 526 |
| 5 | 255 (55+50+45+40+35+30) | 33 | 159 | 422 | 9.5 dk | savunma | 0.60 | 1.00 | 52.43 | 725 |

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

## 22. Bilinen küçük açıklar turu: sözleşme payı ve akın dalgası (14.12)

Yapılanlar: 5 yeni sözleşme türü (baskın, sinyal, haritalama, kurtarma, tedarik; sistem karakterine bağlı), ödüller yaklaşık %25-45 arttı;
akın dalgası zorlukla ölçeklenir, hazırlık süresi + uyarı verir, amiral gemisi kaybında bir kademe geri çekilir (Aftermath.cs).

Kısa ölçüm: `--measure 120 1,2,3,4 100` (ilk 2 saat, 4 tohum, 100 sistem).

| Ölçü | Önce (bölüm 17) | Sonra |
|---|---:|---:|
| Sözleşme net geliri (sözleşme − teminat, ¢/sa) | 532 | 1383 |
| Sözleşme payı (satış + sözleşme + ödül/olay içinde) | %7 | %19 |
| 2 saatte biten sözleşme | 5,3 | 10,0 |
| Toplam gelir (¢/sa) | 8113 | 7299 |
| Ana görev adımı (120. dk) | 16,3 | 17,5 |

Okuma notu:
- Ölçüm oyuncusu da değişti: sisteme girince panoya uğrar, sınır dolana kadar iş alır, yol üstündeki saha işini yapar, 15 dakikada bitmeyen işi bırakır.
  Payın bir kısmı ödülden, bir kısmı botun artık insan gibi iş almasından gelir. Bot kurtarma, keşif taraması ve konvoy işlerini oynamaz; baskın ve avı çoğu zaman tehlikeli bulup almaz.
- «Önce» sütunu 5 tohumlu eski koşudan; tohum sayısı farklı, kıyas yaklaşıktır.
- Ana hikâye SONRASI uzun ölçüm (`--postgame`, 4 tohum, ~45 dk) kullanıcı isteğiyle yarıda kesildi: oyun sonrası sözleşme payı ve akın dalgasının yeni filo harcaması ÖLÇÜLMEDİ.
  Yarım koşudan tek veri: ana hikâye 18,5-24,3 saatte bitti (önce 13,4-16,7); bot yol üstünde sözleşme yaptığı için uzadı. Dalga kuralları testle doğrulandı (AftermathTests).
- Akın dalgası sabitleri: en yüksek dalgada akın filosuna +3 gemi (önce +6), kampa +1 (önce +3); Normal'de 15 günde bir, en çok 5 kademe (önce 12 gün, 6).
