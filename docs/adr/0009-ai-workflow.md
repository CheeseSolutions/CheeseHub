# 0009 — AI workflow
**Status:** Accepted (2026-12-04)

## Decision
- Work on a single app happens in that app's repo, guided by its short CLAUDE.md.
- Cross-repo work happens in the hub, with app repos as sibling folders (`fleet.json` `localPath`).
- Shared skills and standards reach app sessions through the hub's Claude Code plugin marketplace, enabled in each app's committed `.claude/settings.json`.
- Permanent docs go in `docs/` and transient ones in `work/`. Nothing about the project relies on memory.

## Consequences
- The hub must publish `.claude-plugin/marketplace.json` (P1/P2).
- Skills must work in a fresh session with no prior context.
