# Uzay · A235 · Windows x64

Bu dal A235 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A235 sürümünde atölyede F7, F8 ve F9 ile simetriyi, kapı bağlantılarını ve ikmal hatlarını denetleyebilirsin. Liman, gezegen, zırh ve savaş görselleri yenilendi. Filo kuşatması ve Beşinci dinleyici dosyası eklendi. Kalabalık çatışmalarda görüş alanı dışında kalan donanım ve mermilerin çizimi azaltıldı.

## Oyunu başlatma

1. `SpaceGame-A235-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Poyraz / Atölye** seçeneğini aç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A235-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A235 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/9867adcaf0f797bb4c2ede813bd8b3312d5db39a/tools/a235) · [Sürüm bilgisi](SURUM.txt)
