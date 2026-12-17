# Uzay · A237 · Windows x64

Bu dal A237 Windows paketinin sürüm bilgilerini ve doğrulama dosyalarını içerir. Oyun arşivi ayrı dağıtılır. GitHub'dan bu dalı ZIP olarak indirdiğinde yalnızca doğrulama dosyalarını alırsın.

A237 sürümünde altı medeniyet için farklı zırh bağlantıları, gömme havalandırmalar, taşıyıcılar ve servis kapakları var. Gövde malzemeleri reaktörlere, motora ve yerel isabetlere farklı tepki verir. Filo hedef araması, patlama çizimi ve yıldız katmanları iyileştirildi. Atölye kapıları ile tayfa erişimi düzeltmeleri korunuyor.

## Oyunu başlatma

1. `SpaceGame-A237-Win64.zip` arşivinin tamamını boş bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck`, `Grid` ve `data_Uzay_windows_x86_64` aynı klasörde kalmalı.
3. `Uzay.exe` dosyasını çalıştır. **Poyraz / Atölye** seçeneğini aç. **Dış kaplama** ile güverte ve dış zırh arasında geçiş yap.
4. **F5** ile deneme uçuşuna çık. Yakın çekimde **F11** tuşunu basılı tutarak kaplamayı incele. **B** ile atölyeye dön.

## 1080p filo ölçümü

İsteğe bağlı sınama için paketi açtığın dizinde PowerShell ile `powershell.exe -NoProfile -File .\WinCheck.ps1` çalıştır. Dört oturum 10, 25, 50 ve 100 gemiyle yapılır. Gerçek kare süreleri ve kare başına ayrılan bellek Belgeler altında yeni bir CSV dosyasına yazılır. Windows üzerinde 60 FPS hedefi henüz doğrulanmadı.

## Paket doğrulama

PowerShell'de arşivin bulunduğu klasörden şu komutu çalıştır. Sonucu [SHA256SUMS](SHA256SUMS) dosyasının ilk satırıyla karşılaştır.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A237-Win64.zip'
```

Paket içeriği ve bütünlüğü kontrol edildi. Oynanış testleri Linux üzerinde Godot .NET ile yapıldı. Windows'ta doğrudan çalıştırma testi yapılmadı.

[A237 kaynakları ve derleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/10680a1396aa10e6f9eb5fc00d7a80a2e4e3c981/tools/a237) · [Sürüm bilgisi](SURUM.txt)
