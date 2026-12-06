# CheeseCAD

A parametric CAD app with sketch constraints, a feature timeline and C# scripting.

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/CheeseCAD` (public since 2026-12-06; the old Codeberg repo is archived) |
| App id | `io.github.CheeseSolutions.CheeseCAD` (was `io.github.cheesecad.CheeseCAD`); also X11 WM_CLASS and Wayland app_id |
| Stack | .NET (net10 → net11), Avalonia 12 (code-only UI), Silk.NET OpenGL, Roslyn scripting; native C++23 shims over OpenCASCADE and PlaneGCS |
| Projects | Kernel, Sketch → Model → Scripting/Api; Rendering; App; Cli |
| Command | `cheesecad` (the Cli project): no arguments or a design runs the app (`CheeseCAD.App`, waited for); `info`/`export`/`set` run headless (D11) |
| Platforms | Linux, Windows; macOS planned |
| Document format | `.cheesecad` (zip; was `.cheese`), MIME `application/x-cheesecad` |
| Icon | permanent: a cheese hexagon with a cube cut out (`packaging/icon/icon.svg`) |
| License | GPL-3.0-or-later since 2026-12-06 (was LGPL-2.1-or-later); `THIRD-PARTY-NOTICES.md` ships with every build |

## Exceptions to standards (proposed)
- **AOT:** not possible because of Roslyn scripting. Uses a self-contained ReadyToRun publish instead.
- **Binary size:** larger budget because of OCCT (~20 MB) and Roslyn.
- **Native toolchain:** CMake, a C++23 compiler and vcpkg are required on Windows.
- **macOS:** no native build yet.

## Links
- Assessment: [work/assessments/cheesecad.md](../../work/assessments/cheesecad.md)
- Migration: [work/migrations/cheesecad.md](../../work/migrations/cheesecad.md)
