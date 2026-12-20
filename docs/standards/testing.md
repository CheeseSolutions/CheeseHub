# Testing

## Framework (MUST)
- **xUnit v3** on **Microsoft.Testing.Platform**. Test projects are `OutputType Exe`, and `global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`.
- **Avalonia UI tests** use `Avalonia.Headless.XUnit` (for xUnit v3) with real pointer and keyboard input on the headless platform.
- **Non-Avalonia UI** (RiffRind) tests widgets against draw lists or offscreen render targets. No window is needed.
- **No mocking library.** Write fakes by hand behind interfaces (`FakePlatform`, `FakeEngine`, `FakeHttp`).
- Plain `Assert`. Image or snapshot comparisons are allowed for rendering (stored under `tests/**/Snapshots/`, with an env var to update baselines).
- Coverage: `Microsoft.Testing.Extensions.CodeCoverage` (MAY, informational only, no gate).

## Why xUnit v3 rather than TUnit (status: revisit)
- TUnit is source-generated, AOT-friendly and fast, but no Avalonia headless integration has been released for it (as of 2026-12-15; one is proposed in [Avalonia.Headless.Integrations#12](https://github.com/AvaloniaUI/Avalonia.Headless.Integrations/pull/12), tracked in `work/roadmap.md` → "Watching upstream"). Our apps would then have to mix two frameworks.
- xUnit v3 on MTP already gives fast native test executables. CheeseCAD already uses it, and moving from v2 is mostly mechanical.
- Spike: port `CheeseGit.Core.Tests` to TUnit and compare wall time, startup and ergonomics. If it wins clearly and a headless story exists, write an ADR.

## Rules
- **MUST** run headless on Linux, Windows and macOS in CI. Linux UI tests need no X server, except tests that render through the real platform, which run under `xvfb-run`.
- **MUST NOT** depend on hardware or network. Synthesize inputs (generated repos, generated audio, ffmpeg-generated media). Tests that need hardware or large datasets are opt-in through `<NAME>_*` env vars and skip clearly.
- **SHOULD** have a hang timeout and a per-job timeout in CI. On MTP: `--long-running 300 --xunit-diagnostics on` names a test still running after 5 minutes, and `--timeout <n>m` stops the run. (The HangDump extension did not fire in a test on Linux.)
- **MUST** run each test project with `--minimum-expected-tests <n>` in CI (a floor a little under the current count). Tests that fail to start are reported as errors, not failures, and `dotnet test` still exits 0: CheeseGit once lost 179 of 286 tests that way. `dotnet test` ignores the option for a whole solution, so pass it per project (`--project`). Doctor: `ci-tests`, `ci-test-floor`.
- **MUST NOT** create an Avalonia object (brush, pen, control) in a static field of a test class. xUnit v3 discovery reads theory data, which runs the static initializer on the discovery thread and claims Avalonia's UI dispatcher for it; every headless test then fails to start.
- Each app documents its test profiles and env vars in `docs/testing.md`.

## Migrating xUnit v2 → v3
1. Swap the packages for `xunit.v3` and drop `xunit.runner.visualstudio` (not needed with MTP) and `Xunit.SkippableFact` (v3 has `Assert.Skip`).
2. Set `OutputType Exe` and the global.json runner. Also drop `Microsoft.NET.Test.Sdk`. Projects already on `xunit.v3` still run through VSTest until the global.json runner is set, so check them too.
3. Fix the API changes: `IAsyncLifetime` returns `ValueTask`, `ITestOutputHelper` moved to `Xunit`, `Skip` changed. The analyzer rule xUnit1051 (pass `TestContext.Current.CancellationToken`) fails the build with warnings as errors; suppress it per project for the move, and thread the token in a separate change.
4. Update CI and scripts to the MTP options: `--project`, `--filter-class`/`--filter-method` (not `--filter`), `--show-live-output on` (not `--logger`), and the hang and minimum-count options above. Compare the per-suite test counts with the VSTest run.
5. Upgrade Avalonia.Headless.XUnit to the version that supports v3.
