# GitHub'a gönderme

Depo: https://github.com/cgricuhadaroglu-del/spacegame (özel), dal `main`.

Kural (Çağrı, 14.12): her iş aşaması bitince sormadan GitHub'a gönderilir. Zip paketi verilmez, her şey GitHub'da durur.

## Nasıl

1. İşini her zamanki gibi `main` dalına commit'le (ortak ağaçta ayrı index kuralı geçerli).
2. Depo kökünde çalıştır:

```
tools/github-gonder.sh
```

Betik yerel `main` dalını GitHub'daki `main` dalına gönderir. Zorla gönderme yapmaz. GitHub'da bizde olmayan commit varsa durur; o zaman önce `git fetch <url> main && git merge FETCH_HEAD` ile birleştir, sonra yeniden çalıştır.

Bulutta: oturuma `cgricuhadaroglu-del/spacegame` deposu ekli olmalı (yoksa gönderim reddedilir). Ağ diskinde (`/mnt/project-files/Uzay`) git yavaştır; gönderim birkaç dakika sürebilir.

## Depoya ne girer, ne girmez

Girer: kaynak kod (`src`, `tests`, `game/scripts`), veri (`game/data`, `game/locale`), oyunun kendi varlıkları (`game/assets`, `art/source`), araçlar (`tools`), belgeler (`docs`).

Girmez: derleme çıktıları (`bin`, `obj`, `.godot`, `build`), dışa aktarılmış oyun (`.exe`, `.pck`), zip/tar paketleri, video ve test ekran görüntüleri, `indirmeler/` klasörü. Bunlar `.gitignore` içinde.

Kimlik bilgisi, anahtar, kişisel yol ya da e-posta depoya yazılmaz.

## Git LFS yok

Depoda Git LFS kullanılmaz (14.12). Sebep: bulut ortamı LFS sunucusuna (lfs.github.com) erişemiyor ve eski LFS deposunda bozuk nesneler vardı. Geçmiş bir kez yeniden yazıldı: LFS işaretçileri gerçek dosyalarla değiştirildi, commit mesajları ve sırası aynı kaldı, commit kimlikleri değişti. Çok eski commit'lerdeki 19 dosyanın içeriği kayıptı; onların yerinde tek satırlık "eksik LFS nesnesi" notu durur, güncel sürümde eksik dosya yoktur.

Yeni dosya eklerken `git lfs track` kullanma, `.gitattributes` içine `filter=lfs` satırı ekleme. Tek dosya sınırı 100 MB; şu an en büyük dosya yaklaşık 1 MB. Depo büyürse (1 GB üstü) büyük ikili dosyalar için yeniden düşünülür.
