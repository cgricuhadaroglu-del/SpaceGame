#!/usr/bin/env python3
"""Astra görsel teslim aracı (16.12). Yalnız Python standart kitaplığı; çizim ÜRETMEZ, yalnız listeler ve denetler.

Kullanım (depo kökünden):
  python3 tools/astra/astra.py liste
      docs/astra/varlik-listesi.md dosyasını game/data ve game/assets'ten yeniden yazar.
  python3 tools/astra/astra.py kontrol <teslim-klasörü>
      Teslim klasöründeki her PNG/JPG'yi denetler. Klasör, game/assets ile AYNI alt yolları taşır:
        <teslim>/sprites_hd/parts/engine_small@2x.png  ->  game/assets/sprites_hd/parts/engine_small@2x.png
      Hata yoksa çıkış kodu 0, varsa 1.
  python3 tools/astra/astra.py kontrol <teslim-klasörü> --kopyala
      Denetim temizse dosyaları game/assets altına kopyalar (var olanın üstüne yazar). Hata varsa hiçbir şey kopyalanmaz.

  python3 tools/astra/astra.py paket <çıkış-klasörü>
      (Astra kullanır) Çalışma kopyasındaki git değişikliklerinden teslim paketi kurar: dosyalar/ + SILINECEK.txt + TESLIM.md iskeleti.
  python3 tools/astra/astra.py teslim <paket-klasörü>
      (Çağrı kullanır) Astra'nın teslim paketini denetler (yapı, yol, biçim, JSON, CSV, katman kuralı, görseller). Hiçbir şey yazmaz.
  python3 tools/astra/astra.py teslim <paket-klasörü> --uygula
      Denetim temizse dosyaları depoya kopyalar ve SILINECEK.txt'tekileri siler.

Kurallar: docs/astra/gorsel-sozlesmesi.md (görsel), docs/astra/teslim-bicimi.md (paket)
"""
import json, os, re, shutil, struct, sys
from pathlib import Path

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
GAME = os.path.join(ROOT, "game")
ASSETS = os.path.join(GAME, "assets")
DATA = os.path.join(GAME, "data")
STYLES = ["mavi", "korsan", "orun", "kul", "orgu"]  # "kehribar" = varsayılan klasör (variants altında değil)
NAME_RE = re.compile(r"^[a-z0-9_]+(_n|_emit|_dmg)?(@[12]x)?\.(png|jpg)$")


def img_size(path):
    """PNG ya da JPG genişlik/yükseklik ve PNG renk türü (6 = RGBA). JPG için renk türü None."""
    with open(path, "rb") as f:
        head = f.read(32)
        if head[:8] == b"\x89PNG\r\n\x1a\n":
            w, h = struct.unpack(">II", head[16:24])
            return w, h, head[25]
        if head[:2] == b"\xff\xd8":
            f.seek(2)
            while True:
                b = f.read(1)
                while b and b != b"\xff":
                    b = f.read(1)
                while b == b"\xff":
                    b = f.read(1)
                if not b:
                    break
                marker = b[0]
                if marker in (0xC0, 0xC1, 0xC2):
                    f.read(3)
                    h, w = struct.unpack(">HH", f.read(4))
                    return w, h, None
                seg = struct.unpack(">H", f.read(2))[0]
                f.seek(seg - 2, 1)
    return None


def load_parts():
    parts = {}
    for f in sorted(os.listdir(os.path.join(DATA, "parts"))):
        if f.endswith(".json"):
            with open(os.path.join(DATA, "parts", f), encoding="utf-8") as fh:
                d = json.load(fh)
            parts[d["id"]] = d
    return parts


def load_hulls():
    hulls = {}
    for f in sorted(os.listdir(os.path.join(DATA, "hulls"))):
        if f.endswith(".json"):
            with open(os.path.join(DATA, "hulls", f), encoding="utf-8") as fh:
                d = json.load(fh)
            hulls[d["id"]] = d
    return hulls


def code_drawn(d):
    """Kodla çizilen parça: biçimli zırh (shape), koridor ve kamara (tags)."""
    tags = set(d.get("tags", []))
    return bool(d.get("shape")) or bool(tags & {"corridor", "quarters"})


def part_art_sizes(parts):
    """Çizim kimliği (sprite ?? id) -> beklenen @2x boyutu. 64 px/hücre + her yanda 16 px pay."""
    out = {}
    for pid, d in parts.items():
        if code_drawn(d):
            continue
        art = d.get("sprite") or pid
        owner = parts.get(art, d)  # paylaşılan çizimde boyutu çizimin kendi kaydı belirler
        out.setdefault(art, (owner["width"] * 64 + 32, owner["height"] * 64 + 32))
    return out


def hull_cell_px(d):
    lay = d.get("layout") or []
    w, h = (len(lay[0]), len(lay)) if lay else (0, 0)
    return (64 if w * h <= 170 else 32), w, h


def hull_sizes(hulls):
    out = {}
    for hid, d in hulls.items():
        n, w, h = hull_cell_px(d)
        if w and h:
            out[hid] = (w * n + n // 2, h * n + n // 2)
    return out


def rel(p):
    return os.path.relpath(p, ROOT).replace(os.sep, "/")


# ---------------------------------------------------------------- liste
def cmd_liste():
    parts, hulls = load_parts(), load_hulls()
    psz, hsz = part_art_sizes(parts), hull_sizes(hulls)
    L = ["# Astra varlık listesi (OTOMATİK, elle düzenleme)", "",
         "Bu dosyayı `python3 tools/astra/astra.py liste` yazar; veri ya da çizim değişince yeniden çalıştır.",
         "Boyutlar piksel (genişlik × yükseklik). \"Var\" sütunu: dosya bugün depoda mı. Katmanlar: `n` normal, `emit` ışık, `dmg` hasar.",
         "Kurallar ve nasıl çizileceği: `docs/astra/gorsel-sozlesmesi.md`.", ""]

    def layers(base_noext, suffix_fmt):
        have = []
        for s in ("_n", "_emit", "_dmg"):
            if os.path.exists(os.path.join(ROOT, suffix_fmt.format(base=base_noext, s=s))):
                have.append(s[1:])
        return ", ".join(have) or "-"

    L += ["## 1. Parçalar (ana çizim + her ırk)", "",
          "Yer: `game/assets/sprites_hd/parts/<çizim>@2x.png` (Kehribar = varsayılan) ve `game/assets/sprites_hd/variants/<ırk>/parts/<çizim>@2x.png`.",
          "Boyut kuralı: (genişlik × 64 + 32) × (yükseklik × 64 + 32). Irk sütunları: o ırkın dosyası var mı (✓/-).", "",
          "| Çizim kimliği | Kullanan parçalar | Boyut | Var | Katmanlar | " + " | ".join(STYLES) + " |",
          "|---|---|---|---|---|" + "---|" * len(STYLES)]
    users = {}
    for pid, d in parts.items():
        if not code_drawn(d):
            users.setdefault(d.get("sprite") or pid, []).append(pid)
    for art in sorted(psz):
        p = f"game/assets/sprites_hd/parts/{art}@2x.png"
        ex = os.path.exists(os.path.join(ROOT, p))
        st = ["✓" if os.path.exists(os.path.join(ASSETS, "sprites_hd", "variants", s, "parts", f"{art}@2x.png")) else "-" for s in STYLES]
        u = ", ".join(users.get(art, []))
        L.append(f"| `{art}` | {u} | {psz[art][0]}×{psz[art][1]} | {'✓' if ex else 'YOK'} | "
                 f"{layers(art, 'game/assets/sprites_hd/parts/{base}{s}@2x.png')} | " + " | ".join(st) + " |")
    L += ["", "Kodla çizilen parçalar (çizim dosyası istenmez; görünümleri bugün kodda, bkz. sözleşme bölüm 4): " +
          ", ".join(f"`{pid}`" for pid, d in sorted(parts.items()) if code_drawn(d)), ""]

    L += ["## 2. Gövdeler (hazır gövde şablonları)", "",
          "Yer: `game/assets/sprites_bl/hulls/<kimlik>@2x.png` ve `game/assets/sprites_bl/variants/<ırk>/hulls/<kimlik>@2x.png`.",
          "Boyut kuralı: kutu (genişlik × yükseklik kare) 170 ya da azsa 64 px/kare + 32, fazlaysa 32 px/kare + 16.", "",
          "| Kimlik | Kare (en×boy) | px/kare | Boyut | Var | Katmanlar | " + " | ".join(STYLES) + " |",
          "|---|---|---|---|---|---|" + "---|" * len(STYLES)]
    for hid in sorted(hsz):
        n, w, h = hull_cell_px(hulls[hid])
        p = f"game/assets/sprites_bl/hulls/{hid}@2x.png"
        st = ["✓" if os.path.exists(os.path.join(ASSETS, "sprites_bl", "variants", s, "hulls", f"{hid}@2x.png")) else "-" for s in STYLES]
        L.append(f"| `{hid}` | {w}×{h} | {n} | {hsz[hid][0]}×{hsz[hid][1]} | {'✓' if os.path.exists(os.path.join(ROOT, p)) else 'YOK'} | "
                 f"{layers(hid, 'game/assets/sprites_bl/hulls/{base}{s}@2x.png')} | " + " | ".join(st) + " |")
    L.append("")

    def folder_table(title, folder, note):
        d = os.path.join(ASSETS, folder)
        L.extend([f"## {title}", "", f"Yer: `game/assets/{folder}/`. {note}", "", "| Dosya | Boyut |", "|---|---|"])
        if os.path.isdir(d):
            for f in sorted(os.listdir(d)):
                if f.endswith((".png", ".jpg")):
                    s = img_size(os.path.join(d, f))
                    L.append(f"| `{f}` | {s[0]}×{s[1]} |" if s else f"| `{f}` | ? |")
        L.append("")

    folder_table("3. İstasyonlar", "sprites_bl/stations", "`station_<tür>@2x.png` = taban; `_l1`, `_l2`, `_l3` = seviye görünümü.")
    folder_table("4. Gezegenler", "sprites_bl/planets", "Eşdikdörtgen (equirect) yüzey dokusu; tür başına 3 görünüş (`_0`, `_1`, `_2`).")
    folder_table("5. Aylar", "sprites_bl/moons", "Tür başına 3 görünüş.")
    folder_table("6. Asteroitler", "sprites_bl/asteroids", "8 kaya biçimi; nötr gri, oyun maden rengine boyar.")
    folder_table("7. Enkazlar", "sprites_bl/wrecks", "")
    folder_table("8. Kapı", "sprites_bl/gates", "")
    folder_table("9. Kaplama dokuları", "sprites_bl/tiles", "Kenarları sarar (döşenebilir).")
    folder_table("10. İkonlar", "sprites/icons", "Oyun yalnız `@1x` dosyasını okur.")
    folder_table("11. Logo ve arayüz", "sprites/ui", "")

    # portreler: bugün kodla çiziliyor (PortraitArt), dosya yolu YENİ (sözleşme bölüm 4.1)
    pairs = {}
    def walk(o):
        if isinstance(o, dict):
            if "who" in o and o["who"] != "narrator":
                pairs[(o["who"], o.get("expr", ""))] = pairs.get((o["who"], o.get("expr", "")), 0) + 1
            for v in o.values():
                walk(v)
        elif isinstance(o, list):
            for v in o:
                walk(v)
    for f in ("main.json", "side.json"):
        with open(os.path.join(DATA, "story", f), encoding="utf-8") as fh:
            walk(json.load(fh))
    L += ["## 12. Portreler (YENİ yol; oyun bugün kodla çiziyor)", "",
          "Hikâye konuşanı × ifade, `game/data/story/main.json` ve `side.json` içindeki `who`/`expr` alanlarından. "
          "Dosya: `game/assets/sprites_bl/portraits/portrait_<who>_<expr>@2x.png`, 512×640. Yükleyici kodu henüz yok (sözleşme bölüm 4.1).", "",
          "| Dosya adı | Satır sayısı | Var |", "|---|---|---|"]
    for (w, e), n in sorted(pairs.items()):
        fn = f"portrait_{w}_{e}@2x.png"
        ex = os.path.exists(os.path.join(ASSETS, "sprites_bl", "portraits", fn))
        L.append(f"| `{fn}` | {n} | {'✓' if ex else 'YOK'} |")
    L += ["", "Subay portreleri: `portrait_officer_<0-11>@2x.png` (insan) ve `portrait_officer_orun_<0-11>@2x.png` (Orun); "
          "sayı `Officer.Portrait` (`Officers.PortraitCount` = 12).", ""]

    out = os.path.join(ROOT, "docs", "astra", "varlik-listesi.md")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    with open(out, "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(L) + "\n")
    print(f"Yazıldı: {rel(out)} ({len(psz)} parça çizimi, {len(hsz)} gövde)")
    return 0


# ---------------------------------------------------------------- kontrol
def expected_new_size(relpath, psz, hsz):
    """Yeni (depoda olmayan) dosya için kurala göre beklenen boyut; bilinmiyorsa None."""
    name = os.path.basename(relpath)
    stem = re.sub(r"(_n|_emit|_dmg)?(@[12]x)?\.(png|jpg)$", "", name)
    parts_dir = relpath.startswith("sprites_hd/parts/") or re.match(r"sprites_hd/variants/[a-z]+/parts/", relpath)
    hulls_dir = relpath.startswith("sprites_bl/hulls/") or re.match(r"sprites_bl/variants/[a-z]+/hulls/", relpath)
    if parts_dir and stem in psz:
        return psz[stem]
    if hulls_dir and stem in hsz:
        return hsz[stem]
    return None


def cmd_kontrol(src, copy):
    src = os.path.abspath(src)
    if not os.path.isdir(src):
        print(f"HATA: klasör yok: {src}")
        return 1
    psz, hsz = part_art_sizes(load_parts()), hull_sizes(load_hulls())
    errors, oks, files = [], 0, []
    for d, _, fs in os.walk(src):
        for f in sorted(fs):
            p = os.path.join(d, f)
            r = os.path.relpath(p, src).replace(os.sep, "/")
            if not f.endswith((".png", ".jpg")):
                continue  # ses, yazı tipi, .import vb. bu aracın işi değil
            if not NAME_RE.match(f):
                errors.append(f"{r}: ad kurala uymuyor (küçük harf, rakam, _ ; sonek _n/_emit/_dmg; @2x; .png ya da .jpg)")
                continue
            s = img_size(p)
            if s is None:
                errors.append(f"{r}: PNG/JPG olarak okunamadı (uzantı ile içerik farklı olabilir)")
                continue
            w, h, ct = s
            planet = r.startswith("sprites_bl/planets/") or r.startswith("sprites/planets/")
            opaque_ok = (planet and f.endswith("_n.png")) or "/tiles/" in "/" + r  # gezegen normali ve kaplama dokusu saydamsız olabilir
            if f.endswith(".png") and ct != 6 and not opaque_ok:
                errors.append(f"{r}: PNG RGBA (saydamlıklı, 32 bit) olmalı; renk türü {ct}")
            target = os.path.join(ASSETS, r)
            if os.path.exists(target):
                tw, th, _ = img_size(target)
                if (w, h) != (tw, th):
                    errors.append(f"{r}: boyut {w}×{h}, var olan dosya {tw}×{th}. Aynı olmalı.")
                    continue
            else:
                exp = expected_new_size(r, psz, hsz)
                if exp and (w, h) != exp:
                    errors.append(f"{r}: boyut {w}×{h}, kural {exp[0]}×{exp[1]}")
                    continue
                if not exp:
                    print(f"UYARI {r}: yeni dosya, boyut kuralı bilinmiyor (sözleşmedeki tabloya bak).")
            base = re.sub(r"(_n|_emit|_dmg)(@[12]x)?\.(png|jpg)$", r"\2.\3", f)
            if base != f:
                for cand in (os.path.join(d, base), os.path.join(ASSETS, os.path.dirname(r), base),
                             os.path.join(d, base[:-4] + (".jpg" if base.endswith(".png") else ".png")),
                             os.path.join(ASSETS, os.path.dirname(r), base[:-4] + (".jpg" if base.endswith(".png") else ".png"))):
                    if os.path.exists(cand):
                        bw, bh, _ = img_size(cand)
                        half = (bw, bh) == (w * 2, h * 2)  # yarı boy katman kabul (oyun ana çizimin alanına gerer); tercih aynı boy
                        if (bw, bh) != (w, h) and not half:
                            errors.append(f"{r}: katman boyutu {w}×{h}, ana çizim {bw}×{bh}. Aynı (ya da tam yarısı) olmalı.")
                        break
                else:
                    errors.append(f"{r}: ana çizimi ({base}) ne teslimde ne depoda var")
            if base == f and os.path.exists(target):
                stem = f[:-len(".png")] if f.endswith(".png") else f[:-len(".jpg")]
                m = re.match(r"^(.*?)(@[12]x)?$", stem)
                for suf in ("_n", "_emit", "_dmg"):
                    for ext in (".png", ".jpg"):
                        old = m.group(1) + suf + (m.group(2) or "") + ext
                        if os.path.exists(os.path.join(ASSETS, os.path.dirname(r), old)) and not os.path.exists(os.path.join(d, old)):
                            print(f"UYARI {r}: depoda eski {old} var ve teslimde yok. Yeni çizimle uyuşmaz: yenisini teslim et ya da eskisini sil (git rm).")
            oks += 1
            files.append((p, target))
    for e in errors:
        print("HATA " + e)
    print(f"{oks} dosya denetlendi, {len(errors)} hata.")
    if errors:
        return 1
    if copy:
        for p, t in files:
            os.makedirs(os.path.dirname(t), exist_ok=True)
            shutil.copyfile(p, t)
        print(f"{len(files)} dosya game/assets altına kopyalandı. Sonra: Godot içe aktarma (docs/astra/gorsel-sozlesmesi.md bölüm 6).")
    return 0


# ---------------------------------------------------------------- teslim paketi (docs/astra/teslim-bicimi.md)
ALLOWED_ROOTS = ("src/", "tests/", "game/", "docs/", "tools/", "art/")
ALLOWED_TOP = ("AGENTS.md", "CLAUDE.md", "README.md", "Uzay.sln", ".gitattributes", ".gitignore")
FORBIDDEN_PARTS = {"bin", "obj", ".godot", "build", "dist", ".git", "indirmeler", "__pycache__", ".vs", ".idea", "TestResults"}
FORBIDDEN_EXT = (".import", ".uid", ".dll", ".exe", ".pck", ".zip", ".tar", ".gz", ".7z", ".rar", ".tpz", ".mp4", ".avi",
                 ".log", ".user", ".suo", ".pdb", ".translation")
TEXT_EXT = (".cs", ".json", ".csv", ".md", ".py", ".sh", ".gd", ".tscn", ".tres", ".godot", ".gdshader", ".gdshaderinc",
            ".txt", ".cfg", ".svg", ".csproj", ".sln", ".nsi", ".yml", ".yaml", ".gitattributes", ".gitignore", ".bat")
CRLF_OK = (".sln", ".bat")
TESLIM_HEADS = ("## Ne yaptım", "## Değişen dosyalar", "## Denetimler", "## Doğrulanmadı", "## Çağrı neyi denesin")
MAX_MB = 50


def _walk(root):
    for d, ds, fs in os.walk(root):
        ds.sort()
        for f in sorted(fs):
            p = os.path.join(d, f)
            yield p, os.path.relpath(p, root).replace(os.sep, "/")


def deletion_roots(paths):
    """Godot sidecars are already removed with their owner, even in older installers."""
    names = set(paths)
    return sorted(name for name in names
                  if not (name.endswith((".uid", ".import")) and name.rsplit(".", 1)[0] in names))


def cmd_teslim(pkg, apply):
    pkg = os.path.abspath(pkg)
    files_dir = os.path.join(pkg, "dosyalar")
    errors, warns = [], []
    if not os.path.isdir(pkg):
        print(f"HATA: paket klasörü yok: {pkg}")
        return 1
    for e in sorted(os.listdir(pkg)):
        if e not in ("TESLIM.md", "SILINECEK.txt", "dosyalar"):
            errors.append(f"{e}: paket kökünde yalnız TESLIM.md, SILINECEK.txt ve dosyalar/ olur")
    rep = os.path.join(pkg, "TESLIM.md")
    report = ""
    if not os.path.isfile(rep):
        errors.append("TESLIM.md yok (K3 teslim raporu, docs/astra/promptlar.md)")
    else:
        report = Path(rep).read_text(encoding="utf-8", errors="replace")
        for h in TESLIM_HEADS:
            if h not in report:
                errors.append(f"TESLIM.md: '{h}' başlığı yok")
        if re.search(r"[{<](kısa ad|2-5 madde|madde|ne değişti|neden|sonuç|geçen/toplam|liste ya da|oyunda 1-3|eklenen anahtarlar|hatasız / hata|X geçti|0 hata|evet, nasıl)", report):
            errors.append("TESLIM.md: doldurulmamış {...} ya da <...> yer tutucusu var")
    deletes = []
    dl = os.path.join(pkg, "SILINECEK.txt")
    if os.path.isfile(dl):
        for line in Path(dl).read_text(encoding="utf-8").splitlines():
            line = line.strip()
            if not line or line.startswith("#"):
                continue
            if ".." in line.split("/") or line.startswith("/"):
                errors.append(f"SILINECEK.txt: '{line}' depo kökünden göreli yol olmalı")
                continue
            if not os.path.exists(os.path.join(ROOT, line)):
                errors.append(f"SILINECEK.txt: '{line}' depoda yok")
                continue
            deletes.append(line)
    deletes = deletion_roots(deletes)
    if not os.path.isdir(files_dir) and not deletes:
        errors.append("dosyalar/ klasörü yok ve SILINECEK.txt boş: teslim edilecek bir şey yok")
    plan, new, changed, same = [], 0, 0, 0
    images = False
    if os.path.isdir(files_dir):
        for p, r in _walk(files_dir):
            parts = r.split("/")
            name = parts[-1]
            if not (r.startswith(ALLOWED_ROOTS) or r in ALLOWED_TOP):
                errors.append(f"{r}: izinli yerlerin dışında (src/ tests/ game/ docs/ tools/ art/ ya da kökte {', '.join(ALLOWED_TOP)})")
                continue
            if FORBIDDEN_PARTS & set(parts[:-1]):
                errors.append(f"{r}: derleme/ara çıktı klasörü teslim edilmez ({', '.join(sorted(FORBIDDEN_PARTS & set(parts[:-1])))})")
                continue
            if name.endswith(FORBIDDEN_EXT):
                errors.append(f"{r}: bu tür dosya teslim edilmez (.import/.uid Godot üretir; ikili ve paket dosyaları depoya girmez)")
                continue
            if r in deletes:
                errors.append(f"{r}: hem dosyalar/ içinde hem SILINECEK.txt'de")
            size = os.path.getsize(p)
            if size > MAX_MB * 1024 * 1024:
                errors.append(f"{r}: {size // (1024 * 1024)} MB; en çok {MAX_MB} MB")
            if r.startswith("game/assets/") and name.endswith((".png", ".jpg")):
                images = True
            if name.endswith(TEXT_EXT) or name in (".gitattributes", ".gitignore"):
                raw = Path(p).read_bytes()
                if raw.startswith(b"\xef\xbb\xbf"):
                    errors.append(f"{r}: UTF-8 BOM var; BOM'suz UTF-8 olmalı")
                try:
                    txt = raw.decode("utf-8")
                except UnicodeDecodeError:
                    errors.append(f"{r}: UTF-8 değil")
                    continue
                if b"\r\n" in raw and not name.endswith(CRLF_OK):
                    errors.append(f"{r}: satır sonu CRLF; LF olmalı")
                if raw and not raw.endswith(b"\n"):
                    warns.append(f"{r}: dosya sonunda satır sonu yok")
                if name.endswith(".cs") and re.search(r"^\t", txt, re.M):
                    errors.append(f"{r}: sekme ile girinti; 4 boşluk olmalı")
                if name.endswith(".cs") and r.startswith("src/Uzay.Sim/") and re.search(r"\busing\s+Godot\b|\bGodot\.", txt):
                    errors.append(f"{r}: src/Uzay.Sim Godot'a referans veremez (docs/astra-kurallari.md 2.1)")
                if name.endswith(".json"):
                    try:
                        json.loads(txt)
                    except ValueError as ex:
                        errors.append(f"{r}: geçersiz JSON ({ex})")
                if r == "game/locale/strings.csv":
                    import csv, io
                    rows = list(csv.reader(io.StringIO(txt)))
                    if not rows or rows[0] != ["keys", "en", "tr"]:
                        errors.append(f"{r}: ilk satır 'keys,en,tr' olmalı")
                    seen = set()
                    for i, row in enumerate(rows[1:], 2):
                        if not row:
                            continue
                        if len(row) != 3:
                            errors.append(f"{r}:{i}: 3 sütun olmalı (anahtar, en, tr), {len(row)} var")
                        elif row[0] in seen:
                            errors.append(f"{r}:{i}: anahtar iki kez: {row[0]}")
                        elif not row[1].strip() or not row[2].strip():
                            errors.append(f"{r}:{i}: {row[0]} için en ve tr ikisi de dolu olmalı")
                        if row:
                            seen.add(row[0])
                if name == ".gitattributes" and "filter=lfs" in txt:
                    errors.append(f"{r}: filter=lfs yasak (Git LFS kullanılmıyor)")
            target = os.path.join(ROOT, r)
            if os.path.exists(target):
                if Path(target).read_bytes() == Path(p).read_bytes():
                    same += 1
                    warns.append(f"{r}: depodakiyle birebir aynı (gereksiz; silebilirsin)")
                else:
                    changed += 1
            else:
                new += 1
            if report and r not in report:
                warns.append(f"{r}: TESLIM.md 'Değişen dosyalar' listesinde geçmiyor")
            plan.append((p, target))
    if images:
        print("--- görseller (game/assets) ---")
        if cmd_kontrol(os.path.join(files_dir, "game", "assets"), False) != 0:
            errors.append("görsel denetimi hatalı (yukarıdaki HATA satırları)")
        print("---")
    for w in warns:
        print("UYARI " + w)
    for e in errors:
        print("HATA " + e)
    print(f"Paket: {new} yeni, {changed} değişen, {same} aynı dosya; {len(deletes)} silinecek. {len(errors)} hata, {len(warns)} uyarı.")
    if errors:
        print("Hata varken hiçbir şey uygulanmaz. Hataları Astra'ya K2 revizyon istemiyle geri ver.")
        return 1
    if apply:
        for p, t in plan:
            os.makedirs(os.path.dirname(t), exist_ok=True)
            shutil.copyfile(p, t)
        for r in deletes:
            t = os.path.join(ROOT, r)
            os.remove(t)
            for side in (t + ".import", t + ".uid"):
                if os.path.exists(side):
                    os.remove(side)
        print(f"Uygulandı: {len(plan)} dosya yazıldı, {len(deletes)} dosya silindi.")
        print("Sonra sırayla (docs/astra/teslim-bicimi.md bölüm 4): dotnet build + dotnet test, godot --headless --path game --import,")
        print("python3 tools/paket-sikistir.py (yeni görsel varsa), oyunu aç ve dene, git add -A && git commit, sh tools/github-gonder.sh")
    else:
        print("Denetim temiz. Uygulamak için aynı komutu --uygula ile çalıştır.")
    return 0


def cmd_paket(out):
    import subprocess
    out = os.path.abspath(out)
    if os.path.exists(out) and os.listdir(out):
        print(f"HATA: {out} boş değil; yeni bir klasör adı ver")
        return 1
    st = subprocess.run(["git", "-C", ROOT, "status", "--porcelain", "-uall", "-z"], capture_output=True, text=True, check=True).stdout
    entries = [e for e in st.split("\0") if e]
    copied, deleted, i = [], [], 0
    while i < len(entries):
        e = entries[i]
        code, path = e[:2], e[3:]
        if code[0] == "R":  # yeniden adlandırma: sonraki öğe eski ad
            deleted.append(entries[i + 1])
            i += 1
        if "D" in code:
            deleted.append(path)
        else:
            copied.append(path)
        i += 1
    deleted = deletion_roots(deleted)
    copied = [c for c in copied if not c.endswith((".import", ".uid"))]
    for c in copied:
        t = os.path.join(out, "dosyalar", c)
        os.makedirs(os.path.dirname(t), exist_ok=True)
        shutil.copyfile(os.path.join(ROOT, c), t)
    os.makedirs(out, exist_ok=True)
    if deleted:
        with open(os.path.join(out, "SILINECEK.txt"), "w", encoding="utf-8") as f:
            f.write("\n".join(sorted(set(deleted))) + "\n")
    with open(os.path.join(out, "TESLIM.md"), "w", encoding="utf-8") as f:
        f.write("# Teslim: {kısa ad}\n\n## Ne yaptım\n{2-5 madde}\n\n## Değişen dosyalar\n")
        for c in copied:
            f.write(f"- `{c}`: {{ne değişti}}\n")
        for d in sorted(set(deleted)):
            f.write(f"- SİLİNDİ `{d}`: {{neden}}\n")
        f.write("\n## Denetimler\n- dotnet build: {sonuç}\n- dotnet test: {geçen/toplam}\n- astra.py kontrol: {sonuç}\n\n"
                "## Doğrulanmadı / emin olmadıklarım\n{liste ya da 'yok'}\n\n## Çağrı neyi denesin\n{oyunda 1-3 adım}\n")
    print(f"Paket kuruldu: {out} ({len(copied)} dosya, {len(set(deleted))} silinecek). TESLIM.md içindeki {{...}} yerlerini doldur.")
    return 0


def main(argv):
    if len(argv) >= 2 and argv[1] == "liste":
        return cmd_liste()
    if len(argv) >= 3 and argv[1] == "kontrol":
        return cmd_kontrol(argv[2], "--kopyala" in argv[3:])
    if len(argv) >= 3 and argv[1] == "teslim":
        return cmd_teslim(argv[2], "--uygula" in argv[3:])
    if len(argv) >= 3 and argv[1] == "paket":
        return cmd_paket(argv[2])
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv))
