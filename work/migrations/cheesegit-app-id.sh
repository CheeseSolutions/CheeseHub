#!/usr/bin/env bash
# CheeseGit app id change (approved 2026-12-05): io.github.LPeter1997.CheeseGit -> io.github.CheeseSolutions.CheeseGit,
# winget LPeter1997.CheeseGit -> CheeseSolutions.CheeseGit. Velopack packId CheeseGit is kept.
# The AppStream developer id (io.github.lpeter1997, lower case) is the person and is kept, as in CheeseFM.
# Run from the CheeseGit repo root.
set -euo pipefail
git mv src/packaging/linux/io.github.LPeter1997.CheeseGit.desktop src/packaging/linux/io.github.CheeseSolutions.CheeseGit.desktop
git mv src/packaging/linux/io.github.LPeter1997.CheeseGit.metainfo.xml src/packaging/linux/io.github.CheeseSolutions.CheeseGit.metainfo.xml
git mv src/packaging/flatpak/io.github.LPeter1997.CheeseGit.yml.in src/packaging/flatpak/io.github.CheeseSolutions.CheeseGit.yml.in
for f in installer.yaml.in locale.en-US.yaml.in yaml.in; do
  git mv "src/packaging/winget/LPeter1997.CheeseGit.$f" "src/packaging/winget/CheeseSolutions.CheeseGit.$f"
done
git grep -lz -e 'io\.github\.LPeter1997\.CheeseGit' -e 'LPeter1997\.CheeseGit' -- . ':!changes/' \
  | xargs -0 sed -i -e 's/io\.github\.LPeter1997\.CheeseGit/io.github.CheeseSolutions.CheeseGit/g' \
                    -e 's/LPeter1997\.CheeseGit/CheeseSolutions.CheeseGit/g'
