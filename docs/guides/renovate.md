# Renovate

Renovate opens the bump PRs for everything a repo pins ([ADR 0010](../adr/0010-consistency-mechanism.md),
[ADR 0023](../adr/0023-renovate-and-fleet.md)). It is **self-hosted**: the hub workflow
`.github/workflows/renovate.yml` runs it every hour (and on demand) as the GitHub App **CheeseSolutions Renovate**.

## Files
| File | What it is |
|---|---|
| `renovate/default.json` | Shared preset: groups (`CheeseHub` lockstep at any time; `publish.yml` starts Renovate once nuget.org lists a hub release, Avalonia, test stack, Velopack), Mondays before 6 am for the rest, labels `dependencies` + `no-changelog`, Dependency Dashboard, .NET SDK majors off, xunit.v3 majors off until Avalonia.Headless.XUnit moves |
| `renovate/app.json` | App preset: the shared preset plus `dotnet tool restore`, `dotnet cheese sync`, `dotnet cheese readme` in every hub bump PR |
| `renovate/config.js` | Global (self-hosted) settings: autodiscover `CheeseSolutions/*` with a `renovate.json` only, no onboarding, commits through the API, the allowed commands |
| `renovate.json` (hub) | The hub's own config; also bumps the Renovate version the workflow runs |

## Opting a repo in (MUST: by a PR)
- App repo: `renovate.json` = `{ "extends": ["github>CheeseSolutions/CheeseHub//renovate/app.json"] }`
- Any other org repo: `{ "extends": ["github>CheeseSolutions/CheeseHub//renovate/default.json"] }`
- Add the repo to the App's installation (below). The next hourly run picks it up; the Dependency Dashboard issue
  appears in the repo.
- Every app repo opts in (RiffRind since 2026-12-13); the `winget-pkgs` fork never opts in.

## Merging (MUST)
Renovate PRs are ordinary PRs: CI green, then the user's explicit OK per merge. Nothing automerges (decision
2026-12-11). A hub bump comes as one PR named "Update CheeseHub" with the SDK, the tool, the workflow refs and the
synced files; `cheese doctor` (`hub-lockstep`) warns if they ever disagree.

## The GitHub App (one-time, by an org owner 🔐)
Create it under **CheeseSolutions → Settings → Developer settings → GitHub Apps → New GitHub App**:

| Field | Value |
|---|---|
| Name | `CheeseSolutions Renovate` |
| Homepage URL | `https://github.com/CheeseSolutions/CheeseHub` |
| Webhook | **Active: off** |
| Repository permissions | **Contents**, **Pull requests**, **Issues**, **Workflows**, **Commit statuses**: Read and write; **Checks**, **Dependabot alerts**: Read-only; Metadata: Read (automatic) |
| Organization / account permissions | none |
| Where can it be installed | Only on this account |

Then:
1. **Install App** → CheeseSolutions → **Only select repositories**: the repos that opt in (start with CheeseHub).
2. On the App's **General** tab: copy the **Client ID** (starts with `Iv`). On its **Credentials** tab: **Key pairs** (not "Client secrets") →
   generate a key pair (a `.pem` downloads; GitHub shows it only once).
3. **CheeseHub** → Settings → Secrets and variables → Actions (repository level, not org):
   - Variable `RENOVATE_APP_CLIENT_ID` = the Client ID.
   - Secret `RENOVATE_APP_PRIVATE_KEY` = the whole `.pem` file. Set it from the file, not by pasting (a paste that
     loses the `BEGIN`/`END` lines or line breaks fails with `Invalid keyData`):
     `gh secret set RENOVATE_APP_PRIVATE_KEY -R CheeseSolutions/CheeseHub < ~/Downloads/<file>.pem`.
4. Delete the downloaded `.pem`.

Until both exist the workflow only logs a warning.

Renovate writes commit statuses on its branches (e.g. `renovate/stability-days`). With
statuses read-only, GitHub answers 403 `integration-unauthorized` and Renovate aborts the repo with the misleading
"Repository has changed during renovation".

## Running it
- `gh workflow run renovate.yml -R CheeseSolutions/CheeseHub` (inputs: `log_level`, `dry_run`).
- The Dependency Dashboard issue in each repo lists pending, waiting and rate-limited updates; ticking a box there
  asks for that PR on the next run.
