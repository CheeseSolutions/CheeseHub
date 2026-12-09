# CheeseSolutions.Updater

The CheeseSolutions updater's core (CheeseHub ADR 0016, `docs/standards/updater.md`): no UI and no Velopack, so
Android heads and package-manager builds can use it.

- `IUpdateService`, `UpdateMode`, `AvailableUpdate`; `NoUpdateService`; `ReleaseNoticeService` (the "a new version
  exists" notice for distro builds).
- `UpdateFlow` + `IUpdateState`: check at start, check now, download, skip, What's new once.
- `Versions`: version order and the nightly channel rules.
- `UpdaterOptions.IsSystemManagedBuild()`: true in builds made with `-p:CheeseUpdater=false`.

In-app updates: `CheeseSolutions.Updater.Velopack`.
