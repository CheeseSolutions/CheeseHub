# 0023 — Self-hosted Renovate and `cheese fleet`
**Status:** Accepted (2026-12-11)

## Context
ADR 0010 makes Renovate open the bump PRs for everything an app pins (SDK, `cheese` tool, hub workflows), and the
global-ops guide says a hub bump PR also runs `cheese sync` (managed files) and `cheese readme`. Nothing runs
Renovate yet. The hosted Mend app cannot run commands, so its PRs would leave managed files stale. Changes that are
not a version bump (a new lint rule, a CI change) need a way to branch, commit and open a PR in every app at once;
today they are done by hand with the `global-op` skill's shell fallbacks.

The user chose (2026-12-11, `work/decisions.md`): Renovate self-hosted in the hub (Q1), its own GitHub App (Q2), every
Renovate PR merged only with the user's OK (Q3).

## Decision
### Renovate
- **Runner:** a scheduled workflow in the hub, `.github/workflows/renovate.yml` (hourly, off the hour, and on manual
  runs). It runs a pinned Renovate CLI on the runner, next to the .NET SDK from the hub's `global.json`
  (`binarySource: global`), so post-upgrade tasks can run `dotnet`.
- **Token:** a GitHub App **CheeseSolutions Renovate**, installed on the repos Renovate serves, with: contents,
  pull requests, issues (Dependency Dashboard), workflows and commit statuses read/write; checks, Dependabot alerts
  (security PRs outside the schedule) and metadata read (statuses write and Dependabot alerts added 2026-12-11). Its
  Client ID and private key are a hub repository variable and secret (`RENOVATE_APP_CLIENT_ID`,
  `RENOVATE_APP_PRIVATE_KEY`); the workflow mints a one-hour installation token per run. The release App (ADR 0014)
  is unchanged.
- **Repos:** autodiscovery limited to `CheeseSolutions/*` **with a `renovate.json`** (`requireConfig`, no onboarding
  PRs). A repo opts in by a PR adding `{ "extends": ["github>CheeseSolutions/CheeseHub//renovate/default.json"] }`.
  The `winget-pkgs` fork never does.
- **Presets:** `renovate/default.json` for every repo, and `renovate/app.json` (extends it) for app repos. In
  addition to what the shared preset had:
  - **Post-upgrade tasks**, app preset only (sync would write app files into `packages`, `flatpak` or the site), for
    the `CheeseHub` group: `dotnet tool restore`, `dotnet cheese sync`, `dotnet cheese readme`; their changes are
    committed into the same PR. The global config (`renovate/config.js`) allows exactly these commands.
  - **Rollout trigger** (changed 2026-12-11, hub 0.15.0; was a 2-hour `minimumReleaseAge`): `publish.yml` waits until
    nuget.org lists the SDK and the tool, then starts the Renovate workflow. Scheduled runs start hours late in this
    org (an hourly schedule did not fire for a day), so the rollout does not depend on them. A run that lands between
    the tag and the listing can open the group PR with only the workflow refs (doctor's `hub-lockstep` fails it); the
    dispatched run adds the package pins to the same branch.
  - Dependency Dashboard on; no automerge.
- **Merging:** Renovate PRs follow the app-repo rule: CI green, then the user's explicit OK per merge. Automerge of
  patch-level updates may be revisited later as a new decision.
- **`cheese doctor`** gains a check `hub-lockstep`: the `CheeseSolutions.Sdk` pin, the `cheesesolutions.build` pin
  and every `CheeseSolutions/CheeseHub/...@vX.Y.Z` workflow ref name the same version.

### `cheese fleet`
A command group in `CheeseSolutions.Build`, run from the hub (it reads `fleet.json`, skipping `on-hold` apps; `--app`
narrows it):
- `fleet clone`: clone missing apps to their `localPath`.
- `fleet status`: per app: branch, clean or dirty, ahead/behind `origin`, the hub pins (`hub-lockstep`), open PRs.
- `fleet run -- <command>`: run a command in each app's folder and report the exit code per app.
- `fleet pr --branch <b> --title <t> [--body-file <f>]`: in each app with changes: create the branch, commit
  everything that changed with a DCO sign-off, push to `origin`, open the PR. It **never merges** and stops for an app
  whose working tree was dirty before the run.

It shells out to `git` and `gh`, so it acts with the caller's own credentials and sign-off; it holds no token. The
`global-op` skill uses it in place of its shell fallbacks.

## Consequences
- A hub release reaches every app as one Renovate PR per app, with managed files and README blocks already synced,
  proved by that app's CI. Global-op logs (`work/global-ops/`) are only needed for changes that are not a bump.
- The hub carries one more scheduled workflow, and Renovate's own version is a pin Renovate bumps.
- A second GitHub App and its key exist; rotating the key is a hub secret change.
- `cheese fleet pr` makes suite-wide edits a single command, so the per-app review moves to the PRs it opens.
