# Uzay · A200

Uzay, yukarıdan görünümlü ve duraklatılabilir bir uzay strateji oyunudur. Kapılardan geçerek sistemleri keşfet, maden topla, ticaret yap, gemini tasarla ve filonu yönet.

**Windows x64** için geçerli paket `SpaceGame-A200-Win64.zip`. ZIP dosyasının tamamını yeni bir klasöre çıkar ve `Uzay.exe` dosyasını aç. `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı. Kurulu bir önceki sürüm gerekmez. Mevcut kayıtlarının yedeğini al.

## Bu sürüm

Serbest atölye, 11 gemi planı, elle kapı yerleştirme, katmanlı boya, tayfa rotaları ve üretim kuyruğu eklendi. Yeni dünyalarda yıldız çevresinde radyasyon ve görüşü düşüren sis bulunur.

[Oyuncu kılavuzu](tools/rc7/GRID.txt) · [Simülasyon](src/Uzay.Sim/) · [Atölye ve uçuş](tools/rc7/Source/Hooks/) · [Özgün görseller](tools/rc7/grid/)

## Windows dağıtımını hazırlama

[A196 RC7](A196/README.md) temel Windows dağıtımı olarak korunur. Proje kökünde `python3 tools/rc7/grid_build.py <açılmış-RC7-klasörü> <Mono.Cecil.dll> <yeni-çıktı-klasörü>` çalıştırılır. .NET 8 ve Mono.Cecil 0.11.6 gerekir. Güncel oyunu oynamak için yalnız A200 Windows ZIP yeterlidir. GitHub kaynak arşivi ikili dosya içermez. Godot projesini doğrudan açınca Windows dağıtımındaki ek katmanlar yüklenmez.

## Lisans

[Kod için MIT](LICENSE) · [Sanat, ses, oyun metni ve belgeler için CC BY 4.0](LICENSE-ASSETS) · [Yazı tipleri ve diğer bileşenler](THIRD-PARTY-NOTICES.md)
