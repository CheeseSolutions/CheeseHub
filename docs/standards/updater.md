# Auto-updater

## Behaviour (MUST)
- **Velopack** checks GitHub Releases of the app repo. No token is needed, and deltas are used when available.
- Three modes, chosen at build time:
  | Mode | Builds | Behaviour |
  |---|---|---|
  | `InApp` | Setup.exe, portable zip, AppImage, macOS pkg/dmg | Banner: "Restart now" / "When I quit" / "Skip this version" / dismiss |
  | `NoticeOnly` | deb, rpm, AUR, Flatpak, apt/dnf repo, Homebrew, winget-installed | Says a new version exists and how to update through the package manager. Compiled with `-p:<Name>Updater=false` → `NO_UPDATER` |
  | `None` | dev builds | No checks |
- **Channels**: stable is `<rid>` and nightly is `<rid>-nightly`. Users switch channel in settings, and moving from nightly back to stable is allowed (downgrade prompt).
- **Release notes** are shown once after an update, as "What's new".
- **Override**: the env var `<NAME>_UPDATE_SOURCE` points at a local folder or URL of Velopack output, for testing.
- **Privacy**: the check sends no identifiers. It can be turned off in settings (R19).
- Program entry calls `VelopackApp.Build().Run()` first thing.

## Implementation
- Today CheeseGit's `Services/Updates.cs` is the reference, and LocalFM has a port of it.
- In P4 it moves into `CheeseSolutions.Updater` (core service, UI-independent) and `CheeseSolutions.Avalonia` (banner). Non-Avalonia apps draw their own banner on top of the core service.
- When a repo moves into the org, do a GitHub **repo transfer** rather than a fresh repo, so that old builds' update checks follow the redirect.
