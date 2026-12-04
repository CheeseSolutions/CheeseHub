# Migration checklist: CheeseCAD
Assessment: [../assessments/cheesecad.md](../assessments/cheesecad.md). 🔐 = needs the user's approval.

## P1: Identity
- [ ] 🔐 Create `CheeseSolutions/CheeseCAD`, push full history, archive/remove the Codeberg repo
- [ ] 🔐 Relicense LGPL-2.1+ → GPL-3.0-or-later; rewrite `docs/adr/0006-licensing.md`; SPDX headers in all files
- [ ] App id → `io.github.CheeseSolutions.CheeseCAD` (Flatpak manifest, desktop file, mime.xml, StartupWMClass)
- [ ] File extension `.cheese` → `.cheesecad` (approved 2026-12-04) (`"format":"cheesecad"` stays); update the MIME type
- [ ] 🔐 CLI binary name `cheese` → `cheesecad`
- [ ] Add CONTRIBUTING (DCO), SECURITY.md, CODE_OF_CONDUCT, branch protection
- [ ] 🔐 Icon design (design-icon skill), replacing the 🧀 emoji in `TitleBar.cs`
- [ ] README to the standard skeleton (placeholder icon allowed)
- [ ] CLAUDE.md (permanent), enabling the cheesehub plugin

## P2: SDK and conventions
- [ ] global.json 11.0.100, `CheeseSolutions.Sdk`, net11.0, drop `LangVersion`
- [ ] CPM imports the package baseline (Avalonia → suite version)
- [ ] Suite `.editorconfig`; formatting-only PR
- [ ] Remove the `TestResults/` stray; `cheese doctor` (warn) with exceptions in `cheese.json` (aot)

## P3: Build tool and CI
- [ ] `cheese.json`: prebuild hooks (`native/` cmake on Linux/macOS, `native/build.ps1` on Windows), vcpkg cache key
- [ ] Reusable CI on Linux/Windows; add macOS once the native build works
- [ ] macOS native build of `cheese_occt`/`cheese_gcs`
- [ ] Self-contained R2R publish; measure and set the size budget
- [ ] Packaging: AppImage (port the `ldd` bundling into `cheese`), deb/rpm, Flatpak, Setup/zip, pkg/dmg; file association on all OSes
- [ ] Versioning + `changes/`; nightly
- [ ] 🔐 First release v0.1

## P4: Runtime packages
- [ ] Collect hard-coded colours (`Panels.cs`, `Ribbon.cs`, `TitleBar.cs`, `SketchMode.cs`, `MeasureTool.cs`, `ScriptEditor.cs`, `ViewCube.cs`, `SceneRenderer.cs`) into one place
- [ ] Switch to `CheeseSolutions.Theme` tokens (C# API); amber accent; viewport/selection colours as app tokens
- [ ] `Icons.cs` vectors → shared icon set where overlapping; CAD-specific glyphs stay local
- [ ] Settings/Recovery paths → `CheeseSolutions.Platform` (`CheeseHub/CheeseCAD`)
- [ ] Updater integration (`CheeseSolutions.Updater` + Avalonia banner)
- [ ] Offer the rebindable-shortcut system and the title bar as hub candidates

## P5: Template
- [ ] None (CheeseCAD is not the template reference)

## P6: Distribution
- [ ] 🔐 Flathub (OCCT in the manifest)
- [ ] AUR
- [ ] apt/dnf repo
- [ ] Homebrew cask
- [ ] winget
