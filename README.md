# Uzay · A224 · Windows x64

Bu dal A224 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A224 sürümünde Poyraz’ın güvertesinde ikmali izle. Atölyede bir parçayı seç ve Ctrl+J ile eşlerini bul. Filo komutlarını uçuşta, Ticaret rotaları ve İlişkiler sekmelerini istasyonda aç.

## Oyunu başlatma

1. `SpaceGame-A224-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Poyraz / Atölye** seçeneğini aç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A224-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A224 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/6fc57bd17a22834a38d6192ae11862ed215c2500/tools/a224) · [Sürüm bilgisi](SURUM.txt)
