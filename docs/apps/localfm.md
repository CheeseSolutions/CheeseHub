# LocalFM (rename pending)

A local-first music player and music knowledge base. Features: gapless playback, EQ, metadata, synced and kinetic lyrics, stats, and "Vibe together" listening with friends.

| | |
|---|---|
| New name | **pending**: proposed Fondue (alternatives Raclette, CheeseFM) |
| Repo | `github.com/CheeseSolutions/<Name>` (move from Codeberg pending) |
| App id | `io.github.CheeseSolutions.<Name>` (was `io.github.LPeter1997.LocalFM`) |
| Stack | .NET (net10 → net11), Avalonia 12, SQLite, FFmpeg (LGPL audio-only build) + miniaudio C shim, Velopack, Native AOT |
| Projects | Core → Native → Playback/Library → Metadata/Ingest → App → Desktop (MPRIS)/Vibe → UI; EngineCli/KineticCli/VibeCli |
| Platforms | linux-x64/arm64, win-x64/arm64, osx-arm64/x64 |
| Icon | work in progress; final design after the rename |
| License | MIT → GPL-3.0-or-later (pending); bundles LGPL FFmpeg |

## Exceptions to standards (proposed)
- **Accent:** re-tints dynamically from the album art, with amber as the default.
- **Globalization:** ICU kept (invariant mode off).
- **Native toolchain:** FFmpeg build and CMake; Windows needs MSVC and MSYS2.
- **Settings storage:** a SQLite kv table rather than JSON.

## Links
- Assessment: [work/assessments/localfm.md](../../work/assessments/localfm.md)
- Migration: [work/migrations/localfm.md](../../work/migrations/localfm.md)
