# Uzay · A203 · Windows x64

Bu dal A203 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A203 sürümünde Poyraz fırkateynine özgü 32 yeni görsel katman var. Gövde, odalar, silahlar ve tayfa yalnız kare ve yarım kare modüllerden oluşuyor. Diğer 11 atölye planının kaplamaları korunuyor.

## Oyunu başlatma

1. `SpaceGame-A203-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Poyraz / Atölye** seçeneğini aç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A203-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A203 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/4008f6faaec0c463b2b15d899de6a7b161aee14f/tools/a203) · [Sürüm bilgisi](SURUM.txt)
