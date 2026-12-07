# Migration checklist: FretBuzz → RiffRind

> **On hold (2026-12-04):** all RiffRind work is postponed until the user is at their main work PC. Do not start any item here, including the rename, until the user resumes it.

Assessment: [../assessments/riffrind.md](../assessments/riffrind.md). 🔐 = needs the user's approval.

## P1: Identity
- [ ] Merge or close all open branches (the rename invalidates them)
- [ ] Scripted rename commit (git mv + case-preserving replace; exclude `third_party/`): Fretbuzz→RiffRind, fretbuzz→riffrind, FRETBUZZ→RIFFRIND, `fb_`→`rr_`, `FB0001`→`RR0001`, `fbprobe/fbbench`→`rrprobe/rrbench`, `.fretbuzz.json`→`.riffrind.json`, `~/Music/Fretbuzz`→`~/Music/RiffRind`, PipeWire/JACK client names, `FretbuzzPluginWindow`; build + test green
- [ ] `HostStrings.cs`: Name/Vendor RiffRind/CheeseSolutions, URL → GitHub, version from the assembly
- [ ] 🔐 Create `CheeseSolutions/RiffRind`, push, drop Codeberg
- [ ] 🔐 License: app GPL-3.0-or-later with a plugin exception; `RiffRind.Sdk`, template and samples MIT (or LGPL-3.0)
- [ ] 🔐 **Song import legal decision** (D7)
- [ ] App id `io.github.CheeseSolutions.RiffRind`
- [ ] CONTRIBUTING (DCO), SECURITY.md, CODE_OF_CONDUCT, branch protection
- [ ] 🔐 Icon: designed (D10), in `branding/riffrind/` (`icon.svg`, `icon-single-cut.svg`); move it into the repo after the rename
- [ ] README (none exists) to the standard skeleton
- [ ] Split the 74 KB CLAUDE.md: permanent (rules, architecture, commands) vs `work/status.md` (milestones)
- [ ] Delete `imgui.ini`; move `spikes/` reports to `work/` or archive

## P2: SDK and conventions
- [ ] global.json 11.0.100, `CheeseSolutions.Sdk`, net11.0; keep the engine-specific targets local
- [ ] xunit v2 → xunit.v3 MTP (`tests/Directory.Build.props`, 18 projects)
- [ ] Contribute `.editorconfig` as the suite base; reconcile differences
- [ ] Managed `.gitattributes` (hub `templates/.gitattributes`)
- [ ] `cheese doctor` (warn while migrating, `--strict` once clean); exceptions: AOT (app JIT), UI framework, macOS

## P3: Build tool and CI
- [ ] `cheese.json` prebuild: `publish-engine.sh` (AOT engine per RID), gcc test plugins
- [ ] Reusable CI on Linux/Windows (macOS build-only until CoreAudio exists)
- [ ] Packaging: AppImage/deb/rpm/Flatpak (PipeWire + realtime permissions), Setup/zip; size budget
- [ ] `changes/` + nightly
- [ ] 🔐 First release

## P4: Runtime packages
- [ ] `Theme.cs` values → `CheeseSolutions.Theme` tokens (Vector4 adapter); game note/string colours stay app tokens
- [ ] `AppPaths.cs` → `CheeseSolutions.Platform` (`CheeseHub/RiffRind`); one-time move from `~/.config/fretbuzz`
- [ ] `CheeseSolutions.Updater` core + update banner drawn in the SDL UI
- [ ] Consider `RR0001` for an opt-in `CheeseSolutions.Analyzers`

## P5: Template
- [ ] `riffrind-plugin` template stays in-repo (plugin authors' template, not a suite app template)

## P6: Distribution
- [ ] 🔐 Flathub (audio device access)
- [ ] AUR
- [ ] apt/dnf repo
- [ ] winget
- [ ] macOS later (CoreAudio backend first)
