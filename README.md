# Uzay · A204 · Windows x64

Bu dal A204 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A204 sürümünde filo hangarına girerek 12 geminin dış kaplamasını ve güvertesini karşılaştırabilirsin. Poyraz’ın modüler sistemi 11 gemiye daha uygulandı. Yeni 18 katmanda yalnızca kare ve yarım kareler kullanıldı. Oda düzenleri ve silah değerleri korundu.

## Oyunu başlatma

1. `SpaceGame-A204-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Filo hangarı** seçeneğini aç ve bir gemi seç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A204-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A204 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/f883a77959fe9147f0c83d0779e4a99cb15e8572/tools/a204) · [Sürüm bilgisi](SURUM.txt)
