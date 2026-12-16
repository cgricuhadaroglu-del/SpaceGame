# Uzay • A194 RC5

Bu dizin, Windows için A193 RC4 tabanlı A194 RC5 sürümünün kaynak kodu ve ölçüm araçlarını içerir. GitHub'daki v0.72 Godot projesi ile RC4 dışa aktarımı farklı geliştirme geçmişlerine sahiptir. Bu araç yalnızca SHA-256 özeti doğrulanan RC4 girdisini dönüştürür. Ana projeyi Godot içinde açmak tek başına RC5 üretmez.

## Windows dağıtımını üretme

Python 3.10+, .NET 8 SDK, orijinal SpaceGame-A193-RC4-Win64.zip ve Mono.Cecil 0.11.6 gerekir. RC5 ek paketinde yerel NuGet arşivi Paketler klasöründedir. Git üzerinden çalışırken SPACE_CECIL ortam değişkenine aynı nupkg dosyasının tam yolunu verin. Alternatif olarak paketi Source klasörüne koyun. Araç dışarıya istek göndermeden girdi özetlerini doğrular.

Bu dizinden, çıkış klasörü henüz yokken çalıştırın.

```sh
python Source/build.py /path/to/SpaceGame-A193-RC4-Win64.zip /path/to/UzayRC5
```

- Source/Hooks, gemi gövdesi ve arka plan önbelleklerini, ışık ayrıntılarını ve MultiMesh motor izlerini içerir.
- Source/Build, doğrulanmış RC4 oyun kitaplığına bağlantıları ekler.
- Source/Optimize, simülasyon kitaplığının çalışma zamanı optimizasyonlarını ve mekânsal ızgara anahtarlarını düzenler. Satır taramalarını bağımsız eşdeğerlik kontrolleriyle sınar.
- Test girdilerinin yerel kopyaları yalnızca derleme sırasında oluşur. Oyun yürütülebilir dosyaları, içerik paketi, kayıtlar ve NuGet arşivi Git'e eklenmez.
- Dağıtımda uyumsuz eski Uzay.Sim.pdb çıkarılır. Kayıt biçimi ve oyun zamanı adımı korunur.

## Doğrulama

- `python Tests/verify.py /path/to/SpaceGame-A194-RC5-Win64.zip` yayımlanan arşivi ve 197 dosyasını denetler. Ayrı bir derlemede SDK veya dizin, üretilen DLL özetini etkileyebilir.
- `Windows/Oku.txt` tekrarlı ölçüm, anlık oyun hızı ve stres koşullarını açıklar. `Performans.html` sonuçları ve hedefleri içerir.
- Linux ölçümünü tekrarlamak için iki sürümün eşleşen Godot 4.7.2 .NET Linux dışa aktarımları ve X11 gerekir. Derlemeden sonra `python Tests/lab.py /path/to/rc4 /path/to/rc5 /path/to/results` komutunu çalıştırın. CPU kümesini kendi makinenize uyarlayın.
- `Tests/Cpu/Oku.txt` simülasyon testini açıklar. `python Tests/check_cpu.py /path/to/cpu /path/to/cpu.json` rc4, rc5, rc5b ve rc4b ölçüm dizinlerini birleştirir.
- `python Tests/saves.py /path/to/linux-rc5` için ek paketteki Windows/A178.json ve Windows/A184.json test kayıtlarını buradaki Windows klasörüne kopyalayın. Gerçek kullanıcı profili kullanılmaz.

Depodaki ana çözümün testleri ve Windows donanım testi bu sürümün Linux kontrollerinden ayrıdır.
