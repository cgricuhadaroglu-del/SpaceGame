#!/usr/bin/env python3
"""Doku içe aktarma ayarlarını paket boyutu için düzenler (v0.70).
Kaynak PNG'lere dokunmaz; yalnız .import içindeki compress/mode ve lossy_quality satırlarını yazar.
Kural: normal haritası ve hasar katmanı kayıplı WebP; Blender gövde/istasyon/ay/asteroit taban rengi yüksek kaliteli kayıplı;
parça taban rengi, ışık katmanı, arayüz ve karo dokuları kayıpsız kalır.
Kullanım: python3 tools/paket-sikistir.py [--dry]   (ardından Godot --headless --import)"""
import os, re, sys
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "game")
DRY = "--dry" in sys.argv

def rule(rel):
    b = os.path.basename(rel)
    if not b.endswith(".png") or "/tiles/" in rel or "/ui/" in rel or "/icons/" in rel:
        return None
    if not (rel.startswith("assets/sprites_bl/") or rel.startswith("assets/sprites_hd/") or rel.startswith("assets/sprites/")):
        return None
    stem = re.sub(r"(@\dx)?\.png$", "", b)
    if stem.endswith("_n"): return 0.9
    if stem.endswith("_dmg"): return 0.85
    if stem.endswith("_emit"): return None
    if rel.startswith("assets/sprites_bl/"): return 0.92
    return None

n = 0
for d, _, fs in os.walk(os.path.join(ROOT, "assets")):
    for f in fs:
        if not f.endswith(".import"): continue
        p = os.path.join(d, f)
        q = rule(os.path.relpath(p[:-7], ROOT).replace(os.sep, "/"))
        if q is None: continue
        t = open(p, encoding="utf-8").read()
        u = re.sub(r"compress/mode=\d", "compress/mode=1", t)
        u = re.sub(r"compress/lossy_quality=[\d.]+", f"compress/lossy_quality={q}", u)
        if u != t:
            n += 1
            if not DRY: open(p, "w", encoding="utf-8", newline="\n").write(u)
print(f"{n} dosya {'değişecek' if DRY else 'değişti'}")
