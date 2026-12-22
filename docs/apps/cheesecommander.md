# CheeseCommander

A keyboard-first file manager with split panes and tabs, in the tradition of Total Commander: the function keys, file
operations in a queue, search, a viewer for files of any size, a command palette and a command line. Name: Total/Norton
Commander, with cheese.

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/CheeseCommander` (public; protected with `cheese repo protect` since 2026-12-22) |
| App id | `io.github.CheeseSolutions.CheeseCommander`; exe `cheesecommander`; env prefix `CHEESECOMMANDER_` |
| Stack | .NET 11, Native AOT, Avalonia with CheeseSolutions.Avalonia; `CheeseCommander.Core`, `.App` (no CLI) |
| Origin | `dotnet new cheese-app` at hub 0.30.0 (2026-12-21) |
| Categories | System; FileTools; FileManager |
| Platforms | linux, windows, macos |
| Icon | a folder made of cheese, signed off 2026-12-22 (CheeseCommander#20); four holes, no cut-out: the silhouette is the glyph |
| Accent | violet |
| License | GPL-3.0-or-later |
| Releases | nightlies only; no stable release yet |

## Status
The features planned for 0.1 are on `main` (CheeseCommander#1 to #19, 2026-12-21). Archives as folders come next. Design:
the app's `docs/architecture.md`.

## Exceptions to standards
- **Language data (R24):** `InvariantGlobalization` is off, so file names sort the way the user's language does. On Linux the
  packages depend on `libicu`; the AppImage needs it installed. Recorded in `cheese.json`.
- **No Flatpak (R28, SHOULD):** the sandbox hides host files and stops the app from starting other programs. Linux gets
  the AppImage, deb, rpm and AUR packages.

## Open items
- Access to the release App's variable and secret: done 2026-12-22. The Renovate and Release App installations list the repo
  (user, 2026-12-22).
- The first release: notices and changelog merged (CheeseCommander#21, #22); the release dry run passed on all six RIDs (run
  51114146005, 2026-12-22). deb (Debian), rpm (Fedora) and the linux-x64 AppImage install and start; the Windows, macOS and
  arm64 packages are built but were never started. Left: the user tests a nightly, then the release
  (`docs/guides/template.md`, "Before the first public release").
