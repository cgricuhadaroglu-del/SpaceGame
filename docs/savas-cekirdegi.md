# Savaş çekirdeği (adım 5'in ilk parçası)

Durum: kurallar ve basit görüntü hazır, otomatik testler geçiyor. Bulutta otomatik pilotla oynatıldı (`indirmeler/savas-denemesi.gif`). **Elle oynanmadı**; his kontrolü Çağrı'da.

## Ne var

- **Hasar sırası** (karar 348): kalkan → isabet edilen parça (zırh plakası ya da diğer parça) → gövde. Yönlü kalkan yok.
- **Silah türü çarpanları** (`data/combat.json`): kinetik kalkana karşı zayıf (0,5), enerji kalkana karşı güçlü (1,5), zırha karşı zayıf (0,6).
- **Parça hasarı** (karar 18, 429): mermi gemide tam olarak hangi hücreye çarptıysa o parça hasar alır. Parça yarı canın altına inince hasarlı çizimi görünür, yok olunca kararır ve **sistemi kapanır**: motor giderse ivme düşer, reaktör giderse silahlar ve kalkan yenilenmesi durur, kalkan üreteci giderse kalkan biter. Taşan hasar gövdeye geçer. Gövde biterse gemi patlar.
- **Nişan** (karar 347): otomatik en yakın düşman; sağ tıkla elle hedef seç, boşa tıkla otomatiğe dön. Sabit silahlar hedefe 12° kadar kayar ve hedefin hareketini önceden kestirir. Taret kendi döner.
- **Korsan** (P tuşu): yaklaşır, tercih ettiği mesafede çember çizer, burnu hizalanınca ateş eder, gövdesi %20'nin altına düşünce kaçar.
- Duraklatma savaşta da çalışır (Boşluk).

## Değerler (ilk tahmin, `data/parts/*.json`)

| Silah | Hasar | Atış/sn | Hız | Menzil | Tür |
|---|---|---|---|---|---|
| Top (`cannon`) | 12 | 2,5 | 45 | 40 | kinetik |
| Lazer (`laser`) | 6 | 5 | 90 | 32 | enerji |
| Taret (`turret`) | 8 | 2 | 40 | 36 | kinetik |

Kalkan üreteci: 60 kapasite, saniyede 8 yenilenme, son isabetten 3 sn sonra başlar.

## Varsayımlar

1. Taraflar şimdilik sayı (0 oyuncu, 1 korsan); cumhuriyet ilişkileri sonra.
2. Mermiler fizik motoru kullanmaz; hücre bazlı isabet testi. Serbest yerleşim (karar: tamamen serbest + soket) gelince parça dikdörtgeni testine geçer.
3. Oyuncu gemisi patlarsa kontrol yanındaki dost gemiye geçer; istasyonda temel gemiyle yeniden doğma (karar 465) adım 6'da.
4. Patlama enkazı (karar 386), savaş sonu özeti (karar 390), mermi şekilleri ve gerçek efekt sanatı henüz yok.
5. Korsan paleti şimdilik kırmızımsı ton; gerçek palet sistemi (karar 418) sonra.

## Sıradaki (adım 5'in kalanı)

Enkaz ve saçılan parçalar, savaş sonu özeti, korsanların gerçek paleti, mermi/vuruş efekt sanatı, savaş sesi yer tutucuları, 3 gemiyle performans ölçümü.
