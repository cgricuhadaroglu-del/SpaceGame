# Adım 4: Gemi editörü (atölye masası)

Durum: çalışıyor, otomatik testler geçiyor (61/61). Bulutta otomatik deneme ile görüntülendi (`indirmeler/editor-denemesi.gif`). **Elle kullanılmadı**; kullanım hissi Çağrı'da.

Karar: **tamamen serbest yerleşim + soket** (Çağrı, 12.12.2026 13:09; karar 20, 247).

## Nasıl açılır

- Uçuş sahnesinde **B** → atölye açılır, o anki geminin şablonu yüklü gelir.
- Atölyede **Uç (F5)** → tasarımla hemen uçuşa geçilir (karar 457'deki "test sahnesi" yerine şimdilik bu).

## Kullanım

| Girdi | İş |
|---|---|
| Soldaki listeden parça seç | Parça fareye yapışır (hayalet). Yeşil = konabilir, kırmızı = konamaz, sebebi alttaki satırda |
| Sol tık | Yerleştir (parça elde kalır, art arda koyabilirsin) |
| Gemideki parçaya sol tık | Parçayı al ve taşı |
| Sağ tık / Esc | Elindekini bırak (taşıma iptal olursa parça eski yerine döner) |
| Sağ tık / Del (parça üstünde) | Sil |
| Q / E | 90° döndür |
| Alt basılı | Mıknatıssız, tamamen serbest |
| Tekerlek | Yakınlaştır |

Sağ panel: ad, gövde seçimi, kayıtlı şablonu yükle, kütle ve enerji çubukları, canlı istatistik (ivme, azami hız, dönüş, kalkan, hasar/sn, kargo, dayanıklılık), sorun listesi (karar 283: kırmızı + açıklama, otomatik düzeltme yok). **Kaydet** şablonu `user://blueprints/<ad>.json` olarak yazar (Windows: `%APPDATA%\Godot\app_userdata\Uzay\blueprints`); uçuş sahnesi ve "Yükle" listesi bunları da görür. Dosya paylaşımı (karar 338) aynı JSON ile.

## Kurallar (çekirdekte, testli)

- Parça konumu ondalıklı; merkez noktası gövde ızgarası koordinatında saklanır.
- **Gövde desteği:** parçanın en az **%60**'ı gövdenin üstünde olmalı; yani kenardan biraz taşabilir (varsayım, `data/editor.json` → `minSupport`).
- **Çakışma:** parçalar üst üste binemez; kenar kenara değmek serbest.
- **Mıknatıs / soket:** parça, yakındaki parçanın kenarına yaslanır (0,45 hücre içinde), kenar ya da merkez hizası tutan konum öncelikli; temas noktası parlar. Yakında parça yoksa kenarlar gövde ızgara çizgisine zayıfça yapışır (0,2 hücre). Hepsi `data/editor.json`'dan ayarlanır.
- Döndürme 90° adımlı; motorlar yalnız geriye bakar (varsayım, önceki adımdan).
- İsabet testi artık parça dikdörtgenine göre: gövdeden taşan parça da vurulabilir.

## Varsayımlar

1. Döndürme serbest açı değil, 90° adımlı ("tamamen serbest" konum için uygulandı).
2. Destek oranı %60; hiç değmeyen ya da çoğu boşlukta kalan parça konamaz.
3. Soket = komşu parça kenarları + gövde ızgarası. Gövdeye özel elle işaretli soket noktası (ör. motor yuvası) yok; gerekirse gövde JSON'una eklenir.
4. Editör içi küçük test sahnesi (karar 457) yerine "Uç" düğmesi.
5. Kullanıcı adıyla kaydedilen şablon kimliği `user_<ad>` olur; aynı ad üstüne yazar.
6. Geri al/yinele, kopyala-yapıştır, simetrik yerleştirme yok (istenirse sonraki iş).

## Sıradaki

Çağrı'nın uçuş, savaş ve editör notları. Sonra plan adım 6: madencilik ve ticaret (lazerle kazma, kargo, 2 istasyon, fiyat, parça satın alma, kayıpta temel gemi).
