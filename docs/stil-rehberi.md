# Stil rehberi v2: gemiler, parçalar, dünya çizimleri ve ikonlar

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


---

## v2 eklemeleri (2026-12-12, sanat turu)

Kaynaklar artık elle değil **`tools/artgen/gen.py`** ile üretilir (Python, bağımlılık yok); çıktılar düz SVG, Inkscape'te açılıp düzenlenebilir. Elle düzenlenen dosyayı üreticideki `KORU` listesine ekleyin, yoksa yeniden üretimde üzerine yazılır.

```
python3 tools/artgen/gen.py                      # SVG'leri yaz (varsayılan şekil dili: kehribar)
dotnet run --project tools/Uzay.ArtTool -- export # PNG @1x/@2x + normal + emit + dmg
dotnet run --project tools/Uzay.ArtTool -- render art/source/variants /tmp/variants
python3 tools/artgen/preview.py /tmp/variants /tmp/onizleme   # önizleme levhaları
```

### Boyama yöntemi
- **Sert duraklı geçiş (cel)**: her yüzey üstte açık şerit, ortada ana renk, altta gölge şeridi. Yumuşak geçiş yalnız ışık katmanında.
- İç mürekkep 2–3 px, perçinler koyu halka + açık nokta, panel çizgileri `#4a423a` %65.
- Cam/kubbe: üstte beyaz parlama yayı.

### İki cumhuriyetin imza şekil dili (karar 418)
| | Kehribar Cumhuriyeti | Mavi Birlik |
|---|---|---|
| Köşe | pah kırılmış, köşeli | yuvarlak, akıcı yay |
| Boya 1 / 2 / şerit | `#e0a23a` / `#5a3a2a` / `#efe6d2` | `#4a90d9` / `#e8e4da` / `#1f3f66` |
| İmza ayrıntı | çapraz uyarı şeritleri, köşeli kalkan burun | beyaz kıç kuşağı, yay sınırlı burun boyası |
| Parçalar | pahlı plaka, altıgen kalkan, köşeli kanopi | yuvarlak plaka, daire kalkan, damla kanopi |

Oyunda şimdilik **Kehribar** varsayılan (`art/source/hulls|parts`); Mavi Birlik çizimleri `art/source/variants/mavi/` altında, yalnız önizlemede. Gemi sahibine göre çizim seçimi ileride (`ShipArt` aynı kimlikle `variants/<stil>` klasörüne bakacak şekilde genişler).

### Yeni türler
| Tür | Klasör | Boyut (@2x) | Not |
|---|---|---|---|
| İstasyon | `stations/station_<arketip>` | 256 | trade, mining, forge, farm, frontier; oyunda yarıçap × 1,9, yavaş döner |
| Gezegen | `planets/planet_<tür>` | 192 (disk 176) | ışıklı yüz **+X**; oyun yıldıza döndürür |
| Kapı | `gates/gate_ring` | 320 (halka r=122) | sahip rengi parçalar kodda çizilir (karar 435) |
| İkon | `icons/<grup>_<ad>` | 96 | grup: goods, station, planet, ui; normal map üretilmez; oyunda @1x (48 px) |

Mal ikonları grup rengi rozet + özel şekil (karar 437); arayüz ikonları koyu yuvarlak kare zemin + renk kodu (karar 424).
