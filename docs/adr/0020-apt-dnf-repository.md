# 0020 — Signed apt/dnf repository: `CheeseSolutions/packages`
**Status:** Accepted (2026-12-11)

## Context
ADR 0008 puts a self-hosted, signed apt/dnf repo sixth in the channel list. P6 brings it forward (step 3) because it
is entirely under our control. `docs/guides/linux-distribution.md` describes the layout and the signing. Four things
were still open: where the key lives, who triggers a rebuild, how much history to keep, and which tool builds it.

Measured on 2026-12-11, the newest stable `.deb` and `.rpm` files (x86_64 + aarch64) take about 90 MB for CheeseGit,
99 MB for CheeseFM and 308 MB for CheeseCAD, about 500 MB in all. A GitHub Pages site may be at most 1 GB, with a soft
bandwidth limit of 100 GB a month.

## Decision

### Repo and key (user, 2026-12-11)
- **`CheeseSolutions/packages`** is public. Pages is built by GitHub Actions and served at
  `https://cheesesolutions.github.io/packages/`, laid out as in `linux-distribution.md`. The repo holds only the
  workflow, its tool pin and a README with the install snippets. The site is never committed.
- **One signing key**: RSA 4096, user id `CheeseSolutions Packages` with no email, signing only, 2-year expiry that
  is **extended** (`gpg --quick-set-expire`) rather than rotated. RSA instead of ed25519 so that older rpm versions
  (RHEL 8) can verify it.
- The user generates it and keeps the offline backup. In GitHub it exists **only** as the repo secrets
  `PACKAGES_GPG_KEY` and `PACKAGES_GPG_PASSPHRASE` of `CheeseSolutions/packages`. No app repo and no org secret holds
  it. *(Changed by ADR 0021: org secrets limited to `packages` and `flatpak`.)*
- Created 2026-12-11: fingerprint **`CC65 8973 533D 3CE2 1527  2E79 A91F C809 7C2D 265C`**, expires 2028-12-10
  (extend before then). It replaced the first key (`33AC…DA29`), whose backup leaked the same day and which never
  signed anything; see `work/decisions.md`.

### Pull, not push
*(Changed by ADR 0026: a stable release now starts the rebuild through `repository_dispatch` with the release App; the cron is the backstop.)*
- The `packages` workflow runs **every 6 hours** and by hand (`workflow_dispatch`). It reads the app list from the
  hub's `fleet.json` (apps not `on-hold`) and the newest **stable** GitHub release of each. When that set of tags
  equals the one in the live site's `state.json`, it stops.
- Otherwise it rebuilds the whole site from the release assets. There is no state to keep, so there is no
  `gh-pages` branch and no history growth. It signs the site and deploys it with `actions/deploy-pages`.
- Cost: a stable release reaches apt/dnf up to 6 hours late (or at once by hand). In exchange the app release
  workflows need no key and no cross-repo token. Rejected: a push from each app's release (the key in every app repo,
  or the release App installed on `packages`).

### Contents
- Only the **newest stable version** of each app is kept, for each architecture (amd64/x86_64, arm64/aarch64). Older
  versions remain on GitHub Releases. This replaces the guide's N = 3, which would exceed 1 GB.
- apt: `apt-ftparchive` builds `Packages(.gz)` and `Release`, signed as `InRelease` and `Release.gpg`. Suite
  `stable`, component `main`.
- rpm: each package is signed with `rpmsign --addsign`, then `createrepo_c` is run and `repomd.xml.asc` is signed.
  The `.repo` file sets both `gpgcheck=1` and `repo_gpgcheck=1`.
- The public key is `cheesesolutions.asc`, and `state.json` holds the tags it was built from.

### Tool
- A new **`cheese packages build --out <dir>`** command in `CheeseSolutions.Build` (hub release) downloads the
  assets, lays out the pool and runs `apt-ftparchive`, `createrepo_c`, `rpmsign` and `gpg`, the same way
  `cheese package` runs `vpk` and `nfpm`. It also has `--check-only`, which exits 0 when the live site is current.
- `packages` pins the tool in `dotnet-tools.json`. Renovate bumps it like any app (ADR 0010).

### Verification
After each deploy, the same workflow installs every app from the live site in `debian:stable`, `ubuntu:latest` and
`fedora:latest` containers (x86_64) with signature checks on, and runs `<app> --version` (or checks that the binary
exists). A failure fails the run. The first green run is P6's apt/dnf install test.

## Consequences
- `linux-distribution.md` changes: retention, pull model, Actions-built Pages. `release-process.md` changes: apt/dnf
  is no longer a step in the app release.
- The size budget is about 1 GB for the newest version of every app. Before it is reached, or the 100 GB/month
  bandwidth, options are to drop arm64 rpm/deb from Pages, or to move the pool to Cloudflare R2 (free egress) or
  Cloudsmith's open-source plan and keep the metadata and key as they are.
- A compromise of the `packages` repo (its secrets or its workflow) lets someone sign packages for every app.
  Mitigations: branch protection on `main`, workflow changes by PR only, and secrets used only in the deploy job.
- If the key leaks, it is revoked, a new key is published and the change is announced in every app's release notes.
  Users have to fetch the new key, as the guide's snippets show.
