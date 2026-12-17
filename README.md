# Uzay · A202 · Windows x64

Bu dal A202 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A202 tüm nesnelerde kareleri ve köşegenden kesilmiş yarım kareleri kullanır. On bir gemi planının ayrı boya desenleri var. Hareketli efektler, rota ve duvarlar da karelerin oranını korur. İstasyonlar ile yıldız kapılarında geçiş ve yanaşma noktaları yapının hücre planına bağlıdır.

## Oyunu başlatma

1. `SpaceGame-A202-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. Serbest atölyede **Kapılar** sekmesinden iki odanın ortak duvarına kapı ekleyebilirsin. **Yolu dene** ile tayfanın geçişini izle. Gemiye yaklaştığında tayfanın taşıdığı mermiler, enerji hücreleri ve füzeler görünür.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A202-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A202 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/fdf6eece176ad4af83ca974f11eb990a5be71455/tools/a202) · [Sürüm bilgisi](SURUM.txt)
