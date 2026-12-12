# Uzay (çalışma adı)

Steam PC için yukarıdan bakışlı, duraklatmalı gerçek zamanlı uzay oyunu. Şu an **dikey dilim döngüsü + MVP-1 galaksi oynanabilir: 24 sistemlik üretilmiş galaksi, kapılardan atlama, galaksi haritası; uç, kaz, sat, parça al, atölyede gemiyi değiştir, korsanla savaş**. **En kolay deneme: `indirmeler/Uzay-windows.zip` içindeki `Uzay.exe` (kurulum gerekmez).** Deneme listeleri: `docs/mvp1-galaksi.md`, `docs/adim7-cilalama.md`, `docs/adim6-ekonomi.md`, `docs/adim2-ucus.md`, `docs/adim4-editor.md`, `docs/savas-cekirdegi.md`.

## Yapı

```
Uzay.sln                 Tüm C# projeleri (Godot da bunu kullanır)
src/Uzay.Sim/            Motordan bağımsız simülasyon çekirdeği (oyun kuralları burada)
tests/Uzay.Sim.Tests/    Çekirdeğin otomatik testleri (xUnit)
game/                    Godot 4.7 projesi (ince katman: çizim, girdi, ses)
  project.godot
  Uzay.csproj
  scenes/  scripts/  assets/  data/parts/  locale/
art/source/              Vektör sanat kaynakları (Git LFS)
art/reference/           Referans / fikir görselleri (oyuna girmez)
docs/naming.md           Dosya adı ve klasör kuralları
docs/adim2-ucus.md       Uçuş adımı: tuşlar, his kontrol listesi, ayar rehberi, varsayımlar
docs/stil-rehberi.md     Gemi/parça çizim kuralları v1 ve dışa aktarma
docs/savas-cekirdegi.md  Savaş kuralları, değerler, varsayımlar
docs/adim4-editor.md     Gemi editörü: kullanım, serbest yerleşim kuralları, varsayımlar
docs/adim6-ekonomi.md    Madencilik, ticaret, istasyonlar, gemi kaybı, varsayımlar
docs/adim7-cilalama.md   Kayıt, Esc menüsü, ayarlar, Windows sürümü, varsayımlar
docs/mvp1-galaksi.md     MVP-1 planı ve durumu: galaksi üreticisi, kapılar, harita, varsayımlar
tools/                   Sanat dışa aktarma aracı (Uzay.ArtTool) ve sanat-export.bat
```

Kural: oyun mantığı `Uzay.Sim` içinde yazılır ve testlenir; `game/` yalnızca okur, çizer, girdiyi iletir.

## Bilgisayarda bir kez kurulacaklar (Windows)

1. **Godot 4.7, .NET sürümü** (adı "Godot Engine - .NET"): https://godotengine.org/download/archive/ adresinden 4.7.x stable, Windows, ".NET" olanı. Zip'i bir klasöre açmak yeterli, kurulum yok.
2. **.NET 8 SDK** (veya daha yenisi): https://dotnet.microsoft.com/download
3. **Git** ve **Git LFS**: https://git-scm.com (Windows kurulumu LFS'i de içerir). Sonra bir kez: `git lfs install`

## Açma ve çalıştırma

1. Godot'u (.NET) aç → **Import** → `game/project.godot` dosyasını seç.
2. İlk açılışta Godot dosyaları içe aktarır; sağ üstte **Build** (çekiç) düğmesine bas.
3. **F5** ile çalıştır. Gemiyi W/A/S/D ve fareyle uçur; tüm tuşlar ve neyi denemen gerektiği `docs/adim2-ucus.md` içinde.

## Testler

Depo kökünde:

```
dotnet test Uzay.sln
```

## Git

Şimdilik yalnız yerel depo (uzak depo yok). İkili dosyalar (PNG, ses, font, `art/source` altındaki SVG'ler) Git LFS ile tutulur, bkz. `.gitattributes`.
