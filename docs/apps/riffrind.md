# RiffRind (formerly FretBuzz)

> **On hold (2026-12-04):** all RiffRind work is postponed until the user is at their main work PC. Do not start any item here, including the rename, until the user resumes it.

A guitar amp/effects rig and a learning game in the style of Rocksmith. It includes a tuner, effects, NAM amp models, IR cabinets, CLAP/VST3 hosting, song import, note detection, lessons and "ghost hands" (an animated hand showing the fingering).

| | |
|---|---|
| Repo | `github.com/CheeseSolutions/RiffRind` (move from Codeberg `fretbuzz` pending) |
| App id | `io.github.CheeseSolutions.RiffRind`; exe `riffrind` |
| Stack | .NET (net10 → net11) CoreCLR app; SDL3 + OpenGL immediate-mode UI (not Avalonia); NativeAOT audio engine `riffrind_engine` with a C ABI `rr_*` |
| Audio | PipeWire/JACK (Linux), WASAPI/ASIO (Windows), CoreAudio (stub) |
| Projects | Music → Songs → Charts → Play/Learn; Dsp → Audio.Engine.*; Devices.*; Render → Ui → Views → AppCore → App; Sdk + analyzers; tools Probe/Bench |
| Platforms | Linux, Windows; macOS later |
| Icon | designed (2026-12-06), in the hub's `branding/riffrind/` until the repo is migrated: `icon.svg` (a cheese pick with a cut-out double-cut guitar) and `icon-single-cut.svg`, an alternate for players of single-cut guitars that the app switches to automatically where the platform allows changing the app icon |
| License | MIT → GPL-3.0-or-later with a plugin exception; `RiffRind.Sdk` MIT/LGPL (pending) |

## Exceptions to standards (proposed)
- **AOT:** the app uses the JIT (C# plugins, hot reload); only the engine is AOT.
- **UI framework:** SDL3/OpenGL instead of Avalonia. It uses `CheeseSolutions.Theme` tokens only, and draws its own update banner.
- **macOS:** deferred until the CoreAudio backend exists.
- **Analyzer:** RR0001 (no allocation on the audio thread) stays local to the app.

## Open issues
- Legal review of the Rocksmith PSARC import, which uses decryption keys.
- Before the first public release: never name the alternate icon or its setting after a guitar model ("Les Paul" is a Gibson trademark), and consider making both headstocks less like a specific brand's (guitar body and headstock shapes are trademarks too).

## Links
- Assessment: [work/assessments/riffrind.md](../../work/assessments/riffrind.md)
- Migration: [work/migrations/riffrind.md](../../work/migrations/riffrind.md)
