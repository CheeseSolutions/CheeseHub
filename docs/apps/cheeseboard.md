# CheeseBoard

A hobbyist electronics CAD: schematic editor, several physical layouts per schematic (breadboard, perfboard,
stripboard, PCB) with auto-placement and autorouting, interactive simulation (in the spirit of Falstad), basic checks
(floating pins, ...), and a 3D view with 3D model export (e.g. for enclosure design in CheeseCAD). Name: a cheese board,
and a circuit board.

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/CheeseBoard` (private until it is ready to show) |
| App id | `io.github.CheeseSolutions.CheeseBoard`; exe `cheeseboard`; env prefix `CHEESEBOARD_` |
| Stack | .NET 11, Native AOT, Avalonia with CheeseSolutions.Avalonia; `CheeseBoard.Core`, `.App`, `.Cli` (template) |
| Origin | `dotnet new cheese-app --ui avalonia --accent Teal --categories Development` at hub 0.24.0 (2026-12-13) |
| Categories | Development; Electronics |
| Platforms | linux, windows, macos (macOS CI runs once the repo is public) |
| Icon | placeholder (the `design-icon` skill before the first public release) |
| Accent | teal |
| License | GPL-3.0-or-later |
| Releases | none yet |

## Status
Planning. The user's brief is in the app's `work/initial-brief.md`: research (reliability, extensibility, import/export
formats), architecture, milestones, questions for the user. Maturity goal: design a class-A amp or a vibrato pedal,
simulate it, lay it out on a perfboard, export a 3D model and a standard netlist.

## Exceptions to standards
None.

## Open items
- Public: then `dotnet cheese repo protect`, `dotnet cheese repo check`, and the repo added to the CheeseSolutions
  Renovate App's installation (the user).
- Icon.
