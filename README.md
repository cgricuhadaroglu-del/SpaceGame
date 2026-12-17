# Uzay · A246

Uzay, yukarıdan görünümlü ve duraklatılabilir bir uzay strateji oyunudur. Kapılardan geçerek sistemleri keşfet, maden topla, ticaret yap, gemini tasarla ve filonu yönet.

**Windows x64** için geçerli paket `SpaceGame-A246-Win64.zip`. ZIP dosyasının tamamını yeni bir klasöre çıkar ve `Uzay.exe` dosyasını aç. `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı. Kurulu bir önceki sürüm gerekmez. Mevcut kayıtlarının yedeğini al.

## A246 · Mühimmat, enerji ve seyir

- Limanda **Ticaret rotaları** sekmesinden 30 krediye 20 mermi alabilirsin. Kapalı kutu bir ambar birimi kullanır. Ayrı ambarı olmayan küçük gemilerde kutu, köprüdeki dolapta taşınır ve gövdenin mevcut kapasitesinden düşer.
- Gemide **Tayfa → Üretim ve hasar** bölümünden mermi kutusu sipariş et. Üretici, bir alaşımdan bir kutu çıkarır. Şarjörde 20 yer açıldığında erişilebilir kutu yüklenir. Otomatik liman ikmali yalnız eksik kalan mermileri ücretlendirir.
- **İkmal odaları** ekranında reaktörün hücre kapasitesini ve saniyedeki üretimini izle. Tayfa, motor ve lazerin yerel deposuna sefer başına bir hücre bırakır. İtiş gücü kesildiğinde motor hücre harcamaz.
- Kariyerin ilk adımından itibaren **M** ile haritayı aç. Sistem haritasında altın işareti seçip **Uçuşta işaretle** komutunu kullan. Yol biliniyorsa bir sonraki açık kapıyı görürsün. Konumsuz adımlarda görev günlüğüne bak. Harita, keşfedilmemiş sistemin koordinatını göstermez.
- Son Vardiya’da dönüşten önce ikinci sinyali izleyebilirsin. Ek hedefi alıp limana dönmek 120 kredi daha kazandırır. Tersanede sökülen parçayı, yeni kaplamanın gelişini ve kalkış öncesi denetimi izle.

## A238–A246 · Güverteden tersaneye

| Sürüm | Oyunda dene |
| --- | --- |
| A238 | Güvertede topçunun kolunu, teknisyenin aletini ve elde taşınan yükü izle. Köz’de üretim bandı ile presin aynı sırayı izlediğine bak. Hasarlı odalarda acil durum lambaları yanar. |
| A239 | Lazer, kinetik top, füze ve plazma darbelerini karşılaştır. Reaktör isabetlerinde patlamaları, gövde ayrılmasını ve soğuyan enkazı izle. |
| A240 | Atölyede Ctrl+M ile ayna eşlerini seç. Ctrl+I seçimi tersine çevirir. F7 önizlemesinde Ctrl+Enter ile eksik eşleri ekle. Ctrl+Alt+↑ veya ↓ ile eşleri aç veya yaklaştır. Ctrl+Z işlemi geri alır. |
| A240 | F9 ile enerji, mühimmat ve tayfa ulaşımını ayrı incele. N ile sıradaki hedefe geç. F4 uçuş kontrolünü, F5 deneme uçuşunu ve F6 deneme savaşını açar. |
| A241 | Dördüncü bağlantı çifti olan istasyonlarda montaj kızağını bul. Kaplama, kaynak, kalkış ve bakım sırasını diğer yanaşma trafiğiyle birlikte izle. |
| A242 | Limanda girdi ve ürün satırlarına bak. Stok tahmini bir dakika boyunca yalnız yerel üretimi ve tüketimi dikkate alır. Sonraki alım satımlar ve harici olaylar tahmini değiştirebilir. |
| A243 | Filonun seçtiği hedefi ve kanat dağılımını izle. Baskı altındaki bir geminin geri çekilişine refakatçiler karşılık verir. |
| A244 | I ile kaptan panelini aç. Vardiya sekmesinde çağrıyı izle, röleye 12 metre yaklaş ve Suna’nın son iletim hakkını nasıl kullanacağını seç. İşaretçiyi veya bordroyu alıp limana dön. |
| A246 | [Kabul planı](docs/astra/a246-plan.md) ve [derleme adımları](tools/a246/README.md) bu paketin denetimlerini içerir. |

## Atölye kapıları ve tayfa erişimi

Serbest atölyede çift kanat simgeli **Kapılar** düğmesini seç. Ortak duvarın iki yanındaki turkuaz işaretler geçiş yönünü gösterir. **Yolu dene** açıkken iki hücreye tıkla. Yön işaretleri kalkar ve tayfanın kapıdan geçişini izleyebilirsin.

Tayfanın ulaşamadığı odalarda turuncu köşe işaretleriyle uyarı simgesi görünür. Uçuşta tehlikeli geçitlerin iki ucundaki ışıklar mercan rengine döner. Örgü’nün Çekirdek tasarımındaki küçük reaktör bir hücre sola taşındı. Gemi değerleri korunurken beş reaktörün tamamı onarılabilir hâle geldi.

## Filo, güverte ve keşif

**Atölye** – Poyraz’ı aç. F7 ile seçimin simetrisini denetle ve boş eşleri tamamla. F8 ile alternatifi olmayan kapıları, F9 ile ikmal hatlarını gör. N sonraki bulguya geçer. Ctrl+Z son düzenlemeyi geri alır.

**Uçuş** – Zırh kuşakları, birleşimler, kapaklar ve servis konsolları gövdenin ve odaların durumunu izler. Yakınlaşınca tayfanın elindeki bataryayı, top mermisini veya füzeyi takip edebilirsin. Lazer odağı, kalkan kırılması ve patlama katmanları aynı kare ve yarım kare kuralına uyar.

**Keşif** – Haritada geçidi veya maden sahasını seç. Gaz devlerini, kıyıları ve kristal damarlarını yakından incele. Limanda frenleyen gemiyi kilitler tutar. Vinç, bakım dronu ve fabrika kalıpları ayrı aşamalarda çalışır.

**Filo** – Kanatlar hareketli hedefi çevrelerken merkez baskı kurar. Ağır hasarlı gemiler çekilir. Uzak gemilerin küçük donanımı ekran boyutuna göre sadeleşir. Görünmeyen mermilerin çizimi atlanır, çarpışmaları işlemeye devam eder.

**Kaptan** – I ile kaptan panelini aç. Dört kaydı tamamladıktan sonra Beşinci dinleyici dosyasını başlat. Eski kayıtların sahiplerine göre alıcıyı ayarla. Hatalı kilit ilk yanlış kanalı gösterir. Limana dönünce dosyayı arşive açabilir veya tayfaya bırakabilirsin.

[Oyun içi kabul planı](docs/astra/a246-plan.md) · [Tekrarlanabilir testler](tools/a246/Tests/acceptance.py)

## Filo komutları, ticaret ve ilişkiler

**İstasyonda** Ticaret rotaları sekmesinde mal ve adet seç. Alış ve satış toplamı her birimin stok üzerindeki etkisini içerir. Uzak istasyonlardaki fiyatın ne zaman kaydedildiğine bak. Rota çiz ile hedefi belirle. Ekrandaki tahmini brüt fark yol masraflarını ve varışa kadar değişebilecek fiyatı içermez.

**İlişkiler** sekmesinde 200, 600 veya 1.200 kredi seç. Ev sahibinin yanında diğer cumhuriyetler için de itibar değişimini görebilirsin. Bu bir önizlemedir. Ödeme düğmesi, varsa, yerel aranma cezasını gerçekten öder.

**Filo uçuşunda** en az bir faal refakatçin varsa üst komut sırasını veya Ctrl+Shift tuşlarıyla birlikte aşağıdaki tuşları kullan.

| Tuş | İşlev |
| --- | --- |
| Y | Dolu gruplar arasında geç |
| U | Dizilişi değiştir |
| I | Odak ateşini aç veya kapat |
| O | Etkin grubu seçili düşmana yönlendir |
| P | Refakatçileri geri çağır |

**Atölyede** bir parçayı seç. Ctrl+J aynı parçaları, Ctrl+Shift+J aynı kategoriyi seçer. Alt ile I, J, K, L sırasıyla yukarı, sola, aşağı ve sağa bir hücre taşır. Alt+Shift ile aynı yönler komşu ve aynı ölçüdeki iki parçayı takas eder. Ctrl+Z işlemi geri alır. İkmal görünümünde en uzun rota, ortak hücreler ve ulaşılamayan tüketiciler gösterilir.

**Güvertede** taşıyıcının mermi, enerji veya füze yüküne bak. Dış görünümde lazerin odaklayıcıları, topun sürgüsü, füze kapakları, raylı top ve döner namlu kendi atış döngülerini izler. Kırılan hücrelerin kenarları soğur. Ayrılan parçalar geminin hareketini devralır.

## Uçuşa başlama

[Etkin sürüm planı ve kabul ölçütleri](docs/astra/a246-plan.md)

**Gemiye yaklaştığında** zırhın birleşme noktalarına, gömülü kanallara ve motor kapaklarına bak. Aynı parçayı altı medeniyetin kruvazörlerinde karşılaştır. Motor yükü değişirken pompa, soğutma ışıkları ve egzoz çevresindeki yansımayı izle.

**Kalabalık savaşlarda** uzaktaki sağlam gemiler aynı zırh çizimini paylaşabilir. Hedef seçtiğinde veya bir gemi hasar aldığında o geminin parçaları ayrı işlenir. [10, 25, 50 ve 100 gemilik denemeler](tools/a246/README.md#a246-çatışma-ve-görüntü-sınaması) için kayıtlı kariyer gerekmez.

**Ana menü** üzerinde altı armadan birine tıkla. Aynı kruvazörün dış kaplamasını ve güvertesini karşılaştır. Önizlemedeki seçim kayıtlı filonu değiştirmez.

**Poyraz / Atölye** ile hazır bir gemi aç. Motorlar bölümünden bir parça seçip geminin kıçına getir. **R** ile döndür. Alt sırada ölçüyü, açıyı ve yerleşim sonucunu izle. Dolu hücredeki uyarıyı görmek için motoru gövdenin üstüne getir. **Home** gemiyi yeniden ortalar. **F5** deneme uçuşunu başlatır.

**Uçuşta** sağ alttaki radarın üzerine gelerek mesafeyi ölç. Sol tıkla kamerayı o bölgeye taşı. Komut satırındaki **Tümü** ile diğer kısayolları aç. Çatışmada gövde, kalkan ve mühimmat göstergelerini takip et.

## Medeniyetler

**Filo hangarı → Medeniyetler** yolunu aç ve soldan bir kruvazör seç. **Güverte** ile iç planı, **Dış kaplama** ile zırhı karşılaştır. **İstasyonu göster** düğmesi aynı medeniyetin limanına geçer.

| Medeniyet | Kruvazör | Hangardaki istasyon | Ayırt edici ayrıntı |
| --- | --- | --- | --- |
| Mavi Birlik | Damla | Ticaret merkezi | Mavi camlı beyaz seramik kuşak |
| Kehribar Cumhuriyeti | Örs | Maden karakolu | Çelik destekler ve çapraz ikaz şeritleri |
| Korsanlar | Hurda | Sınır durağı | Eşleşmeyen yamalar ve açıktaki bağlantılar |
| Orun | Hilal | Orun durağı | Yeşil damar ağı ve mor kristal yuvaları |
| Kül | Kıymık | Dökümhane | Bazalt plakalar arasında kor yarıkları |
| Sayıcılar | Kafes | Fabrika | Siyah beyaz hücreler ve kırmızı sinyal grupları |

**Uçuşta** gaz devlerinin bantlarına, buz ve okyanus dünyalarının farklı bulut katmanlarına, çöl kuşaklarına, kayalık arazilere ve lavın gece tarafındaki ışığına bak. Yıldızın yönüne ve uydu hizasına göre yüzeyde gölge oluşur. Gezegenin arkasına geçen ay örtülür. **Sistem haritası** gezegenleri daha küçük ölçekte gösterir.

## Maden kuşakları

1. **Tab** ile haritayı aç. **Sistem haritası** içinde **Madenler** düğmesine bas. Bir kuşak seçip kalan miktarları incele. **Uçuşta işaretle** ile en bol bulunan kaynağın bir yatağını hedefle.
2. Madencilik lazeri ve boş ambarı olan bir gemiyle yaklaş. Menzile girince **F** tuşunu basılı tut. Her kesimde kayanın dış hattı değişir. Işınlar çalışır durumdaki lazerlerden kopacak hücreye uzanır.
3. Her beş birimlik kazıda açığa çıkan parlak parçaya 45 saniye içinde yaklaş. Ambarda yer varsa parça toplanır. Demir, bakır, buz, kristal ve boşluk parçası için ayrı damar desenleri bulunur.

### Uzay haritası

Sınır Karakolu’ndan madenlere doğru ilerle. Yakındaki parlak yıldızlar hızla geride kalırken uzak yıldız kümeleri ve gaz kuşakları daha yavaş kayar. Bir sisteme döndüğünde gökyüzündeki desenler aynı konumdadır.

- **Sistem haritası** için Tab ile haritayı açıp Sistem haritası düğmesine bas. Tekerlekle işaretçinin çevresine yakınlaş, sol tuşla sürükle ve çift tıklayarak görünümü sıfırla. Yörüngeleri kapatıp iyon bulutsusuyla görüşü azaltan sisi ayırt et.
- **Bölge bilgisi** için işaretçiyi yıldız, radyasyon kuşağı, sis veya bulutsu üzerinde tut. Bulutsuların ve sisin etki sınırları simülasyonla aynı yerde kalır. Rota vermek için istasyon veya kapı seç.
- **Yüzey hareketi** için yıldızın kenarındaki plazma halkalarını ve içindeki koyu lekeleri izle. Kırmızı, turuncu, sarı, beyaz ve mavi yıldızlar farklı renklere sahiptir. Boşluk tuşuyla duraklatınca yıldızın yüzeyi de durur.

## Yaşayan istasyonlar

Sınır Karakolu’na yakınlaş. Mavi kılavuzlar kuryeyi hangara yönlendirir. İki kepenk açılır, gemi durur ve tutucular kapanır. Yeşil ışık yanarken vincin taşıdığı konteyneri ve motorun yanına giden dronu izle. Kehribar ışık yanınca kurye önce geri çıkar, sonra yönünü değiştirir.

- Kurye ve römorkör yük alır. Yük gemisi getirdiği konteyneri hangara bırakır. Yük, işleme göre iskelede, vinçte veya gemide görünür.
- Yakındaki bakım dronu şarj yuvasından çıkar, eklemli kolunu motora uzatır ve gemi ayrılmadan önce geri döner. Boşluk tuşu servis hareketlerini duraklatır.
- Sekiz istasyon türünü karşılaştır. Maden karakolunda ters dönen kesiciler, dökümhanede sıcak presler, tarım istasyonunda sulama kolları çalışır.
- Bu ziyaretçiler görsel liman trafiğidir. Oyuncunun ticaretini, pazar stoklarını ve kayıtları değiştirmezler. Yüksek efekt kalitesinde kurye, yük gemisi ve römorkörü birlikte görebilirsin.

## Gemi içi yaşam

Filo hangarında **Poyraz** ile F5 deneme uçuşuna çık. Yaklaş ve F11 tuşunu bırak. Boşluk tuşuyla vardiyayı duraklatabilirsin.

- **Kamara ve köprü.** Tayfa dinlenirken oda arkadaşına döner, bileğindeki ekranı kontrol eder. Köprüdeki tarayıcı ve görev ışıkları güçle çalışır.
- **Görevler.** Kehribar taşıyıcıları, mavi mühendisleri ve kırmızı topçuları sırt donanımlarından tanı. Topçu göreve geçince silahın yanındaki kumandayı kullanır.
- **Geçiş ve ikmal.** Kızak depodaki yükü uzatır. Tayfa yeşil enerji hücrelerini ve turuncu mermileri silahlara taşır. Kapı sensörleri yaklaşan çalışanı algılar, kanatlar duvar içine çekilir.
- **Onarım.** Mühendis hasarlı bölmeye ulaşınca servis kapağı açılır. İki mühendis aynı bağlantıya farklı yönlerden erişebilir. İş bittiğinde bakım tepsisi içeri çekilir.

## Savaşın beş evresi

1. Mühimmat bölmesi hasar aldığında turuncu parçalar saçılır. Reaktör parçalandığında mavi bir parlama ve ardından soğuyan bir duman bulutu görürsün.
2. Top mermileri, roketler ve enerji atışları farklı izler bırakır. Lazerin ısıttığı nokta, gemi döndüğünde plakayla döner. Güverteyi açınca iz kaplamayla gizlenir. Plaka kopar veya tamamen onarılırsa iz kaybolur.
3. Kalkanın darbe alan bölgesinde iki yana dalga yayılır. Kalkan çöktüğünde parçalar dağılır. Enerji yeniden geldiğinde alan tekrar oluşur.
4. Güvertede yangının çıktığı odaya yaklaş. Tayfa söndürme işine başladığında püskürtmenin yönünü ve azalan alevleri izle.
5. Bir gemi yok olduğunda kırılan kirişleri, dağılan parçaları ve soğuyan bağlantıları görmek için çatışmayı duraklatıp yakınlaş.

## Rölantiden çatışmaya

**Filo hangarı** içinde Poyraz’ı seç. F5 ile deneme uçuşuna çık, yaklaş ve F11’i basılı tut. Gaz vermeden birkaç saniye bekle. Kıçtaki turuncu işaretli fanlar döner, soğutma ızgaraları açılır ve pistonlar hareket eder. F11’i bırakarak güverteye bak. Boşluk tuşuyla oyunu duraklatıp hareketi inceleyebilirsin.

- İtki verdiğinde motorun kanatları açılır. Egzozun uzunluğu ve rengi motor ile çekişe göre değişir.
- Hedefe ateş ederken topların sürgüsünü ve kovanları izle. Lazerin kapakları şarj durumunu gösterir.
- Tayfanın adımları ve elleri taşıdığı yüke, onarıma ve istasyondaki görevine göre değişir.
- Köz’de malzemeler teslim edilince rafineri ve pres çalışmaya başlar. Üretim ilerledikçe parça hat boyunca ilerler.
- İsabetle ayrılan bölümlerdeki plakalar ve kirişler gövdeyle birlikte döner. Sıcak kesitler soğur.

## Zırh ve hasar

Dış kaplamada levhaları birbirine bağlayan metal kilitleri ve kenarlarda boyanın altından görünen çeliği incele. Korsan arşivindeki Hurda Kruvazörü’nün kaynak izleri ile Poyraz’ın açık renkli kaplamasını karşılaştır.

Çatışmada kalkan ve silahlar yakındaki yüzeylerde kısa yansımalar oluşturur. Hafif darbede çizik, ağır darbede kararmış metal ve iç bağlantılar görünür. Kopan plakanın yerinde boşluk kalır. Komşu kenarlarda taşıyıcılar açığa çıkar. Tam onarım çatışma izlerini temizler, kaplamanın olağan aşınmasını korur.

## Gövde ve aydınlatma

Filo hangarında **Poyraz**’ı seç. Dış kaplamada reaktör yuvalarına, köprü camına ve motorların arkasındaki çelik bağlantılara bak. **F5** ile deneme uçuşuna çık. Yakın görünümde **F11** tuşunu basılı tut, itki ver ve dön. Yıldızın geliş açısı değiştikçe gölgenin levhalar arasındaki konumu değişir. Motorların yansıması itkiye, kalkan ışığı mevcut yüke bağlıdır. Yakın kamerada **F11** tuşunu bırakınca güverteye dönersin.

Hangar ve atölyede sabit bir ışık kullanılır. Böylece gemileri aynı açıdan karşılaştırabilirsin. Renk ve desen kayıtları korunur. Alt zırh sıraları geminin fiziksel sınırını değiştirmez.

## Korsanlar, limanlar ve harita

**Filo hangarı → Korsan arşivi** bölümünde on bir düşman planını incele. **Dış kaplama** ve **Güverte** aynı geminin iki görünümünü açar. **İstasyonlar** sekmesinde sekiz tesisin merkezini ve iskelelerini karşılaştır. Bu iki bölüm salt okunur. **Filon** düğmesiyle kendi gemilerine dön.

M ile galaksi haritasını aç ve **Sistem haritası** düğmesine bas. Bir istasyon veya geçit seç. Sağ panel uzaklığı, tesis seviyesini veya geçiş durumunu gösterir. Konum işareti sıkıştığında simgeden uzanan çizginin ucundaki küçük kare gerçek gemi konumudur. İşaretlediğin kapı kapalıysa rota kırmızıdır.

Uçuşta yanaşan gemiler mavi okları izler. İskele ışıkları parkta yeşil yanar. Kalkışta oklar ters yöne döner ve kehribar rengini alır.

## Filo hangarı

Ana menüden **Filo hangarı** seçeneğini aç. 12 gemiyi **Dış kaplama** ve **Güverte** görünümlerinde karşılaştır. Bir gemi seçtiğinde atölye aynı görünümle açılır. **F5** ile deneme uçuşuna çık. Yakın görünümde **F11** tuşunu basılı tutarak zırhı incele. **B** ile atölyeye dön.

Poyraz’a **Poyraz / Atölye** kısayolundan da ulaşabilirsin. Diğer 11 plana aynı modüler kaplama sistemi uygulandı. Kıskaç’ın iki maden lazerini, Hale’nin yeşil onarım işaretini ve Torna’nın açık taşıyıcılarını iki görünümde de takip edebilirsin. Parça konumları ve silah değerleri korundu. Eski kayıtların boyası kendiliğinden değişmez.

## Bu sürüm

Gövde, ekipman, tayfa, gezegen ve efektlerde iki şekil kullanılıyor. Kareler ana kütleyi, karenin köşegenden kesilmiş yarıları ise eğimli kenarları ve küçük mekanik ayrıntıları oluşturuyor. Uzun bölmelerde yük ve kaplama desenleri kare düzenini koruyor.

**Çember, halka ve yuvarlatılmış yüzeyler serbesttir.** Bunları farklı boylarda kareler ve kareyi köşegeninden ikiye bölen dik ikizkenar üçgenlerle kur. Geçit, kalkan, yörünge, gezegen ve reaktörlerde bu görünümü koru. Hazır resim, doğrudan çember veya elips çizimi ve serbest eğri kullanma.

Serbest atölyede **Kapılar** sekmesini aç. İki odanın ortak duvarına sol tıklayarak kapı ekle, sağ tıklayarak kaldır. **Yolu dene** ile başlangıç ve bitiş hücrelerini seç. Tayfa geçerken iki kanat yana çekilir. Uçuşta mavi ışık bekleme, yeşil geçiş, kırmızı tehlike anlamına gelir.

Gemi dış kaplamalarında ve istasyon iskelelerinde daha geniş çapraz taşıyıcılar var. Enerji odalarında yön işaretleri, yataklarda sabitleme kemerleri ve ambarlarda çapraz kilitler kullanılıyor.

- Gemiye yaklaştığında tayfanın taşıdığı top mermilerini, enerji hücrelerini ve füzeleri görebilirsin. Teslimatın ardından tayfa eli boş döner.
- Sistem haritasında kırmızı halka kapalı geçidi gösterir. Uçuşta 32×32 hücrelik kapının iç basamakları boyunca ilerleyen şarj ışıklarını izle.
- Sekiz istasyonun her biri 16×16 hücrelik bir plana sahip. Kurye, yük gemisi ve römorkörler plandaki iskeleleri kullanır. Yanaşırken motor izleri kısalır.
- Madencilik sırasında asteroitin dış kareleri önce eksilir. Kaydı açtığında aynı damarları görürsün.
- Çatışmadan sonra kırılmış pruvalar, omurgalar ve motorlar enkaz alanında ayrı görünür. Sıcak metalin parıltısı zamanla söner.

**I** ile kaptan paneline gir. Kayıp dokuz saniye sekmesinden dört perdeye bağlı dosyaları aç. Kaptan ve her tayfa üyesi için ayrı beceriler seç. **Tab** ile haritaya, **F4** ile görevlere, **U** ile tayfaya ve üretime ulaş.

[Görev planı](docs/astra/a246-gorev-plani.md) · [Kaptan ve tayfa becerileri](docs/astra/a246-beceriler.md) · [Görsel referanslar ve zaman kodları](docs/astra/a246-gorsel-referanslar.md)

Serbest atölyedeki on iki gemi planında kapı ve kargo düzenini değiştirebilir, üretim kuyruğunu yönetebilirsin.

[Oyuncu kılavuzu](tools/a246/GRID.txt) · [Simülasyon](src/Uzay.Sim/) · [Atölye ve uçuş](tools/a246/Source/Hooks/) · [Özgün görseller](tools/a246/grid/)

## Kaynak ve testler

Etkin dağıtım [tools/a246](tools/a246/) altında. [Derleme ve doğrulama](tools/a246/README.md) için .NET 8 SDK, Mono.Cecil 0.11.6 ve sağlama değeri doğrulanmış Windows çalışma zamanı gerekir. GitHub kaynak arşivi yürütülebilir dosyaları içermez.

```sh
dotnet test Uzay.sln
dotnet build game/Uzay.csproj
```

[Kapı ve rota testleri](tests/Uzay.Sim.Tests/DoorTransitTests.cs) büyük güverteyi, iki yönde yürümeyi, kayıt sonrasında rotayı ve batarya taşımayı kapsar.
[İkmal testleri](tests/Uzay.Sim.Tests/CourierLoadTests.cs) her yükün depodan alınmasını ve ilgili silaha ulaşmasını denetler.

## Lisans

[Kod için MIT](LICENSE) · [Sanat, ses, oyun metni ve belgeler için CC BY 4.0](LICENSE-ASSETS) · [Yazı tipleri ve diğer bileşenler](THIRD-PARTY-NOTICES.md)
