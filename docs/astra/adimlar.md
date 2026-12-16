# Adım adım çalışma: her iş küçük, numaralı adımlar

Çağrı'nın kuralı (16.12): **"Adım adım, küçük küçük yazsın."**

Astra hiçbir işi tek hamlede yapmaz. Her iş önce **numaralı küçük adımlara** bölünür, sonra adımlar **tek tek** yapılır.
Her adımdan sonra kontrol çalışır; kontrol geçmeden sonraki adıma geçilmez. İşin çıktısı en sonda tek bir teslim paketidir
(`docs/astra/teslim-bicimi.md`).

---

## 1. Bir adım nedir

Bir adım = **tek dosya + tek değişiklik + tek kontrol**.

| Alan | Ne yazılır | Örnek |
|---|---|---|
| **Adım** | Numara ve tek cümle | `3. engine_small için _emit katmanını çiz` |
| **Dosya** | Dokunulan TEK dosyanın depo yolu | `game/assets/sprites_hd/parts/engine_small_emit@2x.png` |
| **Değişiklik** | Ne eklenir / değişir / silinir | "Meme içi turuncu ışık; gerisi saydam" |
| **Kontrol** | Çalıştırılacak komut ya da bakılacak şey | `python3 tools/astra/astra.py kontrol <paket>/dosyalar/game/assets` |
| **Beklenen** | Kontrolün geçti sayılması için görülecek sonuç | `1 dosya denetlendi, 0 hata.` |
| **Geçiş koşulu** | Sonraki adıma geçmek için ne sağlanmalı | "Beklenen görüldü" ya da "Çağrı onayladı (⏸)" |

İzin verilen istisnalar (bunlar tek adım sayılır):
- Bir görselin ana çizimi ve **aynı anda** çizilen katmanları değil, yalnız **biri**. Ana çizim, `_emit`, `_dmg`, `_n` ayrı adımlardır.
- `strings.csv`'ye yeni anahtar eklemek ve o anahtarı kullanan **tek satırlık** kod değişikliği iki ayrı adımdır; aynı adımda yapılmaz.
- Bir test dosyasına tek test eklemek tek adımdır; testin denediği kod değişikliği ayrı adımdır.

## 2. Kurallar

1. **Önce plan.** İşe başlamadan bütün adımları numaralı liste olarak yaz ve Çağrı'ya göster. Liste en çok 12 adım; daha uzunsa işi
   iki işe böl (iki ayrı paket).
2. **Tek seferde tek adım.** Bir adımı yap, kontrolünü çalıştır, sonucu **olduğu gibi** yaz (komut çıktısının son satırları).
3. **Kontrol geçmezse geçme.** Aynı adımı düzelt ve kontrolü tekrar koş. **İki denemede** geçmezse dur: ne denediğini, çıktıyı ve
   tahminini yaz, Çağrı'ya sor.
4. **⏸ işaretli adımda bekle.** Çağrı'nın gözüyle karar gerektiren adımlar (ilk çizimin stili, oyundaki görünüş) ⏸ ile işaretlenir.
   Çağrı "tamam" demeden sonraki adıma geçme.
5. **Plan değişirse yeniden yaz.** Ortada yeni bir adım gerekirse listeyi yeniden numarala ve göster; sessizce adım ekleme.
6. **Son adım hep aynı:** teslim paketi (tarif T9).
7. Adım yaparken başka bir şey fark edersen (hata, eksik) **düzeltme**: "Fark ettim" diye TESLIM.md'nin "Doğrulanmadı" bölümüne yaz.

## 3. Büyük işi bölme

Büyük iş = birden çok nesne ya da birden çok dosya. Bölme sırası:

1. **Nesneye böl:** her parça, gövde, istasyon, portre ayrı iş (ayrı paket) ya da en çok 3 nesne bir pakette.
2. **Katmana böl:** her nesne için ana çizim → `_dmg` → `_emit` → (isteğe bağlı) `_n` → ırk varyantı.
3. **Katmana göre kod:** veri (`game/data`) → çekirdek kural (`src/Uzay.Sim`) → test (`tests/`) → metin (`strings.csv`) → görüntü (`game/scripts`).
4. **Önce bir örnek:** aynı türden çok iş varsa önce **bir** tanesini bitir, ⏸ Çağrı onaylasın, sonra aynı tarifle diğerleri.

Örnek: "Bütün Kehribar motorlarını yeniden çiz" (motorların listesi `docs/astra/varlik-listesi.md` bölüm 1, kategori `engine`):
- İş 1 (paket 1): `engine_small` (tarif T1, 7 adım, ⏸ stil onayı).
- İş 2 (paket 2): sonraki 3 motor, aynı tarif.
- İş 3, 4, …: kalanlar üçerli.

---

## 4. Hazır tarifler

Her tarifte: **Kontrol** satırındaki komut depo kökünden çalışır. `<paket>` = teslim paketinin yolu (ör. `../teslim-20261216-engine-small`).

### T1. Bir parçayı yeniden çiz (Kehribar, varsayılan stil)

1. **Ölç.** Dosya: `game/data/parts/<id>.json` (yalnız oku). `width`, `height`, `sprite` alanını not et; boyut = `(width×64+32) × (height×64+32)`.
   Kontrol: `docs/astra/varlik-listesi.md` bölüm 1'deki satırla aynı mı? Geçiş: aynı.
2. **Ana çizim** ⏸. Dosya: `<paket>/dosyalar/game/assets/sprites_hd/parts/<id>@2x.png`. İstem: G0 + G1.
   Kontrol: `python3 tools/astra/astra.py kontrol <paket>/dosyalar/game/assets` → `0 hata`. Geçiş: 0 hata ve Çağrı stili onayladı.
3. **Hasar katmanı.** Dosya: `…/parts/<id>_dmg@2x.png`. İstem: G0 + G3. Kontrol: aynı komut → `0 hata`.
4. **Işık katmanı** (yalnız ışık veren parça). Dosya: `…/parts/<id>_emit@2x.png`. İstem: G0 + G4. Kontrol: aynı komut → `0 hata`.
5. **Eski normal.** Yeni `_n` çizmiyorsan: Dosya `<paket>/SILINECEK.txt`, satır `game/assets/sprites_hd/parts/<id>_n@2x.png`.
   Kontrol: `ls game/assets/sprites_hd/parts/<id>_n@2x.png` dosyayı gösteriyor mu (yoksa satırı yazma). Geçiş: satır doğru.
6. **Öz denetim.** K1 listesini cevapla. Geçiş: 10 madde EVET (10. madde "oyunda denenmedi" olabilir).
7. **Paket** (T9).

### T2. Aynı parçanın ırk varyantı (ör. Mavi)

1. **Irk dilini oku.** `docs/astra/irk-dilleri.md` içinde ırkın satırı. Kontrol: biçim kuralını bir cümleyle yaz. Geçiş: yazıldı.
2. **Ana çizim** ⏸. Dosya: `<paket>/dosyalar/game/assets/sprites_hd/variants/<stil>/parts/<id>@2x.png`. İstem: G0 + G2.
   Kontrol: `astra.py kontrol` → `0 hata`. Geçiş: 0 hata ve Çağrı onayı.
3. `_dmg`, 4. `_emit`, 5. eski `_n` → T1 adım 3-5 ile aynı, yol `variants/<stil>/parts/`.
6. Öz denetim (K1). 7. Paket (T9).

Stil adları: `mavi`, `korsan`, `orun`, `kul`, `orgu` (Kehribar = varsayılan klasör, `variants` altında değil).

### T3. Bugün kodla çizilen bir şeye dosya + yükleyici (ör. hikâye portresi)

Örnek nesne: `portrait_nehir_calm`. Bugün `game/scripts/MainStoryUi.cs` içindeki `StoryPortrait._Draw` kodla çiziyor.

1. **Sözleşmeyi oku.** `docs/astra/gorsel-sozlesmesi.md` bölüm 4, portre satırı: yol `game/assets/sprites_bl/portraits/`, 512×640.
   Geçiş: yol ve boyut not edildi.
2. **Tek portre** ⏸. Dosya: `<paket>/dosyalar/game/assets/sprites_bl/portraits/portrait_nehir_calm@2x.png`. İstem: G0 + G15.
   Kontrol: `astra.py kontrol` (yeni tür için "boyut kuralı bilinmiyor" UYARIsı normaldir; boyutu elle doğrula: 512×640). Geçiş: Çağrı onayı.
3. **Yükleyici.** Dosya: `game/scripts/MainStoryUi.cs` (paketteki tam kopyası). Değişiklik: `StoryPortrait._Draw` içinde, ilk satırdan
   (`var s = Size; …`) hemen sonra şunu ekle; aşağıdaki eski kod **yerinde kalır** (yedek):
   ```csharp
   if (ShipArt.World("portraits", $"portrait_{_who}_{_expr}") is { } art)
   {
       DrawTextureRect(art.Lit, new Rect2(Vector2.Zero, s), false);
       DrawRect(new Rect2(Vector2.Zero, s), Ink, false, 2);
       return;
   }
   ```
   Kontrol: `dotnet build game/Uzay.csproj` → `0 Error(s)`. Geçiş: hatasız.
4. **Dosyasız durum.** Kontrol: başka bir konuşanın (ör. `usta`) portresi eskisi gibi kodla çiziliyor mu (oyunda ya da görüntüde).
   Bakamıyorsan "oyunda denenmedi". Geçiş: bakıldı ya da not edildi.
5. **Dur ve sor** ⏸: Nehir'in gri tutamı (`StoryPortrait.NehirGrey`) ve fısıltının süzülen tozu bugün kodla canlandırılıyor; dosya
   gelince bunlar görünmez. Çağrı'ya sor: ayrı dosya mı (ör. gri tutamlı ifade), yoksa kodla üstüne çizim mi kalsın.
6. Paket (T9).

Diğer ifadeler (`smile`, `grief`, `cold`, `broken`) sonra **ayrı adımlar**, yükleyici bir kez yazılır.

### T4. Yeni metin anahtarı

1. **Anahtar adı seç.** Var olan önekle (`docs/mimari.md` bölüm 8). Kontrol: `grep -n "^<ANAHTAR>," game/locale/strings.csv` boş.
   Geçiş: boş (anahtar yeni).
2. **Satırı ekle.** Dosya: `game/locale/strings.csv` (tam dosya, satır SONA). Biçim: `ANAHTAR,English text,Türkçe metin`.
   Virgül içeren metin çift tırnakta. Kontrol: `python3 tools/astra/astra.py teslim <paket>` → strings.csv için HATA yok. Geçiş: 0 hata.
3. **Kodda kullan.** Dosya: kullanan tek `.cs`. Değişiklik: çevre kodun kullandığı çeviri çağrısı (çoğu dosyada `Tr("ANAHTAR")`, yoksa `TranslationServer.Translate("ANAHTAR")`).
   Kontrol: `dotnet build game/Uzay.csproj` → `0 Error(s)`.
4. Paket (T9). (Çağrı: Godot içe aktarma, yoksa oyunda anahtar adı görünür.)

### T5. Veri değeri değiştir (ör. parça fiyatı)

1. **Bul.** Kontrol: `grep -rn "\"<alan>\"" game/data/parts/<id>.json` değeri gösteriyor. Geçiş: eski değer not edildi.
2. **Dur ve sor** ⏸ (değer değişikliği mekaniği değiştirir: `docs/astra-kurallari.md` kural 1). Çağrı yeni değeri onaylar.
3. **Değiştir.** Dosya: `game/data/parts/<id>.json` (tam dosya, 2 boşluk girinti). Kontrol: `python3 -m json.tool game/data/parts/<id>.json > /dev/null`
   çıktısız. Geçiş: geçerli JSON.
4. **Test.** Kontrol: `dotnet test Uzay.sln` → son satır `Passed!` / başarısız 0. Bir test eski değeri bekliyorsa **testi değiştirme**, dur ve sor.
5. Paket (T9). TESLIM.md: eski değer → yeni değer.

### T6. Yeni oyun kuralı (çekirdek + test)

1. **Bul ve oku.** `grep -rn "<ilgili ad>" src/Uzay.Sim` → kuralın yaşadığı dosya. Geçiş: dosya ve işlev adı yazıldı.
2. **Önce test.** Dosya: `tests/Uzay.Sim.Tests/<Konu>Tests.cs` (var olan dosyaya tek `[Fact]`). Kontrol: `dotnet test Uzay.sln --filter "FullyQualifiedName~<TestAdı>"`
   → test **başarısız** (kural henüz yok). Geçiş: beklenen sebeple başarısız.
3. **Kural.** Dosya: `src/Uzay.Sim/...` tek dosya. `using Godot;` yok. Kontrol: aynı filtreyle test → geçti.
4. **Hepsi.** Kontrol: `dotnet test Uzay.sln` → başarısız 0. Geçiş: 0.
5. **Kayıt uyumu.** Yeni durum alanı eklendiyse `docs/mimari.md` bölüm 7. Kontrol: yeni alan kayda girdi mi / girmesi gerekiyor mu yaz. Gerekirse ⏸ sor.
6. Görüntü gerekiyorsa ayrı adımlar (T4 metin, sonra `game/scripts` tek dosya).
7. Paket (T9).

### T7. Hata düzeltme

1. **Yeniden üret.** Hatanın adımlarını yaz. Mümkünse önce başarısız bir test (T6 adım 2). Geçiş: hata görüldü ya da test kırmızı.
2. **Neden.** Sorumlu satırı bul, bir cümleyle neden yaz. Tahminse "doğrulanmadı" de.
3. **Düzelt.** Tek dosya. Kontrol: adım 1'deki test yeşil.
4. **Hepsi.** `dotnet test Uzay.sln` → başarısız 0.
5. Paket (T9).

### T8. Hikâye değişikliği (yalnız Çağrı isterse)

1. **Kaynağı bul.** `grep -rn "<adım id ya da metin>" tools/storygen` → hangi `.py`. JSON'a ve `strings.csv`'ye elle dokunma.
2. **Değiştir.** Dosya: o `.py` dosyası. Kontrol: `python3 tools/storygen/gen.py .` hata vermeden biter.
3. **Eki tazele.** Kontrol: `python3 tools/astra/hikaye.py` → `yazıldı: docs/hikaye-veri.md`.
4. **Test.** `dotnet test Uzay.sln` → başarısız 0 (her ana adımda savaşsız yol testi dahil).
5. Paket (T9): `gen.py`'nin değiştirdiği `main.json`, `side.json`, `techweb.json`, `strings.csv` ve `docs/hikaye-veri.md` pakete girer.

### T9. Teslim paketi (her işin son adımı)

1. **Kur.** Komut çalıştırabiliyorsan: `python3 tools/astra/astra.py paket <paket>` (depo dışında yeni klasör). Çalıştıramıyorsan
   `docs/astra/teslim-bicimi.md` bölüm 1'deki yapıyı elle kur.
2. **TESLIM.md doldur.** K3 şablonu; `{...}` kalmaz; `dosyalar/` içindeki her dosya listede.
3. **Denetle.** Kontrol: `python3 tools/astra/astra.py teslim <paket>` → `0 hata`. Geçiş: 0 hata.
4. **Ver.** Paketi Çağrı'ya ver (klasör ya da zip). Çağrı `docs/astra/teslim-bicimi.md` bölüm 4'ü uygular.

---

## 5. P5 istemi: "sıradaki adım"

Çağrı her adımdan sonra Astra'ya bunu yazar (ya da Astra kendine sorar):

```
Sıradaki adım: {numara}.
Yalnız bu adımı yap. Adım kartını doldur: Adım, Dosya, Değişiklik, Kontrol, Beklenen, Sonuç (komut çıktısının son 3 satırı), Geçiş.
Geçiş koşulu sağlanmadıysa sonraki adıma geçme; ne denediğini ve çıktıyı yaz.
⏸ işaretli adımsa sonucu göster ve onayımı bekle.
```
