# Uzay: büyük savaş ölçümü

## 18. Büyük savaş ölçümü (armada + cumhuriyet savunması)

Üreten: `--measure-battles` (2026-12-14 03:45, 4 çekirdekli bulut makinesi, tek iş parçacığı, 60 Hz). Armada BigBattle.LaunchArmada ile kurulur; oyuncu amiral gemisi (3. çağ ağır kruvazör, 4-5. çağ zırhlı) + 12 gemilik filo.
Savaş, bir tarafın savaşabilir gemisi kalmayınca ya da 20 dk dolunca biter. Yalnız simülasyon; çizim maliyeti oyunda F3 ile görülür (bulutta GPU yok, FPS ölçülemedi).

| Çağ | Armada (dalgalar) | Savunma (ilk dalga) | Sahada en çok gemi | Savaşa giren toplam | Süre | Kazanan | Ort. ms/adım | %95 ms | En kötü ms | En çok mermi |
|---:|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 3 | 65 (20+18+15+12) | 12 | 56 | 118 | 4.2 dk | savunma | 0.28 | 1.01 | 26.71 | 209 |
| 4 | 140 (36+32+28+24+20) | 22 | 113 | 238 | 6.3 dk | savunma | 0.43 | 0.72 | 5.11 | 526 |
| 5 | 255 (55+50+45+40+35+30) | 33 | 159 | 422 | 9.5 dk | savunma | 0.60 | 1.00 | 52.43 | 725 |
