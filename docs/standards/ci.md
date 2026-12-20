# CI and build tooling

## Principle
All build, package and release logic lives in C#: the `cheese` dotnet tool, published from the hub and pinned per repo in `dotnet-tools.json`. Anything CI can do, a developer can do locally on any OS with the .NET SDK. CI YAML is a thin wrapper, which keeps vendor lock-in low.

## Workflows per app (SHOULD; `nightly.yml`, `nightly-watch.yml`, `changelog-label.yml` and `dco.yml` are managed by `cheese sync`)
| File | Trigger | Does |
|---|---|---|
| `ci.yml` | PR (`opened`/`synchronize`/`reopened`; **no label events**), push to `main`, manual | `uses: CheeseSolutions/CheeseHub/.github/workflows/app-ci.yml@v<hub version>` → jobs `checks` (format, `cheese doctor --strict`, fragment check on PRs), `test` (Linux/Windows/macOS, the app's `test-suites`, one project per line with its minimum test count, then any `test-command`; `xvfb: true` for UI tests needing a display), `size` (`cheese publish` per RID) |
| `nightly.yml` | cron 02:17 UTC (off the hour: GitHub drops top-of-the-hour schedules under load), manual | `app-release.yml@v<hub version>` with `nightly: true` → `cheese nightly`; if due: build all RIDs → prerelease, prune to 14. Managed by `cheese sync` |
| `nightly-watch.yml` | every finished `nightly` run on `main` | Managed (`cheese sync`). `publish-watch.yml@v<hub version>`: retries a failed nightly once after 30 minutes, then opens an issue (`nightly-failure`) assigned to the maintainer; the next successful nightly closes it ([ADR 0028](../adr/0028-publish-failure-notification.md)) |
| `release.yml` | manual (`version`, `dry_run`) and push to `main` on `CHANGELOG.md` | `app-release.yml@v<hub version>` → manual: the release PR (or a dry run); the merged PR: build all RIDs, tag, GitHub release, manifests, winget |
| `changelog-label.yml` | PR `labeled`/`unlabeled` | Managed (`cheese sync`). When `no-changelog` is added or removed, reruns the head commit's latest `ci` run (the fragment check reads the PR's labels when it runs). `ci.yml` MUST NOT listen to label events: a skipped run for another label (Renovate's `dependencies`) becomes the commit's newest `ci` run and GitHub then waits for required checks it never reports (CheeseCAD#53). Doctor: `ci-label-events` |
| `dco.yml` | PR | Every commit has a DCO sign-off by its author or committer ([ADR 0011](../adr/0011-dco-check.md)); copied from `templates/`, required in branch protection |

- `app-release.yml` builds the RIDs of `cheese.json` `rids` (the six standard ones when it has none), each on its runner (linux-arm64: `ubuntu-22.04-arm`, win-arm64: `windows-11-arm`, osx-x64: `macos-15-intel`); `build-matrix` overrides it.
- Branch protection names the reusable jobs `<caller job> / <job>`, e.g. `ci / test (ubuntu-22.04)`, `ci / size (ubuntu-22.04, linux-x64)`, `ci / checks`.
- The release PR is opened with the org's release GitHub App ([release-app.md](../guides/release-app.md)); everything else uses `GITHUB_TOKEN`.
- Reusable workflows are referenced by the **hub release tag** (`@v<hub version>`), in lockstep with the SDK in `global.json` and the tool in `dotnet-tools.json`; one bump PR moves all three. Renovate opens it ([ADR 0014](../adr/0014-release-tooling.md)).
- Secrets are org-level (signing, `WINGET_TOKEN`, repo GPG key) and passed with `secrets: inherit`.
- Every job sets a timeout. Concurrency cancels superseded PR runs.
- Build-time telemetry of dependencies is off in CI (MUST): the reusable workflows and the hub's own set
  `AVALONIA_TELEMETRY_OPTOUT=1` (Avalonia.BuildServices reports every build of an Avalonia project: machine id, OS,
  hardware class, IDE, CI, AI agent). The suite has no Avalonia licence key, which keeps the opt-out free. On their own
  machines contributors decide (MAY: set the same variable). Shipped apps never contain it (R19 is unaffected).
- Native prerequisites (MUST, when an app has native code): a local composite action `.github/actions/cheese-native/action.yml` with an input `rid`. Every hub job that builds (test, size, release build) runs it before `dotnet`; the action caches its own outputs (e.g. `actions/cache` keyed on its build scripts). Design: ADR 0015.
  - A native build that takes longer than the hub's 60-minute jobs (SHOULD): a workflow of the app's own (CheeseCAD's
    `native.yml`) runs the action for every RID with a long `timeout-minutes` whenever the native inputs change, on
    PRs and on `main`, to fill the cache. Its `concurrency` MUST NOT cancel a run in progress (on a PR every push matches
    a `paths` filter, which looks at the whole PR). A cache saved on a PR branch is not visible to `main` or other
    branches: after the merge, `main` builds once more before a release or nightly can restore it.

## Hub CI
- Builds and tests every hub package on all three OSes (`.github/workflows/ci.yml`), and builds a smoke app against the packed SDK (`tools/sdk-smoke.sh`).
- Template smoke test: `dotnet new cheese-app` → build → test → `cheese doctor`.
- Packages are published to nuget.org by trusted publishing (`publish.yml`, no stored API key) when a `v*` tag is pushed. The `CheeseSolutions.*` ID prefix is not reserved on nuget.org yet (SHOULD: reserve it).
