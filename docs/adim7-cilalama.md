# Adım 7: cilalama + test

## Yeni

- **Kayıt / yükleme.** Oyun kenetlenince, atölyeye girip çıkınca ve kapanırken kendiliğinden kaydeder. Esc menüsünden elle de kaydedebilirsin. Açılışta son kayıttan devam eder.
  - Kayda girenler: kredi, depo parçaları, gemin (kendi tasarımın dahil), kargo, hasar, istasyon stokları, kazılan taşlar.
  - Kayıt yeri: `%APPDATA%\Godot\app_userdata\Uzay\saves` (`auto.json`, `manual.json`).
  - Kayıt sürüm numarası taşıyor (demo kaydının tam sürümde açılması, karar 376, için temel).
- **Esc menüsü:** devam, kaydet, son kaydı yükle, yeni oyun, ayarlar, kaydet ve çık.
- **Ayarlar:** tam ekran, arayüz ölçeği (%100 / %125 / %150), dil (Türkçe / English). `user://settings.cfg` içinde kalır.
- **Windows sürümü:** `indirmeler/Uzay-windows.zip`. Aç, `Uzay.exe`'ye çift tıkla. Godot ya da .NET kurman gerekmez.

## Ne denemelisin

1. Windows sürümünü aç. İlk açılışta yeni oyun başlar.
2. Biraz kaz, sat, bir istasyona kenetlen ("oyun kaydedildi" yazısı çıkmalı). Oyunu kapat, yeniden aç: aynı yerden devam etmeli.
3. Esc > Ayarlar: tam ekran ve arayüz ölçeği çalışıyor mu? Yazılar okunuyor mu?
4. Atölyede kendi gemini kur, onayla, oyunu kapatıp aç: gemin duruyor mu?

## Varsayımlar

1. İki kayıt yuvası (otomatik + elle). Çoklu yuva, Steam Cloud ve otomatik yedekler (karar 394) sonra.
2. Korsanlar ve uçuştaki mermiler kayda girmez; yüklenince çevre temiz başlar.
3. Açılışta ana menü yok; doğrudan son kayıttan devam eder (canlı galaksi menüsü, karar 459/361, sonra).
4. Kayıt yüklenemezse (bozuk ya da daha yeni sürümden) yeni oyun başlar ve uyarı çıkar.
5. Tuş atama (karar 383), ses ayarları (ses yok henüz) ve VFX kalitesi (karar 398) sonra.

## Bulutta denenen

- 78 otomatik test geçti (4'ü yeni kayıt testi: gidiş-dönüş, kendi tasarımın, bozuk tasarım, yeni sürüm reddi).
- Godot içinde: kaydet → yükle sonrası kredi ve konum aynı geldi; Esc menüsü göründü.
- Linux dışa aktarımı bulutta çalıştırıldı: veri dosyaları pakette, otomatik pilot döngüsü çalıştı. **Windows exe üretildi ama burada çalıştırılamadı**; ilk deneme senin bilgisayarında.
- Performans: çekirdek 40 gemide adım başı ~0,1 ms, 200 gemide ~1 ms (saniyede 60 adım için rahat).

## Kendin dışa aktarmak istersen

Godot editöründe: Editor > Manage Export Templates > Download (4.7.2 mono). Sonra Project > Export > Windows > Export Project. Ayar dosyası `game/export_presets.cfg` depoda hazır; çıktı `build/windows/` altına gider.
