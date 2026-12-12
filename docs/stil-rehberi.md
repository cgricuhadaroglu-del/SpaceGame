# Stil rehberi v1 (taslak): gemiler ve parçalar

Dikey dilim için ilk sürüm (plan: "stil rehberinin ilk sürümü dilimin ilk işidir"). Kararlar: 211, 214, 215, 246/415, 413/414, 416, 417, 418, 429, 442, 453. Örnek çizimler `art/source/` altında; bunlar **yer tutucu kalitede** Claude çizimleridir, son çizim elle yapılır (karar 301).

## 1. Ölçü ve yön

- Kaynak SVG **@2x** çizilir: **1 hücre = 32 px**. Gövde: layout genişliği × 32, yüksekliği × 32. Parça: `width` × 32, `height` × 32 (döndürülmemiş hali).
- SVG belge birimi **px** olmalı (Inkscape: Belge Özellikleri → px).
- **Burun sağda** (+X ileri), motorlar solda. Yukarıdan bakış.
- Kenarlara boşluk bırakma: araç her çıktının çevresine 8 px saydam pay ekler (kontur ve parıltı için).

## 2. Çizgi ve kontur

- Dış siluet konturu **çizilmez ya da ince bırakılır**: oyun, kalın konturu shader ile ekler (karar 417), yakınlaştırmaya göre kalınlığı sabit tutar.
- İç çizgiler (panel, parça sınırı) koyu mürekkep `#1e1a17`, 1,5–2,5 px.
- Ayrıntı orta düzey (karar 215): parça başına 1 tanınır şekil + 2–4 küçük ayrıntı. 16 px/hücre (@1x) uzak görünümde okunmalı.

## 3. Renk (karar 416, 214)

Sıcak, boyalı çizgi roman paleti. v1 değerleri:

| Rol | Renk |
|---|---|
| Gövde ana / koyu / açık | `#8a7f72` / `#6a6158` / `#a79c8e` |
| Panel çizgisi | `#4a423a` |
| Mürekkep | `#1e1a17` |
| Boya 1 (ana) | `#d9823b` |
| Boya 2 (ikincil) | `#2f6f8f` |
| Boya 3 (vurgu) | `#f2d16b` |
| Metal / koyu metal | `#6e6a66` / `#4b4845` |
| Reaktör / ışık | `#7f9a3a` / `#d8ff7a` |
| Silah | `#b5473a` |
| Kalkan / ışık | `#3f93a8` / `#9ff0ff` |
| Zırh / koyu | `#a39a8c` / `#7d7569` |
| Kargo / koyu | `#8c6a45` / `#6b4f33` |
| Madencilik / ışık | `#7b52b0` / `#e3b8ff` |
| Pencere ışığı | `#9fd8ff` |

- Boya **3 alan** (karar 214): boya 1 şerit, boya 2 burun/köprü, boya 3 küçük vurgu. Cumhuriyet ve korsan paletleri bu 3 alanı değiştirir (karar 418); bu yüzden boya alanlarını ayrı renklerle tut, gövde rengine karıştırma.
- Renk körü desteği (karar 305): parça türleri yalnız renkle değil şekille de ayrılmalı (reaktör daire, motor meme, silah namlu, kalkan kubbe).

## 4. Işık ve gölge

- **Güçlü gölge çizme.** Işık oyunda yıldızdan gelir (karar 413) ve normal map otomatik üretilir (karar 414). Çizimde yalnız çok hafif hacim: alt kenar biraz koyu, üst kenar biraz açık.
- Normal map, siluet kenarlarından içe yumuşak eğim + parlaklık farklarından ayrıntı çıkarır. Panel çizgileri bu yüzden normal map'te de görünür.

## 5. Katmanlar (SVG içinde üst düzey gruplar)

| Katman adı (`id` ya da Inkscape katman adı) | Ne olur |
|---|---|
| `emit` | Işık yayan yerler (pencere, reaktör çekirdeği, meme içi). Ayrı dosyaya çıkar, oyunda ışıktan etkilenmez, toplamalı parlar (karar 453). |
| `dmg` | Hasar izleri (is, çatlak). Ana görüntüye girmez; `_dmg` dosyası ana görüntü + bu katmandır (karar 429). |
| diğerleri | Ana görüntü. |

## 6. Dosya adı ve dışa aktarma

- Kaynak: `art/source/parts/<kimlik>.svg`, `art/source/hulls/<kimlik>.svg`. Kimlik, `game/data/...json` içindeki `id` ile aynı (docs/naming.md).
- Dışa aktarma: `tools/sanat-export.bat` (ya da `dotnet run --project tools/Uzay.ArtTool -- export`). Çıktı `game/assets/sprites/` altına: `@1x`, `@2x`, `_n` (normal), `_emit`, `_dmg`.
- Kontrol: `dotnet run --project tools/Uzay.ArtTool -- check` boyut uyuşmazlığını ve eksik çizimi listeler.
- Godot açıkken dışa aktarırsan Godot dosyaları kendisi yeniden içe aktarır; oyunda **R** çizimleri yeniden yükler.

## 7. Kabul listesi (karar 442)

Bir çizim oyuna "gerçek" olarak girmeden önce:

1. Boyut kurala uyuyor (`check` temiz).
2. Burun sağda, motor memesi solda.
3. Uzak yakınlaştırmada (Taktik) parça türü şeklinden tanınıyor.
4. Boya alanları 3 renge ayrılmış, gövde rengine karışmıyor.
5. Güçlü gölge yok; oyunda yıldız ışığı döndüğünde doğru görünüyor.
6. `emit` katmanında yalnız gerçekten ışık yayan yerler var.
7. `dmg` katmanı var ve hasarlı hal ilk bakışta okunuyor.
8. Komşu parçalarla yan yana konduğunda çizgi kalınlığı ve ayrıntı yoğunluğu uyumlu.

## Açık noktalar

- Korsan paleti (dilimde aynı gövdeler farklı paletle) henüz yok: palet değiştirme shader ile mi, ayrı export ile mi yapılacak, adım 5'te karar.
- Font seçimi (karar 425) henüz yapılmadı.
- Serbest yerleşime geçilirse (karar 20) parça ölçüleri yine 32 px/hücre ızgarasına göre çizilir.
