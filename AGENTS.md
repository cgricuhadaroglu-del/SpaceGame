# AGENTS.md: Uzay projesinde çalışan yapay zekâ için giriş (Astra)

Bu dosyayı ilk sen oku. Sonra aşağıdaki sırayla devam et. Hiçbir adımı atlama.

## A237 için kesin sanat kuralı

Oyundaki her nesneyi yalnız iki şekille kur. Birincisi istenen boyutta bir kare, ikincisi o karenin köşegeninden kesilmiş yarısı olan dik ikizkenar üçgendir. Üçgenin köşeleri aynı karenin üç ayrı köşesine oturmalı. Dik kenarlar eşit uzunlukta olmalı. Dört yön ve farklı kare boyları kullanılabilir. Hazır çizim, dışarıdan alınan resim, eski atlas veya referanstan kesilmiş parça kullanma. Kaynak planlar elle hazırlanır. Kod hücreleri okur, birleştirir ve oyun durumuna göre gösterir. Aynı yapının görüntüsü ile etkileşimleri aynı hücre planını kullanmalı. Bu kural eski görsel yönergelerden önceliklidir.

**Çember, halka ve yuvarlatılmış yüzeyler serbesttir.** Bunları farklı boylarda kareler ve kareyi köşegeninden ikiye bölen dik ikizkenar üçgenlerle kur. Geçit, kalkan, yörünge, gezegen ve reaktörlerde bu görünümü koru. Hazır resim, doğrudan çember veya elips çizimi ve serbest eğri kullanma.

Etkin geliştirme ve kabul ölçütleri [A237 planında](docs/astra/a237-plan.md) yer alır.

Menü, radar, komut ve atölye simgelerini de aynı hücrelerle kur. Simgeleri iki eksende eşit ölçekle. Portre ve armayı seçili medeniyetten, göstergeleri simülasyon verisinden al. Küçük ekranlarda radar, bilgi çubuğu ve komutlar birbirine taşmamalı. Parça önizlemesi ve yerleştirme aynı yön ve doluluk sonucunu kullanmalı.

Gezegen, atmosfer, halka ve gölge şekillerini elle hazırlanmış hücre planlarından al. İzdüşüm ve aydınlatma katmanları bu sınırları korumalı. Uydular, yüzeyler ve bulutlar aynı simülasyon saatini okumalı. Medeniyet kaplamalarını var olan gemi ve istasyon yuvalarına bağla. Güverteyi, silahları, yanaşma kilitlerini ve oyuncuya ait özel boyaları kapatma.

Madende kullanılan hücreler, lazer ucu ve çatlaklar aynı kazı sırasını izlemeli. Yalnızca başarılı ambar aktarımını göster. Görsel parçaları toplanabilir nesne olarak kaydetme. Tükenmiş bir kayayı haritada hedef olarak sunma.

Gökyüzünde uzak, orta ve yakın yıldızları ayrı hücre planlarında tut. Kamera kayarken uzak yıldızlar en az, yakın yıldızlar en çok yer değiştirmeli. Aynı sistem ve kamera aynı fonu vermeli. Bulutsu ve radyasyon sınırlarını, yıldızın konumunu ve yarıçapını simülasyondan oku. Sis, ışık ve yüzey hareketleri duraklatmada durmalı. Yıldız adları yüzeyin dışında kalmalı.

Zırh bağlantılarını yalnızca iki bitişik, sağlam plağın ortak kenarına oturt. Aşınma konumu gemi kimliğine, ekrana veya kare süresine bağlı olmamalı. Hasarı mevcut hücre ve parça dayanıklılığından oku. Ayrılmış hücrede boya, bağlantı ve hasar izi bırakma. Tam onarımda normal yüzey dokusunu koru. Birden fazla isabet, farklı noktalarda eş zamanlı yansıma oluşturabilmeli. Azaltılmış parlama seçimini koru.

Hareketli ekipman için de aynı hücre kuralı geçerlidir. Dönen parçayı veya panjuru ayrı bir plan olarak tanımla. Mil, piston, silah ve üretim hareketlerini simülasyon zamanıyla yürüt. Duraklatma, güç kesintisi, yük, ikmal ve parça kopması davranışlarını denetle. Kayıt sahnelerini yalnız açıkça seçilmiş otomatik test uçuşlarında etkinleştir.

İstasyon hangarlarını destekli, yan yana iki kilit hücresine bağla. Dışarıdan gelen görsel trafik pazar, envanter ve yanaşma yarıçapına yazmamalı. Vinç ve bakım dronu yalnızca gemi sabitken ve tutucular kapalıyken çalışır. Yük aynı anda yalnızca tek bağlantıda görünür. Duraklatma sırasında makineleri, vinci ve dronu da durdur.

Mürettebatın görüntüsünde konumu, görevi, taşıdığı yükü ve bekleme süresini fiziksel tayfa kaydından oku. Kıyafetin eliyle taşıdığı nesneyi aynı noktaya bağla. Yan yana çalışan iki kişinin yerini yalnızca görsel katmanda düzenle. Güverte hareketleri ve kapı kanatları simülasyonla birlikte durmalı. Raf ışıkları gerçek hazır stoku göstermeli. Çizim sırasında görev, kredi, envanter veya hasar verisine yazma.

Savaş efektlerinde aynı isabeti yalnız bir kez göster. Darbe yönünü, kalkan yükünü, yanmayı ve söndürmeyi gerçek olaylardan oku. Lazer izini sağlam kalan hasarlı yüzeye bağla. Gövde ayrıldığında veya tam onarıldığında izi kaldır. Enkazda kopmuş bir hücreyi ikinci kez kullanma. Parçalara, dalgalara, dumana ve kıvılcımlara da kare ve yarım kare kuralını uygula.

A237 gövde ışığı için `surfaces.json` tablosunda yükseklik, pürüzlülük ve metal yansımasını tanımla. Geometriyi SVG katmanlarında tut. Işık yalnızca mevcut renkleri etkiler. Gölge ve yansımayı hareketli kamerada, kopan hücrelerde ve hangardaki sabit bakışta sınamak için [aydınlatma testlerini](tools/a237/README.md) çalıştır.

Önbellekte sadece aynı tasarıma ve kaplamaya sahip uygun uzak gemilerin sağlam dış katmanlarını paylaş. Hedef, kişisel boya, iç görünüm veya hasar durumunda bağımsız çizimi koru. Beş sabit gökyüzü katmanını yalnız kamera ve ekran koşulları değişmediği sürece tekrar kullan. Filo ölçümünde sabit simülasyon adımı ile gerçek kare süresini ayrı raporla.

Güverte çizimleri gerçek görev ve stokları izler. Bölgesel ısıyı vuruş alanına bağla, kopmuş hücreyi sağlam gemide tekrar gösterme. Editörde grubu bütünüyle doğrula, işlem başına tek geri alma kaydı tut. Filo manevraları özel görevlerin emirlerini geçersiz kılamaz. Ticaret toplamları ve itibar önizlemesi yürütmeyle aynı hesapları kullanır. Bilinmeyen limanların güncel stoklarını gösterme.

## Proje bir bakışta

- **Uzay** (çalışma adı; aday ad "Kadim Kapılar"): Steam PC için yukarıdan bakışlı, duraklatmalı gerçek zamanlı uzay oyunu.
  Kapılardan atlayarak keşif, madencilik, ticaret, kare kare gemi tasarımı, filo ve büyük savaşlar.
- Motor: **Godot 4.7.2 .NET + C#** (net8.0). Oyun kuralları `src/Uzay.Sim` (Godot'suz, testli), Godot katmanı `game/` (çizim, arayüz, girdi).
- Sahibi **Çağrı**: Türkçe yazar, karar verir, oynayıp dener. **Sen** kodu yazar ve **bütün görselleri** çizersin.
- Etkin dağıtım A237. [A237 derleme bilgileri](tools/a237/README.md) sürüm, sanat ve doğrulama adımlarını içerir. `game/` altındaki geliştirme kaynakları tek başına Windows dağıtımını üretmez.
- Görsel çalışmalarda [A237 video referansları ve zaman kodlarını](docs/astra/a237-gorsel-referanslar.md) oku. Hangi karelerin kontrol edildiği ve kapı, ikmal, trafik ve enkaz kararları bu dosyada kayıtlı.

A237 için güncel derleme ve sanat adımları önceki görsel üretim ve teslim yönergelerinin yerini alır. Oyun mekanikleri, kayıtlar, dil desteği ve test kuralları korunur.

## Okuma sırası

1. `docs/astra-kurallari.md`: kesin kurallar (altın kurallar, kod, görsel, git, kontrol listesi). **Zorunlu.**
2. `docs/astra/teslim-bicimi.md`: çıktını hangi yapıda vereceğin (teslim paketi). **Zorunlu.**
3. `docs/astra/adimlar.md`: işi küçük numaralı adımlara bölme ve hazır adım tarifleri. **Zorunlu.**
4. `docs/mimari.md`: kod yapısı, modüller, veri akışı, kayıt sistemi, dosya yükleme noktaları.
5. Görsel iş: `docs/astra/gorsel-sozlesmesi.md` (dosya adı/yeri/boyut/katman), `docs/astra/irk-dilleri.md` (biçim ve renk),
   `docs/astra/varlik-listesi.md` (çizilecek her kimlik, otomatik liste).
6. Hazır istemler: `docs/astra/promptlar.md` (P = kod, G = görsel, K = denetim/rapor).
7. Oyun kuralları: `docs/GDD.md` (tam tasarım belgesi). Hikâye: `docs/hikaye.md` (anlatım) + `docs/hikaye-veri.md` (otomatik tablo).
8. Geliştirme geçmişi notları: `CLAUDE.md` (önceki geliştiricinin kısa notları; kural çakışırsa **bu dosya ve `docs/astra-kurallari.md` geçerli**).

## En önemli 8 kural

1. Oyun mekanikleri aynı kalır; görsel işi kuralı değiştirmez.
2. Görseli sen dosya olarak çizersin; **kod yalnız yükler**. Yeni kodla nesne görüntüsü çizme.
3. A237 nesnelerini yalnızca `tools/a237/grid` altında tanımla. `.tiles` hücre haritaları, XML modül tabloları ve karelerle yarım karelerden oluşan SVG katmanlarını kullan. Eksik dosyayı doğrulamada bildir. Sanat için eski görüntüye veya kodla çizilmiş şekillere dönme.
4. `tools/artgen`, `tools/blender`, `tools/Uzay.ShipGen`, `tools/audiogen` **DONDURULDU**: çalıştırma.
5. Oyun kuralı `src/Uzay.Sim` içine, `using Godot;` olmadan; her kural değişikliği testli.
6. Oyuncu metni `game/locale/strings.csv` (en + tr); kodda düz metin yok.
7. Tahmin etme: yolu, sınıfı, komutu `grep` ile doğrula; bilmediğini "doğrulanmadı" diye yaz.
8. Çıktın her zaman **teslim paketi**: depoyla aynı klasör yapısı, tam dosyalar, `TESLIM.md` (`docs/astra/teslim-bicimi.md`).
   İşi küçük adımlarla yap, her adımdan sonra dur ve kontrol sonucunu yaz (`docs/astra/adimlar.md`).

## Çalışma tercihi

Space projesinde göreve uygun mevcut becerileri kendin seçip kullanabilirsin. Beceri seçimi için Çağrı’dan ayrıca onay istemen gerekmez.

## Windows oyun teslimi

Çağrı her yeni oyun sürümünde güncel, tam Windows x64 ZIP paketini ister. ZIP kökünde `Uzay.exe`, `Uzay.pck` ve `data_Uzay_windows_x86_64/` birlikte bulunur. Önceki sürümler gerekmeden oynanabilmelidir. Güncel Windows dışa aktarımını `python3 tools/win64-paket.py <oyun-klasörü> <çıktı-Win64.zip>` ile paketle ve doğrula. Oyun ZIP’ini ayrı indirme bağlantısıyla teslim et. Kaynak teslimi ve Git kuralları geçerlidir. ZIP ve çalıştırılabilir dosyalar Git’e eklenmez.

## Komutlar (depo kökünden)

```
dotnet build src/Uzay.Sim/Uzay.Sim.csproj        # çekirdek
dotnet build game/Uzay.csproj                     # Godot katmanı (C#)
dotnet test Uzay.sln                              # tüm testler
python3 tools/astra/astra.py liste                # görsel varlık listesini yenile
python3 tools/astra/astra.py kontrol <klasör>     # yalnız görsel denetimi (klasör = game/assets gibi)
python3 tools/astra/astra.py paket <çıkış>        # git değişikliklerinden teslim paketi kur (Astra)
python3 tools/astra/astra.py teslim <paket>       # teslim paketini denetle; --uygula ile depoya yerleştir (Çağrı)
python3 tools/astra/hikaye.py                     # docs/hikaye-veri.md yenile (hikâye değişince)
godot --headless --path game --import             # Godot içe aktarma (yeni dosya / metin sonrası)
godot --path game                                 # oyunu aç
sh tools/github-gonder.sh                         # main dalını GitHub'a gönder
```

`godot` = Godot 4.7.2 .NET (mono) çalıştırılabiliri; adı ve yolu makineye göre değişir.

## Dur ve sor

Şu durumlarda kendin karar verme, Çağrı'ya sor: bir kural başka bir kuralla çelişiyor; istenen iş mekaniği değiştiriyor; kayıt uyumu
bozulacak (`generatorVersion`); yeni NuGet paketi, yeni yazı tipi ya da lisanslı dış dosya gerekiyor; bir ırkın görsel dilini değiştirmek
gerekiyor; testi geçirmek için beklentiyi değiştirmen gerekiyor.
