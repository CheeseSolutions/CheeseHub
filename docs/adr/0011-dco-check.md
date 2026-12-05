# 0011 — DCO sign-off checked by our own workflow
**Status:** Accepted (2026-12-05)

## Context
ADR 0002 requires a DCO sign-off on every contribution, but nothing checked it. On 2026-12-05 three unsigned commits
were found on an old CheeseGit branch. With squash merges, the commit on `main` carries a sign-off only if the PR's
commits had one.

## Decision
- Every app repo has `.github/workflows/dco.yml`, a managed file copied from the hub's `templates/`. Its `dco` check
  fails a PR when a non-merge, non-bot commit has no `Signed-off-by:` line matching its author's or committer's email.
- Branch protection requires the `dco` check, pinned to GitHub Actions, like the CI checks.
- The org setting "Require contributors to sign off on web-based commits" is on.
- Rejected: the DCO GitHub App (a third-party app with access to every repo), a marketplace action (a supply-chain
  dependency for about 20 lines of shell), and a reusable hub workflow (not callable from public repos while the hub is
  private; reconsider once it is public).

## Consequences
- `global-op` (later `cheese sync`) keeps the file the same in every repo.
- Accepting the committer's sign-off lets a maintainer rebase and sign off commits authored under another address.
- Bot commits (Renovate, Dependabot) are not checked.
