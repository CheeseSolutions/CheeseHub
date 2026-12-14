# 0026 — Releases start the channel rebuilds; the package-manager notice waits for its channel
**Status:** Accepted (2026-12-14)

## Context
CheeseCAD 0.4.0 was released on 2026-12-14 at 11:45 UTC. Installs from the Flatpak repo showed the "new version"
notice at once, but `flatpak update` said "up to date" for hours (user, 2026-12-14). Three things combined:

- **The notice reads GitHub, not the channel.** `ReleaseNoticeService` (NoticeOnly builds: deb, rpm, Flatpak, apt/dnf
  repo) compares the running version with `releases/latest` of the app repo. The release exists there minutes after
  the release PR is merged. The channel the app was installed from gets it later.
- **The channels poll.** `packages` and `flatpak` (ADR 0020, ADR 0021) and the download site (ADR 0022) rebuild on a
  6-hour cron. GitHub delays or drops scheduled runs under load: on 2026-12-13/14 the scheduled runs came about
  18 hours apart.
- **A broken poll is silent.** From 2026-12-13 every `packages` and `flatpak` check failed, because a "no stable
  release" note for the newly registered CheeseBoard went into `$GITHUB_OUTPUT` (fixed in hub v0.24.1). The notice
  kept appearing anyway.

ADR 0020 chose pull over push so that app release workflows need no signing key and no cross-repo token, and
rejected "the release App installed on `packages`". Since then the release App (ADR 0014, D24) holds the token the
release workflow already uses, and ADR 0014 already planned the App for P6's cross-repo work.

## Decision

### Releases start the rebuilds (push, cron as backstop)
- After a **stable** release is created, the `publish` job of `app-release.yml` sends a `repository_dispatch` of type
  **`app-release`** (payload: app name, tag) to `CheeseSolutions/packages`, `CheeseSolutions/flatpak` and
  `CheeseSolutions/cheesesolutions.github.io`. Nightlies send nothing.
- The token is the **CheeseSolutions Release** App's (`create-github-app-token`, `owner: CheeseSolutions`, those three
  repos). `POST /repos/{owner}/{repo}/dispatches` needs Contents: write, which the App already has: **no new
  permission**. The App is **installed on the three repos** in addition (one-time, by an org owner 🔐). The signing
  key stays where it is (ADR 0020, ADR 0021); the dispatch carries no secret.
- Each of the three `publish.yml` workflows adds `repository_dispatch: types: [app-release]`. The run is the same as a
  scheduled one: `check` compares all apps with the live `state.json`, so the payload is only informational. The
  existing `concurrency` group queues a dispatch behind a running build.
- A failed dispatch **warns** and does not fail the release (the release is already public). The 6-hour cron stays as
  the backstop.
- This supersedes ADR 0020's "Pull, not push" and the "within 6 hours" lines of ADR 0021, ADR 0022 and
  `release-process.md`.

### The notice waits for the channel
- `ReleaseNoticeService` reads the **live `state.json` of the channel the build was installed from**:
  | Install | Detected by | State file |
  |---|---|---|
  | Flatpak | `FLATPAK_ID` set | `https://cheesesolutions.github.io/flatpak/state.json` |
  | Any other NoticeOnly build on Linux (deb, rpm, apt/dnf repo, distro tarball) | default | `https://cheesesolutions.github.io/packages/state.json` |
  | NoticeOnly on another OS (Homebrew, later) | — | GitHub `releases/latest`, as today |
- The notice shows only when that file lists the app with a tag newer than the running version. The release notes for
  the notice come from GitHub's `releases/tags/<tag>`. If the release notes cannot be fetched, the notice still
  shows, with a link to the release page.
- **When the app is not in the state file** (e.g. on hold, or not packaged in that channel yet), the service falls
  back to GitHub `releases/latest`. **When the state file cannot be read**, there is no notice (the check never
  throws; the next start retries).
- `UpdaterOptions` gets `ChannelStateUrl` (default from the detection above; an app MAY override it).
- MAY: the default "how to update" text names the channel's command (`flatpak update`, `sudo apt upgrade`,
  `sudo dnf upgrade`).

### Rollout
1. The user installs the release App on `packages`, `flatpak` and `cheesesolutions.github.io` (🔐).
2. Hub: `app-release.yml` dispatch step, `ReleaseNoticeService` + `UpdaterOptions` with tests, docs
   (`updater.md`, `release-process.md`, `release-app.md`, `linux-distribution.md`). One hub release.
3. PRs in `packages`, `flatpak` and the site: the `repository_dispatch` trigger (merges need the user's OK).
4. Renovate bumps the apps; the notice change reaches users with each app's next release.
5. Test with the next stable release of any app: all three runs start within minutes, and a Flatpak install shows
   the notice only after `flatpak/state.json` lists the new tag.

## Consequences
- A release reaches apt/dnf, Flatpak and the download site in minutes (the Flatpak build takes about 8 minutes)
  instead of up to 6 hours or more.
- A NoticeOnly install no longer shows a notice that its package manager cannot act on. If a channel stays broken,
  its users see no notice; a failing `publish` run is the signal, not user reports.
- The release App is installed on three more repos. Its Contents: write permission now covers them as well; it is on
  no bypass list, and those repos' `main` stays protected.
- The notice check now asks `cheesesolutions.github.io` (static Pages, no identifiers sent, no GitHub API rate limit)
  and, only when an update is shown, GitHub for its notes.
- Rejected: **Actions: write** on the App with `workflow_dispatch` (a new permission on every app repo, for the same
  result); **one cron per hour** (more Actions minutes, still unreliable); **hiding the notice for a fixed delay after
  the release** (guesses instead of checking); **keeping the notice but saying "may take a few hours"** (still
  confusing when a channel is broken).
