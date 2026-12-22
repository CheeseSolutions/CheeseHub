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
| Releases | Hub `cheese` tool and workflows; 0.1.0 (2026-12-22) the first, all six RIDs; apt/dnf |

## Status
First release: 0.1.0, 2026-12-22. Archives as folders come next. Design:
the app's `docs/architecture.md`.

## Exceptions to standards
- **Language data (R24):** `InvariantGlobalization` is off, so file names sort the way the user's language does. On Linux the
  packages depend on `libicu`; the AppImage needs it installed. Recorded in `cheese.json`.
- **No Flatpak (R28, SHOULD):** the sandbox hides host files and stops the app from starting other programs. Linux gets
  the AppImage, deb, rpm and AUR packages.

## Open items
- winget: submit the first version by hand (`docs/guides/winget.md`); once accepted, the channel in `cheese.json` and access to
  `WINGET_TOKEN`.
- The Windows, macOS and Linux arm64 packages are built, but nobody has recorded starting them.
- The Flatpak: CheeseCommander#26. Merge it right before releasing 0.2.0 (the Flatpak repo builds the newest release with the
  manifest on `main`, and 0.1.0 cannot start programs from the sandbox); then drop the R28 exception above.
