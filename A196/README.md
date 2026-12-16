# A196 RC7 · Sanat ve Windows dağıtımı

Windows dağıtımında resimler 13 kaynak atlasından alınır. Her kare ayrı PNG dosyası olarak okunur ve küçültülmüş doku seviyeleriyle önbelleğe girer. Görsel kimlikleri ve kare seçimleri `Source/Hooks` altında, kaynak atlaslar `art` altındadır. Mürettebat, gövdeler, kamaralar, motorlar, istasyonlar, gök cisimleri, parçalar, portreler ve efektler bu dosyaları kullanır. Bazı parça türleri aynı kareyi paylaşır. HUD, menzil ve seçim göstergeleri işlevsel çizimlerdir.

## Paketi doğrulama

Depo kökünde Python 3.10 veya üstüyle çalıştır. İndirilen Windows arşivi örnekteki konumda bulunmalı ya da ilk argüman olarak dosyanın gerçek yolu verilmeli.

```sh
python A196/build.py SpaceGame-A196-RC7-Win64.zip --check-sources
```

Girdi olarak yalnızca orijinal A196 RC7 Win64 arşivi kabul edilir. Denetimde ZIP özeti, içindeki 197 dosyanın CRC değerleri, PE x64 başlığı, PCK içindekiler, kayıtların MD5 değerleri ve 237 karelik görsel listesi kontrol edilir. `--check-sources` seçeneği kaynak dosyaların SHA-256 değerlerini `manifest.json` ile karşılaştırır.

## Sanat paketini yenileme

```sh
python -m pip install Pillow numpy
python A196/build.py SpaceGame-A196-RC7-Win64.zip build/Uzay-A196-Win64.zip
```

İkinci yol yeni bir ZIP olmalı. Betik geçici klasörde çalışır. Önceki oyun sürümünü veya bir Cecil paketini istemez. Ana yürütülebilir dosyayı, simülasyonu ve bağlantıları tamamlanmış oyun DLL'sini orijinal A196 dağıtımından alır. Kod değişiklikleri için .NET 8 SDK ile aynı komuta `--compile-hooks` eklenebilir. Bu seçenek yalnızca `SpaceNext.dll` dosyasını yeniden derler. `Source/Build` ilk bağlantıların kaynağını gösterir. Bu bağlantılar ikinci kez uygulanmaz. Tam Godot editör derlemesi ayrı bir çalışmadır.

Atlasların satır ve sütun sayısı `Source/slice_atlases.py` içinde tanımlanır. Kimlik değişikliklerinde yükleyici ve doğrulama listesi de güncellenmelidir. Düzenlenmiş bir atlasla çalışırken `--check-sources` kullanma. Doğrulanmış orijinal içerikle aynı PCK özetini üretmek için PNG kodlayıcısı da aynı çıktıyı üretmelidir.

## Sürüm kanıtı

- Dağıtılan `Uzay.pck` içinde 723 kayıt ve 237 PNG var. Eski sprite ve içe aktarılmış doku girdileri kaldırıldı. Atlaslar yeniden işlendiğinde aynı PCK özeti elde edildi.
- Sürüm testinde 936 yöntemin JIT kontrolü hatasız tamamlandı. Godot 4.7.2 .NET Linux yazılım çizicisinde uçuş, savaş, uzak kamera, gezegen ve portreler dahil örnek sahneler incelendi.
- Windows çalıştırma, fiziksel ekran kartındaki FPS ve etkileşimli atölye düzenleme akışı bu testlerin kapsamı dışındadır. Yeni derleme komutu için tam Windows testi yapılmadı.
