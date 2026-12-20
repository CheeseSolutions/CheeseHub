# Auto-updater

## Behaviour (MUST)
- **Velopack** checks GitHub Releases of the app repo. No token is needed, and deltas are used when available.
- Three modes, chosen at build time and at start:
  | Mode | Builds | Behaviour |
  |---|---|---|
  | `InApp` | Setup.exe (also when winget installed it), portable zip, AppImage, macOS pkg/dmg | Banner: "Restart now" / "When I quit" / "Skip this version" / dismiss |
  | `NoticeOnly` | deb, rpm, AUR, Flatpak, apt/dnf repo, Homebrew | Says a new version exists and how to update through the package manager. Built with `-p:CheeseUpdater=false` (cheese.json `distroProperties`) → `NO_UPDATER` and assembly metadata the updater reads. Offers a version only once the install's channel serves it (below) |
  | `None` | dev builds | No checks |
- **Notice source (MUST, ADR 0026)**: a NoticeOnly build reads the live `state.json` of its channel: the Flatpak repo when `FLATPAK_ID` is set, else (Linux) the apt/dnf repo. It offers the tag listed there for the app, with the notes of that GitHub release (or a link to its page when GitHub does not answer). An app the channel does not list falls back to GitHub's latest release; a channel that cannot be read gives no notice. Other OSes use GitHub's latest release. `UpdaterOptions.ChannelStateUrl` overrides the detection.
- **Channels**: stable is `<rid>` and nightly is `<rid>-nightly`. Users switch channel in settings (the Nightly builds setting below); nothing older than the running version is offered.
- **Release notes** are shown once after an update, as "What's new".
- **Override**: the env var `<NAME>_UPDATE_SOURCE` points at a local folder or URL of Velopack output, for testing.
- **Privacy**: the check sends no identifiers. It can be turned off in settings (R19).
- Program entry runs Velopack's startup hooks first thing (`CheeseUpdates.RunStartupHooks()`, see below).

## Implementation
- `CheeseSolutions.Updater` (ADR 0016): `IUpdateService`, `ReleaseNoticeService`, `UpdateFlow` + `IUpdateState` (check
  at start, check now, download, skip, What's new once), `Versions`. No UI, no Velopack (Android heads use it too).
- **State (MUST):** an app keeps the updater's state in its settings with the hub's types, not its own
  adapter: `UpdateSettings` in JSON settings (property `Updates`; an older flat file moves once through
  `UpdateSettings.MoveFromTopLevel`), or `KeyValueUpdateState` in a key-value store. Snapshot runs and tests use
  `CannedUpdateService` instead of their own fakes.
- `CheeseSolutions.Updater.Velopack`: `CheeseUpdates.RunStartupHooks()` first in `Main` (apply on startup **off**: the
  download folder is shared by both channels), `CheeseUpdates.Create(options, state.NightlyBuilds)`. An app that is
  **not** Native AOT MUST instead call `VelopackApp.Build().SetAutoApplyOnStartup(false).Run()` in its own `Main`:
  `vpk pack` scans a JIT main assembly for that call and fails without it. Doctor: `startup-hooks`.
- **Nightly builds setting** (`IUpdateState.NightlyBuilds`): null follows the install; on: channel `<rid>-nightly` and
  GitHub prereleases; off on a nightly install: stays put until a stable release is newer. Nothing older than the
  running version is ever offered.
- The banner and What's new live in `CheeseSolutions.Avalonia` (ADR 0018): `UpdateBannerViewModel` on top of
  `UpdateFlow`, drawn by `UpdateBanner` and `WhatsNewView`. Apps MUST use them. App hooks go through `IUpdateHost`
  (`CanRestartNow`, `PrepareRestartAsync` (e.g. ask to save), `RestartFailed` (undo what Prepare did), `Notify`,
  `OpenUrlAsync`). The start-up check never throws: any failure waits for the next start or "Check now".
  Non-Avalonia apps draw their own banner on top of the core.
- When a repo moves into the org, do a GitHub **repo transfer** rather than a fresh repo, so that old builds' update checks follow the redirect.
