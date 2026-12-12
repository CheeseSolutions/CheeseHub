# Global op: docs-tidy

- **Goal:** the audit's (2026-12-11 §2) remaining "nice to have" items.
- **Exact change:** CheeseGit and CheeseCAD move `docs/roadmap.md`/`docs/ROADMAP.md` to `work/roadmap.md`
  (docs-and-ai.md: plans and status are transient); CheeseCAD renames `docs/ARCHITECTURE.md` to `architecture.md`
  and drops `cheese.json` `rids` (= the default). Links updated; doctor clean. CheeseFM has neither.
- **Hub:** repo-layout.md no longer lists PR/issue templates no repo has (`work/` holds the roadmap); `fleet pr` commits
  untracked files only when `--include` names them (first used here).
- **Not changed:** CheeseGit's `src-tauri/…` comments cite the port's source at commit 5764ed0 (provenance, resolvable
  in its history). The light README screenshots (CheeseGit, CheeseFM) wait for a separate step: neither app records
  how its screenshots were made (repository, library), and P8 step 9 is the snapshot core.
- **Done 2026-12-12.**
- **How:** edits in the clones, `cheese fleet pr --branch hub/docs-tidy`, label `no-changelog`.

| App | Branch | PR | Notes |
|---|---|---|---|
| CheeseGit | `hub/docs-tidy` | CheeseGit#70 | merged `d67a446` |
| CheeseCAD | `hub/docs-tidy` | CheeseCAD#52 | merged `b83dcc4` |
