# winget

winget is the Windows package manager (`winget install CheeseSolutions.CheeseGit`). Its catalogue is the GitHub repo
`microsoft/winget-pkgs`: every version of every package is a set of YAML manifests added there by pull request, which
automated checks and a Microsoft moderator approve. Our manifests point at the Velopack `Setup.exe` assets of the
GitHub release, so winget installs the same per-user build as a manual download and Velopack keeps updating it.

## Files
- App repo: `packaging/winget/<WingetId>.yaml.in`, `.installer.yaml.in`, `.locale.en-US.yaml.in` (MUST for apps
  that ship on Windows), `ManifestVersion` 1.28.0 (what `winget-pkgs` asks for). `cheese manifests` fills
  `@VERSION@`, `@DATE@`, `@SHA256_WIN_X64@`, `@SHA256_WIN_ARM64@`. They are only used for the first submission:
  later versions are copied from the newest version in `winget-pkgs`, so a manifest fix goes into both.
- **Publisher** (MUST match Apps & Features, or winget's install test flags it): Velopack registers the app with
  DisplayName = the app name, Publisher = MSBuild `Authors` (`CheeseSolutions contributors` from the SDK) and the
  uninstall key = the Velopack pack id (CheeseFM: `LocalFM`). The locale manifest uses that Publisher and
  `PublisherUrl: https://github.com/CheeseSolutions`; the installer manifest has `AppsAndFeaturesEntries`
  (`DisplayName`, `Publisher`, `ProductCode` = pack id) so `winget upgrade` recognises a non-winget install.
- App `release.yml`: nothing to add; app-release uses `CheeseSolutions.<repository name>` (from hub 0.20.0). Set
  `winget-id: <WingetId>` only for another identifier, or `winget-id: none` to leave winget out.
- Hub `app-release.yml`: after a stable release, `winget-releaser` opens the update PR. Skipped without
  `WINGET_TOKEN` or `winget-id`, and never for nightlies.

## One-time setup (org, done once)
1. **Token.** As the maintainer: GitHub → Settings → Developer settings → Personal access tokens → **Tokens
   (classic)** → Generate. Note `CheeseSolutions winget-releaser`, scopes `public_repo` and `workflow`. The current token (2026-12-11) has
   **no expiration** (user's choice); if it is ever revoked or leaks, regenerate it and replace the secret. Fine-grained tokens and GitHub App tokens are not supported by `winget-releaser`
   (exception to ADR 0014).
2. **Secret.** `CheeseSolutions` → Settings → Secrets and variables → Actions → New organization secret
   `WINGET_TOKEN`, repository access limited to the app repos.
3. **Fork.** Fork `microsoft/winget-pkgs` into the `CheeseSolutions` org (the action's default `fork-user` is the
   repository owner). The action syncs the fork itself; with the `workflow` scope that never needs a hand.

## First version of each app (by hand, once per app)
`winget-releaser` only updates a package that is already in `winget-pkgs`; it copies the newest version's manifests.
So the first version is submitted by hand:
1. Fill the templates for the current stable release (the `manifests-v<version>` artifact of its release run, or
   `dotnet cheese manifests --version <v> <dir>` over the downloaded `Setup.exe` files). Check the SHA-256s against
   the release assets' digests (`gh api repos/<org>/<app>/releases/tags/v<v>`).
2. Copy them to `manifests/c/CheeseSolutions/<App>/<version>/` in a branch of the fork and open a PR to
   `microsoft/winget-pkgs` (or use `wingetcreate submit`/`komac`). Optional local check on Windows:
   `winget validate <folder>` and `winget install --manifest <folder>`.
3. Wait for the checks and the moderator (usually days). Fix what the bot reports in the same PR.
4. Once merged, add `"winget": "<WingetId>"` to `cheese.json` → `channels` and run `cheese readme`.

From then on every stable release opens the next PR automatically. A release made before the first version is merged
skips the winget step with a warning (hub 0.14.0 and later; before that it failed the release run, after the GitHub
release was out). Submit those versions by hand too, once the first one is in.

## Updating behaviour
winget installs with Velopack's `Setup.exe` (per user, no admin), so the in-app updater stays on; `winget upgrade`
also works. Both see the same versions.
