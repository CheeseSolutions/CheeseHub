# Open decisions

Never act on an open decision; ask the user. Once one is decided, note the outcome here and move it into an ADR or standard.

| # | Decision | Options / recommendation | Blocks |
|---|---|---|---|
| D1 | LocalFM's new name | **Fondue** (recommended: sharing a pot matches "Vibe together"), Raclette, CheeseFM | LocalFM P1 (all identifiers, icon) |
| D2 | CheeseCAD document extension | rename `.cheese` → **`.cheesecad`** before the first release (recommended) or keep | CheeseCAD P1 |
| D3 | Accent policy | single suite amber `#f59e0b` + documented exceptions (recommended), or a fixed accent per app | theme tokens (P4), icon palettes |
| D4 | `this.` member qualification | adopt suite-wide (CheeseGit style) or forbid (the others' style) | `.editorconfig` (P2) |
| D5 | macOS notarization | Apple Developer Program ($99/yr) or ship unsigned with instructions | macOS release quality (P6) |
| D6 | Windows signing | SignPath Foundation (free OSS, needs an application) or Azure Trusted Signing (paid) | Windows release quality (P6) |
| D7 | RiffRind Rocksmith import | legal review of PSARC decryption and `rocksmith-keys.json` before the repo goes public; options: keep, move to an optional user-supplied plugin, or drop | RiffRind going public |
| D8 | Maintainer contact for packages | role address (e.g. a CheeseSolutions mailbox) or personal | packaging metadata |
| D9 | RiffRind plugin SDK license | MIT (recommended, simplest for plugin authors) or LGPL-3.0, plus the GPL plugin exception in the app | RiffRind relicense |
| D10 | Icons for CheeseCAD, D1, RiffRind | pick from `design-icon` concepts | each app's first public release |

## Decided
| Date | Decision | Where recorded |
|---|---|---|
| 2026-12-04 | Org `CheeseSolutions`, GitHub primary, Codeberg dropped | ADR 0001 |
| 2026-12-04 | GPL-3.0-or-later, DCO, no CLA | ADR 0002 |
| 2026-12-04 | C# `cheese` dotnet tool for build logic | ADR 0003 |
| 2026-12-04 | Changelog fragments, trunk, nightly + manual stable | ADR 0004 |
| 2026-12-04 | AI workflow: both app and hub sessions | ADR 0009 |
| 2026-12-04 | FretBuzz → RiffRind | fleet.json |
