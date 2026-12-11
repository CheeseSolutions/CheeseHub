# P7 plan: global ops

Status: **approved** (2026-12-11): Q1 A, Q2 A, Q3 A, Q5 A; Q4 is asked at step 3. Steps 1–3 done (Renovate on all seven repos; first hub bump PRs open). Steps 1–4 done. Step 5: hub 0.14.0 tagged and rolled out by Renovate; merged everywhere except CheeseFM #47 (blocked by GitHub, all checks green).
Lasting design goes into ADR 0023 and `docs/guides/global-ops.md`; this file is then pruned.

## Goal and exit criterion (roadmap)
Renovate on all repos, `cheese fleet`, the playbooks exercised once. **Exit:** one real suite-wide change shipped
through the mechanism (hub change → hub release → bump PR in every app → merged, green).
At the end of P7, also restore the required macOS checks (`docs/guides/repo-settings.md`, roadmap "Working mode").

## Where we start (2026-12-11)
| Piece | State |
|---|---|
| Renovate preset | `renovate/default.json` exists (groups: `CheeseHub` lockstep at any time, Avalonia, test stack, Velopack; .NET SDK majors off; Mondays before 6 am; labels `dependencies`, `no-changelog`). Never run |
| Renovate in repos | **none**: no `renovate.json` anywhere, no Renovate app installed (the org has only `cheesesolutions-release`: contents + pull requests) |
| What apps pin | `global.json` (SDK 11.0.100, `CheeseSolutions.Sdk` 0.12.0), `.config/dotnet-tools.json` (`cheesesolutions.build` 0.12.0, `vpk`), workflows `@v0.12.0`. Every package version comes from the SDK's `CheeseSolutions.Packages.props`, so **one SDK bump moves all shared versions** |
| Also pinning the tool | `packages`, `flatpak`, `CheeseSolutions.github.io` |
| DCO check | skips `[bot]` authors, so Renovate commits pass |
| `cheese fleet` | not built; the `global-op` skill uses shell fallbacks. Global ops so far were run by hand (hub-0.10.0 … 0.12.0) |
| Pending upstream | `xunit.v3` 4.0.4 is out (the SDK pins 3.2.2, a major); Avalonia 12.2.1 and Velopack 1.2.161 are current |

## Findings that shape the plan
1. **`cheese sync`/`readme` must run in the bump PR** (global-ops guide: "in the SDK bump PR"). The hosted Mend
   Renovate app cannot run commands. A **self-hosted** Renovate (the `renovatebot/github-action` on a schedule in the
   hub) can, through `postUpgradeTasks` (`dotnet tool restore && dotnet cheese sync && dotnet cheese readme`),
   restricted by `allowedCommands`.
2. Self-hosted Renovate needs a token. The existing release GitHub App would need more permissions: **workflows**
   (bump PRs edit `.github/workflows/*.yml`), **issues** (Dependency Dashboard), **checks/statuses: read**. Or a
   separate "Renovate" GitHub App with only those.
3. **Lockstep timing:** the hub tag exists at once, nuget.org lists the packages up to ~1 h later. Without a guard,
   Renovate can open a PR that bumps the workflows but not the SDK. Fix: `minimumReleaseAge` (e.g. 2 h) on the
   `CheeseHub` group, or `cheese doctor` failing a mixed pin (it may already compare them).
4. Renovate in the **hub itself** is the upstream half: it proposes bumps to `CheeseSolutions.Packages.props` (the
   suite baseline) and to the hub's own actions. A hub release then fans out to the apps.

## Proposed order (one step at a time, as always)
1. **ADR 0023** (Renovate hosting + `cheese fleet` design) and preset changes (timing guard, post-upgrade tasks).
2. **Renovate on, hub first:** token (user creates/extends the App 🔐), the scheduled hub workflow, `renovate.json`
   in the hub. Check the Dependency Dashboard and the first PRs.
3. **Renovate on the other repos:** one PR each adding `renovate.json` (CheeseGit pilot, then CheeseFM, CheeseCAD,
   `packages`, `flatpak`, site). RiffRind stays out while on hold.
4. **`cheese fleet`** in the hub tool: `clone`, `status` (branch, dirty, ahead/behind, pins, open PRs), `run -- <cmd>`,
   `pr` (branch, signed-off commit, push, `gh pr create`; **never merges**). Shells out to `git`/`gh`, so it uses the
   caller's auth. Ships in the next hub release; the `global-op` skill switches to it.
5. **The real suite-wide change** (exit criterion): hub **0.14.0** carrying `cheese fleet` plus one baseline bump
   (candidate: `xunit.v3` 3 → 4, or whatever Renovate proposes in the hub), and the winget step no longer failing a
   release when the package is not in winget-pkgs yet. Renovate opens the bump PRs with `cheese sync` applied;
   CheeseGit first, then the rest.
6. **Close P7:** restore the required macOS checks, update `global-ops.md`, `fleet.json` phases, prune this file.

## Questions for the user
- **Q1 Renovate hosting:** (A) **self-hosted** in a hub workflow (recommended: runs `cheese sync` in the PR, config
  in our repo) or (B) the hosted Mend Renovate app (nothing to run, but managed files need a follow-up op).
- **Q2 Token:** (A) a **new "CheeseSolutions Renovate" GitHub App** with only what Renovate needs (recommended:
  keeps the release App narrow, ADR 0014) or (B) extend the release App's permissions.
- **Q3 Merging Renovate PRs:** (A) **like any PR: your OK per merge** (recommended to start; revisit automerge for
  patch-level bumps after a few weeks) or (B) automerge low-risk updates once CI is green.
- **Q4 Repos:** (A) **all seven org repos except the `winget-pkgs` fork** (recommended) or (B) only the three apps.
- **Q5 The exit change:** (A) **hub 0.14.0 as above** (recommended) or (B) a different change you have in mind.

## Notes for later steps
- Step 5 candidate: the baseline pins `xunit.v3` 3.2.2 because `Avalonia.Headless.XUnit` needs it (CheeseCAD
  overrides it to 4.x, excepted in its `cheese.json`). Check that before choosing xunit 4 as the baseline bump.
- **CI wrapper fix (first `cheese fleet pr` job):** Renovate labels its PRs in the second it opens them; the
  `labeled` runs in the `cancel-in-progress` group get cancelled, and GitHub may count a cancelled run on the head
  commit, blocking the merge (CheeseGit #58). In each app's `ci.yml` and the template: label events only run for
  `no-changelog`, in their own concurrency group (never cancelling or cancelled), e.g.
  `group: ci-${{ github.ref }}${{ contains(fromJSON('["labeled","unlabeled"]'), github.event.action) && format('-{0}', github.run_id) || '' }}`
  plus a job `if:` that skips other labels.
