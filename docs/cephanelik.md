# Motor, zırh ve silah aileleri (v0.61, 15.12)

Kullanıcı isteği: farklı teknolojide motorların itkisi ve efekti farklı olsun; zırhlar malzemeye göre, silahlar
"seri atan top, keskin nişancı topu" gibi rollere göre ayrışsın; hepsi teknoloji ve kademeye bağlansın.

Kurallar veriyle sürülür (`PartDef` alanları), ortak hesap `src/Uzay.Sim/Combat/Arsenal.cs` içinde.
**Denge ölçülmedi**: sayılar aynı kademedeki mevcut parçalara oranla türetildi (aşağıda "kıyas" sütunu).

## Motorlar

| Parça | T | Boy | İtki | Kütle | Enerji | Toparlanma | Ana fark | Alev |
|---|---|---|---|---|---|---|---|---|
| Kimyasal (küçük/orta/ağır/büyük) | 1-3 | | 150-800 | | 3-12 | 0-0,6 sn | temel | turuncu alev, kurum |
| Darbe motoru `engine_pulse` | 2 | 2×2 | 430 | 4,4 | 3 | anında | az enerjiyle güçlü itki, sıcak | kesik patlama halkaları |
| İyon `engine_ion` | 2 | 1×2 | 170 | 0,95 | 1,5 | 1,6 sn | hafif, soğuk, geç toparlar | ince paralel ışınlar |
| İyon dizisi `engine_ion_array` | 3 | 2×2 | 380 | 2,0 | 3,5 | 2,2 sn | iyonun orta boyu | dörtlü ışın demeti |
| Nükleer termal `engine_nuclear` | 3 | 2×3 | 760 | 8,5 | 2 | 1,4 sn | çok itki, neredeyse enerjisiz, ağır ve sıcak | dar beyaz çekirdek, mor kılıf, ısı dalgası |
| Plazma `engine_plasma` | 4 | 2×2 | 600 | 3,2 | 7 | 0,4 sn | (mevcut) | salınan plazma boğumları |
| Füzyon `engine_fusion` | 4 | 3×3 | 1050 | 8 | 14 | 1,0 sn | (mevcut) | geniş camgöbeği, manyetik boğum halkaları |
| Füzyon meşalesi `engine_torch` | 4 | 2×2 | 720 | 3,8 | 11 | 0,9 sn | 2×2'ye sığan en yüksek itki, sıcak | çok uzun beyaz mızrak, sabit şok elmasları |
| Karşımadde `engine_antimatter` | 5 | 2×2 | 820 | 2,8 | 9 | 0,3 sn | (mevcut) | ikiz sarmal kıvılcım |
| Çekim sürücüsü `engine_grav` | 5 | 2×2 | 600 | 3,0 | 12 | 0,3 sn | her yöne 600 itki + dönüş torku, soğuk | alev yok, genişleyen halkalar, iz bırakmaz |

Toparlanma (`spool`): ileri itki gaz düzeyini izler (`Ship.Throttle`, itki ağırlıklı ortalama `Ship.SpoolTime`); kesmek iki kat hızlıdır.
Kıyas: orta motor T1 320 / T3 430 itki (2×2); plazma 600, Kül 640 (T4, 2×2).

## Zırh malzemeleri (1×1; çelik = kütle 1,05, can 40)

| Parça | T | Kütle | Can | Kinetik | Enerji | Patlayıcı | Ana fark |
|---|---|---|---|---|---|---|---|
| Çelik `armor_plate` | 1 | 1,05 | 40 | 1 | 1 | 1 | temel |
| Kompozit `armor_composite` | 2 | 0,6 | 34 | 1 | 1 | 1 | hafif |
| Seramik `armor_ceramic` | 2 | 0,9 | 38 | 1,2 | 0,55 | 1 | enerjiye dirençli, mermiye kırılgan |
| Reaktif `armor_reactive` | 2 | 1,25 | 32 | 1 | 1 | 0,4 | (mevcut) patlayıcıya dirençli |
| Yoğun alaşım `armor_dense` | 3 | 1,9 | 90 | 0,7 | 1 | 0,85 | tuğla: çok can, çok kütle |
| Kristal kafes `armor_crystal` | 3 | 0,7 | 42 | 1,35 | 0,4 | 1 | emdiği enerji hasarının %30'u kalkana; Orun itibarı 20 ister |
| Canlı plaka `armor_bio` | 3 | 0,95 | 56 | 1 | 1,25 | 1 | saniyede %1,2 kendini onarır |
| Nanit `armor_nanite` | 4 | 1,1 | 75 | 1 | 1 | 0,8 | (mevcut) |

Çarpanlar hasar türü çarpanının (`combat.json`: zırha enerji 0,6, patlayıcı 1,4) üstüne gelir. Yeni beş malzeme kodla çizilir
(`ShipView.Materials.cs`, dosya yok); palet simgesi de kodla üretilir.

## Silahlar

| Parça | T | Tür | Hasar × hız | Menzil | Ana fark | Kıyas (aynı kademe) |
|---|---|---|---|---|---|---|
| Saçma topu `scatter_cannon` | 1 | kinetik | 8×6, 0,8/sn | 20 | menzil sonunda hasar %35; dip dibe 38/sn | top 30/sn, menzil 40 |
| Ağır saçma `scatter_t3` | 3 | kinetik | 10×11, 0,85/sn | 22 | aynı, dip dibe 93/sn | ray topu 60/sn |
| Gatling `gatling` | 2 | kinetik | 3,4, 15/sn | 30 | 2,5 sn'de hızlanır (%30'dan), 5° saçar; tam hızda 51/sn | otomatik top 40/sn |
| Vulkan `gatling_t4` | 4 | kinetik | 6,5, 18/sn | 36 | 3 sn'de hızlanır; tam hızda 117/sn | plazma 96/sn |
| Gatling tareti `turret_gatling` | 3 | kinetik, taret | 4,2, 12/sn | 32 | 2 sn'de hızlanır; 50/sn | ağır taret 110/sn (3×3) |
| Keskin nişancı `sniper_cannon` | 2 | kinetik | 80, 0,3/sn | 90 | menzil sonunda hasar %150; 24-36/sn, tek atış 80 | füze menzili 75 |
| Gauss keskin nişancı `sniper_t4` | 4 | kinetik, ray | 210, 0,3/sn | 110 | zırh deler; 63-95/sn | kuşatma topu menzili 80 |
| Darbe lazeri `pulse_laser` | 2 | enerji | 17 × 4'lü darbe | 36 | 4 atış, 1,1 sn bekleme; 46/sn | lazer T2 48/sn (atış 8) |
| Ağır darbe lazeri `pulse_laser_t4` | 4 | enerji | 29 × 5'li darbe | 50 | 100/sn | lazer T4 98/sn |
| Kalkan bozucu `disruptor` | 2 | enerji | 14, 3/sn | 40 | kalkan ×2, zırh ×0,5, gövde ×0,4 | kalkana 126/sn etkili |
| Isıl mızrak `thermal_lance` | 3 | enerji | 30, 2/sn | 20 | zırh ×2,5 (enerjinin zırh cezasını aşar), kalkan ×0,6 | zırha 90/sn etkili |
| Plazma püskürtücü `plasma_thrower` | 3 | enerji, plazma | 5,5, 12/sn | 16 | yanık bırakır, 9° saçar, menzil sonunda %60 | 66/sn |
| Roket salvosu `rocket_salvo` | 2 | patlayıcı | 32 × 6'lı salvo | 60 | güdümsüz, 6 sn dolum; salvo 192 | füze rafı 34 / 2,2 sn |

Yeni `PartDef` alanları: `spinUp`, `burst`, `burstPause`, `jitter`, `rangeDamage`, `vsShield`, `vsArmor`, `vsHull`, `shotLoad`
(mürettebat ikmal yükü; şeritli silahlarda 0,2), `kineticResist`, `energyResist`, `spool`. `SustainedRate` darbe beklemesini sayar;
hasar/sn, ısı ve ikmal hesapları bunu kullanır.

## Teknolojiler

| Çağ | Teknoloji | Açtığı |
|---|---|---|
| 2 | `t_rotary` | gatling |
| 2 | `t_marksman` | keskin nişancı topu |
| 2 | `t_pulse_optics` | darbe lazeri, kalkan bozucu |
| 2 | `t_composites` | kompozit, seramik |
| 2 | `t_pulse_drive` | darbe motoru |
| 2 | `t_missiles` (mevcut) | + roket salvosu |
| 3 | `t_servos` (mevcut, boştu) | gatling tareti |
| 3 | `t_close_assault` | ağır saçma, ısıl mızrak, plazma püskürtücü |
| 3 | `t_dense_alloys` / `t_lattice` (Orun 20) / `t_bio_plating` | yoğun alaşım / kristal / canlı plaka |
| 3 | `t_nuclear_drive` / `t_ion_grid` | nükleer termal / iyon dizisi |
| 4 | `t_gauss` | vulkan, gauss keskin nişancı |
| 4 | `t_lances`, `t_fusion_drive` (mevcut) | + ağır darbe lazeri, + füzyon meşalesi |
| 5 | `t_gravitics` | çekim sürücüsü |

Saçma topu T1, baştan açık. Yükseltme zincirleri (`Upgrades.Chains`): saçma, gatling, keskin nişancı, darbe lazeri.

## Görüntü

- Motor alevi: `game/scripts/EngineFx.cs` (teknolojiye göre biçim), renk/boy `EmitView.FlameStyle`; iz `ShipFx.cs`.
- Mermi: `CombatFx.ArsenalShot`; isabet: `CombatFx.SpawnInner` yeni durumlar.
- Parça çizimleri: `tools/artgen/racearms.py` (raceparts.py sonunda yüklenir; 14 çizim × 6 ırk, kademe sürümleri renk değişimi).
- Bulutta: `-- --autopilot --arsenal-demo=engines|weapons|armor`.

## Bilinen eksikler

- Denge ölçülmedi; yapay zekâ gemileri ve hazır gemiler yeni parçaları kullanmıyor (ShipGen ve RaceKit güncellenmedi), yani düşmanda görünmezler.
- Kalkan bozucu, plazma püskürtücü ve roket salvosu çizimlerinde ırk farkı yalnız taban levhasında.
- Dönen namlu hızı ve darbe sayacı kayda yazılmaz (yükleyince sıfırdan başlar).
- Uzak (soyut) savaş çözümü menzil hasarını ve katman çarpanlarını bilmez; yalnız sürekli hasar/sn'yi görür.

## Ateş etme animasyonları (v0.62)

Kullanıcı 15.12: "tüm silahlarda ateş ederken ateş etme animasyonu"; "mermi daha dünyadaki mermiler gibi, lazer ise daha enerji atımı gibi gözükmeli". Hepsi kodla (karar 385), yeni doku yok: `game/scripts/ShipView.Fire.cs`.

Aile `ProfileOf(PartDef)` ile etiketten seçilir (`FireKind`):

| Aile | Silahlar | Animasyon |
|---|---|---|
| Cannon | top, top T2, flak, hazine/savaş beyi topu dışındaki kinetikler | namlu geri teper, pirinç kovan, namlu dumanı, namlu kızarması |
| Heavy | 3 kare ve üstü ya da `heavy`/`kor` kinetik | daha uzun geri tepme, iri kovan, yandan buhar |
| Gatling | gatling, vulkan, gatling tareti | dönen namlu demeti (hız `Ship.Spin`), kovan seli, kızaran namlu |
| Sniper | keskin nişancı topu | uzun geri tepme, gecikmeli iri kovan (sürgü), yandan buhar, dürbün parıltısı |
| Rail | `rail` etiketli (ray topu, gauss, kuşatma topu, buz mızrağı...) | bobinler sırayla dolar, atışta boşalır, raylarda ark, mavi buhar |
| Scatter | saçma topu | sert geri tepme + pompa (ikinci vuruş), kırmızı kartuş, geniş duman |
| Laser | lazerler, Mavi ışın | geri tepme yok; kondansatör hattı dolar, mercek parlaması, açılan halka, soğutma kanatları |
| Pulse | darbe lazeri | atım lambaları (kalan atım kadar yanar, arada sırayla dolar) |
| Arc | kalkan bozucu, iyon topu, Orun çanı, Kül tozu | çatal uçları arasında ark, atışta halka |
| Plasma / Thrower | plazma, ısıl mızrak, nova; plazma püskürtücü | büyüyen küre atışta çöker; akkor namlu, tahliye ızgarası, buhar; püskürtücüde pilot alevi |
| Lance | boşluk/muhafız/pulsar/omurga mızrağı | boydan boya yürüyen ışık düğümleri, daralan odak halkası, geri yayılan dalga |
| Missile / Salvo / Silo | füze rafı, torpido; roket salvosu/kovanı; füze silosu | kapak kanatları açılır-kapanır, tüp içi kor, geri püskürme; salvoda dolu/boş tüp; siloda üst kapak |
| Pd | nokta savunma | yalnız uç parlaması |

- Atış anı `Fired` olayından gelir (`MainGfx` → `ShipView.NoteFired`), saat `ShipView.SimTime` (duraklatınca animasyon durur).
- Sabit silah çizimi iki dilim: arka dilim önbellekli gövde katmanında, ön dilim `Guns` katmanında kayar (`DrawPartSlice`, `FireProfile.Split`). Katman yalnız animasyon sürerken yeniden çizilir.
- Taret: kafa geri tepmesi atış olayından (enerjide %35), namlu ucunda aynı aile katmanları (`TurretFire`).
- Mermi/namlu ateşi (`CombatFx`): kinetik mermi koyu konturlu pirinç gövde + bakır burun + kısa iz, yumuşak hale yok; enerji namlu ateşi alev dili yerine beyaz mercek parlaması + iğne + halka (`Fx.Energy`). Namlu alevi boyu silaha göre (seri atan küçük, ağır büyük).
- Sadeleştirme: zum < 0,6 ya da grafik kalitesi düşükse kovan/duman/buhar/halka yok; zum < 0,3 ya da çok parçalı uzak gemide (`_lod`) hiçbiri çizilmez.
- Bulutta: `-- --autopilot --arsenal-demo=weapons:<id>,<id>,<id>,close` (üç silah yakın plan).

Bilinen eksikler: ırk çizimine göre kayan dilimin kesim yeri elle ayarlanmadı (tek oran); taretlerde ikiz namlu sırayla ateşlemez; `siege_cannon` ve `spinal_lance` demo gemisinde görüntülenemedi (aynı kod yolu, gözle doğrulanmadı); kalabalık savaşta kare hızı ölçülmedi.

## v0.64: namlu kesimi ırk çizimine göre + gerçek duman (15.12)

Kullanıcı: "Geri kayan namlunun kesim yeri her ırkın çizimine göre elle ayarlanmadı. Ayarlayalım." ve "Duman efekti gerçekten güzel
değil, gerçek bir duman gibi olması lazım; ama kullanıcı dumana boğulmasın."

### Namlu kesimi (`ShipView.GunCuts.cs`)

- v0.62 çizimi tek oranda boydan boya ikiye bölüyordu: ırk çizimine göre gövdeyi yırtıyor, kademe çerçevesi ve noktaları da kayıyordu.
- Artık her silah ailesi × ırk için elle ölçülmüş dikdörtgen (`CutTable`: kesim X0, uç X1, bant Y0-Y1; doku oranı). Yalnız namlu bandı
  kayar; gövde, dürbün, çerçeve yerinde kalır. Namlu kesim çizgisinde yuvasına GİRER (kesimin gerisi çizilmez), gövdeye binmez.
- Aileler: cannon (top + kademeleri + buz/savaş beyi/çekim), flak, gatling, scatter, pulse1 (örgü darbe), sniper, plasma, thermal, kor, siege.
  `CutFamily` çizim kimliğini aileye bağlar; çerçeveli kademe çiziminde bant çerçevenin içine kırpılır.
- Irk farkı örnekleri: Orun topunda yalnız iğne ucu geri çekilir, Korsan topunda üst namlu çubuğu, Örgü plazmada öndeki iki kutu.
- Kontrol: `python3 tools/artgen/guncuts.py cikti.png [parçalar] [geri tepme]` (solda kesim dikdörtgeni, sağda tam geri tepmiş hâl).
  Yeni silah çiziminde tabloya satır ekle; tabloda olmayan çizim eski orana (`FireProfile.Split`) düşer.
- Bilinen: ışık (emit) katmanı kaymaz; uçtaki parlama geri tepme anında yerinde kalır.

### Duman (`SmokeFx.cs`, `shaders/smoke.gdshader`)

- Oyundaki bütün duman tek yerden: namlu dumanı, mekanizma buharı, füze geri püskürmesi, hasar dumanı, patlama dumanı, füze izi, motor isi.
  Eski beş ayrı çizim (CombatFx diskleri, ShipFx çemberi, ShipView namlu diskleri, GpuFx kahverengi bulut) kaldırıldı.
- Görünüm: 8 çeşit kümeli topak dokusu (kodla üretilir, dosya yok); gölgelendirici yıldıza bakan yüzü açık, arka yüzü koyu çizer,
  topak yaşlandıkça kenarından aşınarak tutamlara ayrılır, içi yavaşça kaynar. Topak hızla çıkar, sürtünmeyle durur, yavaş genişler.
- Karakter: namlu açık gri, ince, kısa ömürlü, namlu yönünde; buhar beyazımsı, yana; hasar koyu isli sütun (gemi ilerleyince geride kalır);
  patlama önce kor rengi sonra koyu gri, iri ve uzun; iz soluk ince. Enerji silahı duman çıkarmaz (v0.62 kuralı).
- Sınırlar (boğmasın): toplam topak tavanı kaliteye göre 50/100/160; namlu ve iz dumanı tavanın %60'ında, hasar %80'inde kesilir;
  aynı yere en çok 3-7 topak (yerel yoğunluk); kare başına en çok 24 üretim; zum 0,6 altında namlu/buhar/iz yok, 0,3 altında yalnız patlama;
  düşük kalitede namlu dumanı yok; tepe saydamlığı en çok 0,5; gemi başına hasar dumanı saniyede en çok 2-3,6 topak (eskiden 9+);
  seri atan silah her atışta değil 2-6 atışta bir tüter.
- Yeni duman kaynağı eklerken `SmokeFx.Muzzle/Vent/Damage/Blast/Trail` çağır; başka yerde duman çizme.


## v0.65: namlu parlaması kayan namluyu izler (15.12)

Sorun: geri tepme anında namlu geri kayıyor, namlu ucundaki ışık (namlu ateşi, namlu koru, çizimin ışık maskesi) yerinde kalıyordu.
- `ShipView.RecoilLocal(parça)`: namlu ucunun o anki kayması (sabit silahta `GunShift`, tarette kafa geri tepmesi). `CombatFx.Recoil` bunu Main üzerinden okur.
- Namlu ateşi (`CombatFx` Fired) artık geminin yerel çerçevesinde tutulur: her karede geminin ara değerli konumu + namlu kayması ile yeniden konumlanır, yönü gemiyle döner. Namlu koru (`Scar.Barrel`) da aynı kaymayı alır.
- Geri tepen silahın ışık maskesi (`_emit`) iki dilim çizilir (`EmitView`: `DrawGunBody` + `DrawGunBarrel`); namlu bandındaki ışık namluyla kayar.
- Namlu dumanı bilerek dünyada kalır (v0.64).
Doğrulama: yalnız Kehribar top, 60 kare/sn kare dizisi. Diğer aileler aynı koddan geçer, tek tek izlenmedi.
