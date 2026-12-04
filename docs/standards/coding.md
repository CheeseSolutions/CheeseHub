# Coding conventions

The build enforces as many rules as possible. This file is the source for the managed `.editorconfig` and for the rules the build cannot check.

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
- Naming: PascalCase for types, members and constants; `_camelCase` for private fields; `s_camelCase` is **not** used; `I` prefix for interfaces; `Async` suffix for awaitables.
- **No `this.` qualification** (`dotnet_style_qualification_for_*: false`), except where it disambiguates. Decided 2026-12-04; CheeseGit drops it in its formatting PR in P2, not ad hoc.
- Prefer `sealed` classes and records for data. Use primary constructors for simple DI-style wiring.

## Practice (SHOULD)
- Comments explain *why*, not *what*.
- No DI container by default. Compose by hand in a single composition root (`AppHost`). Pass interfaces at seams that need fakes.
- Use CommunityToolkit.Mvvm for Avalonia apps and compiled bindings everywhere.
- System.Text.Json uses source generation (AOT).
- No reflection-based serializers or libraries in AOT apps.
- Hot paths use spans and avoid allocations. Real-time threads (audio) follow the app's analyzer rules.
- Logging goes through the shared logging abstraction (CheeseSolutions.Platform, P4). Until then, keep the app's existing logging.

## Enforcement
- CI runs `dotnet format --verify-no-changes` and builds with warnings as errors.
- New rules arrive as suggestions in one hub release and become warnings in the next, rolled out through the `global-op` playbook.
- Suite-specific analyzers go in `CheeseSolutions.Analyzers` later.
