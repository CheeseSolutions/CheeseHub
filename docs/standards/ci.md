# CI and build tooling

## Principle
All build, package and release logic lives in C#: the `cheese` dotnet tool, published from the hub and pinned per repo in `dotnet-tools.json`. Anything CI can do, a developer can do locally on any OS with the .NET SDK. CI YAML is a thin wrapper, which keeps vendor lock-in low.

## Workflows per app (SHOULD; managed by `cheese sync` once available)
| File | Trigger | Does |
|---|---|---|
| `ci.yml` | PR, push to `main`, manual | `uses: CheeseSolutions/CheeseHub/.github/workflows/app-ci.yml@v<hub version>` → format check, build, test (Linux/Windows/macOS), AOT publish + size check, doctor, fragment check |
| `nightly.yml` | cron 02:00 UTC, manual | `app-nightly.yml@v<hub version>` → skip if no changes, else build all RIDs → prerelease |
| `dco.yml` | PR | Every commit has a DCO sign-off by its author or committer ([ADR 0011](../adr/0011-dco-check.md)); copied from `templates/`, required in branch protection |
| `release.yml` | manual (`workflow_dispatch`, version input optional) | `app-release.yml@v<hub version>` → changelog, build all RIDs, sign, release, manifests (winget/Flathub/AUR/Homebrew/apt/dnf) |

- Reusable workflows are referenced by the **hub release tag** (`@v0.3.0`), in lockstep with the SDK in `global.json` and the tool in `dotnet-tools.json`; one bump PR moves all three. Renovate opens it ([ADR 0014](../adr/0014-release-tooling.md)).
- Secrets are org-level (signing, `WINGET_TOKEN`, repo GPG key) and passed with `secrets: inherit`.
- Every job sets a timeout. Concurrency cancels superseded PR runs.
- Native prerequisites run as `cheese.json` `prebuild` hooks, cached by input hash.

## Until the shared tooling exists
- Apps keep their current workflows.
- New apps copy CheeseGit's `release.yml` pattern: check → per-RID build matrix → publish.
- Everything converges in P3.

## Hub CI
- Builds and tests every hub package on all three OSes (`.github/workflows/ci.yml`), and builds a smoke app against the packed SDK (`tools/sdk-smoke.sh`).
- Template smoke test: `dotnet new cheese-app` → build → test → `cheese doctor`.
- Packages are published to nuget.org by trusted publishing (`publish.yml`, no stored API key) when a `v*` tag is pushed. The `CheeseSolutions.*` prefix is reserved later, once there are several packages.
