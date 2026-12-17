# Uzay · A218 · Windows x64

Bu dal A218 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A218 sürümünde Poyraz’ın motorlarını ve zırhını atölyede incele. Filo hangarında altı medeniyetin kaplamalarını karşılaştır. 10, 25, 50 ve 100 gemilik uçuşları çalıştırmak için kaynak dalındaki derleme kılavuzunu kullan.

## Oyunu başlatma

1. `SpaceGame-A218-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Poyraz / Atölye** seçeneğini aç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A218-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A218 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/8fbc3f502eb15a6347487327b3602fc8a22edc43/tools/a218) · [Sürüm bilgisi](SURUM.txt)
