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

## Where we left off (2026-12-05)
- **Done:**
  - P0 hub bootstrap.
  - Decisions D1–D6, D8, D12 and D13 (see `work/decisions.md`).
  - The hub is published as a **private** repo at `github.com/CheeseSolutions/CheeseHub`; make it public after P1.
  - **CheeseFM rename and transfer:** the repo is now `CheeseSolutions/CheeseFM` (old URLs redirect). The rename is open as PR https://github.com/CheeseSolutions/CheeseFM/pull/1, and the user merges it. Details are in `work/migrations/cheesefm-rename.md`.
- **PR #1 CI:** red only on macOS Vibe sync tests. This also happens on unchanged master with a fresh FFmpeg build, so it doesn't come from the rename (the bug is in `work/migrations/cheesefm.md`).
- **CheeseFM:** the rename (#1) and the relicense (#2) are merged, and Codeberg is archived. Open PRs: #3 (Vibe Windows close fix, green) and #4 (community files). The `experimental-kinematic-lyrics` and `tv-kinetic` branches are pushed; they hold the pre-rename kinetic-lyrics work.
- **Recommended next step:** once #3 and #4 are merged, the CheeseFM README to the standard skeleton (`docs/standards/readme.md`), then CLAUDE.md. Branch protection waits for the macOS Vibe flakiness to be fixed.
- **Then:**
  - Transfer CheeseGit to the org (a GitHub *transfer*, not a re-creation; v0.8.2 has live users).
  - CheeseCAD: pull (this PC's clone was 4 commits behind), settle D11, then **create** `CheeseSolutions/CheeseCAD` and push. It has no GitHub repo yet.
  - Before the first CheeseFM release, test a Velopack update from v0.2.0 to the renamed build.
- **Setup notes for a new machine:**
  - Clone the app repos as siblings of the hub. Folder names are in `fleet.json` → `localPath`, so adjust them if your folders differ.
  - The `gh` CLI must be logged in as **LPeter1997**, an admin of CheeseSolutions.
  - Before pushing any `.github/workflows` file, run `gh auth refresh -s workflow`.
- **RiffRind is on hold.** The user chose on 2026-12-05 to do the smaller apps first. When you resume it on the main PC (`../fretbuzz`), start by re-running `assess-app` against that machine's clone, because the assessment was made from an older clone on another PC.
