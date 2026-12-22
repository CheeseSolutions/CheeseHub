# CheeseCommander

A keyboard-first file manager with split panes and tabs, in the tradition of Total Commander: the function keys, file
operations in a queue, search, a viewer for files of any size, a command palette and a command line. Name: Total/Norton
Commander, with cheese.

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/CheeseCommander` (public; not protected yet) |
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
- `dotnet cheese repo protect --exclude macos`, then `dotnet cheese repo check` (2026-12-22: no branch protection, private
  vulnerability reporting, secret scanning, push protection or Dependabot alerts).
- Access to the release App's variable (2026-12-22: missing) and secret; check the Renovate and Release App installations.
- The first release: `docs/guides/template.md`, "Before the first public release".
