# Global op: hub-0.11.0
**Status:** done (2026-12-11): all PRs merged (CheeseGit `bf32cd1`, CheeseFM `84ebda8`, CheeseCAD `e215d83`, packages #1; forced packages run 48760871237 green).

**Goal:** every app pins hub `0.11.0` (from 0.10.2) and lists the live apt/dnf repo as an install channel. What the apps
get:
- 0.11.0: `cheese packages` (used only by `CheeseSolutions/packages`); `cheese readme` links the apt channel to
  https://cheesesolutions.github.io/packages/.

## Exact change per app
- `global.json` `CheeseSolutions.Sdk`, `dotnet-tools.json` `cheesesolutions.build`, the workflow refs: 0.10.2 → 0.11.0.
- `cheese.json`: `"channels": { "apt": "<lowercase app name>" }` (the deb/rpm package name).
- `cheese readme`: the install block gains the apt/dnf repo; `cheese sync`: expected unchanged.
- No fragment (label `no-changelog`): README and pins only. Hand-edited README **Updating**: the apt/dnf repo updates
  through the package manager.
- `CheeseSolutions/packages`: `dotnet-tools.json` 0.11.0-preview.1 → 0.11.0 (PR, `main` is protected; then a manual run).

## Verification per app
`dotnet build -c Release`, `dotnet test`, `cheese doctor --strict`, `sync/readme --check`; the PR's CI.

## Status
| App | Branch | Build | Tests | PR | Notes |
|---|---|---|---|---|---|
| CheeseGit | hub-0.11.0 | ✅ 0 warnings | ✅ 848 (3 skipped) | [#54](https://github.com/CheeseSolutions/CheeseGit/pull/54) | pilot; merged `bf32cd1` |
| CheeseFM | hub-0.11.0 | ✅ 0 warnings | ✅ 265 | [#38](https://github.com/CheeseSolutions/CheeseFM/pull/38) | merged `84ebda8` |
| CheeseCAD | hub-0.11.0 | ✅ 0 warnings | ✅ 191 | [#33](https://github.com/CheeseSolutions/CheeseCAD/pull/33) | merged `e215d83` |
| RiffRind | | | | | on hold |
| packages | hub-0.11.0 | n/a | n/a | [#1](https://github.com/CheeseSolutions/packages/pull/1) | merged; forced run green |
