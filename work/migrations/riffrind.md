# Migration checklist: FretBuzz → RiffRind

Assessment: [../assessments/riffrind.md](../assessments/riffrind.md). 🔐 = needs the user's approval.

## P1: Identity
Done locally on the app's `main` (2026-12-12; nothing pushed to GitHub yet): `873845f` rename (`riffrind-rename.sh`),
`ab68891` AlphaTab test race (exposed by the rename's new test order), `67d7d3a` data locations, `03b62bc` license +
README + icon, `3e94a6c` parked patches. Build 0 warnings; all 18 test assemblies green (Detection skips GuitarSet
until `~/.cache/riffrind` exists; the documented allocation flake can still hit a full parallel run).
- [x] Branches: `seek-lag` fast-forwarded; `piano-working` parked as renamed patches (`work/parked/piano-working/`)
- [x] Final pre-rename `main` (`cfef868`) pushed to Codeberg
- [x] Scripted rename commit (`riffrind-rename.sh`), build + test green
- [x] Data locations: `<AppData>/CheeseHub/RiffRind`, `~/Music/RiffRind`, one-time moves from the Fretbuzz folders
- [x] `HostStrings.cs`: RiffRind / CheeseSolutions / GitHub URL / assembly version
- [x] License: GPL-3.0-or-later + `PLUGIN-EXCEPTION.md`; Sdk, analyzer, template, samples MIT (D9)
- [x] Song import (D7): kept as is
- [x] App id `io.github.CheeseSolutions.RiffRind` (used from P3 packaging on; nothing carried an id before)
- [x] CONTRIBUTING (DCO), SECURITY.md, CODE_OF_CONDUCT
- [x] Icon in `packaging/icon/` (`icon.svg`, `icon-single-cut.svg`)
- [x] README to the standard skeleton
- [x] CLAUDE.md is already short (8.8 KB, history in `docs/history.md`); no `imgui.ini` left
- [ ] 🔐 Create `CheeseSolutions/RiffRind`, push `main`; the user archives Codeberg
- [ ] Branch protection (`cheese repo protect`) after the first green CI
- [ ] Remove `branding/riffrind/` from the hub once the repo is pushed
- [ ] Later (P3): milestone docs (`docs/M*.md`, `cleanup-*.md`, `P*-*.md`) and `spikes/` → `work/` or archive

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
- [ ] `AppPaths.cs` → `CheeseSolutions.Platform`: config already in `CheeseHub/RiffRind` (P1); split models/irs/plugins/tones (data) and art/library caches (cache) out with `FolderMove.MoveOnce(old, new, entries)`; `RIFFRIND_HOME`/`CHEESEHUB_HOME`
- [ ] `CheeseSolutions.Updater` core + update banner drawn in the SDL UI
- [ ] Consider `RR0001` for an opt-in `CheeseSolutions.Analyzers`

## P5: Template
- [ ] `riffrind-plugin` template stays in-repo (plugin authors' template, not a suite app template)

## P6: Distribution
- [ ] ~~Flathub~~: not ours to do (Flathub bans AI-written manifests); the own Flatpak repo instead (ADR 0021)
- [ ] AUR
- [ ] apt/dnf repo
- [ ] winget
- [ ] macOS later (CoreAudio backend first)
