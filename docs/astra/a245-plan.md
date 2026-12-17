# Uzay A245 · Sanat, mekanik ve oynanış kabulü

## A238–A245 · Güverteden tersaneye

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
| A245 | Aşağıdaki kabul ölçütlerini ve [derleme adımlarını](../../tools/a245/README.md) kullan. |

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

[Çalışma zamanı denetimi](../../tools/a245/Tests/acceptance.py) motor günlüğünü ve geçici kayıtları denetler. Bu kabulde yalnız işlevsel senaryolar çalıştırılır.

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

## A245 kabul sonuçları

- 1.191 .NET testi ve 26 Python testi geçti. Ölçüm aracına ait bir test kapsam dışı kaldı.
- Godot içinde 35 oynanış senaryosu, 43 aydınlatma kontrolü ve 28 oda yerleşimi kontrolü geçti.
- 714 temel SVG, 1.215 katman dosyasına derlendi. Dört yönde 4.860 denetimde hata bulunmadı.
