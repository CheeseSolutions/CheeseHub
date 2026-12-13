# CheeseBoard

A hobbyist electronics CAD: schematic editor, several physical layouts per schematic (breadboard, perfboard,
stripboard, PCB) with auto-placement and autorouting, interactive simulation (in the spirit of Falstad), basic checks
(floating pins, ...), and a 3D view with 3D model export (e.g. for enclosure design in CheeseCAD). Name: a cheese board,
and a circuit board.

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/CheeseBoard` (public since 2026-12-13; protected with `cheese repo protect`) |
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
M0 (foundations) with a first schematic editor (CheeseBoard#9). The plan is agreed (CheeseBoard#2, #3): the app's `docs/architecture.md`, `docs/milestones.md`,
`docs/formats.md`; progress in `work/status.md`. Maturity goal (end of M4): a transistor and a tube class-A amp and a
JFET/BJT vibrato, simulated live, laid out on a perfboard, exported as a 3D model (glTF/STL/3MF) and a SPICE and KiCad
netlist.

## Exceptions to standards
- **AOT (R5):** not used: Roslyn C# scripting (M5) compiles and loads scripts at run time. A self-contained publish
  without trimming or ReadyToRun (as CheeseCAD); the Core stays `IsAotCompatible`. Decided 2026-12-13 (CheeseBoard#4).
- **Binary size:** budgets 125–136 MB per RID (`cheese.json`), about 10% over the measured linux-x64 112.2, win-x64
  120.1 and osx-arm64 124.0 MB (schematic editor, before Roslyn).

## Open items
- The repo added to the CheeseSolutions Renovate App's installation (the user).
- Icon.
