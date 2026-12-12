# CheeseSolutions.Updater

The CheeseSolutions updater's core (CheeseHub ADR 0016, `docs/standards/updater.md`): no UI and no Velopack, so
Android heads and package-manager builds can use it.

- `IUpdateService`, `UpdateMode`, `AvailableUpdate`; `NoUpdateService`; `ReleaseNoticeService` (the "a new version
  exists" notice for distro builds).
- `UpdateFlow` + `IUpdateState`: check at start, check now, download, skip, What's new once.
- `UpdateSettings`: the state as part of the app's JSON settings (`public UpdateSettings Updates { get; set; } = new();`,
  then `settings.Updates.Bind(save)`); `UpdateSettings.MoveFromTopLevel` moves an older file's top-level fields into
  it (`JsonSettingsStore.Load(..., migrate:)`). `KeyValueUpdateState`: the same state in a key-value store
  (`update.check`, `update.skipped`, `update.notes`, `update.notesVersion`, `update.nightly`).
- `CannedUpdateService`: an update source from memory for snapshot runs and tests (records its calls; failures and a
  stalled download on request).
- `Versions`: version order and the nightly channel rules.
- `UpdaterOptions.IsSystemManagedBuild()`: true in builds made with `-p:CheeseUpdater=false`.

In-app updates: `CheeseSolutions.Updater.Velopack`.
