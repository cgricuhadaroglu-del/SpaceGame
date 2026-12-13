# Topluluk planı: Steam sayfası ve Discord test sürümleri (Cosmoteer kararı C8)

Durum: taslak plan, v0.40 (13.12.2026). Tarih ve sayı yok; hepsi dikey dilim bittikten sonraya bağlı.

## Sıra
1. **Dikey dilim bitince** Steam sayfası "Yakında" olarak açılır (karar 374: önce ücretsiz demo, Erken Erişim yok). Sayfa metni ve görseller `docs/steam/magaza.md`.
2. **Discord sunucusu** aynı gün açılır. Kanallar: duyurular, test-sürümleri, hata-bildirimi, denge, gemi-tasarımları (blueprint dosyası paylaşımı, karar 338), öneriler.
3. **Test sürümleri** önce Discord test kanalına çıkar. Oyunda kanal "test sürümü" yazar (game/data/changelog.json `channel`). Dağıtım: Steam Playtest (ayrı uygulama kimliği, mağaza sayfasını bozmaz). Alternatif: Steam beta dalı + anahtar.
4. **Demo** (karar 375: küçük galaksi, ilk tür, temel sistemler) Steam Next Fest'e uygun zamanda; demo kaydı tam sürüme taşınır (karar 376).

## Oyun içi destek (v0.40'ta var)
- Ana menü → **Neler yeni**: sürüm kanalı + son 3 sürümün notları (TR/EN). Yeni sürümde "◈ yeni" işareti.
- **Geri bildirim** formu (karar 379-380): not bilgisayara metin dosyası olarak kaydedilir, ağ yok. Dosyada sürüm ve kanal yazar; oyuncu Discord'a ya da Steam forumuna ekler.
- **Hile konsolu** (F8): test edenler hızlı deneme yapabilsin; kayıt "hileli" işaretlenir, başarımlar kapanır (karar 205). Hata bildiriminde hileli kayıt belirtilir.
- Sürüm notu her test sürümünde `changelog.json` başına eklenir (test bunu denetler: en yeni üstte, iki dil eşit).

## Test sürümü döngüsü (öneri)
- Her test sürümünde: sürüm notu, bilinen sorunlar, "ne denensin" listesi (2-3 madde).
- Geri bildirim etiketleri: hata / denge / öneri / diğer (formdaki türlerle aynı).
- Kayıt uyumu: test sürümleri arasında kayıt bozulabilir (oyunda yazar); demo ve tam sürüm arası uyum korunur.

## Kullanıcıdan gereken (açık)
- Discord sunucu adı ve davet bağlantısı (oyuna ve mağaza sayfasına eklenecek; şimdilik bağlantı YOK, uydurulmadı).
- Steamworks hesabı (100 USD Steam Direct) ve Playtest uygulaması.
- Moderasyon: kim bakacak, ne sıklıkla.
