# Uzay · A201

Uzay, yukarıdan görünümlü ve duraklatılabilir bir uzay strateji oyunudur. Kapılardan geçerek sistemleri keşfet, maden topla, ticaret yap, gemini tasarla ve filonu yönet.

**Windows x64** için geçerli paket `SpaceGame-A201-Win64.zip`. ZIP dosyasının tamamını yeni bir klasöre çıkar ve `Uzay.exe` dosyasını aç. `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı. Kurulu bir önceki sürüm gerekmez. Mevcut kayıtlarının yedeğini al.

## Bu sürüm

Serbest atölyede **Kapılar** sekmesini aç. İki odanın ortak duvarına sol tıklayarak kapı ekle, sağ tıklayarak kaldır. **Yolu dene** ile başlangıç ve bitiş hücrelerini seç. Tayfa geçerken iki kanat yana çekilir. Uçuşta mavi ışık bekleme, yeşil geçiş, kırmızı tehlike anlamına gelir.

A201 ile büyük gemilerde otomatik kapı yerleşimindeki 64 bağlantı sınırı kaldırıldı. 27 parça ve 26 varyantın görselleri hücre ölçülerine göre ortalandı.

**I** ile kaptan paneline gir. Kayıp dokuz saniye sekmesinden dört perdeye bağlı dosyaları aç. Kaptan ve her tayfa üyesi için ayrı beceriler seç. **Tab** ile haritaya, **F4** ile görevlere, **U** ile tayfaya ve üretime ulaş.

[Görev planı](docs/astra/a201-gorev-plani.md) · [Kaptan ve tayfa becerileri](docs/astra/a201-beceriler.md)

Serbest atölyedeki on bir gemi planında kapı ve kargo düzenini değiştirebilir, üretim kuyruğunu yönetebilirsin.

[Oyuncu kılavuzu](tools/a201/GRID.txt) · [Simülasyon](src/Uzay.Sim/) · [Atölye ve uçuş](tools/a201/Source/Hooks/) · [Özgün görseller](tools/a201/grid/)

## Kaynak ve testler

Etkin dağıtım [tools/a201](tools/a201/) altında. [Derleme ve doğrulama](tools/a201/README.md) için .NET 8 SDK, Mono.Cecil 0.11.6 ve açılmış bir A201 Windows paketi gerekir. GitHub kaynak arşivi yürütülebilir dosyaları içermez.

```sh
dotnet test Uzay.sln
dotnet build game/Uzay.csproj
```

[Kapı ve rota testleri](tests/Uzay.Sim.Tests/DoorTransitTests.cs) büyük güverteyi, iki yönde yürümeyi, kayıt sonrasında rotayı ve batarya taşımayı kapsar.

## Lisans

[Kod için MIT](LICENSE) · [Sanat, ses, oyun metni ve belgeler için CC BY 4.0](LICENSE-ASSETS) · [Yazı tipleri ve diğer bileşenler](THIRD-PARTY-NOTICES.md)
