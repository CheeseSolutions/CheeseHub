# Config, data and cache locations

## Standard (MUST)
| Kind | Linux | Windows | macOS |
|---|---|---|---|
| Config (settings, small state) | `$XDG_CONFIG_HOME/CheeseHub/<App>` (`~/.config/…`) | `%APPDATA%\CheeseHub\<App>` | `~/Library/Application Support/CheeseHub/<App>` |
| Data (databases, libraries, user content the app manages) | `$XDG_DATA_HOME/CheeseHub/<App>` (`~/.local/share/…`) | `%LOCALAPPDATA%\CheeseHub\<App>` | `~/Library/Application Support/CheeseHub/<App>/Data` |
| Cache (safe to delete) | `$XDG_CACHE_HOME/CheeseHub/<App>` | `%LOCALAPPDATA%\CheeseHub\<App>\Cache` | `~/Library/Caches/CheeseHub/<App>` |
| Logs | `<Data>/logs` | `<Data>\logs` | `~/Library/Logs/CheeseHub/<App>` |

- `<App>` is the product name with its exact casing (`CheeseGit`).
- Env var `CHEESEHUB_HOME` moves the root for every app, with the subfolders `config/`, `data/` and `cache/` below it. `<NAME>_HOME` moves one app. Both are useful for tests and portable installs.
- User documents (recordings, exported files) go in the user's normal folders (`~/Music/<App>`, `~/Documents/<App>`). The user can change these locations in settings.
- Settings files are JSON (System.Text.Json source-gen), written atomically (temp file + rename), and carry a `version` field.
- Shared suite settings (e.g. update channel, theme variant default) MAY live in `<config root>/CheeseHub/suite.json` later (not yet used).

## Implementation
- `CheeseSolutions.Platform` (ADR 0016): `AppPaths.For("<App>")`, `FolderMove.MoveOnce(old, new[, entries])` for the
  one-time move, `JsonSettingsStore` for settings files. On macOS, .NET's `SpecialFolder.ApplicationData` resolves to
  `~/.config`, which is **wrong** for us, so the macOS paths are built explicitly.
- Under `CHEESEHUB_HOME`: `config/<App>`, `data/<App>`, `cache/<App>`. Under `<NAME>_HOME`: `config/`, `data/`,
  `cache/`. Logs: `<data>/logs` in both.
- While either variable is set (`AppPaths.IsRedirected("<App>")`), an app MUST NOT move an earlier folder: that folder
  is the user's real one, and a test run would take it (CheeseGit did, 2026-12-12).

## Migration from old locations (MAY)
On startup: if the new folder does not exist and the old one does, **move** it once and log that. That is the only migration we do. Anything more complex is skipped and noted in the release notes.
