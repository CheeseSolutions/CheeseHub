# Architecture

```
CheeseTemplateApp.App ──► CheeseTemplateApp.Core
CheeseTemplateApp.Cli ──► CheeseTemplateApp.Core
```

- **CheeseTemplateApp.Core**: the domain. No UI references; AOT-compatible; this is the app's API.
- **CheeseTemplateApp.App**: `Program` runs the updater's startup hooks, then `AppMain` composes the app from the CheeseHub
  runtime packages: `AppPaths` (folders), `AppLog` (rolling log), `JsonSettingsStore<Settings>` (settings),
  `UpdateFlow` (updates) and `Tokens` (the suite palette), then runs the UI.
- **CheeseTemplateApp.Cli**: a command line over the Core.
