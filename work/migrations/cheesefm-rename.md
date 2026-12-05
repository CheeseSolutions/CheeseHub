# CheeseFM rename: inventory and mapping (LocalFM → CheeseFM)

Inventory taken 2026-12-05 from `../localfm` at `eb15a21`. It found 1,182 matching lines (`localfm`, case-insensitive, without `bin/obj`).
Released builds exist: v0.1.0, v0.1.1 and v0.2.0 on `github.com/LPeter1997/LocalFM`, with Velopack, deb, rpm, AppImage, dmg and Setup.exe assets.
The apply script will be `cheesefm-rename.sh`, next to this file.

## Mechanical (no compatibility impact)
| Category | Old | New |
|---|---|---|
| Solution, projects, folders | `LocalFM.slnx`, `src/LocalFM.*`, `tests/LocalFM.*`, `tools/LocalFM.*` | `CheeseFM.*` (`git mv`) |
| Namespaces, usings, `xmlns` | `LocalFM.` | `CheeseFM.` |
| Native lib | `native/localfm_native`, `liblocalfm_native`, `LOCALFM_NATIVE_H` | `cheesefm_native`, `libcheesefm_native`, `CHEESEFM_NATIVE_H` |
| MSBuild props | `LocalFMAppId`, `-p:LocalFMUpdater` | `CheeseFMAppId`, `-p:CheeseFMUpdater` |
| Env vars (dev/test/snapshot) | `LOCALFM_*` (`_SNAPSHOT*`, `_HOME`, `_LOG`, `_OUTPUT`, `_UPDATE_SOURCE`, `_VIBE_MAP`) | `CHEESEFM_*`, no compatibility shim |
| MPRIS | `org.mpris.MediaPlayer2.localfm`, error names `…LocalFM.*`, track path `/org/localfm/track/` | `…cheesefm`, `…CheeseFM.*`, `/org/cheesefm/track/` |
| Vibe TLS | `CN=LocalFM vibe`, `TargetHost = "localfm-vibe"` | `CheeseFM vibe`, `cheesefm-vibe` (the certificate is pinned by fingerprint, so the name is not checked) |
| UPnP description, Android log tag, user-visible strings | `LocalFM` | `CheeseFM` |
| Update/repo URL | `github.com/LPeter1997/LocalFM` | `github.com/CheeseSolutions/CheeseFM` (old installs follow the transfer redirect) |
| Linux install paths | `/usr/lib/localfm`, `/usr/bin/localfm`, `/opt/LocalFM`, `share/licenses/localfm`, `/app/lib/localfm` | `cheesefm` / `CheeseFM` |
| Docs, README, CI, `.claude/skills/ui-review`, test temp names | `LocalFM` / `localfm` | `CheeseFM` / `cheesefm` |
| Schema comment in `0001_initial.sql` | `LocalFM knowledge base` | `CheeseFM`: migrations are tracked by `PRAGMA user_version`, not by checksum |

## Needs a choice (compatibility or identity)
| # | Item | Old | Recommendation |
|---|---|---|---|
| R1 | Velopack `packId` | `LocalFM` | **Keep `LocalFM`**. It is the update identity of the released builds; only `--packTitle` becomes `CheeseFM`. |
| R2 | Data folder | `LocalApplicationData/LocalFM` (`~/.local/share/LocalFM`) | **Go straight to `CheeseHub/CheeseFM`** and move the old folder once (config-paths standard). This skips a second move in P4. |
| R3 | Linux package name (deb, rpm, AUR) | `localfm` | **`cheesefm`** with `replaces`/`conflicts: localfm` |
| R4 | Desktop/Flatpak/metainfo app id | `io.github.LPeter1997.LocalFM` | Separate checklist item; **fold it into this commit** so the same files are not touched twice |
| R5 | Android `ApplicationId` (not released) | `io.github.lpeter1997.localfm` | `io.github.cheesesolutions.cheesefm` |
| R6 | webOS app id (not released) | `org.localfm.tv`, plus `clientName` in `app.js` | `io.github.cheesesolutions.cheesefm.tv` |
| R7 | winget id | `LPeter1997.LocalFM` | `CheeseSolutions.CheeseFM`, if the first manifest was never submitted |
| R8 | Knowledge-base export extension | `.localfm-kb` | `.cheesefm-kb`; the importer still accepts `.localfm-kb` |
| R9 | macOS notary keychain profile | `localfm-notary` | `cheesefm-notary`; the profile must be re-created on the signing Mac |

## Result (2026-12-05)
Commit `d3597bd` on `hub/rename-cheesefm` in `../localfm` (not pushed). Release build passes. Its only warning, xUnit1031 in `SoundTests.cs`, was already there and is fixed in P2. All 8 test projects pass. The app launches, and a LocalFM data folder moves on the next start.

`LocalFM` is still left in these places on purpose:
- **R1, packId:** `--packId LocalFM`, and the file names vpk derives from it: `LocalFM-<rid>-Setup.exe`, `-Portable.zip`, `.nupkg`, `.AppImage`, `/var/tmp/velopack/LocalFM`, and the Windows install folder `%LOCALAPPDATA%\LocalFM`. Public download names therefore still say LocalFM. Renaming the installer files after the build is a P3 option for the `cheese` tool.
- **R2, data move:** `AppInfo.Legacy.Name`. Only the data entries move, one by one, because on Windows the old folder is also Velopack's install folder.
- **R3, packages:** `replaces`/`conflicts: localfm` in nfpm, and `conflicts`/`replaces` in the AUR PKGBUILD.
- **R4, app id:** `<replaces><id>io.github.LPeter1997.LocalFM</id>` in the metainfo. `AppInfo.Legacy.AppId` removes the old AppImage launcher entry so the menu shows only one.
- **R8, knowledge base:** `KnowledgeBundle.LegacyFormat` (the `format` field inside exports) and the `*.localfm-kb` picker pattern. Old `localfm-kb:` placeholder paths in libraries stay as they are, because they are keyed by file id and harmless.

Still to verify before the first CheeseFM release: a Velopack update from v0.2.0 to the renamed build on Windows, Linux and macOS. The main executable name changes from `LocalFM` to `CheeseFM`, and that is untested here.
