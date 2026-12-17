# Uzay A235 · Genel kabul

## Birleşik sürümün kapsamı

| Aşama | Deneme | Beklenen sonuç |
| --- | --- | --- |
| A227–A228 | Dış zırhı, konsolları ve üç farklı yükü yakından incele | Birleşimler sağlam plakalarda kalır. Yük raftan ele, elden teslim noktasına geçer. |
| A229–A230 | Kalkan, patlama ve F7 / F8 / F9 görünümü | Hasar ve alev gerçek olaylarla başlar. Atölye uyarısı tasarımı tek başına değiştirmez. |
| A231–A232 | Harita, geçit, atmosfer, maden, ticaret limanı ve fabrika | İşaretler seçimi izler. Kilit kapanmadan vinç ve bakım başlamaz. |
| A233–A234 | İki kanat, merkez ve beşinci kayıt | Özel görevler korunur. Önceki kararlar kilidi belirler ve iki sonuç yalnız bir kez ödül verir. |
| A226 ve A235 | Uzak gemiler, mermiler, tayfa yolları ve tam kabul | Görüş sınırları yakın parçayı kesmez. Rota ve vuruş sonuçları korunur. Hız, gerçek geçen süreden hesaplanır. |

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

[26 senaryolu çalışma zamanı denetimi](../../tools/a235/Tests/acceptance.py) motor günlüğünü ve geçici kayıtları denetler. Ekran görüntülerini, ses akışını ve Windows performansını ayrıca değerlendir.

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

## Performans ve sanat

| Alan | Beklenen davranış | Sınama |
| --- | --- | --- |
| Simülasyon | Geçici tahsisler azalır. Hedef sırası, çarpışmalar ve mürettebat kuralları korunur. | Çözüm testleri ve dört filo yoğunluğu |
| Gökyüzü | Sabit kamerada uzak katmanlar paylaşılır. Hareket ve boyut değişikliği geçerli görüntüyü yeniler. | Sabit ve hareketli kamera kayıtları |
| Filo | Yalnız uygun gemiler sağlam gövdeyi paylaşır. Her geminin ateşi ve kalkanları canlı kalır. | 10, 25, 50 ve 100 gemiyle ayrı karşılaşmalar |
| Zırh | Bağlantılar plaka sınırlarıyla uyumludur. Boya ve hasar görünür kalır. | Altı kruvazör, atölye ve yakın plan |
| Malzemeler | Seramik, titanyum, yama metal, biyolojik zırh, pişmiş plaka ve kristal farklı tepki verir. | Yüzey katsayısı ve ışıklandırma testleri |
| Motor | Büyük ve küçük motorun kapakları farklıdır. Pompa ve ısı kanalları motor durumuna bağlıdır. | Poyraz dış görünüm ve kalkış |
| Sanat | Sadece kare ve dik ikizkenar yarım kare kullanılır. Halka görünümü parçalarla kurulur. | Kaynak şekiller, dört yön ve paket taraması |

Windows x64 üzerinde 1920 × 1080 çözünürlükte hedef 60 FPS. Ölçüm için 36 kare ısınma ve 96 karelik zaman dizisi kullan. Görüntü kaydının hızı ve simülasyon adımı performans sonucu sayılmaz. Linux yazılım çizimi ile yerel Windows sonucunu ayrı tut. Yerel Windows ölçümü açık kalır.

[Derleme ve testler](../../tools/a235/README.md) · [Görsel kontrol noktaları](a235-gorsel-referanslar.md)
