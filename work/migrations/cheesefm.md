# Migration checklist: CheeseFM (formerly LocalFM)
Assessment: [../assessments/cheesefm.md](../assessments/cheesefm.md). 🔐 = needs the user's approval. New name **CheeseFM** decided 2026-12-04.

## P1: Identity
- [x] **Name chosen: CheeseFM** (2026-12-04)
- [x] Scripted rename commit (`d3597bd`, PR https://github.com/CheeseSolutions/CheeseFM/pull/1; 2026-12-05): projects, namespaces, slnx, `LocalFMAppId`, `LOCALFM_*` env vars, `-p:LocalFMUpdater`, `localfm_native`, `/usr/lib/localfm`, packId, winget id, MPRIS bus name (`org.mpris.MediaPlayer2.cheesefm`), `.localfm-kb` → `.cheesefm-kb`
- [x] Transferred and renamed on 2026-12-05; the old web and API URLs redirect with a 301. PR #1 merged 2026-12-05. **Still open:** the user archives the Codeberg repo in the web UI, then remove the `origin` (Codeberg) remote from the local clone. Plan was: 🔐 Transfer `LPeter1997/LocalFM` to the org and rename it to `CheeseSolutions/CheeseFM` (transfer, not recreate: keeps issues, stars and URL redirects; decided 2026-12-05), push the rename branch, drop Codeberg
- [x] Relicense MIT → GPL-3.0-or-later, approved 2026-12-05: PR https://github.com/CheeseSolutions/CheeseFM/pull/2. Adds THIRD-PARTY-NOTICES.md and ships LICENSE with every build; FFmpeg's LGPL file is kept.
- [x] (in the rename commit) App id `io.github.CheeseSolutions.CheeseFM` (desktop, metainfo, Flatpak, macOS bundle id, WM_CLASS)
- [x] CONTRIBUTING (DCO), SECURITY.md, CODE_OF_CONDUCT: PR https://github.com/CheeseSolutions/CheeseFM/pull/4; private vulnerability reporting is on (2026-12-05)
- [x] 🔐 Default branch `master` → `main` (approved and renamed 2026-12-06 via the API; local clone updated). References (CI push trigger, README badge, docs/release.md, winget LicenseUrl): PR https://github.com/CheeseSolutions/CheeseFM/pull/7 merged 2026-12-06 (`5376490`; macOS needed one re-run, see the PlayerTests flake below). Note for protection: `ci.yml` still has `paths-ignore` on `pull_request`, which D17 says to drop first
- [x] Branch protection on `main` (2026-12-06), per `docs/guides/repo-settings.md`: 10 required checks (3 `test`, `android`, 5 `ffmpeg / build`, `dco`) pinned to GitHub Actions. Before it: PR #8 fixed two timing-test flakes, PR #9 made CI run on every PR (D17)
- [x] 🔐 Icon: the artist's design, traced (D10). PR [#10](https://github.com/CheeseSolutions/CheeseFM/pull/10) merged 2026-12-06 (`12bc04c`): `Assets/icon.svg` and `icon.png` (512 px), webOS icons
- [x] README to the standard skeleton, plus docs/architecture.md and docs/development.md: PR https://github.com/CheeseSolutions/CheeseFM/pull/5. Screenshots (albums and now playing) come from a copy of the user's own library, with the user's permission (2026-12-05). Stats and lyrics shots were left out (personal listening data, copyrighted lyrics). No "formerly LocalFM" line: the user chose to drop it
- [x] CLAUDE.md (PR #5). Still open: move `docs/kinetic-lyrics.md` to `work/` (it is only on the `tv-kinetic` branch, so do it when that work lands); turn `.claude/skills/ui-review` into a hub skill candidate

## P2: SDK and conventions
- [x] **Bug: unreliable Vibe session tests on CI** (all known causes fixed; #11 and #12 merged 2026-12-07 by Claude with the user's permission, `347ce0b`, `02896e8`) (found 2026-12-05, all of it also seen on unchanged master):
  - **Windows:** `Wrong_secret_is_rejected_and_ending_the_vibe_tells_listeners` times out waiting for "The host ended the vibe." Failed on master run 45892403343 and twice on PR #2. Likely cause: `VibeHost.DisposeAsync` sends `Bye`, then disposes the stream right away. With unread client data still buffered, Windows closes with a TCP reset, which can discard the `Bye` before the client reads it. **Fixed in PR https://github.com/CheeseSolutions/CheeseFM/pull/3** (graceful close; all CI green on the first run). **Resolved:** every failure predates PR #3; all 5 CI runs after it (2026-12-05/06) were green on Windows.
  - **macOS:** `A_broken_connection_reconnects…` (music stopped while reconnecting; ±80 ms offset) and `Listener_follows_the_host…` (timed out following a seek). Failed twice on PR #1 and once on a master diagnostic run with a fresh FFmpeg build. Passed on PR #2 with that same build, so it's intermittent and timing-sensitive, not caused by FFmpeg alone.
    - 2026-12-06: reproduced `Listener_follows…` locally (one CPU via `taskset -c 0` plus a competing busy loop, about 1 in 10 runs): the follower corrected 1.08 s after the seek and landed at 4.016 s, in sync with the host but outside the test's 2.9–4 s window. A test bug, fixed in PR #8 (`50adc9f`; waits for 'within 300 ms of the host' instead). `A_broken_connection…` did not reproduce in 25 loaded runs; keep watching
    - 2026-12-07: `A_broken_connection…` failed again on macOS in run 47643891187 (the merge of #8): "the music stopped while reconnecting", with a test duration of **14 s** against a **12 s** album (2 × 6 s). The listener stops on its own only when its queue ends or the host stops, so the album most likely ran out inside the watch window. The watch counted 100 `Task.Delay(20)` calls, which stretch on a starved pool. Inferred, not reproduced: locally 3 s, 5–6 s on one loaded CPU, 12/12 loaded runs passed. Fix: PR https://github.com/CheeseSolutions/CheeseFM/pull/11 (album 2 × 30 s, a 2 s watch window measured by the clock, a failure message with when it stopped and where the host was). All checks green after re-running the macOS job, which was red only from the flake below.
  - **New flake (2026-12-07, PR #11 run 47751569443, macOS):** `StatsTests.Builds_totals_top_lists_and_time_shapes`: 2 distinct tracks instead of 3. Cause (from the code): `TempLibrary.MakeTrack` picks the tone from `relPath.GetHashCode()`, which .NET randomizes per process. Two paths sometimes get the same tone and length, and the importer makes identical audio one recording (intended). About 0.1–0.3 % per test, and it affects every suite that links `LibraryFixture.cs`. Fix: PR https://github.com/CheeseSolutions/CheeseFM/pull/12, all checks green: one tone per path for the whole run, assigned in order. The same path keeps its tone, which `Retagging_a_file_elsewhere_keeps_hand_edits` needs. All 8 suites pass.
  - **macOS, new (2026-12-06):** `PlayerTests.Changed_is_never_raised_while_the_player_is_locked` failed (locked = 1) on PR #7, which changes no code (run 47636509988). The handler blocks a thread-pool thread on `Task.Run(...).Wait(500 ms)`; on a slow runner the pool may not start the inner task in time, so this looks like a timing false positive rather than a real lock. Passed on the re-run of the same commit, so intermittent. Confirmed and fixed in PR #8 (`50adc9f`): 6 of 6 failures on one CPU before, 8 of 8 passes after; a real lock still fails it
- [x] global.json 11.0.100, `CheeseSolutions.Sdk`, net11.0 (merged 2026-12-07 as `ae7db8f`, main CI green)
  - PR https://github.com/CheeseSolutions/CheeseFM/pull/14 (branch `hub/sdk`, 2026-12-07). Desktop: green on all three OSes (build with 0 warnings under TreatWarningsAsErrors, 272 tests, AOT size). Exceptions: `InvariantGlobalization false` (culture data), `AnalysisLevel latest`. Avalonia 12.1.6 → 12.2.1. IconGen from the SDK.
  - **Android:** .NET 11 has no Mono for Android (NETSDK1242), so the app moves to CoreCLR (the user chose this over splitting or multi-targeting, 2026-12-07). ReadyToRun is off in Release: with it the APK was 68 MB and cold start no faster (emulator: Mono AOT 1.45 s, CoreCLR+R2R 1.91 s, CoreCLR 1.84 s). The APK is 40.0 MB of 50 in CI. Four version checks now use `OperatingSystem.IsAndroidVersionAtLeast` (CA1416). All 14 ui-review Android pages render on the emulator. Merged with the user's permission. Desktop sizes in CI: linux-x64 57.6, osx-arm64 57.1, win-x64 66.6 MB.
  - Dev machine: the .NET 11 Android workload and the API 37 platform are installed (licences accepted by the user, 2026-12-07); the .NET 10 Android workload no longer resolves.
- [x] `TreatWarningsAsErrors=true`; fix warnings (the SDK sets it; 0 warnings since #14, with `latest-recommended` since #18)
- [x] xunit v2 → xunit.v3 MTP across 8 test projects; `SkippableFact` → `Assert.Skip`
  - PR https://github.com/CheeseSolutions/CheeseFM/pull/13, merged 2026-12-07 by Claude with the user's permission (`a4ed68a`): xunit.v3 3.2.2 (the suite baseline), `OutputType Exe`, global.json `test.runner` MTP; coverlet, Test.Sdk, runner.visualstudio and SkippableFact dropped. 76 `Skip.If/IfNot` → `Assert.SkipWhen/SkipUnless` (65 got the reason "needs the ffmpeg CLI"). `WebGatewayTests` `IAsyncLifetime` → `ValueTask`; `SoundTests` `.Wait()` → `await` (xUnit1031). xUnit1051 off per project (206 calls; threading the token is a separate change). CI runs each suite with `--minimum-expected-tests`, `--long-running 300 --xunit-diagnostics on --timeout 10m` (replaces `--blame-hang`). Per-suite counts equal to the VSTest run (272: App 26, Desktop 1, Ingest 23, Library 74, Metadata 25, Playback 33, UI 31, Vibe 59); 0 warnings; without ffmpeg, Library skips 25 with the reason shown. CI needed one fix: the Desktop suite's only test (MPRIS) skips off Linux, and MTP exits 8 ("zero tests ran") when everything skipped, so that suite passes `--ignore-exit-code 8`.
  - Follow-up done: `TestContext.Current.CancellationToken` threaded (102 calls) and the xUnit1051 suppression removed from all eight test projects: PR https://github.com/CheeseSolutions/CheeseFM/pull/19, merged 2026-12-07 with the user's permission.
- [x] Suite `.editorconfig` + formatting PR (merged 2026-12-07 as `b257346`)
  - PR https://github.com/CheeseSolutions/CheeseFM/pull/15 (branch `hub/editorconfig`, 2026-12-07): managed `.editorconfig`, CI `dotnet format --verify-no-changes` (solution on Linux, Android project in its job), reformat of 135 files (IDE0007 `var`, IDE0011 braces, IDE0055), `.gitattributes` `* text=auto eol=lf` (a CRLF Windows checkout gave IDE0055 that LF does not). Merged with the user's permission. Follow-up: `.git-blame-ignore-revs` with `b257346` (PR #16, merged).
- [x] Managed `.gitattributes` (hub `templates/.gitattributes`, added 2026-12-07): replaced by the managed file in #17
- [x] `cheese doctor` (warn); exceptions: accent tint, ICU. First run (2026-12-07, from the hub): 5 warnings. `sdk-override:InvariantGlobalization` → exception (ICU, culture data); `sdk-override:AnalysisLevel` → fix the code-analysis findings (own PR) or except; `managed-file:.gitattributes` → managed copy; `layout-root-scripts` (`package.sh`, `package.ps1`, `check-size.sh`) → move to `tools/` (layout decision 2026-12-06); `cheese-tool` → pin once released. Then add `dotnet cheese doctor` to CI.
  - PR https://github.com/CheeseSolutions/CheeseFM/pull/17 (2026-12-07): SDK 0.2.0, tool pinned, `cheese.json` (InvariantGlobalization, AnalysisLevel), managed `.gitattributes`, `package.*`/`check-size.sh`/`size-budget.txt` → `tools/` (Linux packages built locally from the new path), doctor in CI (warn). Doctor: no warnings, 2 excepted. All checks green; merged 2026-12-07 with the user's permission
- [x] Code-analysis findings (`AnalysisLevel latest-recommended`), then drop that exception
  - PR https://github.com/CheeseSolutions/CheeseFM/pull/18 (2026-12-07): 125 findings fixed or suppressed with a justification (culture: invariant for stored/sent values, current for UI labels). 0 warnings incl. Android, 272 tests. Merged 2026-12-07 with the user's permission.

## P3: Build tool and CI
- [x] `cheese.json`; FFmpeg + native prebuild through `.github/actions/cheese-native` (ADR 0015), FFmpeg cache kept (key = hash of `native/ffmpeg/build.sh`) (PR #21, 2026-12-08)
- [x] Reusable CI; the snapshot artifact step kept in `extra.yml` (PR #21)
- [x] Remove `package.*`, `check-size.sh`, `size-budget.txt` (budgets → `cheese.json`) (PR #21)
- [x] `changes/` + nightly (PR #22; nightly 1 `v0.3.0-nightly.20261208`)
- [x] 🔐 First release: **0.3.0** (PR #24, 2026-12-08); update LocalFM 0.2.0 → 0.3.0 verified on the Linux AppImage. No APK until the `ANDROID_KEYSTORE_*` secrets exist

## P4: Runtime packages
- [x] (PR #30: the app icon replaces the note glyph) **Branding (user, 2026-12-08):** the in-app brand mark next to "CheeseFM" (top left of the main window) is still
  LocalFM's blue square with a music note; replace it with the new icon (D10). Check the other apps' in-app marks too
  (part of the P4 icons/theme work, `docs/standards/icons-branding.md`)
- [x] Theme: `App.axaml` palette → `CheeseSolutions.Avalonia` keys; accent rose (ADR 0017); `AccentTheme.cs` re-tint → `CheeseTheme.SetAccentOverride`; gains Light + High contrast
  — PR https://github.com/CheeseSolutions/CheeseFM/pull/28 merged 2026-12-09 (`44ab148`); tint fitted per variant (`CoverTint.Fit`), app colours `Fill`, `OnCover`, `CoverBadge`
- [x] Replace `Updates/*` with `CheeseSolutions.Updater` (PR https://github.com/CheeseSolutions/CheeseFM/pull/26, open
  2026-12-09; "Nightly builds" setting added; kv keys unchanged, plus `update.nightly`)
- [x] `AppPaths` → `CheeseSolutions.Platform` (data root `CheeseHub/CheeseFM` unchanged; `CHEESEFM_HOME` now holds
  `config/data/cache`); SQLite settings unchanged (PR #26)
- [x] `Log`/`LogFile` → `AppLog` (D27); the static `Log` API stays and routes through `LogSink` (PR #26)
- [x] PR #26 re-pinned to hub `v0.7.0-preview.2` (tagged 2026-12-09 at `4eedb88`): no `%F`, LocalFM's entry removed; CI green
- [x] PR #26 merged 2026-12-09 (`274f212`, user's OK). Nightly `0.4.0-nightly.20261209` published. Windows update
  test (portable zip, isolated in the scratchpad): `0.3.0-nightly.20261208` → When I quit → installed on exit; the new
  version reads the same library, writes the daily log, shows What's new once (keys cleared) and is not offered
  0.3.0 (no downgrade). In snapshot mode What's new only runs with `CHEESEFM_SNAPSHOT_UPDATE=quit|restart`.
- [x] `WindowChrome`/`CaptionButtons`/`MarkdownView` → `CheeseSolutions.Avalonia` (PR #30, hub 0.9.0); snap layouts
  on Windows 11 are new for CheeseFM with hub 0.9.1 (PR #32)

## P5: Template
- [ ] Contribute the native prebuild-hook pattern to the template docs

## P6: Distribution
- [ ] 🔐 Flathub (PulseAudio/PipeWire permissions, MPRIS)
- [ ] AUR
- [ ] apt/dnf repo
- [ ] Homebrew
- [ ] winget
