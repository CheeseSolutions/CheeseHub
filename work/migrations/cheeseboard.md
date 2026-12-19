# Checklist: CheeseBoard's first release

Assessment: [../assessments/cheeseboard.md](../assessments/cheeseboard.md). 🔐 = needs the user's approval; 👤 = only the
user can do it. One PR per item in the app repo.

## 1. Make it releasable
- [ ] `VelopackApp` call in `Main` (CheeseBoard#50); then a nightly that passes on all six RIDs
- [ ] Simulation stops after some signal changes, a SpiceSharp 3.2.3 bug worked around (CheeseBoard#56; found by #51 on macOS)
- [ ] Auto layout takes 4 s to stop on a busy Windows; two flaky editor tests (CheeseBoard#57)
- [ ] CI runs all five test suites with real floors (CheeseBoard#51, after #56 and #57)
- [ ] 👤 Release App: installed on CheeseBoard (user, 2026-12-19); still open: give the repo access to the org's `RELEASE_APP_CLIENT_ID` variable and
      `RELEASE_APP_PRIVATE_KEY` secret
- [x] 👤 Renovate App: CheeseBoard added (user, 2026-12-19)
- [ ] 🔐 Merge "Update CheeseHub" 0.24.0 → 0.28.0 (CheeseBoard#54)
- [ ] 🔐 `dotnet cheese repo protect --exclude macos` (drops the required macOS jobs, turns Dependabot alerts on)

## 2. Icon
- [x] Sign-off (user, 2026-12-19; the bite at the top right stays)
- [x] `branding/sources/cheeseboard.png` in the hub, drafts deleted
- [ ] `icon.svg` in the app (CheeseBoard#52); then `fleet.json` `icon: "permanent"`

## 3. Release polish
- [ ] Flatpak: `--socket=pulseaudio`, `--filesystem=home`
- [ ] `THIRD-PARTY-NOTICES.md` complete
- [ ] Metainfo: screenshots, media type, feature list
- [ ] README without milestone wording, dark and light screenshots in `docs/screenshots/`
- [ ] `docs/development.md`, `docs/testing.md`; `CLAUDE.md` without status, complete project map
- [ ] `cheeseboard-cli` in every package (user, 2026-12-19; CheeseBoard#53)
- [ ] Changelog: merge the 70 fragments into a short first-release list

## 4. Release
- [ ] 👤 Test a nightly (Linux and Windows at least): install, the samples, simulate, lay out, export, sound, update
- [ ] 🔐 Dispatch `release.yml`, review "Release v0.1.0", merge
- [ ] Verify GitHub Release, apt/dnf, Flatpak (both start by themselves, ADR 0026), the download site
- [ ] First winget version by hand (`docs/guides/winget.md`); access to `WINGET_TOKEN` once it is accepted
- [ ] 🔐 Repo description and homepage; org profile README row; hub README and `fleet.json` status

## Hub follow-ups (not blocking)
- [ ] `cheese doctor`: JIT app without `VelopackApp` in `Main`; test projects missing from `ci.yml` or with a floor of 1
- [ ] `scaffold-app`: `--exclude macos`, release App and secret access, repo description and homepage
- [ ] A failing nightly reports itself (as `publish-watch.yml` does for the channels)
- [ ] 🔐 Dependabot alerts on in CheeseCAD
