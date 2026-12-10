# Global op: hub-0.10.0
**Status:** done (2026-12-10): CheeseGit, CheeseFM and CheeseCAD pin hub 0.10.0 everywhere. Prune after the next release cycle.

**Goal:** every app pins hub `0.10.0` everywhere, so all three pins agree again and the apps get `cheese repo`
(ADR 0019). Nothing in the SDK, the runtime packages, the reusable workflows or `templates/` changed since the apps'
pins (SDK and runtime at 0.9.1, tool and workflows at 0.8.0): no behaviour change, no changelog fragment.

## Exact change
- `global.json`: `CheeseSolutions.Sdk` 0.9.1 → 0.10.0.
- `dotnet-tools.json`: `cheesesolutions.build` 0.8.0 → 0.10.0.
- `.github/workflows/{ci,nightly,release}.yml`: `CheeseHub/.github/workflows/app-*.yml@v0.8.0` → `@v0.10.0`.
- Then `dotnet cheese sync` and `dotnet cheese readme`: expected unchanged.

## Verification per app
`dotnet tool restore`, `dotnet build -c Release`, `dotnet test`, `dotnet cheese doctor --strict`, `cheese sync --check`,
`cheese readme --check`, `dotnet cheese repo check`; then the PR's CI green.

## Rollout order
CheeseGit (pilot), then CheeseFM and CheeseCAD once CheeseGit's PR is green. RiffRind is on hold.

## Status
| App | Branch | Build | Tests | PR | Notes |
|---|---|---|---|---|---|
| CheeseGit | hub-0.10.0 | ✅ 0 warnings | ✅ 848; doctor, sync, readme, repo check clean | https://github.com/CheeseSolutions/CheeseGit/pull/51 (merged, `e8c6f58`) | required checks green; `size (macos-latest)` got no runner (not required on CheeseGit) |
| CheeseFM | hub-0.10.0 | ✅ 0 warnings | ✅; doctor, repo check clean | https://github.com/CheeseSolutions/CheeseFM/pull/34 (merged, `33fa306`) | required checks and screenshots green; macOS (not required) was still waiting for runners |
| CheeseCAD | hub-0.10.0 | ✅ 0 warnings | ✅; doctor, repo check clean | https://github.com/CheeseSolutions/CheeseCAD/pull/29 (merged, `3f4cc03`) | required checks green; macOS (not required) was still waiting for runners |
| RiffRind | | | | | on hold |
