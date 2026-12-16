# Uzay · A201

Uzay, yukarıdan görünümlü ve duraklatılabilir bir uzay strateji oyunudur. Kapılardan geçerek sistemleri keşfet, maden topla, ticaret yap, gemini tasarla ve filonu yönet.

**Windows x64** için geçerli paket `SpaceGame-A201-Win64.zip`. ZIP dosyasının tamamını yeni bir klasöre çıkar ve `Uzay.exe` dosyasını aç. `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı. Kurulu bir önceki sürüm gerekmez. Mevcut kayıtlarının yedeğini al.

## Bu sürüm

A201'de **I** ile kaptan paneline gir. Kayıp dokuz saniye sekmesinden dört perdeye bağlı dosyaları aç. Kaptan ve her tayfa üyesi için ayrı beceriler seç. **Tab** ile haritaya, **F4** ile görevlere, **U** ile tayfaya ve üretime ulaş.

[Görev planı](docs/astra/a201-gorev-plani.md) · [Kaptan ve tayfa becerileri](docs/astra/a201-beceriler.md)

A200'ün serbest atölyesi, on bir gemi planı, kapı ve kargo düzeni, üretim kuyruğu ve sistemlere özgü uzay koşulları bu sürümde korunuyor.

[Gemi sanatının gelişimi](docs/astra/a200-sanat.md) · [Atölye ve lojistik kararları](docs/astra/a200-inceleme.md)

[Oyuncu kılavuzu](tools/rc7/GRID.txt) · [Simülasyon](src/Uzay.Sim/) · [Atölye ve uçuş](tools/rc7/Source/Hooks/) · [Özgün görseller](tools/rc7/grid/)

## Windows dağıtımını hazırlama

[A196 RC7](A196/README.md) temel Windows dağıtımı olarak korunur. Proje kökünde `python3 tools/rc7/grid_build.py <açılmış-RC7-klasörü> <Mono.Cecil.dll> <yeni-çıktı-klasörü>` çalıştırılır. .NET 8 ve Mono.Cecil 0.11.6 gerekir. Güncel oyunu oynamak için yalnız A201 Windows ZIP yeterlidir. GitHub kaynak arşivi ikili dosya içermez. Godot projesini doğrudan açınca Windows dağıtımındaki ek katmanlar yüklenmez.

## Lisans

[Kod için MIT](LICENSE) · [Sanat, ses, oyun metni ve belgeler için CC BY 4.0](LICENSE-ASSETS) · [Yazı tipleri ve diğer bileşenler](THIRD-PARTY-NOTICES.md)
