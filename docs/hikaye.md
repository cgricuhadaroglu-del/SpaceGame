# Hikâye (anlatım özeti)

Bu belge oyunun hikâyesini **bugünkü veriden** anlatır. Uydurma yok: her ad, kimlik ve sayı
`game/data/story/*.json`, `game/locale/strings.csv` ve `src/Uzay.Sim/World/` kodundan alındı (16.12, main 8ad11b1b).

- Adım adım tam tablo (73 ana adım, 45 yan yay, konuşanlar, rol eşyası kilitleri, Hane bölümleri, ırk kartları):
  **`docs/hikaye-veri.md`** (otomatik üretilir: `python3 tools/astra/hikaye.py`).
- Oyun tasarımındaki yeri: `docs/GDD.md` bölüm 12.

---

## 0. Astra için 5 kural (önce bunu oku)

1. **Hikâye metnini JSON'da ya da `strings.csv`'de elle DEĞİŞTİRME.** Tek kaynak `tools/storygen/` (Python).
   Değiştirmek gerekirse: ilgili `.py` dosyasını düzenle → `python3 tools/storygen/gen.py .` → `python3 tools/astra/hikaye.py` → `dotnet test Uzay.sln`.
   `gen.py` şunları yeniden yazar: `game/data/story/main.json`, `side.json`, `techweb.json` ve `strings.csv` içindeki `MS_`, `ARC_`, `TW_`, `CODEX_LORE_` satırları.
2. **Hikâyeye Çağrı'nın açık isteği olmadan dokunma.** Astra'nın hikâyedeki asıl işi GÖRSEL: portreler (`portrait_<who>_<expr>`), kalıntı/yazıt/kapı görselleri, ansiklopedi kartı resimleri. Liste bölüm 9.
3. **Her ana adımda savaşsız bir yol vardır.** Testler bunu denetler (`tests/Uzay.Sim.Tests/MainStoryTests.cs`). Yeni adım yazılırsa en az bir yol `role` değeri `combat` olmayan bir yol olmalı.
4. **Yan hikâyede birinci kural: TEKRAR YOK** (Çağrı'nın kuralı). `gen.py` aynı ya da %80 benzer satırı reddeder.
5. **Adım kimliklerini değiştirme.** Kod bazı kimlikleri adıyla arar: `m4_choice` (`MainStory.FinalReady`), `c4_betrayal` (gri ekran: `game/scripts/MainGfx.cs`, `game/scripts/Gfx.cs`), bayraklar `nehir_met`, `nehir_reached`, `nehir_love` (`MainStory.EpilogueKeys`).

---

## 1. Tek cümlede

Kırk yıldır hiç susmamış bir kapı dokuz saniye susar, içinden ölü bir kurye ve elde sıcak duran kara bir taş düşer;
kaptan, taşın kapıları kilitleyen sekiz parçalı bir anahtarın parçası olduğunu, kapıların aslında bir "çit" olduğunu
ve çitin öbür yanında **Kül**ün beklediğini öğrenir. Sonunda Sessiz Kapı'nın önünde karar verir: **mühürle, Orun'a ver ya da aç**.

## 2. Dünya ve taraflar

| Taraf | Kim | Oyundaki yeri |
|---|---|---|
| **Ennari** | Kapıları yapan kadim halk. Sekiz Hane'ye bölünmüştü. | Kalıntılar, yazıtlar, kasalar. Ennari'nin bir kısmı kapılara dönüştü (Bekçiler), bir kısmı kapıların arasındaki yere geçip "sıcaklık yiyen bir şeye" dönüştü (Kül). |
| **Bekçiler** | Kapıya dönüşmüş Ennari. Her kapı muhafızı "birisi". | Perde 4'te konuşurlar (`m4_wardens`). Son Bekçi Sessiz Kapı'nın son muhafızı (`m4_lastkeeper`). |
| **Kül** | Çitin öbür yanı. Gölge gemiler. | Kapalı güç (`FactionKind.Closed`, `World/Elders.cs`): yanaşma, pazar, itibar yok; düşman. |
| **Kehribar Cumhuriyeti** | Sanayi, dökümhane. Komutan **Vela**. | `republic_b` (kodda). |
| **Mavi Birlik** | Düzen, karantina, arşiv. Komutan **Noor**. | `republic_a` (kodda). |
| **Orun** | Çanla konuşan bahçıvan halk. Elçi **Dört Çan**. | Taşın ne olduğunu bilir. Bir son onlara anahtarı verir. |
| **Sayıcılar** | Siyah-beyaz küplerden makine ırkı; yalnız kesin sayılara cevap verir. Adlı birim **Bir**. | Kodda stil id `orgu`. Anahtarı "doksan bir bin yıldır" sayıyorlar (`m3_tally`). |
| **Serbest tayfalar** | Korsanlar. Lider **Kuzgun**. | Perde 1-2'nin baş belası, Perde 4'te dost ya da düşman. |
| **Boş Ana** | Gerçek kötü. Görünmez. | Gri kredilerle taşları satın alan, Lem'e "gri ellerini", Usta'ya öksürüğünü veren şey (`MS_C4_BETRAYAL_SAY3`). Bekçiler kapıları onu uyutmak için kapattı. |

Irk kartlarının tam metni: `docs/hikaye-veri.md` bölüm 7. Görsel dil: `docs/astra/irk-dilleri.md`.

## 3. Karakterler (portre kimliği = `who`)

| who | Kim | Rol |
|---|---|---|
| `usta` | Usta. Başlangıç istasyonunun yaşlı hurdacısı, kahve tutkunu. | Akıl hocası. Perde 2'de Kuzgun kaçırır. Perde 3'ten sonra "gri öksürük" (Boş Ana'nın izi). Son sözü hep: "eve gel, kahve ocakta". |
| `nehir` | Nehir. Ölü kurye pilotu Tarık'ın kız kardeşi. | Yoldaş (bkz. bölüm 5). Sondan bir önceki adımda ihanet eder. |
| `whisper` | Telsizdeki fısıltı. | Baştan beri Kül'den biri (`m3_reveal`: "benim sesimi giymiş"). İfadeleri: static, warm, hunger, song, keeper. |
| `kuzgun` | Kuzgun, korsan lideri. | Taşı ister, Usta'yı kaçırır (`m2_empty`). Oyuncu onu bağışlar ya da hapse yollar (`m2_raven`). |
| `vela` | Vela, Kehribar komutanı. | Parçaları silah olarak ister. |
| `noor` | Noor, Mavi Birlik komutanı. | Parçaların gömülmesini ister. |
| `dort_can` | Dört Çan, Orun elçisi. | Taşın anlamını açıklar; "teşekkürsüz armağan" geleneği. |
| `tally` / `one` | Sayıcılar / adlı birim Bir. | "SAYIM KABUL EDİLDİ." Bir, sayı olmayan şeyleri saymaya başlar (`m4_tally_one`). |
| `lem` | Lem Sarıcı, Mavi Birlik arşivcisi. | Gri kredilerin izi ona çıkar (`m3_broker`): anahtarı Kül için satın alan iç adam. |
| `debt`, `carrier`, `choir`, `slow` | Uzaylı zincirlerin konuşanları. | Bölüm 7. |
| `narrator` | Anlatıcı. | Portresiz. Perde başlıkları ve epigraflar. |

Her `who` + `expr` çifti bir portre görseli ister. Tam liste ve satır sayıları: `docs/hikaye-veri.md` bölüm 5.

## 4. Ana yay: 4 perde, 73 adım

Ana yay `game/data/story/main.json`, kimlik `main`. Perde başında anlatıcı perde adını ve epigrafı söyler.

### Perde 1: Kırpışan Kapı (13 adım)
> "Kırk yıl boyunca kapılar hiç susmadı. Biz de onları dinlemeyi unuttuk." — Tamay Ersoy'un iskele defterinden

Kapı dokuz saniye susar. Kurye **Sabır**'ın enkazı: ölü pilot, son kayıt "Kapıları kapatıyorlar. Hepsini.", kilitli kutuda sıcak kara taş (`m1_signal`).
Korsan izciler gelir (`m1_crows`), Nehir abisinin peşinden gemiye biner (`c1_body`). Usta'nın masasında ilk seçim: taşı
Kehribar'a, Mavi Birlik'e söyle ya da sır tut (`m1_table` → `m1_job_amber` / `m1_job_azure` / `m1_job_secret`).
Gri toz, kristal sonda, taşın Bekçi yazısına uğuldaması: "Bir kapıya sekiz anahtar." Perde, Kuzgun'un ağına girip
Sabır'ın kapının **içinden** geçtiğini öğrenmekle biter (`m1_net`, çağ 2 açılır).

### Perde 2: Kül Tozu (17 adım)
> "Toz kapıdan girmez. Toz, kapıyı açık bırakanın cebinde gelir." — Mavi Birlik karantina yönergesi, birinci madde

Gri tozla kaplı ölü konvoy (`m2_convoy`), Kül gölgeleri (`m2_shades`). Usta'nın masası boş: Kuzgun onu kaçırmış (`m2_empty`).
Orun elçisi çanla bir soru sorar; cevabın şekli önemlidir (`m2_answer`: sessizlik / şarkı / armağan). Kırık yağmuru,
Nehir'in kendini motor için feda etmeye kalkması (`c2_shield`), Tarık'ın mavi yıldıza gömülmesi (`c2_grave`).
Usta kurtarılır (`m2_rescue`), Kuzgun'un kaderi seçilir (`m2_raven`: bağışla / hapse), gri kredilerin seri numarasında
sekiz noktalı halka bulunur (`m2_ledger`, çağ 3).

### Perde 3: Bekçilerin Hizmetkârları (25 adım)
> "Biz bahçıvandık. Bahçe yanarken bahçıvan ne yapar? Sulamaya devam eder." — Orun çan yazıtı, dokuz yüzyıl çevrilmeden kaldı

Orun açıklar: kapı halkası yol değil **çit**; anahtar sekize bölündü ki kimse açamasın; parçalar yer değiştiriyor, çit inceliyor (`m3_chime`).
Bekçi kasası: "Biz Ennari idik…" (`m3_vault`, arkeoloji kiti hızlandırır). Sayıcılar ile temas (`m3_tally`). Sınırda
Kehribar ve Mavi karşı karşıya; büyük seçim **Vela / Noor / birleştir** (`m3_spark` → `m3_after_vela` / `m3_after_noor` / `m3_after_unite`, çağ 4).
Tek bir Kül gölgesiyle konuşma (`m3_parley`), Gri Haberci (`m3_herald`), kasanın rüyası ve **Boş Ana**'nın ilk anılışı (`m3_dream`).
Usta gerçeği duyar ve öksürmeye başlar (`m3_reveal`), Nehir'in saçında gri bir tutam (`c3_grey`), Lem Sarıcı yakalanır (`m3_broker`).
Perde sekiz parçayı yazıt ve kalıntı okuyarak tamamlamakla biter (`m3_pieces`).

### Perde 4: Sessiz Kapı (18 adım)
> "Her kapı birisi. Her geçiş bir yük. Ödemeyen kimse kalmadı." — Hafıza Hanesi, son kayıt

Toplanma (`m4_muster`, çağ 5), benzemezler meclisi (`m4_council`: tut / arşivle / eve gönder), Kuzgun'un dönüşü
(bağışlandıysa dost `m4_raven_spared`, hapisteyse düşman `m4_raven_jailed`; `ifFlag` ile biri çalışır),
üç kapı muhafızı (`m4_wardens`), Lem'in son isteği (`m4_broker`), Bir'e ad vermek (`m4_tally_one`), kapı fırtınası (`m4_storm`),
son sakin gece (`m4_lastnight`, `c4_half`). Sonra kodla işleyen bölüm: uyanış (`m4_wake`), Orun'un uyarısı (`m4_orun`),
Kül izi (`m4_trace`), **Son Bekçi** (`m4_lastkeeper`: yen, Hane kronikleriyle konuş ya da başka yol), **ihanet** (`c4_betrayal`)
ve **son karar** (`m4_choice`).

## 5. Yoldaş Nehir

Kaynak: `tools/storygen/companion.py`. 13 adım, adları `c1_` … `c4_` ile başlar.

- İki sayaç: **bağ** (`bond`, 0-4, ortak anlar) ve **umut** (`hope`, 0-3, bozulmaya müdahale). `MainStoryState.Counters` içinde.
- Bozulma yavaştır: üç saatlik kayıp nöbet (`c3_hours`), gri tutam (`c3_grey`), dümende ölü yıldıza dönüş (`c4_route`).
- `c3_shore` seçimi: `love` (bağ +1, `nehir_love`), `friend` (bağ +1), `far`.
- **İhanet sondan bir önceki adımda** (`c4_betrayal`): Nehir mekik ve anahtarla Sessiz Kapı'yı açıyor; telsizde Boş Ana onun ağzından konuşuyor.
  Seçimler: `reach` (yalnız **bağ ≥ 3 ve umut ≥ 2** ise: `requires: "bond:3&hope:2"`; Nehir kurtulur), `talk` (umut +1), `go`.
- Nehir'in kaderi son ekranda (`MainStory.EpilogueKeys`):

| Durum | Son söz anahtarı |
|---|---|
| Uzandın (`nehir_reached`) + `nehir_love` | `MS_EPILOGUE_NEHIR_REACHED_LOVE` |
| Uzandın (`nehir_reached`) | `MS_EPILOGUE_NEHIR_REACHED` |
| Uzanmadın, son = mühür, umut ≥ 2 | `MS_EPILOGUE_NEHIR_SILENT` |
| Uzanmadın, son = mühür, umut < 2 | `MS_EPILOGUE_NEHIR_SEALED` |
| Uzanmadın, son = Orun | `MS_EPILOGUE_NEHIR_FORGOT` |
| Uzanmadın, son = aç | `MS_EPILOGUE_NEHIR_THROUGH` |

## 6. Üç son (`src/Uzay.Sim/World/Story.cs`)

Karar yalnız Son Bekçi aşıldıktan sonra verilebilir (`MainStory.FinalReady`: ana yay `m4_choice` adımına gelmiş olmalı)
ve yalnız Sessiz Kapı sisteminde (`Lore.SilentSystem`).

| Son | Kimlik | Koşul / işleyiş | Metin özeti (`ENDING_*_TEXT`) |
|---|---|---|---|
| **Mühür** | `seal` | Ambarda en az `Story.SealShards` = 10 `void_shard` (boşluk kırığı). | Kırıklar kararır, halka durur, Kül izleri solar; kapı "büyük, sessiz, kapalı" kalır. |
| **Bekçiler** | `orun` | Her zaman seçilebilir. Orun itibarı +30. | Orun diziyi kopyalar, kapının yanına iki gemi koyar: "Artık biz tutarız." |
| **Öbür yüz** | `open` | Hemen bitmez: `Story.HoldTime` = 90 sn kapının `HoldRange` = 120 birim yakınında hayatta kal; Kül dalgaları gelir. Çıkarsan tutma bozulur. | Gölgeler dağılır; kapının ötesinde haritada olmayan bir sistem, kıpırtısız gemiler. "Yol açık. İki yönde de." |

Son ekranına seçimlere göre son söz satırları eklenir (`MainStory.EpilogueKeys`): `told_amber`, `told_azure`, `kept_secret`,
`kuzgun_spared`, `kuzgun_jailed`, `gave_vela`, `warned_noor`, `united`, `plan_hold`, `plan_archive`, `plan_home`, `one_named`,
`lem_released`, `lem_tried`; 5+ yan yay bitirildiyse `MS_EPILOGUE_WANDERER`; her zaman `MS_EPILOGUE_HOLLOW` (Boş Ana: serbest oyuna kapı)
ve `MS_EPILOGUE_USTA`. Son ekranından sonra oyun **serbest oyun** olarak sürer.

## 7. Yan yaylar (45)

Kaynak `game/data/story/side.json`; yazıldıkları dosyalar `tools/storygen/side_arcs.py`, `ancient_arcs.py`, `alien_arcs.py`, `tales.py`, `tales2.py`, `aftermath.py`.

| Tür | Sayı | Ne |
|---|---|---|
| `side` | 10 | Bölge hikâyeleri (grev, okul, derin kuyu, kaçak asker, deniz feneri, gümrük, son kargo…). Seçimli, itibar/kredi ödüllü. |
| `ancient` | 5 | **Kadim zincirler** (çağ 3-4, belirli bir Hane bölgesinde). 7 adım, sonunda boss ve **benzersiz gemi**. |
| `alien` | 5 | Uzaylı zincirler: Tuz Korosu, Borç Bekçileri, Yavaş Olan, Ölüleri Taşıyanlar, Bir Sayım Hatası. |
| `tale` | 24 | Kısa elle yazılmış yol hikâyeleri (Fenerci vb.); bir kısmı ana yay bittikten sonra (`afterMain`). |
| `epilogue` | 1 | **Gri İz** (`hollow_trail`, 9 adım): ana yay bitince; Sayıcılar kapıların ötesinden gelen bir sinyali sayıyor. |

### Kadim zincirler ve ödülleri

| Zincir | Ad | Hane | Çağ | Son ödül |
|---|---|---|---|---|
| `anc_forge` | Soğuk Ocak | forge | 3 | gemi `unique_kor`, parça `kor_cannon`, unvan `ember_keeper`, araştırma 40 |
| `anc_passage` | Son Liman | passage | 3 | gemi `unique_yolcu`, parça `skip_drive`, unvan `wayfarer`, araştırma 40 |
| `anc_garden` | Nefes Alan Enkaz | garden | 3 | gemi `unique_filiz`, parça `living_hull`, unvan `gardener`, araştırma 40 |
| `anc_wall` | Titreyen Kuleler | wall | 4 | gemi `unique_sur`, parça `shield_projector`, unvan `rampart`, araştırma 50 |
| `anc_shadow` | Gri Kabuk | shadow | 4 | gemi `unique_gri_kabuk`, parça `dust_cloak`, unvan `grey_pact`, araştırma 50 |

Bu benzersiz gemilerin görünüşü `kor`, `yolcu`, `filiz`, `sur`, `gri` stilleridir (`docs/astra/irk-dilleri.md`).

## 8. Sekiz Hane ve rol eşyası

- **Sekiz Hane** (`src/Uzay.Sim/World/KeeperHouses.cs`): `song` Ses, `road` Yol, `garden` Bahçe, `forge` Ocak, `passage` Göç,
  `shadow` Gölge, `wall` Sur, `memory` Hafıza. Galaksi merkezden 8 açı dilimine bölünür (tohuma göre döner); her dilim bir Hane'nin bölgesi.
  O bölgede kalıntı ya da yazıt okununca o Hane'nin kroniğinden sıradaki bölüm açılır (Hane başına `Chapters` = 4, ansiklopedide `lore:house_<h>_<n>`).
  Dört bölüm bitince "tam kayıt" kartı ve `CompleteResearch` = 25 araştırma. Bölüm adları: `docs/hikaye-veri.md` bölüm 6.
- **Rol eşyası**: bazı yollar bir eşya ister (`alts[].gear`). Eşya yoksa o yol sayılmaz, başka yol seçilir (`MainStory.Check`).
  Bugünkü kullanım: `xeno` 9 yol, `archaeology` 8, `probe` 5, `lab` 2, `drill_heavy` 1 (tam liste `docs/hikaye-veri.md` bölüm 4).
  Eşya etiketleri parçalardan gelir (`src/Uzay.Sim/World/Round36.cs`, `RoleGear`). Böylece her rol (keşif, savaş, sanayi, ticaret, kaçış, diplomasi) oyunu bitirebilir.

## 9. Astra'nın hikâye için yapacağı görsel işler (adım adım)

Her madde tek iş; sözleşme `docs/astra/gorsel-sozlesmesi.md`, prompt `docs/astra/promptlar.md`, adım düzeni `docs/astra/adimlar.md`.

1. **Portreler.** `docs/hikaye-veri.md` bölüm 5'teki her `who` + `expr` için bir dosya: `portrait_<who>_<expr>@2x.png`, 512×640.
   Sıra önerisi: `nehir` (5), `usta` (3), `whisper` (5), `dort_can` (3), `noor` (3), `vela` (3), `kuzgun` (3), sonra uzaylılar.
   Bugün bu portreler kodla çiziliyor; dosyayı okuyan yükleyici henüz YOK (`docs/astra/gorsel-sozlesmesi.md` bölüm 5'teki kalıpla yazılır).
2. **Karakter tutarlılığı.** Aynı karakterin bütün ifadeleri aynı yüz, aynı kıyafet, aynı ışık. Önce `calm` (ya da ilk ifade) çizilir, Çağrı onaylar, sonra diğerleri ondan türetilir.
3. **Gri iz kuralı.** Boş Ana'nın dokunduğu şeyler (Nehir'in saçı Perde 3 sonrası, Lem'in elleri, gri krediler) **renksiz gri**; parlak değil, toz gibi. Boş Ana'nın kendisi **çizilmez** (görünmez kötü).
4. **Kül** gemileri ve gölgeleri: Kül ırk dili (`docs/astra/irk-dilleri.md`), kor çatlakları.
5. Kalıntı, yazıt, kasa, Sessiz Kapı görselleri: bugün kodla çiziliyor (`WorldDecor.DrawRuin`, dosya `game/scripts/WorldDecorLore.cs`, vb.); dosya yolu ve boyutu `docs/astra/gorsel-sozlesmesi.md` bölüm 4.

## 10. Doğrulanmadı / bilinmeyenler

- Oyunun bu hikâyeyle baştan sona oynanış süresi ölçülmedi (eski tahmin ana yay ~30 sa; ölçüm yok).
- Hikâye metinlerinin İngilizcesi var (`en` sütunu) ama yerelleştirme denetimi yapılmadı.
- Adım kimliğini değiştirmeden önce her zaman `grep -rn "<kimlik>" game/scripts src tests` çalıştır; kimliği adıyla arayan başka kod olabilir.
