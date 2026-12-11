# Global op: ci-label-race

- **Goal:** a PR that gets labels as it opens (Renovate) must not be blocked by a cancelled CI run (CheeseGit #58).
- **Exact change** (`.github/workflows/ci.yml` of each app and the template): label events (`labeled`, `unlabeled`) get
  their own concurrency group (`…-<run_id>`), so they never cancel or get cancelled; the `ci` job runs on a label
  event only for `no-changelog`, the one label that changes what CI does.
- **How:** the first `cheese fleet` op. `fleet run -- python3 -I <edit script>` edited all three apps; `fleet pr`
  opened the PRs (one command, all three). Template: hub commit, ships in 0.14.0.
- **Verification:** PR CI green; the next Renovate PR (labels on open) shows the label runs skipped and is mergeable
  without a re-run.
- **Rollout:** all three apps at once (a CI-only edit, same in each).

| App | Branch | PR | Notes |
|---|---|---|---|
| CheeseGit | `hub/ci-label-race` | CheeseGit#60 | CI pending |
| CheeseFM | `hub/ci-label-race` | CheeseFM#46 | CI pending |
| CheeseCAD | `hub/ci-label-race` | CheeseCAD#41 | CI pending |
