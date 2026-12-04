# Migration checklist: LocalFM (rename pending)
Assessment: [../assessments/localfm.md](../assessments/localfm.md). 🔐 = needs the user's approval. `<Name>` = the chosen new name (proposed: Fondue).

## P1: Identity
- [ ] 🔐 **Choose the name**: Fondue / Raclette / CheeseFM / other
- [ ] Scripted rename commit: projects, namespaces, slnx, `LocalFMAppId`, `LOCALFM_*` env vars, `-p:LocalFMUpdater`, `localfm_native`, `/usr/lib/localfm`, packId, winget id, MPRIS bus name (`org.mpris.MediaPlayer2.<name>`), `.localfm-kb` → `.<name>-kb`
- [ ] 🔐 Create `CheeseSolutions/<Name>`, push, drop Codeberg
- [ ] 🔐 Relicense MIT → GPL-3.0-or-later; keep `FFmpeg-COPYING.LGPLv2.1.txt` and the third-party notices
- [ ] App id `io.github.CheeseSolutions.<Name>` (desktop, metainfo, Flatpak, macOS bundle id, WM_CLASS)
- [ ] CONTRIBUTING (DCO), SECURITY.md, CODE_OF_CONDUCT, branch protection
- [ ] 🔐 Icon design under the new name
- [ ] README to the standard skeleton
- [ ] CLAUDE.md; move `docs/kinetic-lyrics.md` to `work/`; turn `.claude/skills/ui-review` into a hub skill candidate

## P2: SDK and conventions
- [ ] global.json 11.0.100, `CheeseSolutions.Sdk`, net11.0
- [ ] `TreatWarningsAsErrors=true`; fix warnings
- [ ] xunit v2 → xunit.v3 MTP across 8 test projects; `SkippableFact` → `Assert.Skip`
- [ ] Suite `.editorconfig` + formatting PR
- [ ] `cheese doctor` (warn); exceptions: accent tint, ICU

## P3: Build tool and CI
- [ ] `cheese.json` with an FFmpeg + native prebuild hook; keep the FFmpeg cache (key = hash of `native/ffmpeg/build.sh`)
- [ ] Reusable CI; keep the snapshot artifact step
- [ ] Remove `package.*`, `check-size.sh`, `size-budget.txt` (budgets → `cheese.json`)
- [ ] `changes/` + nightly
- [ ] 🔐 First release

## P4: Runtime packages
- [ ] Theme: `App.axaml` palette → tokens; `AccentTheme.cs` re-tint kept (default amber)
- [ ] Replace `Updates/*` with `CheeseSolutions.Updater`
- [ ] `AppPaths` → `CheeseSolutions.Platform` (data root `CheeseHub/<Name>`); SQLite settings unchanged
- [ ] `Log`/`LogFile` → offer as the basis for the `CheeseSolutions.Platform` logging
- [ ] `WindowChrome`/`CaptionButtons`/`MarkdownView` → `CheeseSolutions.Avalonia` (shared with CheeseGit)

## P5: Template
- [ ] Contribute the native prebuild-hook pattern to the template docs

## P6: Distribution
- [ ] 🔐 Flathub (PulseAudio/PipeWire permissions, MPRIS)
- [ ] AUR
- [ ] apt/dnf repo
- [ ] Homebrew
- [ ] winget
