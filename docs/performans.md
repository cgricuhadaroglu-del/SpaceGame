# Uzay: performans ölçümü (görev 72)

Üreten: `dotnet run -c Release --project tools/Uzay.Balance -- --perf [n]` (2026-12-13 13:21, 4 çekirdekli bulut makinesi, tek iş parçacığı). Yalnız simülasyon; çizim ölçülmez.

| Gemi | Ort. ms/kare | %95 ms | En kötü ms | En çok mermi | Hayatta kalan |
|---:|---:|---:|---:|---:|---:|
| 100 | 0.43 | 0.59 | 8.37 | 22 | 98 |
| 250 | 0.54 | 1.38 | 7.14 | 57 | 247 |
| 500 | 1.13 | 1.34 | 9.63 | 113 | 485 |

Hedef: 60 FPS'te bir kare 16,7 ms; simülasyona en çok ~4 ms ayrılır (gerisi çizim, arayüz). Karar: motor belgesindeki ~500 etkin birim hedefi.
