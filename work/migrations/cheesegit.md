# Migration checklist: CheeseGit (pilot)
Assessment: [../assessments/cheesegit.md](../assessments/cheesegit.md). 🔐 = needs the user's approval.

## P1: Identity
- [x] Transferred `LPeter1997/CheeseGit` to `CheeseSolutions/CheeseGit` (2026-12-05). There were no Actions secrets, webhooks, deploy keys or Pages; stars and forks moved along
- [~] Redirects verified with curl on 2026-12-05: the API `releases/latest` (NoticeOnly), the API release list (Velopack `GithubSource`), web `releases/latest` and asset downloads all reach 200. The update client uses a default `HttpClient`, which follows redirects. Still to do: confirm from an installed v0.8.2 build
- [x] Point the updater URL and NoticeOnly API URL (and every other repo URL) at the org repo: PR https://github.com/CheeseSolutions/CheeseGit/pull/4. Codeberg archived and its remote removed; squash-only and auto-delete set (D14)
- [x] Relicense to GPL-3.0-or-later, approved 2026-12-05: PR https://github.com/CheeseSolutions/CheeseGit/pull/5 (sole author; adds THIRD-PARTY-NOTICES.md and ships LICENSE with every build). SPDX headers come later through `cheese sync` (licensing standard: never by hand)
- [x] Branch protection on `master`, now `main` (2026-12-05, D17): PR required, the 3 `test (…)` and 3 `size (…)` checks required, linear history. CI runs on every PR: https://github.com/CheeseSolutions/CheeseGit/pull/7. Moved to `main` with the rename
- [x] CONTRIBUTING (DCO), SECURITY.md, CODE_OF_CONDUCT from `templates/`: PR https://github.com/CheeseSolutions/CheeseGit/pull/10; private vulnerability reporting is on (2026-12-05)
- [x] DCO check: `dco.yml` (D18, ADR 0011), PR https://github.com/CheeseSolutions/CheeseGit/pull/15; `dco` is a required check on `main`
- [x] App id `io.github.CheeseSolutions.CheeseGit` (desktop file, metainfo, Flatpak, WM_CLASS/Wayland id, macOS bundle id); winget id `CheeseSolutions.CheeseGit`; packId `CheeseGit` kept. Approved 2026-12-05 (D19). PR https://github.com/CheeseSolutions/CheeseGit/pull/11, script `cheesegit-app-id.sh`. AppImage menu entries from 0.8.x are rewritten at start. macOS update from an installed 0.8.2 (new bundle id): not tested before 0.9.0 (user, 2026-12-08)
- [x] Default branch renamed `master` → `main` (2026-12-05). `rewrite` was already merged (Codeberg `master` is in `main`). Branch protection moved with the rename; the check pinning was lost and re-applied (D17). References updated in PR https://github.com/CheeseSolutions/CheeseGit/pull/12 (merged)
- [x] Unmerged work found on archived Codeberg: `diff-expand-context` (3 commits, 2026-12-04, expand hidden diff lines). Rebased, signed off and merged as PR https://github.com/CheeseSolutions/CheeseGit/pull/13 at the user's request. Its commits were authored under a work email; the user confirmed the copyright on 2026-12-05 (D20)
- [x] README to the standard: PR https://github.com/CheeseSolutions/CheeseGit/pull/14 (merged). Two light screenshots are "Not yet"
- [ ] Reproducible screenshots: a script that builds the demo repository (`tinyroute`, not in the repo) and renders dark and light pairs with `CHEESEGIT_SNAPSHOT*`. Also needed for Flathub's metainfo screenshots

## P2: SDK and conventions
- [ ] **Bug: flaky App tests** (seen 2026-12-05; with required checks, every flake blocks a merge until the job is re-run). PRs https://github.com/CheeseSolutions/CheeseGit/pull/8 (merged) and https://github.com/CheeseSolutions/CheeseGit/pull/9:
  - `AskpassTests`: `HttpListenerException: Address already in use` from `BasicAuthServer.Dispose()`. Cause (reproduced): `Stop()` then `Close()` on the managed `HttpListener` binds the port again in `Close`. Fixed in #8 (`Close()` only, plus retry on start). Also failed in 4 runs around 2026-11.
  - `LfsTests.Publish_pull_and_switch_carry_lfs_files_both_ways` (1 of 30 runs) and `SwitchChangesTests.Leaving_changes_keeps_them_on_their_branch_until_switching_back` (2 of 30): Windows only, an unexpected alert after a branch switch. Likely cause (inferred, not reproduced): an operation kills the background refresh's git; `WaitForExitAsync` then returns normally and the exit code was reported as a refresh failure (an error alert, a real user-facing bug). Fixed in #9. #8 makes the "no alerts" asserts print the messages, so a repeat would show whether the cause was something else.
  - **New flake from #13** (fix: PR https://github.com/CheeseSolutions/CheeseGit/pull/16, `CatFileProcess` maps a failed start in a vanished repository to `DirectoryNotFoundException`): `StagingTests.An_empty_summary_commits_with_the_suggested_one` failed on macOS (PR #15 run) with a *test case cleanup failure*: `GitRepository.ReadContextAsync` (`WorkingTree.cs:199`, the diff-gap read added in #13) started `git cat-file` after the test deleted its repository. A background read that outlives its repository; the same can happen in the app when a tab closes while a diff loads.
  - Watch: `StashTests.Popping_into_a_conflict_opens_the_conflict_dialog_and_abort_puts_the_files_back` timed out waiting for the conflict dialog (15 s) once on Windows (PR #9 run, 2026-12-05), on a slow runner (App tests 10 min against about 5). First failure in 30 runs; not caused by #9. If it repeats, look at how long the pop takes there.
- [x] **Bug: CI red on macOS** (on master since at least 2026-12-01): `MergePhase5Tests.A_file_added_on_both_sides_opens_without_an_empty_base` fails with `Assert.Contains` against an argument list that starts `-a Terminal …`. It looks like the macOS launch path (via `open -a`) passes different arguments than the test expects. Fails the same way on every run.
- [x] **Bug: intermittent on Windows CI** (both fixed in PR https://github.com/CheeseSolutions/CheeseGit/pull/6: the macOS test now reads the Terminal script, and the history reader survives a dead cat-file; CI fully green): `IOException: cat-file closed its output` escapes a background task in App.Tests, and xUnit reports a catastrophic failure even though every test passed (hit 2 of 3 Windows runs on 2026-12-05: PR #4's first run, and PR #5; PR #4's rerun passed). A background `git cat-file` reader doesn't handle the process exiting early.
- [x] Move `src/CheeseGit.slnx` and the projects to the root layout (`src/`, `tests/`, `tools/IconGen`); delete `dotnet/`
  - Done locally on branch `hub/root-layout` (commit `42f4c97`, not pushed): slnx, `Directory.Build.*`, `dotnet-tools.json` at the root; `tests/`; `tools/CheeseGit.IconGen` and the scripts (`package.*`, `check-size.sh`, `size-budget.txt`, `test-matrix.sh`, `playground.*`) in `tools/`; `packaging/` at the root. Local `dotnet/` (only `.idea`) deleted. Verified locally: build, both test suites (566 + 283), AOT publish + size check, `playground.sh`, full Linux `package.sh`. Not run: `package.ps1`, macOS packaging, `release.yml`.
  - PR https://github.com/CheeseSolutions/CheeseGit/pull/17, CI green, squash-merged 2026-12-06 by Claude with the user's permission (`105e39d`).
- [x] Add global.json `11.0.100` + `CheeseSolutions.Sdk`; retarget to net11.0; drop `LangVersion`
  - .NET 11 part merged 2026-12-06 (PR https://github.com/CheeseSolutions/CheeseGit/pull/20, CI green on SDK 11; squash-merged by Claude with the user's permission): SDK pin, `net11.0`, no `LangVersion`, CI installs from `global.json`. The ILCompiler CVE pin (`Directory.Build.targets`) is removed: SDK 11.0.100's pack 11.0.0 passes the NuGet audit. Size: linux-x64 56.1 MB, +0.4 MB against CI's 55.7 MB on net10. (The 39.5 MB quoted for #17/#18 came from the distro SDK, which builds a smaller binary; CI's numbers are the reference.) The `CheeseSolutions.Sdk` part comes in step 6.
  - CI on net11: linux-x64 56.1 MB, osx-arm64 54.7 MB, win-x64 162.4 MB (same as on net10; the Windows publish folder against a ~31 MB Setup.exe is worth a look when it gets a budget).
  - #20 first failed twice on Ubuntu: a race in `Askpass.AskAsync` (broken pipe when the app hangs up on a wrong token while the prompt is still being sent). Fixed in PR https://github.com/CheeseSolutions/CheeseGit/pull/21 with a test that makes the race certain.
  - Still open: an in-app update from a net10 build to a net11 build (needs a release; do it with the 0.8.2 update test).
  - **SDK adoption verified locally 2026-12-07** in a throwaway clone (not in `../CheeseGit`), against SDK 0.1.0 from a local package source: `global.json` msbuild-sdks; `Directory.Build.props` = SDK import + `CheeseAppName`, `AllowUnsafeBlocks`, `AnalysisLevel latest` (exception until the AnalysisLevel PR); `Directory.Build.targets` = SDK import; `Directory.Packages.props` = baseline import + `TextMateSharp.Grammars` only; `CheeseGit.App.csproj` sets `CheeseAppIcon` (packaging/icon/icon.svg) instead of the IconGen project reference and targets; `tools/CheeseGit.IconGen` deleted; managed `.editorconfig` refreshed (CA1707 line). Result: build clean, `dotnet format` clean, Core 567/567, App 283 + 3 skipped, `obj/CheeseGit.ico`/`.icns` at the paths `tools/package.*` use, linux-x64 AOT 56.8 MB (56.1 before; Avalonia 12.1.4 → 12.2.1 from the baseline).
  - SDK 0.1.0 is on nuget.org (2026-12-07). Adoption PR https://github.com/CheeseSolutions/CheeseGit/pull/25 (branch `hub/sdk`; also drops the IconGen format step from `ci.yml` and updates CLAUDE.md, architecture.md, release.md): all 7 checks green, merged by the user 2026-12-07 (`470e4b5`). AOT on CI: linux-x64 56.8 MB (was 56.1), osx-arm64 55.8 MB (was 54.7), win-x64 163.2 MB (was 162.4), from Avalonia 12.2.1.
- [x] Introduce CPM importing `CheeseSolutions.Packages.props` (done with the SDK, PR #25)
  - CPM itself merged 2026-12-06 (PR https://github.com/CheeseSolutions/CheeseGit/pull/18, CI green, squash-merged by Claude with the user's permission): `Directory.Packages.props`, same versions, no transitive pinning; the resolved graph (transitive included) is identical. Build, tests, AOT size checked. The import of the suite baseline comes with the SDK (P2 step 6).
- [x] `CheeseGit.Core.Tests` xunit v2 → xunit.v3 on MTP
  - Merged 2026-12-06 (PR https://github.com/CheeseSolutions/CheeseGit/pull/19, CI green, per-suite counts equal to the VSTest run on every OS; squash-merged by Claude with the user's permission). Both suites now on MTP (App.Tests was xunit.v3 but still ran through VSTest). A static Avalonia `Pen` in `GraphCorpusImageTests` made 179 App tests fail to start under the v3 runner, and `dotnet test` exited 0 anyway; fixed, and CI/test-matrix now use `--minimum-expected-tests` per project. xUnit1051 is off in Core.Tests.
  - Follow-up done: `TestContext.Current.CancellationToken` threaded through Core.Tests (654 calls) and the xUnit1051 suppression removed: PR https://github.com/CheeseSolutions/CheeseGit/pull/28, merged 2026-12-07 with the user's permission.
- [x] Managed `.gitattributes` (hub `templates/.gitattributes`, added 2026-12-07): replaced by the managed file in #26
- [x] Add the suite `.editorconfig`; fix violations in a separate formatting-only PR
  - PR https://github.com/CheeseSolutions/CheeseGit/pull/23 (merged 2026-12-06): `.editorconfig` + generated formatting (234 fields renamed, `this.` removed, whitespace and braces; one hand edit).
  - PR https://github.com/CheeseSolutions/CheeseGit/pull/24 (merged 2026-12-06): `EnforceCodeStyleInBuild`, CI `dotnet format --verify-no-changes` (Linux, in the `test` job), naming enforced in the build.
- [x] `AnalysisLevel latest-recommended` (coding.md MUST): ~100 code-analysis findings to fix; its own PR. CA1707 for `tests/**` is off in the managed `.editorconfig` (hub, 2026-12-07).
  - PR https://github.com/CheeseSolutions/CheeseGit/pull/27 (2026-12-07): 43 findings at the time (CA1707 already off), fixed; the exception and `cheese.json` removed. 0 warnings, 853 tests. Merged 2026-12-07 with the user's permission. Once on the SDK, this PR removes the `AnalysisLevel latest` override.
- [x] Add `cheese doctor` (warn) to CI. First run (2026-12-07, from the hub): 5 warnings. `sdk-override:AnalysisLevel` (the open item above); `sdk-override:InvariantGlobalization` in `src/CheeseGit.Cli/CheeseGit.Cli.csproj` (new: check why, then remove it or except it); `managed-file:.gitattributes` and `community-file:CONTRIBUTING.md` (the template gained the style note) → roll out; `cheese-tool` → pin once released.
  - PR https://github.com/CheeseSolutions/CheeseGit/pull/26 (2026-12-07): SDK 0.2.0, tool pinned, `cheese.json` (AnalysisLevel), the CLI's redundant `InvariantGlobalization=true` removed (equals the SDK's), managed `.gitattributes` + `CONTRIBUTING.md`, doctor in CI (warn). Doctor: no warnings, 1 excepted. All checks green; merged 2026-12-07 with the user's permission
- [x] Icon SVG master (`packaging/icon/icon.svg`, `Assets/icon.png` rendered from it): signed off 2026-12-06, merged as PR https://github.com/CheeseSolutions/CheeseGit/pull/22.
- [ ] Side spike: TUnit port of Core.Tests, results written to `CheeseHub/work/spikes/tunit.md`

## P3: Build tool and CI
- [x] Add `cheese.json` (rids, formats, size budget 60 MB linux-x64, updater flags) (PR #30, 2026-12-07)
- [x] Replace `ci.yml`/`release.yml` with hub reusable workflows (PR #30, 2026-12-07)
- [x] Remove `package.sh/.ps1`, `fill.sh`, `check-size.sh`, `size-budget.txt` (PR #30, 2026-12-07). Release dry run green on all six RIDs with hub `v0.3.0-preview.2` (PR #31, run 47893489211)
- [x] `changes/unreleased/` with fragments (PRs #5–#6 onward; 7 fragments went into 0.9.0). `.gitkeep` added in the release PR #38 (2026-12-08)
- [x] Enable nightly (PR #33, 2026-12-07; cron 02:17 since PR #34). Nightlies 1–2 by hand on 2026-12-08; nightly 1 → nightly 2 update verified on Linux
- [x] First stable release through `cheese`: **0.9.0** (release PR #38, 2026-12-08, hub 0.4.0). Installed 0.8.2 → 0.9.0 verified on Linux (AppImage, full package). Not tested: Windows, macOS (new bundle id; the user accepted releasing without it)
- [x] **Bug (found 2026-12-08; fixed by PR #40 `f2f3f1e`, apply-on-startup off; same fix in CheeseFM #22 and CheeseCAD):** Velopack's apply-on-startup takes any downloaded package from the shared cache `/var/tmp/velopack/CheeseGit/packages/` (one packId for both channels) and ignores the channel: a 0.8.2 AppImage started on a machine that had downloaded nightly 2 turned into nightly 2 (log: `/tmp/velopack_CheeseGit.log`). The reverse can happen too (a nightly picks up a downloaded stable). Fix: `VelopackApp.Build().SetAutoApplyOnStartup(false)` (the app applies updates itself, on restart or on exit), or check the package's channel; fold into the P4 `CheeseSolutions.Updater` work. 0.8.2 cannot be fixed

## P4: Runtime packages
- [x] Theme: ThemeManager → `CheeseSolutions.Avalonia` `CheeseTheme` (palettes donated to `theme/tokens.json`, ADR 0017): PR #45, merged 2026-12-09 (`34e893f`)
- [x] Donate `Controls/Icon.cs` + icon geometry → shared icon set (hub 0.9.0; PR #47 uses it; domain glyphs stay)
- [x] (PR #42, merged 2026-12-09, hub 0.7.0-preview.1; banner in CheeseSolutions.Avalonia later) Donate `Services/Updates.cs` → `CheeseSolutions.Updater`; consume it. The package adds the "Nightly builds" setting (decided 2026-12-07): on → Velopack `ExplicitChannel` `<rid>-nightly` with prereleases; off → stay put on the installed nightly until a stable release is newer (no downgrade), and the setting says so
- [x] WindowPlacement → `CheeseSolutions.Avalonia` (`WindowPlacement.Track`, PR #47)
- [ ] Donate ProblemReport and Snapshot mode → `CheeseSolutions.Avalonia` (ADR 0016: later, separate steps)
- [x] **Update test on Windows (2026-12-09, first Windows update):** portable zip of nightly 0.9.0-nightly.20261208.2,
  isolated (`CHEESEGIT_CONFIG_DIR`, `CHEESEGIT_HOME` in a scratch folder), updated through its own updater to nightly 3
  `0.10.0-nightly.20261209` (P4 code) on exit; nightly 3 showed What's new once, its shared updater found nothing newer
  ("up to date"), and the log was written. Velopack's `--veloapp-updated` hook took 12.6 s (first run of the new exe;
  likely Defender). Not covered: the move of a real `%APPDATA%\CheeseGit`, and new → newer through the shared updater
  (next nightly).
- [x] (PR #42, merged 2026-12-09) Settings path → `CheeseSolutions.Platform.AppPaths` (`<config>/CheeseHub/CheeseGit`) with a one-time move; log via `AppLog`; size budget 64 MB

## P5: Template
- [ ] Use CheeseGit as the template's reference shape; template smoke test green

## P6: Distribution
- [ ] Master `packaging/icon/icon.svg` (vectorize the existing icon if needed)
- [ ] 🔐 Flathub submission
- [ ] AUR `cheesegit-bin` published
- [ ] apt/dnf repo inclusion
- [ ] Homebrew cask
- [ ] winget under the org id
- [ ] Signing (🔐 accounts)
