# Packaging and distribution

## Platforms and RIDs (MUST for desktop apps)
`linux-x64`, `linux-arm64`, `win-x64`, `win-arm64`, `osx-arm64`, `osx-x64`. A missing RID is a documented exception, e.g. a native dependency that is not yet ported.

## Build output
- **SHOULD** use Native AOT (`PublishAot`, `StripSymbols`). If AOT is impossible (Roslyn scripting, plugin JIT), publish self-contained + ReadyToRun + trimmed where safe, and document the exception.
- **SHOULD** enforce a size budget per RID for the publish folder, kept in `cheese.json` (`sizeBudgetMB`) and checked by `cheese publish`. CI fails when it is exceeded.
- Native libraries are built by the app's `native/` scripts and cached in CI. LGPL natives stay as separate shared libraries.

## Formats per OS (MUST unless noted)
| OS | Formats | Updates |
|---|---|---|
| Windows | Velopack `Setup.exe`, portable zip; winget manifest | in-app (Setup/portable) |
| macOS | Velopack `.pkg`, `.dmg`, portable zip; Homebrew cask (SHOULD) | in-app |
| Linux | AppImage (in-app updates), `.tar.gz`, `.deb`, `.rpm` (nfpm); Flatpak template (`packaging/flatpak/<app-id>.yml.in`); AUR `-bin` PKGBUILD | AppImage in-app; others notice only |

Packaging metadata MUST be written once, in the AppStream metainfo (R31): its `<summary>`, `<description>`,
`<categories>` and `<keywords>`. The desktop file, nfpm, winget and the PKGBUILD take them through `cheese package` and
`cheese manifests` tokens (`docs/guides/cheese-tool.md`), and the app's own launcher entry through the SDK's
`CheeseApp`; `cheese doctor` reports copies (`metadata-copy`).

An AppImage MUST offer to add itself to the applications menu (R30; it has no installer): CheeseSolutions.Avalonia
`DesktopEntryViewModel`, with the same name, categories and keywords as the app's packaged `.desktop` file.

All of these are produced by `cheese package`, and the manifests by `cheese manifests` (`docs/guides/cheese-tool.md`). Apps that have not switched still use their own `tools/package.*` and `packaging/fill.sh`.

## Channels (SHOULD, see `docs/guides/linux-distribution.md`)
1. GitHub Releases (always).
2. winget, published automatically on stable releases.
3. The CheeseSolutions Flatpak repo (`CheeseSolutions/flatpak`, ADR 0021). Flathub only as a listing the maintainer
   writes and submits by hand (Flathub bans AI-written manifests and AI-opened PRs).
4. AUR `-bin` (deferred while AUR registration is closed).
5. Homebrew tap `CheeseSolutions/homebrew-tap` (postponed until macOS signing, D5).
6. The CheeseHub signed apt/dnf repo (`CheeseSolutions/packages`, ADR 0020).

The download site `cheesesolutions.github.io` (ADR 0022) lists every app with the live channels of its `cheese.json`.
An app MUST record each live channel in `cheese.json` → `channels`, so the README and the site recommend it. The suite's
apt/dnf repo and Flatpak repo are live for every app by default (the Flatpak repo once `packaging/flatpak/<id>.yml.in`
exists); `""` as the id leaves one out.

## Signing (SHOULD, open decision)
- Windows: Authenticode through SignPath Foundation or Azure Trusted Signing.
- macOS: Developer ID + notarization.
- Linux repos: the suite GPG key.

See `docs/guides/signing.md`.

**Current state (2026-12-04):** releases ship **unsigned** on Windows and macOS. macOS binaries still get a free **ad-hoc signature** (`codesign -s -`), which Apple Silicon requires to run them at all. READMEs and release notes explain the one-time Gatekeeper ("Open Anyway") and SmartScreen ("More info → Run anyway") steps.

## Desktop integration (MUST)
- The Flatpak display sockets MUST match how the app draws (decision 2026-12-12): an app on X11 (Avalonia's default,
  XWayland on a Wayland desktop) declares `--socket=x11`; an app on native Wayland with an X11 fallback
  (`UseCheeseDesktop(..., nativeWayland: true)`) declares `--socket=wayland` and `--socket=fallback-x11`; an app where
  the user picks the backend declares both `x11` and `wayland`. Native Wayland everywhere with
  `wayland` + `fallback-x11` is the goal once Avalonia calls its Wayland backend stable (12.2: experimental).
- The app id is used consistently in the desktop file, metainfo, Flatpak, `StartupWMClass` / X11 WM_CLASS / Wayland app_id, the macOS bundle id and the Windows AUMID.
- Custom file types are registered: the shared-mime-info XML on Linux, Info.plist `CFBundleDocumentTypes` on macOS, and the installer on Windows.
- Distro packages install to `/usr/lib/<name>` with `/usr/bin/<name>` as a symlink.
