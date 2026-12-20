# The `cheese` tool

`CheeseSolutions.Build` is the suite's dotnet tool (ADR 0003): `dotnet cheese <command>`. Commands: `doctor`
(ADR 0013); `changes`, `version`, `nightly`, `publish`, `package` and `manifests` (ADR 0014); `sync` and `readme`;
`repo`; `packages`, `flatpak` and `site` (the suite's distribution repos); `fleet` (run from the hub). `dotnet cheese --help` and
`dotnet cheese <command> --help` list every option. Exit codes: 0 done, 1 a problem in the repo or a failed step, 2 a
usage error. Source: `src/CheeseSolutions.Build`. It is released with `CheeseSolutions.Sdk` at the same version
([sdk.md → Releasing](sdk.md#releasing)).

## Using it in an app (SHOULD, R11)
```sh
dotnet new tool-manifest                                   # once: dotnet-tools.json
dotnet tool install CheeseSolutions.Build --version <hub version>
dotnet cheese doctor                                       # the current folder is the repo root
dotnet cheese doctor --format md                           # Markdown, for an assessment or a PR
dotnet cheese doctor --strict                              # exit 1 on any warning (app CI, once clean)
```
Before the tool is pinned in an app, run it from the hub against the app's sibling folder:
`dotnet run --project src/CheeseSolutions.Build -- doctor ../<App>`.

## doctor
Doctor checks what the files show. Warn mode is the default: it exits 0 whatever it finds. With `--strict` it exits 1
when a finding is not excepted. A usage error exits 2. App CI MUST run `--strict` once the app is clean: a new deviation
then fails the build until it is fixed or excepted with a reason in `cheese.json`.

| Check id | Req. | Finds |
|---|---|---|
| `sdk-version` | R4 | `global.json` pins a .NET SDK other than 11.0.x |
| `sdk-pin` | R6 | `global.json` → `msbuild-sdks` has no `CheeseSolutions.Sdk` |
| `sdk-import` | R6 | `Directory.Build.props` / `.targets` don't import `Sdk.props` / `Sdk.targets` from the SDK |
| `package-baseline` | R6 | `Directory.Packages.props` doesn't import `CheeseSolutions.Packages.props` |
| `app-name` | R18 | `Directory.Build.props` doesn't set `CheeseAppName` |
| `app-id` | R18 | `cheese.json`'s `app.id` differs from the SDK's `CheeseAppId` |
| `metadata` | R31 | the metainfo is missing, not XML, or lacks a summary, a description paragraph, categories or keywords |
| `metadata-copy` | R31 | a hand-written copy: the desktop file sets `Name`/`Comment`/`Categories`/`Keywords`, winget's `ShortDescription`/`Description`/`Tags`, the `PKGBUILD`'s `pkgdesc` or `nfpm.yaml`'s description do not use the tokens, or `cheese.json` sets `app.categories` |
| `tfm` | R4 | a project targets something other than `net11.0` or `net11.0-<platform>` |
| `sdk-override:<Property>` | R24 | `Directory.Build.*` or a project sets a property the SDK's `Sdk.props` sets (the message names every file) |
| `package-override:<Package>` | R6 | `Directory.Packages.props` moves a baseline package with `PackageVersion Update` |
| `tests` | R14 | no test projects under `tests/` |
| `test-runner` | R15 | `global.json` doesn't select `Microsoft.Testing.Platform` |
| `test-framework` | R15 | a test project references xUnit v2, `Microsoft.NET.Test.Sdk`, the VSTest runner or coverlet |
| `ci-tests:<project>` | R14 | `ci.yml` has a `test-suites` list, and a test project under `tests/` is neither in it nor named in any workflow: CI never runs it |
| `ci-test-floor:<project>` | R14 | a suite's minimum in `test-suites` is under half of its test methods (`[Fact]`, `[Theory]` and their variants; suites with fewer than 10 are left alone) |
| `startup-hooks` | R10 | the app project references `CheeseSolutions.Updater.Velopack` but never runs the startup hooks; an app that is not Native AOT must call `VelopackApp.Build()` itself, or `vpk pack` fails ([updater](../standards/updater.md)) |
| `managed-file:<path>` | R24 | `.editorconfig`, `.gitattributes`, `.github/workflows/dco.yml`, `.github/workflows/nightly.yml` and `nightly-watch.yml` (`CHEESEHUB_VERSION` = the repo's tool pin), `.github/workflows/changelog-label.yml`, `changes/unreleased/.gitkeep`, `.claude/suite.md` or `.claude/settings.json` (ADR 0025) is missing or differs from the hub's `templates/` (line endings ignored); `cheese sync` fixes it |
| `ci-label-events` | R24 | `.github/workflows/ci.yml` runs on `labeled`/`unlabeled`: a skipped run for another label hides the required checks (docs/standards/ci.md); remove the label events and the label `if` |
| `community-file:<file>` | R29 | `CONTRIBUTING.md`, `SECURITY.md` or `CODE_OF_CONDUCT.md` is missing or differs from the template with `{{App}}` = `CheeseAppName`; `cheese sync` fixes it |
| `license` | R3 | `LICENSE` is missing or not the GPL v3 text |
| `app-icon` | R17 | no project sets `CheeseAppIcon` |
| `readme` | R23 | no `README.md` |
| `readme-sections` | R23 | a standard heading (Features, Screenshots, Install, Updating, Development, Contributing, License) is missing or out of order |
| `readme-image` | R23 | an image the README links by a repo-relative path (`<img src>` or `![](…)`) is not in the repo; URLs are not checked |
| `readme-block:<name>` | R23 | the `cheese:badges`, `cheese:install` or `cheese:footer` block is missing, or differs from what `cheese readme` writes |
| `ai-docs` | R20 | no `CLAUDE.md` |
| `claude-suite-import` | R32 | `CLAUDE.md` has no line `@.claude/suite.md` (ADR 0025) |
| `changelog` | R26 | no `changes/` folder |
| `layout` | R25 | no `src/` or no `.slnx` in the root |
| `layout-root-scripts` | R25 | `*.sh` or `*.ps1` in the root (they go in `tools/`) |
| `cheese-tool` | R11 | `dotnet-tools.json` doesn't pin `cheesesolutions.build` |
| `hub-lockstep` | R11 | the `CheeseSolutions.Sdk` pin, the `cheesesolutions.build` pin and the `CheeseSolutions/CheeseHub/...@vX.Y.Z` workflow refs name different versions (ADR 0023) |
| `cheese-json` | R25 | `cheese.json` can't be used (not JSON, an exception without a reason) |
| `unused-exception:<id>` | R25 | `cheese.json` excepts something doctor no longer finds |

The managed files, the templates and `Sdk.props` are embedded in the tool when it is built, so a tool version checks
against the hub as it was at that version.

### Exceptions (`cheese.json`)
An accepted finding goes in `cheese.json` in the repo root, with its reason. Doctor lists it as excepted:
```json
{
  "exceptions": {
    "sdk-override:InvariantGlobalization": "Culture data is needed to sort names and titles in the library.",
    "package-override:xunit.v3": "4.x: the tests don't use Avalonia.Headless.XUnit, which needs 3.2.2."
  }
}
```
- **MUST** give a reason that says why, not what.
- **SHOULD** keep the comment at the override itself too (`Directory.Build.props`), so a reader of the build file sees it.
- Remove an exception when its finding is fixed: doctor reports it as `unused-exception:<id>` otherwise.

### Adding a check
Add it to `src/CheeseSolutions.Build/Doctor/Checks.cs` with a stable id and its requirement row, add a test in
`tests/CheeseSolutions.Build.Tests` (the `AppRepo` fixture is a repo that passes every check), and add a row above.
A new check warns in every app that misses it, so say so in the release's notes.

## changes and version
They run in the repo root and need git. Fragments: `changes/unreleased/<slug>.md` ([versioning-changelog.md](../standards/versioning-changelog.md)).

```sh
dotnet cheese changes add --type fixed --summary "Long lines in the diff view wrap."   # [--slug s] [--breaking]
dotnet cheese changes check --base origin/main     # CI on a PR; --skip when it has the no-changelog label
dotnet cheese changes preview                      # the pending notes
dotnet cheese version                              # next stable: latest vX.Y.Z tag bumped by the fragments
dotnet cheese version --nightly                    # X.Y.Z-nightly.YYYYMMDD[.N]
dotnet cheese version --changelog                  # CHANGELOG.md's newest version if untagged (a merged release PR)
dotnet cheese nightly [--keep 14] [--notes f.md]   # due=, version=, prune=, reason= (key=value lines)
dotnet cheese changes release [--version 1.0.0]    # CHANGELOG.md section, fragments deleted (.gitkeep kept), prints the version
dotnet cheese changes notes [1.0.0]                # a section of CHANGELOG.md (default: newest): the release notes
```
- A fragment's first paragraph is its entry (it may be wrapped); further paragraphs are detail, indented under the
  entry. Front matter keys other than `type` and `breaking` are errors, so typos don't pass silently.
- Only tags `v<semver>` count; the latest **stable** one is the base. Before the first release the base is 0.0.0.
- `changes check` compares `<base>...HEAD`, so CI needs the base commit (`fetch-depth: 0`). Every fragment must parse,
  even with `--skip`.
- `release` refuses without fragments unless `--version` is given; it then writes "No user-visible changes.".
- `nightly` only decides: `due=false` when HEAD already has a release tag; `prune` lists the nightly tags beyond the
  newest `--keep` (counting the new one). The workflow publishes and deletes (ADR 0014, platform boundary). `--notes`
  writes the pending fragments and the commits since the last release tag.
- Exit codes: 0 done, 1 a problem in the repo (on stderr), 2 a usage error.

## publish
```sh
dotnet cheese publish -r linux-x64                     # artifacts/publish/linux-x64/, then the size budget
dotnet cheese publish -r win-x64 --version 1.2.3 -o "$RUNNER_TEMP/publish"   # -o must be new or empty
dotnet cheese publish -r linux-x64 --distro            # + distroProperties, into artifacts/publish/linux-x64-distro/
```
`dotnet publish` of `app.project` in Release for one RID, then the folder's size against `sizeBudgetMB` (R8). Over the
budget exits 1 (on GitHub Actions also as an `::error::` annotation); a RID without a budget is measured and reported.
Sizes are the sum of the files' lengths in MB of 10^6 bytes. Native AOT does not cross-compile between operating
systems, so publish runs on the RID's OS.

The `cheese.json` fields it reads (ADR 0014; all fields: [below](#all-cheesejson-fields)):
```json
{
  "app": { "project": "src/CheeseGit.App" },
  "rids": ["linux-x64", "linux-arm64", "win-x64", "win-arm64", "osx-arm64", "osx-x64"],
  "sizeBudgetMB": { "linux-x64": 60 }
}
```
- `distroProperties` (MSBuild properties of `--distro`) defaults to `CheeseUpdater=false`; an app lists only more or
  other values.
- `rids` defaults to the six of `packaging-distribution.md`; `-r` must be one of them. A budget for a RID outside the
  list is an error.
- Set a budget once a RID has been measured, with about 10% headroom.

## package and manifests
```sh
dotnet cheese package -r linux-x64 --version 1.2.3 [--notes notes.md] [--previous prev/] [-o dir]
dotnet cheese manifests --version 1.2.3 [--allow-missing] artifacts/package/linux-x64/releases
```
`package` builds every format of one RID on that RID's OS into `artifacts/package/<rid>/releases/`
(packaging-distribution.md):

| OS | What it runs | Release files |
|---|---|---|
| all | `publish` + size budget, then `dotnet vpk pack` (channel `<rid>`, or `<rid>-nightly` for a nightly version; a delta against `--previous`) | `<packId>-<version>-<channel>-full.nupkg` (+ delta), `releases.<channel>.json` |
| Linux | a second publish with `distroProperties`; nfpm, or `docker.io/goreleaser/nfpm` through podman/docker | `<packId>-<channel>.AppImage`, `<linuxName>-<version>-linux-<arch>.tar.gz` (licences: the repo's `LICENSE`, `THIRD-PARTY-NOTICES.md` and any `*COPYING*`/`LICENSE*` file the publish brings; the app's file types, `packaging/linux/<id>.mime.xml`, in `share/mime/packages/<id>.xml`), `.deb`, `.rpm` |
| macOS | `ditto`, `hdiutil`; `codesign` and `notarytool` when `VPK_SIGN_APP_IDENTITY` / `VPK_NOTARY_PROFILE` are set | `.pkg`, `<packId>-<channel>-Portable.zip`, `<packId>-<version>-<rid>.dmg` |
| Windows | — | `<packId>-<channel>-Setup.exe`, `<packId>-<channel>-Portable.zip` |

- Needs: `vpk` in the app's `dotnet-tools.json`; Linux: `mksquashfs` (AppImage) and nfpm or podman/docker for
  `.deb`/`.rpm` (skipped with a warning locally, an error when `CI=true`); Windows: the MSVC linker for AOT.
- Signing goes through vpk's own variables (`VPK_SIGN_*`); no secret passes through `cheese`.
- Velopack's authors come from MSBuild `Authors` (the SDK sets `CheeseSolutions contributors`).

`manifests` fills every `packaging/**/*.in` into `<dir>/manifests/<path without .in>`. Tokens: `@VERSION@`, `@DATE@`
(UTC), `@SHA256_LINUX_X64@`/`_ARM64@` (distro tarballs), `@SHA256_WIN_X64@`/`_ARM64@` (`Setup.exe`, upper case for
winget), `@SHA256_OSX_ARM64@`/`_X64@` (`.dmg`); `@SUMMARY@`, `@DESCRIPTION@` (the description's
paragraphs on one line) and `@TAGS@` (the keywords as a YAML list) from the AppStream metainfo (R31). Text tokens are
escaped for their place: YAML templates put them inside single quotes, a `PKGBUILD` inside shell single quotes;
`@TAGS@` stands alone (`Tags: @TAGS@`). A token left over (a missing file or an unknown token) is an error;
`--allow-missing` makes it a warning, for a local build of one OS.

`package` also takes the packaging metadata from the metainfo: the packaged desktop file gets `Name`,
`Comment` (the summary), `Categories` and `Keywords` (the committed one has the rest: `GenericName`, `Exec`, `Icon`,
`MimeType`, ...), `nfpm.yaml`'s `@SUMMARY@`/`@DESCRIPTION@` are filled into a copy, and the AppImage's category is the
metainfo's first.

## sync and readme
```sh
dotnet cheese sync [repo] [--check]      # the hub-owned files
dotnet cheese readme [repo] [--check]    # README.md's cheese:* blocks
```
Both write files and never commit: review the diff and commit it in a PR. `--check` writes nothing and exits 1 when
something would change. They fix what doctor reports as `managed-file`, `community-file` and `readme-block`.

- `sync` writes `.editorconfig`, `.gitattributes`, `.github/workflows/dco.yml`, `.github/workflows/changelog-label.yml`, `.github/workflows/nightly.yml` and `nightly-watch.yml` (their
  hub workflow ref at the repo's `cheesesolutions.build` pin), `changes/unreleased/.gitkeep`, `.claude/suite.md` and
  `.claude/settings.json` exactly as in the hub's `templates/`,
  and `CONTRIBUTING.md`, `SECURITY.md` and `CODE_OF_CONDUCT.md` with `{{App}}` = `CheeseAppName`. A file excepted in
  `cheese.json` (`managed-file:<path>`, `community-file:<file>`) is skipped; any other local change is overwritten. A
  deliberate change goes into the hub's copy, or becomes an exception with its reason. Version pins and the thin
  workflow callers are not synced.
- `readme` regenerates the inside of each `<!-- cheese:NAME -->` … `<!-- /cheese:NAME -->` block; text outside them is
  the app's own. It never adds a block: a missing one is an error. What the blocks hold:
  - `badges`: CI; Latest release once a stable `vX.Y.Z` tag exists; Nightly when `.github/workflows/nightly.yml`
    exists; License; Platforms from `rids`.
  - `install`: "Not yet: there are no releases" before the first stable tag; then the download link and the table
    (Windows, macOS, Linux, as far as `rids` has them). Channels in `channels` are recommended; the standard ones
    that are not live are listed as "not yet". A nightly line when `nightly.yml` exists.
  - `footer`: the licence line and the CheeseHub link.
- Every input is local: `CheeseAppName`, `app.repo`, the git tags, the workflow files, `rids`, `channels`.
- An app moving to a hub version with new doctor checks runs both in the same PR, so `doctor --strict` stays green.

## repo
```sh
dotnet cheese repo create [--public] [--local]   # local repo + first commit if missing, then the GitHub repo
dotnet cheese repo protect [--exclude <text>]    # vulnerability reporting + branch protection on main
dotnet cheese repo check                         # the live settings against docs/guides/repo-settings.md
```
The settings of [repo-settings.md](repo-settings.md) as code (ADR 0019), through the GitHub CLI (`gh`, logged in as an
org admin). The repo is `app.repo`, else `CheeseSolutions/<CheeseAppName>`. `dotnet new cheese-app` runs `create` as a
post-action (`--repo false`: `create --local`).
- `create`: without `.git`, `git init -b main` and a signed-off first commit of everything. Then (unless `--local`)
  `gh repo create` (private unless `--public`) with `main` pushed, and squash merge only + delete head branches (D14).
- `protect`: public repos only (GitHub Free). Turns on private vulnerability reporting (R29) and protects `main` (D17):
  the required checks are the jobs of the newest finished `ci.yml` run on `main` (of the last 10, re-runs included) in which every job not excluded passed
  (skipped jobs are left out), plus `dco` (which runs on PRs only),
  pinned to GitHub Actions. Run it after the first green CI on `main`, with `--exclude macos`: macOS jobs are not
  required ([repo-settings.md](repo-settings.md)). Re-run it when the CI jobs change.
- `check`: exit 1 when a merge setting, vulnerability reporting or the protection differs; private repos are only
  checked for the merge settings.

## packages
```sh
dotnet cheese packages check [--fleet <file>] [--site <url>]                  # prints changed=, tags=, reason=
dotnet cheese packages build --key <fingerprint> -o <dir> [--fleet <file>] [--site <url>]
```
The signed apt/dnf repository of `CheeseSolutions/packages` (ADR 0020, [linux-distribution.md](linux-distribution.md)).
Not an app command: it runs in that repo's workflow. The apps come from `fleet.json` (default: the hub's, through
`gh`), skipping `on-hold`, each with its newest stable GitHub release (`gh api …/releases/latest`).
- `check`: compares those tags with `<site>/state.json` (through `curl`). `changed=true` when they differ or there is
  no state yet.
- `build`: needs `gh`, `apt-ftparchive`, `createrepo_c`, `rpmsign` and `gpg`, and the key in the gpg keyring. The
  passphrase comes from `PACKAGES_GPG_PASSPHRASE`. It writes the whole site into an empty `<dir>`. The site URL
  (default `https://cheesesolutions.github.io/packages`) goes into `cheesesolutions.repo` and `index.html`.

## flatpak
```sh
dotnet cheese flatpak check [--fleet <file>] [--site <url>]          # prints changed=, tags=, reason=
dotnet cheese flatpak build --arch x86_64|aarch64 --repo <dir> [--all] [--fleet <file>] [--site <url>]
dotnet cheese flatpak publish --key <fingerprint> --repo <dir> [--repo <dir>…] -o <dir> [--failures <file>] [--fleet <file>] [--site <url>]
```
The signed Flatpak repository of `CheeseSolutions/flatpak` (ADR 0021). Runs in that repo's workflow. Only apps with
an `appId` in `fleet.json` and a `packaging/flatpak/<app-id>.yml.in` on their default branch count.
- `check`: as `packages check`, against `<site>/state.json` (default site `https://cheesesolutions.github.io/flatpak`).
- `build`: only for the apps whose newest release is not in `<site>/state.json` yet (`--all`: every app), fills each template (`@VERSION@`, `@DATE@`, `@SHA256_LINUX_X64@`, `@SHA256_LINUX_ARM64@` from the
  release's asset digests; any other token is an error) and runs `flatpak-builder --repo` for one architecture, on a
  machine of that architecture. Needs `gh`, `flatpak-builder` and a user `flathub` remote for the runtime.
  A failed app does not stop the others; the command fails only when every build failed. What was built goes into
  `<repo>/cheese-build.json`, which `publish` needs.
- `publish`: needs `flatpak`, `ostree` and `gpg`, with gpg-agent holding the key's passphrase. An app's
  new build counts only when every `--repo` has it at the same tag; every other live app of the fleet keeps its published
  build, pulled from `<site>/repo` and checked against the key (ADR 0027). Signs the new commits and the summary, and writes `repo/`, `cheesesolutions.flatpakrepo`, one
  `<app-id>.flatpakref` per app (with `RuntimeRepo` = Flathub), `cheesesolutions.asc`, `state.json` (the versions in
  the repo) and `index.html`. `--failures` gets one line per app whose new release was not published.

## site
```sh
dotnet cheese site build -o <dir> [--fleet <file>]
```
The download page of `cheesesolutions.github.io` (ADR 0022). For every app in `fleet.json` that is not on hold and has
a stable release: name, summary and accent from `fleet.json`, the release's tag, date and files, the live channels
from `cheese.json` on the app's default branch, and the icon (the README's first image). It writes `index.html` and
`.nojekyll` into an empty `<dir>`. The page shows the visitor's platform first and highlights the download for their
architecture; tabs switch platform. A channel whose install command does not update an installed app (Flatpak) shows
its update command as well.

## fleet
Run in the hub (it reads `fleet.json` there), from source so it is always the hub's own version:
```sh
alias cheese-fleet='dotnet run --project src/CheeseSolutions.Build -- fleet'   # in the hub
cheese-fleet clone                      # gh repo clone each app missing at its localPath
cheese-fleet status [--fetch] [--no-prs]
cheese-fleet run -- dotnet cheese doctor --strict
cheese-fleet pr --branch hub/<slug> --title "<title>" [--body-file <md>] [--trailer "<Key: value>"] [--include <path>] [--base main]
```
- Every command takes `--app <name>` (repeatable) to narrow the set; apps `on-hold` are left out unless named, and
  `--fleet <file>` uses another `fleet.json` (ADR 0023).
- `status`: one line per app: branch, uncommitted changes, ahead/behind its upstream, the hub pins (`hub X.Y.Z`, or
  `hub MIXED …` when out of lockstep, as doctor's `hub-lockstep`), open PRs (`gh pr list`).
- `run`: the command in each app's folder; exit 1 when it failed in any app (all apps still run).
- `pr`: in each app with uncommitted changes on `--base`: a new branch, one commit of the changes to tracked files and
  of the untracked files `--include` names (a file or a folder above it); an app with
  any other untracked file is skipped, so a stray key or local `nuget.config` never rides along (`-s`, plus the
  trailers; the body file becomes the commit body too), push to `origin`, `gh pr create`; the clone goes back to
  `--base`. Apps without changes are skipped; an app on another branch, or with the branch already there, is
  reported and left alone. It **never merges**. Git and `gh` run as the caller.

### All `cheese.json` fields
| Field | Used by | Default |
|---|---|---|
| `exceptions` | doctor | none |
| `app.project` | publish, package, manifests | required |
| `app.id` | package (Linux, macOS) | required there |
| `app.packId` | package, manifests | `CheeseAppName` |
| `app.linuxName` | package, manifests | `CheeseAppName` in lower case |
| `rids` | publish, package, readme; the release and nightly build matrix (`app-release.yml`, unless the caller passes `build-matrix`) | the six standard RIDs |
| `sizeBudgetMB` | publish, package | none (measured only) |
| `distroProperties` | publish `--distro`, package (Linux) | `{"CheeseUpdater": "false"}`; the file's entries are added or override |
| `app.repo` | readme, doctor | `CheeseSolutions/<CheeseAppName>` |
| `channels` | readme, site, doctor | `apt` = the Linux name and `flatpak` = the app id when `packaging/flatpak/<id>.yml.in` exists (`""` leaves one out): the live install channels and their ids, any of `winget`, `homebrew`, `flatpak`, `flathub`, `aur`, `apt` (e.g. `{"winget": "CheeseSolutions.CheeseGit"}`) |

## Developing
```sh
dotnet test --project tests/CheeseSolutions.Build.Tests
dotnet run --project src/CheeseSolutions.Build -- doctor ../localfm
dotnet pack src/CheeseSolutions.Build -c Release     # artifacts/packages/; tools/sdk-smoke.sh installs it, runs doctor
                                                     # and packages the smoke app for this machine's RID
```
The command line is in `src/CheeseSolutions.Build/Cli.cs` (System.CommandLine); each command's logic is in its own
class, and external programs go through `IProcessRunner`, which the tests replace (`FakeRunner`). To try a locally
packed tool, install it with a separate package cache (`NUGET_PACKAGES=<empty folder>`), as
`tools/sdk-smoke.sh` does. A local build installed into `~/.nuget/packages` under a version that is later released
keeps running instead of the published one: delete `~/.nuget/packages/cheesesolutions.build/<version>` if that
happened.
