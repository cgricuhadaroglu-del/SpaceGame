# Uzay · A196 RC7 · Windows x64

Bu dal A196 sürüm bilgilerini ve Windows paketini doğrulamak için gereken dosyaları içerir. **Oyun arşivi ayrı dağıtılır.** GitHub'ın bu daldaki ZIP indirmesi oyun dosyalarını içermez.

## Oynama

1. `SpaceGame-A196-RC7-Win64.zip` dosyasını yeni bir klasöre çıkar.
2. `Uzay.exe`, `Uzay.pck` ve `data_Uzay_windows_x86_64` klasörünün bir arada olduğunu kontrol et.
3. `Uzay.exe` ile başlat. Önceki bir kuruluma veya parça birleştirmeye gerek yoktur.

## Doğrulama

PowerShell'de indirilen ZIP'in bulunduğu klasörden aşağıdaki komutu çalıştır. Dönen SHA-256 değeri [SHA256SUMS](SHA256SUMS) dosyasındaki ilk değerle eşleşmelidir.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SpaceGame-A196-RC7-Win64.zip'
```

[Kaynak ve paketleme araçları](https://github.com/cgricuhadaroglu-del/SpaceGame/tree/63cf55b4157b18fdcae25c359f8c89d4ec32d34f/A196) · [Sürüm kaydı](SURUM.txt)
