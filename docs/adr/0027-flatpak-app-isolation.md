# 0027 — One app's failed Flatpak build no longer blocks the others
**Status:** Accepted (2026-12-15)

## Context
CheeseCAD 0.7.0 was released on 2026-12-15, but the Flatpak repo stayed on 0.6.0 (CheeseHub#6). CheeseGit's template
downloads git from a mirror that had started to return 404. `cheese flatpak build` builds every app from scratch and
stops at the first failure, so nothing was published, although CheeseGit itself had no new release.

Two more weaknesses in the same code:
- An app counts as published at its newest release when `publish` runs, not at the version `build` built. A release
  between the two jobs would be listed in `state.json` without being in the repo.
- Unchanged apps get a new commit on every rebuild, which clients see as an update.

## Decision

### Build only what changed
- `cheese flatpak build` reads the live `state.json` and builds only the apps whose newest stable release differs from
  it. `--all` builds every app; the workflow's `force` input sets it.
- A failed app does not stop the others. `build` writes `cheese-build.json` into the OSTree repo folder: the
  architecture, the tag of each app it built, and the apps that failed. It exits 0 if at least one app was built, and
  1 if every attempted app failed.

### Publish new builds next to the live ones
- `cheese flatpak publish` takes an app's new build only when **every** architecture built it at the same tag, so the
  architectures never differ in version.
- Every other app that is live keeps its published build: its refs are pulled from the live repo
  (`ostree pull --mirror --depth=0`), verified against the suite key. They keep their commit and signature.
- A live app that is still in the fleet is also kept when its release or template cannot be read (a GitHub error looks
  the same as "no release"). To take an app down, remove it from the fleet or put it on hold.
- An app that failed and was never published is left out. An app that is no longer in the fleet, or is on hold, is
  dropped, as today.
- `state.json`, the `.flatpakref` files and the index page list the version that is **in the repo**. A failed app keeps
  its old tag there, so the next run tries it again and the update notice (ADR 0026) stays silent.
- If a live build that must be kept cannot be pulled, or the live `state.json` cannot be read while an app has no new build,
  `publish` fails and the live site stays as it is. It never
  publishes a repo that lost an app.

### The run still fails
- `publish --failures <file>` writes one line per app that stayed behind (empty when there is none). After the deploy
  and verify jobs, a last job in the workflow fails the run when the file is not empty.

### Rollout
1. Hub: `FlatpakCommand`, tests, docs. One hub release.
2. `CheeseSolutions/flatpak`: the pin and the workflow change in one PR.
3. Test with a forced run, then with a run where one app's source address is broken on purpose (on a branch, without
   deploying).

## Consequences
- A release needs only its own app to build. Runs get shorter, and users are not offered updates without a change.
- **A template change alone no longer reaches users with the next release of another app.** It needs the app's own
  release or a manual run with `force`. The same goes for changes in bundled third-party sources.
- The live repo becomes an input of the next one. It is signature-checked, and a `force` run still rebuilds everything
  from the releases.
- An app that keeps failing is retried on every scheduled run, and each of those runs fails.
- Not covered here: opening an issue on failure, checking the channels after a release, and a doctor check for
  third-party downloads without a mirror (CheeseHub#6). The apt/dnf repo repackages nothing, so it is left as it is.
- Rejected: **rebuild everything and fall back to the live build only on failure** (smaller change, but keeps the long
  runs and the empty updates); **one workflow run per app** (parallel deploys of one Pages site would overwrite each
  other).
