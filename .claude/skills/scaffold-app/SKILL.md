---
name: scaffold-app
description: Create a brand-new CheeseHub application repo that conforms to the standards from day one. Use when asked to start, scaffold, bootstrap or create a new Cheese app/tool, or "set up a new repo for X".
---

# Scaffold a new CheeseHub app

If `templates/CheeseApp` exists in the hub and is published (`dotnet new list cheese-app`), use it:

```
dotnet new install CheeseSolutions.Templates
dotnet new cheese-app -n <App> --ui avalonia|none --cli true
```

Then skip to step 5. **Fallback (template not available yet):** follow steps 1–5 manually.

## 1. Name (gate: the user confirms)
- The name must relate to cheese (a cheese variety, dairy pun or cheese verb) unless the user records a good excuse in `work/decisions.md`.
- Check that it is free:
  - `gh repo view CheeseSolutions/<App>` (should 404)
  - nuget.org `CheeseSolutions.<App>` / `<App>`
  - Flathub `io.github.CheeseSolutions.<App>`
  - winget and AUR search
  - a quick web search for trademark clashes
- Fix the forms up front:
  - PascalCase `<App>`, lower-case binary `<app>`
  - env-var prefix `<APP>_`
  - app id `io.github.CheeseSolutions.<App>`
  - file extension (if any) `.<app>` or more specific

## 2. Layout (per `docs/standards/repo-layout.md`)
```
<App>/
  <App>.slnx  global.json  Directory.Build.props  Directory.Build.targets  Directory.Packages.props
  .editorconfig  .gitattributes  .gitignore  LICENSE  README.md  CLAUDE.md  CONTRIBUTING.md  SECURITY.md
  cheese.json  dotnet-tools.json
  src/<App>.Core/        # headless domain; IsAotCompatible; no UI references; public API surface
  src/<App>.App/         # UI (Avalonia unless justified); AssemblyName <app>
  src/<App>.Cli/         # optional headless CLI over Core (PublishAot)
  tests/<App>.Core.Tests/  tests/<App>.App.Tests/ (Avalonia.Headless.XUnit.v3)
  packaging/icon/icon.svg  (placeholder copied from hub branding/icon-template.svg)
  packaging/linux/  (desktop file, metainfo)
  changes/unreleased/.gitkeep
  docs/architecture.md  docs/screenshots/
  work/.gitkeep
```

## 3. File contents (minimum)
- **`global.json`:** `{"sdk":{"version":"11.0.100","rollForward":"latestFeature"},"test":{"runner":"Microsoft.Testing.Platform"},"msbuild-sdks":{"CheeseSolutions.Sdk":"<hub version>"}}`. Leave out `msbuild-sdks` until the SDK package is on nuget.org.
- **`Directory.Build.props`:** import the SDK once it is on nuget.org (`docs/guides/sdk.md`). **Fallback:** inline
  - `TargetFramework net11.0`, `Nullable enable`, `ImplicitUsings enable`
  - `TreatWarningsAsErrors true`, `EnforceCodeStyleInBuild true`, `AnalysisLevel latest-recommended`
  - `InvariantGlobalization true` (unless needed)
  - `Authors`, `Company CheeseSolutions`, `PackageLicenseExpression GPL-3.0-or-later`
  - `RepositoryUrl https://github.com/CheeseSolutions/<App>`
  - `AppId io.github.CheeseSolutions.<App>`
  - No `LangVersion`: use the TFM default.
- **`Directory.Packages.props`:** `ManagePackageVersionsCentrally=true`. Copy current suite versions (Avalonia, CommunityToolkit.Mvvm, Velopack, xunit.v3, Avalonia.Headless.XUnit) from the hub's baseline (`src/CheeseSolutions.Sdk/Sdk/CheeseSolutions.Packages.props`, or the newest app in `fleet.json` if that doesn't exist yet).
- **`.editorconfig` / `.gitattributes`:** copy the hub's managed versions verbatim, marker line included.
- **`LICENSE`:** copy the hub `LICENSE` (GPL-3.0).
- **`README.md`:** the skeleton from `docs/standards/readme.md`, sections in order, with `<!-- cheese:* -->` markers.
- **`CLAUDE.md`:** keep it short and permanent:
  - what the app is
  - build/run/test commands
  - project map
  - app-specific rules
  - a link to the hub standards
  - the rule "transient notes go in work/"
- **`cheese.json`:**
  ```json
  {"app":"<App>","appId":"io.github.CheeseSolutions.<App>","binary":"<app>",
   "envPrefix":"<APP>_","rids":["linux-x64","linux-arm64","win-x64","win-arm64","osx-arm64","osx-x64"],
   "sizeBudgetMB":{},"exceptions":{},"formats":["velopack","appimage","deb","rpm","flatpak","aur","winget","homebrew"]}
  ```
- **`.claude/settings.json`:** enable the hub plugin (see `docs/guides/ai-workflow.md`).
- **Config paths:** use `CheeseSolutions.Platform.AppPaths` when available. **Fallback:** follow `docs/standards/config-paths.md`.

## 4. Wire up
- `dotnet new sln --format slnx`, then `dotnet sln add` every project.
- Add one passing test per test project.
- CI: thin `.github/workflows/{ci,nightly,release}.yml` calling the hub reusable workflows (`docs/standards/ci.md`). **Fallback** until those exist: a plain `ci.yml` running `dotnet build` and `dotnet test` on ubuntu/windows/macos.

## 5. Verify and register
- `dotnet build -c Release`, `dotnet test`, `dotnet run --project src/<App>.App`.
- `dotnet cheese doctor --strict` passes (pin the tool in `dotnet-tools.json`). Also check the scaffold against `docs/standards/requirements.md` for what doctor can't see.
- Add the app to the hub's `fleet.json`, `docs/apps/<app>.md` and `work/decisions.md` (name decision).
- Ask the user before `gh repo create CheeseSolutions/<App> --public` and pushing.
- Start the `design-icon` skill when the user is ready.
