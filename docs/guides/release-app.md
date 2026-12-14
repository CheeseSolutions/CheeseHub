# The release GitHub App

Release workflows need a token whose PRs and pushes **trigger other workflows**. The workflow's own `GITHUB_TOKEN`
cannot do that: GitHub runs no workflow for a PR it opened, so a "Release vX.Y.Z" PR would never get its required
checks. The org's GitHub App **CheeseSolutions Release** gives a short-lived token instead ([ADR 0014](../adr/0014-release-tooling.md),
D24). It is no program and has no server: an identity with permissions, owned by the org.

## Settings (MUST match)
Create it under **CheeseSolutions → Settings → Developer settings → GitHub Apps → New GitHub App**:

| Field | Value |
|---|---|
| Name | `CheeseSolutions Release` |
| Homepage URL | `https://github.com/CheeseSolutions/CheeseHub` |
| Webhook | **Active: off** (no URL, no events) |
| Repository permissions | **Contents: Read and write**, **Pull requests: Read and write**, Metadata: Read (automatic) |
| Organization / account permissions | none |
| Where can it be installed | Only on this account |

Nothing else is needed: no callback URL, no user authorization, no events.

## Install
**Install App** → CheeseSolutions → **Only select repositories**: every app repo that releases (CheeseGit, CheeseFM,
CheeseCAD, RiffRind, CheeseBoard), plus **`packages`, `flatpak` and `cheesesolutions.github.io`**: a stable release sends
them a `repository_dispatch` to start their rebuilds (ADR 0026; the dispatch needs Contents: write on the target repo).
Add more as they need it (e.g. `homebrew-tap` once it exists). The hub does not need it.

## Secrets
1. On the App's **General** tab: note the **Client ID** (starts with `Iv`; not the numeric App ID: `create-github-app-token`
   v3 deprecated `app-id`). On its **Credentials** tab: **Key pairs** (not "Client secrets") → generate a key pair (a `.pem` file
   downloads, only once).
2. Org **Settings → Secrets and variables → Actions**:
   - Variable `RELEASE_APP_CLIENT_ID` = the Client ID.
   - Secret `RELEASE_APP_PRIVATE_KEY` = the whole `.pem` file.
   - Repository access for both: the same repos as the installation.
3. Delete the downloaded `.pem`. GitHub keeps only its public half; a lost key is replaced, not recovered.

Workflows get a token that lasts an hour:
```yaml
- uses: actions/create-github-app-token@v3
  id: app
  with:
    client-id: ${{ vars.RELEASE_APP_CLIENT_ID }}
    private-key: ${{ secrets.RELEASE_APP_PRIVATE_KEY }}
# then: GH_TOKEN: ${{ steps.app.outputs.token }}, or actions/checkout with token: ...
```

## Rules
- **MUST**: only the hub's reusable release workflows use the token, and only for what needs it (the release PR,
  the tag, cross-repo pushes and dispatches). Everything else uses `GITHUB_TOKEN`.
- **MUST NOT**: add the App to branch protection bypass lists. It opens PRs; it does not merge them.
- **SHOULD**: rotate the key yearly, or at once if it may have leaked: generate a new key, replace the secret, delete
  the old key on the App's page.
