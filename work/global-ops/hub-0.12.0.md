# Global op hub-0.12.0: re-pin to hub 0.12.0; Flatpak repo in the README
**Status:** done (2026-12-11): CheeseGit `fc57383`, CheeseFM `fbe6277`, CheeseCAD `c23080e`. Approved by the user ("Yep go ahead").

## Goal
Every app pins hub 0.12.0 and its README recommends the CheeseSolutions Flatpak repo (ADR 0021).

## Exact change (per app)
- `0.11.0` → `0.12.0` in `global.json` (SDK), `dotnet-tools.json` (cheese), `.github/workflows/{ci,nightly,release}.yml`.
- `cheese.json` → `channels.flatpak` = the app id.
- `dotnet cheese readme`; README "Updating": a Flatpak install updates with `flatpak update`.
- No changelog fragment (`no-changelog`).

## Verification
`dotnet build -c Release` (0 warnings), `dotnet test`, `dotnet cheese doctor --strict`, `dotnet cheese sync` unchanged.

## Rollout
CheeseGit (pilot), CheeseFM, CheeseCAD. Merge when green (approved).

## Status
| App | Branch | Build | Tests | PR | Notes |
|---|---|---|---|---|---|
| CheeseGit | hub-0.12.0 | ✅ 0 warnings | ✅ 848 (3 skipped) | [#56](https://github.com/CheeseSolutions/CheeseGit/pull/56) | pilot; merged |
| CheeseFM | hub-0.12.0 | ✅ 0 warnings | ✅ 265 | [#40](https://github.com/CheeseSolutions/CheeseFM/pull/40) | merged |
| CheeseCAD | hub-0.12.0 | ✅ 0 warnings | ✅ 191 | [#35](https://github.com/CheeseSolutions/CheeseCAD/pull/35) | merged |
| RiffRind | | | | | on hold |
