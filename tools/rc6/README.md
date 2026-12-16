# Uzay • A195 RC6

Bu dizin, Windows x64 için A194 RC5 üzerine uygulanan iyileştirmelerin kaynaklarını ve ölçüm araçlarını içerir. Depodaki v0.72 Godot ağacı ve RC sürümlerinin dışa aktarımları farklı geliştirme geçmişlerine sahiptir. Bu dizindeki işlem, SHA-256 özeti doğrulanan RC5 arşivini girdi olarak kullanır. Ana projeyi Godot içinde açmak tek başına RC6 üretmez.

## Windows sürümünü oluşturma

Python 3.10+, .NET 8 SDK, SpaceGame-A194-RC5-Win64.zip ve Mono.Cecil 0.11.6 gerekir. Çevrimdışı NuGet arşivi ek paketin Paketler dizininde bulunur. Git üzerinden çalışıyorsanız SPACE_CECIL ortam değişkenine nupkg dosyasının tam yolunu verin veya dosyayı Source dizinine koyun. Derleme betiği iki girdinin de SHA-256 değerlerini denetler.

Bu dizinden, henüz mevcut olmayan bir çıkış diziniyle çalıştırın. İkinci komut ana depodaki tools/win64-paket.py aracını kullanır. Ek paket kopyasında aynı aracı Paketler dizininde bulabilirsiniz.

```sh
python Source/build.py /path/to/SpaceGame-A194-RC5-Win64.zip /path/to/UzayRC6
python ../win64-paket.py /path/to/UzayRC6 /path/to/SpaceGame-A195-RC6-Win64.zip
```

Sürüm paketinin içinde Uzay.exe, Uzay.pck, data_Uzay_windows_x86_64 ve lisanslar birlikte kalır. Tekrar derleme dizini veya SDK değiştiğinde derleme üstverisi, dolayısıyla dosya özeti değişebilir. Windows ölçüm aracı yalnızca yayımlanmış ZIP'in özetini kabul eder.

## Değişiklikler

- Source/Hooks/Cabins.cs, görünümü birkaç kare sabit kalan kamara zeminini ve mobilyaları sınırlı alan kullanan dokularda tutar. Kapı yaprakları ve mürettebat canlı kalır. İmza, kalite, yakınlık ve görünürlük koşulları denetlenir. Kullanılmayan kayıtlar 90 kare sonra temizlenir.
- Source/Hooks/ShipCache.cs, uygun korsan gemilerinin sabit parçalarını da önbelleğe alır. Boyama, aktif hasar, geçit ışığı ve oyuncunun hedefi gibi özel durumlar özgün çizime döner. Dış gövde önbelleği en fazla 36 giriş ve 4.194.304 piksel, kamara önbelleği en fazla 12 giriş ve 2.359.296 piksel tutar.
- Source/Hooks/Sky.cs, üç özgün yıldız dokusunun özetlerini kontrol eder. Yalnızca görünür renk içermeyen alanlarda doku okumasını atlar. Yakın ve orta katmanlarda doğrulanmış boş alanların kenarında dört piksellik pay vardır.
- Source/Build, aynı RC5 oyun dosyasındaki çağrıları yeni yöntemlere bağlar. Source/Optimize, mürettebat hesabı ve asteroit taramasında geçici nesneleri azaltır. Ticaret işlemlerinin durumunu gerektiğinde oluşturur. Her savaşta o savaşa ait geçici kimlik kümesini tekrar kullanır.
- Karşılaştırma için `Uzay.exe -- --perf-log --no-room-cache`, `--no-hull-cache` veya `--no-star-mask` seçenekleri kullanılabilir. Ana otomatik efekt ayarı önceki sürümdeki gibi çalışır.

## Doğrulama

- `python Tests/verify.py /path/to/SpaceGame-A195-RC6-Win64.zip` yayımlanan arşivi ve her dosyanın özetini denetler.
- Source/build.py, Tests/Rules ve Tests/Checks testlerini de çalıştırır. İkinci test grubu iki simülasyon sürümünü ayrı yükleme bağlamlarında karşılaştırır.
- `python Tests/verify_sky.py /path/to/Uzay.pck Source/Hooks/Sky.cs` için WebP destekli Pillow gerekir.
- `python Tests/lab.py /path/to/linux-rc5 /path/to/linux-rc6 /path/to/new-results` uçuş ve büyük savaşta dönüşümlü dört tur, özel sabit kamerada dönüşümlü iki tur çalıştırır. Linux, X11 ve Godot 4.7.2 .NET için iki eşleşen Linux dışa aktarımı gerekir. Önce Source/build.py çalışmalıdır. İşlemci kümesini bilgisayara göre uyarlayın. İlk 35 kare ısınma içindir.
- `python Tests/analyze.py /path/to/frames` grafik ölçümünü, `python Tests/check_cpu.py /path/to/cpu /path/to/cpu.json` ise rc5, rc6, rc6b, rc5b klasörlerindeki işlemci sonuçlarını yeniden hesaplar. Tests/Cpu/Oku.txt ölçüm sürecini açıklar.
- `python Tests/saves.py /path/to/linux-rc6` için ek paketteki Windows/A178.json ve Windows/A184.json test kayıtlarını bu dizinin Windows klasörüne kopyalayın. Ayrı test profilleri kullanılır.
- Windows/Oku.txt yerel gerçek zaman ve stres testlerini açıklar. Performans.html içinde kare sürelerini karşılaştırabilir ve kendi Sonuc.json dosyanızı açabilirsiniz.

Grafik ölçümleri Linux üzerinde yazılımsal çizimle gerçekleşti. Üretim bilgisayarındaki gerçek ekran kartı ve kare sunumu ayrıca sınanmalıdır. Bu sürümün kontrolleri ana çözümdeki tüm testleri kapsamıyor.
