# CheeseHub — guidance for AI sessions

CheeseHub is the hub repo of the **CheeseSolutions** suite (GitHub org `CheeseSolutions`). It holds suite-wide
standards, decisions, playbooks and shared packages (in `src/`: `CheeseSolutions.Sdk`, the `cheese` build tool, the runtime
packages and the app template).
It is **not** an app.

## Read first
1. `docs/standards/requirements.md`: the master list of MUST / SHOULD / MAY rules, each linking to a topic file.
2. `fleet.json`: every app, its repo, app id, status and sibling path.
3. `work/roadmap.md` (especially **Where we left off**) and `work/decisions.md`: the current phase, the next step and open decisions. **Never act on an open decision; ask.**

## Workspace layout
- App repos are cloned as **siblings** of this repo (`../CheeseGit`, `../CheeseCAD`, `../localfm`, `../fretbuzz`).
  `fleet.json` → `localPath` gives the exact folder.
- Suite-wide work starts here. Work on a single app should normally happen in that app's own repo.

## Where things go
- `docs/`: **permanent** knowledge (standards, ADRs, guides, app profiles). Keep it true; update it when reality changes.
- `work/`: **temporary** material (assessments, migration checklists, global-op logs, icon drafts, decisions in flight).
  Prune it when something is done; move lasting conclusions into `docs/`.
- Do not rely on personal or agent memory for anything about the suite. If it matters across machines or people, write
  it in this repo.

## Skills
`.claude/skills/`: `assess-app`, `migrate-app`, `scaffold-app`, `global-op`, `design-icon`, `write-changelog-fragment`.
Use them for those tasks rather than improvising.

## Waiting on CI
Use `tools/wait.sh` (run it in the background and wait for it to exit) instead of hand-written watch loops:
`tools/wait.sh pr CheeseGit#64 packages#8`, `tools/wait.sh run CheeseHub <run-id>`,
`tools/wait.sh workflow CheeseHub publish.yml v0.16.0`, `tools/wait.sh dispatch packages publish.yml` (starts a
`workflow_dispatch` run and waits for exactly that run; pass `--ref`/`-f key=value` after the file). After merging
a release PR, `tools/wait.sh workflow CheeseFM release.yml v0.5.1` works at once: it waits (up to 15 min) for the
tag the run creates. Never look a run up
yourself by start time (time zones) or with `gh run list --commit <short sha>` (it matches nothing): use `workflow` or
`dispatch`. It retries failed API calls, counts a PR without checks as
done after a grace period, reports a failed check at once (not after the rest), follows a PR to a new head commit,
and exits 0 (all passed), 1 (failed/cancelled), 3 (timeout), 4 (the workflow has no run for that commit: its
paths filter skipped it, e.g. a push of `work/` only; wait on the run of the last commit it covers). Before pushing app changes, also run the CI style check:
`dotnet format --verify-no-changes --severity warn`.

## Working style with the user
- Work **one step at a time**. After each step, report the result, then list the **options**, the **recommended next step** and **why**. Wait for the user's choice before starting the next step.
- Record every decision in `work/decisions.md` with its date. Keep `work/roadmap.md` → "Where we left off" current at the end of a session.

## Rules
- Never change an app repo without the user's approval for that step. Renames, relicensing, repo transfers and app-id
  changes **always** need explicit approval.
- Never push, publish packages or create releases unless asked. **Exception:** commits to this hub repo may be pushed to
  `CheeseSolutions/CheeseHub` `main` without asking, in every session (standing permission from the user, 2026-12-06).
  In app repos (and `packages`, `flatpak`, `site`): work on a feature branch; pushing it and opening a PR need no
  approval. Merging, tags, releases, release dispatches, pushes to `main` and settings changes always need the user's
  explicit approval, each time (ADR 0025). App sessions get the same rules from the managed `.claude/suite.md`.
- Commits use a DCO sign-off (`git commit -s`).
- New suite-level decisions become an ADR in `docs/adr/` (next free number; follow the format of the existing ones).
- Writing style for docs: concise and factual. Tag each rule MUST / SHOULD / MAY.
