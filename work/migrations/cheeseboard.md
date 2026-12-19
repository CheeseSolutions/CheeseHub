# Checklist: CheeseBoard's first release

Assessment: [../assessments/cheeseboard.md](../assessments/cheeseboard.md). 🔐 = needs the user's approval; 👤 = only the
user can do it. One PR per item in the app repo.

## 1. Make it releasable
- [ ] `VelopackApp` call in `Main`; then a nightly that passes on all six RIDs
- [ ] CI runs all five test suites with real floors (about Core 550, App 130, Formats 95, Simulation 68, Scripting 42)
- [ ] 👤 Release App: install it on CheeseBoard, and give the repo access to the org's `RELEASE_APP_CLIENT_ID` variable and
      `RELEASE_APP_PRIVATE_KEY` secret
- [ ] 👤 Renovate App: add CheeseBoard to its installation; then merge the "Update CheeseHub" PR (0.24.0 → 0.28.0) 🔐
- [ ] 🔐 `dotnet cheese repo protect --exclude macos` (drops the required macOS jobs, turns Dependabot alerts on)

## 2. Icon
- [ ] 👤 Sign-off on `work/icons/cheeseboard/` (and the bite on the right)
- [ ] `branding/sources/cheeseboard.png` in the hub; `icon.svg` in the app; delete the drafts in both repos;
      `fleet.json` `icon: "permanent"`

## 3. Release polish
- [ ] Flatpak: `--socket=pulseaudio`, `--filesystem=home`
- [ ] `THIRD-PARTY-NOTICES.md` complete
- [ ] Metainfo: screenshots, media type, feature list
- [ ] README without milestone wording, dark and light screenshots in `docs/screenshots/`
- [ ] `docs/development.md`, `docs/testing.md`; `CLAUDE.md` without status, complete project map
- [ ] Decide: ship `cheeseboard-cli` in the packages (as CheeseCAD does), or take it off the README's feature list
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
