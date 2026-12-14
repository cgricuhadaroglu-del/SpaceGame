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
