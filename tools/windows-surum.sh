#!/bin/sh
# Oynanabilir Windows sürümünü üretir ve GitHub'daki "oynanabilir" dalına koyar.
# Kullanım: tools/windows-surum.sh [godot-yolu]     (ayrıntı: docs/github.md)
# Gerekenler: dotnet 8, Godot 4.7.2 mono (Linux) ve Windows dışa aktarma şablonları.
# Ağ diskinde değil, deponun yerel diskteki temiz bir kopyasında çalıştır.
set -e
URL="https://github.com/cgricuhadaroglu-del/spacegame.git"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
GODOT="${1:-${GODOT:-godot}}"
cd "$ROOT"
SHA="$(git rev-parse HEAD)"
SURUM="$(sed -n 's/.*Version = "\([^"]*\)".*/\1/p' game/scripts/Main.cs | head -1)"

dotnet build game/Uzay.csproj -c Debug -v q
timeout 900 "$GODOT" --headless --path game --import >/dev/null 2>&1 || true
rm -rf build/Uzay-windows build/pkg && mkdir -p build/Uzay-windows build/pkg
timeout 900 "$GODOT" --headless --path game --export-release "Windows" ../build/Uzay-windows/Uzay.exe >/dev/null 2>&1 || true
test -s build/Uzay-windows/Uzay.exe && test -s build/Uzay-windows/Uzay.pck

# GitHub tek dosyada 100 MB sınırı koyar: exe zip içinde, pck ayrı dosya.
cp tools/OKU-BENI-windows.txt build/Uzay-windows/OKU-BENI.txt
(cd build/Uzay-windows && zip -q -r -9 ../pkg/Uzay-oyun.zip Uzay.exe data_Uzay_windows_x86_64 OKU-BENI.txt)
cp build/Uzay-windows/Uzay.pck build/pkg/Uzay.pck
cp tools/OKU-BENI-windows.txt build/pkg/OKU-BENI.txt
printf 'v%s, kaynak commit %s, %s UTC\n' "$SURUM" "$SHA" "$(date -u +'%Y-%m-%d %H:%M')" > build/pkg/SURUM.txt
for f in build/pkg/*; do [ "$(stat -c %s "$f")" -lt 100000000 ] || { echo "$f 100 MB sınırını aşıyor"; exit 4; }; done

# Tek commit'lik ayrı dal: her seferinde değiştirilir, main geçmişini şişirmez.
T="$(mktemp -d)"
git -C "$T" init -q -b oynanabilir
cp build/pkg/* "$T"/
git -C "$T" add -A
git -C "$T" -c user.name="Uzay" -c user.email="uzay@local" -c commit.gpgsign=false commit -q -m "Oynanabilir Windows sürümü v$SURUM ($SHA)"
git -C "$T" push -f "$URL" oynanabilir:oynanabilir
rm -rf "$T"
echo "Yüklendi: v$SURUM"
