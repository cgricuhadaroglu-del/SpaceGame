# Gemi ölçeği: çok küçükten çok büyüğe (not, 13.12 v0.17)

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

## Açık sorular (sonra kullanıcıya)
- XXL gemi oyuncunun kendi gemisi olabilir mi, yoksa yalnız filo/amiral gemisi mi?
- Taşıyıcı ve avcı kanatları MVP'ye mi 1.0'a mı?
