# Ücretsiz demo: itch.io yayını (15.12, v0.72)

Durum: paket hazır, **yayınlanmadı**. Yayın kullanıcının itch.io hesabından, kullanıcının onayıyla yapılır.
Karar dayanağı: 374-376 (önce ücretsiz demo; demo = küçük galaksi, temel gemiler; demo kaydı tam sürümde sürer),
405-406 (ad kesin değil, ton karışık ve savaş vurgulu), 446-447 (yapay zekâ kullanımı dürüstçe açıklanır).

## Paket

| Dosya | Ne | Boyut |
|---|---|---|
| `UzayDemo-0.72-Setup.exe` | Kurulum (NSIS). Yönetici izni istemez, `%LOCALAPPDATA%\Programs\UzayDemo`, Başlat + masaüstü kısayolu, Uygulamalar'dan kaldırılır. Dil seçimi TR/EN. | ~141 MB |
| `UzayDemo-0.72-windows.zip` | Kurulumsuz (çıkar, çalıştır) | ~163 MB |

- Üretim: `tools/demo-surum.sh <godot>` → `build/itch/`. Kurulum betiği `tools/kurulum/UzayDemo.nsi`, okuma notu `tools/kurulum/OKU-BENI-demo.txt`.
- Godot ön ayarı "Windows Demo" (özellik etiketi `demo`): 12 sistem, 4 gemi, 3 gövde, 2 senaryo (`World/DemoMode.cs`). Simge `game/icon.ico`.
- Dosyalar GitHub'da ayrı `itch-demo` dalında 90 MB parçalar + `BIRLESTIR.bat` olarak durur (tek dosya 100 MB sınırı; bu oturumdan Releases açılamıyor). main'e commit'lenmez.
- **Windows'ta denenmedi.** Linux'ta Windows için dışa aktarıldı; kurulum paketi Linux'ta `makensis` ile derlendi. İlk yayından önce bir Windows bilgisayarda: kur, aç, yeni oyun, kaydet, kaldır.
- İmzasız: SmartScreen "Ek bilgi > Yine de çalıştır" uyarısı çıkar (sertifika yıllık ücretli; demo için şart değil).

## itch.io sayfa alanları

- **Title:** Uzay (Demo) — çalışma adı. "Kadim Kapılar" kesinleşirse sayfa adı ve adresi sonra değişebilir (adres değişince eski bağlantı kırılır; kesinleşmeden adresi `uzay-demo` tut).
- **Project URL:** `<kullanıcı>.itch.io/uzay-demo`
- **Kind of project:** Downloadable
- **Release status:** In development
- **Pricing:** No payments (ya da "$0 or donate"; karar 377 düşük fiyat tam sürüm için)
- **Uploads:** iki dosya da, platform kutusu **Windows** işaretli. Setup'ı üste koy.
- **Genre:** Simulation (ikinci: Strategy). **Tags:** space, spaceship, ship-builder, trading, mining, real-time-with-pause, top-down, sandbox, singleplayer, procedural-generation
- **Languages:** English, Turkish. **Inputs:** Keyboard, Mouse.
- **Community:** Comments açık (karar 379 geri bildirim).
- **Cover image:** 630×500. Geçici: `docs/itch/kapak-630x500.png` (eski Steam kapsülünden kırpıldı, eski görünüm). Yenisi önerilir.
- **AI disclosure (zorunlu):** aşağıdaki metin + formdaki kutular dürüstçe işaretlenir.

### Kısa açıklama (Short description)

- TR: Gemini parça parça kur, kaz, ticaret yap, korsanlarla duraklatılabilir gerçek zamanlı savaşa gir. Ücretsiz demo.
- EN: Build your ship part by part, mine, trade and fight pirates in real time with pause. Free demo.

### Açıklama (EN önce, altında TR)

**EN**

> **Uzay** (working title) is a top-down, single-player space game about building your own ship and fighting with it. This is a free demo of an early build.
>
> - **Build it yourself.** Lay hull squares and place engines, reactors, shields, guns and armor anywhere. Mass, power and crew routes all follow the layout.
> - **Every square takes the hit.** Damage lands square by square. Lose the neck and the bow breaks off; lose the core and the ship is done.
> - **Real-time combat with pause.** Kinetic guns recoil and smoke, energy weapons charge and pulse. Pirates close in, snipe from range or circle around.
> - **Mine, trade, grow.** Mine asteroids, haul cargo between stations, take contracts, upgrade your ship.
>
> **What's in the demo:** a 12-system galaxy, 4 starter ships, 2 starting scenarios (pilot, trader). Your demo save carries over to the full game.
>
> **Early build.** Expect rough edges and balance changes. Feedback in the comments is very welcome.
>
> Windows 10/11, 64-bit. Installer or portable zip. Files are unsigned: on the SmartScreen prompt choose "More info > Run anyway".

**TR**

> **Uzay** (çalışma adı) kendi gemini kurup onunla savaştığın, yukarıdan bakışlı, tek oyunculu bir uzay oyunu. Bu, erken bir sürümün ücretsiz demosu.
>
> - **Kendin kur.** Gövde karelerini döşe, motor, reaktör, kalkan, silah ve zırhı istediğin yere koy. Kütle, enerji ve tayfa yolları yerleşime göre değişir.
> - **Her kare darbe alır.** Hasar kare kare işler. Boyun koparsa burun gider, çekirdek giderse gemi biter.
> - **Duraklatılabilir gerçek zamanlı savaş.** Kinetik silahlar geri teper ve duman salar, enerji silahları şarj olup atım yapar. Korsanların kimi yaklaşır, kimi uzaktan vurur, kimi yandan dolanır.
> - **Kaz, taşı, büyü.** Asteroit kaz, istasyonlar arası yük taşı, sözleşme al, gemini yükselt.
>
> **Demoda:** 12 sistemlik galaksi, 4 başlangıç gemisi, 2 başlangıç senaryosu (pilot, tüccar). Demo kaydın tam sürümde devam eder.
>
> **Erken sürüm.** Pürüzler ve denge değişiklikleri olacak. Yorumlara yazılan her not işe yarar.
>
> Windows 10/11, 64 bit. Kurulum ya da kurulumsuz zip. Dosyalar imzasız: SmartScreen'de "Ek bilgi > Yine de çalıştır".

### Yapay zekâ açıklaması (sayfaya aynen; karar 447: kısa, açık, dürüst)

> **AI disclosure.** This game is designed, directed and play-tested by one person. Its code was written with an AI assistant (Claude). Ship, part and station graphics were drawn by scripts and Blender scenes that the assistant wrote, then reviewed and revised; sound effects and music are synthesized by code. No image, music or voice generation model was used.
>
> **Yapay zekâ açıklaması.** Oyunu tek kişi tasarlıyor, yönetiyor ve test ediyor. Kodu bir yapay zekâ asistanıyla (Claude) yazıldı. Gemi, parça ve istasyon çizimleri bu asistanın yazdığı betikler ve Blender sahneleriyle üretilip elden geçirildi; ses efektleri ve müzik kodla sentezleniyor. Görsel, müzik ya da ses üreten bir model kullanılmadı.

Not: itch.io 2026 Kasım'da kuralını sıkılaştırdı: yapay zekâ kullanımı açıklamada açıkça yazılmalı; "çok az insan katkısıyla" üretilen oyunlar aramadan kaldırılabilir; kullanıcılar "No AI" süzgeciyle bu oyunları gizleyebilir. Yani sayfa bazı oyunculara görünmeyecek. Gizlemek kural ihlali olur; açık yazmak doğru yol. (PC Gamer 3.11.2026, 80.lv.)

## Görseller

itch.io ekran görüntüsü önerisi: 3-5 adet, 16:9. Ayrıca sayfaya bir YouTube/Vimeo videosu gömülebilir (dosya doğrudan yüklenmez).

Elde olanlar (`/mnt/project-files/indirmeler/`), hepsi **eski görünüm** (13-15.12 arası; v0.72'den önce):
- `video/v068-silahlar-ve-atislar.mp4`, `video/v071-denge-boya-paket-turu.mp4`: en yeni; YouTube'a liste dışı yüklenip gömülebilir.
- `video/v064-namlu-duman-ic-odalar.mp4`: yakın savaş ve iç odalar.
- `magaza-gorselleri/01-05_{tr,en}.png` (1920×1080, altyazılı): 13.12 görünümü, artık oyunla uyuşmuyor; kullanma.
- `sanat/v052-savas.png`, `sanat/v053-kare-govde.png`, `sanat/v051-kopan-parca.png`, `sanat/v050-atolye.png`: tek tek kullanılabilir ama eski.

Gereken yeni kareler (demo derlemesiyle, 1920×1080): (1) korsanla yakın savaş, namlu dumanı, (2) atölyede gemi kurma, (3) kopan burun / kare hasarı, (4) asteroit kazısı + istasyon, (5) galaksi haritası. Bir GIF: kısa savaş (5-8 sn). Bulutta `--autopilot` ile alınabilir.

## Yükleme adımları (kullanıcı)

1. itch.io'da hesap aç (https://itch.io/register), e-postayı doğrula.
2. Sağ üst menü > **Upload new project**.
3. Yukarıdaki alanları doldur, açıklama ve AI disclosure metnini yapıştır.
4. **Uploads** > *Upload files*: `UzayDemo-0.72-Setup.exe` ve `UzayDemo-0.72-windows.zip` (GitHub `itch-demo` dalını Code > Download ZIP ile indir, `BIRLESTIR.bat` çalıştır). Her birinde **Windows** kutusunu işaretle. (Sınır dosya başına 1 GB.)
5. Kapak ve ekran görüntülerini ekle.
6. **Visibility: Draft** ile kaydet, sayfayı kendin gör. Hazır olunca **Public**.
7. Sonraki sürümler: aynı sayfada eski dosyayı sil, yenisini yükle (ya da butler, aşağıda).

### butler (isteğe bağlı, otomatik yükleme)

- https://itch.io/user/settings/api-keys → API anahtarı. Bu anahtar gizli; sohbete yazılmaz, bulut ortamına ortam değişkeni (`BUTLER_API_KEY`) olarak eklenir.
- `butler push build/demo/UzayDemo <kullanıcı>/uzay-demo:windows --userversion 0.72` (kurulumsuz klasör; butler yalnız değişeni yükler).
- Kurulum dosyası (Setup.exe) elle yüklenir; butler klasör ya da zip için uygun.
