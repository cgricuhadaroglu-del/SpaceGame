# Kare içi geometriler ve büyük gemi parçaları (v0.56, 15.12)

Kullanıcı isteği: "gemi geometrisi: üçgen, dik üçgen vb., bir kare içine sığan farklı geometriler; farklı ırklar ve gemi varyasyonları;
en büyük gemilere large thruster gibi büyük seviye silahlar, eşyalar".

## Yol seçimi

Izgara, kare kare hasar, kayıt ve editör kare tabanlı. Yarım hücreyi ayrı bir ızgara katmanı yapmak bunların hepsini değiştirirdi.
Seçilen yol: biçimli kare ızgarada yine TAM BİR KAREDİR (kendi can gözü, kopması, kaydı, `CellHp` dizisi aynı); yalnız dört şey biçime bakar.

| Konu | Kural | Kod |
|---|---|---|
| Vuruş | Mermi yalnız çokgenin içine isabet eder, boş yarıdan geçer | `HullDef.Solid`, `PlacedPart.Hit`, `ShipDesign.TryHit` |
| Can, kütle, fiyat, kütle bütçesi | Karenin alanı kadar (dik üçgen ve üçgen 0,5; pah 0,875; yuvarlak 0,76) | `HullDef.Area`, `CustomHull.Make`, `HullCells.MaxOf`, `ShipBuilder.ComputeStats` |
| Bağlantı (tek parça kuralı, savaşta kopma) | Komşuya yalnız dolu kenarından bağlı | `CellShapes.Edges`, `CustomHull.Joined`, `HullDamage.Resolve` |
| Parça takma | Biçimli kareye yalnız aynı biçim ve yönde biçimli zırh | `ShipBuilder.CheckPlacement`, `PartDef.Shape` |

Kare sayısı (`HullDef.Cells`, boyut sınıfı, 520 sınırı) biçimli kareyi 1 sayar. Gemi-gemi çarpışması zaten yarıçapla; değişmedi.

## Harfler

`Blueprint.Shape` ve `HullDef.Layout` satırlarında: `#` tam, `.` boş, `a`..`p` biçimli. Yön dizini saat yönünde 90° adım (parça `Rot / 90`).

| Aile | Harfler | 0. yön |
|---|---|---|
| wedge (dik üçgen) | a b c d | dik köşe sol altta (sonra sol üst, sağ üst, sağ alt) |
| tri (ikizkenar üçgen) | e f g h | tepe yukarı (sonra sağ, aşağı, sol); yalnız tabanından bağlanır |
| bevel (pahlı kare) | i j k l | kesik köşe sağ üstte; dört kenarı da bağlanır |
| round (çeyrek daire) | m n o p | dolu köşe sol altta |

Ayna: `CellShapes.FlipX/FlipY`, parça dönüşü için `DesignTools.FlipRot` (biçimli zırh kimlikleri `CellShapes.PartFamily`).

## Atölye

- Gövde karesi düğmesinin altında beş biçim düğmesi. `T` sıradaki biçim, gövde çiziminde `R/Q/E` biçimi döndürür, `F` çevirir.
- Biçimli fırça var olan kareyi de o biçime çevirir; üstünde parça olan kareye dokunmaz. Ayna kipleri biçimin aynasını koyar.
- Biçimli zırh (Zırh kategorisi): boşluğa ya da gövdenin DIŞ kenarındaki tam kareye konunca altındaki kare o biçimi alır; iç kareyi oymaz.
- Sıradan parça biçimli karenin üstüne konursa kare tam kareye döner (eski "gövde parçanın altına uzar" kuralı).
- Büyük gemi parçası küçük gövdede kırmızı durur: "Bu parça daha büyük gövde sınıfı ister"; ipucunda sınıf yazar.

## Yeni parçalar

Biçimli zırh: `armor_{wedge,tri,bevel,round}` (T1, kilitsiz) ve `_t4` (nanit, `t_nanite`). Kodla çizilir, resim dosyası yok.

Büyük parçalar (`minClass`: 2 = L, 3 = XL, 4 = XXL; resim var olan parçanın büyütülmüşü):

| Parça | Boy | Sınıf | Teknoloji | Not |
|---|---|---|---|---|
| thruster_large | 2×2 | L | t_heavy_drive | manevra + tork |
| thruster_capital | 3×3 | XL | t_capital | manevra + tork |
| engine_colossus | 5×5 | XXL | t_dreadnought | itki 4000 |
| siege_cannon | 4×2 | XL | t_capital | sabit, kinetik 300 |
| spinal_lance | 6×2 | XXL | t_dreadnought | sabit ışın, 40 enerji |
| turret_siege | 4×4 | XL | t_titan | kinetik taret |
| missile_silo | 3×3 | XL | t_capital | güdümlü füze |
| pd_battery | 2×2 | L | t_capital | nokta savunma |
| reactor_capital | 4×4 | XL | t_capital | 85 güç |
| reactor_core | 5×5 | XXL | t_dreadnought | 230 güç |
| shield_capital | 3×3 | XL | t_capital | 420 kalkan |
| cargo_hold_capital | 4×4 | XL | t_capital | 160 ambar |
| hangar_capital | 4×4 | XL | t_titan | 9 dron |
| capacitor_bank | 3×3 | L | t_capital | 480 sığa |
| armor_block | 2×2 | yok | kilitsiz | |
| armor_bulkhead | 3×3 | L | t_capital | nanit |

## Yeni hazır gemiler

Tersane listesinde (`economy.json` fleetShips): `arrow_corvette` (dik üçgen + üçgen burun), `bevel_frigate` (pahlı), `bastion_cruiser`
(yuvarlak köşe, büyük itici), `siege_battleship` (kuşatma topu/tareti, 4×4 reaktör), `colossus` (5×5 sürücü ve reaktör, üç omurga mızrağı).
Karo gövdeyle çizildikleri için sahibinin ırk paletini ve kaplamasını alırlar.

## Bilinen sınırlar (dürüst not)

- Sayılar (büyük parça hasarı, itki, fiyat) var olan parçaların hücre başı değerlerinden türetildi; savaş dengesi ÖLÇÜLMEDİ.
- Büyük parçaların resmi yeni çizim değil, var olan parçanın büyütülmüşü. Irk başına ayrı büyük parça çizimi yok.
- Yeni gemiler tersane listesine girdi; NPC filoları da seçebilir. Oyun içi dağılıma etkisi ölçülmedi.
- Hazır (resimli) gövdelerde biçimli kare yok: bir karesi değişen hazır gövde karo çizime döner (eski kural).
- Pahlı karenin yarım kenarı komşuya bağlı sayılır; komşunun açıkta kalan yarım kenarına kontur çizilmez (küçük görsel kusur).
- Hasar görünümünde (yırtık kenar) biçimli kare kare gibi işlenir.
- Tayfa yolu biçimli kareyi yürünür sayar (üstünde zırh varsa zaten kapalı).
- Windows'ta fareyle elle denenmedi; bulutta `--editor-shapes` akışı ve iki görüntü ile doğrulandı.

## v0.64: kare başına tek biçim (15.12)

Kullanıcı: "Üçgen, yarım üçgen, ters yarım üçgen gibi karelerde 2 tane ters mirror üçgen aynı kareye yerleşmemeli."

- Kural açık yazıldı (`ShipBuilder.CheckPlacement`): biçimli zırhın durduğu kareye hiçbir yön ve ailede ikinci biçimli parça, başka bir
  parça da konamaz; üçgenin boş yarısı doldurulamaz. Çakışma payına (`OverlapTolerance`) bakılmaz. Önceden bu yalnız dikdörtgen çakışma
  denetiminin yan etkisiyle engelleniyordu.
- Gövde ızgarasında kare başına zaten tek harf var; biçimli fırça var olan kareyi çevirir, üstünde parça olan kareye dokunmaz.
- Atölye: dolu biçimli kareye parça götürülünce ipucu "Bu karede zaten biçimli bir parça var: kare başına tek biçim".
- Kayıt: geçerli tasarımlar değişmez. Elle düzenlenmiş dosyada aynı kareye iki üçgen yazılmışsa ilki kalır, ikincisi sorun sayılır.
- Test: `CellShapeTests.ShapedCell_HoldsOnlyOnePiece_NoMirroredTwinInSameCell`, `ShippedDesigns_HaveAtMostOneShapedPiecePerCell`;
  atölye kendi denemesi `--editor-shapes` dört ters/ayna denemesini reddeder.
