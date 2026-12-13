# CheeseBoard

A hobbyist electronics CAD: schematic editor, several physical layouts per schematic (breadboard, perfboard,
stripboard, PCB) with auto-placement and autorouting, interactive simulation (in the spirit of Falstad), basic checks
(floating pins, ...), and a 3D view with 3D model export (e.g. for enclosure design in CheeseCAD). Name: a cheese board,
and a circuit board.

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/CheeseBoard` (private until it is ready to show) |
| App id | `io.github.CheeseSolutions.CheeseBoard`; exe `cheeseboard`; env prefix `CHEESEBOARD_` |
| Stack | .NET 11, Avalonia with CheeseSolutions.Avalonia, SpiceSharp (simulation), Roslyn scripting (planned, M5); `CheeseBoard.Core`, `.Formats`, `.Simulation`, `.Scripting`, `.App`, `.Cli` (planned) |
| Origin | `dotnet new cheese-app --ui avalonia --accent Teal --categories Development` at hub 0.24.0 (2026-12-13) |
| Categories | Development; Electronics |
| Platforms | linux, windows, macos (macOS CI runs once the repo is public) |
| Icon | placeholder (the `design-icon` skill before the first public release) |
| Accent | teal |
| License | GPL-3.0-or-later |
| Releases | none yet |

## Status
M0 (foundations). The plan is agreed (CheeseBoard#2, #3): the app's `docs/architecture.md`, `docs/milestones.md`,
`docs/formats.md`; progress in `work/status.md`. Maturity goal (end of M4): a transistor and a tube class-A amp and a
JFET/BJT vibrato, simulated live, laid out on a perfboard, exported as a 3D model (glTF/STL/3MF) and a SPICE and KiCad
netlist.

## Exceptions to standards
- **AOT (R5):** not used: Roslyn C# scripting (M5) compiles and loads scripts at run time. A self-contained publish
  without trimming or ReadyToRun (as CheeseCAD); the Core stays `IsAotCompatible`. Decided 2026-12-13 (CheeseBoard#4).
- **Binary size:** budgets 120–125 MB per RID (`cheese.json`); linux-x64 measured 111.6 MB before Roslyn.

## Open items
- Public: then `dotnet cheese repo protect`, `dotnet cheese repo check`, and the repo added to the CheeseSolutions
  Renovate App's installation (the user).
- Icon.
