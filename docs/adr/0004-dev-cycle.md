# 0004 — Trunk-based, changelog fragments, nightly + manual stable
**Status:** Accepted (2026-12-04)

## Decision
- All work lands on `main` through PRs.
- User-visible changes add `changes/unreleased/*.md` fragments.
- A nightly prerelease (`X.Y.Z-nightly.YYYYMMDD`, Velopack channel `<rid>-nightly`) is built only if `main` changed since the last one. The last 14 are kept.
- Stable releases are started by hand. The version is computed from the fragment types and can be overridden.
- `CHANGELOG.md` uses the Keep a Changelog format and is generated.

## Consequences
- Fragments never conflict.
- AI agents write them as part of each change.
- The release notes double as the in-app "What's new".
