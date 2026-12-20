# CheeseBoard

A hobbyist electronics CAD: schematic editor, several physical layouts per schematic (breadboard, perfboard,
stripboard, PCB) with auto-placement and autorouting, interactive simulation (in the spirit of Falstad), basic checks
(floating pins, ...), and a 3D view with 3D model export (e.g. for enclosure design in CheeseCAD). Name: a cheese board,
and a circuit board.

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/CheeseBoard` (public since 2026-12-13; protected with `cheese repo protect`) |
| App id | `io.github.CheeseSolutions.CheeseBoard`; exe `cheeseboard`; env prefix `CHEESEBOARD_` |
| Stack | .NET 11, Avalonia with CheeseSolutions.Avalonia, SpiceSharp (simulation), Roslyn scripting; `CheeseBoard.Core`, `.Formats`, `.Simulation`, `.Scripting`, `.App`, `.Cli` |
| Origin | `dotnet new cheese-app --ui avalonia --accent Teal --categories Development` at hub 0.24.0 (2026-12-13) |
| Categories | Development; Electronics |
| Platforms | linux, windows, macos |
| Icon | a square slice with a chip cut out, signed off 2026-12-19 (CheeseBoard#52); bite at the top right |
| Accent | teal |
| License | GPL-3.0-or-later |
| Releases | Hub `cheese` tool and workflows (CI on three OSes, release PR, nightly); 0.1.0 (2026-12-20) the first, all six RIDs; Flatpak repo and apt/dnf |

## Status
All milestones, M0 to M11, are built (CheeseBoard#49, 2026-12-16): schematic editor, live simulation and analyses,
perfboard, stripboard, breadboard and PCB layouts, 3D and STEP export, part import, snippets, C# scripting. Design and
formats are in the app's `docs/`, progress in its `work/status.md`. First release: 0.1.0, 2026-12-20.

## Exceptions to standards
- **AOT (R5):** not used: Roslyn C# scripting compiles and loads scripts at run time. A self-contained publish
  without trimming or ReadyToRun (as CheeseCAD); the Core stays `IsAotCompatible`. Decided 2026-12-13 (CheeseBoard#4).
- **Binary size:** budgets 150–161 MB per RID (`cheese.json`); measured linux-x64 142.2, win-x64 151.1, osx-arm64
  154.1 MB (2026-12-16). Roslyn and its completion engine are the largest part.

## Open items
- winget's first version (microsoft/winget-pkgs#512139, waiting for review), and hub follow-ups: `work/migrations/cheeseboard.md` (assessment: `work/assessments/cheeseboard.md`).
