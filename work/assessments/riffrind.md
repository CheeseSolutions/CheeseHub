# Assessment: FretBuzz → RiffRind

> **On hold (2026-12-04):** all RiffRind work is postponed until the user is at their main work PC. Do not start any item here, including the rename, until the user resumes it.

| | |
|---|---|
| App | Fretbuzz (code spelling), being rebranded as **RiffRind**: guitar amp/effects rig and a learning game in the style of Rocksmith |
| Local path | `C:\Work\personal\fretbuzz` |
| Remote | Codeberg `ssh://git@codeberg.org/LPeter1997/fretbuzz.git` |
| Date | 2026-12-04 |
| Assessor | Claude (P0 hub bootstrap); the app was not run (no guitar attached) |

**Summary:** A large, well-architected codebase: 48 src projects, 18 test projects and 24 ADRs. It is **not Avalonia** (its UI is SDL3 + OpenGL immediate-mode). It has no packaging, updater, icon, README or release pipeline. The rename is big but mechanical: 3,346 occurrences in 730 files.

| Area | Current state | Target | Gap |
|---|---|---|---|
| Name/branding | Fretbuzz | RiffRind ([naming-branding](../../docs/standards/naming-branding.md)) | Blocker |
| License | MIT, "Peter Lenkefi and Fretbuzz contributors"; `PackageLicenseExpression MIT` | GPL-3.0-or-later for the app; **Sdk MIT or LGPL-3.0 + a plugin exception** ([licensing](../../docs/standards/licensing.md)) | Blocker |
| Remote/org | Codeberg; host URL `https://codeberg.org/fretbuzz` | `github.com/CheeseSolutions/RiffRind` | Blocker |
| App id | none; exe `fretbuzz` | `io.github.CheeseSolutions.RiffRind`, exe `riffrind` | Blocker |
| Platforms | Linux (PipeWire/JACK) and Windows (WASAPI/ASIO); **macOS CoreAudio is a stub** | Linux/Windows/macOS | Major (exception for now) |
| Tech stack | net10.0, `LangVersion latest`, SDL3-CS, Silk.NET.OpenGL 2.22.0, StbTrueTypeSharp, AlphaTab 1.9.0 | net11.0, C# 15 | Major |
| AOT | engine only (`Fretbuzz.Audio.Engine.Native`, `NativeLib=Shared`, `fretbuzz_engine`); the app is CoreCLR for C# plugins | **exception**: the app stays JIT | Minor (exception) |
| Binary size | not measured | budget in `cheese.json` | Minor |
| CPM / Directory.Build.props | CPM ✅; props: TWAE, `AnalysisLevel latest`, InvariantGlobalization, Authors "Fretbuzz contributors"; targets pin ILCompiler 10.0.15 + engine copy; `NuGet.Config` nuget.org only | CheeseSolutions.Sdk (keep the engine targets locally) | Minor |
| Layering / headless API | Music → Songs → Charts → Play/Learn; Dsp → Audio.Engine.*; Devices.*; Render → Ui → Views → AppCore → App; Probe/Bench tools | `AppCore` is the headless API; fine | OK |
| Repo layout | root slnx; `src/` (48 flat), `tests/`, `tools/`, `spikes/`, `samples/`, `templates/`, `third_party/`, `scripts/`; stray `imgui.ini` | standard; `spikes/` → `work/` or archive ([repo-layout](../../docs/standards/repo-layout.md)) | Minor |
| Coding conventions | **.editorconfig present** (the suite base), TWAE, AnalysisLevel latest, custom analyzer FB0001 (audio-thread allocations); `docs/code-quality.md` | suite .editorconfig (derived from this) ([coding](../../docs/standards/coding.md)) | OK |
| Tests | xunit 2.9.3 across 18 projects (`tests/Directory.Build.props`); synthesized audio (`Signals.cs`); `FakeEngine`; opt-in env-gated tests | xUnit v3 MTP ([testing](../../docs/standards/testing.md)) | Major |
| Theme | `src/Fretbuzz.Ui/Theme.cs` (`record Theme`, Vector4), accent ≈ #5C9EFA; `Views/ViewColors.cs`; Noto fonts | `CheeseSolutions.Theme` C# tokens (UI-agnostic) ([theming](../../docs/standards/theming.md)) | Major |
| Icon | **none** | designed master SVG ([icons-branding](../../docs/standards/icons-branding.md)) | Major (design gate) |
| README | **none** | standard skeleton ([readme](../../docs/standards/readme.md)) | Blocker |
| Auto-updater | none | `CheeseSolutions.Updater` core; the banner is drawn in the SDL UI ([updater](../../docs/standards/updater.md)) | Major |
| CI | `ci.yml` 3-OS build/test + publish-engine; never ran (Codeberg) | reusable workflows ([ci](../../docs/standards/ci.md)) | Major |
| Release/packaging | none | `cheese package`, all formats ([packaging-distribution](../../docs/standards/packaging-distribution.md)) | Major |
| Changelog/versioning | none; host version hard-coded "0.6" (`HostStrings.cs`); Sdk 0.1.0 | fragments + SemVer; the host version comes from the assembly ([versioning-changelog](../../docs/standards/versioning-changelog.md)) | Major |
| Config location | `ApplicationData/fretbuzz` (machine.json, profiles, tones, models, irs, plugins, takes…); `~/Music/Fretbuzz`; `--config` | `<config>/CheeseHub/RiffRind`; `~/Music/RiffRind` ([config-paths](../../docs/standards/config-paths.md)) | Major (part of the rename) |
| Custom extensions / identifiers | `.fretbuzz.json`, `fb_*` C ABI (83), `FB0001`, `FRETBUZZ_*` (12), PipeWire/JACK names, Win32 class | renamed (see inventory) | Blocker |
| Docs | PLAN.md, 24 ADRs, 8 spike reports, milestone docs; run/test notes in M1/M3 docs (stale path) | permanent `docs/` + transient `work/`; per-OS dev guide in README | Major |
| AI docs | CLAUDE.md 74 KB, mostly milestone status | short permanent CLAUDE.md; status → `work/` ([docs-and-ai](../../docs/standards/docs-and-ai.md)) | Major |
| Metadata | Authors "Fretbuzz contributors"; no app id, desktop file or plist | SDK metadata + packaging | Major |

## Rebranding surface inventory
| Category | Count | Examples / paths | New value |
|---|---|---|---|
| Namespace declarations | 564 | `namespace Fretbuzz.*` | `RiffRind.*` |
| `using Fretbuzz.*` | 1,320 | everywhere | `using RiffRind.*` |
| Projects/folders | 66 + slnx | `src/Fretbuzz.*`, `Fretbuzz.slnx`, `samples/Fretbuzz.SamplePlugins` | `RiffRind.*` |
| Assembly/package names | 4 | exe `fretbuzz`, native `fretbuzz_engine` (8 refs), `Fretbuzz.Sdk`, template `Fretbuzz.Plugin.Template` / `fretbuzz-plugin` | `riffrind`, `riffrind_engine`, `RiffRind.Sdk`, `RiffRind.Plugin.Template` / `riffrind-plugin` |
| C ABI prefix | 83 | `fb_*` exports | `rr_*` |
| Analyzer id | 16 | `FB0001` | `RR0001` |
| Tool names in docs | – | `fbprobe`, `fbbench` | `rrprobe`, `rrbench` |
| Env vars | 12 | `FRETBUZZ_{FIT,FRAME_STATS,GAPS,GUITARSET,GUI_TESTS,KEYS,NAM_REF_DIR,PALM,SCREENSHOT,STILLS,UPDATE_BASELINE,VSYNC}` | `RIFFRIND_*` |
| Config/data dirs | 5 | `AppPaths.cs:10`, `AppPaths.cs:44` (`~/Music/Fretbuzz`), `RocksmithKeys.cs:16`, `samples/install-plugin.sh:9`, `~/.cache/fretbuzz` | CheeseHub paths, `~/Music/RiffRind` |
| File extension | 1 | `.fretbuzz.json` (`Songs/Sync/AddedAudio.cs:50`) | `.riffrind.json` |
| Audio/window ids | ~7 | PipeWire `fretbuzz`/`fretbuzz-pw`; JACK `fretbuzz`, `fretbuzz-probe`, `fretbuzz-list`; `FretbuzzPluginWindow`; VST3 host name `Vst3.cs:309` | `riffrind*` |
| On-screen text | ~10 | `AppWindow.cs:40`, `MainMenuScreen.cs:27`, `Screens/Texts.cs:409`, lessons E4/T5, "Fretbuzz demo" charts, thread names | RiffRind |
| Host strings / URLs | 3 | `HostStrings.cs` Name/Vendor/URL `codeberg.org/fretbuzz`, version "0.6" | RiffRind / CheeseSolutions / GitHub URL / assembly version |
| Licence/authors | 2 | `LICENSE`, `Directory.Build.props` Authors | GPL-3.0; SDK metadata |
| Test temp folders | ~15 | `fretbuzz-tests-*` | `riffrind-tests-*` |
| Docs | ~60 files | CLAUDE.md, PLAN.md, ADRs, milestones | RiffRind (ADR history may keep the old name with a note) |

Totals: 3,346 occurrences in 730 files (Fretbuzz ×3179, fretbuzz ×123, FRETBUZZ ×44).

## Immediate actions (identity, do first)
1. **Single scripted rename commit** (git mv plus a case-preserving replace: Fretbuzz→RiffRind, fretbuzz→riffrind, FRETBUZZ→RIFFRIND, `fb_`→`rr_`, `FB0001`→`RR0001`), checked with build + test. Exclude `third_party/`.
2. Create the GitHub org repo and drop Codeberg.
3. License decision: app GPL-3.0-or-later with a plugin linking exception; `RiffRind.Sdk`, the plugin template and samples MIT (or LGPL-3.0).
4. **Legal review** of the Rocksmith import (below) before the repo goes public under the org.

## Migration backlog
- [ ] Split CLAUDE.md: permanent rules/architecture vs `work/status.md`
- [ ] README (none today)
- [ ] global.json 11.0.100, Sdk, xUnit v3 MTP across 18 projects
- [ ] Theme.cs → `CheeseSolutions.Theme` tokens
- [ ] Icon design
- [ ] `cheese.json` with a prebuild hook for `publish-engine.sh` (the AOT engine), gcc test plugins
- [ ] Packaging (AppImage/deb/rpm/Flatpak with PipeWire perms; Setup/zip); updater core + SDL banner
- [ ] Fragments, nightly; remove `imgui.ini`; archive `spikes/`

## Documented exceptions to propose
- **AOT:** the app stays on CoreCLR (C# plugins with collectible ALCs, hot reload); the engine is AOT.
- **UI framework:** SDL3/OpenGL immediate-mode instead of Avalonia (real-time rendering); consumes tokens only.
- **macOS:** CoreAudio backend not implemented; macOS builds deferred.
- **Real-time rules:** audio-thread analyzer RR0001 kept app-local (it may move to `CheeseSolutions.Analyzers` as opt-in).

## Risks
- **Rocksmith PSARC/SNG import with decryption keys (`rocksmith-keys.json`, `RocksmithKeys.cs`):** shipping or documenting circumvention of an encryption scheme may fall under DMCA §1201 / EU anti-circumvention rules even for user-owned content. Options: users supply keys themselves, the importer ships as a separate plugin, or it is removed. Needs a user decision before going public.
- **Plugin licensing:** under plain GPL, in-process C# plugins and CLAP/VST3 hosting can make third-party plugins derivative works. Mitigate with a plugin exception plus a permissively licensed SDK. CLAP (MIT) and the VST3 C API (BSD-3) are compatible.
- **Platform audio:** PipeWire/JACK/ASIO behaviour can't be covered in CI; tests rely on synthesized signals.
- The rename churn invalidates any open branches; merge them first.
