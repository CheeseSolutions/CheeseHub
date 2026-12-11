# Global op: hub-0.10.2
**Status:** done (2026-12-11). All three PRs merged after green CI.

**Goal:** every app pins hub `0.10.2` (from 0.10.0; 0.10.1 is skipped). What the apps get:
- 0.10.1: the SDK keeps `.pdb` files out of every publish (Windows publishes lose ~100 MB of symbols that never shipped).
- 0.10.2: the reusable workflows opt out of Avalonia's build telemetry (`AVALONIA_TELEMETRY_OPTOUT=1`).

## Exact change per app
- `global.json` `CheeseSolutions.Sdk`, `dotnet-tools.json` `cheesesolutions.build`, the three workflow refs: 0.10.0 → 0.10.2.
- `cheese sync`, `cheese readme`: expected unchanged.
- CheeseGit: add `win-x64` and `osx-arm64` to `sizeBudgetMB` from the PR's size jobs (today only linux-x64).
- CheeseFM: remove its own `CopyOutputSymbolsToPublishDirectory` and `DropPublishedPdbs` (the SDK does both); check
  its budgets still hold.
- CheeseCAD: re-measure win-x64/win-arm64 from the PR's size jobs (and the next release dry run) and lower the budgets
  if the ~100 MB of `.pdb` is gone.

## Verification per app
`dotnet build -c Release`, `dotnet test`, `cheese doctor --strict`, `sync/readme --check`; the PR's CI, with the size
jobs' numbers recorded below.

## Status
| App | Branch | Build | Tests | PR | Notes |
|---|---|---|---|---|---|
| CheeseGit | hub-0.10.2 | ✅ 0 warnings | ✅ 848 | [#52](https://github.com/CheeseSolutions/CheeseGit/pull/52) merged cdc0d5b | win-x64 66, osx-arm64 64 added (measured 59.7 / 57.1 MB) |
| CheeseFM | hub-0.10.2 | ✅ 0 warnings | ✅ 265 | [#35](https://github.com/CheeseSolutions/CheeseFM/pull/35) merged 083aa6e | own .pdb target dropped (label no-changelog); sizes linux 58.3, win 67.5, osx-arm64 57.8 MB, within budgets |
| CheeseCAD | hub-0.10.2 | ✅ 0 warnings | ✅ 191 | [#30](https://github.com/CheeseSolutions/CheeseCAD/pull/30) merged a855c5a | win-x64 325 → 210 (measured 190.9); win-arm64 stays 340 until a release measures it |
| RiffRind | | | | | on hold |
