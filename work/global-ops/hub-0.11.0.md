# Global op: hub-0.11.0
**Status:** in progress (2026-12-11).

**Goal:** every app pins hub `0.11.0` (from 0.10.2) and lists the live apt/dnf repo as an install channel. What the apps
get:
- 0.11.0: `cheese packages` (used only by `CheeseSolutions/packages`); `cheese readme` links the apt channel to
  https://cheesesolutions.github.io/packages/.

## Exact change per app
- `global.json` `CheeseSolutions.Sdk`, `dotnet-tools.json` `cheesesolutions.build`, the workflow refs: 0.10.2 → 0.11.0.
- `cheese.json`: `"channels": { "apt": "<lowercase app name>" }` (the deb/rpm package name).
- `cheese readme`: the install block gains the apt/dnf repo; `cheese sync`: expected unchanged.
- No fragment: README only (the README is not part of the release notes).
- `CheeseSolutions/packages`: `dotnet-tools.json` 0.11.0-preview.1 → 0.11.0 (direct commit, then a manual run).

## Verification per app
`dotnet build -c Release`, `dotnet test`, `cheese doctor --strict`, `sync/readme --check`; the PR's CI.

## Status
| App | Branch | Build | Tests | PR | Notes |
|---|---|---|---|---|---|
| CheeseGit | hub-0.11.0 | | | | pilot |
| CheeseFM | hub-0.11.0 | | | | |
| CheeseCAD | hub-0.11.0 | | | | |
| RiffRind | | | | | on hold |
| packages | main | | | | |
