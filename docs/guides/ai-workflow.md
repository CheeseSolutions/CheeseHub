# AI-driven development

AI sessions (Claude Code) work in one of two modes. Both rely on files committed to git, so they work the same on any machine and for any contributor. Nothing important lives in per-user memory.

## App sessions: open the app repo
Use this for features, fixes and refactors inside one app.
- The app's **`CLAUDE.md`** is short and permanent. It covers:
  - what the app is
  - build/run/test commands
  - the project map
  - app-specific rules (e.g. "no allocations on the audio thread")
  - a link to the suite standards
- Hub standards and skills come in through the **CheeseHub Claude Code plugin**. The app repo commits `.claude/settings.json`:
  ```json
  {
    "extraKnownMarketplaces": {
      "cheesesolutions": { "source": { "source": "github", "repo": "CheeseSolutions/CheeseHub" } }
    },
    "enabledPlugins": { "cheesehub@cheesesolutions": true }
  }
  ```
  Claude Code then offers to install the marketplace on first open.
  Each collaborator still installs the plugin once per clone: `claude plugin install cheesehub@cheesesolutions --scope project` (or `/plugin install cheesehub --marketplace CheeseSolutions/CheeseHub`). The marketplace settings apply only once the folder is trusted.
- The hub carries `.claude-plugin/marketplace.json`, which lists the `cheesehub` plugin. The plugin bundles:
  - the skills (`write-changelog-fragment`, `design-icon`, `migrate-app`, …)
  - a standards-lookup skill that pulls the relevant `docs/standards/*.md` from the hub at the pinned version
- App-local skills (e.g. LocalFM's `ui-review`) stay in the app's `.claude/skills/`.

## Hub sessions: open CheeseHub
Use this for cross-repo work: assessments, migrations, global ops, scaffolding, standards changes.
- App repos are **siblings** of the hub:
  ```
  <workspace>/CheeseHub
  <workspace>/CheeseGit
  <workspace>/CheeseCAD
  <workspace>/...        # names from fleet.json
  ```
  `dotnet run --project src/CheeseSolutions.Build -- fleet clone`, run in the hub, creates them. **Fallback:** `gh repo clone CheeseSolutions/<repo> ../<repo>` for each `fleet.json` entry.
- `fleet.json` is the source of truth for which apps exist, their repo names, app ids and status.
- Skills live in `.claude/skills/`: `assess-app`, `migrate-app`, `scaffold-app`, `global-op`, `design-icon`, `write-changelog-fragment`.
- The hub never edits an app's `main` directly. Every change goes on a `hub/<slug>` branch and becomes a PR; merging it needs the user's approval.

## Documentation split (every repo)
| Location | Holds | Lifetime |
|---|---|---|
| `CLAUDE.md` | Commands, map, rules | Permanent; keep it under ~200 lines |
| `docs/` | Architecture, ADRs, standards (hub), guides, platform build notes | Permanent; update when behaviour changes |
| `work/` | Plans, assessments, migration checklists, milestone status, hand-over notes, global-op tracking | Transient; prune freely after it is done |
| `changes/unreleased/` | Changelog fragments | Until the next release |

If a fact will still be true in six months, it goes in `docs/`; if it is about "where we are now", it goes in `work/`. FretBuzz's 74 KB CLAUDE.md is the counter-example: split it this way.

## Memory
Do not rely on Claude's per-user memory for project knowledge. Anything another session or device needs goes in the repo. Memory is only for facts specific to one user's machine: local paths, installed toolchains, personal preferences.

## Conventions for AI-made changes
- One PR per logical item, with the build and tests run before committing.
- A changelog fragment for every user-visible change.
- Pushing a feature branch and opening a PR need no approval. Ask the user before merging, tags, releases, release
  dispatches, pushes to `main`, settings changes, renames, relicensing, repo transfers and app id changes (ADR 0025).
- In an app, the managed `.claude/suite.md` (imported by its `CLAUDE.md`) carries these rules; the hub clone is found
  through `CHEESEHUB_REPO`.
- Visual changes are checked with the app's headless snapshot mode, not desktop screenshots.
