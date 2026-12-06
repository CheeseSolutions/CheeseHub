#!/usr/bin/env bash
# CheeseCAD app id and file extension (approved: D2 on 2026-12-04, app id per the P1 checklist):
#   io.github.cheesecad.CheeseCAD -> io.github.CheeseSolutions.CheeseCAD (also StartupWMClass, WM_CLASS, Wayland app_id)
#   .cheese -> .cheesecad (the MIME type application/x-cheesecad and "format":"cheesecad" stay)
# Nothing has shipped, so there is no migration shim. Vendored code (native/third_party) is not touched.
# Run from the CheeseCAD repo root. The WM_CLASS / Wayland app_id code in Program.cs is a hand edit.
set -euo pipefail
old=io.github.cheesecad.CheeseCAD
new=io.github.CheeseSolutions.CheeseCAD
git mv "packaging/linux/$old.desktop" "packaging/linux/$new.desktop"
git mv "packaging/linux/$old.mime.xml" "packaging/linux/$new.mime.xml"
git mv "packaging/flatpak/$old.yml" "packaging/flatpak/$new.yml"
git grep -lz -F "$old" -- . ':!native/third_party' | xargs -0 sed -i "s/io\.github\.cheesecad\.CheeseCAD/$new/g"
sed -i "s/^StartupWMClass=CheeseCAD$/StartupWMClass=$new/" "packaging/linux/$new.desktop"
# \b after "cheese" skips .cheesecad and .cheese_occt / .cheese_gcs.
git grep -lzP '\.cheese\b' -- . ':!native/third_party' ':!changes/' | xargs -0 sed -i -E 's/\.cheese\b/.cheesecad/g'
