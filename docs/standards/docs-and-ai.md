# Documentation and AI context

## Permanent vs transient (MUST)
| Folder | What goes here | Lifetime |
|---|---|---|
| `docs/` | architecture, ADRs, testing, release, performance, guides, screenshots | true at all times; updated together with the code |
| `work/` | plans, milestone status, hand-over notes, spikes, assessments | prune when done; move lasting conclusions into `docs/` |
| `CLAUDE.md` | short AI entry point (≤ ~150 lines) | permanent |

- **MUST NOT** put milestone status, logs or progress in `CLAUDE.md`. Link to `work/` instead.
- **MUST NOT** rely on agent or personal memory for project knowledge. Memory is only for facts about the user's own machine (local paths, installed tools).

## Required docs (R22)
- `README.md`: see [readme](readme.md).
- `docs/architecture.md`: layers, projects, dependency direction, key flows.
- `docs/development.md`: prerequisites **per OS** (SDK, native toolchains such as MSVC workload, CMake, vcpkg, FFmpeg, audio stacks), how to build, run, test and package locally, env vars, test profiles.
- `docs/testing.md`, `docs/release.md` (or links to the hub guides).
- `docs/adr/NNNN-title.md` for app-level decisions.

## CLAUDE.md template (MUST)
1. One-paragraph description and tech stack.
2. The line `@.claude/suite.md`, which imports the suite's rules for AI sessions (the managed `.claude/suite.md`: git
   and GitHub, the checks before pushing, CI, releases, what lives in the hub; ADR 0025). Do not repeat those rules.
3. Commands: build, test, run, publish, package, snapshot or screenshot.
4. A project map, one line per project.
5. App-specific rules and gotchas (e.g. "no allocation on the audio thread").
6. Doc index (docs/ + work/).

## AI workflow
See `docs/guides/ai-workflow.md`.
- App work happens in the app repo.
- Cross-repo work happens in the hub.
- Shared skills reach every app through the hub's Claude Code plugin marketplace (the managed `.claude/settings.json`).
- A session in an app finds the hub clone through `CHEESEHUB_REPO` (ADR 0025).
