#!/usr/bin/env bash
# Mechanical Fretbuzz -> RiffRind rename (fleet.json; mapping in work/assessments/riffrind.md, "Rebranding surface").
# Usage: riffrind-rename.sh <path-to-fretbuzz-clone>        rename the tree (clean tree, branch main)
#        riffrind-rename.sh --text <file>...                 apply the content mapping to files (e.g. parked patches)
# Hand edits come after this script: data-folder moves (CheeseHub/RiffRind config, ~/Music/RiffRind), host strings,
# license, README. third_party/ is vendored and left alone, except its README (it names our projects).
set -euo pipefail

map_text() {
  perl -pi -e '
    s/Fretbuzz/RiffRind/g; s/FretBuzz/RiffRind/g; s/fretbuzz/riffrind/g; s/FRETBUZZ/RIFFRIND/g;
    s/\bfb_(?=[a-z])/rr_/g;
    s/\bFB0001\b/RR0001/g;
    s/\bfbprobe\b/rrprobe/g; s/\bfbbench\b/rrbench/g;
  ' "$@"
}

if [ "${1:-}" = --text ]; then shift; map_text "$@"; exit 0; fi

repo=${1:?usage: $0 <repo>}
cd "$repo"
[ -z "$(git status --porcelain)" ] || { echo "working tree not clean" >&2; exit 1; }
[ "$(git branch --show-current)" = main ] || { echo "switch to main first" >&2; exit 1; }

# Paths (files and folders); third_party/ is never renamed.
git ls-files | grep -v '^third_party/' | grep -i fretbuzz | while IFS= read -r old; do
  new=$(printf '%s' "$old" | sed -e 's/Fretbuzz/RiffRind/g' -e 's/fretbuzz/riffrind/g')
  [ "$old" = "$new" ] && continue
  mkdir -p "$(dirname "$new")"
  git mv "$old" "$new"
done
find . -path ./.git -prune -o -type d -empty -print | grep -i fretbuzz | xargs -r rmdir -p --ignore-fail-on-non-empty 2>/dev/null || true

# Contents.
git ls-files -z | grep -z -v '^third_party/' | xargs -0 grep -I -l -E -i 'fretbuzz|\bfb_[a-z]|FB0001|fbprobe|fbbench' \
  | while IFS= read -r f; do map_text "$f"; done
map_text third_party/README.md

echo "Remaining hits (expected: none outside third_party/):"
git grep -n -i -E 'fretbuzz|\bfb_[a-z]|FB0001|fbprobe|fbbench' -- . ':!third_party' || true
