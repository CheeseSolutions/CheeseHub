# 0010 — Consistency through pinned shared artifacts, doctor and sync
**Status:** Accepted (2026-12-04)

## Decision
Shared things reach apps as **pinned versions**:
- the MSBuild SDK (`global.json` msbuild-sdks);
- the `cheese` tool (`dotnet-tools.json`);
- NuGet libraries and the package baseline (CPM);
- reusable workflows (`@v1`; changed by ADR 0014 to the hub release tag, `@vX.Y.Z`).

Renovate opens the bump PRs, so each app's CI proves a bump before it lands. `cheese doctor` checks conformance (warn-only first, enforcing after migration), with exceptions recorded in `cheese.json`. `cheese sync` overwrites managed files that carry a `managed by CheeseHub` marker.

## Consequences
- Nothing in an app breaks without a PR that bumps a pin.
- Hub packages share one lockstep version.
