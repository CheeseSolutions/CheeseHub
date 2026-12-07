# Roadmap

Current phase: **P2 done, P3 next** (2026-12-07). P2: the hub steps 1–7 are done (hub `v0.2.0` published: `CheeseSolutions.Sdk` and the `cheese` tool with `doctor`). CheeseGit, CheeseFM and CheeseCAD are on .NET 11, the SDK and the suite code style; what is left per app is in the doctor items of `work/migrations/<app>.md`. P1 is done for CheeseGit, CheeseFM and CheeseCAD (RiffRind on hold). Per-app checklists are in `work/migrations/`, and open decisions are in `work/decisions.md`.

| Phase | Goal | Exit criteria |
|---|---|---|
| **P0 Hub bootstrap** ✅ | Standards, ADRs, assessments, migration checklists, skills, guides | This repo committed; `assess-app` works in a fresh session |
| **P1 Identity** ✅ | Org repos (transfer CheeseGit; push the others), rename LocalFM → CheeseFM, app ids, GPL relicense, DCO, branch protection, standard READMEs (placeholder icons OK), icon concepts; hub published as a plugin marketplace | Every app lives under CheeseSolutions with its final name, id and license |
| **P2 SDK & conventions** | `CheeseSolutions.Sdk` (props/targets, package baseline, IconGen), managed `.editorconfig`, net11 / C# 15, xUnit v3 / MTP, `cheese doctor` (warn mode) | CheeseGit pilot green on net11, then the other apps |
| **P3 Build tool & CI** | `cheese` publish/package/changes/release/nightly/sync/readme; reusable workflows `@v1` | CheeseGit nightly and stable via the tool; the per-repo scripts are deleted |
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

**RiffRind is on hold** (see `work/decisions.md`). Nothing happens in that repo until the user resumes it.

## Where we left off (2026-12-07)
- **Done today:** `CheeseSolutions.Sdk` 0.1.0 in the hub (`src/`, ADR 0012, `docs/guides/sdk.md`, hub CI `.github/workflows/ci.yml`). CheeseGit builds and passes its tests on it in a throwaway clone (details in `work/migrations/cheesegit.md`). The baseline pins xunit.v3 3.2.2 because Avalonia.Headless.XUnit 12.2 fails on 4.x.
- **Published:** `CheeseSolutions.Sdk` 0.1.0 on nuget.org (tag `v0.1.0`, trusted publishing works; the policy is now permanent). The prefix reservation waits (user, 2026-12-07). Local hub builds now default to 0.2.0.
- **CheeseGit is on the SDK** (PR #25, merged by the user 2026-12-07).
- **CheeseFM P2 done** (2026-12-07; merges with the user's permission per PR): flaky tests #11, #12; xUnit v3 on MTP #13; .NET 11 + `CheeseSolutions.Sdk` #14 (Android on CoreCLR without ReadyToRun: 40.0 of 50 MB, cold start about 0.4 s slower than Mono AOT); suite `.editorconfig` + formatting #15 and its `.git-blame-ignore-revs` #16. Left: `cheese doctor` (hub step 7), threading the xUnit1051 cancellation token, and the managed `.gitattributes` (see `work/migrations/cheesefm.md`).
- **Managed `.gitattributes`:** `templates/.gitattributes` added 2026-12-07 (LF everywhere); all three apps carry the managed copy since the doctor roll-out.
- **CheeseCAD P2 done** (2026-12-07): .NET 11 + SDK #8; managed `.editorconfig` + `.gitattributes` + formatting #9 (and a vcpkg cache `restore-keys` fix: LF checkouts changed the cache key); blame-ignore #10; `latest-recommended` #11. All three apps are now on .NET 11, the SDK and the suite code style.
- **`cheese doctor` released** (hub `v0.2.0`, 2026-12-07, with the user's go-ahead): first runs on the apps are in each `work/migrations/<app>.md` (CheeseGit 5, CheeseFM 5, CheeseCAD 2 warnings). Local hub builds now default to 0.3.0. Doctor roll-out PRs (2026-12-07, the user asked for all apps at once): CheeseGit #26, CheeseFM #17, CheeseCAD #12, each with doctor at no warnings. Each one bumps the SDK to 0.2.0, pins the tool, records the exceptions in `cheese.json`, rolls out the managed files that differed and adds doctor to CI (warn mode); CheeseFM's also moves its scripts to `tools/`. All three merged 2026-12-07 with the user's permission.
- **`latest-recommended` PRs** (2026-12-07, the user asked for the fix PRs directly): CheeseGit #27 (43 findings) and CheeseFM #18 (125 findings), each dropping its AnalysisLevel exception; CheeseCAD had none left (#11). Both merged 2026-12-07 with the user's permission: all three apps build with `latest-recommended` and doctor reports no warnings. Then switch doctor to `--strict` per app as each migration finishes.
- **xUnit1051 done** (2026-12-07): the test token is threaded and the suppression removed in CheeseGit #28 and CheeseFM #19, both merged with the user's permission. P2 code work is complete in all three apps.
- **`cheese doctor --strict` in CI** (2026-12-07, the user's choice: as soon as an app is clean): CheeseCAD #13, CheeseGit #29, CheeseFM #20, merged with the user's permission. ADR 0013 and the guide are amended. **P2 is done** for the three apps; next is P3 (the `cheese` build commands and reusable workflows).
- **Left:** a CheeseGit test release to check updates (from 0.8.2, and a net10 build → net11).
- **Home PC:** .NET SDK 11.0.100 and 10.0.404 in `~/.dotnet`. All three apps build cleanly with them. The next session is likely on the **work PC**: see the setup notes below.
- **Done:**
  - P0 hub bootstrap. Decisions D1–D6, D8 and D10–D22 (see `work/decisions.md`; D7 and D9 wait with RiffRind). ADR 0011 (DCO check).
  - The hub is **public** since 2026-12-06 at `github.com/CheeseSolutions/CheeseHub` (squash only, private vulnerability reporting, `main` protected against force-push and deletion, linear history; no required PRs, so hub commits still go straight to `main`). The plugin marketplace is readable without login.
  - Icons (D10): the artist's designs, traced to SVG (`branding/`, `docs/standards/icons-branding.md`). RiffRind's pair waits in `branding/riffrind/`.
  - Org: web-based commits require a sign-off.
- **CheeseGit** (`CheeseSolutions/CheeseGit`, local `../CheeseGit`, default branch `main`): **P1 is done** (PRs #4–#16).
  - Org transfer, GPL (D16), community files, app id (D19), `main`, README, DCO check.
  - Branch protection on `main` with 7 required checks (3 `test`, 3 `size`, `dco`); settings in `docs/guides/repo-settings.md`.
  - **P2 steps 1–6 are done** (PRs #17–#25, 2026-12-06/07; #25 = `CheeseSolutions.Sdk`): root layout (`src/`, `tests/`, `tools/`, `packaging/`), CPM, both test suites on xunit.v3 + MTP (CI runs each with `--minimum-expected-tests`), .NET 11 (`global.json` 11.0.100), askpass race fix, icon SVG master (`packaging/icon/icon.svg`), suite `.editorconfig` + formatting, style enforced in build and CI. Details and follow-ups: `work/migrations/cheesegit.md`.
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
- **CheeseCAD** (`CheeseSolutions/CheeseCAD`, public, local `../CheeseCAD`, default branch `main`): P1 in progress (`work/migrations/cheesecad.md`).
  - Merged: #1 community files + `dco.yml`, #2 GPL relicense + THIRD-PARTY-NOTICES (D21), #3 app id + `.cheesecad` (D2), #4 one `cheesecad` command (D11), #5 README to the standard (manual in `docs/usage.md`), #6 CLAUDE.md + cheesehub plugin, #7 app icon (D10). **P1 is done.**
  - Windows CI relies on the vcpkg cache (cold: about 4 h; warm: about 8 min). It is saved only when the whole job succeeds.
  - **Public since 2026-12-06**, with private vulnerability reporting and branch protection (`linux`, `windows`, `dco`).
  - Codeberg repo archived (2026-12-06). Later: fix the dependency diagram in `docs/ARCHITECTURE.md`; an icon embedded in the Windows `.exe` (needs IconGen, P2); P3 includes dynamic OCCT on Windows.
- **Undecided:** "enforce for admins" in branch protection (refuses red merges even from admins, but removes the emergency bypass).
- **Later:** confirm a CheeseGit update check from an installed v0.8.2 build (redirect works by curl).
- **Setup notes for a new machine:**
  - Clone the app repos as siblings of the hub. Folder names are in `fleet.json` → `localPath`, so adjust them if your folders differ.
  - The `gh` CLI must be logged in as **LPeter1997**, an admin of CheeseSolutions.
  - Claude's Bash tool does not read `~/.bashrc`, so it gets the distro's `dotnet` (this PC: 10.0.113 and 11.0.100-rc.3). Prefix commands with `export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH` to use the per-user SDKs.
  - .NET SDKs 11.0.100 and 10.0.404, per user, until the distro ships them: `curl -sSfL -o dotnet-install.sh https://dot.net/v1/dotnet-install.sh`, then
    `bash dotnet-install.sh --version 11.0.100` and `--version 10.0.404` (both into `~/.dotnet`). Put them first in
    `~/.bashrc`: `export DOTNET_ROOT="$HOME/.dotnet"` and `export PATH="$HOME/.dotnet:$PATH"`. CheeseGit pins `11.0.100`
    (`latestFeature`); apps still pinned to `10.0.100` use 10.0.404. On Windows, the installers for both SDKs work the same.
  - Check with `dotnet --list-sdks` in Claude's shell before building: a distro SDK may come first (see above).
  - Optional tools: `nfpm` or podman/docker (`tools/package.sh` builds `.deb`/`.rpm`), `squashfs-tools` (AppImage). Icon tracing (`branding/trace-icon.py`) needs a Python venv with `vtracer resvg-py pillow numpy`. `tools/rename-private-fields` (hub) needs only the .NET SDK.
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
