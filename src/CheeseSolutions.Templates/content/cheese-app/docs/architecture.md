# Architecture

```
CheeseTemplateApp.App ──► CheeseTemplateApp.Core
CheeseTemplateApp.Cli ──► CheeseTemplateApp.Core
```

- **CheeseTemplateApp.Core**: the domain. No UI references; AOT-compatible; this is the app's API.
- **CheeseTemplateApp.App**: `Program` runs the updater's startup hooks, then `AppMain` composes the app from the CheeseHub
  runtime packages: `AppPaths` (folders), `AppLog` (rolling log), `JsonSettingsStore<Settings>` (settings),
<!--#if (avalonia) -->
  `UpdateFlow` (updates); then Avalonia starts `App` (CheeseTheme: the suite palette and accent) and `MainWindow`
  (CheeseSolutions.Avalonia window chrome, `WindowPlacement`, update banner and What's new) on `MainViewModel`.
<!--#else -->
  `UpdateFlow` (updates) and `Tokens` (the suite palette), then runs the UI in `AppMain.RunAsync`.
<!--#endif -->
- **CheeseTemplateApp.Cli**: a command line over the Core.
