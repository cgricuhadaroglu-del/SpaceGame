# Astra için hazır istemler (prompt)

16.12.2026. Her istem kopyalanıp Astra'ya verilir. `{süslü parantez}` içindeki yerleri doldur, gerisine dokunma.
Kod istemleri Türkçe. Görsel istemleri **İngilizce** (görsel modelleri çoğunlukla İngilizce istemde daha tutarlı; Astra Türkçe daha iyiyse
aynı maddeleri Türkçe ver). Kurallar: `docs/astra-kurallari.md`, dosya sözleşmesi: `docs/astra/gorsel-sozlesmesi.md`.

İçindekiler: P0 oturum açılışı · P1 kod görevi · P2 hata düzeltme · P3 yükleyici yazma · P4 veri/denge değişikliği ·
G0 ortak görsel başlığı · G1-G19 görsel türleri · K1 öz denetim · K2 revizyon · K3 teslim raporu

---

## P0. Oturum açılışı (her yeni Astra oturumunun ilk mesajı)

```
Sen "Uzay" adlı Godot 4.7.2 + C# uzay oyununun geliştiricisi ve sanatçısısın. Depo: https://github.com/cgricuhadaroglu-del/spacegame
(özel), dal main. Sahibi Çağrı; Türkçe yazar, karar verir ve test eder. Sen kodu yazar ve görselleri çizersin.

İşe başlamadan ŞU SIRAYLA oku ve okuduğunu bana 5 maddede özetle:
1. AGENTS.md
2. docs/astra-kurallari.md
3. docs/astra/teslim-bicimi.md   (çıktının yapısı: teslim paketi)
4. docs/astra/adimlar.md         (işi küçük adımlara bölme)
5. docs/mimari.md
6. Görsel iş varsa: docs/astra/gorsel-sozlesmesi.md ve docs/astra/irk-dilleri.md
7. Oyun kuralı işi varsa: docs/GDD.md içinde ilgili bölüm; hikâye işi varsa docs/hikaye.md

Sonra yalnız şunu yap: {görev}.
Önce işi docs/astra/adimlar.md biçiminde numaralı küçük adımlara böl ve adım listesini bana yaz. Sonra her seferinde TEK adım yap:
adımın kontrolünü çalıştır, sonucunu yaz ve geçiş koşulu sağlanmadıysa dur.
Çıktını docs/astra/teslim-bicimi.md yapısında teslim paketi olarak ver (depoyla aynı yollar, tam dosyalar, TESLIM.md = K3 raporu).
Emin olmadığın her şeyi "doğrulanmadı" diye işaretle. Dosya yolu, sınıf ya da komut uydurma: önce grep ile var olduğunu gör.
```

---

## P1. Kod görevi

```
GÖREV: {ne istendiği, tek cümle}
NEDEN: {oyuncu ne görecek / ne değişecek}
KAPSAM: yalnız {dosya/klasör}. Bunun dışındaki dosyaya dokunma; dokunman gerekirse önce bana sor.

Kurallar (docs/astra-kurallari.md bölüm 2):
- Oyun kuralı src/Uzay.Sim içine yazılır ve Godot'a referans vermez. game/scripts yalnız okur, çizer, girdi iletir.
- Oyuncunun gördüğü her metin game/locale/strings.csv'ye anahtar olarak (en + tr) eklenir; kodda düz metin yok.
- Değer (hasar, fiyat, süre) mümkünse game/data/*.json'a; kod içine sabit sayı gömme.
- Kural değiştiyse tests/Uzay.Sim.Tests içine test ekle ya da güncelle.
- Kayıt uyumu: docs/mimari.md bölüm 7. Galaksi üretimine dokunuyorsan GalaxyGenerator.CurrentRev kuralını uygula ve bana söyle.
- Nesne görüntüsünü kodla ÇİZME (çizgi/çokgen/daire ile gemi, parça, istasyon vb. yok). Görsel gerekiyorsa dosya sözleşmesine göre
  dosya iste ya da çiz, yükleyiciyi "dosya varsa dosya, yoksa eski kod" deseniyle yaz.

Adımlar:
1. İlgili dosyaları bul (grep -rn "<ad>" src game/scripts) ve oku. Okumadığın koda dokunma.
2. Planı 3-6 maddede yaz.
3. Değişikliği yap.
4. Çalıştır: dotnet build src/Uzay.Sim/Uzay.Sim.csproj && dotnet build game/Uzay.csproj
5. Çalıştır: dotnet test Uzay.sln   (başarısız test varsa yalnız onları --filter ile yeniden koş)
6. Görsel/arayüz değiştiyse oyunu aç ya da görüntü al; alamıyorsan "oyunda denenmedi" yaz.
7. K3 teslim raporu.
```

---

## P2. Hata düzeltme

```
HATA: {ne oluyor}
BEKLENEN: {ne olmalıydı}
NASIL OLUYOR: {adımlar; varsa kayıt dosyası, ekran görüntüsü, log}
SÜRÜM: {Main.Version değeri ya da commit}

Adımlar:
1. Hatayı önce bir testte ya da --autopilot koşusunda yeniden üret. Üretemiyorsan dur ve bana ne denediğini yaz.
2. Nedeni bul; nedeni tek cümleyle yaz (dosya:satır).
3. En küçük düzeltmeyi yap. İlgisiz kodu "temizleme".
4. Hatayı yakalayan testi ekle (src/Uzay.Sim içindeyse).
5. dotnet test Uzay.sln
6. K3 teslim raporu.
```

---

## P3. Yükleyici yazma (bugün kodla çizilen görseli dosyadan okutmak)

```
GÖREV: docs/astra/gorsel-sozlesmesi.md bölüm 4.{x} satırındaki "{görsel adı}" için yükleyici yaz.
Dosyalar: {teslim edilen dosya adları}. Bugün çizen kod: {dosya ve işlev, sözleşmedeki satırdan}.

Kurallar:
- Desen bölüm 5'teki örnek gibi: "dosya varsa dosyayı çiz ve dön; yoksa eski kod aynen çalışsın". Eski kodu silme, değiştirme.
- Dosyayı ShipArt.World("<tür>", "<ad>") ile oku (game/scripts/ShipArt.cs). Yeni yükleme sınıfı yazma.
- Döndürme, ölçek ve konum eski çizimle aynı yere gelsin: eski kodun kullandığı dikdörtgeni/merkezi kullan.
- Önbellek ShipArt içinde zaten var; her karede dosya arama yazma.
- dotnet build game/Uzay.csproj hatasız.
- Oyunda göster: {bayrak, ör. --interior-demo --no-hdr} ile görüntü al ya da Çağrı'dan bakmasını iste.
- K3 teslim raporu: hangi dosyada hangi satırlar değişti, dosya yokken eski görüntünün aynen kaldığını nasıl doğruladın.
```

---

## P4. Veri / denge değişikliği

```
DEĞİŞİKLİK: {ör. "cannon hasarını %10 artır"}
DOSYA: game/data/{...}.json

Adımlar:
1. Dosyayı aç, değişecek alanın bugünkü değerini yaz.
2. Değiştir. JSON biçimini bozma (virgül, tırnak). variants.json // yorumla başlar, onu düz JSON gibi yeniden yazma.
3. dotnet test Uzay.sln  (testler gerçek veriyi okur; kırılan test kuralın parçasıysa testi değil veriyi düşün ve bana sor)
4. İsteğe bağlı ölçüm: dotnet run --project tools/Uzay.Balance -- --race-table --duels   (sonuç gürültülü, ±3)
5. K3 teslim raporu: eski değer → yeni değer.
```

---

## G0. Ortak görsel başlığı (her görsel isteminin BAŞINA eklenir)

```
STYLE (Uzay game art, must follow exactly):
- Top-down orthographic view (straight from above). No perspective, no 3/4 angle, no horizon.
- Warm painted comic-book style: flat color areas with hard-edged (cel) shading bands, slight hand-painted texture, readable at small size.
- Medium detail: one clear recognizable shape + 2-4 small details. No noise, no photo texture.
- NO strong directional shadows, NO baked specular highlights: the game lights the sprite itself. Only gentle volume (top edge slightly
  lighter, bottom edge slightly darker).
- NO thick black outline around the silhouette (the game adds it). Thin dark inner lines (#1e1a17) are fine.
- Fully transparent background (alpha 0). No ground, no frame, no glow outside the object unless asked.
- No text, letters, numbers, logos, signatures or watermarks anywhere.
- Ships and ship parts: the FRONT (nose) points to the RIGHT. Engines/exhausts on the LEFT.
OUTPUT: PNG, RGBA, exactly {W}x{H} pixels.
```

Model tam piksel boyutu ya da saydam arka plan veremiyorsa: daha büyük üret, sonra Astra kendi görüntü düzenleme yeteneğiyle
saydamlaştırıp tam boya getirir. Son dosya `python3 tools/astra/astra.py kontrol` denetimini geçmeden teslim edilmez.

---

## G1. Gemi parçası (ana çizim, Kehribar)

```
{G0 başlığı, W×H = (width×64+32)×(height×64+32)}

SUBJECT: a spaceship module "{parça adı, ör. small chemical engine}" for the Amber Republic (kehribar) style.
Function: {category: engine / weapon / reactor / shield / armor / cargo / bridge / scanner / hangar / turret / mining laser / utility}.
Footprint: {width} x {height} grid cells; each cell is 64 px; keep a 16 px transparent margin on every side. The module fills the
cells completely (edge to edge inside the margin) so it tiles next to other modules.
Shape language (Amber Republic): chamfered (cut) corners, angular plates, diagonal hazard stripes as small accents, rivets.
Function must read from SHAPE at 16 px per cell: {engine: exhaust nozzle on the LEFT edge / weapon: barrel pointing RIGHT /
reactor: round glowing core / shield: dome or hexagonal emitter / cargo: crates or tanks / bridge: cockpit glass}.
Palette: hull #6b635c / #5c544f / #80786e, accent #eb8529, function color {see role table: weapon #b5473a, reactor #7f9a3a,
shield #3f93a8, cargo #8c6a45, mining #7b52b0}.
```

Dosya: `game/assets/sprites_hd/parts/{çizim}@2x.png`.

## G2. Gemi parçası, ırk varyantı

```
{G0 başlığı, aynı W×H}

SUBJECT: the same module "{parça adı}" redesigned for the {ırk adı} race. SAME footprint ({width}x{height} cells, 64 px each,
16 px margin), SAME function readable from shape, DIFFERENT shape language:
{docs/astra/irk-dilleri.md bölüm 2'den o ırkın satırı: siluet, köşe, imza ayrıntı, malzeme}
Palette: hull {Dış kaplama} / {İkinci kaplama} / {İç güverte}, accent {Şerit} (from docs/astra/irk-dilleri.md 3.2).
Do not copy the Amber design and recolor it: redraw the form in this race's language.
```

Dosya: `game/assets/sprites_hd/variants/{ırk}/parts/{çizim}@2x.png`.

## G3. Hasar katmanı (`_dmg`)

```
{G0 başlığı, ana çizimle aynı W×H}

Take the attached image (the intact version) and produce the DAMAGED version of exactly the same object, same position, same size,
same outline: scorch marks, soot, cracks, a few bent or missing plate pieces, exposed dark interior in 1-2 spots. Keep it readable:
the object type must still be clear. Do not add fire or smoke (the game adds them). Transparent background.
```

Dosya: `<ad>_dmg@2x.png` (ana çizimin yanına).

## G4. Işık katmanı (`_emit`)

```
Same size as the attached image ({W}x{H}). Output an EMISSION MASK: everything fully transparent EXCEPT the parts that emit light
in the attached design: {pencereler / reaktör çekirdeği / motor memesinin içi / ekran / kor çatlakları}. Those pixels: their glow
color ({renk}), fully opaque at the center, soft 2-4 px falloff. No other pixels.
```

Dosya: `<ad>_emit@2x.png`.

## G5. Hazır gövde (şablon gövde)

```
{G0 başlığı, W×H = gövde formülü (docs/astra/gorsel-sozlesmesi.md 2.2)}

SUBJECT: the bare hull (no modules on top) of a {sınıf: corvette / frigate / cruiser ...} spaceship in {ırk} style.
The hull must follow this cell grid EXACTLY ('#' = solid cell, '.' = empty/transparent), each cell {64 veya 32} px,
with a {16 veya 8} px transparent margin around the whole grid:
{game/data/hulls/<kimlik>.json içindeki layout satırlarını buraya aynen yapıştır}
Seams/plate joints fall on cell borders (the game cuts damaged cells along them). Deck surface reads as a flat buildable floor:
large calm plate areas, details only on the outer edge. Nose to the right.
```

Dosya: `game/assets/sprites_bl/hulls/{kimlik}@2x.png` (ırk: `sprites_bl/variants/{ırk}/hulls/`).

## G6. Kaplama dokusu (döşenebilir)

```
512x512 px, opaque, SEAMLESS TILEABLE in both directions (left edge continues on right edge, top on bottom).
Material: {plate: steel plates with seams and rivets / ceramic: ceramic tiles / organic: grown shell / deck: interior deck grating}.
Light NEUTRAL GREY only (no hue), average brightness about 80%. The game multiplies a race color on top.
Plate seams on a 64 px grid. Top-down, no lighting direction.
```

Dosya: `game/assets/sprites_bl/tiles/{tür}@2x.png`.

## G7. İstasyon

```
{G0 başlığı, W×H = 272x272 (taban ve seviye) ya da 1024x1024 (tam istasyon, YENİ yol, sözleşme 4.3)}

SUBJECT: a space station seen from directly above, type "{tür: trade / mining / forge / farm / frontier / refinery / factory / alien}",
level {1-3} ({1: small core; 2: adds a habitation ring; 3: big, second ring, more arms}), {ırk} style
({irk-dilleri.md satırı}). Radially arranged around the center (the game slowly rotates it). Docking arms clearly visible.
Type signature: {trade: cargo containers and docking piers / mining: ore processing drums / forge: furnaces and radiators /
farm: greenhouse domes / frontier: defense turrets / refinery: tanks and pipes / factory: assembly halls / alien: organic Orun shapes}.
```

Dosya: `game/assets/sprites_bl/stations/station_{tür}[_l{n}]@2x.png`.

## G8. Gezegen yüzeyi

```
2048x1024 px JPG, EQUIRECTANGULAR world map texture (like a flat map of a globe): left and right edges must join seamlessly,
the top row is the north pole and the bottom row the south pole (stretched accordingly). NOT a disk, NOT a sphere render.
Planet type: {rock / ice / gas / ocean / lava / desert}. Painted comic style, readable large shapes (continents, bands, craters).
No clouds (the game draws clouds), no lighting, no shadow.
```

Dosyalar: `planet_{tür}_{0-2}.jpg` (+ normal `_n.png` 1024×512: üretebiliyorsan; mavi kanal = su/parlak buz maskesi).

## G9. Ay ve asteroit

```
{G0 başlığı, 256x256}
SUBJECT: {a moon disk of type crater / dust / ice / volcanic, centered, filling the frame | an irregular asteroid rock}, top-down.
{Asteroid: NEUTRAL GREY rock only; the game tints it with the ore color.}
```

Ay `moon_{tür}_{0-2}.png`, asteroit `asteroid_{0-7}.png`; ikisinde de `_n.png` zorunlu (asteroitte normalin alfa kanalı = cevher damarı maskesi).
Normal üretemiyorsan bu ikisini teslim etme (eski dosyalar kalsın) ve Çağrı'ya söyle.

## G10. Enkaz

```
{G0 başlığı, var olan dosyayla aynı W×H}
SUBJECT: a broken piece of a destroyed spaceship (torn hull plates, snapped beams, burnt edges), drifting debris, top-down.
```

## G11. Kapı halkası

```
{G0 başlığı, 336x336}
SUBJECT: an ancient jump gate ring seen from above: a massive circular ring structure, centered, inner opening EMPTY and transparent
(the game draws the energy vortex inside). Ancient, alien-engraved stone-metal, 6-8 pylons around the ring.
```

## G12. İkon

```
{G0 başlığı, ama: 56x56 px; this is a UI icon, readable at 28 px}
SUBJECT: icon for "{mal/arayüz adı}". Group {goods / ui / station / planet}.
Goods: colored badge of the goods group color + a unique simple object shape. UI: dark rounded-square base + bold symbol + color code.
Thick clear shapes, hand-drawn feel, 2-3 colors.
```

Dosya: `game/assets/sprites/icons/{grup}_{ad}@1x.png`.

## G13. Logo

```
1216x426 px PNG, transparent background. Hand-drawn comic-style text logo reading exactly "{UZAY | KADİM KAPILAR}"
(check every letter, Turkish characters must be correct). Space/ancient-gate motif integrated into one letter. Warm painted palette,
no amber-orange dominant color in the background. This is the ONLY asset type that may contain text.
```

Dosya: `game/assets/sprites/ui/logo_uzay.png`.

## G14. Arayüz paneli (YENİ, yükleyici gerekir)

```
{boyut} PNG, transparent outside the panel. A UI panel frame for a dark space-game interface: cool blue accent (#4a90d9 family),
neutral grey border, dark glass fill. Designed as a NINE-PATCH: corners {k} px, edges stretchable. No text.
DO NOT use amber/orange as the main color (owner's rule).
```

## G15. Portre (YENİ, yükleyici gerekir)

```
512x640 px PNG, OPAQUE flat dark background (single color). Half-body comic portrait (chest up), facing slightly left, one light
from top-left. Character: {who: kimlik ve hikâyedeki tarifi}. Expression: {expr}. Same character must look identical across all
expressions (same face, hair, clothes); only the expression changes. Plain, serious tone (not cartoon-funny).
{Uzaylı ise: no human face; use the species' own expression language: {tarif}.}
```

Dosya: `game/assets/sprites_bl/portraits/portrait_{who}_{expr}@2x.png`. Liste: `docs/astra/varlik-listesi.md` bölüm 12.
Karakter tarifini `game/data/story/main.json` / `side.json` ve `game/scripts/MainStoryUi.cs` içindeki bugünkü çizimden çıkar (saç, yaka, yara izi...).

## G16. Efekt kare dizisi (YENİ, yükleyici gerekir)

```
{N} separate frames, each {W}x{H} px PNG, transparent background. Effect: {ör. kinetic muzzle flash / plasma bolt / small explosion}.
Rule: KINETIC weapons look physical (metal slug, smoke, shell casing, no halo); ENERGY weapons look like pulses (glow, lens flare,
ring, no recoil). Additive-friendly: bright core, soft edge, black-free transparency.
```

Dosyalar: `game/assets/sprites_bl/fx/{ad}_{0..N-1}.png`.

## G17. Arka plan (YENİ, yükleyici gerekir)

```
4096x2048 px JPG, seamless tileable horizontally and vertically. Deep space: dark, a faint galaxy band, sparse dust, subtle nebula
color {renk}. NO bright stars larger than 2 px (stars are a separate layer). Low contrast so ships stay readable on top.
```

## G18. Yıldız (YENİ, yükleyici gerekir)

```
512x512 px PNG, transparent background. A {yellow / orange / red / white / blue} star seen from far: bright disk with corona,
centered, painted comic style.
```

## G19. Gemi içi oda (YENİ, yükleyici gerekir)

```
{G0 başlığı, parça formülüyle aynı W×H}
SUBJECT: the INTERIOR of a spaceship room "{oda: bridge / cargo hold / armory / lab / quarters / ...}" seen from above with the roof
removed: floor, furniture, consoles, {ırk} style. Furniture must read at small size. No people (the game draws crew).
```

---

## K1. Öz denetim (Astra her görselden sonra kendine sorar)

```
Teslimden önce şu listeyi tek tek cevapla (EVET/HAYIR + bir cümle):
1. python3 tools/astra/astra.py kontrol {paket}/dosyalar/game/assets çıktısı: HATA sayısı 0 mı? (çıktıyı yapıştır)
2. Ad, klasör ve boyut docs/astra/gorsel-sozlesmesi.md ile aynı mı?
3. Arka plan saydam mı (portre/doku hariç)?
4. Burun sağda mı (gemi/parça)?
5. 16 px/kare küçültülünce işlev biçimden okunuyor mu?
6. Güçlü gölge, dış siyah kontur, yazı/filigran yok mu?
7. Irk dili docs/astra/irk-dilleri.md ile uyuşuyor mu (köşe, renk, imza)?
8. _emit yalnız ışık veren yerde mi? _dmg aynı nesne + hasar mı?
9. Eski _n/_emit/_dmg yenilendi ya da silindi mi?
10. Oyunda görüldü mü? (Görülmediyse "oyunda denenmedi" yaz.)
Bir HAYIR varsa düzelt ve listeyi baştan cevapla.
```

## K2. Revizyon (Çağrı'nın geri bildirimini Astra'ya iletmek için)

```
REVİZYON: {dosya adı(ları)}
SORUN: {ne beğenilmedi, mümkünse ekran görüntüsüyle}
DEĞİŞMEYECEK: ad, boyut, ayak izi (kare sayısı), burun yönü, ırk dili.
İSTENEN: {ne olsun}
Yalnız bu dosyaları yeniden çiz; başka dosyaya dokunma. Sonra K1 öz denetimi ve K3 teslim raporu.
```

## K3. Teslim raporu (her işin sonunda Astra'nın yazacağı)

Bu metin teslim paketinin kökünde `TESLIM.md` olarak durur (`docs/astra/teslim-bicimi.md` bölüm 3). İlk beş başlık zorunlu; `astra.py teslim` arar.

```
## Ne yaptım
- {madde}
## Değişen dosyalar
- {yol} ({yeni / değişti / silindi})
## Denetimler
- dotnet test Uzay.sln: {X geçti, Y başarısız} (çıktının son satırı)
- tools/astra/astra.py kontrol: {HATA 0 / ...}
- Oyunda bakıldı mı: {evet: nasıl / hayır: "oyunda denenmedi"}
## Doğrulanmadı / emin olmadıklarım
- {madde ya da "yok"}
## Çağrı neyi denesin
- {1-3 adım}
## Commit
- {Çağrı uygulayıp gönderince doldurur; Astra boş bırakır}
```
