# Assessment: CheeseCAD

| | |
|---|---|
| App | CheeseCAD, parametric CAD |
| Local path | `C:\Work\personal\CheeseCAD` |
| Remote | Codeberg `ssh://git@codeberg.org/LPeter1997/CheeseCAD.git` |
| Date | 2026-12-04 |
| Assessor | Claude (P0 hub bootstrap) |

**Summary:** Early-stage (milestones M0–M6 towards v0.1) with a good layered architecture, ADRs, CPM and xUnit v3/MTP. It has no release pipeline, updater, versioning or icon, and its theme is hard-coded C# colours spread across files. AOT is not feasible because of Roslyn scripting.

| Area | Current state | Target | Gap |
|---|---|---|---|
| Name/branding | CheeseCAD; title-bar logo is the 🧀 emoji | [naming-branding](../../docs/standards/naming-branding.md) | OK (logo Major) |
| License | LGPL-2.1-or-later; SPDX headers in 2 of 103 files; `docs/adr/0006-licensing.md` forbids GPL deps | GPL-3.0-or-later; update ADR 0006 ([licensing](../../docs/standards/licensing.md)) | Blocker |
| Remote/org | Codeberg | `github.com/CheeseSolutions/CheeseCAD` | Blocker |
| App id | `io.github.cheesecad.CheeseCAD` (org not controlled) | `io.github.CheeseSolutions.CheeseCAD` | Blocker (cheap now, nothing shipped) |
| Platforms | Linux (Fedora) + Windows; **no macOS** native build | Linux/Windows/macOS | Major |
| Tech stack | net10.0, `LangVersion latest`, Avalonia 12.2.1, AvaloniaEdit 12.0.0, Silk.NET.OpenGL 2.23.0, Roslyn 5.12.0; native C++23 OCCT 7.9.3 + PlaneGCS shims | net11.0, C# 15 | Major |
| AOT | none; publish is self-contained, not single-file | AOT where plausible → **exception**: R2R self-contained (Roslyn) | Major (exception) |
| Binary size | native libs 20 MB (`cheese_occt` 19.5 MB); no budget | budget in `cheese.json` | Minor |
| CPM / Directory.Build.props | CPM yes; props: net10, nullable, TWAE, `AllowUnsafeBlocks`, `CheeseNativeDir`; `global.json` with MTP runner | CheeseSolutions.Sdk + baseline import | Minor |
| Layering / headless API | Kernel/Sketch → Model → Scripting/Api; Rendering; App; Cli (`cheese`: info/export/set) | `<App>.Core` naming; Model/Api are the headless API | Minor (naming only) |
| Repo layout | root slnx, `src/ tests/ native/ examples/ packaging/ docs/`; stray `TestResults/` | standard layout ([repo-layout](../../docs/standards/repo-layout.md)) | Minor |
| Coding conventions | no .editorconfig, no analyzers; nullable + TWAE | suite .editorconfig + enforcement ([coding](../../docs/standards/coding.md)) | Major |
| Tests | xunit.v3 4.0.3 on MTP, plain Assert; no Rendering/Cli tests; App.Tests covers ScriptServices only; no headless UI | xUnit v3 MTP + Avalonia.Headless where UI is testable ([testing](../../docs/standards/testing.md)) | Minor |
| Theme | no axaml; colours in `Panels.cs` (`Ui`), `Ribbon.cs`, `TitleBar.cs`, `SketchMode.cs`, `MeasureTool.cs`, `ScriptEditor.cs`, `ViewCube.cs`, `SceneRenderer.cs`; accent #5AAAFF | tokens via `CheeseSolutions.Theme` C# API; amber accent ([theming](../../docs/standards/theming.md)) | Major |
| Icon | `packaging/linux/cheesecad.svg` placeholder cheese wedge (#f7d774/#e9b93c/#c9952a/#e3bf55); no .ico/.icns/png | designed master `packaging/icon/icon.svg` ([icons-branding](../../docs/standards/icons-branding.md)) | Major (design gate) |
| README | build/run/test for Fedora and Windows, key/mouse reference, packaging notes; no badges, screenshots or install | standard skeleton ([readme](../../docs/standards/readme.md)) | Major |
| Auto-updater | none | `CheeseSolutions.Updater` ([updater](../../docs/standards/updater.md)) | Major |
| CI | `ci.yml`: Fedora container + Windows build/test/examples; vcpkg cache; never run (Codeberg) | reusable workflows on 3 OSes + nightly ([ci](../../docs/standards/ci.md)) | Major |
| Release/packaging | `packaging/appimage/build-appimage.sh` (bundles with ldd), Flatpak manifest (`FILL_ME_IN` sha), `.desktop`, `mime.xml`; no Windows or macOS packaging | `cheese package`, all formats ([packaging-distribution](../../docs/standards/packaging-distribution.md)) | Major |
| Changelog/versioning | none; no `<Version>`, no tags | fragments + SemVer ([versioning-changelog](../../docs/standards/versioning-changelog.md)) | Major |
| Config location | `$XDG_CONFIG_HOME/cheesecad/settings.json`, `%APPDATA%\CheeseCAD`; recovery in `~/.local/share/cheesecad/recovery`; `CHEESECAD_X11` | `<config>/CheeseHub/CheeseCAD` ([config-paths](../../docs/standards/config-paths.md)) | Minor |
| Custom extensions / identifiers | `*.cheese` (zip, `application/x-cheesecad`, `"format":"cheesecad"`); CLI binary `cheese`; vcpkg name `cheesecad-native` | `.cheesecad` proposed (`.cheese` is too generic for the suite); CLI `cheesecad` proposed | Major (decide before the first release) |
| Docs | ARCHITECTURE, ROADMAP, ADR 0001–0007; no macOS instructions | README dev section per OS | Minor |
| AI docs | none | CLAUDE.md + cheesehub plugin ([docs-and-ai](../../docs/standards/docs-and-ai.md)) | Major |
| Metadata | no Authors/Company; desktop file `StartupWMClass=CheeseCAD` | SDK metadata; WM class = app id | Minor |

## Immediate actions (identity, do first)
1. Move the repo to `github.com/CheeseSolutions/CheeseCAD`; drop Codeberg.
2. Relicense LGPL-2.1+ → GPL-3.0-or-later; rewrite ADR 0006 (deps must be GPL-3-compatible: OCCT LGPL-2.1 + exception and PlaneGCS LGPL-2.1+ both are).
3. App id → `io.github.CheeseSolutions.CheeseCAD`.
4. **Decided 2026-12-04:** `.cheese` → `.cheesecad`. Still proposed (needs approval): CLI name `cheese` → `cheesecad`, which also avoids clashing with the suite's `dotnet cheese` tool. No releases yet, so it is cheap now.

## Migration backlog
- [ ] global.json 11.0.100, CheeseSolutions.Sdk, .editorconfig
- [ ] CLAUDE.md
- [ ] Centralise colours into one theme class, then move to `CheeseSolutions.Theme` tokens
- [ ] Icon design (design-icon skill) → master SVG; replace the 🧀 emoji logo
- [ ] Version + changelog fragments
- [ ] `cheese.json` with prebuild hooks for the native build (cmake on Linux/macOS, `build.ps1` on Windows)
- [ ] macOS native build (OCCT via Homebrew or vcpkg)
- [ ] Release pipeline: R2R self-contained, AppImage/deb/rpm/Flatpak/Setup/zip/pkg/dmg; MIME + file association on every OS
- [ ] Updater integration
- [ ] README to the standard with screenshots

## Documented exceptions to propose
- **AOT:** not possible (Roslyn scripting, `Microsoft.CodeAnalysis.CSharp.Scripting`). Use self-contained ReadyToRun and trim where safe.
- **Binary size:** larger budget (OCCT ~20 MB + Roslyn).
- **Native toolchain:** C++23/CMake/vcpkg prerequisites.

## Risks
- macOS OCCT build effort is unknown.
- The Roslyn-in-app size makes the "small binaries" goal hard; measure first.
- The CI workflow has never run, so expect a first-run fix-up.
