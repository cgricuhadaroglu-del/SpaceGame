# Uzay: denge raporu

Üreten: tools/Uzay.Balance (seed 42, 2026-12-13 17:17). Sayılar oyunun verisinden ve kurallarından hesaplanır; tahmin değil, ama düellolar basit yapay zekâyla oynanır (oyuncu daha iyi ya da kötü uçabilir).

## 1. Gemiler

| Tasarım | Gövde | Fiyat ¢ | Gövde can | Kalkan | DPS | Son hız | İvme | Kargo | Enerji ± | Tayfa |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| ash_shade | scout | 2610 | 280 | 0 | 30.0 | 24.4 | 14.6 | 10 | +4 | 5 |
| battleship | battleship | 83800 | 5292 | 240 | 989.8 | 10.2 | 6.1 | 25 | +33 | 44 |
| battleship_mk2 | battleship | 191900 | 7222 | 600 | 2431.8 | 10.0 | 6.0 | 25 | +77 | 44 |
| bulk_freighter | freighter | 7550 | 860 | 60 | 36.0 | 15.2 | 9.1 | 110 | +9 | 7 |
| deep_miner | miner | 7340 | 817 | 60 | 30.0 | 16.8 | 10.1 | 50 | +3 | 10 |
| defense_tower | tower | 2750 | 535 | 60 | 72.0 | 4.5 | 2.7 | 0 | +2 | 6 |
| dreadnought | dreadnought | 307550 | 11118 | 1050 | 2642.4 | 15.9 | 9.5 | 35 | +53 | 37 |
| drone_fighter | drone | 1400 | 112 | 0 | 30.0 | 25.0 | 15.0 | 0 | +7 | 4 |
| escort_carrier | cruiser | 46750 | 3870 | 150 | 28.0 | 16.8 | 10.1 | 15 | +30 | 10 |
| fleet_carrier | carrier | 43300 | 2729 | 120 | 72.0 | 15.0 | 9.0 | 70 | +7 | 16 |
| fleet_carrier_mk2 | carrier | 55300 | 3440 | 120 | 72.0 | 16.0 | 9.6 | 70 | +1 | 16 |
| heavy_cruiser | cruiser | 32120 | 2542 | 120 | 441.1 | 14.2 | 8.5 | 15 | +20 | 20 |
| heavy_cruiser_mk2 | cruiser | 57400 | 3440 | 210 | 713.1 | 14.1 | 8.5 | 15 | +1 | 20 |
| heavy_frigate | frigate | 9870 | 946 | 60 | 126.6 | 15.5 | 9.3 | 6 | +1 | 11 |
| heavy_frigate_mk2 | frigate | 16490 | 951 | 95 | 118.4 | 20.6 | 12.4 | 6 | 0 | 11 |
| heavy_hauler | hauler | 6050 | 740 | 60 | 60.0 | 13.7 | 8.2 | 40 | +12 | 8 |
| interceptor | interceptor | 2400 | 194 | 0 | 45.0 | 17.0 | 10.2 | 2 | +6 | 5 |
| interceptor_mk2 | interceptor | 5090 | 199 | 0 | 94.0 | 16.2 | 9.7 | 2 | +3 | 5 |
| light_scout | scout | 2830 | 255 | 0 | 30.0 | 23.8 | 14.3 | 10 | +1 | 6 |
| mining_barge | hauler | 5950 | 730 | 60 | 0.0 | 13.7 | 8.2 | 40 | +8 | 8 |
| patrol_corvette | corvette | 6870 | 483 | 60 | 35.8 | 17.8 | 10.7 | 8 | +11 | 9 |
| pirate_bomber | corvette | 6440 | 310 | 0 | 34.2 | 16.8 | 10.1 | 8 | +5 | 5 |
| pirate_brute | corvette | 4280 | 382 | 0 | 5.2 | 17.0 | 10.2 | 8 | +6 | 4 |
| pirate_raider | scout | 2260 | 265 | 0 | 30.0 | 12.8 | 7.7 | 10 | +9 | 4 |
| pirate_sniper | scout | 2450 | 223 | 0 | 15.3 | 13.5 | 8.1 | 10 | +9 | 4 |
| strike_destroyer | destroyer | 11240 | 991 | 60 | 156.6 | 14.5 | 8.7 | 6 | 0 | 13 |
| strike_destroyer_mk2 | destroyer | 16000 | 974 | 60 | 148.4 | 16.7 | 10.0 | 6 | 0 | 13 |
| supply_tender | frigate | 9890 | 657 | 95 | 15.0 | 15.8 | 9.5 | 6 | +10 | 8 |

## 2. Korsana karşı düello

Her tasarım pirate_raider akıncılarına karşı, açık uzayda, 120 sn sınırla 10 kez dövüşür (iki taraf da korsan yapay zekâsıyla uçar). K: kazandı, Y: yenildi, B: 120 sn içinde sonuç yok; parantezde kazanılan dövüşlerin ortalama süresi, † ile yenilgide ortalama dayanma süresi. Mermi hasarı katı (combat.json damageScale): 0.35.

| Tasarım | 1 akıncı | 2 akıncı | 3 akıncı |
|---|---|---|---|
| ash_shade | K10 Y0 B0 (9 sn) | K0 Y9 B1 †12 sn | K0 Y10 B0 †9 sn |
| battleship | K10 Y0 B0 (3 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (7 sn) |
| battleship_mk2 | K10 Y0 B0 (2 sn) | K10 Y0 B0 (4 sn) | K10 Y0 B0 (6 sn) |
| bulk_freighter | K10 Y0 B0 (9 sn) | K8 Y0 B2 (24 sn) | K0 Y7 B3 †36 sn |
| deep_miner | K10 Y0 B0 (10 sn) | K10 Y0 B0 (26 sn) | K0 Y10 B0 †22 sn |
| defense_tower | K10 Y0 B0 (7 sn) | K10 Y0 B0 (14 sn) | K0 Y10 B0 †27 sn |
| dreadnought | K10 Y0 B0 (2 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (6 sn) |
| drone_fighter | K0 Y1 B9 †8 sn | K0 Y7 B3 †9 sn | K0 Y9 B1 †8 sn |
| escort_carrier | K10 Y0 B0 (10 sn) | K10 Y0 B0 (24 sn) | K2 Y1 B7 (27 sn) †111 sn |
| fleet_carrier | K10 Y0 B0 (8 sn) | K10 Y0 B0 (15 sn) | K10 Y0 B0 (22 sn) |
| fleet_carrier_mk2 | K10 Y0 B0 (8 sn) | K10 Y0 B0 (15 sn) | K10 Y0 B0 (21 sn) |
| heavy_cruiser | K10 Y0 B0 (3 sn) | K10 Y0 B0 (6 sn) | K10 Y0 B0 (8 sn) |
| heavy_cruiser_mk2 | K10 Y0 B0 (2 sn) | K10 Y0 B0 (5 sn) | K10 Y0 B0 (7 sn) |
| heavy_frigate | K10 Y0 B0 (4 sn) | K10 Y0 B0 (7 sn) | K10 Y0 B0 (11 sn) |
| heavy_frigate_mk2 | K10 Y0 B0 (3 sn) | K10 Y0 B0 (6 sn) | K10 Y0 B0 (9 sn) |
| heavy_hauler | K10 Y0 B0 (7 sn) | K10 Y0 B0 (18 sn) | K3 Y7 B0 (24 sn) †22 sn |
| interceptor | K10 Y0 B0 (8 sn) | K3 Y2 B5 (15 sn) †16 sn | K0 Y10 B0 †11 sn |
| interceptor_mk2 | K10 Y0 B0 (4 sn) | K10 Y0 B0 (8 sn) | K6 Y2 B2 (12 sn) †12 sn |
| light_scout | K10 Y0 B0 (9 sn) | K0 Y10 B0 †13 sn | K0 Y9 B1 †10 sn |
| mining_barge | K0 Y0 B10 | K0 Y10 B0 †23 sn | K0 Y10 B0 †18 sn |
| patrol_corvette | K10 Y0 B0 (5 sn) | K10 Y0 B0 (11 sn) | K10 Y0 B0 (18 sn) |
| pirate_bomber | K8 Y0 B2 (14 sn) | K2 Y5 B3 (23 sn) †18 sn | K0 Y9 B1 †12 sn |
| pirate_brute | K10 Y0 B0 (10 sn) | K0 Y5 B5 †17 sn | K0 Y10 B0 †14 sn |
| pirate_sniper | K7 Y3 B0 (10 sn) †12 sn | K0 Y10 B0 †9 sn | K0 Y10 B0 †8 sn |
| strike_destroyer | K10 Y0 B0 (3 sn) | K10 Y0 B0 (7 sn) | K10 Y0 B0 (11 sn) |
| strike_destroyer_mk2 | K10 Y0 B0 (3 sn) | K10 Y0 B0 (6 sn) | K10 Y0 B0 (9 sn) |
| supply_tender | K10 Y0 B0 (16 sn) | K1 Y9 B0 (32 sn) †35 sn | K0 Y10 B0 †22 sn |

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
| 6 hafif (2 korvet, 2 fırkateyn, 2 muhrip) | 12 | 55960 ¢ | 8 | 4/4 | 20 sn | 6870 ¢ |
| 6 hafif (2 korvet, 2 fırkateyn, 2 muhrip) | 12 | 55960 ¢ | 14 | 4/4 | 29 sn | 9680 ¢ |
| 6 hafif (2 korvet, 2 fırkateyn, 2 muhrip) | 12 | 55960 ¢ | 24 | 0/4 | 106 sn | 48558 ¢ |
| 8 önleyici | 8 | 19200 ¢ | 8 | 0/4 | 180 sn | 11400 ¢ |
| 8 önleyici | 8 | 19200 ¢ | 14 | 0/4 | 138 sn | 15600 ¢ |
| 8 önleyici | 8 | 19200 ¢ | 24 | 0/4 | 15 sn | 19200 ¢ |
| 2 ağır kruvazör + 4 önleyici | 14 | 73840 ¢ | 8 | 4/4 | 15 sn | 3600 ¢ |
| 2 ağır kruvazör + 4 önleyici | 14 | 73840 ¢ | 14 | 4/4 | 27 sn | 1800 ¢ |
| 2 ağır kruvazör + 4 önleyici | 14 | 73840 ¢ | 24 | 4/4 | 57 sn | 9000 ¢ |
| taşıyıcı + 2 muhrip + 4 önleyici | 13 | 75380 ¢ | 8 | 4/4 | 33 sn | 3600 ¢ |
| taşıyıcı + 2 muhrip + 4 önleyici | 13 | 75380 ¢ | 14 | 3/4 | 83 sn | 1800 ¢ |
| taşıyıcı + 2 muhrip + 4 önleyici | 13 | 75380 ¢ | 24 | 3/4 | 146 sn | 17430 ¢ |
| zırhlı + 2 kruvazör + 8 önleyici | 26 | 167240 ¢ | 8 | 4/4 | 13 sn | 0 ¢ |
| zırhlı + 2 kruvazör + 8 önleyici | 26 | 167240 ¢ | 14 | 4/4 | 22 sn | 3600 ¢ |
| zırhlı + 2 kruvazör + 8 önleyici | 26 | 167240 ¢ | 24 | 4/4 | 35 sn | 10200 ¢ |

## 8. Çağ ölçeği (görev 362)

Korsanlar oyuncunun çağıyla güçlenir. Aynı akın (14 korsan) farklı çağlarda; filo tasarımları hazır şablonlardan (Mk II = üst kademe silahlı). Oyuncunun teknoloji bonusları (filo hasarı vb.) bu sınamada yok; yalnız korsan ölçeği. 4 tekrar.

| Filo | Çağ | Kazanma | Ort. süre | Ort. kayıp |
|---|---:|---:|---:|---:|
| 2 ağır kruvazör + 4 önleyici | 1 | 4/4 | 27 sn | 1800 ¢ |
| 2 ağır kruvazör + 4 önleyici | 3 | 4/4 | 26 sn | 6000 ¢ |
| 2 ağır kruvazör + 4 önleyici | 5 | 4/4 | 31 sn | 7200 ¢ |
| 2 ağır kruvazör Mk II + 4 önleyici | 1 | 4/4 | 19 sn | 4800 ¢ |
| 2 ağır kruvazör Mk II + 4 önleyici | 3 | 4/4 | 18 sn | 4200 ¢ |
| 2 ağır kruvazör Mk II + 4 önleyici | 5 | 4/4 | 21 sn | 2400 ¢ |
| 2 fırkateyn Mk II + 2 muhrip Mk II | 1 | 4/4 | 24 sn | 4123 ¢ |
| 2 fırkateyn Mk II + 2 muhrip Mk II | 3 | 4/4 | 29 sn | 8245 ¢ |
| 2 fırkateyn Mk II + 2 muhrip Mk II | 5 | 3/4 | 71 sn | 20613 ¢ |

## 7. Silah kademeleri (görev 278)

Ham DPS = hasar × atış hızı × saçma (damageScale ve isabet öncesi). Kalkan/zırh sütunları combat.json çarpanlarıyla. Benzersiz ödül parçaları ayrı işaretli.

| Parça | Kademe | Tür | Boyut | Fiyat | Ham DPS | Kalkana | Zırha | Güç | DPS / 1000 ¢ |
|---|---:|---|---|---:|---:|---:|---:|---:|---:|
| cannon | T1 | Kinetic | 2×1 sabit | 350 | 30.0 | 15.0 | 30.0 | 1 | 85.7 |
| laser | T1 | Energy | 2×1 sabit | 450 | 30.0 | 45.0 | 18.0 | 3 | 66.7 |
| cannon_t2 | T2 | Kinetic | 2×1 sabit | 900 | 40.0 | 20.0 | 40.0 | 1 | 44.4 |
| flak_cannon | T2 | Kinetic | 2×1 sabit | 420 | 31.2 | 15.6 | 31.2 | 1 | 74.3 |
| laser_t2 | T2 | Energy | 2×1 sabit | 1000 | 48.0 | 72.0 | 28.8 | 4 | 48.0 |
| missile_rack | T2 | Explosive | 2×1 sabit | 620 | 15.3 | 9.2 | 21.4 | 1 | 24.7 |
| cannon_t3 | T3 | Kinetic | 2×1 sabit | 2200 | 60.0 | 30.0 | 60.0 | 3 | 27.3 |
| flak_t3 | T3 | Kinetic | 2×1 sabit | 1300 | 63.0 | 31.5 | 63.0 | 1 | 48.5 |
| ion_cannon | T3 | Energy | 2×1 sabit | 700 | 11.2 | 16.8 | 6.7 | 3 | 16.0 |
| laser_t3 | T3 | Energy | 2×1 sabit | 2300 | 66.0 | 99.0 | 39.6 | 6 | 28.7 |
| missile_t3 | T3 | Explosive | 2×1 sabit | 2400 | 44.8 | 26.9 | 62.7 | 1 | 18.7 |
| torpedo_launcher | T3 | Explosive | 3×1 sabit | 1500 | 17.1 | 10.3 | 23.9 | 1 | 11.4 |
| frost_lance (benzersiz) | T4 | Kinetic | 2×1 sabit | 7500 | 88.0 | 44.0 | 88.0 | 4 | 11.7 |
| laser_t4 | T4 | Energy | 2×1 sabit | 4200 | 97.5 | 146.3 | 58.5 | 7 | 23.2 |
| plasma_t4 | T4 | Energy | 2×1 sabit | 4200 | 96.0 | 144.0 | 57.6 | 7 | 22.9 |
| graviton_cannon (benzersiz) | T5 | Kinetic | 2×1 sabit | 9500 | 117.0 | 58.5 | 117.0 | 4 | 12.3 |
| leviathan_maw (benzersiz) | T5 | Energy | 2×1 sabit | 8000 | 124.8 | 187.2 | 74.9 | 6 | 15.6 |
| missile_t5 | T5 | Explosive | 2×1 sabit | 6800 | 88.0 | 52.8 | 123.2 | 2 | 12.9 |
| pulsar_lance (benzersiz) | T5 | Energy | 3×1 sabit | 9500 | 102.0 | 153.0 | 61.2 | 9 | 10.7 |
| void_lance | T5 | Energy | 2×1 sabit | 7500 | 115.2 | 172.8 | 69.1 | 4 | 15.4 |
| warden_lance (benzersiz) | T5 | Energy | 2×1 sabit | 9000 | 128.0 | 192.0 | 76.8 | 5 | 14.2 |
| warlord_cannon (benzersiz) | T5 | Kinetic | 2×1 sabit | 9800 | 105.6 | 52.8 | 105.6 | 5 | 10.8 |
| turret_light | T1 | Kinetic | 1×1 taret | 320 | 15.0 | 7.5 | 15.0 | 1 | 46.9 |
| turret | T2 | Kinetic | 2×2 taret | 550 | 36.0 | 18.0 | 36.0 | 2 | 65.5 |
| turret_heavy | T3 | Kinetic | 3×3 taret | 1400 | 110.0 | 55.0 | 110.0 | 4 | 78.6 |
| turret_light_t3 | T3 | Kinetic | 1×1 taret | 1100 | 28.0 | 14.0 | 28.0 | 1 | 25.5 |
| hoard_cannon (benzersiz) | T4 | Kinetic | 2×2 taret | 6000 | 72.0 | 36.0 | 72.0 | 3 | 12.0 |
| reef_turret (benzersiz) | T4 | Kinetic | 2×2 taret | 6500 | 70.0 | 35.0 | 70.0 | 3 | 10.8 |
| storm_turret (benzersiz) | T4 | Energy | 2×2 taret | 6500 | 61.6 | 92.4 | 37.0 | 5 | 9.5 |
| turret_plasma | T4 | Energy | 3×3 taret | 5200 | 200.0 | 300.0 | 120.0 | 8 | 38.5 |
| turret_t4 | T4 | Energy | 2×2 taret | 3200 | 104.0 | 156.0 | 62.4 | 5 | 32.5 |
| turret_nova | T5 | Energy | 3×3 taret | 9000 | 315.0 | 472.5 | 189.0 | 12 | 35.0 |

Kademe ortalamaları (benzersizler hariç):

- T1: 3 silah, ortalama ham DPS 25.0, ortalama fiyat 373 ¢
- T2: 5 silah, ortalama ham DPS 34.1, ortalama fiyat 698 ¢
- T3: 8 silah, ortalama ham DPS 50.0, ortalama fiyat 1613 ¢
- T4: 4 silah, ortalama ham DPS 124.4, ortalama fiyat 4200 ¢
- T5: 3 silah, ortalama ham DPS 172.7, ortalama fiyat 7767 ¢

Çağ ölçeği: korsan hasarı çağ başına +%10, dayanıklılığı +%15; seçkin korsan ayrıca ×1,25 hasar, ×1,4 dayanıklılık (Round13).

## 9. Taret ve sabit silah karşılaştırması (görev 421)

Sabit silah gemiyle döner (±12°, t_gimbal ile ±20°); taret kendi döner (t_servos ile %50 hızlı). Hücre başına DPS yerleşim verimini, güç başına DPS reaktör yükünü gösterir. Benzersizler hariç.

| Kademe | Sabit: sayı | Sabit DPS/hücre | Sabit DPS/güç | Taret: sayı | Taret DPS/hücre | Taret DPS/güç | Taret/Sabit (hücre) |
|---:|---:|---:|---:|---:|---:|---:|---:|
| T1 | 2 | 15.0 | 20.0 | 1 | 15.0 | 15.0 | 1.00 |
| T2 | 4 | 16.8 | 24.6 | 1 | 9.0 | 18.0 | 0.54 |
| T3 | 6 | 21.4 | 26.6 | 2 | 20.1 | 27.8 | 0.94 |
| T4 | 2 | 48.4 | 13.8 | 2 | 24.1 | 22.9 | 0.50 |
| T5 | 2 | 50.8 | 36.4 | 1 | 35.0 | 26.3 | 0.69 |

Okuma: oran 1'in altındaysa taret aynı alana daha az hasar sığdırır; bunun karşılığı her yöne ateş edebilmesidir.

## 11. Doktrin sınaması (görev 477)

2 ağır kruvazör + 4 önleyici, 3. çağ, 16 korsana karşı, 6 tekrar. Doktrin çarpanları oyundaki işlevle aynı (Round21.ApplyDoctrine).

| Doktrin | Kazanma | Ort. süre | Ort. kayıp |
|---|---:|---:|---:|
| Dengeli | 5/6 | 59 sn | 3600 ¢ |
| Saldırı | 6/6 | 33 sn | 7600 ¢ |
| Savunma | 5/6 | 59 sn | 3600 ¢ |
| Çevik | 6/6 | 31 sn | 2400 ¢ |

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
| pirate_raider | 1.0 | 7.5 | 0.13 | - | - | 1 | good |
| pirate_brute | 1.0 | 8.8 | 0.12 | - | - | 1 | good |

## 13. Arena örnekleri (görev 620)

| A | B | Kazanan | Süre | A hasarı | B hasarı |
|---|---|---|---:|---:|---:|
| heavy_cruiser ×1 | pirate_raider ×3 | A | 10 sn | 614 | 24 |
| heavy_cruiser_mk2 ×1 | heavy_cruiser ×1 | A | 6 sn | 826 | 217 |
| battleship_mk2 ×1 | battleship ×1 | A | 3 sn | 1759 | 291 |
| interceptor_mk2 ×2 | strike_destroyer ×1 | B | 9 sn | 228 | 288 |

