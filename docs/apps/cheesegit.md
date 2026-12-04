# CheeseGit

A fast, native Git GUI. It is the first Cheese app and the **reference implementation** for suite standards.

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/CheeseGit` (transfer from `LPeter1997/CheeseGit` pending) |
| App id | `io.github.CheeseSolutions.CheeseGit` (Velopack packId stays `CheeseGit`) |
| Stack | .NET (net10 → net11), Avalonia 12, CommunityToolkit.Mvvm, Velopack, Native AOT |
| Projects | `CheeseGit.Core` (headless domain), `CheeseGit.Cli` (`cheesegit-core`), `CheeseGit.App`, `CheeseGit.Fixtures`, IconGen |
| Platforms | linux-x64/arm64, win-x64/arm64, osx-arm64/x64 |
| Icon | permanent (the suite's style reference) |
| License | MIT → GPL-3.0-or-later (pending) |

## Role in the suite
Donor for the shared pieces: theme palettes (accent #f59e0b), Icon control, Velopack updater, packaging scripts, ProblemReport, WindowPlacement, Snapshot mode. It is the pilot for every new hub mechanism.

## Exceptions to standards
None.

## Links
- Assessment: [work/assessments/cheesegit.md](../../work/assessments/cheesegit.md)
- Migration: [work/migrations/cheesegit.md](../../work/migrations/cheesegit.md)
