# Roadmap

Current phase: **P4** (2026-12-09: step 1 done, hub 0.7.0): P1–P3 done for CheeseGit, CheeseFM and CheeseCAD; RiffRind on hold. Hub stable `v0.7.0` on nuget.org; every app pins it. Start at **Where we left off** below.

| Phase | Goal | Exit criteria |
|---|---|---|
| **P0 Hub bootstrap** ✅ | Standards, ADRs, assessments, migration checklists, skills, guides | This repo committed; `assess-app` works in a fresh session |
| **P1 Identity** ✅ | Org repos (transfer CheeseGit; push the others), rename LocalFM → CheeseFM, app ids, GPL relicense, DCO, branch protection, standard READMEs (placeholder icons OK), icon concepts; hub published as a plugin marketplace | Every app lives under CheeseSolutions with its final name, id and license |
| **P2 SDK & conventions** ✅ | `CheeseSolutions.Sdk` (props/targets, package baseline, IconGen), managed `.editorconfig`, net11 / C# 15, xUnit v3 / MTP, `cheese doctor` (warn mode) | CheeseGit pilot green on net11, then the other apps |
| **P3 Build tool & CI** ✅ | `cheese` publish/package/changes/release/nightly/sync/readme; reusable workflows at the hub release tag (`@vX.Y.Z`) | CheeseGit nightly and stable via the tool; the per-repo scripts are deleted |
| **P4 Runtime packages** | Theme tokens + Avalonia theme + icons, Platform (paths, settings, logging), Updater, Avalonia controls | CheeseGit and LocalFM consume them; CheeseCAD's colours are tokenized; RiffRind uses the C# tokens |
| **P5 Template** | `dotnet new cheese-app` | Hub CI smoke test passes on 3 OSes; doctor is clean |
| **P6 Distribution & site** | Flathub, AUR, winget, Homebrew tap, signed apt/dnf repo, signing (D5/D6), dashboard site | Install of every app tested on each channel |
| **P7 Global ops** | Renovate on all repos, `cheese fleet`, playbooks exercised once (e.g. Avalonia bump) | One real suite-wide change shipped through the mechanism |

Side quest: a TUnit spike on `CheeseGit.Core.Tests` (results go in `work/spikes/tunit.md`).

## Order inside P2 (agreed with the user, 2026-12-06)
CheeseGit pilots; one item = one branch = one PR; each push/PR/merge in an app repo needs the user's OK.
1. ✅ (PR #17, merged 2026-12-06) CheeseGit layout move to the standard (`docs/standards/repo-layout.md`): today everything, including
   scripts and packaging, is under `src/` (`src/CheeseGit.slnx`, `src/Directory.Build.*`, `package.sh`, `size-budget.txt`,
   …). Target: `src/` projects, `tests/` test projects, `tools/IconGen`, scripts and solution at the root. Moves only.
   Watch CI paths, `package.*`, `release.yml` and docs that name `src/...`.
2. ✅ (PR #18, merged 2026-12-06) Central package versions (`Directory.Packages.props`).
3. ✅ (PR #19, merged 2026-12-06) `CheeseGit.Core.Tests` xUnit v2 → xunit.v3 on MTP. `App.Tests` used the xunit.v3 packages but still ran through VSTest; both suites move to MTP.
4. ✅ (PR #20, merged 2026-12-06; race fix #21) .NET 11 (ADR 0006): `global.json` `11.0.100` + `latestFeature`, `net11.0`, drop `LangVersion`; re-check the ILCompiler
   CVE pin in `Directory.Build.targets`, AOT, the size budget and a Velopack update.
5. ✅ (`templates/.editorconfig`; CheeseGit PRs #23 formatting, #24 enforcement, merged 2026-12-06) Suite `.editorconfig`, then a formatting-only PR (drops `this.`, D4).
6. ✅ (hub, 2026-12-07; ADR 0012, `docs/guides/sdk.md`) Hub: `CheeseSolutions.Sdk` 0.1.0 (props/targets, package baseline, IconGen
   rendering the master SVG) with hub CI and a smoke test. CheeseGit verified against it locally (throwaway clone).
   **Published 2026-12-07:** `v0.1.0` on nuget.org via trusted publishing (`publish.yml`); verified by building CheeseGit
   from nuget.org alone. CheeseGit on the SDK: PR #25, merged 2026-12-07.
7. ✅ (hub, 2026-12-07; ADR 0013, `docs/guides/cheese-tool.md`) `cheese doctor` (warn) in the `cheese` tool, `CheeseSolutions.Build`. **Released 2026-12-07** as hub `v0.2.0` (SDK 0.2.0 + `CheeseSolutions.Build` 0.2.0 on nuget.org, verified by installing both from nuget.org alone).

## Order inside P3 (agreed with the user, 2026-12-07; done 2026-12-08)
CheeseGit pilots; same working pattern as P2. Design: ADR 0014.
1. ✅ Hub: ADR 0014 (commands, `cheese.json`, workflow refs = hub release tag, release PR = D23). Accepted 2026-12-07.
2. Hub ✅ (2026-12-07, unreleased: ships in hub 0.3.0): `cheese changes` (add/check/preview/release/notes) + `cheese version`. CheeseGit PR (after 0.3.0, or with step 6): backlog → fragments, fragment check in CI.
3. Hub ✅ (2026-12-07, ships in 0.3.0): `cheese publish` + size budget from `cheese.json` (CheeseGit linux-x64: 56.8 MB of 60, same as `check-size.sh`). CheeseGit PR (after 0.3.0): `cheese.json`, the `size` job uses it; delete `check-size.sh`, `size-budget.txt`.
4. Hub ✅ (2026-12-07, ships in 0.3.0): `cheese package -r <rid>` + `cheese manifests` (replace `package.sh`/`.ps1`, `fill.sh`); the tool's CLI moved to System.CommandLine. Verified: CheeseGit linux-x64 end to end on a clone (AppImage, nupkg, tarball, deb, rpm; metainfo validates); hub CI packages the smoke app on all three OSes. CheeseGit's switch (step 6) renames its manifest tokens (`@SHA256_X64@` → `@SHA256_LINUX_X64@`, `@SHA256_ARM64@` → `@SHA256_LINUX_ARM64@`).
5. ✅ Hub: reusable `app-ci.yml`, `app-release.yml` (nightly, release PR, release, dry run; no separate `app-nightly.yml`), `cheese nightly`; hub release `v0.3.0` (🔐). Built and linted 2026-12-07. **`v0.3.0-preview.1` published** (2026-12-07) for the CheeseGit trial; `v0.3.0` follows once CheeseGit's CI, nightly dry run and release dry run are green (step 6). Needs the release GitHub App (D24): the user creates it from `docs/guides/release-app.md` (🔐).
6. ✅ (PRs #30–#32) CheeseGit PR: thin `ci.yml`/`nightly.yml`/`release.yml` at `@v0.3.0`; delete the scripts; a release dry run. The 0.6.2 floor and the `latest.json` carry-forward go away.
7. ✅ (PRs #33–#38; nightlies 1–2 and **0.9.0** published 2026-12-08; nightly → nightly update verified on Linux) CheeseGit PR: nightly opt-in (a nightly install stays on `<rid>-nightly`). First nightly, a Velopack update check, then the first stable release through `cheese` (🔐).
8. ✅ Hub (2026-12-07, ships in 0.4.0): `cheese sync` and `cheese readme` (design in ADR 0014). `--check` on the apps: sync finds all six files identical in CheeseGit, CheeseFM, CheeseCAD; readme would add CheeseGit's Nightly badge and line, nothing for CheeseFM; CheeseCAD needs `"rids"` (Linux, Windows) in `cheese.json` and its AppImage-script sentence moved out of the install block. Rolled out with each app's 0.4.0 bump PR.

Optional before step 7 (🔐): a test release to prove an installed 0.8.2 updates to a .NET 11 build (macOS: new bundle id).

**RiffRind is on hold** (see `work/decisions.md`). Nothing happens in that repo until the user resumes it.

## Where we left off (2026-12-09)

### ▶ Start here
- **P1–P3 are done** for CheeseGit, CheeseFM and CheeseCAD (RiffRind on hold). Each app builds, tests, releases and
  publishes nightlies through the hub's `cheese` tool and reusable workflows; their own build scripts are gone.
  Per-app history and follow-ups: `work/migrations/<app>.md`; every decision: `work/decisions.md`.
- **Releases** (all 2026-12-08, six RIDs each): CheeseGit **0.9.0**, CheeseFM **0.3.0** (Velopack packId still `LocalFM`;
  LocalFM 0.2.0 → 0.3.0 update verified on Linux), CheeseCAD **0.1.0** (first release; simple in-app updater).
- **Hub versions:** latest stable **`v0.5.0`**; **`v0.6.0-preview.2`** is on nuget.org (MIME types in the distro
  tarball; `app-release.yml` works without manifest templates). `main` has nothing else unreleased but docs. Local
  builds default to 0.6.0. Pins: CheeseGit and CheeseFM `0.5.0`, CheeseCAD `0.6.0-preview.2`.

### Next, in order
1. **Check the first scheduled nightlies.** 2026-12-09: the 02:17 UTC schedule fired for **no** app; CheeseCAD's
   first nightly by hand passed as "not due" (`main` = v0.1.0). Check again on 2026-12-10:
   `gh run list -R CheeseSolutions/<App> --workflow nightly.yml --limit 3` for CheeseGit, CheeseFM, CheeseCAD. A run
   that says "not due" (nothing changed on `main` since the last nightly) is a pass. If no scheduled run exists at
   all, start one by hand and look at GitHub's schedule behaviour again.
2. **Hub `v0.6.0` at `9d1315f`** (the last commit before P4 code; `main` defaults to 0.7.0 since 2026-12-09), then pin PRs for all three apps (same 5 lines each: `global.json`, `dotnet-tools.json`, the three
   workflow refs). The user pushes the tag:
   `git tag -a v0.6.0 9d1315f -m "Hub 0.6.0: MIME types in the distro tarball; app-release without manifest templates; cache-warming guidance for long native builds" && git push origin v0.6.0`.
   Wait for nuget.org's registration index (5–50 min) before restoring.
3. **P4 runtime packages for all apps** (the user wants it ASAP): **ADR 0016 accepted 2026-12-09.** Step 1 hub code
   done 2026-12-09 (`CheeseSolutions.Platform`, `.Updater`, `.Updater.Velopack`, tests, smoke test green on Windows):
   `v0.7.0-preview.1` tagged; CheeseGit PR #42 merged; `v0.7.0-preview.2` tagged at `4eedb88`; **CheeseFM PR #26 merged** (nightly `0.4.0-nightly.20261209`, Windows update test passed); **CheeseCAD PR #20 + #21 merged** (nightly `0.2.0-nightly.20261209` on all six RIDs). Step 1 done for all three apps. Hub **`v0.7.0`** tagged at `c7e8e4d` (user, 2026-12-09); all three apps pinned to 0.7.0 (CheeseGit #44 `a74f21b`, CheeseFM #27 `dcbc8fd`, CheeseCAD #22 `ad230d3`, merged with the user's OK). **P4 step 2** (`CheeseSolutions.Theme` tokens): palette proposal for review (2026-12-09, page https://claude.ai/artifact/BJDNGTL5Kvrri6VDbHgnzk, private to the user): one zinc neutral scale, 5 accents (amber, rose, blue, violet, teal), warning → orange, shared code and series colours, CheeseCAD app tokens. Accepted (D28, ADR 0017); `theme/tokens.json` written. `CheeseSolutions.Theme` package done on `main` (generated from tokens.json, 27 tests incl. contrast; light danger → `#d02525`, light series 6 → `#b88003` to pass); hub default version 0.8.0. `v0.8.0-preview.1` tagged (user). `CheeseSolutions.Avalonia` theme (`CheeseTheme`, `ThemeKeys`, 9 headless tests) on `main`; suite enum renamed `ThemeVariant` → `PaletteVariant` (clashed with Avalonia's). `v0.8.0-preview.2` published. CheeseCAD PR #23 (palette, Light + High contrast) merged. Next: CheeseGit (in progress), then CheeseFM (gains Light + High contrast); then CheeseCAD. Original plan: the CheeseGit PR (size budget 60 → 64 MB, banner "Restart now" /
   "When I quit", config folder moves to `CheeseHub/CheeseGit`), then CheeseFM, CheeseCAD. First a design ADR for approval (packages, what each
   takes from which app, order). Suggested order: **`CheeseSolutions.Updater` first** (three copies now: CheeseGit,
   CheeseFM, CheeseCAD's simple one; nightly channel and apply-on-startup off are shared logic), then theme tokens +
   icons, Platform (paths, settings, logging), Avalonia controls. Include the **CheeseFM in-app brand mark** (still
   LocalFM's blue note icon next to "CheeseFM", user 2026-12-08; `work/migrations/cheesefm.md` P4).

### Working mode
- One step at a time with options and a recommendation (CLAUDE.md). **P4 (2026-12-09):** Claude may push app branches
  and open PRs, but **every merge needs the user's explicit OK**; always give the PR link for review.
- Always asked first: releases (🔐), renames/relicensing/app-id changes, repo settings, new ADRs, hub tags.
- **Hub tags: the user pushes them** with `!` (Claude gives the exact command). **Branch protection changes** are also
  run by the user (Claude writes the JSON to the scratchpad and gives the `gh api -X PATCH` command); the tool
  classifier blocks both for Claude.
- Hub commits go straight to `main` without asking (CLAUDE.md). App repos: one branch per item, PR, DCO sign-off.
- **macOS checks are not required on any app** until the migrations are done (decision 2026-12-08; free-plan runner
  capacity). **Restore them at the end of P7** with the lists in `docs/guides/repo-settings.md`. A red macOS job is
  still looked at before merging; releases still need the macOS builds (re-run if a runner never comes).

### Open follow-ups (not blocking)
- CheeseCAD: ~100 MB of the Windows publish never reaches the packages (vpk drops `*.pdb`, most likely vcpkg's OCCT
  PDBs): leave them out of the publish so the size budget measures what ships. File associations on Windows/macOS.
  macOS never tried on a real Mac.
- CheeseFM: no APK until the user creates the `ANDROID_KEYSTORE_*` secrets (`docs/android.md` in CheeseFM).
  `ilammy/msvc-dev-cmd@v1` is still Node 20 (no newer release). A harmless MSVC `strncpy` warning in `ffmpeg.c`.
- CheeseGit: an update from an installed 0.8.2 on macOS (new bundle id) untested; Windows/macOS updates untested in
  general (Linux verified). Flaky tests: `work/migrations/cheesegit.md`.
- **Undecided:** "enforce for admins" in branch protection (refuses red merges even from admins, but removes the
  emergency bypass).

### Gotchas (so they cost no time again)
- **GitHub caches are per branch:** a cache saved on a PR is not visible to `main`. After merging a change to
  CheeseCAD's `native/`, `main`'s `native.yml` must finish (cold OCCT: 24 min to 1 h 15 min per RID) before a release
  or nightly can restore it; a cold build in the hub's 60-minute jobs fails.
- `macos-latest` (arm64) jobs often get no runner and are cancelled after ~15 min ("not acquired by Runner"): re-run.
- The GitHub API sometimes answers HTTP 502: watch loops must tolerate a failed call (`until s=$(gh api … 2>/dev/null)`).
- `gh workflow run` only works for a workflow that exists on the default branch (a new `release.yml` needs merging first).
- nuget.org: the flat container lists a new version before the registration index that `dotnet tool restore` and the
  SDK resolver read (5–50 min). Wait for `registration5-gz-semver2/<id>/index.json`.
- A stale `~/.dotnet/toolResolverCache/1/cheesesolutions.build` entry makes `dotnet cheese` say "Run dotnet tool
  restore" after a successful restore: delete that entry.
- Adding a label when opening a PR starts a second CI run that cancels the first: read the newest run.
- A tag push can hit a GitHub Actions incident (`startup_failure`): check githubstatus.com, wait, then delete and
  re-push the tag (only while nothing was published).
- Velopack keeps downloads per packId in `/var/tmp/velopack/<packId>/packages`, shared by every copy; clear it before
  and after an update test. All three apps turn Velopack's apply-on-startup off.
- An update test against a real library: isolate it (CheeseFM: `XDG_DATA_HOME=<scratch>`), use **When I quit**, then
  start the new version yourself with the same environment.
- Pushing a non-`main` hub branch needs the user's OK each time.

### Setup notes for a new machine
- Clone the app repos as siblings of the hub. Folder names are in `fleet.json` → `localPath` (CheeseFM's folder is
  `../localfm`), so adjust them if your folders differ.
- The `gh` CLI must be logged in as **LPeter1997**, an admin of CheeseSolutions.
- Claude's Bash tool does not read `~/.bashrc`, so it may get the distro's `dotnet`. Prefix commands with
  `export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH` to use the per-user SDKs; check with `dotnet --list-sdks`.
- .NET SDK 11.0.100 per user: `curl -sSfL -o dotnet-install.sh https://dot.net/v1/dotnet-install.sh`, then
  `bash dotnet-install.sh --version 11.0.100` (into `~/.dotnet`); put `export DOTNET_ROOT="$HOME/.dotnet"` and
  `export PATH="$HOME/.dotnet:$PATH"` first in `~/.bashrc`. On Windows, the SDK installer works the same.
- Optional tools: podman or docker (actionlint: `podman run --rm -v "$PWD:/repo:z" -w /repo docker.io/rhysd/actionlint:latest`;
  `cheese package` builds `.deb`/`.rpm` through nfpm's image), `squashfs-tools` (AppImage). CheeseCAD natives locally:
  Fedora `opencascade-devel eigen3-devel boost-devel` (or vcpkg with `VCPKG_ROOT`). Icon tracing needs a Python venv
  with `vtracer resvg-py pillow numpy`.
- In Claude's Bash tool on the home PC, `grep` is a ugrep wrapper whose `-q`/`-v` behave differently: use
  `command grep` in scripts and checks.
- Commit as `Peter Lenkefi <lenkefi.peti@gmail.com>` in every suite repo. On a machine whose global `user.email` is
  another address (e.g. a work PC), set it for the suite folder: `git config --global includeIf.gitdir:~/Development/.path ~/.gitconfig-cheese`
  with `user.email` in that file.
- Pushes go over SSH, so pushing `.github/workflows` files needs no extra token scope. If HTTPS is used, run
  `gh auth refresh -h github.com -s workflow`.

### RiffRind
On hold since 2026-12-05 (the user does the smaller apps first). When resuming on the main PC (`../fretbuzz`), re-run
`assess-app` against that machine's clone first: the assessment was made from an older clone on another PC.
