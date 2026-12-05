#!/usr/bin/env bash
# Mechanical LocalFM -> CheeseFM rename (decisions D12/D13; mapping in cheesefm-rename.md).
# Usage: cheesefm-rename.sh <path-to-localfm-clone>
# Run on a clean tree, on branch hub/rename-cheesefm. Hand edits (data-folder move, legacy .localfm-kb import,
# package replaces/conflicts, AppStream <replaces>, legacy AppImage launcher cleanup) come after this script.
set -euo pipefail
repo=${1:?usage: $0 <repo>}
cd "$repo"

[ -z "$(git status --porcelain)" ] || { echo "working tree not clean" >&2; exit 1; }
[ "$(git branch --show-current)" = hub/rename-cheesefm ] || { echo "switch to hub/rename-cheesefm first" >&2; exit 1; }

# Paths: one mapping for file and folder names.
map_path() {
  sed -e 's/io\.github\.LPeter1997\.LocalFM/io.github.CheeseSolutions.CheeseFM/g' \
      -e 's/LPeter1997\.LocalFM/CheeseSolutions.CheeseFM/g' \
      -e 's/LocalFM/CheeseFM/g' -e 's/localfm/cheesefm/g'
}
git ls-files | grep -i localfm | while IFS= read -r old; do
  new=$(printf '%s' "$old" | map_path)
  [ "$old" = "$new" ] && continue
  mkdir -p "$(dirname "$new")"
  git mv "$old" "$new"
done
# Folders left empty by the moves (untracked bin/obj may keep some alive; those are build output).
find . -path ./.git -prune -o -type d -empty -print | grep -i localfm | xargs -r rmdir -p --ignore-fail-on-non-empty 2>/dev/null || true

# Contents. Kept on purpose (R1): Velopack's packId and every file name vpk derives from it.
git ls-files -z | xargs -0 grep -I -l -i localfm | while IFS= read -r f; do
  perl -pi -e '
    s/--packId LocalFM/--packId \x01PACKID\x01/g;
    s/velopack\/LocalFM/velopack\/\x01PACKID\x01/g;
    s/LocalFM(?=-[^\s"\x27|)]*(?:Setup\.exe|Portable\.zip|\.nupkg|\.AppImage))/\x01PACKID\x01/g;
    s/io\.github\.LPeter1997\.LocalFM/io.github.CheeseSolutions.CheeseFM/g;
    s/io\.github\.lpeter1997\.localfm/io.github.cheesesolutions.cheesefm/g;
    s/org\.localfm\.tv/io.github.cheesesolutions.cheesefm.tv/g;
    s/LPeter1997\.LocalFM/CheeseSolutions.CheeseFM/g;
    s/LPeter1997\/LocalFM/CheeseSolutions\/CheeseFM/g;
    s/LocalFM/CheeseFM/g; s/LOCALFM/CHEESEFM/g; s/localfm/cheesefm/g;
    s/\x01PACKID\x01/LocalFM/g;
  ' "$f"
done

echo "Remaining hits (expected: packId and vpk file names only):"
git grep -n -i localfm || true
