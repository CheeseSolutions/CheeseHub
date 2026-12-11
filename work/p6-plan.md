# P6 plan: distribution and site (draft, for the user's approval)

Status: **draft** (2026-12-11). Nothing is built until the user approves the order and answers the questions at the
end. Lasting design goes into an ADR (next free number: 0020) and the guides; this file is then pruned.

## Goal and exit criterion (roadmap)
Each app can be installed from every channel in ADR 0008: GitHub Releases → winget → Flathub → AUR `-bin` → Homebrew
tap → signed apt/dnf repo → optionally COPR. There is also a dashboard site. **Exit:** installing every app was tested
on each channel.

## Where we start (2026-12-11)
| Channel | CheeseGit | CheeseFM | CheeseCAD | Hub side |
|---|---|---|---|---|
| GitHub Releases | ✅ v0.10.0 | ✅ v0.4.0 | ✅ v0.2.0 | `app-release.yml` |
| winget | template `.in` | template `.in` | **none** | step in `app-release.yml` (winget-releaser), skipped without `WINGET_TOKEN` |
| Flathub | `.in`, **repackages the release tarball** | `.in`, repackages the tarball | plain `.yml`, **builds from source**, never built | `cheese manifests` fills `.in` |
| AUR `-bin` | `PKGBUILD.in` | `PKGBUILD.in` | **none** | filled, not pushed; no `.SRCINFO` |
| Homebrew | none | none | none | no `homebrew-tap` repo |
| apt/dnf | `.deb`/`.rpm` assets | same | same | no `packages` repo, no GPG key, no publish command |
| Site | none | none | none | `release-process.md` names `cheesesolutions.github.io`; nothing exists |

All four repos are public. The release GitHub App (D24) exists. Signing is still D5 (macOS ad hoc, not notarized) and
D6 (Windows unsigned). D6 said to revisit "once the repos are public with release CI", and that is true now.

## Findings that shape the order
1. **winget:** winget-releaser only *updates* a package. The first version of each app must be submitted by hand
   (`wingetcreate new` or a PR to `microsoft/winget-pkgs`), and a moderator merges it (days). The action forks
   `winget-pkgs`, so `WINGET_TOKEN` is a classic PAT of a **user account** with `public_repo` scope. ADR 0014 rejected
   PATs for releases, so this needs an exception or an alternative.
2. **Flathub:** reviewers prefer building from source. Repackaging a binary is accepted case by case, and they usually
   push for a source build. Our guide (`linux-distribution.md`) says "from source with `flatpak-dotnet-generator`", but
   CheeseGit's and CheeseFM's manifests repackage the tarball. A source build of a Native AOT app in an offline
   sandbox needs the ILCompiler runtime packs and `CheeseSolutions.Sdk` in the offline sources, plus every native
   dependency (CheeseFM: FFmpeg; CheeseCAD: C++/vcpkg/Boost). This is the riskiest channel, so a spike comes first.
3. **Homebrew:** Homebrew 5 removed `--no-quarantine`. Casks that fail Gatekeeper are not accepted in the official
   repo. In our own tap, an ad-hoc-signed, un-notarized app still hits "Open Anyway" on first launch. A tap
   `postflight` that strips quarantine works, but it is a Gatekeeper bypass done on the user's behalf. Without D5
   changing, Homebrew adds little over the `.dmg`.
4. **AUR:** low effort. Missing pieces: an AUR account and SSH key (`AUR_SSH_KEY`), `.SRCINFO` generation (`makepkg
   --printsrcinfo` needs Arch, so either an Arch container in CI or `cheese manifests` writes it), and a CheeseCAD
   `PKGBUILD.in`. The maintainer line in CheeseGit's PKGBUILD already names the user.
5. **apt/dnf:** fully under our control and fully specified in `linux-distribution.md`. Needed: the suite GPG key
   (custody), the `CheeseSolutions/packages` repo with Pages, a `cheese` command that rebuilds and signs the repo, and
   hub CI install tests in `debian`/`ubuntu`/`fedora` containers.
6. **CheeseCAD gap:** its `cheese.json` has no `distroProperties`. Its tarball, deb and rpm therefore keep the
   self-updater, which is wrong for any package-manager channel. Fix this in its first P6 PR.
7. `cheese.json` → `channels` and the `cheese readme` install block already support live channels. Each app's README
   gains a channel once it is live.
8. `fleet.json` → `phase` still reads "P4 next" for all three apps. Update it in the first P6 hub commit.

## Proposed order
One channel at a time, piloted on CheeseGit, then rolled out to CheeseFM and CheeseCAD. The working pattern is the
same as P4: Claude opens PRs, and every app-repo merge needs the user's OK.

| # | Step | Hub work | App work | Needs from the user |
|---|---|---|---|---|
| 0 | **Signing track (parallel, mostly waiting)** | Apply to SignPath Foundation (D6 revisit); wire signing into `app-release.yml` once accepted | none until accepted | Decide D6 now; the application is in the user's name |
| 1 | **winget** (submitted 2026-12-11, in review) | Document the first submission; keep the existing step | CheeseCAD templates; first manifests submitted by hand for 3 apps; `channels.winget` | Token owner (Q2); the first PRs are opened from the user's account |
| 2 | **AUR `-bin`** (deferred 2026-12-11: AUR registration closed) | `.SRCINFO` + push step in `app-release.yml` | CheeseCAD `PKGBUILD.in`; check `depends` per app; `channels.aur` | AUR account, SSH key as an org secret |
| 3 | **apt/dnf repo** (live 2026-12-11) | GPG key, `CheeseSolutions/packages` + Pages, a new `cheese` repo-publish command, container install tests, publish step after a stable release | CheeseCAD `distroProperties`; `channels.apt` | Key custody (Q4); the user creates the key and stores the secrets |
| 4 | **Flathub** → **own Flatpak repo** (live 2026-12-11, ADR 0021) | Spike first: offline AOT source build of CheeseGit with `flatpak-builder`. Then the guide plus generator automation | Source manifests, `nuget-sources.json`, metainfo screenshots/OARS; one Flathub PR per app | Source vs. binary (Q3); the Flathub submission is the user's |
| 5 | **Homebrew tap** (postponed 2026-12-11: no Mac, apps unsigned) | `homebrew-tap` repo, cask `.in` template, push via the release App | cask template; `channels.homebrew` | Ship unsigned or wait for D5 (Q5) |
| 6 | **Dashboard site** (live 2026-12-11, ADR 0022) | `cheesesolutions.github.io`: apps, latest versions, CI and nightly status, install links, generated from `fleet.json` + the GitHub API, rebuilt on a schedule | none | Technology and hosting (Q6) |
| 7 | Exit test | Install matrix (app × channel × OS) recorded in `work/p6-install-tests.md` | — | Windows/macOS runs on the user's machines |

COPR stays optional and is not planned. It is added only if a Fedora user asks.

**Why this order:** winget and AUR are cheap and reach the most users per hour of work. apt/dnf is entirely in our
hands. Flathub has the largest unknown (an offline AOT build), so it gets a spike before any commitment. Homebrew
depends on the macOS signing answer. The site is most useful once there are channels to link.

## Questions for the user
1. **Order:** take the order above, or keep ADR 0008's order strictly (Flathub third)?
2. **winget token:** a classic PAT from your account (`public_repo`, stored as the org secret `WINGET_TOKEN`), an
   exception to ADR 0014's no-PAT rule? Or a dedicated bot account? Or manual winget PRs (`wingetcreate update`) after
   each release?
3. **Flathub:** aim for **source builds** (what reviewers want and the guide says; spike first), or submit the
   **binary repackaging** manifests and accept the review risk?
4. **GPG key:** who generates and keeps the offline backup (you), algorithm (ed25519 recommended), 2-year expiry
   extended rather than rotated, identity `CheeseSolutions Packages <email?>`: which email address?
5. **Homebrew:** ship a tap now (users still see "Open Anyway"; no quarantine-stripping hook), or postpone until D5 is
   revisited (Apple Developer Program, USD 99/year)?
6. **Site:** a static site generated by a small C# tool in the hub (no new toolchain) or a static site generator
   (Astro, Hugo)? On GitHub Pages at `cheesesolutions.github.io` (a new repo of that name), or a custom domain?
7. **D6:** apply to SignPath Foundation now (free; the publisher shows as "SignPath Foundation"), or Azure Trusted
   Signing (about USD 10/month, publisher is you)?

## Recommended first step
Answer Q1–Q2, then start step 1: CheeseCAD winget templates plus the first manual winget submission for CheeseGit.
Send the SignPath application (Q7) in parallel, since its review takes the longest.
