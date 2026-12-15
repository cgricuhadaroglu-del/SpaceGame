# Irk gemileri dengesi, küçük kusurlar ve paket (v0.71)

Bu belge 15.12 turunun ölçümünü ve kurallarını tutar. Tablo `dotnet run --project tools/Uzay.Balance -- --race-table --duels --write dosya` ile yeniden üretilir.

## Ölçüm aracı

- `--race-table [--duels] [--write dosya]`: her sınıfta altı ırk gemisi ve eski hazır gemi; fiyat, can, kalkan, hasar/sn, ivme, kare, can ve hasar / 1000 ¢, enerji dengesi, "boyun" (1, 2, 3 karelik en kötü kesiğin köprüden kopardığı gövde payı) ve sınıf içi düello puanı (12 üzerinden).
- `--parts-bench`: Kehribar korvetinde silah ve zırh değiştirip düello yapar. Sonuç ikili (kazandı/kaybetti) olduğu için gürültülüdür.
- `--team a:n b:m`: eşit fiyatlı takım karşılaştırması.
- Düello gürültülü: aynı sayılarla yerleşim değişince puan ±3, bazen ±5 oynuyor. Tek düello puanına göre ayar yapma; ivme, can/fiyat ve boyun sütunları kesin.

## Kurallar

- **Omurga (`DesignCells.Keel`, `HullDamage.KeelLoss/KeelCost/KeelMax`)**: 1-3 karelik bir kesik gövdenin %15'inden fazlasını köprüden koparıyorsa o kareler güçlenir (çarpan en çok 6). İnce kol tek isabetle kopmaz. 3 karelik kesik yalnız 60 kare ve üstü gövdede sayılır.
- **Köprü yeri**: ShipGen köprüyü boyun ölçüsü en düşük çıkan yere koyar (0,64 → 0,22 arası dener). Çapalı köprü ince boyunda kalıyorsa çapa atlanır (`Fitter.FreeBridge`).
- **Donanımı tablo belirler, çapa yalnız yerini**: `BigShips` çapasındaki parça `Kits` tablosunda yoksa ya da sayısı dolduysa atlanır (`Fitter.Wanted`; köprü, reaktör, kamara, koridor hep konur). Yeni donanımı tabloya yaz, çapayı değil.
- **Hazır gemiler v0.61 ailelerini kullanır** (Kehribar: gatling, keskin nişancı, salvo roket, darbeli/nükleer motor, yoğun zırh; Mavi: darbeli lazer, bozucu, iyon dizisi, seramik; Korsan: saçma, salvo, alev püskürtücü, kompozit; Orun: ısıl mızrak, kristal/biyo zırh; Kül: plazma püskürtücü, bozucu; Sayıcılar: keskin nişancı, gatling).
- `ShipStats.Dps` saçma sayısını (`pellets`) sayar.
- Parça ayarı: `armor_dense` can 90→76, `engine_pulse` itki 430→400, `sniper_cannon` hasar 80→96, `sniper_t4` 210→250, `turret_gatling` 4,2→5,2.
- Testler `Round70Tests` (boyun ≤ %45, omurga, saçma) ve `DoorPathTests`.

## Kusurlar

- **Tayfa kapıdan yürür**: kapı yerleri artık simülasyonda (`World/Doors.cs`: oda yüzü başına tek kapı, kapısız odaya bir kapı, kopuk oda kümesi kalmaz). `Logistics.Path(..., doors: true)` duvardan geçişe 60 ceza yazar; yalnız görünen tayfa (`Roster.Go`) kullanır, ikmal ve müdahale kuralları eski yolu kullanır (denge aynı). Görüntü `ShipView.Doors` aynı kaynaktan çizer.
- **Sayıcı gemisindeki kırmızı-beyaz kareler**: `armor_nanite`in Sayıcı çizimi yoktu, Kehribar reaktif karosu çıkıyordu. Sayıcı gövdesinde düz zırh kodla çizilir (`ShipView.Materials` "lattice").
- **Namlu parlaması**: Mavi, Orun, Kül ve Sayıcı stilinde `--arsenal-demo=weapons:cannon_t2,gatling,sniper_cannon,close --arsenal-style=<ırk>` kare dizisiyle bakıldı; parlama namlu ucunda, namlu geri tepiyor. Düzeltme gerekmedi.

## Paket

- `tools/paket-sikistir.py`: `.import` ayarını yazar, kaynak PNG'ye dokunmaz. Normal haritası kayıplı WebP 0,90, hasar katmanı 0,85, Blender gövde/istasyon/gezegen/ay taban rengi 0,92; parça taban rengi, ışık katmanı, ikon ve karo dokusu kayıpsız. Yeni doku ekleyince betiği yeniden çalıştır, sonra `--headless --import`.
- Ölçüm ve silme adayları: bkz. en alttaki "Paket ölçümü".

## Bilinen eksikler

- Korsan gemileri sınıfının yaklaşık %60 fiyatında ve bire bir düelloda kaybeder (kalabalık gelmeleri bekleniyor); eşit fiyatlı takım testinde dretnotta denk, savaş gemisi ve kruvazörde geride.
- Mavi korvet-kruvazör arasında, Kehribar ve Mavi savaş gemisi ve dretnotta önde. Kül savaş gemisi son birleşmeden sonra düelloda geriledi (sayılar aynı, yerleşim değişti).
- Korsan dretnotunun ivmesi savaş gemisinden yüksekti (9,7 / 7,4): v0.72'de dretnot art yakıcıları ve bir nükleer motoru bıraktı, ivme 6,2 (fiyat 194959 → 183499, can 9190 → 9141). Savaş gemisine motor eklenemedi (kıçta yer yok: art yakıcı×3 eksik).
- Kül savaş gemisi v0.72'de denendi (7 motor → 5, zırh artışı): düello 2 → 1, düzelmedi, geri alındı.
- Eksik kalan donanım (yer ya da güç yetmedi): üretici raporundaki "eksik:" sütunu.
- Lazer T1 top T1'e yeniliyor (bu turdan önce de öyleydi, dokunulmadı).

## Tablo (15.12, birleşme sonrası)

### hauler

| Gemi | Fiyat ¢ | Can | Kalkan | Hasar/sn | Son hız | İvme | Kare | Can/1000¢ | Hasar/1000¢ | Enerji ± | Boyun 1/2/3 kare % | Düello (12) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| kehribar_hauler | 6975 | 744 | 0 | 30 | 22.2 | 13.3 | 52 | 107 | 4.3 | +12.5 | 0/35/35 | 0 (-10.8) |
| mavi_hauler | 13379 | 1005 | 95 | 60 | 24.1 | 14.5 | 58 | 82 | 4.5 | +7.5 | 0/3/5 | 12 (+10.9) |
| korsan_hauler | 10634 | 737 | 0 | 50 | 21.8 | 13.1 | 52 | 69 | 4.7 | +11.5 | 0/17/17 | 2 (-6.8) |
| orun_hauler | 17136 | 824 | 0 | 96 | 27.6 | 16.5 | 56 | 48 | 5.6 | +1.5 | 4/4/4 | 6 (-0.3) |
| kul_hauler | 17584 | 954 | 0 | 154 | 28.3 | 17.0 | 56 | 54 | 8.8 | +15.5 | 2/16/21 | 7 (+2.2) |
| orgu_hauler | 20724 | 756 | 0 | 47 | 21.5 | 12.9 | 52 | 36 | 2.3 | +16 | 0/0/6 | 6 (-1.3) |
| heavy_hauler | 6550 | 840 | 60 | 60 | 15.7 | 9.4 | 59 | 137 | 9.2 | +12 | 0/0/0 | 9 (+6.1) |

### corvette

| Gemi | Fiyat ¢ | Can | Kalkan | Hasar/sn | Son hız | İvme | Kare | Can/1000¢ | Hasar/1000¢ | Enerji ± | Boyun 1/2/3 kare % | Düello (12) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| kehribar_corvette | 11250 | 1162 | 60 | 90 | 21.7 | 13.0 | 57 | 109 | 8.0 | +12.5 | 4/4/44 | 4 (-3.8) |
| mavi_corvette | 14560 | 939 | 60 | 90 | 24.5 | 14.7 | 58 | 69 | 6.2 | +11.5 | 2/16/16 | 9 (+5.4) |
| korsan_corvette | 13480 | 955 | 0 | 108 | 27.6 | 16.6 | 55 | 71 | 8.0 | +5.5 | 2/13/18 | 0 (-10.5) |
| orun_corvette | 26512 | 1045 | 120 | 96 | 33.3 | 20.0 | 56 | 44 | 3.6 | +4 | 4/18/18 | 9 (+5.7) |
| kul_corvette | 28032 | 771 | 0 | 308 | 48.4 | 29.0 | 54 | 28 | 11.0 | +6.5 | 0/33/33 | 9.5 (+5.9) |
| orgu_corvette | 41381 | 1415 | 0 | 107 | 32.9 | 19.7 | 59 | 34 | 2.6 | +1 | 15/34/34 | 7 (+3.0) |
| patrol_corvette | 6930 | 499 | 60 | 62 | 21.6 | 13.0 | 32 | 81 | 8.9 | +11 | 0/0/78 | 3.5 (-5.7) |

### frigate

| Gemi | Fiyat ¢ | Can | Kalkan | Hasar/sn | Son hız | İvme | Kare | Can/1000¢ | Hasar/1000¢ | Enerji ± | Boyun 1/2/3 kare % | Düello (12) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| kehribar_frigate | 26729 | 1874 | 95 | 270 | 20.8 | 12.5 | 96 | 74 | 10.1 | +6.5 | 1/7/7 | 6 (+0.8) |
| mavi_frigate | 31495 | 1703 | 120 | 238 | 20.2 | 12.1 | 92 | 58 | 7.6 | +18.5 | 0/13/13 | 9 (+4.8) |
| korsan_frigate | 22563 | 1283 | 60 | 295 | 28.1 | 16.8 | 79 | 60 | 13.1 | +13.5 | 1/9/33 | 2 (-7.9) |
| orun_frigate | 42851 | 2037 | 240 | 192 | 18.9 | 11.4 | 92 | 53 | 4.5 | +12.5 | 2/15/15 | 7 (+2.9) |
| kul_frigate | 45485 | 1450 | 95 | 494 | 38.1 | 22.8 | 90 | 34 | 10.9 | +7.5 | 0/20/20 | 12 (+10.3) |
| orgu_frigate | 67366 | 1896 | 240 | 188 | 35.5 | 21.3 | 96 | 32 | 2.8 | +15 | 0/30/30 | 6 (+0.7) |
| heavy_frigate | 9870 | 946 | 60 | 127 | 18.4 | 11.0 | 48 | 102 | 12.8 | +1 | 0/4/4 | 0 (-11.7) |

### cruiser

| Gemi | Fiyat ¢ | Can | Kalkan | Hasar/sn | Son hız | İvme | Kare | Can/1000¢ | Hasar/1000¢ | Enerji ± | Boyun 1/2/3 kare % | Düello (12) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| kehribar_cruiser | 58932 | 4819 | 240 | 460 | 17.2 | 10.3 | 158 | 86 | 7.8 | +29.5 | 7/7/7 | 5 (-1.6) |
| mavi_cruiser | 87153 | 5285 | 240 | 632 | 17.0 | 10.2 | 178 | 63 | 7.3 | +9 | 0/19/19 | 10 (+6.9) |
| korsan_cruiser | 56747 | 3383 | 190 | 741 | 19.3 | 11.6 | 163 | 63 | 13.1 | +18 | 1/2/39 | 3 (-5.3) |
| orun_cruiser | 92647 | 3585 | 300 | 728 | 21.5 | 12.9 | 148 | 42 | 7.9 | +26 | 2/6/6 | 7 (+1.4) |
| kul_cruiser | 106481 | 4428 | 120 | 1048 | 28.7 | 17.2 | 184 | 43 | 9.8 | +17.5 | 1/8/10 | 11 (+8.8) |
| orgu_cruiser | 114354 | 3305 | 360 | 364 | 27.0 | 16.2 | 146 | 32 | 3.2 | +19 | 7/12/12 | 6 (+0.7) |
| heavy_cruiser | 34370 | 2752 | 120 | 441 | 15.8 | 9.5 | 142 | 84 | 12.8 | +19 | 0/0/0 | 0 (-10.9) |

### battleship

| Gemi | Fiyat ¢ | Can | Kalkan | Hasar/sn | Son hız | İvme | Kare | Can/1000¢ | Hasar/1000¢ | Enerji ± | Boyun 1/2/3 kare % | Düello (12) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| kehribar_battleship | 181759 | 9038 | 300 | 1974 | 13.8 | 8.3 | 310 | 51 | 10.9 | +38 | 1/6/6 | 12 (+10.4) |
| mavi_battleship | 187141 | 8962 | 570 | 1442 | 16.1 | 9.7 | 326 | 51 | 7.7 | +15 | 0/17/17 | 10 (+8.3) |
| korsan_battleship | 115584 | 6273 | 360 | 1355 | 12.3 | 7.4 | 301 | 57 | 11.7 | +34.5 | 0/1/26 | 2.5 (-6.5) |
| orun_battleship | 199038 | 8900 | 600 | 1469 | 15.5 | 9.3 | 302 | 48 | 7.4 | +34 | 0/23/23 | 8 (+2.4) |
| kul_battleship | 195027 | 7224 | 600 | 2100 | 22.5 | 13.5 | 310 | 40 | 10.8 | +8.5 | 1/8/11 | 2 (-6.6) |
| orgu_battleship | 236797 | 8059 | 600 | 1141 | 22.7 | 13.6 | 298 | 37 | 4.8 | +8 | 3/13/13 | 4.5 (-2.2) |
| battleship | 87950 | 5762 | 240 | 990 | 11.3 | 6.8 | 310 | 68 | 11.3 | +31.5 | 0/0/0 | 3 (-5.8) |

### dreadnought

| Gemi | Fiyat ¢ | Can | Kalkan | Hasar/sn | Son hız | İvme | Kare | Can/1000¢ | Hasar/1000¢ | Enerji ± | Boyun 1/2/3 kare % | Düello (12) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| kehribar_dreadnought | 283708 | 11887 | 840 | 2614 | 12.8 | 7.7 | 452 | 45 | 9.2 | +17 | 0/1/6 | 11 (+8.6) |
| mavi_dreadnought | 324680 | 11341 | 1680 | 2912 | 13.2 | 7.9 | 428 | 40 | 9.0 | +128 | 0/18/18 | 10 (+8.6) |
| korsan_dreadnought | 194959 | 9190 | 600 | 2131 | 16.2 | 9.7 | 464 | 50 | 10.9 | +87 | 0/1/12 | 0 (-11.9) |
| orun_dreadnought | 326846 | 13436 | 1680 | 2827 | 13.5 | 8.1 | 470 | 46 | 8.6 | +17 | 4/17/17 | 4 (-2.7) |
| kul_dreadnought | 273651 | 9945 | 1140 | 2909 | 21.7 | 13.0 | 454 | 41 | 10.6 | +13 | 1/5/7 | 3 (-5.8) |
| orgu_dreadnought | 366803 | 10067 | 1260 | 2658 | 20.4 | 12.2 | 478 | 31 | 7.2 | +17 | 6/8/8 | 9 (+5.5) |
| dreadnought | 308630 | 11498 | 1050 | 2642 | 17.5 | 10.5 | 500 | 41 | 8.6 | +51.5 | 0/0/0 | 5 (-2.3) |


## Paket ölçümü (15.12)

| | Önce (main 23b1f307) | Sonra |
|---|---:|---:|
| İçe aktarılan dokular (.godot/imported) | 265 MB | 168 MB |
| Uzay.pck | 189,4 MB | 92,2 MB |
| Windows zip | 240 MB (v0.69) | 163 MB |

- pck artık GitHub'ın 100 MB tek dosya sınırının altında; zip hâlâ üstünde (exe 109 MB), oynanabilir dalı bölünmüş zip olarak kalır.
- Kalite denetimi: gövde tabanı 0,92'de 3 kat büyütmede hafif yumuşama dışında fark yok (PSNR ~33 dB); gezegen normal haritası gürültülü olduğu için PSNR düşük (~21 dB) ama oyun içi gezegen görüntüsünde fark seçilmedi. Yalnız bulut görüntüsünde (`--no-hdr`, Compatibility) bakıldı.
- Dışa aktarılan Windows sürümü bu ayarlarla elle denenmedi.

### Silme adayları (hiçbiri silinmedi)

| Aday | Dosya | Not |
|---|---:|---|
| Proje klasöründeki eski depo kopyasının `.git/lfs` klasörü | 4.844 | LFS 14.12'de kaldırıldı, artık hiçbir şey okumuyor |
| Proje klasöründeki eski depo kopyasının tamamı (`Uzay/`) | ~29.000 | 14.12 12:14Z'de kalmış; o commit GitHub main geçmişinde. Kaydedilmemiş değişiklik olup olmadığı ölçülemedi (ağ diskinde `git status` zaman aşımına uğradı) |
| Depoda eski parça seti `game/assets/sprites/**/parts` | 11.724 | Pakete girmiyor; 533 parçanın 532'sinin `sprites_hd` karşılığı var. ArtTool `export` yeniden üretir, sanat hattı ham girdi olarak kullanıyor olabilir |
| Depoda ikon dışı `@1x` kopyalar | 6.564 | Pakete girmiyor, kod yalnız ikonlarda `@1x` yüklüyor. Üstteki satırla birlikte tekil 12.426 dosya |
