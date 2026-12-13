# 0025 — One managed set of AI instructions for every app
**Status:** Accepted (2026-12-13)

## Context
Every app repo has its own `CLAUDE.md`, written during its migration. They drifted apart: CheeseGit's never mentioned
the DCO sign-off and said "never push", RiffRind's still described milestone branches, and none said which GitHub
actions an AI session may take on its own. A session in CheeseGit opened a PR without a signed-off commit (user,
2026-12-13). The suite's flow (feature branches, DCO, fragments, the CI checks, `wait.sh`, the release PR, managed
files and decisions in the hub) was written down only in the hub, which an app session does not read.

The user decided (2026-12-13, `work/decisions.md`): in an app repo an AI session works on a feature branch and may
push it and open a PR on its own; merging needs the user's explicit approval.

## Decision
- **`.claude/suite.md`** is a managed file (`templates/.claude/suite.md`, R24): the suite's rules for an AI session
  in an app (git and GitHub, the checks before pushing, CI and releases, what lives in the hub). Each app's
  `CLAUDE.md` imports it with the line `@.claude/suite.md` and keeps only what is specific to the app.
- **Finding the hub:** a local CheeseHub clone is required; its path is the environment variable `CHEESEHUB_REPO`, set
  once by the user. A session never assumes a layout such as `../CheeseHub`; with the variable unset it asks.
- **`.claude/settings.json`** is a managed file too: it enables the hub's `cheesehub` plugin (the skills) in every app.
- **Permissions in app repos:** an AI session MAY push feature branches and open PRs without asking. It MUST NOT merge,
  tag, release, dispatch a release workflow, push `main` or change repo settings without the user's explicit approval
  for that action, each time. This replaces the hub rule that each app push or PR needed approval.
- `cheese doctor` reports `claude-suite-import` (R24) when an app's `CLAUDE.md` does not import `.claude/suite.md`.

## Consequences
- A rule change is one edit in the hub, a hub release and `cheese sync` in each app (Renovate's "Update CheeseHub" PRs
  show the doctor findings).
- App-specific Claude settings go in `.claude/settings.local.json` (not committed) or into the hub's copy.
