# Coding conventions

The build enforces as many rules as possible. This file is the source for the managed `.editorconfig` (`templates/.editorconfig`, copied unchanged into every app's root) and for the rules the build cannot check.

## Platform (MUST)
- `net11.0`, C# 15 (the default for net11; **do not** set `LangVersion latest`). Preview language features only by ADR.
- `Nullable enable`, `ImplicitUsings enable`, `TreatWarningsAsErrors true`, `EnforceCodeStyleInBuild true`, `AnalysisLevel latest-recommended`.
- Trim and AOT warnings are errors in AOT-compatible projects.
- `InvariantGlobalization` unless the app needs culture data (documented).

## Style (MUST, enforced through `.editorconfig` at `warning` severity)
- UTF-8, LF, final newline, trimmed trailing whitespace (except `.md`). 4-space indent for C#; 2 spaces for json/yml/xml/props/csproj/slnx/axaml.
- File-scoped namespaces. One top-level type per file (small related records may share a file).
- `var` when the type is obvious. Use expression bodies for one-liners.
- Allman braces. Braces are always required, except on a single-line guard `if (x) return;`.
- Naming: PascalCase for types, members, constants and `static readonly` fields; `_camelCase` for other private fields (static ones too: `s_camelCase` is **not** used); `I` prefix for interfaces; `Async` suffix for awaitables.
  - The `Async` suffix is checked in review, not by a rule: an `.editorconfig` matches `async` methods, not awaitables (`async void` event handlers need no suffix; a `Task`-returning method without `async` does). The rule exists but is `none`, because the build enforces naming only through `dotnet_diagnostic.IDE1006.severity`, which raises every naming rule that is not `none` to that severity.
  - Test projects (`tests/**`) are exempt from method naming: test names are sentences (`A_wrong_token_is_never_asked`).
- **No `this.` qualification** (`dotnet_style_qualification_for_*: false`), except where it disambiguates. Decided 2026-12-04; CheeseGit drops it in its formatting PR in P2, not ad hoc.
- Prefer `sealed` classes and records for data. Use primary constructors for simple DI-style wiring.

## Practice (SHOULD)
- Comments explain *why*, not *what*.
- No DI container by default. Compose by hand in a single composition root (`AppHost`). Pass interfaces at seams that need fakes.
- Use CommunityToolkit.Mvvm for Avalonia apps and compiled bindings everywhere.
- System.Text.Json uses source generation (AOT).
- No reflection-based serializers or libraries in AOT apps.
- Hot paths use spans and avoid allocations. Real-time threads (audio) follow the app's analyzer rules.
- Logging uses `Microsoft.Extensions.Logging` (`ILogger`, `[LoggerMessage]` source generation); `CheeseSolutions.Platform` sets up the file log (Serilog.Sinks.File, ADR 0016). Until an app adopts it, it keeps its existing logging.
- **Prefer established libraries** for problems others have solved well (logging, CLI parsing, serialization, …): investigate the mature option first and use it when it fits: AOT-compatible, GPL-compatible licence, acceptable size, maintained. Write our own only when none fits, and say why in the PR (user, 2026-12-09). Size-sensitive choices get a measurement (example: `work/spikes/logging-size.md`).

## Enforcement
- CI runs `dotnet format --verify-no-changes` and builds with warnings as errors.
  - Some rules are only checked by `dotnet format`, not by the build: `this.` qualification (IDE0003) is one (checked 2026-12-06). The CI format check is therefore required, not optional. `CheeseSolutions.Sdk` sets `EnforceCodeStyleInBuild` and the other build settings above ([guide](../guides/sdk.md)).
  - `AnalysisLevel latest-recommended` is not on in CheeseGit yet: it adds code-analysis findings (CA1707 for test names with underscores, ~100 others) that need code changes. Adopt it per app in its own PR. CA1707 is off for `tests/**` in the managed `.editorconfig`. The SDK sets it, so an app not yet ready overrides it to `latest` after the SDK import, as a recorded exception.
  - `dotnet format` does not apply field renames (IDE1006). For a bulk rename use `tools/rename-private-fields` (Roslyn's `Renamer`), never search-and-replace.
- New rules arrive as suggestions in one hub release and become warnings in the next, rolled out through the `global-op` playbook.
- Suite-specific analyzers go in `CheeseSolutions.Analyzers` later.
