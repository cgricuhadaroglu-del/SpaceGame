# A201 · Windows derlemesi

Depo kökünde .NET 8 SDK ve Python 3.10 veya üstünü kullan. Girdiler açılmış A201 Windows klasörü ve Mono.Cecil 0.11.6 kitaplığıdır. Örnekte çıktı klasörü ile aynı adlı ZIP henüz oluşturulmamış olmalıdır.

```sh
dotnet test Uzay.sln
python3 -m unittest discover -s tools/a201/Tests
python3 tools/a201/grid_build.py ../girdi/A201 ../lib/Mono.Cecil.dll ../cikti/SpaceGame-A201-Win64 --jit
```

Araç, tanıdığı A201 çalışma zamanını doğrular ve mevcut bağlantıları korur. Simülasyonu ve oyun katmanını yeniden derler. Grid klasörünü baştan kurar, sürüm notunu PCK kopyasına yazar ve diğer girdilerin sağlama değerlerini kontrol eder. Son adımda Windows x64 arşivi ile klasör içeriğini karşılaştırır. Girdi klasörüne yazmaz.

## Görseller

- A201 bütün nesneleri `grid` ve `grid/interior` içindeki elle düzenlenmiş kare planlardan kurar. Hazır çizim kullanma. `.tiles` haritalarında ilk satır kimlik ve piksel boyutudur. Her harf `hardware.xml` içindeki bir kareye, nokta boşluğa karşılık gelir.
- SVG kaynağında düz renkli satırlar diğer hücrelerle aynı kurala tabidir. `tilebook.py` her şeridi farklı boyutlarda karelere ayırır. Son çıktıda yalnızca kare, grup ve dosya içi hücre bağlantılarına izin verilir. Eğriler, harici resimler ve hücreleri esneten dönüşümler derlemeyi durdurur.
- 16×16 istasyon ve 32×32 kapı planları simülasyona da gömülür. Plan değişirse simülasyon ve paketi birlikte derle. `airlock_frame`, `airlock_panels` ve `airlock_lamps` katmanlarını atölye, tayfa ekranı ve uçuş ortak kullanır.
- Paketleme eski görsel atlaslarını PCK kopyasından çıkarır. Ses ve yazı tipi kayıtları korunur. Uygulama imzaları ve simge sıra numaraları sabittir.

## Oyun içi kontrol

Serbest atölyede Kapılar sekmesini aç. Ortak duvarda kapı ekle, kaldır ve geri al. Yolu dene ile iki nokta seç. F5 ile uçuşa geçip B ile döndüğünde kapının kaldığını doğrula. Kariyer kaydını yükledikten sonra gemi konumu ile krediyi karşılaştır.

Paketleme sonrası Godot 4.7.2 ile depo kökünden şu denetimi çalıştır. Betik, Grid çizimlerini yükler, dört yönde döndürür ve 40 katmanın birbirinden farklı olduğunu doğrular.

```sh
godot --headless --script "$PWD/tools/a201/Tests/art_check.gd" -- "$PWD/../cikti/SpaceGame-A201-Win64/Grid"
```

Windows paketinde aşağıdaki senaryoları ayrı ayrı başlatabilirsin. Bunlar yalnızca görsel kontrol ve test içindir.

| Komut | Kontrol |
|---|---|
| `Uzay.exe -- --autopilot --supply-demo --clean --zoom=0` | Üç koridorda mermi, enerji hücresi ve füze taşıyan tayfayı izle. Test silah stoklarını azaltarak talep oluşturur. Normal ikmal sistemi her teslimatı kaydeder. |
| `Uzay.exe -- --autopilot --map-demo --gate-demo --chart-demo` | Sistem haritasındaki kırmızı geçit ile sağdaki listede bulunan simgeyi karşılaştır. |
| `Uzay.exe -- --autopilot --jump-demo --zoom=2` | Şarj, atlama ve yeni sisteme varışı kontrol et. |
| `Uzay.exe -- --autopilot --station-level=1 --zoom2=1 --clean` | Yaklaşma ve yanaşma sırasında araçların motor izlerini izle. |
| `Uzay.exe -- --autopilot --hulk-demo --wreck-demo --station-level=1 --zoom2=1 --clean` | Büyük ve küçük enkaz parçalarını, kırık yüzeylerdeki ısıyı ve soğumayı incele. |

[Görsel kararların kaynakları ve oyun içinde kontrol listesi](../../docs/astra/a201-gorsel-referanslar.md)
