# Uzay (aday ad: Kadim Kapılar): Oyun Tasarım Belgesi

Sürüm: 16.12.2026, kod **v0.72** ile eşlendi. Bu belge depodaki **tam** tasarım belgesidir: her mekaniğin ne olduğu, neden öyle
olduğu (karar numarası), kodda bugün ne durumda olduğu ve kodun nerede olduğu.

Kaynaklar: oyunun kodu ve verisi (`src/Uzay.Sim`, `game/data`), tur notları (`docs/kalan-mvp.md`, `docs/karar-kapsama.md`,
`docs/mvp1-galaksi.md`, `docs/irk-gemileri.md`, `docs/cephanelik.md`, `docs/ic-duzen.md`, `docs/atolye-v2.md`, `docs/gemi-geometrisi.md`),
proje belleğindeki karar kaydı (Q1-Q565, C1-C13) ve özgün GDD Claude Doc'u (https://claude.ai/artifact/RYjrd3L4viEivBHn266RqB, "Karar kaydı" sekmesi).

**İşaretler:** "Karar N" = tasarım soru-cevap turundaki karar. **Kodda:** bugünkü durum. Bir sayı tur notundan alındıysa ve kodda
yeniden sayılmadıysa yanında *(not)* yazar; kodda/veride sayılanlar işaretsizdir.

Mimari: `docs/mimari.md`. Görsel kuralları: `docs/astra-kurallari.md`.

---

## 1. Oyunun özü

- **Tür:** yukarıdan bakışlı (top-down) 2B uzay oyunu, **duraklatmalı gerçek zaman** (karar 2, 96, 97). Tek oyunculu.
- **Platform:** Steam PC, Windows (karar 210); klavye + fare, tuşlar tamamen atanabilir, kumanda yok (karar 122, 382, 383).
- **Fantezi:** "kaptandan amirale": tek gemiyle başlarsın; filo, üsler, koloniler ve sonunda kendi cumhuriyetinle güç merkezi olursun (karar 30, 32, 480, 565).
- **Sütunlar:**
  1. Kare kare **gemi tasarımı** (Cosmoteer'den ders alan, ama kendi kuralları olan atölye).
  2. **Büyük ölçekli, okunaklı savaş** (karar 516: "vay be anı = dev filo savaşı").
  3. **Keşif ve kadim gizem**: kapılarla bağlı üretilmiş galaksi, kadim ırklar, Sessiz Kapı.
  4. **Ekonomi orta ağırlıkta** (karar 494): madencilik, ticaret, sözleşmeler, üretim zinciri.
- **Ton:** ciddi, sade ve kuru metin; tuhaflık görselde ve atmosferde; mizah az ve ince (karar 101, 176, 371). Kullanıcı yönü: "Diablo atmosferi + Warhammer katmanlı lore, kopya yok".
- **Sonsuz oyun:** ana hikâye ve final var, final sonrası oyun sürer (karar 7, 98, 99, 201).

## 2. Oyuncu döngüsü

### 2.1 İlk saat (karar 173, 515; v0.72 düzeltmeleri)
1. Yeni oyun ekranı: tohum (seed), galaksi boyutu (40 / 100 / 200 sistem, `PauseMenu.Sizes`), yoğunluk, zorluk, senaryo (karar 153, 354).
2. Senaryo (karar 154, 339; `game/data/economy.json` `scenarios`): **Genç pilot** (hafif kaşif, rehberli ilk görev), **Tüccar** (ağır yük gemisi, yiyecek, imzalı teslimat),
   **Madenci** (maden gemisi, az para), **Paralı asker** (devriye korveti, itibar, korsan avı).
3. Rehberli açılış (karar 52, 298, 400): NPC rehber (Derya Tan *(not)*), bağlamsal ipuçları (`World/Tips.cs`, `World/Tutorial.cs`).
4. Yumuşak başlangıç (`SoftStart` in `World/Round26.cs`): 1. çağda başlangıç sistemi ve komşusuna akın yok; korumalı bölgede tek başıboş korsan (`SoftStart.MaxPirates`), kamp büyüklüğü çağa bağlı (`Camps.EraCap`).
5. Döngü: uç → kaz / ticaret yap / sözleşme al → kredi → atölyede gemiyi büyüt → daha tehlikeli bölgeler.

### 2.2 Orta oyun
Filo kurma, subaylar, araştırma çağları, üs ağı ve koloniler, taraflarla ilişki, kadim zincirler.

### 2.3 Son oyun
Ana hikâyenin finali (Sessiz Kapı, 3 son), kendi cumhuriyetin, büyük savaşlar, kadim ırk sistemleri, oyun sonrası zincirler (Gri İz).

## 3. Zaman, kamera, uçuş

- **Sabit adım:** simülasyon 60 adım/sn (`SimClock`); hızlar 0,5x / 1x / 2x / 4x (`SimClock.AllowedSpeeds`). *(Karar 97 0,5x-10x diyordu; kod 4x'te durur.)* Duraklatma Boşluk; duraklatmada emir verilebilir.
- **Uçuş:** hafif atalet (karar 16): itki, ters itki, yanal kayma (W/S/A/D), dönme fareye doğru. Değerler `game/data/flight.json`, kural `Flight/FlightModel.cs`.
  Motor toparlanması (`Ship.SpoolTime/Throttle`, `Combat/Arsenal.cs`): ağır motorlar gaza geç gelir. Büyük gemi ağır hisseder (karar 506).
- **Kamera:** akıllı katmanlı zum (karar 61, 452): yakın (iç odalar, tayfa), orta, taktik (simge), harita. `game/scripts/CameraRig.cs`.
- **Yakıt:** kapılar ücretsiz; yalnız kapısız uzun atlamalar yakıt yer (karar 473-474; `World/Fuel.cs`).

## 4. Gemi tasarımı

### 4.1 Gövde
- Gövde **karelerden** oluşur. Hazır şablon gövdeler (`game/data/hulls/*.json`, 15 adet: `hull_drone` … `hull_dreadnought`) ve
  **kare kare özel gövde** (`Ships/CustomHull.cs`, karar C13): şablondan bağımsız, 4-520 kare, en çok 56×40, tek parça *(not: CLAUDE.md v0.47)*.
- `layout` simgeleri: `#` tam kare, `.` boş, `a`..`p` **biçimli kare** (kama `abcd`, üçgen `efgh`, pah `ijkl`, yuvarlak `mnop`; harf = yön, saat yönünde 90°) (`Ships/CellShapes.cs`).
  Biçimli kare ızgarada tam karedir (kendi canı), ama vuruş çokgene, can/kütle/fiyat alana, bağlantı dolu kenara göre hesaplanır.
- **Boyut sınıfı** (karar 65, 340): enerji + kütle bütçesi, tersane sınıfı ve tayfa gereksinimi sınırlar. Büyük parçalar en küçük gövde
  sınıfı ister (`PartDef.MinClass`, hata `BuildIssueCode.HullTooSmall`). Gemi ölçeği küçük dronlardan ~500 karelik dretnota (S-XXL).
- **Omurga:** ince boyun kareleri güçlenir (`DesignCells.Keel`).

### 4.2 Parçalar
- 185 parça (`game/data/parts`): silah 44, zırh 27, motor 30, yardımcı 23, taret 16, algılayıcı 11, kalkan 9, reaktör 9, kargo 6, maden lazeri 4, hangar 4, köprü 2.
- Kategoriler (`PartCategory`): Reactor, Engine, Weapon, Turret, Shield, Armor, Cargo, MiningLaser, Bridge, Scanner, Hangar, Utility (+ iç parçalar: koridor, kamara, ranza, kapı).
- **Kademe** T1-T5, araştırmayla açılır. **Varyantlar** (`game/data/variants.json`, karar C7): `<temel>@<varyant>` (hardened, light, longrange, overcharged, relic). İstasyonda dönüştürme (`PartRefit`).
- **Yerleşim:** serbest + soket (karar 19, 20, 467): parça merkezi float konum, `ShipBuilder.CheckPlacement` (destek: gövdeye bağlı olmalı; çakışma), mıknatıs (`PlacementSnapper`).
  Biçimli kareye yalnız aynı biçim ve yönde zırh konur.
- **Komşuluk** (karar C1): reaktöre değen silah daha hızlı dolar; radyatöre değen silah daha az, motora değen daha çok ısınır *(not)*.
- **Isı** (karar C4): gemi başına tek ısı barı; tavanda silahlar yavaşlar; radyatörler; aşırı yük (Ctrl+Y) atış hızı artar, ısı çok artar (`Heat` in `World/Round26.cs`).
- **Enerji** (karar 66): reaktör gücü silah/kalkan/motor arasında; savaşta E tuşuyla dağılım (`World/Power.cs`), kondansatörler (`Capacitors` in `World/Round32.cs`).

### 4.3 İç düzen ve tayfa (karar C11, C12)
- Gemi içinde **koridor, kamara, odalar**; tayfa koridorlardan yürüyerek mermi/enerji taşır (`Logistics` in `World/Round27.cs`). Yakın gemide tam simüle, uzak/kalabalıkta soyut (`SimLod`).
- **Hasar kontrolü:** yangın (komşuya sıçrar), gövde yırtılması (hava kaçar), tayfa onarır (`DamageControl`).
- Küçük gövde (30 kare altı) 2×2 kamara yerine 1×2 **ranza** (`bunk`, 3 tayfa) alır; tayfasız gövdeye (dron, kule) yalnız bakım koridoru (`World/InteriorFit.cs`, `Interior.HomeRule`).
- **Kapılar** simülasyonda (`World/Doors.cs`): oda başına yüz başına tek kapı.
- Adlı tayfa üyeleri ve roller (`Roster`, `CrewMember` in `World/Round33.cs`).

### 4.4 Atölye (tersane) (karar 90, 248, 282, 283, 423, 456, 457)
- Atölye = tersane (`Ships/Workbench.cs`): yanaşıkken açılır; her parça doğrudan konur, bedel "Onayla"da ödenir; sökülen parça depoya döner.
  Kum havuzu (F9): her yerde, ücretsiz, sınırsız (`Session.Sandbox`).
- Araçlar: gövde karesi (H), parça yerleştirme, alan seçimi, boyama, pano, döndür/çevir, ayna, kare hizası (G), "İç düzeni tamamla" (`EditorScreen.Furnish` (`game/scripts/EditorUi.cs`)).
- Canlı istatistik ve tasarım analizi (güç, itki, zırh, kalkan, ısı, komşuluk, mermi), geçersiz yerleşimde kırmızı + çözüm ipucu.
- **Test savaşı** (F6) ve **Arena** (başsız anında dövüş, rapor; `Arena` in `World/Round26.cs`); **düello klasörü** (`user://duels`, karar C9).
- Tasarım dosyası içe/dışa aktarma (karar 338), gemi kartı (karar 396), ad + boya + amblem (karar 370, `World/Livery.cs`).
- Tasarım siparişi ve lisans (karar C6): 3. çağdan cumhuriyet istasyonlarında.

### 4.5 Hazır gemiler
- 81 hazır gemi (`game/data/ships`). Irk gemileri: 6 ırk × 6 sınıf = 36 (`<ırk>_<sınıf>.json`; sınıf `hauler`, `corvette`, `frigate`, `cruiser`, `battleship`, `dreadnought`).
  Her biri `race`, `role`, `look` taşır; gemi kimin elinde olursa olsun kendi ırk görünümüyle çizilir.
- Seçim `World/RaceKit.cs`: devriye, akın, savunma; tersanede yalnız sistem sahibinin ırk gemileri.
- 5 benzersiz gemi (`unique_kor`, `unique_yolcu`, `unique_filiz`, `unique_sur`, `unique_gri_kabuk`): kadim zincir ödülleri.

## 5. Savaş

### 5.1 Temel (karar 17, 18, 60, 346, 347, 348)
- Kendi gemini doğrudan uçurursun; filoya grup emri (kontrol grupları, 5 diziliş). Tam RTS mikrosu yok.
- Nişan otomatik + elle hedef + alt sistem hedefleme (T).
- Hasar sırası **kalkan → zırh → gövde**, silah türüne göre çarpanlar (`vsShield`, `vsArmor`, `vsHull` alanları, `Combat/Arsenal.cs`).

### 5.2 Silah aileleri (`docs/cephanelik.md`)
- Kinetik ve enerji ayrımı **kuraldır**: kinetik = dünyevi (geri tepme, kovan, duman, metal mermi, hale yok), enerji = atım (şarj, mercek parlaması, halka, geri tepme yok).
- Aileler: top, ağır top, gatling (dönen namlu `Ship.Spin`), keskin nişancı, ray, saçma, lazer, darbe (`Ship.BurstShots`), ark, plazma, alev atıcı, mızrak/ışın, füze, salvo, silo, nokta savunma, torpido.
- Silah alanları veride: `spinUp`, `burst`, `burstPause`, `jitter`, `rangeDamage`, `shotLoad`, `spool`. Hasar/sn, ısı ve ikmal `PartDef.SustainedRate` ile.
- Mühimmat: mermi ikmali, saha ikmali (`FieldSupply`), füze türleri (`Missiles`), ateş modları (`FireModes`), yetenekler 1-4 (yaylım, kalkan duvarı, kaçınma, aşırı sürüş).

### 5.3 Zırh ve motor teknolojileri
- Malzeme zırhı: kompozit, seramik, yoğun, kristal (kalkana dönüşür), canlı (`kineticResist`, `energyResist`).
- Motor teknolojileri: darbe, iyon, nükleer, plazma, füzyon, meşale, karşımadde, kütleçekim (`EngineFx` etiketleri).

### 5.4 Kare kare hasar ve ölüm (`Combat/HullCells.cs`, `docs/savas-cekirdegi.md`)
- **Ayrı gövde havuzu yok:** gövde canı karelerin toplam canıdır. Vuruş en yakın açık kareye (`HullDamage.Apply`); patlayıcı çevre karelere de yayılır.
- Ölüm (`HullDamage.Fate`): çekirdek (köprü altı kareler) tümden koparsa, kalan kare oranı %10 altına inerse ya da can biterse.
- Köprüden kopan parça **enkaz** olur (`HullPiece`, `sim.Chunks`); karelerinin yarısını yitiren parça gider.
- Silahsız + motorsuz korsan etkisiz kalır (`HullDamage.Helpless`) ve ele geçirilebilir.

### 5.5 Ele geçirme, kaçış, sonrası
- Korsan gövdesi %25 altında etkisiz kalır → ele geçirme, fidye, esir; filoya katılır (karar 118-120, 408, 409; `World/Prize.cs`).
- Geri çekilme emri, hasar kalır, moral düşer (karar 316, 317).
- Savaş sonrası kısa özet (karar 390, `BattleCard.cs`).
- Uzak savaş hesaplı çözülür, oraya atlanabilir (J) (karar 107, 108).

### 5.6 Büyük savaşlar
- Savaş ağaları ve cepheler (`World/Warbands.cs`, `Fronts`), korsan başkentleri, büyük filo savaşı ölçeği (`World/BigBattle.cs`, karar 463/468: ekranda 200+ gemi hedefi).
- Performans: 500 birim simülasyonu ~0,8 ms/kare *(not, v0.40)*; uzak gemiler seyrek düşünür (`SimLod`).

## 6. Filo ve komuta

- Filo gemileri otomatik görev yapar: kazı, koruma, ticaret, keşif, devriye (karar 14, 68, 323; `World/Fleet.cs`, `TaskGroups`).
- **Subaylar** (`World/Officers.cs`): Pilot, Topçu, Mühendis, Komutan; seviye, eğitim (`World/Training.cs`). Komuta zinciri ve yedek komutan (karar 465-466, `World/Command.cs`).
- Moral, bakım, maaş (karar 342-343): ödenmeyen maaş moral düşürür ve firara yol açar, isyan yok.
- Eşik otomasyonu (karar 345, `World/AutoRules.cs`): ambar dolunca sat, can eşiğinde dön. Kural editörü YOK (karar 464: sonraya).
- Kayıp otomatik gemi: bildirim + harita işareti (karar 324). Amiral gemisi istasyonda değişir (karar 133).
- Taktik katmanı (`World/Tactics.cs`), duruşlar (`Stances`), toplanma (V), geri çağırma (O), çekilme (M).

## 7. Ekonomi

- **Tek para** (kredi, karar 59). Fiyat yerel arz-talep + olaylar (karar 24, 495; `World/Economy.cs`, `PriceBook.cs`, `PriceTrend.cs`).
- **Mallar** (`economy.json`, 15): demir cevheri, kristal, yiyecek, alaşım, bakır cevheri, buz, gaz, su, yakıt, elektronik, makine, ilaç, kaçak mal, boşluk parçası, onarım kiti.
- **İstasyon arketipleri** (`galaxy.json`, 8): maden, dökümhane, çiftlik, ticaret, sınır karakolu, rafineri, fabrika, uzaylı (Orun). İstasyonlar ticaretle seviye atlar (1-4; `World/StationGrowth.cs`).
- **Madencilik** (karar 22, 365): lazer + parçacık toplama + kargo kararı; alan türleri demir kuşağı, kristal kümesi, buz alanı, gaz bulutu, boşluk alanı (`galaxy.json` `fieldTypes`). Sonra filo kazar.
- **Sözleşmeler** (`World/Contracts.cs`): teslimat, korsan avı, refakat, keşif taraması, saha işleri (baskın, sinyal, haritalama, kurtarma), tedarik. Etkin sözleşme sınırı çağla artar.
- **Yasa** (karar 143, 412; `World/Law.cs`): yasak mal + devriye taraması, aranma, ceza.
- **Enkaz ve ganimet** (karar 326, 330; `World/Salvage.cs`): düşen geminin kargosu uzayda kalır, korsan da alabilir.
- **Olaylar** (`economy.json` `events`, 12): kıtlık, bolluk, korsan baskını, imdat, konvoy, şenlik, savaş vergisi, zengin damar, sıkı denetim, sürüklenen tayfa, kapı kapanması, istasyon baskını.

## 8. Galaksi ve keşif

- **Üretim** (karar 6, 153, 354; `World/GalaxyGenerator.cs`): tohum + boyut + yoğunluk. Sistemler **atlama kapılarıyla** bağlı (karar 28); kapıları sahip güç açar/kapatır (`World/GateClosure.cs`).
- Sistem başına 3-8 gezegen (`galaxy.json` `planetsMin/Max`), 6 gezegen türü (kaya, buz, gaz, okyanus, lav, çöl), aylar (`World/Moons.cs`), 5 yıldız türü (sarı, turuncu, kırmızı, beyaz, mavi).
- **Kademeli keşif** (karar 27, 327): sis, söylenti, sinyal. Hızlı seyahat: keşfedilmiş kapılar arası rota (karar 184-185, 336), otopilot yok.
- **Tarama** (karar 364; `World/Scanning.cs`): sistem, gezegen, algılayıcı taraması; uzun menzil taraması (`LongScan`).
- **Tehlikeler** (karar 136, 314; `World/Hazards.cs`, `World/Nebulae.cs`): radyasyon, manyetik fırtına, bulutsu türleri (algılayıcı/hız/gizlenme etkisi).
- **Kadim yapılar:** kalıntılar ve kadim parçalar (karar 140, 357), kadim kapılar (`AncientGates`), Sekiz Ennari Hanesi kronikleri (`World/KeeperHouses.cs`), anomaliler (`Anomalies`), solucan delikleri (`Wormholes`).
- **Korsan yuvaları** ve kampları (`Camps`, `World/Round31.cs`), korsan başkentleri.
- **Yakın tam, uzak özet** simülasyon (karar 355): `Simulation.CurrentSystem` tam simüle, diğerleri özet.

## 9. Taraflar, ırklar, diplomasi

| Kimlik | Ad | Tür (`FactionKind`) | Görünüm |
|---|---|---|---|
| `republic_a` | Mavi Birlik | Republic | `mavi` |
| `republic_b` | Kehribar Cumhuriyeti | Republic | `kehribar` |
| `minor_league` | Serbest Liman Birliği (küçük) | Republic | `mavi` |
| `minor_guild` | Derin Maden Loncası (küçük) | Republic | `kehribar` |
| `pirates` | Korsanlar | Pirate | `korsan` |
| `ash` | Kül (kadim) | Closed | `kul` |
| `tally` | Sayıcılar (kadim, robot) | Republic | `orgu` |
| `none` | Sahipsiz | None | - |

- Uzaylı türler (`galaxy.json` `species`): **Orun** (ortak/ticaret, nadir bölgede uzaylı istasyonu) ve **Kül** (gizem/tehdit) (karar 36, 76).
- **Kül kapalı güçtür** (`World/Elders.cs`): yanaşma, pazar, itibar, tüccar yok; nöbetçileri düşman; haritada girilene kadar sahipsiz görünür.
- **Sayıcılar**: gemileri yalnız kendi tersanesinde, itibar 40 ile (`Elders.YardLocked`).
- **İtibar** güç başına + genel ün (karar 111-112; `World/Reputation.cs`), **aranma** (karar 144, 410), **casusluk** bilgi + sabotaj (karar 49, 358-359; `World/Espionage.cs`).
- İlişkiler zincirleme (karar 13, 41), geçiş izni, teknoloji alımı, ittifak (70 itibarda; karar 525, 530), haritada ilişki katmanı.
- Cumhuriyet gemisine saldırı cezalıdır, savaş açmaz (karar 486).
- Kadim ırk sistemleri galaksi kurulduktan sonra yerleşir (`GalaxyGenerator.PlaceElders`).

## 10. Kaptan, üs, koloni, cumhuriyet

- **Kaptan seviyesi** (`World/Captain.cs`, en çok 10): deneyim kariyer sayaçlarından; pasif bonus (karar 132).
- **Oyuncu üsleri** (karar 469-470, 513-516, 533-537; `BaseState` in `World/Round25.cs`): 2. çağdan, taranmış sistemde; roller ticaret/askerî/araştırma/madencilik; modüller (pazar, rafineri, laboratuvar, habitat, taret, hangar, tersane, depo); bağlı üs bonusu, vali, baskın uyarısı.
- **Koloniler** (karar 471, 518-520; `ColonyState`): kolonileşme teknolojisi, taranmış yaşanabilir gezegen, nüfus, gelir/araştırma/itibar, sorunlar (salgın, kıtlık, saldırı).
- **Kendi cumhuriyetin** (karar 521-523, 565): eşik (üsler + koloni + servet + itibar) → kuruluş töreni; politikalar (ticaret/askerî/bilim), destek filosu, karar olayları. İmparatorluk paneli (0 tuşu, `EmpirePanel.cs`).
- **Savunma kuleleri** (karar 183, 369): istasyon başına kuleler (`Towers`). İstasyon baskını: yakınsan savun, değilsen kendiliğinden çözülür (karar 116-117, 320; `World/Defense.cs`).
- **Maden karakolları** (`Outposts`, L tuşu).

## 11. Araştırma

- **Teknoloji** (`World/Research.cs`): 80 teknoloji, **5 çağ** (`MaxEra = 5`); çağdan çıkmak için çağın teknolojilerinden belli sayıda gerekir. Laboratuvar parçası ve üs araştırması puan verir. Kilit kaynakları görünür (karar 438).
- Bazı teknolojiler **rol eşyası** ya da itibar ister (araştırmacı eşyası başka türlü açılmayan araştırmayı açar).
- **Doktrin ağı** (`game/data/techweb.json`, `World/TechWeb.cs`): 7 dal (hat, refakat, taşıyıcı, destek, keşif, sanayi, komuta), 49 düğüm.
- **Tersine mühendislik** var *(karar 150 "yok" diyordu; kullanıcıya sorulmadan girdi, `docs/karar-kapsama.md`)*.
- Teknoloji ağacı ekranı F2 (`ResearchPanel.cs`).

## 12. Hikâye

Tam anlatım: **`docs/hikaye.md`** (perdeler, karakterler, yoldaş, sonlar, yan yaylar, Haneler). Adım adım tablo: `docs/hikaye-veri.md` (otomatik).

- **Ana hikâye** (`game/data/story/main.json`, 73 adım, 4 perde; `World/MainStory.cs`): kadim kapılar, Kül, Sessiz Kapı. Her ana adımın savaşsız yolu vardır (test denetler).
  Çağlar hikâyeyle açılır. Final kararı Son Bekçi aşılınca (`MainStory.FinalReady`).
- **Üç son** (karar 351): **Mühür** (kapı kapanır), **Bekçiler** (Orun kapıyı bekler), **Öbür yüz** (kapı açılır). Final sonrası oyun sürer.
- **Yoldaş Nehir**: bağ ve umut sayaçları, sondan bir önceki adımda ihanet, finalde kaderi seçimle belirlenir.
- **Yan hikâyeler** (`game/data/story/side.json`, 45 yay): 10 bölge hikâyesi, 5 kadim zincir (benzersiz gemi ödüllü), 5 uzaylı zincir (Koro, Borç Bekçisi, Yavaş Olan, Taşıyıcılar, Sayıcılar), 24 yol hikâyesi, 1 sonsöz.
  Kullanıcı kuralı: **yan hikâyede en kötü şey tekrardır.**
- Benzersiz olaylar (`World/Uniques.cs`, 35), takvim olayları (`World/Calendar.cs`, karar 360: katı süre yok), sinyaller, kurtarma görevleri (karar 329).
- **Kaynak:** hikâye verisi `tools/storygen/gen.py` ile üretilir (`main.json`, `side.json`, `techweb.json` ve `strings.csv` `MS_`/`ARC_`/`TW_` satırları). JSON'u elle düzenleme; üreticiyi değiştir.
- Ansiklopedi (kodeks, K): keşifle açılan kartlar (karar 121, 335, 460; `World/Codex.cs`, `CodexScreen.cs`).

## 13. Gemi kaybı (karar 328, 465)

Kaptan gemisi düşünce kapsül en yakın dost istasyona iner; yenileme bedeli ödenir, yetmezse bedava temel gemi; kargo ve bazı subaylar
kaybolabilir (kurtarma görevi). Art arda kayıpta kapsül başka sisteme iner (`ShipLoss.StreakWindow`, 180 sn). Kod `World/ShipLoss.cs`.

## 14. Zorluk, kayıt, miras

- **Zorluk** (karar 51, 334, 393; `World/Difficulty.cs`): Kolay / Normal / Zor hazır ayarları + özel çarpanlar. Dinamik zorluk yok.
- **Kayıt** (karar 34, 207, 344, 394): otomatik + elle yuva, döner yedekler; kapalıyken dünya durur, yüklemede özet (`World/Recap.cs`). Ayrıntı `docs/mimari.md` bölüm 7.
- **Demo** (karar 374-376): küçük sandbox, demo kaydı tam sürümde sürer (`World/DemoMode.cs`).
- **Miras** (karar 202, 352): yeni kariyer önceki kariyerlerin ününden küçük bonus alır (`World/Legacy.cs`, `user://legacy.json`). NG+ yok.
- **Hile konsolu** F8: kayıt hileli işaretlenir, başarım kapanır (karar 208).
- **Başarımlar:** 98 (`World/Achievements.cs`; Steam'e bağlanmadı, App ID yok).

## 15. Arayüz ve tuşlar

Varsayılan tuşlar (`game/scripts/Keybinds.cs`, hepsi atanabilir):

| Tuş | İş | Tuş | İş |
|---|---|---|---|
| W / S / A / D | itki / ters / yanal | Boşluk | duraklat |
| F | kazı | Tab | harita |
| Q | ateş modu | E | enerji dağılımı |
| R | onarım kiti | T | alt sistem hedefi |
| G | filo | Z | tarama |
| X | filo odağı | C | ele geçir |
| V | toplan | B | atölye |
| 1-4 | yetenekler / aşırı sürüş | 5 | füze türü |
| 6-9 | oyun hızı | 0 | imparatorluk |
| Y | ticaret | U | tayfa |
| I | kaptan | O | filoyu geri çağır |
| P | fidye | H | işaret |
| J | atla | K | kodeks |
| L | karakol | N | bildirimler |
| M | filo çekilmesi | Delete / Backspace | hurdaya ayır / kargo at |
| F1 | yardım | F2 | araştırma |
| F3 | hata çizgileri | F4 | görevler |
| F5 | işaretçi | F6 | dil |
| F7 | korsan çağır (test) | F8 | hile konsolu |
| F9 | kum havuzu | F10 | fotoğraf modu |

Ekranlar: HUD üst çubuk (`HudBar.cs`), ticaret/istasyon (`TradePanel.cs`), filo (`FleetUi.cs`), tayfa (`CrewPanel.cs`), kaptan (`CaptainPanel.cs`),
imparatorluk (`EmpirePanel.cs`), araştırma (`ResearchPanel.cs`), kodeks (`CodexScreen.cs`), galaksi haritası (`GalaxyMap.cs`, kipler: tehlike, ilişkiler, karakter),
duraklat menüsü ve ayarlar (`PauseMenu.cs`), ana menü (`TitleScreen.cs`, canlı galaksi + logo + son gemi), bildirim günlüğü, görev izleyici, olay kartı, ipucu kartı.
Erişilebilirlik orta (karar 395): renk körü işaretleri, yüksek kontrast, sarsıntı kapatma, arayüz ölçeği. Dil TR + EN (karar 373).

## 16. Ses

- Altyapı: `game/scripts/AudioDirector.cs` + `game/data/audio.json` (ses kimliği → dosya, düzey, kanal), kanal mikseri (karar 402).
- Katmanlı müzik: ortam / gerilim / savaş (karar 445). Silah sesi türe ve kademeye göre, patlama boyuta göre, yakın öncelik + uzak savaş uğultusu (karar 527-535; `World/SoundPick.cs`).
- Bugünkü sesler betikle üretilmiş yer tutucudur (`tools/audiogen`, dondu). Kaptan sessiz, yalnız tür sesleri (karar 297, 549).

## 17. Platform ve yayın

- Windows paketi (`tools/windows-surum.sh`), ücretsiz demo kurulumu (`tools/demo-surum.sh`, `docs/itch-demo.md`); itch.io'ya yayın kullanıcı onayı bekliyor.
- Steam: başarım/istatistik/bulut kodu hazır (`GodotSteamPlatform.cs`), App ID ve oyun adı kararı yok.
- Modlar (karar 399): veri + sprite modları `user://mods` (`Mods`); betik modu ve Steam Atölyesi sonra.
- İsteğe bağlı çökme raporu (yerel dosya), telemetri yok (karar 380).
- Lisans: kod MIT, sanat/ses/metin/belgeler CC BY 4.0 (`LICENSE`, `LICENSE-ASSETS`). Depo şimdilik özel.

## 18. Kapsam ve bilinen boşluklar

Kod durumu `docs/karar-kapsama.md` (v0.30 ölçümü; sonrası `docs/kalan-mvp.md`). v0.44'ten beri **özellik dondurma** var (kullanıcı 13.12): yeni sistem eklenmez, var olan iyileşir.
Açık kalanlar (v0.72 notu, `docs/kalan-mvp.md` sonu): iki tek silahlı gemi birbirinin çevresinde dönüp isabet ettiremiyor (korsan nişanı); oyun sonrası sözleşme payı ve akın dalgası ölçülmedi;
Korsan 1v1 zayıf; Korsan savaş gemisine motor sığmıyor; oyun Windows'ta elle uzun oynanmadı. Ses ve portreler yer tutucu.

## 19. Sanat yönü ve görsel üretimi

### 19.1 Yön (kararlar)
- Sıcak, boyalı çizgi roman paleti (karar 416), gölgelendiriciyle kontur (karar 417), normal harita + yıldız ışığı (karar 413-414), ışık katmanı (karar 453),
  parça başına hasar görünümü (karar 429), cumhuriyet ve tür başına şekil dili (karar 418-419), yarım boy çizgi roman portre (karar 430).
- Silah efektleri öncelikli (kullanıcı 13.12); kinetik = dünyevi, enerji = atım (v0.62 kuralı).
- Atölye: koyu tersane görünümü, kategori renkleri (`EditorSkin.cs`). Arayüz soğuk mavi vurgu, nötr düğmeler; **kehribar menü yok** (kullanıcı 15.12).

### 19.2 Üretim yöntemi: DEĞİŞTİ (16.12)
- **Eski:** görseller betikle (`tools/artgen`), Blender sahneleriyle (`tools/blender`) ve kodla (`ShipView.*`, `WorldDecor.*`, `PortraitArt`) üretiliyordu.
  Eski karar 301 "son çizim elle" diyordu.
- **Yeni (Çağrı, 16.12):** **bütün görselleri Astra tasarlar ve dosya olarak teslim eder; kod yalnız yükler.** Betikle/kodla sanat üretimi bir daha yapılmaz.
  Mevcut kodla çizimler, Astra dosyaları gelene kadar yedek kalır. Kurallar: `docs/astra-kurallari.md`, `docs/astra/gorsel-sozlesmesi.md`, `docs/astra/irk-dilleri.md`.
- Oyun mekanikleri bu değişiklikten etkilenmez.
- Yayın notu: Steam/itch AI açıklaması bugün "görüntü üretim modeli kullanılmadı" diyor (`docs/itch-demo.md`); Astra görselleri oyuna girince güncellenmeli.

## 20. Sözlük

| Terim | Anlamı |
|---|---|
| Kare (hücre) | Gemi ızgarasının birimi; 1 kare = 1 dünya birimi = 16 ekran pikseli (yakın zumda büyür) |
| Kademe (T1-T5) | Parçanın teknoloji düzeyi |
| Çağ | Araştırma dönemi (1-5) |
| Görünüm (`look`) | Geminin çizildiği ırk üslubu |
| Kadim ırk | Kül ve Sayıcılar (`elder: true`) |
| Sessiz Kapı | Ana hikâyenin merkezindeki kadim kapı |
| WorldRev | Kayıt uyumu için dünya düzeltme sayacı |
