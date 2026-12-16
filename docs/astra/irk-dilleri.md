# Irk görsel dilleri ve renkler

16.12.2026. Kaynak: oyunun bugünkü verisi ve kodu (her satırın kaynağı yazılı). Astra bu belgeye göre çizer. Bir ırkın
görünümünü değiştirmek **tasarım kararıdır**: Çağrı'ya sormadan bu belgedeki biçim kurallarını değiştirme.

## 1. Görünüm kimlikleri (`look` / üslup)

Kod ve dosya adlarında ırk, aşağıdaki **kimlikle** geçer. Klasör adı da budur: `variants/<kimlik>/`.

| Kimlik | Oyundaki adı (TR / EN) | Kim | Kaynak |
|---|---|---|---|
| `kehribar` | Kehribar Cumhuriyeti / Amber Republic | büyük güç `republic_b`; küçük güç `minor_guild` (Derin Maden Loncası) da bu üslupta | `game/data/galaxy.json` `artStyle` |
| `mavi` | Mavi Birlik / Azure Union | büyük güç `republic_a`; `minor_league` (Serbest Liman Birliği) da bu üslupta | aynı |
| `korsan` | Korsanlar / Pirates | `pirates` | aynı |
| `orun` | Orun | uzaylı tür (taraf değil; nadir bölgede `alien` istasyonu) | `galaxy.json` `species` |
| `kul` | Kül / The Ash | kadim ırk `ash` (kapalı güç: yanaşma ve pazar yok) | `galaxy.json` |
| `orgu` | Sayıcılar / The Tally | kadim ırk `tally` (robot ırk, tayfasız gemiler) | `galaxy.json` |

Kehribar **varsayılan** görünümdür: Kehribar çizimleri `variants/` altında değil, ana klasördedir (`sprites_hd/parts/`, `sprites_bl/hulls/`).

Ek beş **benzersiz gemi** görünümü yalnız tek bir gemide kullanılır (kendi kaplama rengi var, ayrı parça klasörü yok):
`kor` (`ships/unique_kor.json`), `yolcu` (`unique_yolcu.json`), `filiz` (`unique_filiz.json`), `sur` (`unique_sur.json`), `gri` (`unique_gri_kabuk.json`).

## 2. Biçim kuralları (gemi ve parça)

Kaynak: `docs/irk-gemileri.md`, `docs/sanat-ayrinti.md`.

| Irk | Siluet | Köşe | İmza ayrıntı | Malzeme |
|---|---|---|---|---|
| Kehribar | motor bloğu, bel çentiği, yan çıkıntılar, kama burun | pah kırılmış, köşeli; burunda dik üçgen | çapraz uyarı şeritleri, köşeli kalkan burun, sırayla yanan sarı fenerler | çelik levha (`plate`) |
| Mavi | damla gövde, kıçta ince kanatçık | yalnız yuvarlak, akıcı yay | beyaz kıç kuşağı, yay sınırlı burun boyası, ince yörünge halkası, kapsül bölmeler | seramik karo (`ceramic`) |
| Korsan | asimetrik: üstte öne taşan silah kolu, altta geride motor kolu, ısırıklar | karışık; bazı köşeler çıplak | kaynaklı hurda levhaları, yamalar, mahmuzlar, titrek uyarı lambaları | çelik levha, yamalı (`plate`) |
| Orun | buruna açılan hilal, iki boynuz | yalnız yuvarlak | yapraklar, nabız atan keseler, süzülen sporlar, kristal uçlu boynuz | canlı kabuk (`organic`) |
| Kül | ok ucu, kırlangıç kuyruk; büyük gemide boyuna yarık | dik üçgen + üçgen uç | gövdede kor çatlağı (turuncu ışık sızan yarıklar), bazalt dikenler, obsidyen bıçak | kabuk/taş (`organic`) |
| Sayıcılar | köprülerle bağlı küp kümesi | yok (düz kare) | kare içinde kırmızı çizgi, kare çerçeve, sayan kırmızı hücreler, tarama çizgisi | seramik karo (`ceramic`), açık zemin + siyah levha |

### Parça örnekleri (aynı işlev, ırka göre biçim)

| Irk | Kalkan | Füze | Köprü | Kargo | Taret kafası |
|---|---|---|---|---|---|
| Kehribar | altıgen yayıcı | dört tüp | köşeli cam | dört sandık | sekizgen + frenli ikiz namlu |
| Mavi | halka içinde kubbe | üç kapsül tüp | damla kanopi | iki kapsül tank | kubbe + ışıklı ray |
| Korsan | hurda çanak, kondansatörler | beş farklı roket | mazgallı zırhlı kule | ağ altında yığın | eğri kafa + boyu farklı çifte namlu |
| Orun | beş yapraklı çiçek | tohum keseleri | göz | zar içinde keseler | kabuk + kristal uçlu boynuz |
| Kül | üç pençe, kor | iki kor kıymığı | kama, kor yarıkları | altıgen taş gözler | kama + kor ağzı |
| Sayıcılar | kare içinde baklava | sekiz gözlü kutu | vizör çizgisi | küp ızgarası | kare + kılçıklı iğne |

Her ırkta **işlev biçimden okunur** (renk körü kuralı): reaktör yuvarlak çekirdek, motor meme, silah namlu, kalkan kubbe/yayıcı,
kargo kutu/kese. Irk biçimi değişir, işlev işareti kalır.

## 3. Renkler

### 3.1 Taraf rengi (harita, işaret, bayrak)

Kaynak `game/data/galaxy.json` `factions[].color`:

| Taraf | Renk |
|---|---|
| `republic_a` Mavi Birlik | `#4a90d9` |
| `republic_b` Kehribar Cumhuriyeti | `#e0a23a` |
| `minor_league` Serbest Liman Birliği | `#3aa88a` |
| `minor_guild` Derin Maden Loncası | `#9a6ae0` |
| `pirates` Korsanlar | `#c0392b` |
| `ash` Kül | `#c05a8a` |
| `tally` Sayıcılar | `#c9ccd6` |
| `none` Sahipsiz | `#8a8a8a` |

### 3.2 Gövde paleti (kaplama, güverte, şerit)

Kaynak: `game/scripts/ShipView.cs` `TilePalette` (oyunun kare kare gövdeyi boyadığı renkler). Çizimde bu tonlara yakın kal.

| Görünüm | Dış kaplama | İkinci kaplama | İç güverte | Şerit / vurgu |
|---|---|---|---|---|
| `kehribar` (varsayılan) | `#6b635c` | `#5c544f` | `#80786e` | `#eb8529` |
| `mavi` | `#bdbfc2` | `#a8adb2` | `#d6dbe0` | `#4a8fd9` |
| `korsan` | `#453b36` | `#362e2b` | `#5c4c45` | `#c73d2e` |
| `orun` | `#33756b` | `#29615c` | `#4c9485` | `#9973d9` |
| `kul` | `#4a454a` | `#383338` | `#615961` | `#d96699` |
| `orgu` | `#e0e0d9` | `#1a1a1f` | `#111114` | `#e03b2e` |
| `kor` | `#382e29` | `#2b2421` | `#544233` | `#ff9929` |
| `yolcu` | `#ccd6e6` | `#b2bfd4` | `#e6edf7` | `#4cccf2` |
| `filiz` | `#4c7542` | `#3d6138` | `#6b9457` | `#bfff80` |
| `sur` | `#9e8c6b` | `#8a785c` | `#b8a680` | `#ffd159` |
| `gri` | `#57575e` | `#45454c` | `#706e75` | `#bf9eb8` |

### 3.3 Kehribar ve Mavi boya alanları (stil rehberi v2)

Kaynak `docs/stil-rehberi.md`. Gemide 3 boya alanı: boya 1 şerit, boya 2 burun/köprü, boya 3 küçük vurgu.

| | Kehribar | Mavi |
|---|---|---|
| Boya 1 | `#e0a23a` | `#4a90d9` |
| Boya 2 | `#5a3a2a` | `#e8e4da` |
| Şerit | `#efe6d2` | `#1f3f66` |

### 3.4 Ortak roller (bütün ırklar)

Kaynak `docs/stil-rehberi.md` bölüm 3. İşlev renkleri; ırk tonuna karışabilir ama ayırt edilir kalmalı:

| Rol | Renk |
|---|---|
| Mürekkep (iç çizgi) | `#1e1a17` |
| Panel çizgisi | `#4a423a` |
| Reaktör / ışığı | `#7f9a3a` / `#d8ff7a` |
| Silah | `#b5473a` |
| Kalkan / ışığı | `#3f93a8` / `#9ff0ff` |
| Kargo / koyu | `#8c6a45` / `#6b4f33` |
| Madencilik / ışığı | `#7b52b0` / `#e3b8ff` |
| Pencere ışığı | `#9fd8ff` |

### 3.5 Arayüz rengi

Kullanıcı kararı (15.12, `CLAUDE.md`): **kehribar (turuncu-sarı) menü istenmiyor.** Arayüz vurgu rengi soğuk mavi (`UiTheme.Accent`),
düğmeler ve panel çerçeveleri nötr. Kehribar yalnız uyarı (`UiTheme.Warn`) ve enerji (`UiTheme.Energy`) için. Arayüz çiziminde bu kurala uy.

## 4. Genel sanat yönü (bütün ırklar)

Kaynak: GDD kararları 211-224, 413-430 (`docs/GDD.md` bölüm 19).

- Sıcak, boyalı çizgi roman paleti; okunaklı, düz renk alanları + sert duraklı (cel) gölge şeritleri; yumuşak geçiş yalnız ışıkta.
- Ayrıntı orta: parça başına 1 tanınır biçim + 2-4 küçük ayrıntı.
- Işık oyundan gelir (yıldız yönü). Çizimde yönlü gölge yok.
- Kalın dış kontur oyunda gölgelendiriciyle eklenir.
- Portreler: yarım boy çizgi roman; insan ve insansı olmayan türler karışık; uzaylıların kendi ifade dili (2-3 ifade).
