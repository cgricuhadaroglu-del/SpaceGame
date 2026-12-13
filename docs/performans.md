# Uzay: performans ölçümü (görev 72)

Üreten: `dotnet run -c Release --project tools/Uzay.Balance -- --perf [n]` (2026-12-13 06:44, 4 çekirdekli bulut makinesi, tek iş parçacığı). Yalnız simülasyon; çizim ölçülmez.

| Gemi | Ort. ms/kare | %95 ms | En kötü ms | En çok mermi | Hayatta kalan |
|---:|---:|---:|---:|---:|---:|
| 100 | 0.35 | 0.47 | 4.08 | 14 | 96 |
| 250 | 0.36 | 0.62 | 6.25 | 44 | 232 |
| 500 | 0.81 | 1.07 | 1.42 | 101 | 451 |

Hedef: 60 FPS'te bir kare 16,7 ms; simülasyona en çok ~4 ms ayrılır (gerisi çizim, arayüz). Karar: motor belgesindeki ~500 etkin birim hedefi.

## Izgara öncesi / sonrası

Görev 72'de iki karesel (n²) döngü kaldırıldı: en yakın düşman araması ve mermi-gemi çarpışması artık 40 birimlik uzamsal ızgaradan (World/SpatialGrid.cs) aday alıyor; `FindShip` ikili arama yapıyor.

| Gemi | Önce ort. ms | Sonra ort. ms |
|---:|---:|---:|
| 500 | 1,22 | 0,81 |
| 1000 | 5,00 | 2,19 |

Sonuç: 500 birim simülasyonu bir karenin ~%5'ini kullanıyor; darboğaz artık çizim tarafında olacak (MultiMesh'e geçiş, gerektiğinde). Ölçüm bulut makinesinde; oyuncu bilgisayarında değişir.

## Çizim tarafı (görev 89)

- Ekran dışı kırpma: görünür alan + 240 px payın dışındaki gemiler gizlenir, yeniden çizilmez ve motor izi/duman parçacığı üretmez (Main → ShipView.Sync(alpha, cull), ShipFx.Cull).
- Stres testi: `-- --autopilot --stress=N` (N gemi, ikiye bölünmüş, birbirine saldıran). Konsola 2 sn'de bir `[stres] gemi, görünen, fps, sim_ms` yazar.
- Bulut ölçümü (xvfb + yazılım OpenGL/llvmpipe, ekran kartı yok; gerçek bilgisayarı temsil etmez): 5 gemi 55-60 fps, 100 gemi 40-48 fps, 500 gemi 27-37 fps. 500 gemide oyun kodunun kare başı payı: simülasyon ~2 ms, gemi görünümü eşitleme ~0,07 ms, efekt ~0,01 ms, ses ~0,08 ms. Kalan süre motorun kendi işi (yazılım çizici). Gerçek ekran kartında Windows'ta ölçülmeli; düşükse sıradaki adım mermi ve parçacıkları MultiMesh'e taşımak.

## 6. tur (v0.16): yeni silah efektleri ve büyük çatışma

- Yeni efektler (namlu ateşi, lazer halesi, füze izi + duman, şok halkası, kıvılcım çizgileri) ekran dışında hiç üretilmez ve çizilmez (CombatFx.Cull). Duman en çok 900 parçacık, VFX kalitesine bağlı.
- Can çubukları (BattleOverlay) yalnız savaşta ya da uzak yakınlıkta ve yalnız ekrandaki gemilerde.
- Bulut ölçümü (aynı yöntem, xvfb + yazılım çizici, --write-movie olmadan): 5 gemi 47-50 fps, 100 gemi 41-48 fps, 500 gemi 31-44 fps; ekranda 15 gemilik akın çatışması (`--stress=0 --warband-demo`) 38-46 fps. v0.15 ile aynı aralık.
- Not: `--write-movie` ile çekilen görüntülerde fps 10-13'e düşer (PNG yazımı); ölçüm için kullanılmamalı.
