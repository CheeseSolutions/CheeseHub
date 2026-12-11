# Roadmap

Current phase: **P6 Distribution & site, not started** (P5 closed 2026-12-11). P1–P5 done for CheeseGit, CheeseFM and CheeseCAD (RiffRind on hold, the only open P4 exit criterion). Hub `v0.10.2`, pinned by all three apps. Start at **Where we left off** below.

| Phase | Goal | Exit criteria |
|---|---|---|
| **P0 Hub bootstrap** ✅ | Standards, ADRs, assessments, migration checklists, skills, guides | This repo committed; `assess-app` works in a fresh session |
| **P1 Identity** ✅ | Org repos (transfer CheeseGit; push the others), rename LocalFM → CheeseFM, app ids, GPL relicense, DCO, branch protection, standard READMEs (placeholder icons OK), icon concepts; hub published as a plugin marketplace | Every app lives under CheeseSolutions with its final name, id and license |
| **P2 SDK & conventions** ✅ | `CheeseSolutions.Sdk` (props/targets, package baseline, IconGen), managed `.editorconfig`, net11 / C# 15, xUnit v3 / MTP, `cheese doctor` (warn mode) | CheeseGit pilot green on net11, then the other apps |
| **P3 Build tool & CI** ✅ | `cheese` publish/package/changes/release/nightly/sync/readme; reusable workflows at the hub release tag (`@vX.Y.Z`) | CheeseGit nightly and stable via the tool; the per-repo scripts are deleted |
| **P4 Runtime packages** ✅ | Theme tokens + Avalonia theme + icons, Platform (paths, settings, logging), Updater, Avalonia controls | CheeseGit and LocalFM consume them; CheeseCAD's colours are tokenized; RiffRind uses the C# tokens |
| **P5 Template** ✅ | `dotnet new cheese-app` | Hub CI smoke test passes on 3 OSes; doctor is clean |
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

## Where we left off (2026-12-11)

### ▶ Start here
- **P1–P5 are done** for CheeseGit, CheeseFM and CheeseCAD (RiffRind on hold). Each app builds, tests, releases and
  publishes nightlies through the hub's `cheese` tool and reusable workflows, and uses the runtime packages
  (ADR 0016): Platform, Updater (+ Velopack), Theme, Avalonia (theme, Lucide icons, window chrome, update banner and
  What's new, `MarkdownView`, `WindowPlacement`). Hub stable **`v0.10.2`** (0.10.0 added the app template and `cheese repo`;
  0.10.1 no `.pdb` in publishes; 0.10.2 CI opts out of Avalonia telemetry), pinned by every `main` (SDK, tool and
  workflows alike; global op `work/global-ops/hub-0.10.2.md`, done 2026-12-11).
- ✅ **Stable releases with all of P4** (2026-12-10): CheeseGit v0.10.0, CheeseFM v0.4.0, CheeseCAD v0.2.0 (its
  0.1.0 → new update tested on Linux first). A stable update on Windows/macOS (e.g. CheeseGit 0.9.0 → 0.10.0) would
  test the shared code's stable path there.
- Verified: Linux update paths (CheeseGit; CheeseCAD old bar → banner and Restart now), CheeseGit's Windows update,
  Windows 11 snap layouts (user). Not yet: macOS on a real Mac, Windows/macOS update through the shared banner.
- Per-app history and follow-ups: `work/migrations/<app>.md`; every decision: `work/decisions.md`.

### Next, in order
1. **▶ P6 Distribution & site: plan it first** (fresh session). Goal and exit criterion are in the phase table; the
   channel order is ADR 0008 (GitHub Releases → winget → Flathub → AUR `-bin` → Homebrew tap → signed apt/dnf repo
   `CheeseSolutions/packages` → optional COPR); details in `docs/standards/packaging-distribution.md`,
   `docs/guides/linux-distribution.md`, `docs/guides/signing.md`. What exists today:
   - GitHub Releases: done for all three apps (Velopack Setup/pkg/dmg/portable, AppImage, tar.gz, deb, rpm).
   - `cheese manifests` fills `packaging/**/*.in` with the version and SHA-256s; `app-release.yml` attaches the
     results to the release and has a winget step (`winget-id` input) that is skipped without the `WINGET_TOKEN` secret.
   - Templates: CheeseGit and CheeseFM have `packaging/{aur,flatpak,winget}/*.in`; **CheeseCAD has none**; the app
     template (`dotnet new cheese-app`) ships its own.
   - Not existing: `CheeseSolutions/homebrew-tap`, `CheeseSolutions/packages`, a suite GPG key (ADR 0008
     consequence), any Flathub submission or AUR package, a dashboard site. Signing: D5 (macOS ad-hoc, no
     notarization) and D6 (Windows unsigned; revisit SignPath Foundation or Certum) still stand.
   ✅ Plan (2026-12-11): **`work/p6-plan.md`**, order approved. Open: Q3–Q7 (Flathub source vs. binary, GPG key,
   Homebrew, site, D6 signing), asked when their step comes.
   **Step 1 winget in progress:** org secret `WINGET_TOKEN` (user's classic PAT, no expiry), fork
   `CheeseSolutions/winget-pkgs`, CLA signed. First versions submitted by hand to microsoft/winget-pkgs: CheeseGit
   0.10.0 **#503349**, CheeseFM 0.4.0 **#503361**, CheeseCAD 0.2.0 **#503362** (moderator review, days). App PRs
   merged 2026-12-11: CheeseGit #53 `6e68d7b`, CheeseFM #36 `dfe3505` (template fixes), CheeseCAD #31 `4f94cf5`
   (templates, `winget-id`, `distroProperties` + fragment). When each winget PR merges: `channels.winget` in
   `cheese.json` + `cheese readme`, and a `winget install` test on Windows (exit criterion). **Step 2 AUR deferred**
   (AUR registration closed for now; check again later). **Step 3 apt/dnf live (2026-12-11):** https://cheesesolutions.github.io/packages/ from
   `CheeseSolutions/packages` (hub `v0.11.0-preview.1`, key `CC65…265C`, expires 2028-12-10). Results in
   `work/p6-install-tests.md`. Ubuntu 26.04 `.deb` fix merged (CheeseFM #37, CheeseCAD #32); after their next
   releases, drop `KNOWN_BROKEN` in `packages`. To do: `channels.apt` in each app's `cheese.json` + `cheese readme`
   (app PRs); hub `v0.11.0` stable + re-pin `packages`. Step 4 Flathub: offline AOT source build proven (spike), then **paused**: Flathub's Generative AI policy bans
   AI-written manifests and AI-opened/-described submission PRs, and requires disclosure of AI-generated app code
   (`work/spikes/flathub-source-build.md`). User chose B: **ADR 0021 accepted**, our own signed Flatpak repo
   `CheeseSolutions/flatpak` (created, Pages on). `cheese flatpak check|build|publish` written and tested (hub, for
   0.12.0); hub **v0.12.0** released; key as org secrets; app template PRs merged (CheeseGit #55, CheeseFM #39,
   CheeseCAD #34). **Live 2026-12-11**: https://cheesesolutions.github.io/flatpak/, all three apps on x86_64 and
   aarch64, Fedora install verified (run 48769207755). Global op hub-0.12.0 done: every app pins 0.12.0 and its README recommends the Flatpak. Step 5 Homebrew **postponed** (no Mac; unsigned apps).
   Step 6 site: user chose a C# generator with platform detection; `cheese site build` written (hub, for 0.13.0),
   ADR 0022 **accepted**; repo `CheeseSolutions.github.io` created (Pages via Actions,
   protected) with its workflow, hub **v0.13.0** released. **Live 2026-12-11**: https://cheesesolutions.github.io/ (run
   48782693459; the first attempt hit nuget's registration lag, the rerun passed). AUR waits for registration; winget PRs await moderators.
2. **P5 history** (closed 2026-12-11; ADR 0019, `work/decisions.md`): hub `v0.10.0` shipped `CheeseSolutions.Templates`
   (`dotnet new cheese-app --ui custom|avalonia`, guide `docs/guides/template.md`, `scaffold-app` on it) and
   `cheese repo create|protect|check`, proven in hub CI on every OS, from nuget.org alone and on a real org repo
   (CheeseTest, since deleted). `v0.10.1` keeps `.pdb` out of every publish; `v0.10.2` opts CI out of Avalonia's
   build telemetry. Apps re-pinned: global ops `hub-0.10.0` and `hub-0.10.2` (CheeseGit win-x64 164.6 → 59.7 MB).
   `--ui none` deferred until an app needs it (backlog below).
   Template gotchas: the placeholder name is `CheeseTemplateApp` (`CheeseApp` would also rewrite the SDK's
   `CheeseAppName`); IconGen allows only `<style>`/`<path>`; README `cheese:*` blocks are copied from a `cheese readme`
   run; `#if` in yml goes inside block scalars, indented; `dotnet new` needs `--allow-scripts` when not interactive;
   nuget.org can take ~1 h to list a new version after the push.
3. **P4 history** (done 2026-12-10, details in `work/decisions.md` and `work/migrations/<app>.md`): step 1 hub 0.7.0,
   step 2 hub 0.8.0, step 3 hub 0.9.0 (pilot CheeseFM #30, then CheeseGit #47 and CheeseCAD #25) and 0.9.1 (snap
   layouts). Update tests: CheeseCAD 0.1.0 → new and nightly → nightly (When I quit, Restart now with the save prompt)
   on Linux; snap layouts confirmed on Windows 11 by the user. Stable releases: CheeseGit 0.10.0, CheeseFM 0.4.0,
   CheeseCAD 0.2.0. Still unchecked: macOS on a real Mac (traffic lights, updates); a stable update through the
   shared banner on Windows/macOS.
4. **Nightlies** run at 02:17 UTC (often hours late) and only when `main` changed; CheeseCAD's were dispatched by
   hand twice on 2026-12-10 (user's OK each time).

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
- Backlog: template `--ui none` (Core + Cli as the shipped program; ADR 0019), when an app needs it.
- CheeseCAD: the win-arm64 size budget (340) predates hub 0.10.1's `.pdb` removal (win-x64 went 325 → 210 after
  measuring 190.9 MB): lower it once a release or nightly reports win-arm64. File associations on Windows/macOS.
  macOS never tried on a real Mac.
- CheeseFM: no APK until the user creates the `ANDROID_KEYSTORE_*` secrets (`docs/android.md` in CheeseFM).
  `ilammy/msvc-dev-cmd@v1` is still Node 20 (no newer release). A harmless MSVC `strncpy` warning in `ffmpeg.c`.
- CheeseGit: an update from an installed 0.8.2 on macOS (new bundle id) untested; Windows/macOS updates untested in
  general (Linux verified). Flaky tests: `work/migrations/cheesegit.md`.
- **Undecided:** "enforce for admins" in branch protection (refuses red merges even from admins, but removes the
  emergency bypass).

### Gotchas (so they cost no time again)
- **Testing an update from an old stable copy before releasing** (done for CheeseCAD 0.1.0): run the old AppImage with
  its config/data env vars in the scratchpad (`XDG_CONFIG_HOME`, `XDG_DATA_HOME`, or `<APP>_HOME`) and
  `<APP>_UPDATE_SOURCE=<folder>` holding a nightly's full `.nupkg` plus its `releases.<rid>-nightly.json` copied as
  `releases.<rid>.json`. Drive it under `Xvfb :9x` with `CHEESECAD_X11=1`, `env -u WAYLAND_DISPLAY`, `xdotool`
  (clicks, `ctrl+q`) and `import -window root` for screenshots.
- Never `pkill -f`/`pgrep -f` a pattern that also appears in your own command line: it matches the shell itself.
  Stop Xvfb by PID (`pgrep -x Xvfb -a`).
- A release: dispatch `release.yml` → "Release vX.Y.Z" PR from the release App; fix wording by committing to its
  branch; merging tags and builds. A macOS job without a runner on that PR may be ignored (it only touches the
  changelog). winget is skipped until `WINGET_TOKEN` exists (P6).
- `gh pr create` from a loop: run it inside the repo folder; `gh repo view` on a remote URL returned nothing.
- **Theme work:** the suite enum is `PaletteVariant` (Avalonia has its own `ThemeVariant`). Controls that draw
  themselves need a redraw on `CheeseTheme.Tick` (CheeseCAD: `AppTheme.Follow`). `CheeseTheme.Brush(key)` brushes are
  live (mutable); a brush with opacity made once does not follow a switch (CheeseCAD: `AppTheme.LiveBrush`).
- **Screenshots without touching real settings:** CheeseGit: `CHEESEGIT_HOME=<scratch> CHEESEGIT_SNAPSHOT=<png>
  CHEESEGIT_SNAPSHOT_THEME=Dark|Light|"High contrast" CHEESEGIT_SNAPSHOT_HISTORY=<row> CHEESEGIT_SNAPSHOT_FILE=<path>
  CheeseGit.exe <repo>`. CheeseCAD has no snapshot mode: start it with `CHEESECAD_HOME=<scratch>` (write
  `config/settings.json` with `"theme"`), `CHEESECAD_VIEW=35,25`, open `examples/bracket/out/bracket.cheese`, and
  capture its window with `PrintWindow` after `SetProcessDPIAware` (a screen copy catches notifications).
  `CHEESECAD_SKETCH` only acts when `CHEESECAD_TOOL`/`_EDIT`/`_CLICKS` is also set.
- A **new package id** on nuget.org (first version of a package) takes longer to appear than a new version.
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
