# Uzay (çalışma adı; aday ad: Kadim Kapılar)

Steam PC için yukarıdan bakışlı, duraklatmalı gerçek zamanlı uzay oyunu. Üretilmiş bir galakside kapılardan atlayarak keşfet, kaz, ticaret yap, gemini kare kare tasarla, filo kur ve büyük savaşlara gir.

Sürüm sabiti `game/scripts/Main.cs` içindeki `Main.Version` değeridir. Ne yapıldığı ve ne kaldığı `docs/kalan-mvp.md` içinde.

**EN:** Uzay (working title) is a top-down, real-time-with-pause space game for PC, built with Godot 4.7 + C#. Explore a generated galaxy through ancient gates, mine, trade, design your ship cell by cell, build a fleet and fight large battles. This is an open-source project.


## Güncel oynanabilir çalışma — A196 RC7

A196 RC7 için sanat atlasları, dışa aktarım üretim kaynakları ve doğrulama araçları [`tools/rc7/`](tools/rc7/README.md) altında. Oyuncu paketi A195 kurulumu gerektirmez. Üretim aracının girdisi doğrulanmış A195 RC6 arşividir. A196 değişiklikleri şu anda dışa aktarım katmanındadır; `game/` editör kaynağı ile birleştirme tamamlanmamıştır. Önceki `oynanabilir` dalı A196 paketi olarak değerlendirilmemelidir.

## Lisans / License

- **Kod / Code:** MIT — [LICENSE](LICENSE)
- **Sanat, ses, müzik, oyun metni ve belgeler / Art, audio, music, game text and docs:** CC BY 4.0 — [LICENSE-ASSETS](LICENSE-ASSETS) (hangi klasörler / which folders: dosyanın başında / see the top of the file)
- **Yazı tipleri / Fonts:** SIL OFL 1.1 — [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)

Katkılar aynı lisanslarla kabul edilir. / Contributions are accepted under the same licenses.

## Hemen oyna (Windows)

1. [oynanabilir dalındaki](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/oynanabilir) `Uzay-windows.zip.00`, `.01`, `.02` ... parçalarının hepsini ve `BIRLESTIR.bat` dosyasını aynı klasöre indir.
2. `BIRLESTIR.bat` dosyasına çift tıkla; `Uzay-windows.zip` oluşur.
3. Zip'i bir klasöre çıkar ve `Uzay.exe` dosyasını çalıştır. Kurulum gerekmez.

## Kaynaktan derlemek için gerekenler

1. **Godot 4.7.2, .NET sürümü** ("Godot Engine - .NET", mono): https://godotengine.org/download/archive/
2. **.NET 8 SDK**: https://dotnet.microsoft.com/download
3. **Git**: https://git-scm.com

## İndirme

```
git clone https://github.com/cgricuhadaroglu-del/spacegame.git
```

## Derleme ve çalıştırma

1. Godot'u (.NET) aç, **Import** ile `game/project.godot` dosyasını seç.
2. İlk açılışta Godot dosyaları içe aktarır. Sağ üstteki **Build** (çekiç) düğmesine bas.
3. **F5** ile çalıştır.

Komut satırından yalnız C# derlemesi:

```
dotnet build game/Uzay.csproj
```

## Testler

Depo kökünde:

```
dotnet test Uzay.sln
```

Testler Godot gerektirmez; oyun kuralları `src/Uzay.Sim` içindedir.

## Klasör yapısı

```
Uzay.sln                 Tüm C# projeleri
src/Uzay.Sim/            Motordan bağımsız simülasyon çekirdeği (oyun kuralları)
tests/Uzay.Sim.Tests/    Çekirdeğin otomatik testleri (xUnit)
game/                    Godot projesi (çizim, girdi, ses, arayüz)
  scripts/  scenes/  shaders/
  data/                  Parça, gövde, gemi, galaksi, ekonomi verileri (JSON)
  locale/                Metinler (TR + EN)
  assets/                Oyunun kullandığı görsel ve ses dosyaları
art/source/              Vektör sanat kaynakları (SVG)
tools/                   Sanat, ses, denge ve hikâye araçları; github-gonder.sh
docs/                    Tasarım, denge ve teknik belgeler
```

Kural: oyun mantığı `Uzay.Sim` içinde yazılır ve testlenir; `game/` yalnız okur, çizer ve girdiyi iletir.

## Git ve GitHub

Ana dal `main`. Her iş aşaması sonunda `tools/github-gonder.sh` ile buraya gönderilir; ayrıntı `docs/github.md`. Git LFS kullanılmaz. Derleme çıktıları ve paketler depoya girmez.
