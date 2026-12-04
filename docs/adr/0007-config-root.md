# 0007 — Shared config root `CheeseHub/<App>`
**Status:** Accepted (2026-12-04)

## Decision
- Config, data and cache live under `CheeseHub/<App>` in the OS-appropriate roots (see `docs/standards/config-paths.md`).
- `CHEESEHUB_HOME` overrides the root for every app, and `<NAME>_HOME` overrides it for one app.
- The old folder is moved to the new location once, when that is trivial. No other migration is done.

## Consequences
- macOS paths must be built explicitly, because .NET's ApplicationData resolves to `~/.config` there.
- The shared implementation lives in `CheeseSolutions.Platform`.
