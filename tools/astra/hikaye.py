#!/usr/bin/env python3
"""Hikâye veri eki üretici (yalnız okur, oyunu değiştirmez).

Kaynak: game/data/story/main.json, side.json, game/locale/strings.csv
Çıktı : docs/hikaye-veri.md  (elle düzenleme; yeniden üret)

Kullanım (depo kökünden):
    python3 tools/astra/hikaye.py

Not: hikâyenin asıl kaynağı tools/storygen/ (gen.py). Hikâye değişince önce
`python3 tools/storygen/gen.py .` çalışır, sonra bu betik eki tazeler.
"""
import csv
import json
import os
import sys
from collections import Counter, OrderedDict

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))


def load_strings():
    tr, en = {}, {}
    with open(os.path.join(ROOT, "game/locale/strings.csv"), encoding="utf-8") as f:
        for row in csv.DictReader(f):
            tr[row["keys"]] = row["tr"]
            en[row["keys"]] = row["en"]
    return tr, en


TR, EN = load_strings()


def t(key, n=None):
    s = TR.get(key) or EN.get(key) or ""
    s = s.replace("\\n", " ").replace("\n", " ").replace("|", "/").strip()
    if n and len(s) > n:
        s = s[: n - 1].rstrip() + "…"
    return s


def alt_text(a):
    bits = [a.get("type", "?"), a.get("role", "any")]
    for k in ("count", "amount", "good", "faction", "time", "days"):
        if k in a:
            bits.append(f"{k}={a[k]}")
    if a.get("gear"):
        bits.append(f"**eşya={a['gear']}**")
    return " ".join(str(b) for b in bits)


def reward_text(r):
    if not r:
        return ""
    out = []
    for k, v in r.items():
        out.append(f"{k}={v}")
    return ", ".join(out)


def who_of(step):
    w = []
    for line in step.get("say", []) + step.get("done", []):
        if line.get("who") and line["who"] != "narrator" and line["who"] not in w:
            w.append(line["who"])
    return ", ".join(w)


def main():
    main_doc = json.load(open(os.path.join(ROOT, "game/data/story/main.json"), encoding="utf-8"))
    side_doc = json.load(open(os.path.join(ROOT, "game/data/story/side.json"), encoding="utf-8"))
    arcs_main = main_doc["arcs"]
    arcs_side = side_doc["arcs"]

    out = []
    w = out.append
    w("# Hikâye veri eki (otomatik)")
    w("")
    w("> Bu dosya `python3 tools/astra/hikaye.py` ile ÜRETİLİR. Elle düzenleme.")
    w("> Kaynak: `game/data/story/main.json`, `game/data/story/side.json`, `game/locale/strings.csv` (TR sütunu).")
    w("> Hikâyenin kendisi `tools/storygen/` içinde yazılır; anlatım özeti `docs/hikaye.md`.")
    w("")

    # ---------------- ana yay
    for arc in arcs_main:
        steps = arc["steps"]
        acts = Counter(s.get("act", 0) for s in steps)
        w(f"## 1. Ana yay `{arc['id']}`: {len(steps)} adım")
        w("")
        w("| Perde | Ad | Adım sayısı | Epigraf |")
        w("|---|---|---|---|")
        for a in sorted(acts):
            w(f"| {a} | {t(f'MS_ACT_{a}')} | {acts[a]} | {t(f'MS_EPI_{a}')} |")
        w("")
        w("Sütunlar: **#** sıra, **Kimlik** adım id'si, **Başlık** `MS_<ID>_TITLE`, **Konuşan** portre kimlikleri (anlatıcı hariç),")
        w("**Bitirme yolları** `tür rol ...` (her biri tek başına yeter; `eşya=` olan yol rol eşyası ister), **Ödül**.")
        w("")
        cur = None
        for i, s in enumerate(steps, 1):
            if s.get("act") != cur:
                cur = s.get("act")
                w("")
                w(f"### {t(f'MS_ACT_{cur}')}")
                w("")
                w("| # | Kimlik | Başlık | Konuşan | Bitirme yolları | Ödül | Not |")
                w("|---|---|---|---|---|---|---|")
            alts = "<br>".join(alt_text(a) for a in s.get("alts", []))
            if s.get("choice"):
                alts = (alts + "<br>" if alts else "") + "SEÇİM: " + " / ".join(c["id"] for c in s["choice"])
            note = []
            if s.get("ifFlag"):
                note.append(f"ifFlag={s['ifFlag']}")
            if s.get("spawn"):
                sp = s["spawn"]
                note.append(f"doğar: {sp.get('kind')}×{sp.get('count')}" + (" boss" if sp.get("boss") else ""))
            key = s["id"].upper()
            w(f"| {i} | `{s['id']}` | {t(f'MS_{key}_TITLE')} | {who_of(s)} | {alts} | {reward_text(s.get('reward'))} | {'; '.join(note)} |")
        w("")

    # ---------------- sonlar
    w("## 2. Sonlar (`ENDING_*`)")
    w("")
    for k in ("SEAL", "ORUN", "OPEN"):
        w(f"### {t(f'ENDING_{k}_TITLE')} (`ENDING_{k}`)")
        w("")
        w(t(f"ENDING_{k}_TEXT"))
        w("")

    # ---------------- yan yaylar
    kinds = OrderedDict()
    for a in arcs_side:
        kinds.setdefault(a["kind"], []).append(a)
    w(f"## 3. Yan yaylar: {len(arcs_side)} yay")
    w("")
    w("| Tür | Sayı |")
    w("|---|---|")
    for k, v in kinds.items():
        w(f"| {k} | {len(v)} |")
    w("")
    for k, v in kinds.items():
        w(f"### Tür `{k}`")
        w("")
        w("| Kimlik | Başlık | Söylenti | Yer koşulu | Adım | Son ödül |")
        w("|---|---|---|---|---|---|")
        for a in v:
            key = a["id"].upper()
            where = ", ".join(f"{x}={y}" for x, y in (a.get("where") or {}).items())
            last = a["steps"][-1] if a["steps"] else {}
            w(f"| `{a['id']}` | {t(f'ARC_{key}_TITLE')} | {t(f'ARC_{key}_RUMOR', 110)} | {where} | {len(a['steps'])} | {reward_text(last.get('reward'))} |")
        w("")

    # ---------------- rol eşyası kilitleri
    gear = Counter()
    gear_steps = {}
    for arc in arcs_main + arcs_side:
        for s in arc["steps"]:
            for a in s.get("alts", []):
                g = a.get("gear")
                if g:
                    gear[g] += 1
                    gear_steps.setdefault(g, []).append(f"{arc['id']}/{s['id']}")
    w("## 4. Rol eşyası isteyen yollar")
    w("")
    w("| Eşya etiketi | Yol sayısı | Örnek adımlar |")
    w("|---|---|---|")
    for g, n in gear.most_common():
        w(f"| `{g}` | {n} | {', '.join(gear_steps[g][:4])} |")
    w("")

    # ---------------- konuşanlar
    who = Counter()
    exprs = {}
    for arc in arcs_main + arcs_side:
        for s in arc["steps"]:
            lines = s.get("say", []) + s.get("done", [])
            for c in s.get("choice", []) or []:
                lines += c.get("then", [])
            for line in lines:
                h = line.get("who")
                if not h:
                    continue
                who[h] += 1
                exprs.setdefault(h, set()).add(line.get("expr", ""))
    w("## 5. Konuşanlar ve ifadeleri (portre ihtiyacı)")
    w("")
    w("`narrator` portresizdir. Her satır bir `portrait_<who>_<expr>` görseli demektir (sözleşme: `docs/astra/gorsel-sozlesmesi.md` bölüm 4).")
    w("")
    w("| who | Satır | İfadeler |")
    w("|---|---|---|")
    for h, n in who.most_common():
        w(f"| `{h}` | {n} | {', '.join(sorted(e for e in exprs[h] if e))} |")
    w("")

    # ---------------- Haneler ve ırk kartları
    w("## 6. Sekiz Hane kronikleri (`CODEX_LORE_HOUSE_*`)")
    w("")
    w("| Hane id | Ad | Bölüm 1 | Bölüm 2 | Bölüm 3 | Bölüm 4 |")
    w("|---|---|---|---|---|---|")
    for h in ("song", "road", "garden", "forge", "passage", "shadow", "wall", "memory"):
        H = h.upper()
        w(f"| `{h}` | {t(f'CODEX_LORE_HOUSE_{H}')} | " + " | ".join(t(f'CODEX_LORE_HOUSE_{H}_{n}') for n in range(1, 5)) + " |")
    w("")
    w("## 7. Irk kartları (`CODEX_LORE_RACE_*`)")
    w("")
    w("| Kart | Ad | Metin (kısaltılmış) |")
    w("|---|---|---|")
    for k in sorted(x for x in TR if x.startswith("CODEX_LORE_RACE_") and not x.endswith("_TEXT")):
        w(f"| `{k}` | {t(k)} | {t(k + '_TEXT', 220)} |")
    w("")

    path = os.path.join(ROOT, "docs/hikaye-veri.md")
    with open(path, "w", encoding="utf-8") as f:
        f.write("\n".join(out) + "\n")
    print(f"yazıldı: docs/hikaye-veri.md ({len(out)} satır; ana {sum(len(a['steps']) for a in arcs_main)} adım, yan {len(arcs_side)} yay)")


if __name__ == "__main__":
    sys.exit(main())
