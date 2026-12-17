# Uzay · A212 · Windows x64

Bu dal A212 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A212 sürümünde Sınır Karakolu’ndan ayrılırken yakın yıldızlarla uzaktaki gaz kuşaklarının hareketini karşılaştır. Tab ile haritayı aç ve Sistem haritası düğmesine bas. Yıldız, sis veya bulutsunun üzerinde bekleyerek bölgenin etkisini incele.

## Oyunu başlatma

1. `SpaceGame-A212-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Filo hangarı** seçeneğini aç ve bir gemi seç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A212-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A212 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/84eddf666b469cdd83b86b05e59aa11d3d165be6/tools/a212) · [Sürüm bilgisi](SURUM.txt)
