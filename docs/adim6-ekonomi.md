# Adım 6: madencilik + ticaret (basit hali)

Dilimin döngüsü artık tam: **istasyondan çık → taş kaz → malı alan istasyona götür → sat → parça al → atölyede gemiyi değiştir**, yolda korsanlar çıkar.

## Nasıl oynanır

| Tuş | Ne yapar |
|---|---|
| F (basılı tut) | Menzildeki en yakın taşı kazar (geminde madencilik lazeri olmalı) |
| İstasyon halkasında yavaşla | Halka yeşile döner: kenetlendin |
| T | Kenetliyken istasyon paneli (mal ve parça al/sat). Panel açıkken oyun durur |
| B | Kenetliyken atölye. Kum havuzunda her yerde |
| F9 | Kum havuzu aç/kapat: atölyede parçalar sınırsız ve ücretsiz |
| P | Elle korsan çağır (deneme için) |

## Dünya (game/data/economy.json)

- **Sınır Karakolu** (başlangıç): yiyecek üretir (ucuz), demir ve alaşım ister. Motor, köprü, reaktör, madencilik lazeri, kargo bölmesi, zırh satar.
- **Demirci Dökümhanesi** (sol üst, ~200 birim): demir, kristal, yiyecek ister; alaşım üretir. Silah, kalkan, orta motor, zırh satar.
- İki asteroit alanı: doğuda demir ağırlıklı büyük alan, batıda kristal ağırlıklı küçük alan. Taşlar kazıldıkça küçülür, biten taş kaybolur (dilimde yeniden dolmaz).
- Fiyat stoka bağlı: fiyat = taban × (hedef / stok)^0,6, en az %35, en çok %280. Alış ile satış arasında %6 makas. Her birim satışta fiyat biraz düşer.
- İstasyonlar dakikada üretir/tüketir, stoklar zamanla hedefe doğru kayar.

## Gemi kaybı

Gemi yok olursa 3 sn sonra en yakın istasyonda temel gemi (Hafif Keşif) verilir. **Kargo gider; kredi ve depodaki parçalar kalır.** (Karar 328'in sert hali sonra; dilimde yumuşak tutuldu.)

## Korsanlar

- Oyuncu bir istasyonun 4 yarıçapı dışındayken her 75 sn'de bir korsan çıkabilir, aynı anda en çok 2.
- Korsan artık ayrı bir şablon: **Korsan akıncı** (tek motor, tek top, iki zırh). Başlangıç gemisinden yavaş ve biraz zayıf; kaçılabilir.
- Korsan başına 120 kredi ödül.

## Atölye (kariyer)

- Kullanılabilir parçalar = depodakiler + şu anki gemindekiler. Listedeki ×N sayısı kalan adedi gösterir; 0 olanlar soluk.
- Eksik parçalı bir şablonu yüklersen kırmızı "Eksik parça" yazar ve onaylanmaz.
- **Onayla ve uç**: gemi değişir, artan parçalar depoya döner. **Değiştirmeden dön**: hiçbir şey değişmez.
- Gövde değiştirmek: yeni gövde fiyatı − eski gövdenin yarı değeri (Keşif → Yük gemisi ≈ 1.400 kredi).

## Ne denemelisin

1. Başta 400 kredin var. F ile kristal kaz, Dökümhaneye götür: bir dolu ambar kabaca 300-350 kredi.
2. Karakoldan ucuz yiyecek al, Dökümhanede sat: kâr var mı, sıkıcı mı?
3. Bir kargo bölmesi al (200 kredi, Karakolda), atölyede tak: ambar 10'dan 30'a çıkmalı. Keşif gövdesinde yer dar; gerekirse bir parçayı söküp yerine koy.
4. Korsanla karşılaş: kaçabiliyor musun, yenebiliyor musun?
5. Gemini kaybet: istasyonda yeniden başlamak adil hissettiriyor mu?

## Varsayımlar (değiştirilebilir, söylemen yeter)

1. Kazma tuşu **F basılı tut**; hedef taş kendiliğinden seçilir (karar 365'in derin hali: tehlike kararları sonra).
2. Kenetlenme: istasyon halkası içinde hız ≤ 6. Ayrı bir "kenetlen" tuşu yok.
3. İstasyon paneli açıkken oyun **durur**.
4. Kazılan maden ondalıklı gelir; "Hepsini sat" tam birimleri satar, küsurat ambarda kalır.
5. Gövde değişim bedeli = yeni fiyat − eski fiyatın %50'si. Gövde pazarı yok, her istasyonda yapılabilir.
6. Gemi kaybında kredi ve depo korunur, kargo gider; yedek gemi ücretsiz (karar "her dost istasyonda bedava temel gemi").
7. Biten taşlar dilimde geri gelmez.
8. Kayıt/yükleme yok: oyunu kapatınca dünya sıfırlanır (adım 7'de gelecek).
9. Sayılar (başlangıç kredisi 400, kazı hızı 1,5/sn, fiyatlar) ilk tahmin; hepsi `economy.json` ve parça dosyalarında.

## Kaldırılanlar

- Tab ile hazır gemiler arasında geçiş ve yanında boşta duran karşılaştırma gemisi (artık tek oyuncu gemisi var; tasarım denemek için F9 kum havuzu).
- R ile veriyi yeniden okuma (dünya artık kalıcı; veri değişince oyunu yeniden başlat).

## Bulutta görülen

Otomatik pilotla: taşa gitti, ~9,5 kristal kazdı, Dökümhaneye uçtu, kenetlendi, sattı (400 → ~900 kredi, sonra kristal stoğu düşürüldü), korsan çağırdı ve yendi. Atölyeye geçiş kariyer modunda açıldı (parça sayıları, kredi). Elle oynanış hissi görülmedi. Kayıt: `indirmeler/kaz-sat-denemesi.gif`.

Otomatik kontrol: `-- --autopilot` (kaz-sat-dövüş), `-- --autopilot --workshop-check` (satıştan sonra atölyeyi açar), `--autolog` konsola durum yazar.
