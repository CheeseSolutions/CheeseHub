# The app template: `dotnet new cheese-app`

`CheeseSolutions.Templates` starts a new suite app that meets the standards on day one
([ADR 0019](../adr/0019-app-template.md)). It ships in lockstep with the other hub packages.
Source: `src/CheeseSolutions.Templates/` in the hub.

## Before you start
- The name is settled (the `scaffold-app` skill, step 1): it relates to cheese and is free on GitHub, nuget.org,
  Flathub, winget and AUR. The template derives every other form from it.
- `gh` is logged in as an org admin of `CheeseSolutions` (`gh auth status`). Without it, generate with `--repo false`
  and run `dotnet cheese repo create` later.
- .NET SDK 11.0.100 or later.

## Generate (MUST: new apps start from the template)
Run it from the folder that holds the app repos (the hub's parent folder): `-n` creates the app's folder.
```sh
dotnet new install CheeseSolutions.Templates::<hub version>
dotnet new cheese-app -n CheeseThing --ui avalonia
```

| Option | Default | |
|---|---|---|
| `-n` | required | PascalCase name. Derives the binary `cheesething`, the env prefix `CHEESETHING_` and the app id `io.github.CheeseSolutions.CheeseThing` |
| `--ui` | required | `avalonia`: the suite theme, window chrome, update banner, What's new, window placement. `custom`: a plain executable with the suite startup wired up; bring your own toolkit (SDL, Silk.NET, ...). `none` (no UI, the Cli is the program) is deferred until an app needs it |
| `--cli` | `true` | adds `src/<App>.Cli`, a Native AOT command line over the Core |
| `--accent` | `Amber` | the suite accent (ADR 0017): Amber, Rose, Blue, Violet, Teal |
| `--categories` | `Utility` | the freedesktop main category |
| `--repo` | `true` | `false`: only the local repo and first commit, no GitHub repo |
| `--public` | `false` | create the GitHub repo public (SHOULD stay private until the app is ready to show) |

`dotnet new` asks before it runs the post-actions; `--allow-scripts yes` skips the question. The post-actions:
1. `dotnet tool restore` (the `cheese` tool at the hub version);
2. `dotnet cheese repo create`: `git init`, a signed-off first commit, then (unless `--repo false`) the GitHub repo
   `CheeseSolutions/<App>`, `main` pushed, squash merge only and head branches deleted on merge.

A failed post-action prints the command to run by hand; the files are complete either way.

## What you get
- Every pin at the template's hub version: `CheeseSolutions.Sdk` in `global.json`, the `cheese` tool in
  `dotnet-tools.json`, the reusable workflows in `.github/workflows/{ci,nightly,release}.yml`.
- The managed and community files from the hub's `templates/`, so `cheese sync --check` is clean.
- `renovate.json` extending the app preset ([renovate.md](renovate.md)); add the repo to the Renovate App's installation.
- `src/<App>.Core` (+ tests), `src/<App>.App` (+ tests) for `custom` and `avalonia`, `src/<App>.Cli` with `--cli`.
  The App starts with an empty window (or main loop) that already uses settings, logs, the updater and the theme.
- `cheese.json`, the README in the standard structure, `CLAUDE.md`, `docs/architecture.md`, `CHANGELOG.md`,
  `THIRD-PARTY-NOTICES.md`, a placeholder icon and the packaging manifests (Linux, Flatpak, AUR, winget).
- Size budgets for linux-x64, win-x64, osx-arm64 and osx-x64 (`avalonia` 52–55 MB, measured at 44–47 MB; `custom`
  20 MB, measured at 11 MB). Add the arm64 Linux and Windows RIDs once a release has measured them.

It builds with warnings as errors, its tests pass, `cheese doctor --strict` has no warnings and it publishes with Native
AOT, as generated (hub CI proves this on Linux, Windows and macOS: `tools/template-smoke.sh`).

## After generating
1. Fill the `TODO`s (`grep -rn TODO`): summary and description in the README, metainfo, desktop file, nfpm and
   winget manifests; `CLAUDE.md`; `docs/architecture.md`.
2. Register the app in the hub: `fleet.json`, `docs/apps/<app>.md`, the name decision in `work/decisions.md`.
3. Wait for the first CI run on `main` to pass. A private repo may get no macOS runners (GitHub Free: jobs cancelled
   unstarted); they run once the repo is public.
4. When the repo is public and CI on `main` is green: `dotnet cheese repo protect --exclude macos` (private vulnerability
   reporting, secret scanning, Dependabot alerts, branch protection with the jobs of that run plus `dco` as required checks;
   macOS jobs are not required, [repo-settings.md](repo-settings.md)), then `dotnet cheese repo check`.
   Both are safe to run again. See [cheese-tool.md](cheese-tool.md#repo).
5. Ask an org owner to add the repo to the installation of both GitHub Apps: **CheeseSolutions Renovate**
   ([renovate.md](renovate.md)) and **CheeseSolutions Release** ([release-app.md](release-app.md)).
6. The icon: the `design-icon` skill, before the first public release.

## Before the first public release
What CheeseBoard 0.1.0 needed beyond the template (2026-12). Releasing itself is [release-process.md](release-process.md).

**Access** (org admin; a release fails without it)
- The release App's installation lists the repo, and the repo has access to the org variable `RELEASE_APP_CLIENT_ID` and the
  org secret `RELEASE_APP_PRIVATE_KEY`:
  ```sh
  id=$(gh api repos/CheeseSolutions/<App> --jq .id)
  gh api -X PUT orgs/CheeseSolutions/actions/variables/RELEASE_APP_CLIENT_ID/repositories/$id
  gh api -X PUT orgs/CheeseSolutions/actions/secrets/RELEASE_APP_PRIVATE_KEY/repositories/$id
  ```

**Repo**
- `THIRD-PARTY-NOTICES.md` is complete: the template has only the component table. Add every other bundled component, the
  license text of each one, and the notices SkiaSharp and .NET give for the code inside them. CheeseBoard's file is the
  example; copy texts from the versions the app ships.
- `test-suites` in `ci.yml` lists every test project, each with a minimum near its real number of tests (the template starts at 1).
- The README, `CLAUDE.md` and the metainfo describe the app as it is; the metainfo has screenshots.
- The Flatpak manifest has the permissions the app needs (sound, files): try them in a local build.
- The changelog fragments read as a first release: what the app does, not how it got there.

**Try it**
- A release dry run builds every RID: `tools/wait.sh dispatch <App> release.yml -f dry_run=true`. Install and start the
  packages where you can, and note which ones nobody started.
- A nightly passes and is published, and the user has tested it.

**After the release**
- The apt/dnf repos, the Flatpak repo and the download site take the app from `fleet.json` (`appId` set, not on hold): check
  that their runs passed and the install works.
- The README gets its install section (`dotnet cheese readme`).
- Repo description (the README tagline) and homepage (the download site):
  `gh repo edit CheeseSolutions/<App> --description "<tagline>" --homepage https://cheesesolutions.github.io`.
- The org profile README (`CheeseSolutions/.github`), the hub README and the app's `status` in `fleet.json`. An org owner pins
  the repo on the org page (web UI only).
- winget: submit the first version by hand ([winget.md](winget.md)). Once it is accepted, set the channel in `cheese.json`
  and give the repo access to `WINGET_TOKEN` (`…/actions/secrets/WINGET_TOKEN/repositories/$id`, as above).

Avalonia apps: Avalonia's build telemetry is off in the suite's CI; to turn it off on your machine as well, set
`AVALONIA_TELEMETRY_OPTOUT=1` ([ci.md](../standards/ci.md)).

## Changing the template
- Shared files live in `content/cheese-app/`; files that differ per `--ui` live in `content/cheese-app/ui-<ui>/` and are
  copied over the shared ones.
- The placeholder name is `CheeseTemplateApp` (not `CheeseApp`, which would also rewrite the SDK's `CheeseAppName`).
  `CHEESEHUB_VERSION` and `{{App}}` are replaced at pack time; `AccentPlaceholder`, `CategoryPlaceholder` and
  `SIZE_BUDGETS` by `dotnet new`.
- Conditions: `//#if (avalonia)` in C#, `<!--#if (avalonia) -->` in csproj, slnx and md, `#if (hasApp)` in yml
  (indented inside `run` blocks, so the stored file stays valid YAML for actionlint).
- Never copy a managed file into `content/`: the pack takes them from `templates/`.
- README `cheese:*` blocks: copy them from a `cheese readme` run on a generated app.
- Check with `dotnet pack src/CheeseSolutions.Templates -c Release` and `tools/template-smoke.sh` (pack the other hub
  packages first, as hub CI does).
- A change to the shape of an app goes into the template and, as a `global-op`, into the existing apps.
