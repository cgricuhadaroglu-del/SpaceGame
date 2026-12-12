# Uzay: geliştirici notları (Claude için)

- Sahip Çağrı, Türkçe yazar; kodu Claude yazar, Çağrı karar verir ve test eder.
- Motor: Godot 4.7 + C# (Godot.NET.Sdk 4.7.2, net8.0). GDScript yalnız küçük UI yapıştırması için.
- Oyun kuralları `src/Uzay.Sim` içinde, Godot'a referans vermez, `dotnet test Uzay.sln` ile testlenir. `game/` ince katman.
- Simülasyon sabit adımlı (`SimClock`, 60 adım/sn); görüntü `Clock.Alpha` ile ara değerler. Duraklatma ve hız (0,5x-4x) saatte.
- Oyuncuya görünen her metin `game/locale/strings.csv` anahtarından (TR+EN).
- Dosya adları ve parça kaydı ↔ sprite bağı: `docs/naming.md`.
- Git yalnız yerel; uzak depo ekleme, push yapma (kullanıcı kararı).
- Bulutta çalışırken depo `/mnt/project-files/Uzay` (ağ diski): derleme/test için `/tmp`'ye kopyalayıp orada çalıştır, bin/obj'yi ağ diskine yazma.
- Her oturum çalışan bir derleme ve kısa "ne değişti, neyi dene" notuyla biter.
