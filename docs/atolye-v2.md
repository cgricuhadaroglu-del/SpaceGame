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

## Kare kare gemi (v0.47, 14.12 19:02Z)
Kullanıcı: "Gemiler kare kare yapılsın istiyorum. Her bir kare kullanıcı kontrolünde olmalı."
- Gövde = kareler. Hazır gövde yalnız başlangıç biçimi ve kare başına değerleri (can, kütle bütçesi, fiyat) verir.
  Sınırlar şablondan ayrıldı (`CustomHull`): 4-520 kare, en çok 56×40, tek parça. Büyüklüğü para ve tersane sınıfı sınırlar
  (boyut sınıfı artıyorsa `Shipyard.MaxClass` yetmeli). Kare fiyatı `CustomHull.CellPrice` = şablon fiyatı / şablon karesi × 1,15.
- Gövde karesi paletin ilk aracı (H): sol sürükle ekler, sağ sürükle söker, Shift+sürükle dikdörtgen, ayna kipleri geçerli.
- Parça gövdenin dışına konursa altına kare açılır (`EditorTools.Validate` → `CarryItem.Grow`, `TryPlace` → `PaintCells`).
  Kopuk kare eklenmez; gövdeyi bölen ya da 4 karenin altına düşüren söküm reddedilir.
- Boş gövde karesinde başlayan sağ sürükleme kare söker (`EraseCell`), parçada başlayan parça söker.
- Kare hizası (eski "Izgara", G): açıkken parçalar tam kareye oturur; kapalıyken eski mıknatıslı serbest yerleşim (karar 20) durur.
- Gövde sola/üste büyüyünce ızgara kayar; kamera aynı kareyi ekranda aynı yerde tutar (`PaintCells` içinde).
- Sim/hasar/kayıt: vuruş testi kare bazında (`ShipDesign.TryHit` → `Hull.IsMountCell`), gövde canı ve kütle bütçesi kare sayısıyla
  ölçeklenir, şekil şablonda (`Blueprint.Shape`) kayıtla ve dışa aktarmayla taşınır. Test: `WorkbenchTests.TileHull_...`.
- Bilinen sınırlar: gövde canı gemi geneli tek havuz (kare kare ayrı can ve savaşta tek karenin kopması YOK; parçalar tek tek kırılır).
  Bir karesi değişen hazır gövde resimli gövde yerine karo çizimiyle görünür. Küçük gövde şablonundan büyük gemi kurmak
  teknoloji kilidini dolanır ama kare başına can ve kütle bütçesi düşüktür (bilerek bırakıldı, denge notu).

## Oynama notu turu (v0.48, 14.12)

Kullanıcı notu: parça çizimleri kötü, tayfa yaşam odasına göre dağılmıyor, atölye arayüzü kötü ve renkler karışıyor, gemi hemen ağırlaşıyor.

- Parça çizimi: Blender parça seti kaldırıldı (bulanık ve soluktu). Parçalar vektör kaynaktan (`art/source/parts`, `variants/*/parts`)
  64 px/hücre çizilir: `dotnet run --project tools/Uzay.ArtTool -- hd`, ardından `python3 tools/artgen/polish.py` (normal haritasından
  sol üst ışık, kenar parlaması, alt gölge). Çıktı `game/assets/sprites_hd/`; `ShipArt.Get` parçalarda önce buraya bakar.
  Dosya adı yine `<id>@2x.png` (çizim dikdörtgeni hücreden hesaplanır, çözünürlükten bağımsız). Eski 32 px parça seti depoda durur
  ama pakete girmez (`export_presets.cfg` exclude_filter). Gövde, istasyon, gezegen çizimlerine dokunulmadı.
- Atölye görünümü: `EditorSkin.cs` (panel, nötr düğme teması, kategori renkleri `Cat`, karo/çip kutuları, BBCode renkleri UiTheme
  jetonlarından). Arka plan `WorkshopTable` koyu tersane zemini. Tayfa yolları katmanı varsayılan kapalı. Küçük gemi daha yakın açılır.
- Tayfa: `Roster.HomeOf(ship, sıra, sayı)` yatakları kapasite payıyla dağıtır (`Roster.Berths`); test `CrewTests.CrewHomes_...`.
- Kütle: parça kütlesi ×0,8 (zırh kategorisi ×0,7, 0,05 t adım), gövde `massLimit` ×1,2. Uçuş formülü aynı.

## Görünüm ve koridor turu (v0.49, 14.12)

Kullanıcı notu: gemi hâlâ güzel değil, gerçek koridor, parçalar canlı ve animasyonlu, tayfa sade ama güzel, kadim kalıntılar basit,
atölye ve uçuş ekranında UI/UX iyi uygulamaları.

- Koridor: `ShipView.DrawCrewPart` koridoru komşularına göre çizer (`Deck(design)`: koridor ve oda hücreleri). Komşu koridora kaynar,
  dış kenarda duvar, oda komşusunda sürgülü kapı. `Doors()` artık yalnız koridorsuz geçişleri verir. Atölyede `_corrTile` düğmesi ve K.
  Kural aynı: `Logistics.CorridorCost` 0,4 (2,5 kat hız), yol bulma koridoru yeğler.
- Parça canlılığı: `ShipView.DrawPartLife` (canlı katman). Parça çizimlerindeki hacim yönsüz (`polish.py`), yönlü ışık normal haritasından.
- Tayfa: `DrawAgents` sade figür. Kalıntı: `WorldDecorLore.DrawRuin` (kontrol `-- --autopilot --lore-demo=ruin`).
- Atölye UX: `SetHint` (tuş kapaklı ipucu şeridi), `UpdateToast` (durum bildirimi), `_flyWhy`, sorun işaretleri ✓ ✕ ▲ ◈.
- Uçuş: `MainHud` bağlam istemi (`_ctxPrompt`, `PromptActions`), gösterge ölçüleri; `gui/timers/tooltip_delay_sec` 0,3.
- Dayanak: Game Accessibility Guidelines (temel), Xbox Accessibility Guidelines 101/102/103, Unity "Video game UX and UI basics".
