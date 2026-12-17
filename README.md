# Uzay · A206 · Windows x64

Bu dal A206 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A206 sürümünde **Filo hangarı** içinden Poyraz’ı seç ve **F5** ile deneme uçuşuna çık. Yakın görünümde **F11** tuşunu basılı tutarak itki ver ve dön. Reaktör ve zırh gölgeleriyle motorların yansımalarını incele. Çemberler ve halkalar farklı boylardaki karelerle bunların köşegenden kesilmiş yarılarından oluşur.

## Oyunu başlatma

1. `SpaceGame-A206-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Filo hangarı** seçeneğini aç ve bir gemi seç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A206-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A206 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/b33f473a30bf208b876fabc7c7aecf29282d0d03/tools/a206) · [Sürüm bilgisi](SURUM.txt)
