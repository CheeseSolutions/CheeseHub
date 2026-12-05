# Global op: dco-check
**Status:** done for CheeseGit and CheeseFM (2026-12-05); CheeseCAD when its repo exists.

**Goal:** every PR in every app repo is checked for a DCO sign-off (D18, ADR 0011).

## Exact change
- Copy `templates/.github/workflows/dco.yml` to `.github/workflows/dco.yml` in each app repo, unchanged.
- Where `main` is protected, add the required check `dco`, pinned to GitHub Actions (app id 15368).
- Org setting: require sign-off on web-based commits (once, org-wide).

## Verification per app
The PR that adds the file runs the `dco` check on itself, and it must pass. The script was also tested against
CheeseGit PRs: #13 and #5 pass, #1 (unsigned) fails.

## Rollout order
CheeseGit (pilot), then CheeseFM. CheeseCAD gets the file when its GitHub repo is created; RiffRind is on hold.

## Status
| App | Branch | Build | Tests | PR | Notes |
|---|---|---|---|---|---|
| CheeseGit | hub/dco-check | n/a (workflow only) | `dco` passed on the PR | https://github.com/CheeseSolutions/CheeseGit/pull/15 (merged) | `dco` required on `main` |
| CheeseFM | hub/dco-check | n/a | `dco` passed on the PR | https://github.com/CheeseSolutions/CheeseFM/pull/6 (merged) | no branch protection yet (waits for Vibe tests) |
| CheeseCAD | | | | | no GitHub repo yet |
| RiffRind | | | | | on hold |
