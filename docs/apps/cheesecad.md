# CheeseCAD

A parametric CAD app with sketch constraints, a feature timeline and C# scripting.

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/CheeseCAD` (move from Codeberg pending) |
| App id | `io.github.CheeseSolutions.CheeseCAD` (was `io.github.cheesecad.CheeseCAD`) |
| Stack | .NET (net10 → net11), Avalonia 12 (code-only UI), Silk.NET OpenGL, Roslyn scripting; native C++23 shims over OpenCASCADE and PlaneGCS |
| Projects | Kernel, Sketch → Model → Scripting/Api; Rendering; App; Cli |
| Platforms | Linux, Windows; macOS planned |
| Document format | `.cheese` (zip) → **`.cheesecad`** (decided 2026-12-04) |
| Icon | placeholder; design pending |
| License | LGPL-2.1-or-later → GPL-3.0-or-later (pending) |

## Exceptions to standards (proposed)
- **AOT:** not possible because of Roslyn scripting. Uses a self-contained ReadyToRun publish instead.
- **Binary size:** larger budget because of OCCT (~20 MB) and Roslyn.
- **Native toolchain:** CMake, a C++23 compiler and vcpkg are required on Windows.
- **macOS:** no native build yet.

## Links
- Assessment: [work/assessments/cheesecad.md](../../work/assessments/cheesecad.md)
- Migration: [work/migrations/cheesecad.md](../../work/migrations/cheesecad.md)
