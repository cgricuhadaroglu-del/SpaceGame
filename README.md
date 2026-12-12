# Uzay (çalışma adı)

Steam PC için yukarıdan bakışlı, duraklatmalı gerçek zamanlı uzay oyunu. Şu an **dikey dilim, adım 1 (temel kurulum)**.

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
tools/                   Export ve yardımcı scriptler (adım 3)
```

Kural: oyun mantığı `Uzay.Sim` içinde yazılır ve testlenir; `game/` yalnızca okur, çizer, girdiyi iletir.

## Bilgisayarda bir kez kurulacaklar (Windows)

1. **Godot 4.7, .NET sürümü** (adı "Godot Engine - .NET"): https://godotengine.org/download/archive/ adresinden 4.7.x stable, Windows, ".NET" olanı. Zip'i bir klasöre açmak yeterli, kurulum yok.
2. **.NET 8 SDK** (veya daha yenisi): https://dotnet.microsoft.com/download
3. **Git** ve **Git LFS**: https://git-scm.com (Windows kurulumu LFS'i de içerir). Sonra bir kez: `git lfs install`

## Açma ve çalıştırma

1. Godot'u (.NET) aç → **Import** → `game/project.godot` dosyasını seç.
2. İlk açılışta Godot dosyaları içe aktarır; sağ üstte **Build** (çekiç) düğmesine bas.
3. **F5** ile çalıştır. Ekranda dönen turuncu bir kutu ve adım sayacı görünmeli.
   - `Boşluk`: duraklat / devam
   - `1` `2` `3` `4`: hız 0,5x / 1x / 2x / 4x
   - `L`: dil TR ↔ EN

## Testler

Depo kökünde:

```
dotnet test Uzay.sln
```

## Git

Şimdilik yalnız yerel depo (uzak depo yok). İkili dosyalar (PNG, ses, font, `art/source` altındaki SVG'ler) Git LFS ile tutulur, bkz. `.gitattributes`.
