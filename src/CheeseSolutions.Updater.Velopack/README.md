# CheeseSolutions.Updater.Velopack

In-app updates for the CheeseSolutions apps (CheeseHub ADR 0016): Velopack against the app's GitHub releases.

```csharp
// First thing in Main:
CheeseUpdates.RunStartupHooks();
// Later:
var service = CheeseUpdates.Create(new UpdaterOptions("CheeseGit", "CheeseSolutions/CheeseGit", version), state.NightlyBuilds);
var flow = new UpdateFlow(service, state, version);
```

Builds made with `-p:CheeseUpdater=false` (distro packages) get the notice instead of Velopack.
`<APPNAME>_UPDATE_SOURCE` points the updater at a local folder or URL of vpk output.
