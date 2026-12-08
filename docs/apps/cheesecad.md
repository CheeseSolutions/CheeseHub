# CheeseCAD

A parametric CAD app with sketch constraints, a feature timeline and C# scripting.

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/CheeseCAD` (public since 2026-12-06; the old Codeberg repo is archived) |
| App id | `io.github.CheeseSolutions.CheeseCAD` (was `io.github.cheesecad.CheeseCAD`); also X11 WM_CLASS and Wayland app_id |
| Stack | .NET 11, Avalonia 12 (code-only UI), Silk.NET OpenGL, Roslyn scripting, Velopack; native C++23 shims over OpenCASCADE (vcpkg, shared libraries) and PlaneGCS |
| Projects | Kernel, Sketch → Model → Scripting/Api; Rendering; App; Cli |
| Command | `cheesecad` (the Cli project): no arguments or a design runs the app (`CheeseCAD.App`, waited for); `info`/`export`/`set` run headless (D11). The packages start `CheeseCAD.App`, which hands those verbs to `cheesecad` |
| Platforms | linux-x64/arm64, win-x64/arm64, osx-arm64/x64 (macOS built in CI, not tried on a Mac yet) |
| Document format | `.cheesecad` (zip; was `.cheese`), MIME `application/x-cheesecad` |
| Icon | permanent: a cheese hexagon with a cube cut out (`packaging/icon/icon.svg`) |
| License | GPL-3.0-or-later since 2026-12-06 (was LGPL-2.1-or-later); `THIRD-PARTY-NOTICES.md` ships with every build |
| Releases | Hub `cheese` tool and workflows (CI, release PR, nightly 02:17 UTC); first release 0.1.0 (2026-12-08); a simple in-app updater (until P4) |

## Exceptions to standards
- **AOT:** not possible because of Roslyn scripting. A self-contained publish without trimming or ReadyToRun (R2R added
  80 MB).
- **Binary size:** budgets 215–340 MB per RID (`cheese.json`) because of OCCT (27 shared libraries, ~66 MB on Linux),
  Roslyn and the .NET runtime; downloads are 82–89 MB.
- **Native toolchain:** CMake, a C++23 compiler and vcpkg (`native/vcpkg.json`, triplets in `native/triplets`); CI
  builds through `.github/actions/cheese-native` and warms vcpkg's cache with `native.yml` (cold OCCT: up to 1 h 15 min).

## Links
- Assessment: [work/assessments/cheesecad.md](../../work/assessments/cheesecad.md)
- Migration: [work/migrations/cheesecad.md](../../work/migrations/cheesecad.md)
