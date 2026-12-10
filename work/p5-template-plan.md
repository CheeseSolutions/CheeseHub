# P5 plan: `dotnet new cheese-app` (draft, for the user's approval)

Status: **draft** (2026-12-10). Nothing is built until the user approves it and answers the questions at the end.
After approval, the design becomes ADR 0019 and this file is pruned.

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

## 2. What the generated repo holds (CheeseGit's shape, cut down)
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
  src/<App>.App/         # Avalonia, AssemblyName <app>
  src/<App>.Cli/         # optional (--cli), PublishAot, `<app> --version`
  tests/<App>.Core.Tests/   tests/<App>.App.Tests/ (Avalonia.Headless.XUnit.v3)
  packaging/icon/icon.svg   (placeholder from branding/icon-template.svg)
  packaging/linux/ .desktop, .metainfo.xml, nfpm.yaml
  packaging/aur/ flatpak/ winget/ *.in                      # the manifests `cheese manifests` fills
  changes/unreleased/.gitkeep
  docs/architecture.md   work/.gitkeep
```
The App, already wired to the runtime packages (ADR 0016/0018):
- `Program.cs`: `CheeseUpdates` startup hook first, `AppPaths`, `AppLog`, then Avalonia.
- `App.axaml`: `CheeseTheme` (Dark/Light/High contrast, accent from a template parameter), Lucide `Icon`.
- `MainWindow`: shared window chrome + caption buttons, `WindowPlacement`, the update banner and What's new, a
  settings stub (theme, "Nightly builds"), `JsonSettingsStore<T>` for settings.
- `cheese.json`: `app.project`, `app.id`, `categories`, a size budget for linux-x64 (measured on the generated app),
  `distroProperties: { CheeseUpdater: false }`.
- README in the standard structure with `<!-- cheese:* -->` markers (so `cheese readme --check` is clean),
  CLAUDE.md per `docs/standards/docs-and-ai.md`.
- One passing test per test project (a Core unit test; a headless test that opens `MainWindow`).

## 3. Template parameters
| Parameter | Default | Effect |
|---|---|---|
| `-n <App>` | — | PascalCase name; derived: `<app>` binary, `<APP>_` env prefix, `io.github.CheeseSolutions.<App>` |
| `--cli` | `true` | adds `src/<App>.Cli` |
| `--accent` | `amber` | one of the suite accents (ADR 0017) |
| `--categories` | `Utility` | freedesktop categories for metainfo / `cheese.json` |
No `--ui none` in the first version (every app so far is Avalonia; see question Q2).

## 4. How hub CI proves it
New script `tools/template-smoke.sh` (same pattern as `sdk-smoke.sh`: packed packages from `artifacts/packages`, a
fresh `NUGET_PACKAGES`, a local package source), run in the existing `build` matrix (ubuntu, windows, macos,
macos-15-intel):
1. `dotnet new install` the packed `CheeseSolutions.Templates`; `dotnet new cheese-app -n CheeseSmokeApp` in a temp
   folder; `git init` (doctor and the version tool look at git).
2. `dotnet build -c Release` (warnings are errors), `dotnet test` (MTP, minimum test count).
3. `dotnet tool restore`, `dotnet cheese doctor --strict`, `cheese sync --check`, `cheese readme --check`,
   `cheese changes check`.
4. `dotnet cheese publish -r <this RID>` (Native AOT, size budget) — the full `cheese package` stays in `sdk-smoke.sh`.
5. Once with `--cli false` on Linux only (the project is left out cleanly).
- actionlint also lints the generated workflow wrappers.
- `tests/sdk-smoke` stays: it tests the SDK's own edges (a warning fails the build, `CheeseUpdater=false`, IconGen),
  which the template smoke test should not grow into.

## 5. Order (one step at a time, as before)
1. ADR 0019 (this design, after the answers below). Accepted by the user.
2. Hub: `CheeseSolutions.Templates` with the generated repo above; local generate → build → test → doctor on Linux.
3. Hub: `tools/template-smoke.sh` in CI on the three OSes; actionlint on the generated wrappers.
4. Hub preview (`v0.10.0-preview.1`, 🔐 user pushes the tag); install from nuget.org alone and generate once more.
5. Update `scaffold-app` skill, `docs/guides/` (new `template.md`), `requirements.md` "New apps"; then hub `v0.10.0`
   (🔐), which also carries the pending app re-pin (tools and workflow refs) as a `global-op`.

## Open questions for the user
- **Q1 Sample content:** an empty main window with the chrome, banner and settings stub (recommended: the smallest app
  that exercises every runtime package), or a small demo (e.g. a list bound to a Core type)?
- **Q2 `--ui none`:** leave it out for now (recommended: no headless app is planned; RiffRind is on hold), or add a
  Core + Cli-only variant now?
- **Q3 Template parameter for the GitHub repo:** create the repo from the template only locally, with `gh repo create`
  still a separate, asked-for step (recommended, matches CLAUDE.md), or also ship a `--create-repo` post-action?
- **Q4 Version:** ship the template as hub `0.10.0` (recommended: a new package is a minor bump), with the re-pin of
  all apps in the same release?
