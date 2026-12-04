# Assessment: LocalFM (rename pending)

| | |
|---|---|
| App | LocalFM, local-first music player and music knowledge base |
| Local path | `C:\Work\personal\LocalFM` |
| Remote | Codeberg `ssh://git@codeberg.org/LPeter1997/LocalFM.git` (GitHub used only for CI and releases) |
| Date | 2026-12-04 |
| Assessor | Claude (P0 hub bootstrap) |

**Summary:** Technically close to CheeseGit, since it ported CheeseGit's pipeline, updater and IconGen and adds CPM and native FFmpeg. The **name is not cheese-related**, the license is MIT, there is no .editorconfig, tests are on xUnit v2, and nothing has been released, so renaming now costs nothing for users.

**Rename gate:** Proposed name **Fondue**, a shared pot that fits "Vibe together" listening with friends. Alternatives: Raclette, CheeseFM. The user decides, and the rename must happen before anything else.

| Area | Current state | Target | Gap |
|---|---|---|---|
| Name/branding | LocalFM, not cheese-related | cheese name ([naming-branding](../../docs/standards/naming-branding.md)) | Blocker |
| License | MIT, "Copyright (c) 2026 Peter Lenkefi"; bundles FFmpeg under LGPL-2.1+ | GPL-3.0-or-later (FFmpeg LGPL is compatible) ([licensing](../../docs/standards/licensing.md)) | Blocker |
| Remote/org | Codeberg | `github.com/CheeseSolutions/<NewName>` | Blocker |
| App id | `io.github.LPeter1997.LocalFM` (also macOS bundle id, WM_CLASS, MPRIS DesktopEntry), winget `LPeter1997.LocalFM`, packId `LocalFM`, MPRIS `org.mpris.MediaPlayer2.localfm` | `io.github.CheeseSolutions.<NewName>` | Blocker (nothing shipped) |
| Platforms | 6 RIDs (linux/win/osx × x64/arm64) | Linux/Windows/macOS | OK |
| Tech stack | net10.0, `LangVersion latest`, Avalonia 12.1.6, SQLite, FFmpeg 8.1.3 + miniaudio C shim | net11.0, C# 15 | Major |
| AOT | `PublishAot` on UI + CLIs; trim/AOT IL warnings are errors; ICU kept | AOT | OK |
| Binary size | `size-budget.txt`: linux-x64 60, win-x64 70, osx-arm64 60 MB; `check-size.sh` | budget in `cheese.json` | Minor |
| CPM / Directory.Build.props | CPM ✅; props set `IsAotCompatible`, `LocalFMAppId`, `RepoRoot`, `NativeOutDir`; targets pin ILCompiler 10.0.14; `global.json` 10.0.100 | CheeseSolutions.Sdk + baseline import | Minor |
| Layering / headless API | Core → Native → Playback/Library → Metadata/Ingest → App → Desktop/Vibe → UI; EngineCli/KineticCli/VibeCli harnesses | `<App>.Core` naming; `LocalFM.App` is effectively the headless API | Minor |
| Repo layout | root slnx; `src/ tests/ tools/ native/ packaging/ docs/`; scripts at root | standard ([repo-layout](../../docs/standards/repo-layout.md)) | Minor |
| Coding conventions | no .editorconfig or analyzers; `TreatWarningsAsErrors=false` (only nullable and trim warnings are errors) | suite .editorconfig, TWAE ([coding](../../docs/standards/coding.md)) | Major |
| Tests | 8 projects on **xunit 2.9.3** + Xunit.SkippableFact + coverlet; no Avalonia.Headless (UI checked via `LOCALFM_SNAPSHOT` + xvfb); fixtures generated with the ffmpeg CLI | xUnit v3 MTP (`Assert.Skip` replaces SkippableFact) ([testing](../../docs/standards/testing.md)) | Major |
| Theme | all in `src/LocalFM.UI/App.axaml`; accent #E0567A; `AccentTheme.cs` re-tints from album art; neutrals #111114… | tokens; accent exception for album tint with amber default ([theming](../../docs/standards/theming.md)) | Major |
| Icon | `Assets/icon.svg` → png, **work in progress** | designed master SVG after the rename ([icons-branding](../../docs/standards/icons-branding.md)) | Major (design gate) |
| README | build/test/run/publish, Windows prerequisites; own format | standard skeleton ([readme](../../docs/standards/readme.md)) | Major |
| Auto-updater | Velopack, ported from CheeseGit (`Updates/Updates.cs`), `LOCALFM_UPDATE_SOURCE`, `LocalFMUpdater=false` | `CheeseSolutions.Updater` ([updater](../../docs/standards/updater.md)) | Minor (duplicate code) |
| CI | `ci.yml` 3-OS test + AOT + size + snapshot artifact; reusable `ffmpeg.yml`; composite `actions/native` | reusable hub workflows + prebuild hook ([ci](../../docs/standards/ci.md)) | Major |
| Release/packaging | `release.yml` manual, 6 RIDs, Setup/zip/nupkg/pkg/dmg/AppImage/tar/deb/rpm; Flatpak/AUR/winget templates; optional signing | `cheese package` ([packaging-distribution](../../docs/standards/packaging-distribution.md)) | Minor |
| Changelog/versioning | none; base64 release notes; `0.1.0`; no tags | fragments + SemVer ([versioning-changelog](../../docs/standards/versioning-changelog.md)) | Major |
| Config location | `LOCALFM_HOME` or `LocalApplicationData/LocalFM` (library.db, images, thumbs, logs, cache); settings in a SQLite kv table | `<data>/CheeseHub/<NewName>` ([config-paths](../../docs/standards/config-paths.md)) | Minor |
| Custom extensions / identifiers | `*.localfm-kb`; env `LOCALFM_HOME`, `LOCALFM_LOG`, `LOCALFM_SNAPSHOT`, `LOCALFM_UPDATE_SOURCE`; `-p:LocalFMUpdater`; `localfm_native` lib; `/usr/lib/localfm` | renamed to the new name | Blocker (part of the rename) |
| Docs | `docs/release.md`, `docs/kinetic-lyrics.md` (transient hand-over) | permanent vs transient split | Minor |
| AI docs | no CLAUDE.md; `.claude/skills/ui-review` (screenshot review) | CLAUDE.md + plugin; ui-review may become a hub skill | Major |
| Metadata | Author Peter Lenkefi (nfpm); desktop `Categories=AudioVideo;Audio;Player;` | SDK metadata | Minor |

## Immediate actions (identity, do first)
1. **The user picks the name** (Fondue proposed).
2. One mechanical rename commit: namespaces, projects, slnx, `LocalFMAppId`, `.localfm-kb`, `LOCALFM_*`, `localfm_native`, the MPRIS bus name, install paths, packId and winget id.
3. Create the GitHub org repo and drop Codeberg.
4. Relicense to GPL-3.0-or-later and keep the FFmpeg LGPL notice.

## Migration backlog
- [ ] global.json 11.0.100, Sdk, .editorconfig, TWAE on
- [ ] xUnit v2 → v3 MTP; drop SkippableFact
- [ ] CLAUDE.md; move kinetic-lyrics notes to `work/`
- [ ] Theme to tokens with an accent exception
- [ ] Icon design under the new name
- [ ] Updater/AppPaths/Log replaced by hub packages
- [ ] `cheese.json` with an FFmpeg + native prebuild hook; adopt `cheese package`; remove the scripts
- [ ] Fragments, nightly, README

## Documented exceptions to propose
- **Accent:** dynamic album-art tint (amber default and fallback).
- **Native prerequisites:** FFmpeg (LGPL audio-only build) + CMake; Windows needs MSYS2.
- **Globalization:** ICU kept (invariant mode off) for metadata collation.

## Risks
- Settings stored in SQLite kv, not JSON: the shared settings package must not force JSON.
- The FFmpeg build is slow in CI; keep the cache key on `build.sh`.
- The rename touches the MPRIS/DBus name, so verify desktop integration after.
