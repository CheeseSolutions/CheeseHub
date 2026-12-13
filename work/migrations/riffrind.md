# Migration checklist: FretBuzz → RiffRind

Assessment: [../assessments/riffrind.md](../assessments/riffrind.md). 🔐 = needs the user's approval.

## P1: Identity
Done on the app's `main` (2026-12-12, pushed to GitHub): `873845f` rename (`riffrind-rename.sh`),
`ab68891` AlphaTab test race (exposed by the rename's new test order), `67d7d3a` data locations, `03b62bc` license +
README + icon, `3e94a6c` parked patches. Build 0 warnings; all 18 test assemblies green (Detection skips GuitarSet
until `~/.cache/riffrind` exists; the documented allocation flake can still hit a full parallel run).
- [x] Branches: `seek-lag` fast-forwarded; `piano-working` parked as renamed patches (`work/parked/piano-working/`)
- [x] Final pre-rename `main` (`cfef868`) pushed to Codeberg
- [x] Scripted rename commit (`riffrind-rename.sh`), build + test green
- [x] Data locations: `<AppData>/CheeseHub/RiffRind`, `~/Music/RiffRind`, one-time moves from the Fretbuzz folders
- [x] `HostStrings.cs`: RiffRind / CheeseSolutions / GitHub URL / assembly version
- [x] License: GPL-3.0-or-later + `PLUGIN-EXCEPTION.md`; Sdk, analyzer, template, samples MIT (D9)
- [x] Song import (D7): kept as is
- [x] App id `io.github.CheeseSolutions.RiffRind` (used from P3 packaging on; nothing carried an id before)
- [x] CONTRIBUTING (DCO), SECURITY.md, CODE_OF_CONDUCT
- [x] Icon in `packaging/icon/` (`icon.svg`, `icon-single-cut.svg`)
- [x] README to the standard skeleton
- [x] CLAUDE.md is already short (8.8 KB, history in `docs/history.md`); no `imgui.ini` left
- [x] 🔐 `CheeseSolutions/RiffRind` created **private** (squash only, delete head branches) and `main` pushed (2026-12-12); remote `codeberg` kept locally for the archive
- [ ] The user archives Codeberg `LPeter1997/fretbuzz`
- [ ] Branch protection (`cheese repo protect`): public repos only (GitHub Free), so when the repo goes public
- [x] `branding/riffrind/` removed from the hub (identical copies in the app's `packaging/icon/`)
- [ ] Later (P3): milestone docs (`docs/M*.md`, `cleanup-*.md`, `P*-*.md`) and `spikes/` → `work/` or archive

## First CI run (2026-12-12, run 49001280804, the old `ci.yml`, net10)
The first CI run the repo ever had (it never ran on Codeberg). Nothing here comes from the rename; all of it is
platform debt for P2/P3:
- **Linux:** build and all tests green; `publish-engine.sh` fails: the `10.0.15` ILCompiler pin in
  `Directory.Build.targets` (a Fedora CVE workaround) is older than the runner's runtime ("Overriding
  System.Private.CoreLib.dll with a newer version is not supported"). Goes away with net11 and the SDK.
- **Windows** (23 tests): every CLAP/VST3 host test ("Unable to load DLL" for the gcc-built C test plugins),
  `AppPathsTests.TypedPathsBecomeFullPaths` (Unix paths), two `EngineCoreTests` timing tests, `UiTests.A_frame_does_not_allocate`.
- **macOS** (13 tests): the VST3 host tests and one CLAP catalog test (test plugin bundles), Ctrl-based text editing and
  clipboard tests (macOS uses Cmd), `PluginBridgeTests.Futex_wakes_a_waiter_and_times_out` (timing).

## P2: SDK and conventions (PR #1, with P3)
- [x] global.json 11.0.100 + MTP, `CheeseSolutions.Sdk` 0.20.0, net11.0; `CheeseAppName` RiffRind; the ILCompiler 10.0.15 pin removed (it broke the engine publish on CI)
- [x] xunit v2 → xunit.v3 on MTP (`tests/Directory.Build.props`, 18 projects); `ITestOutputHelper` namespace, `GuitarSetFact` caller info, xUnit1051 tokens
- [x] Managed `.editorconfig` (RiffRind's own was minimal, not the suite's base as the assessment thought) + `dotnet format` (339 files), `.gitattributes`, `dco.yml`, community files
- [x] `cheese doctor --strict` clean; exceptions in `cheese.json`: `tfm` + `sdk-override:TargetFramework` (analyzer netstandard2.0), `sdk-override:PackageLicenseExpression` (MIT Sdk), `sdk-override:AnalysisLevel` (latest), `managed-file:nightly.yml` (build matrix)
- [ ] Own PR: `AnalysisLevel latest-recommended` (~300 findings: CA1051 ×123 public fields in interop/audio structs, CA1806 ×43 unchecked native returns, CA1720 ×42, ...)

## P3: Build tool and CI (PR #1)
- [x] App: self-contained ReadyToRun, WinExe; the NativeAOT engine built per RID inside the publish (`PublishNativeEngine`); .NET 11 names it `libriffrind_engine.so` (loader fixed)
- [x] Reusable CI: checks + tests on Linux and Windows (suite floors) + size; macOS out until CoreAudio
- [x] `rids` linux-x64, win-x64 (arm64 once public: GitHub's arm64 runners are free for public repos only); size budget linux-x64 140 MB (measured 124.7); win-x64 from CI
- [x] Packaging: `packaging/linux` (desktop, metainfo, nfpm); `cheese package -r linux-x64` checked locally (AppImage, deb, rpm, tar.gz, nupkg; AppImage runs the native engine)
- [x] THIRD-PARTY-NOTICES.md; SDL app metadata (Wayland app id / WM_CLASS)
- [x] `changes/` + fragments; nightly.yml + release.yml (winget-id none until P6)
- [ ] Windows test debt, skipped there with their numbers: `EngineCoreTests.A_chain_switch_dips_to_silence_instead_of_jumping`, `Song_is_mixed_after_the_guitar_and_publishes_its_clock`, `UiTests.A_frame_does_not_allocate`; the C test plugins on Windows (mingw) and macOS
- [x] PR #1 CI green (2026-12-12): checks, tests Linux + Windows, size linux-x64 + win-x64, dco. CI's first run also found a real one: a C# plugin's first block was counted as allocating (32 B of runtime one-time work on ubuntu-22.04); no longer counted
- [x] PR #1 merged (3d3b1af). First nightly failed: `vpk pack` needs `VelopackApp.Build().Run()` in a JIT app's Main → PR #2 (5785041, also win-x64 budget 140 MB; `no-changelog` label created in the repo)
- [x] Nightly v0.1.0-nightly.20261212 published (the release secrets do reach the private repo): AppImage, deb, rpm, tar.gz, Setup.exe, Portable.zip
- [x] That nightly's AppImage and Windows packages had a managed engine (in-process fallback): `PublishNativeEngine` restored and published in one MSBuild call, so on a fresh checkout the engine came out managed. PR #3 (798dc59): separate calls, and the target fails on a managed engine. Nightly v0.1.0-nightly.20261212.2 checked: the AppImage runs "native (isolated runtime)"; the Windows zip has the 3.7 MB native engine
- [x] Repo **public** (2026-12-12, user): GitHub Free shares org secrets with public repos only, so the release App's
  `RELEASE_APP_CLIENT_ID` / `RELEASE_APP_PRIVATE_KEY` needed it; App installed on RiffRind; `cheese repo protect` +
  secret scanning (`cheese repo check` clean)
- [x] First release **0.1.0** (2026-12-12, RiffRind#5): linux-x64 + win-x64; AppImage checked (native engine), Windows zip has the native engine
- [x] arm64 RIDs (linux-arm64 135.4 MB / budget 150, win-arm64 141.5 MB / 155) and hub 0.22.0 (matrix from `rids`,
  managed nightly.yml again): RiffRind#6 merged; the arm64 size checks are required

## P4: Runtime packages (PR #4)
- [x] Theme: grounds, controls, text, status, scrim from `CheeseSolutions.Theme`; accent = suite **red** (ADR 0024, hub 0.21.0); cream panel, gear, pedal/string/seat colours stay RiffRind domain tokens
- [x] `AppPaths` → `CheeseSolutions.Platform`: config / data / cache; tones, models, irs, plugins, themes → data, library/learn index/plugin scan/art/lesson take → cache (`FolderMove`, data first); none while `RIFFRIND_HOME`/`CHEESEHUB_HOME` is set
- [x] `CheeseSolutions.Updater`: `AppUpdates` + the main menu's update strip, What's new, Settings › Updates (state in `MachineSettings.Updates`); `RIFFRIND_CANNED_UPDATE` for screenshots
- [ ] Light and High-contrast variants (D10, 2026-12-12: first versions ship Dark only; the variants MUST come later): in progress on branch `theme-variants` (variants, Colours setting, own window frame; the game views next)
- [ ] App icon fills its canvas edge to edge (icons-branding.md, decided 2026-12-11): `packaging/icon/icon.svg` and `icon-single-cut.svg` still have a 79 px margin top and bottom (artwork 865 of 1024 high); scale ×1.184 about the centre (noticed by the user 2026-12-13)
- [ ] Deferred: `RR0001` in an opt-in `CheeseSolutions.Analyzers` (not needed for adoption)

## P5: Template
- [ ] `riffrind-plugin` template stays in-repo (plugin authors' template, not a suite app template)

## P6: Distribution
- [ ] ~~Flathub~~: not ours to do (Flathub bans AI-written manifests); the own Flatpak repo instead (ADR 0021)
- [x] Flatpak repo: template in RiffRind#7 (Wayland + X11 for plugin editors, PipeWire socket, home + media; the 0.1.0
  tarball run in the 26.08 runtime with these permissions draws and lists the host's PipeWire devices). Live with
  0.2.0 (flatpak run 49039008984, install check passed)
- [ ] AUR: `riffrind-bin` template in RiffRind#7; publishing waits for AUR registration (suite-wide)
- [x] apt/dnf repo: `riffrind` served since 2026-12-12 (0.1.0), 0.2.0 on 2026-12-13 (amd64 + arm64; container installs passed)
- [x] Release **0.2.0** (2026-12-13, RiffRind#8): first with linux-arm64 and win-arm64 (native aarch64/ARM64 engines checked), 30 assets
- [x] winget: templates + `winget-id` on in RiffRind#7; first version (0.2.0) submitted 2026-12-13 as microsoft/winget-pkgs#505287 (awaiting moderators)
  (docs/guides/winget.md); later releases then update it automatically
- [ ] macOS later (CoreAudio backend first)
