#!/bin/sh
# Yerel main dalını GitHub'daki main dalına gönderir. Depoda Git LFS kullanılmaz.
# Kullanım: tools/github-gonder.sh
# Yalnız commit'lenmiş işler gider; zorla gönderme (force) yapmaz. Ayrıntı: docs/github.md
set -e
URL="https://github.com/cgricuhadaroglu-del/spacegame.git"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
G="git -c safe.directory=* -C $ROOT"

# Uzak dal bizde olmayan commit içeriyorsa dur: önce birleştirilmeli.
REMOTE="$($G ls-remote "$URL" refs/heads/main | cut -f1)"
if [ -n "$REMOTE" ] && ! $G merge-base --is-ancestor "$REMOTE" main 2>/dev/null; then
  echo "GitHub'daki main ($REMOTE) yerel main'in atası değil."
  echo "Önce: git fetch $URL main && git merge FETCH_HEAD   (docs/github.md)"
  exit 3
fi
if [ "$REMOTE" = "$($G rev-parse main)" ]; then echo "Zaten güncel."; exit 0; fi

# LFS kancası (pre-push) devre dışı: depoda LFS yok, LFS sunucusu bulut ortamında kapalı.
$G -c core.hooksPath=/dev/null push "$URL" main:main
echo "Gönderildi: $($G rev-parse --short main)"
