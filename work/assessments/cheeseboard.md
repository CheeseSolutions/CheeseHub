# Assessment: CheeseBoard (before its first release)
`../CheeseBoard` · `github.com/CheeseSolutions/CheeseBoard` · `main` at `15504d1` · 2026-12-19 · Claude (Opus 5.5)

The app is feature-complete for a first release (M0–M11 merged, 973 tests pass locally on Linux) and passes
`cheese doctor --strict`, but **it cannot be released yet**: Windows packaging fails, the release App has no access to the
repo, and the icon is a placeholder. Checked on a scratch clone; nothing in the app repo was changed.

| Area | Current state | Target | Severity |
|---|---|---|---|
| Packaging | Every nightly since 2026-12-14 (6 of 6) fails in `win-x64` `vpk pack`: "Unable to verify VelopackApp is called". `Program.cs` calls `CheeseUpdates.RunStartupHooks()`, which a JIT app must not. With `VelopackApp.Build().SetAutoApplyOnStartup(false).Run()` in `Main` (as CheeseCAD) the Windows build packs, and `cheese package -r linux-x64` makes every Linux format. The other RIDs have never finished (cancelled with win-x64) | [updater](../../docs/standards/updater.md) | Blocker |
| Release App | Not installed on the repo; no access to `RELEASE_APP_CLIENT_ID` / `RELEASE_APP_PRIVATE_KEY`, so `release.yml` cannot open the release PR | [release-app](../../docs/guides/release-app.md) | Blocker |
| Icon | Placeholder; the user's design was traced and signed off on 2026-12-19 | [icons-branding](../../docs/standards/icons-branding.md) | Blocker |
| Tests in CI | `ci.yml` runs only Core and App, each with a floor of **1**. Formats (107), Simulation (75) and Scripting (46) never run in CI, so never on Windows or macOS. Local counts: Core 601, App 144 | [testing](../../docs/standards/testing.md) | Major |
| Hub version | 0.24.0; the other apps have 0.28.0. The repo is not in the Renovate App's installation. The bump is clean on a clone: no synced file changes, doctor and App tests pass. Below 0.25.0 the Flatpak/apt notice does not wait for its channel (ADR 0026) | [renovate](../../docs/guides/renovate.md) | Major |
| Repo settings | macOS jobs are **required** (`repo protect` ran without `--exclude macos`; no other app has that); Dependabot alerts off; no description or homepage | [repo-settings](../../docs/guides/repo-settings.md) | Major |
| Flatpak | No `--socket=pulseaudio`, so Listen has no sound; no `--filesystem=home` (the other Avalonia apps have it), so an LTspice `.asc` does not find the models next to it. `pw-play` and `paplay` are in the runtime | [packaging-distribution](../../docs/standards/packaging-distribution.md) | Major |
| Third-party notices | Missing shipped components: CommunityToolkit.Mvvm, Humanizer, MicroCom.Runtime, NWayland, Tmds.DBus.Protocol, Elfie, DiaSymReader, ANGLE, native Skia and HarfBuzz (compare CheeseCAD's) | [licensing](../../docs/standards/licensing.md) | Major |
| Metainfo | No screenshots, no `<mediatype>`, one-paragraph description without a feature list | [naming-branding](../../docs/standards/naming-branding.md) | Major |
| Docs | No `docs/development.md` (prerequisites per OS) or `docs/testing.md`; test switches are in `CLAUDE.md`. `testing.md` is also missing in other apps (open, audit 2026-12-13) | [docs-and-ai](../../docs/standards/docs-and-ai.md) | Major |
| README | Milestone wording ("Early development … Built so far"); dark screenshots only, in `docs/images/` | [readme](../../docs/standards/readme.md) | Minor |
| CLAUDE.md | Milestone status in a heading; the project map lacks Formats and Simulation | [docs-and-ai](../../docs/standards/docs-and-ai.md) | Minor |
| Command line | The README lists `cheeseboard-cli` as a feature, but no package contains it | [repo-layout](../../docs/standards/repo-layout.md) | Minor |
| Changelog | 70 fragments (46 added, 11 changed, 13 fixed), many about things no user ever had. Version computed: 0.1.0 | [versioning-changelog](../../docs/standards/versioning-changelog.md) | Minor |
| File type | `.cheeseboard` is registered on Linux only (CheeseCAD does the same) | [packaging-distribution](../../docs/standards/packaging-distribution.md) | Minor |
| Size | linux-x64 142.2 of 150 MB, win-x64 151.1 of 157, osx-arm64 154.1 of 161; no budget for the arm64 Linux and Windows RIDs | [packaging-distribution](../../docs/standards/packaging-distribution.md) | OK |
| Identity, license, stack, layering, theme, updater UI, config paths, community files, AI files | From the template; doctor clean | [requirements](../../docs/standards/requirements.md) | OK |

## Documented exceptions
- No Native AOT (Roslyn scripting): recorded in `docs/apps/cheeseboard.md`.

## Risks
- M4.5–M11 were built without the user trying them; `work/status.md` in the app lists what is untested (sound on Windows
  and macOS, a Freerouting round trip, a real board order).
- Simulation and Scripting tests had never run on Windows or macOS. Their first run found a simulator bug that stops runs on
  every OS (CheeseBoard#56).
- Open in the app: the licence of the scripting API (`docs/architecture.md`). It does not block a release: the sole
  author can add an exception later.

## Gaps this found in the hub
- `cheese doctor` passes an app that cannot be packaged (JIT app calling `RunStartupHooks`) and one whose CI leaves out
  test projects or has a floor of 1. Both can be read from the files.
- The template generates that call with only a doc comment as a warning for apps that drop AOT.
- The `scaffold-app` skill leaves out `--exclude macos`, the release App and the repo description/homepage.
- Nothing in the suite reports a failing nightly: this one has failed since its first run on 2026-12-14.
- CheeseCAD has Dependabot alerts off too.
