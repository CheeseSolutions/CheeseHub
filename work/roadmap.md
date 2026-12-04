# Roadmap

Current phase: **P0 done → P1 next.** Per-app checklists are in `work/migrations/`, and open decisions are in `work/decisions.md`.

| Phase | Goal | Exit criteria |
|---|---|---|
| **P0 Hub bootstrap** ✅ | Standards, ADRs, assessments, migration checklists, skills, guides | This repo committed; `assess-app` works in a fresh session |
| **P1 Identity** | Org repos (transfer CheeseGit; push the others), renames (RiffRind, D1), app ids, GPL relicense, DCO, branch protection, standard READMEs (placeholder icons OK), icon concepts; hub published as a plugin marketplace | Every app lives under CheeseSolutions with its final name, id and license |
| **P2 SDK & conventions** | `CheeseSolutions.Sdk` (props/targets, package baseline, IconGen), managed `.editorconfig`, net11 / C# 15, xUnit v3 / MTP, `cheese doctor` (warn mode) | CheeseGit pilot green on net11, then the other apps |
| **P3 Build tool & CI** | `cheese` publish/package/changes/release/nightly/sync/readme; reusable workflows `@v1` | CheeseGit nightly and stable via the tool; the per-repo scripts are deleted |
| **P4 Runtime packages** | Theme tokens + Avalonia theme + icons, Platform (paths, settings, logging), Updater, Avalonia controls | CheeseGit and LocalFM consume them; CheeseCAD's colours are tokenized; RiffRind uses the C# tokens |
| **P5 Template** | `dotnet new cheese-app` | Hub CI smoke test passes on 3 OSes; doctor is clean |
| **P6 Distribution & site** | Flathub, AUR, winget, Homebrew tap, signed apt/dnf repo, signing (D5/D6), dashboard site | Install of every app tested on each channel |
| **P7 Global ops** | Renovate on all repos, `cheese fleet`, playbooks exercised once (e.g. Avalonia bump) | One real suite-wide change shipped through the mechanism |

Side quest: a TUnit spike on `CheeseGit.Core.Tests` (results go in `work/spikes/tunit.md`).

## Suggested order inside P1
1. Answer D1, D2, D7 and D9.
2. Run the RiffRind mechanical rename while the repo is still private or on Codeberg, then push to the org.
3. Transfer CheeseGit to the org.
4. Push CheeseCAD and LocalFM (renamed) to the org.
5. Relicense, add DCO and branch protection on each.
6. Write standard READMEs.
7. Draft icon concepts.
