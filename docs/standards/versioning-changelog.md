# Versioning, changelog and development cycle

## Versions (MUST)
- **SemVer** `MAJOR.MINOR.PATCH`, with tags `v<version>`. Before 1.0, MINOR may break.
- The version comes **only** from the release tooling (`-p:Version=`). Source code has no hard-coded version strings: read the assembly informational version, as RiffRind's host strings will.
- Nightly builds are `X.Y.Z-nightly.YYYYMMDD`, where `X.Y.Z` is the next version computed from pending fragments.

## Changelog fragments (MUST)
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
- CI fails a PR that changes `src/` without a fragment or the `no-changelog` label (once the `cheese` tool exists).
- At release, `cheese changes release` does the following:
  1. Works out the bump: breaking → MAJOR (MINOR before 1.0), added → MINOR, otherwise PATCH.
  2. Prepends a section to `CHANGELOG.md` in Keep a Changelog format.
  3. Produces the GitHub release body and the Velopack release notes, which become the in-app "What's new".
  4. Deletes the consumed fragments.
- Until the tool exists, the same steps are done by hand (see `docs/guides/release-process.md`).

## Cycle (MUST)
- **Trunk-based.** All work lands on `main` through PRs. `main` is protected: PR required, CI green, linear history. **MUST**: every check that branch protection requires runs on **every** PR (no `paths` filter on the `pull_request` trigger), otherwise docs-only PRs can never merge. **MUST**: only maintainers can merge; a maintainer is someone the owner grants write access, and the org's default member permission stays `read`. The exact settings: [repo-settings guide](../guides/repo-settings.md). **MUST**: repos allow **squash merge only** (merge commits and rebase merges off), and head branches are **deleted automatically** after merge.
- **Nightly**: runs on a schedule at 02:00 UTC and only if `main` has commits since the last nightly tag. It publishes a GitHub prerelease on the Velopack channel `<rid>-nightly` and keeps the latest 14 nightlies.
- **Stable**: started by hand (`workflow_dispatch`) with the computed version, which the person releasing can override.
- **Hotfix**: fix on `main` and release a PATCH. Release branches are not used unless an ADR introduces them.
