# Third-party notices / Üçüncü taraf bildirimleri

Bu depo dışarıdan yalnız aşağıdakileri içerir ya da kullanır. / This repository contains or uses only the following third-party works.

| Bileşen / Component | Nerede / Where | Lisans / License |
|---|---|---|
| Barlow ve Barlow Semi Condensed yazı tipleri (The Barlow Project Authors, https://github.com/jpt/barlow) | `game/assets/fonts/*.ttf` | SIL Open Font License 1.1 (`game/assets/fonts/OFL-Barlow.txt`) |
| Godot Engine 4.7 (.NET) — depoda değil, derleme ve dışa aktarılan oyunda kullanılır / not in repo, used to build and run | — | MIT (https://godotengine.org/license) ve Godot'un kendi üçüncü taraf bileşenleri (`Engine.get_license_info()`) |
| .NET 8 çalışma zamanı ve Godot.NET.Sdk / runtime and SDK (NuGet) | dışa aktarılan oyun / exported game | MIT |
| Test kütüphaneleri (NuGet, yalnız `tests/`) | `tests/*.csproj` | Kendi lisansları (MIT / Apache-2.0) |

## Yapay zekâ ve üretim yolu / AI and how assets were made

- Kod, sanat üreten betikler (`tools/artgen`, `tools/blender`, `tools/Uzay.ArtTool`), yer tutucu ses/müzik üreticisi ve metinler bir YZ asistanıyla (Anthropic Claude) yazıldı; tasarım kararları ve onay geliştiricinindir.
- `game/assets/sprites*` ve `art/` içindeki çizimler bu betiklerle ve Blender sahneleriyle üretildi; görsel üreten bir model kullanılmadı.
- `game/assets/audio/` içindeki ses ve müzik kodla sentezlendi; ses ya da müzik üreten bir model veya hazır ses kütüphanesi kullanılmadı.
- Dışarıdan alınmış hazır sprite, doku, ses, müzik veya model yoktur (yazı tipleri hariç).

Code, art-generating scripts, the placeholder sound/music synthesizer and the texts were written with an AI assistant (Anthropic Claude). Sprites were produced by these scripts and Blender scenes (no image-generation model). Audio is synthesized in code. No third-party sprites, textures, sounds, music or models are included, except the fonts listed above.
