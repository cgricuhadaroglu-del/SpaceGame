# Hikâye veri eki (otomatik)

> Bu dosya `python3 tools/astra/hikaye.py` ile ÜRETİLİR. Elle düzenleme.
> Kaynak: `game/data/story/main.json`, `game/data/story/side.json`, `game/locale/strings.csv` (TR sütunu).
> Hikâyenin kendisi `tools/storygen/` içinde yazılır; anlatım özeti `docs/hikaye.md`.

## 1. Ana yay `main`: 73 adım

| Perde | Ad | Adım sayısı | Epigraf |
|---|---|---|---|
| 1 | Perde 1: Kırpışan Kapı | 13 | "Kırk yıl boyunca kapılar hiç susmadı. Biz de onları dinlemeyi unuttuk." — Tamay Ersoy'un iskele defterinden |
| 2 | Perde 2: Kül Tozu | 17 | "Toz kapıdan girmez. Toz, kapıyı açık bırakanın cebinde gelir." — Mavi Birlik karantina yönergesi, birinci madde |
| 3 | Perde 3: Bekçilerin Hizmetkârları | 25 | "Biz bahçıvandık. Bahçe yanarken bahçıvan ne yapar? Sulamaya devam eder." — Orun çan yazıtı, dokuz yüzyıl çevrilmeden kaldı |
| 4 | Perde 4: Sessiz Kapı | 18 | "Her kapı birisi. Her geçiş bir yük. Ödemeyen kimse kalmadı." — Hafıza Hanesi, son kayıt |

Sütunlar: **#** sıra, **Kimlik** adım id'si, **Başlık** `MS_<ID>_TITLE`, **Konuşan** portre kimlikleri (anlatıcı hariç),
**Bitirme yolları** `tür rol ...` (her biri tek başına yeter; `eşya=` olan yol rol eşyası ister), **Ödül**.


### Perde 1: Kırpışan Kapı

| # | Kimlik | Başlık | Konuşan | Bitirme yolları | Ödül | Not |
|---|---|---|---|---|---|---|
| 1 | `m1_signal` | Sinyal | usta, whisper | site explore time=5 | credits=120 |  |
| 2 | `m1_crows` | Leş kargaları | kuzgun, usta | kill combat count=2<br>dock escape | credits=100, codex=lore:race_pirates | doğar: pirates×2 |
| 3 | `c1_body` | Pilotun kız kardeşi | nehir, usta | dock any | flag=nehir_met,nehir_aboard |  |
| 4 | `m1_table` | Usta'nın masası | usta | SEÇİM: amber / azure / secret | fragment=True, codex=lore:race_amber,lore:race_azure |  |
| 5 | `m1_job_amber` | Kehribar'ın ilk işi | vela | deliver industry amount=6 good=alloy<br>kill combat count=4<br>sold trade count=30 | credits=250, rep={'republic_b': 5}, codex=lore:race_amber | ifFlag=told_amber |
| 6 | `m1_job_azure` | Birlik'in devriyesi | noor | career explore count=3<br>career explore count=3<br>kill combat count=4 | credits=200, rep={'republic_a': 5}, codex=lore:race_azure | ifFlag=told_azure |
| 7 | `m1_job_secret` | Usta'nın sandığı | usta | career industry count=2<br>deliver industry amount=12 good=iron_ore<br>career industry count=40 | credits=200, rep={'orun': 5} | ifFlag=kept_secret |
| 8 | `m1_dust` | Gece vardiyası | usta, whisper | site explore time=6 | research=8 |  |
| 9 | `m1_watcher` | Gözcü | usta | still explore time=20<br>site explore time=8 | research=6 |  |
| 10 | `m1_read` | Okunabilir mi? | usta, whisper | lore_read explore count=1<br>career explore count=2 | credits=150, research=10 |  |
| 11 | `m1_ready` | Açık uzay | usta | credits trade amount=1500<br>career industry count=60<br>kill combat count=6<br>career explore count=4 | credits=150 |  |
| 12 | `c1_watch` | İlk nöbet | nehir | SEÇİM: ask / joke / sleep |  |  |
| 13 | `m1_net` | Kuzgun'un ağı | usta, kuzgun, nehir | kill combat count=4<br>sold trade count=20<br>site explore time=8 | credits=250, era=2, fragment=True | doğar: pirates×3 |

### Perde 2: Kül Tozu

| # | Kimlik | Başlık | Konuşan | Bitirme yolları | Ödül | Not |
|---|---|---|---|---|---|---|
| 14 | `m2_route` | Sabır'ın rotası | usta | site explore time=5 | credits=200 |  |
| 15 | `m2_convoy` | Gri konvoy | whisper, nehir | site explore time=8 | research=15 |  |
| 16 | `m2_shades` | Gölgelerden kurtul | whisper, usta | kill combat count=3 faction=ash<br>leave escape | credits=150, codex=lore:race_ash | doğar: ash×3 |
| 17 | `m2_empty` | Boş masa | kuzgun | dock any |  |  |
| 18 | `m2_echo` | Yankı elçi | dort_can | dock any | rep={'orun': 5} |  |
| 19 | `c2_logbook` | Tarık'ın seyir defteri |  | SEÇİM: listen / finish / leave |  |  |
| 20 | `m2_answer` | Nasıl cevap verilir |  | SEÇİM: silence / song / gift |  |  |
| 21 | `m2_outfit` | Usta'nın listesi |  | tech any count=2 amount=2<br>fleet fleet count=2 | credits=150 |  |
| 22 | `m2_shardrain` | Kırık yağmuru | usta | cargo industry amount=4 good=void_shard<br>site explore time=12<br>sold trade count=30 | credits=200, research=10 |  |
| 23 | `c2_shield` | Kendi kanı | nehir, usta | still any time=20<br>dock any |  |  |
| 24 | `m2_den` | Kuzgun'un ini | noor, vela, usta | rep diplomacy amount=25<br>career explore count=2<br>career explore count=3<br>pay trade amount=1200 |  |  |
| 25 | `m2_refugees` | Gri kaçaklar | whisper | SEÇİM: shelter / orun / away |  |  |
| 26 | `c2_grave` | Mavi yıldıza gömü |  | SEÇİM: hand / stand / work |  |  |
| 27 | `m2_rescue` | Usta'yı eve getir | kuzgun, usta | kill combat count=5<br>pay trade amount=2500<br>deliver industry amount=12 good=machinery | credits=200 | doğar: pirates×5 boss |
| 28 | `m2_raven` | Kuzgun'un sonu | kuzgun, nehir | SEÇİM: spare / jail | era=3, fragment=True |  |
| 29 | `m2_ledger` | Gri krediler | usta | sold trade count=40<br>kill combat count=6<br>lore_read explore count=1<br>career industry count=80 | credits=300, research=15 | doğar: pirates×3 |
| 30 | `c2_voice` | Sıcak zemin | nehir | days any count=1 |  |  |

### Perde 3: Bekçilerin Hizmetkârları

| # | Kimlik | Başlık | Konuşan | Bitirme yolları | Ödül | Not |
|---|---|---|---|---|---|---|
| 31 | `m3_chime` | Karanlıkta çan sesi | usta, dort_can | dock any | credits=200, rep={'orun': 10}, codex=lore:race_orun |  |
| 32 | `m3_trust` | Orun'un güveni | dort_can, nehir | deliver industry amount=6 good=void_shard<br>lore_read explore count=2<br>kill combat count=4 faction=ash | rep={'orun': 15}, research=20 |  |
| 33 | `m3_listen` | Dinleme sınavı | dort_can | still explore time=90<br>still explore time=45 **eşya=xeno** | rep={'orun': 10}, research=25 |  |
| 34 | `m3_voyage` | Uzun yol | dort_can, usta | reach any | credits=200 |  |
| 35 | `m3_vault` | Açık kasa | whisper | site explore time=25<br>site explore time=8 **eşya=archaeology**<br>kill combat count=6 faction=ash | fragment=True, research=30, credits=300, codex=lore:race_ennari | doğar: ash×4 |
| 36 | `c3_hours` | Kayıp üç saat | nehir | SEÇİM: talk / lock / trust |  |  |
| 37 | `m3_split` | İki yarım | dort_can, usta | dock any | rep={'orun': 10}, research=20 |  |
| 38 | `m3_gift` | Teşekkürsüz armağan | usta, dort_can | deliver industry amount=12 good=crystal<br>pay trade amount=2500 | rep={'orun': 15} |  |
| 39 | `m3_tuning` | İki koro |  | SEÇİM: high / low |  |  |
| 40 | `m3_tally` | Sayan makineler | tally, dort_can, nehir | career explore count=3<br>career explore count=3 **eşya=probe**<br>kill combat count=6 | research=30, codex=lore:race_tally | doğar: pirates×3 |
| 41 | `m3_border` | Sınırda kıvılcım | vela | reach any |  |  |
| 42 | `m3_spark` | Sınırdaki seçim | noor, whisper | SEÇİM: vela / noor / unite | era=4 |  |
| 43 | `m3_after_vela` | Kehribar'ın şalteri | vela | kill combat count=5<br>deliver trade amount=10 good=electronics | credits=500, rep={'republic_b': 5} | ifFlag=gave_vela; doğar: pirates×4 |
| 44 | `m3_after_noor` | Noor'un sessiz savaşı | noor | kill combat count=5<br>career explore count=3<br>career explore count=1 | credits=400, rep={'republic_a': 5} | ifFlag=warned_noor; doğar: pirates×4 boss |
| 45 | `m3_after_unite` | Kırılgan ateşkes | vela, noor | kill combat count=4 faction=ash<br>deliver trade amount=8 good=medicine | credits=300, rep={'republic_a': 5, 'republic_b': 5} | ifFlag=united; doğar: ash×3 |
| 46 | `m3_night` | Kül gecesi | usta, whisper | kill combat count=6 faction=ash<br>deliver industry amount=10 good=food | fragment=True, credits=300 | doğar: ash×4 |
| 47 | `m3_parley` | Tozla konuşmak | whisper | still diplomacy time=40<br>kill combat count=1 faction=ash | research=20, flag=ash_listened | doğar: ash×1 |
| 48 | `m3_herald` | Gri Haberci | dort_can, whisper | kill combat count=7 faction=ash<br>deliver industry amount=12 good=void_shard<br>lore_read explore count=4 | fragment=True, credits=600, research=30 | doğar: ash×6 boss |
| 49 | `m3_warmth` | Sıcak pazar |  | deliver industry amount=15 good=fuel<br>still any time=60<br>pay trade amount=3000 | credits=200, rep={'republic_a': 5, 'republic_b': 5} |  |
| 50 | `c3_shore` | Karaya çıkış | nehir | SEÇİM: love / friend / far |  |  |
| 51 | `m3_dream` | Kasa rüya görüyor | whisper, nehir | site explore time=30<br>site explore time=10 **eşya=archaeology**<br>still any time=60 | research=30 |  |
| 52 | `m3_reveal` | Evde kahve | usta | dock any | credits=200 |  |
| 53 | `c3_grey` | Gri bir tutam | usta, nehir | SEÇİM: usta / remember / let |  |  |
| 54 | `m3_broker` | Gri el | noor, lem, nehir | lore_read explore count=2<br>pay trade amount=4000<br>kill combat count=6 | fragment=False, research=20, flag=broker_found | doğar: pirates×5 |
| 55 | `m3_pieces` | Anahtarın parçaları | dort_can | lore explore count=8 | credits=300 |  |

### Perde 4: Sessiz Kapı

| # | Kimlik | Başlık | Konuşan | Bitirme yolları | Ödül | Not |
|---|---|---|---|---|---|---|
| 56 | `m4_muster` | Toplanma | usta, whisper | fleet fleet count=3<br>credits trade amount=6000<br>cargo industry amount=10 good=void_shard<br>rep diplomacy amount=40 | era=5 |  |
| 57 | `m4_forge` | Son için aletler | usta, nehir | tech any count=4 amount=4<br>fleet fleet count=6 | credits=500 |  |
| 58 | `m4_council` | Benzemezler meclisi | tally, dort_can | SEÇİM: hold / archive / home |  |  |
| 59 | `c4_route` | Yanlış dönüş | nehir | SEÇİM: helm / lockout |  |  |
| 60 | `m4_raven_spared` | Kuzgun'un borcu | kuzgun | reach any | credits=400, research=20, flag=raven_ally | ifFlag=kuzgun_spared |
| 61 | `m4_raven_jailed` | Kuzgun döndü | kuzgun | kill combat count=6<br>pay trade amount=3000 | credits=300 | ifFlag=kuzgun_jailed; doğar: pirates×6 boss |
| 62 | `m4_wardens` | Üç muhafız | whisper, nehir | still explore time=45<br>site explore time=20<br>lore_read explore count=3 | research=40, rep={'orun': 5} |  |
| 63 | `m4_broker` | Arşivcinin son isteği | lem | SEÇİM: release / trial / silence |  |  |
| 64 | `m4_tally_one` | Bir adlı birim | one | SEÇİM: name / return |  |  |
| 65 | `m4_storm` | Kapı fırtınası | noor, vela, usta, nehir | kill combat count=10 faction=ash<br>deliver industry amount=20 good=food<br>pay trade amount=5000 | credits=600, research=40, rep={'republic_a': 5, 'republic_b': 5} | doğar: ash×5 |
| 66 | `m4_lastnight` | Son sakin gece |  | SEÇİM: usta / orun / alone |  |  |
| 67 | `c4_half` | Yarım bir itiraf | nehir | SEÇİM: here / stone / silence |  |  |
| 68 | `m4_wake` | Uyanış |  | awake any |  |  |
| 69 | `m4_orun` | Elçinin uyarısı |  | stage any count=2 |  |  |
| 70 | `m4_trace` | İz |  | stage any count=3 |  |  |
| 71 | `m4_lastkeeper` | Son Bekçi | whisper, usta | kill combat count=8 faction=ash<br>chronicle explore count=10<br>deliver industry amount=20 good=void_shard | research=50, title=keeper_heard | doğar: ash×7 boss |
| 72 | `c4_betrayal` | Gri rahim | nehir | SEÇİM: reach / talk / go |  |  |
| 73 | `m4_choice` | Son karar |  | ending any |  |  |

## 2. Sonlar (`ENDING_*`)

### Mühür (`ENDING_SEAL`)

Kırıklar birer birer karardı. Halka dönmeyi bıraktı.  Yakın istasyonlardaki Kül izleri bir hafta içinde silindi. Cumhuriyetler daha az gemi kaybettiklerini bildirdi ve nedenini sormadı. Yazıtlar yerinde ama artık cevap vermiyor.  Kapı olduğu yerde duruyor: büyük, sessiz, kapalı.

### Bekçiler (`ENDING_ORUN`)

Orun diziyi kopyaladı ve kapının yanına iki gemi koydu. Teşekkür etmediler. 'Bundan sonra biz bekleriz' dediler.  Kül baskınları bitti. Orun karakolu seninle daha iyi şartlarla ticaret yapıyor. Kapı hâlâ yavaşça dönüyor ve onu hep biri izliyor.  Bekçiler bir kez gitmişti. Bu sefer biri kaldı.

### Öbür yüz (`ENDING_OPEN`)

Halka açık kilitlenince gölgeler dağıldı. Kapının ötesinde hiçbir haritada olmayan bir sistem var: tek, sönük bir yıldız, çok sayıda gemi, hepsi hareketsiz.  Kül içeri girmek için beklemiyormuş. Kapının bu taraftan açılmasını bekliyormuş. Cumhuriyetlerden ne istedikleri henüz belli değil.  Yol açık. İki yönde de.

## 3. Yan yaylar: 45 yay

| Tür | Sayı |
|---|---|
| side | 10 |
| ancient | 5 |
| alien | 5 |
| tale | 24 |
| epilogue | 1 |

### Tür `side`

| Kimlik | Başlık | Söylenti | Yer koşulu | Adım | Son ödül |
|---|---|---|---|---|---|
| `strike` | Dökümhane grevi | Bir Kehribar dökümhanesi sustu. İşçilerinin aç olduğu söyleniyor. | owner=republic_b, station=True | 3 |  |
| `school` | Kayıp okul gemisi | Bir Serbest Liman okul gemisi üç gün önce atlamasını kaçırdı. | owner=minor_league | 4 |  |
| `deepwell` | Derin kuyu | Lonca madencileri bir kuyunun karşılık fısıldamaya başladığını söylüyor. | owner=minor_guild | 3 |  |
| `deserter` | Kaçak | Bir Mavi kaçış kapsülünün bir asteroit alanında saklandığı söyleniyor. | owner=republic_a | 2 |  |
| `lighthouse` | Hayalet fener | Buradaki bir seyir şamandırası kırk yıllık bir imdat çağrısı çalıyor. | maxDanger=1 | 3 |  |
| `oya` | Demir Dişli Oya | Buradaki bir korsan kaptan bu hayattan çıkmak istiyor. Eski tayfası aynı fikirde değil. | minDanger=1 | 3 |  |
| `bell` | Kayıp çan | Burada duyulma sınırında bir şey çalıyor. Orun onu arıyor. | near=orun | 2 |  |
| `customs` | İki gümrükçü | Burada Kehribar ve Mavi gümrükçüleri tek bir yük gemisi için tartışıyor. | station=True, minDanger=0, maxDanger=1 | 2 |  |
| `chanters` | Kapı ilahicileri | Buradaki hacılar bir kapıya ilahi söylüyor. Kapının karşılık verdiğini söylüyorlar. | minDanger=2 | 3 |  |
| `lastcargo` | Son kargo | Buradaki yaşlı bir tüccar son bir teslimat yapacak birini arıyor. | station=True | 3 |  |

### Tür `ancient`

| Kimlik | Başlık | Söylenti | Yer koşulu | Adım | Son ödül |
|---|---|---|---|---|---|
| `anc_forge` | Soğuk Ocak | Madenciler Ocak bölgesindeki ölü bir ayın çekirdeğinin sıcak olduğunu söylüyor. | house=forge, minEra=3 | 7 | ship=unique_kor, part=kor_cannon, title=ember_keeper, research=40 |
| `anc_passage` | Son Liman | Bir iskele şefi her gece yanaşan ama sabah hiç orada olmayan bir gemiyi kayda geçirip duruyor. | house=passage, minEra=3, station=True | 7 | ship=unique_yolcu, part=skip_drive, title=wayfarer, research=40 |
| `anc_garden` | Nefes Alan Enkaz | Bahçe bölgesindeki hurdacılar bir enkazı kesmeyi reddediyor. Ürktüğünü söylüyorlar. | house=garden, minEra=3 | 7 | ship=unique_filiz, part=living_hull, title=gardener, research=40 |
| `anc_wall` | Titreyen Kuleler | Sur bölgesindeki pilotlar eski kalkan kulelerinin yanlarından geçerken titrediğini, kim olduklarını kontrol e… | house=wall, minEra=4 | 7 | ship=unique_sur, part=shield_projector, title=rampart, research=50 |
| `anc_shadow` | Gri Kabuk | Gölge bölgesinin sessiz sistemlerinde bir ses, cevap verecek kadar cesur olan herkese bir gemi teklif ediyor. | house=shadow, minEra=4, minDanger=1 | 7 | ship=unique_gri_kabuk, part=dust_cloak, title=grey_pact, research=50 |

### Tür `alien`

| Kimlik | Başlık | Söylenti | Yer koşulu | Adım | Son ödül |
|---|---|---|---|---|---|
| `al_choir` | Tuz Korosu | Pilotlar yakındaki bir yıldızın desenlerle karardığını, desenlerin sorulmadan önce sorulara cevap verdiğini s… | minEra=2, minDanger=0 | 7 | research=50, title=choir_heard, codex=lore:race_choir, credits=500 |
| `al_debt` | Borç Bekçileri | Bir tüccar uyarıyor: bir sistemde borcunu ödemek en büyük hakaretmiş. | minEra=2, station=True | 7 | credits=3000, title=debtor, codex=lore:race_debt, part=armor_nanite |
| `al_slow` | Yavaş Olan | Bir tarama ekibi yakındaki bir gezegenin onlara tek bir kelime söylediğine yemin ediyor. Sonra, bir saat sonr… | minEra=3 | 7 | research=80, title=slow_friend, codex=lore:race_slow |
| `al_carriers` | Ölüleri Taşıyanlar | Bir oyuk gemiler filosu sistemler arasında sürükleniyor. Her gövdede hâlâ dümen kullanan ölü bir rotacı olduğ… | minEra=3, minDanger=1 | 6 | research=50, title=mourner, codex=lore:race_carriers, part=scanner_long |
| `al_tally` | Bir Sayım Hatası | Tüccarlar kıyıdaki bir Sayıcı düğümünün sayılamayan şeyleri saymaya başladığını söylüyor. | minEra=3, station=False | 7 | research=60, title=co_counter, part=missile_t4, credits=1000 |

### Tür `tale`

| Kimlik | Başlık | Söylenti | Yer koşulu | Adım | Son ödül |
|---|---|---|---|---|---|
| `t_ghost` | Fenerci | Sisteki gemiler hâlâ altmış yıllık bir imdada cevap veriyor. | feature=nebula | 3 |  |
| `t_bait` | Kerkenez Kayası'nda imdat | Bir aile şilebi, artık kimsenin kazmadığı bir kayanın yanından yardım çağırıyor. | minDanger=3 | 2 |  |
| `t_station` | Her güvertede bir not | Burada bir araştırma istasyonu yıllar önce karardı. İçinin hâlâ derli toplu olduğu söyleniyor. | feature=wrecks|asteroids | 3 |  |
| `t_exodus` | Uzun Vardiya'da iki yüz kişi | Ailelerle dolu eski bir cevher taşıyıcısı sınırda sürükleniyor. Kimse yanaşmasına izin vermiyor. | feature=border | 2 |  |
| `t_fever` | Tuzla Dört'te ateş | Bir koloni kendi limanını mühürledi. Son mesajları ilaçtan başka bir şey istemiyor. | feature=planets4 | 2 |  |
| `t_experiment` | Dr. Varol'un saati | Bir bilim mavnası ışıkları açık, içinde kimse olmadan yıldızın yanında duruyor. | feature=pulsar|star:blue | 2 |  |
| `t_tags` | Üç yüz künye | Bu sistem, tarih kitaplarının küçük dediği bir savaşın alanıydı. | feature=wrecks, minDanger=2 | 2 |  |
| `t_twins` | İki yarım mektup | İki gemide iki sevgili, her yıldızın çevresinde biri. On bir yıldır konuşmuyorlar. | feature=binary | 3 |  |
| `t_comet` | Kuyruğun yolcuları | Bir tarikat bir kuyruklu yıldızın kuyruğunda yaşıyor ve yörüngede bir kez dışarı çıkıyor. | feature=comet | 3 | title=tail_rider, research=30 |
| `t_horizon` | Kıyıdaki gemi | Bir gemi kara deliğin kıyısında takılı. Tayfası için bir dakika geçti. | feature=blackhole | 3 |  |
| `t_cavein` | Dokuzuncu kuyu | Bir maden kayası çöktü. On bir madenci bir borudan nefes alıyor. | feature=belt|asteroids | 3 |  |
| `t_cartographer` | Haritacının son rotası | Ölü bir haritacının defteri bir hurdacı tezgâhında satılıyor. Son sayfası bir rota. | minEra=2 | 3 | credits=800, research=50 |
| `t_casino` | Şanslı Dul | Bir kumarhane mavnası ayda bir buraya demirliyor. Sahibi yalnızca kaptanlarla oynuyor. | station=True, feature=station | 2 |  |
| `t_duel` | Telsizde bir eldiven | Bir korsan ası seni adınla soruyor. | minDanger=2 | 2 |  |
| `t_smuggler` | Ozan'ın borcu | Motoru bozuk bir kaçakçı, seferini bitirecek birini arıyor. | minDanger=1, maxDanger=3 | 2 |  |
| `t_monastery` | Konuşmayan ev | Burada oyulmuş bir kayada keşişler yaşıyor. Ziyaretçiler susabilirlerse kalabilir. | feature=asteroids|belt, maxDanger=2 | 2 | research=110, title=quiet_guest |
| `t_rogue_ai` | Gitmek isteyen bir gemi | Bir şilep kendi kendini uçuruyor. Tayfası son limanda indi ve o beklemedi. | afterMain=True | 2 |  |
| `t_famine` | Yetmeyen ekmek | Savaştan sonra bir istasyon karneyle yaşıyor. Yiyecek insandan az. | afterMain=True, station=True | 2 |  |
| `t_stuck` | Fırtınada yakıtsız | Bir keşif gemisi tehlike alanında takılı, son yakıtını kalkanlarını açık tutmak için yakıyor. | afterMain=True, feature=hazard|nebula, minDanger=1 | 2 |  |
| `t_chisel` | Bekçi duvarında keskiler | Bir ekip, koleksiyonculara satmak için bir yazıttan parça kesiyor. | afterMain=True, feature=ruin | 2 | research=80, credits=400 |
| `t_hero` | Ona benziyorsun | Bir istasyon bir savaş kahramanı için geçit töreni hazırlıyor. Yanaştığında alkışlıyorlar. | afterMain=True, station=True | 2 |  |
| `t_wedding` | İki aile, bir düğün | Birbirine düşman iki ticaret ailesi, bir fiyat savaşını bitirmek için çocuklarını evlendiriyor. | afterMain=True, station=True | 2 |  |
| `t_broadcast` | Gece vardiyası radyosu | Bir istasyon radyosu sekiz yıldır boş bir sektöre yayın yapıyor. | afterMain=True, station=True | 2 | credits=600, rep={'minor_league': 8}, flag=radio_relay |
| `t_hollow_moon` | Çürük ay | Keşif dronları buradaki bir ayın vurulunca çan gibi çınladığını bildiriyor. | afterMain=True, feature=planets4 | 3 |  |

### Tür `epilogue`

| Kimlik | Başlık | Söylenti | Yer koşulu | Adım | Son ödül |
|---|---|---|---|---|---|
| `hollow_trail` | Gri İz | Sayıcılar kapıların ötesinden gelen tek bir sinyali hâlâ sayıyor. Onu Sessiz Kapı'da durmuş olana göstermek i… | afterMain=True | 9 |  |

## 4. Rol eşyası isteyen yollar

| Eşya etiketi | Yol sayısı | Örnek adımlar |
|---|---|---|
| `xeno` | 9 | main/m3_listen, anc_forge/a_forge_7, anc_passage/a_pass_7, anc_garden/a_gard_7 |
| `archaeology` | 8 | main/m3_vault, main/m3_dream, anc_forge/a_forge_1, anc_garden/a_gard_1 |
| `probe` | 5 | main/m3_tally, anc_forge/a_forge_2, anc_passage/a_pass_2, al_choir/al_choir_2 |
| `lab` | 2 | al_slow/al_slow_6, t_fever/t_fever_1 |
| `drill_heavy` | 1 | t_cavein/t_cavein_2 |

## 5. Konuşanlar ve ifadeleri (portre ihtiyacı)

`narrator` portresizdir. Her satır bir `portrait_<who>_<expr>` görseli demektir (sözleşme: `docs/astra/gorsel-sozlesmesi.md` bölüm 4).

| who | Satır | İfadeler |
|---|---|---|
| `narrator` | 191 | act, epi, keeper |
| `nehir` | 49 | broken, calm, cold, grief, smile |
| `usta` | 41 | calm, grin, worried |
| `whisper` | 36 | hunger, keeper, song, static, warm |
| `dort_can` | 23 | bright, dim, still |
| `noor` | 18 | approving, stern, tired |
| `vela` | 12 | alarmed, cold, polite |
| `kuzgun` | 10 | furious, laugh, smug |
| `tally` | 9 | count |
| `debt` | 5 | many |
| `carrier` | 5 | hood |
| `choir` | 4 | light |
| `slow` | 4 | deep |
| `lem` | 2 | calm |
| `one` | 2 | count, warm |

## 6. Sekiz Hane kronikleri (`CODEX_LORE_HOUSE_*`)

| Hane id | Ad | Bölüm 1 | Bölüm 2 | Bölüm 3 | Bölüm 4 |
|---|---|---|---|---|---|
| `song` | Ses Hanesi | Ses Hanesi 1: İlk nota | Ses Hanesi 2: Dinleyen bahçıvanlar | Ses Hanesi 3: Şarkıcısız şarkı | Ses Hanesi 4: Hediye olarak sessizlik |
| `road` | Yol Hanesi | Yol Hanesi 1: Haritayı katlamak | Yol Hanesi 2: On bin kapı | Yol Hanesi 3: Dışarı giden yol | Yol Hanesi 4: Yolları çite çevirmek |
| `garden` | Bahçe Hanesi | Bahçe Hanesi 1: Büyüyen gemiler | Bahçe Hanesi 2: Sabırlı yeşil | Bahçe Hanesi 3: Tozun yaptığı | Bahçe Hanesi 4: Sonrası için bir tohum |
| `forge` | Ocak Hanesi | Ocak Hanesi 1: Sıcak eller | Ocak Hanesi 2: Kimsenin istemediği silah | Ocak Hanesi 3: Korlar | Ocak Hanesi 4: Son kor |
| `passage` | Göç Hanesi | Göç Hanesi 1: Hiç kalma | Göç Hanesi 2: Yolsuz sürücü | Göç Hanesi 3: İlk giden | Göç Hanesi 4: Kalan bir yolcu |
| `shadow` | Gölge Hanesi | Gölge Hanesi 1: Daha fazlasını istedik | Gölge Hanesi 2: Neye dönüştük | Gölge Hanesi 3: Kapıyı çalmak | Gölge Hanesi 4: Gri için bir kabuk |
| `wall` | Sur Hanesi | Sur Hanesi 1: Duvar bir sözdür | Sur Hanesi 2: Aileye karşı duvarlar | Sur Hanesi 3: Hatırlayan kuleler | Sur Hanesi 4: Son sur |
| `memory` | Hafıza Hanesi | Hafıza Hanesi 1: Her şeye yazmak | Hafıza Hanesi 2: Anahtar | Hafıza Hanesi 3: Kalanlar | Hafıza Hanesi 4: Bulan kişiye not |

## 7. Irk kartları (`CODEX_LORE_RACE_*`)

| Kart | Ad | Metin (kısaltılmış) |
|---|---|---|
| `CODEX_LORE_RACE_AMBER` | Kehribar Cumhuriyeti | Dökümhane dünyalarından çıkan sanayi cumhuriyeti. Güç onlara güven verir: kinetik top, ray topu, füze ve ağır zırh; uyarı şeritli köşeli amber gövdeler. Tersaneleri hızlı yapar, diplomatları yavaş konuşur. |
| `CODEX_LORE_RACE_ASH` | Kül | Ennari'nin yükselen yarısı. Kapıların arasındaki yerden gelen tozdan zihinler; artık hatırlamadıkları sıcaklık ve maddeye açlar. Faz tozuyla kalkanı yok sayar, gövdeyi zamanla çürütür, tarayıcıdan saklanırlar. Nefret et… |
| `CODEX_LORE_RACE_AZURE` | Mavi Birlik | Kapı ağını üç yüz yıl önce ilk haritalayan koloniler birliği. Düzen ve kayıt kültürü: kalkan ve enerji silahı, uzun menzil, bol taret, yuvarlak mavi-beyaz gövdeler. Düzenin hayat kurtardığına inanırlar ve her şeyin dosy… |
| `CODEX_LORE_RACE_CARRIERS` | Ölüleri Taşıyanlar | Ölülerini rotacı olarak gemide tutan göçebeler. Bir Taşıyıcının rota hafızası bedeninde yaşar; filoyu ölüler yönetir. Ölülerin yanında ateş etmek en ağır suçtur. Bir Taşıyıcı ancak varınca dinlenir. |
| `CODEX_LORE_RACE_CHOIR` | Tuz Korosu | Bir yıldızın taç katmanında yaşayan kristal zihinler. Zamanı uzak ucundan yaşarlar; cevapları sorulardan önce gelir. Yıldızlarını karartarak konuşurlar. Onlar için konuşma tersten çözülen bir bilmecedir. |
| `CODEX_LORE_RACE_DEBT` | Borç Bekçileri | Borçlu olmanın onur, ödemenin en büyük hakaret olduğu tüccar bir halk: ödenmiş borç 'yabancıyız' demektir. Büyük defterleri kimse borç almazsa açlıktan ölen canlı bir şeydir. Hiçbir şey borçlu olmayanı ölü ilan ederler. |
| `CODEX_LORE_RACE_ENNARI` | Ennari | Bekçiler. Kapı ağını yüz bin yıl önce kuran ve ikiye bölünen kadim halk: yarısı yükselip toza döndü, yarısı kalıp kapıya dönüştü. Hafızaya ve dengeye değer verirlerdi; yerçekimi ve uyumla savaşırlardı: çekim kuyusu, kap… |
| `CODEX_LORE_RACE_ORUN` | Orun | Bekçilerin bahçıvanları, kapılara bakmak için yetiştirildiler. Efendileri gidince yüz bin yıl nöbet tuttular. Sabırlı ve dinleyen bir halk; kendini onaran kristal gövdeler yapar, rezonansla savaşır: çan mızrağı kalkanın… |
| `CODEX_LORE_RACE_PIRATES` | Serbest tayfalar | Bir kapı her karardığında kopan kayıp koloniler ve hurdacılar. Bugün için yaşarlar; kaynaklı yamalı gemilerle uçar, roket salvosu, kanca, bindirme ve sabotajla savaşırlar. Bazıları yalnızca kimse gelmediği için korsan o… |
| `CODEX_LORE_RACE_SLOW` | Yavaş Olan | Düşünceleri kabuğunda kıtaların hızıyla dolaşan gezegen büyüklüğünde bir zihin. Haftada bir kelime kadar konuşur. İlk kapı yapılırken yaşıyordu; Ennari yalnız kalmasın diye ona şarkı söyledi. |
| `CODEX_LORE_RACE_TALLY` | Sayıcılar | Ennari'nin kapıları saymak için yaptığı makineler: bir Bekçi uyuyakalırsa biri fark etsin diye. Ennari bölününce Sayıcılar doksan bir bin yıl saymayı sürdürdü. Kesin sayılarla düşünen, yalnızca kanıtla takas yapan siyah… |

