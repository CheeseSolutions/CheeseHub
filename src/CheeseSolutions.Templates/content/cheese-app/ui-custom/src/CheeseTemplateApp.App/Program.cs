using CheeseTemplateApp.App;

// Velopack's install, update and uninstall hooks run first: they start the app with special arguments and exit here.
CheeseUpdates.RunStartupHooks();

using var app = AppMain.Start(AppPaths.For(CheeseApp.Name));
return await app.RunAsync().ConfigureAwait(false);
