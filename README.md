# Uzay · A210 · Windows x64

Bu dal A210 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A210 sürümünde Poyraz’ın güvertesine yaklaş. Kırmızı donanımlı topçuların kamaradan nişan konsoluna yürüyüşünü ve taşıyıcıların yeşil enerji hücrelerini lazere teslim edişini izle. Hasarlı reaktörde iki mühendisin aynı anda nasıl çalıştığına bak.

## Oyunu başlatma

1. `SpaceGame-A210-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Filo hangarı** seçeneğini aç ve bir gemi seç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A210-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A210 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/2f05a3f190a667b08f1fc2d15f5bd0f158ba3e22/tools/a210) · [Sürüm bilgisi](SURUM.txt)
