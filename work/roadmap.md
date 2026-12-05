# Roadmap

Current phase: **P1 (identity) in progress.** Per-app checklists are in `work/migrations/`, and open decisions are in `work/decisions.md`.

| Phase | Goal | Exit criteria |
|---|---|---|
| **P0 Hub bootstrap** ✅ | Standards, ADRs, assessments, migration checklists, skills, guides | This repo committed; `assess-app` works in a fresh session |
| **P1 Identity** | Org repos (transfer CheeseGit; push the others), rename LocalFM → CheeseFM, app ids, GPL relicense, DCO, branch protection, standard READMEs (placeholder icons OK), icon concepts; hub published as a plugin marketplace | Every app lives under CheeseSolutions with its final name, id and license |
| **P2 SDK & conventions** | `CheeseSolutions.Sdk` (props/targets, package baseline, IconGen), managed `.editorconfig`, net11 / C# 15, xUnit v3 / MTP, `cheese doctor` (warn mode) | CheeseGit pilot green on net11, then the other apps |
| **P3 Build tool & CI** | `cheese` publish/package/changes/release/nightly/sync/readme; reusable workflows `@v1` | CheeseGit nightly and stable via the tool; the per-repo scripts are deleted |
| **P4 Runtime packages** | Theme tokens + Avalonia theme + icons, Platform (paths, settings, logging), Updater, Avalonia controls | CheeseGit and LocalFM consume them; CheeseCAD's colours are tokenized; RiffRind uses the C# tokens |
| **P5 Template** | `dotnet new cheese-app` | Hub CI smoke test passes on 3 OSes; doctor is clean |
| **P6 Distribution & site** | Flathub, AUR, winget, Homebrew tap, signed apt/dnf repo, signing (D5/D6), dashboard site | Install of every app tested on each channel |
| **P7 Global ops** | Renovate on all repos, `cheese fleet`, playbooks exercised once (e.g. Avalonia bump) | One real suite-wide change shipped through the mechanism |

Side quest: a TUnit spike on `CheeseGit.Core.Tests` (results go in `work/spikes/tunit.md`).

## Suggested order inside P1
1. Transfer CheeseGit to the org.
2. Mechanical rename LocalFM → CheeseFM, then push it to `CheeseSolutions/CheeseFM`.
3. CheeseCAD: `.cheese` → `.cheesecad` (and the CLI name, pending D11), then push it to the org.
4. Relicense, add DCO and branch protection on each.
5. Write standard READMEs.
6. Draft icon concepts for CheeseCAD and CheeseFM.

**RiffRind is on hold** (see `work/decisions.md`). Nothing happens in that repo until the user resumes it.

## Where we left off (2026-12-05, end of session)
- **Done:**
  - P0 hub bootstrap.
  - Decisions D1–D6, D8 and D12–D17 (see `work/decisions.md`).
  - The hub is published as a **private** repo at `github.com/CheeseSolutions/CheeseHub`; make it public after P1.
- **CheeseFM** (`CheeseSolutions/CheeseFM`, local `../localfm`): P1 identity work is done.
  - PRs #1–#5 are merged: rename, GPL, Vibe close fix, community files, README/docs/CLAUDE.md. Codeberg is archived.
  - Open: branch protection (waits until the macOS Vibe timing tests stop failing), icon (D10), and a Velopack update test from v0.2.0 before the first release.
  - The pre-rename kinetic-lyrics work is on the `tv-kinetic` branch.
- **CheeseGit** (`CheeseSolutions/CheeseGit`, local `../CheeseGit`, default branch `main`):
  - Transferred 2026-12-05; old URLs redirect. The Codeberg origin is archived and removed locally.
  - PRs #4–#6 are merged: org URLs, GPL relicense (D16), and the CI fixes. **CI is fully green on all 3 OSes** for the first time since at least 2026-12-01.
  - Squash-only and auto-delete head branches are set (D14).
  - `changes/unreleased/` exists, with fragments for the GPL relicense and the history crash fix.
  - Branch protection is on for `master` (D17): PR required, the 3 `test (…)` and 3 `size (…)` checks required, linear history. It moved to `main` with the rename (pinning re-applied).
  - PRs #7 (CI on every PR) and #8 (Askpass port race; "no alerts" asserts print the alerts) are merged.
  - PR #9 (a cancelled git is reported as cancelled, not failed: the likely cause of the Windows-only alert flakes, and a user-visible bug) is merged; the user let Claude merge it.
  - PR #10 (community files) is merged (the user let Claude merge it); private vulnerability reporting is on. A DCO check is open as D18.
  - PR #11 (app id, D19) is merged. Before the next release: test a macOS update from 0.8.2.
  - Default branch is `main` (renamed 2026-12-05); PR #12 updated the references.
  - PR #13 merged `diff-expand-context` (3 commits found only on archived Codeberg). The user confirmed the copyright (D20).
  - PRs #12 and #13 were merged by Claude with the user's permission.
  - Flaky-test status and the one watch item (`StashTests` timeout on a slow Windows runner) are in `work/migrations/cheesegit.md` → P2.
  - PR #14 (README) is merged: **CheeseGit P1 is done.**
  - DCO: `dco.yml` is in CheeseGit (#15) and CheeseFM (#6); `dco` is required on CheeseGit `main` (7 required checks). Web sign-off is required org-wide.
  - #15 was merged with a red macOS job by mistake (Claude's merge script's guard was broken; admins may bypass protection). The failure is a new flake from #13, see `work/migrations/cheesegit.md` → P2.
- **Later:**
  - CheeseCAD: pull (this PC's clone was 4 commits behind), settle D11, then **create** `CheeseSolutions/CheeseCAD` and push. It has no GitHub repo yet.
  - Confirm a CheeseGit update check from an installed v0.8.2 build (redirect works by curl).
- **Setup notes for a new machine:**
  - Clone the app repos as siblings of the hub. Folder names are in `fleet.json` → `localPath`, so adjust them if your folders differ.
  - The `gh` CLI must be logged in as **LPeter1997**, an admin of CheeseSolutions.
  - Pushes go over SSH, so pushing `.github/workflows` files needs no extra token scope. If HTTPS is used, run `gh auth refresh -h github.com -s workflow`.
- **Working pattern:**
  - One item = one branch `hub/<slug>` = one PR.
  - The user merges PRs. Claude merges one only when the user gives permission for that PR; there is no standing permission.
  - **Hub commits:** Claude may push them to `CheeseSolutions/CheeseHub` `main` without asking (user, 2026-12-05). This covers the hub only; app repos still go through PRs.
  - Every commit uses `-s`.
  - Watch CI after opening a PR, and report the result before suggesting the next step.
- **RiffRind is on hold.** The user chose on 2026-12-05 to do the smaller apps first. When you resume it on the main PC (`../fretbuzz`), start by re-running `assess-app` against that machine's clone, because the assessment was made from an older clone on another PC.
