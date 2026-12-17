# Uzay · A245 · Windows x64

Bu dal A245 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır.

## Oyunu başlatma

1. `SpaceGame-A245-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır.

## A245’te deneyebileceklerin

- Köz’ün güvertesinde tayfanın taşıdığı enerji hücrelerini ve rafları izle. Savaş sırasında isabetlerin zırha ve reaktöre etkisini karşılaştır.
- Atölyede **F7** ile ayna önizlemesini aç. **Ctrl+Enter** eksik eşleri ekler. **F9** enerji, mühimmat ve tayfa yollarını gösterir. **F4** uçuş kontrolünü açar.
- Tersanede omurgadan kalkışa kadar montajı izle. Limanda üretim girdilerini ve bir dakika sonraki stok tahminini incele.
- Çatışmada kanatların hedef seçimine ve hasarlı gemiyi koruyan refakatçilere bak.
- **Son Vardiya** çağrısını alınca **I** ile kaptan panelini açıp **Vardiya** sekmesine geç. Röleye 12 metre yaklaş, Suna’nın mesajını dinle ve iletim hakkını nasıl kullanacağına karar ver.

## Paket doğrulama

PowerShell’de arşivin bulunduğu klasörde aşağıdaki komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A245-Win64.zip'
```

Paket bütünlüğü doğrulandı. Linux üzerinde Godot 4.7.2 .NET ile 35 oynanış senaryosu geçti. Windows’ta doğrudan açılış denenmedi. Performans ölçülmedi.

[A245 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/e470577c8653b317329e466fad5c846fbf1d5033/tools/a245) · [Sürüm bilgisi](SURUM.txt)
