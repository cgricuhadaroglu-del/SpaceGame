# Uzay · A203

Uzay, yukarıdan görünümlü ve duraklatılabilir bir uzay strateji oyunudur. Kapılardan geçerek sistemleri keşfet, maden topla, ticaret yap, gemini tasarla ve filonu yönet.

**Windows x64** için geçerli paket `SpaceGame-A203-Win64.zip`. ZIP dosyasının tamamını yeni bir klasöre çıkar ve `Uzay.exe` dosyasını aç. `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı. Kurulu bir önceki sürüm gerekmez. Mevcut kayıtlarının yedeğini al.

## Poyraz fırkateyni

Ana menüden **Poyraz / Atölye** seçeneğini aç. **Dış kaplama** düğmesiyle güverte ile dış zırh arasında geçiş yap. **F5** ile deneme uçuşuna çık. Yakın görünümde **F11** tuşunu basılı tutarak zırhı incele. Bıraktığında görüntü yeniden kamera uzaklığına göre değişir.

Bu sürümde yeni sanat yönünü tek gemide deniyoruz. Poyraz’ın 20 × 13 hücrelik gövdesinde 124 parça var. İki kanat topu ortak mühimmat deposundan besleniyor. Kokpitin önündeki iki lazer için tayfa reaktörlerden enerji taşıyor. Diğer 11 atölye planı kendi kaplamalarını koruyor.

## Bu sürüm

Gövde, ekipman, tayfa, gezegen ve efektlerde iki şekil kullanılıyor. Kareler ana kütleyi, karenin köşegenden kesilmiş yarıları ise eğimli kenarları ve küçük mekanik ayrıntıları oluşturuyor. Uzun bölmelerde yük ve kaplama desenleri kare düzenini koruyor.

Serbest atölyede **Kapılar** sekmesini aç. İki odanın ortak duvarına sol tıklayarak kapı ekle, sağ tıklayarak kaldır. **Yolu dene** ile başlangıç ve bitiş hücrelerini seç. Tayfa geçerken iki kanat yana çekilir. Uçuşta mavi ışık bekleme, yeşil geçiş, kırmızı tehlike anlamına gelir.

Gemi dış kaplamalarında ve istasyon iskelelerinde daha geniş çapraz taşıyıcılar var. Enerji odalarında yön işaretleri, yataklarda sabitleme kemerleri ve ambarlarda çapraz kilitler kullanılıyor.

- Gemiye yaklaştığında tayfanın taşıdığı top mermilerini, enerji hücrelerini ve füzeleri görebilirsin. Teslimatın ardından tayfa eli boş döner.
- Sistem haritasında kırmızı halka kapalı geçidi gösterir. Uçuşta 32×32 hücrelik kapının iç basamakları boyunca ilerleyen şarj ışıklarını izle.
- Sekiz istasyonun her biri 16×16 hücrelik bir plana sahip. Kurye, yük gemisi ve römorkörler plandaki iskeleleri kullanır. Yanaşırken motor izleri kısalır.
- Madencilik sırasında asteroitin dış kareleri önce eksilir. Kaydı açtığında aynı damarları görürsün.
- Çatışmadan sonra kırılmış pruvalar, omurgalar ve motorlar enkaz alanında ayrı görünür. Sıcak metalin parıltısı zamanla söner.

**I** ile kaptan paneline gir. Kayıp dokuz saniye sekmesinden dört perdeye bağlı dosyaları aç. Kaptan ve her tayfa üyesi için ayrı beceriler seç. **Tab** ile haritaya, **F4** ile görevlere, **U** ile tayfaya ve üretime ulaş.

[Görev planı](docs/astra/a203-gorev-plani.md) · [Kaptan ve tayfa becerileri](docs/astra/a203-beceriler.md) · [Görsel referanslar ve zaman kodları](docs/astra/a203-gorsel-referanslar.md)

Serbest atölyedeki on iki gemi planında kapı ve kargo düzenini değiştirebilir, üretim kuyruğunu yönetebilirsin.

[Oyuncu kılavuzu](tools/a203/GRID.txt) · [Simülasyon](src/Uzay.Sim/) · [Atölye ve uçuş](tools/a203/Source/Hooks/) · [Özgün görseller](tools/a203/grid/)

## Kaynak ve testler

Etkin dağıtım [tools/a203](tools/a203/) altında. [Derleme ve doğrulama](tools/a203/README.md) için .NET 8 SDK, Mono.Cecil 0.11.6 ve açılmış bir A202 Windows paketi gerekir. GitHub kaynak arşivi yürütülebilir dosyaları içermez.

```sh
dotnet test Uzay.sln
dotnet build game/Uzay.csproj
```

[Kapı ve rota testleri](tests/Uzay.Sim.Tests/DoorTransitTests.cs) büyük güverteyi, iki yönde yürümeyi, kayıt sonrasında rotayı ve batarya taşımayı kapsar.
[İkmal testleri](tests/Uzay.Sim.Tests/CourierLoadTests.cs) her yükün depodan alınmasını ve ilgili silaha ulaşmasını denetler.

## Lisans

[Kod için MIT](LICENSE) · [Sanat, ses, oyun metni ve belgeler için CC BY 4.0](LICENSE-ASSETS) · [Yazı tipleri ve diğer bileşenler](THIRD-PARTY-NOTICES.md)
