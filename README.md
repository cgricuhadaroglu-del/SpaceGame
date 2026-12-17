# Uzay · A209 · Windows x64

Bu dal A209 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A209 sürümünde Poyraz ile bir çatışmaya gir. Dış kaplamada lazerin sıcak izini ve isabet yönüne göre yayılan kalkan dalgasını izle. Güverte görünümünde tayfanın yangına müdahalesini takip et. Bir kruvazörün mühimmat ve reaktör patlamalarını karşılaştır.

## Oyunu başlatma

1. `SpaceGame-A209-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Filo hangarı** seçeneğini aç ve bir gemi seç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A209-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A209 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/495f009657d614f0620c68681eb0da23518f8d43/tools/a209) · [Sürüm bilgisi](SURUM.txt)
