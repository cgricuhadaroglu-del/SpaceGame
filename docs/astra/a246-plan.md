# Uzay A246 · Sanat, mekanik ve oynanış kabulü

## A246 · Mühimmat, enerji ve seyir

- Limanda **Ticaret rotaları** sekmesinden 30 krediye 20 mermi alabilirsin. Kapalı kutu bir ambar birimi kullanır. Ayrı ambarı olmayan küçük gemilerde kutu, köprüdeki dolapta taşınır ve gövdenin mevcut kapasitesinden düşer.
- Gemide **Tayfa → Üretim ve hasar** bölümünden mermi kutusu sipariş et. Üretici, bir alaşımdan bir kutu çıkarır. Şarjörde 20 yer açıldığında erişilebilir kutu yüklenir. Otomatik liman ikmali yalnız eksik kalan mermileri ücretlendirir.
- **İkmal odaları** ekranında reaktörün hücre kapasitesini ve saniyedeki üretimini izle. Tayfa, motor ve lazerin yerel deposuna sefer başına bir hücre bırakır. İtiş gücü kesildiğinde motor hücre harcamaz.
- Kariyerin ilk adımından itibaren **M** ile haritayı aç. Sistem haritasında altın işareti seçip **Uçuşta işaretle** komutunu kullan. Yol biliniyorsa bir sonraki açık kapıyı görürsün. Konumsuz adımlarda görev günlüğüne bak. Harita, keşfedilmemiş sistemin koordinatını göstermez.
- Son Vardiya’da dönüşten önce ikinci sinyali izleyebilirsin. Ek hedefi alıp limana dönmek 120 kredi daha kazandırır. Tersanede sökülen parçayı, yeni kaplamanın gelişini ve kalkış öncesi denetimi izle.

### Reaktörler

| Model | Ayak izi | Hücre kapasitesi | Hücre/sn |
| --- | --- | --- | --- |
| Küçük | 2 × 2 | 5 | 1,4 |
| Büyük | 3 × 3 | 10 | 4 |
| Füzyon | 3 × 3 | 10 | 7 |
| Ana gemi | 4 × 4 | 17 | 8,5 |
| Çekirdek | 5 × 5 | 18 | 23 |

Kapasite oda alanına, dolum hızı modelin güç çıkışına bağlıdır. Bir hücre bir birim enerji sağlar. Hedefte dört birimlik yerel depo vardır. Aynı şarj noktasına bir defada tek taşıyıcı gider. Tükenen motor, ilk hücre gelene kadar itiş sağlayamaz.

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
| A246 | Aşağıdaki kabul ölçütlerini ve [derleme adımlarını](../../tools/a246/README.md) kullan. |

## Sürüm ölçütleri

- İş başındaki tayfa, tezgâh ve taşınan yük aynı görev kaydını kullanır. Dinlenme düzeni yalnız görüntüyü etkiler. Duraklatmada hareket durur. Enerji kesintisinde ark söner ve stok yoksa rafta sahte yük kalmaz.
- İsabet bir kez gösterilir. Plazmanın devam eden yanması yeni namlu darbesi üretmez. Uyarı lambası yangın sönünce ve hasar giderilince kapanır. Tam kopan parçaya eski bağlantı çizilmez.
- Atölyede ortak geçiş yoğunluğu yalnız seçilen taşıma türünü sayar. Kırmızı bağlantı kesik yolu gösterir. Bir üye bile çakışırsa simetrik grup taşınmaz.
- Tersane yalnız uygun bağlantıya oturur. Görsel trafik pazara ve kayıtlı gemi sayısına yazmaz.
- Üretimde eksik girdi veya dolu çıktı deposu malzeme kaybettirmez. Uzaktan güncel envanter okunmaz.
- Filo taktiği özel emirleri korur. Kayıt yüklemesi görev seçimini korur ve teslim ödülü yalnız bir kez alınır.
- Yalnız elle tasarlanmış kareler ile köşegenden ayrılmış yarım kareler kullanılır. Her kaynak katman motor içinde dört yönde kontrol edilir.

İşlevsel kabul için `acceptance.py` komutuna `--gameplay` eklenir. Performans ölçümü bu sürümün kabul kapsamı dışındadır. Windows paketinin PCK, Grid ve yönetilen oyun dosyaları Linux üzerinde Godot 4.7.2 .NET ile çalıştırılır. Yerel Windows açılışı açık kalır.

## Önceki aşamalardan korunan davranışlar

| Aşama | Deneme | Beklenen sonuç |
| --- | --- | --- |
| A227–A228 | Dış zırhı, konsolları ve üç farklı yükü yakından incele | Birleşimler sağlam plakalarda kalır. Yük raftan ele, elden teslim noktasına geçer. |
| A229–A230 | Kalkan, patlama ve F7 / F8 / F9 görünümü | Hasar ve alev gerçek olaylarla başlar. Atölye uyarısı tasarımı tek başına değiştirmez. |
| A231–A232 | Harita, geçit, atmosfer, maden, ticaret limanı ve fabrika | İşaretler seçimi izler. Kilit kapanmadan vinç ve bakım başlamaz. |
| A233–A234 | İki kanat, merkez ve beşinci kayıt | Özel görevler korunur. Önceki kararlar kilidi belirler ve iki sonuç yalnız bir kez ödül verir. |
| Önceki kabul | Uzak gemiler, mermiler, tayfa yolları ve tam kabul | Görüş sınırları yakın parçayı kesmez. Rota ve vuruş sonuçları korunur. Hız, gerçek geçen süreden hesaplanır. |

## Regresyon kontrolü

| Alan | Hatanın yeniden üretimi | Beklenen sonuç |
| --- | --- | --- |
| Geçit | Aynı kapıyı merkezden ve açıklığın dışından dene | Sistem yalnız ilkinde değişir. Diğerinde varış ve kayıt adımları atlanır. İki durumda da saat eski durumuna döner. |
| Tayfa | Bölme koparken iç görünüm ve taktik planı karşılaştır | Kopmuş konumda mürettebat, taşınan yük, tıklama alanı veya açık geçiş kalmaz. |
| Zırh | Hasarın kademesini değiştirmeden en zayıf hücreyi değiştir | İz yeni hücreye taşınır. Tamir eski sıcak noktayı canlandırmaz. |
| Atölye | Çift genişlikteki grubu dört kez döndür, özdeş seçilmemiş parçayla çakıştır | Grubun toplam konumu korunur. Çakışma kısmi değişiklik bırakmaz. |
| Filo | Hedefe odaklı refakatçileri çağır | Eski ateş ve yol emirleri devam etmez. Özel emirler korunur ve dost seçilmez. |
| Ticaret | Birim satış ve 25 adet satış tutarını karşılaştır. Kaydı 10 dakika yaşlandır. | Satış tahmini stok seviyesini izler. Eski fiyatın yaşı görünür, toplu kâr gösterilmez. Yerel işlem engellenmez. |
| Sanat | Kullanılmayan tanım, görünmez çizim veya döngülü referans ekle | Derleyici geçersiz çizimi reddeder. Görünür parçaların oranı ve dönüşü korunur. |
| Kapanış | Normal menü çıkışı ile otomatik çekim sonunu ayrı sına | Kayıt sesini son örneğine kadar koru. Çıkışta ses veya kaynak sızıntısı olmamalı. |

[Çalışma zamanı denetimi](../../tools/a246/Tests/acceptance.py) motor günlüğünü ve geçici kayıtları denetler. Bu kabulde yalnız işlevsel senaryolar çalıştırılır.

## Oynanış ve kabul

| Alan | Oyun içi kontrol | Kabul ölçütü |
| --- | --- | --- |
| Güverte | Aynı koridorda mermi, enerji ve füze taşımasını izle | Yük, hareket ve teslim stokla eşleşir. İnce kapılar geçişe tepki verir. |
| Bataryalar | Aynı gövdede standart ve karma teçhizatla ateş et | Top sürgüsü, lazer, döner namlu, füze ve raylı top atış anıyla uyumludur. |
| Hasar | Komşu plakaların vurulması, bölüm kopması ve onarım | Kopan hücreler yinelenmez. Tam onarımdan sonra hasarlı kaplama kalmaz. |
| Atölye | Seç, taşı, takas et, geri al | Çakışan grup bütünüyle reddedilir. İkmal yoğunluğu ayrı tüketicileri sayar. |
| Filo | Kanatlar, merkez, çekilen gemiler ve dört refakatçi | Pilotun ve görev gemilerinin komutları korunur. Grupsuz küçük çatışmalar eski manevrayı kullanır. |
| Ticaret | Birden çok birim al ve sat, rota çiz | Her stok adımı toplamı etkiler. Uzak fiyatın yaşı görünür. Geçersiz miktar stok veya krediyi değiştirmez. |
| İlişkiler | 200, 600 ve 1.200 kredilik işlemleri karşılaştır | Dost, rakip ve Orun etkisi aynı kuralları kullanır. Önizleme itibar ve krediye yazmaz. |

## A246 kabul sonuçları

- 1.230 .NET testi ve 26 Python testi geçti. Zamanlama aracına ait bir Python testi kapsam dışı kaldı.
- Paketle gelen oyun verileri ve yönetilen kitaplıklarla Linux üzerinde Godot .NET kullanıldı. 48 oynanış senaryosu, 43 aydınlatma ve 28 oda yerleşimi kontrolü geçti.
- 725 temel SVG, 1.226 katman dosyasına derlendi. Dört yönde 4.904 denetimde hata bulunmadı.
- On iki gemi tasarımında mühimmat ve hücre stokları kayıt dönüşünde karşılaştırıldı. Ana görevin 73 adımı ayrı test durumlarında yüklendi. Adım numarası, hedef, erişilebilir kapı ve mevcut rota korundu. Bu kontrol bütün seçenekleri baştan sona oynama süresini kapsamaz.
- Windows üzerinde doğrudan açılış denenmedi. Performans ölçülmedi.
