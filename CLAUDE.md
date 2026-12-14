# Uzay: geliştirici notları (Claude için)

- Sahip Çağrı, Türkçe yazar; kodu Claude yazar, Çağrı karar verir ve test eder.
- Motor: Godot 4.7 + C# (Godot.NET.Sdk 4.7.2, net8.0). GDScript yalnız küçük UI yapıştırması için.
- Oyun kuralları `src/Uzay.Sim` içinde, Godot'a referans vermez, `dotnet test Uzay.sln` ile testlenir. `game/` ince katman.
- Simülasyon sabit adımlı (`SimClock`, 60 adım/sn); görüntü `Clock.Alpha` ile ara değerler. Duraklatma ve hız (0,5x-4x) saatte.
- Oyuncuya görünen her metin `game/locale/strings.csv` anahtarından (TR+EN).
- Dosya adları ve parça kaydı ↔ sprite bağı: `docs/naming.md`.
- Git: uzak depo https://github.com/cgricuhadaroglu-del/spacegame (özel), dal `main`. KULLANICI KURALI (14.12): her aşama sonunda sormadan `tools/github-gonder.sh` ile gönder; kullanıcıya zip verme, her şey GitHub'da dursun. Ayrıntı `docs/github.md`. Zorla gönderme (force) yok. Git LFS YOK: `filter=lfs` ekleme.
- Bulutta çalışırken depo `/mnt/project-files/Uzay` (ağ diski): derleme/test için `/tmp`'ye kopyalayıp orada çalıştır, bin/obj'yi ağ diskine yazma.
- Her oturum çalışan bir derleme ve kısa "ne değişti, neyi dene" notuyla biter.
- Veri: `game/data/{parts,hulls,ships}/*.json` + `flight.json`; testler bu gerçek dosyaları yükler (`TestData`). Ekonomi: `economy.json` (mallar, istasyonlar, asteroit alanları, korsan/yeniden doğma ayarları).
- Görsel kontrol bulutta mümkün: Godot 4.7.2 mono Linux'u GitHub releases'tan indir, `xvfb` kur, `--rendering-method gl_compatibility --write-movie /tmp/f.png --quit-after N -- --autopilot` ile kare al.
- KARAR (12.12): parça yerleşimi tamamen serbest + soket. UYGULANDI (adım 4): PartPlacement X/Y = parça merkezi (float), ShipBuilder.CheckPlacement (destek/çakışma), PlacementSnapper (mıknatıs), ShipDesign.TryHit. Editör: game/scripts/EditorScreen.cs, scenes/Editor.tscn; `res://scenes/Editor.tscn -- --editor-demo` ile bulutta görüntülenir.
- Sanat hattı: `art/source/{hulls,parts}/<id>.svg` (32 px/hücre @2x, katmanlar emit/dmg) → `tools/Uzay.ArtTool export` → `game/assets/sprites/`. Yoksa ShipView kutu çizer. Bulutta export'u /tmp kopyasında çalıştır, PNG + .import dosyalarını geri kopyala.
- Mevcut SVG'ler Claude'un yer tutucu çizimleri (scratch üretici /tmp'deydi, depoda değil); elle düzenlenebilir.
- Adım 6 (ekonomi): Sim `World/` (Station, Asteroid, Economy, Mining) + Simulation dünya kurulumu/yeniden doğma/korsan üretici. Dünya `Session.Sim`'de sahneler arası yaşar; atölye kariyerde envantere bağlı (`Session.Sandbox` = F9 serbest). İstasyon paneli `TradePanel.cs`, ortak kâğıt stili `Paper.cs`.
- Otomatik kontrol: `-- --autopilot [--workshop-check] [--autolog]`. Sahne değişince Main `_leaving` ile o kareyi bitirir.
- Adım 7: kayıt `World/SaveGame.cs` (SaveSystem.Capture/Restore, şablon gömülü), Godot `SaveService.cs` (user://saves auto/manual), `PauseMenu.cs`, `Settings.cs`. `game/export_presets.cfg`: Windows + Linux (bulut denemesi). Bulutta dışa aktarma: mono export templates 4.7.2 (github releases, 1,2 GB, `curl -C -` ile parça parça) → ~/.local/share/godot/export_templates/4.7.2.stable.mono; `--headless --export-release "Windows" ../build/windows/Uzay.exe`. Windows zip: indirmeler/Uzay-windows.zip.
- MVP-1 galaksi: `data/galaxy.json` + Sim `World/Galaxy.cs`, `World/GalaxyGenerator.cs` (seed → sistemler; GeneratorVersion değişince eski kayıtlar reddedilir, bilerek artır). Simulation.CurrentSystem tam sim, diğerleri özet. Kayıt sürüm 2 (seed + değişen durum). Godot: `GalaxyMap.cs` (M), `JumpSequence.cs`, kapı/yıldız/gezegen çizimi WorldDecor'da. Otomatik kontrol: `-- --autopilot --galaxy-check`.
