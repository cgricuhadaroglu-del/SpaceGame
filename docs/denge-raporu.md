# Uzay: denge raporu

Üreten: tools/Uzay.Balance (seed 42, 2026-12-13 10:51). Sayılar oyunun verisinden ve kurallarından hesaplanır; tahmin değil, ama düellolar basit yapay zekâyla oynanır (oyuncu daha iyi ya da kötü uçabilir).

## 1. Gemiler

| Tasarım | Gövde | Fiyat ¢ | Gövde can | Kalkan | DPS | Son hız | İvme | Kargo | Enerji ± | Tayfa |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| ash_shade | scout | 2610 | 280 | 0 | 30.0 | 24.4 | 14.6 | 10 | +4 | 5 |
| battleship | battleship | 78700 | 5292 | 240 | 397.0 | 10.2 | 6.1 | 25 | +33 | 44 |
| bulk_freighter | freighter | 7550 | 860 | 60 | 16.0 | 15.2 | 9.1 | 110 | +9 | 7 |
| deep_miner | miner | 7340 | 817 | 60 | 30.0 | 16.8 | 10.1 | 50 | +3 | 10 |
| defense_tower | tower | 2750 | 535 | 60 | 32.0 | 4.5 | 2.7 | 0 | +2 | 6 |
| drone_fighter | drone | 1400 | 112 | 0 | 30.0 | 25.0 | 15.0 | 0 | +7 | 4 |
| fleet_carrier | carrier | 43300 | 2729 | 120 | 32.0 | 15.0 | 9.0 | 70 | +7 | 16 |
| heavy_cruiser | cruiser | 32120 | 2542 | 120 | 191.5 | 14.2 | 8.5 | 15 | +20 | 20 |
| heavy_frigate | frigate | 9870 | 946 | 60 | 106.6 | 15.5 | 9.3 | 6 | +1 | 11 |
| heavy_hauler | hauler | 6050 | 740 | 60 | 60.0 | 13.7 | 8.2 | 40 | +12 | 8 |
| interceptor | interceptor | 2400 | 194 | 0 | 45.0 | 17.0 | 10.2 | 2 | +6 | 5 |
| light_scout | scout | 2830 | 255 | 0 | 30.0 | 23.8 | 14.3 | 10 | +1 | 6 |
| mining_barge | hauler | 5950 | 730 | 60 | 0.0 | 13.7 | 8.2 | 40 | +8 | 8 |
| patrol_corvette | corvette | 6870 | 483 | 60 | 35.8 | 17.8 | 10.7 | 8 | +11 | 9 |
| pirate_brute | corvette | 4280 | 382 | 0 | 5.2 | 17.0 | 10.2 | 8 | +6 | 4 |
| pirate_raider | scout | 2260 | 265 | 0 | 30.0 | 12.8 | 7.7 | 10 | +9 | 4 |
| pirate_sniper | scout | 2450 | 223 | 0 | 15.3 | 13.5 | 8.1 | 10 | +9 | 4 |
| strike_destroyer | destroyer | 11240 | 991 | 60 | 136.6 | 14.5 | 8.7 | 6 | 0 | 13 |

## 2. Korsana karşı düello

Her tasarım pirate_raider akıncılarına karşı, açık uzayda, 120 sn sınırla 10 kez dövüşür (iki taraf da korsan yapay zekâsıyla uçar). K: kazandı, Y: yenildi, B: 120 sn içinde sonuç yok; parantezde kazanılan dövüşlerin ortalama süresi, † ile yenilgide ortalama dayanma süresi. Mermi hasarı katı (combat.json damageScale): 0.35.

| Tasarım | 1 akıncı | 2 akıncı | 3 akıncı |
|---|---|---|---|
| ash_shade | K8 Y2 B0 (9 sn) †11 sn | K0 Y8 B2 †11 sn | K0 Y9 B1 †9 sn |
| battleship | K10 Y0 B0 (3 sn) | K10 Y0 B0 (7 sn) | K10 Y0 B0 (9 sn) |
| bulk_freighter | K10 Y0 B0 (18 sn) | K0 Y2 B8 †48 sn | K0 Y10 B0 †28 sn |
| deep_miner | K10 Y0 B0 (9 sn) | K10 Y0 B0 (23 sn) | K1 Y7 B2 (27 sn) †32 sn |
| defense_tower | K10 Y0 B0 (10 sn) | K3 Y7 B0 (27 sn) †49 sn | K0 Y10 B0 †27 sn |
| drone_fighter | K0 Y0 B10 | K0 Y7 B3 †11 sn | K0 Y8 B2 †9 sn |
| fleet_carrier | K10 Y0 B0 (12 sn) | K10 Y0 B0 (24 sn) | K10 Y0 B0 (34 sn) |
| heavy_cruiser | K10 Y0 B0 (4 sn) | K10 Y0 B0 (8 sn) | K10 Y0 B0 (11 sn) |
| heavy_frigate | K10 Y0 B0 (4 sn) | K10 Y0 B0 (8 sn) | K10 Y0 B0 (12 sn) |
| heavy_hauler | K10 Y0 B0 (6 sn) | K10 Y0 B0 (16 sn) | K5 Y2 B3 (24 sn) †23 sn |
| interceptor | K10 Y0 B0 (8 sn) | K2 Y2 B6 (15 sn) †20 sn | K0 Y10 B0 †13 sn |
| light_scout | K10 Y0 B0 (9 sn) | K0 Y8 B2 †12 sn | K0 Y9 B1 †10 sn |
| mining_barge | K0 Y0 B10 | K0 Y10 B0 †29 sn | K0 Y10 B0 †20 sn |
| patrol_corvette | K10 Y0 B0 (5 sn) | K10 Y0 B0 (11 sn) | K10 Y0 B0 (17 sn) |
| pirate_brute | K10 Y0 B0 (10 sn) | K0 Y6 B4 †17 sn | K0 Y10 B0 †19 sn |
| pirate_sniper | K7 Y3 B0 (10 sn) †11 sn | K0 Y10 B0 †9 sn | K0 Y10 B0 †8 sn |
| strike_destroyer | K10 Y0 B0 (4 sn) | K10 Y0 B0 (8 sn) | K10 Y0 B0 (11 sn) |

## 3. Ticaret makası

Galaksi: 24 sistem. Her mal için başlangıç stoklarıyla orta fiyat (itibar indirimi hariç) en düşük ve en yüksek istasyon, aradaki atlama sayısı ve 20 birimlik yükte brüt kâr.

| Mal | En ucuz | ¢ | En pahalı | ¢ | Atlama | 20 birim kâr ¢ |
|---|---|---:|---|---:|---:|---:|
| iron_ore | Fenra (s6_1) | 11 | Belia (s19_2) | 32 | 2 | 418 |
| crystal | Zenul (s20_1) | 27 | Doron (s5_1) | 84 | 1 | 1142 |
| food | Iraum (s18_1) | 14 | Akan (s16_0) | 56 | 5 | 847 |
| alloy | Morar (station_forge) | 28 | Zenon (s7_1) | 118 | 1 | 1811 |
| copper_ore | Doron (s5_0) | 22 | Fenra (s6_2) | 44 | 2 | 439 |
| ice | Fenra (s6_0) | 11 | Elvaul (s1_1) | 16 | 5 | 112 |
| gas | Elvaul (s1_1) | 16 | Selra (s12_0) | 22 | 3 | 111 |
| water | Orul (s3_alien) | 11 | Orul (s3_1) | 31 | 0 | 399 |
| fuel | Zenul (s20_1) | 31 | Iraeya (s23_0) | 62 | 3 | 609 |
| electronics | Nesia (s2_0) | 80 | Orul (s3_alien) | 165 | 4 | 1702 |
| machinery | Zenul (s20_1) | 150 | Yaris (s13_0) | 394 | 2 | 4880 |
| medicine | Fenra (s6_1) | 62 | Doron (s5_1) | 179 | 2 | 2341 |
| contraband | Yaris (s13_0) | 74 | Fenra (s6_1) | 308 | 3 | 4686 |
| repair_kit | Nesia (s2_0) | 95 | Orul (s3_1) | 113 | 4 | 359 |

## 4. Kazı geliri

Kazı lazeri olan tasarımlar: dakikada kazılan birim (tam tayfa, taş yanındayken), ambarın dolma süresi ve bir dolu ambarın demir cevheri ortalama fiyatıyla değeri. Gerçek gelir istasyona gidiş-dönüşle sınırlıdır.

| Tasarım | Birim/dk | Ambar dolar (dk) | Dolu ambar ¢ (demir) |
|---|---:|---:|---:|
| deep_miner | 120 | 0.4 | 1009 |
| light_scout | 60 | 0.2 | 202 |
| mining_barge | 120 | 0.3 | 808 |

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
| 6 hafif (2 korvet, 2 fırkateyn, 2 muhrip) | 12 | 55960 ¢ | 8 | 4/4 | 17 sn | 0 ¢ |
| 6 hafif (2 korvet, 2 fırkateyn, 2 muhrip) | 12 | 55960 ¢ | 14 | 4/4 | 28 sn | 0 ¢ |
| 6 hafif (2 korvet, 2 fırkateyn, 2 muhrip) | 12 | 55960 ¢ | 24 | 2/4 | 112 sn | 9338 ¢ |
| 8 önleyici | 8 | 19200 ¢ | 8 | 4/4 | 28 sn | 600 ¢ |
| 8 önleyici | 8 | 19200 ¢ | 14 | 0/4 | 180 sn | 15600 ¢ |
| 8 önleyici | 8 | 19200 ¢ | 24 | 0/4 | 139 sn | 17400 ¢ |
| 2 ağır kruvazör + 4 önleyici | 14 | 73840 ¢ | 8 | 4/4 | 20 sn | 0 ¢ |
| 2 ağır kruvazör + 4 önleyici | 14 | 73840 ¢ | 14 | 4/4 | 36 sn | 3600 ¢ |
| 2 ağır kruvazör + 4 önleyici | 14 | 73840 ¢ | 24 | 4/4 | 66 sn | 7800 ¢ |
| taşıyıcı + 2 muhrip + 4 önleyici | 13 | 75380 ¢ | 8 | 4/4 | 23 sn | 0 ¢ |
| taşıyıcı + 2 muhrip + 4 önleyici | 13 | 75380 ¢ | 14 | 4/4 | 37 sn | 0 ¢ |
| taşıyıcı + 2 muhrip + 4 önleyici | 13 | 75380 ¢ | 24 | 0/4 | 180 sn | 6600 ¢ |
| zırhlı + 2 kruvazör + 8 önleyici | 26 | 162140 ¢ | 8 | 4/4 | 12 sn | 0 ¢ |
| zırhlı + 2 kruvazör + 8 önleyici | 26 | 162140 ¢ | 14 | 4/4 | 24 sn | 0 ¢ |
| zırhlı + 2 kruvazör + 8 önleyici | 26 | 162140 ¢ | 24 | 4/4 | 36 sn | 3600 ¢ |

