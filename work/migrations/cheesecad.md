# Migration checklist: CheeseCAD
Assessment: [../assessments/cheesecad.md](../assessments/cheesecad.md). 🔐 = needs the user's approval.

## P1: Identity
- [x] Pull first (2026-12-05): the clone is in sync with Codeberg at `d795408`. Codeberg has only `main` (no other branches, tags or stashes), so nothing is lost by archiving. The assessment is still current. CI already runs on every PR (no `paths` filter). Commit authors: the user's personal address (27) and a work address (4); confirm copyright before relicensing, as for CheeseFM (D15)
- [x] 🔐 Create `CheeseSolutions/CheeseCAD` (2026-12-05): private, default branch `main`, full history (31 commits) pushed; local remotes are `origin` = GitHub, `codeberg` = old
- [x] 🔐 Archive the Codeberg repo: archived by the user on 2026-12-06 (its `main`, `d795408`, is in GitHub's history); local `codeberg` remote removed
- [x] Repo settings from `docs/guides/repo-settings.md` (2026-12-05): squash-only, auto-delete done
- [x] Private vulnerability reporting: enabled 2026-12-06 when the repo went public
- [x] 🔐 Make the repo public (D22): done 2026-12-06 with the user's approval, after all identity PRs (#1–#6) merged; no secrets in the history
- [x] Relicense LGPL-2.1+ → GPL-3.0-or-later (approved 2026-12-05, D21); rewrite `docs/adr/0006-licensing.md`; SPDX headers in all own files (vendored PlaneGCS keeps LGPL-2.1+). PR [#2](https://github.com/CheeseSolutions/CheeseCAD/pull/2) merged 2026-12-06 (`9f598e4`), CI green (dco, linux, windows); adds THIRD-PARTY-NOTICES.md and ships it with LICENSE in every build. SPDX: only the 2 existing headers were switched; adding headers to the other files waits for `cheese sync` (licensing standard: never by hand)
- [x] App id → `io.github.CheeseSolutions.CheeseCAD` (Flatpak manifest, desktop file, mime.xml, StartupWMClass). PR [#3](https://github.com/CheeseSolutions/CheeseCAD/pull/3) merged 2026-12-06 (`dc67784`, via `cheesecad-app-id.sh`), CI green
- [x] File extension `.cheese` → `.cheesecad` (approved 2026-12-04, D2) (`"format":"cheesecad"` stays); update the MIME type. PR [#3](https://github.com/CheeseSolutions/CheeseCAD/pull/3) merged 2026-12-06 (`dc67784`, via `cheesecad-app-id.sh`), CI green
- [x] CLI binary name `cheese` → `cheesecad` (approved 2026-12-05, D11). Design (user, 2026-12-06): one `cheesecad` command; no args or a design runs the app (separate `CheeseCAD.App` executable, waited for), `info`/`export`/`set` run headless. PR [#4](https://github.com/CheeseSolutions/CheeseCAD/pull/4) merged 2026-12-06 (`7d7702d`), CI green
- [x] Add CONTRIBUTING (DCO), SECURITY.md, CODE_OF_CONDUCT from `templates/`; add `.github/workflows/dco.yml` from `templates/` (global op `dco-check`). PR [#1](https://github.com/CheeseSolutions/CheeseCAD/pull/1), merged 2026-12-06 (`b875b56`), CI green (dco, linux, windows)
- [x] CI runs on every PR (no `paths` filter). Branch protection on `main` (2026-12-06): `linux`, `windows`, `dco` pinned to GitHub Actions (15368), not strict, 0 approvals, linear history, conversations resolved, no force-push or deletion, admins may bypass. Windows CI depends on the vcpkg cache: a cold OCCT build took 3 h 56 min (2026-12-05), a warm run about 7–8 min. P3: save the cache even when later steps fail
- [x] 🔐 Icon: the artist's design, traced (D10). PR [#7](https://github.com/CheeseSolutions/CheeseCAD/pull/7) merged 2026-12-06 (`9b43440`): `packaging/icon/icon.svg`, window icon, title-bar logo instead of the 🧀 emoji, AppImage/Flatpak/README. The Windows `.exe` still has no embedded icon (needs a `.ico`; P2 SDK IconGen)
- [x] README to the standard skeleton (placeholder icon allowed). PR [#5](https://github.com/CheeseSolutions/CheeseCAD/pull/5) merged 2026-12-06 (`5b1529a`): manual → `docs/usage.md`, build → `docs/development.md`
- [x] CLAUDE.md (permanent), enabling the cheesehub plugin. PR [#6](https://github.com/CheeseSolutions/CheeseCAD/pull/6) merged 2026-12-06 (`208bb00`) with `.claude/settings.json` (first app repo to enable the plugin; CheeseGit and CheeseFM still lack it). The architecture diagram in `docs/ARCHITECTURE.md` shows dependencies that differ from the real project references (CLAUDE.md lists the real ones)

## P2: SDK and conventions
- [x] global.json 11.0.100, `CheeseSolutions.Sdk`, net11.0, drop `LangVersion` (PR #8 merged 2026-12-07 as `65b5374`, main CI green)
- [x] CPM imports the package baseline (Avalonia → suite version)
  - Both items: PR https://github.com/CheeseSolutions/CheeseCAD/pull/8 (branch `hub/sdk`, 2026-12-07), all checks green (linux, windows, dco), merged with the user's permission. Build 0 warnings, 183 tests, `examples/bracket` runs. Exceptions: `AnalysisLevel latest` (21 findings in `src/`: 13 CA1859, 4 CA1822, 3 CA1001, 1 CA1854; the 302 CA1707 in `tests/` go away with the managed `.editorconfig`); xunit.v3 4.0.3 (no Avalonia.Headless). `InvariantGlobalization` stays on (the code already uses `InvariantCulture`). Windows `.exe` icon from the SDK (closes the P1 icon gap). Linux CI: Fedora's `dotnet-sdk-11.0`. Flatpak draft → `dotnet11` on 26.08; the offline sources must also hold `CheeseSolutions.Sdk` (untested)
- [x] `AnalysisLevel latest-recommended`: fix the 21 findings in `src/` (own PR, after the `.editorconfig` one)
  - PR https://github.com/CheeseSolutions/CheeseCAD/pull/11 (2026-12-07), merged with the user's permission as `3ca3a4e`. CA1859 ×13, CA1822 ×4, CA1854 ×1 fixed; CA1001 ×3 suppressed with justifications (MainWindow: OnClosed; Viewport: GL context in OnOpenGlDeinit; ScriptServices: process-lifetime singleton). Behaviour change: `MainWindow.OnClosed` also disposes an open sketch
- [x] Suite `.editorconfig` and `.gitattributes` (LF; without it the Windows CI format check can fail on CRLF); formatting-only PR (#9 merged 2026-12-07 as `b5dad92`; `.git-blame-ignore-revs` #10 merged)
  - PR https://github.com/CheeseSolutions/CheeseCAD/pull/9 (branch `hub/editorconfig`, 2026-12-07): managed files, CI style check (Linux), reformat of 9 files. **LF checkouts changed the Windows vcpkg cache key** (`hashFiles('native/vcpkg.json')`), so the first run started a cold OCCT build; fixed with `restore-keys: vcpkg-<os>-` (archives are ABI-addressed, so an older cache is safe). Merged with the user's permission. **Lesson for the managed `.gitattributes` roll-out:** any cache key built from `hashFiles` of a text file changes on Windows the first time
- [x] `TestResults/` stray: untracked (local test output only), nothing in the repo to remove (checked 2026-12-07)
- [x] `cheese doctor` (warn) with exceptions in `cheese.json`. First run (2026-12-07, from the hub): 2 warnings. `package-override:xunit.v3` → exception (no Avalonia.Headless); `cheese-tool` → pin the tool once released. The `aot` exception has no doctor check yet. Then add `dotnet cheese doctor` to CI.
  - PR https://github.com/CheeseSolutions/CheeseCAD/pull/12 (2026-12-07): SDK 0.2.0, tool pinned, `cheese.json` (xunit.v3 exception), doctor in CI (warn). Doctor: no warnings, 1 excepted. All checks green; merged 2026-12-07 with the user's permission

## P3: Build tool and CI
- [x] `cheese.json` (app `src/CheeseCAD.App`, six RIDs); native prebuild through `.github/actions/cheese-native` (ADR 0015): vcpkg on every OS (overlay triplets `native/triplets/<arch>-<os>-cheese`: OCCT shared, the rest static, release only), cache key per RID = hash of `vcpkg.json` + triplets; `native.yml` fills the cache (cold OCCT > 60 min) (PR #15)
- [x] Reusable CI on all three OSes (PR #15 `196d5b7`, 2026-12-08; required: Linux/Windows + `dco`, macOS not required for now)
- [x] macOS native build of `cheese_occt`/`cheese_gcs` (vcpkg; `cc::g_lastError` defined once for AppleClang). Not tried on a Mac yet
- [x] Self-contained publish, the CLI published next to the app (`CheesePublishCli`). **No ReadyToRun:** it added 80 MB (linux-x64 without OCCT: 143 MB vs 223 MB). Budgets for all six RIDs (PR #16; measured in the dry run: Linux 208/211, Windows 295/310, macOS 200/195 MB). Downloads are 82–89 MB. Follow-up: about 100 MB of the Windows publish never reaches the packages (vpk leaves out `*.pdb`, most likely vcpkg's OCCT PDBs); exclude them from the publish so the budget measures what ships
- [x] (PR #15) Windows: link OCCT dynamically (vcpkg `x64-windows` instead of `x64-windows-static-md` in `native/CMakeLists.txt`, ship the `TK*.dll`s) before the first Windows package; the licensing standard requires LGPL components to stay dynamically linked. Then update THIRD-PARTY-NOTICES and ADR-0006, which describe the current static link
- [x] Packaging through `cheese package` (PR #15; dry run 48166798830 2026-12-08: all six RIDs build; the linux-x64 AppImage runs `info`/`export` on its own bundled OCCT and opens a design in the GUI (checked by the user), the tarball has the MIME type; publish failed on the missing manifests folder, fixed in hub `8cd5d0b` / 0.6.0-preview.2 (PR #17); dry run 48174618232 fully green, planned 0.1.0): OCCT bundling stays in CheeseCAD's native build (`native/cmake/bundle-deps.cmake`, not in `cheese`); metainfo + `nfpm.yaml`; the app (main exe) hands CLI verbs to `cheesecad`; Velopack hooks in the app (no in-app update UI until P4). `.cheesecad` MIME in the distro tarball needs hub 0.6.0 (`5939d2d`). File association on Windows/macOS: later (Velopack does not register file types)
- [x] Versioning + `changes/`; nightly (PR #15: `release.yml`, `nightly.yml`, fragment `release-packages.md`)
- [x] In-app updater before the first release (PR #18; local 0.0.1 → 0.0.2 AppImage update verified with the user)
- [x] 🔐 First release **0.1.0** (PR #19 `8e0a886`, run 48182079321, 2026-12-08): six RIDs, Latest, 42 files

## P4: Runtime packages
- [x] Collect hard-coded colours into one place: `AppTheme.cs` (app tokens per theme variant; PR #23)
- [x] Switch to `CheeseSolutions.Theme` tokens (C# API); blue accent (`fleet.json`, theming standard); viewport/selection colours as app tokens: PR #23 (merged `f6ed06e`)
- [x] `Icons.cs` vectors → shared icon set where overlapping (nine: new, open, save, undo, redo, settings, measure,
  delete, finish; PR #25); CAD and constraint glyphs stay local. Follow-ups: the local glyphs use stroke 1.6, the
  shared ones 2; CheeseCAD has no snapshot mode, so the banner has no snapshot hook
- [x] Settings/Recovery paths → `CheeseSolutions.Platform` (`CheeseHub/CheeseCAD`; moved once, on Windows only
  `recovery/` leaves `%LOCALAPPDATA%\CheeseCAD`), `settings.json` via `JsonSettingsStore`, daily `AppLog`
  (PR https://github.com/CheeseSolutions/CheeseCAD/pull/20, open 2026-12-09)
- [x] Updater integration (`CheeseSolutions.Updater`; the bar on `UpdateFlow` + Skip; Nightly builds setting) (PR #20).
  The shared Avalonia banner and a rendered What's new come with step 3
- [x] PR #20 merged 2026-12-09 (`362c95e`, user's OK). The first nightly failed in `vpk pack` on win-x64 ("Unable to
  verify VelopackApp is called": the call moved into the hub package; AOT apps are not scanned). Fix PR
  https://github.com/CheeseSolutions/CheeseCAD/pull/21 (call it in `Main`); verified locally with `vpk pack` on a
  win-x64 publish. Nothing was published. PR #21 merged 2026-12-09 (`38c93d1`, user's OK; labelled `no-changelog`).
  Nightly `0.2.0-nightly.20261209` published, all six RIDs. The win-x64 portable started with `CHEESECAD_HOME` in the
  scratchpad: window up, daily log with start and close, clean exit, the user's real folders untouched
- [x] **Update test on Linux (2026-12-10):** AppImage of nightly `0.2.0-nightly.20261209.2` (old bar), isolated
  (`CHEESECAD_HOME` in the scratchpad, Xvfb + X11), updated to `0.2.0-nightly.20261210` (first with the shared banner,
  dispatched by hand) with **When I quit**: Velopack replaced the AppImage in place on exit (~1 s). The new copy showed
  the new title bar and What's new once (Markdown rendered; notes cleared from settings after "Got it"), no banner on
  start, Help ▸ Check for updates → "CheeseCAD 0.2.0-nightly.20261210 is up to date.", window placement saved and
  restored. Not covered then: **Restart now**, Windows and macOS
- [x] **0.1.0 → new build on Linux (2026-12-10):** the 0.1.0 AppImage with `XDG_CONFIG_HOME`/`XDG_DATA_HOME` in the
  scratchpad and `CHEESECAD_UPDATE_SOURCE` = a folder with nightly `.2`'s full package and its releases file copied as
  `releases.linux-x64.json`: 0.1.0's own bar offered it, When I quit applied it; the new version moved
  `config/cheesecad` → `config/CheeseHub/CheeseCAD` (logged) with every value kept. No What's new (0.1.0 stores no
  notes). Done before releasing 0.2.0
- [x] **Restart now on Linux (2026-12-10):** the same isolated copy, now `0.2.0-nightly.20261210` (shared banner), offered
  `0.2.0-nightly.20261210.2` (dispatched by hand). With an unsaved parameter: Restart now downloaded with progress in
  the banner (buttons disabled), then asked to save; **Cancel** kept CheeseCAD and the change, the banner offered the
  update again; Restart now → **Don't save** applied and restarted into `.2` (~1 s), What's new once, no recovery
  prompt, notes cleared. Nit: the restarted-from session logs no "Closed" line (the process leaves through Velopack).
  Windows 11 (user, `.2` Portable zip): snap layouts on maximize, caption buttons, title bar "work perfectly".
  Not covered: Save in the prompt, the Windows update path, macOS
- [x] At the hub 0.7.0 pin (PR #22): drop the `VelopackLocator.IsCurrentSet` check in `AppUpdates.Create` (hub `a1444a2` fixed
  `CheeseUpdates.Create`)
- [ ] Offer the rebindable-shortcut system and the title bar as hub candidates

## P5: Template
- [ ] None (CheeseCAD is not the template reference)

## P6: Distribution
- [ ] 🔐 Flathub (OCCT in the manifest)
- [ ] AUR
- [ ] apt/dnf repo
- [ ] Homebrew cask
- [ ] winget
