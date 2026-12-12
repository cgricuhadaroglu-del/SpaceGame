# Adım 2: Simülasyon çekirdeği ve uçuş

Durum: kod tamam, otomatik testler geçiyor (39/39). Oyun bulutta Godot 4.7.2 ile görüntülü çalıştırıldı ve otomatik pilotla kısa bir video alındı (`indirmeler/ucus-denemesi.gif`). **Elle uçuş hissi henüz kimse tarafından denenmedi**: bu adımın asıl sorusu ("uçuş eğlenceli mi?") Çağrı'nın denemesini bekliyor.

## Ne yapıldı

- **Veri kayıtları** (`game/data/`): 12 parça (`parts/`), 2 gövde (`hulls/`), 2 hazır gemi şablonu (`ships/`), uçuş ayarı (`flight.json`). Her parça tek JSON dosyası; dosya adı = kimlik (karar 303).
- **Gemi kurma** (`Uzay.Sim/Ships`): gövde dışı, üst üste binme, enerji açığı, kütle sınırı, motor/köprü eksikliği kontrolü (editördeki yeşil/kırmızı göstergenin altyapısı, karar 456). Kütle, kütle merkezi, eylemsizlik, itki, tork, enerji, kargo, dayanıklılık hesaplanır.
- **Uçuş** (`Uzay.Sim/Flight`): hibrit kontrol + hafif atalet (karar 16). Sabit 60 adım/sn, duraklatma, 0,5x–4x hız. Görüntü ara değerlenir, kare hızından bağımsız.
- **Godot sahnesi**: yer tutucu kutu gemiler, motor alevi, oyuncu halkası, 4 kademeli yakınlaştırma (Yakın/Orta/Uzak/Taktik) ve fareye doğru ileri bakan kamera, 3 katmanlı yıldız paralaksı + uzak gezegen, yer tutucu asteroitler, sağ üstte canlı istatistik paneli. TR/EN metinler.

## Nasıl denenir

`game/project.godot` → Build → F5.

| Tuş | İş |
|---|---|
| W / S | ileri itki / geri (manevra) itkisi |
| A / D | sola / sağa kayma |
| Fare | burun fareye döner |
| Tekerlek | yakınlaştırma kademesi |
| Tab | diğer gemiye geç (bırakılan gemi süzülür, ikisini yan yana karşılaştır) |
| Boşluk | duraklat |
| 1–4 | hız 0,5x / 1x / 2x / 4x |
| R | `data/` klasörünü yeniden oku (oyunu kapatmadan ayar dene) |
| F3 | hata ayıklama çizgileri: yeşil hız, sarı hedef yön |
| L | dil TR ↔ EN |

### His kontrol listesi (5–10 dk)

1. Hafif Kaşif ile tam gaz git, bırak: duruşu "kayıyor ama kontrol bende" mi, yoksa fazla mı süzülüyor / fazla mı ani duruyor?
2. Fareyi geminin arkasına götür: dönüş hızlı mı, yavaş mı? Hedefi aşıp sallanıyor mu?
3. Tab ile Ağır Yük Gemisi'ne geç: aynı hareketler belirgin şekilde daha ağır mı? Fark yeterli mi, fazla mı?
4. A/D ile yana kayma işe yarıyor mu, yoksa gereksiz mi?
5. Yakınlaştırma kademeleri ve kameranın fareye kayması rahatsız ediyor mu?

## Ayar nasıl yapılır (kod gerekmez)

Dosyayı değiştir, oyunda **R**'ye bas.

- `data/flight.json`
  - `linearDamping`: süzülme. Küçült (ör. 0,3) = daha uzun süzülür, daha "uzay"; büyüt (ör. 1,0) = daha çabuk durur, daha "arcade". Azami hız ≈ ivme / bu değer.
  - `maxTurnRate`: en yüksek dönüş hızı (radyan/sn).
  - `maxSpeed`: güvenlik tavanı.
- `data/hulls/*.json`: `torque` (dönüş çevikliği), `maneuverThrust` (geri/yana itki), `massLimit`.
- `data/parts/*.json`: `thrust`, `mass`, `powerOutput`, `powerDraw` vb.

Şu anki değerler: Hafif Kaşif ivme 15,4 / azami hız 25,6 / 180° dönüş 1,4 sn; Ağır Yük Gemisi 8,2 / 13,7 / 3,1 sn. Hepsi ilk tahmin.

## Varsayımlar (karar gerekirse sonra sorulacak)

1. **Izgara yerleşim (artık geçersiz, adım 4'te serbest yerleşime geçildi):** Bu adımda parçalar gövde ızgarasına tam hücre olarak oturuyor. **Çağrı 12.12 13:09'da karar verdi: tamamen serbest yerleşim + soket** (karar 20, 247). Adım 4'te (editör) parça konumu ondalıklı olur, gövde desteği ve çakışma hücre yerine parça dikdörtgenleriyle hesaplanır, isabet testi (şu an hücre doluluk haritası) parça dikdörtgenine geçer. Kütle/enerji/tork hesapları zaten yerleşimden bağımsız.
2. **Hibrit kontrol yorumu:** W/S itki, A/D yana kayma, burun fareye döner, itki kesilince hız yavaşça söner. Karar 16 "hafif atalet" diyor; ayrıntı yazılı değildi.
3. Motorlar yalnız geriye bakarak takılır; itki kütle merkezinden geçer (motor yeri dönüşü etkilemez).
4. Enerji açığı tasarımı geçersiz yapar (sonra: performans düşüşü, karar 349).
5. Tuşlar sabit; tam yeniden atama (karar 383) ayarlar menüsüyle gelecek.
6. 1 hücre = 1 dünya birimi = 16 piksel (@1x sprite ölçüsü). Sanat hattı (adım 3) buna göre.
7. Dilimde hız 0,5x–4x (plan); GDD karar 97 0,5x–10x diyor, tam oyunda genişler.
8. Duraklatmada girdi okunur ama gemi hareket etmez (karar 96 "durunca kaptan kontrolü kapalı" ile uyumlu sayıldı).

## Sıradaki

- Çağrı'nın his notlarına göre değer ayarı.
- Adım 3 (sanat hattı): stil rehberi v1, SVG → PNG export scripti, normal map/emisyon, parça kaydına otomatik bağlama. İlk gövdenin çizimi Çağrı'da.
