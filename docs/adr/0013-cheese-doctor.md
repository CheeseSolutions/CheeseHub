# 0013 — `cheese doctor` and exceptions in `cheese.json`
**Status:** Accepted (2026-12-07)

## Context
ADR 0003 puts build logic in the `cheese` dotnet tool and ADR 0010 makes `cheese doctor` the conformance check, warn-only first, with exceptions in `cheese.json`. Until now the standards were checked by hand (the `assess-app` skill), and exceptions lived in comments and `docs/apps/<app>.md`.

## Decision
- The tool is the package `CheeseSolutions.Build` (command `cheese`), built in the hub (`src/CheeseSolutions.Build`) and released in lockstep with `CheeseSolutions.Sdk`: one `v*` tag publishes both at one version. Apps pin it in `dotnet-tools.json`.
- `doctor` checks only what the files show (list: `docs/guides/cheese-tool.md`). Each finding has a stable id, such as `sdk-override:AnalysisLevel`, and names its row in `docs/standards/requirements.md`.
- What doctor compares against is embedded from the hub at build time: the managed files, the community-file templates and the SDK's `Sdk.props`. An override of an SDK setting is therefore any property the SDK sets, so the list cannot drift from the SDK.
- `cheese.json` in the app's root holds `"exceptions": { "<id>": "<reason>" }`. An excepted finding is listed with its reason. An exception without a reason, or one that no longer matches a finding, is itself a warning.
- Warn mode is the default (exit 0). `--strict` exits 1 when anything is not excepted; app CI switches to it once the app is clean under doctor. (Amended 2026-12-07: the user chose "once clean" over "once the whole migration is done"; CheeseGit, CheeseFM and CheeseCAD run `--strict` since then.)

## Consequences
- An exception is recorded once, next to the code, and doctor keeps the list honest. `docs/apps/<app>.md` links to it instead of repeating it.
- A hub template change shows up in every app as a doctor warning until it is rolled out.
- Rules that need judgement (UI quality, layering, docs content) stay with `assess-app`.
