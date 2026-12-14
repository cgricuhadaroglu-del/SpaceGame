# tools/blender (DENEME, 14.12)

Prosedürel 3B model (Python/bpy) → oyun sprite'ı. Oyunun mevcut sanatını değiştirmez; çıktılar ayrı klasöre yazılır.

```
python3 -m venv /tmp/bl/venv && /tmp/bl/venv/bin/pip install bpy==5.3.1 numpy pillow
# Linux bulutta ayrıca: apt-get install libegl1 libgl1 libxkbcommon0 libsm6 libxi6 libxrender1 libxxf86vm1 libxfixes3
/tmp/bl/venv/bin/python tools/blender/sprites.py <çıktı> [hull_frigate kul/hull_frigate station_trade] --samples 64
/tmp/bl/venv/bin/python -I tools/blender/compare.py game/assets/sprites <çıktı> once-sonra.png
```

Windows'ta Blender kuruluysa: `blender -b -P tools/blender/sprites.py -- <çıktı>` (numpy/pillow Blender'ın Python'unda gerekir).

- Kurallar stil rehberiyle aynı: 1 hücre = 1 birim = 32 px @2x, 8 px pay, burun +X, ortografik üstten.
- Cycles CPU ile ham geçişler (Diffuse/Glossy renk, Normal, Emission, AO) EXR'ye yazılır, renk kodlaması numpy'de yapılır:
  albedo (gölgesiz, hafif AO + normal süreksizliğinden mürekkep çizgisi), `_n` (OpenGL, Y+ yukarı, gerçek geometriden),
  `_emit` (alfa = parlaklık), `_dmg` (malzemedeki `dmg` değeri 1), `_lit` (yalnız önizleme), @1x LANCZOS.
- Süre (4 çekirdek, 64 örnek): fırkateyn 2,3 sn, Kül fırkateyn 3,7 sn, istasyon 1,4 sn (+ hasar geçişi yarı süre).
- Blender GPL'dir; ürettiği görüntüler kullanıcınındır. bpy oyunla dağıtılmaz, yalnız araç.

## 2. tur (detaylı hero modeller)

```
/tmp/bl/venv/bin/python tools/blender/run2.py <çıktı> hull_frigate kul/hull_frigate station_trade hull_frigate+vitrin
S=2 /tmp/bl/venv/bin/python tools/blender/run2.py <çıktı> hull_dreadnought
/tmp/bl/venv/bin/python -I tools/blender/compare2.py game/assets/sprites <1.tur çıktısı> <çıktı> <levha klasörü>
```

- `lib2.py`: MB (tek mesh'te çok katı + bevel), `hs_mat` (boya, plaka başına ton, kenar aşınması, oyuk kiri, çizik, hasar),
  `panelize` (özyinelemeli plaka + ızgara/kapak/perçin/pencere detayları), `mount`/`turret`/`nozzle`, boru ve kıvrık kemik.
- `models2.py`: `frigate_kehribar`, `frigate_kul`, `dreadnought`, `station_trade`. `+vitrin` yuvalara taret koyar.
- `render2.py`: S kat süper örnekleme (ortam değişkeni `S`, varsayılan 3; `SMP` örnek sayısı), mürekkep normal + derinlik
  kırığından yüksek çözünürlükte çizilir, sonra @2x/@1x'e küçültülür.
- Süre (4 çekirdek CPU): fırkateyn 72+40 sn, Kül 49+25 sn, istasyon 47+25 sn (S=3); dretnot 342+179 sn (S=2).

## 3. tur: tüm oyun seti (14.12)

- `partlib.py` parça arketipleri + ırk stilleri (`STYLES`), `atlas.py <çıktı> <stil> [id…]` toplu levha render'ı (136 parça ≈ 5 dk).
- `hulllib.py` + `hulls_run.py` gövdeler (15 × 6 stil), `stationlib.py` istasyonlar + kapı.
- Çıktı oyunda `game/assets/sprites_bl/` altında, eski `assets/sprites/` ile aynı ad ve boyutta. `ShipArt.Get` önce buraya bakar; yoksa eski çizime düşer.
- Anahtar: `Settings.NewArt` (ayar `display/new_art`, komut satırı `--art=old|new`).
