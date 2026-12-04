# Testing

## Framework (MUST)
- **xUnit v3** on **Microsoft.Testing.Platform**. Test projects are `OutputType Exe`, and `global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`.
- **Avalonia UI tests** use `Avalonia.Headless.XUnit` (for xUnit v3) with real pointer and keyboard input on the headless platform.
- **Non-Avalonia UI** (RiffRind) tests widgets against draw lists or offscreen render targets. No window is needed.
- **No mocking library.** Write fakes by hand behind interfaces (`FakePlatform`, `FakeEngine`, `FakeHttp`).
- Plain `Assert`. Image or snapshot comparisons are allowed for rendering (stored under `tests/**/Snapshots/`, with an env var to update baselines).
- Coverage: `Microsoft.Testing.Extensions.CodeCoverage` (MAY, informational only, no gate).

## Why xUnit v3 rather than TUnit (status: revisit)
- TUnit is source-generated, AOT-friendly and fast, but no Avalonia headless integration exists for it (checked 2026-12). Our apps would then have to mix two frameworks.
- xUnit v3 on MTP already gives fast native test executables. CheeseCAD already uses it, and moving from v2 is mostly mechanical.
- Spike: port `CheeseGit.Core.Tests` to TUnit and compare wall time, startup and ergonomics. If it wins clearly and a headless story exists, write an ADR.

## Rules
- **MUST** run headless on Linux, Windows and macOS in CI. Linux UI tests need no X server, except tests that render through the real platform, which run under `xvfb-run`.
- **MUST NOT** depend on hardware or network. Synthesize inputs (generated repos, generated audio, ffmpeg-generated media). Tests that need hardware or large datasets are opt-in through `<NAME>_*` env vars and skip clearly.
- **SHOULD** have a hang timeout (`--timeout 10m`) and a per-job timeout in CI.
- Each app documents its test profiles and env vars in `docs/testing.md`.

## Migrating xUnit v2 → v3
1. Swap the packages for `xunit.v3` and drop `xunit.runner.visualstudio` (not needed with MTP) and `Xunit.SkippableFact` (v3 has `Assert.Skip`).
2. Set `OutputType Exe` and the global.json runner.
3. Fix the API changes: `IAsyncLifetime` returns `ValueTask`, `ITestOutputHelper` moved to `Xunit`, `Skip` changed.
4. Upgrade Avalonia.Headless.XUnit to the version that supports v3.
