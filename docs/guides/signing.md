# Code and package signing

> **Status:** macOS: no Apple Developer Program for now (ad-hoc signature only, not notarized; D5). Windows: ship unsigned for now (D6). The revisit trigger (public repos with release CI) is met: applying to SignPath Foundation (preferred) or Certum is open. Unsigned releases are allowed; `app-release.yml` signs only when the secrets below are set.

## Windows
Unsigned installers trigger SmartScreen's "Windows protected your PC" warning. winget accepts unsigned packages.

| Option | Cost | Requirements | Notes |
|---|---|---|---|
| **SignPath Foundation** (OSS program) | Free | Public OSS repo, OSI licence (GPL-3.0 qualifies), builds from CI with a verified origin, an application and review. The certificate is issued to SignPath Foundation, and the publisher shows as "SignPath Foundation" | Signing runs through their GitHub Action; artifacts are uploaded for signing |
| **Azure Trusted Signing** | ~USD 10 / month | Azure subscription and identity validation (individual or org, region-dependent availability) | Publisher name is ours. Velopack supports it via `--azureTrustedSignFile` |
| **Certum Open Source Code Signing** | ~EUR 25–70 / year + a card reader, or the SimplySign cloud | Identity check of an individual open-source developer | The publisher shows *your name*. SmartScreen reputation still builds over time. Using it from CI through SimplySign cloud signing is awkward |
| Classic OV certificate (DigiCert, Sectigo, …) | ~USD 200–400 / year, HSM or cloud key required since 2023 | Identity or company check | No longer worth it: since 2024, even EV certificates no longer skip SmartScreen reputation |
| Classic OV/EV certificate | ~USD 200–500 / year + HSM | Hardware token or cloud HSM | Not recommended |

**Recommendation:** apply to SignPath Foundation first; Azure Trusted Signing is the fallback. Velopack signs through `--signTemplate` (an existing `WINDOWS_SIGN_TEMPLATE` secret) or through the Azure options.

## macOS
- Without notarization, Gatekeeper blocks the app, and users have to right-click → Open, or use `xattr -d com.apple.quarantine`.
- Notarization requires the **Apple Developer Program** (USD 99 / year), which provides "Developer ID Application" and "Developer ID Installer" certificates.
- Flow:
  1. codesign with the hardened runtime.
  2. `xcrun notarytool submit --wait` using an app-specific password or an App Store Connect API key.
  3. `xcrun stapler staple` the `.app`, `.pkg` and `.dmg`.
  Velopack does steps 1–3 for its outputs when `--signAppIdentity`, `--signInstallIdentity` and `--notaryProfile` are set. The hub's `app-release.yml` wires this up from the secrets below (`VPK_SIGN_*`, `VPK_NOTARY_PROFILE`) when they exist.
- The Homebrew cask works unsigned, but `brew` warns and users still hit Gatekeeper.

## Linux
- Packages are not code-signed. Trust comes from the **repo signing key** (apt `InRelease`, dnf `repomd.xml.asc`, optionally `rpmsign`). See [linux-distribution.md](linux-distribution.md).
- The Flatpak repo is signed with the same suite key (ADR 0021); AUR has no signing. AppImage signatures (`--sign`) are optional, and we skip them.

## Org-level secrets (`github.com/CheeseSolutions` → Settings → Secrets)
| Secret | Used for |
|---|---|
| `WINDOWS_SIGN_TEMPLATE` or `AZURE_TRUSTED_SIGNING_*` / `SIGNPATH_API_TOKEN` | Windows signing |
| `MACOS_CERTIFICATE_P12`, `MACOS_CERTIFICATE_PASSWORD`, `MACOS_SIGN_APP_IDENTITY`, `MACOS_SIGN_INSTALL_IDENTITY` | macOS codesign |
| `APPLE_ID`, `APPLE_TEAM_ID`, `APPLE_APP_PASSWORD` (or `APPLE_API_KEY*`) | Notarization |
| `PACKAGES_GPG_KEY`, `PACKAGES_GPG_PASSPHRASE` | apt/dnf repo signing |
| `WINGET_TOKEN`, `AUR_SSH_KEY`, `HOMEBREW_TAP_TOKEN`, `PACKAGES_DEPLOY_TOKEN` | Publishing to channels |
| `NUGET_USER` | nuget.org profile name for trusted publishing of hub packages (hub repo only; no API key is stored) |

- Restrict secrets to the repos that need them (org secret → "selected repositories").
- Only the release workflows (an app's `release.yml` through `app-release.yml`, the hub's `publish.yml`, the `packages` and `flatpak` publish workflows) use secrets. No deployment environment is used: only maintainers can push tags and dispatch them.
- PR workflows from forks never get secrets.
