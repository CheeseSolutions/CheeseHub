# Versioning, changelog and development cycle

## Versions (MUST)
- **SemVer** `MAJOR.MINOR.PATCH`, with tags `v<version>`. Before 1.0, MINOR may break.
- The version comes **only** from the release tooling (`-p:Version=`). Source code has no hard-coded version strings: read the assembly informational version, as RiffRind's host strings will.
- Nightly builds are `X.Y.Z-nightly.YYYYMMDD`, where `X.Y.Z` is the next version computed from pending fragments.

## Changelog fragments (MUST)
- **MUST**: `changes/unreleased/.gitkeep` exists (empty). git stores no empty folders, so without it the release commit,
  which consumes every fragment, removes `changes/` and `cheese doctor` fails R26 (seen in CheeseGit's first release,
  2026-12-08). It is a hub-managed file: `cheese sync` writes it, `cheese doctor` reports it missing, and
  `cheese changes release` puts it back if it is gone.
- Every user-visible change adds a file `changes/unreleased/<short-slug>.md`:
  ```markdown
  ---
  type: added        # added | changed | fixed | removed | deprecated | security
  breaking: false    # optional
  ---
  Diff view can now expand hidden context lines.

  Optional longer detail for the release notes.
  ```
- The first body line is the user-facing entry: present tense, no trailing period needed, no internal jargon. Purely internal changes (refactors, CI) need no fragment. Label such PRs `no-changelog`.
- At release, `cheese changes release` does the following ([ADR 0014](../adr/0014-release-tooling.md)):
  1. Works out the bump from the latest stable tag `vX.Y.Z`: `breaking` → MAJOR (MINOR before 1.0); `added`, `changed`, `removed`, `deprecated` → MINOR; otherwise (`fixed`, `security`) PATCH. A version given by hand must be above the latest release.
  2. Prepends a section to `CHANGELOG.md` in Keep a Changelog format.
  3. Deletes the consumed fragments (and keeps `changes/unreleased/.gitkeep`).

  `cheese changes notes` then prints that section: the GitHub release body and the Velopack release notes, which become the in-app "What's new". The commit reaches `main` as a release PR (see `docs/guides/release-process.md`).
- **MUST**: CI runs `cheese changes check`, which fails a PR that changes `src/` without adding a fragment, unless it has the `no-changelog` label.

## Cycle (MUST)
- **Trunk-based.** All work lands on `main` through PRs. `main` is protected: PR required, CI green, linear history. **MUST**: every check that branch protection requires runs on **every** PR (no `paths` filter on the `pull_request` trigger), otherwise docs-only PRs can never merge. **MUST**: only maintainers can merge; a maintainer is someone the owner grants write access, and the org's default member permission stays `read`. The exact settings: [repo-settings guide](../guides/repo-settings.md). **MUST**: repos allow **squash merge only** (merge commits and rebase merges off), and head branches are **deleted automatically** after merge.
- **Nightly**: runs on a schedule at 02:17 UTC and only if `main` has commits since the last nightly tag. It publishes a GitHub prerelease on the Velopack channel `<rid>-nightly` and keeps the latest 14 nightlies.
- **Stable**: started by hand (`workflow_dispatch`) with the computed version, which the person releasing can override. It opens a release PR; merging it releases.
- **Hotfix**: fix on `main` and release a PATCH. Release branches are not used unless an ADR introduces them.
