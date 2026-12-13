---
name: write-changelog-fragment
description: Write a changelog fragment (changes/unreleased/<slug>.md) for a user-visible change in any CheeseHub app. Use whenever a change you made affects users (feature, fix, behaviour, removal, security, deprecation), before committing/opening a PR, or when asked to "add a changelog entry".
---

# Write a changelog fragment

Every PR with a user-visible change adds **one file per change** to `changes/unreleased/`. At release, `dotnet cheese changes release` collates the fragments into `CHANGELOG.md` (Keep a Changelog), the GitHub release body and the in-app "What's new". It then deletes them; `changes/unreleased/.gitkeep` stays (never delete it).

Purely internal changes (refactors, CI, tests, docs for developers) need no fragment.

## Steps
1. If the repo pins `cheesesolutions.build` in `dotnet-tools.json` (every suite app does), run `dotnet cheese changes add --type fixed --summary "..."` (`--slug`, `--breaking` optional), then add detail paragraphs to the file it prints. **Otherwise** (a repo without the tool) write the file by hand as below. `dotnet cheese changes preview` shows how the entries will read.
2. Name the file `changes/unreleased/<short-kebab-slug>.md` (e.g. `diff-wrap-long-lines.md`). The slug must be unique, so add the PR number if it collides.
3. Content:

```markdown
---
type: fixed            # added | changed | fixed | removed | security | deprecated
breaking: false        # optional; true forces a major bump (minor while < 1.0)
---
Long lines in the diff view now wrap instead of being cut off.

Optional detail paragraph(s): migration notes, how to turn the new behaviour off, etc.
```

## Writing rules
- The first line is for **users**, not developers. Use the present tense (`docs/standards/versioning-changelog.md`), keep it to one sentence, and leave out class names, PR jargon and "refactor".
- Describe the effect, not the implementation: say "Opening large repositories is ~3× faster", not "Cache commit graph in GraphIndex".
- Pick one type per fragment. If a PR does two user-visible things, write two fragments.
- Use `security` for vulnerability fixes. Name the CVE if there is one.

## Version bump derived at release
- **Major:** any `breaking: true` (minor while the version is below 1.0).
- **Minor:** any `added`, `changed`, `removed` or `deprecated`.
- **Patch:** otherwise (only `fixed` or `security`).
