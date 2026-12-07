# Naming, identity and metadata

## Names
- **MUST** relate to cheese (a cheese variety, dish, tool or pun: CheeseGit, CheeseCAD, RiffRind). A non-cheese name needs a written reason in `docs/apps/<app>.md`.
- **SHOULD** be one word or a CamelCase compound, easy to pronounce, and not already a well-known product in the same domain. Search GitHub, Flathub, winget and nuget.org before choosing.
- The goofiness lives in the **name and icon only**. In-app text, UI and docs are professional.

## Identifiers derived from the name
| Item | Pattern | Example |
|---|---|---|
| Repo | `github.com/CheeseSolutions/<Name>` | `CheeseSolutions/RiffRind` |
| App id (reverse DNS: Flatpak, desktop file, macOS bundle, WM class) | `io.github.CheeseSolutions.<Name>` | `io.github.CheeseSolutions.CheeseCAD` |
| winget id | `CheeseSolutions.<Name>` | `CheeseSolutions.CheeseGit` |
| Velopack packId | `<Name>` (keep an existing one so updates keep working) | `CheeseGit` |
| Executable / Linux package | lowercase `<name>` | `cheesecad` |
| Namespaces / projects | `<Name>.*` | `RiffRind.Core` |
| Env vars | `<NAME>_*` | `RIFFRIND_LOG` |
| File extensions | `.<name>` or `.<name>-<kind>` | `.cheesecad`, `.riffrind.json` |
| Native ABI prefix, analyzer ids | short app prefix | `rr_*`, `RR0001` |
| IPC / audio / D-Bus names | lowercase name | `org.mpris.MediaPlayer2.<name>` |

- **MUST NOT** use generic suite-wide words as app-specific identifiers (e.g. `.cheese` for one app's documents).

## Metadata (R18)
- **MUST** be set in project properties (`CheeseSolutions.Sdk` sets the suite values and derives `Product`, `Copyright` and `RepositoryUrl` from `CheeseAppName`): `Product`, `Company=CheeseSolutions`, `Authors=CheeseSolutions contributors`, `Copyright`, `PackageLicenseExpression=GPL-3.0-or-later`, `RepositoryUrl`, `Description`.
- **MUST** be set in packaging: the desktop file and AppStream metainfo (name, summary, categories, license, URLs, screenshots, releases), the macOS Info.plist, Windows version info, and the winget, Flatpak and AUR manifests.
- Maintainer contact in packages (nfpm, AUR, metainfo, winget): `Peter Lenkefi <lenkefi.peti@gmail.com>` for now (decided 2026-12-04). Swap it suite-wide via `cheese.json`/SDK if a role address is ever set up.

## On-prem (R19)
- **MUST** work fully offline for its core function. **MUST NOT** collect telemetry or need an account.
- Network features (update checks, sync with friends) are optional, can be turned off, and are explained in the UI.
- Crash and problem reports are only produced locally and are sent only by the user.

## Renaming an existing app
Rename **before** anything else. Follow the `migrate-app` skill's rename checklist. Leave a "formerly X" line in the README and `previousNames` in `fleet.json`.
