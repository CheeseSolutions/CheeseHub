# 0019 — App template: `dotnet new cheese-app`, the UI toolkit as a choice, `cheese repo`
**Status:** Proposed (2026-12-10)

## Context
P5 needs a way to start a new app that meets the standards on day one. Until now the `scaffold-app` skill builds one
by hand from `docs/standards/` and CheeseGit's layout. The three migrated apps share a shape (repo layout, managed
files, thin workflow wrappers at the hub tag, `cheese.json`, the runtime packages of ADR 0016), and every new app
would copy it.

Not every app uses Avalonia: RiffRind draws its UI with SDL3 + OpenGL (Silk.NET), and future UI apps may use other
toolkits (user, 2026-12-10). The SDK and the `cheese` tool are already toolkit-neutral; only the package baseline pins
Avalonia versions, which an app without an Avalonia reference never uses.

Setting up the GitHub repo is also repeated by hand per app (`docs/guides/repo-settings.md`: squash merge only,
delete head branches, private vulnerability reporting, branch protection with checks pinned to GitHub Actions).

## Decision

### Package
- `CheeseSolutions.Templates` (hub `src/`, `PackageType Template`, short name `cheese-app`) ships **in lockstep** with
  the other hub packages, first in hub `0.10.0`.
- At pack time the hub version is stamped into the content: `global.json` (`CheeseSolutions.Sdk`),
  `dotnet-tools.json` (`cheesesolutions.build`) and the `@vX.Y.Z` refs of the workflow wrappers. A new app starts with
  every pin at the same version.
- The managed and community files (`.editorconfig`, `.gitattributes`, `dco.yml`, `changes/unreleased/.gitkeep`,
  `CONTRIBUTING.md`, `SECURITY.md`, `CODE_OF_CONDUCT.md`) are taken from `templates/` at pack time, never copied into
  the template by hand, so the template cannot drift from what `cheese sync` and `cheese doctor` expect.

### The UI toolkit is a required choice
`--ui` has no default:

| `--ui` | Projects | Runtime packages wired up |
|---|---|---|
| `none` | Core, Cli (the shipped program), Core.Tests | Platform (paths, log), the update notice |
| `custom` | Core, App, optional Cli, Core.Tests, App.Tests | Platform, Updater + Updater.Velopack, Theme tokens. The App is a plain executable with a marked spot for the toolkit's main loop; the app draws its own update banner from `IUpdateService` |
| `avalonia` | as `custom`, App.Tests on Avalonia.Headless | the `custom` set + CheeseSolutions.Avalonia: theme, icons, window chrome, update banner, What's new, `WindowPlacement` |

- Everything outside `src/` and `tests/` is the same for every value: layout, managed files, workflows, `cheese.json`,
  README (standard structure, `<!-- cheese:* -->` markers), CLAUDE.md, placeholder icon, packaging manifests.
- The UI variants start with an empty main window (or main loop) that uses every wired package, a settings stub
  (theme, "Nightly builds") and one passing test per test project.
- Other parameters: `-n <App>` (derives `<app>`, `<APP>_`, `io.github.CheeseSolutions.<App>`), `--cli` (default
  true), `--accent` (a suite accent, ADR 0017; default amber), `--categories`.
- A toolkit becomes its own `--ui` value once a second app shares it. Until then, an app such as RiffRind uses
  `custom`. `fleet.json` `ui` records the choice.

### `cheese repo`: the GitHub repo is created by default
- A new `cheese repo` command group in the tool applies `docs/guides/repo-settings.md`, so the settings are code and
  can also be checked on the existing apps:
  - `cheese repo create`: creates `CheeseSolutions/<App>` (from `cheese.json`), pushes `main`, and sets squash merge
    only and delete head branches on merge (D14).
  - `cheese repo protect`: private vulnerability reporting (R29) and branch protection on `main` (D17), with the
    required checks read from the last CI run on `main` (a required name that never runs would block every PR).
  - `cheese repo check`: compares the live settings with the standard (for `global-op` and the existing apps).
- The template's post-action runs `git init`, a signed-off initial commit and `dotnet cheese repo create`. `--no-repo`
  suppresses the repo creation (the local `git init` and commit still happen). `dotnet new` asks before running a post-action
  script unless `--allow-scripts yes` is given.
- `gh` must be logged in as an org admin. Without `gh`, the post-action prints the command to run later.

### Proof in hub CI
`tools/template-smoke.sh`, in the existing build matrix: install the packed template, generate with `--no-repo`
(all three `--ui` values on Linux; `custom` and `avalonia` on Windows and macOS), then build (warnings are errors),
test, `cheese doctor --strict`, `cheese sync --check`, `cheese readme --check`, `cheese changes check` and a Native
AOT `cheese publish` for the runner's RID. actionlint also lints the generated workflows. `tests/sdk-smoke` stays for
the SDK's own edge cases (a warning fails the build, `CheeseUpdater=false`, IconGen).

## Open questions
- **Visibility:** `cheese repo create` makes the repo private by default (`--public` to override), and
  `cheese repo protect` runs when it goes public (on GitHub Free, private repos have neither branch protection nor
  private vulnerability reporting)? Or public from the start, with protection applied after the first CI run?
- **Protection timing:** `protect` as its own step after the first green CI on `main` (recommended: real check names),
  or applied at creation from the names the template's workflows will produce?

## Consequences
- The `scaffold-app` skill shrinks to: name check, `dotnet new cheese-app`, register in `fleet.json` and
  `docs/apps/`, icon.
- A change to the shape of an app (a new managed file, a workflow input) is made in the template as well as in the
  apps; `cheese doctor` keeps warning the apps until it is rolled out.
- The `cheese` tool gains a dependency on `gh` for `cheese repo` only; nothing else in it needs `gh`.
- Repo settings and branch protection: today the tool classifier blocks Claude from changing them, so the user runs
  `cheese repo create`/`protect` (or the template post-action) themselves.
