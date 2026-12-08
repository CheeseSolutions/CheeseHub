# Roadmap

Current phase: **P3 in progress** (2026-12-07): hub `v0.3.0` released (the `cheese` tool's release commands, reusable `app-ci.yml`/`app-release.yml`); CheeseGit runs CI, releases and nightlies on it; hub steps 1–8 are built. Left: CheeseGit's first nightly and first stable release, hub 0.4.0 — see **Where we left off → Start here**. P2 is done (hub `v0.2.0`). CheeseGit, CheeseFM and CheeseCAD are on .NET 11, the SDK and the suite code style; what is left per app is in the doctor items of `work/migrations/<app>.md`. P1 is done for CheeseGit, CheeseFM and CheeseCAD (RiffRind on hold). Per-app checklists are in `work/migrations/`, and open decisions are in `work/decisions.md`.

| Phase | Goal | Exit criteria |
|---|---|---|
| **P0 Hub bootstrap** ✅ | Standards, ADRs, assessments, migration checklists, skills, guides | This repo committed; `assess-app` works in a fresh session |
| **P1 Identity** ✅ | Org repos (transfer CheeseGit; push the others), rename LocalFM → CheeseFM, app ids, GPL relicense, DCO, branch protection, standard READMEs (placeholder icons OK), icon concepts; hub published as a plugin marketplace | Every app lives under CheeseSolutions with its final name, id and license |
| **P2 SDK & conventions** | `CheeseSolutions.Sdk` (props/targets, package baseline, IconGen), managed `.editorconfig`, net11 / C# 15, xUnit v3 / MTP, `cheese doctor` (warn mode) | CheeseGit pilot green on net11, then the other apps |
| **P3 Build tool & CI** | `cheese` publish/package/changes/release/nightly/sync/readme; reusable workflows at the hub release tag (`@vX.Y.Z`) | CheeseGit nightly and stable via the tool; the per-repo scripts are deleted |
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

## Order inside P3 (agreed with the user, 2026-12-07)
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

## Where we left off (2026-12-08)
- **▶ Start here.** CheeseGit 0.9.0 is out; CheeseGit P3 is done. Hub **`v0.4.1`** released (2026-12-08; nuget.org took
  ~50 min to index the SDK). CheeseGit PR #39 (`16efad9`) and CheeseCAD PR #14 (`1925618`, from 0.2.0: `rids`
  linux-x64/win-x64, `.gitkeep`, README) pin 0.4.1. **P3 step 9** (ADR 0015, accepted): the reusable workflows run an
  app's `.github/actions/cheese-native` (input `rid`) before building; on hub `main` (`9cf507b`), ships in 0.5.0.
  Hub **`v0.5.0-preview.1`** and **`-preview.2`** (`app-release.yml` outputs `mode`/`version`; `cheese package` copies
  licences from the publish, e.g. FFmpeg's COPYING, into the distro tarball). **CheeseFM PR #21** merged (`9fc1075`):
  CI and releases on the hub at `@v0.5.0-preview.2`, `cheese-native` (FFmpeg cache hit verified), `extra.yml`
  (screenshots, APK), `android.yml` (APK attached after a release), scripts deleted; required checks switched by the
  user. CheeseFM **release dry run green** (run 48075709662, 2026-12-08, ~14 min): six RIDs, plan 0.3.0, manifests filled (no token left), FFmpeg's licence in the distro tarball; cold FFmpeg builds for win-arm64/osx-x64 fit in ~11 min. Watch item: `ilammy/msvc-dev-cmd@v1` is still Node 20 (no newer release; Actions forces Node 24). CheeseFM **PR #22** merged: `nightly.yml` (02:17 UTC, desktop RIDs), a nightly install follows prereleases,
  Velopack apply-on-startup off (the cross-channel bug). CheeseFM nightly 1 `v0.3.0-nightly.20261208` by hand (green, 6 RIDs).
  Hub **`v0.5.0`** released (2026-12-08); CheeseFM PR #23 (`b961422`) pins it. CheeseGit #40 (`f2f3f1e`, apply-on-startup off) and #41 (`b227561`, hub 0.5.0) merged.
  **CheeseFM 0.3.0 released** (PR #24 `c318f71`, run 48109001705, 2026-12-08): six RIDs, Latest, 48 files; no APK (no
  `ANDROID_KEYSTORE_*` secrets, as for 0.2.0). Update test **LocalFM 0.2.0 → CheeseFM 0.3.0 passed** on the Linux AppImage
  (2026-12-08, isolated `XDG_DATA_HOME` with a copy of a real 57 MB library): the library moved to `CheeseHub/CheeseFM`
  with nothing missing, the old folder is gone, MPRIS is `cheesefm`. **CheeseCAD P3 done** (2026-12-08): PRs #15–#19 (vcpkg on every OS with OCCT shared and bundled, hub
  workflows and packages, size budgets, hub 0.6.0-preview.2, a simple in-app updater) and **CheeseCAD 0.1.0 released**
  (six RIDs). **P3 is complete for CheeseGit, CheeseFM and CheeseCAD.** **Next:** hub `v0.6.0` (MIME types in the
  tarball, app-release without manifest templates) and pin bumps for all three apps, then **P4 for all apps**
  (design ADR first). Check on 2026-12-09 that the 02:17 nightlies of all three apps fire (none ran by schedule yet). **Also:** check on 2026-12-09 that both apps' 02:17 nightlies fire; Android signing secrets (user); then P4.
  CheeseCAD's release pipeline is a later project (decisions 2026-12-08).
  1. ✅ **First nightly** (2026-12-08): the 02:00 UTC schedule **never fired** (no run at all, workflow active; GitHub
     drops top-of-the-hour schedules under load, and this one was added ~5 h earlier). Started by hand (run
     48014691221, all six RIDs green in ~8 min) → prerelease `v0.9.0-nightly.20261208` from `3cc38ef`. The schedule is
     now `17 2 * * *` (hub docs `aed5647`, CheeseGit #34). **Check on 2026-12-09** that a scheduled run appears (it
     will say not due unless `main` changed after `d711243`).
  2. ✅ **Update test** (2026-12-08): hub **`v0.4.0-preview.1`** published (nuget.org index after ~12 min). CheeseGit
     PR #34 (`d711243`): pins → `0.4.0-preview.1`, `cheese readme` (Nightly badge + install line), README "Updating",
     cron 02:17; CI green on all OSes with no Node 20 warnings. Nightly 2 by hand (run 48030113761, green) →
     `v0.9.0-nightly.20261208.2`. The user ran nightly 1's linux-x64 AppImage: it offered nightly 2, applied it and
     restarted on it. download-artifact v8 proven; create-github-app-token v3 runs first in the release PR (step 4).
  3. ✅ **Hub 0.4.0**: `create-github-app-token` v3 deprecated `app-id` → `client-id` (`b3df674`; actionlint's metadata
     is stale, so `.github/actionlint.yaml` ignores its two messages, `ac7ac40`). The user created the release App
     (D24, 2026-12-08): `cheesesolutions-release`, installed on CheeseGit/CheeseFM/CheeseCAD, org variable
     `RELEASE_APP_CLIENT_ID` + secret `RELEASE_APP_PRIVATE_KEY` (selected repos). Hub **`v0.4.0-preview.2`** published;
     CheeseGit PR #35 (`0c05ced`) pins it. Trial: `release` run 48043116704 → the App opened "Release v0.9.0" (#36),
     its CI and DCO started; closed unmerged. Every path of 0.4.0 has now run. **Hub `v0.4.0` released** (2026-12-08); local
     default version 0.5.0. **Next:** the CheeseGit PR: pins `0.4.0-preview.2` → `0.4.0`.
  4. ✅ **CheeseGit 0.9.0 released** (2026-12-08): PR #37 pins hub `0.4.0`; the App opened release PR #38; its
     `ci / checks` failed R26 because the release commit deleted every fragment and git dropped the empty `changes/`
     → `changes/unreleased/.gitkeep` pushed to the PR (`9be430e`), merged (`c73b449`); release run 48052989855 green
     on all six RIDs → `v0.9.0` is Latest, 48 assets. Hub fix on `main` (`c15e28f`, ships in **0.4.1**): `.gitkeep` is
     a managed file (sync writes it, doctor flags it, `changes release` restores it). 0.8.2 → 0.9.0 update **verified on
     Linux** (Windows, macOS untested). Found: Velopack applies a cached package of the *other* channel at startup
     (`work/migrations/cheesegit.md` → P3 bug; fix with the P4 updater or a small PR).
  5. Then P3 is done for CheeseGit; roll the tool and workflows out to CheeseFM and CheeseCAD (CheeseCAD needs
     `"rids": ["linux-x64", "win-x64"]` or similar in `cheese.json`, and its AppImage-script sentence moved out of the
     `cheese:install` block before `cheese readme`).
- **Gotchas seen on 2026-12-07** (so they cost no time again):
  - Adding a label when opening a PR starts a second CI run that cancels the first: the cancelled checks show red until
    the second run finishes. Read the newest run.
  - nuget.org: the flat container lists a new version minutes before the registration index that `dotnet tool restore`
    and the MSBuild SDK resolver read (seen: ~5–20 min). Wait for `registration5-gz-semver2/<id>/index.json`.
  - A stale `~/.dotnet/toolResolverCache/1/cheesesolutions.build` entry (from an old smoke run, pointing into `/tmp`)
    makes `dotnet cheese` say "Run dotnet tool restore" after a successful restore: delete that entry.
  - A tag push can hit a GitHub Actions incident (`startup_failure`, "an unexpected error"): check githubstatus.com,
    wait, then delete and re-push the tag (only while nothing was published).
  - Pushing a non-`main` hub branch needs the user's OK each time (the standing permission is for `main`).
  - **Hub release tags: the user pushes them** (user, 2026-12-08). Claude gives the exact `git tag -a … && git push origin <tag>` command for the user to run with `!`; Claude does not push tags itself, even with permission (the tag push publishes to nuget.org).
- **P2 is done** for CheeseGit, CheeseFM and CheeseCAD (RiffRind on hold). Each app:
  - is on .NET 11 / C# 15 and `CheeseSolutions.Sdk` 0.2.0, with the package baseline and the managed `.editorconfig`, `.gitattributes`, `dco.yml` and community files;
  - builds with `AnalysisLevel latest-recommended` and warnings as errors at 0 warnings;
  - runs xUnit v3 on MTP, with no xUnit1051 suppression;
  - runs `cheese doctor --strict` in CI (tool `CheeseSolutions.Build` 0.2.0 pinned). Remaining exceptions in `cheese.json`: CheeseFM `InvariantGlobalization` (ICU), CheeseCAD `xunit.v3` 4.x. CheeseGit has none.
- **Hub:** `v0.3.0` on nuget.org (SDK + `cheese` tool: doctor, changes, version, nightly, publish, package, manifests; reusable workflows at `@v0.3.0`). Local hub builds default to 0.4.0. The PR history per app is in `work/migrations/<app>.md`.
- **P3 in progress** (2026-12-07): order above. Steps 1–4 (hub side) are done: ADR 0014 accepted; `cheese changes`, `version`, `publish`, `package` and `manifests` in `src/CheeseSolutions.Build` (System.CommandLine) (tested, dogfooded on a CheeseGit clone: 6 fragments → 0.9.0; publish 56.8 MB of 60). Step 5 (reusable `app-ci.yml`/`app-release.yml`, `cheese nightly`) is built; hub **`v0.3.0-preview.1`** is on nuget.org. **Step 6:** CheeseGit PR #30 merged (`cca5970`): CI and releases on the hub tool and workflows at `@v0.3.0-preview.1`, scripts removed, required checks now `ci / …`. The first release dry run built linux-x64/arm64 and win-x64/arm64 but failed to link osx-x64 (.NET 11 + `ld_classic`); fixed in the SDK, **`v0.3.0-preview.2`** published. CheeseGit PR #31 (`c8d01f9`) moved to `preview.2`; the **release dry run is green on all six RIDs** (run 47893489211: plan 0.9.0, every package, manifests filled with no missing checksum; nothing released). **Hub `v0.3.0` released** (2026-12-07). CheeseGit PR #32 (`4e29374`) pinned `0.3.0`. **Step 7:** CheeseGit PR #33 (`3cc38ef`, 2026-12-07) adds `nightly.yml` (02:00 UTC) and makes a nightly install update from prereleases; the "Nightly builds" setting is P4. **Next:** the first nightly (by hand or the 02:00 UTC schedule), an install-and-update test on Linux, then the first stable release 0.9.0 through a release PR (needs the release GitHub App, D24). **Step 8 done** on hub `main` (`a47ece8`): `cheese sync`, `cheese readme`. Step 8 and the Node 24 action majors shipped in hub **`v0.4.0`** (2026-12-08).
- **Open watch items:** `macos-latest` jobs sometimes get no runner and are cancelled after 15 min (org on the Free plan; seen 5× on 2026-12-07, always fine on a re-run; the last three `ci` push runs on CheeseGit `main` are red only for this). Node 20: actions bumped to their Node 24 majors on hub `main` (2026-12-07), ships in 0.4.0; `app-release.yml`'s download-artifact v8 and create-github-app-token v3 first run in CheeseGit's next dry run / release PR. CheeseGit's flaky Windows LFS/switch tests (`work/migrations/cheesegit.md`, P2); CheeseFM's `A_broken_connection_reconnects…` (once, macOS).
- **Home PC:** .NET SDK 11.0.100 and 10.0.404 in `~/.dotnet`. All three apps build cleanly with them. The next session is likely on the **work PC**: see the setup notes below.
- **Done:**
  - P0 hub bootstrap. Decisions D1–D6, D8 and D10–D22 (see `work/decisions.md`; D7 and D9 wait with RiffRind). ADR 0011 (DCO check).
  - The hub is **public** since 2026-12-06 at `github.com/CheeseSolutions/CheeseHub` (squash only, private vulnerability reporting, `main` protected against force-push and deletion, linear history; no required PRs, so hub commits still go straight to `main`). The plugin marketplace is readable without login.
  - Icons (D10): the artist's designs, traced to SVG (`branding/`, `docs/standards/icons-branding.md`). RiffRind's pair waits in `branding/riffrind/`.
  - Org: web-based commits require a sign-off.
- **CheeseGit** (`CheeseSolutions/CheeseGit`, local `../CheeseGit`, default branch `main`): **P1 is done** (PRs #4–#16).
  - Org transfer, GPL (D16), community files, app id (D19), `main`, README, DCO check.
  - Branch protection on `main` with 8 required checks since PR #30: `ci / checks`, 3 `ci / test (…)`, 3 `ci / size (…)`, `dco`; settings in `docs/guides/repo-settings.md`.
  - **P3** (PRs #30–#33): CI, releases and nightlies on the hub tool and workflows (`@v0.3.0`); scripts removed; `cheese.json`; nightly from 2026-12-08.
  - **P2 is done** (PRs #17–#29, 2026-12-06/07; #25 = `CheeseSolutions.Sdk`): root layout (`src/`, `tests/`, `tools/`, `packaging/`), CPM, both test suites on xunit.v3 + MTP (CI runs each with `--minimum-expected-tests`), .NET 11 (`global.json` 11.0.100), askpass race fix, icon SVG master (`packaging/icon/icon.svg`), suite `.editorconfig` + formatting, style enforced in build and CI. Details and follow-ups: `work/migrations/cheesegit.md`.
  - Open, in `work/migrations/cheesegit.md`:
    - Before the next release: test a macOS update from an installed 0.8.2 (new bundle id), and an update check from 0.8.2.
    - Reproducible dark/light screenshots (a script for the demo repository).
    - P2 watch item: the `StashTests` timeout seen once on a slow Windows runner.
- **CheeseFM** (`CheeseSolutions/CheeseFM`, local `../localfm`, default branch `main` since 2026-12-06): P1 identity work is done.
  - PRs #1–#10 are merged: rename, GPL, Vibe close fix, community files, README/docs/CLAUDE.md, DCO check, `main` references, two timing-test fixes, CI on every PR, the new icon (D10).
  - Branch protection on `main` since 2026-12-06 (10 checks, see `docs/guides/repo-settings.md`).
  - Watch item: `A_broken_connection_reconnects…` failed once on macOS (2026-12-05) and did not reproduce locally.
  - Open: a Velopack update test from v0.2.0 before the first release.
  - The pre-rename kinetic-lyrics work is on the `tv-kinetic` branch.
- **CheeseCAD** (`CheeseSolutions/CheeseCAD`, public, local `../CheeseCAD`, default branch `main`): P1 and P2 done (`work/migrations/cheesecad.md`).
  - Merged: #1 community files + `dco.yml`, #2 GPL relicense + THIRD-PARTY-NOTICES (D21), #3 app id + `.cheesecad` (D2), #4 one `cheesecad` command (D11), #5 README to the standard (manual in `docs/usage.md`), #6 CLAUDE.md + cheesehub plugin, #7 app icon (D10). **P1 is done.**
  - Windows CI relies on the vcpkg cache (cold: about 4 h; warm: about 8 min). It is saved only when the whole job succeeds.
  - **Public since 2026-12-06**, with private vulnerability reporting and branch protection (`linux`, `windows`, `dco`).
  - Codeberg repo archived (2026-12-06). Later: fix the dependency diagram in `docs/ARCHITECTURE.md`; an icon embedded in the Windows `.exe` (IconGen is in the SDK now); P3 includes dynamic OCCT on Windows.
- **Undecided:** "enforce for admins" in branch protection (refuses red merges even from admins, but removes the emergency bypass).
- **Setup notes for a new machine:**
  - Clone the app repos as siblings of the hub. Folder names are in `fleet.json` → `localPath`, so adjust them if your folders differ.
  - The `gh` CLI must be logged in as **LPeter1997**, an admin of CheeseSolutions.
  - Claude's Bash tool does not read `~/.bashrc`, so it gets the distro's `dotnet` (this PC: 10.0.113 and 11.0.100-rc.3). Prefix commands with `export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH` to use the per-user SDKs.
  - .NET SDKs 11.0.100 and 10.0.404, per user, until the distro ships them: `curl -sSfL -o dotnet-install.sh https://dot.net/v1/dotnet-install.sh`, then
    `bash dotnet-install.sh --version 11.0.100` and `--version 10.0.404` (both into `~/.dotnet`). Put them first in
    `~/.bashrc`: `export DOTNET_ROOT="$HOME/.dotnet"` and `export PATH="$HOME/.dotnet:$PATH"`. CheeseGit pins `11.0.100`
    (`latestFeature`); apps still pinned to `10.0.100` use 10.0.404. On Windows, the installers for both SDKs work the same.
  - Check with `dotnet --list-sdks` in Claude's shell before building: a distro SDK may come first (see above).
  - Optional tools: `nfpm` or podman/docker (`dotnet cheese package` builds `.deb`/`.rpm` with them), `squashfs-tools` (AppImage). Icon tracing (`branding/trace-icon.py`) needs a Python venv with `vtracer resvg-py pillow numpy`. `tools/rename-private-fields` (hub) needs only the .NET SDK.
  - In Claude's Bash tool on the home PC, `grep` is a ugrep wrapper whose `-q`/`-v` behave differently: use `command grep` in scripts and checks.
  - Commit as `Peter Lenkefi <lenkefi.peti@gmail.com>` in every suite repo. On a machine whose global `user.email` is another address (e.g. a work PC), set it for the suite folder: `git config --global includeIf.gitdir:~/Development/.path ~/.gitconfig-cheese` with `user.email` in that file. Commits of 2026-12-04 carry a work address; they stay (user, 2026-12-06).
  - Pushes go over SSH, so pushing `.github/workflows` files needs no extra token scope. If HTTPS is used, run `gh auth refresh -h github.com -s workflow`.
- **Working pattern:**
  - One item = one branch `hub/<slug>` = one PR.
  - The user merges PRs. Claude merges one only when the user gives permission for that PR; there is no standing permission.
  - **Hub commits:** Claude may push them to `CheeseSolutions/CheeseHub` `main` without asking, in every session (user, 2026-12-06; recorded in CLAUDE.md → Rules). This covers the hub only; app repos still go through PRs.
  - Every commit uses `-s`.
  - Watch CI after opening a PR, and report the result before suggesting the next step.
  - Before merging (with permission), confirm every check **succeeded**: `gh pr view <n> --json statusCheckRollup`. Admins can bypass protection, so GitHub does not stop a red merge.
- **RiffRind is on hold.** The user chose on 2026-12-05 to do the smaller apps first. When you resume it on the main PC (`../fretbuzz`), start by re-running `assess-app` against that machine's clone, because the assessment was made from an older clone on another PC.
