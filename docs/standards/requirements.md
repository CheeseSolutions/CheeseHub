# CheeseHub requirements

This is the master list of what a CheeseHub app is expected to do. Each row links to the topic file that holds the detailed rules.

**Levels**
- **MUST** is required before an app's first stable release under the org.
- **SHOULD** is expected. A deviation is a documented exception, with its reason, in the app's `cheese.json` `exceptions` when `cheese doctor` checks the rule ([ADR 0013](../adr/0013-cheese-doctor.md)), otherwise in `docs/apps/<app>.md`.
- **MAY** is optional.

Whether a rule applies is decided per app. Every exception needs a written reason.

| # | Requirement | Level | Topic |
|---|---|---|---|
| R1 | Runs on every platform that makes sense for its domain; desktop apps target Linux, Windows **and** macOS | MUST | [packaging-distribution](packaging-distribution.md) |
| R2 | Mobile or web versions are considered when they make sense | MAY | [packaging-distribution](packaging-distribution.md) |
| R3 | Licensed GPL-3.0-or-later; libraries meant for third parties may use LGPL-3.0/MIT; DCO (checked on every PR), no CLA | MUST | [licensing](licensing.md) |
| R4 | .NET + C# on the suite's current SDK (`net11.0`, C# 15) | MUST | [coding](coding.md) |
| R5 | Native AOT where possible, otherwise an exception with the reason | SHOULD | [packaging-distribution](packaging-distribution.md) |
| R6 | Central Package Management; shared settings from `CheeseSolutions.Sdk` | MUST | [repo-layout](repo-layout.md) |
| R7 | Headless domain layer (`<App>.Core`) usable as an API, with no UI dependencies | MUST | [repo-layout](repo-layout.md) |
| R8 | Small distributed binaries; size budget per RID enforced in CI | SHOULD | [packaging-distribution](packaging-distribution.md) |
| R9 | Shared theme (tokens, accent, iconography, base layout); deviations documented | MUST | [theming](theming.md) |
| R10 | Built-in auto-updater (or an update notice for package-manager installs) | MUST | [updater](updater.md) |
| R11 | Uses the shared build tool, reusable CI and release flow | SHOULD | [ci](ci.md) |
| R12 | Clean, modern, serious-looking UI and UX; familiar to users of similar software | MUST | [theming](theming.md) |
| R13 | Clean separation of layers and domains | MUST | [repo-layout](repo-layout.md) |
| R14 | Automated tests that run headless in CI on all target OSes | MUST | [testing](testing.md) |
| R15 | Uses the suite test framework (xUnit v3 on Microsoft.Testing.Platform) | MUST | [testing](testing.md) |
| R16 | Name relates to cheese unless there is a good, written reason | MUST | [naming-branding](naming-branding.md) |
| R17 | A permanent icon that follows the suite icon language | MUST | [icons-branding](icons-branding.md) |
| R18 | Metadata set: author, app id, description, license, repo URL, categories | MUST | [naming-branding](naming-branding.md) |
| R19 | On-prem: works fully offline, no telemetry, no account, user owns the data | MUST | [naming-branding](naming-branding.md) |
| R20 | AI-relevant docs versioned in the repo, not in memory; permanent docs kept apart from temporary ones | MUST | [docs-and-ai](docs-and-ai.md) |
| R21 | Config under the shared `CheeseHub/<App>` folder | MUST | [config-paths](config-paths.md) |
| R22 | Documented how to build, run, test and package locally on every OS, with each OS's prerequisites | MUST | [docs-and-ai](docs-and-ai.md) |
| R23 | README in the standard structure | MUST | [readme](readme.md) |
| R24 | Shared coding conventions, enforced by the build | MUST | [coding](coding.md) |
| R25 | Standard repo layout | SHOULD | [repo-layout](repo-layout.md) |
| R26 | SemVer, changelog fragments, nightly and stable channels | MUST | [versioning-changelog](versioning-changelog.md) |
| R27 | App-specific file extensions, URL schemes, env vars and identifiers use the app's name | MUST | [naming-branding](naming-branding.md) |
| R28 | Distribution: GitHub Releases + winget + CheeseSolutions Flatpak repo + AUR + Homebrew + CheeseHub apt/dnf repo | SHOULD | [packaging-distribution](packaging-distribution.md) |
| R29 | Community files `CONTRIBUTING.md` (DCO, squash merge), `SECURITY.md` (GitHub private vulnerability reporting, turned on) and `CODE_OF_CONDUCT.md` (Contributor Covenant 2.1), from the hub's `templates/` | MUST | [repo-layout](repo-layout.md) |
| R30 | An AppImage offers to add itself to the applications menu (CheeseSolutions.Avalonia `DesktopEntryViewModel`) | MUST | [packaging-distribution](packaging-distribution.md) |
| R31 | Packaging metadata (summary, description, categories, keywords) is written once, in the AppStream metainfo; the desktop file, nfpm, winget and the PKGBUILD take it from there | MUST | [packaging-distribution](packaging-distribution.md) |
| R32 | AI sessions in an app follow the managed `.claude/suite.md` (feature branch, DCO sign-off, checks before pushing; push and open PRs freely, merge/release/settings only with the user's approval), imported by the app's `CLAUDE.md`; the hub clone is found through `CHEESEHUB_REPO`; `.claude/settings.json` enables the `cheesehub` plugin | MUST | [ADR 0025](../adr/0025-ai-instructions-in-apps.md) |

## Migrating an existing app
1. Assess **every** row above (skill `assess-app` → `work/assessments/<app>.md`).
2. Handle **identity first**: name (R16, R27), license (R3), org/remote, app id (R18). These get more expensive with every release.
3. Turn the remaining gaps into an ordered checklist (`work/migrations/<app>.md`) and work through it one PR at a time.
4. Migrating user data or config is **not required**. Do it only when it is trivial, such as moving the old config folder once.

## New apps
- MUST: start from the app template, `dotnet new cheese-app` ([template guide](../guides/template.md), ADR 0019), through
  the `scaffold-app` skill (name check, template, registration). The template meets every rule `cheese doctor` checks.
- MUST: run `dotnet cheese repo protect` once the repo is public and CI on `main` is green.
- A new app must meet all MUST rows before its first stable release.
