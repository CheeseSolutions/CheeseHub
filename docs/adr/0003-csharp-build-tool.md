# 0003 — Build logic in a C# dotnet tool
**Status:** Accepted (2026-12-04)

## Context
CheeseGit and LocalFM each carry copies of `package.sh`, `package.ps1`, `fill.sh` and `check-size.sh`, and their release workflows are copies too. The logic is tied to GitHub Actions and to bash, and the copies drift.

## Decision
- A `CheeseSolutions.Build` local dotnet tool (`dotnet cheese …`) is published from the hub and pinned per repo in `dotnet-tools.json`.
- It covers build/test defaults, publish with a size budget, packaging (wrapping vpk, nfpm and appimagetool), manifest filling, changelog fragments, release, nightly, doctor, sync, readme and fleet operations.
- CI workflows are thin reusable wrappers.

## Consequences
- The only prerequisite is the .NET SDK. The logic is typed and unit-tested with the suite test framework.
- External packaging tools are still required per OS.
- Moving off GitHub Actions means rewriting only the thin wrappers.
