# Adlandırma ve klasör kuralları (v1)

Karar 303 (tek parça veri kaydı + dosya adıyla otomatik bağlama), 415 (vektör kaynak + 2 export boyutu), 439 (Git+LFS + isim/etiket kuralları). Bu sürüm taslak; adım 3'te (sanat hattı) export scripti bunlara göre yazılır.

## Klasörler

| Klasör | İçerik | Git |
|---|---|---|
| `art/source/hulls/`, `art/source/parts/`, `art/source/ui/` | Elle çizilen vektör kaynak (SVG) | LFS |
| `art/reference/` | Referans ve YZ fikir görselleri (karar 301; oyuna girmez) | LFS |
| `game/assets/sprites/` | Scriptin ürettiği PNG'ler (elle düzenlenmez) | LFS |
| `game/data/parts/` | Parça veri kayıtları (JSON) | metin |
| `game/locale/` | TR+EN metin tablosu (`strings.csv`) | metin |

## Dosya adı

Küçük harf, ASCII, kelimeler `_` ile; Türkçe karakter yok.

`<tür>_<kimlik>[_<varyant>][@<boyut>].<uzantı>`

- **tür**: `hull`, `reactor`, `engine`, `weapon`, `turret`, `shield`, `armor`, `cargo`, `mininglaser`, `bridge`, `fx`, `ui`, `asteroid`, `station`, `bg`
- **kimlik**: parçanın veri kaydındaki `id` ile aynı (ör. `engine_small` → kimlik `small`)
- **varyant** (isteğe bağlı): `dmg` (hasarlı hal, karar 429), `n` (normal map, karar 414), `emit` (emisyon maskesi, karar 453), `pirate` (palet)
- **boyut**: yalnız exportta: `@1x`, `@2x`

Örnekler:

- Kaynak: `art/source/parts/engine_small.svg`
- Export: `game/assets/sprites/parts/engine_small@1x.png`, `engine_small@2x.png`, `engine_small_n@2x.png`, `engine_small_dmg@2x.png`

## Parça veri kaydı ↔ sprite bağı

`game/data/parts/engine_small.json` içindeki `"id": "engine_small"`, aynı adla başlayan sprite dosyalarını otomatik bulur. Yeni parça = 1 JSON + 1 SVG, kod değişmez (dilim bitti ölçütü).

## Kod

- C# isim alanları: `Uzay.Sim.*` (çekirdek), `Uzay.Game.*` (Godot katmanı).
- Kod içi tanımlayıcılar İngilizce, yorumlar Türkçe olabilir. Oyuncuya görünen her metin `strings.csv` anahtarından gelir.
