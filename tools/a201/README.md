# A201 · Windows derlemesi

Depo kökünde .NET 8 SDK ve Python 3.10 veya üstünü kullan. Girdiler açılmış A201 Windows klasörü ve Mono.Cecil 0.11.6 kitaplığıdır. Örnekte çıktı klasörü ile aynı adlı ZIP henüz oluşturulmamış olmalıdır.

```sh
dotnet test Uzay.sln
python3 tools/a201/grid_build.py ../girdi/A201 ../lib/Mono.Cecil.dll ../cikti/SpaceGame-A201-Win64 --jit
```

Araç, tanıdığı A201 çalışma zamanını doğrular ve mevcut bağlantıları korur. Simülasyonu ve oyun katmanını yeniden derler. Grid klasörünü baştan kurar, sürüm notunu PCK kopyasına yazar ve diğer girdilerin sağlama değerlerini kontrol eder. Son adımda Windows x64 arşivi ile klasör içeriğini karşılaştırır. Girdi klasörüne yazmaz.

## Görseller

- `grid` ve `grid/interior` altında her çizimin tek kaynağı bulunur. Derleme aynı adı taşıyan ikinci çizimi reddeder.
- `airlock_frame.svg`, `airlock_panels.svg` ve `airlock_lamps.svg` dosyalarını atölye, tayfa ekranı ve uçuş ortak kullanır.
- `art` altında dağıtımın 13 kaynak atlası bulunur. Atlaslar değiştiğinde Pillow ve NumPy ile `python3 tools/a201/Source/slice_atlases.py` çalıştır. Üretilen kareleri ayrı bir PCK kopyasına yazmak için `python3 tools/a201/Source/pack.py <kaynak.pck> tools/a201/frames <yeni.pck>` kullan. Dağıtım derlemesi, girdi PCK'sında bulunan kareleri korur.
- Oyun ikili dosyalarında kayıtlı işlev adları ve doku yolları uyumluluk için sabittir.

## Oyun içi kontrol

Serbest atölyede Kapılar sekmesini aç. Ortak duvarda kapı ekle, kaldır ve geri al. Yolu dene ile iki nokta seç. F5 ile uçuşa geçip B ile döndüğünde kapının kaldığını doğrula. Kariyer kaydını yükledikten sonra gemi konumu ile krediyi karşılaştır.
