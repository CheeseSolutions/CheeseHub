# CheeseFM (formerly LocalFM)

A local-first music player and music knowledge base. Features: gapless playback, EQ, metadata, synced and kinetic lyrics, stats, and "Vibe together" listening with friends.

| | |
|---|---|
| Name | **CheeseFM** (formerly LocalFM; decided 2026-12-04) |
| Repo | `github.com/CheeseSolutions/CheeseFM` (moved from Codeberg; local folder `../localfm`) |
| App id | `io.github.CheeseSolutions.CheeseFM` (was `io.github.LPeter1997.LocalFM`) |
| Stack | .NET 11, Avalonia 12, SQLite, FFmpeg (LGPL audio-only build) + miniaudio C shim, Velopack (packId stays `LocalFM`), Native AOT |
| Projects | Core → Native → Playback/Library → Metadata/Ingest → App → Desktop (MPRIS)/Vibe → UI.Shared → UI (desktop) / Android; tools EngineCli/VibeCli |
| Platforms | linux-x64/arm64, win-x64/arm64, osx-arm64/x64 |
| Icon | permanent: a cheese wedge with a play button (`src/CheeseFM.UI/Assets/icon.svg`) |
| License | GPL-3.0-or-later (was MIT up to 0.2.0); bundles LGPL FFmpeg |
| Releases | Hub `cheese` tool and workflows (CI, release PR, nightly 02:17 UTC; `cheese-native` builds FFmpeg); latest 0.5.0 (2026-12-11); Android APK only once the signing secrets exist |

## Exceptions to standards
- **Project names** (repo-layout.md): the desktop UI is `CheeseFM.UI` (with `CheeseFM.UI.Shared` for the Android app);
  `CheeseFM.App` is the UI-free application layer. The command lines are dev tools under `tools/` (EngineCli,
  VibeCli), not a `CheeseFM.Cli`.
- **Accent:** rose (ADR 0017). With *Cover colours* on, the album art's colour replaces it (`CoverTint`, through
  `CheeseTheme.SetAccentOverride`), fitted per variant to the suite accent's contrast; rose when no shade reads.
- **Theme:** System / Light / Dark / High contrast (Sources → Appearance, `ui.theme`). App colours: `Fill` (filled
  controls; Light uses the surface grey, as raised is white there), `OnCover` and `CoverBadge` (over cover art).
- **Globalization:** ICU kept (invariant mode off).
- **Native toolchain:** FFmpeg build and CMake; Windows needs MSVC and MSYS2.
- **Settings storage:** a SQLite kv table rather than JSON.

## Links
- Assessment: [work/assessments/cheesefm.md](../../work/assessments/cheesefm.md)
- Migration: [work/migrations/cheesefm.md](../../work/migrations/cheesefm.md)
