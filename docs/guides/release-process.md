# Release process

The model:
- Work goes to `main` through PRs, trunk-based.
- A user-visible change carries a changelog fragment.
- Nightlies run automatically, and only when `main` has changed.
- Stable releases are started by hand.

## Day to day
- Branch from `main`, open a PR, and wait for CI to pass (build, tests on Linux/Windows/macOS, size budget, `cheese doctor`).
- If the change is visible to users, add `changes/unreleased/<slug>.md` (`write-changelog-fragment` skill). CI fails when a PR touches `src/` and adds no fragment (`cheese changes check`); the `no-changelog` label skips the check.

## Nightly (prerelease feed)
- `nightly.yml` runs on cron at 02:17 UTC (`17 2 * * *`; off the hour, because GitHub delays or drops top-of-the-hour schedules under load) and can also be started by hand.
- `dotnet cheese nightly` reports `due=false` when `main`'s HEAD already carries a release tag (the last nightly, or a stable release); the workflow then stops.
- **Version:** `X.Y.Z-nightly.YYYYMMDD`, where X.Y.Z is the *next* stable version computed from the pending fragments. A second run on the same day appends `.N`.
- It builds every RID and publishes a **GitHub prerelease**. The notes are a preview of the pending fragments plus the commit list since the last nightly.
- The Velopack channel is `<rid>-nightly`, so stable installs never see nightlies. Users opt in by installing a nightly build; a nightly install checks prereleases and stays on its nightly channel. Stable installs have a "Nightly builds" setting (`CheeseSolutions.Updater`): turning it off **stays put** on the installed nightly until a stable release is newer (no downgrade), and the setting says so.
- **Retention:** keep the newest **14** nightly releases and tags; `cheese nightly` lists the older ones and the workflow deletes them in the same run.
- **Failure:** a failed nightly is retried once after 30 minutes. If it fails again, an issue labelled `nightly-failure` is opened in the app repo and assigned to the maintainer; the next successful nightly closes it (ADR 0028, `nightly-watch.yml`).
- Nightlies are not pushed to winget, AUR, Homebrew or the Flatpak and apt/dnf repos.

## Stable release
1. Run the `release.yml` workflow by hand, with an optional version override.
2. It runs `dotnet cheese changes release` on a branch `release/vX.Y.Z`, which works out the SemVer bump from the fragment types:
   - **major:** `breaking` (minor before 1.0)
   - **minor:** `added` / `changed` / `removed` / `deprecated`
   - **patch:** `fixed` / `security`

   It writes the new `CHANGELOG.md` section (Keep a Changelog format), deletes the fragments and opens the PR
   "Release vX.Y.Z". Read the notes in it, fix wording there if needed, and merge it when CI is green.
   Merging tags the merge commit `vX.Y.Z` and starts the build ([ADR 0014](../adr/0014-release-tooling.md)).
3. Build matrix:
   - Each RID: linux-x64, linux-arm64, win-x64, win-arm64, osx-arm64, osx-x64.
   - Each leg runs `dotnet cheese package -r <rid>`, which uses Velopack deltas against the previous release, then a size-budget check.
4. Signing uses the org secrets described in [signing.md](signing.md); without them the build is unsigned, which is allowed (D5, D6).
5. The GitHub release is created with the changelog section (`dotnet cheese changes notes`) as its body. The same notes are embedded for the in-app "What's new".

## Artifacts per OS
| OS | Artifacts |
|---|---|
| Windows | `<App>-<rid>-Setup.exe`, `-Portable.zip`, Velopack `.nupkg` (full and delta) |
| macOS | `.pkg`, `.dmg`, portable zip, Velopack `.nupkg` |
| Linux | AppImage, `.tar.gz`, `.deb`, `.rpm`, Velopack `.nupkg` |

## Post-release (in the release workflow, stable only)
| Channel | Action |
|---|---|
| winget | `winget-releaser` PR to `microsoft/winget-pkgs` (`WINGET_TOKEN`). Skipped with a warning while the package is not in `winget-pkgs` yet (the first version goes by hand, [winget.md](winget.md)) |
| Flatpak | Nothing to do: the release starts `CheeseSolutions/flatpak`'s rebuild from the release tarball (ADR 0026, about 8 minutes); its 6-hour cron is the backstop (ADR 0021) |
| AUR | Push the generated `PKGBUILD` and `.SRCINFO` for `<app>-bin` (`AUR_SSH_KEY`). Not set up yet (registration closed) |
| Homebrew | Update the cask in `CheeseSolutions/homebrew-tap`. Postponed until macOS signing |
| apt / dnf | Nothing to do: the release starts `CheeseSolutions/packages`' rebuild (ADR 0026); its 6-hour cron is the backstop ([linux-distribution.md](linux-distribution.md), ADR 0020) |
| Download site | Nothing to do: the release starts `cheesesolutions.github.io`'s rebuild (ADR 0026); its 6-hour cron is the backstop (ADR 0022) |

The three rebuilds are started by a `repository_dispatch` (`app-release`) with the release App's token. If it fails, the release still succeeds with a warning, and the cron picks the release up. By hand: `tools/wait.sh dispatch <repo> publish.yml` for `packages`, `flatpak` and `cheesesolutions.github.io`.

A failed rebuild is retried after 10 and 45 minutes. If it still fails, an issue labelled `publish-failure` is opened in that repo and assigned to the maintainer; the next successful run closes it (ADR 0028, `publish-watch.yml`).

## Hotfix
- Trunk only: fix it on `main` with a `fixed` fragment, then run `release.yml`.
- If `main` already holds unreleased breaking work, release from a temporary `release/X.Y` branch cut at the last tag. This is the only time a release branch is used, and it is deleted afterwards.
