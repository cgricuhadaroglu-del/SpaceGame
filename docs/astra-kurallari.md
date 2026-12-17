# Astra kuralları (Uzay projesi)

A210 dağıtımı için [güncel sanat ve paketleme adımları](../tools/a210/README.md) geçerlidir. Eski görsel klasörlerine ve üreticilere değinen bölümler tarihsel bilgidir.

**Çember, halka ve yuvarlatılmış yüzeyler serbesttir.** Bunları farklı boylarda kareler ve kareyi köşegeninden ikiye bölen dik ikizkenar üçgenlerle kur. Geçit, kalkan, yörünge, gezegen ve reaktörlerde bu görünümü koru. Hazır resim, doğrudan çember veya elips çizimi ve serbest eğri kullanma.

16.12.2026, Çağrı'nın isteğiyle yazıldı: "Tüm projeyi Astra'nın yazabileceği şekilde kurallar koy. Görseller ve görsel olan her şeyi Astra tasarlayacak."

Bu belge **kesin kuraldır**. Her kural: ne, neden, örnek, YAP / YAPMA. Bir kural belgeyle çelişiyor gibi görünürse Çağrı'ya sor;
kendin karar verme. Kural yazmayan bir durumla karşılaşırsan dur ve sor.

Okuma sırası: `AGENTS.md` → bu belge → `docs/astra/teslim-bicimi.md` → `docs/astra/adimlar.md` → `docs/mimari.md` → (görsel iş) `docs/astra/gorsel-sozlesmesi.md` + `docs/astra/irk-dilleri.md`
→ (istem) `docs/astra/promptlar.md` → (oyun kuralı) `docs/GDD.md`.

---

## 0. Çağrı için: Astra'yı nasıl beslersin

1. **Depoyu ver.** Astra depoyu okuyabiliyorsa bağlantı: https://github.com/cgricuhadaroglu-del/spacegame (özel depo: Astra'nın
   GitHub erişimi gerekir). Okuyamıyorsa `Uzay-kaynak.zip` dosyasını ver (proje dosyalarında `indirmeler/` altında).
2. **İlk mesaj:** `docs/astra/promptlar.md` içindeki **P0** istemini yapıştır, `{görev}` yerine işi yaz.
3. **Bir seferde tek iş.** "Bütün gemileri çiz" değil, "Kehribar motor parçalarını çiz (G1), listesi varlik-listesi.md bölüm 1'de".
4. **Görsel işte** G0 başlığı + ilgili G istemi.
   **Her çıktı aynı yapıda gelir: teslim paketi** (`docs/astra/teslim-bicimi.md`). Paketi `python3 tools/astra/astra.py teslim <paket>` ile
   denetlemeden kabul etme; `0 hata` ise `--uygula` ile depoya yerleştir.
5. **Kod işinde** P1. Astra'dan `dotnet test Uzay.sln` çıktısının son satırını iste.
6. **Her iş küçük adımlarla** yürür (`docs/astra/adimlar.md`): Astra her adımdan sonra durur ve kontrol sonucunu yazar.
7. **Her iş sonunda** K3 teslim raporu (paketteki `TESLIM.md`) iste. Rapordaki "Çağrı neyi denesin" adımlarını oyunda dene; beğenmezsen K2 revizyon.
8. **Önerilen sıra:** (1) parçalar Kehribar (G1) → (2) parçalar diğer 5 ırk (G2) → (3) kaplama dokuları (G6) → (4) hazır gövdeler (G5)
   → (5) istasyonlar (G7) → (6) ikonlar ve logo (G12, G13) → (7) portreler + yükleyici (G15, P3) → (8) gezegen/ay/asteroit/enkaz/kapı
   → (9) efekt, arka plan, arayüz (yükleyici gerektirenler).

### Bilinmeyenler (dürüst not)

- **Astra'yı tanımıyorum.** Bu belgeler Astra'nın (a) dosya okuyabildiğini, (b) komut çalıştırabildiğini (`dotnet`, `python3`, `godot`,
  `git`), (c) saydam PNG üretebildiğini varsayar. Bunlardan biri yoksa: (a) yoksa zip ver ve ilgili dosyaları sohbete yapıştır;
  (b) yoksa komutları sen çalıştır ve çıktıyı Astra'ya ver; (c) yoksa Astra'nın çıktısını saydamlaştırma ve boyutlandırma için ayrı
  bir araç gerekir (bu belgede yok).
- Görsel modelleri çoğu zaman **tam piksel boyutunu ve saydam arka planı** tutturamaz. Denetim aracı bunu yakalar; düzeltme Astra'nın işi.
- Normal haritası (`_n`) üretimini görsel modeller iyi yapamayabilir. `_n` isteğe bağlıdır; ama yeni çizimle eski `_n` birlikte kalmaz.
- **Yasal:** Steam ve itch.io yapay zekâ ile üretilmiş içeriğin açıklanmasını ister (`docs/itch-demo.md` AI bölümü, `docs/steam/magaza.md`).
  Görseller Astra'dan gelince bu metinler "görsellerin tamamı yapay zekâ ile üretildi, insan seçti ve düzenledi" yönünde güncellenmeli.
  Depo görsel lisansı CC BY 4.0 (`LICENSE-ASSETS`); yapay zekâ çıktısının telif durumu ülkeden ülkeye belirsizdir. Bu bir hukuk görüşü değildir.
- Eski karar 301 "son çizim elle" diyordu; 16.12 isteğiyle görsellerin tamamı Astra'ya geçti. GDD'de bu değişiklik yazılı (`docs/GDD.md` bölüm 19).

---

## 1. Altın kurallar (her işte)

| # | Kural | YAP | YAPMA |
|---|---|---|---|
| 1 | **Oyun mekanikleri aynı kalır.** Görsel işi kuralı değiştirmez | Yalnız görsel dosya ve yükleyici değiştir | Görsel iş yaparken hasar, hız, fiyat, kare sayısı değiştirme |
| 2 | **Görseli Astra çizer, kod yalnız yükler** | Dosya çiz, sözleşmedeki yola koy | Yeni kodla gemi/parça/istasyon/gezegen/oda/portre/arka plan çizme (çizgi, çokgen, daire, gürültü, betik) |
| 3 | **A210 nesnelerini Grid dosyalarından yükle** | Eksik kareyi doğrulamada bildir | Eski sanata veya geometrik nesne çizimine dönme |
| 4 | **Dondurulmuş araçları çalıştırma** | `tools/astra/astra.py`, `tools/paket-sikistir.py` kullan | `tools/artgen/*.py`, `tools/blender/*`, `tools/Uzay.ShipGen`, `tools/audiogen`, `Uzay.ArtTool export/hd` çalıştırma: depodaki dosyaların üstüne yazar |
| 5 | **Tahmin etme, doğrula** | `grep -rn` ile sınıf/dosya var mı bak; bilmediğini "doğrulanmadı" diye yaz | Var olmayan yol, sınıf, bayrak, sayı uydurma |
| 6 | **Dar kapsam** | İstenen dosyaya dokun | "Bu arada şunu da düzelttim" deme; ilgisiz düzenleme yapma |
| 7 | **Her iş test edilir** | `dotnet test Uzay.sln`, görselde `astra.py kontrol` | Test koşmadan "bitti" deme |
| 8 | **Metin anahtarla** | `strings.csv` (en + tr) | Kodda Türkçe/İngilizce düz metin |
| 9 | **Kayıt uyumunu koru** | `docs/mimari.md` bölüm 7 | Kayıt alanı silme/yeniden adlandırma; sormadan `generatorVersion` artırma |
| 10 | **Çıktı = teslim paketi** | Her işi `docs/astra/teslim-bicimi.md` yapısında ver (depo yolları, tam dosyalar, TESLIM.md). Çağrı uygular ve GitHub'a gönderir (bölüm 4) | Parça kod, fark (diff), "şuraya ekle" talimatı; zorla gönderme (`--force`), Git LFS |
| 11 | **Dürüst rapor** | K3 teslim raporu; denenmediyse "denenmedi" | Görmediğin şeyi "çalışıyor" diye yazma |

---

## 2. Kod yazma kuralları

### 2.1 Katman ayrımı

- **Kural:** oyun kuralı (hesap, karar, durum) `src/Uzay.Sim` içine. `game/scripts` yalnız okur, çizer, girdi iletir.
- **Neden:** çekirdek Godot'suz testlenir (`dotnet test`), kayıt ve belirlenimcilik buna dayanır.
- **Örnek doğru:** kalkan dolum hızı `src/Uzay.Sim/Combat/` içinde hesaplanır, `ShipView` yalnız çubuğu çizer.
- **Örnek yanlış:** `Main.cs` içinde `ship.Shield += 5 * delta`.
- **Denetim:** `src/Uzay.Sim` içinde `using Godot;` OLMAMALI:
  ```
  grep -rn "using Godot" src/Uzay.Sim     # çıktı boş olmalı
  ```

### 2.2 Derleme kuralları

- `src/Uzay.Sim/Uzay.Sim.csproj`: `TreatWarningsAsErrors` açık, `Nullable` açık. Tek uyarı = derleme hatası. Uyarıyı `#pragma` ile susturma; düzelt.
- Hedef `net8.0`. Godot projesi `Godot.NET.Sdk/4.7.2`. Paket ekleme (NuGet) Çağrı'ya sorulmadan yapılmaz.
- Ad alanları: çekirdek `Uzay.Sim.*`, Godot katmanı `Uzay.Game`. Kod içi adlar İngilizce, yorumlar Türkçe olabilir.

### 2.3 Belirlenimcilik ve saat

- Kural kodu yalnız `SimClock` adımıyla ilerler (`StepSeconds = 1/60`). Kare süresi (`delta`) kural koduna girmez.
- Rastgelelik tohumlu `System.Random`. `DateTime.Now`, `Guid.NewGuid`, Godot `GD.Randf` kural kodunda YASAK.
- Görüntü, konumları `SimClock.Alpha` (`src/Uzay.Sim/SimClock.cs`) ile ara değerler (titreme olmasın).

### 2.4 Veri

- Ayarlanabilir sayı → `game/data/*.json`. Yeni alan ekleyince C# kaydına varsayılan değer ver (eski dosyalar bozulmasın).
- Yeni parça = yeni `game/data/parts/<id>.json` + `strings.csv` satırı + (görsel) Astra çizimi. Kod değişmez.
- `game/data/variants.json` `//` yorum satırıyla başlar: düz JSON aracıyla yeniden yazma.
- Testler gerçek veriyi okur (`tests/Uzay.Sim.Tests/TestData.cs`). Veri değişince `dotnet test`.

### 2.5 Metin

- Her oyuncu metni `game/locale/strings.csv`: `ANAHTAR,English,Türkçe`. Virgül içeren metni çift tırnağa al.
- Kodda `Tr("ANAHTAR")`. Ekledikten sonra Godot içe aktarması (`godot --headless --path game --import`) yoksa metin anahtar olarak görünür.
- Ton: sade, kuru, ciddi; mizah az ve ince (GDD kararı 371, 176).

### 2.6 Testler

- Test projesi `tests/Uzay.Sim.Tests`. Bir kural değiştiysen ilgili testi bul (`grep -rln "<sınıf adı>" tests`) ve güncelle.
- Önce yalnız ilgili testleri koş: `dotnet test Uzay.sln --filter "FullyQualifiedName~<TestSınıfı>"`; sonda bir kez hepsini.
- Kırılan testi silme, atlama (`Skip`) ya da beklentiyi rastgele değiştirme. Neden kırıldığını yaz; kural değişikliği istenmişse
  beklentiyi yeni kurala göre güncelle ve raporda söyle.
- Teknoloji eklersen `Round15Tests` teknoloji sayısını güncelle (`Assert.Equal(80, Research.Techs.Length)`).

### 2.7 Kayıt uyumu (özet; ayrıntı `docs/mimari.md` bölüm 7)

- Kayıt = tohum + değişen durum. Galaksi üretimini değiştiren kod eski kayıtları bozar.
- Küçük dünya düzeltmesi: `GalaxyGenerator.CurrentRev` +1, yeni davranış `rev >= <yeni>` koşulunda.
- `SaveGame` kaydına alan ekle (varsayılanlı); alan silme ya da yeniden adlandırma YOK.
- Görsel dosya değişikliği kaydı etkilemez.

### 2.8 Görüntü kodu (game/scripts)

- Yeni nesne görüntüsü kodla çizilmez (altın kural 2). İzin verilen görüntü kodu:
  - Dosya yükleme ve yerleştirme (konum, döndürme, ölçek, renk çarpanı, saydamlık).
  - Arayüz yerleşimi (Control düğümleri, metin, çubuk, liste).
  - Durum gösterimi için basit işaret: seçim halkası, can çubuğu, rota çizgisi, menzil dairesi (bunlar oyun bilgisidir, sanat değil).
  - Var olan gölgelendiriciler ve efekt sistemleri (ışık, kontur, duman, parçacık hareketi). Yeni gölgelendirici yalnız Astra'nın
    dosyasını işlemek (ışık, renk, bozulma) için; nesneyi gölgelendiriciyle sıfırdan "çizmek" YOK.
- Yükleyici deseni ve yeni dosya yolları: `docs/astra/gorsel-sozlesmesi.md` bölüm 4-5.
- Arayüz rengi: `UiTheme` kullan. Yeni kehribar (turuncu-sarı) arayüz sabiti yazma (kullanıcı kararı 15.12).
- Bulutta görüntü alırken `--no-hdr` ekle (koyu arayüz yoksa grileşiyor).

### 2.9 Büyük dosyalar

- `Main` (24 dosya), `ShipView` (12 dosya), `WorldDecor` (9 dosya) `partial` sınıflardır. Yeni işi yeni bir `partial` dosyaya koyabilirsin
  (`ShipView.<Konu>.cs`); var olan dosyayı 2000 satırın üstüne büyütme.
- `src/Uzay.Sim/World/Round*.cs` birden çok sınıf taşır. Sınıfı adıyla ara: `grep -rn "class <Ad>" src`.

---

## 3. Görsel kuralları (özet)

Tam kural: `docs/astra/gorsel-sozlesmesi.md`. Özet:

1. Ad: küçük harf, rakam, `_`. Sonek `_n` / `_emit` / `_dmg`. Gemi/dünya dosyaları `@2x.png`, ikon `@1x.png`.
2. Yer: parça `game/assets/sprites_hd/parts/` (ırk: `sprites_hd/variants/<ırk>/parts/`), gövde `game/assets/sprites_bl/hulls/`,
   istasyon/gezegen/ay/asteroit/enkaz/kapı/doku `game/assets/sprites_bl/<tür>/`, ikon `game/assets/sprites/icons/`, logo `game/assets/sprites/ui/`.
3. Boyut: parça `(w×64+32) × (h×64+32)`; gövde kutusu ≤170 kare ise 64 px/kare + 32, fazlaysa 32 px/kare + 16; var olan dosyayı
   değiştirirken boyut aynı.
4. Yukarıdan bakış, burun sağa, saydam arka plan, güçlü gölge yok, dış kalın kontur yok, yazı yok.
5. Irk dili ve renkler `docs/astra/irk-dilleri.md`.
6. Teslim: paket (`docs/astra/teslim-bicimi.md`) → `astra.py kontrol <paket>/dosyalar/game/assets` → `astra.py teslim <paket>` → (Çağrı) `--uygula` → Godot içe aktarma → `tools/paket-sikistir.py` → içe aktarma → oyunda bak → commit.
7. Varlık listesi: `python3 tools/astra/astra.py liste` (`docs/astra/varlik-listesi.md`).

### Örnek: bir parçayı yeniden çizmek (adım adım)

Görev: `engine_small` motorunu Kehribar ve Mavi için yeniden çiz.

1. Veri: `game/data/parts/engine_small.json` → `width 1`, `height 1`, `sprite` alanı yok → çizim kimliği `engine_small`.
2. Boyut: 1×64+32 = **96×96**.
3. Çiz (G0 + G1 Kehribar, G0 + G2 Mavi). Işık veren meme içi için `_emit` (G4), hasarlı hal `_dmg` (G3).
4. Teslim paketi (`docs/astra/teslim-bicimi.md`), adı `teslim-20261216-engine-small`:
   ```
   TESLIM.md
   dosyalar/game/assets/sprites_hd/parts/engine_small@2x.png
   dosyalar/game/assets/sprites_hd/parts/engine_small_emit@2x.png
   dosyalar/game/assets/sprites_hd/parts/engine_small_dmg@2x.png
   dosyalar/game/assets/sprites_hd/variants/mavi/parts/engine_small@2x.png
   dosyalar/game/assets/sprites_hd/variants/mavi/parts/engine_small_emit@2x.png
   dosyalar/game/assets/sprites_hd/variants/mavi/parts/engine_small_dmg@2x.png
   ```
5. `python3 tools/astra/astra.py kontrol teslim-20261216-engine-small/dosyalar/game/assets` → UYARI: eski `engine_small_n@2x.png` var.
   Normal üretmediysen paketteki `SILINECEK.txt` dosyasına iki satır yaz:
   ```
   game/assets/sprites_hd/parts/engine_small_n@2x.png
   game/assets/sprites_hd/variants/mavi/parts/engine_small_n@2x.png
   ```
6. `python3 tools/astra/astra.py teslim teslim-20261216-engine-small` → `0 hata`. Paketi Çağrı'ya ver.
7. (Çağrı) `--uygula`, `godot --headless --path game --import`, atölyede bak: `godot --path game res://scenes/Editor.tscn -- --editor-demo`.
8. (Çağrı) Commit + gönder (bölüm 4).

---

## 4. Teslim, Git ve GitHub

- **Astra'nın çıktısı her zaman teslim paketidir** (`docs/astra/teslim-bicimi.md`): depoyla aynı klasör yapısı, tam dosyalar, `TESLIM.md`.
  Astra depoyu çalıştırabiliyorsa paketi `python3 tools/astra/astra.py paket <çıkış>` ile kurar.
- Çağrı paketi `python3 tools/astra/astra.py teslim <paket>` ile denetler, `--uygula` ile yerleştirir, dener, sonra gönderir.
- Uzak depo: https://github.com/cgricuhadaroglu-del/spacegame (özel), dal **`main`**. Kullanıcı kuralı (14.12): her anlamlı aşama sonunda
  sormadan gönder.
- Gönderme (depo kökünde, Çağrı ya da yazma izni olan geliştirici):
  ```
  git add -A
  git commit -m "Astra: kısa Türkçe başlık"
  sh tools/github-gonder.sh
  ```
  Betik yerel `main` dalını GitHub `main` dalına gönderir; uzak dal ilerideyse durur (önce `git fetch` + `git merge`, `docs/github.md`).
- YASAK: `git push --force`, geçmişi yeniden yazma, Git LFS (`.gitattributes` içine `filter=lfs` ekleme), `bin/`, `obj/`, `.godot/`,
  `build/`, `.exe`, `.pck`, `.zip` dosyalarını commit'leme.
- Commit mesajı Türkçe, ilk satır ne değişti; gerekirse alt satırda neden.

---

## 5. Her iş için kontrol listesi (Astra işi bitirmeden önce)

1. İstenen iş yapıldı, fazlası yapılmadı.
2. `dotnet build src/Uzay.Sim/Uzay.Sim.csproj` ve `dotnet build game/Uzay.csproj` hatasız (kod işi).
3. `dotnet test Uzay.sln` geçti (kod/veri işi) — çıktının son satırı raporda.
4. `python3 tools/astra/astra.py teslim <paket>` 0 hata (her iş; görselleri de denetler) — çıktı raporda.
5. Yeni metin `strings.csv` içinde en + tr.
6. Kayıt uyumu bozulmadı (ya da Çağrı'ya söylendi).
7. Oyunda görüldü ya da "oyunda denenmedi" yazıldı.
8. Belgeler güncellendi: yeni dosya yolu/kural varsa `docs/mimari.md` ya da `docs/astra/gorsel-sozlesmesi.md`; sürüm notu `game/data/changelog.json` (sürüm çıkarılıyorsa).
9. Teslim paketi kuruldu (`python3 tools/astra/astra.py paket <çıkış>`), `TESLIM.md` dolduruldu. Commit ve gönderme Çağrı'da (Astra depoya yazma izni almışsa bile önce paket).
10. K3 teslim raporu (`docs/astra/promptlar.md`).

---

## 6. Sık hatalar (yapma)

| Hata | Sonuç | Doğrusu |
|---|---|---|
| Parçayı `game/assets/sprites/parts/` altına koymak | Oyun `sprites_hd` içindeki eskisini gösterir | `sprites_hd/parts/` |
| İkonu yalnız `@2x` teslim etmek | Oyun ikonu bulamaz | `@1x` zorunlu |
| Ana çizimi değiştirip eski `_n` bırakmak | Işık yanlış, eski biçim parlar | Yenisini ver ya da `git rm` |
| Gemi burnunu yukarı çizmek | Oyunda yana dönük görünür | Burun sağa |
| Gezegeni disk olarak çizmek | Küre üstünde bozuk desen | Eşdikdörtgen harita |
| Asteroidi renkli çizmek | Maden rengiyle çarpılıp çamurlaşır | Nötr gri |
| `tools/artgen/gen.py` çalıştırmak | Yüzlerce SVG/PNG değişir | Çalıştırma; `git checkout -- art game/assets` ile geri al |
| `tools/Uzay.ShipGen` çalıştırmak | 36 hazır gemi JSON'u yeniden yazılır | Çalıştırma; gemi değişikliği elle JSON ya da atölye |
| `strings.csv` satırını içe aktarmadan denemek | Oyunda anahtar adı görünür | `godot --headless --path game --import` |
| `src/Uzay.Sim` içine `using Godot;` | Testler derlenmez | Godot kodu `game/scripts` içine |
