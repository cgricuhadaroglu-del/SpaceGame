# tools

> **16.12 (Çağrı): görselleri artık Astra dosya olarak çizer.** Sanat ÜRETEN araçlar dondurulmuştur, çalıştırma: `Uzay.ArtTool export/hd`,
> `artgen/`, `blender/`, `Uzay.ShipGen`, `audiogen/`. Kullanılanlar: `astra/astra.py`, `astra/hikaye.py`, `paket-sikistir.py`,
> `github-gonder.sh`, `storygen/` (yalnız hikâye değişince). Kurallar: `AGENTS.md`, `docs/astra-kurallari.md`.

- `Uzay.ArtTool/`: sanat hattı aracı. SVG → PNG (@1x/@2x), otomatik normal map, emisyon ve hasar katmanları; veri kayıtlarıyla boyut kontrolü. Kurallar: `docs/stil-rehberi.md`.
- `sanat-export.bat`: Windows'ta çift tıklayıp tüm çizimleri dışa aktarır.

Depo kökünden:

```
dotnet run --project tools/Uzay.ArtTool -- check
dotnet run --project tools/Uzay.ArtTool -- export            # hepsi
dotnet run --project tools/Uzay.ArtTool -- export engine_small
```
