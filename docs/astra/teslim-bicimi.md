# Teslim biçimi: Astra'nın her çıktısı aynı yapıda

Çağrı'nın kuralı (16.12): **"Astra bir geliştirme yaparsa aynı dosya yapısı ve formatı ile çıktı alacağım."**

Bu yüzden Astra'nın bütün çıktıları (kod, veri, metin, görsel, belge) **tek bir biçimde** teslim edilir: **teslim paketi**.
Paketin içi deponun kendisiyle birebir aynı klasör yapısını taşır. Çağrı paketi tek komutla denetler ve depoya yerleştirir.

---

## 1. Paket yapısı

```
teslim-<YYYYMMDD>-<kısa-ad>/          ör. teslim-20261216-motor-kehribar/
├── TESLIM.md                          ZORUNLU. K3 teslim raporu (bölüm 3)
├── SILINECEK.txt                      İSTEĞE BAĞLI. Silinecek depo dosyaları, her satıra bir yol
└── dosyalar/                          Deponun kökü gibi. Yalnız YENİ ve DEĞİŞEN dosyalar
    ├── src/Uzay.Sim/...
    ├── tests/Uzay.Sim.Tests/...
    ├── game/scripts/...
    ├── game/data/...
    ├── game/locale/strings.csv
    ├── game/assets/sprites_hd/parts/engine_small@2x.png
    └── docs/...
```

Kural: `dosyalar/` içindeki her dosyanın yolu = depodaki yolu. Örnek:

| Paketteki yol | Depodaki yol |
|---|---|
| `dosyalar/src/Uzay.Sim/World/Story.cs` | `src/Uzay.Sim/World/Story.cs` |
| `dosyalar/game/assets/sprites_hd/parts/engine_small@2x.png` | `game/assets/sprites_hd/parts/engine_small@2x.png` |
| `dosyalar/docs/mimari.md` | `docs/mimari.md` |

`dosyalar/` altında izin verilen yerler: `src/`, `tests/`, `game/`, `docs/`, `tools/`, `art/`, ve kökte yalnız `AGENTS.md`, `CLAUDE.md`,
`README.md`, `Uzay.sln`, `.gitattributes`, `.gitignore`.

## 2. Dosya biçimi kuralları

| Konu | Kural | Neden |
|---|---|---|
| Dosyanın tamamı | Değişen dosya **baştan sona tam** verilir. Parça, "…", fark (diff) ya da "buraya şunu ekle" yok. | Çağrı kopyalayıp üstüne yazar; eksik dosya derlenmez. |
| Kodlama | UTF-8, **BOM yok**. | Depodaki 329 `.cs` dosyasının hiçbirinde BOM yok. |
| Satır sonu | **LF**. Yalnız `.sln` ve `.bat` CRLF. | `.gitattributes`: `* text=auto eol=lf`. |
| Dosya sonu | Son satırdan sonra bir satır sonu. | Git farkları temiz kalır. |
| C# girinti | **4 boşluk**, sekme yok. Süslü parantez yeni satırda (çevre kodun biçimi). | Depo biçimi. |
| JSON girinti | **2 boşluk**, geçerli JSON (sondaki virgül yok, yorum yok). | `game/data` dosyalarının biçimi; oyun ayrıştıramazsa açılmaz. |
| `strings.csv` | Başlık `keys,en,tr`; her satır 3 sütun; anahtar tek; en ve tr ikisi de dolu; virgül/tırnak içeren metin çift tırnakta. Dosyanın tamamı verilir, var olan satırların sırası bozulmaz, yeni satırlar sona eklenir. | Oyun anahtar adını gösterir ya da çöker. |
| Görsel | `docs/astra/gorsel-sozlesmesi.md` (ad, boyut, RGBA, katman). | `astra.py kontrol` denetler. |
| Dosya adı | Var olan dosyaların adlandırması: C# `PascalCase.cs`, veri ve görsel `kucuk_harf_alt_cizgi`. Türkçe karakter yok (ğ, ş, ı…). | Windows/Linux ve Godot yolları. |
| Boyut | Tek dosya en çok 50 MB. | GitHub sınırı 100 MB. |

**Pakete KONMAZ** (denetim hata verir):

- `.import` ve `.uid` dosyaları: Godot üretir, Çağrı'nın makinesinde içe aktarmada oluşur.
- `bin/`, `obj/`, `.godot/`, `build/`, `dist/`, `.git/`, `indirmeler/`, `__pycache__/`.
- `.dll`, `.exe`, `.pck`, `.zip`, `.tar`, `.gz`, `.7z`, `.mp4`, `.log`, `.translation`.
- Depodakiyle birebir aynı dosya (uyarı verir: gereksiz).
- Dondurulmuş araçların çıktısı (`tools/artgen`, `tools/blender`, `tools/Uzay.ShipGen`, `tools/audiogen`; bkz. `docs/astra-kurallari.md` kural 4).

## 3. TESLIM.md (zorunlu başlıklar)

Denetim bu beş başlığı arar; biri yoksa hata verir. Şablon (`docs/astra/promptlar.md` K3 ile aynı):

```
# Teslim: <kısa ad>

## Ne yaptım
- <madde>

## Değişen dosyalar
- `src/Uzay.Sim/World/Story.cs`: <ne değişti>
- `game/locale/strings.csv`: <eklenen anahtarlar>
- SİLİNDİ `game/assets/sprites_hd/parts/engine_small_n@2x.png`: <neden>

## Denetimler
- dotnet build: <hatasız / hata>
- dotnet test Uzay.sln: <X geçti, Y başarısız> (çıktının son satırı)
- python3 tools/astra/astra.py teslim <paket>: <0 hata>
- Oyunda bakıldı mı: <evet, nasıl / "oyunda denenmedi">

## Doğrulanmadı / emin olmadıklarım
- <madde ya da "yok">

## Çağrı neyi denesin
- <oyunda 1-3 adım>
```

Kurallar: `dosyalar/` içindeki **her** dosya "Değişen dosyalar" listesinde geçer (geçmezse uyarı). `{...}` ya da `<...>` yer tutucusu kalmaz.

## 4. Çağrı: paketi alınca ne yapar (sırayla)

Depo kökünde (`spacegame/`):

1. Paketi depo **dışına** aç, ör. `~/teslimler/teslim-20261216-motor-kehribar/`.
2. Denetle (hiçbir şey yazmaz):
   ```
   python3 tools/astra/astra.py teslim ~/teslimler/teslim-20261216-motor-kehribar
   ```
   - Son satır `0 hata` değilse: HATA satırlarını kopyala, Astra'ya **K2 revizyon** istemiyle geri ver. Dur.
3. Uygula (dosyaları yazar, SILINECEK.txt'dekileri ve onların `.import`/`.uid` dosyalarını siler):
   ```
   python3 tools/astra/astra.py teslim ~/teslimler/teslim-20261216-motor-kehribar --uygula
   ```
4. Kod/veri/metin değiştiyse:
   ```
   dotnet build src/Uzay.Sim/Uzay.Sim.csproj
   dotnet build game/Uzay.csproj
   dotnet test Uzay.sln
   ```
5. Görsel ya da `strings.csv` değiştiyse:
   ```
   godot --headless --path game --import
   python3 tools/paket-sikistir.py          # yalnız YENİ görsel dosyası eklendiyse
   godot --headless --path game --import    # paket-sikistir çalıştıysa bir kez daha
   ```
6. Oyunu aç ve TESLIM.md'deki "Çağrı neyi denesin" adımlarını dene: `godot --path game`.
7. Beğendiysen gönder:
   ```
   git add -A
   git commit -m "Astra: <kısa ad>"
   sh tools/github-gonder.sh
   ```
   Beğenmediysen geri al: `git checkout -- . && git clean -fd` (yalnız uygulanan paketin değişikliklerini geri alır; başka
   kaydedilmemiş işin varsa önce onu commit'le). Sonra K2 revizyon.

## 5. Astra: paketi nasıl kurar

**A. Depoyu çalıştırabiliyorsan (önerilen):** depo kopyasında işi yap, denetimleri koş, sonra:

```
python3 tools/astra/astra.py paket ../teslim-20261216-<kısa-ad>
```

Komut `git status` ile değişen, eklenen ve silinen dosyaları bulur; `dosyalar/` klasörünü, `SILINECEK.txt`'yi ve bir `TESLIM.md`
iskeleti kurar. `TESLIM.md` içindeki `{...}` yerlerini doldur, sonra kendi paketini denetle:

```
python3 tools/astra/astra.py teslim ../teslim-20261216-<kısa-ad>
```

`0 hata` görmeden teslim etme. Paketi depo kökünün **dışına** kur (içine kurarsan bir sonraki `paket` komutu onu da toplar).

**B. Komut çalıştıramıyorsan:** bölüm 1'deki yapıyı elle kur. Her dosyanın tam yolunu depodaki karşılığıyla aynı yaz. TESLIM.md'nin
"Denetimler" bölümüne "komut çalıştıramadım, denetim Çağrı'da" yaz. Çağrı bölüm 4'teki denetimi yapar.

## 6. Küçük iş, küçük paket

Bir paket **tek bir işi** taşır (`docs/astra/adimlar.md`: bir iş = birkaç küçük adım). İki ayrı iş iki ayrı pakettir.
Örnek: "Kehribar motorları" bir paket, "Mavi motorları" ayrı paket. Böylece biri beğenilmezse öbürü bekletilmez.
