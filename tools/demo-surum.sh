#!/bin/sh
# Ücretsiz demo (itch.io) paketini üretir: build/itch/UzayDemo-windows.zip + UzayDemo-Setup.exe
# Kullanım: tools/demo-surum.sh [godot-yolu]      (ayrıntı: docs/itch-demo.md)
# Gerekenler: dotnet 8, Godot 4.7.2 mono (Linux), Windows dışa aktarma şablonları, makensis (apt: nsis), zip.
# Ağ diskinde değil, deponun yerel diskteki temiz bir kopyasında çalıştır.
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
GODOT="${1:-${GODOT:-godot}}"
cd "$ROOT"
SURUM="$(sed -n 's/.*Version = "\([^"]*\)".*/\1/p' game/scripts/Main.cs | head -1)"

dotnet build game/Uzay.csproj -c Debug -v q
timeout 900 "$GODOT" --headless --path game --import >/dev/null 2>&1 || true
rm -rf build/demo build/itch && mkdir -p build/demo/UzayDemo build/itch
timeout 900 "$GODOT" --headless --path game --export-release "Windows Demo" ../build/demo/UzayDemo/UzayDemo.exe >/dev/null 2>&1 || true
test -s build/demo/UzayDemo/UzayDemo.exe && test -s build/demo/UzayDemo/UzayDemo.pck
cp tools/kurulum/OKU-BENI-demo.txt build/demo/UzayDemo/OKU-BENI.txt

(cd build/demo && zip -q -r -9 "../itch/UzayDemo-$SURUM-windows.zip" UzayDemo)
makensis -V2 -DSRC="$ROOT/build/demo/UzayDemo" -DICON="$ROOT/game/icon.ico" -DVER="$SURUM" \
  -DOUT="$ROOT/build/itch/UzayDemo-$SURUM-Setup.exe" tools/kurulum/UzayDemo.nsi
ls -la build/itch
echo "Hazır: build/itch (v$SURUM)"
