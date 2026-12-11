# GitHub settings for an app repo

Apply these once per app repo (`gh` logged in as an org admin). They follow D14, D17, D18 and R29.
`dotnet cheese repo create|protect|check` (from 0.10.0, [cheese-tool.md](cheese-tool.md#repo-from-0100)) applies and
checks them; the commands below are what it runs.

**Private repos:** the org is on GitHub Free, which offers neither branch protection nor private vulnerability
reporting for private repos (HTTP 403 / 404). Apply those two when the repo goes public. Until then, check every
PR's checks by hand before merging.

## Repository
```sh
R=CheeseSolutions/<App>
# Squash merge only, delete head branches after merge (D14).
gh api -X PATCH repos/$R -F allow_squash_merge=true -F allow_merge_commit=false -F allow_rebase_merge=false \
  -F delete_branch_on_merge=true
# GitHub private vulnerability reporting, which SECURITY.md points to (R29).
gh api -X PUT repos/$R/private-vulnerability-reporting
# Secret scanning + push protection (free on public repos; blocks a pushed key), Dependabot alerts (Renovate's
# vulnerability PRs read them, ADR 0023). MUST on every public org repo; `cheese repo protect` sets them from 0.15.0.
gh api -X PATCH repos/$R -f 'security_and_analysis[secret_scanning][status]=enabled' \
  -f 'security_and_analysis[secret_scanning_push_protection][status]=enabled'
gh api -X PUT repos/$R/vulnerability-alerts
```
- The default branch is `main` from the start. Renaming later works (`gh api -X POST repos/$R/branches/master/rename
  -f new_name=main`), but the rename dropped the checks' app pinning: re-apply the protection below afterwards.
- Org-wide, once (already set): web-based commits require a sign-off (`gh api -X PATCH orgs/CheeseSolutions -F
  web_commit_signoff_required=true`).

## Branch protection on `main` (D17)
Every required check must run on **every** PR: no `paths` filter on the `pull_request` trigger. `dco` comes from the
managed `.github/workflows/dco.yml` (ADR 0011). The CI checks come from the hub's reusable `app-ci.yml`, called as job
`ci` (`docs/standards/ci.md`), so their names carry the `ci / ` prefix; list every `test` and `size` matrix entry the app
runs. 15368 is the GitHub Actions app, so no other app can report these checks.

```json
{
  "required_status_checks": {
    "strict": false,
    "checks": [
      {"context": "ci / checks", "app_id": 15368},
      {"context": "ci / test (ubuntu-22.04)", "app_id": 15368},
      {"context": "ci / test (windows-latest)", "app_id": 15368},
      {"context": "ci / size (ubuntu-22.04, linux-x64)", "app_id": 15368},
      {"context": "ci / size (windows-latest, win-x64)", "app_id": 15368},
      {"context": "dco", "app_id": 15368}
    ]
  },
  "enforce_admins": false,
  "required_pull_request_reviews": {"required_approving_review_count": 0, "dismiss_stale_reviews": false, "require_code_owner_reviews": false},
  "restrictions": null,
  "required_linear_history": true,
  "allow_force_pushes": false,
  "allow_deletions": false,
  "required_conversation_resolution": true
}
```

```sh
gh api -X PUT repos/$R/branches/main/protection --input protection.json
# Verify, including the pinning:
gh api repos/$R/branches/main/protection/required_status_checks --jq '[.checks[] | "\(.context) @\(.app_id)"]'
```

- Switching an app to `app-ci.yml` renames its checks: open the PR, wait until the new checks pass, then replace the
  list (`gh api -X PATCH repos/$R/branches/main/protection/required_status_checks --input checks.json`), so the
  old names never block it. Done for CheeseGit on 2026-12-07 (PR #30).
- Only maintainers merge: a maintainer is someone the owner grants write access. The org's default member permission
  stays `read`.
- `enforce_admins` is off, so admins can bypass in an emergency. This also means GitHub accepts an admin's merge with a
  red check: check that every check succeeded before merging (`gh pr view <n> --json statusCheckRollup`).
- A check that is newly required (such as `dco`) blocks every open PR that has not run it: add it after the PR that
  introduces the workflow is merged.

- Require every job that runs on a PR, including jobs others depend on (e.g. a reusable `ffmpeg / build`): when such
  a job fails, the jobs that need it are *skipped*, and GitHub counts a skipped required check as passing.
- Check the names against a real PR run (`gh pr view <n> --json statusCheckRollup --jq '[.statusCheckRollup[].name]'`):
  a required name that never runs blocks every PR.

Current sets:
- CheeseHub: no required checks or PRs (hub commits go straight to `main`); only linear history, no force-push, no deletion.
- CheeseGit: `ci / checks`, the 3 `ci / test (…)` jobs, the 3 `ci / size (…)` jobs and `dco` (since PR #30, 2026-12-07).
- CheeseCAD: `ci / checks`, `ci / test (ubuntu-22.04)`, `ci / test (windows-latest)`, `ci / size (ubuntu-22.04, linux-x64)`,
  `ci / size (windows-latest, win-x64)` and `dco` (since PR #15, 2026-12-08); `native (…)` jobs are not required.
- CheeseFM: `ci / checks`, the Ubuntu and Windows `ci / test (…)` and `ci / size (…)` jobs, `android / apk` and `dco`
  (since PR #21, 2026-12-08; the `screenshot (…)` jobs in `extra.yml` are not required).
- macOS jobs are **not required** (SHOULD stay so; decided 2026-12-11, P7): GitHub's hosted macOS arm64 runners often
  cancel jobs with "not acquired by Runner of type hosted even after multiple attempts" (a capacity notice), which would
  block merges for reasons outside the repo. The jobs still run on every PR; a red macOS job is looked at before merging,
  and a cancelled one is re-run when it matters (packaging or platform code).

## The organization
- Profile: description "Free, open-source desktop apps for Windows, macOS and Linux.", website
  `https://cheesesolutions.github.io` (`gh api -X PATCH orgs/CheeseSolutions -f description=… -f blog=…`).
- Profile README: `CheeseSolutions/.github` → `profile/README.md` (public; squash only). It lists every app that is
  not on hold with its icon and README tagline. **MUST** be updated when an app is added, renamed or put on hold.
- Each app repo's description is its README tagline and its homepage the download site (SHOULD).
- Pinned repos (web UI only, org page → Customize pins): the apps, then CheeseHub and the download site (SHOULD).
