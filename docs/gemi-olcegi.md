# Gemi ölçeği: çok küçükten çok büyüğe (13.12, v0.17 not → v0.18 koda girdi)

Kullanıcı notu (13.12 09:01Z): "Gemi boyutları çok büyük de olabilir çok küçük de, ilerisi için not alalım."
Bu belge, oyunun sabit bir gemi boyutu varsaymadan büyümesi için kuralları toplar. Yeni işlerde bu kurallara uyulur.

## Bugün
- Gövdeler parça ızgarasıyla tanımlı (hulls/*.json `layout`, 1 hücre = 1 birim). En küçük keşif gemisi ~5×3, en büyük muhrip 12×5 (54 hücre). Yuva 600 hp, sabit yapı.
- Ekranda 1 birim = 16 piksel; kamera 4 yakınlık kademesi (1.6 / 1.0 / 0.6 / 0.3).
- Çarpışma ve sorgular gemi yarıçapından (ShipDesign.Radius) türetilir; SpatialGrid en büyük yarıçapa göre sorgu payı bırakır (MaxRadius), yani dev gemi sorguları bozmaz.

## Boyut sınıfları (7. turda koda girdi: HullDef.SizeClass)
| Sınıf | Hücre | Örnek | Tersane (istasyon seviyesi) |
|---|---|---|---|
| S (küçük) | < 30 | keşif, avcı, drone | 1 |
| M (orta) | 30-59 | korvet, muhrip | 1 |
| L (büyük) | 60-99 | yük gemisi, fırkateyn | 1 |
| XL (dev) | 100-199 | kruvazör, taşıyıcı | 3 |
| XXL (amiral) | 200+ | zırhlı, istasyon gemisi | 4 |
Varsayım: bugünkü tüm gövdeler S-L, her tersanede satılır. XL/XXL yalnız büyümüş istasyonlarda (karar 340: bütçe + tersane sınıfı + tayfa ihtiyacı).

## Kurallar (yeni kodda uyulacak)
1. **Boyuttan türet, sabit yazma:** mesafe, diziliş aralığı, kenetlenme, kapı geçişi, efekt boyu, can çubuğu genişliği gemi yarıçapından hesaplanır.
2. **Kamera:** oyuncu gemisi çok büyükse yakınlık kademeleri yarıçapla ölçeklenir (CameraRig: 8 birim üstünde uzaklaşır, 2 birim altında yaklaşır).
3. **Diziliş:** filo aralığı en büyük filo gemisinin yarıçapına göre açılır.
4. **Kapı ve istasyon:** dev gemi (XL+) kapıdan geçebilmeli; kapı yarıçapı gemi yarıçapının altına düşerse kapı kuralı "gövde merkezi halkada" olarak kalır (bugünkü kural zaten merkez noktasına bakar).
5. **Sanat:** vektör kaynak + 2 dışa aktarım boyu (karar 415). Dev gövdeler için 3. bir boy (yarı çözünürlük uzak görünüm) gerekebilir; parça sprite'ları aynı hücre ölçeğinde kalır, gövde ızgarası büyür.
6. **Performans:** 500 birim hedefi küçük/orta gemiler için. Dev gemide parça sayısı 100+ olabilir; hasar ve çizim parça başına çalıştığı için XL+ gemilerde parça sınırı (ör. 120) ve uzak kademede tek sprite (LOD) gerekir.
7. **Çok küçük gemiler (drone, avcı, füze botu):** taşıyıcıdan çıkan küçük gemiler için ayrı "kanat" birimi düşünülmeli; bunlar filo sınırına sayılmamalı (taşıyıcının hangarına bağlı), çizimde MultiMesh adayı.
8. **Savaş dengesi:** büyük gemiye küçük silah az işler, küçük gemiye büyük silah zor isabet eder: ileride silah boyutu (karar 307: küçük/orta/büyük) ile hedef boyutu arasında isabet/hasar çarpanı eklenecek.

## v0.18 (13.12, kullanıcı: "Warhammer evreni gemileri gibi büyük olabilecek ama çok da küçük; insanlar filo kurabilsin")
- **Yeni gövdeler:** avcı (S, 5×3, 11 hücre), ağır kruvazör (XL, 20×8, 142), filo taşıyıcısı (XL, 22×9, 186), zırhlı (XXL, 30×12, 310). En küçük ile en büyük arasında ~28 kat hücre, ~50 kat can farkı.
- **Hazır tasarımlar:** Önleyici avcı (6 parça), Ağır kruvazör (30 parça: 2 ağır taret, 4 taret, 4 nokta savunma, torpido), Filo taşıyıcısı (32 parça: 6 hangar, 2 onarım ışını), Zırhlı (63 parça: taret dizileri, 4 ağır taret, torpidolar, boşluk mızrağı, hangarlar).
- **Büyük parçalar:** büyük motor (3×3, itki 800) ve büyük reaktör (3×3, 40 enerji). Büyük gemiler yavaştır (itki/kütle avcıda ~10, zırhlıda ~6) ve geç döner.
- **Komuta puanı (filo sınırı):** S 1, M 2, L 3, XL 5, XXL 8. Başlangıç 12 puan; kaptan seviyesi ve araştırma basamağı başına +4, filo komutanı 4 + 2 × seviye. Mutlak üst sınır 64 gemi. Dronlar sayılmaz.
- **Alt filolar:** 5 kontrol grubu (Ctrl+1-5) ve filo panelinde "Rollere göre grupla": 1 hat (L+ savaş), 2 eskort/avcı, 3 destek (hangar/onarım), 4 ekonomi, 5 serbest.
- **Diziliş:** aralık en büyük filo gemisinin yarıçapıyla açılır (en az 7 birim).
- **Tersane:** XL seviye 3, XXL seviye 4 istasyonda; atölyede büyük gövdeye geçiş de aynı sınıra bağlı. Terk edilmiş gemi sinyalinden yalnız S-M gemi çıkar.
- **Hasar:** parça başına (büyük gemide 60+ parça ayrı ayrı kırılır); silah boyutu × hedef boyutu çarpanı (8. tur) devrede.
- **Performans (bulut, yazılım çizici):** 45 gemilik karma filo savaşı (zırhlı, 2 kruvazör, taşıyıcı, 14 avcı + akın) 29-31 fps, simülasyon 0,5 ms/kare; 100 gemi + dev gemiler simülasyon ~1,2 ms. Gerçek ekran kartında ölçülmeli. Sıradaki adım: uzak yakınlıkta dev gemiyi tek sprite çizmek (LOD).

## Açık sorular (sonra kullanıcıya)
- XXL gemi oyuncunun kendi gemisi olabilir mi, yoksa yalnız filo/amiral gemisi mi?
- Taşıyıcı ve avcı kanatları: v0.18'de hangar dronlarıyla var; ayrı "kanat" komutu (dronlara hedef gösterme) sonra.
- Daha da büyük (istasyon boyu, 500+ hücre) gemiler: kural aynı, sanatta 3. dışa aktarım boyu gerekir.
