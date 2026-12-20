# Checklist: CheeseBoard's first release

Assessment: [../assessments/cheeseboard.md](../assessments/cheeseboard.md). 🔐 = needs the user's approval; 👤 = only the
user can do it. One PR per item in the app repo.

## 1. Make it releasable
- [x] `VelopackApp` call in `Main` (CheeseBoard#50, merged 2026-12-19)
- [x] Release dry run on all six RIDs (run 50483873923, 2026-12-19). deb (Debian) and rpm (Fedora) install and start the app in
      clean containers; the Windows, macOS and arm64 packages are built but were never started
- [x] A nightly that passes and is published: v0.1.0-nightly.20261219, started by hand, 42 files for all six RIDs; the linux-x64
      AppImage starts and its CLI checks all samples. The next one only comes after a merge to `main` (scheduled for 02:17 UTC,
      but GitHub started the last five between 07:55 and 21:43 UTC)
- [x] Simulation stops after some signal changes, a SpiceSharp 3.2.3 bug worked around (CheeseBoard#56; found by #51 on macOS)
- [x] Auto layout takes 4 s to stop on a busy Windows; two flaky editor tests (CheeseBoard#57)
- [x] A simulation test that looked before the output had settled (CheeseBoard#62; failed once on macOS)
- [x] CI runs all five test suites with real floors (CheeseBoard#51, after #56 and #57)
- [x] Release App: the org's `RELEASE_APP_CLIENT_ID` variable and `RELEASE_APP_PRIVATE_KEY` secret are shared with the repo (2026-12-19)
- [x] 👤 Release App: its installation lists CheeseBoard (user, 2026-12-19)
- [x] 👤 Renovate App: CheeseBoard added (user, 2026-12-19)
- [x] 🔐 Merge "Update CheeseHub" 0.24.0 → 0.28.0 (CheeseBoard#54)
- [x] 🔐 `dotnet cheese repo protect --exclude macos` (2026-12-19; macOS jobs no longer required, Dependabot alerts on, `repo check`
      passes)

## 2. Icon
- [x] Sign-off (user, 2026-12-19; the bite at the top right stays)
- [x] `branding/sources/cheeseboard.png` in the hub, drafts deleted
- [x] `icon.svg` in the app (CheeseBoard#52); `fleet.json` `icon: "permanent"`

## 3. Release polish
- [x] Schematic names and values clear of wires, parts and each other (CheeseBoard#58)
- [x] Flatpak: `--socket=pulseaudio`, `--filesystem=home` (CheeseBoard#59; sound and a file from home tested in a local build)
- [x] `THIRD-PARTY-NOTICES.md` complete (CheeseBoard#60)
- [x] Where the transistor, JFET and diode parameters in `SpiceModels.cs` come from: copies and mixtures of published models, most
      without terms that allow it, two BC types off by ten (the check: `work/assessments/cheeseboard-models.md` until hub commit `555618b`)
- [x] Own values fitted to datasheets (user, 2026-12-19)
- [x] CheeseBoard#65: 20 parts, EL84 and 6V6; the app's `docs/models.md`; 109 datasheet checks
- [x] Metainfo: screenshots, media type, feature list (CheeseBoard#61, after #58)
- [x] README without milestone wording; `docs/development.md`, `docs/testing.md`; `CLAUDE.md` without status, complete project
      map; architecture page true to the code (CheeseBoard#63)
- [x] `cheeseboard-cli` in every package (user, 2026-12-19; CheeseBoard#53)
- [x] In the dry run's macOS bundles; a local Flatpak build of its manifest runs it. The PKGBUILD links it (not built)
- [x] Changelog: 72 fragments become a first-release list of 15 (CheeseBoard#64)

## 4. Release
- [x] 👤 v0.1.0-nightly.20261219.2 tested (user, 2026-12-20)
- [x] 🔐 v0.1.0 released 2026-12-20 (CheeseBoard#66, run 50608512775): 42 files, all six RIDs. The linux-x64 AppImage starts, its tarball's CLI checks
      all samples
- [x] apt/dnf, Flatpak and the download site serve 0.1.0; all three runs were started by the release (ADR 0026), and their install
      checks pass (Debian, Ubuntu, Fedora; Flatpak in Fedora)
- [x] README install section (CheeseBoard#67)
- [x] 🔐 First winget version submitted 2026-12-20: microsoft/winget-pkgs#512139
- [ ] winget accepted: `"winget"` in `cheese.json` → `channels`, `cheese readme`; access to `WINGET_TOKEN` once it is accepted
- [x] Repo description and homepage; org profile README (`CheeseSolutions/.github#2`); hub README and `fleet.json` status

## Hub follow-ups (not blocking)
- [x] `cheese doctor`: `startup-hooks`, `ci-tests`, `ci-test-floor` (2026-12-20; in the next hub release)
- [x] 🔐 CheeseCAD#92 (merged 2026-12-20): App floor 6 → 24, Model 110 → 180
- [x] `scaffold-app` and `template.md`, "Before the first public release" (2026-12-20): `--exclude macos`, release App and secret access, repo description and homepage
- [x] A failing nightly reports itself: `nightly-watch.yml` (ADR 0028; tested on GitHub, CheeseHub#8). Hub v0.29.0, live in all
      five apps (2026-12-20)
- [x] 🔐 Dependabot alerts on in CheeseCAD (2026-12-20; none reported)
- [x] 🔐 Notices of the other apps (merged 2026-12-20): CheeseGit#83 (with the 55 syntax-grammar projects), CheeseCAD#93 (oneTBB and
      libxml2 removed: in no build), CheeseFM#68, RiffRind#39 (with the code inside SDL 3)
