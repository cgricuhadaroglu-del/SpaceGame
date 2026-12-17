# Uzay · A208 · Windows x64

Bu dal A208 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A208 sürümünde **Filo hangarı** içinden Poyraz’ı aç ve F5 ile deneme uçuşuna çık. Yaklaş ve F11’i basılı tut. Rölantide dönen fanları ve pistonları, gaz verdiğinde açılan motor kanatlarını incele. Köz’de üretim emri vererek tayfanın teslimatını ve pres çevrimini izle.

## Oyunu başlatma

1. `SpaceGame-A208-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Filo hangarı** seçeneğini aç ve bir gemi seç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A208-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A208 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/333dbe534aaf10cfd6fd3bac8f023a9230abe5e0/tools/a208) · [Sürüm bilgisi](SURUM.txt)
