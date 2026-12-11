# P6 install tests (exit criterion: install of every app tested on each channel)

Temporary: kept until P6 closes, then summarised in the roadmap and pruned.

| Channel | CheeseGit | CheeseFM | CheeseCAD | How / when |
|---|---|---|---|---|
| GitHub Releases | ✅ | ✅ | ✅ | Since P3/P4 (stable releases 2026-12-10) |
| winget | ⏳ | ⏳ | ⏳ | Submitted 2026-12-11 (#503349, #503361, #503362); winget's validation pipeline installed each on Windows (steps 07–10 green). Still needed: moderator merge, then `winget install CheeseSolutions.<App>` on Windows by the user |
| apt: Debian stable | ✅ 0.10.0 | ✅ 0.4.0 | ✅ 0.2.0 | `packages` workflow `verify`, run 48753235547 (2026-12-11), signed repo |
| apt: Ubuntu 26.04 | ✅ 0.10.0 | ❌ → fixed in main | ❌ → fixed in main | `.deb` needed `libicu76` or older; fixed by CheeseFM #37 and CheeseCAD #32, ships with their next releases. Until then `KNOWN_BROKEN` in `packages` skips them |
| dnf: Fedora | ✅ 0.10.0 | ✅ 0.4.0 | ✅ 0.2.0 | Same run; `rpm -K` "digests signatures OK" for each |
| AUR | — | — | — | Deferred (AUR registration closed) |
| Flatpak repo (Fedora, CI verify) | ✅ 0.10.0 | ✅ 0.4.0 | ✅ 0.2.0 | x86_64 + aarch64 built; run 48769207755 |
| Homebrew | — | — | — | Step 5 |
