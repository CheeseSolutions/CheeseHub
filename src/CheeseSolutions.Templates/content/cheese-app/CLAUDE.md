# CheeseTemplateApp

<!--#if (avalonia) -->
TODO: one paragraph on what CheeseTemplateApp is. Stack: .NET 11, C#, Native AOT, Avalonia with CheeseSolutions.Avalonia
(suite theme, icons, window chrome, update banner).
<!--#else -->
TODO: one paragraph on what CheeseTemplateApp is. Stack: .NET 11, C#, Native AOT; the UI toolkit is the app's own choice.
<!--#endif -->

This app follows the CheeseHub standards (https://github.com/CheeseSolutions/CheeseHub, `docs/standards/`); the
`cheesehub` Claude Code plugin is enabled in `.claude/settings.json` and brings the suite's skills.

## Commands
```sh
dotnet build
dotnet test
dotnet run --project src/CheeseTemplateApp.App
dotnet tool restore                                  # once: the cheese tool and vpk
dotnet cheese doctor --strict                        # the repo against the CheeseHub standards
dotnet cheese publish -r linux-x64                   # Native AOT publish + the size budget in cheese.json
dotnet cheese package -r linux-x64 --version 0.1.0   # every format of the RID, on its own OS
dotnet cheese changes add --type added --summary "…" # a changelog fragment (or the write-changelog-fragment skill)
```

## Project map
| Project | What |
|---|---|
| `src/CheeseTemplateApp.Core` | The headless domain and the app's API: no UI references, AOT-compatible |
<!--#if (avalonia) -->
| `src/CheeseTemplateApp.App` | The app: composition (`AppMain`: folders, log, settings, updater), `App` (theme), `MainWindow` + `MainViewModel` |
<!--#else -->
| `src/CheeseTemplateApp.App` | The app: composition (`AppMain`: folders, log, settings, updater) and the UI (`AppMain.RunAsync`) |
<!--#endif -->
| `src/CheeseTemplateApp.Cli` | A headless command line over the Core (if present) |
| `tests/` | One xUnit v3 test project per project with logic (Microsoft.Testing.Platform) |

## Rules
- Dependencies point inward: App → Core, never the reverse.
<!--#if (avalonia) -->
- Colours come from the theme (`{DynamicResource Accent}`, `Surface`, `Text`, ...; CheeseSolutions.Avalonia), icons from
  `cs:Icons`, never hard-coded. Compiled bindings (`x:DataType`) only: the app is Native AOT.
<!--#endif -->
- Settings, data, cache and logs go through `AppPaths` (`CHEESETEMPLATEAPP_HOME` moves them all); never hard-code a folder.
- Every user-visible change gets a changelog fragment in `changes/unreleased/`.
- Managed files (`.editorconfig`, `.gitattributes`, `dco.yml`, `nightly.yml`, community files) come from the hub: change them there and
  run `dotnet cheese sync`.

## Docs
- `docs/`: permanent docs (`architecture.md`). Keep them true.
- `work/`: transient notes (plans, status, hand-overs). Prune when done.
