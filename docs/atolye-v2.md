# Atölye v2: Cosmoteer tarzı gemi tasarımı (14.12)

Kullanıcı notu (oynadıktan sonra): "Gemi tasarımı zayıf. İlk gemiler değişikliğe kapalı. Cosmoteer tarzı bir tasarım istiyorum.
Özgürlük olmalı. 2 item al koy çok basit ve güzel değil." Sanata dokunulmaz.

## Teşhis
- Kariyerde atölye yalnız **depodaki** parçaları koyduruyordu. Parça ancak ticaret panelinden, o istasyonun sattığı kısa listeden
  tek tek alınabiliyordu. Sonuç: oyuncunun elinde 1-2 parça, listede her şey "×0". "2 item al koy" tam olarak bu.
- Hazır/başlangıç gemisini açınca değiştirecek parça olmadığı için gemi fiilen kilitliydi. Gövde çizimi vardı ama bedeli hesaplanmıyordu.
- Araçlar (geri al, ayna, çoklu seçim, kopyala) vardı ama görünmezdi: tek tık "parçayı al", sürükleme yok, alan seçimi yok,
  grup taşıma yok, parça listesi düz yazı, araçlar sağ panelde düğme yığını içinde kayıp.

## Tasarım kararları (varsayım; değiştirilebilir)
1. **Atölye = tersane.** Kariyerde istasyona yanaşıkken, araştırması açık her parça atölyede doğrudan konur; bedeli "Uygula"da kredi
   olarak ödenir (`Workbench`). Önce depodaki ve gemideki parçalar kullanılır, eksik kalan satın alınır. İstasyonun kendi sattığı
   parçalar liste fiyatı, diğerleri **sipariş** sayılır (+%20). Sökülen parça depoya döner (kayıp yok; satmak istersen ticaret paneli).
   Benzersiz parçalar ve kilitli kademeler satın alınamaz (elindeki kadar).
2. **Hazır gemi serbest.** Başlangıç gemisi dahil her tasarım açılır, parçası sökülür, gövdesi yeniden çizilir, şablondan başka gemi
   yüklenir. Gövde büyütmenin bedeli = yeni gövde fiyatı − eski gövde fiyatı (küçültme para iade etmez).
3. Atölye kariyerde yine yalnız istasyonda (gemi yenilenince can dolduğu için uzayda açmak bedava onarım olurdu). Kum havuzu (F9) aynı.
4. Yerleşim kuralları değişmedi (serbest konum + mıknatıs, karar 20/247): yalnız araçlar ve akış değişti.

## Etkileşim (Cosmoteer'dan uyarlananlar)
| Cosmoteer | Uzay atölyesi |
|---|---|
| Parça paleti, kategori sekmeleri | Sol panel: kategori sekmeleri + resimli parça karoları (fiyat, depodaki adet), arama, 1-9 kısayol |
| Sürükleyerek boya | Parça elindeyken sol tuş basılı sürükle: art arda koyar (zırh, koridor) |
| Sağ sürükle sil | Sağ tuş basılı sürükle: altından geçen parçaları söker |
| Alan seçimi | Boşluktan sürükle: dikdörtgen seçim; Shift ekler; tık tek seçer |
| Taşı | Parçayı (ya da seçimi) tutup sürükle bırak; sığmazsa elde kalır, Esc geri koyar |
| Kopyala/yapıştır | Ctrl+C / Ctrl+X / Ctrl+V (yapıştırılan grup elde gezer), Ctrl+D ya da Ctrl+sürükle çoğaltır |
| Döndür / çevir | R (Q/E): elde ya da seçili grup 90° döner; F: aynalar |
| Simetri | M: ayna kipi kapalı → borda (üst/alt) → baş/kıç → dört yön; koyma, silme ve gövde çizimi aynalanır |
| Damlalık | Alt+tık ya da orta tık: imlecin altındaki parçayı aynı yönle ele al |
| Geri al / yinele | Ctrl+Z / Ctrl+Y (sürükleme tek adım sayılır) |
| Canlı istatistik | Sağ üstte çubuklar (kütle, enerji, ısı, ikmal) + sayılar, mevcut gemiye göre fark, **bu değişikliğin bedeli** |
| Katmanlar | Tayfa yolları/kapılar, atış açıları, komşuluk bağları (reaktör/radyatör) |
| Gövde çiz | H: hücre hücre gövde (zaten vardı), ayna kipleriyle |

## Kod
- `src/Uzay.Sim/Ships/Workbench.cs`: fiyat, satın alınabilirlik, teklif (`Quote`), uygulama (`Apply`).
- `src/Uzay.Sim/Ships/DesignTools.cs`: `MirrorX`, `Mirrors` (ayna kipi), `RotateGroup`, `FlipGroup`.
- `game/scripts/EditorScreen.cs` (çekirdek, arayüz), `EditorTools.cs` (girdi: taşıma, seçim, boyama, pano), 
  `EditorUi.cs` (araç çubuğu, canlı istatistik, bedel), `EditorOverlay.cs` (çizim).
- Testler: `tests/Uzay.Sim.Tests/WorkbenchTests.cs`.

## Bilerek dışarıda
- Cosmoteer'ın tek hücrelik iç duvar/çatı katmanı ve kablo/boru ağı: Uzay'da güç gemi genelinde, ısı ve ikmal mesafe/komşulukla
  işliyor (docs/ic-duzen.md). Yeni ağ kuralı eklenmedi; var olan bağlar katmanda gösterilir.
- Çapraz ayna ve 45° döndürme: yerleşim kuralı 90° adımlı.

## Durum (v0.46)
Hepsi uygulandı. 655 test geçiyor (6 yeni: `WorkbenchTests`). Bulutta doğrulama:
- `res://scenes/Editor.tscn -- --editor-demo --editor-career`: tek sistemlik dünya, başlangıç gemisi yanaşık, 1500 kredi; kariyer paleti ve bedel paneli.
- `... --editor-career --editor-selftest`: boyama + ayna, tek adım geri al, alan seçimi, yerinde döndürme, sürükle-bırak, Esc ile geri koyma,
  sökme, kopyala-yapıştır ve kariyerde başka şablon yükleme akışlarını oynatır; her adımda `SELFTEST ...` satırı basar.
- `--editor-group`, `--editor-mirror4`, `--editor-links`: grup taşıma, dört yön ayna, bağlar katmanı görüntüsü.

## Bilinen eksikler / sonraki adımlar
- Başlangıç kredisi 400 ¢; ilk gemide parça almaya az yer bırakır (denge kararı, dokunulmadı). Yeniden yerleştirme ve gövde küçültme bedava.
- Atölye kariyerde yalnız yanaşıkken açılır.
- Windows'ta fareyle elle denenmedi; akışlar bulutta betikle oynatıldı.
- Ticaret panelindeki parça sekmesi duruyor (depoya parça alıp satmak için); artık zorunlu değil.
