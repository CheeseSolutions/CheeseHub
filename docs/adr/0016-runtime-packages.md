# 0016 — Runtime packages (P4): what they hold, where it comes from, in what order
**Status:** Accepted (2026-12-09)

## Context
P4 moves the code the apps copy between them into hub packages (`docs/standards/updater.md`, `theming.md`,
`config-paths.md` already name them). A survey of the three apps (2026-12-09, Avalonia 12.2.1, net11.0):

- **Updater:** three copies. CheeseGit `Services/Updates.cs` + `UpdaterViewModel` is the reference; CheeseFM's is a
  near-copy, split so the shared UI project (Android too) has no Velopack reference, with an `IUpdaterHost` for app
  hooks (pause music, resume after restart); CheeseCAD's is a 66-line stopgap, UI built in code. All three run
  `SetAutoApplyOnStartup(false)`, choose the channel by `-nightly` suffix and read `<APP>_UPDATE_SOURCE`. Banner wording
  differs: CheeseGit "Update now / On exit", CheeseFM and CheeseCAD "Restart now / When I quit".
- **Theme:** CheeseGit has palettes in C# (`ThemeManager`, Dark/Light/High contrast, Fluent key aliases, animated
  switch); CheeseFM is dark-only with hard-coded brushes and a dynamic album accent; CheeseCAD has ~70 hard-coded
  colours in code and no AXAML.
- **Icons:** CheeseGit ~30 glyphs on a 16×16 grid, CheeseFM ~45 on 24×24 (both with an `Icon` control, diverged),
  CheeseCAD its own layered 24×24 set drawn in code. No icon package anywhere.
- **Platform:** the paths disagree (CheeseGit roaming `CheeseGit`, CheeseFM local `CheeseHub/CheeseFM`, CheeseCAD
  lowercase `cheesecad` on Linux). Settings: CheeseGit and CheeseCAD JSON files, CheeseFM SQLite key/value. Logging:
  only CheeseFM has a real log (`Log` + `LogFile`: one file per run, keep 10, 8 MB cap, Android to logcat).
- **Controls:** `MarkdownView` (CheeseGit, copied into CheeseFM), `Icon`, Linux `DesktopEntry` (AppImage menu entry,
  in CheeseGit and CheeseFM), custom window frames in all three, CheeseGit's dialogs, problem report and window
  placement.

## Decision

### Packages
All live in the hub's `src/`, are tested in its CI and ship in lockstep with the SDK and the tool (one hub version).

| Package | Depends on | Holds | Taken from |
|---|---|---|---|
| `CheeseSolutions.Platform` | — | `AppPaths` (config/data/cache/logs per `config-paths.md`, `CHEESEHUB_HOME`/`<NAME>_HOME`, one-time move from an old folder), `JsonSettingsStore<T>` (source-gen, atomic write, `version`), logging (D27), Linux `DesktopEntry` | CheeseFM `AppPaths`, `Log`, `LogFile`; CheeseGit `SettingsStore`, `DesktopEntry` |
| `CheeseSolutions.Updater` | — | UI-free core: `UpdateMode`, `IUpdateService`, `AvailableUpdate`, release source and version compare, `ReleaseNoticeService` (distro builds), skip / pending "What's new" state behind an `IUpdateState` the app stores, the "Nightly builds" setting logic (decided 2026-12-07) | CheeseGit `Updates.cs`, CheeseFM's split |
| `CheeseSolutions.Updater.Velopack` | Updater, Velopack | `VelopackUpdateService`, `CheeseUpdates` (startup hooks with apply-on-startup off, `Create`), `<APP>_UPDATE_SOURCE` | the same code from all three |
| `CheeseSolutions.Theme` | — | `theme/tokens.json` generated into C# constants: neutrals, the suite accents, semantic colours (warning distinct from every accent), type, radius, spacing | CheeseGit palettes; CheeseFM and CheeseCAD seeds |
| `CheeseSolutions.Avalonia` | Theme, Updater, Avalonia | Theme: palette resources, Dark/Light/High contrast switch, Fluent aliases, accent override (dynamic accent mode). Shared icon set (24×24 stroked, Lucide-based, ISC) + `Icon` control. Controls: update banner and What's new, `MarkdownView`, window chrome / caption buttons, `WindowPlacement` | CheeseGit `ThemeManager`, `Icon`, `MarkdownView`, `WindowPlacement`; CheeseFM `AccentTheme`, `WindowChrome` |

- The updater core and Platform have no Avalonia or Velopack reference, so CheeseFM's Android head and a future
  non-Avalonia app (RiffRind) can use them.
- App hooks (CheeseFM pauses playback before a restart, CheeseCAD asks to save) are an interface the app implements,
  not app code in the package.
- Logging: `Microsoft.Extensions.Logging` for the API, Serilog.Sinks.File (through Serilog.Extensions.Logging) for the
  rolling file log (D27, `work/spikes/logging-size.md`: +1.36 MB on CheeseGit AOT, no AOT warnings). CheeseGit's
  linux-x64 size budget goes from 60 to 64 MB with it.
- CheeseFM keeps its settings in SQLite; only `AppPaths`, logging and the updater state move.
- Domain colours, CAD glyphs, the problem report and dialogs stay in the apps for now; CheeseGit's problem report and
  CheeseCAD's title bar and shortcut system may follow later as separate steps.

### Order
Each step: hub code + tests, a hub preview on nuget.org, then one PR per app, then the hub release.
1. **Platform + Updater + Updater.Velopack**. Apps keep their own banners for now but call the shared service; the
   three copies of the logic go. Paths move to `CheeseHub/<App>` with the one-time move (CheeseGit config, CheeseCAD
   config and recovery).
2. **Theme + `tokens.json`** with the suite accent palette and a contrast check in hub CI.
3. **CheeseSolutions.Avalonia**: theme resources, icon set, update banner, shared controls. Apps drop their own
   banner, palettes and the copied controls; CheeseFM gets its new in-app brand mark (the app icon instead of the
   note glyph); CheeseCAD's colours become tokens.

## Consequences
- The banner wording is set once for the suite: "Restart now" / "When I quit" (D26). CheeseGit changes its labels.
- CheeseGit's 16×16 glyphs are redrawn on the 24×24 grid with the shared set.
- `distroProperties` gets one suite switch (`CheeseUpdater=false` → `NO_UPDATER` and assembly metadata) instead of one
  per app (ADR 0014). The SDK pins the runtime packages to its own version in the baseline.
- `<NAME>_HOME` means a root with `config/`, `data/`, `cache/` (config-paths.md), so CheeseFM's `CHEESEFM_HOME` (until
  now the data folder itself) moves its data one level down; noted in CheeseFM's PR.
- Hub CI grows: unit tests for paths, settings, version compare and channel logic; headless Avalonia tests for the
  controls.
