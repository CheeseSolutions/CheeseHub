# CheeseSolutions.Platform

App basics shared by the CheeseSolutions apps (CheeseHub ADR 0016). No UI toolkit.

- `AppPaths.For("CheeseGit")`: config, data, cache and log folders per the CheeseHub standard
  (`docs/standards/config-paths.md`); `CHEESEHUB_HOME` and `<APPNAME>_HOME` move them.
- `FolderMove.MoveOnce(old, new)`: the one-time move from an old folder; skip it when `AppPaths.IsRedirected(app)`
  (`<APPNAME>_HOME` or `CHEESEHUB_HOME` set).
- `JsonSettingsStore<T>`: a settings object in one JSON file (source generation, atomic write). `Load(..., migrate:)`
  changes an older file's JSON before it is read and writes the result back once.
- `AppLog.Create(appName, paths.Logs)`: an `ILoggerFactory` (Microsoft.Extensions.Logging) writing rolling files
  through Serilog; `<APPNAME>_LOG_LEVEL` overrides the level.
- `DesktopEntry`: puts an AppImage into the Linux application launcher.
