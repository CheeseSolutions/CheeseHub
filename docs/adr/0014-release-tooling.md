# 0014 — Release tooling: `cheese` commands, `cheese.json` and reusable workflows
**Status:** Accepted (2026-12-07)

## Context
ADR 0003 moves build, package and release logic into the `cheese` tool, and ADR 0004 sets the cycle: fragments, a
nightly and a manual stable release. Each app still carries its own scripts (CheeseGit: `tools/package.sh`/`.ps1`,
`check-size.sh`, `size-budget.txt`, `packaging/fill.sh`), and its release notes are pasted into `release.yml` as base64.
P3 replaces them, with CheeseGit as the pilot. This ADR fixes the command surface, the configuration and how apps pin the
shared workflows, so the P3 steps build against one design.

## Decision

### Commands
All run from the repo root and work the same locally and in CI. The command line is parsed by System.CommandLine
(user, 2026-12-07: the tool keeps growing subcommands and options); `cheese --help` and `cheese <command> --help` list
everything. Exit codes for every command: 0 done, 1 a problem in the repo or a failed step, 2 a usage error.

| Command | Does |
|---|---|
| `cheese changes add --type <t> --summary <text>` | Writes a fragment `changes/unreleased/<slug>.md` |
| `cheese changes check --base <ref> [--skip]` | Fails when `src/` changed since `<ref>` and no fragment was added. CI passes `--skip` for the `no-changelog` label |
| `cheese changes preview` | Prints the pending notes (Markdown) |
| `cheese changes release [--version <v>]` | Works out the version, prepends its `CHANGELOG.md` section, deletes the fragments and prints the version |
| `cheese changes notes [<v>]` | Prints a version's `CHANGELOG.md` section: the GitHub release body and the vpk release notes |
| `cheese version [--nightly]` | Prints the next version (`X.Y.Z`, or `X.Y.Z-nightly.YYYYMMDD[.N]`) |
| `cheese publish -r <rid> [--version <v>] [--distro]` | `dotnet publish` of the app project for a RID, then the size budget check |
| `cheese package -r <rid> --version <v> [--notes <f>] [--previous <dir>]` | Publishes and builds every format the RID's OS has (`packaging-distribution.md`): vpk with a delta against `--previous`, the Linux distro tarball, `.deb`/`.rpm` (nfpm, or its container), the macOS `.dmg`. Runs on the RID's OS |
| `cheese manifests --version <v> <dir>` | Fills `packaging/**/*.in` (Flatpak, AUR, winget, later Homebrew) with `@VERSION@`, `@DATE@` and `@SHA256_<OS>_<ARCH>@`, the checksums of the files in `<dir>` (distro tarballs, `Setup.exe`, `.dmg`). A token left over is an error |
| `cheese nightly` | Tells whether a nightly is due (`main` changed since the last nightly tag) and its version; lists the nightly tags beyond the newest 14, which the workflow deletes |
| `cheese sync` / `cheese readme` | Write the managed files that doctor checks; generate or check the README's standard sections (designed in their own P3 step) |

Signing keeps going through vpk's own environment variables (`VPK_SIGN_*`), so no secret passes through `cheese`.

### Versions
- The **only** version rule, suite-wide: a new stable version is above the latest stable release. The computed version
  (ADR 0004 bump rules) can be overridden with a higher one. App-specific floors and legacy steps are not supported.
- Nightly: `X.Y.Z-nightly.YYYYMMDD`, with `.N` for a second run on a day. The tag is `v<version>`, a GitHub prerelease,
  Velopack channel `<rid>-nightly`. Stable: tag `vX.Y.Z`, channel `<rid>`.

### `cheese.json`
Identity comes from MSBuild: `CheeseAppName` (title, default package id), `AssemblyName` (the executable), `Authors`
(Velopack's authors; the SDK's default is `CheeseSolutions contributors`) and the icons the SDK renders from
`CheeseAppIcon`. `cheese` reads them with `dotnet msbuild -getProperty`.
Everything else for packaging is in `cheese.json`, next to `exceptions` (ADR 0013):

```json
{
  "app": {
    "project": "src/CheeseGit.App",
    "id": "io.github.CheeseSolutions.CheeseGit",
    "packId": "CheeseGit",
    "linuxName": "cheesegit",
    "categories": "Development"
  },
  "rids": ["linux-x64", "linux-arm64", "win-x64", "win-arm64", "osx-arm64", "osx-x64"],
  "sizeBudgetMB": { "linux-x64": 60 },
  "distroProperties": { "CheeseGitUpdater": "false" },
  "exceptions": {}
}
```
- Defaults follow the standards: all six RIDs; Velopack `packId` = `CheeseAppName`; `linuxName` = `CheeseAppName` in
  lower case. `id` is required for Linux and macOS (desktop file, metainfo, icon names, bundle id).
- Files by convention: `packaging/linux/<id>.desktop` and `<id>.metainfo.xml` (its `<!-- @RELEASES@ -->` becomes
  the release entry), `packaging/linux/nfpm.yaml` (optional: `.deb`/`.rpm`), `LICENSE`, optional
  `THIRD-PARTY-NOTICES.md`, and `packaging/**/*.in` for `manifests`.
- A RID without a budget is measured and reported, not checked.
- `distroProperties` are the MSBuild properties for builds that the system's package manager updates (distro tarball, `.deb`, `.rpm`, AUR, Flatpak). Until P4's `CheeseSolutions.Updater`, each app names its own switch.
- Doctor validates the fields (`cheese-json`). A check that an app packages through `cheese` (an `app` section) comes with the app switch-over (P3 step 6), so it does not fail the `--strict` CI of apps that have not switched.

### Platform boundary
`cheese` never calls a hosting platform's API (user, 2026-12-07). It computes and builds: versions, notes, packages,
manifests, whether a nightly is due. The workflow YAML does the hosting operations: release PRs, tags, GitHub
releases, uploads, pruning (`gh`), downloading the previous release (`vpk download github`). Moving off GitHub then
means rewriting the YAML and the in-app updater's update source (P4), not the tool.

### Reusable workflows
- The hub holds `app-ci.yml` and `app-release.yml`. `app-release.yml` serves the nightly (`nightly: true`), the release
  PR, the release of a merged release PR and the dry run, so the build matrix is defined once (no `app-nightly.yml`).
  Each calls `dotnet cheese …` from the app's pinned tool, so its YAML stays thin.
- Apps reference them by the **hub release tag**, in lockstep with the SDK and the tool:
  `uses: CheeseSolutions/CheeseHub/.github/workflows/app-ci.yml@v0.3.0` (user, 2026-12-07). A hub release thus moves
  three pins at once (`global.json`, `dotnet-tools.json`, the workflow refs), and one bump PR per app proves them together.
  This replaces the `@v1` major tag of ADR 0010 and `ci.md`: a `v1` tag would start the hub's `v*` publish, and a moving
  tag could get ahead of an app's pinned tool.
- `app-release.yml` has a `dry_run` input: build every RID and upload the artifacts, but tag and release nothing.

### The release commit: a release PR (D23, user, 2026-12-07)
`cheese changes release` changes `CHANGELOG.md` and deletes fragments, and `main` requires a PR. So a stable release
takes two steps:
1. Running `release.yml` (optional version override) runs `cheese changes release` on a branch `release/vX.Y.Z` and
   opens the PR "Release vX.Y.Z". CI runs on it, and the maintainer reads the notes before merging.
2. Merging it starts the release: `CHANGELOG.md`'s newest section names a version that has no tag yet, so the workflow
   tags the merge commit, builds every RID and creates the GitHub release with `cheese changes notes` as its body.

The PR is opened with a token of the org's GitHub App **CheeseSolutions Release** (D24, user, 2026-12-07;
`docs/guides/release-app.md`): a PR opened with the workflow's `GITHUB_TOKEN` would trigger no workflow, so its required
checks would never run. The App has contents and pull-request write access and is on no bypass list. P6's cross-repo
pushes (Homebrew tap, `packages`) use the same App. Rejected: a personal access token (tied to one account, expires) and
dispatching CI on the release branch from the workflow (the required `dco` check only runs on PRs).

**Exception (2026-12-11):** winget. `winget-releaser` opens its PR to `microsoft/winget-pkgs` from a fork and only
accepts a classic PAT (fine-grained PATs and App tokens are not supported). `WINGET_TOKEN` is therefore a classic PAT
(`public_repo`, `workflow`) of the maintainer's account, an org secret limited to the app repos; the fork lives in the
`CheeseSolutions` org (the action's default `fork-user`). Setup: `docs/guides/winget.md`.

No token bypasses branch protection. The rejected alternative was a direct push through a GitHub App allowed to
bypass protection: one step, but an org App, its key as a secret and a bypass actor in every repo.

### `cheese sync` and `cheese readme` (step 8): Accepted 2026-12-07
Both write files in the app repo and never commit; the caller (a person, the `global-op` skill, later `cheese fleet`)
reviews the diff and opens the PR. `doctor` stays the check; these commands are the fix.

**`cheese sync [repo] [--check]`** writes the files `doctor` compares with the hub (one list, shared with doctor):
- Managed, copied exactly: `.editorconfig`, `.gitattributes`, `.github/workflows/dco.yml`, `changes/unreleased/.gitkeep`
  (added in 0.4.1: keeps the fragment folder through a release).
- Community, with `{{App}}` replaced: `CONTRIBUTING.md`, `SECURITY.md`, `CODE_OF_CONDUCT.md`.
- A file whose doctor id is in `cheese.json` → `exceptions` (`managed-file:<path>`, `community-file:<path>`) is left
  alone and reported as skipped. Any other difference is overwritten: a local change to a managed file either goes
  into the hub's copy or becomes an exception. No merging.
- Output: one line per file (`written`, `unchanged`, `skipped (exception)`). `--check` writes nothing and exits 1 when
  a file would change.
- Not synced: version pins (`global.json`, `dotnet-tools.json`, workflow `@vX.Y.Z` refs), which Renovate bumps
  (ADR 0010), and the thin workflow callers, which carry app-specific inputs.

**`cheese readme [repo] [--check]`** regenerates the inside of each `<!-- cheese:NAME -->` … `<!-- /cheese:NAME -->`
block of `README.md` and leaves everything outside them alone. Blocks:
- `badges`: CI (`ci.yml`); Latest release, only once a stable `v*` tag exists; Nightly, only when `nightly.yml`
  exists; License; Platforms from `rids`.
- `install`: before the first stable tag, "Not yet: there are no releases. Build from source (see
  [Development](#development))."; after it, the download link and the table for the platforms in `rids`. Channels
  listed in `cheese.json` → `channels` are named as recommended; the standard ones that are not are listed as
  "not yet".
- `footer`: the licence line and the link to CheeseHub.
- Inputs, all local (platform boundary): the app name (MSBuild `CheeseAppName`), the GitHub repo (`cheese.json` →
  `app.repo`, default `CheeseSolutions/<CheeseAppName>`), the git tags, the workflow files, `rids`, `channels`.
- A missing block is an error naming it; the tool never adds a block itself. `--check` exits 1 when a block would change.

New `cheese.json` fields: `app.repo` (optional) and `channels` (optional object, the live distribution channels and
their ids: `winget`, `homebrew`, `flathub`, `aur`, `apt`; e.g. `{"winget": "CheeseSolutions.CheeseGit"}`). Until P6
none are live.

Doctor gains `readme-block:<name>` (missing or stale, = `cheese readme --check`) and `readme-sections` (the standard
headings Features, Screenshots, Install, Updating, Development, Contributing, License, in order). Because CI runs
`doctor --strict`, the PR that moves an app to the hub version with these checks also runs `cheese readme` and
`cheese sync`.

## Consequences
- Per-app scripts disappear. What differs between apps is data (`cheese.json`, `packaging/`), so a new app needs no copy
  of release logic.
- A workflow fix needs a hub release and a bump PR in each app, which Renovate opens (P7).
- `package` still needs each OS's tools (MSVC linker, `hdiutil`, `mksquashfs`, nfpm or a container engine). `cheese`
  reports what is missing; it does not install it.
- Old installs of an app's predecessor that read other release assets (CheeseGit's Tauri `latest.json`) stop finding
  updates. Accepted (user, 2026-12-07).
