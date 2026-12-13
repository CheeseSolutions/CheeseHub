# RiffRind (formerly Fretbuzz)

A guitar amp/effects rig and a learning game in the style of Rocksmith. It includes a tuner, effects, NAM amp models, IR cabinets, CLAP/VST3 hosting, song import, note detection, lessons and "ghost hands" (an animated hand showing the fingering).

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/RiffRind` (from Codeberg `LPeter1997/fretbuzz`, archived) |
| App id | `io.github.CheeseSolutions.RiffRind`; exe `riffrind` |
| Stack | .NET 11 CoreCLR app; SDL3 + OpenGL immediate-mode UI (not Avalonia); NativeAOT audio engine `riffrind_engine` with a C ABI `rr_*` |
| Audio | PipeWire/JACK (Linux), WASAPI/ASIO (Windows), CoreAudio (stub) |
| Data | config `<AppData>/CheeseHub/RiffRind` (moved once from `fretbuzz`), music `~/Music/RiffRind` |
| Projects | Music → Songs → Charts → Play/Learn; Dsp → Audio.Engine.*; Devices.*; Render → Ui → Views → AppCore → App; Sdk + analyzers; tools Probe/Bench |
| Platforms | linux-x64/arm64, win-x64/arm64; macOS after the CoreAudio backend |
| Icon | permanent, in the app's `packaging/icon/`: `icon.svg` (a cheese pick with a cut-out double-cut guitar) and `icon-single-cut.svg`, an alternate for players of single-cut guitars that the app switches to automatically where the platform allows changing the app icon |
| Accent | red (ADR 0024); the Tolex game look (cream panel, gear, effect/string/seat colours) stays as RiffRind domain tokens |
| License | GPL-3.0-or-later with a plugin exception (`PLUGIN-EXCEPTION.md`); `RiffRind.Sdk`, its analyzer, the plugin template and the samples MIT (D9) |
| Releases | Hub `cheese` tool and workflows (CI on Linux and Windows, release PR, nightly 02:17 UTC, native engine); latest 0.3.0; Flatpak repo and apt/dnf |

## Exceptions to standards
- **AOT:** the app uses the JIT (C# plugins, hot reload); only the engine is AOT.
- **UI framework:** SDL3/OpenGL instead of Avalonia. It uses `CheeseSolutions.Theme` tokens only, and draws its own update banner.
- **macOS:** deferred until the CoreAudio backend exists.
- **Analyzer:** RR0001 (no allocation on the audio thread) stays local to the app.

## Open issues
- Song import (D7): the user keeps the importers as they are; Rocksmith keys come from the user, none are in the repo.
- Never name the alternate icon or its setting after a guitar model ("Les Paul" is a Gibson trademark), and consider making both headstocks less like a specific brand's (guitar body and headstock shapes are trademarks too).

## Links
- Migration checklist (temporary, still has open items): [work/migrations/riffrind.md](../../work/migrations/riffrind.md)
