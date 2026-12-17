# Uzay · A213 · Windows x64

Bu dal A213 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A213 sürümünde Tab ile haritayı aç. Sistem haritasında Madenler katmanını aç ve bir kuşağı işaretle. Menzilde F tuşunu basılı tutarak madencilik lazerini çalıştır. Parlayan zengin parçaya yaklaşarak onu ambara al.

## Oyunu başlatma

1. `SpaceGame-A213-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Filo hangarı** seçeneğini aç ve bir gemi seç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A213-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A213 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/2eecde289dd9d4c347ef95a4ca5cffcf3c9e00a9/tools/a213) · [Sürüm bilgisi](SURUM.txt)
