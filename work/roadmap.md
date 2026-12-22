# Roadmap

Current phase: **P6 Distribution & site, mostly done**: apt/dnf repo, Flatpak repo and download site live for all five apps; winget waiting on moderators; AUR, Homebrew and signing open. P1–P5 and P7 done for CheeseGit, CheeseFM and CheeseCAD; RiffRind adopted through P4 and released (0.3.0). Hub `v0.30.0` (2026-12-20); packages, flatpak, the site and all apps pin it. Start at **Where we left off** below.

| Phase | Goal | Exit criteria |
|---|---|---|
| **P0 Hub bootstrap** ✅ | Standards, ADRs, assessments, migration checklists, skills, guides | This repo committed; `assess-app` works in a fresh session |
| **P1 Identity** ✅ | Org repos (transfer CheeseGit; push the others), rename LocalFM → CheeseFM, app ids, GPL relicense, DCO, branch protection, standard READMEs (placeholder icons OK), icon concepts; hub published as a plugin marketplace | Every app lives under CheeseSolutions with its final name, id and license |
| **P2 SDK & conventions** ✅ | `CheeseSolutions.Sdk` (props/targets, package baseline, IconGen), managed `.editorconfig`, net11 / C# 15, xUnit v3 / MTP, `cheese doctor` (warn mode) | CheeseGit pilot green on net11, then the other apps |
| **P3 Build tool & CI** ✅ | `cheese` publish/package/changes/release/nightly/sync/readme; reusable workflows at the hub release tag (`@vX.Y.Z`) | CheeseGit nightly and stable via the tool; the per-repo scripts are deleted |
| **P4 Runtime packages** ✅ | Theme tokens + Avalonia theme + icons, Platform (paths, settings, logging), Updater, Avalonia controls | CheeseGit and LocalFM consume them; CheeseCAD's colours are tokenized; RiffRind uses the C# tokens |
| **P5 Template** ✅ | `dotnet new cheese-app` | Hub CI smoke test passes on 3 OSes; doctor is clean |
| **P6 Distribution & site** (mostly done) | winget, own Flatpak repo (ADR 0021, instead of Flathub), AUR, Homebrew tap, signed apt/dnf repo, signing (D5/D6), download site | Install of every app tested on each channel |
| **P7 Global ops** ✅ | Renovate on all repos, `cheese fleet`, playbooks exercised once (e.g. Avalonia bump) | One real suite-wide change shipped through the mechanism |
| **P8 Shared app core** | Move what the apps still write three times into the hub: identity, icon, updater settings, desktop startup, AppImage menu entry, packaging metadata, workflow inputs, `cheese.json` defaults (`work/p8-plan.md`) | Each app's identity, update settings and packaging metadata come from the hub; the app copies are deleted |

Side quest: a TUnit spike on `CheeseGit.Core.Tests` (results go in `work/spikes/tunit.md`).

## Order inside P2 (agreed with the user, 2026-12-06)
CheeseGit pilots; one item = one branch = one PR; each push/PR/merge in an app repo needs the user's OK.
1. ✅ (PR #17, merged 2026-12-06) CheeseGit layout move to the standard (`docs/standards/repo-layout.md`): today everything, including
   scripts and packaging, is under `src/` (`src/CheeseGit.slnx`, `src/Directory.Build.*`, `package.sh`, `size-budget.txt`,
   …). Target: `src/` projects, `tests/` test projects, `tools/IconGen`, scripts and solution at the root. Moves only.
   Watch CI paths, `package.*`, `release.yml` and docs that name `src/...`.
2. ✅ (PR #18, merged 2026-12-06) Central package versions (`Directory.Packages.props`).
3. ✅ (PR #19, merged 2026-12-06) `CheeseGit.Core.Tests` xUnit v2 → xunit.v3 on MTP. `App.Tests` used the xunit.v3 packages but still ran through VSTest; both suites move to MTP.
4. ✅ (PR #20, merged 2026-12-06; race fix #21) .NET 11 (ADR 0006): `global.json` `11.0.100` + `latestFeature`, `net11.0`, drop `LangVersion`; re-check the ILCompiler
   CVE pin in `Directory.Build.targets`, AOT, the size budget and a Velopack update.
5. ✅ (`templates/.editorconfig`; CheeseGit PRs #23 formatting, #24 enforcement, merged 2026-12-06) Suite `.editorconfig`, then a formatting-only PR (drops `this.`, D4).
6. ✅ (hub, 2026-12-07; ADR 0012, `docs/guides/sdk.md`) Hub: `CheeseSolutions.Sdk` 0.1.0 (props/targets, package baseline, IconGen
   rendering the master SVG) with hub CI and a smoke test. CheeseGit verified against it locally (throwaway clone).
   **Published 2026-12-07:** `v0.1.0` on nuget.org via trusted publishing (`publish.yml`); verified by building CheeseGit
   from nuget.org alone. CheeseGit on the SDK: PR #25, merged 2026-12-07.
7. ✅ (hub, 2026-12-07; ADR 0013, `docs/guides/cheese-tool.md`) `cheese doctor` (warn) in the `cheese` tool, `CheeseSolutions.Build`. **Released 2026-12-07** as hub `v0.2.0` (SDK 0.2.0 + `CheeseSolutions.Build` 0.2.0 on nuget.org, verified by installing both from nuget.org alone).

## Order inside P3 (agreed with the user, 2026-12-07; done 2026-12-08)
CheeseGit pilots; same working pattern as P2. Design: ADR 0014.
1. ✅ Hub: ADR 0014 (commands, `cheese.json`, workflow refs = hub release tag, release PR = D23). Accepted 2026-12-07.
2. Hub ✅ (2026-12-07, unreleased: ships in hub 0.3.0): `cheese changes` (add/check/preview/release/notes) + `cheese version`. CheeseGit PR (after 0.3.0, or with step 6): backlog → fragments, fragment check in CI.
3. Hub ✅ (2026-12-07, ships in 0.3.0): `cheese publish` + size budget from `cheese.json` (CheeseGit linux-x64: 56.8 MB of 60, same as `check-size.sh`). CheeseGit PR (after 0.3.0): `cheese.json`, the `size` job uses it; delete `check-size.sh`, `size-budget.txt`.
4. Hub ✅ (2026-12-07, ships in 0.3.0): `cheese package -r <rid>` + `cheese manifests` (replace `package.sh`/`.ps1`, `fill.sh`); the tool's CLI moved to System.CommandLine. Verified: CheeseGit linux-x64 end to end on a clone (AppImage, nupkg, tarball, deb, rpm; metainfo validates); hub CI packages the smoke app on all three OSes. CheeseGit's switch (step 6) renames its manifest tokens (`@SHA256_X64@` → `@SHA256_LINUX_X64@`, `@SHA256_ARM64@` → `@SHA256_LINUX_ARM64@`).
5. ✅ Hub: reusable `app-ci.yml`, `app-release.yml` (nightly, release PR, release, dry run; no separate `app-nightly.yml`), `cheese nightly`; hub release `v0.3.0` (🔐). Built and linted 2026-12-07. **`v0.3.0-preview.1` published** (2026-12-07) for the CheeseGit trial; `v0.3.0` follows once CheeseGit's CI, nightly dry run and release dry run are green (step 6). Needs the release GitHub App (D24): the user creates it from `docs/guides/release-app.md` (🔐).
6. ✅ (PRs #30–#32) CheeseGit PR: thin `ci.yml`/`nightly.yml`/`release.yml` at `@v0.3.0`; delete the scripts; a release dry run. The 0.6.2 floor and the `latest.json` carry-forward go away.
7. ✅ (PRs #33–#38; nightlies 1–2 and **0.9.0** published 2026-12-08; nightly → nightly update verified on Linux) CheeseGit PR: nightly opt-in (a nightly install stays on `<rid>-nightly`). First nightly, a Velopack update check, then the first stable release through `cheese` (🔐).
8. ✅ Hub (2026-12-07, ships in 0.4.0): `cheese sync` and `cheese readme` (design in ADR 0014). `--check` on the apps: sync finds all six files identical in CheeseGit, CheeseFM, CheeseCAD; readme would add CheeseGit's Nightly badge and line, nothing for CheeseFM; CheeseCAD needs `"rids"` (Linux, Windows) in `cheese.json` and its AppImage-script sentence moved out of the install block. Rolled out with each app's 0.4.0 bump PR.

Optional before step 7 (🔐): a test release to prove an installed 0.8.2 updates to a .NET 11 build (macOS: new bundle id).

**RiffRind resumed 2026-12-12** in larger steps (user): P1 done locally; next the GitHub repo, then P2+P3 together (`work/migrations/riffrind.md`).

## Where we left off (2026-12-22)

### ▶ Start here
- **Next session:** start a new chat from here. Options, none urgent:
  1. Check that the first scheduled runs of packages, flatpak and the site on hub 0.30.0 passed (each every 6 h).
  2. winget: once microsoft/winget-pkgs#512139 is merged, the steps in `work/migrations/cheeseboard.md`.
  3. The rest of CheeseHub#6 (below).
  4. RiffRind: the one-shot allocation checks outside `RiffRind.Ui.Tests` (9 test files) to `Allocations.AssertNone`.
- **CheeseCommander 0.1.0 released (2026-12-22)**, its first: all six RIDs; apt/dnf and the download site. README install
  section and org profile merged (CheeseCommander#25, `.github#3`). Next: someone starts it on Windows, then winget's first
  version (`docs/apps/cheesecommander.md`).
  **0.2.0 (2026-12-22)** adds the Flatpak (CheeseCommander#26); it installs from the Flatpak repo and starts.
- GitHub was short of Apple Silicon runners on 2026-12-22 ("The job was not acquired by Runner"): jobs are cancelled after 15 min
  without running. `gh run rerun <id> --failed` got the release through on the second try.
- **CheeseBoard 0.1.0 released (2026-12-20)**, its first: all six RIDs, apt/dnf, Flatpak and the download site serve it; on the
  org profile and the hub README. Only open (checklist `work/migrations/cheeseboard.md`): winget's first version
  waits for review (microsoft/winget-pkgs#512139). What the release taught is in `docs/guides/template.md`, "Before the first
  public release", and the `scaffold-app` skill.
- **Done 2026-12-20: nightly alert (ADR 0028), hub v0.29.0:** the managed `nightly-watch.yml` retries a failed nightly once, then opens
  an issue; tested on GitHub (CheeseHub#8). All eight bump PRs merged (five apps, packages, flatpak, site).
- **Hub v0.30.0 released (2026-12-20):** doctor checks `ci-tests`, `ci-test-floor`, `startup-hooks`. Bump PRs merged, CI on every app's `main`
  passed: CheeseGit#84, CheeseCAD#94, CheeseFM#70, RiffRind#41, CheeseBoard#69, packages#23, flatpak#22,
  cheesesolutions.github.io#20. No app had a finding at release (CheeseCAD's test floors were raised first, CheeseCAD#92).
- **Third-party notices completed and merged** (2026-12-20): CheeseGit#83, CheeseCAD#93, CheeseFM#68, RiffRind#39. Known gap in all
  five apps: the Rust libraries inside Velopack's `Update.exe`.
- **Flaky Windows CI tests, fixed and merged** (2026-12-20): CheeseFM#69 (fetch order, was timing), RiffRind#40 (UI allocation checks use the shared
  `Allocations.AssertNone`). RiffRind's other test projects still have one-shot allocation checks of the same kind (option 4).
- **Flatpak isolation (CheeseHub#6, ADR 0027), open:**
  - flatpak#19 (hub 0.27.0 + workflow) merged. Keeping the live builds next to a new one works: CheeseBoard 0.1.0's run
    (50609383498, 2026-12-20) says "1 app(s) new, 4 kept, 0 failed".
  - Failure notification done (ADR 0028, hub v0.28.0): `publish-watch.yml` live in packages#21, flatpak#20, site#18;
    tested on GitHub (CheeseHub#7 reached the user).
  - Left in #6: `wait.sh` waiting for the channels after a release, a doctor check for
    third-party downloads without `mirror-urls`.
- **Done 2026-12-15:** the download site shows `flatpak update` commands (hub v0.26.0, site#16, live). CheeseCAD 0.7.0
  reached Flatpak after CheeseGit#80 (git from `cdn.kernel.org` with a mirror). Hub v0.27.0: ADR 0027.
- Hub 0.28.0 bumps merged: CheeseGit#81, CheeseCAD#87, CheeseFM#66, RiffRind#31.
- **ADR 0026 rollout (2026-12-14), open:**
  - Trigger PRs merged (packages#18, flatpak#16, CheeseSolutions.github.io#15); the release App is installed on those
    three repos (user, 2026-12-14).
  - The three publish runs start with the release: checked with CheeseBoard 0.1.0 (2026-12-20). Still to check: a Flatpak
    install shows the notice only once `flatpak/state.json` lists the tag.
- **Done 2026-12-14:** CheeseCAD 0.4.0 was stuck: every `packages`/`flatpak` check failed since CheeseBoard (no
  release) was registered ("no stable release" note in `$GITHUB_OUTPUT`). Fixed in **hub v0.24.1** (note → stderr),
  pins bumped, all three channels serve 0.4.0. **ADR 0026** accepted and shipped in **hub v0.25.0**: release →
  `repository_dispatch` to packages/flatpak/site; NoticeOnly reads the channel's `state.json`. All Renovate bumps
  to 0.25.0 merged (packages#19, flatpak#17, site#14, CheeseGit#79, CheeseCAD#64, CheeseFM#65, RiffRind#22).
- **Open from 2026-12-13, in the recommended order:**
  1. **Try the new app instructions** (ADR 0025): a fresh session in an app (e.g. CheeseGit) asked for a small change
     should branch, sign off, run the checks and open a PR on its own, and ask before merging. Needs
     `CHEESEHUB_REPO` set first (the user: shell profile or `env` in `~/.claude/settings.json`).
  2. **CheeseBoard**: see its entry above.
  3. RiffRind: only waiting items left (winget, AUR) and macOS after CoreAudio. On the org profile README since
     `CheeseSolutions/.github#1`; repo description = tagline, homepage = download site (2026-12-13).
- **Consistency check 2026-12-13** (`work/audit-2026-12-13.md`): tooling, CI, settings and pins clean on all four
  apps; notices and CheeseFM Renovate fixed (4 PRs merged); hub docs and tools tidied (12-12 audit B, C, A4, A5); open: R22 docs gaps and release-branch rule (user decision), app docs (12-12 audit D).
- **Waiting on others:** winget first submissions (microsoft/winget-pkgs: CheeseGit #503349, CheeseFM #503361,
  CheeseCAD #503362, RiffRind #505287, CheeseBoard #512139; after RiffRind's or CheeseBoard's merges add `"winget"` to its `cheese.json` channels); AUR
  registration.
- **Small tidy-ups:** the `hub/ai-instructions` branches (CheeseGit, CheeseFM, CheeseCAD, RiffRind) and RiffRind's
  `theme-variants` / `analysis-level` branches are still on GitHub (merged; the user may delete them).
- **Done 2026-12-13 (late):** RiffRind#16 (milestone docs → `work/milestones/`, spikes → `tools/spikes/`) and
  RiffRind#17 (no Windows skips: chain-switch timing, C test plugins with MinGW) merged; Codeberg archived.
- **Done 2026-12-13 (evening):** **hub v0.24.0**: managed `.claude/suite.md` + `.claude/settings.json`, doctor
  `claude-suite-import` (R32), ADR 0025; app permissions changed (push feature branches and open PRs freely; merges,
  releases, settings need approval). Rolled out: CheeseGit#76, CheeseFM#62, CheeseCAD#56, RiffRind#14 (Renovate's
  duplicates closed), packages#16, flatpak#14, site#13. **RiffRind#13**: AnalysisLevel latest-recommended.
  **RiffRind 0.3.0** released and published. `tools/wait.sh dispatch` and the tag wait (CLAUDE.md).
- **P1–P5 and P7 done**, **P6 mostly done**, **P8 in progress** (plan `work/p8-plan.md`; steps 1–8 done in hubs 0.16.0–0.20.0;
  step 9 left, low priority) for
  CheeseGit, CheeseFM and CheeseCAD.
- **RiffRind adopted up to P4 (2026-12-12)**: RiffRind#1–#4 merged (rename, GPL + plugin exception, net11 + SDK,
  xUnit v3, CI on Linux + Windows, packages, nightlies with the native engine, suite folders, update banner, suite
  palette with the new red accent). Repo **public** and protected; **0.1.0** then **0.2.0 released** (2026-12-13:
  linux/win arm64, Flatpak repo, apt/dnf; RiffRind#6–#8). winget's first version (0.2.0) submitted as
  microsoft/winget-pkgs#505287; AUR waits like the others. **0.3.0 released** (2026-12-13, RiffRind#11/#12): Light and
  High contrast (D10, Colours setting, game views per variant), the window's own frame (double-click to maximize on
  Wayland and Windows), the icon filling its canvas; published to the Flatpak repo and apt/dnf. Checklist:
  `work/migrations/riffrind.md`.
- **Hub `v0.23.0`** (2026-12-13): the site's platform picker no longer shifts ("(your system)"
  after the buttons), `WindowPlacement.Track` documents the `Closed` handler order, `wait.sh dispatch`, and
  `wait.sh workflow` waits for a tag the run creates. Rolled out: CheeseGit#74, CheeseCAD#55, CheeseFM#61, packages#15,
  flatpak#13, site#12 (publish runs pass on 0.23.0), RiffRind#9. RiffRind got no PR at first (not in the Renovate App's installation
  while on hold); the user added it on 2026-12-13.
- **CheeseFM 0.5.1** released 2026-12-13: fixes the crash when the main window is closed with ✕ (the placement
  save ran after the library was disposed; CheeseFM#59). Verified by the user on the Flatpak.
- Hub `v0.22.0` (2026-12-12): `ci.yml` without label events + managed `changelog-label.yml`, `app-release.yml`
  building `cheese.json` `rids`.
- **How a hub release reaches the apps now** (ADR 0023, `docs/guides/global-ops.md`): the user pushes the tag →
  `publish.yml` pushes to nuget.org, waits until it is listed, then starts `renovate.yml` → Renovate opens "Update
  CheeseHub" in each app (all pins, `cheese sync` + `cheese readme` applied) and a tool bump in the other repos →
  merge each with the user's OK. 0.15.0 took ~10 min from publish to PRs. A **new SDK default** makes
  `doctor --strict` fail in the apps (`sdk-override`) until their copies are removed: commit that on each Renovate
  branch, or run a `cheese fleet pr` op before the release.
- **P6 state per channel** (plan `work/p6-plan.md`, results `work/p6-install-tests.md`):

  | Channel | State | Where |
  |---|---|---|
  | GitHub Releases | ✅ all apps | app releases |
  | winget | ⏳ first versions submitted by hand, validation passed, **still awaiting moderators (checked 2026-12-12)**: CheeseGit #503349, CheeseFM #503361, CheeseCAD #503362, RiffRind #505287 (2026-12-13) (microsoft/winget-pkgs) | later versions automatic (`WINGET_TOKEN` org secret, fork `CheeseSolutions/winget-pkgs`) |
  | apt/dnf repo | ✅ live, every 6 h | https://cheesesolutions.github.io/packages/ (`CheeseSolutions/packages`, ADR 0020) |
  | Flatpak repo | ✅ live, x86_64 + aarch64, every 6 h | https://cheesesolutions.github.io/flatpak/ (`CheeseSolutions/flatpak`, ADR 0021) |
  | Download site | ✅ live, every 6 h, platform detection, suite themes, download sizes (0.15.0) | https://cheesesolutions.github.io/ (`CheeseSolutions/CheeseSolutions.github.io`, ADR 0022) |
  | AUR | ⏸ deferred: AUR account registration closed (bot attacks) | check again later; all three apps have `packaging/aur/PKGBUILD.in` |
  | Homebrew | ⏸ postponed: no Mac, apps unsigned (Q5) | revisit with macOS signing |
  | Flathub | ✗ not ours to do: Flathub bans AI-written manifests and AI-opened PRs | only if the user writes and submits it by hand |
  | Signing (Q7, D5/D6) | open | `docs/guides/signing.md` |

- Signing key for apt/dnf and Flatpak: `CC65 8973 533D 3CE2 1527 2E79 A91F C809 7C2D 265C` (expires 2028-12-10), org
  secrets `PACKAGES_GPG_KEY` / `PACKAGES_GPG_PASSPHRASE` limited to `packages` and `flatpak`. The user keeps the
  only backup. The first key (`33AC…DA29`) leaked on 2026-12-11 and was replaced; its commit may still be fetchable
  by SHA on GitHub until GitHub Support purges it (`work/decisions.md`).
- **Waiting on the user:** pinned repos on the org profile (web UI only); move or delete the two GitHub App private
  keys still in `~/Downloads` (release App, Renovate App; both are in repo secrets already).

### Next, in order
1. **P8 is done except step 9** (`work/p8-plan.md`: the snapshot capture core and a hub screenshot job option, low
   priority). Choose the next phase with the user. Hub `main` has unreleased changes for 0.21.0: doctor `readme-image` (README images that are not in the repo), the template's Flatpak
   sockets (`x11` only) and `fleet pr --include`; release whenever convenient (no app needs it).
2. **When each winget PR merges:** add `"winget": "CheeseSolutions.<App>"` to `channels` in the app's `cheese.json`,
   run `dotnet cheese readme` (app PR), and have the user run `winget install CheeseSolutions.<App>` on Windows
   (P6 exit criterion). Check with `gh api repos/microsoft/winget-pkgs/pulls/<n> -q .state`.
   **Then submit the versions released meanwhile** by hand (as the first versions, `docs/guides/winget.md`):
   CheeseFM **0.5.0** and CheeseCAD **0.3.0** failed only in the winget step, because winget-releaser needs the
   package to exist in `microsoft/winget-pkgs` first. Every release after that goes out automatically.
3. **P6 exit:** install tests still missing are listed in `work/p6-install-tests.md` (winget on Windows; a real
   Flatpak install on the user's desktop is optional, CI verifies Fedora).
4. **Open P6 questions for the user:** Q7 signing (Windows: SignPath Foundation / Certum / Azure Trusted Signing;
   macOS: Apple Developer Program, which would also unblock Homebrew). AUR when registration reopens (needs an AUR
   account + `AUR_SSH_KEY` org secret).
5. **New audit `work/audit-2026-12-12.md`** (docs, factoring, tools, app readiness): open, act on it item by item with the user. **Audit (`work/audit-2026-12-11.md`) closed out 2026-12-12** except: light README screenshots for CheeseGit and
   CheeseFM (README standard: Dark | Light). Neither app records how its screenshots were made (which repository,
   which library), so ask the user for the content, then do it with P8 step 9 (snapshot core, screenshot job).
   Done: nfpm vendor (`work/global-ops/nfpm-vendor.md`), Flatpak sockets policy (packaging-distribution.md), roadmaps
   in `work/` and CheeseCAD file names (`work/global-ops/docs-tidy.md`; CheeseGit #70 `d67a446`, CheeseCAD #52 `b83dcc4`,
   merged), `fleet pr --include`.
6. **Native Wayland** once Avalonia calls its backend stable (12.2: experimental): turn it on in CheeseFM and
   CheeseGit, test on Wayland, then `wayland` + `fallback-x11` in their Flatpaks and the template.
7. Later: RiffRind (resumed 2026-12-12), TUnit (see "Watching upstream").

### P7 history (2026-12-11 – 2026-12-12)
- ADR 0023: Renovate self-hosted in the hub (`renovate.yml`, GitHub App `cheesesolutions-renovate`, presets
  `renovate/default.json` and `renovate/app.json`), on all seven org repos (not the winget-pkgs fork); every PR merged
  only with the user's OK.
- `cheese fleet clone|status|run|pr` (hub 0.14.0); first op `work/global-ops/ci-label-race.md` (label events no longer
  cancel CI).
- Exit criterion met twice: hub 0.14.0 and 0.15.0 each reached every repo through Renovate bump PRs, merged green.
- GitHub's schedules in this org start 12–16 h late and the hourly Renovate schedule never fired, so `publish.yml`
  now starts Renovate itself once nuget.org lists the release (0.15.0) and the 2-hour `minimumReleaseAge` is gone.
- Also on 2026-12-11: the audit (`work/audit-2026-12-11.md`: no leaked secrets; secret scanning, push protection,
  Dependabot alerts on), consistency PRs CheeseGit #62, CheeseFM #48, CheeseCAD #43, the org profile README
  (`CheeseSolutions/.github`), repo descriptions, download sizes on the site.
- Hub 0.15.0: download sizes, `cheese repo` security settings, template catch-up, SDK defaults (compiled bindings,
  `StripSymbols`, no built-in COM, LICENSE/THIRD-PARTY-NOTICES shipped), managed `nightly.yml`, the rollout trigger.
  CheeseCAD #45 fixed its vcpkg cache (vcpkg at `builtin-baseline`; save only when it grew): CI restores all 83
  packages in seconds instead of rebuilding OCCT each job.

### P6 history (2026-12-11)
- Plan `work/p6-plan.md` (Q1 order, Q2 PAT, Q3 Flathub → own repo, Q4 key, Q5 Homebrew postponed, Q6 C# site).
- winget: templates fixed to schema 1.28.0 (CheeseGit #53, CheeseFM #36, CheeseCAD #31 with `distroProperties`),
  manual first submissions. Guide `docs/guides/winget.md`.
- apt/dnf: ADR 0020, `cheese packages check|build`, `CheeseSolutions/packages`; global op hub-0.11.0 (`channels.apt`;
  CheeseGit #54, CheeseFM #38, CheeseCAD #33); Ubuntu 26.04 `.deb` fix (CheeseFM #37, CheeseCAD #32).
- Flathub spike worked (`work/spikes/flathub-source-build.md`) but its AI policy rules us out; ADR 0021 own repo,
  `cheese flatpak check|build|publish`, templates from the release tarball (CheeseGit #55 `NO_RUST=1`, CheeseFM #39,
  CheeseCAD #34 replaced its source manifest); global op hub-0.12.0 (`channels.flatpak`; #56, #40, #35).
- Site: ADR 0022, `cheese site build` (fleet.json + releases + cheese.json channels; suite theme tokens as CSS,
  dark/light/high contrast auto-detected with a menu; OS/arch detection), verify fixed to expect only released apps
  (site PR #1).
- Repos created this phase: `packages`, `flatpak`, `CheeseSolutions.github.io` (all public, squash only, protected
  `main` with the same rules as the app repos minus required checks, vulnerability reporting, Pages via Actions).

### Earlier phases
- **P5 history** (closed 2026-12-11; ADR 0019, `work/decisions.md`): hub `v0.10.0` shipped `CheeseSolutions.Templates`
  (`dotnet new cheese-app --ui custom|avalonia`, guide `docs/guides/template.md`, `scaffold-app` on it) and
  `cheese repo create|protect|check`, proven in hub CI on every OS, from nuget.org alone and on a real org repo
  (CheeseTest, since deleted). `v0.10.1` keeps `.pdb` out of every publish; `v0.10.2` opts CI out of Avalonia's
  build telemetry. Apps re-pinned: global ops `hub-0.10.0` and `hub-0.10.2` (CheeseGit win-x64 164.6 → 59.7 MB).
  `--ui none` deferred until an app needs it (backlog below).
  Template gotchas: the placeholder name is `CheeseTemplateApp` (`CheeseApp` would also rewrite the SDK's
  `CheeseAppName`); IconGen allows only `<style>`/`<path>`; README `cheese:*` blocks are copied from a `cheese readme`
  run; `#if` in yml goes inside block scalars, indented; `dotnet new` needs `--allow-scripts` when not interactive;
  nuget.org can take ~1 h to list a new version after the push.
- **P4 history** (done 2026-12-10, details in `work/decisions.md` and `work/migrations/<app>.md`): step 1 hub 0.7.0,
  step 2 hub 0.8.0, step 3 hub 0.9.0 (pilot CheeseFM #30, then CheeseGit #47 and CheeseCAD #25) and 0.9.1 (snap
  layouts). Update tests: CheeseCAD 0.1.0 → new and nightly → nightly (When I quit, Restart now with the save prompt)
  on Linux; snap layouts confirmed on Windows 11 by the user. Stable releases: CheeseGit 0.10.0, CheeseFM 0.4.0,
  CheeseCAD 0.2.0. Still unchecked: macOS on a real Mac (traffic lights, updates); a stable update through the
  shared banner on Windows/macOS.
- **Nightlies** run at 02:17 UTC (often hours late) and only when `main` changed; CheeseCAD's were dispatched by
  hand twice on 2026-12-10 (user's OK each time).

### Working mode
- One step at a time with options and a recommendation (CLAUDE.md). **P4 (2026-12-09):** Claude may push app branches
  and open PRs, but **every merge needs the user's explicit OK**; always give the PR link for review.
- Always asked first: releases (🔐), renames/relicensing/app-id changes, repo settings, new ADRs, hub tags.
- **Hub tags: the user pushes them** with `!` (Claude gives the exact command). **Branch protection changes** are also
  normally run by the user; with the user's explicit OK in the same turn Claude may apply them (done for the three
  P6 repos). Repo settings, secrets and merges always need that explicit OK.
- Hub commits go straight to `main` without asking (CLAUDE.md). App repos: one branch per item, PR, DCO sign-off.
- **macOS checks are not required on any app** (2026-12-08; kept for good 2026-12-11: GitHub's hosted macOS arm64
  capacity cancels jobs, `docs/guides/repo-settings.md`). A red macOS job is still looked at before merging; releases
  still need the macOS builds (re-run if a runner never comes).

### Open follow-ups (not blocking)
- Backlog: template `--ui none` (Core + Cli as the shipped program; ADR 0019), when an app needs it.
- CheeseCAD: the win-arm64 size budget (340) predates hub 0.10.1's `.pdb` removal (win-x64 went 325 → 210 after
  measuring 190.9 MB): lower it once a release or nightly reports win-arm64. File associations on Windows/macOS.
  macOS never tried on a real Mac.
- CheeseFM: no APK until the user creates the `ANDROID_KEYSTORE_*` secrets (`docs/android.md` in CheeseFM).
  `ilammy/msvc-dev-cmd@v1` is still Node 20 (no newer release). A harmless MSVC `strncpy` warning in `ffmpeg.c`.
- CheeseGit: an update from an installed 0.8.2 on macOS (new bundle id) untested; Windows/macOS updates untested in
  general (Linux verified). Flaky tests: `work/migrations/cheesegit.md`.
- **Undecided:** "enforce for admins" in branch protection (refuses red merges even from admins, but removes the
  emergency bypass).

### Watching upstream
Nothing to do until the trigger is met; check when choosing the next work.
- **TUnit for Avalonia** (`Avalonia.Headless.TUnit`). The user wants to replace xUnit with TUnit in the whole suite, UI
  tests included, as soon as this is available.
  - Watch: [issue #2](https://github.com/AvaloniaUI/Avalonia.Headless.Integrations/issues/2) and
    [PR #12](https://github.com/AvaloniaUI/Avalonia.Headless.Integrations/pull/12).
  - 2026-12-15: both open; the PR has no maintainer review yet. The TUnit side it needs is merged (TUnit#7918).
  - Known limit in the PR: data rows with `DeferEnumeration = true` can overlap on TUnit 1.92.1 (fix proposed in
    TUnit#8020).
  - Trigger: the PR is merged **and** the package is on NuGet. Then: the TUnit spike, now with a headless UI test
    project too, and an ADR replacing ADR 0005 for the user to approve before any app migrates.
- **Native Wayland** in Avalonia: item 6 of "Next, in order".

### Gotchas (so they cost no time again)
- **Testing an update from an old stable copy before releasing** (done for CheeseCAD 0.1.0): run the old AppImage with
  its config/data env vars in the scratchpad (`XDG_CONFIG_HOME`, `XDG_DATA_HOME`, or `<APP>_HOME`) and
  `<APP>_UPDATE_SOURCE=<folder>` holding a nightly's full `.nupkg` plus its `releases.<rid>-nightly.json` copied as
  `releases.<rid>.json`. Drive it under `Xvfb :9x` with `CHEESECAD_X11=1`, `env -u WAYLAND_DISPLAY`, `xdotool`
  (clicks, `ctrl+q`) and `import -window root` for screenshots.
- **An `<APP>_HOME` run can move real folders:** CheeseGit's one-time move from `~/.config/CheeseGit` (≤ 0.9) only
  checks `CHEESEGIT_CONFIG_DIR`, so a plain run with just `CHEESEGIT_HOME` moved the real folder into the scratchpad
  (2026-12-12, moved back). Fixed in hub 0.18.0 (`AppPaths.IsRedirected`), merged in all three apps.
- **Re-running a failed PR check:** take the run id from the check's link (`gh pr checks <n> --json name,link`), not
  the newest run of the workflow: that may be an older commit's (Renovate's own) run. CheeseGit's
  `SyntaxHighlighterTests.Diff_tokens_index_the_displayed_text` failed once on macOS and passed on re-run (#66).
- Never `pkill -f`/`pgrep -f` a pattern that also appears in your own command line: it matches the shell itself.
  Stop Xvfb by PID (`pgrep -x Xvfb -a`).
- A release: dispatch `release.yml` → "Release vX.Y.Z" PR from the release App; fix wording by committing to its
  branch; merging tags and builds. A macOS job without a runner on that PR may be ignored (it only touches the
  changelog). winget is skipped until `WINGET_TOKEN` exists (P6).
- `gh pr create` from a loop: run it inside the repo folder; `gh repo view` on a remote URL returned nothing.
- **Theme work:** the suite enum is `PaletteVariant` (Avalonia has its own `ThemeVariant`). Controls that draw
  themselves need a redraw on `CheeseTheme.Tick` (CheeseCAD: `AppTheme.Follow`). `CheeseTheme.Brush(key)` brushes are
  live (mutable); a brush with opacity made once does not follow a switch (CheeseCAD: `AppTheme.LiveBrush`).
- **Screenshots without touching real settings:** CheeseGit: `CHEESEGIT_HOME=<scratch> CHEESEGIT_SNAPSHOT=<png>
  CHEESEGIT_SNAPSHOT_THEME=Dark|Light|"High contrast" CHEESEGIT_SNAPSHOT_HISTORY=<row> CHEESEGIT_SNAPSHOT_FILE=<path>
  CheeseGit.exe <repo>`. CheeseCAD has no snapshot mode: start it with `CHEESECAD_HOME=<scratch>` (write
  `config/settings.json` with `"theme"`), `CHEESECAD_VIEW=35,25`, open `examples/bracket/out/bracket.cheese`, and
  capture its window with `PrintWindow` after `SetProcessDPIAware` (a screen copy catches notifications).
  `CHEESECAD_SKETCH` only acts when `CHEESECAD_TOOL`/`_EDIT`/`_CLICKS` is also set.
- A **new package id** on nuget.org (first version of a package) takes longer to appear than a new version.
- **GitHub caches are per branch:** a cache saved on a PR is not visible to `main`. After merging a change to
  CheeseCAD's `native/`, `main`'s `native.yml` must finish (cold OCCT: 24 min to 1 h 15 min per RID) before a release
  or nightly can restore it; a cold build in the hub's 60-minute jobs fails.
- **CheeseCAD's vcpkg cache** is keyed on the vcpkg commit (`builtin-baseline` in `native/vcpkg.json`) and the
  manifest hash. Changing the baseline means a cold OCCT build: CI jobs of that PR time out until its `native.yml`
  finishes, then re-run them (`gh run rerun <id> --failed`).
- Re-running a PR's failed jobs uses the PR's **old head commit**: a fix merged to `main` meanwhile is not in it.
- `gh pr merge` can report BLOCKED with every check green (stale GitHub state); the REST merge
  (`gh api -X PUT repos/<org>/<repo>/pulls/<n>/merge -f merge_method=squash`) works but needs the user's OK.
- GitHub's **scheduled workflows in this org start 12–16 h late** (nightlies at 02:17 ran at 14:50–18:09); do not
  wait on a schedule, dispatch instead (with the user's OK for app repos).
- Pushing a commit to a Renovate branch stops Renovate from rebasing it: merge soon after.
- `macos-latest` (arm64) jobs often get no runner and are cancelled after ~15 min ("not acquired by Runner"): re-run.
- Waiting on CI: `tools/wait.sh` (CLAUDE.md). Hand-written loops hung twice on 2026-12-12 (a `--commit` filter that
  never matched; repos whose PRs have no checks). The GitHub API sometimes answers HTTP 502; the script retries.
- `gh workflow run` only works for a workflow that exists on the default branch (a new `release.yml` needs merging first).
- nuget.org: the flat container lists a new version before the registration index that `dotnet tool restore` and the
  SDK resolver read (5–50 min). Wait for `registration5-gz-semver2/<id>/index.json`.
- A stale `~/.dotnet/toolResolverCache/1/cheesesolutions.build` entry makes `dotnet cheese` say "Run dotnet tool
  restore" after a successful restore: delete that entry.
- Adding a label when opening a PR starts a second CI run that cancels the first: read the newest run.
- A tag push can hit a GitHub Actions incident (`startup_failure`): check githubstatus.com, wait, then delete and
  re-push the tag (only while nothing was published).
- Velopack keeps downloads per packId in `/var/tmp/velopack/<packId>/packages`, shared by every copy; clear it before
  and after an update test. All three apps turn Velopack's apply-on-startup off.
- An update test against a real library: isolate it (CheeseFM: `XDG_DATA_HOME=<scratch>`), use **When I quit**, then
  start the new version yourself with the same environment.
- Pushing a non-`main` hub branch needs the user's OK each time.
- **Never `git add -A`** in any repo: stage named paths and check `git status --porcelain` first (a private key was
  committed and pushed this way on 2026-12-11). Commands that write keys or secrets run outside any repo (`cd ~`).
- A pasted `gh secret set` reading stdin can store an empty value; use `read -rsp 'Passphrase: ' P && printf '%s' "$P" | gh secret set …`.
- `rpmsign` on Ubuntu runners needs `--define "__gpg /usr/bin/gpg"`; flatpak signs through gpg-agent (gpgme), so CI
  presets the passphrase (`allow-preset-passphrase`, `gpg-preset-passphrase`).
- git ≥ 2.52 built in a Flatpak needs `NO_RUST=1`. Ubuntu 24.04 runners need
  `sysctl kernel.apparmor_restrict_unprivileged_userns=0` for flatpak-builder.
- A new `<org>.github.io` repo gets branch-mode Pages automatically: switch with `gh api -X PUT …/pages -f build_type=workflow`.

### Setup notes for a new machine
- Clone the app repos as siblings of the hub. Folder names are in `fleet.json` → `localPath` (CheeseFM's folder is
  `../localfm`), so adjust them if your folders differ.
- The `gh` CLI must be logged in as **LPeter1997**, an admin of CheeseSolutions.
- Claude's Bash tool does not read `~/.bashrc`, so it may get the distro's `dotnet`. Prefix commands with
  `export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH` to use the per-user SDKs; check with `dotnet --list-sdks`.
- .NET SDK 11.0.100 per user: `curl -sSfL -o dotnet-install.sh https://dot.net/v1/dotnet-install.sh`, then
  `bash dotnet-install.sh --version 11.0.100` (into `~/.dotnet`); put `export DOTNET_ROOT="$HOME/.dotnet"` and
  `export PATH="$HOME/.dotnet:$PATH"` first in `~/.bashrc`. On Windows, the SDK installer works the same.
- Optional tools: podman or docker (actionlint: `podman run --rm -v "$PWD:/repo:z" -w /repo docker.io/rhysd/actionlint:latest`;
  `cheese package` builds `.deb`/`.rpm` through nfpm's image), `squashfs-tools` (AppImage). CheeseCAD natives locally:
  Fedora `opencascade-devel eigen3-devel boost-devel` (or vcpkg with `VCPKG_ROOT`). Icon tracing needs a Python venv
  with `vtracer resvg-py pillow numpy`.
- In Claude's Bash tool on the home PC, `grep` is a ugrep wrapper whose `-q`/`-v` behave differently: use
  `command grep` in scripts and checks.
- Commit as `Peter Lenkefi <lenkefi.peti@gmail.com>` in every suite repo. On a machine whose global `user.email` is
  another address (e.g. a work PC), set it for the suite folder: `git config --global includeIf.gitdir:~/Development/.path ~/.gitconfig-cheese`
  with `user.email` in that file.
- Pushes go over SSH, so pushing `.github/workflows` files needs no extra token scope. If HTTPS is used, run
  `gh auth refresh -h github.com -s workflow`.

### RiffRind
Resumed 2026-12-12 on the main PC (`../fretbuzz`). Re-checked against this clone instead of a full re-assessment:
57 src / 25 test projects (was 48 / 18), 3,886 rename hits in ~830 files, CLAUDE.md already short; the rest of the
assessment still holds. P1 is committed locally (`work/migrations/riffrind.md`).
