# Open decisions

Never act on an open decision; ask the user. Once one is decided, move it to **Decided** and record it in an ADR or standard.

| # | Decision | Options / recommendation | Blocks |
|---|---|---|---|

### On hold: RiffRind (formerly FretBuzz)
**Postponed by the user (2026-12-04)** until they are at their main work PC. Do not touch the RiffRind repo or its items until the user resumes.
- D7: legal review of the song import.
- D9: license for the plugin SDK (MIT recommended) plus a GPL plugin exception.
- The mechanical rename, relicensing and repo move. (Its icon is designed; it waits in `branding/riffrind/`.)

## Decided
| Date | Decision | Where recorded |
|---|---|---|
| 2026-12-04 | Org `CheeseSolutions`, GitHub primary, Codeberg dropped | ADR 0001 |
| 2026-12-04 | GPL-3.0-or-later, DCO, no CLA | ADR 0002 |
| 2026-12-04 | C# `cheese` dotnet tool for build logic | ADR 0003 |
| 2026-12-04 | Changelog fragments, trunk, nightly + manual stable | ADR 0004 |
| 2026-12-04 | AI workflow: both app and hub sessions | ADR 0009 |
| 2026-12-04 | FretBuzz → RiffRind (work on hold) | fleet.json |
| 2026-12-04 | D1: LocalFM → **CheeseFM** | fleet.json, docs/apps/cheesefm.md |
| 2026-12-04 | D2: CheeseCAD `.cheese` → **`.cheesecad`** | docs/apps/cheesecad.md |
| 2026-12-04 | D4: **drop** `this.` qualification suite-wide | docs/standards/coding.md |
| 2026-12-04 | D5: no Apple Developer Program for now; macOS ships ad-hoc signed and not notarized | docs/standards/packaging-distribution.md |
| 2026-12-04 | D8: package maintainer contact = Peter Lenkefi \<lenkefi.peti@gmail.com\> until a role address exists | docs/standards/naming-branding.md |
| 2026-12-04 | D3: accent policy **B**, a per-app accent from a curated suite palette with amber as the brand colour | docs/standards/theming.md |
| 2026-12-04 | D6: ship **unsigned** on Windows for now. Revisit SignPath Foundation (preferred) or Certum once the repos are public with release CI | docs/guides/signing.md |
| 2026-12-05 | D12: CheeseFM reaches the org by a GitHub **transfer and rename** of `LPeter1997/LocalFM`, not a new repo | work/migrations/cheesefm.md |
| 2026-12-05 | D13: CheeseFM rename mapping R1–R9 as recommended: keep Velopack `packId LocalFM`; data → `CheeseHub/CheeseFM` with a one-time move; Linux package `cheesefm` (replaces `localfm`); app id in the same commit; Android/webOS/winget ids renamed (none published); `.cheesefm-kb` and still read `.localfm-kb`; `cheesefm-notary` | work/migrations/cheesefm-rename.md |
| 2026-12-05 | D14: PRs are squash-merged only, and head branches are deleted automatically (set on CheeseFM; apply to every repo) | docs/standards/versioning-changelog.md |
| 2026-12-05 | D15: CheeseFM relicensed MIT → GPL-3.0-or-later. The author confirmed holding the copyright on every commit, including those made under a work email address | CheeseFM PR #2 |
| 2026-12-05 | D16: CheeseGit relicensed MIT → GPL-3.0-or-later; the user is the sole author | CheeseGit PR #5 |
| 2026-12-05 | D17: required CI checks run on every PR: drop the `paths` filter from `pull_request` (Claude's recommendation, chosen over a gate job or protection without checks). Branch protection: PR required with 0 approvals, required checks pinned to GitHub Actions, not strict, linear history, conversations resolved, no force-push or deletion, admins may bypass. Only maintainers (write access, granted by the owner) merge | docs/standards/versioning-changelog.md, CheeseGit PR #7 |
| 2026-12-05 | D19: CheeseGit app id → `io.github.CheeseSolutions.CheeseGit` (also the macOS bundle id), winget `CheeseSolutions.CheeseGit`; Velopack packId `CheeseGit` kept; AppStream developer id stays `io.github.lpeter1997` (as CheeseFM) | CheeseGit PR #11, docs/release.md there |
| 2026-12-05 | D20: the user confirmed holding the copyright on CheeseGit's `diff-expand-context` commits (made under a work email address), merged as PR #13 | work/migrations/cheesegit.md |
| 2026-12-05 | D18: DCO is checked by our own `dco.yml` workflow (managed, from `templates/`), required in branch protection; web sign-off required org-wide | ADR 0011 |

| 2026-12-05 | D11: CheeseCAD CLI binary `cheese` → `cheesecad` (avoids the clash with the `cheese` build tool) | work/migrations/cheesecad.md |
| 2026-12-05 | D21: CheeseCAD relicensed LGPL-2.1-or-later → GPL-3.0-or-later; the user confirmed holding the copyright on every commit, including 4 made under a work email address. Vendored PlaneGCS stays LGPL-2.1+ | work/migrations/cheesecad.md |
| 2026-12-05 | CheeseCAD: create `CheeseSolutions/CheeseCAD` (private, `main`) as a new repo with full history; archive Codeberg after the user checks it | work/migrations/cheesecad.md |
| 2026-12-06 | D22: CheeseCAD stays private until the P1 identity PRs are merged (relicense, app id + `.cheesecad`, CLI name, README); then it goes public and gets branch protection and private vulnerability reporting. Until then every check is confirmed green before a merge | work/migrations/cheesecad.md |
| 2026-12-06 | D11 detail: one `cheesecad` command on PATH; with no arguments or a design it runs the app (a separate `CheeseCAD.App` executable, because a Windows GUI program cannot write to the console), with `info`/`export`/`set` it runs headless | work/migrations/cheesecad.md |
| 2026-12-06 | D10: the icons for CheeseCAD, CheeseFM and RiffRind (plus a single-cut alternate) are an artist's designs, traced to SVG with five shared colour roles | docs/standards/icons-branding.md, branding/ |
| 2026-12-06 | Layout move: per-repo scripts (`package.*`, `check-size.sh`, `size-budget.txt`, `test-matrix.sh`, `playground.*`) go in `tools/`, not the root, until the `cheese` tool replaces them (user chose the standard over the roadmap note) | docs/standards/repo-layout.md, work/migrations/cheesegit.md |
| 2026-12-06 | CheeseGit icon: traced to SVG with the five suite colour roles (cream highlights instead of bright yellow); signed off by the user ("looks fine to me for now") | docs/standards/icons-branding.md, CheeseGit `packaging/icon/icon.svg` (PR #22) |
| 2026-12-07 | nuget.org: organization `CheeseSolutions`; hub packages are published by **trusted publishing** (GitHub OIDC, `publish.yml` on `v*` tags), not a stored `NUGET_API_KEY`. The `CheeseSolutions.*` prefix reservation waits until there are several packages | docs/guides/sdk.md, docs/standards/ci.md |
| 2026-12-06 | CheeseHub public after P1. The work email in the 2026-12-04 commits stays (already public in the app repos); RiffRind's song-import notes are reduced to neutral wording (D7 still open) | work/roadmap.md |
| 2026-12-07 | `.gitattributes` gets a managed template (`templates/.gitattributes`: `* text=auto eol=lf` plus binary images), as repo-layout.md already listed it as managed. Found when CheeseFM #15's Windows CI failed format on a CRLF checkout. The hub CI keeps its own copy identical; the app copies follow in the next managed-file roll-out (user chose A+) | templates/.gitattributes, work/migrations/* |
| 2026-12-07 | `cheese doctor` in the `cheese` tool (`CheeseSolutions.Build`, lockstep with the SDK); exceptions in `cheese.json` as id → reason; warn mode, `--strict` later (user: "Go ahead with cheese doctor") | ADR 0013, docs/guides/cheese-tool.md |
| 2026-12-07 | The style note in `CONTRIBUTING.md` moves into `templates/CONTRIBUTING.md` (`dotnet format {{App}}.slnx`), so the CheeseFM and CheeseCAD copies match again; CheeseGit gets it in the next roll-out | templates/CONTRIBUTING.md |
| 2026-12-07 | Hub `v0.2.0` released (user: "Go ahead with A, perms granted"): `CheeseSolutions.Sdk` 0.2.0 and the first `CheeseSolutions.Build` 0.2.0. Trusted publishing covered the new package id without a policy change | docs/guides/sdk.md, docs/guides/cheese-tool.md |
| 2026-12-07 | `cheese doctor --strict` in app CI as soon as an app is clean, not only after its whole migration (user: "I'd rather do B, bump for all, if clean then merge"). CheeseGit, CheeseFM and CheeseCAD switched | ADR 0013, docs/guides/cheese-tool.md |
| 2026-12-07 | P3: no legacy release rules for CheeseGit (user: "We are past the Tauri app era"). The only version rule, suite-wide, is that a new release is above the latest existing release. The 0.6.2 floor and the `latest.json` carry-forward go away; the old Tauri app's update check then fails silently | ADR 0014 (to write) |
| 2026-12-07 | P3: nightly opt-in comes as a small CheeseGit PR in P3 (a nightly install stays on its `<rid>-nightly` channel), not with the P4 `CheeseSolutions.Updater` | ADR 0014 (to write), work/migrations/cheesegit.md |
| 2026-12-07 | P3: apps reference the hub's reusable workflows by the **hub release tag** (`@vX.Y.Z`), in lockstep with the SDK and the tool, not a moving `@v1` (user: "Go with C I'd say, cleanest") | ADR 0014, docs/standards/ci.md |
| 2026-12-07 | D23: a stable release goes through a **release PR** ("Release vX.Y.Z": changelog + deleted fragments); merging it tags, builds and releases. No bypass token. ADR 0014 accepted (user: "Yes let's go A") | ADR 0014, docs/guides/release-process.md |
| 2026-12-07 | The `cheese` tool parses its command line with **System.CommandLine** (3.0.0, pinned in the hub's `Directory.Packages.props`, not the suite baseline) instead of hand-written parsing (user: "we could consider System.CommandLine … UNLESS there's a blocker"; none found). Usage errors exit 2 | ADR 0014, docs/guides/cheese-tool.md |
| 2026-12-07 | Velopack's `--packAuthors` comes from MSBuild `Authors` (SDK default `CheeseSolutions contributors`) instead of a `cheese.json` field; CheeseGit's packages so far said `Peter Lenkefi` | ADR 0014 |
| 2026-12-07 | D24: release workflows authenticate with an org **GitHub App** ("CheeseSolutions Release": contents + pull requests write, no webhook, on no bypass list), not a PAT or GITHUB_TOKEN (whose PRs trigger no workflows). The App is created by hand from `docs/guides/release-app.md` (user: "we can go with A then") | ADR 0014, docs/guides/release-app.md |
| 2026-12-07 | Platform boundary: `cheese` never calls a hosting platform's API; the workflow YAML does releases, tags, PRs, uploads and pruning with `gh` (user asked that the helpers stay host-agnostic) | ADR 0014 |
| 2026-12-07 | Hub `v0.3.0-preview.1` published to nuget.org (SDK + `CheeseSolutions.Build`), so CheeseGit can try the P3 tool and workflows on a branch before `v0.3.0` (user: "Go ahead with A yes") | work/roadmap.md |
| 2026-12-07 | CheeseGit `main` required checks switched to `ci / checks`, `ci / test (…)` ×3, `ci / size (…)` ×3 and `dco` (all @15368) once PR #30's new checks passed (user: "Yes go ahead, permission granted") | docs/guides/repo-settings.md |
| 2026-12-07 | The SDK sets `UseLdClassicXCodeLinker=false`: CheeseGit's release dry run failed to link osx-x64 Native AOT on .NET 11 with `ld_classic` (Xcode 16); Apple's current linker works (verified on macos-15-intel). Hub CI now runs on macos-15-intel and the smoke test publishes AOT. Hub `v0.3.0-preview.2` published (user: "Go with option 1") | docs/guides/sdk.md |
| 2026-12-07 | Hub **`v0.3.0`** released (SDK + `cheese` tool; reusable `app-ci.yml`/`app-release.yml`) after the CheeseGit trial: CI green, release dry run green on all six RIDs (user: "Yes go ahead with recommended option"). Publishing waited out a GitHub Actions incident (startup failures, ~26 min). Local default `CheeseHubVersion` → 0.4.0 | work/roadmap.md |
| 2026-12-08 | CheeseGit's 02:00 UTC nightly schedule never fired; nightly 1 started by hand. Nightly cron moves off the hour to `17 2 * * *` (user: "Go ahead and trigger it by hand then") | docs/standards/ci.md |
| 2026-12-08 | Hub `v0.4.0-preview.1` published and pinned in CheeseGit (#34) to trial `cheese sync`/`readme` and the Node 24 actions; nightly 2 by hand for the update test, which passed on Linux (user: "Go ahead with recommended", "Go ahead I give you permission") | work/roadmap.md |
| 2026-12-08 | Release App token via `client-id` (`RELEASE_APP_CLIENT_ID`), not the deprecated `app-id`; proven before `v0.4.0` with `v0.4.0-preview.2` and a trial release PR closed unmerged (user: "We can go with 2"). The user created the App (D24) | docs/guides/release-app.md |
| 2026-12-08 | Hub **`v0.4.0`** released (`cheese sync`, `cheese readme`, Node 24 actions, `client-id`); CheeseGit 0.9.0 is built on it, not on a preview. Local default `CheeseHubVersion` → 0.5.0 | work/roadmap.md |
| 2026-12-08 | CheeseGit **0.9.0** released with the notes as generated; the macOS update from 0.8.2 (new bundle id) is not tested first (user: "We can just merge as-is"). Release PR fixed by adding `changes/unreleased/.gitkeep`; the hub makes it a managed file in 0.4.1 (user: "We can go with 1", and record the `.gitkeep` in the hub) | docs/standards/versioning-changelog.md |
| 2026-12-08 | Native prerequisites in the hub workflows: **B**, a fixed convention: when an app has `.github/actions/cheese-native/action.yml`, every hub job that builds runs it with the RID first, and the app's action does its own caching (full Actions features: NDK, MSVC shell, MSYS2). Replaces the `cheese.json` `prebuild` idea, which was never built. Design in ADR 0015, ships in hub 0.5.0 (user: "Go with B") | docs/standards/ci.md, ADR 0015 (to write) |
| 2026-12-08 | CheeseCAD: pins-and-sync only now (hub 0.4.1, `cheese sync`/`readme`, `rids` linux-x64 + win-x64); its own CI stays. Its release pipeline is a separate project later (OCCT cold build, Linux OCCT ≥ 7.8, no AOT, two executables, shared-lib bundling). CheeseFM gets the full rollout on hub 0.5.0 (user: "CheeseCAD pins-and-sync now") | work/roadmap.md |
| 2026-12-08 | Hub **`v0.5.0`** released (ADR 0015 `cheese-native` hook, `app-release.yml` outputs `mode`/`version`, licences from the publish in the distro tarball) after CheeseFM's CI, release dry run and first nightly ran green on preview.2 (user: "we can go ahead with hub 0.5"). The user pushes hub release tags. Local default `CheeseHubVersion` → 0.6.0 | work/roadmap.md |
| 2026-12-08 | macOS runner capacity: `macos-latest` jobs repeatedly not acquired (Free plan). For now: wait and re-run, no admin bypass (user: "go ahead with the rerun"). A hub change (required macOS size check, runner label) is an open question for later | work/roadmap.md |
| 2026-12-08 | macOS checks **not required, temporarily**: `ci / test (macos-latest)` and `ci / size (macos-latest, osx-arm64)` are dropped from CheeseGit's and CheeseFM's required checks until all migration steps are done, to keep moving (user: "temporarily skipping MacOS runner issues until we have completed all of the migration steps"). The jobs still run; restore them afterwards | docs/guides/repo-settings.md |
| 2026-12-07 | A "Nightly builds" setting for stable installs comes in P4 with `CheeseSolutions.Updater` (all apps alike), not as a CheeseGit-only switch. Switching back is **stay put**: turning it off keeps the installed nightly until a stable release is newer, and the setting says so; no downgrade. Until then, users opt in by installing a nightly (CheeseGit PR #33) | docs/guides/release-process.md, work/migrations/cheesegit.md |
| 2026-12-07 | `cheese sync` / `cheese readme` design accepted (user: "Go with all three recommendations"): sync overwrites a managed file unless `cheese.json` excepts it; live install channels in each app's `cheese.json` → `channels`; the hub-version bump PR of an app also runs `cheese readme` and `cheese sync` (new doctor checks are not softened) | ADR 0014 |
| 2026-12-07 | Actions moved to their Node 24 majors (Node 20 is deprecated): checkout v7, setup-dotnet v6, upload-artifact v7, download-artifact v8 (a digest mismatch now fails), create-github-app-token v3; ships in hub 0.4.0 (user: "Yes do the bump") | .github/workflows |
