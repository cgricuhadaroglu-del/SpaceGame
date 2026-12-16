# SpaceGame A196 RC7 — sanat ve görsel altyapı

Bu klasör, doğrulanmış A195 RC6 dışa aktarımından A196 RC7 çalıştırılabilir
paketini üreten kaynakları içerir. Ana Godot editör projesine kaynak düzeyinde
birleştirme henüz yapılmamıştır; eski editör varlıkları depo geçmişi ve ana
kaynak ağacında korunmuştur. Oyuncuya verilen RC7 arşivi bağımsızdır.

## Yeni sanat

13 özgün raster atlas (art/) işlenerek 237 PNG ve kare dizini üretilir.
Yeni PCK yalnızca bu atlasların görsellerini içerir; önceki resim, SVG,
import edilmiş doku ve bunların referansları dışa aktarımda kaldırılır.
Mevcut simülasyon, ses, yazı tipi ve yerelleştirme korunur.
Gemiler, gövde parçaları, gezegenler, asteroitler, istasyonlar, arka plan,
mürettebat, güverte, portre, ikon ve efektler doku temellidir.
HUD, hit göstergeleri ve seçim/ölçüm geometrileri işlevsel çizimlerdir.
Bazı eski yardımcı yöntemler derlenmiş kodda bulunabilir ancak ana görsel
yolları yeni atlaslara yönlendirilmiştir. Parça çeşitleri kategorilere göre
ortak atlas karelerini kullanabilir.

## Derleme

Gereksinimler: .NET 8 SDK, Python 3, Pillow, NumPy, Mono.Cecil 0.11.6,
tam SHA256'sı build.py içindeki A195 RC6 Windows paketi.

```sh
python -m pip install pillow numpy
python build.py /path/SpaceGame-A195-RC6-Win64.zip /path/SpaceGame-A196-RC7-Win64.zip --cecil /path/Mono.Cecil.0.11.6.nupkg
```

Çıktı ZIP'i boş bir klasöre açılır, Uzay.exe çalıştırılır. Eski kurulum gerekmez.
Paketin SHA256 özeti: a5c123441c523382cac951bfd33ae15bef2570ca084292df3574b9869c0d1ad7

## Doğrulama

- Derleme başarılı. JIT: 936 yöntem, 0 hata.
- PCK: 723 kayıt, 237 yeni PNG; eski görsel dosyaları yok.
- ZIP: 197 dosya, bütün ZIP CRC ve dosya SHA256 denetimleri başarılı.
- Uzay.Sim.dll A195 ile bire bir aynı.
- Linux Godot .NET, OpenGL uyumluluk, yazılımsal grafik ile uçuş, filo savaşı,
  uzak görünüm, ayarlar, mürettebat demo, gezegen, portre ve silah/gövde
  demo sahneleri görüntülendi. Atölye giriş ekranı görüntülendi; etkileşimli
  atölye düzenlemesi uçtan uca doğrulanmadı.
- Windows EXE ve gerçek GPU performansı bu ortamda çalıştırılmadı.
- Ana Godot proje kaynakları derlenmedi; tüm oyun mekaniklerini yeniden
  test eden kapsamlı bir regresyon paketi değildir.
