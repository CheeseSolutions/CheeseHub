# P5 plan: `dotnet new cheese-app` (draft, for the user's approval)

Status: answered by the user (2026-12-10); the design is now **ADR 0019 (Proposed)**, which supersedes this file
(repo creation via `cheese repo`, Q1–Q5 answers). This file is pruned once ADR 0019 is accepted.

## Goal and exit criteria (roadmap)
`dotnet new cheese-app -n <App>` makes a repo that builds, tests, packages and passes `cheese doctor --strict` with no
edits. Hub CI proves it on Linux, Windows and macOS.

## 1. Package
- New hub project `src/CheeseSolutions.Templates` → NuGet package `CheeseSolutions.Templates` (template package,
  `PackageType Template`), shipped **in lockstep** with the other hub packages (one hub version, same `publish.yml`).
- Template content lives in `src/CheeseSolutions.Templates/content/cheese-app/`; short name `cheese-app`.
- **Version stamping at pack time:** every version the app needs (SDK in `global.json`, `cheesesolutions.build` in
  `dotnet-tools.json`, `@vX.Y.Z` in the workflow wrappers) is replaced by the hub version being packed. A template from
  hub 0.10.0 therefore produces an app pinned to 0.10.0 everywhere (fixes, for new apps, the drift noted in
  "Open follow-ups": tools/workflows at 0.8.0 while `global.json` says 0.9.1).
- **Managed files are not copied by hand:** `.editorconfig`, `.gitattributes`, `dco.yml`, `changes/unreleased/.gitkeep`
  and the community files are taken from `templates/` at pack time (an MSBuild step), so the template cannot drift from
  what `cheese sync` and `cheese doctor` expect.

## 2. UI toolkit: a choice, not a default (user, 2026-12-10)
Avalonia is not first-class: RiffRind uses SDL3 + OpenGL (Silk.NET), and future UI apps may use something else.
The SDK and the `cheese` tool are already toolkit-neutral (only the package baseline pins Avalonia versions, which an
app that does not reference Avalonia never uses). So one template, with a **required** `--ui` choice:

| `--ui` | `src/` | Runtime packages wired up | Tests |
|---|---|---|---|
| `none` | Core + Cli (the Cli is the shipped program) | Platform (paths, log), Updater core (update notice) | Core.Tests |
| `custom` | Core + App + optional Cli; App is a plain exe with a marked spot where the toolkit's main loop goes | Platform, Updater + Updater.Velopack (the app draws its own banner from `IUpdateService`), Theme tokens | Core.Tests, App.Tests (plain xUnit) |
| `avalonia` | Core + App + optional Cli | the `custom` set + CheeseSolutions.Avalonia (theme, icons, chrome, banner, What's new, `WindowPlacement`) | Core.Tests, App.Tests (Avalonia.Headless) |

Everything outside `src/` and `tests/` is the same for all three (layout, managed files, workflows, `cheese.json`,
README, CLAUDE.md, packaging). `fleet.json` `ui` records the choice. More values (e.g. `sdl`) can be added once a
second app shares that stack; until then RiffRind-style apps use `custom`.

## 3. What the generated repo holds (CheeseGit's shape, cut down)
```
<App>/
  <App>.slnx  global.json  dotnet-tools.json  cheese.json
  Directory.Build.props  Directory.Build.targets  Directory.Packages.props
  .editorconfig  .gitattributes  .gitignore                 # managed
  LICENSE  README.md  CLAUDE.md  CHANGELOG.md  THIRD-PARTY-NOTICES.md
  CONTRIBUTING.md  SECURITY.md  CODE_OF_CONDUCT.md          # from templates/, {{App}} replaced
  .github/workflows/ ci.yml nightly.yml release.yml dco.yml  # thin wrappers at @v<hub>
  .claude/settings.json                                     # hub plugin enabled
  src/<App>.Core/        # IsAotCompatible, no UI; one sample type
  src/<App>.App/         # --ui custom|avalonia; AssemblyName <app>
  src/<App>.Cli/         # optional (--cli), PublishAot, `<app> --version`
  tests/<App>.Core.Tests/   tests/<App>.App.Tests/ (not for --ui none)
  packaging/icon/icon.svg   (placeholder from branding/icon-template.svg)
  packaging/linux/ .desktop, .metainfo.xml, nfpm.yaml
  packaging/aur/ flatpak/ winget/ *.in                      # the manifests `cheese manifests` fills
  changes/unreleased/.gitkeep
  docs/architecture.md   work/.gitkeep
```
With `--ui avalonia`, the App is already wired to the runtime packages (ADR 0016/0018):
- `Program.cs`: `CheeseUpdates` startup hook first, `AppPaths`, `AppLog`, then Avalonia.
- `App.axaml`: `CheeseTheme` (Dark/Light/High contrast, accent from a template parameter), Lucide `Icon`.
- `MainWindow`: shared window chrome + caption buttons, `WindowPlacement`, the update banner and What's new, a
  settings stub (theme, "Nightly builds"), `JsonSettingsStore<T>` for settings.
With `--ui custom`, `Program.cs` does the same startup (updater hook, `AppPaths`, `AppLog`, settings) and leaves a
`// TODO: start your UI toolkit here` with the update check result passed in; Theme tokens are referenced.
With `--ui none`, the Cli gets `AppPaths`, `AppLog` and the update notice; the packaging set is to be confirmed in step
2 (a CLI tool needs no `.desktop`/metainfo; check what `cheese package` and doctor expect).
All variants:
- `cheese.json`: `app.project`, `app.id`, `categories`, a size budget for linux-x64 (measured on the generated app),
  `distroProperties: { CheeseUpdater: false }`.
- README in the standard structure with `<!-- cheese:* -->` markers (so `cheese readme --check` is clean),
  CLAUDE.md per `docs/standards/docs-and-ai.md`.
- One passing test per test project (a Core unit test; for `avalonia` a headless test that opens `MainWindow`).

## 4. Template parameters
| Parameter | Default | Effect |
|---|---|---|
| `--ui` | **required** | `none`, `custom` or `avalonia` (section 2) |
| `-n <App>` | — | PascalCase name; derived: `<app>` binary, `<APP>_` env prefix, `io.github.CheeseSolutions.<App>` |
| `--cli` | `true` | adds `src/<App>.Cli` (always there with `--ui none`) |
| `--accent` | `amber` | one of the suite accents (ADR 0017); used by `avalonia`, recorded for the others |
| `--categories` | `Utility` | freedesktop categories for metainfo / `cheese.json` |

## 5. How hub CI proves it
New script `tools/template-smoke.sh` (same pattern as `sdk-smoke.sh`: packed packages from `artifacts/packages`, a
fresh `NUGET_PACKAGES`, a local package source), run in the existing `build` matrix (ubuntu, windows, macos,
macos-15-intel):
1. `dotnet new install` the packed `CheeseSolutions.Templates`; `dotnet new cheese-app -n CheeseSmokeApp --ui <ui>` in
   a temp folder, for all three `--ui` values on Linux and `custom` + `avalonia` on Windows and macOS; `git init` (doctor and the version tool look at git).
2. `dotnet build -c Release` (warnings are errors), `dotnet test` (MTP, minimum test count).
3. `dotnet tool restore`, `dotnet cheese doctor --strict`, `cheese sync --check`, `cheese readme --check`,
   `cheese changes check`.
4. `dotnet cheese publish -r <this RID>` (Native AOT, size budget) — the full `cheese package` stays in `sdk-smoke.sh`.
5. Once with `--cli false` on Linux only (the project is left out cleanly).
- actionlint also lints the generated workflow wrappers.
- `tests/sdk-smoke` stays: it tests the SDK's own edges (a warning fails the build, `CheeseUpdater=false`, IconGen),
  which the template smoke test should not grow into.

## 6. Order (one step at a time, as before)
1. ADR 0019 (this design, after the answers below). Accepted by the user.
2. Hub: `CheeseSolutions.Templates`, `--ui custom` first (the shared base), then `avalonia`, then `none`; local
   generate → build → test → doctor on Linux for each.
3. Hub: `tools/template-smoke.sh` in CI on the three OSes; actionlint on the generated wrappers.
4. Hub preview (`v0.10.0-preview.1`, 🔐 user pushes the tag); install from nuget.org alone and generate once more.
5. Update `scaffold-app` skill, `docs/guides/` (new `template.md`), `requirements.md` "New apps"; then hub `v0.10.0`
   (🔐), which also carries the pending app re-pin (tools and workflow refs) as a `global-op`.

## Open questions for the user
- **Q1 Sample content:** an empty main window / main loop that exercises every wired package (recommended: smallest
  useful start), or a small demo (e.g. a list bound to a Core type)?
- ~~Q2 `--ui none`~~: answered, the UI is a required choice (section 2).
- **Q3 GitHub repo:** creating it stays a separate, asked-for step (recommended, matches CLAUDE.md), or a
  `--create-repo` post-action?
- **Q4 Version:** ship the template as hub `0.10.0` (recommended: a new package is a minor bump), with the re-pin of
  all apps in the same release?
- **Q5 `--ui` default:** required, so nobody gets a toolkit by accident (recommended), or default to `custom`?
