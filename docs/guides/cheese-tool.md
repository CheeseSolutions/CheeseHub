# The `cheese` tool

`CheeseSolutions.Build` is the suite's dotnet tool (ADR 0003): `dotnet cheese <command>`. Commands: `doctor`
(ADR 0013), `changes` and `version` (ADR 0014; from 0.3.0). Source: `src/CheeseSolutions.Build`. It is released with `CheeseSolutions.Sdk` at the same version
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
| `tfm` | R4 | a project targets something other than `net11.0` or `net11.0-<platform>` |
| `sdk-override:<Property>` | R24 | `Directory.Build.*` or a project sets a property the SDK's `Sdk.props` sets (the message names every file) |
| `package-override:<Package>` | R6 | `Directory.Packages.props` moves a baseline package with `PackageVersion Update` |
| `tests` | R14 | no test projects under `tests/` |
| `test-runner` | R15 | `global.json` doesn't select `Microsoft.Testing.Platform` |
| `test-framework` | R15 | a test project references xUnit v2, `Microsoft.NET.Test.Sdk`, the VSTest runner or coverlet |
| `managed-file:<path>` | R24 | `.editorconfig`, `.gitattributes` or `.github/workflows/dco.yml` is missing or differs from the hub's `templates/` (line endings ignored) |
| `community-file:<file>` | R29 | `CONTRIBUTING.md`, `SECURITY.md` or `CODE_OF_CONDUCT.md` is missing or differs from the template with `{{App}}` = `CheeseAppName` |
| `license` | R3 | `LICENSE` is missing or not the GPL v3 text |
| `app-icon` | R17 | no project sets `CheeseAppIcon` |
| `readme` | R23 | no `README.md` |
| `ai-docs` | R20 | no `CLAUDE.md` |
| `changelog` | R26 | no `changes/` folder |
| `layout` | R25 | no `src/` or no `.slnx` in the root |
| `layout-root-scripts` | R25 | `*.sh` or `*.ps1` in the root (they go in `tools/`) |
| `cheese-tool` | R11 | `dotnet-tools.json` doesn't pin `cheesesolutions.build` |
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

## changes and version (from 0.3.0)
They run in the repo root and need git. Fragments: `changes/unreleased/<slug>.md` ([versioning-changelog.md](../standards/versioning-changelog.md)).

```sh
dotnet cheese changes add --type fixed --summary "Long lines in the diff view wrap."   # [--slug s] [--breaking]
dotnet cheese changes check --base origin/main     # CI on a PR; --skip when it has the no-changelog label
dotnet cheese changes preview                      # the pending notes
dotnet cheese version                              # next stable: latest vX.Y.Z tag bumped by the fragments
dotnet cheese version --nightly                    # X.Y.Z-nightly.YYYYMMDD[.N]
dotnet cheese changes release [--version 1.0.0]    # CHANGELOG.md section, fragments deleted, prints the version
dotnet cheese changes notes [1.0.0]                # a section of CHANGELOG.md (default: newest): the release notes
```
- A fragment's first paragraph is its entry (it may be wrapped); further paragraphs are detail, indented under the
  entry. Front matter keys other than `type` and `breaking` are errors, so typos don't pass silently.
- Only tags `v<semver>` count; the latest **stable** one is the base. Before the first release the base is 0.0.0.
- `changes check` compares `<base>...HEAD`, so CI needs the base commit (`fetch-depth: 0`). Every fragment must parse,
  even with `--skip`.
- `release` refuses without fragments unless `--version` is given; it then writes "No user-visible changes.".
- Exit codes: 0 done, 1 a problem in the repo (on stderr), 2 a usage error.

## Developing
```sh
dotnet test --project tests/CheeseSolutions.Build.Tests
dotnet run --project src/CheeseSolutions.Build -- doctor ../CheeseFM
dotnet pack src/CheeseSolutions.Build -c Release     # artifacts/packages/; tools/sdk-smoke.sh installs and runs it
```
To try a locally packed tool, install it with a separate package cache (`NUGET_PACKAGES=<empty folder>`), as
`tools/sdk-smoke.sh` does. A local build installed into `~/.nuget/packages` under a version that is later released
keeps running instead of the published one: delete `~/.nuget/packages/cheesesolutions.build/<version>` if that
happened (it did with 0.2.0).
