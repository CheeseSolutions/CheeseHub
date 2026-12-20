# 0028 — A publish that keeps failing retries, then opens an issue
**Status:** Accepted (2026-12-15)

## Context
Releases start the rebuilds of `packages`, `flatpak` and the download site (ADR 0026). When such a run failed on
2026-12-15, nobody was told (CheeseHub#6):
- GitHub notifies the user who triggered a run. A release triggers it as the release App, so no person is notified.
- The cron is the only retry. It is set to 6 hours, but its runs came 15 to 26 hours apart (2026-12-11 to 12-15).
  "Alert after N failed runs" would take days.

The user wants a notification when a publish fails **persistently**, not for every short outage.

## Decision
- **`publish-watch.yml`**, a reusable workflow in the hub. Each channel repo calls it from a small workflow of the same
  name, on `workflow_run` of `publish` on `main`.
- **Retry first.** After a failed run it waits 10 minutes and runs it again, then once more after 45 minutes (input
  `retry-after`). A retry repeats all jobs, because after a partial Flatpak publish (ADR 0027) only the last job failed.
- **Then notify.** If the last retry fails too, it opens an issue in that repo, labelled `publish-failure` and assigned to
  the maintainer (input `assignee`). GitHub notifies the assignee. The issue names the failed jobs and their errors.
- **One issue per repo.** A later failure adds a comment. The next successful run closes the issue.
- **One job does it all.** The waiting and the retries happen in the watching job, so nothing depends on a retry
  triggering the watcher again. When a newer publish run exists, the job stops: that run has its own watcher.
- It uses the repo's `GITHUB_TOKEN` (`actions: write`, `issues: write`, `checks: read`). No new secret or App permission.

## Consequences
- A lasting failure reaches the maintainer after about an hour, plus the time the runs take. Short outages repair
  themselves without a message.
- While a failure lasts, a runner waits for about an hour per failed run. The repos are public, so this costs nothing.
- **Not covered:** a publish that never starts (a lost dispatch, or a cron that GitHub disabled after 60 days without
  activity). Checking the channels after a release (CheeseHub#6) covers that for new releases.
- The issue depends on GitHub's own notification settings of the assignee.
- Rejected: **an issue on the first failure** (a message for every short outage); **a scheduled watchdog in the hub** (it
  has the same unreliable cron); **a mail or chat service** (another secret to keep).

## Amendment: nightlies too (2026-12-20)
CheeseBoard's nightlies failed every day from 2026-12-14 to 12-19 and nobody was told. The managed `nightly-watch.yml`
(`cheese sync`) calls the same workflow after every `nightly` run on `main` of an app:
- **One retry, after 30 minutes** (a retry builds every RID again, and the next nightly is a retry of its own: `main` stays
  due until a nightly is published).
- Its own label (`nightly-failure`) and title, through the new inputs `label` and `title`.
- **Not covered:** a nightly that never starts, a cancelled run, and the app's stable release run. A failed release is not
  retried by itself; whoever starts or merges it watches it.
