# Uzay · A196 RC7

Uzay, yukarıdan görünümlü ve duraklatılabilir bir uzay strateji oyunudur. Kapılardan geçerek sistemleri keşfet, maden topla, ticaret yap, gemini tasarla ve filonu yönet.

**Windows x64** için geçerli paket `SpaceGame-A196-RC7-Win64.zip`. ZIP dosyasının tamamını yeni bir klasöre çıkar ve `Uzay.exe` dosyasını aç. `Uzay.pck` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı. Kurulu bir önceki sürüm gerekmez. Mevcut kayıtlarının yedeğini al.

[Kaynaklar ve derleme](A196/README.md) · [13 sanat atlası](A196/art/) · [Windows paketi için SHA-256](A196/SHA256SUMS)

## Tek etkin sürüm

[A196](A196/) dağıtımın giriş noktasıdır. Windows ikilileri ayrı dağıtılır. GitHub’ın **Code → Download ZIP** seçeneği kaynak kodu indirir.

- 24 gemi gövdesi, 36 portre, 36 simge ve diğer nesne ve animasyon kareleriyle birlikte toplam 237 PNG kullanılır.
- Sanat ve efekt kodu [Source/Hooks](A196/Source/Hooks/) altındadır. Gösterge, menzil ve seçim işaretleri oynanış bilgisini iletir.
- [Simülasyon](src/Uzay.Sim/), [testler](tests/Uzay.Sim.Tests/) ve [Godot katmanı](game/) korunur. A196 görsel bağlantıları dışa aktarılan çalışma zamanına uygulanmıştır. Editörün ham C# projesinde F5 ile açılan sahne dağıtımla eşdeğer değildir.
- Görsel değişikliklerin kontrolü için [doğrulama adımlarını](A196/README.md) izle. Önceki sürümlerin bağımsız klasörleri ve eski görsel setleri ana daldan kaldırılmıştır. Git geçmişi korunur.

## Lisans

[Kod için MIT](LICENSE) · [Sanat, ses, oyun metni ve belgeler için CC BY 4.0](LICENSE-ASSETS) · [Yazı tipleri ve diğer bileşenler](THIRD-PARTY-NOTICES.md)
