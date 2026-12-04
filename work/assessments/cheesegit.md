# Assessment: CheeseGit

| | |
|---|---|
| App | CheeseGit (reference app) |
| Local path | `C:\Work\personal\CheeseGit` |
| Remote | GitHub, personal account `LPeter1997/CheeseGit` |
| Date | 2026-12-04 |
| Assessor | Claude (P0 hub bootstrap) |

**Summary:** This is the most complete app in the suite: AOT, a size budget, a Velopack updater, 6-RID packaging and headless UI tests. The gaps are structural: code under `src/`, no CPM, no global.json, no .editorconfig, mixed xUnit versions, MIT license, manual release notes, and the old org/app id.

| Area | Current state | Target | Gap |
|---|---|---|---|
| Name/branding | CheeseGit | [naming-branding](../../docs/standards/naming-branding.md) | OK |
| License | MIT, "Copyright (c) 2026 LPeter1997"; AppStream metadata CC0-1.0 | GPL-3.0-or-later + DCO ([licensing](../../docs/standards/licensing.md)) | Blocker |
| Remote/org | `github.com/LPeter1997/CheeseGit` | `github.com/CheeseSolutions/CheeseGit` (transfer, so GitHub redirects keep working) | Blocker |
| App id | `io.github.LPeter1997.CheeseGit`, winget `LPeter1997.CheeseGit`, vpk packId `CheeseGit` | `io.github.CheeseSolutions.CheeseGit`, winget `CheeseSolutions.CheeseGit`; **keep packId `CheeseGit`** | Major |
| Platforms | linux-x64/arm64, win-x64/arm64, osx-arm64/x64 | Linux/Windows/macOS ([requirements](../../docs/standards/requirements.md)) | OK |
| Tech stack | .NET 10 (`net10.0`), `LangVersion=latest`, Avalonia 12.1.4 | net11.0, C# 15 default (no LangVersion) | Major |
| AOT | `PublishAot`, `StripSymbols`; Core/Fixtures `IsAotCompatible`; trim/AOT warnings are errors | AOT where plausible | OK |
| Binary size | `src/size-budget.txt` linux-x64 60 MB; publish 55.5 MB, AppImage 26.5 MB, deb 21.7 MB | budget in `cheese.json`, enforced by `cheese publish` | Minor |
| CPM / Directory.Build.props | `src/Directory.Build.props` (net10, nullable, TWAE); `Directory.Build.targets` ILCompiler 10.0.14 pin; **no CPM**, versions inline in each csproj | CheeseSolutions.Sdk + CPM importing the package baseline | Major |
| Layering / headless API | `CheeseGit.Core` (domain, AOT), `.Cli` (`cheesegit-core`), `.App`, `.Fixtures`, `.IconGen` | `<App>.Core` / `.App` / `.Cli` ([repo-layout](../../docs/standards/repo-layout.md)) | OK |
| Repo layout | slnx and all code in `src/`; stale `dotnet/` bin/obj folder; no global.json | slnx at root, `src/ tests/ tools/ packaging/ docs/ work/ changes/` | Major |
| Coding conventions | no .editorconfig, no analyzers, no `dotnet format`; style (file-scoped ns, `this.`) only in CLAUDE.md | suite .editorconfig, EnforceCodeStyleInBuild, `dotnet format` in CI ([coding](../../docs/standards/coding.md)) | Major |
| Tests | Core.Tests **xunit 2.9.3**, App.Tests **xunit.v3 3.2.2** + Avalonia.Headless.XUnit; hand-written fakes; `test-matrix.sh` git profiles | xUnit v3 on MTP everywhere ([testing](../../docs/standards/testing.md)) | Major |
| Theme | `src/CheeseGit.App/Theming/ThemeManager.cs` Light/Dark/HC palettes in code; accent #f59e0b; icons are `StreamGeometry` + `Controls/Icon.cs` | source of the suite tokens; consume `CheeseSolutions.Theme.Avalonia` ([theming](../../docs/standards/theming.md)) | Minor (donor) |
| Icon | `Assets/icon.png`, permanent; IconGen makes .ico/.icns | master `packaging/icon/icon.svg` + SDK IconGen ([icons-branding](../../docs/standards/icons-branding.md)) | Minor (needs an SVG master) |
| README | exists, own format | standard skeleton: icon, name, subtitle, badges, description, screenshots, install with latest-release link, dev guide, contributing, license ([readme](../../docs/standards/readme.md)) | Major |
| Auto-updater | Velopack 1.2.161 GithubSource, InApp/NoticeOnly/None, `CHEESEGIT_UPDATE_SOURCE`, `NO_UPDATER` | `CheeseSolutions.Updater` + nightly channel ([updater](../../docs/standards/updater.md)) | Minor (donor) |
| CI | `ci.yml` (test on 3 OSes, AOT size job), `release.yml` manual | thin wrappers over reusable workflows, nightly ([ci](../../docs/standards/ci.md)) | Major |
| Release/packaging | `src/package.sh`/`.ps1`, nfpm deb/rpm, AppImage, Flatpak/AUR/winget templates + `fill.sh`; optional signing | `cheese package`; Flathub, apt/dnf repo, Homebrew ([packaging-distribution](../../docs/standards/packaging-distribution.md)) | Minor (donor) |
| Changelog/versioning | no CHANGELOG; manual base64 notes; `<Version>0.1.0</Version>` overridden by the workflow; last release > 0.6.2 | fragments + Keep a Changelog, SemVer, nightly prereleases ([versioning-changelog](../../docs/standards/versioning-changelog.md)) | Major |
| Config location | `ApplicationData/CheeseGit/settings.json`; `CHEESEGIT_CONFIG_DIR`; migrates the old Tauri `com.cheesegit.desktop` state | `<config>/CheeseHub/CheeseGit` + one-time move ([config-paths](../../docs/standards/config-paths.md)) | Minor |
| Custom extensions / identifiers | env vars `CHEESEGIT_*` (CONFIG_DIR, UPDATE_SOURCE, SNAPSHOT*, TEST_PROFILE); CLI `cheesegit-core` | keep (already cheese-branded) | OK |
| Docs | `docs/` architecture, features, testing, performance, release, roadmap; build steps for every platform in CLAUDE.md | README dev section + `docs/guides` | Minor |
| AI docs | thorough CLAUDE.md (commands, rules, snapshot mode); git rule "work on `rewrite`" | short permanent CLAUDE.md + cheesehub plugin ([docs-and-ai](../../docs/standards/docs-and-ai.md)) | Minor |
| Metadata | Authors "Peter Lenkefi" in vpk/nfpm; desktop + metainfo present | Authors/Company/RepositoryUrl from the SDK | Minor |

## Immediate actions (identity, do first)
1. Transfer the repo to CheeseSolutions, and confirm `api.github.com/repos/LPeter1997/CheeseGit/releases/latest` still redirects for older installs.
2. Relicense to GPL-3.0-or-later (sole author) and add DCO.
3. Change the app id, winget id and Flatpak/metainfo ids to `io.github.CheeseSolutions.CheeseGit`; keep the Velopack packId.
4. Point the updater's GitHub source at the org repo.

## Migration backlog
- [ ] Move slnx and projects from `src/` to the root layout; delete `dotnet/`
- [ ] global.json (11.0.100), CPM, CheeseSolutions.Sdk
- [ ] Core.Tests → xunit.v3 on MTP
- [ ] .editorconfig and fix the violations
- [ ] Extract ThemeManager palettes, Icon, Updates, ProblemReport, WindowPlacement and Snapshot mode into hub packages, then consume them back
- [ ] Adopt `cheese` for packaging, size budget and release; remove `package.*`, `fill.sh`, `check-size.sh`
- [ ] Changelog fragments + nightly
- [ ] README to the standard; SVG icon master
- [ ] TUnit spike on Core.Tests (side task)

## Documented exceptions to propose
- None needed. Possibly the accent HC variant (#fbbf24), which comes from the token set anyway.

## Risks
- The repo transfer or app id change could break update checks or Flatpak/AUR identity for existing users. Mitigation: transfer, don't recreate; keep the packId.
- Layout move churn will conflict with open branches (`rewrite`). Merge them first.
- Avalonia 12 or Velopack on net11 not yet verified (pilot).
