# Görsel sözleşmesi: Astra'nın çizdiği her dosya nereye, hangi adla, hangi boyutta gider

**Çember, halka ve yuvarlatılmış yüzeyler serbesttir.** Bunları farklı boylarda kareler ve kareyi köşegeninden ikiye bölen dik ikizkenar üçgenlerle kur. Geçit, kalkan, yörünge, gezegen ve reaktörlerde bu görünümü koru. Hazır resim, doğrudan çember veya elips çizimi ve serbest eğri kullanma.

16.12.2026. Bu belge **kesin kuraldır**. Bir görseli oyuna sokmak için bu belgedeki adı, yeri, boyutu ve katmanı birebir kullan.
Tahmin etme. Bir şey burada yoksa dur ve Çağrı'ya sor.

İlgili belgeler: kurallar `docs/astra-kurallari.md`, ırk dilleri ve renkler `docs/astra/irk-dilleri.md`, hazır istemler (prompt)
`docs/astra/promptlar.md`, teslim edilecek tüm kimliklerin güncel listesi `docs/astra/varlik-listesi.md`
(bu son dosya otomatik: `python3 tools/astra/astra.py liste`).

---

## 0. Temel ilke

1. **Görseli Astra çizer, kod yalnız yükler.** Hiçbir yeni kod bir nesnenin görüntüsünü çizgi, çokgen, daire, gürültü ya da betikle üretmez.
2. Oyundaki mevcut kodla çizimler **yedek** olarak kalır: dosya yoksa eski kod yolu çalışır, dosya varsa dosya kullanılır.
3. Bugün iki tür görsel var:
   - **A. Dosyadan yüklenenler** (bölüm 2-3): dosyayı aynı adla koy, kod değişmez, oyunda hemen görünür.
   - **B. Bugün kodla çizilenler** (bölüm 4): dosya yolu bu belgede **YENİ** olarak tanımlı. Oyunun o dosyayı okuması için küçük bir
     yükleyici kodu gerekir; deseni bölüm 5'te. Yükleyici yazılmadan koyduğun dosya oyunda GÖRÜNMEZ.

---

## 1. Her görsel için ortak teknik kurallar

| Kural | Değer |
|---|---|
| Biçim | PNG, RGBA (32 bit, saydamlıklı). İstisna: gezegen yüzeyi JPG, kaplama dokusu saydamsız PNG olabilir |
| Renk uzayı | sRGB |
| Arka plan | Tamamen saydam (alfa 0). Siyah, beyaz ya da renkli zemin YOK |
| Bakış | Tam yukarıdan (kuşbakışı, ortografik). Perspektif yok, eğik açı yok |
| Yön | Gemi ve parçada **burun sağa** (+X). Motor memesi solda. Gezegen ve istasyon yönsüz |
| Işık | Çizimde **güçlü gölge ve parlama yok**: ışığı oyun verir (yıldız yönünden). Yalnız hafif hacim (üst kenar biraz açık, alt kenar biraz koyu) |
| Kontur | Dış çevrede kalın siyah kontur ÇİZME: oyun konturu kendisi ekler (`game/shaders/ship_outline.gdshader`). İç çizgiler ince, koyu (`#1e1a17`) |
| Yazı | Görselin içinde harf, rakam, logo, filigran YOK (logo dosyası hariç) |
| Pay | Gemi/parça/gövde görselinde çevrede saydam **pay** var (bölüm 2.1). Çizim paya taşmaz, yalnız parıltı taşabilir |
| Ad | Küçük harf, ASCII rakam ve `_`. Türkçe harf, boşluk, büyük harf, tire YOK. Doğru: `engine_small@2x.png`. Yanlış: `Engine-Small.PNG` |
| Boyut | Var olan dosyayı değiştiriyorsan **piksel boyutu aynı** kalır. Yeni dosyada bölüm 2'deki formül |

### 1.1 Katmanlar (aynı adın sonekleri)

| Sonek | Ne | Nasıl çizilir | Zorunlu mu |
|---|---|---|---|
| (yok) `<ad>@2x.png` | Ana çizim | Tam renkli, sağlam hal | EVET |
| `_dmg` `<ad>_dmg@2x.png` | Hasarlı hal | Ana çizimin **tamamı** + is, çatlak, kopuk levha, yanık. Parça canı %50 altına inince ana çizimin YERİNE çizilir (üst katman değil) | Önerilir |
| `_emit` `<ad>_emit@2x.png` | Işık yayan yerler | Her yer saydam; yalnız pencere, reaktör çekirdeği, motor memesi içi, ekran gibi gerçekten ışık veren pikseller renkli ve opak. Oyun bunu ışıktan bağımsız, parlak çizer | Işık veren nesnede |
| `_n` `<ad>_n@2x.png` | Normal haritası | Teğet uzayı normal haritası. Biçimi depodaki mevcut `_n` dosyalarıyla aynı olmalı (bir örneği açıp karşılaştır). Üretemiyorsan teslim etme | Hayır |

**ÖNEMLİ:** ana çizimi değiştirip eski `_n`, `_emit`, `_dmg` dosyasını bırakırsan oyun eski katmanı yeni çizimin üstüne koyar ve
görüntü bozulur. Ya yenisini teslim et ya da eskisini sil (`git rm game/assets/.../<ad>_n@2x.png`). `tools/astra/astra.py kontrol`
bunu UYARI olarak söyler.

Katman boyutu ana çizimle aynı olmalı (eski dosyalarda tam yarısı da var; oyun gerer ama aynı boy tercih edilir).

---

## 2. Dosyadan yüklenenler: gemi

### 2.1 Parçalar (motor, silah, reaktör, kalkan, zırh, kargo, köprü...)

| | |
|---|---|
| Yer (varsayılan = Kehribar) | `game/assets/sprites_hd/parts/<çizim>@2x.png` |
| Yer (ırk) | `game/assets/sprites_hd/variants/<ırk>/parts/<çizim>@2x.png`, `<ırk>` = `mavi`, `korsan`, `orun`, `kul`, `orgu` |
| Çizim kimliği | Parça kaydının `sprite` alanı, yoksa `id` (`game/data/parts/<id>.json`). Birden çok parça aynı çizimi paylaşabilir |
| Boyut | genişlik = `width × 64 + 32`, yükseklik = `height × 64 + 32` (64 px/kare, her yanda 16 px pay). `width`, `height` JSON'dan, döndürülmemiş hal |
| Örnek | `engine_small.json`: `width 1, height 1` → 96×96. `admiral_bridge`: 160×96 (2×1) |
| Yükleyen kod | `ShipArt.Part(id, ırk)` (`game/scripts/ShipArt.cs`), çizen `ShipView.cs` |
| Arama sırası | Irk klasörü → varsayılan. Her birinde `sprites_hd` → `sprites_bl` → `sprites`. En üstteki kazanır: **her zaman `sprites_hd` altına koy** |

Notlar:
- Çizim, parçanın oyundaki dikdörtgenine **gerilir**. En-boy oranı yanlışsa ezilir.
- Taret (`category: turret`): uçuşta oyun bugün kafayı kodla çizer (`ShipView.Turret.cs`); sprite atölye paletinde, uzak görünümde, enkazda kullanılır.
- Oda parçaları (köprü, ambar, cephanelik, laboratuvar...): yakın zumda oyun bugün iç odayı kodla çizer (`ShipView.Interior.cs`, `RoomOf`); sprite palette, uzak zumda ve enkazda kullanılır. Bkz. bölüm 4.
- Geri tepen silahlarda (`ShipView.GunCuts.cs`) çizimin bir **namlu bandı** ayrı kayar. Tablo her silah ailesi × ırk için bir dikdörtgen verir:
  X0 = kesim (yuva ağzı), X1 = namlu ucu, Y0-Y1 = namlu bandı; değerler dokunun tamamına (paylar dahil) oran (0-1). Namluyu bu
  dikdörtgenin içinde, gövdeden ayrılabilir yatay bant olarak çiz. Tabloda olmayan silah eski orana düşer. Yeni silahta ya tablodaki
  banda uy ya da tabloya satır ekle (kod).

### 2.2 Hazır gövdeler (şablon gövdeler)

| | |
|---|---|
| Yer | `game/assets/sprites_bl/hulls/<kimlik>@2x.png`; ırk: `game/assets/sprites_bl/variants/<ırk>/hulls/<kimlik>@2x.png` |
| Kimlik | `game/data/hulls/<kimlik>.json` (15 gövde: `hull_battleship`, `hull_carrier`, `hull_corvette`, ...) |
| Boyut | Gövdenin `layout` kutusu (en × boy kare). Kutu **170 kare ya da daha az**: 64 px/kare + 32 → `en×64+32` × `boy×64+32`. **170'ten fazla**: 32 px/kare + 16 |
| Örnek | `hull_corvette` 8×5 = 40 → 544×352. `hull_battleship` 30×12 = 360 → 976×400 |
| Biçim | Yalnız `layout` içindeki `#` karelerin olduğu yer çizilir; `.` kareler saydam. Gövde kareler ızgarasıyla hizalı olmalı (oyun kareleri tek tek oyar: hasar görünce kopan kare görselden kesilir) |
| Yükleyen kod | `ShipArt.Hull(id, ırk)`, çizen `ShipView.cs` (`DrawHullCarved`) |

### 2.3 Kare kare (özel) gövdeler: kaplama dokuları

Irk gemileri ve oyuncunun atölyede çizdiği gövdeler hazır görsel kullanmaz: her kare **kaplama dokusuyla** döşenir (`ShipView.DrawTileHull`).

| Dosya | Kim kullanır |
|---|---|
| `game/assets/sprites_bl/tiles/plate@2x.png` (+ `plate_n@2x.png`) | Kehribar, Korsan ve diğerleri (çelik levha) |
| `game/assets/sprites_bl/tiles/ceramic@2x.png` (+ `_n`) | Mavi, Sayıcılar (`orgu`), `yolcu` görünümü |
| `game/assets/sprites_bl/tiles/organic@2x.png` (+ `_n`) | Orun, Kül, `filiz` görünümü |
| `game/assets/sprites_bl/tiles/deck@2x.png` (+ `_n`) | İç güverte zemini |

Kural: 512×512, **her kenar karşı kenarla kusursuz birleşir** (döşenebilir), **açık nötr gri** (oyun ırk rengini çarparak boyar; ortalama
parlaklık ~%80). Doku 8 kareyi kaplar (`ShipArt.TileCells = 8`): 64 px = 1 kare. Desen (levha derzi, perçin) 64 px ızgarasına otursun.

---

## 3. Dosyadan yüklenenler: dünya ve arayüz

| Tür | Yer ve ad | Boyut | Katmanlar | Yükleyen kod | Not |
|---|---|---|---|---|---|
| İstasyon taban | `game/assets/sprites_bl/stations/station_<tür>@2x.png` | 272×272 | `_n`, `_emit`, `_dmg` | `ShipArt.World("stations", ...)` (`WorldDecor.Stations.cs`, `WorldDecor.cs`) | `<tür>` = `trade`, `mining`, `forge`, `farm`, `frontier`, `refinery`, `factory`, `alien` |
| İstasyon seviye | `.../stations/station_<tür>_l1@2x.png`, `_l2`, `_l3` | 272×272 | aynı | `StationLevelArt` | Seviye 4 = `_l3`. Oyun bunun çevresine bugün kodla kol, halka ve ırk imzası ekler (bkz. 4.3) |
| Gezegen | `game/assets/sprites_bl/planets/planet_<tür>_<0-2>.jpg` | 2048×1024 | `_n.png` 1024×512 (RGB; B kanalı = su/parlak buz maskesi), isteğe bağlı `_emit.jpg` 1024×512 (gece ışığı, lav) | `PlanetTex.Get` | Eşdikdörtgen (equirectangular) dünya haritası: sol-sağ kenar birleşir, kutuplar üst-alt. Disk çizimi DEĞİL. `<tür>` = `rock`, `ice`, `gas`, `ocean`, `lava`, `desert` |
| Ay | `game/assets/sprites_bl/moons/moon_<tür>_<0-2>.png` | 256×256 | `_n.png` 256×256 (zorunlu) | `MoonArt` | Yuvarlak disk, üstten. `<tür>` = `crater`, `dust`, `ice`, `volcanic` |
| Asteroit | `game/assets/sprites_bl/asteroids/asteroid_<0-7>.png` | 256×256 | `_n.png` 256×256 (zorunlu; **alfa kanalı = cevher damarı maskesi**) | `AsteroidArt` | **Nötr gri** çiz: oyun maden rengine boyar. Kristal ve boşluk parçası asteroidi kodla çizilir |
| Enkaz | `game/assets/sprites_bl/wrecks/wreck_<01-12>@2x.png` | mevcut dosyayla aynı (80-144 px) | `_n`, `_emit`, `_dmg` | `ShipArt.World("wrecks", ...)` | Kırık gemi parçası, burun yönsüz |
| Kapı | `game/assets/sprites_bl/gates/gate_ring@2x.png` | 336×336 | `_n`, `_emit` | `ShipArt.World("gates", "gate_ring")` | Halka; içindeki girdap gölgelendiricidir (`gate_vortex.gdshader`) |
| İkon | `game/assets/sprites/icons/<grup>_<ad>@1x.png` | 56×56 | yok | `ShipArt.Icon` | **Oyun yalnız `@1x` okur.** `@2x` (112×112) isteğe bağlı, kod okumuyor. Grup: `goods_`, `planet_`, `station_`, `ui_` |
| Logo | `game/assets/sprites/ui/logo_uzay.png` | 1216×426 | yok | `TitleScreen.cs` | Ad `@2x` değil, düz `logo_uzay.png` |

Mal ikonları (`goods_<mal>`): `economy.json` içindeki 15 mal. Bugün 14'ünün ikonu var; `repair_kit` ikonu yok (oyun ikonsuz geçer).

---

## 4. Bugün kodla çizilenler (YENİ dosya yolları; yükleyici gerekir)

Aşağıdaki her satır için: dosyayı çiz, sonra bölüm 5'teki desenle yükleyiciyi yaz (ya da yazdır). Yükleyici yazılana kadar oyun
eski kod çizimini gösterir. Yol sütunu bu belgeyle **tanımlanmıştır**, bugün depoda böyle bir klasör yoktur.

### 4.1 Portreler (öncelik 1)

| | |
|---|---|
| Bugün | `game/scripts/PortraitArt.cs` (insan), `game/scripts/MainStoryUi.cs` (konuşan ve uzaylı portreleri), `game/scripts/PortraitView.cs` (subay) |
| Yeni yol (hikâye) | `game/assets/sprites_bl/portraits/portrait_<who>_<expr>@2x.png`. `<who>`, `<expr>` hikâye verisindeki değerler; tam liste `docs/astra/varlik-listesi.md` bölüm 12 |
| Yeni yol (subay) | `game/assets/sprites_bl/portraits/portrait_officer_<0-11>@2x.png`, Orun subay: `portrait_officer_orun_<0-11>@2x.png` |
| Boyut | 512×640 (4:5), yarım boy (göğüsten yukarı), arka plan **opak** düz koyu ton (portre çerçevesi içinde durur) |
| Yükleyici | `ShipArt.World("portraits", ad)` (`sprites_bl/portraits/` okur). Çağıran yer: `PortraitView._Draw` ve `MainStoryUi.cs` içindeki konuşan çizimi |
| Dikkat | Subay rolü bugün üniforma rengini değiştiriyor; dosya tek renk olacak. Rol rengi gerekiyorsa çerçeve rengiyle verilir (kod) |

### 4.2 Gemi içi odalar, kamara, koridor, ranza, biçimli zırh, malzeme zırhı, taret kafası

| Görsel | Bugün çizen | Yeni yol önerisi |
|---|---|---|
| Oda iç görünümü (yakın zum) | `ShipView.Interior.cs` (`RoomOf`, `DrawRoomPart`), canlılık `ShipView.InteriorLife.cs` | `game/assets/sprites_bl/rooms/room_<çizim>@2x.png` (boyut parça formülüyle aynı) |
| Kamara, koridor, ranza | `ShipView.Interior.cs`, `ShipView.DrawCrewPart` | `.../rooms/room_quarters@2x.png`, `room_quarters_large@2x.png`, `room_bunk@2x.png`; koridor döşemesi `game/assets/sprites_bl/tiles/corridor@2x.png` (512×512 döşenebilir) |
| Kapılar | `ShipView.Doors.cs` | `.../rooms/door_<açık|kapalı>@2x.png` 96×96 |
| Biçimli zırh (kama, üçgen, pah, yuvarlak) | `ShipView.Shapes.cs` | `game/assets/sprites_hd/parts/armor_<wedge|tri|bevel|round>[_t4]@2x.png` 96×96, **sağa bakan temel yön** (oyun döndürür) |
| Malzeme zırhı (kompozit, seramik, yoğun, kristal, canlı) | `ShipView.Materials.cs` (JSON'da `sprite: armor_plate` yedek) | Parçanın kendi kimliğiyle `sprites_hd/parts/<id>@2x.png`; bu parçaların JSON `sprite` alanı kaldırılmalı (veri değişikliği, kurala uygun) |
| Taret kafası (uçuşta dönen) | `ShipView.Turret.cs` | `.../parts/<çizim>_head@2x.png` (yalnız dönen kafa, merkezi = dönme ekseni), taban mevcut parça çizimi |
| Kül kor çatlağı, ırk eklentileri | `ShipView.RaceMarks.cs`, `ShipView.RaceForm.cs` | Irk varyant gövde/parça çizimine dahil et; ayrı dosya yok |

### 4.3 İstasyon yapısı, kalıntılar

| Görsel | Bugün çizen | Yeni yol önerisi |
|---|---|---|
| İstasyonun kolları, halkaları, ırk imzası | `WorldDecor.Stations.cs`, `WorldDecor.StationKind.cs`, `WorldDecor.StationKindOrganic.cs`, `WorldDecor.StationRace.cs` | Tam istasyon: `game/assets/sprites_bl/stations/station_<tür>_<ırk>_l<1-3>@2x.png`, 1024×1024. Yükleyici: dosya varsa yalnız onu çiz ve kod katmanlarını (`DrawRaceBack/Front`, `DrawKindBack/Front`) atla |
| Kadim kalıntı | `WorldDecorLore.cs` (`DrawRuin`) | `game/assets/sprites_bl/ruins/ruin_<0-5>@2x.png` 512×512 |

### 4.4 Arka plan, yıldız, efektler

| Görsel | Bugün | Yeni yol önerisi | Not |
|---|---|---|---|
| Derin uzay arka planı | `Background.cs` + `deep_space.gdshader`, `nebula_bg.gdshader` | `game/assets/sprites_bl/backgrounds/bg_<0-7>.jpg` 4096×2048, döşenebilir | Paralaks için yıldız katmanı ayrı: `bg_stars_<0-2>.png` 2048×2048 saydam |
| Yıldız | `star_surface.gdshader` + `WorldDecor.cs` | `.../stars/star_<yellow|orange|red|white|blue>@2x.png` 512×512 | Türler `galaxy.json` `starTypes` |
| Bulutsu bölgesi | `nebula_bg.gdshader` | `.../backgrounds/nebula_<tür>.png` 2048×2048 saydam | |
| Mermi, ışın, namlu alevi, patlama, motor alevi, kalkan vuruşu | `CombatFx.cs`, `ShipView.Fire.cs`, `EngineFx.cs`, `GpuFx.cs` | `game/assets/sprites_bl/fx/<ad>_<0-N>.png` kare dizisi (sprite sheet değil, ayrı kareler), saydam | Efektin hareketi kodda kalır; **görüntüsü** dosyadan. Ad listesi: `CombatFx.ArsenalShot` etiketleri (`gatling`, `sniper`, `scatter`, `pulse`, `disruptor`, `thermal`, `thrower`), `EngineFx` etiketleri (`pulse`, `ion`, `nuclear`, `plasma`, `fusion`, `torch`, `antimatter`, `grav`) |
| Duman | `SmokeFx.cs` + `smoke.gdshader` | `.../fx/smoke_<0-7>.png` 128×128 gri, yumuşak kenarlı topak | Duman tek sistemden geçer (CLAUDE.md kuralı) |

### 4.5 Arayüz

| Görsel | Bugün | Yeni yol önerisi |
|---|---|---|
| Panel, düğme, çerçeve | `UiTheme.cs` (StyleBoxFlat ile kod) | `game/assets/sprites/ui/panel_<ad>.png` 9-dilim (nine-patch) kaynağı + kenar payları belgede; yükleyici `StyleBoxTexture` |
| HUD ikonları | `HudBar.cs` → `ShipArt.Icon("ui_" + ad)` | Var olan yol (bölüm 3), yeni ikon adı eklenebilir |
| Galaksi haritası simgeleri | `GalaxyMap.cs` (çoğu kodla) | `game/assets/sprites/icons/map_<ad>@1x.png` 56×56 |
| Atölye görünümü | `EditorSkin.cs` | `game/assets/sprites/ui/workshop_<ad>.png` |
| Yazı tipi | `game/assets/fonts/` (Barlow, SIL OFL) | Yeni yazı tipi yalnız lisansı açıksa (OFL ya da eşdeğeri) ve `THIRD-PARTY-NOTICES.md` güncellenerek |

---

## 5. Yükleyici deseni (bölüm 4 için kod)

Her yükleyici aynı biçimde yazılır: **dosya varsa dosya, yoksa eski kod (yedek)**. Eski kod silinmez.

```csharp
// ÖRNEK: PortraitView._Draw başında (game/scripts/PortraitView.cs)
string file = o.Species == "orun" ? $"portrait_officer_orun_{o.Portrait}" : $"portrait_officer_{o.Portrait}";
if (ShipArt.World("portraits", file) is { } art)
{
    DrawTextureRect(art.Lit, new Rect2(Vector2.Zero, Size), false);   // Astra'nın dosyası
    DrawRect(new Rect2(Vector2.Zero, Size), RoleColor(o.Role), false, 3);  // rol rengi: yalnız çerçeve
    return;
}
// ... buradan aşağısı eski kod (yedek), dokunma
```

Kurallar:
- `ShipArt.World(tür, ad)` `res://assets/sprites_bl/<tür>/<ad>@2x.png` (ayarda yeni sanat açıksa) ya da `res://assets/sprites/<tür>/<ad>@2x.png`
  okur, yoksa `null`. Yeni türler için **yeni bir yükleme sınıfı yazma**; bu işlevi kullan. Dosya adı `@2x.png` ile bitmeli.
- `@2x` sonekli olmayan dosya (JPG arka plan gibi) için: `ResourceLoader.Exists(yol)` + `GD.Load<Texture2D>(yol)`, sonucu bir sözlükte önbellekle (bkz. `PlanetTex.cs`).
- Yükleyici kodu `game/scripts/` içindedir (görüntü işi). `src/Uzay.Sim` içine görsel kodu yazılmaz.
- Her yükleyiciden sonra oyunu aç ve gör (bölüm 6, adım 6). Görüntüsünü alamıyorsan Çağrı'ya "denenmedi" de.

---

## 6. Teslim adımları (sırayla, atlamadan)

Görseller de bütün işler gibi **teslim paketi** ile verilir: `docs/astra/teslim-bicimi.md`. Görsel dosyası paketin
`dosyalar/game/assets/...` altına, depodaki yoluyla aynı yere konur.

1. Çizimleri paket klasörüne koy. Örnek (paket `teslim-20261216-motor-kehribar`):
   ```
   teslim-20261216-motor-kehribar/dosyalar/game/assets/sprites_hd/parts/engine_small@2x.png
   teslim-20261216-motor-kehribar/dosyalar/game/assets/sprites_hd/parts/engine_small_emit@2x.png
   teslim-20261216-motor-kehribar/dosyalar/game/assets/sprites_hd/variants/mavi/parts/engine_small@2x.png
   ```
   Eski bir katmanı (ör. `engine_small_n@2x.png`) yenisiyle değiştirmiyorsan paketteki `SILINECEK.txt` dosyasına depo yolunu yaz:
   `game/assets/sprites_hd/parts/engine_small_n@2x.png` (`.import` dosyasını yazma; `--uygula` onu da siler).
2. Yalnız görselleri denetle (depo kökünden):
   ```
   python3 tools/astra/astra.py kontrol teslim-20261216-motor-kehribar/dosyalar/game/assets
   ```
   `HATA` varsa düzelt ve tekrar çalıştır. "depoda eski … var" UYARIsı: o katmanı ya yeniden çiz ya `SILINECEK.txt`'ye yaz
   (yazdıysan bu uyarı yine görünür; yok say).
3. Bütün paketi denetle: `python3 tools/astra/astra.py teslim teslim-20261216-motor-kehribar` → `0 hata`.
4. Bundan sonrası Çağrı'nın işi (`docs/astra/teslim-bicimi.md` bölüm 4): `--uygula`, Godot içe aktarma, yeni dosya varsa
   `python3 tools/paket-sikistir.py` + yeniden içe aktarma, oyunda bakma, commit, gönderme.
5. Oyunda bakma komutları: oyunu aç (`godot --path game`), ya da görüntü al (`CLAUDE.md` içindeki `--write-movie` satırı).
   Atölye: `godot --path game res://scenes/Editor.tscn -- --editor-demo`.
6. Commit'ten önce varlık listesini yenile: `python3 tools/astra/astra.py liste` (değişen `docs/astra/varlik-listesi.md` de commit'lenir).

Paket klasörünü depoya ekleme (commit'leme). Depo dışında tut.

---

## 7. Kabul kontrol listesi (her görsel için, hepsi EVET olmalı)

1. `tools/astra/astra.py kontrol` HATA vermiyor.
2. Ad, yer ve boyut bu belgeyle birebir aynı.
3. Arka plan saydam (portre ve doku hariç).
4. Burun sağda (gemi/parça), motor memesi solda.
5. Uzak zumda (küçültünce 16 px/kare) parça türü **biçiminden** tanınıyor: reaktör yuvarlak çekirdek, motor meme, silah namlu, kalkan kubbe, kargo kutu.
6. Güçlü gölge, yönlü parlama, dış siyah kontur yok.
7. Irk dili `docs/astra/irk-dilleri.md` ile uyuşuyor (köşe biçimi, renk, imza ayrıntı).
8. `_emit` yalnız ışık veren yerlerde; geri kalanı tamamen saydam.
9. `_dmg` ana çizimin aynısı + hasar; ilk bakışta hasarlı okunuyor.
10. Eski `_n`/`_emit`/`_dmg` ya yenilendi ya silindi.
11. Komşu parçalarla yan yana konduğunda çizgi kalınlığı ve ayrıntı yoğunluğu uyumlu.
12. Görselin içinde yazı, imza, filigran yok.
13. Oyunda açıp bakıldı (ya da açıkça "oyunda denenmedi" diye yazıldı).

---

## 8. Bilinen pürüzler (16.12)

- `sprites_bl/wrecks/wreck_07_dmg@2x.png` ve `wreck_08_dmg@2x.png` ana çizimle aynı en-boy oranında değil (eski hata). Yeniden çizilecek.
- Gövde `_dmg` katmanlarının çoğu ana çizimin yarı boyunda (eski hattan kalma). Oyun gerer; yenisi aynı boy çizilmeli.
- `armor_block`, `bunk`, `cargo_hold_capital` çizimleri formülden farklı boyutta (eski); yenisi formüle uymalı.
- Kodla çizilen parçaların (biçimli zırh, koridor, kamara) bugün dosyası yok; `varlik-listesi.md` bunları ayrı satırda yazar.
