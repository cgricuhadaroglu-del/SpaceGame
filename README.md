# Uzay · A225 · Windows x64

Bu dal A225 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A225 sürümünde başarısız atlamada varış bildirimi, atölyede dönüş kayması ve kopan bölmelerde kalan işaretler düzeltildi. Filo emirleri korundu. Toplu satış tahmini son kaydedilen stok seviyesini kullanıyor.

## Oyunu başlatma

1. `SpaceGame-A225-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Poyraz / Atölye** seçeneğini aç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A225-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A225 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/993ea0638685e3c59d333066369613e723f131e2/tools/a225) · [Sürüm bilgisi](SURUM.txt)
